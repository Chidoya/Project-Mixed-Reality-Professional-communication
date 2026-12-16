"""Checks of change electric-beds-actions-in-order, server side (roadmap 34), without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_actions_in_order.py

Session 53c5 (playtest 2026-12-14): after the drink and after sitting up he asked for water again (twice), and on "Yes,
I will give you water" he said "Thank you. I can see more of the room now." (the reaction of sitting up). The server
now knows his posture in bed and the actions already done.
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from engine import Engine  # noqa: E402
from test_quick_fixes import FakeLlm, check, FAILED  # noqa: E402

DAY = "angry+bad_night+birthday+teacher+lying"


class AcceptingLlm(FakeLlm):
    """The fake actor that says yes (accepts: true) to every offer."""

    def chat_json(self, system, messages, schema, role="actor"):
        out = super().chat_json(system, messages, schema, role)
        if role == "actor":
            out["accepts"] = True
        return out


def main() -> None:
    llm = AcceptingLlm()
    eng = Engine(llm, HERE / "scenarios")
    s, _ = eng.start_session("disappointed_patient", day=DAY, nurse_name="Sam")
    s.interruptions_plan = []
    check(s.posture == "lying" and s.done_actions == [], f"a lying start: flat, nothing done ({s.posture})")
    eng.run_turn(s, "Good morning, I'm Sam.")
    check("lying flat in your bed" in llm.last_system["actor"], "the prompt says he lies flat")

    # 53c5 turn 10 + 29/30: a drink, then he asks for water again
    eng.apply_event(s, "gave_water")
    check(s.done_actions == ["give_water"], f"the drink is done ({s.done_actions})")
    llm.replies = ["I'm thirsty. Sam, could I have some water please?", "I'm thirsty. Could I have some water please?"]
    r = eng.run_turn(s, "You're welcome. Can I offer you some food?")
    check("water" not in r["reply"].lower(), f"he does not ask for water again ({r['reply']!r})")
    check(any("asks again for give water" in n for n in r["notes"]), "the reply was rejected for asking again")
    check("Already done at your bed: you had a drink of water" in llm.last_system["actor"], "the prompt says it was done")

    # 53c5 turn 30: water offered after the drink is answered as done, not accepted
    r = eng.run_turn(s, "Shall I give you some more water?")
    check("you just had a drink a moment ago" in llm.last_system["actor"], "the offer prompt says he just had a drink")
    check(not r.get("accepts") and any("already done" in n for n in r["notes"]), f"not accepted ({r.get('accepts')})")

    # 53c5 turn 28 + 31: the reaction of sitting up is not said again later
    said = eng.apply_event(s, "helped_sit_up")["reply"]  # e.g. "Thank you. I can see more of the room now."
    check(s.posture == "sitting", f"sitting up after helped_sit_up ({s.posture})")
    llm.replies = [said, said]
    r = eng.run_turn(s, "Yes, I will give you water.")
    check(r["reply"] != said, f"no copied reaction line ({r['reply']!r}, the reaction was {said!r})")
    check(any("copies the reaction to an action" in n for n in r["notes"]), "rejected as a copied reaction")
    r = eng.run_turn(s, "Shall I help you sit up a bit?")
    check("you are already sitting up" in llm.last_system["actor"] and not r.get("accepts"), "sit up offered while sitting")

    # lowered flat again: sitting up can be offered again
    eng.apply_event(s, "bed_lowered")
    check(s.posture == "lying" and "sit_up" not in s.done_actions, f"flat again ({s.posture}, {s.done_actions})")

    # raised without asking: costs trust, he sits up
    s2, _ = eng.start_session("disappointed_patient", day=DAY, nurse_name="Sam")
    trust = s2.trust
    r = eng.apply_event(s2, "bed_raised_unasked")
    check(s2.trust < trust and s2.posture == "sitting" and r["reply"], f"unasked: trust {trust}->{s2.trust}, {r['reply']!r}")
    r = eng.apply_event(s2, "water_while_lying")
    check(r["after"]["trust"] == r["before"]["trust"] and "give_water" not in s2.done_actions,
          "water while lying: no effect, the drink is not done")

    # getting_up start: on the edge until the nurse gets him back into bed
    s3, _ = eng.start_session("disappointed_patient", day="angry+bad_night+birthday+teacher+getting_up", nurse_name="Sam")
    check(s3.posture == "edge", f"getting_up starts on the edge ({s3.posture})")
    llm.next_labels = ["kept_him_safe"]
    eng.run_turn(s3, "Please stay in bed for now, let me help you lie back safely.")
    check(s3.posture == "lying", f"kept him safe: lying ({s3.posture})")
    check("posture" in eng.transcript(s3) and "done_actions" in eng.transcript(s3), "posture and done actions saved")

    # a scenario without rules.bed is unchanged
    s4, _ = eng.start_session("angry_daughter")
    eng.run_turn(s4, "Hello.")
    check("Right now you are" not in llm.last_system["actor"], "no bed line for a scenario without a bed")

    print(f"\n{'ALL PASSED' if not FAILED else f'{len(FAILED)} FAILED'}")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
