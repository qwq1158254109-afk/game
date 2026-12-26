"""Rebuild the original Campus one-shots with Python 3 (standard library only).

Run: python Tools/make_campus_sfx.py [--out <directory>]
No recordings or external sound banks. The three TitleDesk notes are reused
by Sfx.cs directly and deliberately not generated or modified here.
"""
import argparse
import math
from pathlib import Path
import random
import struct
import wave

RATE = 44100
ROOT = Path(__file__).resolve().parents[1] / "Assets/Resources/Audio/SFX/Campus"
TAU = math.tau


class Sound:
    def __init__(self, seconds, seed):
        self.data = [0.0] * round(seconds * RATE)
        self.rng = random.Random(seed)

    def part(self, delay, attack, decay, hz, amp, *, q=None, bend=0):
        """Add a short resonator; q selects a band of noise instead of a sine."""
        start = round(delay * RATE)
        stop = min(len(self.data), start + round((attack + 9 * decay) * RATE))
        angle = TAU * hz / RATE
        if q is not None:
            a = math.sin(angle) / (2 * q)
            b = a / (1 + a)
            c, d = 2 * math.cos(angle) / (1 + a), (1 - a) / (1 + a)
            x1 = x2 = y1 = y2 = 0.0
            amp *= math.sqrt(3.0 / b)
        for i in range(start, stop):
            t = (i - start) / RATE
            if q is None:
                phase = hz * (t + bend * 0.015 * (1 - math.exp(-t / .015)))
                sample = math.sin(TAU * phase)
            else:
                x = self.rng.uniform(-1, 1)
                sample = b * (x - x2) + c * y1 - d * y2
                x2, x1, y2, y1 = x1, x, y1, sample
            strength = (1 - math.exp(-t / attack)) * math.exp(-t / decay)
            self.data[i] += amp * strength * sample

    def wood(self, start, freq, strength, decay=.027):
        for ratio, gain, lifetime in ((1, 1, 1), (2.71, .42, .60), (5.15, .19, .31)):
            self.part(start, .0013, decay * lifetime, freq * ratio, gain * strength, bend=.03)
        self.part(start, .0007, .008, 1250, .24 * strength, q=.85)

    def write(self, path, rms_db):
        # Short edge fades and DC removal keep the short decays quiet.
        n = len(self.data)
        dc = sum(self.data) / n
        data = [(s - dc) * min(1., i / 36, (n - 1 - i) / 400) for i, s in enumerate(self.data)]
        rms = math.sqrt(sum(v * v for v in data) / n)
        level = min(10 ** (rms_db / 20) / rms, .205 / max(map(abs, data)))
        values = [round(s * level * 32767) for s in data]
        with wave.open(str(path), "wb") as target:
            target.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
            target.writeframes(struct.pack("<%dh" % n, *values))


def step(surface, side):
    # Low heel impact, delayed sole, then a light scrape; no continuous loop.
    out = Sound(.218, 550 + 7 * side + {"wood": 2, "tile": 33, "yard": 78}[surface])
    p = .962 if side else 1.018
    toe = .056 if side else .065
    out.part(.000, .0025, .024, 108 * p, .68, bend=.30)
    out.part(.005, .0040, .023, 175 * p, .52, q=1.7)
    out.part(toe, .003, .020, 148 * p, .43, q=1.9)
    out.part(toe + .003, .003, .013, 620, .15, q=.96)
    if surface == "wood":
        out.wood(.002, 178 * p, .74, .035)
        out.part(.0005, .001, .012, 490, .27, q=1.5)
        out.part(toe + .002, .002, .018, 205 * p, .34, q=1.15)
        out.part(.019, .003, .050, 241 * p, .16)
    elif surface == "tile":
        out.part(.001, .0016, .009, 1160, .43, q=1.15)
        out.part(.003, .0017, .022, 516 * p, .45, q=2.1)
        out.part(.009, .0012, .034, 355 * p, .23, bend=.08)
        out.part(toe + .009, .002, .013, 1500, .20, q=1.25)
        out.part(toe + .020, .003, .030, 421 * p, .18, q=1.5)
    else:
        out.part(.009, .017, .036, 530, .33, q=.9)
        for _ in range(15):
            out.part(out.rng.uniform(.005, .108), .0016, .007, out.rng.uniform(690, 2500), .16, q=1.1)
    return out


def cues():
    for side in (0, 1):
        for surface in ("wood", "tile", "yard"):
            yield f"step_{surface}_{side}", step(surface, side), -35.2

        out = Sound(.09, 25 + side)
        out.wood(0, (523, 494)[side], 1, .016)
        out.part(.008, .003, .012, 720, .135, q=.9)
        yield f"tap_{side}", out, -34.5

        out = Sound(.156, 63 + side)
        for t, f, g in ((.001, 870, .47), (.027, 1540, .28), (.055, 650, .38)):
            out.part(t * (1 + side * .14), .012, .019, f, g, q=1.25)
        out.wood(.063 + .009 * side, 277, .36, .012)
        yield f"paper_{side}", out, -36.8

    out = Sound(.176, 92)
    out.part(.001, .008, .026, 1040, .25, q=.74)
    out.wood(.038, 220, .95, .021)
    out.part(.046, .004, .020, 298, .43, q=1.15)
    yield "shut_book", out, -32.5

    out = Sound(.204, 93)
    out.wood(0, 294, .89, .022)
    out.wood(.068, 220, 1, .025)
    yield "hold", out, -32.0

    out = Sound(.272, 94)
    for t, hz, strength in ((0, 784, .81), (.066, 1046.5, 1)):
        out.part(t, .003, .047, hz, strength)
        out.part(t, .002, .026, hz * 2.64, strength * .23)
        out.part(t, .001, .010, 1760, strength * .20, q=1.1)
    out.wood(.011, 325, .34)
    yield "change", out, -31.8

    out = Sound(.284, 95)
    out.wood(.002, 309, .42)
    out.part(.004, .0009, .009, 1400, .58, q=1.5)
    out.part(.014, .001, .022, 1252, .24, bend=-.045)
    out.part(.032, .001, .012, 710, .35, q=.88)
    out.part(.058, .011, .042, 364, .18, q=.97)
    out.wood(.091, 177, .58, .035)
    out.part(.094, .003, .033, 155, .23, q=1.3)
    yield "latch", out, -33.7

    out = Sound(.254, 96)
    out.part(.001, .003, .042, 116, 1, bend=.45)
    out.part(.002, .002, .034, 172, .48, q=2)
    out.wood(.005, 209, .60, .024)
    out.wood(.044, 451, .32, .018)
    out.part(.046, .002, .021, 633, .21, q=1.16)
    yield "shut_door", out, -33.6


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=ROOT)
    path = parser.parse_args().out
    path.mkdir(parents=True, exist_ok=True)
    for name, effect, target_db in cues():
        effect.write(path / (name + ".wav"), target_db)
