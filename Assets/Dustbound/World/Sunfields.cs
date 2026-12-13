using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Sector
    {
        void Cone(int n, float lane)
        {
            var b = roadside.art;
            var row = rows[n];
            var p = row.At(lane);
            var q = row.Facing(plan);
            int start = b.Count;
            b.Box(p + q * Vector3.up * .056f, new Vector3(.54f, .103f, .54f), InkBlue, q);
            for (int j = 0; j < 4; j++)
                b.Tube(
                    p + q * Vector3.up * (.08f + j * .175f),
                    p + q * Vector3.up * (.255f + j * .175f),
                    .21f - .041f * j,
                    .169f - .041f * j,
                    j == 2 ? cream : orange,
                    8
                );
            roadside.Add(Prop.Cone, start, p + Vector3.up * .366f, new Vector3(.4f, .73f, .4f), q);
        }

        void WorksDrum(Vector3 p, Quaternion q)
        {
            int first = roadside.art.Count;
            var b = roadside.art;
            var up = q * Vector3.up;
            b.Tube(p, p + up * .96f, .37f, .32f, orange, 10);
            for (int j = 0; j < 4; j++)
            {
                float y =
                    j == 0 ? .02f
                    : j == 1 ? .34f
                    : j == 2 ? .67f
                    : .92f;
                float r = .391f - y * .05f;
                b.Tube(
                    p + up * y,
                    p + up * (y + (j == 1 || j == 2 ? .155f : .049f)),
                    r,
                    r,
                    j == 0 ? graphite : cream,
                    10
                );
            }
            roadside.Add(Prop.Barrel, first, p + up * .46f, new Vector3(.73f, .94f, .73f), q);
        }

        void Crate(Vector3 p, Quaternion q)
        {
            int first = roadside.art.Count;
            var b = roadside.art;
            var plank = Hex(0x98633b);
            var pine = Hex(0xd69c5c);
            Vector3 P(float x, float y, float z) => p + q * new Vector3(x, y, z);
            b.Box(P(0, .45f, 0), new Vector3(.92f, .9f, .92f), plank, q);
            for (int j = -1; j <= 1; j += 2)
            {
                b.Box(P(j * .412f, .45f, 0), new Vector3(.106f, 1, .995f), pine, q);
                b.Box(P(0, .45f + j * .409f, 0), new Vector3(1, .116f, 1), pine, q);
                b.Box(
                    P(0, .45f, j * .482f),
                    new Vector3(1.09f, .111f, .047f),
                    pine,
                    q * Quaternion.Euler(0, 0, 41 * j)
                );
            }
            roadside.Add(Prop.Crate, first, P(0, .45f, 0), Vector3.one * .97f, q);
        }

        void Trestle(Vector3 p, Quaternion q)
        {
            var b = roadside.art;
            int first = b.Count;
            Vector3 P(float x, float y, float z) => p + q * new Vector3(x, y, z);
            for (int j = -1; j <= 1; j += 2)
            {
                b.Box(P(j * .63f, .51f, 0), new Vector3(.088f, 1.14f, .09f), graphite, q);
                b.Box(P(j * .63f, .065f, 0), new Vector3(.21f, .134f, .7f), graphite, q);
                b.Tube(P(j * .63f, 1.08f, 0), P(j * .63f, 1.25f, 0), .088f, .081f, amber, 7);
            }
            b.Box(P(0, .82f, 0), new Vector3(1.68f, .36f, .118f), cream, q);
            for (int k = -2; k <= 2; k++)
                b.Box(
                    P(k * .32f, .82f, -.076f),
                    new Vector3(.157f, .317f, .041f),
                    orange,
                    q * Quaternion.Euler(0, 0, -encounter.side * 26)
                );
            roadside.Add(Prop.Barricade, first, P(0, .57f, 0), new Vector3(1.68f, 1.12f, .33f), q);
        }

        void Construction(Shapes b)
        {
            int side = encounter.side;
            for (int j = -10; j <= 10; j += 2)
            {
                var row = rows[Station + j];
                float intrusion = Max(.05f, 1.95f - .17f * Abs(j));
                Cone(Station + j, side * Max(2.16f, row.half - intrusion));
            }
            var entry = rows[Station - 5];
            Trestle(entry.At(side * Max(2.91f, entry.half - .54f)), entry.Facing(plan));
            for (int j = -2; j <= 4; j += 3)
            {
                var row = rows[Station + j];
                WorksDrum(row.At(side * Max(2.44f, row.half - .51f)), row.Facing(plan));
            }
            var q = rows[Station].Facing(plan);
            Crate(Land(Edge, Station + 3, .76f), q);
            Crate(Land(Edge, Station + 4, 1.13f), q * Quaternion.Euler(0, 19, 0));
            // A portable floodlight tower, wheel chocks and a stack of drain pipes.
            var p = Land(Edge, Station, 2.4f);
            Vector3 P(float x, float y, float z) => p + q * new Vector3(x, y, z);
            void Box(float x, float y, float z, float w, float h, float l, Color c) =>
                b.Box(P(x, y, z), new Vector3(w, h, l), c, q);
            Box(0, .61f, 0, 1.15f, .84f, 1.89f, amber);
            Box(0, .31f, 0, 1.2f, .17f, 2.1f, graphite);
            Box(0, 2.63f, 0, .131f, 4.1f, .14f, graphite);
            Box(0, 4.24f, 0, 1.96f, .12f, .15f, graphite);
            for (int j = -1; j <= 1; j += 2)
            {
                b.Tube(P(j * .54f, .32f, 0), P(j * .79f, .32f, 0), .34f, .34f, graphite, 10);
                Box(j * .58f, 4.6f, 0, .81f, .55f, .26f, InkBlue);
                Box(j * .58f, 4.6f, -.14f, .65f, .41f, .07f, cream);
                for (int k = -3; k <= 3; k++)
                    Box(j * .581f, .76f, k * .164f, .032f, .26f, .056f, graphite);
            }
            Block(P(0, .58f, 0), new Vector3(1.24f, 1.05f, 1.99f), q);
            for (int j = 0; j < 3; j++)
            {
                var h =
                    Land(Edge, Station - 2, 2.47f)
                    + q * new Vector3(j == 2 ? 0 : j - .5f, j == 2 ? 1.09f : .42f, 0);
                b.Tube(
                    h - q * Vector3.forward * 1.65f,
                    h + q * Vector3.forward * 1.65f,
                    .45f,
                    .45f,
                    Hex(0xb4ac94),
                    10,
                    false
                );
            }
        }

        void Farm(Shapes b)
        {
            // The tractor rolls along the outside edge, slowing to a halt as
            // the field entrance comes into view. Its solid volume follows it.
            var row = rows[Station + 3];
            var rear = rows[Station - 2];
            var q = row.Facing(plan);
            var p = row.At(Max(3.35f, row.half - .54f));
            Vector3 approach = rear.At(Max(3.35f, rear.half - .45f)) - p;
            var tractor = roadside.art;
            int first = tractor.Count;
            Vector3 P(float x, float y, float z) => p + q * new Vector3(x, y, z);
            void Box(float x, float y, float z, float w, float h, float l, Color c) =>
                tractor.Box(P(x, y, z), new Vector3(w, h, l), c, q);
            var green = Hex(0x387455);
            var rubber = Hex(0x292a30);
            var glass = Hex(0x69969f);
            Box(0, .82f, 0, 1.35f, .48f, 3.83f, graphite);
            Box(0, 1.29f, 1.06f, 1.28f, .72f, 1.92f, green);
            Box(0, 1.21f, 2.06f, 1.12f, .5f, .14f, InkBlue);
            Box(0, 1.08f, -.78f, 1.51f, .72f, 1.68f, green);
            Box(0, 2.06f, -.77f, 1.44f, 1.37f, 1.64f, glass);
            Box(0, 2.79f, -.77f, 1.77f, .168f, 1.97f, cream);
            Box(0, 2.75f, -.77f, 1.82f, .064f, 2.03f, green);
            Box(0, 1.61f, -1.69f, .82f, .42f, .078f, InkBlue);
            Box(0, 1.61f, -1.74f, .69f, .32f, .086f, orange);
            Box(.48f, 2.03f, .63f, .129f, 1.44f, .13f, graphite);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Box(.716f * sign, 2.03f, -1.59f, .091f, 1.38f, .135f, graphite);
                Box(.716f * sign, 2.03f, .04f, .091f, 1.38f, .135f, graphite);
                Box(.97f * sign, 1.63f, -1.04f, .63f, .12f, 1.66f, green);
                Box(.97f * sign, 1.56f, -1.89f, .41f, .171f, .11f, signal);
                Box(.97f * sign, 1.76f, -1.82f, .16f, .115f, .061f, cream);
                Box(.56f * sign, 2.74f, -1.78f, .21f, .13f, .073f, amber);
                for (int axle = 0; axle < 2; axle++)
                {
                    float r = axle == 0 ? .765f : .514f;
                    float z = axle == 0 ? -1.05f : 1.26f;
                    var centre = P(sign * .941f, r, z);
                    Vector3 x = q * Vector3.right * sign;
                    tractor.Tube(centre - x * .22f, centre + x * .22f, r, r, rubber, 16);
                    tractor.Tube(centre + x * .22f, centre + x * .25f, r * .64f, r * .64f, amber, 12);
                    tractor.Tube(centre + x * .25f, centre + x * .28f, r * .31f, r * .31f, graphite, 10);
                    for (int t = 0; t < 14; t++)
                    {
                        var spin = q * Quaternion.Euler(t * 360f / 14, 0, 0);
                        tractor.Box(
                            centre + spin * Vector3.up * r,
                            new Vector3(.47f, .064f, .14f),
                            Hex(0x393638),
                            spin * Quaternion.Euler(0, sign * 18, 0)
                        );
                    }
                }
            }
            tractor.Tube(P(-.58f, 2.86f, -1.39f), P(-.58f, 3.11f, -1.39f), .14f, .115f, orange, 8);
            var bounds = new Vector3(2.38f, 2.48f, 3.96f);
            var body = Block(P(0, 1.28f, .06f), bounds, q);
            roadside.Add(Prop.Tractor, first, P(0, 1.28f, .06f), bounds, q, approach, solid: body);
            // A loose bale rolls to the edge of the lane instead of closing it.
            var near = rows[Station - 4];
            var centreBale = near.At(Max(2.56f, near.half - 1.42f)) + Vector3.up * .47f;
            first = tractor.Count;
            var stalk = Hex(0xd0a345);
            tractor.Tube(centreBale - near.fwd * .51f, centreBale + near.fwd * .51f, .51f, .51f, stalk, 12);
            for (int j = -1; j <= 1; j += 2)
                tractor.Tube(
                    centreBale + near.fwd * (j * .31f - .043f),
                    centreBale + near.fwd * (j * .31f + .043f),
                    .516f,
                    .516f,
                    cream,
                    12
                );
            roadside.Add(
                Prop.Bale,
                first,
                centreBale,
                Vector3.one,
                near.Facing(plan),
                near.side * 2.35f + Vector3.up * .62f,
                delay: .33f
            );
            for (int j = 0; j < 9; j++)
            {
                Vector3 bale = Land(Edge, Station - 6 + j % 3 * 5, 9 + (j / 3) * 3.2f) + Vector3.up * .77f;
                b.Tube(bale - row.side * .94f, bale + row.side * .94f, .98f, .98f, stalk, 12);
                for (int k = -1; k <= 1; k += 2)
                    b.Tube(
                        bale + row.side * (k * .62f - .048f),
                        bale + row.side * (k * .62f + .048f),
                        1,
                        1,
                        cream,
                        12
                    );
            }
        }
    }
}
