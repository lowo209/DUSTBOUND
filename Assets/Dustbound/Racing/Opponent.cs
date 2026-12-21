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

        public Opponent(Racer who, Pace level, int heat, int field = 1)
        {
            self = who;
            int id = who.slot;
            style = (Style)((id + heat) % 4);
            var rng = new Dice(81452 + heat * 47 + id * 233);
            // The front pair contest the shortcut and the jump. On rematches
            // they swap lines. A lone challenger can still set a qualifying time.
            choice = id switch
            {
                1 => (heat % 2 == 1 || field < 3) ? Fork.Tunnel : Fork.Jump,
                2 => heat % 3 == 2 ? Fork.Jump : Fork.Bridge,
                3 => heat % 2 == 1 ? Fork.Jump : Fork.Tunnel,
                _ => (Fork)((id + heat + 2) % 3),
            };
            float eagerness =
                style == Style.Attacker ? 1
                : style == Style.Explorer ? -1
                : 0;
            top =
                (
                    level == Pace.Club ? 42
                    : level == Pace.Rally ? 62
                    : 73
                )
                + eagerness * 1.35f
                + rng.R(-1.6f, 1.3f);
            corner =
                (
                    level == Pace.Club ? 10f
                    : level == Pace.Rally ? 14.45f
                    : 15.9f
                )
                + eagerness * .32f
                + rng.R(-.28f, .22f);
            stopping = (
                level == Pace.Club ? 7f
                : level == Pace.Rally ? 8.6f
                : 10f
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
                decision = .08f;
                Plan(heat, s, v, line, approach);
            }
            float ahead = Clamp(4.25f + v * .64f, 6, 42);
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
            var aim = Vector3.Slerp(car.transform.forward, velocity.normalized, InverseLerp(6, 15, v) * .68f);
            float angle = Clamp(Vector3.SignedAngle(aim, to, Vector3.up), -88, 88);
            float steer = Atan2(2 * car.spec.wheelbase * Sin(angle * Deg2Rad), ahead) * Rad2Deg;
            float maxSteer = Max(4.5f, car.spec.steer / (1 + .0078f * v * v));
            steer = Clamp(steer * 1.46f / maxSteer - car.body.angularVelocity.y * .10f, -1, 1);
            // Use the pedals and wheel to recover a slide even if the global
            // countersteer assist is disabled. Read roll relative to the bank
            // so that a fast, well-supported turn doesn't trigger a correction.
            steer += Max(0, .75f - car.assist) * Clamp(car.angle, -18, 18) * .38f / maxSteer;
            float lean = car.transform.right.y + track.Row((int)s, line).camber;
            float roll = Vector3.Dot(car.transform.forward, car.body.angularVelocity);
            if (Abs(lean) > .052f && lean * roll > 0 && car.planted > 0)
                steer = Lerp(steer, -Sign(lean), InverseLerp(.135f, .29f, Abs(lean + .19f * roll)));
            steer = Clamp(steer, -1, 1);
            float goal = Min(limit, desired);
            if (Abs(angle) > 32 && !approach)
                goal = Min(goal, 13);
            if (approach && s < j.at && s > j.at - 114)
                goal = Clamp(goal, 34.8f, 62f);
            float braking = Min(Clamp01((v - goal - .53f) * .41f), Clamp01(v * .4f));
            float gas = Clamp01(.17f + (goal - v) * .68f);
            if (v > 12)
            {
                float slide = InverseLerp(7, 17, Abs(car.angle));
                braking *= 1 - slide * .83f;
                gas *= 1 - slide * .69f;
            }
            return new DriveInput(steer, gas, braking);
        }

        void Plan(RaceHeat race, float s, float v, Fork line, bool approach)
        {
            var track = race.track;
            bool dividing = s > track.divide - 163 && s < track.divide + 84;
            bool joining = s > track.merge - 80 && s < track.merge + 168;
            bool tunnel = line == Fork.Tunnel && s > track.divide - 110 && s < track.merge + 90;
            var row = track.Row((int)s + 47, line);
            float cap = Min(
                row.half - 1.95f,
                tunnel ? 1.77f
                    : dividing || joining ? 3.29f
                    : approach ? 3.21f
                    : track.Divided(s) ? 4.1f
                    : 5.85f
            );
            float ideal = Clamp(preferred, -cap, cap);
            if (tunnel)
                ideal *= .04f;
            else if (!dividing && !joining && !approach)
                ideal *= .58f;
            if (!dividing && !joining && !approach && !tunnel)
                ideal = Lerp(ideal, Clamp(row.camber * 42, -3.1f, 3.1f), Abs(row.camber) * 9.5f);
            var hazard = race.events.Next(s, 147);
            float avoid = 0;
            if (hazard != null)
            {
                float ahead = hazard.at - s;
                avoid =
                    SmoothStep(0, 1, InverseLerp(141, 69, ahead)) * SmoothStep(0, 1, InverseLerp(-28, 0, ahead));
                ideal = Lerp(ideal, -hazard.side * (3.74f + (self.slot % 3) * 1.12f), avoid);
                if (avoid > .8f)
                    avoids++;
            }

            limit = top;
            if (race.contact)
                Overtake(race, s, v, line, cap, ideal, hazard, avoid);
            else
                target = ideal;
            // If another car has the clear lane, tuck behind it early.
            if (
                hazard != null
                && target * hazard.side > -1.7f
                && avoid > .34f
                && hazard.at - s > 32
                && Abs(self.car.angle) < 9
            )
                limit = Min(limit, Max(17, v - 2.45f));
            if (approach)
                target = Clamp(offset, -3.2f, 3.2f);

            // Read the bend in 16 m chords and work backwards from each apex.
            // Compare squared speeds so this costs just one square root per plan.
            float square = top * top;
            float cornering = 16 * self.car.spec.grip * corner;
            for (int j = 0; j <= 168; j += 7)
            {
                int at = (int)s + j;
                float arc = (track.Row(at, line).fwd - track.Row(at + 16, line).fwd).magnitude;
                float factor = track.Material(at, line) == Surface.Gravel ? .755f : 1;
                float margin = 29;
                track.PaceNotes(at, self.car.spec, ref factor, ref margin);
                float safe = cornering * factor / Max(.006f, arc);
                square = Min(square, safe + Max(0, j - margin) * stopping * 2);
            }
            desired = Sqrt(square);
            if (hazard != null)
                desired *= 1 - avoid * .025f;
            if (approach)
                desired = Clamp(desired, 35, 62f);
        }

        // Score the ideal path and seven alternatives. Project each nearby
        // driver into our lane only once per decision, including at the split.
        readonly float[] costs = new float[8];

        void Overtake(
            RaceHeat race,
            float s,
            float v,
            Fork line,
            float cap,
            float ideal,
            RaceEvents.Site hazard,
            float avoid
        )
        {
            float Lane(int k) => k == 7 ? ideal : cap * ((k - 3) / 3f);
            for (int k = 0; k < costs.Length; k++)
            {
                float test = Lane(k);
                costs[k] = Abs(test - ideal) * .67f + Abs(test - target) * .38f;
                if (hazard != null && test * hazard.side > -2.25f)
                    costs[k] += avoid * (13 + test * hazard.side);
            }

            var track = race.track;
            int leader = -1;
            float nearest = 20;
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
                if (ahead > danger || ahead < -4 && closing >= 0)
                    continue;
                var position = other.car.body.position;
                var path = track.Guide(other.Distance, line);
                float dx = Vector3.Dot(position - path, track.Row((int)other.Distance, line).side);
                float penalty = Max(.3f, 1 - Abs(ahead) / danger) * (Abs(ahead) < 7 ? 12 : 5.6f);
                for (int k = 0; k < costs.Length; k++)
                {
                    float test = Lane(k);
                    float overlap = 3.6f - Abs(test - dx);
                    if (overlap > 0)
                        costs[k] += overlap * penalty;
                    if (Abs(ahead) < 8 && (dx - offset) * (dx - test) < 0)
                        costs[k] += 48;
                }
                if (
                    ahead <= 0
                    || Abs(Vector3.Dot(position - self.car.body.position, self.car.transform.right)) >= 2.66f
                )
                    continue;
                if (ahead < nearest)
                {
                    nearest = ahead;
                    leader = i;
                }
                if (ahead < 7 + Max(closing, 0) * .91f + v * .105f)
                    limit = Min(limit, Max(4.8f, other.car.speed + (ahead - 8) * .89f));
            }

            int best = 0;
            for (int k = 1; k < costs.Length; k++)
                if (costs[k] < costs[best])
                    best = k;
            target = Clamp(Lane(best), -cap, cap);
            if (chasing >= 0 && race.grid[chasing].Distance < s - 3)
            {
                passes++;
                chasing = -1;
            }
            if (leader >= 0)
                chasing = leader;
        }
    }
}
