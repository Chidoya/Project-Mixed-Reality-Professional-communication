"""goodbye-ends-the-talk (roadmap 39): generates the pen sound of the Goal page checklist (a quick pen stroke over
paper) as a placeholder until a real recording replaces it.

    .venv\\Scripts\\python tools\\gen_pen_sound.py

Writes Assets/Hospital/Audio/Clipboard/PenStrike.wav (mono, 44.1 kHz, 16 bit, about 0.4 s). Deterministic (fixed seed).
"""
from __future__ import annotations

import wave
from pathlib import Path

import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parents[3] / "Assets" / "Hospital" / "Audio" / "Clipboard" / "PenStrike.wav"


def bandpass(x: np.ndarray, low: float, high: float) -> np.ndarray:
    """A simple FFT band pass (the paper scratch sits between about 1.5 and 7 kHz)."""
    spec = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(len(x), 1 / RATE)
    gain = np.clip((freqs - low * 0.7) / (low * 0.3), 0, 1) * np.clip((high * 1.3 - freqs) / (high * 0.3), 0, 1)
    return np.fft.irfft(spec * gain, n=len(x))


def main() -> None:
    rng = np.random.default_rng(39)
    n = int(RATE * 0.42)
    t = np.arange(n) / RATE
    noise = bandpass(rng.normal(0, 1, n), 1500, 7000)
    # the stroke: a fast attack, a steady drag with a little grain, a lift at the end
    envelope = np.clip(t / 0.015, 0, 1) * np.clip((0.40 - t) / 0.06, 0, 1)
    grain = 0.75 + 0.25 * np.sin(2 * np.pi * 37 * t + rng.uniform(0, 6)) * rng.uniform(0.8, 1.0, n)
    tick = np.exp(-((t - 0.012) / 0.004) ** 2) * bandpass(rng.normal(0, 1, n), 800, 3000) * 0.6  # pen touches paper
    sound = noise * envelope * grain + tick
    sound = sound / np.max(np.abs(sound)) * 0.6
    OUT.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((sound * 32767).astype(np.int16).tobytes())
    print(f"wrote {OUT} ({n / RATE:.2f} s)")


if __name__ == "__main__":
    main()
