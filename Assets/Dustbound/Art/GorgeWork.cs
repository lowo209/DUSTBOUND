using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        sealed partial class Landmark
        {
            void Gorge()
            {
                switch (act)
                {
                    case Activity.Whitewater:
                        // A broad cataract falls over a basalt shelf and breaks into
                        // mist at the ledge, above the second drop to the channel.
                        for (int i = 0; i < 16; i++)
                        {
                            B(0, 0, 0, .26f, 3.8f + i % 4, 1.48f, i % 4 == 0 ? Ice : White);
                            Save(i);
                        }
                        var random = new Dice(31397);
                        for (int j = -7; j <= 7; j++)
                        {
                            float z = j * 1.48f;
                            float high = 10.4f + Cos(j * 2.39f) * .38f;
                            b.Box(new(-22.5f, -10.52f, z), new(14, 39.12f, 1.57f), Steel);
                            B(-14.76f, high - 18.54f, z, 2.52f, 37.41f, 1.55f, j % 2 == 0 ? Lake : Hex(0x429cbd));
                            B(-21.7f, high - .61f, z, 14, 1.43f, 1.54f, Ice);
                            B(-13.51f, high - .74f, z, .47f, 1.68f, 1.72f, White);
                            b.Boulder(new(-13.17f, -5.27f, z), new(2.94f, random.R(1, 3.13f), 3.12f), Steel, 6);
                            if (j % 2 == 0)
                            {
                                b.Boulder(new(-25, 7, z), new(4.7f, 6.53f, 5.98f), Steel, 8);
                                Botany.Fir(b, new(-25, 12.76f, z), random.R(6, 16), Pine, false, ref random, true);
                            }
                        }
                        for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 5; i++)
                        {
                            Vector3 p = new(-17 - i * 2.3f, -3, s * 12.69f);
                            b.Boulder(p, new(6.6f, 19 + 3.4f * i, 4.36f), Steel * random.R(.6f, 1.16f), 7);
                        }
                        break;
                    case Activity.OreCable:
                        for (int i = 0; i < 8; i++)
                        {
                            Rod(new(-.64f, 0, 0), new(.64f, 0, 0), .21f, Rubber, 8);
                            Rod(Vector3.zero, new(0, -2.29f, 0), .114f, Steel);
                            for (int s = -1; s <= 1; s += 2)
                            {
                                Rod(new(0, -.7f, 0), new(s * 1.61f, -2.86f, 0), .125f, Steel);
                                Rod(new(s * 1.61f, -2.86f, 0), new(s * 1.61f, -3.83f, 0), .12f, Steel);
                                B(s * 1.42f, -3.99f, 0, .18f, 1.63f, 2.52f, Gold);
                                B(0, -3.99f, s * 1.21f, 3.04f, 1.63f, .16f, Gold);
                                B(0, -3.38f, s * 1.21f, 3.09f, .23f, .23f, Rubber);
                            }
                            B(0, -4.76f, 0, 2.83f, .19f, 2.51f, Steel);
                            if (i < 4)
                                for (int j = 0; j < 7; j++)
                                    b.Boulder(
                                        new(.77f * Cos(j), -3.23f + .16f * Sin(j), .59f * Sin(j)),
                                        new(.64f, .66f, .61f),
                                        j % 2 == 0 ? Clay : Bark,
                                        5
                                    );
                            Save(i);
                        }
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 point = BucketLine(side * 47, 0);
                            B(point.x, point.y - .4f, 0, 5, .9f, 15.46f, Gold);
                            B(point.x, point.y - 3, 0, 10, 5.11f, 14.6f, Clay);
                            B(point.x, point.y - 3, 0, 10.4f, 1.81f, 14.95f, Glass);
                            B(point.x, point.y + 1, 0, 11.3f, 1.4f, 15.64f, InkBlue);
                            for (int k = -1; k <= 1; k += 2)
                            {
                                Rod(new(point.x, -28, k * 4), point + forward * k * 4, .59f, Steel, 7);
                                for (int t = 0; t < 11; t++)
                                {
                                    Vector3 z = new(point.x, point.y - 5 * t, 4 * k);
                                    Rod(z, z - forward * (8 * k) - up * 5, .22f, Steel);
                                }
                            }
                            for (int n = -47; n < 47; n += 2)
                                Rod(BucketLine(n, side), BucketLine(n + 2, side), .116f, Rubber, 6);
                        }
                        break;
                    case Activity.BridgeWork:
                        SlewCrane(true);
                        break;
                    case Activity.SkiJump:
                        for (int i = 0; i < 2; i++)
                        {
                            // Skis, boots and shins stay under the jumper's centre of
                            // mass. The torso folds forward as the skier leaves the lip.
                            for (int side = -1; side <= 1; side += 2)
                            {
                                float x = side * .28f;
                                b.Box(
                                    new(x, 0, 0),
                                    new(.24f, .109f, 3.98f),
                                    Gold,
                                    Quaternion.AngleAxis(side * 4, up)
                                );
                                Rod(
                                    new(x + .12f * side, 0, 1.78f),
                                    new(x + .14f * side, .23f, 2.15f),
                                    .1f,
                                    Gold,
                                    4
                                );
                                B(x, .26f, 0, .34f, .45f, .73f, InkBlue);
                                Rod(new(x, .44f, 0), new(x, .99f, .47f), .18f, Red);
                                Rod(new(x, .99f, .47f), new(x, 1.47f, -.21f), .21f, Red);
                            }
                            Save(i * 2);
                            B(0, .41f, 0, .91f, 1.16f, .67f, Stripe);
                            B(0, .46f, 0, .93f, .57f, .69f, cream);
                            B(0, 1.25f, 0, .67f, .66f, .76f, Gold);
                            B(0, 1.24f, .34f, .7f, .28f, .23f, Glass);
                            for (int j = -1; j <= 1; j += 2)
                                Rod(new(j * .57f, .82f, 0), new(j * 1.16f, -.31f, -.33f), .166f, Red, 6);
                            Save(2 * i + 1);
                        }
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float x = side * 11.41f;
                            for (int i = 0; i < 12; i++)
                            {
                                float t = (i + .5f) * 2;
                                float ramp = 10.4f + .036f * t * t - .226f * t;
                                float angle = -Atan(.072f * t - .226f) * Rad2Deg;
                                b.Box(
                                    new(x, ramp - .48f, 20 + t),
                                    new(4.32f, .92f, 3.93f),
                                    i % 3 == 0 ? Ice : White,
                                    Quaternion.AngleAxis(angle, right)
                                );
                                B(x, ramp - 8.28f, 20 + t, 2.16f, 15.38f, 1.63f, Steel);
                                if (i % 2 == 0)
                                    B(x + side * 2.09f, ramp + .32f, 20 + t, .16f, 2.39f, .17f, Stripe);
                            }
                            b.Box(
                                new(x, 2.1f, -27.8f),
                                new(4.54f, 1.02f, 19.5f),
                                White,
                                Quaternion.AngleAxis(-24, right)
                            );
                        }
                        break;
                }
            }

            static Vector3 BucketLine(float x, int side) => new(x, 19 + .00221f * x * x + .06f * x, side * 5.1f);

            void GorgeStep()
            {
                switch (act)
                {
                    case Activity.Whitewater:
                        for (int i = 0; i < 16; i++)
                        {
                            float f = Repeat(time * .51f + i * .427f, 1);
                            var p = new Vector3(-13.41f + f * 1.52f, 10.48f - f * f * 15.42f, -10.36f + 1.39f * i);
                            Place(i, p, Quaternion.AngleAxis(-3 - 7 * (1 - f) * (1 - f), forward));
                            part[i].localScale = new(1, .17f + f, 1);
                        }
                        for (int i = Rate(0, 92); i > 0; i--)
                            Puff(
                                new(-11.82f, -2.16f, 8.52f * Sin(67 * time + i * 23)),
                                new(1.63f, 4.24f, .42f),
                                White,
                                4.11f,
                                1.52f
                            );
                        break;
                    case Activity.OreCable:
                        for (int i = 0; i < 8; i++)
                        {
                            int side = i < 4 ? 1 : -1;
                            float x = (Repeat(7.5f * time + i * 23.5f, 94) - 47) * side;
                            Place(
                                i,
                                BucketLine(x, side),
                                Quaternion.Euler(2 * Sin(time * 1.81f + i), 0, 3 * Sin(time * 2.32f + i))
                            );
                        }
                        break;
                    case Activity.BridgeWork:
                        TurnCrane(true);
                        break;
                    case Activity.SkiJump:
                        for (int i = 0; i < 2; i++)
                        {
                            float age = beat + 1.05f - .53f * i;
                            float z = 20 - age * 24.2f;
                            const float touch = 40 / 24.2f;
                            float t = Clamp(age, 0, touch);
                            float rise = 5.47f - 9.81f * t;
                            float height = 10.4f + 5.47f * t - 4.905f * t * t;
                            if (z > 20)
                            {
                                float d = Min(z - 20, 24);
                                height = 10.4f + .036f * d * d - .226f * d;
                                rise = 5.47f - .072f * d * 24.2f;
                            }
                            else if (z < -20)
                                height += rise * (age - touch);
                            float tuck =
                                SmoothStep(0, 1, InverseLerp(-.04f, .32f, t))
                                * (1 - SmoothStep(0, 1, InverseLerp(1.25f, 1.72f, t)));
                            float size =
                                SmoothStep(0, 1, InverseLerp(44, 40, z))
                                * SmoothStep(0, 1, InverseLerp(-36, -31, z));
                            Vector3 p = new(i == 0 ? -11.41f : 11.41f, height + .117f, z);
                            var q = Quaternion.Euler(-Atan(rise / 24.2f) * Rad2Deg, 180, 4 * Sin(time * 5) * tuck);
                            Place(i * 2, p, q);
                            Place(
                                i * 2 + 1,
                                p + q * new Vector3(0, 1.47f, -.21f) * size,
                                q * Quaternion.Euler(16 + 42 * tuck, 0, 0)
                            );
                            part[i * 2].localScale = part[i * 2 + 1].localScale = Vector3.one * size;
                            if (age > touch && z > -33)
                                for (int j = Rate(i, 55); j > 0; j--)
                                    Puff(p, new Vector3(0, 2.77f, 2.72f), White, 1.61f, .69f);
                        }
                        break;
                }
            }
        }
    }
}
