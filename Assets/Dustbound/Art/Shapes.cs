using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public static class Ink
    {
        public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public static readonly Color InkBlue = Hex(0x15212b),
            signal = Hex(0xff502a),
            cream = Hex(0xfff4dc),
            teal = Hex(0x184847);
    }

    public struct Dice
    {
        uint state;

        public Dice(int seed)
        {
            state = Itinerary.Mash((uint)seed) + 1;
        }

        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0x00ffffff) * (1f / 16777216);
        }

        public float R(float a, float b) => a + (b - a) * Next();

        public int N(int n) => (int)(Next() * n);
    }

    // Reused scratch buffers. Flat face normals preserve the painted planes at a distance.
    public sealed class Shapes
    {
        readonly List<Vector3> pos = new(8192),
            normal = new(8192);
        readonly List<Vector4> tex = new(8192);
        readonly List<Color32> tint = new(8192);
        readonly List<int> indices = new(12288);
        public int Count => pos.Count;

        internal Vector3 Point(int i) => pos[i];

        internal Vector3 Normal(int i) => normal[i];

        internal void RestPose(List<Vector3> vertices, List<Vector3> normals)
        {
            vertices.Clear();
            normals.Clear();
            vertices.AddRange(pos);
            normals.AddRange(normal);
        }

        // Re-use the exact authored silhouette, paint, stripes and lamp details
        // when a part leaves a combined mesh. Triangles never cross part ranges.
        public void Extract(int first, int end, Vector3 centre, Shapes dest)
        {
            dest.Clear();
            for (int j = first; j < end; j++)
            {
                dest.pos.Add(pos[j] - centre);
                dest.normal.Add(normal[j]);
                dest.tex.Add(tex[j]);
                dest.tint.Add(tint[j]);
            }
            for (int j = 0; j < indices.Count; j++)
            {
                int id = indices[j];
                if (id >= end)
                    break;
                if (id >= first)
                    dest.indices.Add(id - first);
            }
        }

        // Rigid changes to pre-grouped trim only. Rest poses live in the source
        // buffer, so repeated impacts never accumulate numerical drift.
        internal void PlacePart(
            int start,
            int end,
            Vector3 pivot,
            Vector3 offset,
            Quaternion rot,
            bool hidden = false,
            bool burnt = false
        )
        {
            for (int i = start; i < end; i++)
            {
                if (hidden)
                {
                    pos[i] = pivot;
                    continue;
                }
                pos[i] = pivot + offset + rot * (pos[i] - pivot);
                normal[i] = rot * normal[i];
                if (burnt)
                {
                    var tag = tex[i];
                    bool lamp = tag.z == 6 || tag.z == 7;
                    tag.z = 0;
                    tex[i] = tag;
                    tint[i] = lamp ? Ink.Hex(0x263039) : Color.Lerp(tint[i], Ink.InkBlue, .61f);
                }
            }
        }

        internal void Transport(int first, Vector3 path)
        {
            for (int i = first; i < Count; i++)
                tex[i] = new Vector4(path.x, path.y, 15, path.z);
        }

        internal void MarkWheel(int side)
        {
            for (int i = 0; i < Count; i++)
                tex[i] = new Vector4(0, 0, 14, side);
        }

        public void Grass(int first, float baseHeight, float height)
        {
            for (int i = first; i < Count; i++)
                tex[i] = new Vector4(0, 0, 13, Clamp01((pos[i].y - baseHeight) / height));
        }

        public void Fabric(int first, Vector3 pivot, Vector3 direction)
        {
            for (int i = first; i < Count; i++)
                tex[i] = new Vector4(Clamp01(Vector3.Dot(pos[i] - pivot, direction) * .42f), pivot.z, 11, 0);
        }

        public float finish;

        public void Clear()
        {
            pos.Clear();
            normal.Clear();
            tex.Clear();
            tint.Clear();
            indices.Clear();
            finish = 0;
        }

        void Vertex(Vector3 p, Vector3 n, Color c, float u = 0, float v = 0, float side = 0)
        {
            pos.Add(p);
            normal.Add(n);
            tint.Add(c);
            tex.Add(new Vector4(u, v, finish, side));
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            int n = Count;
            Vector3 face = Vector3.Cross(b - a, c - a).normalized;
            Vertex(a, face, col);
            Vertex(b, face, col);
            Vertex(c, face, col);
            indices.Add(n);
            indices.Add(n + 1);
            indices.Add(n + 2);
        }

        // Preserve the pivot in vertex data. Wind-driven details stay inside
        // the sector's static draw and can cast their own animated shadows.
        public void Wind(int first, Vector3 pivot, bool rotor)
        {
            for (int i = first; i < Count; i++)
            {
                if (rotor)
                    tex[i] = new Vector4(pivot.x, pivot.y, 10, 0);
                else
                    tex[i] = new Vector4(Clamp01((pos[i].x - pivot.x) / 2.28f), pivot.z, 11, 0);
            }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col) =>
            Patch(a, b, c, d, col, col, 0, 1, 0, 1);

        public void Road(in Knot a, in Knot e, Color c0, Color c1, float v, in Encounter encounter = default)
        {
            var l = a.At(-a.half);
            var s = e.At(-e.half);
            var t = e.At(e.half);
            var r = a.At(a.half);
            int i = Count;
            var n = Vector3.Cross(s - r, t - l).normalized;
            float material = finish;
            int side = 1;
            if (
                encounter.Active
                && e.s >= encounter.at - encounter.Radius - 4
                && a.s <= encounter.at + encounter.Radius + 4
            )
            {
                // Pack the encounter in spare vertex channels. The GPU and the
                // suspension queries use the same station and signed lane.
                finish += 16 * (int)encounter.kind;
                c0.a = (128 + a.s - encounter.at) / 255f;
                c1.a = (128 + e.s - encounter.at) / 255f;
                side = encounter.side;
            }
            Vertex(l, n, c0, -a.half, v, -side);
            Vertex(s, n, c1, -e.half, v + Itinerary.Stride, -side);
            Vertex(t, n, c1, e.half, v + Itinerary.Stride, side);
            Vertex(r, n, c0, a.half, v, side);
            finish = material;
            indices.Add(i);
            indices.Add(i + 1);
            indices.Add(i + 2);
            indices.Add(i);
            indices.Add(i + 2);
            indices.Add(i + 3);
        }

        // Extend a surface effect across the shoulder using the same two
        // longitudinal rows as the road. Fade out before the next terrain band.
        public void Shoulder(in Knot a, in Knot e, int sign, float near, float far, in Encounter site)
        {
            if (!site.Active || e.s < site.at - site.Radius - 4 || a.s > site.at + site.Radius + 4)
                return;
            for (int j = 0; j < 4; j++)
            {
                int i = Count - 4 + j;
                Knot row = j < 2 ? a : e;
                float d = j == 0 || j == 3 ? near : far;
                var col = tint[i];
                col.a = (byte)(128 + row.s - site.at);
                tint[i] = col;
                tex[i] = new Vector4(
                    sign * (row.half + d),
                    row.s % 4096,
                    3 + 16 * (int)site.kind,
                    sign * site.side * (1 + d / 2.7f)
                );
            }
        }

        public void Patch(
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d,
            Color c0,
            Color c1,
            float x0,
            float x1,
            float y0,
            float y1
        )
        {
            int n = Count;
            Vector3 face = Vector3.Cross(b - d, c - a).normalized;
            Vertex(a, face, c0, x0, y0);
            Vertex(b, face, c1, x0, y1);
            Vertex(c, face, c1, x1, y1);
            Vertex(d, face, c0, x1, y0);
            indices.Add(n);
            indices.Add(n + 1);
            indices.Add(n + 2);
            indices.Add(n);
            indices.Add(n + 2);
            indices.Add(n + 3);
        }

        public void Box(Vector3 p, Vector3 size, Color c, Quaternion q = default)
        {
            var x = Vector3.right * (size.x * .5f);
            var y = Vector3.up * (size.y * .5f);
            var z = Vector3.forward * (size.z * .5f);
            if (!q.Equals(default(Quaternion)))
            {
                x = q * x;
                y = q * y;
                z = q * z;
            }
            Quad(p - x + y - z, p - x + y + z, p + x + y + z, p + x + y - z, c);
            Quad(p - x - y - z, p + x - y - z, p + x - y + z, p - x - y + z, c);
            Quad(p - x - y - z, p - x - y + z, p - x + y + z, p - x + y - z, c);
            Quad(p + x - y - z, p + x + y - z, p + x + y + z, p + x - y + z, c);
            Quad(p - x - y - z, p - x + y - z, p + x + y - z, p + x - y - z, c);
            Quad(p - x - y + z, p + x - y + z, p + x + y + z, p - x + y + z, c);
        }

        public void Tube(Vector3 a, Vector3 b, float ra, float rb, Color c, int sides = 8, bool caps = true)
        {
            var ax = (b - a).normalized;
            Vector3 x = Vector3.Cross(ax, Abs(ax.y) > .94f ? Vector3.right : Vector3.up).normalized,
                z = Vector3.Cross(x, ax);
            var last = x;
            for (int i = 1; i <= sides; i++)
            {
                float t = 2 * PI * i / sides;
                var dir = Cos(t) * x + Sin(t) * z;
                Quad(a + last * ra, b + last * rb, b + dir * rb, a + dir * ra, c);
                if (caps)
                {
                    Tri(b, b + dir * rb, b + last * rb, c);
                    Tri(a, a + last * ra, a + dir * ra, c);
                }
                last = dir;
            }
        }

        public void Boulder(Vector3 p, Vector3 size, Color color, int sides = 6, float skew = .15f)
        {
            Vector3 low = p - Vector3.up * size.y,
                high = p + Vector3.up * size.y + Vector3.right * size.x * skew;
            var a = p + Vector3.right * size.x;
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * 2 * PI / sides;
                var b = p + new Vector3(Cos(angle) * size.x, Sin(angle * 2) * size.y * .2f, Sin(angle) * size.z);
                Tri(a, high, b, color);
                Tri(a, b, low, color * .88f);
                a = b;
            }
        }

        public Mesh Apply(Mesh mesh = null, string title = "Geometry", bool physical = false)
        {
            if (mesh == null)
                mesh = new Mesh { name = title };
            mesh.Clear();
            if (Count > 65530)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos);
            if (!physical)
            {
                mesh.SetNormals(normal);
                mesh.SetColors(tint);
                mesh.SetUVs(0, tex);
            }
            mesh.SetTriangles(indices, 0, true);
            return mesh;
        }

        public MeshFilter Attach(Transform parent, string title, Material mat, bool shadow = true)
        {
            var go = new GameObject(title);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = Apply(null, title);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (!shadow)
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return mf;
        }
    }
}
