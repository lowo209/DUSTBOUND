using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        // Keep the wheels on the apron through the initial roll. Ease into
        // the climb before the far threshold, then turn across the course.
        void TakeOff(Knot row, float t)
        {
            float u = Max(0, t + 2.15f);
            float roll = Min(2.45f, u);
            float z = -30 + roll * (10 + 5.22f * roll) + Max(0, u - 2.45f) * 35.58f;
            float dz = 10 + 10.44f * roll;
            float airborne = Max(0, u - 1.17f);
            float vy = 10.4f * (1 - Exp(-airborne / .49f));
            float height = 1.365f + 10.4f * airborne - .49f * vy;
            float bank = Max(0, u - 1.54f);
            float vx = 29 * (1 - Exp(-bank / 1.49f));
            float x = -19.5f + 29 * bank - 1.49f * vx;
            var plane = planes[0];
            var location = row.p + row.side * x + row.fwd * z + up * height;
            var velocity = row.side * vx + up * vy + row.fwd * dz;
            float pitchUp = SmoothStep(0, 1, InverseLerp(.82f, 1.37f, u));
            float turn =
                SmoothStep(0, 1, InverseLerp(1.6f, 2.77f, u)) * (1 - SmoothStep(0, 1, InverseLerp(3.1f, 5.6f, u)));
            var orientation = Quaternion.LookRotation(velocity) * Quaternion.Euler(-3.1f * pitchUp, 0, -29 * turn);
            plane.Pose(location, orientation);
            Spin(plane);
            MotorAt(Motor.Propeller, location, u > 0 ? velocity : Vector3.zero, Lerp(.17f, .8f, Clamp01(u)));
        }

        void Spin(Rig plane) => plane.spin.localRotation = Quaternion.AngleAxis(clock * 1882, forward);

        void Fly(Knot row, float t, int sign, Show show)
        {
            if (t < -4.1f || t > 5.1f)
                return;
            bool wing = show == Show.Wing;
            bool team = show == Show.Team;
            bool duel = show == Show.Crossing;
            bool towing = show == Show.Tow;
            var terrain = game.race == null ? game.plan.Region(row.s) : Biome.Forest;
            bool strip = game.plan.card is { Secret: true, region: 0 } && game.race == null;
            float low =
                strip ? 11.1f
                : team && game.race == null ? 15.5f
                : terrain == Biome.Meadow || terrain == Biome.Desert ? 14
                : game.race != null ? 16
                : 20;
            if (wing || towing)
                low += 6;
            // The wingmen trail in echelon at different heights. A shallow
            // parabolic arc clears the trees on the approach and climb-out.
            int count =
                team ? 3
                : duel ? 2
                : 1;
            for (int i = 0; i < count; i++)
            {
                var plane = wing ? sailplane : planes[i];
                float f = t - (i > 0 && !duel ? .51f : 0);
                float speed =
                    wing ? 25
                    : towing ? 32
                    : team ? 48
                    : 42;
                float cross = sign * speed * (duel && i > 0 ? -1 : 1);
                float back =
                    wing || towing ? 8
                    : team ? 16
                    : 21;
                float rise =
                    strip ? 3.7f
                    : terrain == Biome.Alpine ? 10
                    : 5.7f;
                float h =
                    low
                    + (
                        i == 1 ? 3
                        : i == 2 ? 7
                        : 0
                    );
                var flight = new AirPath(
                    row.p
                        + up * h
                        + row.fwd
                            * (
                                i == 1 ? -18
                                : i == 2 ? 18
                                : 0
                            ),
                    row.side * cross - row.fwd * back,
                    rise
                );
                var pos = flight.Position(f);
                var vel = flight.Speed(f);
                if (!strip)
                    ClearTerrain(
                        plane,
                        row.s,
                        flight,
                        f,
                        wing ? .25f : .20f,
                        wing ? 12 : 7.25f,
                        towing ? 19
                            : wing ? 15
                            : 13,
                        ref pos,
                        ref vel
                    );
                float roll = sign * (wing ? -26 * Cos(1.23f * f) : 11 - 27 * Sin(f * 1.63f + i * .21f));
                if (show == Show.Roll)
                    roll += sign * 360 * SmoothStep(0, 1, InverseLerp(-1.28f, .61f, f));
                if (duel)
                    roll = (i == 0 ? 1 : -1) * sign * 43 * Sin(f * 1.63f);
                var rot = Quaternion.LookRotation(vel) * Quaternion.AngleAxis(roll, forward);
                if (towing)
                    Tow(plane, row.s, flight, f, pos - rot * forward * 5.86f);
                plane.Pose(pos, rot);
                if (wing)
                    continue;
                Spin(plane);
                MotorAt(Motor.Propeller, pos, vel, team ? .77f : .69f);
                if (
                    (team || duel || show == Show.Roll)
                    && Abs(f) < 2.6f
                    && detail > 0
                    && deltaTime > 0
                    && (pos - eye).sqrMagnitude < 225 * 225
                )
                {
                    Color tint =
                        i == 0 ? signal
                        : i == 1 ? cream
                        : Aqua;
                    fumes.Ribbon(i, pos - rot * forward * 5.2f, vel, tint, detail, deltaTime);
                }
            }
        }

        void Helicopter(Knot row, float t, int sign, Show show)
        {
            bool haul = show == Show.Load;
            bool rescue = show == Show.Rescue;
            var helicopter =
                haul ? lumber
                : rescue ? medic
                : news;
            float crossing = sign * (haul ? 12.3f : 17);
            float along = rescue ? 5.7f : 10.1f;
            float dip = haul ? 2.82f : 2.05f;
            float height =
                haul ? 19.2f
                : rescue ? 18
                : 16;
            float offset = Sin(t * .85f);
            float sway = Cos(t * .85f);
            var flight = new AirPath(
                row.p + up * height,
                row.side * crossing + row.fwd * along,
                dip,
                row.fwd * 6,
                .85f
            );
            var position = flight.Position(t) + up * (.7f * sway);
            var velocity = flight.Speed(t) - up * (.595f * offset);
            ClearTerrain(helicopter, row.s, flight, t, .38f, 7, haul ? 19 : 13, ref position, ref velocity);
            var q = Quaternion.LookRotation(row.side * crossing + row.fwd * (along + 5.1f * sway));
            helicopter.Pose(position, q * Quaternion.Euler(6 + .9f * sway, 0, -sign * (4 + 9 * offset)));
            helicopter.spin.localRotation = Quaternion.AngleAxis(1130 * clock, up);
            helicopter.tail.localRotation = Quaternion.AngleAxis(-2910 * clock, right);
            if (haul)
                helicopter.load.rotation =
                    q * Quaternion.Euler(7 + 4 * Sin(t * 2.15f), 9 * offset, 6 * Cos(t * 1.55f));
            MotorAt(Motor.Rotor, position, velocity, haul ? .91f : .72f);
        }
    }
}
