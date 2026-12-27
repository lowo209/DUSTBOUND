using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // A fractured lip that stays behind, and a smaller block which actually
    // separates. Even the underside of the tumbling block has closed faces.
    internal static class RockCut
    {
        static readonly Vector3 up = Vector3.up;

        public static Vector3 Ledge(
            Shapes b,
            in Knot row,
            int side,
            float distance,
            float rise,
            float width,
            Color stone,
            ref Dice r
        )
        {
            var outward = row.side * side;
            var across = row.fwd * side;
            var floor = row.At(row.half * side) + outward * distance;
            var lip = floor + up * rise;
            // Cut the back into the hillside. Break up the face with inclined
            // beds of different widths and a bright fracture line on the lip.
            var foot = floor + outward * 1.94f - up * (rise + 2.7f);
            var shoulder = floor + outward * .6f + up * (rise * .49f);
            int steps = 7;
            Vector3 a = default,
                m = default,
                h = default,
                cap = default;
            for (int i = 0; i <= steps; i++)
            {
                float angle = i * 2 * PI / steps;
                float z = Cos(angle);
                float x = Sin(angle);
                float w = width * (1 + .12f * Sin(angle * 3.1f));
                var lo = foot + outward * (x * 4.68f) + across * (z * w * 1.16f);
                var mid = shoulder + outward * (2.62f + x * 3.36f) + across * (z * w) + up * (.44f * z);
                var hi = lip + outward * (2.28f + x * 2.85f) + across * (z * w * .95f) + up * (.3f * z - .27f);
                var top = lip + outward * (2.28f + x * 2.83f) + across * (z * w * .91f) + up * (.07f * z);
                if (i == steps)
                {
                    lo = foot + across * width * 1.16f;
                    mid = shoulder + outward * 2.62f + across * width + up * .44f;
                    hi = lip + outward * 2.28f + across * width * .95f + up * .03f;
                    top = lip + outward * 2.28f + across * width * .91f + up * .07f;
                }
                if (i > 0)
                {
                    Color tone = stone * r.R(.83f, 1.14f);
                    b.Quad(a, lo, mid, m, tone * .86f);
                    b.Tri(m, mid, h, tone);
                    b.Tri(h, mid, hi, tone * 1.08f);
                    b.Quad(h, hi, top, cap, tone * 1.29f);
                    b.Tri(lip + outward * 2.28f, cap, top, stone * 1.15f);
                }
                a = lo;
                m = mid;
                h = hi;
                cap = top;
            }
            return lip + outward * .21f;
        }

        public static void Block(
            Roadside verge,
            Quaternion q,
            Vector3 ground,
            Vector3 lip,
            float size,
            float wait,
            Color stone,
            ref Dice r
        )
        {
            var b = verge.art;
            int first = b.Count;
            var basePlane = q * up;
            var centre = ground + basePlane * (size * .75f);
            // Three chipped rings around a sloping crown. All the basal
            // vertices share one contact plane in the final resting pose.
            Vector3 a0 = default,
                b0 = default,
                c0 = default;
            Vector3 lo = default,
                mid = default,
                hi = default;
            int sides = 7;
            float phase = r.R(-.28f, .22f);
            var apex = centre + q * new Vector3(.26f, 1.07f, -.1f) * size;
            float slope = r.R(-.28f, .29f);
            for (int i = 0; i <= sides; i++)
            {
                float ang = phase + 2 * PI * (i + r.R(-.137f, .137f)) / sides;
                var dir = new Vector3(Cos(ang) * r.R(.85f, 1.05f), 0, Sin(ang) * r.R(.82f, 1.1f));
                var foot = centre + q * (dir * r.R(.46f, .78f) - up * .75f) * size;
                var band = centre + q * (dir + up * r.R(-.36f, .25f)) * size;
                var rim =
                    centre
                    + q
                        * (dir * r.R(.52f, .83f) + up * (.63f + slope * dir.x) + new Vector3(.11f, 0, -.06f))
                        * size;
                if (i == 0)
                {
                    a0 = foot;
                    b0 = band;
                    c0 = rim;
                }
                else
                {
                    if (i == sides)
                    {
                        foot = a0;
                        band = b0;
                        rim = c0;
                    }
                    Color face = stone * r.R(.8f, 1.13f);
                    b.Tri(ground, lo, foot, stone * .68f);
                    b.Quad(lo, mid, band, foot, face * .76f);
                    b.Tri(mid, hi, band, face);
                    b.Tri(hi, rim, band, i == 3 || i == 6 ? Color.Lerp(face, cream, .21f) : face * 1.07f);
                    b.Tri(hi, apex, rim, face * 1.19f);
                }
                lo = foot;
                mid = band;
                hi = rim;
            }
            var drop = lip + basePlane * (size * .75f) - centre;
            verge.Add(Prop.Scree, first, centre, new Vector3(1.82f, 1.5f, 1.78f) * size, q, drop, delay: wait);
        }
    }
}
