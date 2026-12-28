using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Itinerary;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Geometry belongs to the streamed tile. A gap cuts the render and contact
    // ribbons in the same interval. Nothing is spawned by the car in mid-air.
    public sealed partial class Sector
    {
        Flight leap;
        int stamp;
        static readonly Color Brass = Hex(0xffbe3a),
            Marine = Hex(0x134754),
            Aqua = Hex(0x6ad6bf);

        bool ClearSite(int side, int i)
        {
            if (stamp < 0)
                return false;
            if (side == 0 || plan.card.Secret && plan.card.region == 0)
                return leap.Active || i >= 2 && i <= 46;
            if (plan.card.Clue)
                return i >= 3 && i <= 45;
            return leap.Active || i >= 5 && i <= 43;
        }

        void SpecialSite(Shapes b)
        {
            var c = plan.card;
            b.finish = 0;
            if (leap.Active)
            {
                Ravine(b);
                return;
            }
            int station = c.Clue ? StageCard.Marker : c.Stamp(stamp);
            int i = (station - number * Length) / Stride;
            var row = rows[i];
            ClearingArt(b, row.p);
            var up = Vector3.up;
            var q = row.Facing(plan);
            var centre = c.Clue ? Land(1, i, 3.54f) : row.At(c.Lane(stamp));
            float w = c.Clue ? 2.99f : 2.55f;
            void Bar(Vector3 p, Vector3 size, Color colour, float angle = 0) =>
                b.Box(centre + q * p, size, colour, q * Quaternion.Euler(0, 0, angle));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = w * side;
                Bar(new(x, 1.96f, 0), new(.16f, 4.35f, .2f), Marine);
                Bar(new(x, .23f, 0), new(.32f, .54f, .43f), Brass);
                for (int j = 0; j < 4; j++)
                    Bar(new(x, 1.31f + j * .52f, 0), new(.2f, .28f, .22f), cream);
                Bar(new(x + side * .26f, 3.05f, 0), new(.51f, 1.97f, .075f), Brass);
                Bar(new(x * .76f, 3.95f, 0), new(.1f, 1.48f, .1f), Marine, side * 46);
            }
            Bar(new(0, 4.14f, 0), new(w * 2 + .34f, .18f, .31f), Marine);
            Bar(new(0, 4.14f, -.21f), new(1.48f, 1.48f, .133f), Brass, 45);
            Bar(new(0, 4.14f, -.29f), new(1.07f, 1.07f, .065f), Marine, 45);
            Bar(new(0, 4.14f, -.36f), new(.68f, .68f, .068f), Brass, 45);
            Bar(new(0, .026f, 0), new(w * 2, .031f, .55f), Brass);
            if (c.Clue)
            {
                for (int n = 0; n < 20; n++)
                {
                    int k = 5 + n * 2;
                    var p = Land(1, k, 3.55f * SmoothStep(0, 1, 1 - Abs(k - 24) / 20f));
                    b.Box(p + up * .039f, new Vector3(.38f, .06f, 1.69f), Brass, rows[k].Facing(plan));
                }
                for (int k = 4; k <= 14; k += 5)
                {
                    var p = Land(1, k, .73f);
                    b.Box(p + up, new Vector3(.1f, 2.1f, .12f), Marine, q);
                    b.Box(p + up * 2, new Vector3(.78f, .78f, .089f), Brass, q * Quaternion.Euler(0, 0, 45));
                    b.Box(
                        p + up * 2 - row.fwd * .06f,
                        new Vector3(.42f, .42f, .09f),
                        Marine,
                        q * Quaternion.Euler(0, 0, 45)
                    );
                }
                return;
            }
            for (int k = 0; k < 6; k++)
            {
                var m = rows[i - 3 - k * 3];
                float l = c.Lane(stamp);
                b.Box(m.At(l) + up * .045f, new(.26f, .047f, 1.72f), Brass, m.Facing(plan));
            }

            var p1 = Land(1, i, 18);
            var rng = new Dice(plan.seed + stamp * 11);
            if (c.region == 0)
                return;
            if (c.region == 1)
            {
                {
                    var p = Land(1, i, 5.9f);
                    for (int j = 0; j < 4; j++)
                    for (int k = 0; k < 5 - j; k++)
                    {
                        var v = p + row.side * ((k + j * .5f - 2) * .73f) + up * (.32f + j * .59f);
                        b.Tube(v - row.fwd * 6, v + row.fwd * 6, .37f, .37f, Hex(0x693c28));
                        b.Tube(v - row.fwd * 6.02f, v - row.fwd * 6.04f, .3f, .3f, Hex(0xedbc83));
                    }
                }
                Botany.Hut(b, p1, q, 1.6f, Hex(0x87554a));
            }
            else if (c.region == 2 || c.region == 4)
            {
                var snow = c.region == 4;
                // Follow the shoulder in strips. Uneven margins and broken
                // ripples keep the lake from reading as a rectangular slab.
                var baseColor = snow ? Hex(0x82c4d6) : Hex(0xffdeae);
                for (int side = 0; side < 2; side++)
                {
                    Vector3 Surface(int n, int band)
                    {
                        float taper = SmoothStep(0, 1, InverseLerp(12, 18, Abs(n - 24)));
                        float rim = 5.1f + .67f * Cos(.89f * n + stamp) + 9.56f * taper;
                        float far = 37 + 2 * Sin(n * .786f + side) - 19 * taper;
                        float d = Lerp(rim, far, band * .25f);
                        return Land(side, n, d) + up * .072f;
                    }
                    for (int k = 6; k < 42; k++)
                    for (int band = 0; band < 4; band++)
                    {
                        float value = 1 + .016f * Sin(k * .76f + band * 2.7f);
                        b.Quad(
                            Surface(k, band),
                            Surface(k + 1, band),
                            Surface(k + 1, band + 1),
                            Surface(k, band + 1),
                            baseColor * value
                        );
                    }
                    for (int k = 0; k < (side == 1 ? 22 : 14); k++)
                    {
                        var p = Land(side, rng.N(28) + 10, side == 0 ? rng.R(32, 40) : rng.R(12, 40));
                        b.Boulder(
                            p,
                            new(rng.R(1, 4), rng.R(.76f, side == 0 ? 2.45f : 5.5f), rng.R(2, 7)),
                            snow ? Hex(0xc9ecf7) : Hex(0xfaf1d4),
                            5
                        );
                    }
                }
                if (c.Clearing(stamp) is not (Activity.SaltFlats or Activity.Yacht))
                    return;
                var pool = row.p + new Vector3(-23, -.328f, 0);
                for (int track = -1; track <= 1; track += 2)
                {
                    Vector3 Point(float a, float line) =>
                        pool
                        + new Vector3(
                            (track * 2.11f + (snow ? 8.42f : 8.85f) + line) * Cos(a),
                            0,
                            (track * 2.11f + (snow ? 22 : 23) + line) * Sin(a)
                        );
                    for (int k = 0; k < 52; k++)
                    {
                        float a = k * 2 * PI / 52;
                        float next = (k + 1) * 2 * PI / 52;
                        b.Quad(
                            Point(a, 0),
                            Point(a, .123f),
                            Point(next, .123f),
                            Point(next, 0),
                            snow ? Hex(0xd0f9fc) : Hex(0xdfb07d)
                        );
                    }
                }
            }
            else if (c.region == 3)
            {
                if (c.Clearing(stamp) != Activity.Radar)
                {
                    Botany.Hut(b, p1, q, 1.56f, Marine);
                    return;
                }
                var mast = row.p + new Vector3(-19, -.42f, 8);
                b.Box(mast + up * 1.22f, new(4.2f, 2.77f, 4.2f), Marine);
                b.Tube(mast, mast + up * 18, 1.1f, .38f, signal, 7);
                b.finish = 6;
                b.Box(mast + up * 18, new(.52f, .7f, .52f), signal);
                b.finish = 0;
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tube(mast + up * 11, mast + new Vector3(0, 0, s * 7), .063f, .063f, Marine, 4);
                    b.Box(mast + new Vector3(0, .29f, s * 7), new(1, .7f, 1), Brass);
                }
                Botany.Hut(b, p1, q, 1.62f, Marine);
                for (int k = 0; k < 5; k++)
                    b.Tube(
                        mast + up * (2 + k * 3.32f),
                        mast + up * (3.47f + k * 3.32f),
                        1.2f - k * .17f,
                        1.14f - k * .17f,
                        cream,
                        7
                    );
            }
            else
            {
                Botany.Hut(b, p1, q, 1.8f, Marine);
                Botany.Wind(b, Land(0, 10, 34), ref rng);
            }
        }

        void ApproachArrows(Shapes b)
        {
            var j = plan.card.Nearby(number * Length + 48);
            if (!j.Active)
                return;
            for (int i = 0; i < Steps; i++)
            {
                var row = rows[i];
                int d = j.at - row.s;
                if (d > 112 || d < 0)
                    continue;
                var q = row.Facing(plan);
                for (int k = -1; k <= 1; k += 2)
                {
                    if (d % 8 == 0)
                    {
                        var p = row.At(k * (row.half + .11f));
                        b.Box(p + Vector3.up * .89f, new(.13f, 2.1f, .16f), Marine, q);
                        b.Box(p + Vector3.up * 1.39f, new(.22f, 1.1f, .24f), d < 45 ? signal : Brass, q);
                    }
                    if (d <= 40 && d % 6 == 0)
                    {
                        float x = k * 1.17f;
                        b.Box(
                            row.p + q * new Vector3(x, .045f, -.64f),
                            new(2.85f, .042f, .59f),
                            d < 13 ? cream : Brass,
                            q * Quaternion.Euler(0, k * 28, 0)
                        );
                    }
                }
            }
        }

        void Ravine(Shapes b)
        {
            int i = (leap.at - number * Length) / Stride;
            int k = i + leap.gap / Stride;
            var edge = rows[i];
            var landRow = rows[k];
            var up = Vector3.up;
            var centre = (edge.p + landRow.p) * .5f;
            int region = leap.theme;
            var rock = Hex(
                region == 2 ? 0xa64f35
                : region == 1 ? 0x535243
                : 0x525866
            );
            var line = Hex(region == 2 ? 0xdf8653 : 0x848692);
            var floor =
                centre
                - up
                    * (
                        region == 0 ? Flight.RailDepth
                        : region == 3 ? 43
                        : 27
                    );
            var r = new Dice(plan.seed ^ leap.at);
            for (int j = 0; j < 2; j++)
            {
                int row = j == 0 ? i : k;
                for (int side = 0; side < 2; side++)
                {
                    var prev = rows[row].p;
                    for (int n = 0; n < BandCount; n++)
                    {
                        var cur = Land(side, row, bands[n]);
                        Vector3 Sink(Vector3 p) => new Vector3(p.x, floor.y - 3, p.z);
                        b.Quad(prev, cur, Sink(cur), Sink(prev), n % 3 == 0 ? rock : Color.Lerp(rock, line, .21f));
                        prev = cur;
                    }
                    for (int seg = 0; seg < 18; seg++)
                    {
                        var foot = Land(side, row, 3 + seg * 6);
                        b.Boulder(
                            foot - up * 18,
                            new Vector3(r.R(4, 8), 17.85f, r.R(2, 4)),
                            rock * r.R(.73f, 1.22f),
                            6
                        );
                    }
                    var basePos = Land(side, row, .39f);
                    b.Box(basePos + up * 2.9f, new(.21f, 6, .22f), Marine);
                    for (int m = 0; m < 3; m++)
                        b.Box(basePos + up * (2.18f + m * 1.2f), new(.266f, .74f, .25f), cream);
                    int sign = side == 0 ? -1 : 1;
                    b.Box(
                        basePos + up * 4.5f + Vector3.right * (.73f * sign),
                        new(1.29f, 2.7f, .08f),
                        j == 0 ? signal : Aqua
                    );
                    for (int m = 0; m < 3; m++)
                        b.Box(
                            basePos
                                + up * (3.8f + .57f * m)
                                + Vector3.right * (.73f * sign)
                                - Vector3.forward * .07f,
                            new(.85f, .23f, .08f),
                            cream,
                            Quaternion.Euler(0, 0, -24)
                        );
                }
                var deck = rows[row].p;
                float inward = j == 0 ? 1 : -1;
                // The first ledge is visible under the car just as the far bank
                // comes into view. Give each crossing a distinct silhouette.
                if (region == 2)
                {
                    for (int n = 0; n < 6; n++)
                    {
                        float depth = 2 + n * 3.1f;
                        b.Box(
                            deck + new Vector3(0, -depth, inward * .56f),
                            new(38 - n, n % 2 == 0 ? .79f : 1.75f, 1.58f),
                            n % 3 == 0 ? Hex(0xfaa965) : Hex(0xbf673e)
                        );
                    }
                }
                else if (region == 1 || region == 4)
                {
                    bool ice = region == 4;
                    for (int n = -11; n <= 11; n++)
                    {
                        float h = r.R(8, 20);
                        float x = n * .9f;
                        var p = deck + new Vector3(x, -.95f, inward * .63f);
                        if (ice || Abs(n) >= 5)
                            b.Tube(
                                p,
                                p + new Vector3(.3f, -h, inward * 1.35f),
                                .86f,
                                ice ? .1f : .67f,
                                (ice ? Hex(0xbde7fa) : Hex(0x71442b)) * r.R(.76f, 1.09f),
                                5
                            );
                        else
                            b.Box(
                                p + new Vector3(0, -11, inward * .23f),
                                new(.94f, 22, .45f),
                                n % 3 == 0 ? Hex(0xe4fdff) : Hex(0x7ed2dc)
                            );
                    }
                    if (!ice)
                        for (int n = 1; n < 4; n++)
                            b.Box(
                                deck + new Vector3(0, -n * 2.35f, inward * 1.67f),
                                new(19, .35f, .48f),
                                Hex(0x633822)
                            );
                }
                else if (region == 3)
                {
                    for (int n = -3; n <= 3; n++)
                    {
                        var foot = deck + new Vector3(2.5f * n, -1, inward * .46f);
                        b.Box(foot - up * 18, new(.58f, 36, .48f), line);
                        for (int t = 0; t < 3; t++)
                        {
                            var v = foot - up * (t * 5);
                            b.Tube(v, v + new Vector3(n > 0 ? -2.5f : 2.5f, -5, 0), .19f, .19f, signal, 4);
                        }
                    }
                    b.Box(deck + new Vector3(0, -6, inward * .64f), new(16, .49f, .65f), signal);
                    b.Box(deck + new Vector3(0, -11, inward * .64f), new(16, .49f, .65f), signal);
                }
                b.Box(deck - up * .46f, new(15.1f, .89f, .74f), Marine);
                for (int m = -8; m <= 8; m++)
                    b.Box(
                        rows[row].p + new Vector3(m * .85f, -.18f, 0),
                        new(.835f, .35f, .89f),
                        m % 2 == 0 ? Brass : InkBlue
                    );
            }
            b.Box(
                floor,
                new(570, 1, leap.gap + 1),
                Hex(
                    region == 2 ? 0xdc975f
                    : region == 0 ? 0x8c835e
                    : 0x338b9f
                )
            );
            if (region == 0)
            {
                for (int j = -1; j <= 1; j += 2)
                    b.Box(floor + new Vector3(0, .63f, j * 1.02f), new(322, .19f, .15f), InkBlue);
                for (int j = -30; j <= 30; j++)
                    b.Box(floor + new Vector3(j * 1.77f, .48f, 0), new(.31f, .18f, 3.19f), rock);
                // The locomotive and cars share one moving mesh in RoadLife.
            }
            else
            {
                for (int n = 0; n < 28; n++)
                {
                    float x = r.R(16, 123) * (n % 2 == 0 ? 1 : -1);
                    var p = floor + new Vector3(x, 0, r.R(-leap.gap * .45f, leap.gap * .45f));
                    if (region == 2)
                        Botany.Butte(b, p, r.R(14, 37), r.R(4, 8), ref r);
                    else
                    {
                        float height = r.R(.7f, 8);
                        b.Boulder(p, new(5, height, 3.5f), rock, 5);
                        if (region != 3)
                            Botany.Fir(
                                b,
                                p + up * (height * .65f),
                                r.R(9, 24),
                                Pines[n % Pines.Length],
                                region == 4,
                                ref r
                            );
                    }
                }
                if (region == 3 || region == 4)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var pin = centre + new Vector3(17 * side, 10, 0);
                        b.Box(pin - up * 26, new(2.12f, 52, 2.43f), line);
                        for (int n = 0; n < 6; n++)
                        {
                            float end = side * (8 + n * 3.4f);
                            b.Tube(pin, edge.p + new Vector3(end, .46f, 0), .087f, .087f, Brass);
                            b.Tube(pin, landRow.p + new Vector3(end, .46f, 0), .087f, .087f, Brass);
                        }
                    }
                if (region == 1)
                    for (int side = -1; side <= 1; side += 2)
                        b.Box(landRow.p + new Vector3(18 * side, -14, -.38f), new(7, 25, 1.28f), Hex(0xacdadd));
            }
        }
    }
}
