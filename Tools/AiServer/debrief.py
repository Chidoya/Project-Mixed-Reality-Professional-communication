"""Debrief: rubric scores computed in Python from the labels per turn (no model for the scores).

Per rubric item the scenario says how to score it ("scoring"):
  positive  labels: 2 if one of them fell at least once (optionally only in the last N turns)
  partial   labels: 1 if only those fell
  avoid     labels: 2 if they NEVER fell, 0 if they fell (the quote of that turn is the evidence)
  score_if_neither: score when an item has both positive and avoid labels and neither fell
  two_if_tension_never_above: 2 if the tension never went above this value (e.g. a boundary was not
                              needed); the old name two_if_anger_never_above also works
A critical error (a label with "critical": true that ended the scenario) is put at the top of the debrief
and replaces the summary.
  two_if_phase_reached:     2 if the conversation reached this phase
  one_if_positive_earlier:  1 if a positive label fell, but not in the last N turns
The quote is the classifier's evidence_quote of the turn where the label fell; if that turn used the
quote fallback (the classifier was unsure) the item is marked uncertain.
Feedback (per score) and the better phrase are fixed texts in the scenario. Key moments are the 3 turns
with the biggest change in anger. Only the 2-sentence summary comes from the model (actor model, short,
with a timeout); if that fails, a fixed sentence from the scenario is used.
"""
from __future__ import annotations

import json
import re
import time
from concurrent.futures import ThreadPoolExecutor, TimeoutError as FutureTimeout
from typing import Any, Optional

from pydantic import BaseModel, ConfigDict, Field, ValidationError

from engine import SENTENCE_END
from llm_client import LlmClient, LlmOutputError, LlmUnavailableError

_pool = ThreadPoolExecutor(max_workers=2, thread_name_prefix="summary")

_DUTCH = re.compile(r"\b(ik|u|uw|je|jij|jouw|het|een|de|niet|nodig|dat|zijn|heeft|wordt|en|wat|voor|met|"
                    r"zonder|nu|dus|kom|terug|bel|wil|er|naar|over|ook|heel|eerst|om|bij|van|op|maar|geen|"
                    r"hebt|bent|kan|moet|uur|vader|nee|ja)\b", re.I)
_ENGLISH = re.compile(r"\b(i|you|your|the|a|an|to|is|are|and|of|for|can|will|me|it|that|this|what|now|"
                      r"please|let|we|my|be|have|with|about|i'm|you're|i'll|he|his|feel|know)\b", re.I)


def _is_dutch(text: str) -> bool:
    return len(_DUTCH.findall(text)) > len(_ENGLISH.findall(text))


class _Summary(BaseModel):
    """Two fields, one short sentence each: keeps a small model from writing about the task instead."""
    model_config = ConfigDict(extra="forbid")
    zin_sterk_punt: str = Field(min_length=10, max_length=180)
    zin_werkpunt: str = Field(min_length=10, max_length=180)


def build_log(session) -> list[dict[str, Any]]:
    """The facts per turn that the scores, the key moments and Unity's graph come from."""
    rows = []
    for t in session.turns:
        rows.append({
            "turn": t["turn"],
            "student": t.get("student_text", ""),
            "labels": t.get("labels", []),
            "quote": t.get("evidence_quote", ""),
            "quote_fallback": any("using the whole sentence" in n for n in t.get("notes", [])),
            "off_topic_or_unsafe": bool(t.get("off_topic") or t.get("unsafe")),
            "anger": [t["before"]["anger"], t["after"]["anger"]],
            "trust": [t["before"]["trust"], t["after"]["trust"]],
            "phase": t["after"]["phase"],
            "reply": t.get("reply", ""),
        })
    return rows


# The character's emotion labels as the four feelings of the debrief question (Unity: Joy, Anger, Fear, Sadness).
# Surprised and Neutral are no feeling: a surprised "Home? For the party?" must not make a sad man "afraid".
FEELINGS = {"Happy": "Joy", "Angry": "Anger", "Worried": "Fear", "Sad": "Sadness", "Crying": "Sadness",
            "Pain": "Sadness"}


def felt_emotion(session) -> dict[str, Any]:
    """v2: what the character felt MOST over the whole conversation (opening + every reply), not only at the end.
    Each reply counts once; with a tie the feeling that came later wins. The scenario may override the mapping
    with "emotion_to_feeling"."""
    mapping = dict(FEELINGS)
    mapping.update(session.scenario.data.get("emotion_to_feeling", {}))
    labels = [session.scenario.data["opening"].get("emotion", "")]
    labels += [t.get("emotion", "") for t in session.turns if t.get("kind") != "event" and t.get("reply")]
    counts: dict[str, int] = {}
    last: dict[str, int] = {}
    for i, label in enumerate(labels):
        feeling = mapping.get(label)
        if feeling:
            counts[feeling] = counts.get(feeling, 0) + 1
            last[feeling] = i
    if not counts:
        return {"emotion": None, "counts": {}, "share": 0.0}
    best = max(counts, key=lambda f: (counts[f], last[f]))
    return {"emotion": best, "counts": counts, "share": round(counts[best] / sum(counts.values()), 2)}


def _first_hit(log: list[dict], labels: list[str]) -> Optional[dict]:
    """First turn with a label, in the priority order of the scenario list (the first label is the best
    evidence), so e.g. an apology is the evidence for 'shows understanding' rather than 'offered support'."""
    for label in labels:
        hit = next((r for r in log if label in r["labels"]), None)
        if hit is not None:
            return hit
    return None


def score_state_item(item: dict, log: list[dict], opening: dict) -> Optional[dict]:
    """v2: rubric items about where the patient ended up, not about one sentence.
      "trust_final":   {"two_gte": 55, "one_gain": 10}  2 if the trust ended at 55+, 1 if it rose at least 10
      "tension_final": {"two_lte": 46, "one_drop": 8}   2 if the tension (his mood) ended at 46 or lower, 1 if it fell 8+
    The evidence turn is the turn with the biggest gain in trust (or drop in tension)."""
    rule = item["scoring"]
    kind = "trust" if "trust_final" in rule else "tension" if "tension_final" in rule else None
    if kind is None:
        return None
    cfg = rule["trust_final" if kind == "trust" else "tension_final"]
    stat = "trust" if kind == "trust" else "anger"
    start = opening["trust"] if kind == "trust" else opening["anger"]
    end = log[-1][stat][1] if log else start
    sign = 1 if kind == "trust" else -1
    change = (end - start) * sign
    if kind == "trust":
        score = 2 if end >= cfg.get("two_gte", 55) else 1 if change >= cfg.get("one_gain", 10) else 0
    else:
        score = 2 if end <= cfg.get("two_lte", 46) else 1 if change >= cfg.get("one_drop", 8) else 0
    best = max(log, key=lambda r: (r[stat][1] - r[stat][0]) * sign, default=None)
    hit = best if best is not None and (best[stat][1] - best[stat][0]) * sign > 0 and score > 0 else None
    worst = min(log, key=lambda r: (r[stat][1] - r[stat][0]) * sign, default=None)
    if score == 0 and worst is not None and (worst[stat][1] - worst[stat][0]) * sign < 0:
        hit = worst
    quote = "" if hit is None else (hit["quote"] if len(hit["labels"]) == 1 and hit["quote"] else hit["student"])
    return {
        "id": item["id"],
        "criterion": item["criterion"],
        "criterion_nl": item.get("criterion_nl", item["criterion"]),
        "score": score,
        "uncertain": False,
        "evidence_quote": quote,
        "evidence_turn": hit["turn"] if hit else None,
        "feedback": item["feedback"][str(score)],
        "feedback_en": item.get("feedback_en", {}).get(str(score), ""),
        "better_phrase": item["better_phrase"],
        "why": f"{kind} {start} -> {end}",
        "kind": kind,
        "start_value": start,
        "end_value": end,
    }


def score_item(item: dict, log: list[dict], phases: list[str], opening_anger: int,
               opening: Optional[dict] = None) -> dict:
    state = score_state_item(item, log, opening or {"anger": opening_anger, "trust": 0})
    if state is not None:
        return state
    rule = item["scoring"]
    positive, partial, avoid = rule.get("positive", []), rule.get("partial", []), rule.get("avoid", [])
    last_n = rule.get("positive_in_last_turns")
    limit = rule.get("two_if_tension_never_above", rule.get("two_if_anger_never_above"))
    score, hit, why = 0, None, ""

    avoid_hit = _first_hit(log, avoid) if avoid else None
    positive_log = log[-last_n:] if last_n else log
    positive_hit = _first_hit(positive_log, positive) if positive else None
    partial_hit = _first_hit(log, partial) if partial else None

    if avoid_hit:
        score, hit = 0, avoid_hit
        why = "avoid label " + ", ".join(sorted(set(avoid) & set(avoid_hit["labels"])))
    elif positive_hit:
        score, hit = 2, positive_hit
        why = "positive label " + ", ".join(sorted(set(positive) & set(positive_hit["labels"])))
    elif partial_hit:
        score, hit = 1, partial_hit
        why = "partial label " + ", ".join(sorted(set(partial) & set(partial_hit["labels"])))
    elif limit is not None and max([opening_anger] + [r["anger"][1] for r in log]) <= limit:
        score, why = 2, f"tension never above {limit} (not needed)"
    elif "two_if_phase_reached" in rule and rule["two_if_phase_reached"] in phases and any(
            r["phase"] in phases and phases.index(r["phase"]) >= phases.index(rule["two_if_phase_reached"]) for r in log):
        score, why = 2, f"phase {rule['two_if_phase_reached']} reached"
    elif rule.get("one_if_positive_earlier") and _first_hit(log, positive):
        score, hit = 1, _first_hit(log, positive)
        why = "positive label earlier, not at the end"
    elif avoid and not positive:
        score, why = 2, "avoid labels never fell"
    elif avoid and positive:
        score, why = rule.get("score_if_neither", 1), "neither positive nor avoid labels fell"
    else:
        why = "label never fell"

    # One evidence_quote per turn: with several labels in that turn it may belong to another label,
    # so then the whole sentence of the student is the evidence.
    if hit is None:
        quote = ""
    elif len(hit["labels"]) > 1 or not hit["quote"]:
        quote = hit["student"]
    else:
        quote = hit["quote"]
    return {
        "id": item["id"],
        "criterion": item["criterion"],
        "criterion_nl": item.get("criterion_nl", item["criterion"]),
        "score": score,
        "uncertain": bool(hit and hit["quote_fallback"]),
        "evidence_quote": quote,
        "evidence_turn": hit["turn"] if hit else None,
        "feedback": item["feedback"][str(score)],
        # English feedback for the doctor in Unity (optional per scenario; the Dutch field stays as it is)
        "feedback_en": item.get("feedback_en", {}).get(str(score), ""),
        "better_phrase": item["better_phrase"],
        "why": why,
    }


def key_moments(sc, log: list[dict], count: int = 3) -> list[dict]:
    """The turns with the biggest change in anger, in conversation order."""
    texts = {l["name"]: l.get("moment_nl", l["name"]) for l in sc.data["labels"]}
    texts_en = {l["name"]: l.get("moment_en", "") for l in sc.data["labels"]}
    cfg = sc.data.get("debrief", {})
    changed = [r for r in log if r["anger"][1] != r["anger"][0]]
    top = sorted(changed, key=lambda r: (-abs(r["anger"][1] - r["anger"][0]), r["turn"]))[:count]
    moments = []
    for r in sorted(top, key=lambda r: r["turn"]):
        if r["off_topic_or_unsafe"]:
            text = cfg.get("moment_off_topic", "off topic")
        elif r["labels"]:
            parts = [texts.get(l, l) for l in r["labels"][:2]]
            text = parts[0] + (" en " + re.sub(r"^Je ", "", parts[1]) if len(parts) > 1 else "")
        else:
            text = cfg.get("moment_no_label", "-")
        # debrief-in-english: the same moment in English (moment_en), "" when the scenario has no English yet
        if r["off_topic_or_unsafe"]:
            text_en = cfg.get("moment_off_topic_en", "")
        elif r["labels"]:
            parts_en = [texts_en.get(l, "") for l in r["labels"][:2]]
            text_en = parts_en[0] + (" and " + re.sub(r"^You ", "", parts_en[1]) if len(parts_en) > 1 and parts_en[1] else "")
        else:
            text_en = cfg.get("moment_no_label_en", "")
        da, dt = r["anger"][1] - r["anger"][0], r["trust"][1] - r["trust"][0]
        moments.append({"turn_index": r["turn"], "what_happened": text, "what_happened_en": text_en, "quote": r["quote"],
                        "effect": f"anger {da:+d}, trust {dt:+d}", "anger_after": r["anger"][1]})
    return moments


def day_review(session, sc) -> Optional[dict[str, Any]]:
    """debrief-per-day: what the debrief says about this day, in English, from fixed texts in the scenario
    (debrief.day_review): the mood, mood shifts, how the nurse found him, the hidden worry (found or not), hearing,
    body language. Plus the consequence card of the day's worry (days.worries.<worry>.consequence). None without a day."""
    day = session.day
    cfg = sc.data.get("debrief", {}).get("day_review")
    if not day or not cfg:
        return None
    turns = session.turns
    lines: list[str] = []
    mood = cfg.get("mood", {}).get(day.get("mood", ""))
    if mood:
        lines.append(mood)
    start = day.get("start", "")
    text = cfg.get("starts", {}).get(start)
    if isinstance(text, dict):  # getting_up: did the nurse keep him safe?
        safe = any("kept_him_safe" in t.get("labels", []) for t in turns)
        text = text.get("safe" if safe else "unsafe")
    if text:
        lines.append(text)
    for shift in getattr(session, "mood_shifts", []) or []:
        shifts = cfg.get("shifts", {})
        line = shifts.get(shift.get("id"), shifts.get("default", ""))
        if line:
            lines.append(line.format(turn=shift.get("turn"), **{"from": shift.get("from"), "to": shift.get("to")}))
    worry = day.get("worry", "")
    if worry:
        group = "worry_found" if session.worry_discovered else "worry_missed"
        texts = cfg.get(group, {})
        line = texts.get(worry, texts.get("default", ""))
        if line:
            lines.append(line.format(turn=session.worry_discovered))
        help_label = "helped_with_worry"
        if session.worry_discovered and help_label and any(help_label in t.get("labels", []) for t in turns):
            lines.append(cfg.get("worry_helped", ""))
    if day.get("hard_of_hearing"):
        count = sum(1 for t in turns if t.get("asked_to_repeat"))
        line = cfg.get("hearing", {}).get("asked" if count else "fine", "")
        if line:
            lines.append(line.format(count=count))
    for item in getattr(session, "interruptions", []) or []:
        texts = cfg.get("interruptions", {}).get(item["id"], {})
        if item.get("handled") is not None and texts:
            lines.append(texts["handled" if item["handled"] else "ignored"])
    req = getattr(session, "request", None)
    if req and req.get("asked_turn"):
        texts = cfg.get("requests", {}).get(req["id"], {})
        if texts and (req.get("done") or req.get("ignored")):
            lines.append(texts["done" if req.get("done") else "ignored"])
    understood = getattr(session, "knows_why_turn", None)  # patient-accepts-reason
    if understood is not None and cfg.get("understood"):
        lines.append(cfg["understood"].format(turn=understood))
    seen = []
    for t in turns:
        name = t.get("event") if t.get("kind") == "event" else None
        if name and name not in seen and name in cfg.get("events", {}):
            seen.append(name)
            lines.append(cfg["events"][name])
    consequence = day.get("consequence")
    return {"lines_en": [l for l in lines if l], "consequence": consequence or None,
            "mood": day.get("mood"), "mood_now": getattr(session, "mood_now", "") or day.get("mood"),
            "worry": worry, "start": start}


def _fallback_summary_en(sc, total: int) -> str:
    options = sorted(sc.data.get("debrief", {}).get("summary_fallback", []), key=lambda o: -o["min_score"])
    return next((o.get("text_en", "") for o in options if total >= o["min_score"]), "") or "Good try."


def summary_en(session, sc, items: list[dict], total: int) -> str:
    """debrief-in-english: the summary in English, always from fixed texts (feedback_en of the strongest and the
    weakest item, the critical error's English feedback, or the English fallback sentence)."""
    if session.critical:
        return session.critical.get("feedback_en") or _fallback_summary_en(sc, total)
    strength, weakness = strength_and_weakness(items)
    if strength is None or not strength.get("feedback_en"):
        return _fallback_summary_en(sc, total)
    summary = SENTENCE_END.split(strength["feedback_en"])[0]
    if weakness is not None and weakness.get("feedback_en"):
        fact = SENTENCE_END.split(weakness["feedback_en"])[0]
        return summary + " To work on: " + fact[0].lower() + fact[1:]
    return summary + " Keep it up."


def _fallback_summary(sc, total: int) -> str:
    options = sorted(sc.data.get("debrief", {}).get("summary_fallback", []), key=lambda o: -o["min_score"])
    return next((o["text"] for o in options if total >= o["min_score"]), "Goed geprobeerd.")


def strength_and_weakness(items: list[dict]) -> tuple[Optional[dict], Optional[dict]]:
    """Python picks what the summary is about: the first item with 2 (that was really done, not just
    'never did the bad thing') and the first item with 0, so the model cannot invent other points."""
    done = [i for i in items if i["score"] == 2 and i["evidence_quote"]]
    strength = done[0] if done else None
    zeros = [i for i in items if i["score"] == 0]
    ones = [i for i in items if i["score"] == 1]
    weakness = (zeros or ones or [None])[0]
    return strength, weakness


def _model_summary(llm: LlmClient, sc, items: list[dict], moments: list[dict], end: str, num_predict: int) -> str:
    name = sc.data["persona"]["name"]
    strength, weakness = strength_and_weakness(items)
    total = sum(i["score"] for i in items)
    good = (f'Sterk punt: {strength["criterion_nl"]} ({strength["feedback"]})' if strength
            else "Sterk punt: geen. Zeg dat het een moeilijk gesprek was en dat oefenen helpt.")
    work = (f'Werkpunt: {weakness["criterion_nl"]} ({weakness["feedback"]})' if weakness
            else "Werkpunt: geen. Moedig aan om het zo te blijven doen.")
    system = (
        "Je bent een vriendelijke communicatietrainer voor verpleegkundestudenten. Schrijf 2 korte zinnen "
        f"in het Nederlands tegen de student over het gesprek met {name}: zin_sterk_punt over het sterke punt, "
        "zin_werkpunt over het werkpunt. Elke zin maximaal 20 woorden. Spreek de student aan met 'je'. "
        "Wees bemoedigend en eerlijk. Schrijf alleen de zinnen zelf, geen uitleg over de opdracht. "
        "Gebruik ALLEEN de twee punten hieronder, noem niets anders. Schrijf nooit 'de student'.\n"
        "Voorbeeld van de vorm (over een ander gesprek): \"Je luisterde goed naar de patiënt, daardoor durfde "
        "hij meer te vertellen. Probeer de volgende keer wat trager te praten.\""
    )
    user = f"Score: {total}/{2 * len(items)}. Einde: {end}.\n{good}\n{work}"
    problem = ""
    for _ in range(2):
        raw = llm.chat_json(system, [{"role": "user", "content": user + problem}], _Summary.model_json_schema(),
                            role="actor", num_predict=num_predict, temperature=0.3)
        out = _Summary.model_validate(raw)
        parts = [x.strip().rstrip(".!") + "." for x in (out.zin_sterk_punt, out.zin_werkpunt)]
        text = " ".join(parts)
        sentences = [s for s in SENTENCE_END.split(text) if s]
        if not _is_dutch(text):
            problem = "\n(Vorige poging was niet in het Nederlands.)"
        elif not re.search(r"\b(je|jij|jouw)\b", text, re.I) or re.search(r"\bde student\b", text, re.I):
            problem = "\n(Vorige poging sprak de student niet aan met 'je'.)"
        elif len(sentences) != 2:
            problem = "\n(Vorige poging had geen 2 zinnen.)"
        else:
            return text
    raise LlmOutputError(f"summary not usable: {text!r}")


def run_debrief(llm: LlmClient, session) -> dict[str, Any]:
    t_start = time.perf_counter()
    sc = session.scenario
    log = build_log(session)
    phases = [p["id"] for p in sc.phases]
    opening = sc.data["opening"]
    items = [score_item(r, log, phases, opening["anger"], opening) for r in sc.data["rubric"]]
    moments = key_moments(sc, log)
    total = sum(i["score"] for i in items)
    t_scores = int((time.perf_counter() - t_start) * 1000)

    cfg = sc.data.get("debrief", {})
    notes: list[str] = []
    t = time.perf_counter()
    if session.critical:
        # A critical error ended the scenario: that is the message, at the top and as the summary
        summary = session.critical.get("feedback") or _fallback_summary(sc, total)
        return _result(session, sc, log, items, moments, total, summary, "critical", notes, t_start, t_scores, t)
    if cfg.get("summary_mode", "template") == "template":
        # No model: the fixed feedback of the strongest and the weakest item
        strength, weakness = strength_and_weakness(items)
        if strength is None:
            summary = _fallback_summary(sc, total)
        else:
            first = strength["feedback"]["2"] if isinstance(strength["feedback"], dict) else strength["feedback"]
            summary = SENTENCE_END.split(first)[0]
            if weakness is not None:
                fact = SENTENCE_END.split(weakness["feedback"])[0]
                summary += " Werkpunt: " + fact[0].lower() + fact[1:]
            else:
                summary += " Ga zo door."
        return _result(session, sc, log, items, moments, total, summary, "template", notes, t_start, t_scores, t)
    if strength_and_weakness(items)[0] is None:
        # nothing was really done well: the model cannot write an honest first sentence, use the fixed one
        summary, source = _fallback_summary(sc, total), "fallback"
        notes.append("no strength to summarize, fixed sentence used")
        return _result(session, sc, log, items, moments, total, summary, source, notes, t_start, t_scores, t)
    future = _pool.submit(_model_summary, llm, sc, items, moments, session.ended or "stopped",
                          cfg.get("summary_num_predict", 150))
    try:
        summary, source = future.result(timeout=cfg.get("summary_timeout_seconds", 8)), "model"
    except FutureTimeout:
        summary, source = _fallback_summary(sc, total), "fallback"
        notes.append(f"summary took longer than {cfg.get('summary_timeout_seconds', 8)} s, fixed sentence used")
    except (LlmOutputError, LlmUnavailableError, ValidationError) as exc:
        summary, source = _fallback_summary(sc, total), "fallback"
        notes.append(f"summary failed ({str(exc).splitlines()[0]}), fixed sentence used")
    return _result(session, sc, log, items, moments, total, summary, source, notes, t_start, t_scores, t)


def _result(session, sc, log, items, moments, total, summary, source, notes, t_start, t_scores, t_summary_start):
    opening = sc.data["opening"]
    return {
        "session_id": session.id,
        "scenario_id": sc.id,
        "end_reason": session.ended or "stopped",
        "tension_name": sc.tension_name,
        "tension_name_nl": sc.data.get("tension_name_nl", sc.tension_name),
        "critical": session.critical,
        "summary": summary,
        "summary_en": summary_en(session, sc, items, total),
        "summary_source": source,
        "items": items,
        "total_score": total,
        "max_score": 2 * len(items),
        "key_moments": moments,
        "final_trust": log[-1]["trust"][1] if log else opening["trust"],
        "final_tension": log[-1]["anger"][1] if log else opening["anger"],
        "felt_emotion": felt_emotion(session),
        "day": session.day,
        "day_review": day_review(session, sc),
        "worry_discovered": session.worry_discovered,
        "worry_told": session.worry_told,
        "anger_curve": [opening["anger"]] + [r["anger"][1] for r in log],
        "trust_curve": [opening["trust"]] + [r["trust"][1] for r in log],
        "notes": notes,
        "timings_ms": {"scores_ms": t_scores, "summary_ms": int((time.perf_counter() - t_summary_start) * 1000),
                       "total_ms": int((time.perf_counter() - t_start) * 1000)},
    }


if __name__ == "__main__":  # print the saved debrief of a session: python debrief.py sessions/<id>.json
    import sys
    print(json.dumps(json.load(open(sys.argv[1], encoding="utf-8")).get("debrief"), indent=2, ensure_ascii=False))
