"""
Original chiptune sound effects and music for Project Troll, synthesized from scratch.

    python3 Tools/AudioGen/gen_audio.py

Writes 16-bit mono WAVs to Unity/Assets/_Project/Audio/SFX and Audio/Music. Deterministic.
"""
import math
import os
import random
import struct
import wave

RATE = 22050
HERE = os.path.dirname(os.path.abspath(__file__))
AUDIO = os.path.normpath(os.path.join(HERE, "..", "..", "Unity", "Assets", "_Project", "Audio"))


def write(path, samples, peak=0.85):
    m = max(1e-6, max(abs(s) for s in samples))
    k = peak / m if m > peak else 1.0
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s * k)) * 32767)) for s in samples))


# ---------------------------------------------------------------- oscillators
def square(phase, duty=0.5):
    return 1.0 if (phase % 1.0) < duty else -1.0


def triangle(phase):
    p = phase % 1.0
    return 4 * p - 1 if p < 0.5 else 3 - 4 * p


def saw(phase):
    return 2 * (phase % 1.0) - 1


class Noise:
    def __init__(self, seed):
        self.r = random.Random(seed)
        self.v = 0.0
        self.c = 0

    def __call__(self, hold=1):
        if self.c <= 0:
            self.v = self.r.uniform(-1, 1)
            self.c = hold
        self.c -= 1
        return self.v


def env(t, dur, attack=0.005, release=None):
    release = dur * 0.6 if release is None else release
    if t < attack:
        return t / attack
    if t > dur - release:
        return max(0.0, (dur - t) / release)
    return 1.0


def sweep(f0, f1, dur, wave_fn=square, duty=0.5, vol=0.5, curve=1.0):
    out, ph = [], 0.0
    n = int(dur * RATE)
    for i in range(n):
        t = i / RATE
        k = (i / n) ** curve
        f = f0 + (f1 - f0) * k
        ph += f / RATE
        v = wave_fn(ph, duty) if wave_fn is square else wave_fn(ph)
        out.append(v * vol * env(t, dur))
    return out


def noise_burst(dur, vol=0.5, hold=1, seed=1, decay=6.0):
    nz = Noise(seed)
    n = int(dur * RATE)
    return [nz(hold) * vol * math.exp(-decay * i / n) for i in range(n)]


def mix(*tracks):
    n = max(len(t) for t in tracks)
    return [sum(t[i] for t in tracks if i < len(t)) for i in range(n)]


def concat(*parts):
    out = []
    for p in parts:
        out += p
    return out


def silence(dur):
    return [0.0] * int(dur * RATE)


def note_freq(n):
    return 440.0 * 2 ** ((n - 69) / 12)


def tone(midi, dur, wave_fn=square, duty=0.5, vol=0.4, release=None):
    f = note_freq(midi)
    n = int(dur * RATE)
    out, ph = [], 0.0
    for i in range(n):
        ph += f / RATE
        v = wave_fn(ph, duty) if wave_fn is square else wave_fn(ph)
        out.append(v * vol * env(i / RATE, dur, 0.004, release if release is not None else dur * 0.5))
    return out


# ---------------------------------------------------------------- sound effects
def sfx():
    s = {}
    s["jump"] = sweep(320, 720, 0.12, duty=0.25, vol=0.35, curve=0.6)
    s["land"] = noise_burst(0.07, 0.35, hold=6, seed=2, decay=9)
    s["death"] = mix(concat(sweep(520, 90, 0.35, duty=0.5, vol=0.4)), noise_burst(0.3, 0.35, hold=3, seed=3, decay=5))
    s["checkpoint"] = concat(tone(72, 0.07, duty=0.25), tone(76, 0.07, duty=0.25), tone(79, 0.07, duty=0.25), tone(84, 0.16, duty=0.25))
    s["fake_checkpoint"] = concat(tone(72, 0.07, duty=0.25), tone(76, 0.07, duty=0.25), tone(79, 0.07, duty=0.25), tone(66, 0.22, duty=0.5))
    s["trap"] = mix(noise_burst(0.08, 0.4, hold=2, seed=4, decay=10), sweep(900, 400, 0.06, duty=0.125, vol=0.25))
    s["spikes"] = mix(sweep(1800, 2600, 0.09, duty=0.125, vol=0.25), noise_burst(0.09, 0.25, hold=1, seed=5, decay=8))
    s["crumble"] = noise_burst(0.35, 0.45, hold=10, seed=6, decay=4)
    s["crusher"] = mix(noise_burst(0.3, 0.6, hold=14, seed=7, decay=5), sweep(120, 50, 0.3, triangle, vol=0.6))
    s["boulder"] = mix(noise_burst(0.45, 0.6, hold=18, seed=8, decay=4), sweep(90, 35, 0.4, triangle, vol=0.7))
    s["whistle"] = sweep(1400, 500, 0.55, triangle, vol=0.25, curve=1.4)      # boulder falling
    s["arrow"] = mix(noise_burst(0.25, 0.3, hold=1, seed=9, decay=3), sweep(2400, 1200, 0.2, duty=0.125, vol=0.12))
    s["chaser_wake"] = mix(*(sweep(70 + 8 * k, 55 + 6 * k, 0.5, saw, vol=0.25) for k in range(3)),
                           noise_burst(0.5, 0.15, hold=30, seed=10, decay=2))
    s["exit"] = concat(*(tone(n, 0.06, duty=0.25, vol=0.3) for n in (67, 71, 74, 79, 83, 86)), tone(91, 0.25, duty=0.25, vol=0.3))
    s["fake_exit"] = concat(tone(79, 0.06, duty=0.25), tone(74, 0.06, duty=0.25), sweep(600, 1600, 0.18, duty=0.25, vol=0.3))
    s["menu_move"] = tone(84, 0.035, duty=0.25, vol=0.25)
    s["menu_select"] = concat(tone(79, 0.05, duty=0.25, vol=0.3), tone(91, 0.09, duty=0.25, vol=0.3))
    s["menu_back"] = concat(tone(79, 0.05, duty=0.25, vol=0.3), tone(72, 0.08, duty=0.25, vol=0.3))
    s["menu_locked"] = tone(45, 0.12, duty=0.5, vol=0.3)
    for name, data in s.items():
        write(os.path.join(AUDIO, "SFX", f"{name}.wav"), data)
    return list(s)


# ---------------------------------------------------------------- music
SCALES = {
    "major": [0, 2, 4, 5, 7, 9, 11],
    "minor": [0, 2, 3, 5, 7, 8, 10],
    "harmonic": [0, 2, 3, 5, 7, 8, 11],
    "dorian": [0, 2, 3, 5, 7, 9, 10],
}


def degree(root, scale, d):
    sc = SCALES[scale]
    return root + 12 * (d // 7) + sc[d % 7]


def song(name, root, scale, bpm, chords, seed, lead_duty=0.25, swing=0.0, drums="pop", bars_per_chord=1):
    rnd = random.Random(seed)
    beat = 60.0 / bpm
    step = beat / 4                       # 16th notes
    total_steps = len(chords) * bars_per_chord * 16
    n = int(total_steps * step * RATE)
    out = [0.0] * n

    def add(start_s, data, vol=1.0):
        i0 = int(start_s * RATE)
        for i, v in enumerate(data):
            j = i0 + i
            if j < n:
                out[j] += v * vol

    # A motif of 2 bars, varied per chord: original, generated from a seeded walk on chord tones.
    motif = []
    d = 4
    for st in range(32):
        if st % 2 == 0 or rnd.random() < 0.25:
            d = max(0, min(11, d + rnd.choice([-2, -1, -1, 1, 1, 2, 0, 3, -3])))
            length = rnd.choice([1, 2, 2, 3]) if st % 4 else rnd.choice([2, 3, 4])
            if rnd.random() < 0.82:
                motif.append((st, d, length))
    for ci, ch in enumerate(chords):
        for b in range(bars_per_chord):
            bar_start = (ci * bars_per_chord + b) * 16
            # bass: root on 1, fifth on 3, octave pops
            for st in range(16):
                t = (bar_start + st) * step
                if drums == "spooky":
                    if st in (0, 8):
                        add(t, tone(degree(root - 24, scale, ch), step * 7, triangle, vol=0.5))
                elif st % 4 == 0:
                    nn = degree(root - 24, scale, ch + (4 if st == 8 else 0))
                    add(t, tone(nn, step * 2.5, triangle, vol=0.5))
                elif st % 4 == 2 and drums != "calm":
                    add(t, tone(degree(root - 12, scale, ch), step * 0.9, triangle, vol=0.3))
            # arpeggio pad
            arp = [0, 2, 4, 7]
            for st in range(0, 16, 2 if drums != "calm" else 4):
                t = (bar_start + st) * step
                add(t, tone(degree(root, scale, ch + arp[(st // 2) % 4]), step * 1.6, square, 0.125, vol=0.09))
        # lead motif over 2 bars per chord pair
        if ci % 2 == 0:
            base_step = ci * bars_per_chord * 16
            shift = [0, 0, 2, -1][(ci // 2) % 4]
            for (st, dd, length) in motif:
                t = (base_step + st) * step + (swing * step if st % 2 else 0)
                add(t, tone(degree(root + 12, scale, ch + dd + shift - 4), step * length * 0.95, square, lead_duty, vol=0.2))
    # drums
    nz = Noise(seed + 99)
    for st in range(total_steps):
        t = st * step
        s16 = st % 16
        if drums == "pop":
            if s16 in (0, 8):
                add(t, sweep(140, 45, 0.12, triangle, vol=0.7))
            if s16 in (4, 12):
                add(t, noise_burst(0.12, 0.35, hold=2, seed=st, decay=7))
            if s16 % 2 == 0:
                add(t, noise_burst(0.03, 0.12, hold=1, seed=st + 7, decay=12))
        elif drums == "factory":
            if s16 in (0, 6, 8, 14):
                add(t, sweep(160, 40, 0.1, triangle, vol=0.7))
            if s16 in (4, 12):
                add(t, noise_burst(0.1, 0.4, hold=3, seed=st, decay=8))
            if s16 % 2 == 1:
                add(t, noise_burst(0.025, 0.14, hold=1, seed=st + 7, decay=12))
            if s16 == 10:
                add(t, tone(96, 0.03, square, 0.125, vol=0.08))       # anvil tick
        elif drums == "spooky":
            if s16 == 0:
                add(t, sweep(110, 40, 0.25, triangle, vol=0.6))
            if s16 == 8:
                add(t, noise_burst(0.2, 0.2, hold=4, seed=st, decay=4))
            if s16 in (6, 14):
                add(t, noise_burst(0.02, 0.08, hold=1, seed=st, decay=12))
        elif drums == "calm":
            if s16 == 0:
                add(t, sweep(120, 50, 0.12, triangle, vol=0.4))
            if s16 in (4, 12):
                add(t, noise_burst(0.02, 0.07, hold=1, seed=st, decay=12))
    write(os.path.join(AUDIO, "Music", f"{name}.wav"), out, peak=0.8)
    return name


def music():
    return [
        song("menu", 62, "dorian", 96, [0, 3, 5, 4, 0, 3, 1, 4], seed=11, lead_duty=0.5, drums="calm"),
        song("world1", 60, "major", 128, [0, 4, 5, 3, 0, 4, 3, 4], seed=21, lead_duty=0.25, drums="pop"),
        song("world2", 57, "minor", 138, [0, 0, 5, 6, 0, 0, 3, 4], seed=31, lead_duty=0.125, drums="factory"),
        song("world3", 55, "harmonic", 92, [0, 5, 3, 4, 0, 5, 1, 4], seed=41, lead_duty=0.5, drums="spooky"),
        song("victory", 60, "major", 140, [0, 3, 4, 0], seed=51, lead_duty=0.25, drums="pop"),
    ]


if __name__ == "__main__":
    a = sfx()
    b = music()
    print(f"wrote {len(a)} sound effects and {len(b)} music loops to {AUDIO}")
