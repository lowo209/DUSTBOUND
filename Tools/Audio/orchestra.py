"""Original instruments and stereo bus for the six DUSTBOUND tour scores.
All sources are oscillators, resonators and seeded noise. No samples required.
Time on the score is measured in quarter notes, pitch in MIDI semitones.
"""

from functools import lru_cache
from math import pi, sqrt
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy import signal

RATE = 44100
TAU = 2 * pi


def clock(seconds):
    return np.arange(max(1, round(seconds * RATE)), dtype=np.float64) / RATE


def hz(key):
    return 440 * 2 ** ((key - 69) / 12)


def rms(wave):
    return max(1e-8, np.sqrt(np.mean(wave**2)))


def band(x, lo=0, hi=19500, order=2):
    if lo > 0:
        x = signal.sosfilt(signal.butter(order, lo, fs=RATE, btype="high", output="sos"), x)
    if hi < 19500:
        x = signal.sosfilt(signal.butter(order, hi, fs=RATE, output="sos"), x)
    return x


def noise(rng, t, lo, hi):
    x = band(rng.normal(size=len(t)), lo, hi)
    return x / rms(x)


def gate(t, length, attack, release):
    return (1 - np.exp(-t / attack)) * np.exp(-np.maximum(t - length, 0) / release)


def phase(frequency, t, bend, vibrato, variant):
    # A short scoop into the note, then the player's hand starts to vibrate.
    p = frequency * t
    if bend:
        period = 0.047 if abs(bend) <= 2 else 0.075
        p += frequency * period * (2 ** (-bend / 12) - 1) * (1 - np.exp(-t / period))
    if vibrato:
        rate = 4.7 + 0.25 * variant
        p += (frequency * vibrato / (TAU * rate)) * np.sin(TAU * rate * t) * (1 - np.exp(-t / 0.24))
    return TAU * p


def wire(t, p, f, touch, sustain, position, rng):
    # The pick and the two pickups reject different partials. Higher partials decay first.
    x = np.zeros_like(p)
    for k in range(1, min(29, int(16000 / f) + 1)):
        colour = np.sin(pi * position * k) * np.sin(pi * touch * k) / k**1.25
        stretch = np.sqrt(1 + 0.000041 * k**2)
        x += (
            colour
            * np.sin(p * (k * stretch) + rng.uniform(-0.13, 0.13))
            * np.exp(-t * (0.75 + 0.39 * k) / sustain)
        )
    return x + 0.055 * noise(rng, t, 1550, 7500) * np.exp(-t / 0.009)


def bright(p, t, f, harmonics=16, darken=1.0):
    x = np.zeros_like(p)
    for k in range(1, min(harmonics + 1, int(15000 / f) + 1)):
        x += np.sin(p * k) * (1 if k % 2 else -0.86) * np.exp(-t * k * darken) / k
    return x


@lru_cache(maxsize=920)
def voice(kind, key, length, bend=0, take=0):
    rng = np.random.default_rng(349 + int(41 * key) + take * 301 + sum(ord(c) for c in kind))
    tail = {
        "bell": 1.94,
        "wood": 0.5,
        "keys": 0.64,
        "glass": 0.83,
        "piano": 1.2,
        "haze": 1.74,
        "organ": 0.46,
        "horn": 0.33,
        "air": 0.65,
        "spark": 0.4,
        "slide": 0.46,
        "steel": 0.38,
        "pluck": 0.19,
        "oud": 0.21,
        "twang": 0.32,
        "chord": 0.30,
    }.get(kind, 0.16)
    t = clock(length + tail)
    vib = {
        "slide": 0.0067,
        "twang": 0.0044,
        "air": 0.0049,
        "horn": 0.0024,
        "lead": 0.0049,
        "oud": 0.0037,
        "drive": 0.002,
    }.get(kind, 0)
    f = hz(key + (take - 1) * (0.006 if key < 51 else 0.018))
    p = phase(f, t, bend, vib, take)
    sin, exp = np.sin, np.exp
    if kind in ("steel", "pluck", "oud", "slide", "twang"):
        mute = kind == "pluck"
        oud = kind == "oud"
        slide = kind == "slide"
        twin = kind == "twang"
        sustain = 0.17 if mute else 0.39 if oud else 2.45 if slide else 1.18
        pos = 0.32 if mute else 0.24 if oud else 0.174 if slide else 0.19
        x = wire(t, p, f, 0.35 if oud else 0.287, sustain, pos + 0.012 * take, rng)
        if oud or twin or slide:
            y = wire(t, p * (1.004 if oud else 0.9983), f, 0.175, sustain, 0.23, rng)
            x += (0.49 if oud else 0.30) * y
        if not (slide or twin):
            # Two damped body resonances.
            x = x + 0.006 * signal.lfilter([1], [1, -1.968, 0.97], x)
        else:
            x = np.tanh(x * 2.4) + 0.18 * sin(p)
            x *= 1 + 0.071 * sin(31 * t)
        x = band(x, 92, 4750 if slide else 7900)
        x *= gate(t, length, 0.023 if slide else 0.0012, tail / 7)
    elif kind in ("bell", "wood", "keys", "glass", "piano"):
        if kind == "wood":
            x = sin(p) * exp(-t / 0.195) + 0.35 * sin(3.987 * p) * exp(-t / 0.045)
            x += 0.071 * sin(10.03 * p) * exp(-t / 0.021) + 0.08 * noise(rng, t, 600, 3650) * exp(
                -t / 0.015
            )
        elif kind == "bell":
            x = sin(p) * exp(-t / 1.28) + 0.44 * sin(2.004 * p) * exp(-t / 0.68)
            x += 0.216 * sin(2.761 * p) * exp(-t / 0.39) + 0.125 * sin(5.408 * p) * exp(-t / 0.185)
            x *= 0.87 + 0.13 * sin(23 * t)
        elif kind == "keys":
            x = sin(p + (1.43 * exp(-t / 0.12) + 0.09) * sin(2.003 * p)) * exp(-t / 1.14)
            x = np.tanh(x * 1.24 + 0.11 * sin(4.01 * p) * exp(-t / 0.20)) * (0.9 + 0.1 * sin(29 * t))
        elif kind == "glass":
            x = sin(p + 1.6 * exp(-t / 0.18) * sin(3.001 * p)) + 0.3 * sin(p * 1.003)
            x *= exp(-t / 0.58)
        else:
            x = np.zeros_like(p)
            for k, gain in enumerate((1, 0.61, 0.31, 0.224, 0.155, 0.13, 0.075, 0.035), 1):
                stretched = k * np.sqrt(1 + 0.00015 * k * k)
                x += (
                    (sin(p * stretched) + 0.39 * sin(p * (stretched * 1.0018) + 0.66))
                    * gain
                    * exp(-t * (0.55 + 0.31 * k))
                )
            x += 0.11 * noise(rng, t, 480, 3400) * exp(-t / 0.012)
        x *= gate(t, length, 0.0031, tail / 6)
    elif kind in ("pbass", "round", "sub", "reese", "rockbass"):
        if kind == "pbass" or kind == "rockbass":
            x = sin(p) + 0.58 * sin(2 * p) * exp(-t / 0.32) + 0.24 * sin(3 * p) * exp(-t / 0.24)
            x += 0.25 * bright(p, t, f, 13, 1.7)
            x += 0.11 * noise(rng, t, 420, 2700) * exp(-t / 0.011)
            x = np.tanh(x * (1.06 if kind == "pbass" else 2.3)) * exp(-t / 1.13)
        elif kind == "round":
            x = sin(p + (0.23 + 0.66 * exp(-t / 0.085)) * sin(p)) + 0.17 * sin(2 * p)
            x = np.tanh(x * 1.46) * exp(-t / 0.79)
        elif kind == "sub":
            x = sin(p + 0.29 * exp(-t / 0.11) * sin(2 * p)) + 0.19 * sin(2 * p) + 0.067 * sin(3 * p)
        else:
            x = bright(p, t, f, 15, 0.16) + bright(p * 1.017, t, f, 11, 0.13)
            x = sin(p) + 0.62 * np.tanh(1.7 * x) * (0.66 + 0.34 * sin(12 * t))
        x = band(x, 26, 2010 if kind == "rockbass" else 1060)
        x *= gate(t, length, 0.004, 0.019)
    elif kind == "air":
        hiss = noise(rng, t, min(5600, f * 1.65), 7850)
        x = sin(p + 0.25 * sin(p)) + 0.134 * sin(3 * p) + hiss * (0.098 * exp(-t / 0.055) + 0.019)
        x *= gate(t, length, 0.046, 0.105) * (0.90 + 0.1 * sin(27.5 * t))
    elif kind == "organ":
        x = sin(p) + 0.52 * sin(2 * p) + 0.25 * sin(3 * p) + 0.15 * sin(4 * p)
        x *= gate(t, length, 0.039, 0.074) * (0.93 + 0.07 * sin(35 * t))
    elif kind in ("spark", "haze", "chord", "horn", "lead"):
        pad = kind == "haze"
        horn = kind == "horn"
        lead = kind == "lead"
        p2 = p + 0.27 * sin(6.7 * t) + 0.26
        slow = 0.085 if pad else 0.23 if horn else 2.04 if kind == "spark" else 0.13
        x = bright(p, t, f, 17, slow) + 0.71 * bright(p2 * 0.994, t, f, 12, slow)
        x += 0.58 * bright(p2 * 1.006, t, f, 10, slow)
        if lead or horn:
            x = np.tanh(0.94 * x + 0.33 * sin(p * 2)) + 0.31 * sin(p)
        if pad:
            x = 0.41 * x + sin(p) + 0.25 * sin(p2 * 2)
        attack = 0.24 if pad else 0.041 if horn else 0.0062
        x *= gate(t, length, attack, tail / 6)
        x = band(x, 120, 2140 if pad else 5300)
    elif kind in ("drive", "palm"):
        short = kind == "palm"
        x = wire(t, p, f, 0.23, 0.28 if short else 2.56, 0.26, rng)
        x += 0.66 * wire(t, 1.4997 * p, f * 1.5, 0.18, 0.28 if short else 1.7, 0.32, rng)
        x += 0.23 * sin(2.004 * p) * exp(-t * (13 if short else 1.38))
        x = band(np.tanh(x * 7.8), 103, 3750, 3)
        x += 0.15 * np.roll(x, 19)
        x *= gate(t, length, 0.002, 0.023)
    else:
        raise ValueError(kind)
    # Reference the sounding portion, so rests and tails retain their dynamics.
    reference = x[: max(1, round(RATE * min(length, 0.55)))]
    x /= max(0.07, rms(reference))
    x[-180:] *= np.linspace(1.0, 0.0, 180)
    return x.astype("f")


@lru_cache(maxsize=190)
def drum(name, kit, take):
    rng = np.random.default_rng(42 + 383 * kit + take * 11 + sum(ord(c) for c in name))
    length = {"splash": 2.4, "ride": 1.15, "open": 0.48, "up": 1.57, "hat": 0.135, "shaker": 0.23}.get(
        name, 0.64
    )
    t = clock(length)
    e, sin = np.exp, np.sin
    tune = 1 + (take - 1.5) * 0.014
    if name == "kick":
        f = (57, 55, 62, 51, 49, 59)[kit] * tune
        decay = (0.13, 0.105, 0.092, 0.081, 0.114, 0.093)[kit]
        p = TAU * (f * t + 2.44 * (1 - e(-t / 0.022)) + 0.64 * (1 - e(-t / 0.003)))
        x = np.tanh(1.46 * sin(p) + 0.28 * sin(p * 1.994)) * e(-t / decay)
        x += 0.19 * noise(rng, t, 900, 5900) * e(-t / 0.008)
        x += 0.48 * sin(p * 2.72) * e(-t / 0.028)
    elif name in ("snare", "clap", "rim"):
        f = (184, 213, 230, 187, 242, 182)[kit] * tune
        tail = (0.091, 0.065, 0.067, 0.053, 0.074, 0.1)[kit]
        if name == "rim":
            x = 0.53 * sin(TAU * f * 2.15 * t) * e(-t / 0.031) + sin(TAU * f * 3.48 * t) * e(-t / 0.017)
            x += 0.48 * noise(rng, t, 1050, 4100) * e(-t / 0.018)
        elif name == "clap":
            roll = noise(rng, t, 920, 4370)
            x = 0.33 * roll * e(-t / 0.078)
            for a in (0.001, 0.009, 0.017, 0.026):
                x += roll * e(-abs(t - a) / 0.004)
        else:
            p = TAU * (f * t + 0.87 * (1 - e(-t / 0.008)))
            x = (1.45 * sin(p) + 0.56 * sin(1.463 * p)) * e(-t / 0.052)
            x += 0.9 * noise(rng, t, 690, 10400) * e(-t / tail)
            x += noise(rng, t, 405, 2680) * e(-t / 0.029)
            x = np.tanh(x * 1.23)
    elif name in ("hat", "shaker", "open", "ride", "splash", "up"):
        decay = {"hat": 0.022, "open": 0.114, "ride": 0.32, "splash": 0.62, "shaker": 0.041, "up": 0.46}[
            name
        ]
        lo = 1910 if name in ("ride", "up", "splash") else 4940
        x = noise(rng, t, lo, 13700)
        if name != "shaker":
            for f in (3294, 4916, 5257, 5974, 6653, 10413):
                x += 0.094 * sin(TAU * (f * tune * t + 0.11 * sin(1391 * t)))
        if name == "ride":
            x += 1.4 * sin(TAU * 3077 * t) * e(-t / 0.038)
        if name == "shaker":
            x *= 1 - e(-t / 0.017)
        x = np.tanh(0.74 * x) * e(-t / decay)
        if name == "up":
            x = x[::-1].copy()
    else:
        f = {"tom": 122, "floor": 86, "doum": 111, "tek": 381, "block": 648, "click": 1110}[name] * tune
        decay = 0.117 if f < 250 else 0.049
        p = TAU * (f * t + 0.98 * (1 - e(-t / 0.032)))
        x = (sin(p) + 0.31 * sin(1.52 * p) + 0.14 * sin(2.15 * p)) * e(-t / decay)
        x += 0.37 * noise(rng, t, 690, 4000) * e(-t / 0.028)
    x = band(x, 26, 16000)
    x *= (1 - e(-t / 0.00026)) * (1 - e((t - t[-1]) / 0.009))
    return (x / rms(x[-2300:] if name == "up" else x[:2300])).astype("f")


def send(bus, offset, wave, gain):
    at = offset % len(bus)
    size = min(len(wave), len(bus) - at)
    bus[at : at + size] += wave[:size] * gain
    if size < len(wave):
        bus[: len(wave) - size] += wave[size:] * gain


def cycle_filter(y, lo, hi):
    return band(np.r_[y[-RATE:], y], lo, hi)[RATE:].astype("f")


def room(mono, duration, seed):
    rng = np.random.default_rng(seed)
    t = clock(duration)
    early = np.zeros_like(t)
    for offset in (0.019, 0.026, 0.039, 0.058, 0.081, 0.097):
        early[round(RATE * (offset + rng.uniform(-0.005, 0.006)))] = rng.uniform(-0.36, 0.44)
    tail = (
        band(rng.normal(size=len(t)), 150, 6270)
        * np.exp(-6.6 * t / duration)
        * np.clip((t - 0.036) * 12, 0, 1)
    )
    ir = early + tail / np.linalg.norm(tail)
    x = np.r_[mono[-len(ir) + 1 :], mono]
    return signal.oaconvolve(x, ir.astype("f"), mode="valid")


class Score:
    def __init__(self, track, title, kit, tempo, bars, swing=0.0, space=1.5, delay=0.75, duck=0.2):
        self.track, self.title, self.kit, self.tempo, self.bars = track, title, kit, tempo, bars
        self.rng = np.random.default_rng(83560 + kit * 7125)
        self.beat = 60.0 / tempo
        self.swing, self.space, self.delay, self.duck = swing, space, delay, duck
        self.n = round(bars * 4 * self.beat * RATE)
        self.band = np.zeros((2, self.n), "f")
        self.drums = np.zeros_like(self.band)
        self.room = np.zeros(self.n, "f")
        self.echo = np.zeros(self.n, "f")
        self.pump = np.zeros(self.n, "f")
        self.bar = 0

    def cue(self, step, loose=0.0):
        # 16 positions per bar. Only the even-numbered sixteenths swing.
        step += self.swing if round(step) % 2 == 1 else 0
        return round(RATE * ((self.bar * 4 + step * 0.25) * self.beat + self.rng.normal() * loose))

    def put(self, bus, at, x, gain, pan, wet, echo=0):
        send(bus[0], at, x, gain * sqrt(1 - pan))
        send(bus[1], at, x, gain * sqrt(1 + pan))
        if wet:
            send(self.room, at, x, gain * wet)
        if echo:
            send(self.echo, at, x, gain * echo)

    def hit(self, name, step, gain, pan=0, wet=0.08):
        at = self.cue(step, 0 if name == "kick" else 0.0031)
        self.put(
            self.drums,
            at,
            drum(name, self.kit, int(self.rng.integers(4))),
            gain * self.rng.uniform(0.91, 1.03),
            pan,
            wet,
        )
        if name == "kick":
            send(self.pump, at, np.exp(-clock(0.46) / 0.093), min(1.0, gain / 0.66))

    def note(self, kind, key, step, span, gain, pan=0, wet=0.12, echo=0, bend=0):
        at = self.cue(step, 0.0036 if key > 50 else 0.0019)
        x = voice(kind, key, self.beat * span * 0.25, bend, int(self.rng.integers(3)))
        self.put(self.band, at, x, gain * self.rng.uniform(0.93, 1.02), pan, wet, echo)

    def chord(self, kind, keys, step, span, gain, pan=0, wet=0.15, spread=0.28, rake=0.0):
        for i, key in enumerate(keys):
            side = (i / (len(keys) - 1) * 2 - 1) if len(keys) > 1 else 0
            self.note(kind, key, step + i * rake, span, gain / sqrt(len(keys)), pan + side * spread, wet)

    def lick(self, kind, pattern, gain, pan=0, wet=0.18, echo=0.14, transpose=0):
        for note in pattern:
            step, key, span, *extras = note
            bend = extras[0] if extras else 0
            self.note(kind, key + transpose, step, span, gain, pan, wet, echo, bend)

    def chorus(self, open_bar, lift=1.0):
        if open_bar == 0:
            self.hit("splash", 0, 0.28 * lift, -0.39, 0.16)
        elif open_bar == 7:
            self.hit("up", 16 - 4 * 1.57 / self.beat, 0.19 * lift, 0.26, 0.08)

    def render(self, out, gain=1.0):
        pump = 1 - self.duck * np.minimum(1, self.pump)
        echo = cycle_filter(self.echo, 380, 5400)
        mix = self.drums
        for c in range(2):
            mix[c] += self.band[c] * pump
            mix[c] += room(self.room, self.space, 4287 + c) * pump * 0.85
            for tap in range(c + 1, 6, 2):
                mix[c] += np.roll(echo, round(self.beat * self.delay * tap * RATE)) * (0.56 ** (tap - 1))
            mix[c] = cycle_filter(mix[c], 32, 15900)
        # Slow stereo-linked compression and a soft output stage.
        mix /= rms(mix)
        power = np.mean(mix**2, axis=0)
        weight = np.exp(-1 / (RATE * 0.066))
        env = signal.lfilter([1 - weight], [1, -weight], np.r_[power[-RATE:], power])[RATE:]
        mix /= np.maximum(0.7, env) ** 0.20
        # A gentle, cyclic fader ride leaves room for pickups and breakdowns.
        levels = [
            [-1.4, 0, 1, -0.25, -2.35, 1, -0.1],
            [-0.8, 0.45, 1, -2.6, 1.1, -0.1],
            [-1.4, 0, 1, -0.1, -2.3, 0.6, 1.1, -0.2],
            [-2.7, 0, 0.8, 0, 0.8, -2.9, -0.2, 0.8, 1.0, -0.25],
            [-1.9, 0.1, 1.2, -0.15, -2.1, 0.2, 1.2, -0.7],
            [-0.7, 0.2, 1.0, -0.2, 0.7, -2.8, 0, 0.94, 0.36],
        ][self.kit]
        assert len(levels) * 8 == self.bars
        for i, level in enumerate(levels):
            first = round(i * self.n / len(levels))
            last = round((i + 1) * self.n / len(levels))
            hold = last - round(self.beat * RATE * 2)
            v = np.linspace(0, 1, last - hold, endpoint=False)
            ramp = level + (levels[(i + 1) % len(levels)] - level) * v * v * (3 - 2 * v)
            mix[:, first:hold] *= 10 ** (level / 20)
            mix[:, hold:last] *= 10 ** (ramp / 20)
        mix = (0.823 if self.kit == 2 else 0.864) * np.tanh(mix * gain)
        # Keep the seam off the attack of the first kick. Pick a low-energy
        # stereo crossing just before the downbeat and taper one millisecond
        # on each side so the Vorbis edge blocks can't introduce a click.
        end = mix[:, -3276:-900]
        seam = np.sum(end[:, 1:] ** 2 + np.diff(end, axis=1) ** 2, axis=0).argmin() + 1
        mix = np.roll(mix, 3276 - seam, axis=1)
        ramp = 0.5 - 0.5 * np.cos(np.linspace(0, pi, 48))
        mix[:, :48] *= ramp
        mix[:, -48:] *= ramp[::-1]
        path = Path(out, self.track + ".ogg")
        # Bound each libsndfile write on Windows, even for long arrangements.
        with sf.SoundFile(
            path, "w", RATE, 2, format="OGG", subtype="VORBIS", compression_level=0.64
        ) as ogg:
            for start in range(0, self.n, 4096):
                ogg.write(mix[:, start : start + 4096].T)
        print(
            f"{self.title}, {self.tempo} BPM, {self.bars} bars, {self.n / RATE:.2f} s, {path.name}",
            flush=True,
        )
        voice.cache_clear()
        drum.cache_clear()
