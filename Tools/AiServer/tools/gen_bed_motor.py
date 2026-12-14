"""electric-beds-actions-in-order (roadmap 36): generates the motor hum of the electric bed (a low electric motor with a
little gear whine) as a placeholder until a real recording replaces it.

    .venv\\Scripts\\python tools\\gen_bed_motor.py

Writes Assets/Hospital/Audio/Bed/BedMotor.wav (mono, 44.1 kHz, 16 bit, 1.0 s). It loops without a click: every tone
has a whole number of periods in the clip and the noise is filtered in the frequency domain (periodic). Deterministic.
"""
from __future__ import annotations

import wave
from pathlib import Path

import numpy as np

RATE = 44100
SECONDS = 1.0
OUT = Path(__file__).resolve().parents[3] / "Assets" / "Hospital" / "Audio" / "Bed" / "BedMotor.wav"


def periodic_band_noise(rng: np.random.Generator, n: int, low: float, high: float) -> np.ndarray:
    """Noise between low and high Hz that repeats exactly after n samples (FFT band pass of one period)."""
    spec = np.fft.rfft(rng.normal(0, 1, n))
    freqs = np.fft.rfftfreq(n, 1 / RATE)
    spec[(freqs < low) | (freqs > high)] = 0
    return np.fft.irfft(spec, n=n)


def main() -> None:
    rng = np.random.default_rng(36)
    n = int(RATE * SECONDS)
    t = np.arange(n) / RATE
    # whole periods in 1 s: 100 Hz motor, its harmonics, a 700 Hz gear whine with a slow 3 Hz wobble
    hum = (np.sin(2 * np.pi * 100 * t) * 0.5 + np.sin(2 * np.pi * 200 * t) * 0.3 + np.sin(2 * np.pi * 300 * t) * 0.15
           + np.sign(np.sin(2 * np.pi * 50 * t)) * 0.05)
    whine = np.sin(2 * np.pi * 700 * t) * (0.12 + 0.04 * np.sin(2 * np.pi * 3 * t))
    rumble = periodic_band_noise(rng, n, 80, 900)
    rumble = rumble / np.max(np.abs(rumble)) * 0.18
    sound = hum + whine + rumble
    sound = sound / np.max(np.abs(sound)) * 0.45
    OUT.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((sound * 32767).astype(np.int16).tobytes())
    print(f"wrote {OUT} ({SECONDS:.1f} s, loops)")


if __name__ == "__main__":
    main()
