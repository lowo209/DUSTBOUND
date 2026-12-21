"""Six original instrumental arrangements for DUSTBOUND's career.
Run this directly to rebuild the streaming music in an empty directory.
"""

import argparse
from pathlib import Path

from orchestra import Score


def sunfields(out):
    s = Score("PostmarkedGold", "Postmarked Gold", 0, 112, 56, swing=0.19, space=1.48, duck=0.11)
    # D major. The dobro answers the acoustic lines. The bridge moves to B minor.
    D = 38, (50, 57, 62, 66, 69)
    G = 31, (50, 55, 59, 62, 67)
    A = 33, (52, 57, 61, 64, 69)
    Bm = 35, (50, 54, 59, 62, 66)
    Em = 40, (52, 55, 59, 64, 67)
    F = 42, (50, 57, 62, 66, 69)
    verse = [D, D, G, D, Bm, A, G, A]
    refrain = [G, A, D, Bm, G, F, Em, A]
    bridge = [Bm, F, G, D, Em, G, A, A]
    plan = [verse, verse, refrain, verse, bridge, refrain, verse]
    answer = [
        [(0, 69, 3, 2), (4, 66, 1), (6, 62, 6), (13, 64, 2)],
        [(0, 66, 7), (10, 64, 2), (12, 62, 3)],
        [(1, 67, 3, 2), (6, 71, 2), (8, 74, 6)],
        [(0, 69, 6, 2), (7, 66, 2), (10, 62, 2), (12, 57, 2)],
        [(0, 59, 2), (3, 62, 2), (6, 66, 6, 2), (12, 69, 2)],
        [(0, 64, 5), (6, 61, 2), (10, 57, 3)],
        [(0, 59, 2), (4, 62, 5, 2), (12, 67, 2)],
        [(0, 64, 7), (10, 61, 2), (13, 64, 2)],
    ]
    open_road = [
        [(0, 71, 5, 2), (6, 69, 2), (9, 67, 5)],
        [(0, 69, 3), (4, 73, 4), (10, 76, 4, 2)],
        [(0, 78, 8, 2), (10, 76, 2), (12, 74, 3)],
        [(2, 71, 2), (4, 69, 3), (8, 66, 6)],
        [(0, 67, 3), (4, 71, 5, 2), (10, 74, 4)],
        [(0, 69, 6), (7, 66, 3), (12, 62, 2)],
        [(0, 67, 5), (6, 66, 2), (10, 64, 4)],
        [(0, 61, 3), (4, 64, 4), (10, 69, 5, 2)],
    ]
    for bar in range(s.bars):
        s.bar = bar
        section, i = divmod(bar, 8)
        bass, keys = plan[section][i]
        chorus = section in (2, 5)
        light = (section == 0 and i < 2) or (section == 4 and i <= 3)
        s.chorus(i, 0.75 if light else 1.0)
        # Alternating thumb and staggered upstrokes on opposite sides.
        roll = (0, 2, 1, 3, 4, 2, 1, 3) if i % 2 == 0 else (1, 3, 4, 2, 0, 1, 2, 4)
        for k, finger in enumerate(roll):
            s.note("steel", keys[finger], k * 2, 3.6, 0.124 if k % 2 else 0.174, -0.53, 0.125)
        for pos, span, vel in (
            (0, 3.5, 0.15),
            (6, 1.4, 0.11),
            (8, 3.5, 0.145),
            (12, 1.65, 0.121),
            (15, 0.81, 0.085),
        ):
            s.chord(
                "steel",
                keys[1:] if pos % 4 == 0 else keys[2:][::-1],
                pos,
                span,
                vel,
                0.47,
                0.12,
                0.21,
                0.051,
            )
        if chorus or section in (3, 4):
            s.chord("organ", keys[1:4], 0, 15, 0.104, 0.03, 0.31, 0.46)
        if not light or i >= 2:
            for pos, key, span in [
                (0, bass, 4.7),
                (6, bass + 12, 1.1),
                (8, bass + 7, 3.4),
                (12, bass, 2.0),
            ]:
                s.note("pbass", key, pos, span, 0.39 if pos in (0, 8) else 0.265, wet=0.025)
            if i % 2:
                target = plan[section][(i + 1) % 8][0]
                s.note("pbass", target - 1, 15, 0.79, 0.29, wet=0.018)
        if section == 4:
            for k, finger in enumerate((2, 3, 4, 3)):
                s.note("piano", keys[finger] + 12, k * 4, 5, 0.167, 0.15, 0.24, 0.20)
        elif section != 1 or i % 2 == 1:
            s.lick(
                "slide",
                (open_road if chorus else answer)[i],
                0.205 if chorus else 0.172,
                0.073,
                0.236,
                0.152,
            )
        if section in (1, 3, 5, 6) and i % 2 == 0:
            s.lick(
                "pluck", [(7, keys[1], 1), (9, keys[2], 1), (11, keys[4], 1), (14, keys[3], 1)], 0.165, 0.29
            )
        for step in (0, 6, 8, 14) if not light else (0, 8):
            s.hit("kick", step, 0.568 if step % 4 == 0 else 0.344, wet=0.04)
        for step in (4, 12):
            s.hit("rim" if light else "snare", step + 0.055, 0.39, 0.03, 0.146)
            if chorus:
                s.hit("clap", step + 0.079, 0.166, -0.26, 0.21)
        for k in range(8):
            s.hit("ride" if chorus and k % 4 == 0 else "hat", k * 2, 0.081 if k % 2 else 0.111, -0.33, 0.12)
        for k in range(16):
            s.hit("shaker", k, 0.058 if k % 4 == 2 else 0.026, 0.56)
        if i in (3, 7):
            for step, name in [(13, "snare"), (14, "tom"), (15, "floor")]:
                s.hit(name, step, 0.208 + 0.071 * (step - 13), (step - 14) * 0.32)
    s.render(out, 0.205)


def cedar(out):
    s = Score("Understory", "Understory", 1, 96, 48, swing=0.29, space=1.83, delay=0.75, duck=0.16)
    Em = 40, (55, 59, 62, 66)
    A = 33, (55, 59, 61, 66)
    C = 36, (55, 59, 62, 64)
    B = 35, (54, 57, 62, 66)
    D = 38, (54, 57, 61, 64)
    G = 31, (54, 59, 62, 69)
    F = 42, (52, 57, 61, 64)
    v = [Em, A, Em, A, C, B, Em, B]
    c = [C, D, Em, G, C, D, F, B]
    plan = [v, v, c, [Em, B, G, A, Em, B, G, B], c, v]
    falling = [
        [(0, 76, 3), (3, 74, 1), (5, 71, 2), (10, 67, 1), (12, 64, 2)],
        [(2, 66, 2), (7, 69, 1), (10, 73, 3)],
        [(1, 71, 1), (3, 76, 4), (10, 74, 2), (14, 71, 1)],
        [(0, 69, 2), (6, 66, 1), (9, 64, 3)],
        [(2, 67, 3), (7, 71, 1), (10, 74, 2), (13, 76, 3)],
        [(3, 74, 3), (7, 71, 2), (11, 66, 2)],
        [(0, 64, 2), (3, 67, 1), (6, 71, 4), (11, 74, 1), (14, 71, 1)],
        [(1, 66, 1), (5, 62, 3), (12, 59, 2)],
    ]
    for bar in range(s.bars):
        s.bar = bar
        section, i = divmod(bar, 8)
        bass, chord = plan[section][i]
        full = section in (2, 4)
        quiet = section == 3 and i < 4
        s.chorus(i, 0.55)
        for step, length, volume in [(0, 5.4, 0.252), (7, 1.36, 0.12), (10, 4.6, 0.192)]:
            s.chord("keys", chord, step, length, volume, -0.23, 0.224, 0.29, 0.064)
        if full or quiet:
            s.chord("haze", chord, 0.12, 14, 0.118, 0.14, 0.27, 0.61)
            s.note("air", chord[2] + 12, 2, 5.2, 0.133, 0.14, 0.34, 0.28, 1)
            s.note("air", chord[0] + 12, 9.5, 5.1, 0.128, 0.18, 0.34, 0.28)
        if section != 1 or i % 2 == 0:
            s.lick("wood", falling[i], 0.174 if not full else 0.111, 0.36, 0.33, 0.24)
        if i % 2 == 1 and not quiet:
            for j in (0, 3, 5, 7, 11, 14):
                s.note("pluck", chord[(i + j) % 4], j, 0.92, 0.112, -0.54, 0.23, 0.09)
        if not quiet:
            for step, diff, dur in (
                (0, 0, 2.9),
                (3, 12, 1.2),
                (6, 0, 2.2),
                (9, 7, 1.1),
                (11, 10, 1.0),
                (14, 7, 1.6),
            ):
                if diff == 10 and bass in (36, 38, 31):
                    diff = 11
                s.note("round", bass + diff, step, dur, 0.441 if diff < 10 else 0.247, wet=0.02)
            for k in (0, 6, 9, 11) if i % 2 == 0 else (0, 3, 6, 10, 15):
                s.hit("kick", k, 0.59 if k in (0, 10) else 0.42, wet=0.035)
        for step in (4, 12):
            s.hit("rim" if quiet else "snare", step + 0.09, 0.388, -0.06, 0.16)
            s.hit("block", step + 0.039, 0.135, 0.37, 0.255)
        if i % 2:
            for k in (3, 7, 10, 15):
                s.hit("rim", k + 0.054, 0.112, -0.44)
        for k in range(16):
            if k % 4 != 0:
                s.hit("open" if k == 14 and not quiet else "hat", k, 0.107 if k % 2 == 0 else 0.049, 0.46)
        if i == 7:
            for k in (11, 13, 14, 15):
                s.hit("snare" if k < 14 else "tom", k, 0.21 + (k - 11) * 0.035, 0.12 * (k - 13))
    s.render(out, 0.209)


def copper(out):
    s = Score("Sirocco", "Sirocco", 2, 126, 64, swing=0.035, space=1.97, delay=0.5, duck=0.17)
    # E Phrygian dominant. The short-necked lute and tremolo guitar trade phrases.
    E = 40, (52, 59, 64, 68)
    F = 41, (53, 57, 60, 65)
    Dm = 38, (50, 57, 62, 65)
    Am = 33, (52, 57, 60, 64)
    v = [E, E, F, E, Dm, F, E, E]
    c = [Am, Dm, F, E, Am, Dm, F, E]
    forms = [v, v, c, v, [Dm, Am, Dm, Am, F, F, E, E], c, c, v]
    desert = [
        [(0, 64, 1), (2, 65, 1), (4, 68, 3, 1), (8, 69, 1), (10, 68, 2), (14, 65, 2)],
        [(0, 64, 4), (6, 59, 1), (9, 60, 1), (12, 59, 2)],
        [(0, 65, 2), (3, 69, 2), (6, 72, 4, 2), (12, 69, 3)],
        [(0, 68, 7, 1), (10, 65, 1), (12, 64, 3)],
        [(0, 62, 2), (3, 65, 3), (6, 69, 2), (8, 72, 3), (12, 74, 3, 2)],
        [(1, 72, 3), (6, 69, 2), (10, 65, 5)],
        [(0, 68, 2), (3, 69, 1), (4, 68, 3), (8, 65, 1), (10, 64, 4)],
        [(0, 59, 1), (2, 60, 1), (3, 59, 1), (6, 56, 1), (8, 52, 6)],
    ]
    reply = [
        [(0, 76, 5, 2), (6, 72, 4), (12, 69, 3)],
        [(0, 77, 3, 1), (4, 76, 2), (6, 74, 4), (12, 69, 2)],
        [(0, 72, 2), (3, 77, 2), (6, 81, 5), (12, 77, 2)],
        [(0, 76, 7, 3), (10, 71, 2), (12, 68, 2)],
        [(1, 69, 3), (4, 72, 2), (6, 76, 6)],
        [(0, 74, 3), (4, 69, 3), (8, 65, 5)],
        [(0, 65, 3), (4, 69, 2), (6, 72, 3), (12, 69, 3)],
        [(0, 68, 4), (6, 65, 2), (9, 64, 6)],
    ]
    for bar in range(s.bars):
        s.bar = bar
        section, i = divmod(bar, 8)
        bass, keys = forms[section][i]
        full = section in (2, 5, 6)
        dry = (section == 0 and i < 2) or (section == 4 and i < 5)
        s.chorus(i, 0.84)
        if not dry:
            for step in (0, 6, 12):
                s.hit("kick", step, 0.626 if step == 0 else 0.498, wet=0.026)
            for k, shift in ((0, 0), (3, 7), (6, 0), (9, 12), (12, 0), (14, 7)):
                s.note(
                    "pbass", bass + shift, k, 1.4 if shift else 2.85, 0.293 if shift else 0.401, wet=0.038
                )
            for step in (4, 12):
                s.hit("clap", step + 0.05, 0.305, -0.1, 0.201)
                if full:
                    s.hit("snare", step, 0.252, 0.06, 0.147)
        for k in (0, 3, 6, 8, 11, 12, 14):
            low = k in (0, 6, 12)
            s.hit("doum" if low else "tek", k, 0.35 if low else 0.173, -0.25 if low else 0.319, 0.182)
        for k in range(16):
            s.hit("shaker", k, 0.099 if k in (0, 6, 12) else 0.044, -0.54)
            if k % 4 == 2 and not dry:
                s.hit("open" if i % 2 and k == 14 else "hat", k, 0.113, 0.386)
        for step in (0, 6, 12):
            s.chord("oud", keys[:3], step, 2.22, 0.177, -0.41, 0.18, 0.16, 0.046)
        if section in (3, 4, 6):
            s.chord("haze", keys[1:], 0, 14, 0.156, -0.17, 0.27, 0.45)
        if full:
            s.lick("twang", reply[i], 0.219, 0.016, 0.26, 0.255)
            for k in (2, 5, 8, 10, 14):
                s.note("oud", keys[(k + 1) % 4], k, 1.45, 0.116, 0.46, 0.22)
        elif section == 4:
            s.note("air", keys[2] + 12, 0, 8, 0.169, 0.21, 0.29, 0.33, 2)
            for k in (8, 9, 10, 11, 12, 13, 14):
                s.note("oud", keys[3], k, 0.91, 0.126, 0.19, 0.23)
        else:
            s.lick("oud", desert[i], 0.235, 0.09, 0.24, 0.218)
            if (i % 2 or section == 7) and section != 0:
                s.lick("twang", desert[i][-2:], 0.118, 0.44, 0.31, 0.224, 12)
        if i in (3, 7):
            for k in (10, 11, 13, 14, 15, 15.5):
                s.hit("tek" if k != 15 else "doum", k, 0.183, 0.44 if k % 2 else -0.44, 0.11)
    s.render(out, 0.21)


def high_pass(out):
    s = Score("ThinAir", "Thin Air", 3, 168, 80, space=2.14, delay=0.75, duck=0.39)
    # F minor, rolling breaks with a half-time middle eight and a final climbing answer.
    F = 29, (53, 60, 65, 68, 72)
    Db = 37, (53, 56, 61, 65, 68)
    Ab = 32, (51, 56, 60, 63, 68)
    Eb = 39, (51, 58, 63, 67, 70)
    Bb = 34, (53, 58, 61, 65, 68)
    Cm = 36, (51, 55, 60, 63, 67)
    main = [F, F, Db, Eb, Ab, Cm, Db, Eb]
    rise = [Db, Eb, F, Ab, Bb, Cm, Db, Eb]
    plan = [main, main, rise, main, rise, [Bb, Bb, F, F, Db, Db, Eb, Eb], main, rise, rise, main]
    summit = [
        [(0, 77, 5), (6, 80, 2), (9, 77, 2), (12, 72, 3)],
        [(0, 75, 5), (8, 72, 3), (12, 68, 2)],
        [(0, 73, 8), (10, 77, 2), (12, 80, 2)],
        [(0, 79, 3, 2), (4, 77, 2), (8, 75, 7)],
        [(2, 72, 4), (8, 68, 3), (12, 63, 3)],
        [(0, 67, 4), (6, 70, 2), (10, 72, 5)],
        [(0, 73, 2), (3, 72, 2), (6, 68, 2), (8, 65, 6)],
        [(0, 67, 3), (4, 70, 3), (8, 75, 5, 2)],
    ]
    for bar in range(s.bars):
        s.bar = bar
        section, i = divmod(bar, 8)
        bass, keys = plan[section][i]
        half = section == 5 or section == 0 and i < 4
        lift = section in (2, 4, 7, 8)
        s.chorus(i, 0.84 if not lift else 1.07)
        if half:
            s.hit("kick", 0, 0.66, wet=0.056)
            s.hit("clap", 8, 0.418, wet=0.262)
            s.note("sub", bass, 0, 13, 0.43, wet=0.01)
        else:
            for k in (0, 10) if not i % 2 else (0, 7, 10, 15):
                s.hit("kick", k, 0.718 if k in (0, 10) else 0.415, wet=0.027)
            for k in (4, 12):
                s.hit("snare", k, 0.551, 0.01, 0.115)
                s.hit("clap", k + 0.067, 0.224, -0.134, 0.172)
            for k in (3, 6, 9, 14):
                s.hit("snare" if k != 6 else "rim", k + 0.044, 0.079 if k != 9 else 0.131, -0.27)
            for k in range(8):
                s.hit("ride" if k == 0 and lift else "hat", k * 2, 0.14 if k % 2 else 0.105, -0.34)
                if (k + i) % 4:
                    s.hit("hat", k * 2 + 1, 0.054, 0.4)
            s.hit("open", 6 if i % 2 else 14, 0.124, 0.41)
            for step, semis, length in (
                (0, 0, 5.55),
                (6, 12 if i % 2 else 0, 2.4),
                (10, 0, 3.7),
                (14, 7, 1.6),
            ):
                s.note("reese", bass + semis, step, length, 0.412 if semis == 0 else 0.284, wet=0.012)
        s.chord("haze", keys[:4], 0.04, 15.2, 0.131, 0.04, 0.27, 0.73)
        if lift:
            for step in (0, 3, 6, 10, 12):
                s.chord(
                    "chord", keys[1:], step, 2.13 if step < 10 else 1.41, 0.165, 0.16, 0.19, 0.496, 0.029
                )
            s.note("horn", keys[4] + (12 if section == 8 else 0), 0, 6, 0.164, -0.117, 0.26, 0.24, 1)
            s.note("horn", keys[3], 8, 4, 0.135, -0.117, 0.23, 0.174)
        else:
            for k, finger in enumerate((0, 1, 3, 2, 4, 3, 2, 3)):
                s.note("spark", keys[finger], k * 2, 1.45, 0.121, 0.43 if k % 2 else -0.43, 0.22, 0.192)
            if section in (1, 3, 6, 9) or section == 0 and i < 4:
                s.lick("lead", summit[i], 0.184, 0.068, 0.244, 0.166)
        if section == 5:
            s.note("air", keys[3] + 12, 2, 9, 0.145, 0.03, 0.41, 0.34)
        if i == 7 and not half:
            for j in range(4):
                s.hit("snare", 12 + j, 0.147 + j * 0.065, -0.4 + j * 0.23)
                if section == 6 or section == 8:
                    s.hit("snare", 12.5 + j, 0.09 + 0.041 * j, 0.36)
    s.render(out, 0.21)


def frostline(out):
    s = Score("PolarHours", "Polar Hours", 4, 134, 64, swing=0.24, space=2.78, delay=0.75, duck=0.276)
    # A two-step groove in B minor. Leave gaps for the piano and the long bell tails.
    Bm = 35, (54, 59, 62, 69)
    G = 31, (54, 59, 62, 67)
    D = 38, (54, 57, 64, 69)
    A = 33, (52, 57, 61, 71)
    Em = 40, (55, 59, 64, 66)
    Fm = 42, (52, 57, 61, 66)
    v = [Bm, G, D, A, Bm, Em, G, Fm]
    chorus = [G, A, Bm, D, Em, Fm, G, A]
    plan = [v, v, chorus, v, [Bm, Bm, Fm, Em, G, G, D, A], chorus, chorus, v]
    snow = [
        [(0, 78, 4), (7, 74, 3), (11, 71, 2)],
        [(0, 69, 3), (4, 71, 4), (12, 66, 3)],
        [(2, 69, 4), (8, 76, 5)],
        [(0, 73, 2), (3, 74, 2), (7, 73, 5)],
        [(1, 71, 4), (6, 74, 5), (12, 78, 3)],
        [(0, 79, 7), (10, 78, 2), (13, 76, 2)],
        [(0, 74, 4), (8, 71, 4), (13, 67, 2)],
        [(2, 66, 3), (6, 69, 4), (12, 73, 2)],
    ]
    for bar in range(s.bars):
        s.bar = bar
        section, i = divmod(bar, 8)
        bass, keys = plan[section][i]
        floating = section == 4 or section == 0 and i < 4
        bright = section in (2, 5, 6)
        if i == 7:
            s.chorus(i, 0.75)
        s.chord("haze", keys[:3], 0, 14.5, 0.156, -0.17, 0.265, 0.62)
        if not floating:
            for step in (0, 7, 10) if i % 2 == 0 else (0, 3, 9, 14):
                s.hit("kick", step, 0.689 if step == 0 else 0.498, wet=0.018)
            for k in (4, 12):
                s.hit("clap", k + 0.086, 0.34, -0.167, 0.195)
                s.hit("rim", k, 0.34, 0.164, 0.127)
            for step in (2, 5, 6, 8, 10, 11, 14, 15):
                s.hit("hat" if step != 6 else "open", step, 0.064 if step % 2 else 0.098, 0.47)
                if step != 8:
                    s.hit("shaker", step - 1, 0.055, -0.46, 0.18)
            for k, shift, hold in ((0, 0, 4.65), (7, 12, 1.21), (9, 0, 3.93), (14, 7, 1.28)):
                s.note(
                    "sub",
                    bass + shift,
                    k,
                    hold,
                    0.394 if not shift else 0.302,
                    wet=0.01,
                    bend=5 if k == 7 else 0,
                )
        else:
            s.note("sub", bass, 0.1, 12.5, 0.269, wet=0.01)
            s.hit("click", 12.07, 0.117, 0.26, 0.44)
        if bright:
            for step in (0, 3, 7, 10, 14):
                s.chord("glass", keys, step, 1.16 if step else 2.64, 0.152, -0.29, 0.26, 0.39)
            for step, key in [(0, keys[1] + 12), (6, keys[2] + 12), (11, keys[3])]:
                s.note("air", key, step, 4.72, 0.164, 0.031, 0.28, 0.27)
            for step in (1, 6, 13):
                s.note("bell", keys[(i + step) % 4] + 12, step, 2.7, 0.085, 0.54, 0.314, 0.22)
        else:
            s.chord("piano", keys, 0, 9.5, 0.237, -0.23, 0.224, 0.48, 0.073)
            for k in range(3):
                s.note("piano", keys[2 - k], 9 + k * 2, 3.43, 0.117, 0.237, 0.27)
            if section == 4:
                for k, n in enumerate((0, 2, 1, 3)):
                    s.note("bell", keys[n] + 12, 2 + k * 4, 6, 0.128, -0.37 + k * 0.22, 0.36, 0.34)
            else:
                s.lick("glass" if section == 3 else "bell", snow[i], 0.148, 0.27, 0.33, 0.244)
        if i in (3, 7) and not floating:
            for k in (11, 13, 14, 15):
                s.hit("rim", k, 0.139, 0.34 if k % 2 else -0.44, 0.237)
    s.render(out, 0.21)


def traverse(out):
    s = Score("RedlineReturn", "Redline Return", 5, 148, 72, space=1.5, delay=0.5, duck=0.142)
    # A minor. Double-tracked fifths, octave bass and a lead in thirds on the last lap.
    A = 33, (52, 57, 60, 64)
    F = 29, (53, 57, 60, 65)
    C = 36, (52, 55, 60, 64)
    G = 31, (50, 55, 59, 62)
    D = 38, (53, 57, 62, 65)
    E = 40, (52, 56, 59, 64)
    v = [A, A, F, G, A, C, D, E]
    c = [F, G, A, C, F, G, D, E]
    plan = [v, v, c, v, c, [D, F, A, C, D, F, E, E], v, c, c]
    riff = [
        [(0, 69, 3), (3, 72, 2), (6, 76, 5, 2), (12, 72, 3)],
        [(0, 69, 5), (7, 67, 1), (10, 64, 5)],
        [(0, 65, 3), (4, 69, 2), (6, 72, 4), (12, 77, 3, 2)],
        [(0, 74, 6), (8, 71, 2), (12, 67, 2)],
        [(0, 64, 2), (3, 69, 2), (6, 72, 3), (10, 76, 5)],
        [(0, 79, 6, 3), (8, 76, 3), (12, 72, 2)],
        [(0, 74, 5), (6, 72, 2), (10, 69, 4)],
        [(0, 68, 3), (4, 71, 2), (8, 76, 7, 2)],
    ]
    finish = [
        [(0, 77, 7), (8, 76, 3), (12, 72, 3)],
        [(0, 74, 3), (4, 79, 6, 2), (12, 74, 3)],
        [(0, 76, 6), (7, 72, 2), (10, 69, 5)],
        [(0, 67, 2), (3, 72, 3), (6, 76, 2), (10, 79, 4)],
        [(0, 81, 8, 2), (10, 79, 2), (12, 77, 2)],
        [(0, 79, 5), (6, 74, 3), (11, 71, 4)],
        [(0, 74, 2), (3, 72, 2), (6, 69, 4), (12, 65, 2)],
        [(0, 68, 3, 1), (4, 71, 3), (9, 76, 5, 2)],
    ]
    for bar in range(s.bars):
        s.bar = bar
        section, i = divmod(bar, 8)
        bass, keys = plan[section][i]
        full = section in (2, 4, 7, 8)
        rest = section == 5
        s.chorus(i, 0.6 if rest else 1.16)
        for k in (0, 8) if rest else ((0, 6, 8, 10, 14) if i % 2 == 0 else (0, 2, 6, 8, 11)):
            s.hit("kick", k, 0.69 if k % 4 == 0 else 0.474, wet=0.047)
        for k in [8] if rest else [4, 12]:
            s.hit("snare", k + 0.046, 0.53, 0.03, 0.17)
            if full:
                s.hit("clap", k + 0.073, 0.208, 0.26, 0.176)
        for k in range(8):
            s.hit(
                ("ride" if k % 2 == 0 else "open") if full else "hat",
                2 * k,
                0.139 if (k % 2 == 0 and not rest) else 0.083,
                -0.4,
            )
        if i in (3, 7):
            for k, name in enumerate(("snare", "tom", "tom", "floor")):
                s.hit(name, 12 + k, 0.306 + 0.045 * k, -0.52 + k * 0.34, 0.18)
        if rest:
            s.note("rockbass", bass, 0, 11, 0.297, wet=0.034)
            s.chord("piano", keys, 0.06, 12.5, 0.288, 0.18, 0.279, 0.64, 0.066)
            s.chord("haze", keys, 0, 15, 0.16, -0.09, 0.31, 0.75)
            for k, n in enumerate((0, 2, 3, 1)):
                s.note("steel", keys[n], k * 4 + 2, 6, 0.183, -0.37, 0.168, 0.234)
            continue
        for k in range(8):
            s.note(
                "rockbass",
                bass + (12 if k in (3, 7) else 0),
                2 * k,
                1.74,
                0.381 if k % 2 == 0 else 0.278,
                wet=0.027,
            )
        for step in (0, 6, 12) if full else (0, 3, 6, 8, 10, 12, 14):
            chug = not full and step in (3, 8, 10, 14)
            hold = 1.25 if chug else (3.4 if step == 12 else 5.57) if full else 2.26
            for side in (-1, 1):
                s.note(
                    "palm" if chug else "drive",
                    bass + 12 + side * 0.077,
                    step + 0.054 * side,
                    hold,
                    0.13 if chug else 0.181,
                    side * 0.84,
                    0.104,
                )
        if full:
            s.lick("lead", finish[i], 0.219, 0.039, 0.213, 0.202)
            s.chord("organ", keys, 0, 14.5, 0.127, -0.1, 0.242, 0.56)
            if section == 8:
                thirds = {
                    65: 69,
                    67: 71,
                    68: 71,
                    69: 72,
                    71: 74,
                    72: 76,
                    74: 77,
                    76: 79,
                    77: 81,
                    79: 83,
                    81: 84,
                }
                reply = [(k, 80 if i == 7 and n == 76 else thirds[n], d) for k, n, d, *_ in finish[i]]
                s.lick("twang", reply, 0.113, 0.233, 0.181, 0.093)
        elif section == 1 or i % 2 == 1 and section == 3:
            for k, n in enumerate((0, 1, 3, 2, 0, 2, 3, 1)):
                s.note("spark", keys[n], k * 2, 1.6, 0.157, -0.28 if k % 2 else 0.28, 0.214, 0.244)
        else:
            s.lick("lead", riff[i], 0.221, -0.04, 0.183, 0.157)
    s.render(out, 0.199)


SCORES = [sunfields, cedar, copper, high_pass, frostline, traverse]


def render_tour(target):
    for score in SCORES:
        score(target)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Render six original career themes.")
    parser.add_argument("destination", type=Path)
    target = parser.parse_args().destination
    if target.exists() and (not target.is_dir() or any(target.iterdir())):
        parser.error("Choose an empty output directory to keep the original clips intact.")
    target.mkdir(exist_ok=True, parents=True)
    render_tour(target)
