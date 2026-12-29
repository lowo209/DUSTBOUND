using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    [Serializable]
    public sealed class Itinerary
    {
        [NonSerialized]
        public StageCard card;

        [NonSerialized]
        internal Encounter.StageSheet incidents;
        public int seed = 4317;
        public Route profile = Route.Rally;
        public Biome start = Biome.Forest;
        public bool tour = true;
        public Weather weather;
        public Sun light;
        public EventType mode;
        public EventDensity events;
        public bool relaxed;
        public const int Stride = 2,
            Steps = 48,
            Length = Stride * Steps;
        const int Leg = Length * 17;
        public const int StageLength = 2000;

        public static uint Mash(uint x)
        {
            unchecked
            {
                x ^= x >> 16;
                x *= 0x7feb352d;
                x ^= x >> 15;
                x *= 0x846ca68b;
                x ^= x >> 16;
                return x;
            }
        }

        public float Pick(int n, int salt = 0) =>
            (Mash(unchecked((uint)(n * 761443 + salt * 191937 + seed * 1177))) & 0x00ffffff) / 16777216f;

        public float Signed(int n, int salt = 0) => Pick(n, salt) * 2 - 1;

        public static int Div(int n, int size) => n >= 0 ? n / size : -1 - ((-n - 1) / size);

        static float Ease(float x)
        {
            x = Clamp01(x);
            return x * x * (3 - 2 * x);
        }

        public Biome District(int leg)
        {
            if (!tour || leg <= 0)
                return start;
            int first = start switch
            {
                Biome.Desert => 0,
                Biome.Meadow => 1,
                Biome.Forest => 2,
                Biome.Alpine => 3,
                _ => 4,
            };
            int n = (leg + (start == Biome.Snow ? 4 : first)) % 8;
            return (n > 4 ? 8 - n : n) switch
            {
                0 => Biome.Desert,
                1 => Biome.Meadow,
                2 => Biome.Forest,
                3 => Biome.Alpine,
                _ => Biome.Snow,
            };
        }

        public Biome Region(int s, out Biome next, out float blend)
        {
            if (card?.Finale == true)
            {
                int i = Clamp(Div(s, 400), 0, 4);
                next = Championship.Landscapes[Min(i + 1, 4)];
                blend = Ease((s - i * 400 - 310) / 90f);
                return Championship.Landscapes[i];
            }
            int leg = Max(0, Div(s, Leg));
            next = District(leg + 1);
            blend = Ease((s - leg * Leg - (Leg - 300)) / 300f);
            return District(leg);
        }

        public Biome Region(int s)
        {
            Biome b = Region(s, out Biome next, out float t);
            return t > .5f ? next : b;
        }

        public Surface SurfaceAt(int s, bool offroad = false)
        {
            Biome b = Region(s);
            if (offroad)
                return b == Biome.Desert ? Surface.Sand
                    : b == Biome.Snow ? Surface.Snow
                    : Surface.Grass;
            if (card != null)
            {
                if (card.Boss && card.Nearby(s) is Flight j && j.Active && s >= j.at - 176 && s <= j.Far + 114)
                    return j.theme == 4 && s > j.Far ? Surface.Snow : Surface.Asphalt;
                if (card.Secret && card.Widen(s) > .1f)
                    return card.region switch
                    {
                        0 or 3 => Surface.Asphalt,
                        1 => Surface.Mud,
                        4 => Surface.Snow,
                        _ => Surface.Gravel,
                    };
            }
            int sector = Div(s + 32, Length * 3);
            float v = Pick(sector, 918);
            if (b == Biome.Forest && sector == 0)
                return Surface.Gravel;
            if (profile == Route.Extreme && v < .23f && b != Biome.Desert && b != Biome.Snow)
                return Surface.Mud;
            return b switch
            {
                Biome.Forest => v < .13f ? Surface.Mud
                : v < .34f ? Surface.Dirt
                : v < .52f ? Surface.Asphalt
                : Surface.Gravel,
                Biome.Meadow => v < .57f ? Surface.Asphalt
                : v < .86f ? Surface.Dirt
                : Surface.Gravel,
                Biome.Desert => v < .48f ? Surface.Sand
                : v < .69f ? Surface.Dirt
                : Surface.Gravel,
                Biome.Snow => Surface.Snow,
                _ => v < .60f ? Surface.Asphalt : Surface.Gravel,
            };
        }

        // Target headings stay inside +/- 75 degrees, keeping world Z strictly monotone.
        // Mirrored pairs insert switchbacks. A straight dwell varies the radius and turn-in.
        public bool Crossing(int sector)
        {
            if (card != null && card.Reserved(sector))
                return false;
            int period =
                profile == Route.Extreme ? 15
                : profile == Route.Rally ? 18
                : 14;
            return sector >= 0 && sector % period == 7;
        }

        float Key(int i)
        {
            if (Crossing(i - 1))
                i--;
            if (card != null && card.Straight(i))
                return 0;
            if (i == 0)
                return 0;
            if (i == 1)
                return (Pick(i, 24) > .5f ? 1 : -1) * (profile == Route.Scenic ? 17 : 32);
            if (profile == Route.Scenic)
                return Signed(i, 17) * 35;
            int span = profile == Route.Rally ? 9 : 5;
            int pair = Div(i - 2, span);
            int k = i - 2 - pair * span;
            if (k == 1 || k == 2)
                return (Pick(pair, 42) < .5f ? -1 : 1) * (k == 1 ? 1 : -1) * (profile == Route.Rally ? 69 : 75);
            return Signed(i, 63) * (profile == Route.Rally ? 49 : 63);
        }

        // Pace notes use the same whole curve as generation, so their grade stays
        // stable as the car approaches the start of a corner and passes its apex.
        public void Curve(int n, out float a, out float b, out float duration, out float entry)
        {
            a = Key(n);
            b = Key(n + 1);
            duration =
                n == 0
                    ? 65
                    : Max(
                        Abs(a - b) * (profile == Route.Extreme ? .43f : .54f),
                        Lerp(profile == Route.Extreme ? 39 : 57, 96, Pick(n, 9))
                    );
            entry = n * Length + (n == 0 ? 27 : (Length - duration) * Pick(n, 10));
        }

        public float Heading(int s)
        {
            int n = Div(s, Length);
            Curve(n, out float a, out float b, out float dt, out float entry);
            return Lerp(a, b, Ease((s - entry) / dt));
        }

        public bool NextCorner(float at, float speed, out int direction, out int grade, out int toGo)
        {
            int first = FloorToInt(at / Length);
            float horizon = Clamp(speed * 3.1f + 21, 55, 162);
            for (int n = first; n <= first + 2; n++)
            {
                Curve(n, out float a, out float b, out float duration, out float entry);
                if (entry - at > horizon)
                    break;
                if (at > entry + duration * .55f || Abs(b - a) < 14)
                    continue;
                if (mode == EventType.TimeAttack && entry > StageLength)
                    break;
                float curvature = Abs(b - a) * 1.5f / duration;
                grade =
                    Abs(b - a) >= 110 || curvature >= 2.42f ? 1
                    : curvature >= 1.55f ? 2
                    : curvature >= .85f ? 3
                    : 4;
                direction = b > a ? 1 : -1;
                toGo = Max(0, RoundToInt((entry - at) / 5) * 5);
                return true;
            }
            direction = grade = toGo = 0;
            return false;
        }

        static float Wave(int s, double rate, double phase) => (float)Math.Sin(s * rate + phase);

        public float Altitude(int s)
        {
            float height = NormalHeight(s);
            if (card != null)
            {
                if (card.Boss)
                {
                    var j = card.Nearby(s);
                    if (j.Active)
                    {
                        float offset = s - j.at;
                        float weight = offset < 0 ? Ease((offset + 215) / 125f) : 1 - Ease((offset - 107) / 127f);
                        float low = NormalHeight(j.at + 196) - j.Height(j.at + 145);
                        float baseLevel = (NormalHeight(j.at - 168) + low) * .5f;
                        return Lerp(height, baseLevel + j.Height(s), weight);
                    }
                }
                else if (card.Secret || card.Clue)
                {
                    int target =
                        card.Clue ? StageCard.Marker
                        : s < 860 ? card.Stamp(0)
                        : s < 1410 ? card.Stamp(1)
                        : card.Stamp(2);
                    if (Abs(s - target) < 81)
                        return Lerp(height, NormalHeight(target), 1 - Ease((Abs(s - target) - 16) / 65f));
                }
            }
            return height;
        }

        // Blend special sites over the completed bridge grade. Switching back
        // to the bridge after a partial height override would leave a step.
        float NormalHeight(int s)
        {
            float height = RawHeight(s);
            int segment = Div(s, Length);
            if (!Crossing(segment))
                return height;
            int a = segment * Length;
            int t = s - a;
            float line = Lerp(RawHeight(a), RawHeight(a + Length), t / (float)Length);
            float lift = Ease(Min(t, Length - t) / 16f);
            return Lerp(height, line, lift);
        }

        float RawHeight(int s)
        {
            float v =
                profile == Route.Scenic ? .56f
                : profile == Route.Extreme ? 1.17f
                : 1;
            float b =
                Wave(s, .0077, seed) * 8.7f + Wave(s, .0183, seed * .67) * 2.85f + Wave(s, .036, seed * .3) * .84f;
            int period = profile == Route.Extreme ? 496 : 1000;
            int n = Div(s, period);
            float r = s - period * n;
            if (profile != Route.Scenic)
            {
                float j = Abs(r - (period * .57f + Signed(n, 331) * 100)) / 13f;
                if (j < 1)
                    b += (1 + Cos(j * PI)) * .36f;
            }
            return b * v;
        }

        public Knot Row(int s, Vector3 centre)
        {
            float angle = Heading(s);
            var rot = Quaternion.Euler(0, angle, 0);
            float half =
                (
                    profile == Route.Scenic ? 6
                    : profile == Route.Rally ? 4.8f
                    : 3.74f
                )
                + Wave(s, .018, seed) * .38f
                + Wave(s, .039, seed * .3) * .14f;
            if (card != null)
                half = Lerp(half, card.Boss ? 7.3f : 6.5f, card.Widen(s));
            centre.y = Altitude(s);
            return new Knot
            {
                s = s,
                p = centre,
                side = rot * Vector3.right,
                fwd = rot * Vector3.forward,
                half = half,
                camber = Clamp((Heading(s + 4) - Heading(s - 4)) * .0042f, -.062f, .062f),
            };
        }

        public Vector3 Advance(int s) => Quaternion.Euler(0, Heading(s + 1), 0) * Vector3.forward * Stride;
    }

    public struct Knot
    {
        public int s;
        public Vector3 p,
            side,
            fwd;
        public float half,
            camber;

        public Vector3 At(float x) => p + side * x - Vector3.up * (x * camber);

        public Quaternion Facing(Itinerary plan) =>
            Quaternion.LookRotation(
                fwd + Vector3.up * ((plan.Altitude(s + 2) - plan.Altitude(s - 2)) * .25f),
                Vector3.up + side * camber
            );
    }

    public struct Location
    {
        public float distance,
            offset,
            half;
        public Vector3 p;
        public bool OnRoad => Mathf.Abs(offset) <= half;
    }
}
