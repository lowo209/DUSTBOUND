using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Print;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RallyUI
    {
        static readonly string[] Formats = { "Standard Race", "Time Attack", "Chaos Rally" };
        static readonly string[] FormatsLarge = { "STANDARD RACE", "TIME ATTACK", "CHAOS RALLY" };
        static readonly string[] ClassName = { "Club", "Rally", "Expert" };
        static readonly string[] Ways = { "BRIDGE", "TUNNEL", "JUMP" };
        static readonly string[] WayNotes = { "Wide and steady", "Shortest line", "116 km/h target" };
        static readonly string[] PlaceNames = { "1ST", "2ND", "3RD", "4TH", "5TH", "6TH", "7TH", "8TH" };
        static readonly string[] Nos = { "1", "2", "3", "4", "5", "6", "7", "8" };

        void SetupAction(int id, int dx)
        {
            switch (id)
            {
                case 0:
                    g.StartOffline(g.opponents, g.format, g.difficulty);
                    break;
                case 1:
                    g.format = (RaceMode)Loop((int)g.format + dx, 3);
                    break;
                case 2:
                    ChangeVehicle(dx);
                    break;
                case 3:
                    g.opponents = 1 + Loop(g.opponents - 1 + dx, 7);
                    break;
                case 4:
                    g.difficulty = (Pace)Loop((int)g.difficulty + dx, 3);
                    break;
                case 5:
                    g.SetRaceLight((Sun)Loop((int)g.raceLight + dx, 3));
                    break;
            }
        }

        void GridSetup()
        {
            Title("SINGLE-PLAYER RACE");
            Action("GO TO GRID", 244, -1, rowWidth - 16, 73);
            Row("Race mode", Formats[(int)g.format], 345);
            Row("Vehicle", g.machine.name, 416);
            Row("AI opponents", Nos[g.opponents - 1], 487);
            Row("Difficulty", ClassName[(int)g.difficulty], 558);
            Row("Light", Times[(int)g.raceLight], 629);
            string hint = g.format switch
            {
                RaceMode.Chaos => "Expect a rougher run. Contact is on.",
                RaceMode.TimeAttack => "Race the clock with clear roads and no car contact.",
                _ => "First to the line wins. Contact is on.",
            };
            Label(hint, L + 5, 738, 24, paper, 3);
            Label(
                g.format == RaceMode.TimeAttack
                    ? g.TrackBest > 0
                        ? "PERSONAL BEST    /    " + RallyRun.Clock(g.TrackBest)
                        : "SET YOUR FIRST TIME"
                    : c.wins + " WINS     /     " + c.races + " RACES",
                L + 5,
                791,
                21,
                amber
            );
            RouteCard();
        }

        void RouteCard()
        {
            float width = Min(818, W - L * 2 - 683);
            float left = W - L - width;
            float y = H - 374;
            art.Rect(left, y, width, 221, A(night, .91f), 27);
            art.Rect(left + 24, y + 27, 6, 54, vermilion, 9);
            Label("SUMMIT DIVIDE", left + 53, y + 51, 54, paper, 1);
            Label("ALPINE    /    2.7 KM", W - L - 14, y + 52, 22, steel, 0, 2);
            art.Rect(left + 31, y + 101, width - 56, 1, A(paper, .24f));
            for (int i = 0; i < 3; i++)
            {
                var shade = CourseArt.Sign((Fork)i);
                float x = left + 35 + (width - 36) / 3 * i;
                art.Rect(x, y + 128, 7, 26, shade, 5);
                Label(Ways[i], x + 22, y + 139, 32, shade, 1);
                Label(i == 2 && o.mph ? "73 mph target" : WayNotes[i], x, y + 181, 22, paper, 3);
            }
        }

        void Standings()
        {
            var r = g.race;
            var pilot = r.me;
            float w = L + 568;
            art.Wash(0, 0, w, H, A(night, .98f), A(night, .89f));
            art.Wash(w, 0, 124, H, A(night, .89f), A(night, 0));
            art.Wash(0, H - 264, W, 264, A(night, 0), A(night, .82f), true);
            art.Wash(w, 0, W - w, 232, A(night, .49f), A(night, 0), true);
            ink.Mark(L, 54, .68f);
            Label("SUMMIT DIVIDE    /    " + FormatsLarge[(int)r.mode], L + 70, 68, 22, steel);
            Label(
                pilot.retired ? "DNF"
                    : pilot.place == 1 ? "VICTORY"
                    : PlaceNames[pilot.place - 1] + " PLACE",
                L,
                163,
                91,
                paper,
                1
            );
            Label(pilot.retired ? "" : RallyRun.Clock(pilot.finish), L + 543, 164, 50, amber, 1, 2);
            Label("DRIVER", L + 82, 248, 20, steel);
            Label("ROUTE", L + 305, 248, 20, steel);
            Label("AT FLAG", L + 546, 248, 20, steel, 0, 2);
            for (int i = 0; i < r.Count; i++)
            {
                var who = r.order[i];
                float y = 274 + i * 43;
                art.Rect(L, y, 550, 39, who.local ? vermilion : A(paper, i % 2 == 0 ? .106f : .052f), 6);
                Label(Nos[i], L + 23, y + 18, 26, paper, 1);
                art.Rect(L + 58, y + 9, 7, 21, who.entry.trim.Body, 4);
                Label(who.Name, L + 83, y + 19, 23, paper);
                Label(
                    who.committed ? Ways[(int)who.route] : "-",
                    L + 305,
                    y + 19,
                    19,
                    who.local ? paper : steel,
                    2
                );
                string mark =
                    who.retired ? "DNF"
                    : who.Finished ? RallyRun.Clock(who.finish)
                    : RoundToInt(Max(0, r.track.finish - who.Distance)) + " m left";
                Label(mark, L + 536, y + 19, 22, paper, 0, 2);
            }
            Label("+" + g.run.Earned.ToString("N0") + " CR", L, 658, 31, amber, 1);
            Label(
                pilot.retired ? "NO FINISH BONUS"
                    : g.run.personalBest ? "NEW PERSONAL BEST"
                    : pilot.landed ? "VALLEY JUMP   +65 CR"
                    : "SAVED TO PROFILE",
                L + 542,
                659,
                21,
                mint,
                0,
                2
            );
            AirRecap(L + 546, 222, true);
            Action(r.Online ? (g.room.Host ? "NEXT HEAT" : "READY FOR REMATCH") : "REMATCH", 711, -1, 535, 67);
            Action(r.Online ? "PRIVATE ROOM" : "RACE SETUP", 789, -1, 535, 67);
            Action(r.Online ? (g.room.Host ? "CLOSE ROOM" : "LEAVE ROOM") : "MAIN MENU", 867, -1, 535, 67);
            for (int i = 0; i < Min(3, r.Count); i++)
            {
                var who = r.order[i];
                if (who.retired)
                    continue;
                var screen = g.rig.camera.WorldToViewportPoint(who.car.transform.position + Vector3.up * 2.83f);
                float x = screen.x * W,
                    y = (1 - screen.y) * H;
                art.Rect(x - 87, y - 23, 174, 48, A(night, .92f), 7);
                art.Rect(x - 87, y - 23, 43, 48, i == 0 ? amber : steel, 7);
                Label(Nos[i], x - 62, y - 1, 31, night, 1, 1);
                Label(who.Name, x + 23, y + 1, who.Name.Length > 7 ? 16 : 21, paper, 0, 1);
            }
            Bottom();
        }
    }
}
