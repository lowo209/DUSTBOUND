using System.Collections.Generic;
using UnityEngine;
using static Dustbound.Itinerary;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Bounded ring of scenery, road and collision buffers. Geometry is local to each tile.
    public sealed class Highway : IGround
    {
        public readonly Itinerary plan;
        public readonly Look style;
        public readonly Transform parent;
        public int Count => track.Count;
        public int First => track[0].number;
        public int Last => track[track.Count - 1].number;
        readonly List<Sector> track = new(18);
        readonly Shapes builder = new();
        public int streamed,
            shifts;
        int tile,
            busyFrame = -1;
        bool pending;

        public Highway(Itinerary source, Look look)
        {
            plan = source;
            style = look;
            parent = new GameObject("Route " + source.seed).transform;
            for (int i = -4; i <= 10; i++)
                track.Add(new Sector(this, i, builder));
            Centre();
        }

        public void Regenerate()
        {
            parent.name = "Route " + plan.seed;
            for (int i = 0; i < Count; i++)
                track[i].Reuse(i - 4, i == 0 ? Vector3.zero : track[i - 1].End, builder);
            Centre();
        }

        void Centre()
        {
            streamed = shifts = tile = 0;
            pending = true;
            var delta = -track[4].origin;
            for (int i = 0; i < track.Count; i++)
                track[i].Shift(delta);
            for (int i = 1; i <= 7; i++)
            {
                track[i].Decorate(builder);
                if (Abs(i - 4) <= 2)
                    track[i].Decorate(builder);
            }
            Physics.SyncTransforms();
        }

        // Spread the scenery work over render frames. It runs in the distance,
        // hundreds of metres before the active physics window reaches a tile.
        public void Decorate(Vector3 position, int quality)
        {
            if (!pending || busyFrame == Time.frameCount)
                return;
            int closest = 999;
            Sector next = null;
            for (int i = 0; i < Count; i++)
            {
                var sector = track[i];
                int range = Abs(sector.number - tile);
                if (sector.stage == 2 || sector.stage == 1 && range > 4)
                    continue;
                int priority = range + sector.stage * 2;
                if (priority < closest)
                {
                    next = sector;
                    closest = priority;
                }
            }
            if (next == null)
            {
                pending = false;
                return;
            }
            next.Decorate(builder);
            next.Lod(position, tile, quality);
            busyFrame = Time.frameCount;
        }

        public Vector3 Tail => Count == 0 ? Vector3.zero : track[Count - 1].End;

        public void Dispose()
        {
            if (parent)
                parent.gameObject.SetActive(false);
            foreach (var sector in track)
                sector.Release();
            if (parent)
                Object.Destroy(parent.gameObject);
        }

        public void Hide(bool hide) => parent.gameObject.SetActive(!hide);

        public Vector3 Stream(float at, Vector3 car, int quality)
        {
            int previous = tile;
            tile = FloorToInt(at / Length);
            if (tile != previous)
                pending = true;
            if (tile > First + 4)
            {
                var old = track[0];
                track.RemoveAt(0);
                old.Reuse(Last + 1, Tail, builder);
                track.Add(old);
                streamed++;
                busyFrame = Time.frameCount;
                pending = true;
            }
            if (tile < First + 3)
            {
                var old = track[Count - 1];
                track.RemoveAt(Count - 1);
                old.Reuse(First - 1, Vector3.zero, builder);
                old.Shift(Vector3.ProjectOnPlane(track[0].origin - old.End, Vector3.up));
                track.Insert(0, old);
                streamed++;
                busyFrame = Time.frameCount;
                pending = true;
            }
            for (int i = 0; i < track.Count; i++)
            {
                var sector = track[i];
                // A teleport or a debugger may skip the distant loading window.
                if (sector.stage == 0 && Abs(tile - sector.number) < 3)
                    sector.Decorate(builder);
                sector.Lod(car, tile, quality);
            }
            if (Abs(car.z) < 1800 && Abs(car.x) < 1800)
                return Vector3.zero;
            Vector3 shift = new Vector3(-Round(car.x / 256) * 256, 0, -Round(car.z / 256) * 256);
            for (int i = 0; i < Count; i++)
                track[i].Shift(shift);
            shifts++;
            return shift;
        }

        public Knot Get(int s)
        {
            int n = Clamp(Div(s, Length) - First, 0, Count - 1);
            var sec = track[n];
            var k = sec.rows[Clamp((s - sec.number * Length) / Stride, 0, Steps)];
            k.p += sec.origin;
            return k;
        }

        public Vector3 Point(float distance)
        {
            int s = FloorToInt(distance / Stride) * Stride;
            return Vector3.Lerp(Get(s).p, Get(s + Stride).p, (distance - s) / Stride);
        }

        public Location Locate(Vector3 p)
        {
            float best = float.MaxValue;
            Location result = default;
            // The player is normally in slot 4 or 3. Establish an early distance
            // bound there before visiting the other 13 sectors.
            for (int jx = 0; jx < track.Count; jx++)
            {
                int q = jx < 5 ? 4 - jx : jx;
                Sector sector = track[q];
                Vector3 test = p - sector.origin;
                float z = Max(-test.z, test.z - sector.rows[Steps].p.z);
                if (z > 0 && z * z > best)
                    continue;
                float d = Max(0, Abs(test.x) - Length);
                if (d * d > best)
                    continue;
                for (int j = 0; j < Steps; j++)
                {
                    ref Knot a = ref sector.rows[j];
                    ref Knot b = ref sector.rows[j + 1];
                    float x = test.x - a.p.x,
                        y = test.z - a.p.z;
                    float dx = b.p.x - a.p.x,
                        dz = b.p.z - a.p.z;
                    float t = Clamp01((x * dx + y * dz) * .25f);
                    float u = x - t * dx,
                        v = y - t * dz;
                    float sq = u * u + v * v;
                    if (sq >= best)
                        continue;
                    best = sq;
                    result.distance = a.s + t * Stride;
                    result.offset = (x * dz - y * dx) * .5f;
                    result.p = sector.origin + Vector3.Lerp(a.p, b.p, t);
                    result.half = Lerp(a.half, b.half, t);
                }
            }
            return result;
        }

        public void RestoreProps()
        {
            for (int i = 0; i < track.Count; i++)
                track[i].roadside.Restore();
        }

        public void React(DustGame game, float dt)
        {
            int here = tile - First;
            for (int i = Max(0, here - 1); i <= Min(Count - 1, here + 2); i++)
            {
                var sector = track[i];
                if (sector.stage != 0)
                    sector.roadside.Step(game, sector.origin, sector.encounter, dt);
            }
        }

        public int NextService(float s)
        {
            if (plan.mode != EventType.FreeDrive && plan.mode != EventType.EndlessRally)
                return -1;
            int first = Max(0, FloorToInt(s / Length) - First);
            for (int i = first; i < Count && i <= first + 2; i++)
            {
                if (!track[i].service)
                    continue;
                int at = track[i].number * Length + 48;
                if (at - s >= -17 && at - s <= 139)
                    return at;
            }
            return -1;
        }

        public Encounter EventAt(float s)
        {
            int index = FloorToInt(s / Length) - First;
            return (uint)index < (uint)Count ? track[index].encounter : default;
        }

        public Encounter Ahead(float s, float speed)
        {
            // At least three seconds' notice even for the fastest upgraded car.
            float horizon = Clamp(46 + speed * 3.6f, 118, 340);
            int start = Max(0, FloorToInt(s / Length) - First);
            for (int i = start; i < Count; i++)
            {
                if (track[i].number * Length > s + horizon)
                    break;
                var e = track[i].encounter;
                if (e.Active && s <= e.at + e.Radius && e.at - s <= horizon)
                    return e;
            }
            return default;
        }

        public Surface Sample(Vector3 p) => Contact(p, out _, out _);

        public Surface Contact(Vector3 p, out Encounter encounter, out float strength)
        {
            var loc = Locate(p);
            encounter = loc.OnRoad ? EventAt(loc.distance) : default;
            strength = encounter.Active ? encounter.Coverage(loc.distance, loc.offset / loc.half) : 0;
            if (!loc.OnRoad && loc.offset > 0 && loc.offset < loc.half + 7.3f)
            {
                int tile = FloorToInt(loc.distance / Length);
                int i = tile - First;
                if ((uint)i < (uint)Count && track[i].service && Abs(loc.distance - tile * Length - 48) < 18)
                    return Surface.Asphalt;
            }
            return plan.SurfaceAt(FloorToInt(loc.distance), !loc.OnRoad);
        }

        public float Bend(float at, int range = 50) =>
            Mathf.DeltaAngle(plan.Heading((int)at), plan.Heading((int)at + range));
    }
}
