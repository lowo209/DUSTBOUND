using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // The ramp, its collider and the two runners share the same shoulder plane.
    static class SledRamp
    {
        public const float Width = 5.35f,
            Height = 2.5f,
            Start = 5.59f;

        public static float Surface(float x) => Clamp01(x / Width) * Height;
    }

    public sealed partial class Sector
    {
        void WinterEvent(Shapes b, VergeFrame v, ref Dice r)
        {
            var frost = Hex(0xe4f3fa);
            var blue = Hex(0x9bb7cf);
            var slate = Hex(0x485c71);
            if (encounter.kind == Incident.Springs)
            {
                // Dark rock pools rimmed with mineral deposits and melting snow.
                for (int j = -1; j <= 1; j++)
                {
                    var f = VergeAt(j * 3);
                    float height = j == 0 ? .62f : .41f;
                    b.Tube(f.At(3.43f, -1, 0), f.At(3.43f, height, 0), 3.12f, 2.72f, slate, 11);
                    b.Tube(
                        f.At(3.43f, height, 0),
                        f.At(3.43f, height + .052f, 0),
                        2.58f,
                        2.29f,
                        Hex(0x77d5cc),
                        11
                    );
                    for (int i = 0; i < 15; i++)
                    {
                        float a = i * PI * 2 / 15;
                        float dx = Cos(a) * 2.5f;
                        if (dx < -2.31f)
                            continue;
                        var p = f.At(3.43f + dx, height, Sin(a) * 2.5f);
                        b.Boulder(p, new Vector3(.66f, .42f, .77f), slate * r.R(.73f, 1.3f));
                        b.Boulder(p + f.up * .23f, new Vector3(.58f, .27f, .61f), frost);
                    }
                    Block(f.At(3.43f, height * .32f, 0), new Vector3(4.44f, height * 1.48f, 4.58f), f.rot);
                    b.finish = 8.25f;
                    b.Tube(f.At(1.13f, height, .03f), f.At(.012f, .02f, 0), .24f, .32f, Hex(0xafdfde), 6);
                    b.finish = 0;
                }
                return;
            }

            if (encounter.kind == Incident.Slush)
            {
                // Plough windrow, tyre-packed ruts and striped depth stakes.
                for (int n = -7; n <= 7; n++)
                {
                    var f = VergeAt(n);
                    for (int k = 0; k < 4; k++)
                    {
                        float h = r.R(.26f, .72f);
                        var p = f.At(r.R(.48f, 1.69f), .021f, r.R(-.83f, .83f));
                        b.Boulder(p, new Vector3(.94f, h, 1.24f), blue * r.R(.76f, 1.1f));
                        b.Boulder(p + f.up * (h * .39f), new Vector3(.73f, h * .72f, .96f), frost);
                    }
                    if (n % 4 == 0)
                        Stake(Station + n, Edge, orange, 1.91f);
                }
                Scatter(b, ref r, 0xc0caca, .1f, .42f, .052f);
                return;
            }

            var m = roadside.art;
            if (encounter.kind == Incident.Cornice)
            {
                for (int j = -5; j <= 5; j++)
                {
                    var f = VergeAt(j);
                    float h = 6.3f - Abs(j) * .82f;
                    b.Tube(f.At(6.7f, -2, 0), f.At(6.7f, h, 0), 4.8f, 3.8f, slate * r.R(.7f, 1), 6);
                    b.Tube(f.At(6.7f, h - .35f, 0), f.At(6.7f, h + .24f, 0), 4, 4.26f, blue, 7);
                    b.Tube(f.At(6.7f, h + .24f, 0), f.At(6.7f, h + .63f, 0), 4.32f, 4.24f, frost, 7);
                    b.Boulder(f.At(4.7f, h + .6f, 0), new Vector3(2.07f, r.R(.86f, 2.57f), 2.6f), frost, 6);
                    Block(f.At(5.2f, h * .33f, 0), new Vector3(5, 1.22f * h, 2.3f), f.rot);
                    if (Abs(j) > 3)
                        continue;
                    float radius = r.R(.48f, .87f);
                    var centre = f.At(-f.half + 2.42f + .63f * (j & 1), radius * .69f, 0);
                    var lip = f.At(2.48f, h + .29f, 0);
                    int start = m.Count;
                    m.Boulder(centre, new Vector3(radius, radius * .79f, radius * 1.6f), blue, 7);
                    m.Boulder(
                        centre + f.up * (radius * .23f),
                        new Vector3(radius * .94f, radius * .79f, radius * 1.62f),
                        frost,
                        7
                    );
                    for (int k = -1; k <= 1; k += 2)
                        m.Boulder(centre + f.forward * (k * .73f * radius), Vector3.one * radius * .61f, frost, 6);
                    roadside.Add(
                        Prop.SnowBlock,
                        start,
                        centre,
                        new Vector3(2, 1.5f, 2.92f) * radius,
                        f.rot,
                        lip - centre,
                        delay: .045f + .046f * Abs(j) + r.R(0, .063f),
                        seconds: encounter.Duration
                    );
                }
                return;
            }

            DeliveryRamp(b, v, blue, frost);
        }

        // The runners slide off an old delivery ramp into the packed snow.
        void DeliveryRamp(Shapes b, VergeFrame v, Color blue, Color frost)
        {
            var m = roadside.art;
            var lane = v.At(2.48f - v.half, .08f, 1.6f);
            var from = v.At(SledRamp.Start, SledRamp.Height + .08f, -.2f);
            float span = SledRamp.Width;
            float top = SledRamp.Height;
            float length = Sqrt(span * span + top * top);
            float degrees = Atan2(top, span) * Rad2Deg;
            float dx = top / length,
                dy = span / length;
            Color spruce = Hex(0x655147);
            v.Box(b, span + 1.93f, .73f, 0, 3.86f, 3.36f, 5.51f, spruce);
            v.Box(b, span + 1.93f, top - .055f, 0, 3.86f, .11f, 5.63f, frost);
            Block(v.At(span + 1.93f, .73f, 0), new Vector3(3.86f, 3.54f, 5.51f), v.rot);
            v.Box(b, span * .5f + .25f * dx, top * .5f - .25f * dy, .2f, length, .22f, 4.77f, blue, degrees);
            v.Box(b, span * .5f + .07f * dx, top * .5f - .07f * dy, .2f, length, .14f, 4.78f, frost, degrees);
            Block(
                v.At(span * .5f + .18f * dx, top * .5f - .18f * dy, .2f),
                new Vector3(length, .36f, 4.78f),
                v.rot * Quaternion.Euler(0, 0, degrees * v.sign)
            );
            for (int j = -1; j <= 1; j += 2)
            {
                float z = .2f + 2.25f * j;
                v.Box(b, span * .5f + .43f * dx, top * .5f - .43f * dy, z, length, .22f, .19f, spruce, degrees);
                for (int k = 2; k <= 4; k++)
                {
                    float y = SledRamp.Surface(k) - .46f;
                    v.Box(b, k, y * .5f - .28f, z, .18f, y + .56f, .2f, spruce);
                }
                v.Box(b, span + 1.84f, 1.18f, z + .52f * j, 3.54f, .23f, .16f, amber);
                for (int k = 0; k < 4; k++)
                    v.Box(b, span + .45f + .92f * k, 1.22f, z + .56f * j, .15f, 2.52f, .14f, Hex(0x473b3a));
            }
            int first = m.Count;
            var birch = Hex(0xb96e3b);
            Vector3 P(float x, float y, float z) => lane + v.right * x + v.up * y + v.forward * z;
            for (int j = -1; j <= 1; j += 2)
            {
                float x = j * .49f;
                m.Box(P(x, 0, 0), new Vector3(.111f, .12f, 2.76f), birch, v.rot);
                m.Tube(P(x, 0, 1.37f), P(x, .35f, 1.73f), .078f, .072f, birch, 6);
                m.Tube(P(x, .35f, 1.73f), P(x, .51f, 1.46f), .072f, .071f, birch, 6);
                m.Tube(P(x, 0, -1.03f), P(x, 1.14f, -1.35f), .046f, .051f, Hex(0xb52f27), 5);
                m.Box(P(x, .22f, 0), new Vector3(.09f, .35f, 2.07f), birch, v.rot);
            }
            m.Tube(P(-.49f, 1.14f, -1.35f), P(.49f, 1.14f, -1.35f), .068f, .068f, InkBlue, 6);
            m.Box(P(0, .39f, 0), new Vector3(1.25f, .138f, 2.48f), Hex(0xb52f27), v.rot);
            for (int j = 0; j < 2; j++)
            {
                float k = j * 1.13f - .56f;
                m.Box(P(0, .81f, k), new Vector3(1.09f, .71f, 1.01f), j == 0 ? orange : teal, v.rot);
                m.Box(P(0, 1.19f, k), new Vector3(1.15f, .12f, 1.055f), cream, v.rot);
                for (int n = -1; n <= 1; n += 2)
                    m.Box(P(0, .76f, k + n * .31f), new Vector3(1.17f, 1, .08f), graphite, v.rot);
            }
            var centreSled = P(0, .61f, 0);
            roadside.Add(
                Prop.Sledge,
                first,
                centreSled,
                new Vector3(1.24f, 1.31f, 2.94f),
                v.rot,
                from - lane,
                pose: Quaternion.AngleAxis(-v.sign * 77, v.up),
                delay: .08f,
                seconds: encounter.Duration
            );
        }
    }
}
