using System.Collections.Generic;
using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Itinerary;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Sector
    {
        public readonly Knot[] rows = new Knot[Steps + 1];
        public int number;
        public readonly Roadside roadside;
        public Encounter encounter { get; private set; }
        public bool service { get; private set; }
        public Vector3 origin { get; private set; }
        public Vector3 End => origin + rows[Steps].p;
        readonly Highway route;
        Itinerary plan => route.plan;
        readonly Transform root;
        readonly Mesh surface = new() { name = "Ribbon & banks" },
            terrain = new() { name = "Ground collision" },
            props = new() { name = "Skyline & trees" },
            details = new() { name = "Near verge" };
        readonly MeshRenderer large,
            fine;
        readonly MeshCollider physical;
        readonly Mesh alternate = new() { name = "Back buffer" };
        bool swap;
        readonly List<BoxCollider> obstacles = new(64);
        float clearingHeight;
        int obstacleCount;
        bool activeObstacles;
        public int stage { get; private set; }
        const int ContactColumns = (BandCount - 1) * 2;
        static readonly int[] groundFaces = GroundTopology();
        readonly Vector3[] samples = new Vector3[(Steps + 1) * ContactColumns];

        static int[] GroundTopology(int skip = 0, int missing = 0)
        {
            var ids = new int[(Steps - missing) * (ContactColumns - 1) * 6];
            int cursor = 0;
            for (int n = 0; n < Steps; n++)
            for (int k = 0; k < ContactColumns - 1; k++)
            {
                if (n >= skip && n < skip + missing)
                    continue;
                int a = n * ContactColumns + k,
                    next = a + ContactColumns;
                ids[cursor++] = a;
                ids[cursor++] = next;
                ids[cursor++] = next + 1;
                ids[cursor++] = a;
                ids[cursor++] = next + 1;
                ids[cursor++] = a + 1;
            }
            return ids;
        }

        bool fineVisible = true,
            largeVisible = true,
            casts = true;
        const int BandCount = 13;
        static readonly float[] bands = { 0, .48f, 1.36f, 2.7f, 4.7f, 7.3f, 11.5f, 18, 29, 44, 74, 130, 280 };
        readonly Vector3[,,] land = new Vector3[2, Steps + 1, BandCount];
        static readonly Color[] ground =
        {
            Hex(0x9dae56),
            Hex(0xe4ae6d),
            Hex(0x8ca674),
            Hex(0xe8f2f1),
            Hex(0xbdbe5b),
        };
        static readonly Color[] roads =
        {
            Hex(0x686772),
            Hex(0xd0a47c),
            Hex(0xb87854),
            Hex(0xedbc83),
            Hex(0x89a74a),
            Hex(0x805945),
            Hex(0xd9e4ea),
        };

        public Sector(Highway owner, int index, Shapes b)
        {
            route = owner;
            root = new GameObject("Route section " + (index + 5)).transform;
            root.SetParent(owner.parent, false);
            root.gameObject.layer = RallyCar.RoadLayer;
            MeshRenderer layer(Mesh mesh, bool shadows)
            {
                var o = new GameObject(mesh.name);
                o.transform.SetParent(root, false);
                o.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = o.AddComponent<MeshRenderer>();
                r.sharedMaterial = owner.style.paint;
                if (!shadows)
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
                return r;
            }
            roadside = new Roadside(root, owner.style.paint);
            layer(surface, false);
            large = layer(props, true);
            fine = layer(details, true);
            physical = root.gameObject.AddComponent<MeshCollider>();
            Reuse(index, owner.Tail, b);
        }

        public void Release()
        {
            roadside.Release();
            Object.Destroy(surface);
            Object.Destroy(terrain);
            Object.Destroy(alternate);
            Object.Destroy(props);
            Object.Destroy(details);
        }

        public void Shift(Vector3 delta)
        {
            origin += delta;
            root.position = origin;
        }

        public void Reuse(int index, Vector3 pos, Shapes b)
        {
            roadside.Clear();
            number = index;
            pos.y = 0;
            origin = pos;
            root.position = pos;
            stamp = plan.card?.SpecialTile(index) ?? -1;
            leap = stamp >= 0 && plan.card.Boss ? plan.card.Jump(stamp) : default;
            if (stamp >= 0 && !leap.Active)
                clearingHeight = plan.Altitude(plan.card.Clue ? StageCard.Marker : plan.card.Stamp(stamp)) - .42f;
            crossing = plan.Crossing(index);
            encounter = Encounter.Plan(plan, index);
            service = ServicePoint.Available(plan, index);
            Terrace();
            if (crossing)
                waterline = Min(plan.Altitude(index * Length), plan.Altitude((index + 1) * Length)) - 6.5f;
            var point = Vector3.zero;
            for (int n = 0; n <= Steps; n++)
            {
                int s = index * Length + n * Stride;
                rows[n] = plan.Row(s, point);
                point += plan.Advance(s);
                for (int side = 0; side < 2; side++)
                for (int k = 0; k < BandCount; k++)
                    land[side, n, k] = Bank(rows[n], side, bands[k]);
            }
            b.Clear();
            ShapeTrack(b);
            b.Apply(surface);
            // Share the adjoining strip vertices. Only positions change, so terrain
            // cooking no longer has to weld four copies of most stations.
            for (int n = 0; n <= Steps; n++)
            for (int k = 0; k < BandCount - 1; k++)
            {
                int centre = n * ContactColumns + BandCount - 1;
                samples[centre - 1 - k] = land[0, n, k];
                samples[centre + k] = land[1, n, k];
            }
            swap = !swap;
            var target = swap ? terrain : alternate;
            bool first = target.vertexCount == 0;
            target.vertices = samples;
            if (leap.Active)
                target.triangles = GroundTopology((leap.at - number * Length) / Stride, leap.gap / Stride);
            else if (first || target.GetIndexCount(0) != groundFaces.Length)
                target.triangles = groundFaces;
            else
                target.RecalculateBounds();
            physical.sharedMesh = target;
            if (activeObstacles)
                for (int i = 0; i < obstacleCount; i++)
                    obstacles[i].enabled = false;
            activeObstacles = false;
            obstacleCount = 0;
            stage = 0;
            fine.enabled = fineVisible = false;
            large.enabled = largeVisible = false;
        }

        public void Decorate(Shapes b)
        {
            b.Clear();
            if (stage == 0)
            {
                Scenery(b);
                b.Apply(props);
                roadside.Build();
                stage = 1;
            }
            else if (stage == 1)
            {
                Verge(b);
                b.Apply(details);
                if (roadside.art.Count > 0)
                    roadside.Build();
                stage = 2;
            }
        }

        public void Lod(Vector3 car, int here, int quality)
        {
            int range = Abs(here - number);
            float dist = (origin + rows[24].p - car).sqrMagnitude;
            bool nearby =
                stage > 1
                && range <= 3
                && dist
                    < (
                        quality == 2 ? 29000
                        : quality == 1 ? 18225
                        : 10000
                    );
            bool show = stage > 0 && range <= (quality == 0 ? 5 : 9);
            bool shadow = range <= 3;
            roadside.Show(show && range <= 3);
            if (nearby != fineVisible)
                fine.enabled = fineVisible = nearby;
            if (show != largeVisible)
                large.enabled = largeVisible = show;
            if (shadow != casts)
            {
                casts = shadow;
                large.shadowCastingMode = casts
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            bool need = range < 3;
            if (activeObstacles != need)
            {
                activeObstacles = need;
                for (int i = 0; i < obstacleCount; i++)
                    obstacles[i].enabled = need;
            }
        }

        BoxCollider Block(Vector3 at, Vector3 size, Quaternion rotation)
        {
            BoxCollider c;
            if (obstacleCount >= obstacles.Count)
            {
                var child = new GameObject("Roadside");
                child.layer = 9;
                child.transform.SetParent(root, false);
                c = child.AddComponent<BoxCollider>();
                obstacles.Add(c);
            }
            else
                c = obstacles[obstacleCount];
            obstacleCount++;
            c.enabled = activeObstacles;
            c.transform.SetLocalPositionAndRotation(at, rotation);
            c.size = size;
            return c;
        }

        Color Grass(int s)
        {
            var from = plan.Region(s, out var to, out float t);
            return Color.Lerp(ground[(int)from], ground[(int)to], t);
        }

        Vector3 Bank(Knot row, int side, float d)
        {
            int sign = side == 0 ? -1 : 1;
            var p = row.At(sign * row.half);
            if (d == 0)
                return p;
            float sideLimit = Min(3.1f, d);
            p += row.side * (sideLimit * sign);
            p.x += sign * (d - sideLimit);
            int s = row.s;
            var a = plan.Region(s, out var next, out float blend);
            float mountain = Lerp(a == Biome.Alpine ? 1 : 0, next == Biome.Alpine ? 1 : 0, blend);
            float Wave(double rate, double salt) => (float)System.Math.Sin(rate * s + salt);
            float hill =
                Wave(.025, plan.seed + sign * 3.1 + d * .019) * .50f
                + Wave(.068, sign + plan.seed + d * .098) * .21f
                + Wave(.007, 5 * sign + d * .051) * .56f;
            float y = Min(d, 2.2f) * (-.043f + .043f * Wave(.18, sign * 1.6));
            float elevation = Min(45, Max(0, d - 1.6f));
            y += elevation * (hill * .41f + .11f + mountain * (side == 1 ? .7f : -.34f));
            y += Min(1, d * .22f) * (.18f * Wave(.29, d + sign * 8) + .06f * Wave(.64, sign * 3 + d));
            if (d > 45)
                y += (d - 45) * (.10f + mountain * .19f);
            p.y = RiverBed(s, d, p.y + y);
            if (terrace && side == VistaEdge && d > 3.1f)
                p.y = Shelf(s, d, p.y);
            if (stamp >= 0 && plan.card.Secret)
            {
                var t =
                    SmoothStep(0, 1, InverseLerp(0, 16, d))
                    * (1 - SmoothStep(0, 1, InverseLerp(24, 49, Abs(row.s - plan.card.Stamp(stamp)))));
                p.y = Lerp(p.y, row.p.y - .42f, t);
            }
            if (stamp >= 0 && !leap.Active && (side == 0 || plan.card.Secret && plan.card.region == 0))
            {
                int centre = plan.card.Clue ? StageCard.Marker : plan.card.Stamp(stamp);
                float t =
                    SmoothStep(0, 1, InverseLerp(2.7f, 4.7f, d))
                    * (1 - SmoothStep(0, 1, InverseLerp(44, 74, d)))
                    * (1 - SmoothStep(0, 1, InverseLerp(38, 46, Abs(row.s - centre))));
                if (t > 0)
                    p.y = Lerp(p.y, clearingHeight, t);
            }
            // A graded work pad for racks, bins and the sled launch. Leave
            // the driving surface intact and blend back into the hill before
            // the next prop. The collider uses these exact same vertices.
            if (encounter.Expanded && side == Edge && d < 14)
            {
                float pad =
                    SmoothStep(0, 1, InverseLerp(14, 7.3f, d))
                    * SmoothStep(0, 1, InverseLerp(20, 12, Abs(s - encounter.at)));
                float grade = row.At(sign * (row.half + d)).y;
                p.y = Lerp(p.y, grade, pad);
            }
            return (service || stamp >= 0 && plan.card.Clue) && side == 1 ? Apron(p, row, d) : p;
        }

        void ShapeTrack(Shapes b)
        {
            var rng = new Dice(unchecked(plan.seed + number * 171));
            var up = Vector3.up;
            for (int n = 0; n < Steps; n++)
            {
                var a = rows[n];
                var e = rows[n + 1];
                if (leap.Active && leap.Hole(a.s))
                    continue;
                var road = plan.SurfaceAt(a.s);
                var paint = roads[(int)road];
                b.finish = road == Surface.Asphalt ? 2 : 1;
                float v = (a.s % 4096);
                Color pavement = paint;
                {
                    var before = plan.SurfaceAt(a.s - 8);
                    var after = plan.SurfaceAt(e.s + 8);
                    if (before != road)
                        paint = Color.Lerp(paint, roads[(int)before], .32f);
                    if (after != road)
                        pavement = Color.Lerp(pavement, roads[(int)after], .32f);
                }
                b.Road(a, e, paint, pavement, v, encounter);
                for (int side = 0; side < 2; side++)
                {
                    float sign = side == 0 ? -1 : 1;
                    {
                        b.finish = 0;
                        if (road == Surface.Asphalt)
                        {
                            void stripe(float start, float end, float width, Color color)
                            {
                                var h = up * .015f;
                                b.Quad(
                                    a.At(start - width) + h,
                                    e.At(end - width) + h,
                                    e.At(end + width) + h,
                                    a.At(start + width) + h,
                                    color
                                );
                            }
                            stripe(sign * (a.half - .27f), sign * (e.half - .27f), .053f, Hex(0xece0cb));
                            if (side == 0 && n % 5 < 2)
                                stripe(0, 0, .065f, Hex(0xffda78));
                        }
                    }
                    var green = Grass(a.s);
                    for (int k = 0; k < BandCount - 1; k++)
                    {
                        Vector3 l = land[side, n, k],
                            r = land[side, n, k + 1],
                            l2 = land[side, n + 1, k],
                            r2 = land[side, n + 1, k + 1];
                        if (side == 0)
                        {
                            (l, r) = (r, l);
                            (l2, r2) = (r2, l2);
                        }
                        b.finish = 3;
                        var shoulder = road == Surface.Asphalt ? Hex(0xae967c) : paint;
                        Color color = green;
                        if ((service || stamp >= 0 && plan.card.Clue) && side == 1 && n >= 12 && n < 36 && k < 5)
                        {
                            var c = service ? Hex(0x858489) : Hex(0xc69b60);
                            b.Quad(l, l2, r2, r, c);
                            continue;
                        }
                        if (k < 3)
                        {
                            float mix = .18f * Sin((a.s % 2048) * .16f + sign * .86f) + rng.R(-.15f, .15f);
                            Color edge = shoulder * (road == Surface.Asphalt ? .89f : .82f);
                            Color middle = Color.Lerp(shoulder, green, Clamp01(.34f + mix));
                            Color joint = Color.Lerp(shoulder, green, Clamp01(.73f + mix));
                            Color inner =
                                k == 0 ? edge
                                : k == 1 ? middle
                                : joint;
                            Color outer =
                                k == 0 ? middle
                                : k == 1 ? joint
                                : green;
                            b.Patch(
                                land[side, n, k],
                                land[side, n, k + 1],
                                land[side, n + 1, k + 1],
                                land[side, n + 1, k],
                                inner,
                                outer,
                                0,
                                1,
                                0,
                                1
                            );
                            b.Shoulder(a, e, (int)sign, bands[k], bands[k + 1], encounter);
                            continue;
                        }
                        float stripeTone = 1 + .033f * Sin((a.s % 2048) * .081f + side + k * .64f);
                        color *= rng.R(.98f, 1.016f) * stripeTone;
                        b.Tri(l, l2, r2, color);
                        b.Tri(l, r2, r, color * rng.R(.978f, 1.025f));
                    }
                }
            }
            b.finish = 0;
        }
    }
}
