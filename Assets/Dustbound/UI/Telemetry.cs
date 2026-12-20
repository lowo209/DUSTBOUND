using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Print;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RallyUI
    {
        readonly Vector2[] trace = new Vector2[72];

        // Keep only the last displayed value of each instrument. A long drive
        // uses the same amount of storage as a short one.
        struct Readout<T>
            where T : struct, System.IEquatable<T>
        {
            T last;
            string text;

            public string Show(T value, System.Func<T, string> format)
            {
                if (text == null || !last.Equals(value))
                {
                    last = value;
                    text = format(value);
                }
                return text;
            }
        }

        // Frequent numeric values repeat on every acceleration. Cache only the
        // small, bounded dials. Scores and elapsed times remain single readouts.
        readonly string[] gears = new string[10],
            speeds = new string[401],
            tach = new string[1001],
            steps = new string[71],
            fractions = new string[100],
            metres = new string[221],
            hundreds = new string[32],
            lastDigits = new string[200];
        string lastTier,
            heading;
        float digitScale,
            digitWidth;
        int digitSize,
            lastHundreds;

        string StageHeading(string tier)
        {
            if (tier != lastTier)
            {
                lastTier = tier;
                heading = tier + "    /    CAREER";
            }
            return heading;
        }

        string MarkerDistance(int distance) => Dial(metres, distance, static v => v.ToString() + " M");

        // Only the last two digits change each metre. Share the same 200
        // padded and unpadded endings across all courses, including replays.
        void FinishDistance(int distance, float x, float y, int size, Color colour)
        {
            int head = distance / 100;
            if (head > 0)
            {
                Label(Dial(hundreds, head, static v => v.ToString()), x, y, size, colour);
                if (lastHundreds != head || digitScale != ink.scale || digitSize != size)
                {
                    lastHundreds = head;
                    digitWidth = ink.LastWidth;
                    digitScale = ink.scale;
                    digitSize = size;
                }
                x += digitWidth;
            }
            int ending = head == 0 ? distance : 100 + distance % 100;
            Label(
                Dial(lastDigits, ending, static v => (v % 100).ToString(v < 100 ? "D" : "D2") + " M TO FINISH"),
                x,
                y,
                size,
                colour
            );
        }

        static string Dial(string[] dial, int key, System.Func<int, string> format)
        {
            if ((uint)key >= (uint)dial.Length)
                return format(key);
            return dial[key] ??= format(key);
        }

        string Metres(int distance) => Dial(steps, distance / 5, static v => v == 0 ? "NOW" : v * 5 + " M");

        Readout<int> damage,
            modeName,
            time,
            score,
            kilometres,
            gateCount,
            gatesPassed,
            linked,
            points,
            difficulty;
        Readout<(int, int)> comboDistance,
            split;
        Readout<(bool, int)> gapLine;

        float clockScale,
            clockWidth;
        string measuredPrefix;

        void Timer(int ticks)
        {
            // Keep the hundredths as a separate two-digit label. Only typeset the
            // wider part on a whole second or scale change.
            string prefix = time.Show(ticks / 100, static s =>
            {
                string clock = RallyRun.FormatClock(s * 100);
                return clock.Substring(0, clock.Length - 2);
            });
            Label(prefix, 88, 113, 41, paper, 1);
            if (measuredPrefix != prefix || clockScale != ink.scale)
            {
                clockWidth = ink.LastWidth;
                clockScale = ink.scale;
                measuredPrefix = prefix;
            }
            Label(Dial(fractions, ticks % 100, static v => v.ToString("D2")), 88 + clockWidth, 113, 41, paper, 1);
        }

        void Hud()
        {
            if (g.race != null && g.race.seconds < -1.02f)
            {
                GridIntro();
                return;
            }
            if (g.race?.Online == true && g.race.me.Finished)
            {
                RaceHUD();
                return;
            }
            var car = g.car;
            var run = g.run;
            var where = g.loc;
            float x = W - 78,
                y = H - 62;
            int kph = RoundToInt(car.speed * 3.6f);
            art.Wash(W - 499, H - 274, 499, 274, A(night, 0), A(night, .34f), true);
            art.Rect(x - 357, y - 149, 350, 153, A(night, .82f), 28);
            art.Rect(x - 342, y - 129, 62, 70, vermilion, 12);
            Label(
                car.gear < 0 ? "R" : Dial(gears, car.gear, static v => v.ToString()),
                x - 304,
                y - 97,
                49,
                paper,
                1,
                1
            );
            Label(Dial(speeds, kph, static v => v.ToString("000")), x - 112, y - 102, 91, paper, 1, 2);
            Label("KM/H", x - 93, y - 80, 23, steel, 2);
            for (int i = 0; i < 20; i++)
                art.Rect(
                    x - 330 + i * 15.3f,
                    y - 43,
                    12,
                    9,
                    i > car.rpm / 8100 * 20 ? A(paper, .18f)
                        : i >= 16 ? vermilion
                        : i > 13 ? amber
                        : paper,
                    3
                );
            int dirtiest = 0;
            for (int i = 1; i < 4; i++)
                if (car.wheels[i].coverage > car.wheels[dirtiest].coverage)
                    dirtiest = i;
            var tyre = car.wheels[dirtiest];
            string surface =
                tyre.coverage < .2f
                    ? Surfaces[(int)tyre.surface]
                    : tyre.patch switch
                    {
                        Incident.Ford => "WATER",
                        Incident.Ice => "ICE",
                        Incident.Sand or Incident.Whirlwind => "LOOSE SAND",
                        Incident.Timber => "MUD",
                        Incident.Rockfall or Incident.Works => "SCREE",
                        Incident.Harvest => "STRAW",
                        Incident.Squall => "DEEP SNOW",
                        _ => Surfaces[(int)tyre.surface],
                    };
            Label(surface, x - 330, y - 14, 17, steel);
            Label(
                Dial(tach, RoundToInt(car.rpm / 10), static v => v * 10 + " RPM"),
                x - 29,
                y - 14,
                17,
                paper,
                0,
                2
            );
            if (o.damage && car.damage > .035f)
            {
                Color severity = car.damage > .68f ? vermilion : amber;
                art.Rect(x - 210, y - 199, 198, 39, A(night, .88f), 8);
                art.Rect(x - 210, y - 199, 6, 39, severity, 8);
                Label(
                    damage.Show(RoundToInt(car.damage * 100), static v => "DAMAGE   " + v + "%"),
                    x - 28,
                    y - 179,
                    21,
                    car.damage > .68f ? paper : severity,
                    0,
                    2
                );
            }
            if (g.race != null)
            {
                RaceHUD();
                return;
            }
            art.Rect(59, 55, 315, 91, A(night, .82f), 17);
            art.Rect(59, 55, 6, 91, vermilion, 17);
            Label(
                g.OnTour
                    ? StageHeading(plan.card.Tier)
                    : modeName.Show((int)plan.mode, static v => Caps(Modes[v])),
                94,
                79,
                20,
                steel
            );
            string distance = run.Timed
                ? null
                : kilometres.Show((int)System.Math.Round(run.metres / 10), static v =>
                    (v / 100d).ToString("F2") + " KM"
                );
            string total =
                run.Endless || run.DriftMode ? score.Show(run.Total, static v => v.ToString("N0") + " PTS") : null;
            if (run.Timed || run.DriftMode)
                Timer(RallyRun.Hundredths(run.Timed ? run.seconds : RallyRun.DriftSeconds - run.seconds));
            else
                Label(run.Endless ? total : distance, 88, 113, 41, paper, 1);
            if (run.Timed || run.DriftMode || run.Endless)
            {
                art.Rect(55, 152, 311, 49, A(night, .78f), 8);
                if (run.Timed)
                    FinishDistance(Max(0, Itinerary.StageLength - (int)where.distance), 83, 176, 23, amber);
                else
                    Label(
                        run.DriftMode
                            ? total
                            : comboDistance.Show(
                                (RoundToInt(run.combo * 10), Max(0, run.sector * 500 - (int)where.distance)),
                                static v => (v.Item1 / 10f).ToString("F1") + "×      /      " + v.Item2 + " M"
                            ),
                        83,
                        176,
                        23,
                        run.DriftMode ? paper : amber
                    );
                if (run.Timed)
                {
                    art.Rect(56, 205, 311, 5, A(night, .78f));
                    art.Rect(56, 205, 311 * Clamp01(where.distance / 2000), 5, vermilion);
                }
            }
            if (run.Timed)
            {
                string line = gateCount.Show(run.gates, static v => "GATES   " + v + " / 4");
                Color pace = paper;
                if (g.reference != null && g.reference.Available && !run.ready && where.distance >= 5)
                {
                    float gap = g.reference.delta;
                    line = gapLine.Show((gap >= 0, RallyRun.Hundredths(Abs(gap))), static v =>
                        "PB   " + (v.Item1 ? "+" : "−") + (v.Item2 / 100d).ToString("F2") + " S"
                    );
                    pace = gap <= 0 ? mint : amber;
                }
                art.Rect(55, 216, 243, 40, A(night, .73f), 8);
                Label(line, 79, 235, 20, pace);
                if (run.checkpointClock > 0 && run.gates > 0)
                {
                    art.Rect(W * .5f - 214, 268, 421, 48, A(night, .84f), 10);
                    Label(
                        split.Show((run.gates, RallyRun.Hundredths(run.lastSplit)), static v =>
                            "GATE  " + v.Item1 + " / 4      " + RallyRun.FormatClock(v.Item2)
                        ),
                        W * .5f,
                        291,
                        22,
                        mint,
                        0,
                        1
                    );
                }
            }
            if (run.Endless || run.DriftMode)
            {
                art.Rect(55, 207, 233, 38, A(night, .65f), 7);
                Label(distance, 81, 225, 19, paper);
                if (run.Endless)
                    Label(gatesPassed.Show(run.gates, static v => v + "   GATES"), 272, 225, 18, steel, 0, 2);
            }
            if (!run.ready && !Controls.Rear && car.forward > -.5f)
            {
                if (g.stage != null && StageCall(where)) { }
                else if (g.service > 0 && (!g.warning.Active || g.InBox && car.speed < 10))
                    ServiceBoard(where.distance);
                else if (g.warning.Active)
                    EventBoard(g.warning, where.distance);
            }
            if (o.notes && !Controls.Rear)
            {
                if (!run.ready)
                    Pace(where.distance);
                Map(where);
            }
            if (run.ready)
            {
                // Project the starting arch so the instruction never covers its lights.
                float prompt = 85;
                var header = g.road.Get(6).p;
                var lens = g.rig.camera;
                float high = H * (1 - lens.WorldToViewportPoint(header + Vector3.up * 4.86f).y);
                float low = H * (1 - lens.WorldToViewportPoint(header + Vector3.up * 3.60f).y);
                if (high < prompt + 49 && low > prompt - 49)
                    prompt = Min(low + 54, H * .38f);
                art.Rect(W * .5f - 238, prompt - 30, 476, 61, A(night, .91f), 12);
                Label(
                    padActive ? "RT    ACCELERATE TO START" : "W    ACCELERATE TO START",
                    W * .5f,
                    prompt - 1,
                    30,
                    paper,
                    1,
                    1
                );
            }
            else if (run.blocked > 1.45f)
            {
                art.Rect(W * .5f - 210, 181, 420, 58, A(night, .91f), 9);
                Label(padActive ? "Y    RESET CAR" : "R    RESET CAR", W * .5f, 209, 28, amber, 1, 1);
            }
            else if (run.pending > 13)
            {
                art.Rect(W * .5f - 157, 183, 300, 67, A(night, .84f), 14);
                Label(
                    linked.Show((int)run.chain, static v => v > 0 ? "LINK  ×" + (v + 1) : "DRIFT"),
                    W * .5f - 129,
                    216,
                    25,
                    amber,
                    2
                );
                Label(
                    points.Show(RoundToInt(run.pending), static v => "+" + v),
                    W * .5f + 113,
                    212,
                    44,
                    paper,
                    1,
                    2
                );
                art.Rect(W * .5f - 157, 249, 300 * Clamp01(run.driftGrace / .51f), 4, amber);
            }
            else if (run.noteTime > 0 || run.wrongWay > .9f)
            {
                string note = run.wrongWay > .9f ? "WRONG WAY" : run.note;
                art.Rect(W * .5f - 251, 184, 486, 56, A(night, .83f), 11);
                Label(note, W * .5f, 211, 22, paper, 0, 1);
            }
            if ((run.ready || run.seconds < 6) && g.career.odometer < 1200)
            {
                string keys = padActive
                    ? "RT   Gas       LT   Brake       A   Handbrake       Y   Reset       MENU   Pause"
                    : "W   Gas       S   Brake       SPACE   Handbrake       R   Reset       ESC   Pause";
                float hint = H - 63;
                art.Rect(W * .5f - 367, hint - 25, 734, 51, A(night, .72f), 10);
                Label(keys, W * .5f, hint, 20, paper, 0, 1);
            }
        }

        void ServiceBoard(float distance)
        {
            float x = W - 448,
                y = 54;
            art.Rect(x, y, 367, 96, A(night, .90f), 16);
            art.Rect(x, y, 7, 96, mint, 16);
            art.Rect(x + 43, y + 23, 23, 50, mint, 7);
            art.Rect(x + 29, y + 36, 54, 23, mint, 7);
            float progress = g.pitProgress;
            int gap = Max(0, RoundToInt((g.service - distance - 8) * .2f) * 5);
            Label(progress >= 1 ? "READY" : "SERVICE", x + 103, y + 29, 31, paper, 1);
            Label(
                progress >= 1 ? "ALL CLEAR"
                    : g.InBox ? "STOP HERE"
                    : gap > 0 ? "PULL IN RIGHT"
                    : "STOP ON PAD",
                x + 99,
                y + 66,
                19,
                mint
            );
            if (progress > 0)
                art.Rect(x - 7, y + 91, 350 * progress, 5, mint, 1);
            if (gap > 0)
                Label(Metres(gap), x + 346, y + 66, 20, paper, 0, 2);
        }

        void EventBoard(Encounter e, float distance)
        {
            float x = W - 448,
                y = 54;
            Color accent = e.Major ? vermilion : amber;
            int gap = Max(0, RoundToInt((e.at - e.Radius - distance) / 5) * 5);
            art.Rect(x, y, 367, 96, A(night, .90f), 16);
            art.Rect(x, y, 7, 96, accent, 16);
            // Road warning diamond with an exclamation mark.
            float cx = x + 56,
                cy = y + 48;
            art.Tri(new Vector2(cx, cy - 30), new Vector2(cx + 30, cy), new Vector2(cx, cy + 30), accent);
            art.Tri(new Vector2(cx, cy - 30), new Vector2(cx, cy + 30), new Vector2(cx - 30, cy), accent);
            Label("!", cx, cy - 2, 34, night, 1, 1);
            Label(e.Name, x + 103, y + 29, 31, paper, 1);
            Label(e.Advice, x + 99, y + 66, 19, amber);
            Label(Metres(gap), x + 346, y + 66, 20, paper, 0, 2);
        }

        void Map(Location loc)
        {
            var centre = new Vector2(178, H - 149);
            for (int j = 0; j < 20; j++)
            {
                float a = j * PI * .1f;
                float b = (j + 1) * PI * .1f;
                art.Tri(
                    centre,
                    centre + new Vector2(Cos(a), Sin(a)) * 106,
                    centre + new Vector2(Cos(b), Sin(b)) * 106,
                    A(night, .56f)
                );
            }
            var angle = plan.Heading((int)loc.distance) * Deg2Rad;
            float c = Cos(angle),
                s = Sin(angle);
            for (int i = 0; i < 72; i++)
            {
                var rel = g.road.Point(loc.distance + (i - 21) * 3) - loc.p;
                trace[i] = centre + new Vector2(rel.x * c - rel.z * s, -rel.x * s - rel.z * c) * .685f;
                if (i == 0)
                    continue;
                var a = trace[i - 1];
                var b = trace[i];
                art.Line(a.x, a.y, b.x, b.y, 6, i <= 21 ? A(steel, .61f) : paper);
            }
            var mid = centre + Vector2.right * (loc.offset * .685f);
            var rot = Quaternion.Euler(0, 0, g.car.transform.eulerAngles.y - plan.Heading((int)loc.distance));
            Vector2 Point(float x, float y) => mid + (Vector2)(rot * new Vector3(x, y, 0));
            art.Tri(Point(-11, 11), Point(0, -15), Point(11, 11), vermilion);
        }

        void Pace(float distance)
        {
            if (!plan.NextCorner(distance, g.car.speed, out int side, out int grade, out int toGo))
                return;
            float x = W * .5f,
                y = 86;
            Color tag =
                grade == 1 ? vermilion
                : grade == 2 ? amber
                : mint;
            art.Rect(x - 115, y - 34, 220, 67, A(night, .8f), 11);
            art.Rect(x - 115, y - 34, 70, 67, tag, 11);
            if (grade == 1)
            {
                float a = x - 75 - side * 14,
                    b = a + side * 28;
                art.Line(a, y + 14, a, y - 10, 4, night);
                art.Line(a, y - 10, a + side * 6, y - 16, 4, night);
                art.Line(a + side * 6, y - 16, b - side * 6, y - 16, 4, night);
                art.Line(b - side * 6, y - 16, b, y - 10, 4, night);
                art.Line(b, y - 10, b, y + 14, 4, night);
                art.Line(b, y + 14, b + 8, y + 5, 4, night);
                art.Line(b, y + 14, b - 8, y + 5, 4, night);
            }
            else
                ink.Arrow(x - 75, y, 19, night, side);
            Label(difficulty.Show(grade, static v => v.ToString()), x - 12, y - 3, 42, paper, 1, 1);
            Label(Metres(toGo), x + 50, y, 21, paper, 0, 1);
        }
    }
}
