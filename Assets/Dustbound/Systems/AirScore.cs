using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One instance per local drive. No reward comes from a remote pose, a timer
    // running in photo mode, or the designed length of a gap.
    public sealed class AirScore
    {
        public const float Minimum = .35f;
        public const float Display = 2.45f;
        public int Points { get; private set; }
        public int Count { get; private set; }
        public int LastPoints { get; private set; }
        public float LastTime { get; private set; }
        public float LastSpan { get; private set; }
        public float Longest { get; private set; }
        public float Farthest { get; private set; }
        public float Seconds { get; private set; }
        public float Span => travel.magnitude;
        public float Receipt { get; private set; }
        public bool Flying => Seconds >= Minimum - .0001f && travel.sqrMagnitude >= 36;
        public bool Settling { get; private set; }

        Vector2 travel;
        float approach,
            peel,
            start,
            height,
            area,
            previousHeight;
        float stable,
            wait,
            landing;
        float lastBank = float.NegativeInfinity;

        public void Cancel()
        {
            approach = peel = Seconds = stable = wait = area = previousHeight = 0;
            travel = default;
            Settling = false;
        }

        public void Reset()
        {
            Cancel();
            Receipt = 0;
        }

        public void Step(float dt, RallyCar car, Location at, Career career)
        {
            Receipt = Max(0, Receipt - dt);
            int wheels = car.planted;
            // Keep the normal driving path free of extra physics queries.
            if (Seconds == 0 && wheels > 0)
            {
                if (!at.OnRoad || car.forward < 9 || Abs(car.angle) > 39)
                    approach = peel = 0;
                else if (wheels >= 3)
                {
                    approach = Min(.3f, approach + dt);
                    peel = 0;
                }
                else if ((peel += dt) > .22f)
                    approach = 0;
                return;
            }

            var body = car.body;
            if (
                approach < .16f
                || car.forward < 5
                || Abs(car.angle) > 48
                || !body
                || body.isKinematic
                || Abs(at.offset) > at.half + .65f
                || (body.rotation * Vector3.up).y < .69f
            )
            {
                Cancel();
                return;
            }

            float y = body.position.y;
            float s = at.distance;
            if (Seconds == 0)
            {
                if (!at.OnRoad || s < lastBank + 3 || car.forward < 9)
                {
                    Cancel();
                    return;
                }
                start = s;
                height = y;
            }
            if (!Settling)
            {
                // Trapezoidal integral above the takeoff plane. Subtract the
                // launch-to-touchdown chord at the end so downhill jumps count.
                if (Seconds > 0)
                {
                    area += (previousHeight + y - height) * .5f * dt;
                    previousHeight = y - height;
                }
                if (wheels == 0)
                {
                    var v = body.linearVelocity;
                    // Horizontal displacement integrates across world-origin shifts.
                    travel += new Vector2(v.x, v.z) * dt;
                    Seconds += dt;
                    if (s < start - .25f || Seconds > 4.5f || travel.sqrMagnitude > 240 * 240)
                        Cancel();
                    return;
                }

                float rise = area / Seconds - (y - height) * .5f;
                float arc = Seconds * Seconds;
                float span = Span;
                // Mean rise is g*t²/12 under gravity. Reject rail hang-ups,
                // micro hops, driving backwards, and discontinuous poses.
                if (
                    !Flying
                    || rise < .46f * arc
                    || rise > 1.22f * arc
                    || s - start < Max(4, span * .58f)
                    || s - start > span * 1.46f + 1
                    || !at.OnRoad
                    || Abs(car.angle) > 37
                )
                {
                    Cancel();
                    return;
                }
                Settling = true;
                landing = s;
            }

            wait += dt;
            stable = wheels >= 3 ? stable + dt : 0;
            if (wait > .86f || !at.OnRoad || s < landing - .2f || Abs(car.angle) > 37)
            {
                Cancel();
                return;
            }
            if (stable < .1599f)
                return;

            LastTime = RallyRun.Hundredths(Seconds) * .01f;
            LastSpan = Span;
            LastPoints = RoundToInt(100 * LastTime + .75f * LastSpan);
            Points += LastPoints;
            Count++;
            lastBank = s;
            Receipt = Display;
            Longest = Max(Longest, LastTime);
            Farthest = Max(Farthest, LastSpan);
            career.jumps++;
            career.airPoints += LastPoints;
            career.longestAir = Max(career.longestAir, LastTime);
            career.farthestAir = Max(career.farthestAir, LastSpan);
            Cancel();
        }
    }
}
