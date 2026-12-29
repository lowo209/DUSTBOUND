using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Zero is the default in saves created before the route options existed.
    public enum EventDensity
    {
        Standard,
        Frequent,
        Off,
        Sparse,
    }

    public enum Incident
    {
        None,
        Ford,
        Timber,
        Sand,
        Whirlwind,
        Gust,
        Rockfall,
        Ice,
        Squall,
        Works,
        Harvest,

        // Pairs are mild / major. Numeric IDs are also used by RoadLayers.hlsl.
        Leaves,
        LogSpill,
        Ruts,
        BoomGate,
        Washboard,
        Tumbleweeds,
        Salt,
        Wadi,
        Waterfall,
        CableDrum,
        Shale,
        Cloudbank,
        Slush,
        Cornice,
        Springs,
        Sled,
        Sprinklers,
        Pumpkins,
        Chaff,
        Flock,
        Confetti,
        Tyres,
        Flares,
        Banners,
    }

    // One immutable road-space description drives the signs, ground, tyre forces,
    // scenery and audio. No world positions survive a streaming origin shift.
    public readonly partial struct Encounter
    {
        public readonly Incident kind;
        public readonly int at,
            side;
        public bool Active => kind != Incident.None;
        public bool Major => Active && ((int)kind & 1) == 0;
        public float Radius =>
            kind switch
            {
                Incident.Ford => 13,
                Incident.Timber => 10,
                Incident.Sand => 22,
                Incident.Whirlwind => 24,
                Incident.Gust => 25,
                Incident.Rockfall => 16,
                Incident.Ice => 20,
                Incident.Squall => 23,
                Incident.Works => 17,
                Incident.Harvest => 14,
                Incident.None => 0,
                _ => 18,
            };

        public Encounter(Incident kind, int at, int side)
        {
            this.kind = kind;
            this.at = at;
            this.side = side;
        }

        public static int Spacing(EventDensity rate) =>
            rate switch
            {
                EventDensity.Sparse => 13,
                EventDensity.Frequent => 5,
                _ => 8,
            };

        // One non-overlapping window contributes at most one encounter. Keep
        // the deterministic deal independent of streaming direction.
        public static Encounter Plan(Itinerary plan, int tile)
        {
            if (plan.events == EventDensity.Off || tile < 2)
                return default;
            if (plan.mode == EventType.TimeAttack)
            {
                if (tile >= StageSheet.Size)
                    return default;
                if (plan.incidents == null || !plan.incidents.Matches(plan))
                    plan.incidents = new StageSheet(plan);
                return plan.incidents.sites[tile];
            }
            int stride = Spacing(plan.events);
            int block = (tile - 2) / stride;
            int first = 2 + block * stride,
                count = Min(4, stride - 2);
            if (tile >= first + count)
                return default;
            int best = Find(plan, first, count);
            if (best == 0 || best / Itinerary.Length != tile)
                return default;
            int deal = OpenDeal(plan, block, stride, count);
            return At(plan, best, block, deal, !(plan.mode == EventType.FreeDrive && plan.relaxed));
        }

        // A stage is only 2 km. Resolve its safe locations once, skipping
        // missing windows without burning cards. Never place anything in a
        // jump, gate, bridge, clue turnout or stamp collection area.
        internal sealed class StageSheet
        {
            public const int Size = Itinerary.StageLength / Itinerary.Length + 1;
            public readonly Encounter[] sites = new Encounter[Size];
            readonly (int, Route, Biome, EventDensity, bool, StageCard) course;

            static (int, Route, Biome, EventDensity, bool, StageCard) Key(Itinerary p) =>
                (p.seed, p.profile, p.start, p.events, p.tour, p.card);

            public bool Matches(Itinerary p) => course.Equals(Key(p));

            public StageSheet(Itinerary plan)
            {
                course = Key(plan);
                int stride = Spacing(plan.events),
                    deal = 0;
                for (int first = 2, block = 0; first < Size; first += stride, block++)
                {
                    int s = Find(plan, first, Min(4, stride - 2));
                    if (s > 0)
                        sites[s / Itinerary.Length] = At(plan, s, block, deal++, true);
                }
                if (deal > 0 || plan.card == null)
                    return;
                // A rare route can have all normal windows reserved. Try a
                // single mild surface at a safe site between those windows.
                int fallback = Find(plan, 2, Size - 2);
                if (fallback > 0)
                    sites[fallback / Itinerary.Length] = At(plan, fallback, 0, 0, false);
            }
        }

        // Open runs are unbounded. After a gap only, find the previous
        // consecutive pair (a known position in the three-slot rotation).
        // If a draw would repeat, step back one slot. That also leaves the
        // next scheduled slot free. No history list grows with route length.
        static int OpenDeal(Itinerary plan, int block, int stride, int count)
        {
            bool Filled(int i) => Find(plan, 2 + i * stride, count, true) > 0;
            if (block == 0 || Filled(block - 1))
                return block;
            int start = block - 1;
            bool next = false;
            while (start > 0)
            {
                bool full = Filled(--start);
                if (full && next)
                {
                    start++;
                    break;
                }
                next = full;
            }
            int last = -1;
            for (int i = start; i <= block; i++)
                if (i == block || Filled(i))
                    last = last % 3 == i % 3 ? i - 1 : i;
            return last;
        }

        static int Find(Itinerary plan, int first, int count, bool any = false)
        {
            int best = 0;
            float cost = float.MaxValue;
            for (int n = first; n < first + count; n++)
            {
                if (plan.Crossing(n) || plan.card != null && plan.card.Reserved(n))
                    continue;
                plan.Curve(n, out float a, out float b, out float duration, out float entry);
                for (int centre = 32; centre <= 64; centre += 16)
                {
                    int s = n * Itinerary.Length + centre;
                    if (plan.mode == EventType.TimeAttack && s > Itinerary.StageLength - 165)
                        continue;
                    // Keep the entire work site away from a checkpoint and its banners.
                    if (Abs((s + 250) % 500 - 250) < 52)
                        continue;
                    float grade = Abs(plan.Altitude(s + 12) - plan.Altitude(s - 12));
                    float turn = Abs(plan.Heading(s + 19) - plan.Heading(s - 25));
                    float approach = Abs(plan.Heading(s) - plan.Heading(s - 48));
                    float peak = Abs(a - b) * 1.5f / duration;
                    if (
                        turn > 47
                        || approach > 60
                        || grade > 3.9f
                        || peak > 1.8f && entry + duration * .5f > s - 26 && entry + duration * .5f < s + 18
                    )
                        continue;
                    if (any)
                        return s;
                    float score = turn * .57f + approach * .38f + grade * 2 + plan.Pick(s, 4127) * 15;
                    if (score >= cost)
                        continue;
                    cost = score;
                    best = s;
                }
            }
            return best;
        }

        static Encounter At(Itinerary plan, int best, int block, int deal, bool major)
        {
            // Substitute a gentle surface change where a moving obstacle
            // would appear too late, e.g. on a tight Extreme switchback.
            if (
                Abs(plan.Heading(best + 14) - plan.Heading(best - 42)) > 32
                || Abs(plan.Heading(best) - plan.Heading(best - 60)) > 45
            )
                major = false;
            Incident kind = Draw(plan, plan.Region(best), deal, major);
            int side =
                kind
                    is Incident.Rockfall
                        or Incident.Harvest
                        or Incident.Waterfall
                        or Incident.Shale
                        or Incident.CableDrum
                    ? 1
                : kind == Incident.Cloudbank ? -1
                : plan.Pick(block, 4013) > .5f ? 1
                : -1;
            return new Encounter(kind, best, side);
        }

        public float Envelope(float distance)
        {
            if (!Active)
                return 0;
            float t = Clamp01((Radius - Abs(distance - at)) / (Radius * .42f));
            return t * t * (3 - 2 * t);
        }

        // Match the broad shapes painted by RoadLayers.hlsl. A driver choosing
        // the clean half of the road has materially more braking and turn-in.
        public float Coverage(float distance, float lane)
        {
            float fade = Envelope(distance);
            if (fade <= 0)
                return 0;
            float t = Clamp01((lane * side + .48f) / .72f);
            float across = t * t * (3 - 2 * t);
            float floor = kind switch
            {
                Incident.Ford => .25f,
                Incident.Gust => 1,
                Incident.Squall => .23f,
                Incident.Wadi => .18f,
                Incident.Cloudbank => .15f,
                _ => 0,
            };
            return fade * Lerp(floor, 1, across);
        }

        public float Wind(float distance)
        {
            float strength = kind switch
            {
                Incident.Gust => 2.65f,
                Incident.Whirlwind => 3.9f,
                Incident.Squall => 1.9f,
                Incident.Tumbleweeds => 2.45f,
                Incident.Cloudbank => 2.12f,
                Incident.Banners => 1.52f,
                Incident.Chaff => .67f,
                _ => 0,
            };
            float cross = kind == Incident.Whirlwind ? Sin((at - distance) * .125f) : 1;
            return -side * strength * Envelope(distance) * cross;
        }

        public void Tyre(ref Rubber tyre, float mix)
        {
            if (mix <= 0)
                return;
            var (grip, drag, texture) = Coating(kind);
            float scale = Lerp(1, grip, mix);
            tyre.lateral *= scale;
            tyre.longitudinal *= scale;
            tyre.braking *= scale;
            tyre.cornering *= Lerp(1, scale, .65f);
            tyre.drag += mix * drag;
            tyre.roughness = Max(0, tyre.roughness + mix * texture);
        }
    }
}
