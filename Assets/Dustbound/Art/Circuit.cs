using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        sealed partial class Landmark
        {
            void Tour()
            {
                switch (act)
                {
                    case Activity.Fair:
                        for (int i = 0; i < 12; i++)
                        {
                            var shade =
                                i % 3 == 0 ? Stripe
                                : i % 3 == 1 ? Ocean
                                : Gold;
                            B(0, -1.47f, 0, 2.52f, 1.04f, 1.88f, shade);
                            B(0, -.96f, 0, 2.58f, .24f, 1.94f, cream);
                            for (int s = -1; s <= 1; s += 2)
                            {
                                Rod(new(s * 1.1f, 0, 0), new(s * 1.1f, -1, 0), .09f, Rubber);
                                B(s * .49f, -.79f, 0, .49f, .69f, .48f, InkBlue);
                                B(s * .49f, -.39f, 0, .34f, .34f, .34f, Sand);
                            }
                            Save(i + 1);
                        }
                        for (int i = 0; i < 24; i++)
                        {
                            var q = Quaternion.AngleAxis(i * 15, right);
                            var next = Quaternion.AngleAxis((i + 1) * 15, right);
                            for (int side = -1; side <= 1; side += 2)
                            {
                                var p = right * 1.51f * side;
                                Rod(p + q * up * 9, p + next * up * 9, .133f, i % 2 == 0 ? cream : Gold);
                                Rod(p + q * up * 8, p + next * up * 8, .125f, Stripe);
                                Rod(p + q * up * 9, p + next * up * 8, .084f, Steel);
                                Rod(p, p + q * up * 9, .088f, cream);
                            }
                            if (i % 2 == 0)
                                Rod(q * up * 9 - right * 1.55f, q * up * 9 + right * 1.55f, .11f, Rubber);
                        }
                        Rod(-right * 2.7f, right * 2.7f, 1.18f, Gold, 12);
                        Rod(-right * 2.84f, right * 2.84f, .77f, Red, 9);
                        Save(0, new(1, 11.67f, 0));
                        for (int k = -1; k <= 1; k += 2)
                        {
                            for (int j = -1; j <= 1; j += 2)
                                Rod(new(1 + 2.21f * k, 11.67f, 0), new(1 + k * 4, 0, j * 6.8f), .34f, Ocean, 7);
                            b.Tube(
                                new(0, 3.8f, k * 18),
                                new(0, 8.45f, k * 18),
                                6.48f,
                                .17f,
                                k < 0 ? Stripe : Gold,
                                8
                            );
                            Rod(new(0, 0, k * 18), new(0, 3.8f, k * 18), 6.23f, cream, 8);
                        }
                        Barrier(10, -24, 24, Stripe);
                        break;
                    case Activity.Motocross:
                        Scramble();
                        break;
                    case Activity.Broadcast:
                        B(0, 0, 3, .43f, .43f, 16.9f, Rubber);
                        B(0, .64f, 0, .47f, 1.64f, .51f, Steel);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Rod(new(s * .11f, 1.49f, 0), new(0, .19f, s > 0 ? 11 : -5), .05f, Steel);
                            B(.47f * s, 0, -4.21f, .54f, 1.24f, 2.6f, Steel);
                        }
                        for (int i = 0; i < 4; i++)
                            B(0, 0, 2.4f + 2.33f * i, .48f, .49f, .61f, Gold);
                        Save(0, new(-.34f, 4.75f, 1.11f));
                        B(0, -.46f, 0, .22f, 1.11f, .29f, Steel);
                        B(0, -1.32f, 0, 1.43f, 1.03f, 1.64f, Rubber);
                        Rod(new(0, -1.29f, .73f), new(0, -1.29f, 1.41f), .43f, Steel, 9);
                        Rod(new(0, -1.29f, 1.39f), new(0, -1.29f, 1.48f), .36f, Glass, 9);
                        B(0, -.67f, .46f, .28f, .22f, .33f, Stripe);
                        Save(1);
                        BoxTruck(White, new(-8, 0, 7));
                        B(-8, 4.34f, 8.21f, 3.67f, 4.18f, 8.29f, White);
                        B(-8, 4.71f, 8.21f, 3.72f, .96f, 8.42f, Ocean);
                        B(-8, 4.22f, 8.21f, 3.75f, .39f, 8.41f, Stripe);
                        Rod(new(-8, 6, 9), new(-8, 7.4f, 9), .29f, Steel);
                        b.Tube(new(-8, 7.4f, 9), new(-7, 8.54f, 9), .56f, 2.44f, White, 12, false);
                        Rod(new(-8, 7.4f, 9), new(-6, 9.68f, 9), .09f, Steel);
                        Rod(new(-.34f, 0, 1.11f), new(-.34f, 4.74f, 1.11f), .39f, Steel);
                        for (int i = -1; i <= 1; i += 2)
                        for (int k = -1; k <= 1; k += 2)
                            Rod(new(-.34f, 3.25f, 1.11f), new(-.34f + i * 2, 0, 1.11f + k * 2), .2f, Rubber);
                        Barrier(11, -18, 18, Steel);
                        break;
                    case Activity.Airship:
                        Zeppelin();
                        break;
                    case Activity.Aerobatics:
                        // Two pairs of inflatable pylons frame the actual aerobatics
                        // line. The parked aircraft at the airstrip keep their own rigs.
                        for (int k = -1; k <= 1; k += 2)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector3 p = new(k * 7, 0, s * 11);
                            for (int j = 0; j < 7; j++)
                                b.Tube(
                                    p + up * (2 * j),
                                    p + up * (2 * j + 2),
                                    1.87f - .22f * j,
                                    1.65f - .22f * j,
                                    j == 0 ? InkBlue
                                        : j % 2 == 0 ? Stripe
                                        : White,
                                    10
                                );
                            Rod(p + up * 14, p + up * 14.37f, .33f, Red, 8);
                        }
                        break;
                }
            }

            void Zeppelin()
            {
                for (int i = 0; i < 24; i++)
                {
                    float a = PI * (i / 24f - .5f),
                        d = a + PI / 24;
                    var shade =
                        i == 0 || i > 21 ? Red
                        : i is 1 or 5 or 17 or 21 ? Gold
                        : i is 4 or 18 ? InkBlue
                        : i is 8 or 9 or 10 ? Stripe
                        : White;
                    b.Tube(
                        forward * (17 * Sin(a)),
                        forward * (17 * Sin(d)),
                        5.38f * Cos(a),
                        5.38f * Cos(d),
                        shade,
                        16,
                        false
                    );
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    B(s * 4.25f, 0, -13, 6.11f, .49f, 4.28f, Red);
                    B(s * 6.66f, 0, -13, .88f, .52f, 4.36f, cream);
                    B(0, s * 4.25f, -13, .5f, 6.32f, 4.7f, InkBlue);
                    B(0, s * 6.57f, -13, .53f, .84f, 4.78f, Gold);
                    Rod(new(s * 1.34f, -5.71f, -1), new(s * 4.78f, -5.71f, -1), .29f, Steel);
                    Rod(new(s * 4.67f, -5.71f, -2.16f), new(s * 4.67f, -5.71f, .42f), .69f, Red, 9);
                }
                B(0, -5.76f, 0, 3.18f, 2.73f, 8.24f, Ocean);
                B(0, -5.89f, .2f, 3.26f, .96f, 8.01f, Glass);
                B(0, -6.61f, 0, 3.31f, .28f, 8.27f, Gold);
                for (int i = -3; i <= 3; i++)
                    B(0, -5.88f, i * 1.1f, 3.32f, 1.16f, .12f, White);
                Save(0);
                for (int i = 0; i < 2; i++)
                {
                    B(0, 0, 0, 3.76f, .24f, .13f, Rubber);
                    B(0, 0, 0, .24f, 3.76f, .13f, Rubber);
                    Save(i + 1);
                }
                for (int k = -1; k <= 1; k += 2)
                {
                    var p = new Vector3(-6, 0, k * 19);
                    Rod(p, p + up * 5.7f, .44f, Steel);
                    for (int s = -1; s <= 1; s += 2)
                        Rod(p + up * 5.31f, p + right * (3.74f * s), .16f, Steel);
                    Rod(p + up * 5.52f, p + up * 6.43f, .65f, Red, 8);
                }
                BoxTruck(Gold, new(-2, 0, 1));
                Barrier(9, -21, 21, Steel);
            }

            void TourStep()
            {
                switch (act)
                {
                    case Activity.Fair:
                        float roll = time * 10.4f;
                        Spin(0, roll, right);
                        for (int j = 0; j < 12; j++)
                        {
                            var q = Quaternion.AngleAxis(roll + 30 * j, right);
                            Place(
                                j + 1,
                                basePos[0] + q * up * 9,
                                Quaternion.AngleAxis(3 * Sin(time * 2.2f + 1.6f * j), right)
                            );
                        }
                        break;
                    case Activity.Motocross:
                        Ride();
                        break;
                    case Activity.Broadcast:
                        var turn = Quaternion.Euler(-22 - 14 * Cos(time * .91f), 53 + 17 * Sin(time * .87f), 0);
                        part[0].localRotation = turn;
                        Vector3 end = basePos[0] + turn * forward * 11.18f;
                        Vector3 toCar = scene.game.car.body.position - (anchor + end) + up * 1.9f;
                        Place(1, end, Quaternion.LookRotation(toCar));
                        break;
                    case Activity.Airship:
                        float yaw = Sin(time * .217f);
                        var p = new Vector3(
                            3.82f * Sin(time * .255f),
                            15.43f + 1.12f * Sin(time * .94f),
                            7 + 12 * Cos(time * .33f)
                        );
                        var face = Quaternion.Euler(3 * Cos(time * .75f), 123 + yaw * 20, 3 * Sin(time));
                        Place(0, p, face);
                        for (int i = 0; i < 2; i++)
                            Place(
                                i + 1,
                                p + face * new Vector3(i == 0 ? -4.67f : 4.67f, -5.71f, -2.26f),
                                face * Quaternion.AngleAxis(time * 976, forward)
                            );
                        scene.MotorAt(Motor.Propeller, anchor + p, Vector3.zero, .36f);
                        break;
                    case Activity.Aerobatics:
                        float t = beat + .47f;
                        if (t < -2.54f || t > 3.32f)
                            break;
                        float v = Max(0, Abs(t) - .44f);
                        Vector3 location = anchor + new Vector3(-t * 39, 8.92f + 25 * v * v, -2.64f * t);
                        Vector3 velocity = new(-39, 50 * v * Sign(t), -2.64f);
                        var plane = scene.planes[1];
                        float bank = 360 * SmoothStep(0, 1, InverseLerp(-1.32f, .61f, t));
                        plane.Pose(location, Quaternion.LookRotation(velocity) * Quaternion.Euler(-3, 0, bank));
                        scene.Spin(plane);
                        scene.MotorAt(Motor.Propeller, location, velocity, .66f);
                        for (int j = Rate(0, 84); j > 0; j--)
                            Puff(location - anchor - velocity.normalized * 4.49f, up * .55f, White, 1.75f, 1.64f);
                        break;
                }
            }

            // Two bikes follow a closed oval. The two lips match a 12 m/s
            // launch over a 15 m gap. Wheel speed, pitch, suspension compression
            // and rider movement all use the same path and touchdown time.
            void Scramble()
            {
                for (int k = 0; k < 2; k++)
                {
                    int n = k * 4;
                    Color paint = k == 0 ? Red : Ocean;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = .19f * s;
                        Rod(new(x, .66f, -1.13f), new(x, .88f, .32f), .11f, Steel);
                        Rod(new(x, .88f, .32f), new(x, 1.58f, .78f), .11f, paint);
                        Rod(new(x, 1.58f, .78f), new(x, .66f, 1.13f), .08f, Gold);
                        Rod(new(x, 1.87f, .64f), new(.57f * s, 1.98f, .54f), .06f, Rubber);
                    }
                    Rod(new(0, 1.29f, .77f), new(0, 1.9f, .62f), .19f, Steel);
                    B(0, 1.36f, -.21f, .66f, .58f, 1.61f, paint);
                    B(0, 1.64f, -.54f, .61f, .16f, 1.18f, Rubber);
                    B(0, 1.43f, -1.31f, .47f, .15f, .84f, cream);
                    B(0, 1.53f, 1.1f, .42f, .11f, .86f, paint);
                    B(0, .99f, 0, .52f, .54f, .74f, Steel);
                    B(0, 1.81f, .86f, .69f, .56f, .23f, White);
                    Save(n);
                    for (int j = 1; j <= 2; j++)
                    {
                        Rod(-right * .14f, right * .14f, .61f, Rubber, 14);
                        Rod(-right * .15f, right * .15f, .46f, Aluminium, 12);
                        Rod(-right * .157f, right * .157f, .37f, Steel, 12);
                        for (int w = 0; w < 5; w++)
                        {
                            var q = Quaternion.AngleAxis(w * 72, right);
                            Rod(q * up * .099f, q * up * .425f, .05f, White, 4);
                            b.Box(q * up * .594f, new(.33f, .068f, .18f), Bark, q);
                        }
                        Save(n + j);
                    }
                    Rod(new(0, 0, 0), new(0, .83f, .29f), .39f, paint);
                    Rod(new(0, .31f, .11f), new(0, .5f, .19f), .41f, White);
                    Rod(new(0, 1.04f, .37f), new(0, 1.61f, .37f), .424f, Gold, 8);
                    B(0, 1.37f, .71f, .76f, .27f, .26f, Glass);
                    B(0, 1.58f, .71f, .91f, .1f, .57f, White);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * .39f;
                        Rod(new(x, .78f, .24f), new(x * 1.41f, .34f, .49f), .13f, paint);
                        Rod(new(x * 1.41f, .34f, .49f), new(.57f * s, .25f, .89f), .12f, InkBlue);
                        Rod(new(x, .03f, 0), new(x, -.29f, .62f), .19f, Rubber);
                        Rod(new(x, -.29f, .62f), new(x, -.73f, .24f), .17f, White);
                    }
                    Save(n + 3);
                }
                for (int k = 0; k < 8; k++)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float z = s * (7.5f + (k + .5f) * 1.25f);
                        float h = 3.19f * Pow(1 - (k + .5f) * .125f, 2);
                        float a = Atan(.638f * (1 - (k + .5f) * .125f)) * Rad2Deg * s;
                        b.Box(new(6, h - .52f, z), new(6.11f, 1.12f, 1.55f), Clay, Quaternion.AngleAxis(a, right));
                        B(6, h * .5f - .42f, z, 6.1f, h + .46f, 1.31f, Clay);
                    }
                    float t = PI * k * .25f;
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float x = 8.93f * Cos(t);
                        float z = end * 18 + 8.93f * Sin(t);
                        if (Sign(t - PI) == end && k != 0 && k != 4)
                            continue;
                        Rod(new(x, 0, z), new(x, 1.29f, z), .89f, Rubber, 8);
                        Rod(new(x, .67f, z), new(x, 1.16f, z), .91f, Stripe, 8);
                    }
                }
                Barrier(11, -22, 22, Gold);
            }

            void Ride()
            {
                const float arc = PI * 6,
                    loop = 2 * (36 + arc);
                for (int k = 0; k < 2; k++)
                {
                    int n = k * 4;
                    float t = Repeat((beat + .46f) * 12 + 18 - k * 23, loop);
                    int dir = t < 36 + arc ? 1 : -1;
                    float d = Repeat(t, 36 + arc);
                    float a = Max(0, d - 36) / 6;
                    float z = dir * (Min(d, 36) - 18 + 6 * Sin(a));
                    float h = 0,
                        grade = 0,
                        compression = 0;
                    bool airborne = false;
                    if (dir == 1 && d < 36)
                    {
                        float climb = Clamp01((17.5f - Abs(z)) * .1f);
                        airborne = Abs(z) < 7.5f;
                        h = airborne ? 3.19f + 4.905f * (.390625f - z * z / 144) : 3.19f * climb * climb;
                        grade = airborne ? -9.81f * z / 144 : -Sign(z) * .638f * climb;
                        if (z > 7.5f)
                            compression = .28f * Sin(PI * Clamp01((z - 7.5f) / 3.83f));
                    }
                    float lean = 28 * SmoothStep(0, 1, Min(Abs(d - 18) - 16, 36 + arc + 1 - d) * .27f);
                    var q = Quaternion.Euler(-Atan(grade) * Rad2Deg, (dir == 1 ? 0 : 180) - a * Rad2Deg, lean);
                    Vector3 p = new(dir * 6 * Cos(a), h + .049f, z);
                    Place(n, p - up * compression, q);
                    for (int j = 1; j <= 2; j++)
                        Place(
                            n + j,
                            p + q * new Vector3(0, .66f, (2 * j - 3) * 1.13f),
                            q * Quaternion.AngleAxis(time * 1110, right)
                        );
                    Place(
                        n + 3,
                        p + q * new Vector3(0, 1.78f - 1.11f * compression, -.32f),
                        q * Quaternion.Euler(9 * grade + compression * 44, 0, 0)
                    );
                    if (!airborne)
                    {
                        for (int f = Rate(k, 35); f > 0; f--)
                            Puff(p - q * forward, new(0, 1.47f, -1), Sand, 1.45f);
                    }
                    Engine(p, .51f);
                }
            }
        }
    }
}
