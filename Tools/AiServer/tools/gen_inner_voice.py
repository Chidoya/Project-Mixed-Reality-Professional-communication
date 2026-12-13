"""Makes the inner voice clips of Patient X, with the patient's Piper voice (en_US-norman-medium), a little slower than
in the conversation. Run from Tools/AiServer after changing a line, then rebuild Prototype1:

    .venv\\Scripts\\python tools\\gen_inner_voice.py [filter ...]

- pov-thoughts-explain (the AI conversation): Assets/Hospital/Data/PatientPov/InnerThoughts.json ->
  thought_reaction_<label>.wav and thought_need_<worry>_<phase>.wav. Prints every length and warns when the longest
  reaction plus a need can exceed max_seconds (a visit should not feel like waiting).
- patient-view-follows-day (scenes without the AI conversation): InnerVoiceByWorry.json ->
  thought_<worry>_<emotion>.wav.

Optional filters, e.g. "reaction" or "need_dog": only the clips whose file name contains one of them. Existing files are
overwritten. Writes to Assets/Hospital/Audio/PatientPov.
"""
from __future__ import annotations

import json
import sys
import wave
from pathlib import Path

from piper import PiperVoice, SynthesisConfig

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from speech import fix_espeak_voice  # noqa: E402

HERE = Path(__file__).resolve().parent.parent
PROJECT = HERE.parent.parent
DATA = PROJECT / "Assets/Hospital/Data/PatientPov"
THOUGHTS = DATA / "InnerThoughts.json"
BY_WORRY = DATA / "InnerVoiceByWorry.json"
OUT = PROJECT / "Assets/Hospital/Audio/PatientPov"
VOICE = HERE / "models/piper/en_US-norman-medium.onnx"
LENGTH_SCALE = 1.2
MAX_SECONDS = 8.0
GAP_SECONDS = 0.4


def clips() -> list[tuple[str, str]]:
    """(file name without .wav, text) for every thought."""
    out = []
    thoughts = json.loads(THOUGHTS.read_text(encoding="utf-8"))
    for r in thoughts["reactions"]:
        out.append((f"thought_reaction_{r['label']}", r["text"]))
    for n in thoughts["needs"]:
        out.append((f"thought_need_{n['worry']}_{n['phase']}", n["text"]))
    for worry, lines in json.loads(BY_WORRY.read_text(encoding="utf-8"))["worries"].items():
        for emotion, text in lines.items():
            out.append((f"thought_{worry}_{emotion}", text))
    return out


def trim_silence(path: Path, threshold: int = 300, margin: float = 0.12) -> None:
    """Cuts the silence Piper leaves before and after a short line (16-bit mono), keeping a small margin."""
    with wave.open(str(path), "rb") as r:
        params = r.getparams()
        frames = r.readframes(r.getnframes())
    samples = memoryview(frames).cast("h")
    loud = [i for i in range(len(samples)) if abs(samples[i]) > threshold]
    if not loud:
        return
    keep = int(margin * params.framerate)
    start = max(0, loud[0] - keep)
    end = min(len(samples), loud[-1] + keep)
    with wave.open(str(path), "wb") as w:
        w.setparams(params)
        w.writeframes(samples[start:end].tobytes())


def seconds(path: Path) -> float:
    with wave.open(str(path), "rb") as r:
        return r.getnframes() / r.getframerate()


def main() -> None:
    only = sys.argv[1:]
    voice = PiperVoice.load(str(VOICE))
    fix_espeak_voice(voice, VOICE.stem.removesuffix(".onnx"))  # en-us words, British sounds the voice knows
    for name, text in clips():
        if only and not any(f in name for f in only):
            continue
        path = OUT / f"{name}.wav"
        with wave.open(str(path), "wb") as w:
            voice.synthesize_wav(text, w, syn_config=SynthesisConfig(length_scale=LENGTH_SCALE))
        trim_silence(path)
        print(f"{path.name}: {seconds(path):.1f} s  {text}")

    # A visit: one reaction, a gap, one need. Warn when the longest pair can be too long.
    reactions = [seconds(p) for p in OUT.glob("thought_reaction_*.wav")]
    needs = {p.name: seconds(p) for p in OUT.glob("thought_need_*.wav")}
    longest = max(reactions, default=0.0)
    for name, need in sorted(needs.items()):
        if longest + GAP_SECONDS + need > MAX_SECONDS:
            print(f"WARNING: {name} ({need:.1f} s) with the longest reaction ({longest:.1f} s) is over {MAX_SECONDS:.0f} s")


if __name__ == "__main__":
    main()
