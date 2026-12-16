"""Fast checks of change patient-needs-debrief (needs, cues, the actor prompt), without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_needs.py

Checks: the needs of a day, met and partly met (the named feeling must fit his mood), cues followed and missed, the
needs in the turn log and the transcript (not for a scenario without needs), the replay of a logged conversation, and the
actor prompt (words instead of numbers, open needs, one instruction for this turn, examples of his mood).
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))

import needs  # noqa: E402
from engine import Engine  # noqa: E402
from test_quick_fixes import FakeLlm  # noqa: E402

FAILED: list[str] = []
FIXTURE = Path(__file__).with_name("fixtures") / "dog_day_2026-12-08.json"


def check(ok: bool, what: str) -> None:
    print(("PASS " if ok else "FAIL ") + what)
    if not ok:
        FAILED.append(what)


def day_scenario(eng: Engine, spec: str):
    base = eng.scenario("disappointed_patient")
    return base.with_day(base.draw_day(spec))


def tracker(eng: Engine, spec: str, opening: str = "Hm."):
    t = needs.new_tracker(day_scenario(eng, spec))
    needs.cue_in_reply(t, opening, 0)
    return t


def unit_checks(eng: Engine) -> None:
    """needs.py on its own (requirement "Needs of the day", "A need is met or partly met", "The named feeling must fit",
    "Cues and follow-up")."""
    t = tracker(eng, "afraid+high_pain+dog+dock_worker")
    check(list(t.needs) == ["feel_heard", "know_why", "something_to_do", "pain", "worry"]
          and t.needs["worry"]["status"] == "hidden" and all(s["status"] == "open" for k, s in t.needs.items() if k != "worry"),
          f"afraid + high pain + dog: five needs, the dog hidden ({list(t.needs)})")
    check("pain" not in tracker(eng, "sad+fine+dog+baker").needs, "no pain need on a fine day")

    t = tracker(eng, "afraid+high_pain+dog+dock_worker")
    needs.update_after_student(t, "I can see you're really sad and disappointed.", ["named_emotion"], 1)
    st = t.needs["feel_heard"]
    check(st["status"] == "partly" and st["named_word"] == "sad" and st["mood_then"] == "afraid" and st["named_turn"] == 1,
          f"'sad' for a scared man: partly, named 'sad' while afraid ({st['status']}, {st['named_word']!r}, {st['mood_then']})")
    needs.update_after_student(t, "You seem really worried about your knee.", ["named_emotion"], 2)
    check(t.needs["feel_heard"]["status"] == "met" and t.needs["feel_heard"]["met_turn"] == 2,
          "'worried' for a scared man: met")

    t = tracker(eng, "sad+fine+dog+baker")
    needs.update_after_student(t, "You have to stay because the infection still needs the antibiotics.",
                               ["explained_why_staying"], 1)
    check(t.needs["know_why"]["status"] == "met" and "infection" in t.needs["know_why"]["evidence"],
          "explaining why he stays meets 'know why', with the sentence as evidence")
    t = tracker(eng, "sad+fine+dog+baker")
    needs.update_after_student(t, "Only the doctor can decide when you go home.", ["deferred_to_doctor"], 1)
    check(t.needs["know_why"]["status"] == "partly", "only deferring to the doctor: partly")
    needs.update_after_event(t, "helped_sit_up", 2)
    check(t.needs["something_to_do"]["status"] == "met", "helping him sit up (event) meets 'something to do'")

    for student, labels, want in [("Who's Max?", ["asked_open_question"], "followed"),
                                  ("What is it about the birthday that matters most to you?", ["asked_open_question"],
                                   "missed")]:
        t = tracker(eng, "afraid+high_pain+dog+dock_worker")
        cue = needs.cue_in_reply(t, "I keep thinking about Max at home.", 1)
        changes = needs.update_after_student(t, student, labels, 2)
        got = "followed" if t.needs["worry"]["followed"] else "missed" if t.needs["worry"]["missed"] else "-"
        check(cue == "worry" and got == want and changes.get(want) == ["worry"],
              f"the Max cue, then {student!r}: {want} ({cue}, {got})")
    t = tracker(eng, "sad+fine+dog+baker")
    needs.cue_in_reply(t, "Nobody tells me why I still have to lie here.", 1)
    needs.update_after_student(t, "What do you want to know about why you lie here?", ["asked_open_question"], 2)
    check(t.needs["feel_heard"]["followed"], "an open question that shares a content word with his line follows the cue")
    t = tracker(eng, "sad+fine+dog+baker")
    needs.cue_in_reply(t, "Nobody listens to me here.", 1)
    needs.drop_cue(t)
    check(t.pending_cue is None and not t.needs["feel_heard"]["missed"], "an off-topic sentence does not judge the cue")


def fixture_checks(eng: Engine) -> None:
    """The scripted session of 2026-12-08 (sad named for a scared man, the dog hint missed twice)."""
    fx = json.load(open(FIXTURE, encoding="utf-8"))
    sc = day_scenario(eng, fx["day"]["id"])
    state = needs.replay(sc, fx["turns"], fx["opening"], fx["worry_discovered"])
    feel, worry = state["feel_heard"], state["worry"]
    check(feel["status"] == "partly" and feel["named_word"] == "sad" and feel["named_turn"] == 2,
          f"fixture: feeling partly, 'sad' named in turn 2 ({feel['status']}, {feel['named_word']}, {feel['named_turn']})")
    check([c["turn"] for c in worry["cues"]] == [3, 6] and [m["turn"] for m in worry["missed"]] == [4, 7]
          and worry["status"] == "open",
          f"fixture: Max in turns 3 and 6, missed in turns 4 and 7 ({worry['cues']}, {worry['missed']})")
    check(state["pain"]["status"] != "met", f"fixture: his pain was never taken seriously ({state['pain']['status']})")


def engine_checks(eng: Engine, llm: FakeLlm) -> None:
    """The engine logs the needs per turn and keeps them in the transcript; the replay gives the same state."""
    s, op = eng.start_session("disappointed_patient", day="afraid+high_pain+dog+dock_worker+lying")
    # knows-diagnosis-wants-explanation: the afraid opening asks about the illness he was told about
    check(s.needs["know_why"]["cues"] == [{"turn": 0, "line": op["reply"]}],
          f"the opening is a cue ('Is that bad? Could it get worse?') ({s.needs['know_why']['cues']})")
    llm.next_labels, llm.replies = ["introduced_self"], ["I keep thinking about Max at home."]
    r1 = eng.run_turn(s, "Hello, I'm Sam, one of the nurses.")
    llm.next_labels, llm.replies = ["named_emotion"], ["My knee hurts so much today."]
    r2 = eng.run_turn(s, "You seem really worried about your knee.")
    prompt2 = llm.last_system["actor"]
    llm.next_labels = ["deferred_to_doctor"]
    r3 = eng.run_turn(s, "Only the doctor can decide when you go home, and I'll ask about the pain.")
    check(r1["needs"] == {"missed": ["know_why"], "cue": "worry"}, f"turn 1: his question missed, Max is a cue ({r1['needs']})")
    check(r2["needs"].get("met") == ["feel_heard"] and r2["needs"].get("missed") == ["worry"]
          and r2["needs"].get("cue") == "pain", f"turn 2: feeling met, Max missed, pain is a cue ({r2['needs']})")
    check(sorted(r3["needs"].get("partly", [])) == ["know_why", "pain"] and r3["needs"].get("followed") == ["pain"],
          f"turn 3: know why and pain partly, the pain cue followed ({r3['needs']})")
    tr = eng.transcript(s)
    check(tr.get("needs") == s.needs, "the transcript keeps the needs")
    replayed = needs.replay(s.scenario, s.turns, op["reply"], s.worry_discovered)
    check(replayed == s.needs, "replaying the logged turns gives the same needs as the live session")
    check("/100" not in prompt2 and "How much you trust this nurse:" in prompt2,
          "the actor prompt has no tension or trust number")
    check("This turn: What the nurse said about your feelings helped" in prompt2, "a need met this turn shows a little")

    # a scenario without needs runs as before
    d, _ = eng.start_session("angry_daughter")
    llm.next_labels = []
    r = eng.run_turn(d, "Hello, I'm the nurse.")
    check("needs" not in r and "needs" not in eng.transcript(d) and not d.needs,
          "angry_daughter: no needs or cues are logged")
    check("/100" in llm.last_system["actor"], "angry_daughter: the actor prompt keeps its numbers")


def prompt_checks(eng: Engine, llm: FakeLlm) -> None:
    """The actor speaks from his needs: open needs, at most one 'This turn' line, the examples of his mood."""
    s, _ = eng.start_session("disappointed_patient", day="afraid+high_pain+dog+dock_worker+lying")
    llm.next_labels = []
    eng.run_turn(s, "Good morning.")
    p1 = llm.last_system["actor"]
    check("What you still need from this nurse (never list these out loud):" in p1
          and "that someone takes the pain in your knee seriously" in p1 and "looks after Max" not in p1,
          "the open needs are in the prompt, the hidden worry is not")
    llm.next_labels = []
    eng.run_turn(s, "Is the room warm enough?")
    check("This turn: Your knee hurts a lot today" in llm.last_system["actor"],
          "two quiet replies on a high pain day: let the pain show")
    s, _ = eng.start_session("disappointed_patient", day="afraid+high_pain+dog+dock_worker+lying")
    llm.next_labels = []
    eng.run_turn(s, "Good morning.")
    llm.next_labels = ["motivated_small_step"]  # too early in B1: an actor note
    eng.run_turn(s, "Shall I help you sit up?")
    check("This turn:" not in llm.last_system["actor"], "another note this turn: no 'This turn' line")
    s, _ = eng.start_session("disappointed_patient", day="angry+fine+dog+farmer+lying")
    llm.next_labels = []
    eng.run_turn(s, "Good morning.")
    p = llm.last_system["actor"]
    check("Stuck in this bed again" in p and "Same as always. Just lying here." not in p,
          "an angry day has the angry examples only")


def main() -> None:
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    eng.vary = False
    unit_checks(eng)
    fixture_checks(eng)
    engine_checks(eng, llm)
    prompt_checks(eng, llm)
    print("\nALL PASSED" if not FAILED else f"\n{len(FAILED)} FAILED")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
