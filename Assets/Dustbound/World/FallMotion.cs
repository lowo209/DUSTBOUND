using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Geometry is built once in its resting pose. Every moving rock is sampled
    // from the same clock on all clients. Impacts don't depend on frame order.
    public sealed partial class Roadside
    {
        internal const float SlideSeconds = 2.44f;
        const float FirSeconds = 1.94f;
        const float Strike = .755f;
        const float Recoil = .896f;

        readonly struct Motion
        {
            public readonly int index;
            public readonly Vector3 normal,
                axis,
                run;
            public readonly float first,
                second,
                third,
                still,
                spin,
                height,
                wobble;

            public readonly Spill spill;

            public Motion(int id, in Item item, float seconds)
            {
                this = default;
                index = id;
                if (seconds > 0)
                    spill = new Spill(item, seconds);
                if (item.prop != Prop.Scree)
                    return;
                normal = item.facing * Vector3.up;
                height = Max(.2f, Vector3.Dot(normal, item.offset));
                run = item.offset - normal * height;
                axis = Vector3.Cross(run, normal).normalized;
                float radius = item.half.x / .91f;
                var r = new Dice(107 * id + RoundToInt(1000 * radius));
                wobble = r.R(-32, 32);
                spin = run.magnitude * Rad2Deg / radius * r.R(.77f, 1.08f);
                float flight = Sqrt(2 * height / 9.81f) / SlideSeconds;
                first = item.delay + flight;
                // The coefficient of restitution varies with the size and cut
                // of a block. Leave time for the final skid even on tall faces.
                float hop = Min((.935f - first) * .67f, flight * r.R(.41f, .59f));
                second = first + hop;
                third = second + hop * .39f;
                still = Min(1, third + .097f);
            }

            // Arc with an initial upward velocity chosen to land after span.
            static float Bounce(float u, float span) =>
                4.905f * SlideSeconds * SlideSeconds * span * span * u * (1 - u);

            public void Stone(float phase, float delay, out Vector3 shift, out Quaternion turn)
            {
                // Three free flights with successively smaller horizontal and
                // vertical impulses. The last portion rolls to a stop on a flat.
                float left,
                    lift;
                if (phase < first)
                {
                    float t = InverseLerp(delay, first, phase);
                    // A short slip out of the lip, then constant lateral speed.
                    float launch = t < .17f ? t * t / .34f : t - .085f;
                    left = 1 - .722f * launch / .915f;
                    lift = height * (1 - t * t);
                }
                else if (phase < second)
                {
                    float t = InverseLerp(first, second, phase);
                    left = .278f - .181f * t;
                    lift = Bounce(t, second - first);
                }
                else if (phase < third)
                {
                    float t = InverseLerp(second, third, phase);
                    left = .097f - .047f * t;
                    lift = Bounce(t, third - second);
                }
                else
                {
                    float t = 1 - InverseLerp(third, still, phase);
                    left = .05f * t * t;
                    lift = 0;
                }
                shift = run * left + normal * lift;
                turn =
                    Quaternion.AngleAxis(-left * spin, axis)
                    * Quaternion.AngleAxis(wobble * Sin(left * 5.3f), normal);
            }
        }

        // Match the lowest facet to the contact plane, even as the block rolls
        // over a corner. These are small closed meshes, in the same sector space.
        float Support(in Item item, Vector3 n)
        {
            float h = 0;
            for (int i = item.first; i < item.end; i++)
                h = Max(h, Vector3.Dot(item.centre - art.Point(i), n));
            return h;
        }

        void Roll(ref Item item, in Motion path)
        {
            path.Stone(progress, item.delay, out item.shift, out item.turn);
            float contact = Support(item, Quaternion.Inverse(item.turn) * path.normal);
            float u = InverseLerp(item.delay, path.first, progress);
            // Once airborne, rotate about the centre of mass. Only lift the
            // body onto a facet when the block is near a supporting surface.
            float support = item.half.y;
            float correction = contact - support;
            if (progress < path.first)
                correction *= 1 - SmoothStep(0, 1, Min(u, 1 - u) * 7);
            else
                correction *=
                    1 - SmoothStep(0, 1, InverseLerp(0, support * .8f, Vector3.Dot(item.shift, path.normal)));
            item.shift += path.normal * correction;
            TransformRange(item, item.centre, item.shift, item.turn);
        }

        // Fall about a splintering hinge. The lower stem accelerates as its
        // centre of mass moves out, while the crown initially lags behind.
        void Topple(ref Item item)
        {
            var axis = item.facing * Vector3.forward;
            var hinge = Vector3.Cross(axis, Vector3.up).normalized;
            float sweep = Vector3.Angle(axis, Vector3.up);
            float t = InverseLerp(item.delay, Strike, progress);
            float fold = .16f * t + .43f * t * t + .41f * t * t * t;
            float split = SmoothStep(0, 1, InverseLerp(0, item.delay, progress));
            float angle = (sweep - 2.1f - 6.4f * split) * (1 - fold);
            float lift = 0;
            if (progress >= Strike && progress < Recoil)
            {
                float u = InverseLerp(Strike, Recoil, progress);
                lift = 4 * u * (1 - u) * 3.95f;
            }
            else if (progress >= Recoil)
            {
                float u = InverseLerp(Recoil, 1, progress);
                lift = 4 * u * (1 - u) * .74f;
            }
            float lag = Sin(PI * t) * 3.4f + 3.1f * t * t;
            if (progress >= Strike)
            {
                float u = InverseLerp(Strike, 1, progress);
                lag = 3.1f * Cos(u * 4 * PI) * Exp(-4 * u) * (1 - u);
            }
            item.turn = Quaternion.AngleAxis(angle + lift, hinge);
            var crown = Quaternion.AngleAxis(angle + lift + lag, hinge);
            float span = 2 * item.half.z;
            var joint = axis * (span * .34f);
            Vector3 elbow = item.pivot + item.turn * joint;
            // Keep the low branches above the ground. Their tips fold into
            // the foliage as they compress under the weight of the trunk.
            float crush = SmoothStep(0, 1, InverseLerp(.86f, 1, t));
            for (int i = item.first; i < item.end; i++)
            {
                var off = art.Point(i) - item.pivot;
                float along = Vector3.Dot(off, axis) / span;
                float bend = SmoothStep(0, 1, InverseLerp(.31f, .81f, along));
                var p = Vector3.Lerp(item.pivot + item.turn * off, elbow + crown * (off - joint), bend);
                float floor = Lerp(item.pivot.y - .37f, item.pivot.y + axis.y * span - .18f, along);
                if (p.y < floor + .11f)
                    p.y = Lerp(p.y, Max(floor, p.y * .31f + (floor + .11f) * .69f), crush);
                position[i] = p;
                var n = art.Normal(i);
                normal[i] = Vector3.Lerp(item.turn * n, crown * n, bend);
            }
            dirty = true;
        }

        // Use the visible location for local impacts. A raised treetop does
        // not block the lane below it. Network races use the settled boxes.
        static Item ContactPose(in Item item)
        {
            if (item.prop is not (Prop.Scree or Prop.Timber) && item.prop < Prop.Sawlog && item.prop != Prop.Bale)
                return item;
            Item active = item;
            active.centre += item.shift;
            if (item.prop >= Prop.Sawlog)
            {
                if (item.prop is Prop.Pennant or Prop.Arm)
                {
                    active.centre = item.pivot + item.turn * (item.centre - item.pivot);
                    active.facing = item.turn * item.facing;
                }
                else if (item.prop == Prop.Sledge)
                    active.facing = item.turn * item.facing;
            }
            if (item.prop == Prop.Timber)
            {
                active.facing = item.turn * item.facing;
                var dir = active.facing * Vector3.forward;
                active.half.z = Min(item.half.z, .57f / Max(.001f, dir.y));
                active.centre = item.pivot + dir * active.half.z;
            }
            return active;
        }

        void Impulses(DustGame game, Vector3 origin, float previous)
        {
            for (int j = 0; j < moving.Count; j++)
            {
                var path = moving[j];
                var item = items[path.index];
                if (item.gone)
                    continue;
                if (path.spill.seconds > 0)
                {
                    if (previous < path.spill.first && progress >= path.spill.first)
                    {
                        var point = origin + ContactPose(item).centre;
                        var direction = -path.spill.run.normalized;
                        if (item.prop == Prop.Rook)
                        {
                            point = origin + item.centre;
                            direction = (item.facing * Vector3.forward);
                        }
                        else if (item.prop is not (Prop.Pennant or Prop.Arm))
                            point -= path.spill.normal * (item.half.y * .84f);
                        game.Spill(item.prop, point, direction);
                    }
                    continue;
                }
                if (item.prop == Prop.Timber)
                {
                    var axis = item.facing * Vector3.forward;
                    if (previous < item.delay && progress >= item.delay)
                        game.pieces.Chips(
                            origin + item.pivot,
                            axis * 1.6f + Vector3.up,
                            Ink.Hex(0xd8a261),
                            5,
                            .43f,
                            true
                        );
                    if (previous < Strike && progress >= Strike)
                    {
                        game.Landing(origin + item.centre, true, axis, 1);
                        game.pieces.Chips(
                            origin + item.centre + axis * (item.half.z * .53f),
                            axis * 2,
                            Ink.Hex(0x5c7738),
                            4,
                            .13f
                        );
                    }
                    if (previous < Recoil && progress >= Recoil)
                        game.Landing(origin + item.centre + axis * (item.half.z * .65f), true, axis, .34f);
                    continue;
                }
                if (item.prop != Prop.Scree)
                    continue;
                var down = -path.run.normalized;
                float size = Clamp(item.half.x * 1.53f, .52f, 1.25f);
                Vector3 p = origin + item.centre - path.normal * item.half.y;
                if (previous < item.delay && progress >= item.delay)
                    game.Landing(p + item.offset, false, down, size * .27f);
                if (previous < path.first && progress >= path.first)
                {
                    var hit = p + path.run * .278f;
                    game.Landing(hit, false, down, size);
                    if (size > .68f)
                        game.pieces.Chips(hit + path.normal * .16f, down * 3.1f, Ink.Hex(0x736658), 3, .14f);
                }
                if (previous < path.second && progress >= path.second)
                    game.Landing(p + path.run * .097f, false, down, size * .37f);
            }
        }
    }
}
