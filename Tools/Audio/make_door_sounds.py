"""Makes the placeholder door sounds (change `working-doors`): no recordings, everything is generated, so there is no
copyright on them.

    python -I Tools/Audio/make_door_sounds.py

Writes to Assets/_Project/Audio/Placeholder/ (22,050 Hz, mono, 16 bit, peak about -6 dBFS):
- Door_Open.wav (about 1.0 s): the latch clicks (a short metal tick), the handle springs back, then a soft swish of air
  while the door swings open.
- Door_Close.wav (about 1.5 s): the swish of the swinging door, then a damped thud when it reaches the frame (at 1.15 s,
  the end of the 1.2 s swing of `SwingDoor` with its ease in and out) and the click of the latch.

Python standard library only (wave, math, random), fixed seeds: the same files every run.
"""
import math
import random
import struct
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "Assets" / "_Project" / "Audio" / "Placeholder"
RATE = 22050
PEAK = 10 ** (-6 / 20)  # -6 dBFS


def silence(seconds):
    return [0.0] * int(seconds * RATE)


def add(buffer, start, sound, gain=1.0):
    """Mixes sound into buffer from start (seconds)."""
    offset = int(start * RATE)
    for i, value in enumerate(sound):
        if 0 <= offset + i < len(buffer):
            buffer[offset + i] += value * gain


def low_pass(samples, cutoff):
    """One-pole low pass (cutoff in Hz, may be a function of the sample index)."""
    out, y = [], 0.0
    for i, x in enumerate(samples):
        c = cutoff(i) if callable(cutoff) else cutoff
        a = 1.0 - math.exp(-2.0 * math.pi * c / RATE)
        y += a * (x - y)
        out.append(y)
    return out


def high_pass(samples, cutoff):
    low = low_pass(samples, cutoff)
    return [x - l for x, l in zip(samples, low)]


def noise(seconds, rng):
    return [rng.uniform(-1.0, 1.0) for _ in range(int(seconds * RATE))]


def click(rng, pitch=2600.0, seconds=0.018, body=900.0):
    """A metal tick: a damped high tone plus a short burst of bright noise, and a little body underneath."""
    n = int(seconds * RATE)
    burst = high_pass(noise(seconds, rng), 1500.0)
    out = []
    for i in range(n):
        t = i / RATE
        env = math.exp(-t / (seconds / 5.0))
        tone = math.sin(2 * math.pi * pitch * t) * 0.6 + math.sin(2 * math.pi * body * t) * 0.35
        out.append((tone + burst[i] * 0.8) * env)
    return out


def swish(rng, seconds, peak_at=0.4, low=250.0, high=1400.0):
    """Air moved by the door: noise through a low pass that opens and closes, louder in the middle."""
    n = int(seconds * RATE)
    raw = noise(seconds, rng)

    def envelope(i):
        x = i / n
        rise = min(1.0, x / peak_at) if peak_at > 0 else 1.0
        fall = min(1.0, (1.0 - x) / (1.0 - peak_at))
        return (math.sin(rise * math.pi / 2) * math.sin(fall * math.pi / 2)) ** 1.5

    shaped = low_pass(raw, lambda i: low + (high - low) * envelope(i))
    shaped = high_pass(shaped, 120.0)
    return [s * envelope(i) for i, s in enumerate(shaped)]


def thud(rng, seconds=0.35):
    """The door against the frame: two low damped tones and a dull burst of noise."""
    n = int(seconds * RATE)
    dull = low_pass(noise(seconds, rng), 400.0)
    out = []
    for i in range(n):
        t = i / RATE
        env = math.exp(-t / 0.06)
        tone = math.sin(2 * math.pi * 72.0 * t) + 0.6 * math.sin(2 * math.pi * 118.0 * t + 0.4)
        out.append(tone * env * 0.9 + dull[i] * math.exp(-t / 0.03) * 2.5)
    return out


def normalize(samples, fade=0.01):
    """Peak to -6 dBFS, a short fade in and out (no click at the edges)."""
    edge = int(fade * RATE)
    for i in range(min(edge, len(samples))):
        samples[i] *= i / edge
        samples[-1 - i] *= i / edge
    peak = max(abs(s) for s in samples) or 1.0
    return [s * PEAK / peak for s in samples]


def write(path, samples):
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(b"".join(struct.pack("<h", int(max(-1.0, min(1.0, s)) * 32767)) for s in samples))
    print(f"wrote {path.relative_to(ROOT)} ({len(samples) / RATE:.2f} s, peak {20 * math.log10(max(abs(s) for s in samples)):.1f} dBFS)")


def door_open():
    rng = random.Random(41)
    out = silence(1.0)
    add(out, 0.03, click(rng, pitch=2400.0), 0.7)              # the latch
    add(out, 0.13, click(rng, pitch=3100.0, seconds=0.012), 0.35)  # the handle springs back
    add(out, 0.12, swish(rng, 0.85, peak_at=0.35), 0.55)        # the door swings
    return normalize(out)


def door_close():
    rng = random.Random(73)
    out = silence(1.5)
    add(out, 0.0, swish(rng, 1.15, peak_at=0.6, low=200.0, high=1200.0), 0.5)
    add(out, 1.15, thud(rng), 1.0)                             # against the frame
    add(out, 1.17, click(rng, pitch=2200.0), 0.45)             # the latch
    return normalize(out)


if __name__ == "__main__":
    write(OUT_DIR / "Door_Open.wav", door_open())
    write(OUT_DIR / "Door_Close.wav", door_close())
