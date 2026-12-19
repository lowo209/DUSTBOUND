using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Steering, pedals and handbrake are the only outputs. Pace changes the
    // driver's confidence and braking points, never horsepower or tyre grip.
    public sealed class Opponent
    {
        public readonly Style style;
        public readonly Fork choice;
        public int passes,
            avoids;
        public float decision,
            target,
            desired,
            offset;
        readonly Racer self;
        readonly float top,
            corner,
            stopping,
            preferred,
            patience;
        float limit;
        int chasing = -1;

        public Opponent(Racer who, Pace level, int heat)
        {
            self = who;
            int id = who.slot;
            style = (Style)((id + heat) % 4);
            var rng = new Dice(81452 + heat * 47 + id * 233);
            choice = ((id + 2 * (heat % 3)) % 7) switch
            {
                0 or 3 => Fork.Tunnel,
                1 or 5 => Fork.Jump,
                _ => Fork.Bridge,
            };
            float eagerness =
                style == Style.Attacker ? 1
                : style == Style.Explorer ? -1
                : 0;
            top =
                (
                    level == Pace.Club ? 29
                    : level == Pace.Rally ? 36
                    : 43
                )
                + eagerness * 1.35f
                + rng.R(-1.6f, 1.3f);
            corner =
                (
                    level == Pace.Club ? 5.36f
                    : level == Pace.Rally ? 7.51f
                    : 9.12f
                )
                + eagerness * .32f
                + rng.R(-.28f, .22f);
            stopping = (
                level == Pace.Club ? 4.7f
                : level == Pace.Rally ? 6.28f
                : 7.34f
            );
            preferred = who.GridX * .79f + rng.R(-.96f, .96f);
            patience =
                style == Style.Attacker ? .32f
                : style == Style.Precise ? .62f
                : .49f;
            offset = target = who.GridX;
            decision = who.slot * .008f;
            desired = limit = top;
        }

        public void Reset()
        {
            target = offset = self.Lane;
            decision = 0;
            chasing = -1;
        }

        public DriveInput Drive(RaceHeat heat, float dt)
        {
            var car = self.car;
            float s = self.Distance,
                v = car.speed;
            var track = heat.track;
            Fork line = self.committed ? self.route : choice;
            var j = track.jump;
            bool approach = line == Fork.Jump && s > j.at - 149 && s < j.Far + 98;
            if ((decision -= dt) <= 0)
            {
                decision = .1f;
                Plan(heat, s, v, line, approach);
            }
            float ahead = Clamp(4 + v * .63f, 6, 25);
            offset = MoveTowards(
                offset,
                target,
                dt
                    * (
                        approach ? 2.36f
                        : style == Style.Attacker ? 6.6f
                        : 5.52f
                    )
            );
            var to = track.Guide(s + ahead, line, offset) - car.body.position;
            to.y = 0;
            var velocity = Vector3.ProjectOnPlane(car.body.linearVelocity, Vector3.up);
            var aim = Vector3.Slerp(car.transform.forward, velocity.normalized, InverseLerp(6, 15, v) * .62f);
            float angle = Clamp(Vector3.SignedAngle(aim, to, Vector3.up), -88, 88);
            float steer = Atan2(2 * car.spec.wheelbase * Sin(angle * Deg2Rad), ahead) * Rad2Deg;
            float maxSteer = Max(4.5f, car.spec.steer / (1 + .0078f * v * v));
            steer = Clamp(steer * 1.14f / maxSteer - car.body.angularVelocity.y * .11f, -1, 1);
            float goal = Min(limit, desired);
            if (Abs(angle) > 32 && !approach)
                goal = Min(goal, 13);
            if (approach && s < j.at && s > j.at - 114)
                goal = Clamp(goal, 34.8f, 42.4f);
            return new DriveInput(
                steer,
                Clamp01(.17f + (goal - v) * .68f),
                Min(Clamp01((v - goal - .55f) * .41f), Clamp01(v * .4f))
            );
        }

        void Plan(RaceHeat race, float s, float v, Fork line, bool approach)
        {
            var track = race.track;
            bool dividing = s > track.divide - 163 && s < track.divide + 84;
            bool joining = s > track.merge - 80 && s < track.merge + 168;
            bool tunnel = line == Fork.Tunnel && s > track.divide - 110 && s < track.merge + 90;
            var row = track.Row((int)s + 23, line);
            float cap = Min(
                row.half - 1.95f,
                tunnel ? 2.59f
                    : dividing || joining ? 3.85f
                    : approach ? 3.21f
                    : 7.28f
            );
            float ideal = Clamp(preferred, -cap, cap);
            if (tunnel)
                ideal *= .58f;
            if (!dividing && !joining && !approach && !tunnel && style != Style.Defender)
                ideal = Lerp(ideal, Clamp(row.camber * 39, -3.3f, 3.3f), Abs(row.camber) * 5.45f);
            var hazard = race.events.Next(s, 133);
            float avoid = 0;
            if (hazard != null)
            {
                float ahead = hazard.at - s;
                avoid =
                    SmoothStep(0, 1, InverseLerp(123, 62, ahead)) * SmoothStep(0, 1, InverseLerp(-28, 0, ahead));
                ideal = Lerp(ideal, -hazard.side * (3.74f + (self.slot % 3) * 1.12f), avoid);
                if (avoid > .8f)
                    avoids++;
            }

            // Evaluate a few parallel lines once per tenth of a second. A faster
            // closing car has a longer look-ahead. Also reserve space alongside.
            limit = top;
            if (race.contact)
            {
                float best = float.MaxValue;
                int leader = -1;
                float nearest = 100;
                for (int k = -3; k <= 4; k++)
                {
                    float test = k == 4 ? ideal : cap * (k / 3f);
                    float cost = Abs(test - ideal) * .67f + Abs(test - target) * .39f;
                    if (hazard != null && test * hazard.side > -2.25f)
                        cost += avoid * (13 + test * hazard.side);
                    for (int i = 0; i < race.grid.Length; i++)
                    {
                        var other = race.grid[i];
                        if (other == self || !other.Racing || other.grace > 0)
                            continue;
                        float ahead = other.Distance - s;
                        if (ahead < -9 || ahead > 51)
                            continue;
                        if (self.committed && other.committed && self.route != other.route && s < track.merge - 38)
                            continue;
                        float closing = v - other.car.speed;
                        float danger = Clamp(10 + v * patience + Max(closing, 0) * 1.43f, 12, 51);
                        if (ahead > danger)
                            continue;
                        if (ahead < -4 && closing >= 0)
                            continue;
                        var path = track.Guide(other.Distance, line);
                        var axis = track.Row((int)other.Distance, line).side;
                        float dx = Vector3.Dot(other.car.body.position - path, axis);
                        float separation = Abs(test - dx);
                        float separationNow = Abs(
                            Vector3.Dot(other.car.body.position - self.car.body.position, self.car.transform.right)
                        );
                        if (separation < 3.6f)
                            cost +=
                                (3.6f - separation)
                                * Max(.3f, 1 - Abs(ahead) / danger)
                                * (Abs(ahead) < 7 ? 12 : 5.6f);
                        if (Abs(ahead) < 8 && (dx - offset) * (dx - test) < 0)
                            cost += 48;
                        if (k == 4 && ahead > 0 && separationNow < 2.66f)
                        {
                            if (ahead < nearest)
                            {
                                nearest = ahead;
                                leader = i;
                            }
                            if (ahead < 7 + Max(closing, 0) * .91f + v * .105f)
                                limit = Min(limit, Max(4.8f, other.car.speed + (ahead - 8) * .89f));
                        }
                    }
                    if (cost < best)
                    {
                        best = cost;
                        target = Clamp(test, -cap, cap);
                    }
                }
                if (chasing >= 0 && race.grid[chasing].Distance < s - 3)
                {
                    passes++;
                    chasing = -1;
                }
                if (leader >= 0 && nearest < 20)
                    chasing = leader;
            }
            else
                target = ideal;
            if (approach)
                target = Clamp(offset, -3.2f, 3.2f);

            desired = top;
            for (int j = 0; j <= 126; j += 7)
            {
                int at = (int)s + j;
                float arc = (track.Row(at, line).fwd - track.Row(at + 16, line).fwd).magnitude;
                float factor = track.Material(at, line) == Surface.Gravel ? .88f : 1;
                float safe = 16 * corner * factor / Max(.006f, arc);
                desired = Min(desired, Sqrt(safe + Max(0, j - 6) * stopping * 2));
            }
            if (hazard != null)
                desired *= 1 - avoid * .099f;
            if (approach)
                desired = Clamp(desired, 35, 42.4f);
        }
    }
}
