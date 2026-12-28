using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        readonly Rig[] birds = new Rig[9],
            aerostats = new Rig[5],
            wings = new Rig[3];

        void BuildWildlife()
        {
            for (int i = 0; i < birds.Length; i++)
                birds[i] = Bird(i % 3 == 1);
            for (int i = 0; i < aerostats.Length; i++)
                aerostats[i] = Envelope(
                    i switch
                    {
                        0 => Red,
                        1 => Ocean,
                        2 => Gold,
                        3 => Hex(0xec7241),
                        _ => teal,
                    },
                    i switch
                    {
                        0 => Gold,
                        1 => Aqua,
                        2 => Red,
                        3 => cream,
                        _ => Gold,
                    },
                    i
                );
            for (int i = 0; i < 3; i++)
                wings[i] = Canopy(
                    i == 0 ? Red
                        : i == 1 ? Ocean
                        : Gold,
                    i == 0 ? Gold
                        : i == 1 ? Aqua
                        : Carbon
                );
        }

        Rig Bird(bool pale)
        {
            Color back = pale ? Hex(0x736356) : InkBlue;
            b.Tube(new(0, 0, -.46f), new(0, .05f, .24f), .058f, .138f, back, 5);
            b.Tube(new(0, .05f, .24f), new(0, .113f, .46f), .138f, .054f, pale ? cream : Carbon, 5);
            b.Tube(new(0, .113f, .46f), new(0, .13f, .61f), .058f, .005f, Gold, 4);
            b.Quad(
                new(-.05f, .06f, -.2f),
                new(-.26f, .11f, -.75f),
                new(.26f, .11f, -.75f),
                new(.05f, .06f, -.2f),
                back
            );
            var bird = Actor("Valley swift", false);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Quad(
                    new(0, 0, .26f),
                    new(.51f * s, .07f, .32f),
                    new(.55f * s, .08f, -.24f),
                    new(0, 0, -.23f),
                    back
                );
                b.Quad(
                    new(.51f * s, .07f, .32f),
                    new(.87f * s, .05f, .232f),
                    new(1.37f * s, -.113f, -.32f),
                    new(.55f * s, .08f, -.24f),
                    back
                );
                for (int l = 0; l < 3; l++)
                    b.Tri(
                        new(.59f * s, .077f, -.22f),
                        new(.85f * s, .04f, .05f),
                        new((1.21f - l * .14f) * s, -.12f, -.427f),
                        pale ? cream : Carbon
                    );
                var part = Part("Pinions", bird.body, false);
                if (s == -1)
                    bird.spin = part;
                else
                    bird.tail = part;
            }
            return bird;
        }

        // On hairpins the verge behind the anchor can be much higher than
        // the road at the anchor. Survey the whole run-up once per flock
        // and give all nine birds the same continuous clearance correction.
        float FlockLift(Knot row, int sign)
        {
            if (game.race != null)
                return 0;
            var lead = birds[0];
            if (lead.station != row.s)
            {
                lead.station = row.s;
                float high = 0;
                var heading = Quaternion.LookRotation(new(row.fwd.x, 0, row.fwd.z));
                for (int i = -30; i <= 8; i += 2)
                {
                    var p = row.p + row.fwd * i - row.side * (sign * (row.half + 1.17f));
                    // Overlap adjacent samples so a narrow trunk cannot fall
                    // between the probes. The sweep also covers both wingtips.
                    if (
                        !Physics.BoxCast(
                            p + up * 60,
                            new(1.86f, .05f, 1.08f),
                            Vector3.down,
                            out var hit,
                            heading,
                            82,
                            Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore
                        )
                    )
                        continue;
                    float surface = p.y + 60 - hit.distance;
                    float lowest = p.y + 2.64f + Max(0, -6.28f - i) * (1.47f / 8);
                    high = Max(high, surface + 1.24f - lowest);
                }
                lead.clearance[0] = high;
            }
            return lead.clearance[0];
        }

        void Birds(Knot row, float t, int sign, bool circling)
        {
            float lift = circling ? 0 : FlockLift(row, sign);
            int length =
                circling ? 3
                : detail == 0 ? 5
                : birds.Length;
            for (int i = 0; i < length; i++)
            {
                var bird = birds[i];
                float phase = i * 2.39f;
                Vector3 p,
                    v;
                float roll,
                    beat;
                if (circling)
                {
                    float a = phase + t * (.4f + i * .025f);
                    p =
                        row.p
                        + up * (33 + i * 3 + 2 * Sin(2 * a))
                        + row.side * (sign * 20 * Cos(a))
                        + row.fwd * (23 * Sin(a) + i * 5);
                    ClearOrbit(bird, row, row.p + row.fwd * (i * 5), 33 + i * 3, 23, ref p);
                    v = row.fwd * Cos(a) - row.side * (sign * Sin(a));
                    roll = sign * (21 + 6 * Sin(a));
                    beat = 14 + Max(0, Sin(1.7f * t + phase) - .61f) * 63 * Sin(14 * t);
                    bird.body.localScale = Vector3.one * 1.35f;
                }
                else
                {
                    // Start low above the verge, then break from cover in
                    // staggered pairs. Crossing the road happens well overhead.
                    float approach = t + 1.07f - i * .061f;
                    float launch = Max(0, approach);
                    float radius = Min(launch, 1.56f);
                    float accel = radius * radius * .32f + Max(0, launch - 1.56f);
                    float x = sign * (-(row.half + .5f + i * .17f) + accel * (8.9f + Sin(phase)));
                    float z = (i - 4) * 1.57f + 6.6f * accel + Min(0, approach) * 8;
                    float h =
                        3.42f
                        + lift
                        + Max(0, -approach) * 1.47f
                        + Sin(phase) * .36f
                        + 8.6f * launch
                        + .39f * Sin(phase + t * 4);
                    p = row.p + row.side * x + row.fwd * z + up * h;
                    v = Vector3.Lerp(
                        row.fwd * 8,
                        row.side * (sign * (8.9f + Sin(phase)))
                            + row.fwd * 6.6f
                            + up * (8.6f + 1.56f * Cos(phase + t * 4)),
                        Clamp01((approach + .27f) * 2)
                    );
                    roll = sign * 14 * Cos(t * 4 + phase);
                    beat = 7 + (launch > 0 ? 41 : 12) * Sin(t * (21 + i * .25f) + phase);
                    bird.body.localScale = Vector3.one * (.68f + .051f * (i % 4));
                }
                bird.Pose(p, Quaternion.LookRotation(v) * Quaternion.AngleAxis(roll, forward));
                bird.spin.localRotation = Quaternion.AngleAxis(-beat, forward);
                bird.tail.localRotation = Quaternion.AngleAxis(beat, forward);
            }
        }

        // Curved cell seams, risers, harness and a pilot underneath. The
        // silhouette reads from below where a flat sail would disappear.
        Rig Canopy(Color main, Color trim)
        {
            Vector3 Arc(float x, float z, float pad = 0)
            {
                float v = x * x;
                return new Vector3(x * 7.9f, 8.75f - 3.68f * v + pad, z * (1 - .39f * v) - v * 1.76f);
            }
            for (int i = 0; i < 18; i++)
            {
                float x = (i - 9) / 9f,
                    u = (i - 8) / 9f;
                var band =
                    i < 2 || i > 15 ? Carbon
                    : i == 2 || i == 15 ? cream
                    : i < 5 || i > 12 ? trim
                    : main;
                Color tone = band * (i % 2 == 0 ? 1 : .94f);
                b.Quad(Arc(x, 1.95f), Arc(u, 1.95f), Arc(u, .6f, .46f), Arc(x, .6f, .46f), tone);
                b.Quad(Arc(x, .6f, .46f), Arc(u, .6f, .46f), Arc(u, -1.92f), Arc(x, -1.92f), tone);
                b.Quad(Arc(x, -1.92f), Arc(u, -1.92f), Arc(u, .95f, -.21f), Arc(x, .95f, -.21f), tone);
                b.Quad(
                    Arc(x, .95f, -.21f),
                    Arc(u, .95f, -.21f),
                    Arc(u, 1.95f),
                    Arc(x, 1.95f),
                    i % 3 == 1 ? cream : trim
                );
                if (i % 2 == 0)
                {
                    float side = x < 0 ? -1 : 1;
                    b.Tube(new Vector3(side * .31f, .91f, 0), Arc(x, .6f), .022f, .01f, Carbon, 3, false);
                    b.Tube(new Vector3(side * .31f, .91f, 0), Arc(x, -1.23f), .018f, .012f, Carbon, 3, false);
                }
            }
            b.Box(new(0, .49f, 0), new(.67f, .99f, .69f), main, Quaternion.Euler(-14, 0, 0));
            b.Boulder(new(0, 1.17f, -.12f), new(.3f, .33f, .336f), cream);
            b.Box(new(0, 1.164f, .122f), new(.48f, .226f, .22f), Glass);
            for (int k = -1; k <= 1; k += 2)
            {
                b.Tube(new(k * .173f, .17f, 0), new(k * .21f, -.16f, 1.07f), .165f, .153f, Carbon, 5);
                b.Tube(new(k * .21f, .714f, 0), new(k * .72f, 1.35f, .2f), .13f, .092f, Carbon, 5);
            }
            return Actor("Canopy pilot", false);
        }

        void Gliders(Knot row, float t, int sign)
        {
            for (int i = 0; i < (detail == 0 ? 2 : 3); i++)
            {
                float u = t - 2.6f * i;
                float a = u * .24f;
                var flight = new AirPath(
                    row.p + row.fwd * (20 * i) + up * (17 + 3 * i),
                    row.side * (sign * 9.15f) + row.fwd * 5,
                    .51f,
                    row.side * (sign * 3),
                    .24f
                );
                var p = flight.Position(u) + up * (2.6f * Sin(.68f * u));
                var v = flight.Speed(u);
                ClearTerrain(wings[i], row.s, flight, u, .45f, 7, 12, ref p, ref v);
                var q = Quaternion.LookRotation(row.side * sign + row.fwd * (.61f + .3f * Sin(a)));
                wings[i].Pose(p, q * Quaternion.Euler(-6 + 4 * Cos(a), 0, sign * 23 * Sin(.78f * u + 1)));
            }
        }

        Rig Envelope(Color main, Color band, int pattern)
        {
            // Alternating gores and a stepped chevron stripe. The mouth
            // stays open above the wicker basket and the pulsing burner.
            float[] heights = { 3.1f, 5.4f, 10, 14, 16.3f, 18.3f, 21.5f, 23.48f, 24.27f };
            float[] widths = { 1.21f, 3.54f, 7, 8.51f, 8.66f, 8.18f, 6.12f, 3.07f, .05f };
            const int strips = 20;
            Vector3 Skin(int i, int h)
            {
                float a = i * (PI * 2 / strips);
                float rise = h > 2 && h < 6 && i % 4 == 0 ? 1.06f : 0;
                return new Vector3(widths[h] * Cos(a), heights[h] + rise, widths[h] * Sin(a));
            }
            for (int i = 0; i < strips; i++)
            {
                for (int h = 0; h < heights.Length - 1; h++)
                {
                    bool alt = (i / 2) % 2 == 0;
                    var paint = h switch
                    {
                        0 or 7 => band,
                        1 or 6 => alt ? main : band,
                        3 => pattern % 2 == 0 ? cream : band,
                        4 => pattern % 2 == 0 ? band : cream,
                        _ => alt ? main : Color.Lerp(main, pattern % 2 == 0 ? band : cream, .29f),
                    };
                    b.Quad(
                        Skin(i, h),
                        Skin(i, h + 1),
                        Skin(i + 1, h + 1),
                        Skin(i + 1, h),
                        paint * (i % 2 == 1 ? .937f : 1)
                    );
                }
                if (i % 5 == 0)
                    b.Tube(Skin(i, 0) * .32f, Skin(i, 0), .044f, .054f, Carbon, 4, false);
            }
            b.Box(new(0, .61f, 0), new(1.47f, 1.18f, 1.41f), Hex(0x9c5e33));
            b.Box(new(0, 1.19f, 0), new(1.58f, .26f, 1.47f), InkBlue);
            b.Box(new(0, 1.58f, 0), new(.48f, .64f, .48f), cream);
            b.Tube(up * 1.95f, up * 2.35f, .48f, .41f, Carbon, 7);
            var balloon = Actor("Festival balloon", false);
            b.finish = 6;
            b.Tube(Vector3.zero, up * 1.94f, .307f, .67f, Gold, 8);
            b.Tube(up * .54f, up * 1.34f, .45f, .681f, cream, 6);
            balloon.spin = Part("Burner", balloon.body, false);
            balloon.spin.localPosition = up * 2.35f;
            return balloon;
        }

        void Balloons(Knot row, float t, bool fleet)
        {
            int count = fleet ? (detail == 0 ? 3 : 5) : (detail == 0 ? 2 : 3);
            for (int i = 0; i < count; i++)
            {
                var balloon = aerostats[i];
                float a = t * .096f + i * 1.95f;
                var center =
                    row.p + row.side * ((i % 2 == 0 ? -1 : 1) * (23 + i * 17f)) + row.fwd * (22f + i * 27);
                float altitude = 17 + i * 6.7f;
                var p =
                    center
                    + row.side * (20 * Sin(a))
                    + row.fwd * (13 * Cos(a * .91f))
                    + up * (altitude + 5 * Sin(1.6f * a));
                ClearOrbit(balloon, row, center, altitude, 13, ref p);
                var q = Quaternion.Euler(2 * Cos(a), 12 * t + 67 * i, 2 * Sin(a));
                balloon.Pose(p, q);
                float flame = Max(.018f, Sin(1.4f * t + i * 3.4f)) * (.84f + .17f * Sin(t * 21.6f));
                balloon.spin.localScale = new Vector3(1, flame, 1);
            }
        }
    }
}
