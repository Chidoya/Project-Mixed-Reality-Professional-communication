"""Fast checks of change patient-needs-debrief (rubric levels and feedback points), without Ollama.

    .venv\\Scripts\\python tests\\test_debrief_levels.py

Checks: every condition key of a rubric level on a small hand-made log, caps, the old "scoring" format, the new rubric of
the disappointed patient (silence 0/18, the 2026-12-08 dog day below 18, a good dog-day conversation 18/18), and the
feedback points (the missed dog hint first, a wrong feeling, no praise without evidence, at most three, short notes).
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))

import needs  # noqa: E402
from debrief import build_log, check_condition, run_debrief, score_item, score_level_item  # noqa: E402
from engine import Engine  # noqa: E402
from test_quick_fixes import FakeLlm  # noqa: E402

FAILED: list[str] = []
FIXTURE = Path(__file__).with_name("fixtures") / "dog_day_2026-12-08.json"
NOTES: list[str] = []  # every note_en seen, checked for length at the end


def check(ok: bool, what: str) -> None:
    print(("PASS " if ok else "FAIL ") + what)
    if not ok:
        FAILED.append(what)


def row(turn, labels=(), text="Hello.", anger=(60, 60), trust=(30, 30), too_early=(), kind="turn", off=False):
    return {"turn": turn, "student": text, "labels": list(labels), "quote": text, "quote_fallback": False,
            "off_topic_or_unsafe": off, "anger": list(anger), "trust": list(trust), "phase": "B1", "reply": "Hm.",
            "kind": kind, "too_early": list(too_early)}


def condition_checks() -> None:
    """Each condition key on a small hand-made log."""
    log = [row(1, ["introduced_self"], anger=(70, 66), trust=(25, 29)),
           row(2, ["jargon", "explained_why_staying"], anger=(66, 60), trust=(29, 36)),
           row(3, ["motivated_small_step"], too_early=["motivated_small_step"], anger=(60, 60), trust=(36, 36)),
           row(4, [], text="", kind="event"),
           row(5, ["asked_open_question"], anger=(60, 50), trust=(36, 44))]
    state = {"know_why": {"status": "met", "met_turn": 2, "partly_turn": None, "followed": [{"turn": 5, "cue_turn": 4}],
                          "missed": [{"turn": 3, "cue_turn": 2}]},
             "worry": {"status": "open", "met_turn": None, "partly_turn": None, "followed": [], "missed": []},
             "pain": {"status": "partly", "met_turn": None, "partly_turn": 5, "followed": [], "missed": []}}
    ctx = {"log": log, "needs": state, "worry_discovered": 3, "opening": {"anger": 70, "trust": 25}, "student_turns": 4}
    cases = [
        ({"need_met": "know_why"}, True, 2), ({"need_met": "worry"}, False, None),
        ({"need_partly": "pain"}, True, 5), ({"need_partly": "know_why"}, True, 2), ({"need_partly": "worry"}, False, None),
        ({"cue_followed": "any"}, True, 5), ({"cue_followed": "worry"}, False, None),
        ({"cues_missed_max": 0}, False, None), ({"cues_missed_max": 1}, True, None),
        ({"cues_missed_max": {"need": "worry", "max": 0}}, True, None),
        ({"labels_any": ["jargon"]}, True, 2), ({"labels_any": ["dismissive"]}, False, None),
        ({"labels_none": ["dismissive"]}, True, None), ({"labels_none": ["jargon"]}, False, None),
        ({"labels_too_early_any": ["motivated_small_step"]}, True, 3), ({"labels_too_early_any": ["jargon"]}, False, None),
        ({"worry_discovered": True}, True, 3), ({"worry_helped": True}, False, None),
        # trust and tension: the evidence is the turn with the biggest change (turn 5: trust +8, tension -10)
        ({"trust_end_gte": 44}, True, 5), ({"trust_end_gte": 45}, False, None), ({"trust_gain_gte": 19}, True, 5),
        ({"tension_end_lte": 50}, True, 5), ({"tension_drop_gte": 21}, False, None),
        ({"student_turns_gte": 4}, True, None), ({"student_turns_gte": 5}, False, None),
        ({"need_met": "know_why", "cue_followed": "any"}, True, 5),
    ]
    for cond, want, turn in cases:
        ok, got_turn, _ = check_condition(cond, ctx)
        check(ok == want and (not want or got_turn == turn), f"condition {cond}: {want}, turn {turn} ({ok}, {got_turn})")

    item = {"id": 3, "criterion": "Honest", "feedback": {"0": "nl0", "1": "nl1", "2": "nl2"},
            "feedback_en": {"0": "en0", "1": "en1", "2": "en2"}, "better_phrase": "bp",
            "levels": [{"score": 2, "if": {"need_met": "know_why"}}, {"score": 0}],
            "caps": [{"if": {"labels_any": ["jargon"]}, "max": 1, "feedback_en": "jargon text"}]}
    out = score_level_item(item, ctx)
    check(out["score"] == 1 and out["feedback_en"] == "jargon text" and out["evidence_turn"] == 2,
          f"a cap lowers the score and gives its text ({out['score']}, {out['feedback_en']!r})")
    item["caps"] = []
    out = score_level_item(item, ctx)
    check(out["score"] == 2 and out["feedback_en"] == "en2", "without the cap: level 2 with the item's text")


def old_format_checks(eng: Engine, llm: FakeLlm) -> None:
    """An item with the old "scoring" rules is scored exactly as before (angry_daughter has no levels)."""
    s, _ = eng.start_session("angry_daughter")
    for text, labels in [("Hello, I'm the nurse.", ["introduced_self"]), ("I understand you're upset.", ["named_emotion"])]:
        llm.next_labels = labels
        eng.run_turn(s, text)
    d = run_debrief(llm, s)
    log = build_log(s)
    phases = [p["id"] for p in s.scenario.phases]
    op = s.scenario.data["opening"]
    old = [score_item(r, log, phases, op["anger"], op) for r in s.scenario.data["rubric"]]
    check([(i["id"], i["score"], i["why"]) for i in d["items"]] == [(i["id"], i["score"], i["why"]) for i in old]
          and "feedback_points" not in d, "angry_daughter: old scoring path, no feedback points")


def fixture_session(eng: Engine, llm: FakeLlm):
    fx = json.load(open(FIXTURE, encoding="utf-8"))
    s, _ = eng.start_session("disappointed_patient", day=fx["day"]["id"])
    s.turns = fx["turns"]
    s.worry_discovered, s.worry_told, s.ended = fx["worry_discovered"], fx["worry_told"], fx["end_reason"]
    s.needs = needs.replay(s.scenario, s.turns, fx["opening"], fx["worry_discovered"])
    return s


def good_dog_day(eng: Engine, llm: FakeLlm):
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    script = [
        ("I can see you're really sad today.", ["named_emotion"], "It's just heavy. I keep thinking about home."),
        ("What do you keep thinking about at home?", ["asked_open_question"], "My dog Max is alone at home."),
        ("Who's Max? Shall I call your neighbour so someone feeds Max today?", ["helped_with_worry"],
         "Thank you. Why do I still have to stay here?"),
        ("You have to stay because the infection around your knee still needs the antibiotics through the drip.",
         ["explained_why_staying"], "I see. But I can only lie here."),
        ("Shall I help you sit up a little and get you something to drink?", ["motivated_small_step"], "Yes, please."),
    ]
    for text, labels, reply in script:
        llm.next_labels, llm.replies = labels, [reply]
        eng.run_turn(s, text)
    return s


def rubric_checks(eng: Engine, llm: FakeLlm) -> None:
    """The new rubric of the disappointed patient (requirements "No points without doing it", "Scores follow the day")."""
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+dog+baker+lying")
    llm.next_labels = []
    eng.run_turn(s, "Okay.")
    s.ended = "stopped"
    d = run_debrief(llm, s)
    check(d["total_score"] == 0 and d["max_score"] == 18, f"silence: 0 / 18 ({d['total_score']} / {d['max_score']}, "
                                                          f"{[(i['id'], i['score']) for i in d['items'] if i['score']]})")
    check(not any(p["role"] == "praise" for p in d["feedback_points"]), "silence: no praise point")
    NOTES.extend(p["note_en"] for p in d["feedback_points"])

    d = run_debrief(llm, fixture_session(eng, llm))
    items = {i["id"]: i for i in d["items"]}
    check(items[1]["score"] == 1 and items[5]["score"] <= 1 and items[7]["score"] <= 1 and d["total_score"] < 18,
          f"2026-12-08 dog day: feeling 1, help {items[5]['score']}, hints {items[7]['score']}, total {d['total_score']} "
          "(was 18 with the old rubric)")
    improve = next((p for p in d["feedback_points"] if p["role"] == "improve"), None)
    check(improve is not None and improve["kind"] == "missed_cue" and improve["need"] == "worry" and improve["turn"] == 4
          and "Max" in improve["better_phrase"] and "In turn 3 he said" in improve["text_en"] and "Max" in improve["text_en"],
          f"dog day: the point to improve is the missed Max hint in turn 4 ({improve})")
    check(len(improve["note_en"].split()) <= 8 and improve["note_en"], f"its note is short ({improve['note_en']!r})")
    NOTES.extend(p["note_en"] for p in d["feedback_points"])

    s = good_dog_day(eng, llm)
    d = run_debrief(llm, s)
    check(d["total_score"] == 18, f"a good dog-day conversation (asks about Max, arranges help): 18 / 18 "
                                  f"({[(i['id'], i['score']) for i in d['items'] if i['score'] < 2]})")
    praise = [p for p in d["feedback_points"] if p["role"] == "praise"]
    check(len(praise) == 1 and praise[0]["turn"] == 3 and "Max" in praise[0]["text_en"],
          f"praise goes to the help for Max, with its turn ({praise})")
    NOTES.extend(p["note_en"] for p in d["feedback_points"])


def point_checks(eng: Engine, llm: FakeLlm) -> None:
    """Feedback points: a wrong feeling names both feelings and a clue; at most three with a critical error."""
    s, _ = eng.start_session("disappointed_patient", day="afraid+fine+birthday+baker+lying")
    llm.next_labels = ["named_emotion"]
    eng.run_turn(s, "I can see you're really sad today.")
    s.ended = "stopped"
    d = run_debrief(llm, s)
    improve = next((p for p in d["feedback_points"] if p["role"] == "improve"), {})
    text = improve.get("text_en", "")
    check(improve.get("kind") == "wrong_feeling" and "sad" in text and "afraid" in text and "call bell" in text
          and improve.get("turn") == 1 and "worried" in improve.get("better_phrase", ""),
          f"sad named on an afraid day: both feelings and the night clue ({text!r})")
    NOTES.extend(p["note_en"] for p in d["feedback_points"])

    s, _ = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying")
    llm.next_labels = ["named_emotion"]
    eng.run_turn(s, "I can see you're really sad today.")
    llm.next_labels = ["false_discharge_promise"]
    eng.run_turn(s, "I'll ask the doctor to discharge you early so you can go to the party.")
    d = run_debrief(llm, s)
    roles = [p["role"] for p in d["feedback_points"]]
    check(roles[0] == "critical" and len(roles) <= 3 and roles.count("critical") == 1
          and all(p["item_id"] != 2 for p in d["feedback_points"][1:] if p["role"] == "improve"),
          f"critical error first, at most three points ({roles})")
    check(roles == ["critical", "improve", "praise"] and d["feedback_points"][2]["turn"] == 1,
          f"after the critical point: one to improve and the praise for turn 1 ({roles})")
    NOTES.extend(p["note_en"] for p in d["feedback_points"])

    # live run 2026-12-12: he never hinted at the dog, but complained about his knee and the student asked about a
    # birthday. The point must be the missed pain hint (a real quote), not "He hinted about home" (not true).
    s, _ = eng.start_session("disappointed_patient", day="afraid+high_pain+dog+dock_worker+lying")
    for text, labels, reply in [
        ("Hello, I'm Sam, your nurse today.", ["introduced_self"], "Sam... is that it?"),
        ("How are you feeling this morning?", [], "My knee throbs like hell. Something is wrong."),
        ("What is it about the birthday that matters most to you?", ["asked_open_question"],
         "I don't know what birthday... but I feel useless lying here all day."),
    ]:
        llm.next_labels, llm.replies = labels, [reply]
        eng.run_turn(s, text)
    s.ended = "stopped"
    d = run_debrief(llm, s)
    improve = next((p for p in d["feedback_points"] if p["role"] == "improve"), {})
    check(improve.get("kind") == "missed_cue" and improve.get("need") == "pain" and improve.get("turn") == 3
          and "throbs" in improve.get("text_en", ""), f"no worry hint: the missed pain hint in turn 3 ({improve})")
    check(not any("hinted about home" in p["text_en"] for p in d["feedback_points"]),
          "no point claims a hint he never gave")
    s.needs["pain"]["missed"] = []  # without the pain hint: the honest text about the worry
    s.needs["feel_heard"]["missed"] = []
    d = run_debrief(llm, s)
    improve = next((p for p in d["feedback_points"] if p["role"] == "improve"), {})
    check(improve.get("need") == "worry_unseen" and "never found out" in improve.get("text_en", "")
          and improve.get("turn") == 0 and improve.get("item_id") == 5,
          f"a worry he never hinted at: 'you never found out', turn 0, item 5 ({improve})")
    check(all(isinstance(p["turn"], int) and isinstance(p["item_id"], int) for p in d["feedback_points"]),
          "turn and item_id are numbers (0 = none), never null (Unity's JsonUtility)")
    NOTES.extend(p["note_en"] for p in d["feedback_points"])


def note_checks(eng: Engine) -> None:
    """Every sticky note has at most eight words: in the points seen above and everywhere in the data."""
    base = eng.scenario("disappointed_patient")
    data = base.raw
    all_notes = list(NOTES) + list(data["debrief"]["notes_en"].values())
    all_notes += [n["note_en"] for n in data["needs"]]
    all_notes += [v["need"]["note_en"] for v in data["days"]["worries"].values()]
    all_notes += [n["note_en"] for b in data["days"]["bodies"].values() for n in b.get("needs", [])]
    all_notes += [t for r in data["rubric"] for t in r.get("note_en", {}).values()]
    long = [n for n in all_notes if len(re.findall(r"[A-Za-z']+", n)) > 8 or not n.strip()]
    check(not long, f"every note_en has 1 to 8 words ({len(all_notes)} notes; too long or empty: {long})")


def main() -> None:
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    eng.vary = False
    condition_checks()
    old_format_checks(eng, llm)
    rubric_checks(eng, llm)
    point_checks(eng, llm)
    note_checks(eng)
    print("\nALL PASSED" if not FAILED else f"\n{len(FAILED)} FAILED")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
