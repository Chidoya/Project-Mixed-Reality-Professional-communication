"""Makes the clips of the briefing room tutorial (shift-handover), from Assets/Hospital/Data/Briefing/BriefingLines.json:
the colleague who explains the controls (tutor_voice) and the night nurse's fallback line (the voice of the scenario's
"handover"). Run from Tools/AiServer after changing a line, then rebuild Prototype1 (BriefingSetup reads the clips):

    .venv\\Scripts\\python tools\\gen_briefing_lines.py

Writes Assets/Hospital/Audio/Briefing/<key>.wav (existing files are overwritten): step_<id>_<say|done|repeat|give_up>,
colleague_thought, in_view, handover_intro, handover_fallback. The handover itself changes per day: the server speaks it
(POST /speak), it has no clips here.
"""
from __future__ import annotations

import json
import wave
from pathlib import Path

from piper import PiperVoice, SynthesisConfig

HERE = Path(__file__).resolve().parent.parent
PROJECT = HERE.parent.parent
LINES = PROJECT / "Assets/Hospital/Data/Briefing/BriefingLines.json"
OUT = PROJECT / "Assets/Hospital/Audio/Briefing"
SCENARIO = HERE / "scenarios/disappointed_patient.json"
THOUGHT_SCALE = 1.15  # a thought is a little slower


def keys(data: dict) -> list[tuple[str, str, str]]:
    """(key, text, who) for every line: who is "tutor" or "nurse"."""
    out = []
    for step in data["steps"]:
        for part in ("say", "done", "repeat", "give_up"):
            if step.get(part):
                out.append((f"step_{step['id']}_{part}", step[part], "tutor"))
    for key in ("colleague_thought", "in_view", "handover_intro"):
        if data.get(key):
            out.append((key, data[key], "tutor"))
    if data.get("handover_fallback"):
        out.append(("handover_fallback", data["handover_fallback"], "nurse"))
    return out


def load(name: str) -> PiperVoice:
    return PiperVoice.load(str(HERE / "models" / "piper" / f"{name}.onnx"))


def main() -> None:
    data = json.loads(LINES.read_text(encoding="utf-8"))
    handover = json.loads(SCENARIO.read_text(encoding="utf-8")).get("handover", {})
    voices = {"tutor": load(data["tutor_voice"]), "nurse": load(handover.get("voice", "en_US-amy-medium"))}
    scales = {"tutor": float(data.get("tutor_length_scale", 1.0)), "nurse": float(handover.get("length_scale", 1.0))}
    OUT.mkdir(parents=True, exist_ok=True)
    for key, text, who in keys(data):
        path = OUT / f"{key}.wav"
        scale = THOUGHT_SCALE if key == "colleague_thought" else scales[who]
        with wave.open(str(path), "wb") as w:
            voices[who].synthesize_wav(text, w, syn_config=SynthesisConfig(length_scale=scale))
        with wave.open(str(path), "rb") as r:
            print(f"{path.name}: {r.getnframes() / r.getframerate():.1f} s  {text}")


if __name__ == "__main__":
    main()
