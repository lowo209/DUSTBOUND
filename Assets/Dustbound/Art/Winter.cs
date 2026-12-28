using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        sealed partial class Landmark
        {
            void Snow()
            {
                var r = new Dice(4873);
                switch (act)
                {
                    case Activity.Floes:
                        for (int i = 0; i < 16; i++)
                        {
                            float w = r.R(1.31f, 2.04f);
                            b.Tube(-up * .22f, up * .55f, w * .94f, w, Ice, 6);
                            b.Tube(up * .55f, up * .82f, w, w * .87f, White, 6);
                            Save(i);
                            values[i] = r.R(-1, 1);
                        }
                        B(-3.7f, .077f, 0, 20, .06f, 57, Ocean);
                        for (int s = -1; s <= 1; s += 2)
                        for (int i = -8; i <= 8; i++)
                        {
                            var p = new Vector3(-3.7f + s * 10.11f, -.2f, i * 3.48f);
                            b.Boulder(p, new(2.36f, r.R(1.1f, 2.49f), 3.7f), White, 6);
                        }
                        for (int i = 0; i < 34; i++)
                            B(-14.1f + i * .67f, 3.54f, 8, .64f, .35f, 4.43f, Wood);
                        for (int i = -1; i <= 1; i += 2)
                        {
                            float z = 8 + i * 1.98f;
                            B(-3, 3.16f, z, 22.72f, .62f, .34f, Bark);
                            B(-3, 4.93f, z, 22.72f, .17f, .22f, Bark);
                            B(-3, 5.08f, z, 22.72f, .15f, .23f, White);
                            for (int j = 0; j <= 6; j++)
                            {
                                float x = -14 + j * 3.68f;
                                B(x, 4.18f, z, .21f, 1.52f, .2f, Bark);
                                if (j % 2 == 0)
                                    B(x, 1.61f, z, .55f, 3.23f, .58f, Wood);
                            }
                        }
                        for (int i = -1; i <= 1; i += 2)
                            b.Box(
                                new(-3 + i * 13, 1.64f, 8),
                                new(5.2f, .37f, 4.34f),
                                Wood,
                                Quaternion.AngleAxis(-i * 43, forward)
                            );
                        break;
                    case Activity.SnowGuns:
                        for (int i = 0; i < 2; i++)
                        {
                            float z = 28 * i - 14;
                            Rod(-forward * 1.6f, forward * 1.46f, 1.86f, Gold, 12);
                            Rod(-forward * 1.75f, -forward * 1.31f, 1.92f, Steel, 12);
                            Rod(forward * 1.36f, forward * 1.68f, 1.94f, Steel, 12);
                            Rod(forward * 1.68f, forward * 1.72f, 1.65f, Rubber, 12);
                            for (int j = 0; j < 12; j++)
                            {
                                Vector3 n = new(Cos(PI * j / 6), Sin(PI * j / 6), 0);
                                Rod(n * 1.77f + forward * 1.69f, n * 1.71f + forward * 2, .124f, White);
                            }
                            Save(i * 2, new(-4, 4.48f, z));
                            for (int j = 0; j < 5; j++)
                            {
                                float a = 72 * j;
                                b.Box(
                                    Quaternion.AngleAxis(a, forward) * up * .79f + forward * 1.78f,
                                    new(.34f, 1.52f, .08f),
                                    Aluminium,
                                    Quaternion.AngleAxis(a + 8, forward)
                                );
                            }
                            Rod(forward * 1.7f, forward * 1.94f, .46f, Stripe, 8);
                            Save(i * 2 + 1);
                        }
                        for (int i = -1; i <= 1; i += 2)
                        {
                            int z = i * 14;
                            B(-4, .85f, z, 3.88f, 1.7f, 3.74f, Steel);
                            B(-4, 1.37f, z, 4.01f, .46f, 3.86f, Stripe);
                            Rod(new(-4, 1.5f, z), new(-4, 4.47f, z), .58f, Rubber, 8);
                            for (int j = 0; j < 7; j++)
                                b.Boulder(
                                    new(r.R(-1, 5), 0, z - r.R(1, 8)),
                                    new(3.21f, r.R(1, 3.3f), 4.37f),
                                    White,
                                    7
                                );
                        }
                        Barrier(10, -22, 22, Steel);
                        break;
                    case Activity.Chairlift:
                        SkiLift();
                        break;
                    case Activity.Avalanche:
                        // Separate fracture lines along the crown. Each slab carries
                        // its own front, compacts at the run-out and remains there.
                        for (int i = 0; i < 16; i++)
                        {
                            float size = r.R(.77f, 1.19f);
                            for (int k = 0; k < 6; k++)
                                b.Boulder(
                                    new(r.R(-2.31f, 2.22f), r.R(-.46f, .58f), r.R(-1.76f, 1.76f)),
                                    new(r.R(1.67f, 2.84f), size * r.R(.78f, 1.86f), r.R(1.24f, 2.75f)),
                                    k == 0 ? Ice : White * r.R(.85f, 1.04f),
                                    6
                                );
                            Save(
                                i,
                                new(
                                    -13.1f + (i % 2) * 4.66f,
                                    r.R(.28f, .75f),
                                    -19.5f + (i / 2) * 5.49f + r.R(-1.2f, 1.2f)
                                )
                            );
                            values[i] = r.R(-.16f, .31f) + .065f * (i / 2);
                        }
                        for (int i = -8; i <= 8; i++)
                        {
                            float z = i * 3;
                            b.Boulder(new(-13, 6, z), new(6.6f, r.R(11, 17), 6.18f), Steel * r.R(.57f, 1.14f), 6);
                            b.Boulder(new(-13, 16.3f, z), new(5.5f, r.R(3.12f, 7.21f), 6.34f), White, 6);
                            for (int s = -1; s <= 1; s += 2)
                                b.Boulder(
                                    new(i * 1.31f, Max(0, 4.2f - i * 1.25f), s * 24.3f),
                                    new(3.34f, r.R(1.34f, 4.88f), 4.24f),
                                    Steel,
                                    6
                                );
                        }
                        B(-5, 7.2f, 0, 28.5f, 1.48f, 48, White, -42);
                        B(-8, 1.5f, 0, 17, 5.6f, 47.55f, White);
                        Barrier(11, -24, 24, Stripe);
                        break;
                }
            }

            void SkiLift()
            {
                for (int i = 0; i < 10; i++)
                {
                    Rod(new(0, 0, 0), new(0, -2.36f, 0), .098f, Steel);
                    Rod(new(0, -2.36f, 0), new(0, -3.38f, -.77f), .084f, Steel);
                    B(0, -3.4f, -.8f, 2.74f, 1.36f, .27f, Rubber);
                    B(0, -4, 0, 2.74f, .25f, 1.62f, Stripe);
                    if (i % 3 != 0)
                    {
                        for (int j = -1; j <= 1; j += 2)
                        {
                            float x = j * .56f;
                            B(x, -3.26f, -.12f, .72f, 1.28f, .88f, (j == 1) ? Gold : Green);
                            Rod(new(x, -2.61f, 0), new(x, -2.07f, 0), .33f, White, 7);
                            B(x, -2.39f, .29f, .58f, .19f, .15f, Glass);
                            for (int s = -1; s <= 1; s += 2)
                            {
                                float a = x + .21f * s;
                                B(a, -3.8f, .59f, .24f, .32f, 1.45f, Steel);
                                Rod(new(a, -3.77f, 1.1f), new(a, -4.75f, 1.35f), .165f, InkBlue);
                                B(a, -4.82f, 1.41f, .194f, .1f, 2.94f, Red);
                            }
                        }
                    }
                    Save(i);
                }
                for (int j = -1; j <= 1; j += 2)
                {
                    float z = j * 18,
                        y = 12 + z * .237f;
                    Rod(new(0, 0, z), new(0, y - .28f, z), .65f, Steel, 8);
                    Rod(new(0, y - .39f, z), new(0, y, z), 3.24f, Stripe, 15);
                    Rod(new(j * 3.24f, 12 - 18 * .237f, -18), new(j * 3.24f, 12 + 18 * .237f, 18), .096f, Rubber);
                    B(0, 1.29f, z, 2.27f, 2.59f, 2.27f, Gold);
                }
            }

            void SnowStep()
            {
                switch (act)
                {
                    case Activity.Floes:
                        for (int i = 0; i < 16; i++)
                        {
                            float u = Repeat(.095f * time + (i / 4) * .25f + .031f * values[i], 1);
                            Vector3 p = new(
                                -9.58f + 3.99f * (i % 4) + .48f * Sin(time + 2 * i),
                                .08f + .13f * Sin(time * 2.7f + i),
                                28 - 56 * u
                            );
                            float fade = Clamp01(Min(u, 1 - u) * 18);
                            Place(
                                i,
                                p,
                                Quaternion.Euler(
                                    3 * Cos(i + time * 2.7f),
                                    values[i] * time * 24 + 38 * i,
                                    4 * Sin(time * 2 + i)
                                )
                            );
                            part[i].localScale = new(1, fade, 1);
                        }
                        for (int j = Rate(0, 28); j > 0; j--)
                            Puff(new(-6.64f, .22f, 5.82f), new(1, .66f, -3.77f), White, .94f, .86f);
                        break;
                    case Activity.SnowGuns:
                        for (int i = 0; i < 2; i++)
                        {
                            Vector3 p = basePos[2 * i];
                            var q = Quaternion.Euler(
                                -14 + 6 * Sin(time * 1.54f + i),
                                63 + i * 58 + 23 * Sin(time * 1.23f + 3 * i),
                                0
                            );
                            Place(i * 2, p, q);
                            Place(i * 2 + 1, p, q * Quaternion.AngleAxis(time * 815, forward));
                            for (int j = Rate(i, 83); j > 0; j--)
                            {
                                var v = q * new Vector3(Cos(j + time * 49), 1 + Sin(j + time * 84), 13);
                                Puff(p + q * forward * 1.92f, v, White, 1.84f, 1.09f);
                                if (j == 1)
                                    Puff(p + q * forward * 1.97f, v * 1.06f, Ice, .21f, 1.43f, true);
                            }
                            if (i == 0)
                                Engine(p, .3f);
                        }
                        break;
                    case Activity.Chairlift:
                        // Constant rope speed through both semicircular return sheaves.
                        const float arc = 3.24f * PI,
                            length = 72 + 2 * arc;
                        for (int i = 0; i < 10; i++)
                        {
                            float t = Repeat(time * 5.36f + i * length * .1f, length);
                            int dir = t < 36 + arc ? 1 : -1;
                            float d = Repeat(t, 36 + arc);
                            float a = Max(d - 36, 0) / 3.24f;
                            float z = dir * (Min(d, 36) - 18 + 3.24f * Sin(a));
                            var p = new Vector3(3.24f * dir * Cos(a), 12 + Clamp(z, -18, 18) * .237f, z);
                            Place(
                                i,
                                p,
                                Quaternion.Euler(
                                    1.79f * Sin(time * 2 + i),
                                    (dir == 1 ? 0 : 180) - a * Rad2Deg,
                                    2.6f * Sin(time * 1.43f + .41f * i)
                                )
                            );
                        }
                        break;
                    case Activity.Avalanche:
                        for (int i = 0; i < 16; i++)
                        {
                            float age = Max(0, beat + 2.2f - values[i]);
                            var from = basePos[i];
                            float stop = 3.52f + 1.85f * (i % 2) + .55f * Sin(i);
                            float run = stop - from.x;
                            float t = Clamp01(age / Sqrt(run / 2.63f));
                            // Constant acceleration down the bed, losing speed in the fan of debris.
                            float u = t < .8f ? 1.25f * t * t : 1 - 5 * (1 - t) * (1 - t);
                            float x = from.x + run * u;
                            var p = new Vector3(
                                x,
                                Max(.04f, 8.28f - (x + 5) * .9004f) + from.y,
                                from.z * (1 + .1f * u)
                            );
                            Place(
                                i,
                                p,
                                Quaternion.Euler(
                                    7 * u * Sin(i),
                                    u * 17 * Sin(i * 1.51f),
                                    -42 + 36 * SmoothStep(0, 1, u)
                                )
                            );
                            if (i % 4 == 0 && t > .09f && t < 1)
                            {
                                for (int j = Rate(i / 4, 62); j > 0; j--)
                                {
                                    Vector3 pos = p + new Vector3(2, .8f, Sin(47 * time + i) * 3.78f);
                                    Puff(pos, new(4 * t, 2.47f, 2 * Sin(52 * time)), White, 3 + t * 2.39f, 1.38f);
                                    if (j == 1)
                                        Puff(pos, new(1.3f, 3.38f, 1.49f), White, 2.1f, 1.36f);
                                }
                            }
                        }
                        break;
                }
            }
        }
    }
}
