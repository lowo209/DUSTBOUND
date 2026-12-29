using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Itinerary;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Sector
    {
        static readonly Color[] Pines =
        {
            Hex(0x205651),
            Hex(0x327359),
            Hex(0x4c8258),
            Hex(0x426e4a),
            Hex(0x246057),
        };
        static readonly Color[] Leaves =
        {
            Hex(0xe28131),
            Hex(0xe6b533),
            Hex(0x95ac41),
            Hex(0xaabb42),
            Hex(0xcf4f23),
        };
        static readonly Color[] Flowers = { Hex(0xf6ebbc), Hex(0xffc72b), Hex(0xed7154), Hex(0x9784bb) };

        Vector3 Land(int side, int i, float d)
        {
            int k = 1;
            while (k < BandCount - 1 && bands[k] < d)
                k++;
            return Vector3.Lerp(land[side, i, k - 1], land[side, i, k], InverseLerp(bands[k - 1], bands[k], d));
        }

        void Scenery(Shapes b)
        {
            var rng = new Dice(unchecked(plan.seed + number * 1897 + 3346));
            var up = Vector3.up;
            var interactive = roadside.art;
            if (stamp >= 0)
                SpecialSite(b);
            if (plan.card?.Boss == true)
                ApproachArrows(b);
            if (crossing)
                Bridge(b);
            if (number == 0 && (plan.mode == EventType.TimeAttack || plan.mode == EventType.DriftChallenge))
                Arch(b, rows[3], false);
            if (plan.Region(rows[24].s) == Biome.Desert)
            {
                var stoneSeed = new Dice(unchecked(plan.seed + number * 2337 + 1862));
                int wall = stoneSeed.N(2);
                for (int side = 0; side < 2; side++)
                {
                    if (side != wall && stoneSeed.Next() < .72f)
                        continue;
                    int at = stoneSeed.N(24) + 12;
                    float h = stoneSeed.R(24, 49);
                    float radius = stoneSeed.R(11, 26);
                    float far = stoneSeed.R(102, 143);
                    Botany.Butte(b, Land(side, at, far), h, radius, ref stoneSeed);
                    if (stoneSeed.Next() > .32f)
                        Botany.Butte(
                            b,
                            Land(side, at + 7, far - 15),
                            h * stoneSeed.R(.58f, .96f),
                            radius * .59f,
                            ref stoneSeed
                        );
                }
            }
            bool vista = Vista;
            int edge = VistaEdge;
            if (vista)
                Landmark(b);
            for (int side = 0; side < 2; side++)
            {
                int sign = side == 0 ? -1 : 1;
                for (int n = 0; n < Steps; n++)
                {
                    var row = rows[n];
                    if (
                        row.s % 500 == 0
                        && row.s > 0
                        && (plan.mode == EventType.TimeAttack || plan.mode == EventType.EndlessRally)
                    )
                        Gate(b, row, n, side);
                    if (
                        plan.mode == EventType.TimeAttack
                        && row.s < StageLength
                        && row.s >= StageLength - 120
                        && (StageLength - row.s) % 40 == 0
                    )
                        DistanceBoard(b, row, n, side, (StageLength - row.s) / 40);
                    if (ClearSite(side, n))
                        continue;
                    if (crossing && n > 1 && n < Steps - 2)
                        continue;
                    if (service && side == 1 && n >= 10 && n <= 38)
                        continue;
                    bool clearing =
                        vista && n >= 12 && n <= 31 && (side == edge || plan.Region(row.s) == Biome.Alpine);
                    bool workSite = encounter.Active && Abs(row.s - encounter.at) < encounter.Radius + 4;
                    bool occupied = workSite && sign == encounter.side;
                    var biome = plan.Region(row.s, out var next, out float blend);
                    if (rng.Next() < blend)
                        biome = next;
                    bool snow = biome == Biome.Snow,
                        desert = biome == Biome.Desert,
                        forest = biome == Biome.Forest;
                    bool field = biome == Biome.Meadow;
                    float dense = Clamp01(.72f + .43f * Sin((row.s % 4096) * .055f + sign * 1.4f));
                    float chance =
                        field ? .08f
                        : desert ? .1f
                        : forest ? .78f
                        : snow ? .49f
                        : .34f;
                    if (row.s > -13 && row.s < 20)
                        chance *= .43f;
                    for (int t = 0; t < 3; t++)
                    {
                        float chanceHere =
                            t == 0 ? chance * .54f
                            : t == 1 ? chance
                            : chance * 1.45f;
                        if (rng.Next() > chanceHere * (t == 2 ? 1 : dense))
                            continue;
                        float d =
                            t == 0 ? rng.R(3.5f, 9.7f)
                            : t == 1 ? rng.R(10, 25)
                            : rng.R(28, 66);
                        float h = rng.R(5, 14.7f) * (t == 2 ? 1.32f : 1);
                        var p = Land(side, n, d) - up * (t == 2 ? 1 : .25f);
                        if (
                            occupied
                            && (
                                encounter.Expanded && d < 12
                                || d < 9 && encounter.kind is Incident.Timber or Incident.Rockfall
                            )
                        )
                            continue;
                        if (clearing && d < 38)
                            continue;
                        if (desert)
                        {
                            bool nearby = d < 12;
                            int first = interactive.Count;
                            Botany.Cactus(nearby ? interactive : b, p, h * .31f, ref rng);
                            if (nearby)
                                roadside.Add(
                                    Prop.Cactus,
                                    first,
                                    p + up * h * .14f,
                                    new Vector3(.56f, h * .31f, .56f)
                                );
                            continue;
                        }
                        if (field || (!snow && rng.Next() < (t == 0 ? .29f : .13f)))
                        {
                            h *= .81f;
                            Botany.Deciduous(b, p, h, Leaves[rng.N(Leaves.Length)], ref rng, t != 0);
                        }
                        else
                            Botany.Fir(b, p, h, Pines[rng.N(Pines.Length)], snow, ref rng, t != 0);
                        if (d < 20)
                            Block(
                                p + up * h * .26f,
                                new Vector3(h * .049f, h * .67f, h * .049f),
                                Quaternion.identity
                            );
                    }
                    if (
                        rng.Next()
                        < (
                            desert ? .44f
                            : biome == Biome.Alpine ? .52f
                            : .11f
                        )
                    )
                    {
                        float d = rng.R(3.2f, desert ? 35 : 22);
                        float size = Min(
                            d * .44f,
                            rng.R(
                                .53f,
                                desert ? 6.6f
                                    : biome == Biome.Alpine ? 7.2f
                                    : 2.4f
                            )
                        );
                        Vector3 p = Land(side, n, d);
                        Color stone = Hex(desert ? 0xb75c37 : 0x777371) * rng.R(.76f, 1.32f);
                        var extent = new Vector3(size, size * rng.R(.65f, 1.8f), size * .87f);
                        if (
                            (!clearing || d <= 8)
                            && !(
                                occupied
                                && (
                                    encounter.Expanded && d < 12
                                    || d < 9 && encounter.kind is Incident.Timber or Incident.Rockfall
                                )
                            )
                        )
                        {
                            bool loose = d < 10 && size < .9f;
                            int first = interactive.Count;
                            Botany.Stone(loose ? interactive : b, p, extent, stone, snow, desert, ref rng);
                            if (loose)
                                roadside.Add(Prop.Stone, first, p, extent * 1.35f);
                            if (size > 1.3f)
                                Botany.Stone(
                                    b,
                                    p + row.fwd * size * .8f,
                                    extent * .46f,
                                    stone * .91f,
                                    snow,
                                    desert,
                                    ref rng
                                );
                            if (!loose && d < 20)
                                Block(p, extent * 1.27f, Quaternion.identity);
                        }
                    }
                    var dir = row.Facing(plan);
                    bool rail =
                        Abs(row.camber) > .019f
                        && row.camber * sign < 0
                        && n % 2 == 0
                        && !(
                            occupied
                            && (
                                encounter.Expanded
                                || encounter.kind is Incident.Harvest or Incident.Timber or Incident.Rockfall
                            )
                        );
                    if (rail)
                    {
                        var p = Land(side, n, 1.22f);
                        var nextP = Land(side, n + 2, 1.22f);
                        var mid = (p + nextP) * .5f;
                        var q = Quaternion.LookRotation(nextP - p, up);
                        var span = Vector3.Distance(p, nextP) + .17f;
                        b.Box(mid + up * .61f, new Vector3(.12f, .26f, span), Hex(0xd0cfbd), q);
                        b.Box(mid + up * .6f, new Vector3(.14f, .047f, span), Hex(0x99978c), q);
                        b.Box(p + up * .3f, new Vector3(.13f, .71f, .14f), InkBlue, dir);
                        Block(mid + up * .41f, new Vector3(.21f, .85f, span), q);
                        if (n % 6 == 0)
                            Chevron(b, p + up * 1.43f, dir, -sign);
                    }
                    else if (n % 8 == 0 && !workSite)
                    {
                        int first = interactive.Count;
                        var marker = Land(side, n, .77f);
                        interactive.Box(marker + up * .4f, new Vector3(.13f, .89f, .13f), cream, dir);
                        interactive.Box(marker + up * .69f, new Vector3(.145f, .19f, .145f), InkBlue, dir);
                        interactive.Box(
                            marker + up * .7f,
                            new Vector3(.15f, .08f, .15f),
                            sign < 0 ? cream : signal,
                            dir
                        );
                        roadside.Add(Prop.Marker, first, marker + up * .4f, new Vector3(.15f, .9f, .15f), dir);
                    }
                    if (field && n % 2 == 0 && side == 1 && !occupied)
                    {
                        var a = Land(side, n, 3.5f);
                        var e = Land(side, n + 2, 3.5f);
                        var q = Quaternion.LookRotation(e - a);
                        float length = Vector3.Distance(a, e) + .1f;
                        int first = interactive.Count;
                        interactive.Box(a + up * .47f, new Vector3(.15f, 1.21f, .16f), Hex(0x956239), dir);
                        for (int k = 0; k < 2; k++)
                            interactive.Box(
                                (a + e) * .5f + up * (.4f + k * .43f),
                                new Vector3(.087f, .13f, length),
                                Hex(0xb8834a),
                                q
                            );
                        roadside.Add(
                            Prop.Fence,
                            first,
                            (a + e) * .5f + up * .53f,
                            new Vector3(.18f, 1.15f, length),
                            q
                        );
                    }
                    if (!clearing && n == 31 && (field || number % 6 == 2) && !desert)
                    {
                        var p = Land(side, n, 27);
                        if (side == 0)
                        {
                            Botany.Hut(b, p, dir, 1.23f, Hex(0xc25638));
                            Block(p + dir * Vector3.up * 1.23f, new Vector3(6.15f, 5.17f, 8.61f), dir);
                        }
                        else if (field)
                            Botany.Wind(b, p, ref rng);
                    }
                    if (row.s % 800 == 28 && side == 1)
                    {
                        Vector3 p = Land(side, n, 2.7f);
                        b.Tube(p - up * .2f, p + up * 4.6f, .042f, .035f, InkBlue, 6);
                        int sock = b.Count;
                        for (int k = 0; k < 6; k++)
                        {
                            Vector3 A(int j) => p + new Vector3(.38f * j, 4.25f - .012f * j * j, .13f * j);
                            b.Tube(
                                A(k),
                                A(k + 1),
                                .29f - k * .032f,
                                .26f - k * .032f,
                                k % 2 == 0 ? signal : cream,
                                8,
                                false
                            );
                        }
                        b.Wind(sock, p, false);
                    }
                }
            }
            if (encounter.Active)
                DressEncounter(b);
            if (service)
                Pit(b);
        }

        void Chevron(Shapes b, Vector3 p, Quaternion q, int sign)
        {
            b.Box(p - Vector3.up * .55f, new Vector3(.077f, 1.4f, .07f), InkBlue, q);
            b.Box(p, new Vector3(.93f, .81f, .068f), Hex(0xffb52b), q);
            for (int i = -1; i <= 1; i += 2)
                b.Box(
                    p + q * new Vector3(0, i * .16f, -.05f),
                    new Vector3(.54f, .17f, .04f),
                    InkBlue,
                    q * Quaternion.Euler(0, 0, -i * sign * 43)
                );
        }

        void Gate(Shapes b, Knot row, int n, int side)
        {
            var up = Vector3.up;
            int sign = side == 0 ? -1 : 1;
            var dir = row.Facing(plan);
            Vector3 p = Land(side, n, crossing ? .40f : .7f);
            bool finish = plan.mode == EventType.TimeAttack && row.s == StageLength;
            if (finish)
            {
                if (side == 0)
                    Arch(b, row, true);
                return;
            }
            b.Box(p + up * 2, new Vector3(.072f, 4.3f, .072f), InkBlue);
            // Keep the flag on the driver's side of a bridge's truss.
            var off = row.side * sign * (crossing ? -.44f : .44f);
            b.Box(p + up * 2.66f + off, new Vector3(.87f, 2.85f, .03f), signal, dir);
            for (int k = 0; k < 3; k++)
                b.Box(
                    p + up * (2.5f + k * .38f) + off - row.fwd * .04f,
                    new Vector3(.89f, .16f, .05f),
                    cream,
                    dir * Quaternion.Euler(0, 0, 15 * sign)
                );
        }

        void DistanceBoard(Shapes b, Knot row, int n, int side, int bars)
        {
            var p = Land(side, n, .84f);
            var up = Vector3.up;
            var q = Quaternion.LookRotation(row.fwd);
            b.Box(p + up * .84f, new Vector3(.095f, 1.81f, .1f), InkBlue, q);
            b.Box(p + up * 1.67f, new Vector3(.71f, 1.1f, .12f), cream, q);
            for (int j = 0; j < bars; j++)
            {
                b.Box(
                    p + up * (1.37f + j * .296f) - row.fwd * .078f,
                    new Vector3(.55f, .13f, .043f),
                    signal,
                    q * Quaternion.Euler(0, 0, 20)
                );
            }
        }

        void Arch(Shapes b, Knot row, bool finish)
        {
            // Leave a full car's half-width beyond the edge for a sliding finish.
            float span = row.half + (finish ? 1.98f : .83f);
            Quaternion frame = Quaternion.LookRotation(row.fwd);
            void Plate(float x, float y, float z, float w, float h, float depth, Color colour, float twist = 0)
            {
                b.Box(
                    row.p + frame * new Vector3(x, y, z),
                    new Vector3(w, h, depth),
                    colour,
                    frame * Quaternion.Euler(0, 0, twist)
                );
            }
            var amber = Hex(0xffaf29);
            // The structure stays outside the racing line, including on narrow stages.
            for (int i = -1; i <= 1; i += 2)
            {
                float extension = finish ? 1.2f : 0;
                Block(
                    row.p + row.side * (span * i) + Vector3.up * (1.72f - extension * .5f),
                    new Vector3(.74f, 4.52f + extension, .86f),
                    frame
                );
                Plate(i * span, 2.01f, 0, .52f, 5.09f, .64f, InkBlue);
                Plate(i * span, .43f - extension * .5f, 0, .82f, 1.71f + extension, .90f, signal);
                Plate(i * span, 1.27f, 0, .82f, .16f, .92f, cream);
                Plate(i * span, 2.55f, -.35f, .48f, 1.58f, .10f, signal);
                for (int j = 0; j < 3; j++)
                    Plate(i * span, 2.24f + j * .31f, -.42f, .38f, .123f, .043f, j == 1 ? amber : cream, 21 * i);
                Plate(i * span, 4.16f, 0, .68f, 1.34f, .78f, InkBlue);
                Plate(i * span, 4.85f, 0, .69f, .12f, .79f, signal);
            }
            // The finish freezes on the line. Its header must stay visible
            // from the chase view even as the leading face reaches the car.
            b.finish = finish ? 0 : 9;
            Plate(0, 4.18f, 0, span * 2 - .55f, 1.04f, .46f, InkBlue);
            Plate(0, 4.71f, 0, span * 2 - .53f, .09f, .49f, signal);
            Plate(0, 3.64f, 0, span * 2 - .53f, .09f, .49f, signal);
            if (finish)
            {
                float unit = (span - .355f) / 16;
                for (int r = -1; r <= 1; r++)
                for (int j = -16; j < 16; j++)
                    if (((j + r) & 1) == 0)
                        Plate((j + .5f) * unit, 4.18f + r * .324f, -.242f, unit, .324f, .04f, cream);
            }
            else
            {
                for (int j = -1; j <= 1; j++)
                    Plate(
                        j * .33f,
                        4.18f,
                        -.25f,
                        .235f,
                        .794f,
                        .06f,
                        j < 0 ? signal
                            : j == 0 ? amber
                            : cream,
                        -19
                    );
                for (int i = -1; i <= 1; i += 2)
                {
                    Plate(i * (span * .65f), 4.18f, -.252f, span * .52f, .078f, .074f, cream);
                    Plate(i * 1.21f, 4.18f, -.253f, .76f, .53f, .08f, Hex(0x06161e));
                    b.finish = 12;
                    for (int j = -1; j <= 1; j++)
                        Plate(i * 1.21f + j * .214f, 4.18f, -.303f, .143f, .31f, .037f, cream);
                    b.finish = 9;
                }
            }
            b.finish = 0;
            // Keep the stripe flush with grade and road camber.
            for (int i = -1; i <= 1; i += 2)
            {
                var centre = finish ? row : rows[1];
                var q = centre.Facing(plan);
                var mid = centre.p + q * new Vector3(0, .026f, i * .17f);
                b.Box(mid, new Vector3(centre.half * 1.95f, .016f, .12f), cream, q);
            }
        }

        void Verge(Shapes b)
        {
            var rng = new Dice(unchecked(plan.seed + number * 3743 + 19));
            for (int side = 0; side < 2; side++)
            for (int n = 0; n < Steps; n++)
            {
                if (crossing && n > 1 && n < Steps - 2)
                    continue;
                if (ClearSite(side, n) || service && side == 1 && n >= 12 && n <= 36)
                    continue;
                if (encounter.Expanded && side == Edge && Abs(n - Station) <= 9)
                    continue;
                Knot row = rows[n];
                int sign = side == 0 ? -1 : 1;
                var region = plan.Region(row.s);
                bool cold = region == Biome.Snow;
                bool arid = region == Biome.Desert;
                Color green = Grass(row.s);
                Color flower = Flowers[rng.N(4)];
                if (rng.Next() < .52f && !arid)
                {
                    var p = Land(side, n, rng.R(2.5f, 8));
                    float sz = rng.R(.34f, 1.18f);
                    Color c =
                        (
                            cold ? Hex(0xc8dbe2)
                            : rng.Next() < .1f ? Leaves[rng.N(3)]
                            : Hex(0x6e9937)
                        ) * rng.R(.86f, 1.12f);
                    int first = roadside.art.Count;
                    for (int j = 0; j < 3; j++)
                        Botany.Crown(
                            roadside.art,
                            p + row.fwd * ((j - 1) * sz * .71f),
                            new Vector3(sz * .77f, sz * rng.R(.48f, 1.24f), sz * .69f),
                            c * rng.R(.89f, 1.11f),
                            ref rng,
                            5
                        );
                    roadside.Add(
                        Prop.Shrub,
                        first,
                        p + Vector3.up * sz * .29f,
                        new Vector3(sz * 1.46f, sz, sz * 2.7f),
                        Quaternion.LookRotation(row.fwd)
                    );
                }
                if (!cold)
                    for (int j = 0; j < (arid ? 3 : 15); j++)
                    {
                        var p =
                            Land(side, n, rng.R(1.25f, 7.5f)) + row.fwd * rng.R(-.82f, .83f) - Vector3.up * .063f;
                        var h = rng.R(.16f, .48f);
                        bool bloom = rng.Next() < .23f;
                        int first = b.Count;
                        var c = green * rng.R(.73f, 1.18f);
                        for (int k = -1; k <= 1; k++)
                        {
                            var a = p + row.side * (k * .071f);
                            var tip = a + Vector3.up * h * rng.R(.61f, 1.2f) + row.side * (k * h * .4f + .05f);
                            b.Tri(a - row.side * .045f, tip, a + row.side * .045f, c);
                            if (bloom && k == 0)
                                b.Boulder(tip, new Vector3(.056f, .039f, .058f), flower, 4);
                        }
                        b.Grass(first, p.y, h);
                    }
                for (int j = 0; j < 8; j++)
                {
                    float x = row.half + rng.R(-.38f, 1.4f);
                    var p =
                        (x < row.half ? row.At(sign * x) - Vector3.up * .003f : Land(side, n, x - row.half))
                        + row.fwd * rng.R(-.85f, .85f);
                    float d = rng.R(.029f, .119f);
                    b.Boulder(
                        p,
                        new Vector3(d * 1.31f, d * .68f, d),
                        roads[(int)plan.SurfaceAt(row.s)] * rng.R(.63f, 1.14f),
                        4
                    );
                }
            }
        }
    }
}
