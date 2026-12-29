using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Sector
    {
        int Station => (encounter.at - number * Itinerary.Length) / Itinerary.Stride;
        int Edge => encounter.side > 0 ? 1 : 0;
        static readonly Color amber = Hex(0xffbf39),
            graphite = Hex(0x293340),
            orange = Hex(0xf15f23);

        void DressEncounter(Shapes b)
        {
            var random = new Dice(unchecked(plan.seed + number * 17437));
            if (encounter.Expanded)
            {
                // Let the location, surface and animation be the warning.
                NewEvent(b, ref random);
                return;
            }
            Advisory(Max(0, Station - 15));
            switch (encounter.kind)
            {
                case Incident.Ford:
                    Ford(b, ref random);
                    break;
                case Incident.Timber:
                    FallenFir(b, ref random);
                    break;
                case Incident.Sand:
                case Incident.Squall:
                    DriftBank(b, ref random);
                    break;
                case Incident.Ice:
                    SnowPoles();
                    break;
                case Incident.Whirlwind:
                case Incident.Gust:
                    Streamer(b, Station - 9, Edge);
                    Streamer(b, Station + 7, 1 - Edge);
                    break;
                case Incident.Rockfall:
                    Rockslide(b, ref random);
                    break;
                case Incident.Works:
                    Construction(b);
                    break;
                case Incident.Harvest:
                    Farm(b);
                    break;
            }
        }

        // Two-sided posts in the same graphic language as the corner chevrons.
        void Advisory(int n)
        {
            var b = roadside.art;
            int first = b.Count;
            var q = Quaternion.LookRotation(rows[n].fwd);
            var p = Land(Edge, n, .93f);
            Vector3 P(float x, float y, float z) => p + q * new Vector3(x, y, z);
            void Plate(float x, float y, float z, float w, float h, float len, Color c, float roll = 0) =>
                b.Box(P(x, y, z), new Vector3(w, h, len), c, q * Quaternion.Euler(0, 0, roll));
            Plate(0, 1.05f, 0, .112f, 2.38f, .123f, graphite);
            Plate(0, .35f, 0, .136f, .52f, .14f, cream);
            Plate(0, .54f, 0, .14f, .09f, .15f, signal);
            Plate(0, 2.1f, 0, 1.04f, 1.04f, .086f, InkBlue, 45);
            Plate(0, 2.1f, -.05f, .95f, .95f, .03f, amber, 45);
            void Stroke(float x, float y, float w, float h, float angle = 0) =>
                Plate(x, 2.1f + y, -.076f, w, h, .018f, InkBlue, angle);
            switch (encounter.kind)
            {
                case Incident.Ford:
                    for (int i = -1; i <= 1; i++)
                    for (int k = -1; k <= 1; k += 2)
                        Stroke(k * .145f, i * .145f, .33f, .068f, 20 * k);
                    break;
                case Incident.Ice:
                case Incident.Squall:
                    for (int i = 0; i < 3; i++)
                        Stroke(0, 0, .10f, .78f, i * 60);
                    break;
                case Incident.Gust:
                case Incident.Whirlwind:
                    for (int i = -1; i <= 1; i++)
                        Stroke(i * .035f, i * .151f, .64f - i * .11f, .07f);
                    break;
                case Incident.Rockfall:
                    Stroke(-.146f, .03f, .116f, .61f, -24);
                    Stroke(.025f, .12f, .16f, .16f, 15);
                    Stroke(.21f, -.04f, .143f, .123f, -34);
                    Stroke(.065f, -.215f, .1f, .09f, 22);
                    break;
                case Incident.Timber:
                    Stroke(-.038f, .04f, .12f, .7f, 44);
                    Stroke(.06f, .06f, .32f, .11f, -30);
                    Stroke(-.16f, .17f, .36f, .11f, -33);
                    break;
                default:
                    Stroke(0, .106f, .135f, .46f);
                    Stroke(0, -.254f, .13f, .13f);
                    break;
            }
            Plate(0, 1.162f, -.03f, 1.15f, .326f, .075f, InkBlue);
            for (int k = -1; k <= 1; k++)
                Plate(k * .326f, 1.162f, -.081f, .163f, .285f, .028f, cream, -28 * encounter.side);
            roadside.Add(Prop.Sign, first, p + Vector3.up * 1.1f, new Vector3(.26f, 2.3f, .2f), q);
        }

        void Stake(int tile, int edge, Color flag, float height = 1.38f)
        {
            var b = roadside.art;
            int first = b.Count;
            var p = Land(edge, tile, .53f);
            var q = Quaternion.LookRotation(rows[tile].fwd);
            b.Box(p + Vector3.up * (height * .46f), new Vector3(.1f, height * 1.1f, .10f), cream, q);
            for (int j = 0; j < 3; j++)
                b.Box(p + Vector3.up * (height - .10f - j * .239f), new Vector3(.13f, .121f, .121f), flag, q);
            roadside.Add(Prop.Marker, first, p + Vector3.up * height * .5f, new Vector3(.16f, height, .16f), q);
        }

        void SnowPoles()
        {
            for (int n = -10; n <= 10; n += 5)
            for (int j = 0; j < 2; j++)
                Stake(Station + n, j, Hex(0x247891), 1.71f);
        }

        void Ford(Shapes b, ref Dice r)
        {
            var up = Vector3.up;
            for (int j = 0; j < 2; j++)
            {
                for (int n = -6; n <= 6; n += 6)
                    Stake(Station + n, j, signal);
                for (int i = 0; i < 42; i++)
                {
                    int n = Station + r.N(12) - 6;
                    float dist = r.R(.47f, 3.8f);
                    Vector3 p = Land(j, n, dist) + rows[n].fwd * r.R(-1, 1);
                    float size = r.R(.084f, .34f);
                    b.Boulder(p, new Vector3(size, size * .73f, size * .91f), Hex(0x7d7970) * r.R(.68f, 1.24f), 5);
                    if (dist < 1.42f)
                        continue;
                    for (int k = -1; k <= 1; k++)
                    {
                        var basePos = p + rows[n].fwd * (k * .118f);
                        float h = r.R(.48f, 1.18f);
                        var tip = basePos + up * h + rows[n].side * r.R(-.16f, .16f);
                        b.Tri(basePos - rows[n].side * .091f, tip, basePos + rows[n].side * .091f, Hex(0x8e9c43));
                        if (k == 0)
                            b.Tube(tip - up * .176f, tip, .05f, .038f, Hex(0x8c4d2d), 5);
                    }
                }
            }
        }

        void FallenFir(Shapes standing, ref Dice r)
        {
            var row = rows[Station];
            var up = Vector3.up;
            int sign = encounter.side;
            var bark = Hex(0x633f2c);
            var cut = Hex(0xe4ac67);
            var dark = Hex(0x402f25);
            var root = Land(Edge, Station, 2.52f);
            var pivot = root + up * .48f;
            // A glancing fall along the road gives a full-height crown without
            // closing off the usable lane. Match the tip to the local grade.
            int reach = r.N(2) == 0 ? 2 : 3;
            var end = rows[Station + reach];
            var tip = end.At(sign * 2.14f) + up * .24f;
            var span = tip - pivot;
            var axis = span.normalized;
            var cross = Vector3.Cross(axis, up).normalized;
            var side = Vector3.Cross(axis, cross);
            Vector3 Stem(float t) => pivot + span * t + cross * (.1f * Sin(PI * t));
            Vector3 Around(float angle) => cross * Cos(angle) + side * Sin(angle);
            // Splayed roots and a torn crown of fibres at the fracture.
            standing.Tube(root - up * .53f, pivot, .54f, .337f, bark, 9);
            standing.Tube(pivot - up * .02f, pivot + up * .035f, .312f, .31f, cut, 8);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2 * PI / 9;
                var dir = row.side * Cos(a) + row.fwd * Sin(a);
                var p = pivot + dir * .24f;
                standing.Tube(root + dir * r.R(.55f, 1.14f) - up * .17f, p - up * .13f, .086f, .19f, dark, 5);
                standing.Tube(
                    p - up * .13f,
                    p + up * r.R(.12f, .58f) + dir * .061f,
                    .09f,
                    .012f,
                    i % 2 == 0 ? cut : bark,
                    4
                );
            }
            var b = roadside.art;
            int first = b.Count;
            int fracture = 0;
            for (int k = 0; k < 2; k++)
            {
                float t = k * .25f;
                b.Tube(
                    Stem(t),
                    Stem(t + .25f),
                    .348f - .294f * t,
                    .348f - .294f * (t + .25f),
                    k % 2 == 1 ? bark * .89f : bark,
                    9
                );
            }
            // Long bark seams, snapped lower limbs and the pale heartwood.
            for (int k = 0; k < 8; k++)
            {
                var outwards = Around(k * PI * .25f);
                var splinter = pivot + outwards * .214f;
                b.Tube(
                    splinter - axis * r.R(.12f, .37f),
                    splinter + axis * .15f,
                    .018f,
                    .098f,
                    k % 2 == 0 ? cut : bark,
                    4
                );
                b.Tube(pivot + outwards * .326f, Stem(.43f) + outwards * .208f, .036f, .021f, dark, 4);
                float t = .112f + .049f * k;
                var p = Stem(t);
                var stub = p + outwards * r.R(.38f, .76f) + axis * r.R(.19f, .43f);
                b.Tube(p, stub, .108f, .041f, bark, 5);
                b.Tube(stub, stub + (stub - p).normalized * .03f, .043f, .037f, cut, 5);
            }
            // Individual overhanging boughs, with darker undersides and gaps
            // between tiers. The tips are skinned separately from the stem.
            for (int ring = 0; ring < 5; ring++)
            {
                if (ring == 2)
                {
                    b.Tube(Stem(.5f), Stem(.5f) + axis * .016f, .17f, .17f, cut, 8);
                    fracture = b.Count;
                    b.Tube(Stem(.5f), Stem(.75f), .201f, .128f, bark, 9);
                    b.Tube(Stem(.75f), tip, .128f, .054f, bark * .89f, 8);
                }
                float t = .341f + .132f * ring;
                int count = 9 - ring;
                float length = Min(1.63f, span.magnitude * .248f) * (1 - ring * .142f);
                var green = Color.Lerp(Hex(0x16483d), Hex(0x4c8852), ring * .25f);
                var hub = Stem(t);
                var head = Stem(Min(1.03f, t + .196f));
                for (int k = 0; k < count; k++)
                {
                    float angle = 2 * PI * (k + r.R(-.086f, .086f)) / count + ring * .63f;
                    var radial = Around(angle);
                    float radius = length * r.R(.86f, 1.09f);
                    var point = hub + radial * radius - axis * r.R(.26f, .58f);
                    var left = hub + Around(angle - 3.74f / count) * radius * .73f - axis * .07f;
                    var right = hub + Around(angle + 3.74f / count) * radius * .73f - axis * .07f;
                    var ridge = Vector3.Lerp(head, point, .63f) + axis * .14f;
                    var col = green * r.R(.87f, 1.14f);
                    b.Tube(hub, point + axis * .053f, .069f, .026f, bark, 4, false);
                    b.Tri(left, ridge, head, col);
                    b.Tri(ridge, right, head, col * 1.12f);
                    b.Tri(left, point, ridge, col * .88f);
                    b.Tri(point, right, ridge, col);
                    b.Tri(hub, point, left, col * .62f);
                    b.Tri(hub, right, point, col * .73f);
                    b.Tri(hub, left, head, col * .76f);
                    b.Tri(hub, head, right, col * .69f);
                }
            }
            b.Tube(Stem(.819f), tip + axis * .24f, .46f, .018f, Hex(0x38734e), 7);
            roadside.Add(
                Prop.Timber,
                first,
                (pivot + tip) * .5f,
                new Vector3(.66f, .66f, span.magnitude),
                Quaternion.LookRotation(axis),
                pivot: pivot,
                pose: Quaternion.FromToRotation(axis, up),
                delay: .168f,
                fracture: fracture
            );
        }

        void DriftBank(Shapes b, ref Dice r)
        {
            bool icy = encounter.kind == Incident.Squall;
            if (icy)
                SnowPoles();
            var sand = Hex(icy ? 0xd9edf9 : 0xe9aa5d);
            for (int n = -11; n <= 11; n++)
            {
                var row = rows[Station + n];
                float f = 1 - Abs(n) * .077f;
                Vector3 p = Land(Edge, Station + n, r.R(.05f, 1.6f));
                var q = row.Facing(plan);
                var tint = sand * r.R(.92f, 1.09f);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = p + q * new Vector3(k * encounter.side * .28f, 0, (k - 1) * .52f);
                    b.Boulder(a, new Vector3(.48f + .56f * f, r.R(.23f, .69f) * f, 1.12f), tint, 7);
                }
            }
            if (!icy)
                Streamer(b, Station + 5, 1 - Edge);
        }

        void Streamer(Shapes b, int n, int edge)
        {
            Vector3 p = Land(edge, n, 2.05f);
            var start = p + Vector3.up * 4.22f;
            b.Tube(p - Vector3.up * .11f, start, .07f, .049f, graphite, 6);
            b.Tube(p, p + Vector3.up * .93f, .18f, .102f, signal, 6);
            b.Boulder(start, Vector3.one * .133f, amber);
            Vector3 wind = -encounter.side * rows[n].side;
            int first = b.Count;
            for (int j = 0; j < 7; j++)
            {
                Vector3 A(int k) =>
                    start + wind * (k * .388f) + rows[n].fwd * (k * .063f) - Vector3.up * (.006f * k * k + .36f);
                b.Tube(A(j), A(j + 1), .344f - j * .03f, .314f - j * .03f, j % 2 == 0 ? signal : cream, 8, false);
            }
            b.Fabric(first, start, wind);
        }

        // Connect the exposed beds to the actual bank, including on tight bends where
        // the distant terrain fans out into world space. Keep the stone field out of
        // the lane and below the first airborne arc. It shares the sector's draw.
        void Talus(Shapes b)
        {
            var r = new Dice(unchecked(plan.seed + number * 3587 + 971));
            var up = Vector3.up;
            var shale = Hex(0x706363);
            Vector3 foot = default,
                fan = default,
                bed = default,
                vein = default,
                face = default,
                cap = default;
            for (int j = -9; j <= 9; j++)
            {
                int n = Station + j;
                float taper = Clamp01((9 - Abs(j)) * .48f);
                var a = Land(Edge, n, r.R(1.02f, 1.65f)) - up * .09f;
                var m = Land(Edge, n, r.R(2.35f, 2.71f)) + up * (taper * r.R(.36f, .56f) - .16f);
                var h = Land(Edge, n, r.R(3.21f, 3.91f)) + up * (taper * r.R(.78f, 1.38f) - .29f);
                var seam = h + up * r.R(.075f, .21f) + rows[n].side * r.R(.05f, .24f);
                var high = Land(Edge, n, r.R(4.85f, 5.85f)) + up * (taper * r.R(1.36f, 2.41f) - .42f);
                var back = Land(Edge, n, 8.5f) - up * .9f;
                var tone = shale * r.R(.91f, 1.19f);
                if (j > -9)
                {
                    b.Tri(foot, a, m, tone * 1.11f);
                    b.Tri(foot, m, fan, tone);
                    b.Tri(fan, m, bed, tone * .83f);
                    b.Tri(bed, m, h, tone * .97f);
                    b.Quad(bed, h, seam, vein, Color.Lerp(tone, cream, .14f));
                    b.Tri(vein, seam, high, tone * .94f);
                    b.Tri(vein, high, face, tone * .81f);
                    b.Quad(face, high, back, cap, tone * 1.07f);
                }
                if (taper > .5f)
                {
                    // Anchor each fragment to one of the fan triangles. Even on
                    // a steep grade the small chips must stay against the slope.
                    int count = 2 + r.N(4);
                    for (int k = 0; k < count; k++)
                    {
                        float size = k == 0 ? r.R(.26f, .55f) : r.R(.08f, .28f);
                        var p = Vector3.Lerp(foot, m, r.R(.2f, .84f));
                        p = Vector3.Lerp(p, (k & 1) == 0 ? a : fan, r.R(.02f, .61f));
                        b.Boulder(
                            p,
                            new Vector3(1, .82f, 1.32f) * size,
                            tone * r.R(.83f, 1.25f),
                            5,
                            r.R(-.44f, .45f)
                        );
                    }
                }
                foot = a;
                fan = m;
                bed = h;
                vein = seam;
                face = high;
                cap = back;
            }
        }

        void Rockslide(Shapes b, ref Dice r)
        {
            Talus(b);
            var beds = new Dice(unchecked(plan.seed + number * 4937 + 7723));
            for (int j = -7; j <= 7; j++)
            {
                int n = Station + j;
                var row = rows[n];
                float height = Land(Edge, n, 5.1f).y - row.At(row.half).y;
                float rise = Clamp(height + r.R(1.7f, 3.8f), 3.2f, 6.85f);
                bool moving = j is -6 or -4 or -3 or 0 or 1 or 3 or 6;
                var tint = Hex(0x74645c) * r.R(.83f, 1.19f);
                if (!moving)
                {
                    var p = Land(Edge, n, 5.91f) - Vector3.up * .37f;
                    var sizeOfBed = new Vector3(beds.R(1.69f, 2.24f), r.R(1.74f, 3.46f), beds.R(1.72f, 2.49f));
                    Botany.Stone(b, p, sizeOfBed, tint, false, false, ref beds);
                    continue;
                }
                var lip = RockCut.Ledge(b, row, 1, r.R(4.12f, 4.96f), rise, 1.83f, tint, ref r);
                float size = j is -4 or 1 ? r.R(.71f, .88f) : r.R(.31f, .57f);
                float lane = Max(1.86f + size, row.half - (j is 0 or -4 ? r.R(1.69f, 2.27f) : r.R(.19f, 1.24f)));
                var ground = row.At(lane) + row.fwd * r.R(-.45f, .45f);
                // The fracture advances along the face. The first spalls
                // clear the shoulder before the larger blocks let go.
                float wait = .022f + .22f * InverseLerp(-6, 6, j) + r.R(0, .049f);
                RockCut.Block(
                    roadside,
                    row.Facing(plan),
                    ground,
                    lip,
                    size,
                    wait,
                    Hex(0x987b62) * r.R(.84f, 1.11f),
                    ref r
                );
            }
        }
    }
}
