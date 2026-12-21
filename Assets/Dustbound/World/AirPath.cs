using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        // A bank can rise faster than an aircraft can turn. Survey the whole
        // pass once when it enters the active window. Lift the path gradually
        // on either side of a high spot. Sampling the resulting curve requires
        // no raycasts, allocations or frame history.
        const int Horizon = 24;

        readonly struct AirPath
        {
            readonly Vector3 start,
                drift,
                wobble;
            readonly float rise,
                rate;

            public AirPath(
                Vector3 anchor,
                Vector3 velocity,
                float climb,
                Vector3 sway = default,
                float frequency = 0
            )
            {
                start = anchor;
                drift = velocity;
                rise = climb;
                wobble = sway;
                rate = frequency;
            }

            public Vector3 Position(float t) => start + drift * t + up * (rise * t * t) + wobble * Sin(rate * t);

            public Vector3 Speed(float t) => drift + up * (2 * rise * t) + wobble * (rate * Cos(rate * t));
        }

        static float Ground(Vector3 p)
        {
            p.y = 160;
            return Physics.Raycast(
                p,
                Vector3.down,
                out var hit,
                325,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            )
                ? hit.point.y
                : -160;
        }

        void ClearTerrain(
            Rig actor,
            int station,
            in AirPath flight,
            float t,
            float interval,
            float radius,
            float height,
            ref Vector3 p,
            ref Vector3 v
        )
        {
            // Fixed multiplayer choreography and runway rolls already have
            // surveyed corridors. Local prop state cannot alter their poses.
            if (game.race != null)
                return;
            var heights = actor.clearance;
            if (actor.station != station)
            {
                actor.station = station;
                System.Array.Clear(heights, 0, heights.Length);
                int reach = CeilToInt(2.1f / interval);
                for (int i = 0; i < heights.Length; i++)
                {
                    float sample = (i - Horizon) * interval;
                    var point = flight.Position(sample);
                    if (point.y > 92)
                        continue;
                    var side = Vector3.Cross(up, flight.Speed(sample)).normalized * radius;
                    float top = Max(Ground(point), Max(Ground(point - side), Ground(point + side)));
                    float lift = top + height - point.y;
                    if (lift <= 0)
                        continue;
                    for (int j = Max(0, i - reach); j <= Min(heights.Length - 1, i + reach); j++)
                    {
                        float weight = 1 - SmoothStep(0, 1, Max(0, Abs(i - j) - 1) * interval / 2.1f);
                        heights[j] = Max(heights[j], weight * lift);
                    }
                }
            }

            // Interpolate both altitude and tangent to keep the nose aligned
            // with the corrected flight path, even during a tight climb.
            float u = Clamp(t / interval + Horizon, 1, heights.Length - 2);
            int k = Min(FloorToInt(u), heights.Length - 3);
            float f = u - k;
            float y = heights[k],
                next = heights[k + 1];
            float slope = .5f * (next - heights[k - 1]),
                end = .5f * (heights[k + 2] - y);
            float a = 2 * (y - next) + slope + end;
            float h = 3 * (next - y) - 2 * slope - end;
            float extra = y + f * (slope + f * (h + f * a));
            if (extra <= 0)
                return;
            p.y += extra;
            v.y += (slope + f * (2 * h + 3 * f * a)) / interval;
        }

        // Circling birds and balloons drift over a short oval. Raise the
        // whole orbit for clearance to avoid bobbing above individual rocks.
        void ClearOrbit(Rig actor, Knot row, Vector3 origin, float baseHeight, float depth, ref Vector3 p)
        {
            if (game.race != null)
                return;
            if (actor.station != row.s)
            {
                actor.station = row.s;
                float high = 0;
                for (int x = -2; x <= 2; x++)
                for (int z = -2; z <= 2; z++)
                {
                    var ground = origin + row.side * (x * 10) + row.fwd * (z * depth * .5f);
                    high = Max(high, Ground(ground) + 13 - row.p.y - baseHeight);
                }
                actor.clearance[0] = high;
            }
            p.y += actor.clearance[0];
        }
    }
}
