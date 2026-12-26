#!/usr/bin/env python3
"""Generate original, royalty-free Royal Sheru sound effects and music.
No samples or third-party audio are used. Run from the repository root.
"""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 22050
OUT = Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "Audio"
OUT.mkdir(parents=True, exist_ok=True)
random.seed(5959)


def write(name, seconds, sample):
    frames = bytearray()
    for i in range(int(RATE * seconds)):
        t = i / RATE
        value = max(-1.0, min(1.0, sample(t, i)))
        frames.extend(struct.pack("<h", int(value * 32767)))
    with wave.open(str(OUT / (name + ".wav")), "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(RATE)
        wav.writeframes(frames)


def tone(freq, t):
    return math.sin(2 * math.pi * freq * t)


write("Engine", 2.0, lambda t, i: (0.24 * tone(72 + 8 * math.sin(t * 5), t) + 0.12 * tone(144, t) + 0.04 * random.uniform(-1, 1)) * (0.8 + 0.2 * math.sin(t * 18)))
write("Horn", 1.0, lambda t, i: 0.32 * (tone(330, t) + tone(415, t)) * min(1, t * 30) * min(1, (1 - t) * 20))
write("Siren", 2.0, lambda t, i: 0.25 * tone(650 + 220 * math.sin(2 * math.pi * 1.5 * t), t) * (0.65 + 0.35 * math.sin(t * 12)))
write("Footstep", 0.22, lambda t, i: 0.22 * random.uniform(-1, 1) * math.exp(-t * 24) + 0.1 * tone(95, t) * math.exp(-t * 18))
write("Lion", 0.8, lambda t, i: 0.2 * (tone(115 - 35 * t, t) + 0.4 * tone(230 - 70 * t, t)) * math.sin(math.pi * t / 0.8) + 0.035 * random.uniform(-1, 1))
write("UI", 0.16, lambda t, i: 0.2 * tone(880 + 500 * t, t) * math.exp(-t * 18))
write("Helicopter", 2.0, lambda t, i: 0.18 * random.uniform(-1, 1) * (0.5 + 0.5 * math.sin(t * 45)) + 0.1 * tone(58, t))
write("Rain", 2.0, lambda t, i: 0.07 * random.uniform(-1, 1) + 0.025 * tone(1200, t) * random.uniform(-1, 1))

# A short original royal-theme loop: low strings, a brass-like lead and a soft pulse.
notes = [146.83, 174.61, 196.00, 220.00, 196.00, 174.61, 146.83, 130.81]
def music(t, i):
    beat = int(t * 2) % len(notes)
    local = (t * 2) % 1
    root = notes[beat]
    pad = 0.10 * tone(root / 2, t) + 0.06 * tone(root * 1.5, t)
    lead = 0.12 * tone(root * 2, t) * (0.4 + 0.6 * math.exp(-local * 4))
    pulse = 0.07 * tone(65, t) * math.exp(-((t * 2) % 1) * 8)
    fade = min(1, t * 8, (8 - t) * 8)
    return (pad + lead + pulse) * fade
write("RoyalTheme", 8.0, music)
print("Generated", len(list(OUT.glob('*.wav'))), "original audio clips in", OUT)
