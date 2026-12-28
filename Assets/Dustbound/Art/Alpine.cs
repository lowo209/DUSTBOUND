using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        sealed partial class Landmark
        {
            // The steel and ropework here follow the slope of the rails and the
            // actual position of the moving loads. Wall and track stay in the same mesh.
            void Pass()
            {
                switch (act)
                {
                    case Activity.Funicular:
                        for (int i = 0; i < 2; i++)
                        {
                            Color paint = i == 0 ? Stripe : Gold;
                            for (int seat = 0; seat < 4; seat++)
                            {
                                float z = 1.94f * (seat - 1.5f),
                                    y = z * .28f;
                                B(0, y + .61f, z, 3.33f, 1.08f, 1.96f, paint);
                                B(0, y + 1.79f, z, 3.26f, 1.36f, 1.91f, Glass);
                                B(0, y + 2.56f, z, 3.44f, .24f, 2.01f, cream);
                                B(0, y + 1.13f, z, 3.4f, .19f, 1.99f, cream);
                                for (int side = -1; side <= 1; side += 2)
                                {
                                    B(side * 1.6f, y + 1.73f, z + .89f, .13f, 1.59f, .16f, paint);
                                    B(side * 1.21f, y + .77f, z - .97f, .38f, .3f, .11f, White);
                                    Rod(
                                        new Vector3(side * 1.3f, y - .11f, z),
                                        new Vector3(side * 1.59f, y - .11f, z),
                                        .31f,
                                        Rubber,
                                        8
                                    );
                                }
                            }
                            Save(i);
                        }
                        for (int i = -1; i <= 1; i += 2)
                        {
                            float x = 1 + i * 2.35f;
                            for (int s = -1; s <= 1; s += 2)
                            {
                                float lane = x + s * 1.39f;
                                Rod(new(lane, .83f, -24), new(lane, 14.27f, 24), .146f, Steel);
                                Rod(new(lane, .48f, -24), new(lane, 13.92f, 24), .3f, Rubber);
                            }
                            for (int j = -24; j <= 24; j++)
                            {
                                float h = 7.15f + .28f * j;
                                B(x, h, j, 3.85f, .24f, .27f, Bark);
                                if (j % 6 == 0)
                                {
                                    B(x, h * .5f, j, .71f, h, .8f, Steel);
                                    if (j >= -12)
                                    {
                                        Rod(new(x, .2f, j - 6), new(x, h - .16f, j), .185f, Steel);
                                        Rod(new(x, .2f, j), new(x, h - 1.76f, j - 6), .185f, Steel);
                                    }
                                }
                            }
                        }
                        B(1, .34f, -24, 11, .72f, 4.35f, Steel);
                        B(1, 13.65f, 24, 11, .65f, 4.35f, Steel);
                        Barrier(8, -21, 23, Wood);
                        break;
                    case Activity.Launch:
                        // Pointed bow, transom and outboard. Heel and wake follow the path tangent.
                        B(0, .35f, -.79f, 2.64f, .87f, 4.83f, Stripe);
                        B(0, .78f, -.76f, 2.72f, .24f, 4.91f, cream);
                        B(0, 1.17f, -.73f, 2.14f, .9f, 2.6f, cream);
                        B(0, 1.94f, -.88f, 2.04f, .93f, 2.02f, Glass);
                        B(0, 2.43f, -.86f, 2.43f, .16f, 2.33f, White);
                        B(0, 2.69f, -.78f, .46f, .29f, .38f, Stripe);
                        B(0, .56f, -3.4f, .85f, 1.31f, .68f, Rubber);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            B(k * .993f, 1.94f, -.87f, .1f, 1.03f, .12f, cream);
                            b.Quad(
                                new(k * 1.32f, .78f, 1.61f),
                                new(k * 1.32f, -.11f, 1.61f),
                                new(0, .27f, 4.08f),
                                new(0, 1.1f, 4.08f),
                                Stripe
                            );
                            b.Quad(
                                new(k * 1.32f, .78f, 1.61f),
                                new(0, 1.1f, 4.08f),
                                new(0, 1.22f, 4.08f),
                                new(k * 1.32f, .9f, 1.61f),
                                cream
                            );
                        }
                        b.Tri(new(-1.32f, .9f, 1.59f), new(0, 1.22f, 4.08f), new(1.32f, .9f, 1.59f), White);
                        Save(0);
                        Pond(Lake, 14, 30);
                        for (int j = 0; j < 20; j++)
                            B(-11, .53f, j * .6f - 6, 9, .25f, .55f, Wood);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            for (int k = 0; k < 3; k++)
                            {
                                Vector3 p = new(-7.3f - 3 * k, 0, side * 5.96f);
                                Rod(p, p + up * 1.27f, .26f, Bark);
                            }
                            Rod(new(0, .1f, side * 11), new(0, 1.2f, side * 11), .46f, Stripe, 8);
                        }
                        break;
                    case Activity.WindFarm:
                        for (int i = 0; i < 3; i++)
                        {
                            float radius = i == 1 ? 7.2f : 5.8f;
                            for (int k = 0; k < 3; k++)
                            {
                                float a = PI * 2 * k / 3;
                                Vector3 v = new(Cos(a), Sin(a), 0),
                                    u = new(-v.y, v.x, 0);
                                Rod(Vector3.zero, v * 1.36f, .25f, White);
                                b.Tube(v * 1.28f, v * radius - u * .43f, .48f, .1f, White, 5);
                                Rod(v * radius - u * .43f, v * (radius + .56f) - u * .51f, .125f, Stripe);
                            }
                            b.Tube(-forward * .28f, forward * .71f, .72f, .27f, White, 9);
                            Save(i, new((i == 1 ? -8 : 3) + 1.4f, 11.51f + i * 2, -17 + 17 * i - 1.4f));
                        }
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 p = basePos[i] + new Vector3(-1.4f, 0, 1.4f),
                                foot = new(p.x, 0, p.z);
                            b.Tube(foot, p, .98f, .38f, White, 10);
                            Rod(foot, foot + up * 1.3f, 1.06f, Steel, 10);
                            Rod(p - forward * .01f, basePos[i], .79f, cream, 9);
                            B(p.x, p.y + .83f, p.z, .28f, .42f, .28f, Red);
                        }
                        Barrier(8, -27, 28, Steel);
                        break;
                    case Activity.Derrick:
                        SlewCrane(false);
                        break;
                    case Activity.Climbers:
                        for (int i = 0; i < 2; i++)
                        {
                            Color c = i == 0 ? Stripe : Gold;
                            // Body, harness and helmet. Four independent limb pivots and a paid-out rope.
                            B(0, .06f, 0, .53f, .84f, .74f, c, -16);
                            B(.3f, 0, 0, .34f, .78f, .55f, Rubber, -16);
                            B(0, -.32f, 0, .66f, .2f, .81f, Steel);
                            B(-.14f, .74f, 0, .42f, .45f, .45f, Sand);
                            Rod(new(-.14f, .78f, 0), new(-.14f, 1.06f, 0), .34f, cream, 8);
                            Save(i * 6);
                            for (int j = 0; j < 4; j++)
                            {
                                bool hand = j < 2;
                                Rod(Vector3.zero, new(-.38f, 0, 0), .154f, hand ? c : Rubber);
                                Rod(new(-.38f, 0, 0), new(-.68f, hand ? .26f : -.35f, 0), .14f, hand ? c : Rubber);
                                B(-.72f, hand ? .29f : -.35f, 0, .25f, .2f, .23f, hand ? Steel : Bark);
                                Save(i * 6 + j + 1);
                            }
                            Rod(Vector3.zero, up, .036f, Gold);
                            Save(i * 6 + 5);
                        }
                        var dice = new Dice(313);
                        for (int k = 0; k < 23; k++)
                            b.Boulder(
                                new(-6 + dice.R(-5, 3), dice.R(-1, 4), dice.R(-19, 22)),
                                new(dice.R(2, 5), dice.R(3, 10), dice.R(2, 6)),
                                Steel * dice.R(.77f, 1.25f),
                                6
                            );
                        b.Tube(new(-2, -.55f, 2), new(-2, 17.2f, 2), 6.5f, 6.5f, Hex(0x736d68), 8);
                        b.Boulder(new(-2, 17.26f, 2), new(6.51f, 3.9f, 6.3f), Steel, 7);
                        for (int i = 0; i < 2; i++)
                        {
                            float z = i == 0 ? .29f : 3.71f;
                            Rod(new(1, 19, z), new(5.21f, 17.1f, z), .056f, Gold);
                            Rod(new(1, 18, z), new(1, 20, z), .12f, Rubber);
                        }
                        for (int i = 0; i < 36; i++)
                        {
                            float z = dice.R(-1.51f, 1.51f);
                            B(
                                4.47f - Abs(z) * .41f,
                                dice.R(1, 16),
                                z + 2,
                                .36f,
                                .23f,
                                .58f,
                                i % 4 == 0 ? Gold : Bark
                            );
                        }
                        break;
                }
            }

            void SlewCrane(bool bridge)
            {
                Vector3 pivot = bridge ? new(-17, 15.4f, 0) : new(-2, 13.6f, 2);
                Color color = bridge ? Stripe : Gold;
                // Moving truss with ballast behind the pivot, cab and suspended beam.
                for (int s = -1; s <= 1; s += 2)
                {
                    B(.78f * s, 0, 4, .21f, .31f, 26, color);
                    for (int j = -9; j < 17; j += 2)
                    {
                        Rod(new(s * .78f, 0, j), new(0, 1.24f, j + 1), .115f, color);
                        Rod(new(0, 1.24f, j + 1), new(s * .78f, 0, j + 2), .115f, color);
                    }
                    Rod(new(s * .37f, 4, 0), new(s * .77f, 0, 15), .067f, Steel);
                    Rod(new(s * .37f, 4, 0), new(s * .77f, 0, -8), .067f, Steel);
                }
                for (int i = 0; i < 3; i++)
                    B(0, -.66f, -5.7f - i * 1.2f, 2.72f, 1.47f, 1.04f, Steel);
                B(0, 1.21f, 4, .29f, .24f, 26, color);
                B(0, 2, 0, 1, 4.32f, 1, color);
                B(0, 4.28f, 0, .48f, .42f, .49f, Red);
                B(1.5f, -.9f, 1, 1.53f, 2.03f, 2.42f, Glass);
                B(1.5f, .14f, 1, 1.68f, .24f, 2.68f, color);
                B(1.5f, -1.96f, 1, 1.68f, .24f, 2.68f, color);
                B(0, -.19f, bridge ? 8.5f : 12, 1.82f, .47f, 1.1f, Rubber);
                Save(0, pivot);
                for (int s = -1; s <= 1; s += 2)
                    Rod(new(0, 0, s * .28f), new(0, -1, s * .28f), .055f, Rubber);
                Save(1);
                Rod(Vector3.zero, up * .55f, .42f, color, 8);
                for (int s = -1; s <= 1; s += 2)
                {
                    Rod(new(0, 0, 0), new(0, -2.61f, s * 3), .059f, Rubber);
                    B(0, -3.12f + s * .6f, 0, 1.13f, .24f, 9.95f, Steel);
                }
                B(0, -3.12f, 0, .27f, 1.25f, 9.92f, Hex(0x344656));
                Save(2);
                float baseY = bridge ? -46 : 0;
                for (int s = -1; s <= 1; s += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    var top = pivot + new Vector3(s * .87f, 0, j * .87f);
                    Rod(top, new(top.x, baseY, top.z), .14f, color);
                    for (float y = 0; y < pivot.y - baseY - 1; y += 2.5f)
                    {
                        var a = top - up * y;
                        Rod(a, a - up * 2.5f - right * (s * 1.74f), .095f, color);
                        Rod(a, a - up * 2.5f - forward * (j * 1.74f), .095f, color);
                    }
                }
                if (!bridge)
                {
                    B(-2, .33f, 2, 4.61f, .72f, 4.61f, Steel);
                    for (int k = 0; k < 5; k++)
                        B(4, .42f + k * .85f, -9, 2, .81f, 11, Steel * (k % 2 == 0 ? 1 : .66f));
                    Barrier(10, -22, 22, Bark);
                }
            }

            void TurnCrane(bool bridge)
            {
                float angle = time * .43f;
                // Keep the hook inside the fan of stays on the broken viaduct.
                var q = Quaternion.AngleAxis(bridge ? 46 + 6 * Sin(angle) : 20 + 19 * Sin(angle), up);
                part[0].localRotation = q;
                var top = basePos[0] + q * new Vector3(0, -.3f, bridge ? 8.5f : 12);
                float rope = (bridge ? 18 : 6) + 3.19f * Sin(angle * 1.47f);
                Place(1, top, q);
                part[1].localScale = new(1, rope, 1);
                Place(
                    2,
                    top - up * rope,
                    q * Quaternion.Euler(2 * Sin(angle * 3), 8 * Sin(2 * angle), 1.6f * Cos(3 * angle))
                );
                Engine(basePos[0], .25f);
            }

            void PassStep()
            {
                switch (act)
                {
                    case Activity.Funicular:
                        for (int i = 0; i < 2; i++)
                        {
                            float z = (i == 0 ? -1 : 1) * 19 * Sin(time * .37f);
                            var p = new Vector3(i == 0 ? -1.35f : 3.35f, 7.99f + z * .28f, z);
                            Place(i, p, Quaternion.identity);
                            if (i == 1)
                                Engine(p, .31f);
                        }
                        break;
                    case Activity.Launch:
                        float a = beat * -.71f;
                        Vector3 position = new(7.21f * Cos(a), .21f + .064f * Sin(time * 5), 18.3f * Sin(a));
                        Vector3 velocity = new(5.12f * Sin(a), 0, -13 * Cos(a));
                        var yaw = Quaternion.LookRotation(velocity);
                        Place(0, position, yaw * Quaternion.Euler(-4 + Sin(time * 6), 0, -6 + 4 * Cos(a * 2)));
                        for (int i = Rate(0, 59); i > 0; i--)
                        {
                            float s = (i + Time.frameCount) % 2 == 0 ? 1 : -1;
                            Puff(
                                position + yaw * new Vector3(.9f * s, .07f, -2.42f),
                                yaw * new Vector3(2.12f * s, 1.41f, -2.68f),
                                White,
                                .57f,
                                1.16f
                            );
                        }
                        Engine(position);
                        break;
                    case Activity.WindFarm:
                        for (int i = 0; i < 3; i++)
                            part[i].localRotation =
                                Quaternion.AngleAxis(135, up)
                                * Quaternion.AngleAxis((59 + 8 * i) * time + 84 * i, forward);
                        break;
                    case Activity.Derrick:
                        TurnCrane(false);
                        break;
                    case Activity.Climbers:
                        for (int i = 0; i < 2; i++)
                        {
                            float cycle = time * (i == 0 ? .46f : .39f) + i * PI;
                            var hip = new Vector3(
                                5.21f + .36f * Max(0, Sin(6 * cycle)),
                                9 + 6.9f * Sin(cycle) + .14f * Sin(6 * cycle),
                                i == 0 ? .29f : 3.71f
                            );
                            int start = i * 6;
                            Place(start, hip, Quaternion.AngleAxis(-12 + 7 * Sin(6 * cycle), forward));
                            for (int j = 0; j < 4; j++)
                            {
                                float stroke = Sin(cycle * 6 + (j == 0 || j == 3 ? 0 : PI));
                                Place(
                                    start + 1 + j,
                                    hip + new Vector3(-.2f, j < 2 ? .37f : -.28f, (j % 2 == 0 ? 1 : -1) * .33f),
                                    Quaternion.AngleAxis((j < 2 ? -22 : 18) + stroke * 29, forward)
                                );
                            }
                            var reach = new Vector3(5.21f, 17.1f, hip.z) - hip;
                            Place(start + 5, hip, Quaternion.FromToRotation(up, reach));
                            part[start + 5].localScale = new(1, reach.magnitude, 1);
                        }
                        break;
                }
            }
        }
    }
}
