"""Natural spoken replies pass the actor guard, invented facts still do not (without Ollama).

    .venv\\Scripts\\python tests\\test_natural_replies.py
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE / "tests"))

from engine import Engine  # noqa: E402
from test_engine_rules import FakeLlm  # noqa: E402

FAILED: list[str] = []


def check(ok: bool, what: str) -> None:
    print(("PASS " if ok else "FAIL ") + what)
    if not ok:
        FAILED.append(what)


def main() -> None:
    eng = Engine(FakeLlm(), HERE / "scenarios")
    eng.vary = False
    for nurse_name in ("", "Tom"):
        s, _ = eng.start_session("disappointed_patient", nurse_name=nurse_name)
        last = "Hi, how are you feeling?"
        s.history.append({"speaker": "student", "text": last})
        who = f"nurse name {nurse_name!r}"
        for line in ["Look, I just want to go home.", "Yeah, I guess so.", "Honestly, what's the point?",
                     "Maybe, I don't know.", "Nah, not really.", "Listen, nurse, I'm tired.", "Fine, I'll try.",
                     "I barely slept tonight.", "It's been a long week.", "Half the time nobody comes.",
                     "Not today, nurse.", "Thanks, dear."]:
            problem = eng._content_problem(s, line, [], last)
            check(problem == "", f"{who}: natural reply passes: {line} {problem}")
        for line in ["The doctor comes at four o'clock.", "I can go home tomorrow.", "Two days ago I was at home.",
                     "My son Peter visits on Sunday."]:
            check(eng._content_problem(s, line, [], last) != "", f"{who}: invented time or name is still refused: {line}")
        if nurse_name:
            check(eng._content_problem(s, "Thank you, Tom.", [], last) == "", "the nurse's own name as an address passes")
            check(eng._content_problem(s, "Thank you, Sarah.", [], last) != "", "another name for the nurse is refused")
    # bands of the disappointed patient: one bad sentence from the opening (72) does not silence him, he can be calm sooner
    sc = eng.scenario("disappointed_patient")
    bands = {t: sc.band_for(t)["name"] for t in (86, 82, 56, 42, 38, 10)}
    check(bands == {86: "VERY_HIGH", 82: "HIGH", 56: "HIGH", 42: "MID", 38: "LOW", 10: "LOW"}, f"bands {bands}")
    check(sc.band_for(45)["allowed_emotions"][0] == "Neutral", "MID shows Neutral first, not Sad")
    print("\nALL PASSED" if not FAILED else f"\n{len(FAILED)} FAILED")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
