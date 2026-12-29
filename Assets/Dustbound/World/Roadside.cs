using System.Collections.Generic;
using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public enum Prop
    {
        Shrub,
        Marker,
        Fence,
        Sign,
        Crate,
        Barricade,
        Cactus,
        Cone,
        Barrel,
        Stone,
        Scree,
        Timber,
        Bale,
        Tractor,
        Sawlog,
        Arm,
        Brush,
        Reel,
        SnowBlock,
        Sledge,
        Gourd,
        Rook,
        Spare,
        Pennant,
    }

    public enum Reaction
    {
        Soft,
        Break,
        Move,
        Solid,
        Wildlife,
    }

    // One dynamic draw per near tile, no GameObject or collider for each small prop.
    // Large trees, walls, huts, guard rails and the tractor use full PhysX contacts.
    public sealed partial class Roadside
    {
        public readonly Shapes art = new();
        readonly Mesh mesh = new() { name = "Interactive verge" };
        readonly MeshRenderer renderer;
        readonly List<Vector3> position = new(4096),
            normal = new(4096);
        readonly List<Item> items = new(64);
        readonly List<Motion> moving = new(8);
        bool dirty,
            disturbed;
        float progress;
        int bent;
        public int Count => items.Count;
        public int Broken { get; private set; }

        // Competition sites are bounded to 64 props. The full mask is idempotent.
        public ulong Removed { get; private set; }
        public float Progress => progress;

        public struct Item
        {
            public Prop prop;
            public int first,
                end;
            internal int fracture;
            public Vector3 centre,
                half,
                offset,
                pivot;
            public Quaternion facing,
                start;
            public bool gone;
            public float lean,
                delay;
            public BoxCollider solid;
            public Vector3 rest;
            internal Vector3 shift;
            internal Quaternion turn;
            public Reaction Response =>
                prop switch
                {
                    Prop.Shrub => Reaction.Soft,
                    Prop.Cone or Prop.Barrel or Prop.Stone or Prop.Scree or Prop.Bale => Reaction.Move,
                    Prop.Tractor => Reaction.Solid,
                    Prop.Rook => Reaction.Wildlife,
                    Prop.Sawlog or Prop.Brush or Prop.Reel or Prop.Sledge or Prop.Gourd or Prop.Spare =>
                        Reaction.Move,
                    _ => Reaction.Break,
                };
        }

        public Item Get(int i) => items[i];

        public Roadside(Transform parent, Material paint)
        {
            var obj = new GameObject(mesh.name);
            obj.transform.SetParent(parent, false);
            mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.enabled = false;
        }

        public void Clear()
        {
            art.Clear();
            items.Clear();
            moving.Clear();
            renderer.enabled = false;
            dirty = disturbed = false;
            progress = 0;
            Broken = bent = 0;
            Removed = 0;
        }

        public void Show(bool state)
        {
            if (renderer.enabled != state)
                renderer.enabled = state;
        }

        public void Add(
            Prop prop,
            int first,
            Vector3 centre,
            Vector3 size,
            Quaternion facing = default,
            Vector3 offset = default,
            Vector3 pivot = default,
            Quaternion pose = default,
            BoxCollider solid = null,
            float delay = 0,
            int fracture = 0,
            float seconds = 0
        )
        {
            if (art.Count <= first)
                return;
            // The == operator measures orientation between unit quaternions.
            // Compare components when detecting the all-zero optional arguments.
            bool rotated = !pose.Equals(default(Quaternion));
            items.Add(
                new Item
                {
                    prop = prop,
                    first = first,
                    end = art.Count,
                    centre = centre,
                    half = size * .5f,
                    facing = facing.Equals(default(Quaternion)) ? Quaternion.identity : facing,
                    offset = offset,
                    pivot = pivot == default ? centre : pivot,
                    start = rotated ? pose : Quaternion.identity,
                    solid = solid,
                    rest = solid ? solid.transform.localPosition : default,
                    delay = delay,
                    fracture = fracture,
                    turn = Quaternion.identity,
                }
            );
            if (offset != Vector3.zero || rotated)
                moving.Add(new Motion(items.Count - 1, items[^1], seconds));
        }

        public void Build()
        {
            art.Apply(mesh);
            art.RestPose(position, normal);
            // Decoration may complete a frame after the main scenery.
            if (disturbed)
                for (int i = 0; i < items.Count; i++)
                    if (items[i].gone)
                        Hide(items[i]);
                    else if (items[i].lean > 0)
                        Bend(items[i]);
            Pose();
            Upload();
        }

        public void Restore()
        {
            if (!disturbed && progress == 0)
                return;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                item.gone = false;
                item.lean = 0;
                items[i] = item;
            }
            disturbed = false;
            progress = 0;
            Broken = bent = 0;
            Removed = 0;
            Build();
        }

        void TransformRange(in Item item, Vector3 pivot, Vector3 offset, Quaternion rot)
        {
            for (int i = item.first; i < item.end; i++)
            {
                position[i] = pivot + offset + rot * (art.Point(i) - pivot);
                normal[i] = rot * art.Normal(i);
            }
            dirty = true;
        }

        void Pose()
        {
            for (int i = 0; i < moving.Count; i++)
            {
                var path = moving[i];
                var item = items[path.index];
                if (item.gone)
                    continue;
                if (path.spill.seconds > 0)
                    Cast(ref item, path.spill);
                else if (item.prop == Prop.Scree)
                    Roll(ref item, path);
                else if (item.prop == Prop.Timber)
                    Topple(ref item);
                else
                {
                    float t = InverseLerp(item.delay, 1, SmoothStep(0, 1, progress));
                    float left = 1 - t;
                    var translation = item.offset * left;
                    var rotation = Quaternion.Slerp(Quaternion.identity, item.start, left);
                    if (item.prop == Prop.Bale)
                    {
                        translation.y += Abs(Sin(PI * 3 * t)) * left * .62f;
                        rotation = Quaternion.AngleAxis(500 * left, item.facing * Vector3.forward);
                    }
                    if (item.solid)
                        item.solid.transform.localPosition = item.rest + translation;
                    item.shift = translation;
                    item.turn = rotation;
                    TransformRange(item, item.pivot, translation, rotation);
                }
                items[path.index] = item;
            }
        }

        void Bend(in Item item)
        {
            TransformRange(
                item,
                item.centre - Vector3.up * item.half.y,
                Vector3.zero,
                Quaternion.AngleAxis(69 * SmoothStep(0, 1, Clamp01(item.lean / .61f)), item.offset)
            );
        }

        void Hide(in Item item)
        {
            for (int i = item.first; i < item.end; i++)
                position[i] = item.centre;
            dirty = true;
        }

        void Upload()
        {
            if (!dirty)
                return;
            mesh.SetVertices(position);
            mesh.SetNormals(normal);
            dirty = false;
        }

        static bool Touch(
            in Item item,
            Vector3 p,
            Vector3 right,
            Vector3 nose,
            float halfWidth,
            float halfLength,
            out Vector3 hit
        )
        {
            hit = default;
            var delta = item.centre - p;
            if (delta.sqrMagnitude > 64 || Abs(delta.y) > .54f + item.half.y)
                return false;
            // Oriented horizontal separating axes, followed by a closest contact
            // on the car. A long roadside fence cannot catch an adjacent lane.
            Vector3 axis = item.facing * Vector3.right,
                edge = item.facing * Vector3.forward;
            float x = Vector3.Dot(delta, right),
                z = Vector3.Dot(delta, nose);
            float a = Abs(Vector3.Dot(axis, right)),
                b = Abs(Vector3.Dot(edge, right));
            float c = Abs(Vector3.Dot(axis, nose)),
                d = Abs(Vector3.Dot(edge, nose));
            if (
                Abs(x) > halfWidth + item.half.x * a + item.half.z * b
                || Abs(z) > halfLength + item.half.x * c + item.half.z * d
                || Abs(Vector3.Dot(delta, axis)) > item.half.x + halfWidth * a + halfLength * c
                || Abs(Vector3.Dot(delta, edge)) > item.half.z + halfWidth * b + halfLength * d
            )
                return false;
            hit = p + right * Clamp(x, -halfWidth, halfWidth) + nose * Clamp(z, -halfLength, halfLength);
            return true;
        }

        public void Step(DustGame game, Vector3 origin, Encounter site, float dt)
        {
            float gap = site.at - game.loc.distance;
            if (moving.Count > 0 && progress < 1)
            {
                if (site.Duration > 0)
                {
                    float time = site.Duration;
                    float speed = Clamp(game.car.speed, 11, 66);
                    float lead =
                        site.kind == Incident.Flock
                            ? Max(33, 6 + speed * 1.28f)
                            : Max(32, 9 + speed * Max(1.46f, .805f * time));
                    if (progress == 0 && gap < site.Radius + 1)
                        Advance(game, origin, 1, false);
                    else if (progress > 0 || gap <= lead)
                        Advance(game, origin, progress + dt / time, gap > -site.Radius);
                }
                else if (site.kind is Incident.Timber or Incident.Rockfall)
                {
                    bool timber = site.kind == Incident.Timber;
                    float duration = timber ? FirSeconds : SlideSeconds;
                    float lead = (timber ? 10 : 16) + Clamp(game.car.speed, 11, 68) * duration;
                    // Arrival triggers the failure once. From that moment on,
                    // elapsed physics time drives it even if the driver stops.
                    if (progress == 0 && gap < site.Radius + 5)
                        Advance(game, origin, 1, false);
                    else if (progress > 0 || gap <= lead)
                        Advance(game, origin, progress + dt / duration, gap > -site.Radius);
                }
                else
                    Advance(game, origin, InverseLerp(90, 23, gap), gap > 6);
            }
            Interact(game, origin, game.car, dt);
        }

        public void Advance(DustGame game, Vector3 origin, float t, bool effects)
        {
            if (moving.Count == 0 || t <= progress || progress >= 1)
                return;
            float previous = progress;
            progress = Clamp01(t);
            Pose();
            if (effects)
                Impulses(game, origin, previous);
            Upload();
        }

        public uint SharedContact(Vector3 at, Quaternion rotation, Machine spec)
        {
            Vector3 p = at + rotation * Vector3.up * .48f;
            Vector3 side = rotation * Vector3.right,
                forward = rotation * Vector3.forward;
            uint mask = 0;
            for (int i = 0; i < items.Count && i < 32; i++)
            {
                var item = items[i];
                if (item.gone || item.Response is Reaction.Solid or Reaction.Soft or Reaction.Wildlife)
                    continue;
                if (Touch(item, p, side, forward, spec.track * .5f + .09f, spec.length * .5f, out _))
                    mask |= 1U << i;
            }
            return mask;
        }

        static float ImpactLoss(Prop prop) =>
            prop switch
            {
                Prop.Timber => .21f,
                Prop.Sawlog or Prop.Reel => .105f,
                Prop.SnowBlock or Prop.Arm or Prop.Sledge => .074f,
                Prop.Spare => .053f,
                Prop.Pennant => .021f,
                Prop.Gourd => .016f,
                Prop.Scree => .14f,
                Prop.Bale => .083f,
                Prop.Fence or Prop.Crate => .04f,
                Prop.Barricade or Prop.Barrel or Prop.Sign => .022f,
                _ => .006f,
            };

        // Competition sites use world-space vertices. Replay the first
        // confirmed impact once. Debris is cosmetic and never becomes a hazard.
        public void ApplyShared(DustGame game, uint mask, ulong struckBy, int local)
        {
            uint fresh = mask & ~(uint)Removed;
            if (fresh == 0)
                return;
            var car = game.car;
            Vector3 at = car.body.position;
            for (int i = 0; i < items.Count && i < 32; i++)
            {
                if ((fresh & (1U << i)) == 0)
                    continue;
                var item = items[i];
                bool mine = ((struckBy >> (2 * i)) & 3) == (ulong)local;
                var delta = item.centre - at;
                if (delta.sqrMagnitude > 95 * 95)
                    continue;
                Vector3 travel = mine ? car.body.linearVelocity : item.facing * Vector3.forward * 24;
                if (mine && !car.body.isKinematic && delta.sqrMagnitude < 32 * 32)
                {
                    float kick = Min(car.speed * ImpactLoss(item.prop), 10);
                    car.body.AddForce(-travel.normalized * kick, ForceMode.VelocityChange);
                    if (kick >= 1.6f)
                    {
                        var point = at + Vector3.ClampMagnitude(delta, car.spec.length * .5f);
                        car.Impact(point, -travel.normalized, kick, true);
                    }
                }
                var launch = travel * .36f + Vector3.up * Clamp(travel.magnitude * .24f, 1.3f, 6.8f);
                if (item.Response == Reaction.Move)
                    game.pieces.Part(
                        art,
                        item.first,
                        item.end,
                        item.centre,
                        item.centre,
                        Quaternion.identity,
                        item.prop == Prop.Scree ? launch * .46f : launch,
                        item.prop == Prop.Scree ? item.half.y : Clamp(Min(item.half.x, item.half.z), .075f, .44f),
                        spinScale: item.prop == Prop.Scree ? .39f : 1
                    );
                else
                    game.pieces.Chips(item.centre, launch, Hex(0xc3854a), 4, .72f, true);
                game.Disturb(item.prop, item.centre, travel);
            }
            RemoveShared(mask);
        }

        public void RemoveShared(ulong mask)
        {
            ulong diff = mask & ~Removed;
            if (diff == 0)
                return;
            for (int i = 0; i < items.Count && i < 64; i++)
            {
                if ((diff & (1UL << i)) == 0)
                    continue;
                var item = items[i];
                item.gone = true;
                Hide(item);
                items[i] = item;
                Removed |= 1UL << i;
                disturbed = true;
                Broken++;
            }
            Upload();
        }

        public void Interact(DustGame game, Vector3 origin, RallyCar car, float dt, bool effects = true)
        {
            Vector3 local = car.body.position - origin;
            if (car.speed < .65f && bent == 0)
            {
                Upload();
                return;
            }
            var rot = car.body.rotation;
            Vector3 right = rot * Vector3.right,
                nose = rot * Vector3.forward;
            var centre = local + rot * Vector3.up * .48f;
            float width = car.spec.track * .5f + .09f,
                length = car.spec.length * .5f;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item.gone || item.Response is Reaction.Solid or Reaction.Wildlife)
                    continue;
                if (item.lean > 0)
                {
                    item.lean = Max(0, item.lean - dt);
                    if (item.lean == 0)
                        bent--;
                    if (item.lean < .61f)
                        Bend(item);
                    items[i] = item;
                    continue;
                }
                var contact = ContactPose(item);
                if (car.speed < .65f || !Touch(contact, centre, right, nose, width, length, out var hit))
                    continue;
                var velocity = car.body.linearVelocity;
                var travel = velocity.normalized;
                Vector3 world = origin + contact.centre;
                if (item.Response == Reaction.Soft)
                {
                    bent++;
                    item.offset = Vector3.Cross(Vector3.up, travel);
                    item.lean = .94f;
                    Bend(item);
                    game.Disturb(item.prop, world, velocity);
                }
                else
                {
                    item.gone = true;
                    Broken++;
                    if (i < 64)
                        Removed |= 1UL << i;
                    Hide(item);
                    var away = Vector3.ProjectOnPlane(world - (origin + hit), Vector3.up).normalized;
                    var launch =
                        velocity * .36f
                        + away * Min(car.speed * .23f, 4.2f)
                        + Vector3.up * Clamp(car.speed * .24f, 1.3f, 6.8f);
                    if (effects)
                    {
                        if (item.Response == Reaction.Move || item.prop == Prop.Sign || item.prop == Prop.Marker)
                            game.pieces.Part(
                                art,
                                item.first,
                                item.end,
                                item.centre,
                                world,
                                item.turn,
                                item.prop == Prop.Scree ? launch * Clamp(.53f / item.half.x, .41f, .84f) : launch,
                                item.prop == Prop.Scree
                                    ? item.half.y
                                    : Clamp(Min(item.half.x, item.half.z), .075f, .44f),
                                spinScale: item.prop == Prop.Scree ? .49f : 1
                            );
                        else
                        {
                            bool timber = item.prop == Prop.Timber;
                            if (timber && item.fracture > item.first)
                            {
                                var axis = item.facing * Vector3.forward;
                                for (int end = -1; end <= 1; end += 2)
                                {
                                    var mass = item.centre + axis * (item.half.z * .51f * end);
                                    var p = origin + item.pivot + item.turn * (mass - item.pivot);
                                    var speed = launch * (end < 0 ? .29f : .49f) + axis * end * 1.1f;
                                    game.pieces.Part(
                                        art,
                                        end < 0 ? item.first : item.fracture,
                                        end < 0 ? item.fracture : item.end,
                                        mass,
                                        p,
                                        item.turn,
                                        speed,
                                        end < 0 ? .34f : .57f,
                                        3.8f,
                                        spinScale: .16f
                                    );
                                }
                            }
                            game.pieces.Chips(
                                origin + hit,
                                launch,
                                item.prop == Prop.SnowBlock ? Hex(0xd7e9f4)
                                    : item.prop == Prop.Arm ? Hex(0xf8a047)
                                    : item.prop == Prop.Pennant ? Hex(0xc53021)
                                    : timber ? Hex(0x825131)
                                    : item.prop == Prop.Cactus ? Hex(0x458456)
                                    : Hex(0xc3854a),
                                car.speed > 12 ? 5
                                    : car.speed > 3 ? 3
                                    : 2,
                                timber ? 1.26f : .71f,
                                true
                            );
                        }
                    }
                    float loss = ImpactLoss(item.prop);
                    float kick = Min(car.speed * loss, 10);
                    if (!car.body.isKinematic)
                    {
                        car.body.AddForce(-travel * kick, ForceMode.VelocityChange);
                        if (kick >= 1.6f)
                            car.Impact(origin + hit, -travel, kick, true);
                    }
                    if (effects)
                        game.Disturb(item.prop, origin + hit, velocity);
                }
                disturbed = true;
                items[i] = item;
            }
            Upload();
        }

        public void Release() => Object.Destroy(mesh);
    }
}
