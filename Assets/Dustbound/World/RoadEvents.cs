using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Match the grade and bank at a particular station. Positive X points
    // OUT from the ribbon on either verge. Negative X reaches into the lane.
    public readonly struct VergeFrame
    {
        public readonly Vector3 basePoint,
            right,
            forward,
            up;
        public readonly Quaternion rot;
        public readonly int sign;
        public readonly float half;

        public VergeFrame(in Knot row, Itinerary plan, int side)
        {
            sign = side;
            half = row.half;
            basePoint = row.At(half * side);
            rot = row.Facing(plan);
            right = rot * Vector3.right * side;
            up = rot * Vector3.up;
            forward = rot * Vector3.forward;
        }

        public Vector3 At(float x, float y, float z) => basePoint + right * x + up * y + forward * z;

        public void Box(
            Shapes b,
            float x,
            float y,
            float z,
            float w,
            float h,
            float l,
            Color paint,
            float roll = 0
        ) =>
            b.Box(
                At(x, y, z),
                new Vector3(w, h, l),
                paint,
                roll == 0 ? rot : rot * Quaternion.Euler(0, 0, roll * sign)
            );

        public void Pole(Shapes b, float x, float z, float h, float width, Color paint) =>
            b.Tube(At(x, -.64f, z), At(x, h, z), width, width * .87f, paint, 7);
    }

    public sealed partial class Sector
    {
        VergeFrame VergeAt(int shift = 0) => new VergeFrame(rows[Station + shift], plan, encounter.side);

        void NewEvent(Shapes b, ref Dice r)
        {
            var v = VergeAt();
            switch (encounter.kind)
            {
                case Incident.Leaves:
                case Incident.LogSpill:
                case Incident.Ruts:
                case Incident.BoomGate:
                    ForestEvent(b, v, ref r);
                    break;
                case Incident.Washboard:
                case Incident.Tumbleweeds:
                case Incident.Salt:
                case Incident.Wadi:
                    DesertEvent(b, v, ref r);
                    break;
                case Incident.Waterfall:
                case Incident.CableDrum:
                case Incident.Shale:
                case Incident.Cloudbank:
                    PassEvent(b, v, ref r);
                    break;
                case Incident.Slush:
                case Incident.Cornice:
                case Incident.Springs:
                case Incident.Sled:
                    WinterEvent(b, v, ref r);
                    break;
                case Incident.Sprinklers:
                case Incident.Pumpkins:
                case Incident.Chaff:
                case Incident.Flock:
                    FieldEvent(b, v, ref r);
                    break;
                default:
                    RallyEvent(b, v, ref r);
                    break;
            }
        }

        // Recesses the frame into uneven ground, while keeping the open side
        // visible from the driver's seat. Used by the timber and reel yards.
        void Stockyard(Shapes b, VergeFrame v, Color trim)
        {
            v.Box(b, 3.54f, .56f, 0, 4.52f, 1.12f, 8.9f, graphite);
            for (int i = -4; i <= 4; i++)
                v.Box(b, 3.51f, 1.18f, i * .98f, 4.65f, .14f, .925f, Hex(0xb68e60) * (1 + i * .054f));
            for (int i = -1; i <= 1; i += 2)
            {
                v.Box(b, 5.63f, 1.44f, i * 3.94f, .26f, 4.45f, .34f, trim);
                v.Box(b, 1.35f, .48f, i * 4.27f, .26f, 1.84f, .26f, trim);
                v.Box(b, 1.35f, 1.11f, i * 4.27f, .28f, .22f, .28f, cream);
            }
            v.Box(b, 5.69f, 2.52f, 0, .2f, .25f, 8.17f, trim);
            // Reinforced skids and worn reflectors break up the dark bed.
            for (int j = -4; j <= 4; j++)
            {
                v.Box(b, 1.26f, .39f, j * .98f, .15f, 1.41f, .112f, Hex(0x505054));
                v.Box(b, 1.155f, .79f, j * .98f, .074f, .114f, .15f, j % 2 == 0 ? cream : trim);
            }
            v.Box(b, 1.201f, .22f, 0, .112f, .135f, 8.83f, Hex(0x746056));
            for (int j = 0; j < 4; j++)
                v.Box(b, 1.94f + j, .56f, -4.47f, .16f, 1.1f, .09f, trim, -18);
            Block(v.At(3.54f, .56f, 0), new Vector3(4.52f, 1.12f, 8.9f), v.rot);
        }

        static void Log(Shapes b, Vector3 p, Vector3 axis, float radius, float length, Color bark)
        {
            var d = axis * (length * .5f);
            b.Tube(p - d, p + d, radius, radius * .92f, bark, 9, false);
            for (int j = -1; j <= 1; j += 2)
            {
                var end = p + d * j;
                var n = axis * j;
                float r = radius * (j < 0 ? 1 : .92f);
                b.Tube(end - n * .02f, end, r, r, bark, 9);
                b.Tube(end, end + n * .01f, r * .84f, r * .84f, Hex(0xf1bf75), 9);
                b.Tube(end + n * .01f, end + n * .018f, r * .55f, r * .55f, Hex(0xc28645), 8);
                b.Tube(end + n * .018f, end + n * .025f, r * .3f, r * .3f, Hex(0xe4ac67), 7);
            }
        }

        void ForestEvent(Shapes b, VergeFrame v, ref Dice r)
        {
            if (encounter.kind == Incident.Leaves)
            {
                // A small pocket of deciduous trees above the wet carpet.
                for (int i = -3; i <= 3; i++)
                {
                    var p = Land(Edge, Station + i * 2, r.R(2.6f, 6.6f)) - Vector3.up * .39f;
                    var top = p + Vector3.up * r.R(5, 8.4f);
                    b.Tube(p, top, .33f, .1f, Hex(0x513a2b), 7);
                    for (int j = 0; j < 4; j++)
                    {
                        var crown = top + new Vector3(r.R(-2.1f, 2.1f), r.R(-1.5f, 1.9f), r.R(-2.1f, 2.1f));
                        b.Tube(Vector3.Lerp(p, top, .52f), crown, .12f, .064f, Hex(0x644020), 5);
                        b.Boulder(crown, new Vector3(2.07f, r.R(1.7f, 3.3f), 2.3f), Leaves[r.N(Leaves.Length)], 7);
                    }
                    Block(p + Vector3.up * 1.6f, new Vector3(.48f, 3.6f, .48f), Quaternion.identity);
                }
                Scatter(b, ref r, 0xc45c1f, .12f, .27f, .019f);
                return;
            }
            if (encounter.kind == Incident.BoomGate)
            {
                CollapsingArm(v, b, false, 0, .09f);
                v.Box(b, .74f, 1.47f, .31f, .42f, .42f, .45f, Hex(0x375146));
                v.Box(b, .74f, 1.77f, .31f, .22f, .18f, .24f, amber);
                for (int k = -3; k <= 3; k++)
                {
                    if (k == 0)
                        continue;
                    var f = VergeAt(k * 2);
                    f.Box(b, 1.42f, .44f, 0, .22f, 1.74f, .25f, Hex(0x72422b));
                    f.Box(b, 1.42f, .91f, 0, .16f, .19f, 3.96f, Hex(0xa57443));
                }
                return;
            }
            bool spill = encounter.kind == Incident.LogSpill;
            Stockyard(b, v, spill ? orange : Hex(0x778960));
            for (int layer = 0; layer < 3; layer++)
            for (int j = 0; j < 4 - layer; j++)
            {
                float x = 5.03f - j * .77f - layer * .38f;
                Log(
                    b,
                    v.At(x, 1.65f + layer * .67f, r.R(-.23f, .23f)),
                    v.forward,
                    .39f,
                    r.R(6.6f, 7.86f),
                    Hex(0x68422b) * r.R(.75f, 1.36f)
                );
            }
            if (!spill)
            {
                for (int n = -4; n <= 5; n++)
                {
                    var p = VergeAt(n);
                    for (int i = 0; i < 5; i++)
                        b.Boulder(
                            p.At(r.R(.41f, 1.31f), -.021f, r.R(-1, 1)),
                            new Vector3(.66f, .091f, .74f),
                            Hex(0x61442d) * r.R(.75f, 1.2f)
                        );
                }
                Scatter(b, ref r, 0x684529, .06f, .19f, .04f);
                return;
            }
            var m = roadside.art;
            for (int i = 0; i < 2; i++)
            {
                var f = VergeAt(i == 0 ? -1 : 1);
                int start = m.Count;
                float radius = i == 0 ? .351f : .31f;
                var centre = f.At(-f.half + (i == 0 ? 2.22f : 3.37f), radius * .94f, 0);
                Log(m, centre, f.forward, radius, 4.66f, Hex(0x793f20));
                var source = v.At(1.62f, 1.25f + radius + i * .64f, i == 0 ? -1.42f : 1.04f);
                roadside.Add(
                    Prop.Sawlog,
                    start,
                    centre,
                    new Vector3(radius * 2, radius * 2, 4.66f),
                    f.rot,
                    source - centre,
                    delay: .074f + i * .17f,
                    seconds: encounter.Duration
                );
            }
        }

        void CollapsingArm(VergeFrame f, Shapes b, bool cloth, int index, float delay)
        {
            var m = roadside.art;
            float pivotH = cloth ? .22f : .94f;
            float reach = f.half - .95f;
            float x = .71f;
            var pivot = f.At(x, pivotH, 0);
            f.Box(b, x, .01f, 0, .33f, .55f, .5f, graphite);
            if (!cloth)
                f.Box(b, x, .45f, 0, .26f, 1.54f, .33f, Hex(0xa3391f));
            b.Tube(pivot - f.forward * .21f, pivot + f.forward * .21f, .144f, .144f, InkBlue, 9);
            int start = m.Count;
            float z = cloth ? 1.32f : .17f;
            float h = cloth ? .088f : .215f;
            Color trim = index % 2 == 0 ? signal : teal;
            f.Box(m, x - reach * .5f, pivotH, 0, reach, h, .14f, cloth ? InkBlue : cream);
            if (cloth)
            {
                for (int k = 0; k < 8; k++)
                {
                    float d = reach * (.17f + k * .105f);
                    float w = z * (.82f - .48f * k / 7f);
                    var a = f.At(x - d, pivotH, -.04f);
                    var e = f.At(x - d - reach * .107f, pivotH, -.04f);
                    var tip = -f.forward * w + f.up * (k % 2 == 0 ? .09f : .026f);
                    Color face = k == 4 || k == 5 ? cream : trim;
                    m.Quad(a, e, e + tip, a + tip, face);
                    m.Quad(a + tip, e + tip, e, a, face);
                }
            }
            else
                for (int k = 0; k < 5; k++)
                    f.Box(m, x - reach * (.15f + k * .18f), pivotH, 0, reach * .091f, .222f, .152f, signal);
            var centre = f.At(x - reach * .5f, pivotH, cloth ? -.4f : 0);
            var raised = Quaternion.AngleAxis(-f.sign * (cloth ? 84 : 78), f.forward);
            roadside.Add(
                cloth ? Prop.Pennant : Prop.Arm,
                start,
                centre,
                new Vector3(reach, h, z),
                f.rot,
                pivot: pivot,
                pose: raised,
                delay: delay,
                seconds: encounter.Duration
            );
        }

        void Scatter(Shapes b, ref Dice r, int colour, float lo, float hi, float depth)
        {
            var paint = Hex(colour);
            for (int j = 0; j < 68; j++)
            {
                var f = VergeAt(r.N(15) - 7);
                float scale = r.R(lo, hi);
                float inner = f.half * r.R(-.83f, .15f);
                var p = f.At(inner, .014f, r.R(-1, 1));
                var q = f.rot * Quaternion.Euler(0, r.R(-75, 75), 0);
                b.Box(p, new Vector3(scale * .52f, depth, scale), paint * r.R(.61f, 1.32f), q);
            }
        }
    }
}
