"""Replays Liam's playtest of 2026-12-13 (angry day, the dog Max as hidden worry) without Ollama: the student's
sentences with the labels the classifier gave them then.

    .venv\\Scripts\\python tests\\test_playtest_2026_12_13.py

In the playtest he stayed in B1_withdrawn for all 23 turns (the student never named his emotion), trust got stuck at 37,
Max never came up although the student asked about his house, and he answered "You jumped to Max before I was heard".
Checks: listening well also opens B1 (or_condition), asking about his house opens the worry, helping with Max is not
too early once he told it, trust moves in the second half, and the gate still holds for a nurse who only offers help.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from engine import Engine  # noqa: E402
from test_quick_fixes import FakeLlm, check, FAILED  # noqa: E402

FIXTURE = Path(__file__).with_name("fixtures") / "playtest_2026-12-13_dog_angry.json"


def replay(eng: Engine, llm: FakeLlm, data: dict):
    s, _ = eng.start_session("disappointed_patient", nurse_name="Liam", day=data["day"])
    s.variation = data["variation"]
    s.interruptions_plan = []  # the replay is about the state, not the phone or the pain peak
    results = []
    for t in data["turns"]:
        if s.ended:
            break
        if t.get("event"):
            results.append((t, eng.apply_event(s, t["event"]), s.trust, s.phase))
            continue
        llm.next_labels = list(t["labels"])
        llm.next_off_topic, llm.next_unsafe = t["off_topic"], t["unsafe"]
        results.append((t, eng.run_turn(s, t["student_text"]), s.trust, s.phase))
    return s, results


def main() -> None:
    data = json.loads(FIXTURE.read_text(encoding="utf-8"))
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    s, results = replay(eng, llm, data)
    notes = {t["turn"]: r.get("notes", []) for t, r, _, _ in results}
    phases = {t["turn"]: phase for t, _, _, phase in results}
    trust = {t["turn"]: tr for t, _, tr, _ in results}

    left_b1 = next((n for n, p in phases.items() if p != "B1_withdrawn"), None)
    check(left_b1 is not None and left_b1 <= 15, f"he opens up (leaves B1) by turn 15 without a named emotion ({left_b1})")
    check(s.worry_discovered == 8, f"asking about his house (turn 8) opens the worry ({s.worry_discovered})")
    check(any("worry unlocked: the student asked about it" in n for n in notes[8]), "turn 8 notes say why")
    check(not any("helped_with_worry too early" in n for n in notes[9]), "helping with Max (turn 9) is not too early")
    check(trust[9] > trust[8], f"helping with Max raises trust ({trust[8]} -> {trust[9]})")
    later = [trust[n] for n in range(10, 24) if n in trust]
    check(len(set(later)) > 2, f"trust still moves in the second half of the talk, the graph is no flat line ({later})")
    # goodbye-ends-the-talk: END no longer ends the talk; he is settled until the nurse says goodbye
    check(s.settled_turn is not None and not s.ended,
          f"with the same sentences he is settled (END) and the talk goes on ({s.settled_turn}, {s.ended})")
    check(all("before you feel heard" not in n for n in s.actor_notes), "no 'before you feel heard' note for the actor")

    # the gate still holds: only offers of help, never listening, keeps him withdrawn
    llm2 = FakeLlm()
    eng2 = Engine(llm2, HERE / "scenarios")
    g, _ = eng2.start_session("disappointed_patient", day=data["day"])
    for text in ["Hello, I'm Sam.", "Do you want some water?", "Can I get you something?", "Shall I fix your pillow?",
                 "Do you need anything else?"]:
        llm2.next_labels = ["introduced_self"] if text.startswith("Hello") else ["offered_support"]
        eng2.run_turn(g, text)
    check(g.phase == "B1_withdrawn", f"only offering help keeps him in B1 ({g.phase})")
    # asking about his house with very little trust does not open the worry yet
    h, _ = eng2.start_session("disappointed_patient", day=data["day"])
    llm2.next_labels = []
    eng2.run_turn(h, "Is something wrong with your house?")
    check(h.worry_discovered is None, f"at trust {h.trust} asking about the house is not enough yet")

    # a reply with one repeated sentence keeps its new part, without asking the model again
    own = ["I feel sick to my stomach, Liam. Does that mean I'm stuck here until the doctor comes back this evening?"]
    kept = Engine._drop_repeated_sentences("I feel sick to my stomach, Liam. It makes the thought of food worse.", own)
    check(kept == "It makes the thought of food worse.", f"the repeated sentence is dropped ({kept!r})")
    check(Engine._drop_repeated_sentences("I feel sick to my stomach, Liam.", own) == "",
          "a reply that is only a repeat still asks the model again")
    llm3 = FakeLlm()
    eng3 = Engine(llm3, HERE / "scenarios")
    r, _ = eng3.start_session("disappointed_patient", day=data["day"])
    llm3.next_labels, llm3.replies = [], ["Nobody tells me anything here. I keep thinking about home."]
    eng3.run_turn(r, "How are you?")
    llm3.next_labels, llm3.replies = [], ["I keep thinking about home. My stomach turns when I look at food."]
    before = llm3.calls["actor"]
    out = eng3.run_turn(r, "Tell me more.")
    check(llm3.calls["actor"] == before + 1 and out["reply"] == "My stomach turns when I look at food.",
          f"one actor call, repeated part dropped ({llm3.calls['actor'] - before}, {out['reply']!r})")

    # second playtest (session 12b31164524e): "help you upright" and "Of course, I shall help you" after he asked to sit up
    sc = eng3.scenario("disappointed_patient")
    check(Engine.offered_action(sc, "Do you want me to help you upright?") == "sit_up", "'help you upright' offers to sit up")
    check(Engine.agreed_action(sc, "Of course, I shall help you", "The phone is far away. Could I just sit up a bit to reach it?")
          == "sit_up", "agreeing after he asked to sit up counts as the offer")
    check(Engine.agreed_action(sc, "Of course, I shall help you", "Nobody tells me anything.") == "",
          "agreeing to nothing in particular offers nothing")
    check(Engine.agreed_action(sc, "Do you need anything else?", "Could I just sit up a bit?") == "",
          "a question back is no yes")

    # second playtest: the debrief only uses what was said, and sentences he caught
    import debrief
    from types import SimpleNamespace
    turns = [{"turn": 1, "student_text": "How are you?", "reply": "Not good.", "labels": []},
             {"turn": 2, "student_text": "Horse again. Do you want me to call", "reply": "Could you say that again slower?",
              "labels": ["offered_alternative_connection"]},
             {"turn": 3, "student_text": "Shall I hand you the phone?", "reply": "Yes please.",
              "labels": ["offered_alternative_connection", "motivated_small_step"]}]
    log = [{"turn": t["turn"], "labels": t["labels"], "misheard": bool(debrief._ASKED_AGAIN.search(t["reply"]))}
           for t in turns]
    check(debrief.clear_turn(log, 2) == 3, "a sentence he asked to repeat is no evidence: the next one he caught is")
    check(debrief.clear_turn(log, 1) == 1, "a sentence he caught stays the evidence")
    sess = SimpleNamespace(turns=turns)
    names = debrief.unheard_names(sess, sc)
    check(set(names) == {"Emma", "Max", "Anna"}, f"names nobody said are unheard ({sorted(names)})")
    out = debrief.without_unheard_names(sess, sc, {
        "items": [{"feedback_en": "You suggested a video call with Emma.", "feedback": "Een videogesprek met Emma."}],
        "feedback_points": [{"quote": "Emma", "better_phrase": "Shall we call Emma?", "text_en": "Emma's party matters."}],
        "day_review": {"lines_en": ["What worried him was his dog Max, alone at home."]},
        "day": {"persona_rest": ["Missing Emma's party."]}})
    check(out["items"][0]["feedback_en"] == "You suggested a video call with his granddaughter.", out["items"][0]["feedback_en"])
    check(out["items"][0]["feedback"] == "Een videogesprek met zijn kleindochter.", out["items"][0]["feedback"])
    check(out["feedback_points"][0]["better_phrase"] == "Shall we call your granddaughter?", "a better phrase says 'your granddaughter'")
    check(out["feedback_points"][0]["text_en"] == "His granddaughter's party matters.", out["feedback_points"][0]["text_en"])
    check(out["feedback_points"][0]["quote"] == "Emma", "quotes stay as they were said")
    check(out["day_review"]["lines_en"][0] == "What worried him was his dog, alone at home.", out["day_review"]["lines_en"][0])
    check(out["day"]["persona_rest"][0] == "Missing Emma's party.", "his persona stays as it is")
    turns[0]["reply"] = "Emma turns six today."
    check("Emma" not in debrief.unheard_names(sess, sc), "a name he said himself may be used")

    print("ALL PASSED" if not FAILED else f"{len(FAILED)} FAILED")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
