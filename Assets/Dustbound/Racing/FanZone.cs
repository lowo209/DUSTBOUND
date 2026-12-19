using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class CourseArt
    {
        static readonly Color[] Jerseys = { signal, Sea, Sunburst, cream, Hex(0x298bc0), Hex(0xaf5362), Steel };

        void Fans(int station, int side, bool finish)
        {
            var rng = new Dice(716 + station * 16 + side);
            var row = road.Main(station);
            var q = Quaternion.LookRotation(row.fwd);
            Vector3 P(float x, float y, float z) => row.p + q * new Vector3(side * (x + row.half), y, z);
            void Box(float x, float y, float z, float w, float h, float d, Color c) =>
                b.Box(P(x, y, z), new(w, h, d), c, q);

            // Temporary bleachers, striped awning and a few bright fan banners.
            for (int tier = 0; tier < 5; tier++)
            {
                float x = 5 + tier * 1.16f;
                float y = 1 + tier * .78f;
                Box(x, y * .5f - 1, 0, 1.22f, y + 2, 29.3f, Steel);
                Box(x, y, 0, 1.26f, .13f, 29.3f, Alloy);
                for (int seat = -13; seat <= 13; seat++)
                {
                    if (Abs(seat) == 7 || rng.N(8) == 0 || look.detail == 0 && seat % 2 != 0)
                        continue;
                    float z = seat + rng.R(-.11f, .11f);
                    float h = rng.R(1.38f, 1.92f);
                    Color kit = Jerseys[rng.N(Jerseys.Length)];
                    Color skin = Color.Lerp(Hex(0x86513b), Hex(0xffc798), rng.Next());
                    Box(x, y + .34f, z, .32f, .74f, .43f, InkBlue);
                    Box(x, y + .61f * h, z, .45f, .48f * h, .53f, kit);
                    Box(x, y + .91f * h, z, .36f, .25f * h, .36f, skin);
                    Box(x - .05f, y + 1.04f * h, z, .48f, .14f, .39f, rng.N(3) == 0 ? Steel : kit);
                    if (rng.N(3) == 0)
                    {
                        for (int sign = -1; sign <= 1; sign += 2)
                            b.Tube(
                                P(x, y + .71f * h, z + sign * .25f),
                                P(x - .18f, y + 1.16f * h, z + sign * .48f),
                                .1f,
                                .075f,
                                skin,
                                4,
                                false
                            );
                    }
                }
            }
            Box(4.21f, 1.48f, 0, .2f, 1.41f, 29.46f, finish ? Red : Steel);
            Box(4.09f, 1.99f, 0, .17f, .25f, 29.61f, cream);
            for (int i = -2; i <= 2; i++)
            {
                Box(10.49f, 3.7f, i * 7, .23f, 8.35f, .2f, Steel);
                b.Tube(P(10.4f, 6.35f, i * 7), P(4, 7.36f, i * 7), .12f, .1f, Steel, 4, false);
                Box(4, 7.59f, i * 6.02f, .21f, .54f, 6.04f, i % 2 == 0 ? Red : cream);
            }
            b.Box(P(7.43f, 7.62f, 0), new(7.2f, .19f, 30.24f), Steel, q * Quaternion.Euler(0, 0, -side * 7));
        }

        void Village(int station, bool finish)
        {
            Fans(station + 18, -1, finish);
            Fans(station - 18, 1, finish);
            var s = road.Main(station);
            var q = Quaternion.LookRotation(s.fwd);
            Vector3 P(int side, float x, float y, float z) => s.p + q * new Vector3((s.half + x) * side, y, z);
            for (int side = -1; side <= 1; side += 2)
            {
                var shade = side == 1 ? Sea : signal;
                for (int k = -4; k <= 4; k++)
                {
                    var p = P(side, 2.38f, 0, k * 11);
                    b.Box(p + up * 4.3f, new(.16f, 10, .18f), Alloy, q);
                    b.Box(p + up * 9.39f, new(.28f, .28f, .28f), Sunburst, q);
                    int from = b.Count;
                    var dir = q * Vector3.right * side;
                    b.Box(p + up * 6.8f + dir * .94f, new(1.78f, 4.76f, .09f), k % 2 == 0 ? shade : Steel, q);
                    for (int n = -1; n <= 1; n++)
                        b.Box(
                            p + up * (6.81f + n * .84f) + dir * .94f - s.fwd * .078f,
                            new(1.22f, .33f, .068f),
                            cream,
                            q * Quaternion.Euler(0, 0, -21)
                        );
                    b.Fabric(from, p, dir);
                }
                for (int i = 0; i < 4; i++)
                {
                    var p = P(side, 9, 0, side * (7 + 11 * i));
                    b.Box(p + up * 2.95f, new(7.22f, .59f, 8.4f), shade, q);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        for (int n = -1; n <= 1; n += 2)
                            b.Box(p + q * new Vector3(k * 3.13f, 1, n * 3.89f), new(.13f, 4.11f, .13f), Alloy, q);
                        b.Tri(
                            p + q * new Vector3(-3.59f, 3.23f, k * 4.18f),
                            p + q * new Vector3(3.59f, 3.23f, k * 4.18f),
                            p + up * 5.2f,
                            cream
                        );
                        b.Tri(
                            p + q * new Vector3(k * 3.61f, 3.23f, -4.18f),
                            p + q * new Vector3(k * 3.61f, 3.23f, 4.18f),
                            p + up * 5.2f,
                            shade
                        );
                    }
                    b.Box(p + up * .64f, new(2.42f, 1.4f, 5.78f), Steel, q);
                    b.Box(p + up * 1.43f, new(1.39f, .35f, 4.16f), Alloy, q);
                }
                for (int n = 0; n < 3; n++)
                    Botany.Hut(b, P(side, 23 + n * 8, 0, side * (n * 18 - 12)), q, 1.83f + n * .44f, shade);
            }
            var control = P(-1, 15, 0, -13);
            b.Box(control + up * 5, new(7, 11, 8), Steel, q);
            b.Box(control + up * 8, new(7.41f, 2.34f, 8.43f), Hex(0x2d687a), q);
            b.Box(control + up * 10.4f, new(8.42f, .74f, 9.33f), signal, q);
            for (int j = 0; j < 2; j++)
            {
                var v = control + q * new Vector3(j * 4 - 2, 11, 0);
                b.Box(v + up * 2, new(.13f, 4.81f, .15f), Steel, q);
                b.Box(v + up * 4.38f, new(.33f, .3f, .33f), signal, q);
            }
            Upload(finish ? "Finish enclosure" : "Rally service park");
        }
    }
}
