"""Original short cues, contact sounds and weather loops for DUSTBOUND."""
import numpy as np
import soundfile as sf


def render_events(out):
    rng = np.random.default_rng(41376)
    sr = 44100
    tau = 2 * np.pi

    def time(duration):
        return np.arange(round(sr * duration)) / sr

    def layer(t, centre, width):
        # Periodic noise avoids a repeated tick when a terrain loop wraps.
        freq = np.fft.rfftfreq(len(t), 1 / sr)
        data = np.fft.rfft(rng.normal(size=len(t)))
        band = np.exp(-0.5 * ((freq - centre) / width) ** 2)
        band *= np.minimum(freq / 46, 1) ** 2
        y = np.fft.irfft(data * band, n=len(t))
        return y / np.std(y)

    def put(y, i, clip):
        start = round(i * sr)
        n = min(len(y) - start, len(clip))
        y[start : start + n] += clip[:n]

    def env(t, rise, decay):
        return np.minimum(t / rise, 1) * np.exp(-t / decay)

    def save(name, y, loop=False):
        if not loop:
            y[-800:] *= np.linspace(1, 0, 800)
        x = np.tanh(y) * .85
        sf.write(out / (name + ".ogg"), x.astype("float32"), sr,
                 format="OGG", subtype="VORBIS", compression_level=.28)

    # Radio pips. The urgent call has two short attacks and a lower resolution.
    for name, sequence in [
        ("Advisory", [(0, 659.26), (.095, 830.61)]),
        ("Warning", [(0, 988), (.091, 988), (.213, 740)]),
        ("Service", [(0, 493.88), (.116, 659.26), (.235, 987.77)]),
    ]:
        outbuf = np.zeros_like(time(.7))
        t = time(.34)
        for start, f in sequence:
            pulse = np.sin(tau * (f * t + .18 * (1 - np.exp(-64 * t))))
            pulse += .19 * np.sin(tau * 2 * f * t) + .055 * np.sin(tau * 3 * f * t)
            put(outbuf, start, pulse * env(t, .004, .071) * .87)
        save(name, outbuf)

    t = time(.57)
    wood = .84 * layer(t, 121, 57) * env(t, .001, .075)
    wood += .47 * np.sin(tau * 209 * t) * env(t, .0007, .044)
    u = time(.061)
    for k in range(22):
        at = .4 * rng.random() ** 2
        chip = layer(u, rng.uniform(730, 3900), 679) * env(u, .00027, .01)
        put(wood, at, .65 * np.exp(-at * 6) * chip)
    save("Timber", wood)

    t = time(.48)
    wash = layer(t, 3100, 1600) + .44 * layer(t, 580, 280)
    brush = .14 * wash * env(t, .08, .11) * (2 + np.sin(tau * 12 * t))
    for k in range(21):
        put(brush, rng.uniform(.002, .22),
            .24 * layer(u, 1861, 1640) * env(u, .0005, .012))
    save("Brush", brush)

    t = time(.51)
    drum = .53 * layer(t, 225, 85) * env(t, .0007, .041)
    for f, energy in [(184, .72), (366, .47), (493, .31), (1260, .13), (3220, .15)]:
        hit = np.sin(tau * f * (t + .003 * (1 - np.exp(-80 * t))))
        drum += energy * hit * env(t, .001, .09)
    put(drum, .145, .46 * drum[:sr // 6].copy())
    save("Drum", drum)

    t = time(1.11)
    rubble = layer(t, 92, 48) * env(t, .061, .31) * .61
    u = time(.206)
    for k in range(36):
        f = rng.uniform(103, 449)
        rock = .73 * layer(u, f, .23 * f) + .43 * layer(u, 2670, 910)
        put(rubble, .87 * rng.random() ** 1.49, .57 * rock * env(u, .0009, .025))
    save("Rockfall", rubble)

    t = time(3)
    surface = .26 * layer(t, 770, 575) + .16 * layer(t, 2160, 1170)
    surface += .25 * layer(t, 147, 94)
    u = time(.063)
    for k in range(466):
        f = rng.uniform(280, 1820)
        bubble = .29 * np.sin(tau * f * u * (1 + u * 11)) * env(u, .0017, .0088)
        put(surface, rng.uniform(0, 2.92), bubble)
    save("Water", surface, True)
    hiss = .21 * layer(t, 4250, 1360) + .17 * layer(t, 1520, 330)
    hiss += .1 * layer(t, 941, 22) * (.8 + .35 * np.cos(tau * 6 * t))
    save("Ice", hiss, True)
    gust = .42 * layer(t, 170, 123) + .2 * layer(t, 694, 155)
    gust += .15 * layer(t, 1165, 68) * (.70 + .44 * np.cos(tau * t * 2 / 3))
    save("Gust", gust * (.74 + .15 * np.sin(tau * t) + .10 * np.cos(tau * t * 5 / 3)), True)
