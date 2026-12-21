using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public enum Fork
    {
        Bridge,
        Tunnel,
        Jump,
    }

    public enum RaceMode
    {
        Standard,
        TimeAttack,
        Chaos,
    }

    // A survey line runs all the way through a course. Split lines refer to the
    // same stations, so timing gates line up even when the driven lengths differ.
    public abstract class RaceTrack : IGround
    {
        public const int Stride = 2,
            First = -84;
        public readonly int finish,
            last,
            divide,
            merge;
        public readonly Flight jump;
        public abstract string Title { get; }

        public virtual void PaceNotes(int station, Machine car, ref float grip, ref float lead) { }

        public abstract Surface Material(float s, Fork line);
        public readonly float[] lengths = new float[3];
        readonly Knot[] main;
        readonly Knot[][] lines = new Knot[3][];
        float startZ,
            endZ;

        protected RaceTrack(int metres, int from, int to, Flight flight)
        {
            finish = metres;
            last = finish + 160;
            divide = from;
            merge = to;
            jump = flight;
            main = new Knot[(last - First) / Stride + 1];
            for (int i = 0; i < 3; i++)
                lines[i] = new Knot[(merge - divide) / Stride + 1];
        }

        protected abstract float Bearing(int s);
        protected abstract float Elevation(int s, Fork line);
        protected abstract float Width(int s, Fork line, bool split);
        protected abstract float Branch(int s, Fork line);

        // Render strips, wheel surfaces, AI and checkpoints consume these rows.
        // On the fork the two outside decks start tangent to the shared straight.
        protected void Survey()
        {
            Vector3 p = Vector3.back * -First;
            for (int i = 0; i < main.Length; i++)
            {
                int s = i * Stride + First;
                p.y = Elevation(s, Fork.Tunnel);
                main[i] = new Knot
                {
                    s = s,
                    p = p,
                    half = Width(s, Fork.Tunnel, false),
                };
                p += Quaternion.Euler(0, Bearing(s + 1), 0) * Vector3.forward * Stride;
            }
            Orient(main);
            startZ = Main(divide).p.z;
            endZ = Main(merge).p.z;
            for (int k = 0; k < 3; k++)
            {
                var line = (Fork)k;
                var rows = lines[k];
                for (int i = 0; i < rows.Length; i++)
                {
                    int s = i * Stride + divide;
                    var row = Main(s);
                    row.p.x += Branch(s, line);
                    row.p.y = Elevation(s, line);
                    row.half = Width(s, line, true);
                    rows[i] = row;
                }
                Orient(rows);
                for (int s = 0; s < finish; s += Stride)
                {
                    bool split = s >= divide && s < merge;
                    var a = split ? Arm(s, line) : Main(s);
                    var b = split ? Arm(s + Stride, line) : Main(s + Stride);
                    lengths[k] += Vector3.Distance(a.p, b.p);
                }
            }
        }

        static void Orient(Knot[] rows)
        {
            int n = rows.Length - 1;
            for (int i = 0; i <= n; i++)
            {
                Vector3 v = rows[Min(i + 1, n)].p - rows[Max(i - 1, 0)].p;
                v.y = 0;
                rows[i].fwd = i == 0 || i == n ? Vector3.forward : v.normalized;
                rows[i].side = Vector3.Cross(Vector3.up, rows[i].fwd);
            }
            for (int i = 0; i <= n; i++)
            {
                var bend = rows[Min(i + 5, n)].fwd - rows[Max(i - 5, 0)].fwd;
                float k = Vector3.Dot(bend, rows[i].side);
                rows[i].camber = Clamp(k * .47f, -.132f, .132f) * Clamp01(Min(i, n - i) / 10f);
            }
        }

        public Knot Main(int s) => main[Clamp((s - First) / Stride, 0, main.Length - 1)];

        public Knot Arm(int s, Fork line) =>
            lines[(int)line][Clamp((s - divide) / Stride, 0, lines[0].Length - 1)];

        public bool Divided(float s) => s >= divide && s <= merge;

        public Knot Row(int s, Fork line) => Divided(s) ? Arm(s, line) : Main(s);

        public Vector3 Point(float s, Fork line, float offset = 0)
        {
            int a = FloorToInt(s / Stride) * Stride;
            bool branch = Divided(s);
            var one = branch ? Arm(a, line) : Main(a);
            var two = branch ? Arm(a + Stride, line) : Main(a + Stride);
            return Vector3.LerpUnclamped(one.At(offset), two.At(offset), (s - a) / Stride);
        }

        // Extend each line into the shared lanes for a continuous approach and
        // exit. This is purely a steering target, never a positional constraint.
        public Vector3 Guide(float s, Fork line, float offset = 0)
        {
            if (s < divide && s > divide - 168)
                offset += Branch(divide, line) * SmoothStep(0, 1, (s - divide + 168) / 147);
            if (s > merge && s < merge + 162)
                offset += Branch(merge, line) * SmoothStep(0, 1, (merge + 162 - s) / 143);
            return Point(s, line, offset);
        }

        public Quaternion Facing(int s, Fork line)
        {
            var a = Row(s, line);
            int after = Min(last, s + Stride),
                before = Max(First, s - Stride);
            var d = Point(after, line) - Point(before, line);
            return Quaternion.LookRotation(
                a.fwd + Vector3.up * (d.y / (after - before)),
                Vector3.up + a.side * a.camber
            );
        }

        // Two tangent projections correct for lateral offsets on banked curves.
        // A z lookup is possible because this course never doubles back on itself.
        static float Project(Knot[] points, int index, Vector3 p, out Location loc)
        {
            float u = 0;
            Vector3 delta = default;
            for (int i = 0; i < 3; i++)
            {
                delta = points[index + 1].p - points[index].p;
                var rel = p - points[index].p;
                u = (rel.x * delta.x + rel.z * delta.z) / (delta.x * delta.x + delta.z * delta.z);
                if (i == 2 || u >= 0 && u <= 1)
                    break;
                int next = Clamp(index + FloorToInt(u), 0, points.Length - 2);
                if (next == index)
                    break;
                index = next;
            }
            u = Clamp01(u);
            var a = points[index];
            var b = points[index + 1];
            var axis = a.p + delta * u;
            var diff = p - axis;
            loc = new Location
            {
                p = axis,
                distance = a.s + Stride * u,
                half = LerpUnclamped(a.half, b.half, u),
                offset = Vector3.Dot(diff, Vector3.LerpUnclamped(a.side, b.side, u)),
            };
            return diff.x * diff.x + diff.z * diff.z;
        }

        public Location Locate(Vector3 p, out Fork line)
        {
            line = Fork.Tunnel;
            if (p.z >= startZ && p.z < endZ)
            {
                int i = Clamp((int)((p.z - startZ) / Stride), 0, lines[0].Length - 2);
                float best = Project(lines[1], i, p, out Location where);
                int side = p.x < Main(divide).p.x ? 0 : 2;
                float value = Project(lines[side], i, p, out Location other);
                if (value < best)
                {
                    line = (Fork)side;
                    return other;
                }
                return where;
            }
            int lo = 0,
                hi = main.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (main[mid].p.z > p.z)
                    hi = mid;
                else
                    lo = mid;
            }
            Project(main, lo, p, out Location normal);
            return normal;
        }

        public Surface Sample(Vector3 p)
        {
            var loc = Locate(p, out var line);
            return loc.OnRoad || Divided(loc.distance) ? Material(loc.distance, line) : Surface.Dirt;
        }
    }
}
