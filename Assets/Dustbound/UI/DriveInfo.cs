using UnityEngine;
using static Dustbound.Print;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RallyUI
    {
        bool CanContinue => g.page == Page.Home || g.page == Page.Results && g.OnTour;
        string SpeedUnit => o.mph ? "MPH" : "KM/H";

        int Speed(float kph) => RoundToInt(o.mph ? kph / 1.609344f : kph);

        StageCard suggestion;
        int suggestedRoot,
            suggestedTour;
        string shortcut;

        string SuggestedStage(int r, int n)
        {
            if (
                suggestion == null
                || suggestion.region != r
                || suggestion.node != n
                || suggestedRoot != journey.root
                || suggestedTour != journey.tours[r]
            )
            {
                suggestion = journey.Card(r, n);
                suggestedRoot = journey.root;
                suggestedTour = journey.tours[r];
                shortcut = "Continue Career   /   " + Championship.Regions[r] + "   /   " + suggestion.name;
            }
            return shortcut;
        }

        void DriveDisplay()
        {
            var race = g.race;
            if (g.hudMode != 2 || g.run.ready || race != null && (race.seconds <= .7f || race.me.Finished))
                Hud();
            if (g.retryHold <= .08f)
                return;
            float x = W * .5f - 136,
                y = H - 177;
            art.Rect(x, y, 272, 54, A(night, .93f), 9);
            art.Rect(x, y + 49, 272 * Clamp01(g.retryHold), 5, amber, 1);
            Label(
                padActive ? "HOLD UP    /    RESTART" : "HOLD T    /    RESTART",
                x + 140,
                y + 24,
                21,
                paper,
                0,
                1
            );
        }

        readonly string[] flightTimes = new string[451],
            flightSpans = new string[241];
        Readout<int> flightAward;

        void FlightMeter(AirScore score)
        {
            bool shown = score.Flying;
            if (!shown && score.Receipt <= 0)
                return;
            bool pending = shown && score.Settling;
            float fade = shown ? 1 : SmoothStep(0, 1, score.Receipt * 4);
            var accent = A(shown ? amber : mint, fade);
            float x = W - 425,
                y = H - (o.damage && g.car.damage > .035f ? 340 : 288);
            float duration = shown ? score.Seconds : score.LastTime;
            float distance = shown ? score.Span : score.LastSpan;
            art.Rect(x, y, 344, 64, A(night, .91f * fade), 12);
            art.Rect(x, y, 6, 64, accent, 12);

            // Stamp the same arc on the speed cluster during flight and on landing.
            float progress = pending || !shown ? 1 : 1 - Exp(-duration);
            for (int i = 0; i < 10; i++)
            {
                float a = i * .1f,
                    b = a + .1f;
                art.Line(
                    x + 25 + a * 44,
                    y + 40 - 72 * a * (1 - a),
                    x + 25 + b * 44,
                    y + 40 - 72 * b * (1 - b),
                    3,
                    i < progress * 10 ? accent : A(steel, fade * .33f)
                );
            }
            art.Rect(x + 21 + 44 * progress, y + 36 - 72 * progress * (1 - progress), 7, 8, accent, 2);
            Label(
                shown
                    ? pending
                        ? "TOUCHDOWN"
                        : "AIRTIME"
                    : flightAward.Show(score.LastPoints, static p => "+" + p + " PTS"),
                x + 86,
                y + 31,
                29,
                accent,
                1
            );
            Label(
                Dial(flightTimes, RallyRun.Hundredths(duration), static t => (t * .01f).ToString("F2") + " S"),
                x + 323,
                y + 20,
                22,
                A(paper, fade),
                0,
                2
            );
            Label(
                Dial(flightSpans, RoundToInt(distance), static m => m + " M"),
                x + 320,
                y + 44,
                18,
                A(steel, fade),
                0,
                2
            );
        }

        void AirRecap(float x, float y, bool compact = false)
        {
            var a = g.run.air;
            if (a.Count == 0)
                return;
            string detail =
                a.Count == 1
                    ? a.Longest.ToString("F2") + " S    /    " + a.Farthest.ToString("F1") + " M"
                    : a.Count + " LANDED    /    BEST " + a.Longest.ToString("F2") + " S";
            Label(
                "AIRTIME    +" + a.Points.ToString("N0") + " PTS    /    " + detail,
                x,
                y,
                compact ? 19 : 23,
                mint,
                0,
                2
            );
        }

        void RunSummary()
        {
            var run = g.run;
            float right = W - L;
            Label("ON THIS RUN", right, 385, 43, paper, 1, 2);
            Label(
                Speed(run.bestSpeed) + " " + SpeedUnit + " TOP     /     " + run.crashes + " IMPACTS",
                right,
                451,
                23,
                steel,
                0,
                2
            );
            Label(
                run.drifts + " DRIFTS     /     " + run.highestDrift.ToString("F2") + " S LONGEST",
                right,
                505,
                23,
                steel,
                0,
                2
            );
            if (run.air.Count > 0)
                AirRecap(right, 559);
            else
                Label("Land on the road to score airtime", right, 559, 23, steel, 3, 2);
            if (run.Timed)
                Label(
                    "GOLD   "
                        + RallyRun.Clock(run.Gold)
                        + "     /     BEST   "
                        + (run.previousBest > 0 ? RallyRun.Clock(run.previousBest) : "—"),
                    right,
                    621,
                    23,
                    amber,
                    0,
                    2
                );
            Label(
                padActive
                    ? "D-PAD DOWN    Display       HOLD UP    Restart"
                    : "H    Display       HOLD T    Restart",
                right,
                927,
                21,
                paper,
                0,
                2
            );
        }

        string StageResult(RallyRun run)
        {
            if (!run.Timed)
                return run.personalBest ? "NEW PERSONAL BEST" : "CHALLENGE COMPLETE";
            int ticks = RallyRun.Hundredths(run.seconds);
            if (run.personalBest && run.previousBest > 0)
                return "NEW BEST     /     "
                    + ((RallyRun.Hundredths(run.previousBest) - ticks) * .01f).ToString("F2")
                    + " S FASTER";
            string text = run.personalBest ? "NEW BEST" : "STAGE COMPLETE";
            if (run.medal == 3)
                return text;
            float goal =
                run.medal == 2 ? run.Gold
                : run.medal == 1 ? run.Silver
                : run.Bronze;
            int gap = ticks - RallyRun.Hundredths(goal);
            return text
                + "     /     "
                + (gap * .01f).ToString("F2")
                + " S TO "
                + Caps(RallyRun.Medals[run.medal + 1]);
        }
    }
}
