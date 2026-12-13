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
            var pivot = Land(Edge, Station, 1.7f) + up * .14f;
            // Keep the entire inner 3.6 m corridor clear, even on Extreme.
            var tip = row.At(sign * 1.94f) + up * .24f + row.fwd * .31f;
            var axis = (tip - pivot).normalized;
            var b = roadside.art;
            int first = b.Count;
            var bark = Hex(0x6a4930);
            var cut = Hex(0xe4ae6c);
            standing.Tube(pivot - up * .58f, pivot + up * .15f, .43f, .34f, bark, 9);
            standing.Tube(pivot + up * .15f, pivot + up * .19f, .29f, .28f, cut, 8);
            b.Tube(pivot, tip, .345f, .155f, bark, 9);
            b.Tube(tip, tip + axis * .041f, .139f, .126f, cut);
            b.Tube(tip + axis * .045f, tip + axis * .048f, .087f, .08f, Hex(0xb27947));
            for (int k = 0; k < 5; k++)
            {
                var joint = Vector3.Lerp(pivot, tip, k < 3 ? .13f + k * .067f : .89f + (k - 3) * .07f);
                var branch = joint + row.fwd * ((k % 2 == 0 ? 1 : -1) * r.R(.32f, .56f)) + up * r.R(.27f, .61f);
                b.Tube(joint, branch, .116f, .065f, bark, 5);
                b.Tube(branch, branch + (branch - joint).normalized * .024f, .063f, .051f, cut, 5);
            }
            // Layer the same toothed silhouette as the standing pines. The crown
            // and trunk fall together, leaving a broken stump on the bank.
            var along = Vector3.ProjectOnPlane(row.fwd, axis).normalized;
            var across = Vector3.Cross(axis, along);
            for (int layer = 0; layer < 3; layer++)
            {
                var collar = Vector3.Lerp(pivot, tip, .31f + layer * .164f);
                var peak = Vector3.Lerp(pivot, tip, .62f + layer * .167f);
                var green = Color.Lerp(Hex(0x174e43), Hex(0x548859), layer * .5f);
                float radius = 1.16f - layer * .227f;
                Vector3 firstTip = default,
                    prev = default;
                for (int i = 0; i <= 14; i++)
                {
                    bool tooth = i % 2 == 0;
                    float angle = 2 * PI * i / 14 + layer * .65f;
                    var ring = along * Cos(angle) + across * Sin(angle);
                    var p =
                        i == 14
                            ? firstTip
                            : collar
                                + radius
                                    * (
                                        ring * r.R(.92f, 1.08f) * (tooth ? 1 : .7f) + axis * (tooth ? -.11f : .17f)
                                    );
                    if (i == 0)
                        firstTip = p;
                    else
                    {
                        b.Tri(prev, p, peak, green * (tooth ? .91f : 1.04f));
                        b.Tri(collar, p, prev, green * .68f);
                    }
                    prev = p;
                }
            }
            var facing = Quaternion.LookRotation(axis);
            roadside.Add(
                Prop.Timber,
                first,
                (pivot + tip) * .5f,
                new Vector3(.64f, .65f, (tip - pivot).magnitude),
                facing,
                pivot: pivot,
                pose: Quaternion.FromToRotation(axis, up),
                delay: .13f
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

        void Rockslide(Shapes b, ref Dice r)
        {
            for (int j = -7; j <= 7; j++)
            {
                int n = Station + j;
                var row = rows[n];
                float h = r.R(1.6f, 3.61f);
                b.Boulder(Land(Edge, n, 6), new Vector3(3.2f, h, h * 1.2f), Hex(0x766663) * r.R(.83f, 1.14f), 6);
                // Several different-sized tumbles from two veins of the cut.
                // Keep the crossing line beside the centre completely open.
                if (j != -6 && j != -4 && j != -3 && j != 0 && j != 1 && j != 3 && j != 6)
                    continue;
                float size = (j == -4 || j == 1) ? r.R(.52f, .74f) : r.R(.21f, .44f);
                float lane = Max(
                    1.81f + size,
                    row.half - (j == 0 || j == -4 ? r.R(1.69f, 2.26f) : r.R(-.11f, 1.08f))
                );
                var centre = row.At(lane) + Vector3.up * (size * .61f) + row.fwd * r.R(-.48f, .48f);
                var loose = roadside.art;
                int first = loose.Count;
                Botany.Stone(
                    loose,
                    centre,
                    new Vector3(size, size * .88f, size),
                    Hex(0x927966) * r.R(.75f, 1.17f),
                    false,
                    false,
                    ref r
                );
                roadside.Add(
                    Prop.Scree,
                    first,
                    centre,
                    Vector3.one * size * 1.62f,
                    Quaternion.LookRotation(row.fwd),
                    Land(Edge, n, 5) + Vector3.up * r.R(2.5f, 4.7f) - centre,
                    delay: r.R(.08f, .48f)
                );
            }
        }
    }
}
