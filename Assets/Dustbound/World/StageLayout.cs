using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Geometry is in metres along the road. Only the curved take-off changes
    // vertical speed. The suspension loses contact at the lip and gravity takes over.
    public readonly struct Flight
    {
        internal const float RailDepth = 8.35f;
        public readonly int at,
            gap,
            theme,
            target;
        public readonly float drop,
            grade;
        public int Far => at + gap;
        public int Reset => at - 154;
        public bool Active => gap > 0;

        public Flight(int start, int type)
        {
            at = start;
            theme = type;
            gap = type switch
            {
                0 => 20,
                1 => 26,
                2 => 30,
                3 => 36,
                4 => 40,
                _ => 52,
            };
            drop = type switch
            {
                0 => 3.7f,
                1 => 4.8f,
                2 => 5.9f,
                3 => 7.5f,
                4 => 9f,
                _ => 12f,
            };
            target = type switch
            {
                0 => 76,
                1 => 86,
                2 => 93,
                3 => 101,
                4 => 104,
                _ => 116,
            };
            grade = type == 4 ? .213f : .184f;
        }

        public bool Hole(int s) => s >= at && s < Far;

        public float Height(float s)
        {
            float t = s - at;
            // Flat entry, then a 22 m circular approximation and a 14 m straight lip.
            if (t <= -36)
                return 0;
            if (t <= -14)
                return grade * (t + 36) * (t + 36) / 44f;
            float peak = 25 * grade;
            if (t < 0)
                return peak + t * grade;
            // The line across the void is used only by the route locator.
            if (t < gap)
                return peak - drop * t / gap;
            float land = Clamp(t - gap, 0, 85);
            return peak - drop - .095f * land * (1 - land / 170);
        }
    }

    public sealed partial class StageCard
    {
        public const int SpurTile = 8,
            Marker = SpurTile * Itinerary.Length + 48;
        public bool Clue => !Boss && !Secret;
        public int Challenges =>
            Boss
                ? Finale
                    ? 3
                    : 1
                : Secret
                    ? 3
                    : 0;

        public Flight Jump(int index)
        {
            if (!Boss || index < 0 || index >= Challenges)
                return default;
            if (!Finale)
                return new Flight(1272, region);
            return index switch
            {
                0 => new Flight(312, 0),
                1 => new Flight(888, 2),
                _ => new Flight(1656, 4),
            };
        }

        public Flight Nearby(int s)
        {
            if (!Boss)
                return default;
            var leap = Jump(
                !Finale || s < 600 ? 0
                : s < 1250 ? 1
                : 2
            );
            return s >= leap.at - 220 && s < leap.at + 234 ? leap : default;
        }

        public int Stamp(int i) =>
            i == 0 ? 626
            : i == 1 ? 1104
            : 1680;

        public float Lane(int i) => ((i + region) % 2 == 0 ? 1 : -1) * 1.84f;

        public int Target(int i) => Boss ? Jump(i).at : Stamp(i);

        public bool Reserved(int tile)
        {
            if (Clue)
                return tile == SpurTile;
            int s = tile * Itinerary.Length + 48;
            if (Boss)
            {
                var j = Nearby(s);
                return j.Active && s - j.at >= -192 && s - j.at <= 144;
            }
            return Secret && (Abs(s - Stamp(0)) < 83 || Abs(s - Stamp(1)) < 83 || Abs(s - Stamp(2)) < 83);
        }

        public int SpecialTile(int tile)
        {
            if (Clue)
                return tile == SpurTile ? 0 : -1;
            for (int i = 0; i < Challenges; i++)
                if (Target(i) / Itinerary.Length == tile)
                    return i;
            return -1;
        }

        public bool Straight(int key)
        {
            if (Clue)
                return key == SpurTile - 1 || key == SpurTile || key == SpurTile + 1;
            int s = key * Itinerary.Length;
            if (Secret)
                return Abs(s - Stamp(0)) <= 74 || Abs(s - Stamp(1)) <= 74 || Abs(s - Stamp(2)) <= 74;
            var j = Nearby(s);
            return j.Active && s >= j.at - 218 && s <= j.at + 177;
        }

        public float Widen(int s)
        {
            if (Boss)
            {
                var j = Nearby(s);
                return j.Active ? 1 - SmoothStep(0, 1, InverseLerp(82, 182, Abs(s - j.at))) : 0;
            }
            if (!Secret)
                return 0;
            float d = Min(Abs(s - Stamp(0)), Min(Abs(s - Stamp(1)), Abs(s - Stamp(2))));
            return 1 - SmoothStep(0, 1, InverseLerp(20, 68, d));
        }
    }

    // Runtime checks require a genuine take-off and a controlled landing.
    // The failed approach is always replayable, including in the three-part final.
    public sealed class StageProgress
    {
        public readonly StageCard card;
        public int passed { get; private set; }
        public bool Complete => passed == card.Challenges;
        public int Next => Complete ? int.MaxValue : card.Target(passed);
        public bool Flying => air;
        bool entered,
            air,
            called;
        float last;

        public StageProgress(StageCard source)
        {
            card = source;
        }

        public int Checkpoint(float s)
        {
            int ordinary = Max(0, FloorToInt(s) - 2);
            if (!Complete && s > Next - (card.Boss ? 60 : 8))
                ordinary = Next - (card.Boss ? 154 : 92);
            if (card.Boss)
            {
                var j = card.Nearby(ordinary);
                if (j.Active && ordinary >= j.at - 54 && ordinary <= j.Far + 8)
                    ordinary = j.Reset;
            }
            return ordinary;
        }

        public void Reset(int s)
        {
            last = s;
            entered = air = called = false;
        }

        public bool Step(DustGame game)
        {
            var where = game.loc;
            var car = game.car;
            float s = where.distance;
            int tour = card.region;
            var journey = game.career.journey;
            if (
                card.Clue
                && !journey.Found(tour)
                && Abs(s - StageCard.Marker) < 4
                && where.offset > where.half + .5f
                && where.offset < where.half + 6.6f
                && car.planted >= 2
                && journey.Discover(tour)
            )
            {
                game.Save();
                game.sounds.Restored();
                game.run.Notice("SECRET   /   " + Championship.Secrets[tour].ToUpperInvariant(), 4.1f);
            }
            if (Complete)
                return true;
            int at = Next;
            if (s >= at - 175 && !called)
            {
                called = true;
                game.sounds.Alert(card.Boss);
            }
            if (s < at - 49)
            {
                entered = air = false;
            }
            if (s >= at - 48 && s <= at - 5 && car.planted >= 2 && where.OnRoad && car.forward > 0)
                entered = true;
            bool done = false,
                miss = false;
            if (card.Secret)
            {
                if (last < at && s >= at)
                {
                    done = entered && Abs(where.offset - card.Lane(passed)) <= 2.38f && car.forward > 0;
                    miss = !done;
                }
                else
                    miss = s >= at + 4;
            }
            else
            {
                var j = card.Jump(passed);
                if (entered && car.planted == 0 && s > at + 2 && s < j.Far && where.OnRoad)
                    air = true;
                if (
                    s >= j.Far
                    && air
                    && car.planted >= 2
                    && where.OnRoad
                    && car.forward > 1
                    && Vector3.Dot(car.transform.up, Vector3.up) > .65f
                )
                    done = true;
                miss =
                    s > at + 194
                    || (s >= at && (car.body.position.y < where.p.y - 4 || Abs(where.offset) > where.half + 7));
            }
            last = s;
            if (done)
            {
                passed++;
                entered = air = called = false;
                game.sounds.Restored();
                game.run.Notice(
                    (card.Secret ? "SEAL COLLECTED" : "JUMP LANDED") + "     " + passed + " / " + card.Challenges
                );
            }
            else if (miss)
            {
                game.Recover();
                game.run.Notice(card.Secret ? "MISSED SEAL    /    +4 S" : "RUN-UP RETRY    /    +4 S");
                return false;
            }
            return true;
        }
    }
}
