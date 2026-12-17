"""Checks of change phone-on-nightstand, server side (roadmap 50), without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_patient_phone.py

Session 2e518ebc4543 (playtest 2026-12-17): he wanted to call his granddaughter, asked for his phone and then "the
iPad", and "Do you want me to set up a call for you?" unlocked nothing. The video call is now done with his phone, the
offer is recognised without the word "video", no prompt speaks of a tablet, and handing him his ringing phone answers it.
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

DAY = "sad+fine+birthday+baker+lying"


def main() -> None:
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    sc = eng.scenario("disappointed_patient")

    # Offers without "video" (2e518ebc4543 turn 15/16), and sentences that are no call offer.
    for text in ["Do you want me to set up a call for you?", "Shall I call her for you?",
                 "We can call your granddaughter.", "Do you want your phone?", "I can ring her on my phone.",
                 "Shall we do a video call with Emma?"]:
        check(Engine.offered_action(sc, text) == "video_call", f"a call offer: {text!r}")
    for text in ["I'll call the doctor.", "Call me Sam.", "Shall I help you sit up?"]:
        check(Engine.offered_action(sc, text) != "video_call", f"no call offer: {text!r}")
    check(Engine.agreed_action(sc, "Yes, of course.", "I just need to make a call.") == "video_call",
          "agreeing to his own wish to make a call counts as the offer")

    # No prompt text speaks of a tablet (the rubric's word list may: it only widens what counts as a means).
    data = json.loads((HERE / "scenarios" / "disappointed_patient.json").read_text(encoding="utf-8"))
    prompts = json.dumps({"actions": data["actions"], "events": data["events"],
                          "interruptions": data.get("interruptions", {})}).lower()
    check("tablet" not in prompts and "ipad" not in prompts, "actions, events and interruptions never mention a tablet")
    check("phone" in data["actions"]["video_call"]["offer_text"], "the video call is offered on his phone")

    # Handing him his ringing phone answers it: handled once, its handled_effect.
    s, _ = eng.start_session("disappointed_patient", day=DAY, nurse_name="Sam")
    eng.plan_extras(s, interruptions=[{"id": "phone_ring", "turn": 1}], request=None)
    r = eng.run_turn(s, "Good morning, I'm Sam.")
    check(r.get("interruption", {}).get("id") == "phone_ring", "his phone rings in turn 1")
    before = (s.anger, s.trust)
    ev = eng.apply_event(s, "answered_phone")
    eff = data["interruptions"]["phone_ring"]["handled_effect"]
    check(s.interruptions[0]["handled"] is True and s.pending_interruption is None, "the ring counts as handled")
    check(s.trust == before[1] + eff["trust"], f"its handled effect counts ({before} -> {(s.anger, s.trust)})")
    check(ev["reply"] in data["events"]["answered_phone"]["reactions"], f"he answers it ({ev['reply']!r})")
    r = eng.run_turn(s, "How are you today?")
    check("interruption_handled" not in r, "the next sentence is not judged on the ring any more")
    trust = s.trust
    eng.apply_event(s, "answered_phone")
    check(not any("interruption phone_ring" in n for n in s.turns[-1]["notes"]) and s.trust == trust,
          "handing it again changes nothing more")

    # Late: the words ignored the ring, the phone is handed a turn later.
    s, _ = eng.start_session("disappointed_patient", day=DAY, nurse_name="Sam")
    eng.plan_extras(s, interruptions=[{"id": "phone_ring", "turn": 1}], request=None)
    eng.run_turn(s, "Good morning, I'm Sam.")
    eng.run_turn(s, "How did you sleep?")
    check(s.interruptions[0]["handled"] is False, "the words ignored the ring")
    eng.apply_event(s, "answered_phone")
    check(s.interruptions[0]["handled"] is True and any("(late)" in n for n in s.turns[-1]["notes"]),
          "handing the phone later still counts (late)")

    # Answered in words first: the event changes nothing more.
    s, _ = eng.start_session("disappointed_patient", day=DAY, nurse_name="Sam")
    eng.plan_extras(s, interruptions=[{"id": "phone_ring", "turn": 1}], request=None)
    eng.run_turn(s, "Good morning, I'm Sam.")
    eng.run_turn(s, "Go ahead, take the call.")
    check(s.interruptions[0]["handled"] is True, "answered in words")
    trust = s.trust
    eng.apply_event(s, "answered_phone")
    check(s.trust == trust, "no double effect when the words already answered it")

    print("\nALL PASSED" if not FAILED else f"\n{len(FAILED)} FAILED")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
