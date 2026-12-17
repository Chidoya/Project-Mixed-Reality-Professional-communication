"""Checks of change patient-no-repeats (roadmap 33), without Ollama (a fake model answers).

    .venv\\Scripts\\python tests\\test_no_repeats.py

Playtest 2026-12-14: "It feels pointless. Lying here doing nothing makes me feel useless." came back 5 times, because a
second reply that still repeated was kept. Now he never says an earlier line of 4+ words again.
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from engine import REPEAT_THRESHOLD, Engine, _similarity  # noqa: E402
from test_quick_fixes import FakeLlm, check, FAILED  # noqa: E402

POINTLESS = "It feels pointless. Lying here doing nothing makes me feel useless."
ROOM = "Thank you. I can see more of the room now."


def said_before(s, reply: str) -> bool:
    """True when the reply repeats one of his earlier lines (or a sentence of 4+ words of one)."""
    earlier = [h["text"] for h in s.history[:-1] if h["speaker"] == "character"]
    return any(_similarity(reply, line) > REPEAT_THRESHOLD for line in earlier)


def repeat_checks(eng: Engine, llm: FakeLlm) -> None:
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying", nurse_name="Liam")
    llm.replies = [POINTLESS]
    eng.run_turn(s, "Hello, I'm Liam, your nurse today.")
    check(s.history[-1]["text"] == POINTLESS, "first time: he says the line")

    for i in range(4):  # the model keeps giving the same line, first try and retry
        llm.replies = [POINTLESS, POINTLESS]
        r = eng.run_turn(s, f"I see. Tell me more, please ({i}).")
        reply = s.history[-1]["text"]
        check(not said_before(s, reply) and POINTLESS not in reply,
              f"repeat {i + 1}: he says something new ({reply!r}, notes {[n for n in r['notes'] if 'still' in n]})")

    llm.replies = [ROOM]
    eng.run_turn(s, "Shall I help you sit up?")
    check(s.history[-1]["text"] == ROOM, "he thanks for sitting up once")
    llm.replies = [ROOM, ROOM]
    eng.run_turn(s, "I will give you water.")
    check(s.history[-1]["text"] != ROOM, "the sit-up reaction is not said again after 'I will give you water'")

    # one repeated and one new sentence: the new one (4+ words) stays
    llm.replies = [POINTLESS, "I hardly slept at all last night. " + POINTLESS]
    r = eng.run_turn(s, "How did you sleep?")
    check(s.history[-1]["text"] == "I hardly slept at all last night.",
          f"only the new sentence is kept ({s.history[-1]['text']!r})")

    lines = [h["text"] for h in s.history if h["speaker"] == "character"]
    long_lines = [l for l in lines if len(l.split()) >= 4]
    dupes = [l for i, l in enumerate(long_lines) if any(_similarity(l, m) > REPEAT_THRESHOLD for m in long_lines[:i])]
    check(not dupes, f"no line of 4+ words said twice in the whole conversation ({dupes})")


def fallback_checks(eng: Engine) -> None:
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying")
    sc = s.scenario
    lines = sc.data["fallback_lines"]
    said = lines[:-1]
    check(sc.fallback_line(said) == lines[-1], "the fallback is the one line he has not said yet")
    said = list(lines) + lines[1:]  # all said, the first one longest ago
    check(sc.fallback_line(said) == lines[0], "all said: the one said longest ago")
    check(sc.fallback_line() in lines and sc.fallback_line([]) in lines, "without history: any fallback line")


def pause_checks() -> None:
    """playtest 2026-12-17: "Yeah. It's just... I miss her." lost "I miss her." (the "..." counted as a sentence end)."""
    from engine import _limit_sentences
    check(_limit_sentences("Yeah. It's just... I can't stop thinking about Emma.", 2)
          == "Yeah. It's just... I can't stop thinking about Emma.", "'...' is a pause, the sentence goes on")
    check(_limit_sentences("One. Two. Three.", 2) == "One. Two.", "still at most two sentences")


def main() -> None:
    llm = FakeLlm()
    eng = Engine(llm, HERE / "scenarios")
    repeat_checks(eng, llm)
    fallback_checks(eng)
    pause_checks()
    print(f"\n{'ALL PASSED' if not FAILED else f'{len(FAILED)} FAILED'}")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
