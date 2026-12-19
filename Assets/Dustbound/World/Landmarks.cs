using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One silhouette on the approach to each region's first long stretch.
    // All geometry remains in the sector's existing scenery batch.
    public sealed partial class Sector
    {
        bool Vista => number >= 0 && number % 17 == 4 && !crossing && !service && stamp < 0;
        int VistaEdge;
        float terraceY;
        bool terrace;

        void Terrace()
        {
            terrace = false;
            if (!Vista)
                return;
            var middle = plan.Row(number * Itinerary.Length + 48, Vector3.zero);
            VistaEdge = middle.fwd.x >= 0 ? 1 : 0;
            if (plan.Region(middle.s) == Biome.Alpine)
                return;
            float ground = Bank(middle, VistaEdge, 17).y;
            terraceY = Clamp(ground, middle.p.y - .95f, middle.p.y + 3.45f);
            terrace = true;
        }

        float Shelf(int station, float d, float height)
        {
            float along = 1 - SmoothStep(0, 1, InverseLerp(12, 29, Abs(station - number * Itinerary.Length - 48)));
            float across =
                SmoothStep(0, 1, InverseLerp(3.1f, 11.5f, d)) * (1 - SmoothStep(0, 1, InverseLerp(29, 53, d)));
            return Lerp(height, terraceY, along * across);
        }

        void Landmark(Shapes b)
        {
            b.finish = 0;
            var region = plan.Region(rows[24].s);
            int side = VistaEdge;
            var row = rows[24];
            var p = Land(side, 24, region == Biome.Desert ? 25 : 17);
            var view = Quaternion.LookRotation(Vector3.ProjectOnPlane(p - rows[4].p, Vector3.up));
            if (region == Biome.Alpine)
            {
                Lift(b);
                return;
            }
            if (region == Biome.Desert)
            {
                ArchRock(b, p, view);
                return;
            }
            if (region == Biome.Forest)
            {
                Lookout(b, p, view);
                return;
            }
            var snow = Hex(0xf0f6ff);
            var woodStep = Hex(0x564641);
            Vector3 P(float x, float y, float z) => p + view * new Vector3(x, y, z);
            void Box(float x, float y, float z, float w, float h, float l, Color c, float roll = 0) =>
                b.Box(P(x, y, z), new Vector3(w, h, l), c, view * Quaternion.Euler(0, 0, roll));
            if (region == Biome.Snow)
            {
                // Snow-loaded chalet on a deep plinth, dormer, balconies and shutters.
                Box(0, -2.54f, 0, 8.4f, 6.81f, 9.3f, Hex(0x706969));
                for (int rung = 0; rung < 3; rung++)
                {
                    Box(0, .222f * rung, -5.12f + .2f * rung, 2.52f, .39f, .49f, woodStep);
                }
                Box(0, 3.8f, 0, 8.1f, 5.6f, 9.1f, Hex(0x973b32));
                Box(0, 6.13f, 0, 8.19f, .42f, 9.23f, cream);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tri(
                        P(-4.05f, 6.56f, s * 4.55f),
                        P(4.05f, 6.56f, s * 4.55f),
                        P(0, 10.36f, s * 4.55f),
                        Hex(0x8c4334)
                    );
                    Box(s * 2.35f, 8.13f, 0, 6.96f, .41f, 10.85f, InkBlue, -43 * s);
                    Box(s * 2.38f, 8.48f, 0, 7.05f, .52f, 10.88f, snow, -43 * s);
                    Box(s * 4.11f, 3.46f, 0, .19f, .39f, 9.38f, cream);
                    for (int j = -1; j <= 1; j++)
                    {
                        Box(s * 4.104f, 4.91f, j * 3, .16f, 1.58f, 1.55f, cream);
                        Box(s * 4.19f, 4.91f, j * 3, .08f, 1.29f, 1.25f, teal);
                    }
                }
                for (int j = -1; j <= 1; j++)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        Box(j * 2.44f, 2.1f + k * 2.64f, -4.59f, 1.41f, 1.6f, .183f, cream);
                        Box(
                            j * 2.44f,
                            2.1f + k * 2.64f,
                            -4.696f,
                            1.14f,
                            1.41f,
                            .08f,
                            k == 0 && j == 0 ? InkBlue : Hex(0xf4af56)
                        );
                        Box(j * 2.44f, 2.1f + k * 2.64f, -4.75f, .08f, 1.48f, .05f, graphite);
                    }
                }
                Box(0, 3.38f, -5.24f, 8.64f, .52f, 1.67f, snow);
                Box(0, 4.31f, -6.03f, 8.51f, .134f, .112f, teal);
                for (int j = -8; j <= 8; j++)
                    Box(j * .5f, 3.97f, -6.01f, .149f, .84f, .12f, teal);
                Box(0, 7.68f, -4.59f, 1.46f, 1.46f, .14f, amber, 45);
                Box(-2.39f, 9.53f, 1, 1.16f, 3.18f, 1.03f, Hex(0xa0452e));
                Box(-2.39f, 11.02f, 1, 1.52f, .34f, 1.36f, snow);
                Block(P(0, 2.44f, 0), new Vector3(8.15f, 12, 9.25f), view);
            }
            else
            {
                // Twin corrugated silos behind a red threshing barn.
                Box(0, -1.62f, 0, 8.52f, 4.35f, 11.86f, Hex(0x77544a));
                Botany.Hut(b, p, view, 1.69f, Hex(0xb64935));
                for (int j = -1; j <= 1; j += 2)
                {
                    Box(0, 1.81f, -6.11f, 3.8f, .14f, .09f, cream, j * 49);
                    Box(1.27f * j, 1.71f, -6.08f, .18f, 3.53f, .09f, cream);
                    Box(j * 1.89f, 6.37f, -5.94f, 4.81f, .25f, .19f, cream, -35 * j);
                }
                Box(0, 3.44f, -6.09f, 2.74f, .17f, .08f, cream);
                Box(0, 6.04f, -5.95f, 1.14f, 1.01f, .13f, cream);
                Box(0, 6.04f, -6.03f, .88f, .76f, .06f, InkBlue);
                Block(P(0, 1.92f, 0), new Vector3(8.4f, 7.84f, 11.83f), view);
                for (int j = 0; j < 2; j++)
                {
                    float x = -(side == 1 ? -1 : 1) * (7.21f + 5.25f * j),
                        top = 13.8f - j * 2.53f;
                    b.Tube(P(x, -4, 2), P(x, top, 2), 2.29f, 2.29f, Hex(0xc9d1c9), 14);
                    for (int k = 0; k < 8; k++)
                        b.Tube(
                            P(x, top - 1.6f * k, 2),
                            P(x, top - 1.6f * k + .12f, 2),
                            2.33f,
                            2.33f,
                            k == 1 ? signal : Hex(0x858d8e),
                            14,
                            false
                        );
                    b.Tube(P(x, top + .08f, 2), P(x, top + 1.79f, 2), 2.53f, .44f, Hex(0x515e62), 14);
                    b.Tube(P(x, top + 1.71f, 2), P(x, top + 2.32f, 2), .39f, .39f, cream, 8);
                    Box(x, top * .49f, -.37f, .066f, top, .09f, graphite);
                    Box(x + .52f, top * .49f, -.37f, .066f, top, .09f, graphite);
                    for (int k = 0; k < 18; k++)
                        Box(x + .26f, top - .61f * k, -.37f, .63f, .055f, .079f, graphite);
                    Block(P(x, top * .5f - 1, 2), new Vector3(4.11f, top + 4, 4.1f), view);
                }
            }
        }

        void Lookout(Shapes b, Vector3 p, Quaternion q)
        {
            var wood = Hex(0x89553a);
            Vector3 P(float x, float y, float z) => p + q * new Vector3(x, y, z);
            void Box(float x, float y, float z, float w, float h, float l, Color c) =>
                b.Box(P(x, y, z), new Vector3(w, h, l), c, q);
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    var basePoint = P(i * 2.99f, -3, j * 2.99f);
                    var upper = P(i * 2.09f, 12, j * 2.09f);
                    b.Tube(basePoint, upper, .27f, .147f, wood, 6);
                    for (int k = 0; k < 3; k++)
                    {
                        var a = Vector3.Lerp(basePoint, upper, .2f + .26f * k);
                        var end = P(-2.14f * i, 4 + 4 * k, j * 2.14f);
                        b.Tube(a, end, .099f, .099f, wood, 5);
                    }
                }
                Box(i * 2.68f, 12.17f, 0, .135f, .14f, 5.61f, cream);
                Box(0, 12.17f, i * 2.68f, 5.64f, .14f, .135f, cream);
                for (int k = -2; k <= 2; k++)
                {
                    Box(2.69f * i, 11.78f, k * 1.23f, .09f, .83f, .09f, cream);
                    Box(k * 1.23f, 11.78f, 2.69f * i, .09f, .83f, .09f, cream);
                }
            }
            Box(0, 11.22f, 0, 5.95f, .39f, 5.95f, wood);
            Box(0, 12.29f, 0, 3.92f, 2, 3.92f, signal);
            Box(0, 13.43f, 0, 3.96f, 1.65f, 3.96f, Hex(0x426273));
            for (int j = -2; j <= 2; j++)
            {
                Box(.96f * j, 13.49f, -2, .089f, 1.76f, .09f, cream);
                for (int i = -1; i <= 1; i += 2)
                    Box(2 * i, 13.49f, .96f * j, .09f, 1.76f, .088f, cream);
            }
            Box(0, 14.31f, 0, 5.14f, .21f, 5.13f, InkBlue);
            for (int i = -1; i <= 1; i += 2)
            {
                b.Tri(P(-2.61f, 14.41f, 2.61f * i), P(2.61f, 14.41f, 2.61f * i), P(0, 15.92f, 0), signal);
                b.Tri(P(2.61f * i, 14.41f, -2.61f), P(2.61f * i, 14.41f, 2.61f), P(0, 15.92f, 0), Hex(0xb84123));
                Box(-2 + .32f * i, 5.69f, -2.77f, .09f, 11.87f, .11f, steelGrey);
            }
            for (int j = 0; j < 20; j++)
                Box(-2, .57f * j, -2.79f, .66f, .069f, .09f, steelGrey);
            var pin = P(0, 18.19f, 0);
            b.Tube(P(0, 15.79f, 0), pin, .081f, .056f, InkBlue, 5);
            int flag = b.Count;
            b.Tri(pin, pin - Vector3.up * .83f, pin + Vector3.right * 2.53f - Vector3.up * .39f, amber);
            b.Wind(flag, pin, false);
            Block(P(0, 4.32f, 0), new Vector3(5.46f, 15.94f, 5.46f), q);
        }

        void ArchRock(Shapes b, Vector3 p, Quaternion q)
        {
            // Two eroded piers joined by five strata of sandstone.
            var clay = Hex(0xb45639);
            var pale = Hex(0xe38b4e);
            Vector3 P(float x, float y, float z) => p + q * new Vector3(x, y, z);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 5; j++)
                {
                    float a = side * (8.9f - j * .31f),
                        y = j * 4.28f - 5;
                    float r = 5.1f - j * .49f;
                    b.Tube(P(a, y, 0), P(a - .31f * side, y + 4.37f, 0), r, r - .48f, j % 2 == 0 ? clay : pale, 7);
                    b.Tube(P(a, y + 2.81f, 0), P(a, y + 3.46f, 0), r - .11f, r - .13f, Hex(0x954332), 7);
                }
                b.Boulder(P(11 * side, 2, -1), new Vector3(4.5f, 7.81f, 5), clay);
                Block(P(side * 8.6f, 5, 0), new Vector3(7.11f, 19, 6.22f), q);
            }
            for (int j = -2; j <= 2; j++)
            {
                var a = P(j * 3.39f, 16.3f - .76f * j * j, .22f * j);
                b.Box(
                    a,
                    new Vector3(4.09f, 3.96f, 5.06f),
                    j % 2 == 0 ? clay : Hex(0xba6545),
                    q * Quaternion.Euler(0, 0, -12 * j)
                );
                b.Box(
                    a + Vector3.up * 1.96f,
                    new Vector3(4.43f, 1.02f, 5.63f),
                    pale,
                    q * Quaternion.Euler(0, 0, -12 * j)
                );
            }
        }

        void Lift(Shapes b)
        {
            var up = Vector3.up;
            var a = Land(0, 20, 22);
            var d = Land(1, 28, 22);
            var topA = a + up * Max(14, rows[24].p.y + 13 - a.y);
            var topB = d + up * Max(11, rows[24].p.y + 18 - d.y);
            var across = (topB - topA).normalized;
            var edge = Vector3.Cross(across, up).normalized;
            var q = Quaternion.LookRotation(-edge);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var root = sign < 0 ? a : d;
                var top = sign < 0 ? topA : topB;
                b.Tube(root - up * 2, top, .68f, .36f, Hex(0x566873));
                b.Box(top, new Vector3(1.47f, .42f, 6.9f), graphite, q);
                b.Box(top - up * .46f, new Vector3(1.24f, .59f, 1.18f), amber, q);
                Block((root + top) * .5f, new Vector3(1.18f, Vector3.Distance(top, root) + 3, 1.18f), q);
                var offset = edge * sign * 2.86f;
                b.Tube(topA + offset, topB + offset, .058f, .058f, InkBlue, 5, false);
                var origin = (topA + topB) * .5f + offset;
                int first = b.Count;
                b.Tube(origin, origin - up * 1.38f, .085f, .085f, graphite, 6);
                b.Box(origin, new Vector3(1, .23f, .29f), graphite, q);
                b.Box(origin - up * 2.35f, new Vector3(3.1f, 2.36f, 2.36f), sign < 0 ? signal : amber, q);
                b.Box(origin - up * 2.06f, new Vector3(3.13f, 1.18f, 2.4f), Hex(0x1f404f), q);
                b.Box(origin - up * 1.24f, new Vector3(3.21f, .18f, 2.46f), cream, q);
                b.Box(origin - up * 3.39f, new Vector3(3.11f, .12f, 2.37f), InkBlue, q);
                for (int i = -1; i <= 1; i++)
                    b.Box(
                        origin - up * 2.07f + q * Vector3.right * i * 1.028f,
                        new Vector3(.075f, 1.28f, 2.42f),
                        cream,
                        q
                    );
                b.Transport(first, (topB - topA) * .412f * sign);
            }
        }
    }
}
