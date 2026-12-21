using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One authored alpine route. The approach and exit are kept straight across
    // both junctions. No part of the racing surface depends on a decoration seed.
    public sealed class SummitDivide : RaceTrack
    {
        public const int Portal = 1024,
            Exit = 1456;
        public override string Title => "Summit Divide";

        public SummitDivide()
            : base(2680, 880, 1640, new Flight(1260, 5))
        {
            Survey();
        }

        static float Ease(float a, float b, float value) => SmoothStep(0, 1, InverseLerp(a, b, value));

        static float Span(float s, int a, int b, int c, int d) => Ease(a, b, s) - Ease(c, d, s);

        protected override float Bearing(int s)
        {
            return 38 * Span(s, 105, 235, 278, 474)
                - 42 * Span(s, 278, 474, 516, 690)
                - 46 * Span(s, 1790, 1930, 1960, 2140)
                + 48 * Span(s, 1960, 2140, 2180, 2326)
                - 32 * Span(s, 2180, 2326, 2372, 2546);
        }

        protected override float Branch(int s, Fork line) =>
            line switch
            {
                Fork.Bridge => -14 - 144 * Span(s, 880, 1230, 1290, 1640),
                Fork.Jump => 14 + 42 * Span(s, 880, 1100, 1420, 1640),
                _ => -11 * Span(s, 1006, 1124, 1150, 1332) + 14 * Span(s, 1150, 1332, 1364, 1506),
            };

        protected override float Elevation(int s, Fork line)
        {
            if (s < divide)
                return 38
                    + 19 * Ease(76, 282, s)
                    - 15 * Ease(284, 465, s)
                    + 30 * Ease(482, 742, s)
                    - 13 * Ease(742, 880, s);
            if (s > merge)
                return 34
                    - 32 * Ease(1640, 1940, s)
                    + 15 * Ease(1986, 2180, s)
                    - 9 * Ease(2180, 2310, s)
                    + 22 * Ease(2310, 2554, s);
            if (line == Fork.Jump)
            {
                float deck = 59 + jump.Height(s);
                return Lerp(deck, 34, Ease(1400, 1640, s));
            }
            if (line == Fork.Bridge)
                return 59 - 25 * Ease(886, 1634, s) + 7 * Span(s, 900, 1180, 1340, 1610);
            return 59 - 31 * Ease(890, 1220, s) + 6 * Ease(1310, 1640, s);
        }

        protected override float Width(int s, Fork line, bool split)
        {
            if (!split)
                return 10.4f + 10.6f * Span(s, 716, 872, 1648, 1800) + 1.4f * Span(s, 1810, 1978, 2200, 2332);
            float blend = Span(s, 880, 980, 1540, 1640);
            return 7
                + blend
                    * (
                        line == Fork.Bridge ? 2.54f
                        : line == Fork.Tunnel ? -2.25f
                        : .67f
                    );
        }

        public override void PaceNotes(int station, Machine car, ref float grip, ref float lead)
        {
            // The compression after the merge supports a fast exit. Settle
            // the chassis before turning left over the following blind crest.
            if (station > 250 && station < 475 && car.drive == Drive.RWD)
            {
                lead = 35;
                grip *= .94f;
            }
            if (station > 1800 && station < 2150)
                grip = .98f;
            if (station > 2180 && station < 2330)
            {
                bool high = car.height > 1.5f;
                lead = high ? 50 : 43;
                if (high)
                    grip *= .87f;
            }
        }

        public override Surface Material(float s, Fork line) =>
            s >= 248 && s < 670
            || s >= 1810 && s < 2060
            || s >= 2240 && s < 2520
            || line == Fork.Bridge && s >= 928 && s < 1100
                ? Surface.Gravel
                : Surface.Asphalt;

        public static Itinerary Atmosphere(Sun light = Sun.Afternoon) =>
            new Itinerary
            {
                start = Biome.Alpine,
                tour = false,
                profile = Route.Rally,
                seed = 5764,
                light = light,
                mode = EventType.FreeDrive,
            };
    }
}
