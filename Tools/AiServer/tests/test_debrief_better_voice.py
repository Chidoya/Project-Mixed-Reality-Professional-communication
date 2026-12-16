"""Checks of change debrief-better-line-heard (roadmap 40), without Ollama or Piper.

    .venv\\Scripts\\python tests\\test_debrief_better_voice.py

Playtest 2026-12-14: the doctor said "You could have said:" and then nothing. The day gives rubric item 5 its own
better phrase (the worry's help example), the recorded clip in Unity says another sentence, so Unity had no voice for
it. The debrief response now carries the doctor's live voice for every item whose better phrase the day changed.
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from engine import Engine  # noqa: E402
from test_quick_fixes import FakeLlm, check, FAILED  # noqa: E402


def debrief_of(eng: Engine, day: str):
    import server
    s, _ = eng.start_session("disappointed_patient", day=day, nurse_name="Liam")
    s.ended = "stopped"
    return s, server.run_debrief(eng.llm if hasattr(eng, "llm") else FakeLlm(), s)


def voice_checks(eng: Engine) -> None:
    import server
    spoken: list[str] = []

    def fake_spoken_line(text, voice, scale):
        spoken.append(text)
        return f"WAV:{text}", 1

    real = server.spoken_line
    server.spoken_line = fake_spoken_line
    try:
        s, result = debrief_of(eng, "sad+high_pain+birthday+bus_driver+on_phone")
        base = {i["id"]: i.get("better_phrase", "") for i in server.engine.scenario(s.scenario.id).raw["rubric"]}
        voiced = server.with_doctor_voice(s, result)
        items = {i["id"]: i for i in voiced["items"]}
        changed = [i for i in result["items"] if (i.get("better_phrase") or "") != base.get(i["id"], "")]
        check(any(i["id"] == 5 for i in changed), f"the birthday day changes item 5's better phrase ({items[5]['better_phrase']!r})")
        check(items[5].get("better_audio_wav_base64") == f"WAV:{items[5]['better_phrase']}",
              "item 5 gets the doctor's live voice of the day's phrase")
        same = [i for i in voiced["items"] if (i.get("better_phrase") or "") == base.get(i["id"], "")]
        check(same and all(not i.get("better_audio_wav_base64") for i in same),
              f"items with the scenario's own phrase get no live audio ({len(same)} items)")
        check(all("better_audio_wav_base64" not in i for i in result["items"]),
              "the saved debrief is not changed (audio only in the response)")

        def failing(text, voice, scale):
            raise RuntimeError("no Piper voice")

        server.spoken_line = failing
        voiced = server.with_doctor_voice(s, result)
        items = {i["id"]: i for i in voiced["items"]}
        check(items[5].get("better_audio_wav_base64") == "" and items[5]["better_phrase"],
              "a voice that fails leaves empty audio and keeps the text")
    finally:
        server.spoken_line = real


def main() -> None:
    eng = Engine(FakeLlm(), HERE / "scenarios")
    voice_checks(eng)
    print(f"\n{'ALL PASSED' if not FAILED else f'{len(FAILED)} FAILED'}")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
