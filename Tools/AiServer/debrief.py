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


# his reply when he did not catch the nurse's sentence: that sentence is no evidence for the debrief
_ASKED_AGAIN = re.compile(r"\b(say that again|say it again|repeat that|only caught|didn't catch|did not catch|"
                          r"what was that|come again|pardon)\b", re.I)


def clear_turn(log: list[dict], turn: Optional[int]) -> Optional[int]:
    """playtest 2026-12-13: the evidence turn, or when he did not catch that sentence ("Horse again. Do you want ...",
    "say that again?") the next turn with one of its labels that he did catch. None when there is no such turn."""
    rows = {r["turn"]: r for r in log}
    row = rows.get(turn)
    if row is None or not row.get("misheard"):
        return turn
    return next((r["turn"] for r in log if r["turn"] > turn and not r.get("misheard")
                 and set(r["labels"]) & set(row["labels"])), None)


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
            # patient-needs-debrief: for rubric levels
            "kind": t.get("kind", "turn"),
            "too_early": t.get("too_early", []),
            # playtest 2026-12-13: he did not catch it (hard of hearing, or a garbled sentence he asked to repeat)
            "misheard": bool(_ASKED_AGAIN.search(t.get("reply", ""))),
        })
    return rows


# ---------------------------------------------------------------- patient-needs-debrief: rubric levels

def student_turns(log: list[dict]) -> int:
    """Turns in which the student really said something (not an event, not silence, not off topic or unsafe)."""
    return sum(1 for r in log if r["kind"] != "event" and r["student"] and not r["off_topic_or_unsafe"]
               and r["labels"] != ["no_response"])


def check_condition(cond: dict, ctx: dict) -> tuple[bool, Optional[int], list[str]]:
    """(holds, evidence turn, why) for one level or cap condition; all keys must hold. The evidence turn is the turn that
    made the condition true (the latest of its keys). Keys: need_met, need_partly, cue_followed, cues_missed_max,
    labels_any, labels_none, labels_too_early_any, worry_discovered, worry_helped, trust_end_gte, trust_gain_gte,
    tension_end_lte, tension_drop_gte, student_turns_gte."""
    log, state = ctx["log"], ctx["needs"]
    turns: list[int] = []
    why: list[str] = []
    for key, val in cond.items():
        turn: Optional[int] = None
        if key in ("need_met", "need_partly"):
            st = state.get(val) or {}
            if key == "need_met":
                ok, turn = st.get("status") == "met", st.get("met_turn")
            else:
                ok = st.get("status") in ("partly", "met")
                turn = st.get("partly_turn") if st.get("partly_turn") is not None else st.get("met_turn")
        elif key in ("cue_followed", "cues_missed_max"):
            which = val if key == "cue_followed" else (val.get("need", "any") if isinstance(val, dict) else "any")
            group = "followed" if key == "cue_followed" else "missed"
            entries = [e for nid, st in state.items() if which in ("any", nid) for e in st.get(group, [])]
            if key == "cue_followed":
                ok, turn = bool(entries), min((e["turn"] for e in entries), default=None)
            else:
                ok = len(entries) <= (val.get("max", 0) if isinstance(val, dict) else int(val))
        elif key in ("labels_any", "labels_none"):
            hit = _first_hit(log, val)
            ok = (hit is not None) == (key == "labels_any")
            turn = hit["turn"] if hit is not None and key == "labels_any" else None
        elif key == "labels_too_early_any":
            hit = next((r for r in log if any(l in r["too_early"] for l in val)), None)
            ok, turn = hit is not None, hit["turn"] if hit else None
        elif key == "worry_discovered":
            found = ctx["worry_discovered"]
            ok, turn = (found is not None) == bool(val), found if val else None
        elif key == "worry_helped":
            st = state.get("worry") or {}
            ok, turn = (st.get("status") == "met") == bool(val), st.get("met_turn") if val else None
        elif key in ("trust_end_gte", "trust_gain_gte", "tension_end_lte", "tension_drop_gte"):
            stat = "trust" if key.startswith("trust") else "anger"
            start = ctx["opening"]["trust"] if stat == "trust" else ctx["opening"]["anger"]
            end = log[-1][stat][1] if log else start
            sign = 1 if stat == "trust" else -1
            ok = {"trust_end_gte": end >= val, "trust_gain_gte": end - start >= val,
                  "tension_end_lte": end <= val, "tension_drop_gte": start - end >= val}[key]
            best = max(log, key=lambda r: (r[stat][1] - r[stat][0]) * sign, default=None)
            turn = best["turn"] if best is not None and (best[stat][1] - best[stat][0]) * sign > 0 else None
        elif key == "student_turns_gte":
            ok = ctx["student_turns"] >= val
        else:
            raise ValueError(f"unknown rubric condition {key!r}")
        why.append(f"{key} {val}")
        if not ok:
            return False, None, why
        if turn is not None:
            turns.append(turn)
    return True, (max(turns) if turns else None), why


def score_level_item(item: dict, ctx: dict) -> dict:
    """A rubric item with "levels" (and optional "caps"): the highest level whose condition holds, lowered by every cap
    whose condition holds. A level or cap may have its own feedback texts; otherwise the item's text for that score."""
    score, source, turn, why = 0, {}, None, "no level"
    for i, level in enumerate(item["levels"]):
        ok, t, parts = check_condition(level.get("if", {}), ctx)
        if ok:
            score, source, turn = level["score"], level, t
            why = f"level {i + 1} ({level['score']}): " + (", ".join(parts) or "no condition")
            break
    for cap in item.get("caps", []):
        ok, t, parts = check_condition(cap["if"], ctx)
        if ok and cap["max"] < score:
            score, source, turn = cap["max"], cap, t
            why = f"cap {cap['max']}: " + ", ".join(parts)
    turn = clear_turn(ctx["log"], turn)
    row = next((r for r in ctx["log"] if r["turn"] == turn), None) if turn is not None else None
    quote = "" if row is None else (row["quote"] if len(row["labels"]) == 1 and row["quote"] else row["student"])
    out = {
        "id": item["id"],
        "criterion": item["criterion"],
        "criterion_nl": item.get("criterion_nl", item["criterion"]),
        "score": score,
        "uncertain": bool(row and row["quote_fallback"]),
        "evidence_quote": quote,
        "evidence_turn": turn,
        "feedback": source.get("feedback") or item["feedback"][str(score)],
        "feedback_en": source.get("feedback_en") or item.get("feedback_en", {}).get(str(score), ""),
        "better_phrase": item["better_phrase"],
        "why": why,
        "level": next((i for i, l in enumerate(item["levels"]) if l is source), None),
    }
    if item.get("state") in ("trust", "tension"):  # the old trust and mood items: Unity shows start and end
        stat = "trust" if item["state"] == "trust" else "anger"
        start = ctx["opening"]["trust"] if stat == "trust" else ctx["opening"]["anger"]
        out.update(kind=item["state"], start_value=start,
                   end_value=ctx["log"][-1][stat][1] if ctx["log"] else start)
    return out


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


# ---------------------------------------------------------------- patient-needs-debrief: feedback points

def _fill(template: str, **slots) -> str:
    text = template.format(**{k: ("" if v is None else v) for k, v in slots.items()})
    return re.sub(r"\s+", " ", text).strip()


def _item_for(sc, kind: str, need: str = "") -> Optional[dict]:
    """The rubric item a point is about: the item whose "kinds" has this kind, otherwise the item of this need."""
    rubric = sc.data.get("rubric", [])
    return (next((r for r in rubric if kind in r.get("kinds", [])), None)
            or next((r for r in rubric if need and r.get("need") == need), None))


def _improve_candidates(session, sc, items: list[dict], log: list[dict], state: dict) -> list[dict]:
    """Everything the student could improve, each as a point without text yet (kind, need, turn, quote, slots)."""
    cfg = sc.data.get("debrief", {})
    defs = {n["id"]: n for n in sc.data.get("needs", [])}
    rows = {r["turn"]: r for r in log}
    out: list[dict] = []
    for nid, st in state.items():  # a cue he gave and the student moved on (the need was never met)
        if st["missed"] and st["status"] != "met":
            miss = st["missed"][0]
            cue = next((c for c in st["cues"] if c["turn"] == miss["cue_turn"]), {"line": ""})
            out.append({"kind": "missed_cue", "need": nid, "turn": miss["turn"], "cue_turn": miss["cue_turn"],
                        "his_line": cue["line"], "quote": rows.get(miss["turn"], {}).get("student", ""),
                        "missed": defs[nid].get("missed_en", ""), "better_phrase": defs[nid].get("better_phrase", ""),
                        "note_en": defs[nid].get("note_en", "")})
    feel = state.get("feel_heard") or {}
    feelings = sc.data.get("feelings_by_mood") or {}
    if feel.get("named_word") and feel.get("status") != "met":  # a feeling of another mood
        mood = feelings.get(feel.get("mood_then"), {})
        out.append({"kind": "wrong_feeling", "need": "feel_heard", "turn": feel["named_turn"],
                    "quote": rows.get(feel["named_turn"], {}).get("student", ""), "named": feel["named_word"],
                    "feeling": mood.get("name_en", feel.get("mood_then")), "clue": mood.get("clue_en", ""),
                    "better_phrase": mood.get("better_phrase") or defs.get("feel_heard", {}).get("better_phrase", ""),
                    "note_en": cfg.get("notes_en", {}).get("wrong_feeling", "")})
    for nid, st in state.items():  # a need that was never met, not even partly
        if st["status"] in ("open", "hidden"):
            n = defs[nid]
            if nid == "worry" and st["status"] == "hidden" and not st["cues"]:
                # he never even hinted at it: the day's text ("He hinted about home...") would not be true, so a text
                # about finding out, ranked as debrief.improve_priority "need_unmet:worry_unseen"
                out.append({"kind": "need_unmet", "need": "worry_unseen", "turn": None, "quote": "",
                            "item_id": next((r["id"] for r in sc.data.get("rubric", []) if r.get("need") == "worry"), 0),
                            "unmet": cfg.get("worry_unseen_en") or n.get("unmet_en", ""),
                            "better_phrase": cfg.get("better_phrases", {}).get("worry_unseen") or n.get("better_phrase", ""),
                            "note_en": cfg.get("notes_en", {}).get("worry_unseen") or n.get("note_en", "")})
                continue
            found = nid == "worry" and st["status"] == "open"
            out.append({"kind": "need_unmet", "need": nid, "turn": None, "quote": "",
                        "unmet": (n.get("unmet_found_en") if found else None) or n.get("unmet_en", ""),
                        "better_phrase": (n.get("help_phrase") if found else None) or n.get("better_phrase", ""),
                        "note_en": n.get("note_en", "")})
    early = next((r for r in log if r["too_early"]), None)
    if early:
        label = early["too_early"][0]
        out.append({"kind": "too_early", "need": "", "turn": early["turn"], "quote": early["student"],
                    "what": cfg.get("too_early_what", {}).get(label, label.replace("_", " ")),
                    "better_phrase": cfg.get("better_phrases", {}).get("too_early", ""),
                    "note_en": cfg.get("notes_en", {}).get("too_early", "")})
    counts: dict[str, list[int]] = {}
    for r in log:
        if r["kind"] == "event":
            continue
        for name in r["labels"]:
            if sc.labels.get(name, {}).get("trust", 0) > 0:
                counts.setdefault(name, []).append(r["turn"])
    repeated = next(((n, t) for n, t in counts.items() if len(t) >= 3), None)
    if repeated:
        name, turns = repeated
        moment = sc.labels[name].get("moment_en", name.replace("_", " "))
        out.append({"kind": "repeat", "need": "", "turn": turns[2], "quote": rows[turns[2]]["student"],
                    "count": len(turns), "what": moment[:1].lower() + moment[1:],
                    "better_phrase": cfg.get("better_phrases", {}).get("repeat", ""),
                    "note_en": cfg.get("notes_en", {}).get("repeat", "")})
    rubric = {r["id"]: r for r in sc.data.get("rubric", [])}
    for item in sorted((i for i in items if i["score"] < 2), key=lambda i: i["score"]):
        out.append({"kind": "item", "need": rubric[item["id"]].get("need", ""), "item_id": item["id"],
                    "turn": item["evidence_turn"], "quote": item["evidence_quote"], "feedback": item["feedback_en"],
                    "better_phrase": item["better_phrase"],
                    "note_en": rubric[item["id"]].get("note_en", {}).get("improve", "")})
    return out


def _matches(entry: str, cand: dict) -> bool:
    kind, _, need = entry.partition(":")
    return cand["kind"] == kind and (not need or cand.get("need") == need)


def feedback_points(session, sc, items: list[dict], log: list[dict], state: dict) -> list[dict]:
    """At most three points, chosen by the server: the critical error (if any), the most important thing to improve (by
    debrief.improve_priority) and one thing done well with evidence (by debrief.praise_priority). Each point names the
    turn, what happened, a better phrase and a sticky note (note_en). Texts from debrief.templates_en."""
    cfg = sc.data.get("debrief", {})
    templates = cfg["templates_en"]
    rows = {r["turn"]: r for r in log}
    points: list[dict] = []

    def point(role: str, cand: dict, text: str) -> dict:
        item = _item_for(sc, cand["kind"], cand.get("need", ""))
        # 0 = none (not null): Unity's JsonUtility reads these as int
        return {"role": role, "kind": cand["kind"], "item_id": cand.get("item_id", item["id"] if item else 0) or 0,
                "need": cand.get("need", ""), "turn": cand.get("turn") or 0, "quote": cand.get("quote", ""),
                "his_line": cand.get("his_line", rows.get(cand.get("turn"), {}).get("reply", "")),
                "text_en": text, "better_phrase": cand.get("better_phrase", ""), "note_en": cand.get("note_en", "")}

    critical_item = None
    if session.critical:
        c = session.critical
        cand = {"kind": "critical", "turn": c.get("turn"), "quote": c.get("quote", ""),
                "better_phrase": cfg.get("better_phrases", {}).get("critical", ""),
                "note_en": cfg.get("notes_en", {}).get("critical", "")}
        p = point("critical", cand, _fill(templates["critical"], feedback=c.get("feedback_en") or c.get("feedback", "")))
        critical_item = p["item_id"]
        points.append(p)

    # the critical error is its own point: its rubric item (capped to 0) is not also the point to improve
    candidates = [c for c in _improve_candidates(session, sc, items, log, state)
                  if not (c["kind"] == "item" and c.get("item_id") == critical_item)]
    improve = None
    for entry in cfg.get("improve_priority", []):
        improve = next((c for c in candidates if _matches(entry, c)), None)
        if improve:
            break
    if improve:
        slots = {k: v for k, v in improve.items() if k not in ("kind",)}
        points.append(point("improve", improve, _fill(templates[improve["kind"]], **slots)))

    # praise: an item at 2 with evidence from this conversation, preferring debrief.praise_priority
    improve_item = points[-1]["item_id"] if improve else None
    order = {item_id: i for i, item_id in enumerate(cfg.get("praise_priority", []))}
    done = [i for i in items if i["score"] == 2 and i["evidence_turn"] is not None and i["id"] != improve_item
            and i["id"] != critical_item]
    if done:
        best = min(done, key=lambda i: (order.get(i["id"], len(order)), i["id"]))
        best = dict(best)
        if rows.get(best["evidence_turn"], {}).get("misheard"):  # he did not catch it: praise without that sentence
            best.update(evidence_turn=None, evidence_quote="")
        rubric = {r["id"]: r for r in sc.data.get("rubric", [])}
        template = templates["praise"] if best["evidence_quote"] else templates["praise_no_turn"]
        cand = {"kind": "praise", "item_id": best["id"], "need": rubric[best["id"]].get("need", ""),
                "turn": best["evidence_turn"], "quote": best["evidence_quote"], "better_phrase": "",
                "note_en": rubric[best["id"]].get("note_en", {}).get("well_done", "")}
        points.append(point("praise", cand, _fill(template, turn=best["evidence_turn"], quote=best["evidence_quote"],
                                                  feedback=best["feedback_en"])))
    return points[:3]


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
            # playtest 2026-12-13: "after your apology" while the nurse named his anger: say what she really did
            did = next((t.get("labels", []) for t in turns if t.get("turn") == shift.get("turn")), [])
            how = next((v for k, v in cfg.get("shift_how", {}).items() if k in did), cfg.get("shift_how", {}).get("default", ""))
            lines.append(line.format(turn=shift.get("turn"), how=how, **{"from": shift.get("from"), "to": shift.get("to")}))
    worry = day.get("worry", "")
    if worry:
        # playtest 2026-12-13: "found" = the turn he told it (worry_told); the turn it became his to tell
        # (worry_discovered) said "turn 15" while he only spoke of it later
        found = getattr(session, "worry_told", None)
        group = "worry_found" if found else "worry_missed"
        texts = cfg.get(group, {})
        line = texts.get(worry, texts.get("default", ""))
        if line:
            lines.append(line.format(turn=found))
        help_label = "helped_with_worry"
        if found and help_label and any(help_label in t.get("labels", []) for t in turns):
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
    # patient-needs-debrief: items with "scoring" as before; items with a list of "levels" use the needs, cues and
    # conditions (angry_daughter's "levels" is a description per score next to its "scoring")
    state = getattr(session, "needs", None) or {}
    ctx = {"log": log, "needs": state, "worry_discovered": session.worry_discovered, "opening": opening,
           "student_turns": student_turns(log)}
    items = [score_item(r, log, phases, opening["anger"], opening) if "scoring" in r else score_level_item(r, ctx)
             for r in sc.data["rubric"]]
    moments = key_moments(sc, log)
    total = sum(i["score"] for i in items)
    cfg = sc.data.get("debrief", {})
    points = feedback_points(session, sc, items, log, state) if cfg.get("templates_en") else None
    t_scores = int((time.perf_counter() - t_start) * 1000)

    notes: list[str] = []
    t = time.perf_counter()
    if session.critical:
        # A critical error ended the scenario: that is the message, at the top and as the summary
        summary = session.critical.get("feedback") or _fallback_summary(sc, total)
        return _result(session, sc, log, items, moments, total, summary, "critical", notes, t_start, t_scores, t,
                       points)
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
        return _result(session, sc, log, items, moments, total, summary, "template", notes, t_start, t_scores, t,
                       points)
    if strength_and_weakness(items)[0] is None:
        # nothing was really done well: the model cannot write an honest first sentence, use the fixed one
        summary, source = _fallback_summary(sc, total), "fallback"
        notes.append("no strength to summarize, fixed sentence used")
        return _result(session, sc, log, items, moments, total, summary, source, notes, t_start, t_scores, t,
                       points)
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
    return _result(session, sc, log, items, moments, total, summary, source, notes, t_start, t_scores, t,
                       points)


def _result(session, sc, log, items, moments, total, summary, source, notes, t_start, t_scores, t_summary_start,
            points=None):
    opening = sc.data["opening"]
    out = {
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
    if points is not None:  # patient-needs-debrief: only scenarios with debrief.templates_en send feedback points
        out["feedback_points"] = points
    return without_unheard_names(session, sc, out)


# ---------------------------------------------------------------- playtest 2026-12-13: no names he never said

# the texts the student reads or hears; quotes of the conversation stay as they were
_HIS_KEYS = ("feedback_en", "text_en", "note_en", "summary_en", "what_happened_en", "lines_en", "title", "good", "mixed",
             "critical")
_YOUR_KEYS = ("better_phrase",)
_NL_KEYS = ("feedback", "summary", "what_happened")


def unheard_names(session, sc) -> dict[str, dict]:
    """The names of debrief.name_roles that nobody said in this conversation (not the nurse, not him)."""
    roles = sc.data.get("debrief", {}).get("name_roles", {})
    said = " ".join(f"{t.get('student_text', '')} {t.get('reply', '')}" for t in session.turns)
    return {name: role for name, role in roles.items() if not re.search(rf"\b{re.escape(name)}\b", said, re.I)}


def _swap_names(text: str, names: dict[str, dict], form: str) -> str:
    for name, role in names.items():
        words = role.get(form) or role.get("his", "")
        if not words:
            continue
        # "his dog Max" -> "his dog" (not "his dog his dog")
        noun = words.split()[-1]
        text = re.sub(rf"\b{re.escape(noun)}\s+{re.escape(name)}\b", noun, text)
        # "Emma's party" -> "his granddaughter's party"; at the start of a sentence with a capital
        text = re.sub(rf"(^|[.!?]\s+)\b{re.escape(name)}\b", lambda m: m.group(1) + words[0].upper() + words[1:], text)
        text = re.sub(rf"\b{re.escape(name)}\b", words, text)
    return text


def without_unheard_names(session, sc, out: dict) -> dict:
    """playtest 2026-12-13: the debrief spoke of "a video call with Emma" while Emma never came up. Names that were not
    said in the conversation become his role ("his granddaughter", "your granddaughter" in a better phrase)."""
    names = unheard_names(session, sc)
    if not names:
        return out

    def walk(node, key=""):
        if isinstance(node, dict):
            return {k: walk(v, k) for k, v in node.items()}
        if isinstance(node, list):
            return [walk(v, key) for v in node]
        if isinstance(node, str):
            form = "your" if key in _YOUR_KEYS else "nl" if key in _NL_KEYS else "his" if key in _HIS_KEYS else None
            return _swap_names(node, names, form) if form else node
        return node

    keep = {k: out[k] for k in ("day", "critical") if k in out}  # his persona and the critical quote stay as they are
    result = walk({k: v for k, v in out.items() if k not in keep})
    result.update(keep)
    return {k: result[k] for k in out}


if __name__ == "__main__":  # print the saved debrief of a session: python debrief.py sessions/<id>.json
    import sys
    print(json.dumps(json.load(open(sys.argv[1], encoding="utf-8")).get("debrief"), indent=2, ensure_ascii=False))
