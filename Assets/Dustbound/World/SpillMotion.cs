using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One fixed-step clock for the visible mesh, contact test and first strike.
    // Motion is sampled from each item's release, so rewinding to the start
    // needs no rigid bodies, coroutines or per-instance animation objects.
    public sealed partial class Roadside
    {
        readonly struct Spill
        {
            public readonly float seconds,
                first,
                second,
                third;
            public readonly Vector3 normal,
                run,
                axis;
            readonly float height,
                release,
                spin,
                weight;

            public Spill(in Item item, float duration)
            {
                this = default;
                seconds = duration;
                normal = item.facing * Vector3.up;
                height = Max(.015f, Vector3.Dot(normal, item.offset));
                run = item.offset - normal * height;
                if (item.prop == Prop.Rook)
                {
                    first = item.delay + .04f;
                    return;
                }
                if (item.prop is Prop.Arm or Prop.Pennant)
                {
                    first = Lerp(item.delay, 1, .73f);
                    return;
                }
                if (item.prop == Prop.Sledge)
                {
                    axis = item.facing * Vector3.right;
                    float distance = Vector3.Dot(run, axis);
                    axis *= Sign(distance);
                    first = Lerp(item.delay, 1, Clamp(SledRamp.Start / Abs(distance), .44f, .92f));
                    return;
                }
                // Rotate by the length rolled divided by the rolling radius.
                var sideways = Vector3.Dot(run, item.facing * Vector3.right);
                bool axle = item.prop is Prop.Sawlog or Prop.Spare or Prop.Reel;
                axis = axle
                    ? item.facing * Vector3.forward * -Sign(sideways)
                    : Vector3.Cross(normal, run).normalized;
                spin = (axle ? Abs(sideways) : run.magnitude) * Rad2Deg / Max(.14f, item.half.y);
                weight = 4.905f * duration * duration;
                float fall = Sqrt(height / weight);
                // Logs, wheels and produce roll along the deck before leaving the lip.
                float ledge = item.prop switch
                {
                    Prop.Sawlog => .51f,
                    Prop.Reel => .92f,
                    Prop.Gourd => .87f,
                    Prop.Spare => .52f,
                    _ => 0,
                };
                // Traverse the deck and fall at constant horizontal speed, then coast to rest.
                float distanceToEdge = Min(.42f, ledge / Max(.01f, Abs(sideways)));
                float rollTime = distanceToEdge * (1 - item.delay + fall) / (2 - distanceToEdge);
                release = item.delay + Min(rollTime, Max(0, .84f - item.delay - fall));
                first = release + fall;
                float restitution = item.prop switch
                {
                    Prop.Spare => .56f,
                    Prop.Brush => .73f,
                    Prop.Gourd => .34f,
                    Prop.SnowBlock => .19f,
                    _ => .235f,
                };
                float hop = Min((.97f - first) / (1 + restitution), fall * restitution * 2);
                second = first + hop;
                third = second + hop * restitution;
            }

            public void Roll(in Item item, float phase, out Vector3 move, out Quaternion rot)
            {
                float t = Max(phase, item.delay);
                float y =
                    t < first ? height - weight * Max(t - release, 0) * Max(t - release, 0)
                    : t < second ? weight * (second - t) * (t - first)
                    : t < third ? weight * (third - t) * (t - second)
                    : 0;
                // Constant horizontal velocity in the first flight. Match that
                // velocity at contact, decelerate to zero on the road.
                float scale = Max(.01f, first - item.delay + .5f * (1 - first));
                float left =
                    t < first
                        ? 1 - (t - item.delay) / scale
                        : .5f * (1 - t) * (1 - t) / (Max(.01f, 1 - first) * scale);
                float tilt =
                    (item.prop is Prop.Spare or Prop.Gourd or Prop.Brush ? 12 : 4) * Sin((1 - left) * 19) * left;
                move = run * left + normal * y;
                rot = Quaternion.AngleAxis(tilt, run) * Quaternion.AngleAxis(spin * left, axis);
            }
        }

        // The runners glide over a convex crest and bridge the concave foot.
        // Elevation comes from the higher support point as the sled turns.
        void Sled(ref Item item, in Spill path)
        {
            float t = Max(progress, item.delay);
            float fraction = InverseLerp(item.delay, 1, path.first);
            float ramp = InverseLerp(item.delay, path.first, t);
            float coast = InverseLerp(path.first, 1, t);
            float left = t < path.first ? 1 - fraction * ramp * ramp : (1 - fraction) * (1 - coast) * (1 - coast);
            float x = SledRamp.Start - (1 - left) * Vector3.Dot(path.run, path.axis);
            var heading = Quaternion.Slerp(
                Quaternion.identity,
                item.start,
                SmoothStep(0, 1, InverseLerp(0, .64f, left))
            );
            var orientation = heading * item.facing;
            float reach =
                1.38f * Abs(Vector3.Dot(orientation * Vector3.forward, path.axis))
                + .545f * Abs(Vector3.Dot(orientation * Vector3.right, path.axis));
            float slope = Atan2(SledRamp.Surface(x + reach) - SledRamp.Surface(x - reach), 2 * reach);
            float dx = reach * Cos(slope),
                dy = reach * Sin(slope);
            float support = Max(SledRamp.Surface(x - dx) + dy, SledRamp.Surface(x + dx) - dy);
            if (Abs(x - SledRamp.Width) < dx)
                support = Max(support, SledRamp.Height + (x - SledRamp.Width) * Tan(slope));
            float bounce = .98f * coast * Max(0, .4f - coast);
            var tilt = Quaternion.AngleAxis(slope * Rad2Deg, Vector3.Cross(path.axis, path.normal));
            item.turn = tilt * heading;
            item.shift =
                path.run * left + path.normal * (support + bounce) + (tilt * path.normal - path.normal) * .67f;
        }

        void Cast(ref Item item, in Spill path)
        {
            float u = InverseLerp(item.delay, 1, progress);
            if (item.prop == Prop.Rook)
            {
                Flee(ref item, u, path.seconds);
                return;
            }
            if (item.prop is Prop.Arm or Prop.Pennant)
            {
                float fall = InverseLerp(item.delay, path.first, progress);
                float swing = 1 - fall * fall * (.72f + .28f * fall);
                if (progress >= path.first)
                {
                    float t = InverseLerp(path.first, 1, progress);
                    swing = Abs(Sin(t * PI * 2)) * (1 - t) * Exp(-t * 3) * .19f;
                }
                item.turn = Quaternion.Slerp(Quaternion.identity, item.start, swing);
            }
            else if (item.prop == Prop.Sledge)
            {
                // Pick up speed on the bank, scrub speed on the packed lane.
                Sled(ref item, path);
            }
            else
            {
                path.Roll(item, progress, out item.shift, out item.turn);
                // Ease into measured mesh support over the last quarter second of the fall.
                if (progress >= path.first - .12f && item.prop is Prop.SnowBlock or Prop.Gourd or Prop.Sawlog)
                {
                    float baseHeight = item.prop switch
                    {
                        Prop.SnowBlock => item.half.y * .92f,
                        Prop.Gourd => item.half.y * (.69f / .78f),
                        _ => item.half.y * .94f,
                    };
                    float amount =
                        progress < path.first
                            ? SmoothStep(0, 1, InverseLerp(path.first - .12f, path.first, progress))
                            : 1
                                - SmoothStep(
                                    0,
                                    1,
                                    InverseLerp(0, baseHeight, Vector3.Dot(item.shift, path.normal))
                                );
                    float support = Support(item, Quaternion.Inverse(item.turn) * path.normal);
                    item.shift += path.normal * ((support - baseHeight) * amount);
                }
            }
            TransformRange(item, item.pivot, item.shift, item.turn);
        }

        void Flee(ref Item item, float u, float seconds)
        {
            // Different launch delays fan out the flock. The two outer wing
            // panels trail their roots and fold on the return stroke.
            float t = u * seconds * (1 - item.delay);
            float flap = t * (31 + item.half.y * 13);
            float weight = Clamp01(t * 9);
            float lift = (.4f + .6f * SmoothStep(0, 1, u)) * u;
            var travel = item.offset * (u * (.65f + .35f * u));
            travel.y = item.offset.y * (u * 1.6f - .6f * u * u) + Sin(flap) * .046f * weight;
            float bank = 24 * Sin(u * 6.283f + item.delay * 56) * weight;
            var heading = item.facing * Quaternion.Euler(-18 * weight - 11 * Sin(PI * lift), 0, bank);
            var inverse = Quaternion.Inverse(item.facing);
            float wing = Lerp(-.41f, .97f * Sin(flap), weight);
            float tip = .42f * Sin(flap - .95f) * weight;
            float size = 1 - SmoothStep(0, 1, InverseLerp(.77f, 1, u));
            var pos = item.centre + travel;
            for (int i = item.first; i < item.end; i++)
            {
                var off = inverse * (art.Point(i) - item.centre);
                if (i >= item.fracture)
                {
                    float length = Abs(off.x);
                    float a = Min(length, .23f);
                    float b = length - a;
                    off.x = Sign(off.x) * (a * Cos(wing) + b * Cos(wing + tip));
                    off.y += a * Sin(wing) + b * Sin(wing + tip);
                }
                position[i] = pos + heading * off * size;
                normal[i] = heading * (inverse * art.Normal(i));
            }
            dirty = true;
        }
    }
}
