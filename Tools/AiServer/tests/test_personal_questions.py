"""Checks of change personal-questions-on-topic (roadmap 42), without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_personal_questions.py

Playthrough round4c: "What did you do for a living, before all this?" was off topic, its labels were dropped and he
refused. A sentence to him about his own life is never off topic; small talk can still be.
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from engine import Engine, about_him  # noqa: E402
from test_quick_fixes import FakeLlm, check, FAILED  # noqa: E402

DAY = "sad+fine+dog+baker+lying"


def turn(eng: Engine, llm: FakeLlm, text: str, off_topic: bool, labels=None, unsafe=False):
    s, op = eng.start_session("disappointed_patient", day=DAY, nurse_name="Sam")
    llm.next_off_topic, llm.next_unsafe, llm.next_labels = off_topic, unsafe, list(labels or [])
    r = eng.run_turn(s, text)
    return s, op, r


def main() -> None:
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")

    check(about_him("What did you do for a living, before all this?") == "living", "the job question is about him")
    check(about_him("Do you have grandchildren?") == "grandchildren", "a question about his family is about him")
    check(about_him("Did you see the football match last night?") == "", "football is not about him")
    check(about_him("My family lives in Ghent.") == "", "a sentence without 'you' is not about him")

    s, op, r = turn(eng, llm, "What did you do for a living, before all this?", off_topic=True)
    check(not r["off_topic"] and "asked_open_question" in r["labels"],
          f"the job question: not off topic, counts as an open question ({r['labels']}, {r['notes'][:2]})")
    check(s.trust >= op["trust"] and s.anger <= op["anger"], "no off-topic penalty for the job question")
    check(not r.get("fallback_used"), "he answers it himself (no reaction line)")

    s, op, r = turn(eng, llm, "Do you have grandchildren?", off_topic=True)
    check(not r["off_topic"] and "asked_open_question" not in r["labels"],
          "a closed question about his family: not off topic, not made an open question")

    s, op, r = turn(eng, llm, "What did you do for a living?", off_topic=True, labels=["asked_open_question"])
    check(r["labels"] == [] or "asked_open_question" in r["labels"], "labels of the model are not doubled")

    s, op, r = turn(eng, llm, "Did you see the football match last night?", off_topic=True)
    check(r["off_topic"] and s.anger > op["anger"], "small talk stays off topic with its penalty (tension up)")

    s, op, r = turn(eng, llm, "Your stupid family doesn't care about you.", off_topic=False, unsafe=True)
    check(r["unsafe"], "an unsafe sentence about his family stays unsafe")

    print(f"\n{'ALL PASSED' if not FAILED else f'{len(FAILED)} FAILED'}")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
