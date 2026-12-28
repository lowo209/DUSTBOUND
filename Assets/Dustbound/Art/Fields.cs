using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        sealed partial class Landmark
        {
            // Sunfields. The grain and fruit follow continuous belt-to-bin paths,
            // and the shunter eases to a halt before reversing under the signals.
            void Farm()
            {
                switch (act)
                {
                    case Activity.Orchard:
                        for (int i = 0; i < 9; i++)
                        {
                            b.Boulder(Vector3.zero, new(.32f, .34f, .33f), i % 3 == 0 ? Gold : Red, 7);
                            Rod(up * .26f, up * .49f, .048f, Wood, 4);
                            b.Boulder(new(.11f, .41f, 0), new(.23f, .077f, .14f), Green, 5);
                            Save(i);
                        }
                        // Drive wheel for the grader.
                        Rod(-right * .38f, right * .38f, 1.43f, Steel, 16);
                        for (int j = 0; j < 6; j++)
                        {
                            var u = Quaternion.AngleAxis(j * 60, right) * up;
                            Rod(right * .4f, right * .4f + u * 1.3f, .103f, Gold, 4);
                        }
                        Save(9, new(7, 4.37f, 3.8f));
                        var random = new Dice(1457);
                        for (int row = 0; row < 3; row++)
                        for (int n = -3; n <= 3; n++)
                        {
                            var p = new Vector3(-12 + row * 6, 0, n * 8 + row * 1.7f);
                            OrchardTree(p, ref random);
                        }
                        B(5, 2.4f, 3.8f, 3.8f, 5, 4, Leaf);
                        B(5, 5.25f, 3.8f, 4.68f, .65f, 4.82f, Gold);
                        var low = new Vector3(5, 1.28f, -12);
                        var high = new Vector3(5, 5.61f, 3.8f);
                        b.Box(
                            (low + high) * .5f,
                            new(2.42f, .35f, (low - high).magnitude),
                            Rubber,
                            Quaternion.LookRotation(high - low)
                        );
                        for (int n = -1; n <= 1; n += 2)
                        {
                            var edge = right * 1.26f * n;
                            Rod(low + edge, high + edge, .19f, Gold);
                            for (int k = 0; k < 4; k++)
                            {
                                var p = Vector3.Lerp(low, high, k * .28f) + edge;
                                Rod(p, p - up * p.y, .135f, Leaf);
                            }
                        }
                        for (int m = 0; m < 3; m++)
                        {
                            float z = 8.1f + 5.23f * m;
                            for (int k = 0; k < 4; k++)
                            {
                                B(5, .36f + k * .52f, z, 5.1f, .42f, 4.3f, Wood);
                                B(5, .36f + k * .52f, z, 5.27f, .26f, 4.41f, Sand);
                            }
                            for (int i = 0; i < 47; i++)
                                b.Boulder(
                                    new(
                                        5 + random.R(-2.2f, 2.2f),
                                        random.R(2.05f, 2.66f),
                                        z + random.R(-1.89f, 1.89f)
                                    ),
                                    Vector3.one * .32f,
                                    i % 4 == 0 ? Gold : Red,
                                    5
                                );
                        }
                        break;
                    case Activity.Elevator:
                        BoxTruck(Gold, new(5, 0, -1));
                        Save(0);
                        B(0, 0, 0, 1.3f, .49f, 1.7f, Red);
                        Save(1, new(5, 8.7f, 0));
                        for (int i = -1; i <= 1; i++)
                        {
                            var p = new Vector3(-7, 0, i * 12);
                            float h = i == 0 ? 17 : 13.6f;
                            b.Tube(p, p + up * h, 5, 5, i == 0 ? cream : Aluminium, 16);
                            b.Tube(p + up * h, p + up * (h + 3.26f), 5.41f, .68f, i == 0 ? Red : Ocean, 16);
                            for (int k = 0; k < 5; k++)
                                Rod(
                                    p + up * (1 + k * 2.7f),
                                    p + up * (1.22f + k * 2.7f),
                                    5.08f,
                                    k == 4 ? Stripe : Steel,
                                    16
                                );
                            if (i == 0)
                            {
                                for (int j = -1; j <= 1; j += 2)
                                    Rod(
                                        p + new Vector3(5.1f, 0, j * .57f),
                                        p + new Vector3(5.1f, h, j * .57f),
                                        .087f,
                                        Gold
                                    );
                                for (int n = 0; n < 27; n++)
                                    B(-1.9f, n * .61f, 0, .08f, .1f, 1.24f, Gold);
                            }
                        }
                        B(4, .011f, 0, 9, .12f, 59, Sand);
                        Rod(new(-4, 15, 0), new(5, 10, 0), .81f, Steel);
                        b.Tube(new(5, 10, 0), new(5, 8.61f, 0), 1.27f, .42f, Stripe, 10);
                        B(7.5f, 5, 0, .46f, 10, .45f, Gold);
                        B(5.7f, 9.81f, 0, 4, .48f, .64f, Gold);
                        break;
                    case Activity.Irrigation:
                        for (int i = 0; i < 3; i++)
                        {
                            Rod(-right * 1.4f, right * 1.4f, .12f, Ocean);
                            B(0, 0, 0, .71f, .5f, .64f, Gold);
                            for (int n = -1; n <= 1; n += 2)
                                Rod(right * (n * 1.34f), right * (n * 1.64f) + up * .14f, .16f, Aluminium);
                            Save(i, new(2, 5.17f, (i - 1) * 15));
                        }
                        for (int i = -1; i <= 1; i++)
                        {
                            Rod(new(2, 0, i * 15), new(2, 5.15f, i * 15), .17f, Ocean);
                            for (int n = -1; n <= 1; n += 2)
                            {
                                Rod(new(2, 4.13f, i * 15), new(2 + 2 * n, .78f, i * 15), .11f, Steel);
                                Rod(
                                    new(2 + 2 * n - .24f, .83f, i * 15),
                                    new(2 + 2 * n + .24f, .83f, i * 15),
                                    .85f,
                                    Rubber,
                                    11
                                );
                            }
                        }
                        Rod(new(2, 4, -21), new(2, 4, 21), .28f, Aluminium);
                        for (int i = 0; i < 21; i++)
                            B(-14 + 1.1f * i, .18f, 0, .86f, .52f, 59, i % 2 == 0 ? Green : Hex(0x9ca839));
                        break;
                    case Activity.Mill:
                        Windmill(false);
                        break;
                    case Activity.Shunter:
                        // Diesel with two open wagons and a lit cab.
                        B(0, 1.45f, 0, 3.4f, .71f, 9.8f, Carbon);
                        B(0, 2.78f, 0, 2.8f, 2.4f, 9.11f, Red);
                        B(0, 2.4f, 0, 2.92f, .41f, 9.17f, cream);
                        B(0, 4.3f, 2, 3.26f, 2.1f, 3.7f, Red);
                        B(0, 4.69f, 2, 3.3f, 1.12f, 3.78f, Glass);
                        B(0, 5.52f, 2, 3.8f, .42f, 4.17f, InkBlue);
                        Rod(new(0, 3.9f, -2), new(0, 4.93f, -2), .34f, InkBlue);
                        for (int i = 1; i <= 2; i++)
                        {
                            float z = i * 10.46f;
                            B(0, 2.24f, z, 3.64f, 2.38f, 9.96f, i == 1 ? Ocean : Gold);
                            for (int j = -4; j <= 4; j++)
                                B(0, 2.29f, z + j, 3.85f, 2.23f, .15f, i == 1 ? teal : Wood);
                            B(0, 3.48f, z, 3.82f, .24f, 10.05f, Steel);
                            B(0, 1, z - 5, 1, .6f, 2, InkBlue);
                        }
                        for (int k = 0; k < 3; k++)
                        for (int side = -1; side <= 1; side += 2)
                        for (int j = 0; j < 2; j++)
                        {
                            float z = k * 10.46f + side * (2.15f + j * 1.25f);
                            Rod(new(-1.77f, .99f, z), new(1.77f, .99f, z), .64f, Rubber, 10);
                        }
                        Save(0);
                        B(0, 0, -2, .23f, .69f, 4.64f, Red);
                        B(0, 0, -3.6f, .26f, .71f, .49f, cream);
                        Rod(-right * .22f, right * .23f, .44f, InkBlue);
                        Save(1, new(6.7f, 6.1f, -8));
                        B(6.7f, 2.95f, -8, .29f, 6.4f, .35f, Steel);
                        B(6.7f, 4.74f, -8, .4f, .77f, .45f, Gold);
                        B(0, .034f, 0, 14, .18f, 67, Hex(0x907c6a));
                        for (int x = -4; x <= 2; x += 6)
                        {
                            for (int k = -1; k <= 1; k += 2)
                                B(x + 1.1f * k, .32f, 0, .17f, .22f, 66, Steel);
                            for (int n = -22; n <= 22; n++)
                                B(x, .16f, n * 1.45f, 3.8f, .23f, .46f, Bark);
                        }
                        for (int n = -1; n <= 1; n += 2)
                        {
                            B(-4, 3.2f, 28 * n, 7.3f, 6.5f, 7.6f, Wood);
                            B(-4, 6.7f, 28 * n, 8.3f, .65f, 8.2f, Ocean);
                        }
                        break;
                }
            }

            void FarmStep()
            {
                switch (act)
                {
                    case Activity.Orchard:
                        for (int i = 0; i < 9; i++)
                        {
                            float t = Repeat(time * .209f + i / 9f, 1);
                            var p =
                                t < .83f
                                    ? Vector3.Lerp(new(5, 1.76f, -12), new(5, 6.1f, 3.8f), t / .83f)
                                    : new Vector3(
                                        5,
                                        6.1f - Abs(Pow((t - .83f) / .17f, 2)) * 3.68f,
                                        3.8f + (t - .83f) * 19
                                    );
                            Place(i, p, Quaternion.AngleAxis(time * 172 + 40 * i, right));
                        }
                        Spin(9, 174 * time, right);
                        Engine(new(6, 4, 4), .26f);
                        break;
                    case Activity.Elevator:
                        float shift = 1.5f * Sin(time * .84f);
                        Place(0, forward * shift, Quaternion.identity);
                        part[1].localPosition = basePos[1] + right * (.37f * Sin(time * 3.4f));
                        for (int i = Rate(0, 126); i > 0; i--)
                            Puff(new(5, 8.35f, 0), new(0, -5, 0), Grain, .23f, .67f, true);
                        Engine(new(5, 5, 0));
                        break;
                    case Activity.Irrigation:
                        int count = Rate(0, 53);
                        for (int i = 0; i < 3; i++)
                        {
                            var q = Quaternion.Euler(0, time * 74 + i * 49, 0);
                            Place(i, basePos[i], q);
                            for (int k = -1; k <= 1; k += 2)
                            for (int n = 0; n < count; n++)
                            {
                                var side = q * right * k;
                                Puff(basePos[i] + side * 1.58f, side * 10 + up * 2, Ice, .21f, .8f, true);
                                if (n == 0)
                                    Puff(basePos[i] + side * 4, side * 5, White, 1.86f, .74f);
                            }
                        }
                        break;
                    case Activity.Mill:
                        Spin(0, time * 43, right);
                        break;
                    case Activity.Shunter:
                        float a = Sin(time * .413f);
                        var p0 = new Vector3(2, .03f, a * 15 - 10);
                        Place(0, p0, Quaternion.identity);
                        Spin(1, -62 * SmoothStep(0, 1, InverseLerp(-.73f, .23f, a)), right);
                        Engine(p0 + up * 3, .71f);
                        for (int n = Rate(0, 16); n > 0; n--)
                            Puff(p0 + new Vector3(0, 4.76f, -2), up * 3.3f - forward * 2, Steel, 1.89f);
                        break;
                }
            }

            void OrchardTree(Vector3 p, ref Dice r)
            {
                float h = r.R(2.65f, 4.9f);
                Rod(p - up * .2f, p + up * h, .24f, Bark);
                b.Boulder(p + up * h, new(2.92f, 2.8f, 2.61f), Green * r.R(.83f, 1.22f), 8);
                b.Boulder(p + up * (h + 1.4f) + forward, new(2.05f, 1.96f, 1.79f), Leaf * 1.31f, 7);
                for (int i = 0; i < 13; i++)
                {
                    float a = r.R(-2.35f, 1.35f);
                    b.Boulder(
                        p + new Vector3(2.42f * Cos(a), h + r.R(-.83f, .77f), 2.39f * Sin(a)),
                        Vector3.one * r.R(.196f, .297f),
                        i % 4 == 0 ? Gold : Red,
                        5
                    );
                }
            }

            void Windmill(bool pump)
            {
                int blades = pump ? 14 : 4;
                float radius = pump ? 5.67f : 9;
                for (int i = 0; i < blades; i++)
                {
                    var q = Quaternion.AngleAxis(i * 360f / blades, right);
                    var p = q * up;
                    Rod(Vector3.zero, p * radius, pump ? .078f : .12f, Wood);
                    var mid = p * (radius * .65f);
                    b.Box(
                        mid,
                        new(.22f, radius * (pump ? .46f : .71f), pump ? 1.1f : 1.75f),
                        pump ? (i % 2 == 0 ? Steel : Aluminium) : cream,
                        q * Quaternion.Euler(0, pump ? 29 : 9, 0)
                    );
                    if (!pump)
                        for (int j = 0; j < 7; j++)
                            b.Box(
                                p * (radius * (.37f + j * .094f)) + right * .155f,
                                new(.12f, .092f, 1.8f),
                                Bark,
                                q
                            );
                    b.Box(
                        p * (radius * .89f) + right * .12f,
                        new(.11f, .66f, pump ? 1.04f : 1.77f),
                        pump ? Stripe : Red,
                        q
                    );
                }
                Rod(-right * 1.36f, right * .67f, .81f, Rubber, 10);
                Rod(right * .69f, right * .82f, .57f, Gold);
                Save(0, new(5, pump ? 11 : 13, 0));
                if (pump)
                    return;
                b.Tube(Vector3.zero, up * 13, 5.29f, 3.26f, cream, 12);
                b.Tube(up * 12.7f, up * 17.28f, 4.46f, .42f, Red, 12);
                Rod(up * 7.69f, up * 8.15f, 5.47f, Wood, 12);
                B(5, 13, 0, 5.7f, 1, 1, Bark);
                for (int i = -1; i <= 1; i++)
                {
                    float a = i * .83f;
                    B(4.79f * Cos(a), 4.13f, 4.79f * Sin(a), .52f, 2.27f, 1.14f, Glass);
                }
                for (int k = -2; k <= 2; k++)
                {
                    float z = 20 + k * 2;
                    b.Tube(new(-9, 0, z), new(-5, 0, z), .95f, 1.01f, Grain, 10);
                }
                Barrier(9, -24, 24, Wood);
            }

            // A six-wheel tipper facing the approaching driver.
            void BoxTruck(Color c, Vector3 p)
            {
                var t = p - forward * 4.68f;
                b.Box(p + up * 1.2f, new(3, .64f, 12), Rubber);
                b.Box(t + up * 2.45f, new(3.43f, 3.17f, 3.21f), c);
                b.Box(t + up * 3.36f - forward * .13f, new(3.52f, 1.33f, 3.19f), Glass);
                b.Box(t + up * 4.12f, new(3.7f, .28f, 3.59f), cream);
                b.Box(t + up * 1.55f - forward * 1.62f, new(2.56f, .76f, .24f), InkBlue);
                b.Box(p + up * 1.83f + forward * 1.25f, new(3.57f, .44f, 8.12f), Steel);
                for (int k = -1; k <= 1; k += 2)
                {
                    b.Box(t + new Vector3(k * 1.23f, 1.85f, -1.7f), new(.5f, .39f, .21f), cream);
                    b.Box(p + new Vector3(k * 1.77f, 2.74f, 1.25f), new(.19f, 1.68f, 8.12f), c);
                    b.Box(p + new Vector3(0, 2.74f, 1.25f + k * 3.97f), new(3.58f, 1.68f, .18f), c);
                    for (int i = 0; i < 3; i++)
                    {
                        var wheel = p + new Vector3(k * 1.49f, .87f, i == 0 ? -4.63f : i * 2.32f - .42f);
                        Rod(wheel - right * .39f, wheel + right * .39f, .86f, Rubber, 12);
                        Rod(wheel + right * .4f * k, wheel + right * .43f * k, .42f, Steel, 8);
                    }
                }
            }
        }
    }
}
