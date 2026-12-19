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
            if (plan.card.Clue)
                return side == 1 && i >= 3 && i <= 45;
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
            var p0 = Land(0, i, 16);
            var p1 = Land(1, i, 18);
            var rng = new Dice(plan.seed + stamp * 11);
            if (c.region == 0)
            {
                // A retired propeller plane, hangar and runway lamps.
                var rot = q * Quaternion.Euler(0, -53, 0);
                Vector3 P(float x, float y, float z) => p0 + rot * new Vector3(x, y, z);
                b.Tube(P(0, 1.36f, -4), P(0, 1.36f, 2.8f), .27f, .87f, cream, 8);
                b.Tube(P(0, 1.36f, 2.8f), P(0, 1.36f, 3.53f), .87f, .62f, signal, 8);
                b.Box(P(0, 1.07f, .36f), new(12, .21f, 1.75f), Brass, rot);
                b.Box(P(0, 1.82f, .83f), new(1.16f, .95f, 1.65f), Marine, rot);
                b.Box(P(0, 2.13f, -3.64f), new(.19f, 1.78f, 1.08f), signal, rot);
                b.Box(P(0, 1.34f, -3.51f), new(4.4f, .12f, 1.01f), cream, rot);
                b.Box(P(0, 1.36f, 3.62f), new(2.85f, .17f, .12f), InkBlue, rot * Quaternion.Euler(0, 0, 34));
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Tube(P(side, .38f, 1), P(side * 1.25f, .38f, 1), .42f, .42f, InkBlue);
                    b.Box(P(side * 5.69f, 1.08f, .36f), new(.66f, .22f, 1.75f), signal, rot);
                }
                Botany.Hut(b, p1, q, 2.45f, Hex(0x788b91));
                for (int k = 6; k <= 42; k += 3)
                for (int j = 0; j < 2; j++)
                    b.Box(Land(j, k, .22f) + up * .094f, new(.28f, .24f, .24f), j == 0 ? Aqua : signal);
            }
            else if (c.region == 1)
            {
                for (int side = 0; side < 2; side++)
                {
                    var p = Land(side, i, 5.9f);
                    for (int j = 0; j < 4; j++)
                    for (int k = 0; k < 5 - j; k++)
                    {
                        var v = p + row.side * ((k + j * .5f - 2) * .73f) + up * (.32f + j * .59f);
                        b.Tube(v - row.fwd * 6, v + row.fwd * 6, .37f, .37f, Hex(0x693c28));
                        b.Tube(v - row.fwd * 6.02f, v - row.fwd * 6.04f, .3f, .3f, Hex(0xedbc83));
                    }
                }
                Botany.Hut(b, p0, q, 1.6f, Hex(0x87554a));
            }
            else if (c.region == 2 || c.region == 4)
            {
                bool snow = c.region == 4;
                for (int side = 0; side < 2; side++)
                {
                    for (int k = 9; k < 39; k++)
                    {
                        Vector3 S(int n, float dist) => Land(side, n, dist) + up * .073f;
                        b.Quad(S(k, 3), S(k + 1, 3), S(k + 1, 36), S(k, 36), snow ? Hex(0x80c4da) : Hex(0xffdeb2));
                    }
                    for (int k = 0; k < 22; k++)
                    {
                        var p = Land(side, rng.N(28) + 10, rng.R(12, 40));
                        b.Boulder(
                            p,
                            new(rng.R(1, 4), rng.R(.76f, 5.5f), rng.R(2, 7)),
                            snow ? Hex(0xc9ecf7) : Hex(0xfaf1d4),
                            5
                        );
                    }
                }
            }
            else if (c.region == 3)
            {
                var mast = p1;
                b.Tube(mast, mast + up * 21, 1.1f, .38f, signal, 7);
                for (int k = 0; k < 5; k++)
                    b.Tube(
                        mast + up * (2 + k * 4),
                        mast + up * (3.47f + k * 4),
                        1.2f - k * .17f,
                        1.14f - k * .17f,
                        cream,
                        7
                    );
                var dish = Quaternion.Euler(-22, -104, 0) * Vector3.forward;
                var pivot = mast + up * 16;
                b.Tube(pivot, pivot + dish * 2.75f, 1, 4.23f, cream, 13);
                b.Tube(pivot + dish * 2.78f, pivot + dish * 5.86f, .14f, .12f, Marine);
                b.Boulder(pivot + dish * 5.86f, Vector3.one * .76f, signal);
            }
            else
            {
                Botany.Hut(b, p1, q, 1.8f, Marine);
                for (int n = 0; n < 3; n++)
                    Botany.Wind(b, Land(0, 8 + 14 * n, 21 + n * 7), ref rng);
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
                        region == 0 ? 10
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
                for (int j = -5; j <= 6; j++)
                {
                    var p = floor + Vector3.right * (j * 12.7f - 4.1f);
                    b.Box(p + up * 1.36f, new(12.45f, .69f, 3.12f), InkBlue);
                    b.Box(
                        p + up * 3,
                        new(11.9f, 2.98f, 3.24f),
                        j == 0 ? signal
                            : j % 2 == 0 ? cream
                            : Marine
                    );
                    b.Box(p + up * 4.54f, new(12.19f, .23f, 3.42f), rock);
                    if (j == 0)
                    {
                        b.Box(p + up * 4.21f, new(5.2f, 2.17f, 3.21f), Brass);
                        b.Box(p + up * 4.64f, new(5.24f, .86f, 3.3f), Marine);
                    }
                    for (int m = -3; m <= 3; m++)
                        b.Box(p + new Vector3(m * 1.56f, 3.63f, -1.64f), new(1.28f, 1.01f, .06f), Hex(0x274152));
                    for (int w = -1; w <= 1; w += 2)
                        b.Tube(
                            p + new Vector3(w * 4.9f, 1, -1.49f),
                            p + new Vector3(w * 4.9f, 1, 1.49f),
                            .62f,
                            .62f,
                            InkBlue
                        );
                }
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
