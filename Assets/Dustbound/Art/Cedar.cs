using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        sealed partial class Landmark
        {
            void Forest()
            {
                var random = new Dice(32891);
                switch (act)
                {
                    case Activity.Deer:
                        for (int i = 0; i < 3; i++)
                            Stag(i);
                        for (int i = 0; i < 9; i++)
                            Botany.Fir(
                                b,
                                new(-14 + random.R(-3, 4), -.32f, (i - 4) * 7.4f),
                                random.R(8, 16),
                                i % 2 == 0 ? Pine : Leaf,
                                false,
                                ref random,
                                true
                            );
                        for (int i = 0; i < 32; i++)
                        {
                            float a = i * 1.73f;
                            b.Boulder(
                                new(10.47f * Sin(a), .13f, 27.34f * Cos(a)),
                                new(.78f, random.R(.43f, 1.1f), .73f),
                                Green,
                                6
                            );
                        }
                        break;
                    case Activity.Watermill:
                        for (int k = 0; k < 18; k++)
                        {
                            var q = Quaternion.AngleAxis(k * 20, right);
                            var a = q * up;
                            var e = Quaternion.AngleAxis((k + 1) * 20, right) * up;
                            b.Box(a * 4.77f, new(3.21f, 1.01f, .34f), k % 2 == 1 ? Sand : Wood, q);
                            for (int s = -1; s <= 1; s += 2)
                            {
                                var p = right * 1.41f * s;
                                Rod(p + a * 4.5f, p + e * 4.5f, .218f, Bark, 5);
                                if (k % 2 == 1)
                                    Rod(p, p + a * 4.78f, .195f, Wood, 5);
                            }
                        }
                        Rod(-right * 5.7f, right * 1.96f, .55f, Bark, 9);
                        Rod(right * 1.88f, right * 2.18f, .76f, Steel, 9);
                        Save(0, new(4.4f, 5, 0));
                        Pond(Lake, 12, 30);
                        B(-4, 4, 0, 13, 8, 17, Wood);
                        for (int i = 0; i < 9; i++)
                            B(-4, 1 + i * .78f, 0, 13.2f, .17f, 17.1f, Bark);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            B(-4 + k * 3.59f, 9.44f, 0, 8.48f, .64f, 18.55f, Red, -k * 24);
                            B(2.8f, 5.61f, k * 6.4f, .42f, 2.44f, 2.41f, cream);
                            B(3, 5.61f, k * 6.4f, .27f, 2, 1.94f, Glass);
                        }
                        B(4.5f, 9.74f, 12, 3, .48f, 19, Bark);
                        B(4.5f, 10.06f, 12, 2.7f, .32f, 19, Ice);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            B(4.5f + 1.53f * s, 10.2f, 12, .28f, 1.36f, 19, Wood);
                            for (int n = 0; n < 3; n++)
                                B(4.5f + 1.52f * s, 5, 7 + n * 6, .42f, 10, .39f, Bark);
                        }
                        Barrier(10, -22, 22, Wood);
                        break;
                    case Activity.Cascade:
                        Cascade(0, 0);
                        break;
                    case Activity.Lookout:
                        Rod(Vector3.zero, up * 1.51f, .46f, InkBlue, 7);
                        Rod(new(0, .84f, 0), new(2.2f, .84f, 0), .88f, Stripe, 10);
                        Rod(new(2.19f, .84f, 0), new(2.28f, .84f, 0), .72f, cream, 10);
                        Save(0, new(0, 17.5f, 0));
                        B(0, 0, 1.82f, .12f, 1.54f, 3.8f, Red);
                        B(0, 0, 2.4f, .14f, 1.55f, .39f, cream);
                        Save(1, new(2, 20.36f, 0));
                        for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Rod(new(x * 4.24f, 0, z * 4.24f), new(x * 3, 13, z * 3), .25f, Wood);
                            for (int k = 0; k < 3; k++)
                            {
                                float d = 4.2f - k * .4f;
                                Rod(
                                    new(x * d, k * 4, z * d),
                                    new(-x * (d - .4f), k * 4 + 4, z * (d - .4f)),
                                    .146f,
                                    Wood
                                );
                                Rod(
                                    new(x * d, k * 4, z * d),
                                    new(x * (d - .4f), k * 4 + 4, -z * (d - .4f)),
                                    .146f,
                                    Bark
                                );
                            }
                        }
                        B(0, 12.42f, 0, 9, .78f, 9, Wood);
                        B(0, 13.52f, 0, 6.7f, 1.64f, 6.7f, Red);
                        B(0, 15.32f, 0, 6.6f, 2.22f, 6.6f, Glass);
                        B(0, 16.75f, 0, 7.9f, .92f, 7.9f, cream);
                        Rod(new(2, 17, 0), new(2, 21.5f, 0), .108f, Steel);
                        for (int k = -3; k <= 3; k += 2)
                        {
                            B(3.3f, 15.3f, k, .18f, 2.29f, .19f, cream);
                            B(k, 15.3f, -3.3f, .18f, 2.29f, .19f, cream);
                        }
                        Botany.Hut(b, new(-6, 0, 16), Quaternion.Euler(0, 57, 0), 1.52f, Red);
                        break;
                    case Activity.HighLead:
                        B(0, -.16f, 0, .91f, .64f, 1.48f, Gold);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            Rod(new(0, -.33f, k * .43f), new(0, -4.58f, k * 3.32f), .076f, Carbon);
                            Rod(new(-.39f, 0, k * .46f), new(.39f, 0, k * .46f), .36f, Steel, 9);
                        }
                        Save(0);
                        LogBundle(0, 0, 0);
                        Save(1);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            float h = 13 + 4 * k;
                            var p = new Vector3(3, 0, k * 28);
                            b.Tube(p, p + up * h, .55f, .28f, Wood, 9);
                            Rod(p + up * h, p + up * (h + 1.06f), .58f, Gold);
                            Rod(p + up * h, p + new Vector3(-7, 0, 3 * k), .089f, Steel);
                            for (int m = 0; m < 2; m++)
                                LogBundle(-8, 1.09f + m * 2.18f, 11 * k);
                        }
                        Rod(new(3, 9, -28), new(3, 17, 28), .08f, Carbon);
                        break;
                    case Activity.Sawmill:
                        Rod(-right * .14f, right * .14f, 2.38f, Steel, 26);
                        Rod(-right * .37f, right * .38f, .46f, Gold, 9);
                        for (int i = 0; i < 23; i++)
                        {
                            var q = Quaternion.AngleAxis(360f * i / 23, right);
                            b.Box(
                                q * up * 2.43f,
                                new Vector3(.33f, .54f, .31f),
                                Aluminium,
                                q * Quaternion.Euler(32, 0, 0)
                            );
                        }
                        Save(0, new(5, 3.5f, 0));
                        Rod(-forward * 6, forward * 6, .79f, Bark, 9);
                        Rod(-forward * 6.04f, -forward * 6, .71f, Sand, 8);
                        Save(1);
                        B(4.86f, 1.16f, 0, 3.23f, 2.44f, 35, Ocean);
                        for (int n = -11; n <= 11; n++)
                            Rod(new(3.1f, 2.35f, n * 1.43f), new(6.7f, 2.35f, n * 1.43f), .34f, Steel, 9);
                        for (int n = -1; n <= 1; n += 2)
                        {
                            B(1, 4.2f, n * 11, .38f, 8.41f, .38f, Steel);
                            B(-9, 4.2f, n * 11, .38f, 8.41f, .38f, Steel);
                            LogBundle(-3, 1, n * 12);
                        }
                        B(-4, 8.46f, 0, 14, .67f, 27, Red);
                        break;
                }
            }

            void ForestStep()
            {
                switch (act)
                {
                    case Activity.Deer:
                        for (int i = 0; i < 3; i++)
                            Bound(i);
                        break;
                    case Activity.Watermill:
                        Spin(0, -time * 42, right);
                        for (int n = Rate(0, 69); n > 0; n--)
                        {
                            Puff(new(4.5f, 10, 2.7f), new(0, -.64f, -3.8f), White, .23f, .69f, true);
                            Puff(new(4.62f, .34f, -1.25f), new(0, 1, -2.61f), White, 1.76f);
                        }
                        Engine(new(4, 4, 0), .28f);
                        break;
                    case Activity.Cascade:
                        RunFalls(0, 0);
                        break;
                    case Activity.Lookout:
                        Spin(0, time * 83, up);
                        Place(1, basePos[1], Quaternion.Euler(8 * Sin(4.7f * time), 31 + 17 * Cos(3 * time), 3));
                        break;
                    case Activity.HighLead:
                        float k = Sin(time * .37f);
                        var grip = new Vector3(3, 13 + 3.46f * k, 24.22f * k);
                        var q = Quaternion.AngleAxis(-5 * Sin(time * .37f) + 1.4f * Cos(time * 2.1f), right);
                        Place(0, grip, q);
                        Place(
                            1,
                            grip + q * (Vector3.down * 4.79f),
                            q * Quaternion.Euler(0, 3 * Sin(time * 1.8f), 0)
                        );
                        Engine(grip, .44f);
                        break;
                    case Activity.Sawmill:
                        Spin(0, time * 394, right);
                        float slide = Sin(time * .85f);
                        Place(1, new(4.8f, 3.4f, slide * 9), Quaternion.identity);
                        Engine(new(5, 2, 0), .52f);
                        if (Abs(slide) < .67f)
                            for (int n = Rate(0, 55); n > 0; n--)
                                Puff(new(5.5f, 3.85f, -1.85f), new(1.48f, 2.34f, -6), Grain, .15f, .52f, true);
                        break;
                }
            }

            void LogBundle(float x, float y, float z)
            {
                var p = new Vector3(x, y, z);
                for (int i = 0; i < 3; i++)
                {
                    var c = p + new Vector3((i - 1) * .56f, i == 1 ? .47f : -.39f, 0);
                    Rod(c - forward * 6, c + forward * 6, .54f, Wood, 9);
                    Rod(c - forward * 6.04f, c - forward * 6, .445f, Sand);
                    Rod(c + forward * 6, c + forward * 6.04f, .445f, Sand);
                }
                for (int i = -1; i <= 1; i += 2)
                    Rod(p + forward * (i * 3.11f), p + forward * (i * 3.11f + .26f), 1.11f, Gold);
            }

            void Stag(int i)
            {
                var hide = i == 0 ? Hex(0x99512e) : Hex(0xc8783c);
                b.Boulder(Vector3.zero, new(.52f, .57f, 1.29f), hide, 9);
                b.Boulder(forward * .66f, new(.49f, .65f, .68f), hide, 8);
                b.Boulder(-forward * .69f, new(.52f, .61f, .69f), hide, 8);
                b.Tube(new(0, .14f, .72f), new(0, .94f, 1.19f), .4f, .24f, hide, 7);
                b.Boulder(new(0, .96f, 1.27f), new(.27f, .32f, .48f), hide, 7);
                b.Boulder(new(0, .93f, 1.67f), new(.19f, .16f, .23f), Carbon, 6);
                b.Boulder(new(0, .26f, -1.08f), new(.26f, .3f, .31f), cream, 6);
                for (int k = -1; k <= 1; k += 2)
                {
                    b.Boulder(new(k * .216f, 1.05f, 1.38f), Vector3.one * .076f, Rubber, 5);
                    b.Tube(new(k * .12f, 1.17f, 1.27f), new(k * .41f, 1.53f, 1.09f), .126f, .016f, hide, 5);
                    if (i == 0)
                    {
                        var a = new Vector3(k * .16f, 1.26f, 1.25f);
                        var c = new Vector3(k * .68f, 1.97f, 1.04f);
                        Rod(a, c, .052f, Sand, 5);
                        for (int j = 1; j <= 3; j++)
                        {
                            var p = Vector3.Lerp(a, c, j / 4f);
                            b.Tube(p, p + new Vector3(k * .14f, .4f, .23f), .055f, .01f, cream, 4);
                        }
                    }
                }
                Save(i * 5);
                for (int l = 0; l < 4; l++)
                {
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var p = right * (k * .244f);
                        bool distal = l % 2 == 1;
                        b.Tube(p, p - up * .74f, distal ? .104f : .213f, distal ? .061f : .096f, hide, 6);
                        if (distal)
                            b.Box(p - up * .705f, new(.157f, .166f, .23f), InkBlue);
                    }
                    Save(i * 5 + l + 1);
                }
            }

            void Bound(int i)
            {
                float a = time * .367f - i * .391f;
                float gait = 11.2f * time + 2.6f * i;
                float elevation = Pow(Max(0, Sin(gait)), 1.6f);
                var root = new Vector3((9 - i * 1.42f) * Cos(a), 1.44f + .57f * elevation, 24 * Sin(a));
                var face = Quaternion.LookRotation(new Vector3(-(9 - i * 1.42f) * Sin(a), 0, 24 * Cos(a)));
                var q = face * Quaternion.Euler(-7.3f * Cos(gait), 0, 0);
                Place(i * 5, root, q);
                for (int leg = 0; leg < 2; leg++)
                {
                    int n = i * 5 + leg * 2 + 1;
                    float dir = 1 - leg * 2;
                    Vector3 hip = root + q * new Vector3(0, 0, .75f * dir);
                    // Hinge at the knee, extend into the landing and draw the legs
                    // close to the body while airborne. Hooves stay above the field.
                    float swing = dir * (23 * Cos(gait) + 34 * elevation);
                    var thigh = face * Quaternion.Euler(swing, 0, 0);
                    Vector3 knee = hip + thigh * (Vector3.down * .74f);
                    float angle = Max(Acos(Clamp01((knee.y - .072f) / .74f)) * Rad2Deg, 12 + 56 * elevation);
                    Place(n, hip, thigh);
                    Place(n + 1, knee, face * Quaternion.Euler(dir * angle, 0, 0));
                }
            }

            // A stepped curtain with individual moving streaks. The second version
            // runs against the upstream wall of Redwood Ravine below the jump.
            void Cascade(float offset, float height)
            {
                for (int i = 0; i < 14; i++)
                {
                    float w = 1.04f + .51f * Sin(i * 3.12f);
                    B(0, 0, 0, .169f, 2 + i % 4, w, i % 3 == 0 ? White : Ice);
                    Save(i);
                }
                var r = new Dice(61507);
                var p = new Vector3(offset, height, 0);
                for (int i = -8; i <= 8; i++)
                {
                    float h = Abs(i) < 4 ? 15 : 16 + r.R(0, 9);
                    var side = p + new Vector3(-10, 0, i * 3.13f);
                    b.Boulder(side + up * 2, new(9, h, 5.62f), Steel * r.R(.72f, 1.11f), 7);
                    if (Abs(i) > 3)
                        Botany.Fir(b, side + up * (h * .78f), r.R(6, 14), Pine, false, ref r);
                }
                b.Box(p + new Vector3(-4, 7.8f, 0), new(5, 16.5f, 21.4f), Hex(0x52aac6));
                for (int i = -5; i <= 5; i++)
                    b.Box(
                        p + new Vector3(-1.36f + Sin(i * 2.16f) * .136f, 7.76f, i * 1.91f),
                        new(.57f, 16.69f, 2.04f),
                        i % 2 == 0 ? Ice : Hex(0x64b7d6)
                    );
                if (offset == 0)
                {
                    Pond(Lake, 13, 30);
                    for (int k = -1; k <= 1; k += 2)
                    for (int i = 0; i < 7; i++)
                        b.Boulder(new(r.R(-4, 8), 0, (12 + 2.31f * i) * k), new(3.2f, r.R(1, 5), 3.8f), Steel, 6);
                }
            }

            void RunFalls(float offset, float height)
            {
                for (int i = 0; i < 14; i++)
                {
                    float u = Repeat(time * .586f + i * .4537f, 1);
                    float z = i * 1.42f - 9.16f;
                    Place(
                        i,
                        new(offset - .78f + u * .88f, height + 14.76f - 13.66f * u * u, z),
                        Quaternion.Euler(0, 0, 2 + u * 5)
                    );
                    part[i].localScale = new(1, .17f + u, 1);
                }
                for (int i = Rate(0, 93); i > 0; i--)
                {
                    var p = new Vector3(offset + .36f, height + .58f, 9.25f * Sin(time * 87 + i * 7));
                    Puff(p, up * 3.1f + right * 2.1f, White, 4.49f);
                }
            }
        }
    }
}
