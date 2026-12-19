using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class CourseArt
    {
        void Deck(Knot a, Knot e, Fork line, int side)
        {
            float depth = line == Fork.Bridge ? 2.36f : 1.55f;
            var x = a.At(side * (a.half + .16f));
            var y = e.At(side * (e.half + .16f));
            var colour = line == Fork.Bridge ? Red : Steel;
            b.Quad(x, y, y - up * depth, x - up * depth, colour);
            b.Quad(x - up * depth, y - up * depth, e.p - up * depth, a.p - up * depth, Steel);
            x += a.side * (side * .045f);
            y += e.side * (side * .045f);
            b.Quad(x - up, y - up, y - up * 1.24f, x - up * 1.24f, Sign(line));
            if (a.s % 40 == 0)
            {
                b.Box(a.p - up * 2.7f, new(a.half * 2.08f, 2.7f, 3.8f), colour, road.Facing(a.s, line));
                b.Box(x - up * 67, new(2.93f, 131.7f, 4.6f), Alloy);
                b.Box(x - up * 20, new(3.13f, 2.3f, 4.8f), colour);
            }
        }

        void Bore(Knot a, Knot e)
        {
            // A covered rock gallery with an open portal at either end. Lamps
            // and direction bands share the static batch, with no point lights.
            var q = road.Facing(a.s, Fork.Tunnel);
            for (int side = -1; side <= 1; side += 2)
            {
                var x = a.At(side * (a.half + .16f));
                var y = e.At(side * (e.half + .16f));
                var top = a.p + up * 10.4f + a.side * (side * 2.1f);
                var next = e.p + up * 10.4f + e.side * (side * 2.1f);
                Color lining = a.s % 16 < 2 ? Hex(0x535f70) : Hex(0x283244);
                b.Quad(x, y, y + up * 7, x + up * 7, lining);
                b.Quad(x + up * 7, y + up * 7, next, top, lining * .78f);
                b.Quad(top, next, e.p + up * 10.4f, a.p + up * 10.4f, Steel);
                b.Quad(
                    x - a.side * (side * .04f) + up * .09f,
                    y - e.side * (side * .04f) + up * .09f,
                    y - e.side * (side * .04f) + up * 1.17f,
                    x - a.side * (side * .04f) + up * 1.17f,
                    Steel
                );
                b.finish = 8;
                b.Quad(
                    x - a.side * (side * .08f) + up * 1.17f,
                    y - e.side * (side * .08f) + up * 1.17f,
                    y - e.side * (side * .08f) + up * 1.34f,
                    x - a.side * (side * .08f) + up * 1.34f,
                    Sunburst
                );
                if (a.s % 10 == 0)
                {
                    b.finish = 6;
                    b.Box(x + up * 5.9f - a.side * (side * .17f), new(.24f, .24f, 5.7f), Hex(0xaeedff), q);
                    if (a.s % 20 == 0)
                        b.Box(x + up * 2.28f - a.side * (side * .09f), new(.24f, .94f, .19f), Sunburst, q);
                }
                b.finish = 0;
            }
        }

        // A broken ridgeline with two shelves, built at a coarser scale than
        // the driving surface so the faces read as large outcrops at speed.
        void Massif()
        {
            var rng = new Dice(81442);
            for (int side = -1; side <= 1; side += 2)
            {
                var old = new Vector3[6];
                var fresh = new Vector3[6];
                for (int s = SummitDivide.Portal; s <= SummitDivide.Exit; s += 16)
                {
                    var p = road.Arm(s, Fork.Tunnel).p;
                    float weight = SmoothStep(0, 1, Min(s - SummitDivide.Portal, SummitDivide.Exit - s) / 117f);
                    float height =
                        18 + weight * (96 + 27 * Sin(s * .039f) + 20 * Cos(s * .077f) + 9 * Sin(s * .23f));
                    float sideSpace =
                        side > 0
                            ? Min(43, road.Arm(s, Fork.Jump).p.x - p.x - 14)
                            : Min(87, p.x - road.Arm(s, Fork.Bridge).p.x - 21);
                    var dx = Vector3.right * side;
                    fresh[0] = p + up * height;
                    fresh[1] =
                        p + up * (height * (.73f + .12f * Sin(s * .107f))) + dx * (10 + weight * sideSpace * .18f);
                    fresh[2] = p + up * (height * .37f) + dx * (14 + weight * sideSpace * rng.R(.18f, .39f));
                    fresh[3] = p + up * rng.R(-5, 5) + dx * (16 + weight * (sideSpace - 16) * rng.R(.32f, .71f));
                    fresh[4] = p + dx * sideSpace * rng.R(.77f, 1) - up * 29;
                    fresh[5] = p + dx * sideSpace - up * 126;
                    if (s != SummitDivide.Portal)
                    {
                        for (int j = 0; j < 5; j++)
                        {
                            Color tone = j == 0 && weight > .74f ? Ice : Color.Lerp(Rock, Hex(0x456360), j * .11f);
                            b.Tri(old[j], fresh[j], fresh[j + 1], tone * rng.R(.75f, 1.17f));
                            b.Tri(old[j], old[j + 1], fresh[j + 1], tone * rng.R(.67f, 1.09f));
                        }
                    }
                    if (s > SummitDivide.Portal && s < SummitDivide.Exit)
                    {
                        var basePos = fresh[3] - up * 5;
                        b.Boulder(basePos, new(6, rng.R(17, 29), rng.R(12, 21)), Rock * rng.R(.76f, 1.21f), 6);
                        for (int j = 0; j < 4; j++)
                        {
                            var place = basePos + dx * rng.R(2, 5) + Vector3.forward * rng.R(-7, 7);
                            Botany.Fir(b, place, rng.R(12, 25), Pine * rng.R(.72f, 1.36f), false, ref rng, true);
                        }
                    }
                    (old, fresh) = (fresh, old);
                }
            }
            // Twin meltwater falls, visible down the left side of the jump.
            for (int h = 0; h < 2; h++)
            {
                var p = road.Main(road.jump.at + 16 + h * 32).p;
                p.x += 39;
                p.y = h == 0 ? 78 : 60;
                b.Boulder(p - new Vector3(10, 51, 0), new(9.49f, 67, 25), Rock, 7);
                b.Boulder(p - new Vector3(5, 7, 0), new(6.7f, 7.6f, 19), Rock, 7);
                b.Boulder(p - new Vector3(10, 3, 11), new(8.5f, 12, 10), Rock * .84f, 6);
                b.Boulder(p - new Vector3(12, 8, -12), new(10, 14, 9), Rock * .96f, 7);
                for (int n = -5; n <= 5; n++)
                {
                    float d = n * 1.98f;
                    var top = p + new Vector3(2.07f, rng.R(0, 1), d);
                    var foot = new Vector3(top.x + 6, -59, top.z + rng.R(-.46f, .46f));
                    b.finish = 8.25f;
                    b.Quad(
                        top - Vector3.forward * 1.04f,
                        top + Vector3.forward * 1.04f,
                        foot + Vector3.forward * 1.65f,
                        foot - Vector3.forward * 1.65f,
                        (n % 3 == 0 ? Ice : Hex(0x78cad8)) * rng.R(.84f, 1.08f)
                    );
                    b.finish = 0;
                    b.Boulder(foot, new(6, rng.R(2, 7), 6), Hex(0xc3ebee), 6);
                    b.Boulder(top, new(1.47f, .88f, 2), Ice, 6);
                }
            }
            Upload("Split glacier");
        }

        void TunnelPortal(int s, int dir)
        {
            var a = road.Arm(s, Fork.Tunnel);
            var q = road.Facing(s, Fork.Tunnel);
            Vector3 P(float x, float y, float z) => a.p + q * new Vector3(x, y, dir * z);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(P(side * 11, 0, 2.6f), new(12, 40, 5), Rock, q);
                b.Box(P(side * 5.73f, 4.86f, -.21f), new(1.59f, 11.44f, 2.3f), Steel, q);
                b.Box(P(side * 5.41f, 4.8f, -1.47f), new(.47f, 9.56f, .29f), Sunburst, q);
                for (int n = 0; n < 6; n++)
                    b.Box(P(side * 5.9f, 1.58f * n, -1.39f), new(1.1f, .79f, .24f), Alloy, q);
                for (int i = 0; i < 4; i++)
                    b.Boulder(P(side * (10 + i * 2.2f), -32, 3.2f), new(3.96f, 44, 7), Rock, 7);
            }
            b.Box(P(0, 15, 2), new(22, 10, 5), Rock, q);
            b.Box(P(0, 10.48f, -.01f), new(13.13f, 2.39f, 2.73f), Steel, q);
            b.Box(P(0, 9.54f, -1.41f), new(10.47f, .48f, .22f), Sunburst, q);
            if (dir == 1)
                Word("TUNNEL", P(0, 10.64f, -1.40f), q, .18f, cream);
        }

        void CableBridge()
        {
            for (int n = 0; n < 2; n++)
            {
                int s = n == 0 ? 1120 : 1400;
                var row = road.Arm(s, Fork.Bridge);
                var q = Quaternion.LookRotation(row.fwd);
                for (int side = -1; side <= 1; side += 2)
                {
                    var top = row.At(side * (row.half + 1.29f)) + up * 38;
                    b.Box(top - up * 79, new(2.22f, 160, 4.89f), Red, q);
                    b.Box(top - up * 2, new(2.29f, .95f, 5.04f), cream, q);
                    for (int i = 0; i < 12; i++)
                    {
                        var anchor = road.Arm(s + (i % 2 == 0 ? 1 : -1) * (32 + i / 2 * 16), Fork.Bridge);
                        var to = anchor.At(side * (anchor.half + .9f));
                        var high = top - up * (14 - 2.67f * (i / 2));
                        b.Tube(high, to, .161f, .136f, Sunburst, 5, false);
                    }
                }
                for (int j = 0; j < 3; j++)
                    b.Box(row.p + up * (12 + j * 11), new(22, 1.31f, 3.08f), Red, q);
                b.Tube(row.p + up * 13 - row.side * 10, row.p + up * 23 + row.side * 10, .69f, .69f, Red, 5);
                b.Tube(row.p + up * 23 - row.side * 10, row.p + up * 34 + row.side * 10, .69f, .69f, Red, 5);
            }
        }
    }
}
