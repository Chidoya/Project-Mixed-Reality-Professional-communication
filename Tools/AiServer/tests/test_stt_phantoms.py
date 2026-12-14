"""Checks of change stt-no-prompt-echo (roadmap 32), without Ollama or Whisper.

    .venv\\Scripts\\python tests\\test_stt_phantoms.py

Playtest 2026-12-14: 9 of 34 turns were "A nurse talks to a patient in hospital.", Whisper writing its prompt back on
noise. Such a transcript (or one with only hint words) is ignored like an echo; real sentences stay normal turns.
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from engine import Engine  # noqa: E402
from speech import is_phantom, whisper_prompt  # noqa: E402
from test_quick_fixes import FakeLlm, FakeStt, check, FAILED  # noqa: E402


def phantom_checks(eng: Engine) -> None:
    s, _ = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying", nurse_name="Liam")
    hints = eng.stt_hints(s)
    prompt = whisper_prompt(hints) or ""
    check(prompt.startswith("Words: ") and "nurse talks" not in prompt and "Liam" in prompt,
          f"the Whisper prompt is only hint words ({prompt[:60]}...)")
    check(whisper_prompt([]) is None, "no hints: no prompt")
    for text in ["A nurse talks to a patient in hospital.", "A nurse talks to a patient in hospital. A nurse talks to a",
                 "a nurse talks to a patient in the hospital", "Antibiotics, Emma.", "Liam.", prompt]:
        check(is_phantom(text, hints), f"phantom: {text[:60]!r}")
    for text in ["You need the antibiotics through the drip for a few more days.", "Okay, I see.",
                 "Hello, I'm Liam, one of the nurses on this ward.", "A nurse will come by in a minute.",
                 "Emma will understand, I'm sure.", ""]:
        check(not is_phantom(text, hints), f"not a phantom: {text[:60]!r}")


def server_checks(eng: Engine) -> None:
    from fastapi.testclient import TestClient
    import server
    server.engine = eng
    server.stt = FakeStt()
    s, op = eng.start_session("disappointed_patient", day="sad+fine+birthday+baker+lying", nurse_name="Liam")
    server.sessions[s.id] = s
    client = TestClient(server.app)  # without "with": no Whisper, Piper or warm-up

    def send(text: str) -> dict:
        server.stt.transcript = text
        return client.post("/turn/audio", data={"session_id": s.id},
                           files={"audio": ("a.wav", b"RIFF", "audio/wav")}).json()

    r = send("A nurse talks to a patient in hospital.")
    check(r.get("echo") is True and r.get("phantom") is True and not r.get("retry"),
          f"/turn/audio: the old prompt is ignored like an echo, no retry ({r})")
    r = send("Emma.")
    check(r.get("phantom") is True and not r.get("retry"), "a single hint word is ignored, no 'say that again'")
    check(not s.turns and len(s.phantoms) == 2 and s.anger == op["anger"] and s.trust == op["trust"],
          "phantoms add no turn, keep the meters and are logged in session.phantoms")
    check("phantoms" in eng.transcript(s), "the saved transcript has a phantoms list")


def main() -> None:
    eng = Engine(FakeLlm(), HERE / "scenarios")
    phantom_checks(eng)
    server_checks(eng)
    print(f"\n{'ALL PASSED' if not FAILED else f'{len(FAILED)} FAILED'}")
    sys.exit(1 if FAILED else 0)


if __name__ == "__main__":
    main()
