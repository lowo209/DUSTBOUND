using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dustbound
{
    // A single canvas graphic batches all vector rules, slashes, meters, pictograms and fades.
    public sealed class PrintLayer : MaskableGraphic
    {
        readonly List<UIVertex> verts = new(1024);
        readonly List<int> faces = new(1536);
        float h,
            scale;
        public float alpha = 1,
            shift;

        public void Begin(float factor)
        {
            scale = factor;
            h = Screen.height;
            verts.Clear();
            faces.Clear();
            alpha = 1;
            shift = 0;
        }

        void Add(float x, float y, Color c)
        {
            var v = UIVertex.simpleVert;
            v.position = new Vector3((x + shift) * scale, h - y * scale, 0);
            c.a *= alpha;
            v.color = c;
            verts.Add(v);
        }

        void Pair(int i)
        {
            faces.Add(i);
            faces.Add(i + 1);
            faces.Add(i + 2);
            faces.Add(i);
            faces.Add(i + 2);
            faces.Add(i + 3);
        }

        public void Rect(float x, float y, float w, float ht, Color c, float lean = 0)
        {
            int i = verts.Count;
            Add(x + lean, y, c);
            Add(x, y + ht, c);
            Add(x + w, y + ht, c);
            Add(x + w + lean, y, c);
            Pair(i);
        }

        public void Wash(float x, float y, float w, float ht, Color a, Color b, bool vertical = false)
        {
            int i = verts.Count;
            Add(x, y, a);
            Add(x, y + ht, vertical ? b : a);
            Add(x + w, y + ht, b);
            Add(x + w, y, vertical ? a : b);
            Pair(i);
        }

        public void Line(float x, float y, float u, float v, float width, Color c)
        {
            Vector2 off = new Vector2(y - v, u - x).normalized * (width * .5f);
            int i = verts.Count;
            Add(x + off.x, y + off.y, c);
            Add(u + off.x, v + off.y, c);
            Add(u - off.x, v - off.y, c);
            Add(x - off.x, y - off.y, c);
            Pair(i);
        }

        public void Tri(Vector2 a, Vector2 b, Vector2 d, Color c)
        {
            int i = verts.Count;
            Add(a.x, a.y, c);
            Add(b.x, b.y, c);
            Add(d.x, d.y, c);
            faces.Add(i);
            faces.Add(i + 1);
            faces.Add(i + 2);
        }

        public void End() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            vh.AddUIVertexStream(verts, faces);
        }
    }
}
