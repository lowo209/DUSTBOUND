using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Sector
    {
        static void Gourd(Shapes b, Vector3 centre, Vector3 up, Vector3 right, float radius, Color shell)
        {
            // Ribbed fruit with a short, crooked green stem.
            Vector3 bottom = centre - up * radius * .78f;
            Vector3 top = centre + up * radius * .72f;
            Vector3 previous = right * radius;
            for (int i = 1; i <= 16; i++)
            {
                var off = Quaternion.AngleAxis(i * 22.5f, up) * right * radius * (i % 2 == 0 ? 1 : .92f);
                Vector3 a = centre + previous,
                    d = centre + off;
                var c = top - up * (radius * .12f) + off * .73f;
                var e = top - up * (radius * .12f) + previous * .73f;
                var l = bottom + up * (radius * .17f) + previous * .72f;
                var k = bottom + up * (radius * .17f) + off * .72f;
                Color tone = i % 2 == 0 ? shell : shell * .85f;
                b.Tri(bottom, l, k, tone * .72f);
                b.Quad(l, a, d, k, tone * .84f);
                b.Quad(a, e, c, d, tone);
                b.Tri(e, top, c, shell);
                previous = off;
            }
            b.Tube(
                top - up * .04f,
                top + up * (radius * .32f) + right * .06f,
                radius * .14f,
                radius * .09f,
                Hex(0x465330),
                5
            );
        }

        void FieldEvent(Shapes b, VergeFrame v, ref Dice r)
        {
            var m = roadside.art;
            if (encounter.kind == Incident.Sprinklers)
            {
                for (int j = -1; j <= 1; j++)
                {
                    var f = VergeAt(j * 4);
                    f.Pole(b, 1.81f, 0, 1.58f, .078f, teal);
                    f.Box(b, 1.81f, .23f, 0, .37f, .55f, .39f, teal);
                    b.Tube(f.At(1.81f, 1.34f, 0), f.At(1.81f, 1.53f, 0), .166f, .166f, Hex(0xc49247), 7);
                    b.Tube(f.At(1.96f, 1.52f, 0), f.At(1.52f, 1.65f, 0), .082f, .063f, amber, 7);
                    if (j < 1)
                        b.Tube(f.At(1.81f, .15f, 0), VergeAt(j * 4 + 4).At(1.81f, .15f, 0), .097f, .097f, teal, 7);
                }
                return;
            }

            if (encounter.kind == Incident.Pumpkins)
            {
                // A bin of loose fruit above a tilted tailgate.
                v.Box(b, 2.85f, .8f, 0, 2.6f, .37f, 5.34f, Hex(0x8c362a));
                for (int k = -1; k <= 1; k += 2)
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var tyre = v.At(2.85f + k * 1.1f, .49f, i * 1.51f);
                        b.Tube(tyre - v.right * .23f, tyre + v.right * .23f, .55f, .55f, InkBlue, 11);
                        b.Tube(tyre - v.right * .24f, tyre + v.right * .24f, .32f, .32f, cream, 10);
                    }
                    v.Box(b, 2.85f, 1.27f, k * 2.52f, 2.66f, .73f, .13f, Hex(0xaa6633));
                    v.Box(b, 2.85f, 1.57f, k * 2.52f, 2.71f, .12f, .16f, amber);
                }
                v.Box(b, 4.14f, 1.27f, 0, .19f, .66f, 5.21f, Hex(0xb8723d));
                v.Box(b, 1.18f, .79f, 0, .94f, .099f, 4.88f, Hex(0xdb9653), 18);
                Block(v.At(2.85f, .75f, 0), new Vector3(2.65f, 1.6f, 5.24f), v.rot);
                for (int j = -3; j <= 3; j++)
                {
                    Gourd(b, v.At(3.43f, 1.253f, j * .69f), v.up, v.right, .36f, orange);
                    var f = VergeAt(j);
                    int start = m.Count;
                    float radius = r.R(.26f, .41f);
                    var p = f.At(1.67f - f.half + r.R(.16f, 1.93f), radius * .69f, r.R(-.53f, .53f));
                    Gourd(m, p, f.up, f.right, radius, j % 2 == 0 ? Hex(0xf46316) : Hex(0xff9a22));
                    var from = v.At(j % 2 == 0 ? 1.52f : 2.31f, radius + 1.031f, j * .61f);
                    roadside.Add(
                        Prop.Gourd,
                        start,
                        p,
                        new Vector3(1.92f, 1.56f, 1.92f) * radius,
                        f.rot,
                        from - p,
                        delay: .03f + .031f * Abs(j) + r.R(0, .15f),
                        seconds: encounter.Duration
                    );
                }
                Scatter(b, ref r, 0xe68c47, .07f, .13f, .021f);
                return;
            }

            if (encounter.kind == Incident.Chaff)
            {
                for (int j = -7; j <= 7; j++)
                {
                    var f = VergeAt(j);
                    b.Tube(f.At(1.27f, .04f, -1.06f), f.At(1.27f, .04f, 1.06f), .54f, .56f, Hex(0xd6a147), 6);
                    for (int n = 0; n < 12; n++)
                    {
                        var straw = f.At(r.R(.83f, 1.64f), .42f, r.R(-1, 1));
                        b.Tube(
                            straw,
                            straw + f.right * r.R(-.37f, .25f) + f.up * r.R(.09f, .35f),
                            .038f,
                            .008f,
                            Hex(0xffcd6d),
                            3,
                            false
                        );
                    }
                    if (j % 3 != 0)
                        continue;
                    var centre = Land(Edge, Station + j, 4) + Vector3.up * 1.14f;
                    b.Tube(centre - f.right * 1.3f, centre + f.right * 1.3f, 1.17f, 1.17f, Hex(0xd4a034), 11);
                    Block(centre, new Vector3(2.6f, 2.1f, 2.12f), f.rot);
                    for (int i = -1; i <= 1; i += 2)
                        b.Tube(
                            centre + f.right * i * .67f,
                            centre + f.right * i * .75f,
                            1.185f,
                            1.185f,
                            cream,
                            11,
                            false
                        );
                }
                Scatter(b, ref r, 0xffcb70, .11f, .35f, .032f);
                return;
            }
            Scatter(b, ref r, 0xe1b068, .05f, .115f, .028f);
            for (int j = 0; j < 15; j++)
            {
                int start = m.Count;
                var f = VergeAt(j % 7 - 3);
                var p = f.At(r.R(-f.half + .53f, 1.05f), .13f, j / 7 * .63f - .58f);
                var q = f.rot * Quaternion.Euler(0, -v.sign * r.R(17, 70), 0);
                var body = Hex(0x252631);
                Vector3 Point(float x, float y, float z) => p + q * new Vector3(x, y, z);
                m.Tube(Point(0, 0, -.183f), Point(0, 0, .131f), .051f, .096f, body, 5);
                m.Boulder(Point(0, .053f, .161f), Vector3.one * .094f, InkBlue, 5);
                m.Tube(Point(0, .046f, .224f), Point(0, .036f, .34f), .046f, .009f, amber, 4);
                m.Box(Point(0, .02f, -.21f), new Vector3(.186f, .034f, .19f), InkBlue, q);
                int wings = m.Count;
                for (int s = -1; s <= 1; s += 2)
                {
                    var back = Point(s * .038f, .03f, -.13f);
                    var front = Point(s * .038f, .03f, .083f);
                    var joint = Point(s * .23f, .06f, .09f);
                    var tail = Point(s * .23f, .06f, -.15f);
                    var tip = Point(s * .53f, .09f, -.146f);
                    m.Quad(front, joint, tail, back, body);
                    m.Quad(back, tail, joint, front, body);
                    m.Tri(joint, tip, tail, InkBlue);
                    m.Tri(tail, tip, joint, InkBlue);
                }
                var path = q * Vector3.forward * r.R(56, 74) + Vector3.up * r.R(17, 29);
                roadside.Add(
                    Prop.Rook,
                    start,
                    p,
                    new Vector3(.98f, r.R(.28f, .99f), .58f),
                    q,
                    path,
                    delay: .008f * (j % 7) + r.R(.008f, .075f),
                    fracture: wings,
                    seconds: encounter.Duration
                );
            }
        }

        static void SpareWheel(Shapes b, Vector3 centre, Vector3 axis, Color mark)
        {
            b.Tube(centre - axis * .18f, centre + axis * .18f, .489f, .489f, Hex(0x27282b), 14);
            for (int i = -1; i <= 1; i += 2)
            {
                var n = axis * i;
                b.Tube(centre + n * .18f, centre + n * .198f, .396f, .385f, mark, 14);
                b.Tube(centre + n * .197f, centre + n * .22f, .342f, .343f, InkBlue, 14);
                b.Tube(centre + n * .21f, centre + n * .227f, .28f, .28f, cream, 12);
                b.Tube(centre + n * .225f, centre + n * .235f, .12f, .12f, graphite, 8);
                var radial = Vector3.Cross(axis, Vector3.up).normalized;
                for (int j = 0; j < 6; j++)
                {
                    var p = centre + n * .232f + Quaternion.AngleAxis(j * 60, n) * radial * .187f;
                    b.Tube(p, p + n * .012f, .056f, .062f, InkBlue, 5);
                }
            }
        }

        void RallyEvent(Shapes b, VergeFrame v, ref Dice r)
        {
            if (encounter.kind == Incident.Banners)
            {
                for (int j = -1; j <= 1; j++)
                    CollapsingArm(VergeAt(j * 3), b, true, j + 1, .061f + (j + 1) * .142f);
                return;
            }
            if (encounter.kind == Incident.Tyres)
            {
                var m = roadside.art;
                v.Box(b, 2.61f, .41f, 0, 2.2f, .96f, 6.45f, Hex(0x1e434b));
                v.Box(b, 2.61f, .85f, 0, 2.26f, .16f, 6.5f, signal);
                v.Box(b, 2.61f, 1.95f, 0, 2.22f, .16f, 6.52f, InkBlue);
                v.Box(b, 2.61f, 2.85f, 0, 2.38f, .25f, 6.63f, teal);
                for (int j = -1; j <= 1; j += 2)
                {
                    v.Box(b, 2.61f, 1.75f, j * 3.17f, 2.23f, 1.83f, .18f, cream);
                    v.Box(b, 2.61f, 1.21f, j * 3.28f, 2.26f, .18f, .06f, signal);
                    v.Box(b, 2.61f, 1.37f, j * 3.28f, 2.26f, .08f, .06f, amber);
                    for (int t = -1; t <= 1; t++)
                        v.Box(
                            b,
                            2.61f + t * .32f,
                            2.07f,
                            j * 3.28f,
                            .22f,
                            .61f,
                            .06f,
                            t == -1 ? signal
                                : t == 0 ? amber
                                : teal,
                            -19
                        );
                }
                Block(v.At(2.61f, 1.48f, 0), new Vector3(2.24f, 2.98f, 6.54f), v.rot);
                for (int j = -4; j <= 4; j++)
                    SpareWheel(b, v.At(2.33f, 2.51f, j * .62f), v.forward, amber);
                for (int j = -1; j <= 1; j++)
                {
                    int start = m.Count;
                    var f = VergeAt(j * 2);
                    var p = f.At(2.18f - f.half + Abs(j) * .67f, .49f, 0);
                    SpareWheel(m, p, f.forward, j == 0 ? signal : cream);
                    roadside.Add(
                        Prop.Spare,
                        start,
                        p,
                        new Vector3(.98f, .98f, .45f),
                        f.rot,
                        v.At(1.92f, 1.41f, j * 2.48f) - p,
                        delay: .059f + (j + 1) * .089f,
                        seconds: encounter.Duration
                    );
                }
                return;
            }
            bool paper = encounter.kind == Incident.Confetti;
            for (int j = -1; j <= 1; j++)
            {
                var f = VergeAt(j * 3);
                Color stripe = j == 0 ? teal : signal;
                f.Box(b, 2.54f, .39f, 0, .59f, 1.41f, 5.86f, InkBlue);
                f.Box(b, 2.19f, .62f, 0, .132f, .86f, 5.58f, stripe);
                for (int i = -1; i <= 1; i++)
                    f.Box(b, 2.107f, .63f, i * .47f, .086f, .49f, .31f, i == 0 ? amber : cream);
                f.Box(b, 1.39f, .17f, 0, .57f, .44f, .56f, graphite);
                var tip = f.At(paper ? .97f : 1.39f, paper ? 1.38f : .89f, 0);
                b.Tube(f.At(1.39f, .29f, 0), tip, paper ? .176f : .083f, paper ? .19f : .11f, InkBlue, 7);
                if (!paper)
                {
                    b.finish = 6;
                    b.Boulder(tip, new Vector3(.145f, .21f, .14f), j == 0 ? Hex(0x27ecb0) : signal);
                    b.finish = 0;
                }
                Block(f.At(2.54f, .39f, 0), new Vector3(.59f, 1.41f, 5.86f), f.rot);
            }
        }
    }
}
