using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Sector
    {
        void DesertEvent(Shapes b, VergeFrame v, ref Dice r)
        {
            if (encounter.kind == Incident.Wadi)
            {
                // A wash pours from an exposed culvert in the red sandstone.
                for (int i = -4; i <= 4; i++)
                {
                    var f = VergeAt(i);
                    float h = 4.4f - .35f * Abs(i);
                    b.Tube(f.At(6, -2, 0), f.At(6, h, 0), 3.7f, 1.67f, Hex(0xad572f) * r.R(.86f, 1.12f), 6);
                    b.Tube(f.At(6, h - .36f, 0), f.At(6, h, 0), 1.99f, 1.89f, Hex(0xe28849), 6);
                }
                v.Box(b, 3.98f, 1.06f, 0, 2.4f, 3.63f, 4.55f, Hex(0x94684c));
                Block(v.At(2.24f, 1.24f, 0), new Vector3(1.45f, 2.01f, 1.96f), v.rot);
                Block(v.At(3.98f, 1.06f, 0), new Vector3(2.4f, 3.63f, 4.55f), v.rot);
                b.Tube(v.At(1.48f, 1.33f, 0), v.At(3.51f, 1.33f, 0), 1.26f, 1.26f, Hex(0x939087), 14);
                b.Tube(v.At(1.47f, 1.33f, 0), v.At(1.61f, 1.33f, 0), 1.07f, 1.07f, InkBlue, 14);
                b.finish = 8.25f;
                for (int j = -4; j <= 4; j++)
                    b.Tube(
                        v.At(1.5f, .8f, j * .192f),
                        v.At(-.27f, -.085f, j * .37f),
                        .23f,
                        .16f,
                        Hex(j % 3 == 0 ? 0xc6b898 : 0x9b8160),
                        5
                    );
                b.finish = 0;
                for (int i = -1; i <= 1; i += 2)
                    Stake(Station + i * 3, Edge, orange);
                return;
            }
            if (encounter.kind == Incident.Salt)
            {
                for (int i = -6; i <= 6; i++)
                {
                    var f = VergeAt(i);
                    b.Tube(f.At(4.3f, -.6f, 0), f.At(4.3f, .08f, 0), 3.86f, 3.53f, Hex(0xeae3d5), 7);
                    for (int j = 0; j < 4; j++)
                    {
                        float x = r.R(.7f, 2.79f);
                        float z = r.R(-.94f, .94f);
                        b.Tube(
                            f.At(x, -.25f, z),
                            f.At(x + r.R(-.38f, .46f), r.R(.26f, 1.21f), z + .12f),
                            r.R(.13f, .46f),
                            .036f,
                            Color.Lerp(Hex(0xffdac0), cream, r.Next()),
                            5
                        );
                    }
                }
                Scatter(b, ref r, 0xf5ecd1, .064f, .17f, .034f);
                return;
            }
            if (encounter.kind == Incident.Washboard)
            {
                // Parallel ribs disappear into the dunes on the high side.
                for (int i = -6; i <= 6; i++)
                {
                    var f = VergeAt(i);
                    for (int j = 0; j < 2; j++)
                    {
                        var from = f.At(.07f, .02f, j);
                        var to = f.At(4.5f, .25f, j - .58f);
                        b.Tube(from, to, .052f, r.R(.105f, .186f), Hex(0xd99856) * r.R(.88f, 1.2f), 5);
                    }
                }
                for (int i = -2; i <= 2; i++)
                    b.Boulder(
                        Land(Edge, Station + i * 2, 8),
                        new Vector3(3.86f, r.R(1, 2.82f), 5.24f),
                        Hex(0xe9aa60),
                        7
                    );
                return;
            }

            var m = roadside.art;
            for (int i = 0; i < 5; i++)
            {
                var f = VergeAt(i * 2 - 4);
                int start = m.Count;
                float radius = r.R(.36f, .61f);
                var p = f.At(-f.half + (i % 2 == 0 ? 2.16f : 3.26f), radius, 0);
                var straw = Hex(0xcd8042) * r.R(.77f, 1.18f);
                b.Boulder(
                    Land(Edge, Station + i * 2 - 4, 9),
                    new Vector3(2, r.R(1.3f, 3.1f), 2.3f),
                    Hex(0xa9532f),
                    6
                );
                m.Boulder(p, Vector3.one * radius * .64f, Hex(0x9e632e), 7);
                for (int j = 0; j < 26; j++)
                {
                    var dir = new Vector3(r.R(-1, 1), r.R(-1, 1), r.R(-1, 1)).normalized;
                    var stem = p + dir * radius;
                    var fork = p + Vector3.Cross(dir, f.up) * radius * .56f;
                    m.Tube(fork, stem, .034f, .009f, straw, 4, false);
                    m.Tube(
                        stem,
                        stem - dir * radius * .45f + f.up * (j % 2 == 0 ? .23f : -.23f),
                        .021f,
                        .005f,
                        Hex(0xf4be69),
                        3,
                        false
                    );
                }
                roadside.Add(
                    Prop.Brush,
                    start,
                    p,
                    Vector3.one * radius * 1.78f,
                    f.rot,
                    f.right * r.R(5, 9) + f.up * r.R(.88f, 1.97f) - f.forward * r.R(.5f, 3.2f),
                    delay: r.R(.014f, .19f),
                    seconds: encounter.Duration
                );
            }
        }

        static void Reel(Shapes b, Vector3 at, Vector3 axis, Color tint)
        {
            // Centre bore, dual flanges and the individual turns of cable.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 edge = axis * sign;
                b.Tube(at + edge * .51f, at + edge * .62f, .98f, .98f, tint, 16);
                b.Tube(at + edge * .62f, at + edge * .642f, .72f, .72f, Hex(0xdb9243), 16);
                b.Tube(at + edge * .642f, at + edge * .66f, .32f, .32f, graphite, 12);
                b.Tube(at + edge * .66f, at + edge * .679f, .17f, .17f, InkBlue, 10);
                Vector3 radial = Vector3.Cross(Vector3.up, axis).normalized;
                for (int k = 0; k < 6; k++)
                {
                    var p = at + edge * .652f + Quaternion.AngleAxis(k * 60, edge) * radial * .54f;
                    b.Tube(p, p + edge * .024f, .063f, .063f, InkBlue, 5);
                }
            }
            for (int j = -5; j <= 5; j++)
            {
                var a = at + axis * (j * .097f);
                b.Tube(
                    a - axis * .052f,
                    a + axis * .052f,
                    .814f,
                    .773f,
                    j % 2 == 0 ? Hex(0x8c4629) : Hex(0xae5325),
                    12,
                    false
                );
            }
        }

        void PassEvent(Shapes b, VergeFrame v, ref Dice r)
        {
            if (encounter.kind == Incident.CableDrum)
            {
                Stockyard(b, v, amber);
                for (int k = -1; k <= 1; k++)
                    Reel(b, v.At(4.04f, 2.23f, k * 1.61f), v.forward, cream);
                for (int k = -1; k <= 1; k += 2)
                {
                    var f = VergeAt(k * 6);
                    f.Pole(b, 3.9f, 0, 8.5f, .23f, graphite);
                    Block(f.At(3.9f, .38f, 0), new Vector3(1.35f, 1.22f, 1.3f), f.rot);
                    f.Box(b, 3.9f, .38f, 0, 1.35f, 1.22f, 1.3f, Hex(0x72787d));
                    f.Box(b, 3.9f, 8.18f, 0, 3.08f, .23f, .24f, amber);
                    f.Box(b, 3.9f, 7.88f, 0, .49f, .62f, .53f, InkBlue);
                    for (int n = -1; n <= 1; n += 2)
                        b.Tube(
                            f.At(3.9f + 1.23f * n, 8.22f, 0),
                            v.At(3.9f + 1.23f * n, 7.4f, 0),
                            .052f,
                            .052f,
                            InkBlue,
                            6
                        );
                }
                var m = roadside.art;
                int start = m.Count;
                var p = v.At(2.68f - v.half, .98f, 0);
                Reel(m, p, v.forward, amber);
                roadside.Add(
                    Prop.Reel,
                    start,
                    p,
                    new Vector3(1.96f, 1.96f, 1.34f),
                    v.rot,
                    v.At(1.96f, 2.23f, 0) - p,
                    delay: .115f,
                    seconds: encounter.Duration
                );
                return;
            }
            if (encounter.kind == Incident.Cloudbank)
            {
                for (int i = -4; i <= 4; i++)
                {
                    var f = VergeAt(i * 2);
                    f.Box(b, 1.33f, .34f, 0, .24f, 1.49f, .31f, Hex(0x838991));
                    Block(f.At(1.33f, .34f, 0), new Vector3(.24f, 1.49f, .31f), f.rot);
                    f.Box(b, 1.33f, .93f, 0, .26f, .11f, .34f, cream);
                    if (i < 4)
                    {
                        var next = VergeAt(i * 2 + 2);
                        b.Tube(f.At(1.33f, .67f, 0), next.At(1.33f, .67f, 0), .044f, .044f, graphite, 5);
                    }
                }
                return;
            }
            if (encounter.kind == Incident.Shale)
            {
                Talus(b);
                Scatter(b, ref r, 0x645653, .12f, .32f, .061f);
                return;
            }
            // Exposed rock lip. The same flow shader as the high viaduct runs
            // over a stepped lip and a series of widening falls into the ditch.
            for (int n = -6; n <= 6; n++)
            {
                var f = VergeAt(n);
                float h = 13 - Abs(n) * 1.03f + r.R(-1.32f, 1.6f);
                b.Tube(f.At(8, -3, 0), f.At(8, h, 0), 5.51f, 3.1f, Hex(0x586371) * r.R(.73f, 1.08f), 6);
                b.Tube(f.At(6.39f, 5.25f, 0), f.At(6.39f, 6.1f, 0), 3.52f, 3.53f, Hex(0x50615f), 6);
                b.Boulder(f.At(3.82f, .42f, 0), new Vector3(1.87f, r.R(1.37f, 2.11f), 1.64f), Hex(0x5e6f67));
            }
            v.Box(b, 5.2f, 9.12f, 0, 4.68f, .77f, 6.71f, Hex(0x444854));
            b.finish = 8.25f;
            for (int j = -6; j <= 6; j++)
            {
                float z = j * .394f;
                Color water = j % 3 == 0 ? Hex(0xbeded9) : Hex(0x85b6c1);
                var lip = v.At(3.13f, 9.73f, z);
                var edge = v.At(2.06f, 7.72f, z * 1.11f);
                var pool = v.At(r.R(.92f, 1.69f), .07f, z * 1.38f);
                b.Tube(v.At(6, 10.36f, z), lip, .26f, .31f, water, 5);
                b.Tube(lip, edge, .31f, .29f, water, 5);
                b.Tube(edge, pool, .29f, .42f, water, 5);
                b.Tube(pool, v.At(-.12f, .021f, z * 1.7f), .34f, .074f, water, 6);
            }
            b.finish = 0;
            Block(v.At(4.22f, 2, 0), new Vector3(3.29f, 6.41f, 13.43f), v.rot);
        }
    }
}
