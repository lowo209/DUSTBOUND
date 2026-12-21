"""Original DUSTBOUND audio. The game already contains the rendered clips."""

import argparse
from math import pi
from pathlib import Path

import numpy as np
import soundfile as sf
from events import render_events
from scenery import render_scenery
from tour import render_tour


def render_score_and_effects(out):

    rng = np.random.default_rng(864)
    sr = 44100
    pi = np.pi

    def clock(s):
        return np.arange(round(sr * s)) / sr

    def hz(m):
        return 440 * 2 ** ((m - 69) / 12)

    def wave(t, f, phase=0):
        return np.sin(2 * pi * t * f + phase)

    def noise(n, lo, hi):
        x = np.fft.rfft(rng.standard_normal(n))
        w = np.fft.rfftfreq(n, 1 / sr)
        r = np.fft.irfft(x * np.minimum(1, w / max(1, lo)) ** 2 / (1 + (w / hi) ** 4), n=n)
        return r / r.std()

    def write(name, x, peak=0.92):
        x = x / (np.max(np.abs(x)) + 0.00001) * peak
        with sf.SoundFile(
            out / (name + ".ogg"),
            mode="w",
            samplerate=sr,
            channels=1 if x.ndim == 1 else 2,
            format="OGG",
            subtype="VORBIS",
            compression_level=0.43,
        ) as file:
            for i in range(0, len(x), 4096):
                file.write(x[i : i + 4096].astype(np.float32))

    def env(t, atk, release):
        return (1 - np.exp(-t / atk)) * np.exp(-t / release)

    def add(a, x, start):
        idx = round(start * sr) % len(a)
        k = min(len(a) - idx, len(x))
        a[idx : idx + k] += x[:k]
        if k < len(x):
            a[: len(x) - k] += x[k:]

    # Fixed PCG64 state at the downbeat of the original arrangement.
    rng.bit_generator.state = {
        "bit_generator": "PCG64",
        "has_uint32": 0,
        "uinteger": 0,
        "state": {
            "state": 322182135062406438912395706062200355665,
            "inc": 245779924664452643682269277237695385477,
        },
    }
    t = clock(4)
    n = len(t)
    for i, (lo, hi, pops) in enumerate(
        [
            (140, 1030, 0),
            (230, 3700, 260),
            (165, 2140, 108),
            (170, 930, 63),
            (63, 1240, 87),
            (80, 820, 70),
            (580, 4460, 100),
        ]
    ):
        x = noise(n, lo, hi) * (0.57 + 0.052 * noise(n, 6, 10)) + 0.5 * noise(n, 42, 197)
        for j in range(pops):
            u = clock(0.026)
            y = noise(len(u), 178, 2840) * env(u, 0.0005, 0.003) * rng.uniform(0.7, 3.1)
            add(x, y, rng.uniform(0, 4))
        write("Surface" + str(i), np.tanh(0.53 * x))
    write("Air", noise(n, 37, 310) + 0.23 * noise(n, 1000, 4100))
    write("Rain", noise(n, 660, 3980) + 0.57 * noise(n, 132, 960))
    write(
        "Slip",
        0.42 * noise(n, 570, 1380)
        + wave(t, 921, 8 * wave(t, 6) + 2 * wave(t, 30))
        + 0.54 * wave(t, 1148, 3 * wave(t, 29)),
    )
    for name, d, base in [
        ("Tap", 0.06, 760),
        ("Select", 0.20, 420),
        ("Goal", 0.92, 550),
        ("Impact", 0.77, 55),
        ("Shift", 0.18, 89),
    ]:
        t = clock(d)
        if base < 100:
            y = (
                noise(len(t), 65, 147) * 2
                + noise(len(t), 390, 5200) * 0.51
                + wave(t, base, 1 - np.exp(-t * 14))
            ) * env(t, 0.001, d * 0.16)
        else:
            y = noise(len(t), 180, 3130) * env(t, 0.001, 0.005) * 0.49
            for j, r in enumerate([1, 1.5, 2, 2.5][: {"Tap": 1, "Select": 2, "Goal": 4}[name]]):
                u = np.maximum(0, t - d * 0.135 * j)
                y += wave(u, base * r) * env(u, 0.003, d * 0.116)
        write(name, y)
    # Long-form, seamless original instrumental. Lush electric piano, muted guitar ostinato and a brushed half-time pulse.
    beat = 60 / 102
    bars = 48
    frames = round(sr * beat * bars * 4)
    track = np.zeros((frames, 2))
    delay = np.zeros_like(track)

    def play(start, x, level=1, pan=0, send=0.27):
        s = np.array([np.sqrt(0.5 - 0.5 * pan), np.sqrt(0.5 + 0.5 * pan)])
        part = x[:, None] * s[None, :] * level
        add(track, part, start * beat)
        if send:
            add(delay, part * send, start * beat)

    def key(m, d=2.6):
        t = clock(d)
        f = hz(m)
        mod = (0.33 + 1.41 * np.exp(-t * 6)) * wave(t, 2 * f)
        y = (
            0.69 * wave(t, f, mod)
            + 0.34 * wave(t, f * 1.001, mod)
            + 0.18 * wave(t, f * 2.004)
            + 0.17 * wave(t, 3.99 * f) * np.exp(-t * 13)
        )
        return y * env(t, 0.012, 0.72) * np.minimum(1, (d - t) * 8)

    def wash(m):
        t = clock(3.43)
        f = hz(m)
        return (
            (
                0.64 * wave(t, f, 0.6 * wave(t, 0.81))
                + 0.42 * wave(t, f * 0.993)
                + 0.31 * wave(t, f * 2.002)
            )
            * np.clip(t * 2, 0, 1)
            * np.clip((3.41 - t) * 1.26, 0, 1)
        )

    def string(m):
        t = clock(1.7)
        f = hz(m)
        v = np.zeros_like(t)
        for j in range(1, 10):
            v += (
                wave(t, f * j * (1 + 0.0001 * j * j), 0.051 * wave(t, 5))
                * np.exp(-t * j * 1.8)
                * np.cos(j * 0.39)
                / j**0.63
            )
        return v * env(t, 0.002, 0.83) * np.minimum(1, (1.7 - t) * 6)

    def bass(m, d):
        t = clock(d * beat)
        f = hz(m)
        return (
            (wave(t, f) + 0.22 * wave(t, 2 * f) + 0.17 * wave(t, 3 * f))
            * env(t, 0.006, 0.6)
            * np.clip((d * beat - t) * 9, 0, 1)
        )

    t = clock(0.43)
    kick = (
        wave(t, 51, -4.8 * np.exp(-t * 53)) + 0.11 * noise(len(t), 150, 2840) * np.exp(-t * 91)
    ) * env(t, 0.002, 0.094)
    sn = (
        noise(len(t), 801, 5370) * 0.73
        + 0.54 * noise(len(t), 100, 890)
        + wave(t, 184) * np.exp(-t * 17)
    ) * env(t, 0.0018, 0.069)
    hat = noise(len(t), 8800, 12600) * env(t, 0.001, 0.023)
    progression = [
        (38, [54, 57, 61, 64]),
        (35, [54, 57, 62, 66]),
        (31, [50, 54, 57, 59]),
        (33, [52, 57, 59, 61]),
        (38, [52, 54, 57, 61]),
        (35, [50, 54, 59, 61]),
        (31, [50, 54, 57, 62]),
        (33, [52, 56, 59, 62]),
    ]
    melody = [
        [69, 73, 76, 78, 76],
        [73, 71, 69, 66, 64],
        [66, 69, 71, 74, 73],
        [71, 69, 68, 64, 61],
        [64, 69, 73, 78, 81],
        [78, 76, 73, 71, 69],
        [71, 74, 78, 76, 73],
        [71, 68, 69, 73, 64],
    ]
    for bar in range(bars):
        i = bar % 8
        section = bar // 8
        s = bar * 4
        root, chord = progression[i]
        for j, m in enumerate(chord):
            play(s + 0.03 * j, key(m), 0.088 if section == 4 else 0.128, (j - 1.5) * 0.24, 0.47)
            play(s - 0.19, wash(m + 12), 0.047, (j - 1.5) * -0.46, 0.14)
            if section in (1, 2, 3, 5) and j < 3:
                play(s + 2.52 + j * 0.019, key(m + 12, 1.46), 0.055, 0.33, 0.31)
        for a, j in [(0.51, 0), (1.02, 2), (1.77, 1), (2.49, 3), (3.24, 2), (3.75, 1)]:
            if section != 4 or j % 2 == 0:
                play(s + a, string(chord[j] + 12), 0.055 + rng.random() * 0.031, -0.48, 0.46)
        if section in (2, 3, 5):
            for j, k in enumerate(melody[i]):
                if section == 3 and j == 2:
                    continue
                at = s + [0, 0.78, 1.49, 2.25, 3.02][j]
                play(at, string(k + 12), 0.087 + 0.021 * (j % 2), 0.23, 0.57)
                play(at + 0.006, key(k, 1.68), 0.089, 0.17, 0.48)
        if section != 0 or i > 3:
            for a, k, d in [
                (0, root, 1.3),
                (1.52, root + 12, 0.44),
                (2.04, root, 0.67),
                (3.01, root + 7, 0.7),
            ]:
                play(s + a, bass(k, d), 0.215, 0, 0)
        if section in (1, 2, 3, 5) or (section == 4 and i >= 6):
            for a in [0, 1.52, 2.78 if bar % 2 == 1 else 3.02]:
                play(s + a, kick, 0.38, 0, 0)
            play(s + 2.027, sn, 0.134, 0.15, 0.13)
            for j in range(8):
                play(s + 0.5 * j + 0.023 * (j % 2), hat, 0.021 + 0.026 * (j % 2), 0.46, 0.06)
            if i in (3, 7):
                play(s + 3.777, sn, 0.041, -0.34, 0.1)
    for lag, gain in [(0.751, 0.42), (1.5, 0.27), (2.253, 0.16), (3.012, 0.11)]:
        track += np.roll(delay[:, ::-1], round(sr * beat * lag), axis=0) * gain
    for lag in [0.033, 0.047, 0.061, 0.113, 0.163, 0.241, 0.331, 0.428, 0.557, 0.72]:
        track += np.roll(delay, round(sr * lag), axis=0) * np.exp(-3.31 * lag) * 0.112
    write("Wayward", np.tanh(track * 1.34), 0.87)


def render_motors(out):

    sr = 44100
    span = 4
    n = sr * span
    t = np.arange(n) / sr
    freq = np.fft.rfftfreq(n, 1 / sr)
    rng = np.random.default_rng(8562)

    def unit(x):
        return (x - x.mean()) / x.std()

    def colour(v, p):
        return np.fft.irfft(np.fft.rfft(v) * p, n)

    def band(f0, q):
        return np.exp(-0.5 * ((freq - f0) / q) ** 2)

    def wash(f0, q):
        return unit(colour(rng.standard_normal(n), band(f0, q)))

    def sine(f, ph=0):
        return np.sin(2 * pi * f * t + ph)

    def track(num, cyl, charge):
        # Every two crank revolutions form a cycle. Fire overlapping transients
        # through short, damped resonances as well as a broadband air layer.
        hz = 27.5
        cycle = round(hz * span)
        order = cycle * cyl
        crank = unit(wash(0.72, 0.65)) * 0.047 + wash(7, 3) * 0.008
        throb = np.interp(np.arange(order), np.linspace(0, order - 1, n), crank)
        offset = np.array(
            (
                [0.006, -0.007, 0.002, -0.008],
                [-0.015, 0.009, -0.007, 0.014, -0.004, 0.003],
                [-0.056, 0.042, 0.03, -0.022],
                [-0.012, 0.037, -0.026, 0.018, -0.003],
                [-0.067, -0.016, 0.052, 0.054],
                [0.005, -0.014, 0.009, 0.012, -0.011, 0.008],
            )[num]
        )
        position = (
            (
                np.arange(order)
                + np.tile(offset, cycle)
                + throb
                + rng.normal(0, 0.021 if charge else 0.03, order)
            )
            * n
            / order
        ).astype(int) % n
        force = np.clip(
            1 + 0.22 * rng.standard_normal(order) + np.tile(rng.uniform(-0.31, 0.27, cyl), cycle),
            0.15,
            1.4,
        )
        signal = np.zeros(n)
        signal[position] = force
        signal[(position + int(0.0018 * sr)) % n] = -force * 0.52

        def pipe(hz, decay):
            x = np.sin(2 * pi * hz * t) * np.exp(-t / decay)
            return unit(np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(signal), n))

        tune = [106, 128, 95, 115, 93, 142][num]
        core = unit(
            pipe(tune, 0.0056) * 0.75
            + pipe(tune * 1.73, 0.0044) * 0.36
            + pipe(71 + num * 4, 0.006) * 0.38
        )
        middle = unit(
            pipe(282 + num * 17, 0.0027) * 0.57
            + pipe(433 - num * 19, 0.0032) * 0.24
            + pipe(591 - num * 31, 0.0015) * 0.11
        )
        grit = unit(
            pipe(630 + num * 37, 0.0016) * 0.6
            + pipe(1030 + num * 44, 0.0014) * 0.38
            + pipe(1300, 0.0013) * 0.16
        )
        env = np.abs(core) + 0.51 * np.abs(grit)
        mod = unit(colour(env, band(0, 170)))
        air = unit(
            wash(124, 67) * 0.92
            + wash(281, 126) * 0.53
            + wash(720, 460) * 0.28
            + wash(2000, 1100) * 0.12
        )
        flow = air * np.maximum(0.04, 0.67 + mod * 0.39)
        wobble = wash(11, 7)
        mix = (
            core * (0.92 + 0.19 * wobble)
            + (0.26 + 0.21 * charge) * middle
            + (0.074 + charge * 0.073) * grit
        )
        mix += 0.24 * flow + (0.08 + 0.06 * charge) * wash(86, 45)
        mix = np.tanh(mix * (0.52 + 0.19 * charge))
        shape = [1.0, 0.76, 0.81, 1.36, 0.63, 1.48][num]
        mix = colour(
            mix,
            (1 - band(0, 43))
            * (0.62 * band(0, 484 * shape) + 0.44 * band(0, 1930 * shape) + 0.085),
        )
        if num in [2, 3, 5]:
            mix += wash(1590 + num * 72, 110) * 0.021 * charge
        if num == 4:
            mix += wash(284, 146) * 0.056
        mix = unit(mix) * 0.25
        return np.clip(mix, -0.97, 0.97)

    def write(path, audio, rate):
        with sf.SoundFile(
            path,
            mode="w",
            samplerate=rate,
            channels=1,
            format="OGG",
            subtype="VORBIS",
            compression_level=0.29,
        ) as f:
            for i in range(0, len(audio), 4096):
                f.write(audio[i : i + 4096].astype(np.float32))

    for num, cyl in enumerate([4, 6, 4, 5, 4, 6]):
        coast = track(num, cyl, 0)
        pull = track(num, cyl, 1)
        write(out / f"Pull{num}.ogg", pull, sr)
        write(out / f"Coast{num}.ogg", coast, sr)
    # Short intake flutter on a loaded upshift, and a restrained off-throttle crackle.
    z = sr // 3
    u = t[:z]
    puff = (
        wash(2600, 1000)[:z]
        * np.exp(-u * 12)
        * np.minimum(1, u * 67)
        * (0.62 + 0.28 * np.cos(u * 2 * pi * 22))
    )
    puff += 0.43 * wash(5010, 2400)[:z] * np.exp(-u * 16) * np.minimum(1, u * 60)
    write(out / "Relief.ogg", puff * 0.48, sr)
    snap = np.zeros(z)
    for at in [0, 0.061, 0.084, 0.144, 0.247]:
        d = np.maximum(u - at, 0)
        snap += (
            (wash(166, 90)[:z] + 0.43 * wash(1140, 980)[:z])
            * np.minimum(1, d * 1780)
            * np.exp(-d * 72)
            * np.exp(-at * 7)
        )
    write(out / "Burble.ogg", np.tanh(snap * 1.34) * 0.83, sr)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Render 49 stereo and mono clips for DUSTBOUND.")
    parser.add_argument("destination", type=Path, help="New or empty output directory")
    args = parser.parse_args()
    target = args.destination
    if target.exists() and (not target.is_dir() or any(target.iterdir())):
        parser.error("Choose an empty output directory to keep the original clips intact.")
    target.mkdir(exist_ok=True, parents=True)
    render_score_and_effects(target)
    render_motors(target)
    render_events(target)
    render_scenery(target)
    render_tour(target)
    print(f"Rendered {len(list(target.glob('*.ogg')))} clips in {target}")
