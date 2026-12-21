"""Short circular engine recordings for DUSTBOUND's moving scenery.

All oscillators make an integer number of turns in four seconds. The
filtered noise is periodic too. Pitch and direction follow the vehicle at
run time, so there is no baked-in swoop or left-to-right movement.
"""

from pathlib import Path

import numpy as np
import soundfile as sf


def render_scenery(folder: Path) -> None:
    rng = np.random.default_rng(90736)
    rate = 44100
    t = np.arange(4 * rate) / rate
    tau = 2 * np.pi
    w = np.fft.rfftfreq(len(t), 1 / rate)

    def air(center, width):
        gain = np.exp(-0.5 * ((w - center) / width) ** 2) * np.minimum(1, w / 70) ** 2
        y = np.fft.irfft(np.fft.rfft(rng.standard_normal(len(t))) * gain)
        return y / y.std()

    def motor(freq, amounts, drift):
        # Shaft tones and load-dependent harmonics, with small pitch fluctuations.
        phase = freq * t + drift * (np.sin(tau * .75 * t) + .21 * np.sin(tau * 2.5 * t))
        y = np.zeros_like(phase)
        for i, gain in enumerate(amounts, 1):
            y += gain * np.sin(tau * (i * phase + rng.random()))
        return y

    def write(name, y):
        y = np.tanh(.39 * (y - y.mean()) / y.std())
        y -= y.mean()
        # Align the join with a low-energy low-slope crossing before Vorbis encoding.
        point = np.argmin(np.abs(y) + 2.1 * np.abs(y - np.roll(y, 1)))
        y = np.roll(y, -int(point))
        sf.write(folder / (name + ".ogg"), (.74 * y).astype("float32"), rate,
                 format="OGG", subtype="VORBIS", compression_level=.28)

    # Three blades, about 2,325 rpm. A little exhaust resonating below the
    # blade-passage tone helps locate the plane even on a small speaker.
    prop = motor(38.75, [.16, .43, .71, .24, .12, .43, .11, .13, .23, .05, .06, .13], .063)
    wash = air(270, 162) * .17 + air(1210, 770) * .075 + air(3950, 1650) * .018
    prop += wash * (.85 + .38 * np.sin(tau * 116.25 * t))
    prop += .07 * motor(612.75, [1, .47, .24], .31)
    write("Propeller", prop)

    # Four-blade beating with a softer secondary rotor and turbine.
    cycle = (t * 18 + .04 * np.sin(tau * .75 * t)) % 1
    blade = (.61 + .39 * np.cos(tau * 4.5 * t)) * (1 - cycle) ** 2.8
    chop = motor(18, [.035, .12, .41, .61, .32, .27, .21, .29, .13], .026)
    chop += (air(143, 82) * .81 + air(816, 516) * .61 + air(3620, 1840) * .13) * (.13 + 1.94 * blade)
    chop += motor(93.25, [.186, .093, .032], .081) + motor(834.5, [.074, .034, .024], .31)
    write("Rotor", chop)

    # Deep chug, gear whine, and rattling sheet metal. The same sound bank
    # is pitched lower on a slow working vehicle than on a passing train.
    exhaust = motor(15.75, [.02, .11, .38, .52, .31, .68, .14, .26, .12, .28, .17, .11], .02)
    exhaust += (.58 + .28 * np.sin(tau * 7.75 * t)) * (air(126, 62) * .65 + air(492, 242) * .26)
    exhaust += (.38 + .62 * (1 - ((5.5 * t) % 1)) ** 4) * air(1510, 840) * .206
    exhaust += motor(314.5, [.17, .083, .039], .11)
    write("Diesel", exhaust)
