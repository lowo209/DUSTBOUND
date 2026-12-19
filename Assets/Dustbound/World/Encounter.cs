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
    }

    // One immutable road-space description drives the signs, ground, tyre forces,
    // scenery and audio. No world positions survive a streaming origin shift.
    public readonly struct Encounter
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
                _ => 0,
            };

        public string Name =>
            kind switch
            {
                Incident.Ford => "SHALLOW FORD",
                Incident.Timber => "FALLING TREE",
                Incident.Sand => "LOOSE SAND",
                Incident.Whirlwind => "DUST DEVIL",
                Incident.Gust => "CROSSWIND",
                Incident.Rockfall => "ROCKFALL",
                Incident.Ice => "SHEET ICE",
                Incident.Squall => "SNOW SQUALL",
                Incident.Works => "ROADWORKS",
                Incident.Harvest => "FARM TRAFFIC",
                _ => "",
            };

        public string Advice =>
            kind switch
            {
                Incident.Gust => side > 0 ? "WIND FROM RIGHT" : "WIND FROM LEFT",
                Incident.Squall => "EASE OFF",
                _ => side > 0 ? "KEEP LEFT" : "KEEP RIGHT",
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

        // Each non-overlapping window contributes at most one encounter. Evaluate
        // candidates from the seed alone, so streaming backwards and restarting
        // a timed stage cannot change which lane was clear.
        public static Encounter Plan(Itinerary plan, int tile)
        {
            if (plan.events == EventDensity.Off || tile < 2)
                return default;
            int stride = Spacing(plan.events);
            int block = (tile - 2) / stride;
            int first = 2 + block * stride;
            int count = Min(4, stride - 2);
            if (tile >= first + count)
                return default;
            bool major = plan.Pick(block, 4012) < .48f && !(plan.mode == EventType.FreeDrive && plan.relaxed);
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
                    float score = turn * .57f + approach * .38f + grade * 2 + plan.Pick(s, 4127) * 15;
                    if (score >= cost)
                        continue;
                    cost = score;
                    best = s;
                }
            }
            if (best == 0 || best / Itinerary.Length != tile)
                return default;
            // Substitute a gentle surface change where a moving obstacle
            // would appear too late, e.g. on a tight Extreme switchback.
            if (
                Abs(plan.Heading(best + 14) - plan.Heading(best - 42)) > 32
                || Abs(plan.Heading(best) - plan.Heading(best - 60)) > 45
            )
                major = false;
            Biome region = plan.Region(best);
            Incident kind = region switch
            {
                Biome.Forest => major ? Incident.Timber : Incident.Ford,
                Biome.Desert => major ? Incident.Whirlwind : Incident.Sand,
                Biome.Alpine => major ? Incident.Rockfall : Incident.Gust,
                Biome.Snow => major ? Incident.Squall : Incident.Ice,
                _ => major ? Incident.Harvest : Incident.Works,
            };
            // High Pass has its uphill bank on the right. Rocks come from above.
            int side =
                kind == Incident.Rockfall || kind == Incident.Harvest || plan.Pick(block, 4013) > .5f ? 1 : -1;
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
                _ => 0,
            };
            float cross = kind == Incident.Whirlwind ? Sin((at - distance) * .125f) : 1;
            return -side * strength * Envelope(distance) * cross;
        }

        public void Tyre(ref Rubber tyre, float mix)
        {
            if (mix <= 0)
                return;
            float grip = 1,
                drag = 0,
                texture = 0;
            switch (kind)
            {
                case Incident.Ford:
                    grip = .71f;
                    drag = 2.45f;
                    break;
                case Incident.Timber:
                    grip = .84f;
                    drag = .9f;
                    texture = .36f;
                    break;
                case Incident.Sand:
                    grip = .76f;
                    drag = 2.15f;
                    texture = .35f;
                    break;
                case Incident.Whirlwind:
                    grip = .86f;
                    drag = 1.1f;
                    break;
                case Incident.Rockfall:
                    grip = .79f;
                    drag = .72f;
                    texture = .95f;
                    break;
                case Incident.Ice:
                    grip = .46f;
                    texture = -.14f;
                    break;
                case Incident.Squall:
                    grip = .83f;
                    drag = 1.7f;
                    texture = .48f;
                    break;
                case Incident.Works:
                    grip = .78f;
                    drag = .78f;
                    texture = .81f;
                    break;
                case Incident.Harvest:
                    grip = .86f;
                    drag = .64f;
                    texture = .3f;
                    break;
            }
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
