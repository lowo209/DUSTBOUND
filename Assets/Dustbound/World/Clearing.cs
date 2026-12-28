using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    internal enum Activity
    {
        Harvest,
        Timber,
        Oilfield,
        Tramway,
        Snowplow,
        Airfield,
        SaltFlats,
        Radar,
        Yacht,
        Festival,
        Rail,
        Orchard,
        Elevator,
        Irrigation,
        Mill,
        Shunter,
        Deer,
        Watermill,
        Cascade,
        Lookout,
        HighLead,
        Sawmill,
        WindPump,
        Quarry,
        Dust,
        Baja,
        Funicular,
        Launch,
        WindFarm,
        Derrick,
        Climbers,
        Floes,
        SnowGuns,
        Chairlift,
        Avalanche,
        Fair,
        Motocross,
        Broadcast,
        Airship,
        Aerobatics,
        Whitewater,
        OreCable,
        BridgeWork,
        SkiJump,
    }

    public sealed partial class StageCard
    {
        // The uphill tower is closer to the road to clear the steepest
        // generated escarpment. Both the cables and cabins use this span.
        internal static Vector3 Cable(float t) => new(-13 + 40 * t, 24 + 11 * t - 7.6f * (1 - t * t), 0);

        // Use the named route's identity. A shuffled career can swap the
        // locations of the two branches while retaining their stage names.
        static readonly Activity[,] Towns =
        {
            {
                Activity.Harvest,
                Activity.Orchard,
                Activity.Elevator,
                Activity.Irrigation,
                Activity.Mill,
                Activity.Shunter,
            },
            {
                Activity.Deer,
                Activity.Timber,
                Activity.Watermill,
                Activity.Cascade,
                Activity.Lookout,
                Activity.HighLead,
            },
            {
                Activity.WindPump,
                Activity.SaltFlats,
                Activity.Quarry,
                Activity.Dust,
                Activity.Oilfield,
                Activity.Baja,
            },
            {
                Activity.Funicular,
                Activity.Launch,
                Activity.WindFarm,
                Activity.Derrick,
                Activity.Tramway,
                Activity.Climbers,
            },
            {
                Activity.Snowplow,
                Activity.Floes,
                Activity.SnowGuns,
                Activity.Yacht,
                Activity.Chairlift,
                Activity.Avalanche,
            },
            {
                Activity.Festival,
                Activity.Fair,
                Activity.Motocross,
                Activity.Broadcast,
                Activity.Airship,
                Activity.Aerobatics,
            },
        };
        static readonly Activity[,] Detours =
        {
            { Activity.Airfield, Activity.Airfield, Activity.Airfield },
            { Activity.Timber, Activity.Sawmill, Activity.HighLead },
            { Activity.WindPump, Activity.SaltFlats, Activity.Baja },
            { Activity.Radar, Activity.Lookout, Activity.WindFarm },
            { Activity.Yacht, Activity.Chairlift, Activity.SnowGuns },
            { Activity.Festival, Activity.Fair, Activity.Aerobatics },
        };

        // Clue gates stay on the right. Machinery and its foundation share
        // the wider left-hand shoulder, clear of the normal run-off.
        internal Activity Clearing(int gate = 0)
        {
            if (Boss)
                return Jump(gate).theme switch
                {
                    0 => Activity.Rail,
                    1 => Activity.Whitewater,
                    2 => Activity.OreCable,
                    3 => Activity.BridgeWork,
                    _ => Activity.SkiJump,
                };
            return Secret ? Detours[region, gate] : Towns[region, layout];
        }
    }

    public sealed partial class Sector
    {
        // Decorations and moving parts share a surveyed datum. The paved
        // surface and the normal run-off of the road are unchanged.
        void ClearingArt(Shapes b, Vector3 station)
        {
            var c = plan.card;
            var kind = c.Clearing(stamp);
            Vector3 p = station + new Vector3(-23, -.42f, 0);
            var up = Vector3.up;
            Color steel = Hex(0x63767b),
                window = Hex(0x174058),
                timber = Hex(0x75472e);
            Vector3 V(float x, float y, float z) => p + new Vector3(x, y, z);
            void Box(float x, float y, float z, float w, float h, float l, Color color, float roll = 0) =>
                b.Box(V(x, y, z), new(w, h, l), color, Quaternion.Euler(0, 0, roll));

            switch (kind)
            {
                case Activity.Harvest:
                    // Cut rows, standing grain, banded straw bales.
                    Box(-3, 0, 0, 26, .1f, 59, Hex(0xc3963e));
                    for (int i = 0; i < 11; i++)
                    {
                        Box(9.58f - i * 2.39f, .05f, 0, .24f, .071f, 59, Hex(0xffcd6b));
                        Box(-4.3f + i * .79f, .43f, 0, .72f, .91f, 28, i % 2 == 0 ? Hex(0xefb42e) : Hex(0xebc955));
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        float z = i * 11 - 23;
                        b.Tube(V(-18, .98f, z), V(-16, .98f, z), 1.02f, 1.02f, Hex(0xe4aa22), 12);
                        b.Tube(V(-15.98f, .98f, z), V(-15.96f, .98f, z), .75f, .75f, Brass, 12);
                        for (int j = 0; j < 2; j++)
                            b.Tube(
                                V(-17.71f + j * 1.35f, .98f, z),
                                V(-17.61f + j * 1.35f, .98f, z),
                                1.055f,
                                1.055f,
                                cream,
                                12,
                                false
                            );
                    }
                    break;
                case Activity.Timber:
                    Box(-1, 0, 0, 21, .14f, 41, Hex(0x956549));
                    for (int k = -1; k <= 1; k += 2)
                    {
                        for (int j = 0; j < 3; j++)
                        for (int n = 0; n < 5 - j; n++)
                        {
                            float y = .51f + j * .79f,
                                z = k * 12 + n + .5f * j - 2;
                            b.Tube(V(-6, y, z), V(4, y, z), .48f, .48f, timber, 8);
                            b.Tube(V(4, y, z), V(4.034f, y, z), .41f, .41f, Hex(0xfac37c), 8);
                        }
                        Box(6, 1, 16 * k, .18f, 2.1f, .18f, InkBlue);
                        Box(6, 1.37f, 16 * k, .22f, .45f, .22f, Brass);
                    }
                    for (int k = -1; k <= 1; k += 2)
                        b.Tube(V(-2.39f, 1.04f, k * 1.22f), V(2.39f, 1.04f, k * 1.22f), .95f, .95f, InkBlue, 10);
                    Box(0, 1.25f, 0, 6.21f, 1.32f, 3.98f, InkBlue);
                    Box(0, 1.99f, 0, 5.92f, .23f, 4.07f, Brass);
                    b.Tube(V(0, 2, 0), V(0, 2.53f, 0), 1.61f, 1.61f, steel, 12);
                    break;
                case Activity.Oilfield:
                    Box(0, 0, 0, 14, .32f, 21, Hex(0xa87251));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int n = -1; n <= 1; n += 2)
                            b.Tube(V(n * 2.2f, .13f, s * 4.29f), V(n * 1.38f, 8.48f, 0), .26f, .26f, Marine, 6);
                        Box(s * 1.78f, 4, 0, .41f, .41f, 4.63f, Marine);
                        var tank = V(-7, 0, 14 * s);
                        b.Tube(tank, tank + up * 6, 3.7f, 3.7f, cream, 14);
                        b.Tube(tank + up * 4.6f, tank + up * 5.26f, 3.74f, 3.74f, signal, 14);
                        b.Tube(tank + up * 6, tank + up * 6.79f, 3.77f, .56f, steel, 14);
                    }
                    Box(0, 8.2f, 0, 4, .83f, 1.84f, signal);
                    b.Tube(V(0, .15f, -6.84f), V(0, 3.76f, -6.84f), .56f, .385f, steel, 8);
                    Box(0, 1.99f, 5.57f, 3.54f, 3.75f, 3.15f, Marine);
                    break;
                case Activity.Tramway:
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var mount = station + StageCard.Cable(k);
                        b.Tube(mount - up * 54, mount, 2, 1.1f, steel, 7);
                        b.Box(mount, new(3.43f, .98f, 10.84f), signal);
                        for (int i = 0; i < 3; i++)
                            b.Tube(mount - up * (2 + 3 * i), mount - up * (3 + 3 * i), 1.29f, 1.33f, cream, 7);
                        var line = station + Vector3.forward * (4 * k);
                        var prev = line + StageCard.Cable(-1);
                        for (int j = 1; j <= 24; j++)
                        {
                            var next = line + StageCard.Cable(j / 12f - 1);
                            b.Tube(prev, next, .094f, .094f, InkBlue, 5, false);
                            prev = next;
                        }
                    }
                    break;
                case Activity.Snowplow:
                    Box(-1, 0, 0, 24, .11f, 58, Hex(0xdeeff9));
                    for (int j = 0; j < 7; j++)
                    {
                        Box(-16, 1.86f, -24 + 8 * j, .16f, 3.76f, .19f, InkBlue);
                        Box(-16, 3.48f, -24 + 8 * j, .26f, .75f, .28f, signal);
                    }
                    Box(-16, 1.84f, 0, .11f, 2.9f, 48, Hex(0xe7763f));
                    for (int j = 0; j < 7; j++)
                        Box(-1, .069f, j - 3, 10, .06f, .25f, Hex(0x9ec2d6));
                    break;
                case Activity.Airfield:
                    Airfield(b, station);
                    break;
                case Activity.Festival:
                    for (int n = 0; n < 4; n++)
                    {
                        float z = -17 + n * 10;
                        Box(-1, 2.09f, z, 6, 4.3f, 8, n % 2 == 0 ? Marine : cream);
                        Box(-1, 4.72f, z, 6.9f, 1.13f, 8.71f, n % 2 == 0 ? Brass : signal);
                        Box(2.08f, 2.77f, z, .3f, 1.76f, 7, window);
                        for (int j = -1; j <= 1; j++)
                            Box(2.25f, 2.77f, z + j * 2, .09f, 1.84f, .12f, cream);
                    }
                    break;
            }
        }

        void Airfield(Shapes b, Vector3 station)
        {
            var p = station + new Vector3(-19.5f, -.42f, 0);
            void BlockAt(float x, float y, float z, float w, float h, float l, Color color, float roll = 0) =>
                b.Box(p + new Vector3(x, y, z), new(w, h, l), color, Quaternion.Euler(0, 0, roll));

            Color tar = Hex(0x474758),
                corrugated = Hex(0xc0caca),
                glazed = Hex(0x1d5262);
            // The first location is the departure runway. The second is
            // the fuel apron. The finale crosses the grandstand flight line.
            if (stamp == 1)
            {
                BlockAt(-4, .047f, 0, 20, .14f, 49, tar);
                for (int n = -4; n <= 4; n++)
                    BlockAt(1, .131f, n * 5, .22f, .04f, 3.54f, Brass);
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = s * 12;
                    var tank = p + new Vector3(43, 2.52f, z);
                    b.Tube(
                        tank - Vector3.forward * 3.79f,
                        tank + Vector3.forward * 3.79f,
                        2.34f,
                        2.34f,
                        cream,
                        12
                    );
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var ring = tank + Vector3.forward * (i * 2.51f);
                        b.Tube(
                            ring - Vector3.forward * .2f,
                            ring + Vector3.forward * .2f,
                            2.38f,
                            2.38f,
                            signal,
                            12,
                            false
                        );
                        BlockAt(43, .41f, z + i * 2.51f, 5, .9f, .93f, Marine);
                    }
                }
                // Refuelling truck, with a hose reel on the road-facing side.
                BlockAt(-4, 1.24f, -7, 3.24f, .62f, 10.37f, InkBlue);
                BlockAt(-4, 2.31f, -10.65f, 3.12f, 2.47f, 3.25f, Brass);
                BlockAt(-4, 3.06f, -10.85f, 3.21f, .98f, 3.04f, glazed);
                BlockAt(-4, 3.64f, -10.67f, 3.36f, .25f, 3.44f, cream);
                var trailer = p + new Vector3(-4, 2.55f, -5.43f);
                b.Tube(
                    trailer - Vector3.forward * 3.13f,
                    trailer + Vector3.forward * 3.13f,
                    1.44f,
                    1.44f,
                    corrugated,
                    10
                );
                BlockAt(-2.51f, 2.28f, -5.43f, .167f, .42f, 6.1f, signal);
                for (int j = 0; j < 3; j++)
                {
                    var hub = p + new Vector3(-4, .86f, j == 0 ? -10.89f : -3.36f - (j - 1) * 1.77f);
                    b.Tube(hub - Vector3.right * 1.78f, hub + Vector3.right * 1.78f, .748f, .748f, InkBlue, 10);
                    b.Tube(hub - Vector3.right * 1.84f, hub + Vector3.right * 1.84f, .41f, .41f, corrugated, 8);
                }
            }
            else
            {
                BlockAt(0, .044f, 0, 18.3f, .25f, 75, tar);
                for (int k = -3; k <= 3; k++)
                    BlockAt(0, .19f, k * 6, .29f, .04f, 3.54f, cream);
                for (int side = -1; side <= 1; side += 2)
                {
                    BlockAt(side * 8.15f, .19f, 0, .2f, .04f, 74, cream);
                    for (int n = -4; n <= 4; n++)
                    {
                        if (n != 0)
                            BlockAt(n * 1.39f, .19f, side * 33, .75f, .04f, 5.6f, cream);
                        BlockAt(8.97f * side, .362f, n * 8.66f, .32f, .39f, .31f, Marine);
                        b.finish = 6;
                        BlockAt(
                            8.97f * side,
                            .63f,
                            n * 8.66f,
                            .39f,
                            .21f,
                            .4f,
                            n == -4 ? Aqua
                                : n == 4 ? signal
                                : cream
                        );
                        b.finish = 0;
                    }
                    BlockAt(4.44f * side, .19f, side * 26, 1.32f, .04f, 4.46f, Brass);
                    float centre = side * 1.63f;
                    BlockAt(centre, .192f, -22, 2.31f, .04f, .46f, cream);
                    BlockAt(centre, .192f, -28, 2.31f, .04f, .46f, cream);
                    BlockAt(centre + .92f, .192f, -25, .48f, .04f, 5.56f, cream);
                    BlockAt(
                        centre - .92f,
                        .192f,
                        side < 0 ? -25 : -23.5f,
                        .48f,
                        .04f,
                        side < 0 ? 5.56f : 2.55f,
                        cream
                    );
                }
                BlockAt(1.63f, .192f, -25, 2.31f, .04f, .46f, cream);
            }
            if (stamp == 2)
            {
                // Flag line on the far verge.
                for (int n = -5; n <= 5; n++)
                {
                    float z = n * 5.45f;
                    BlockAt(-12, 3.62f, z, .13f, 7.44f, .13f, Marine);
                    var point = p + new Vector3(-12, 7.24f, z);
                    int start = b.Count;
                    b.Quad(
                        point,
                        point + new Vector3(3.21f, 0, 0),
                        point + new Vector3(3.21f, -1.74f, 0),
                        point - Vector3.up * 1.74f,
                        n % 2 == 0 ? signal : Brass
                    );
                    b.Wind(start, point, false);
                }
                return;
            }
            // Hangar, folded roof, broad sliding doors and a row of clerestory lights.
            BlockAt(-18, 3.59f, 5, 14, 7.36f, 23, corrugated);
            BlockAt(-18, 7.52f, 5, 15.46f, .88f, 24.3f, Marine);
            BlockAt(-10.87f, 2.88f, 5, .43f, 5.58f, 18, InkBlue);
            for (int i = -1; i <= 1; i += 2)
            {
                BlockAt(-10.52f, 2.98f, 5 + i * 7.26f, .58f, 5.68f, 3.72f, signal);
                for (int j = 0; j < 4; j++)
                    BlockAt(-10.2f, 2.96f, 5 + i * (6.09f + .73f * j), .11f, 5.46f, .105f, Brass);
            }
            for (int n = 0; n < 11; n++)
                BlockAt(-10.88f, 6.41f, -5 + n * 2, .24f, .83f, 1.71f, glazed);

            if (stamp == 1)
                return;
            BlockAt(42, .11f, 7, 10.64f, .26f, 11.31f, corrugated);
            BlockAt(42, 1.67f, 3.98f, 1.86f, 2.77f, .13f, Marine);
            BlockAt(42, 2.18f, 3.87f, 1.38f, .76f, .089f, glazed);
            BlockAt(39.1f, 3.99f, 7, .21f, 3.13f, 2.48f, Marine);
            for (int i = -2; i <= 2; i++)
            {
                BlockAt(42 + i * 1.14f, 8.73f, 3.97f, .88f, 1.14f, .22f, glazed);
                BlockAt(39.09f, 8.73f, 7 + i * 1.18f, .18f, 1.14f, .94f, glazed);
            }
            // Control tower with a wrap-around cab. Dim windows leave the
            // runway lights and formation smoke as the brightest accents.
            BlockAt(42, 5.37f, 7, 5.76f, 11.02f, 6, cream);
            BlockAt(42, 6.15f, 7, 5.84f, 1.18f, 6.09f, signal);
            BlockAt(42, 10.66f, 7, 9.12f, 1.31f, 8.52f, Marine);
            BlockAt(42, 12.76f, 7, 7.55f, 3.31f, 7.28f, glazed);
            BlockAt(42, 14.58f, 7, 9.43f, .74f, 8.74f, cream);
            for (int n = -2; n <= 2; n++)
            {
                BlockAt(42 + n * 1.83f, 12.76f, 3.32f, .15f, 3.31f, .193f, corrugated);
                BlockAt(38.21f, 12.76f, 7 + n * 1.78f, .193f, 3.31f, .15f, corrugated);
            }
            BlockAt(43, 16.75f, 7, .21f, 4.1f, .21f, Marine);
            b.finish = 6;
            BlockAt(43, 18.82f, 7, .39f, .44f, .4f, signal);
            b.finish = 0;
            for (int k = 6; k <= 42; k += 3)
            for (int j = 0; j < 2; j++)
                b.Box(Land(j, k, .22f) + Vector3.up * .094f, new(.28f, .24f, .24f), j == 0 ? Aqua : signal);
        }
    }
}
