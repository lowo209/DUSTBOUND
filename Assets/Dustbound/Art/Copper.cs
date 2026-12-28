using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        sealed partial class Landmark
        {
            void Desert()
            {
                var random = new Dice(92311);
                switch (act)
                {
                    case Activity.WindPump:
                        Windmill(true);
                        B(0, 0, 0, .19f, 9.23f, .23f, Steel);
                        Save(1, new(2, 5.83f, 0));
                        for (int i = -1; i <= 1; i += 2)
                        for (int j = -1; j <= 1; j += 2)
                        {
                            Rod(new(2 + 3 * i, 0, j * 3), new(2 + .67f * i, 11, j * .67f), .145f, Steel);
                            for (int n = 0; n < 3; n++)
                            {
                                float d = 3 - .733f * n;
                                Rod(
                                    new(2 + i * d, n * 3.47f, j * d),
                                    new(2 - i * (d - .733f), n * 3.47f + 3.47f, j * (d - .733f)),
                                    .1f,
                                    Steel
                                );
                            }
                        }
                        Rod(new(1, 11, 0), new(4.29f, 11, 0), .34f, Steel);
                        Rod(new(2, 0, 0), new(2, 3, 0), .74f, Red);
                        Rod(new(2, 2.4f, 0), new(2, 2.4f, -7), .26f, Aluminium);
                        B(2, 1, -9, 4.63f, 2, 4.32f, Wood);
                        B(2, 2, -9, 4.26f, .13f, 3.98f, Lake);
                        var tank = new Vector3(-2, 0, 13);
                        Rod(tank, tank + up * 5.7f, 4.95f, Aluminium, 14);
                        b.Tube(tank + up * 5.67f, tank + up * 7, 5.3f, .6f, Red, 14);
                        for (int n = 0; n < 2; n++)
                            Rod(tank + up * (1.1f + 3 * n), tank + up * (1.4f + 3 * n), 5, Ocean, 14);
                        Barrier(8, -21, 23, Wood);
                        break;
                    case Activity.Quarry:
                        for (int j = 0; j < 12; j++)
                        {
                            var q = Quaternion.AngleAxis(j * 30, right);
                            var dir = q * up;
                            Rod(Vector3.zero, dir * 5.19f, .184f, Gold);
                            b.Box(dir * 5.1f, new(2.98f, 1.08f, 1.9f), Gold, q * Quaternion.Euler(18, 0, 0));
                            b.Box(dir * 5.31f + q * forward * .91f, new(3.1f, .72f, .22f), InkBlue, q);
                            for (int k = -1; k <= 1; k += 2)
                            {
                                var dx = right * 1.35f * k;
                                Rod(
                                    dx + dir * 4.68f,
                                    dx + Quaternion.AngleAxis(30, right) * dir * 4.68f,
                                    .27f,
                                    Steel
                                );
                            }
                        }
                        Rod(-right * 1.72f, right * 1.72f, 2.39f, Steel, 12);
                        Rod(right * 1.71f, right * 1.93f, 1.46f, Gold, 12);
                        Save(0, new(3.2f, 5.08f, -9));
                        for (int i = 1; i <= 8; i++)
                        {
                            b.Boulder(default, new(.47f, .42f, .35f), i % 2 == 0 ? Bark : Clay, 6);
                            Save(i);
                        }
                        B(-2, .04f, 0, 26, .14f, 49, Sand);
                        BoxTruck(Stripe, new(4, 0, 14));
                        for (int i = 0; i < 8; i++)
                        {
                            float z = i * 2.34f - 7;
                            Rod(new(1, 0, z), new(1, 7 + .23f * z, z), .18f, Steel);
                            Rod(new(5, 0, z), new(5, 7 + .23f * z, z), .18f, Steel);
                            if (i % 2 == 0)
                                Rod(new(5, 0, z), new(5, 7 + .23f * (z + 2), z + 2.34f), .18f, Gold);
                        }
                        var p = new Vector3(3, 5.93f, -5);
                        var end = new Vector3(3, 10.05f, 14);
                        b.Box(
                            (p + end) * .5f,
                            new(3.39f, .64f, (end - p).magnitude),
                            InkBlue,
                            Quaternion.LookRotation(end - p)
                        );
                        Rod(p + right * 1.72f, end + right * 1.72f, .31f, Gold);
                        Rod(p - right * 1.72f, end - right * 1.72f, .31f, Gold);
                        for (int i = 0; i < 9; i++)
                            b.Boulder(
                                new(-11, 0, (i - 4) * 6),
                                new(8.43f, random.R(8, 19), 7.8f),
                                Clay * random.R(.73f, 1.31f),
                                7
                            );
                        break;
                    case Activity.Dust:
                        // Sparse grit spinning inside the two columns. The finer spray
                        // drifts away with the wind, leaving distinct trails on the playa.
                        for (int i = 0; i < 2; i++)
                        {
                            for (int k = 0; k < 52; k++)
                            {
                                float y = random.R(.1f, 14);
                                float a = y * .93f + random.R(-2.2f, 2.77f);
                                float r = .81f + y * .19f;
                                var c = new Vector3(Cos(a) * r, y, Sin(a) * r);
                                var q = Quaternion.Euler(7, -Rad2Deg * a, 0);
                                b.Box(c, new(.11f, .15f, random.R(.21f, .87f)), k % 4 == 0 ? Bark : Clay, q);
                            }
                            Save(i);
                        }
                        for (int n = 0; n < 4; n++)
                        {
                            for (int k = 0; k < 22; k++)
                            {
                                float a = k * 2.13f;
                                var dir = new Vector3(Cos(a), Sin(a), Sin(3 * a)).normalized;
                                Rod(-dir * .6f, dir, .048f, k % 2 == 0 ? Wood : Grain, 4);
                            }
                            Save(n + 2);
                        }
                        Pond(Hex(0xe9b86c), 13, 31);
                        for (int i = 0; i < 6; i++)
                            b.Boulder(new(-12, 0, (i - 3) * 9), new(7, random.R(1, 7), 7), Sand, 5);
                        break;
                    case Activity.Baja:
                        // Open-frame rally raid truck. Body pitch follows the launch
                        // velocity, all four tyres roll on their own full-width axles.
                        B(0, 1.02f, 0, 2.34f, .78f, 5.48f, Stripe);
                        B(0, 1.51f, .06f, 2.43f, .39f, 5.64f, cream);
                        B(0, 2, .34f, 2.15f, 1.13f, 2.09f, Glass);
                        B(0, 2.62f, .34f, 2.42f, .27f, 2.42f, Stripe);
                        B(0, 1.08f, -2.84f, 2.11f, .41f, .25f, Carbon);
                        for (int j = -1; j <= 1; j += 2)
                        {
                            Rod(new(j * 1.1f, 2.44f, -.5f), new(j * 1.14f, 1.33f, -2.4f), .099f, Steel);
                            B(j * .95f, 1.31f, 2.83f, .48f, .33f, .09f, cream);
                            B(j * .98f, 1.45f, -2.84f, .47f, .28f, .13f, Red);
                            B(0, 1.91f, -2.19f, 2.92f, .16f, .38f, Carbon);
                        }
                        for (int k = -2; k <= 2; k++)
                            B(k * .44f, 2.87f, 1.29f, .33f, .19f, .21f, cream);
                        Save(0);
                        for (int endAxle = 1; endAxle <= 2; endAxle++)
                        {
                            Rod(-right * 1.51f, right * 1.51f, .19f, Steel);
                            for (int j = -1; j <= 1; j += 2)
                            {
                                float s = 1.2f * j;
                                Rod(right * (s - .41f), right * (s + .41f), .73f, Rubber, 12);
                                Rod(right * (s + .41f * j), right * (s + .46f * j), .49f, Gold, 10);
                                for (int i = 0; i < 4; i++)
                                    Rod(
                                        right * (s + .46f * j),
                                        right * (s + .46f * j) + Quaternion.AngleAxis(90 * i, right) * up * .46f,
                                        .088f,
                                        InkBlue,
                                        4
                                    );
                            }
                            Save(endAxle);
                        }
                        // Sandstone window and two short kickers parallel to the course.
                        for (int j = -1; j <= 1; j += 2)
                        {
                            var foot = new Vector3(-6, 0, j * 12);
                            b.Boulder(foot, new(6.26f, 13.43f, 5.57f), Clay, 8);
                            b.Boulder(foot + up * 10, new(4.73f, 5.19f, 4.62f), Hex(0xcf7645), 6);
                            b.Box(new(-6, 12.88f, 0), new(6, .99f, 26), Sand);
                            b.Box(new(-6, 11.43f, 0), new(6, 2.11f, 25), Clay);
                            b.Box(
                                new(6, .53f, 9 * j),
                                new(6.86f, 1.61f, 8.65f),
                                Sand,
                                Quaternion.Euler(j * 15, 0, 0)
                            );
                        }
                        break;
                }
            }

            void DesertStep()
            {
                switch (act)
                {
                    case Activity.WindPump:
                        Spin(0, time * 124, right);
                        part[1].localPosition = basePos[1] + up * (.53f * Sin(time * 2.16f));
                        for (int i = Rate(0, 24); i > 0; i--)
                            Puff(new(2, 2.36f, -7), new(0, .61f, -2.1f), Ice, .17f, .35f, true);
                        break;
                    case Activity.Quarry:
                        Spin(0, time * 64, right);
                        for (int i = 1; i <= 8; i++)
                        {
                            float t = Repeat(time * .147f + i * .125f, 1);
                            var p = Vector3.Lerp(new(3.74f, 6.51f, -5), new(3.68f, 10.7f, 14), t);
                            Place(i, p, Quaternion.Euler(0, 21 * i, 0));
                        }
                        for (int i = Rate(0, 29); i > 0; i--)
                        {
                            Puff(new(3.68f, 10.7f, 14), new(.43f, -5, .84f), Wood, .46f, .78f, true);
                            Puff(new(3.79f, 3.5f, 14.4f), up * 1.85f, Sand, 2.73f);
                            Puff(new(3.2f, .26f, -9), up * 1.67f, Sand, 2.23f);
                        }
                        Engine(new(3, 6, 0), .78f);
                        break;
                    case Activity.Dust:
                        int count = Rate(0, 91);
                        for (int i = 0; i < 2; i++)
                        {
                            float a = time * (i == 0 ? .42f : -.36f);
                            var p = new Vector3(
                                (i == 0 ? 4 : -6) + Cos(a) * 2,
                                0,
                                (i == 0 ? -5 : 6) + 11 * Sin(a)
                            );
                            var q = Quaternion.Euler(0, time * 198 + i * 90, 6 * Sin(a));
                            Place(i, p, q);
                            for (int j = 0; j < count; j++)
                            {
                                float u = Repeat(time * 2.39f + j * .613f, 1);
                                float theta = time * 17 + j * 1.71f;
                                var dir = new Vector3(Cos(theta), 0, Sin(theta));
                                Puff(
                                    p + up * (14 * u) + dir * (.64f + u * 1.61f),
                                    up * 4.61f + Vector3.Cross(up, dir) * 3.42f,
                                    i == 0 ? Sand : Grain,
                                    2.74f + 4.8f * u
                                );
                                if (j == 0)
                                    Puff(p, up * 2.15f, Clay, 3.2f);
                            }
                        }
                        for (int i = 0; i < 4; i++)
                        {
                            float u = Repeat(time * .18f + i * .25f, 1);
                            var p = new Vector3(7.7f - .86f * i, .85f + Abs(Sin(PI * u * 7)) * .52f, -28 + 56 * u);
                            Place(2 + i, p, Quaternion.Euler(384 * time, 11 * i, 29));
                            part[2 + i].localScale = Vector3.one * SmoothStep(0, 1, Min(u, 1 - u) * 7);
                        }
                        break;
                    case Activity.Baja:
                        float a0 = beat * .856f;
                        float x = 7.15f * Cos(a0),
                            z = 23 * Sin(a0);
                        float dv = Max(0, Abs(z) - 4.87f);
                        float h =
                            x < 0 ? 0
                            : Abs(z) < 4.87f ? 2.36f + .31f * (1 - z * z / 23.72f)
                            : 2.36f * Clamp01(1 - dv / 8.35f);
                        float pitch = x <= 0 || Abs(z) > 13.24f ? 0 : Clamp(z * 2.72f, -15, 15);
                        var pos = new Vector3(x, h + .063f, z);
                        var face =
                            Quaternion.LookRotation(new(-7.15f * Sin(a0), 0, 23 * Cos(a0)))
                            * Quaternion.Euler(pitch, 0, 0);
                        Place(0, pos + up * (Sin(time * 17) * .067f), face);
                        for (int i = 1; i <= 2; i++)
                            Place(
                                i,
                                pos + face * new Vector3(0, .73f, (i * 2 - 3) * 1.77f),
                                face * Quaternion.Euler(time * 1420, 0, 0)
                            );
                        if (h < 2.1f)
                            for (int j = Rate(0, 59); j > 0; j--)
                                Puff(pos - face * forward * 1.85f, -forward * 3 + up * 1.2f, Sand, 2.61f);
                        Engine(pos + up * 2, .68f);
                        break;
                }
            }
        }
    }
}
