"""Makes the inner voice clips of Patient X (patient-view-follows-day): one wav per worry and emotion, from
Assets/Hospital/Data/PatientPov/InnerVoiceByWorry.json, with the patient's Piper voice (en_US-norman-medium), a little
slower than in the conversation. Run from Tools/AiServer after changing a line:

    .venv\\Scripts\\python tools\\gen_inner_voice.py

Writes Assets/Hospital/Audio/PatientPov/thought_<worry>_<emotion>.wav (existing files are overwritten).
"""
from __future__ import annotations

import json
import sys
import wave
from pathlib import Path

from piper import PiperVoice, SynthesisConfig

HERE = Path(__file__).resolve().parent.parent
PROJECT = HERE.parent.parent
LINES = PROJECT / "Assets/Hospital/Data/PatientPov/InnerVoiceByWorry.json"
OUT = PROJECT / "Assets/Hospital/Audio/PatientPov"
VOICE = HERE / "models/piper/en_US-norman-medium.onnx"
LENGTH_SCALE = 1.2


def main() -> None:
    # optional filters, e.g. "need" or "neutral_fear": only the clips whose <worry>_<emotion> contains one of them
    only = sys.argv[1:]
    voice = PiperVoice.load(str(VOICE))
    data = json.loads(LINES.read_text(encoding="utf-8"))["worries"]
    for worry, lines in data.items():
        for emotion, text in lines.items():
            if only and not any(f in f"{worry}_{emotion}" for f in only):
                continue
            path = OUT / f"thought_{worry}_{emotion}.wav"
            with wave.open(str(path), "wb") as w:
                voice.synthesize_wav(text, w, syn_config=SynthesisConfig(length_scale=LENGTH_SCALE))
            with wave.open(str(path), "rb") as r:
                print(f"{path.name}: {r.getnframes() / r.getframerate():.1f} s  {text}")


if __name__ == "__main__":
    main()
