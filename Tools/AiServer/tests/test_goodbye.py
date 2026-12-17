"""Checks of change goodbye-ends-the-talk (roadmap 41 and 39), without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_goodbye.py

Saying yes to a small step no longer ends the talk (the action used to never happen); the nurse's goodbye does:
resolved when every need on the checklist is met, otherwise goodbye. The Goal page gets a checklist of his needs.
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from debrief import run_debrief  # noqa: E402
from engine import Engine, checklist_of, is_goodbye  # noqa: E402
from test_quick_fixes import FakeLlm, check, FAILED  # noqa: E402

DAY = "sad+fine+birthday+baker+lying"


def settled_session(eng: Engine, llm: FakeLlm):
    """A session one sentence before END: in B3 with enough trust; the small step takes him to END."""
    s, _ = eng.start_session("disappointed_patient", day=DAY, nurse_name="Sam")
    llm.next_labels = ["introduced_self"]
    eng.run_turn(s, "Hello, I'm Sam, one of the nurses.")
    s.phase, s.phase_turns, s.anger, s.trust = "B3_considering", 3, 30, 70
    llm.next_labels = ["motivated_small_step"]
    llm.replies = ["Yes. Maybe if you help me."]
    r = eng.run_turn(s, "Shall I help you sit up a little?")
    return s, r


def detection_checks(eng: Engine) -> None:
    sc = eng.scenario("disappointed_patient")
    for text in ["Goodbye.", "Bye.", "Take care, I'll come back this afternoon. Goodbye.",
                 "I'll come back later to see how you are.", "See you later, Mr. X."]:
        check(bool(is_goodbye(sc, text)), f"goodbye: {text!r}")
    for text in ["I'll be right back with your water.", "Hello, I'm Sam.", "I can see you're really sad today.",
                 "I'll take care of it.", "Give me a moment, I'll come back with the tablet.", ""]:
        check(not is_goodbye(sc, text), f"not a goodbye: {text!r}")
    check(not is_goodbye(eng.scenario("angry_daughter"), "Goodbye."), "a scenario without end_on_goodbye: never")


def checklist_checks(eng: Engine) -> None:
    meta = eng.meta_for("disappointed_patient", "afraid+high_pain+losing_leg")
    items = meta["checklist"]["items"]
    texts = [i["text"] for i in items]
    check(items[-1] == {"id": "goodbye", "text": "Say goodbye"}, "the last line is Say goodbye")
    check(texts[-2] == "Ask about what he hints at" and items[-2]["id"] == "worry",
          f"the hidden worry is on the list without telling it ({texts})")
    check(not any(w in " ".join(texts).lower() for w in ("brother", "leg", "lose", "amputat")),
          "no word of the worry on the checklist")
    check("Ask about his pain" in texts and "Name the feeling he shows" in texts, "the day's body need is on it")
    check("1." not in meta["case"]["text"] and "A good talk" not in meta["case"]["text"],
          "the six steps left the Goal page text")
    check(eng.meta_for("angry_daughter")["checklist"]["items"] == [], "a scenario without needs has no checklist")


def end_checks(eng: Engine, llm: FakeLlm) -> None:
    s, r = settled_session(eng, llm)
    check(s.phase == "END" and s.settled_turn is not None and not s.ended and not r["ended"],
          f"yes to sitting up: END, settled, the talk goes on ({s.phase}, {s.ended})")
    ev = eng.apply_event(s, "helped_sit_up")
    check(ev["reply"] != "" and "something_to_do" in ev["checklist_done"],
          f"the action after it happens; the small step is struck ({ev['checklist_done']})")
    llm.next_labels = ["asked_open_question"]
    r = eng.run_turn(s, "How does that feel?")
    check(not s.ended and "checklist_done" in r, "he still talks after the action")

    # early goodbye: open needs -> "goodbye", the debrief names them
    llm.replies = ["Bye, nurse."]
    r = eng.run_turn(s, "Okay, I'll come back later. Bye.")
    check(s.ended == "goodbye" and r["ended"] == "goodbye" and r["reply"] == "Bye, nurse.",
          f"an early goodbye: he says goodbye, ended goodbye ({s.ended}, {r['notes'][-2:]})")
    check("said_goodbye" in r["labels"] and "goodbye" in r["checklist_done"], "the goodbye is a label and struck")
    check(any("goodbye_note" not in n and "goodbye" in n for n in r["notes"]), "the notes say why it ended")
    d = run_debrief(llm, s)
    check(d["end_reason"] == "goodbye" and any(p.get("kind") == "need_unmet" for p in d.get("feedback_points", [])),
          f"the debrief names an open need ({[p.get('kind') for p in d.get('feedback_points', [])]})")

    # playtest 2026-12-17: goodbye is goodbye: no open needs in his prompt, no "one more thing" in his answer
    s, r = settled_session(eng, llm)
    llm.replies = ["Yeah. Just wanted to try one more thing before the day ends."]
    r = eng.run_turn(s, "Okay, then I will see you another time. Goodbye.")
    actor_prompt = llm.last_system["actor"]
    check("What you still need" not in actor_prompt and "This turn:" not in actor_prompt,
          "the goodbye prompt has no open needs and no cue")
    check(r["reply"] in ("Thank you, nurse. Goodbye.", "Bye.") and s.ended == "goodbye",
          f"a goodbye answer that holds the nurse back becomes a short goodbye ({r['reply']!r})")

    # roadmap 52: he does not end on Neutral; on the goodbye his face shows how the talk went
    s, r = settled_session(eng, llm)
    llm.replies = ["Okay."]
    llm.emotion = "Neutral"
    r = eng.run_turn(s, "That sounds good.")
    check(r["emotion"] == "Happy", f"settled with trust: no Neutral face ({r['emotion']})")
    s.trust = 40
    llm.replies = ["Bye."]
    r = eng.run_turn(s, "Goodbye.")
    check(r["emotion"] == "Worried", f"goodbye with middling trust: Worried ({r['emotion']})")
    llm.emotion = "Sad"

    # all needs met -> resolved
    s, r = settled_session(eng, llm)
    for need_id in (i["id"] for i in checklist_of(s.scenario) if i["id"] != "goodbye"):
        s.needs[need_id]["status"] = "met"
    llm.replies = ["Thank you. Goodbye."]
    r = eng.run_turn(s, "Take care, I'll come back this afternoon. Goodbye.")
    check(s.ended == "resolved", f"goodbye with every need met: resolved ({s.ended})")

    # stepping away for a moment does not end; one-word goodbye works
    s, _ = settled_session(eng, llm)
    eng.run_turn(s, "I'll be right back with your water.")
    check(not s.ended, "'I'll be right back with your water' does not end the talk")
    llm.next_off_topic = True  # the model may think "Goodbye." is off topic
    r = eng.run_turn(s, "Goodbye.")
    check(s.ended in ("goodbye", "resolved") and not r["off_topic"], "a plain 'Goodbye.' ends it, never off topic")

    # another scenario still ends at its END phase
    s, _ = eng.start_session("angry_daughter")
    check(not s.scenario.data.get("end_on_goodbye"), "angry_daughter keeps its old ending")


def main() -> None:
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    detection_checks(eng)
    checklist_checks(eng)
    end_checks(eng, llm)
    print(f"\n{'ALL PASSED' if not FAILED else f'{len(FAILED)} FAILED'}")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
