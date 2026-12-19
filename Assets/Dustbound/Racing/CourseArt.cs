using System.Collections.Generic;
using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Batches are cut into short sections for frustum culling. Only the road and
    // inward faces of the safety rails participate in collision detection.
    public sealed partial class CourseArt
    {
        public readonly Transform root;
        public readonly RaceTrack road;
        readonly Look look;
        readonly List<Mesh> owned = new();
        readonly Shapes b = new(),
            ground = new(),
            walls = new();
        static readonly Vector3 up = Vector3.up;
        static readonly Color Steel = Hex(0x263749),
            Alloy = Hex(0x93abb4),
            Tar = Hex(0x626373),
            Gravel = Hex(0xc29d7e),
            Sunburst = Hex(0xffc346),
            Sea = Hex(0x32d4b8),
            Lake = Hex(0x218fa2),
            Rock = Hex(0x556271),
            Ice = Hex(0xe1f4f4),
            Red = Hex(0xe84126);

        public static Color Sign(Fork line) =>
            line switch
            {
                Fork.Bridge => Sea,
                Fork.Jump => signal,
                _ => Sunburst,
            };

        public CourseArt(RaceTrack track, Look art)
        {
            road = track;
            look = art;
            root = new GameObject(track.Title).transform;
            Build(RaceTrack.First, road.divide, Fork.Tunnel, false);
            for (int i = 0; i < 3; i++)
                Build(road.divide, road.merge, (Fork)i, true);
            Build(road.merge, road.last, Fork.Tunnel, false);
            PhysicsMesh(ground, "Racing surface", RallyCar.RoadLayer);
            PhysicsMesh(walls, "Barriers", 9);
            Skyline();
            Landmarks();
            Physics.SyncTransforms();
        }

        public void Release()
        {
            if (!root)
                return;
            root.gameObject.SetActive(false);
            for (int i = 0; i < owned.Count; i++)
                Object.Destroy(owned[i]);
            owned.Clear();
            Object.Destroy(root.gameObject);
        }

        void Upload(string label, bool shadow = true)
        {
            if (b.Count == 0)
                return;
            var mf = b.Attach(root, label, look.paint, shadow);
            owned.Add(mf.sharedMesh);
            b.Clear();
        }

        void PhysicsMesh(Shapes data, string label, int layer)
        {
            var obj = new GameObject(label) { layer = layer };
            obj.transform.SetParent(root, false);
            var mesh = data.Apply(null, label, true);
            owned.Add(mesh);
            obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            data.Clear();
        }

        void Build(int start, int end, Fork line, bool split)
        {
            for (int first = start; first < end; first += 128)
            {
                int stop = Min(first + 128, end);
                var rng = new Dice(8276 + first + (int)line * 10693);
                for (int s = first; s < stop; s += 2)
                {
                    if (split && line == Fork.Jump && road.jump.Hole(s))
                        continue;
                    var a = split ? road.Arm(s, line) : road.Main(s);
                    var e = split ? road.Arm(s + 2, line) : road.Main(s + 2);
                    bool paved = road.Material(s, line) == Surface.Asphalt;
                    b.finish = paved ? 2 : 1;
                    var colour = paved ? Tar : Gravel;
                    bool subway =
                        split && line == Fork.Tunnel && s >= SummitDivide.Portal && s < SummitDivide.Exit;
                    if (subway)
                        colour = Hex(0x383e52);
                    b.Road(a, e, colour, colour, s);
                    b.finish = 0;
                    ground.Quad(a.At(-a.half), e.At(-e.half), e.At(e.half), a.At(a.half), Color.white);
                    if (paved && s % 10 < 4 && (!split || line == Fork.Bridge) && a.half < 12)
                        Stripe(a, e, 0, 0, .074f, Sunburst);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (paved)
                            Stripe(
                                a,
                                e,
                                side * (a.half - .39f),
                                side * (e.half - .39f),
                                .094f,
                                split ? Sign(line) : cream
                            );
                        bool outer = !split || (side < 0 ? line == Fork.Bridge : line == Fork.Jump);
                        int away = Min(s - road.divide, road.merge - s);
                        if (outer || away >= 10)
                            Edge(a, e, line, side, split, outer, subway);
                        if (split)
                            Deck(a, e, line, side);
                        else
                            Hillside(a, e, side, ref rng);
                    }
                    if (subway)
                        Bore(a, e);
                    if (split)
                        Furnish(a, line);
                    else
                        Markers(a, paved);
                }
                Upload((split ? line.ToString() : "Pass") + " · " + first);
            }
        }

        void Stripe(in Knot a, in Knot e, float x, float y, float width, Color colour)
        {
            var h = up * .023f;
            b.Quad(a.At(x - width) + h, e.At(y - width) + h, e.At(y + width) + h, a.At(x + width) + h, colour);
        }

        void Edge(Knot a, Knot e, Fork line, int side, bool split, bool outer, bool tunnel)
        {
            float shoulder = split ? .16f : 1.55f;
            float ax = side * (a.half + shoulder),
                ex = side * (e.half + shoulder);
            Vector3 x = a.At(ax),
                y = e.At(ex);
            Vector3 near = a.At(side * a.half),
                far = e.At(side * e.half);
            if (side < 0)
                ground.Quad(x, y, far, near, Rock);
            else
                ground.Quad(near, far, y, x, Rock);
            b.finish = 3;
            b.Quad(near, far, y, x, split ? Steel : Hex(0x9a8b7b));
            b.finish = 0;
            Vector3 t = up * (tunnel ? 9.5f : 1.32f);
            if (side > 0)
                walls.Quad(x - up * .29f, y - up * .29f, y + t, x + t, Alloy);
            else
                walls.Quad(y - up * .29f, x - up * .29f, x + t, y + t, Alloy);
            if (tunnel)
                return;
            bool truss = split && line == Fork.Bridge;
            var band = a.s % 16 < 8 ? (split ? Sign(line) : Red) : cream;
            if (Abs(a.camber) > .044f || split)
                Stripe(a, e, side * (a.half - .13f), side * (e.half - .13f), .12f, band);
            b.Quad(x - up * .07f, y - up * .07f, y + up * .48f, x + up * .48f, truss ? Red : Steel);
            b.Quad(x + up * .49f, y + up * .49f, y + up * .79f, x + up * .79f, split && !outer ? band : Alloy);
            b.Quad(
                x + up * .8f,
                y + up * .8f,
                y + up * .8f + e.side * (side * .27f),
                x + up * .8f + a.side * (side * .27f),
                cream
            );
            if (a.s % 6 == 0)
            {
                b.Box(x + up * .51f, new(.22f, 1.26f, .26f), Steel);
                b.Box(x + up * 1.12f, new(.24f, .27f, .28f), band);
            }
        }
    }
}
