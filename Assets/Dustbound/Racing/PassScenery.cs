using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class CourseArt
    {
        static readonly Color Pine = Hex(0x225d54),
            Moss = Hex(0x789863);

        // Keep the outside of fast turns open to the valley. The inside banks
        // rise close enough to give a strong sense of speed at road level.
        Vector3 Bank(Knot row, int side, float d)
        {
            float s = row.s;
            float ledge = Clamp01((Min(Abs(s - road.divide), Abs(s - road.merge)) - 4) / 67f);
            float slope = Sin(s * .009f + 1.24f) * side;
            float h = d * (.26f + slope * .78f + Sin(s * .038f + side * .78f) * .078f);
            float flat = Clamp01(Min(Abs(s - 10), Abs(s - road.finish)) / 83);
            if (d <= 2)
                h = 0;
            return row.At(side * (row.half + 1.55f))
                + row.side * (side * Min(9, d))
                + Vector3.right * (side * Max(0, d - 9))
                + up * (h * flat * ledge - .18f);
        }

        void Hillside(Knot a, Knot e, int side, ref Dice rng)
        {
            var edge = a.At(side * (a.half + 1.55f));
            var end = e.At(side * (e.half + 1.55f));
            var near = Bank(a, side, 9);
            var far = Bank(e, side, 9);
            var high = Bank(a, side, 38);
            var next = Bank(e, side, 38);
            var low = Bank(a, side, 110) - up * 36;
            var last = Bank(e, side, 110) - up * 36;
            bool steeper = near.y - edge.y > 4.5f;
            Color green = steeper ? Rock : Moss;
            b.finish = 3;
            void Strip(Vector3 x, Vector3 y, Vector3 lastA, Vector3 lastB, Color c)
            {
                if (side > 0)
                    b.Quad(x, y, lastB, lastA, c);
                else
                    b.Quad(y, x, lastA, lastB, c);
            }
            Strip(edge, end, near, far, green);
            Strip(near, far, high, next, green * .92f);
            Strip(high, next, low, last, Rock);
            Strip(low, last, new Vector3(low.x, -63, low.z), new Vector3(last.x, -63, last.z), Rock * .73f);
            b.finish = 0;
            if (Abs(a.s) < 81 || Abs(a.s - road.finish) < 61)
                return;
            if (a.s % 8 == 0 && rng.N(6) < 4)
            {
                var place = Vector3.Lerp(near, high, rng.R(0, .84f));
                if (steeper)
                    b.Boulder(place, new(rng.R(5, 12), rng.R(5, 19), rng.R(5, 10)), Rock * rng.R(.8f, 1.3f), 6);
                else
                    Botany.Fir(
                        b,
                        place - up * .38f,
                        rng.R(7, 18),
                        Pine * rng.R(.89f, 1.55f),
                        false,
                        ref rng,
                        true
                    );
            }
            if (a.s % 6 == 0)
            {
                var place = Vector3.Lerp(edge, near, rng.R(.51f, .98f));
                if (steeper || rng.N(3) == 0)
                    b.Boulder(
                        place,
                        new(2.6f, rng.R(1, steeper ? 7 : 2.6f), rng.R(2, 5)),
                        Rock * rng.R(.76f, 1.4f),
                        6
                    );
                else if (rng.N(4) < look.detail + 1)
                    Botany.Fir(
                        b,
                        place,
                        rng.R(5, 13),
                        Pine * rng.R(.67f, 1.26f),
                        false,
                        ref rng,
                        look.detail < 2 || a.s % 18 != 0
                    );
            }
            if (a.s % 12 == 0 && look.detail > 0)
                for (int n = 0; n < 2; n++)
                {
                    var p = Vector3.Lerp(near, high, rng.R(.3f, 1)) + a.fwd * rng.R(-3, 3);
                    Botany.Fir(b, p - up * 2, rng.R(9, 24), Pine * rng.R(.61f, 1.29f), false, ref rng, true);
                }
        }

        void Peak(Vector3 foot, float radius, float height, Color col, ref Dice r, bool snow = true)
        {
            var apex = foot + new Vector3(radius * r.R(-.46f, .46f), height, radius * r.R(-.42f, .42f));
            var first = Vector3.zero;
            var firstTop = first;
            Vector3 prev = default,
                prevTop = default;
            for (int i = 0; i <= 12; i++)
            {
                float t = i * PI / 6;
                var p = foot + new Vector3(Sin(t), 0, Cos(t)) * radius * r.R(.76f, 1.3f);
                var top = Vector3.Lerp(p, apex, r.R(.65f, .91f));
                if (i == 0)
                {
                    first = prev = p;
                    firstTop = prevTop = top;
                    continue;
                }
                if (i == 12)
                {
                    p = first;
                    top = firstTop;
                }
                b.Tri(prev, p, top, col * r.R(.76f, 1.07f));
                b.Tri(prev, top, prevTop, col * r.R(.96f, 1.26f));
                b.Tri(prevTop, top, apex, snow ? Ice * r.R(.85f, 1.09f) : col * r.R(.8f, 1.06f));
                prev = p;
                prevTop = top;
            }
        }

        void Skyline()
        {
            var rng = new Dice(65762);
            var origin = road.Main(road.divide).p;
            float end = road.Main(road.last).p.z;
            b.Box(new Vector3(0, -62, end * .5f), new(3000, 6, end + 2300), Lake);
            for (int n = 0; n < 220; n++)
            {
                var p = origin + new Vector3(rng.R(-430, 430), 0, rng.R(0, 760));
                p.y = -58.75f;
                b.Box(p, new(rng.R(1.7f, 44), .07f, rng.R(.43f, 2.4f)), Hex(0x54b1ba) * rng.R(.76f, 1.12f));
            }
            Upload("Glacier lake", false);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 32; i++)
                {
                    var p = new Vector3(side * rng.R(411, 645), -76, i * 136 - 550);
                    Peak(p, rng.R(242, 325), rng.R(283, 463), Rock, ref rng);
                    p = new Vector3(side * rng.R(309, 366), -79, i * 118 - 300);
                    Peak(p, rng.R(118, 166), rng.R(123, 221), Hex(0x486465), ref rng, false);
                    if (i % 8 == 7)
                        Upload("Ice fields", false);
                }
                for (int i = -4; i <= 4; i++)
                {
                    var p = new Vector3(i * 169, -76, side == 1 ? end + 363 : -457);
                    Peak(p, rng.R(246, 360), rng.R(357, 593), Rock, ref rng);
                }
                Upload("Summits", false);
            }
            for (int k = 0; k < 2; k++)
            {
                var row = road.Main(k == 0 ? road.divide : road.merge);
                var p = row.p;
                b.Box(p - up * 65 + Vector3.forward * (k == 0 ? -1 : 1), new(256, 129.56f, 2), Rock);
                for (int i = -13; i <= 13; i++)
                {
                    var f = p + Vector3.right * (i * 8);
                    b.Boulder(f - up * 64, new(11, 63, rng.R(8, 28)), Rock * rng.R(.84f, 1.27f), 6);
                }
            }
            Upload("Escarpments");
        }
    }
}
