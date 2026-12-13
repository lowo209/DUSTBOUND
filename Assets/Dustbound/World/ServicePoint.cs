using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Itinerary;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One turnout per group on untimed journeys. Inspect only candidates in
    // this group to keep reverse generation and origin changes deterministic.
    public static class ServicePoint
    {
        public const int Span = 22;

        public static bool Available(Itinerary plan, int tile)
        {
            if (plan.mode != EventType.FreeDrive && plan.mode != EventType.EndlessRally)
                return false;
            if (tile < 6)
                return false;
            int first = 6 + (tile - 6) / Span * Span;
            if (tile >= first + 12)
                return false;
            for (int i = first; i <= tile; i++)
            {
                int at = i * Length + 48;
                if (plan.Crossing(i) || Abs((at + 250) % 500 - 250) < 64)
                    continue;
                if (Abs(plan.Altitude(at + 16) - plan.Altitude(at - 16)) > 3.32f)
                    continue;
                float mid = plan.Heading(at);
                if (
                    Abs(mid) > 58
                    || Abs(plan.Heading(at + 16) - plan.Heading(at - 16)) > 19
                    || Abs(plan.Heading(at - 36) - mid) > 35
                )
                    continue;
                bool clear = true;
                for (int n = i - 1; n <= i + 1; n++)
                {
                    var e = Encounter.Plan(plan, n);
                    if (e.Active && Abs(at - e.at) < 110 + e.Radius)
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear)
                    return i == tile;
            }
            return false;
        }
    }

    public sealed partial class Sector
    {
        // Keep the entry and exit shoulders flush with the road. Crossfade
        // back to the untouched banks well before either sector boundary.
        Vector3 Apron(Vector3 p, Knot row, float d)
        {
            float along = 1 - SmoothStep(0, 1, InverseLerp(20, 36, Abs(row.s - number * Length - 48)));
            float across = 1 - SmoothStep(0, 1, InverseLerp(7.3f, 15, d));
            var edge = row.At(row.half);
            return Vector3.Lerp(p, edge + row.side * d - Vector3.up * (d * .013f), along * across);
        }

        void Pit(Shapes b)
        {
            var green = Hex(0x169681);
            var mint = Hex(0x82e0bc);
            var up = Vector3.up;
            var middle = rows[24];
            var q = middle.Facing(plan);
            var p = Land(1, 24, 5.91f);
            Vector3 P(float x, float y, float z) => p + q * new Vector3(x, y, z);
            void Box(float x, float y, float z, float w, float h, float l, Color c, float roll = 0) =>
                b.Box(P(x, y, z), new Vector3(w, h, l), c, q * Quaternion.Euler(0, 0, roll));

            // Flush turnout border and two rows of approach dashes.
            for (int i = 15; i < 33; i++)
            {
                for (int j = 0; j < 2; j++)
                {
                    float a = j == 0 ? .24f : 3.58f;
                    Vector3 stripe(int station, float x) => Land(1, station, x) + up * .027f;
                    b.Quad(
                        stripe(i, a),
                        stripe(i + 1, a),
                        stripe(i + 1, a + .129f),
                        stripe(i, a + .129f),
                        i % 2 == 0 ? cream : green
                    );
                }
                if (i == 20 || i == 27)
                {
                    int h = i == 20 ? 20 : 28;
                    var r = rows[h];
                    b.Box(Land(1, h, 1.94f) + up * .028f, new Vector3(3.21f, .028f, .156f), cream, r.Facing(plan));
                }
            }

            // Turquoise canvas, visible from a rally car's low approach angle.
            // The open side faces the road, clear of the stopping area.
            Box(0, .034f, 0, 3.8f, .106f, 6.83f, InkBlue);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    Box(1.69f * j, 1.24f, sign * 3.1f, .073f, 2.95f, .074f, steelGrey);
                    Box(1.69f * j, .35f, sign * 3.1f, .176f, .89f, .172f, InkBlue);
                }
                var eaveA = P(sign * 1.989f, 2.68f, -3.38f);
                var eaveB = P(sign * 1.989f, 2.68f, 3.38f);
                b.Quad(eaveA, P(0, 3.46f, -1.7f), P(0, 3.46f, 1.7f), eaveB, sign < 0 ? green : teal);
                b.Tri(
                    P(-1.989f, 2.68f, 3.38f * sign),
                    P(0, 3.46f, 1.7f * sign),
                    P(1.989f, 2.68f, 3.38f * sign),
                    mint
                );
                Box(1.946f * sign, 2.55f, 0, .098f, .25f, 6.76f, teal);
                Box(0, 2.54f, sign * 3.349f, 3.92f, .27f, .071f, green);
                for (int j = -2; j <= 2; j++)
                    Box(1.946f * sign, 2.51f, j * 1.23f, .112f, .035f, .88f, cream);
                for (int j = 0; j < 3; j++)
                    Box(-1.78f + j * .14f, 2.54f, 3.39f * sign, .089f, .24f, .024f, cream, -16);
            }
            Box(1.69f, 1.36f, 0, .047f, 2.46f, 6.26f, teal);
            Box(1.648f, 1.58f, 0, .045f, .22f, 6.22f, cream);
            Box(1.63f, 1.37f, 0, .043f, .117f, 6.22f, signal);
            // Rolling tool chest, tyre racks and service counter.
            Box(-.26f, .65f, .34f, .78f, 1.12f, 1.78f, signal);
            Box(-.26f, 1.24f, .34f, .83f, .1f, 1.91f, InkBlue);
            for (int k = 0; k < 5; k++)
                Box(-.669f, .36f + k * .159f, .34f, .047f, .052f, 1.45f, Hex(0xffad6a));
            for (int j = 0; j < 2; j++)
            {
                float z = j == 0 ? -1.57f : 2.08f;
                for (int k = 0; k < 3 + j; k++)
                {
                    var start = P(-.66f, .088f + .281f * k, z);
                    var h = q * up;
                    b.Tube(start, start + h * .255f, .472f, .472f, Hex(0x242737), 12);
                    b.Tube(start + h * .069f, start + h * .081f, .476f, .476f, Hex(0x585562), 12);
                    b.Tube(start + h * .256f, start + h * .26f, .24f, .24f, InkBlue, 12);
                }
            }
            for (int j = 0; j < 4; j++)
            {
                Box(.42f, .29f, -2.36f + j * .366f, .41f, .42f, .324f, amber);
                Box(.42f, .54f, -2.36f + j * .366f, .16f, .098f, .156f, blackCap);
            }
            // A pit board and a second tall marker catch the eye on approach.
            for (int j = -1; j <= 1; j += 2)
            {
                int station = 24 + j * 6;
                var row = rows[station];
                var signQ = row.Facing(plan);
                var mark = Land(1, station, 4.24f);
                Vector3 S(float x, float y, float z) => mark + signQ * new Vector3(x, y, z);
                int start = roadside.art.Count;
                void Panel(float x, float y, float z, float w, float h, float l, Color c, float angle = 0) =>
                    roadside.art.Box(S(x, y, z), new Vector3(w, h, l), c, signQ * Quaternion.Euler(0, 0, angle));
                Panel(0, 1.96f, 0, .157f, 4.03f, .143f, InkBlue);
                Panel(0, 2.89f, 0, 1.31f, 2.56f, .154f, green);
                Panel(0, 3.99f, -.08f, 1.36f, .25f, .057f, mint);
                Panel(0, 1.77f, -.08f, 1.36f, .25f, .057f, cream);
                // Open-end spanner.
                Panel(-.06f, 2.73f, -.106f, .18f, 1.01f, .048f, cream, -34);
                Panel(.235f, 3.15f, -.11f, .56f, .26f, .053f, cream, -34);
                Panel(.14f, 3.39f, -.117f, .164f, .382f, .057f, cream, -34);
                Panel(.47f, 3.138f, -.117f, .164f, .353f, .057f, cream, -34);
                Panel(-.34f, 2.321f, -.113f, .303f, .263f, .061f, cream, -34);
                Panel(-.34f, 2.321f, -.152f, .136f, .115f, .047f, green, -34);
                roadside.Add(Prop.Sign, start, S(0, 2, 0), new Vector3(.43f, 4.2f, .21f), signQ);
            }
            Block(P(0, 1.08f, 0), new Vector3(3.56f, 2.91f, 6.37f), q);
        }

        static readonly Color steelGrey = Hex(0xb8c9ca),
            blackCap = Hex(0x26243a);
    }
}
