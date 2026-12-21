using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One resident example of each mechanism. Their static surroundings
    // are combined with the streamed sector in ClearingArt.
    public sealed partial class RoadLife
    {
        Rig express,
            loader,
            harvester,
            groomer,
            pump,
            dish,
            redTram,
            blueTram,
            sail,
            buggy,
            sock,
            festival;

        void BuildGround()
        {
            express = Train();
            loader = Crane();
            harvester = FieldMachine(false);
            groomer = FieldMachine(true);
            pump = Pumpjack();
            dish = Radar();
            redTram = Cabin(Red);
            blueTram = Cabin(Ocean);
            sail = Yacht(false);
            buggy = Yacht(true);
            sock = Windsock();
            festival = Fans();
        }

        // Separate spinning reel for cut grain, or a full-width blade and
        // tracks for the snow groomer. Both have an elevated glass cab.
        Rig FieldMachine(bool snow)
        {
            var body = snow ? Red : Gold;
            var trim = snow ? cream : Hex(0x407141);
            b.Box(new(0, 1.34f, -.2f), new(3.21f, 1.62f, 5.83f), body);
            b.Box(new(0, 1.995f, -.1f), new(3.33f, .336f, 5.98f), trim);
            b.Box(new(0, 1.78f, 1.4f), new(3.4f, .44f, 2.95f), Carbon);
            b.finish = 5;
            b.Box(new(0, 2.94f, 1.4f), new(3.17f, 1.88f, 2.57f), Glass);
            b.finish = 0;
            b.Box(new(0, 3.98f, 1.4f), new(3.51f, .27f, 2.91f), body);
            for (int k = -1; k <= 1; k += 2)
            {
                b.Box(new(k * 1.53f, 2.91f, 2.67f), new(.156f, 1.95f, .16f), Carbon);
                b.Box(new(k * 1.53f, 2.91f, .22f), new(.156f, 1.95f, .16f), Carbon);
                b.Box(new(k * 1.52f, 1.44f, 3.11f), new(.31f, .31f, 2.47f), Carbon);
                b.finish = 6;
                b.Box(new(k * .982f, 3.82f, 2.772f), new(.76f, .23f, .22f), cream);
                b.Box(new(k * 1.37f, 4.23f, .46f), new(.27f, .43f, .27f), Gold);
                b.finish = 0;
                for (int w = -1; w <= 1; w += 2)
                {
                    var p = new Vector3(
                        1.69f * k,
                        (
                            snow ? .79f
                            : w > 0 ? 1.26f
                            : 1
                        ) + .057f,
                        1.92f * w
                    );
                    float radius = p.y - .057f;
                    b.Tube(p - right * .493f, p + right * .493f, radius, radius, InkBlue, 11);
                    b.Tube(
                        p - right * .526f,
                        p + right * .526f,
                        radius * .61f,
                        radius * .61f,
                        snow ? Aluminium : trim,
                        9
                    );
                    b.Tube(p - right * .561f, p + right * .561f, radius * .36f, radius * .36f, body, 8);
                }
                if (snow)
                {
                    b.Box(new(1.69f * k, .845f, 0), new(.95f, 1.56f, 4.1f), Carbon);
                    for (int i = 0; i < 13; i++)
                        b.Box(new(k * 1.69f, 1.64f, i * .336f - 2), new(1.21f, .13f, .19f), InkBlue);
                    b.Box(
                        new(k * 2.7f, .981f, 4.14f),
                        new(1.06f, 1.82f, .24f),
                        body,
                        Quaternion.Euler(0, -k * 24, 0)
                    );
                }
                else
                {
                    b.Box(new(3.41f * k, .966f, 3.96f), new(.26f, 1.65f, 1.93f), trim);
                    b.Box(new(k * 1.64f, 2.87f, -1.62f), new(.157f, 1.18f, 2.41f), trim);
                }
                for (int j = 0; j < 5; j++)
                    b.Box(new(k * 1.63f, 1.73f, -2.61f + j * .32f), new(.076f, .46f, .14f), Carbon);
            }
            if (snow)
            {
                b.Box(new(0, .92f, 3.91f), new(4.79f, 1.67f, .33f), body, Quaternion.Euler(-7, 0, 0));
                b.Box(new(0, .18f, 4.09f), new(4.89f, .24f, .27f), Aluminium);
                for (int n = -4; n <= 4; n++)
                    b.Box(
                        new(n * .5f, 1.42f, 4.056f),
                        new(.18f, .61f, .083f),
                        cream,
                        Quaternion.Euler(-7, 0, -28)
                    );
                return Actor("Snow groomer");
            }
            b.Box(new(0, 2.82f, -1.56f), new(3.31f, 1.58f, 2.92f), Gold);
            b.Box(new(0, 3.61f, -1.56f), new(3.67f, .35f, 3.16f), trim);
            b.Tube(new(-1.36f, 3.01f, -1.2f), new(-4.17f, 4.44f, -1.2f), .27f, .26f, trim, 6);
            b.Box(new(-4.24f, 4.18f, -1.2f), new(.54f, .64f, .52f), Gold);
            b.Box(new(0, .41f, 3.94f), new(6.96f, .32f, 2.19f), trim);
            var machine = Actor("Combine harvester");
            b.Tube(-right * 3.59f, right * 3.59f, .16f, .16f, Carbon, 8);
            for (int n = 0; n < 6; n++)
            {
                var point = Quaternion.AngleAxis(n * 60, right) * (up * .79f);
                b.Tube(point - right * 3.3f, point + right * 3.3f, .073f, .073f, Gold, 5);
                for (int j = -3; j <= 3; j += 2)
                    b.Tube(right * j, point + right * j, .057f, .057f, Carbon, 4);
            }
            machine.spin = Part("Cutting reel", machine.body);
            machine.spin.localPosition = new(0, 1.35f, 4.45f);
            return machine;
        }

        Rig Crane()
        {
            b.Box(new(0, .82f, -1.14f), new(4.05f, 1.66f, 4.36f), Gold);
            b.Box(new(0, .373f, -2), new(4.08f, .276f, 2.77f), Carbon);
            b.Box(new(1.11f, 2.42f, -.21f), new(1.87f, 2.94f, 2.78f), Glass);
            b.Box(new(1.11f, 3.98f, -.21f), new(2.09f, .27f, 3.08f), Gold);
            for (int i = -1; i <= 1; i += 2)
            {
                b.Box(new(1.11f + i * .91f, 2.68f, 1.17f), new(.18f, 2.42f, .17f), cream);
                b.Box(new(i * 1.14f, .953f, -3.35f), new(1.13f, .64f, .115f), InkBlue);
                for (int j = 0; j < 3; j++)
                    b.Box(new(i * 1.14f, .743f + j * .212f, -3.43f), new(.9f, .082f, .08f), Aluminium);
            }
            var lower = new Vector3(-.69f, .81f, .46f);
            var elbow = new Vector3(-.69f, 8.52f, 5.63f);
            var hook = new Vector3(-.69f, 7.87f, 10.33f);
            b.Tube(lower, elbow, .76f, .48f, Gold, 5);
            b.Tube(elbow, hook, .53f, .36f, Gold, 5);
            b.Tube(elbow + up * .59f, lower - up * .84f, .14f, .14f, Carbon, 5);
            b.Tube(lower + forward * 1.1f, lower + forward * 1.1f + (elbow - lower) * .38f, .26f, .26f, Carbon, 5);
            b.Tube(lower + forward * 1.1f, elbow - forward, .15f, .15f, Aluminium, 6);
            b.Tube(elbow - right * .69f, elbow + right * .69f, .61f, .61f, Carbon, 8);
            b.Tube(hook - right * .4f, hook + right * .4f, .42f, .42f, Carbon, 8);
            var crane = Actor("Log loader");
            b.Tube(Vector3.zero, -up * 3.13f, .069f, .069f, InkBlue, 5);
            b.Box(-up * 3.26f, new(1.13f, .55f, 1.33f), Gold);
            for (int k = -1; k <= 1; k += 2)
            {
                var grip = new Vector3(0, -3.98f, k * 1.17f);
                b.Tube(-up * 3.23f, grip, .21f, .206f, Carbon, 5);
                b.Tube(grip, -up * 5.04f, .206f, .15f, Carbon, 5);
            }
            for (int j = 0; j < 3; j++)
            {
                var p = new Vector3(
                    0,
                    -4.58f + (j == 2 ? .728f : 0),
                    j == 2 ? 0
                        : j == 1 ? .419f
                        : -.419f
                );
                b.Tube(p - right * 4.85f, p + right * 4.85f, .43f, .43f, Hex(0x653a2b), 8);
                b.Tube(p + right * 4.85f, p + right * 4.89f, .37f, .37f, Hex(0xffcb8d), 8);
            }
            crane.load = Part("Grapple", crane.body);
            crane.load.localPosition = hook;
            return crane;
        }

        Rig Pumpjack()
        {
            b.Box(Vector3.zero, new(1.03f, 1.07f, 13.43f), Ocean);
            b.Box(up * .46f, new(1.53f, .25f, 13.6f), Gold);
            b.Box(-up * .46f, new(1.53f, .25f, 13.6f), Carbon);
            b.Box(new(0, 0, -6.8f), new(2, 3.81f, 1.02f), Red);
            b.Box(new(0, .87f, -6.8f), new(2.04f, .44f, 1.05f), cream);
            b.Tube(new(-2, 0, 0), new(2, 0, 0), .55f, .55f, Aluminium, 7);
            var rig = Actor("Walking beam pump");
            b.Tube(Vector3.zero, Vector3.down * 6.92f, .167f, .167f, Aluminium, 8);
            rig.load = Part("Polished rod", rig.body);
            rig.load.localPosition = -forward * 6.78f;
            for (int k = -1; k <= 1; k += 2)
            {
                var a = new Vector3(k * 1.05f, 0, 0);
                b.Tube(a, a + Vector3.down * 5.06f, .172f, .172f, InkBlue, 6);
                b.Tube(a + up * .32f - right * .18f, a + up * .32f + right * .18f, .61f, .61f, Red, 8);
            }
            rig.tail = Part("Connecting rods", rig.body);
            rig.tail.localPosition = forward * 5.53f;
            return rig;
        }

        Rig Cabin(Color color)
        {
            var c = new Vector3(0, -3.97f, 0);
            b.Tube(Vector3.zero, c, .157f, .157f, Carbon, 7);
            b.Box(Vector3.zero, new(2.06f, .46f, .49f), InkBlue);
            b.Box(c, new(5.41f, 3.3f, 3.21f), color);
            b.Box(c + up * .405f, new(5.57f, 1.81f, 3.31f), Glass);
            b.Box(c - up * .514f, new(5.61f, .27f, 3.32f), cream);
            b.Box(c + up * 1.62f, new(5.77f, .31f, 3.43f), Carbon);
            for (int i = -2; i <= 2; i++)
                b.Box(c + up * .41f + right * (i * 1.35f), new(.12f, 1.77f, 3.36f), color);
            return Actor("Gondola");
        }

        Rig Radar()
        {
            b.Tube(Vector3.zero, forward * 1.85f, .72f, .42f, Ocean, 7);
            b.Tube(forward * 1.81f, forward * 3.13f, .46f, 4.46f, cream, 16, false);
            b.Tube(forward * 3.09f, forward * 3.28f, 4.49f, 4.54f, Red, 16, false);
            b.Tube(forward * 1.82f, forward * 5.82f, .127f, .112f, Carbon, 6);
            for (int i = 0; i < 8; i++)
            {
                var edge = Quaternion.AngleAxis(i * 45, forward) * (up * 4.47f) + forward * 3.13f;
                b.Tube(edge, forward * 1.49f, .107f, .19f, Aluminium, 5);
                if (i % 2 == 0)
                    b.Tube(edge, forward * 5.82f, .049f, .077f, Carbon, 5);
            }
            b.Boulder(forward * 5.85f, Vector3.one * .64f, Red);
            return Actor("Scanning dish");
        }

        Rig Windsock()
        {
            b.Tube(Vector3.zero, up * 8, .13f, .073f, Aluminium, 6);
            b.Tube(up * 5, up * 5.87f, .172f, .164f, Red, 6);
            b.Box(up * .5f, new(.61f, 1, .61f), Carbon);
            var mast = Actor("Windsock");
            for (int i = 0; i < 5; i++)
            {
                b.Tube(
                    new(.98f * i, -i * i * .049f, 0),
                    new(.98f * (i + 1), -(i + 1) * (i + 1) * .049f, 0),
                    .82f - .1f * i,
                    .72f - .1f * i,
                    (i % 2 == 0 ? Red : cream),
                    10,
                    false
                );
            }
            mast.spin = Part("Striped sleeve", mast.body);
            mast.spin.localPosition = up * 7.26f;
            return mast;
        }

        Rig Yacht(bool wheels)
        {
            var c = wheels ? Ocean : Red;
            b.Tube(new(0, .66f, -2.62f), new(0, .56f, 2.4f), .44f, .14f, c, 7);
            b.Box(new(0, .53f, -1.47f), new(4.44f, .24f, .37f), Carbon);
            b.Tube(up * .55f, up * 8.46f, .099f, .064f, Aluminium, 6);
            for (int k = -1; k <= 1; k++)
            {
                var joint = new Vector3(k * 2.15f, .34f, k == 0 ? 2.36f : -1.47f);
                if (wheels)
                {
                    b.Tube(joint - right * .173f, joint + right * .173f, .34f, .34f, InkBlue, 8);
                    b.Tube(joint - right * .187f, joint + right * .187f, .193f, .193f, Gold, 8);
                }
                else
                {
                    b.Box(joint - up * .24f, new(.137f, .16f, 1.53f), Aluminium);
                    b.Box(joint, new(.121f, .51f, .27f), Carbon);
                    b.Box(
                        joint + forward * .79f - up * .157f,
                        new(.147f, .157f, .473f),
                        Carbon,
                        Quaternion.Euler(-28, 0, 0)
                    );
                }
            }
            b.Box(new(0, .846f, -1.02f), new(.586f, .59f, 1.26f), InkBlue, Quaternion.Euler(22, 0, 0));
            b.Boulder(new(0, 1.34f, -1.47f), Vector3.one * .36f, cream);
            b.Box(new(0, 1.336f, -1.19f), new(.53f, .21f, .16f), Glass);
            var boat = Actor(wheels ? "Land yacht" : "Ice yacht");
            b.Tube(Vector3.zero, -forward * 3.47f, .097f, .089f, Carbon, 6);
            for (int i = 0; i < 7; i++)
            {
                float y = i * .947f;
                Vector3 A(float v) => new(.36f * Sin(v * .47f), v, -3.47f + v * .45f);
                b.Quad(
                    new(0, y, 0),
                    new(0, y + .947f, 0),
                    A(y + .947f),
                    A(y),
                    i == 0 || i == 4 ? Gold
                        : i == 2 || i == 5 ? cream
                        : c
                );
            }
            boat.spin = Part("Mainsail", boat.body);
            boat.spin.localPosition = up * 1.81f;
            return boat;
        }

        Rig Fans()
        {
            var dice = new Dice(287);
            Color[] shirts = { cream, Red, Aqua, Ocean, Gold, Hex(0xb36974) };
            for (int j = 0; j < 3; j++)
            {
                float x = -j * 1.16f;
                float y = .72f + .746f * j;
                b.Box(new(x, y * .5f, 0), new(1.16f, y, 32), Carbon);
                b.Box(new(x, y, 0), new(1.16f, .12f, 32), Aluminium);
                for (int s = -15; s <= 15; s++)
                {
                    var p = new Vector3(x, y, s + dice.R(-.113f, .113f));
                    float h = dice.R(1.53f, 1.95f);
                    var shirt = shirts[dice.N(shirts.Length)];
                    var skin = Color.Lerp(Hex(0x86513b), Hex(0xffc798), dice.Next());
                    b.Box(p + up * .36f, new(.39f, .79f, .46f), InkBlue);
                    int start = b.Count;
                    b.Box(p + up * (h * .607f), new(.48f, h * .48f, .57f), shirt);
                    b.Box(p + up * (h * .927f), new(.393f, h * .23f, .38f), skin);
                    b.Box(p + up * (h * 1.045f) + right * .06f, new(.535f, .132f, .39f), shirt);
                    bool cheer = dice.N(3) != 0;
                    for (int k = -1; k <= 1; k += 2)
                        b.Tube(
                            p + new Vector3(0, h * .73f, .22f * k),
                            p + new Vector3(.26f, h * (cheer ? 1.13f : .5f), k * .392f),
                            .114f,
                            .085f,
                            skin,
                            4,
                            false
                        );
                    if (cheer)
                        b.Transport(start, up * dice.R(-.12f, .12f));
                }
            }
            b.Box(new(.625f, .662f, 0), new(.16f, 1.52f, 32), Red);
            b.Box(new(.625f, 1.49f, 0), new(.19f, .17f, 32), cream);
            var fans = Actor("Service park grandstand");
            for (int i = -2; i <= 2; i++)
            {
                b.Tube(forward * i * 6, forward * i * 6 + up * 2.36f, .044f, .044f, Carbon, 4);
                int start = b.Count;
                var origin = forward * i * 6 + up * 2.33f;
                b.Quad(
                    origin - right * .05f,
                    origin + right * 2.3f,
                    origin + right * 2.3f - up * 1.18f,
                    origin - up * 1.18f,
                    i % 2 == 0 ? Gold : Red
                );
                b.Wind(start, origin, false);
            }
            fans.spin = Part("Supporters flags", fans.body, false);
            fans.spin.localPosition = new(.53f, 1.78f, 0);
            return fans;
        }
    }
}
