using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public enum Pace
    {
        Club,
        Rally,
        Expert,
    }

    public enum Style
    {
        Precise,
        Attacker,
        Explorer,
        Defender,
    }

    // A seat describes a car independently of the object that will drive it.
    // In a private race these same entries are the host's starting grid.
    public sealed class Seat
    {
        public readonly string name;
        public readonly int model;
        public readonly Outfit trim;
        public readonly bool cpu;

        public Seat(string label, int car, Outfit outfit, bool bot = false)
        {
            name = label;
            model = car;
            trim = outfit;
            cpu = bot;
        }
    }

    public sealed class Racer
    {
        public readonly int slot;
        public readonly Seat entry;
        public readonly RallyCar car;
        public readonly Collider[] colliders;
        public readonly Coachwork shell;
        public readonly Opponent brain;
        public readonly bool local;
        public bool Proxy => !local && !entry.cpu;
        public int place,
            checks,
            resets,
            hits;
        public float finish = -1,
            blocked,
            grace,
            air,
            landing;
        public bool Finished => finish >= 0;
        public bool retired;
        public bool Racing => !Finished && !retired;
        public Location loc;
        public Fork line;
        public Fork route = Fork.Tunnel;
        public bool committed,
            launched,
            landed;
        public float Distance => loc.distance;
        public float Lane => loc.offset;
        public string Name => entry.name;
        public int Grid => -8 - slot / 2 * 10;
        public float GridX => slot % 2 == 0 ? -3.47f : 3.47f;
        readonly RaceTrack road;

        public Racer(
            DustGame game,
            RaceTrack track,
            int id,
            Seat seat,
            bool player,
            Pace difficulty,
            int round,
            int field = 1
        )
        {
            road = track;
            slot = id;
            entry = seat;
            local = player;
            car = new GameObject(seat.name + " · " + game.handling.cars[seat.model].name).AddComponent<RallyCar>();
            car.Prepare(game.handling, seat.model, track, seat.trim.parts, seat.trim.Ride);
            colliders = car.GetComponents<Collider>();
            car.damageOn = game.prefs.damage;
            car.assist = game.prefs.assist;
            shell = new Coachwork(car.transform, car.spec, seat.model, seat.trim, game.lightRig, true);
            car.Hit += _ => hits++;
            if (!local)
                car.Contacted = (point, normal, kick) => shell.Dent(car, game.pieces, point, normal, kick);
            if (seat.cpu)
                brain = new Opponent(this, difficulty, round, field);
            car.body.isKinematic = true;
            if (Proxy)
                car.body.detectCollisions = false;
            Place(Grid, Fork.Tunnel, GridX, true);
        }

        public void Place(int s, Fork segment, float lane, bool onGrid = false)
        {
            var row = road.Row(s, segment);
            var rot = road.Facing(s, segment);
            car.Place(row.At(lane), rot);
            if (onGrid)
            {
                car.body.position -= car.transform.up * .064f;
                car.transform.position = car.body.position;
                for (int i = 0; i < 4; i++)
                {
                    car.wheels[i].surface = Surface.Asphalt;
                    car.wheels[i].extension = entry.trim.Ride;
                }
            }
            loc = road.Locate(car.body.position, out line);
            if (s < road.divide + 16)
                committed = false;
            if (s < road.jump.at)
            {
                launched = false;
                landed = false;
            }
            blocked = 0;
        }

        public void ReleaseBrake()
        {
            if (!Proxy)
                car.body.isKinematic = false;
        }

        public void Park(bool hide = false)
        {
            var rb = car.body;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
            rb.detectCollisions = false;
            if (hide)
                car.gameObject.SetActive(false);
        }

        // Hold the chosen route between the gates. Losing a jump returns the
        // driver to the straight approach, never to a location after the gap.
        public int RecoveryPoint()
        {
            int s = Clamp(FloorToInt(Min(Distance - 5, (checks + 1) * 200 - 6)), 0, road.finish - 8);
            if (s > road.divide - 10 && s < road.divide + 25)
                s = road.divide - 38;
            if (s > road.merge - 22 && s < road.merge + 12)
                s = road.merge - 28;
            var j = road.jump;
            if (route == Fork.Jump && s >= j.at - 135 && (s < j.Far + 42 || !landed))
                s = j.Reset;
            return s & ~1;
        }

        public void Recover(int s, float offset)
        {
            resets++;
            grace = 1.48f;
            Place(s, route, offset);
            checks = Min(checks, Max(0, s / 200));
            brain?.Reset();
        }

        // Measured positions drive ranking, including on curves with banking.
        // Returns false if the car has left the course and needs to re-grid.
        public bool Observe(float dt)
        {
            var pos = car.body.position;
            loc = road.Locate(pos, out line);
            var j = road.jump;
            float s = Distance;
            if (s < road.divide + 7)
                committed = false;
            if (!committed && s > road.divide + 18 && s < road.merge - 16)
            {
                route = line;
                committed = true;
                launched = landed = false;
            }
            if (committed && s > road.divide + 30 && s < road.merge - 30 && line != route)
                return false;
            if (s < j.at - 48 && committed)
            {
                launched = false;
                landed = false;
            }
            if (committed && route == Fork.Jump && !landed)
            {
                if (s > j.at + 2 && s < j.Far && car.planted == 0 && loc.OnRoad)
                    launched = true;
                if (s > j.Far && launched && car.planted >= 2 && loc.OnRoad && car.forward > 0)
                {
                    landed = true;
                    landing = air;
                }
                if (s > j.Far + 155 || s >= j.at && pos.y < loc.p.y - 4)
                    return false;
            }
            if (car.airborne > 0 && s > j.at - 7 && s < j.Far + 145)
                air = Max(air, car.airborne);
            if (s >= (checks + 1) * 200 && s < (checks + 1) * 200 + 65 && Abs(Lane) <= loc.half + 2.6f)
                checks++;
            if (
                s > (checks + 1) * 200 + 65
                || Abs(Lane) > loc.half + 6
                || pos.y < loc.p.y - 9
                || s < RaceTrack.First + 5
            )
                return false;
            bool lost = Vector3.Dot(car.transform.up, Vector3.up) < .27f || Abs(Lane) > loc.half + 2.5f;
            bool stuck =
                brain != null
                && (car.forward < 1.6f || Vector3.Dot(car.transform.forward, road.Row((int)s, line).fwd) < .2f);
            blocked = lost || stuck ? blocked + dt : 0;
            return blocked < 1.55f;
        }

        public bool CanFinish =>
            checks >= road.finish / 200
            && committed
            && (route != Fork.Jump || landed)
            && Distance >= road.finish
            && Abs(Lane) < loc.half + 1.6f;

        // Once the transponder has crossed the line, clear the racing lane.
        // This is a visual run-out only. The recorded time and distance stay put.
        public void RunOut(float time)
        {
            if (!Finished || !car.gameObject.activeSelf)
                return;
            float age = Max(0, time - finish);
            if (age > 3.1f)
            {
                car.gameObject.SetActive(false);
                return;
            }
            float coast = Clamp(car.speed, 14, 44) * (age - .086f * age * age);
            var p = road.Point(road.finish + coast, Fork.Tunnel, Lane);
            car.body.MovePosition(p + Vector3.up * car.ride);
            car.body.MoveRotation(Quaternion.Slerp(car.body.rotation, Quaternion.identity, .09f));
        }

        public void Dispose()
        {
            shell.Dispose();
            if (car)
            {
                car.gameObject.SetActive(false);
                Object.Destroy(car.gameObject);
            }
        }
    }
}
