using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Print;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RallyUI
    {
        readonly Vector2[] markers = new Vector2[8];
        Readout<int> gridSize,
            graceSeconds;
        string watched,
            watching;
        Readout<(int, int)> mySpot;
        readonly string[] lightText = { "GO", "1", "2", "3" };

        void GridIntro()
        {
            var r = g.race;
            float y = H - 218;
            art.Wash(0, H - 406, W, 406, A(night, 0), A(night, .84f), true);
            art.Rect(L, y, 10, 140, vermilion, 24);
            Label(FormatsLarge[(int)r.mode], L + 51, y + 19, 25, amber);
            Label("SUMMIT DIVIDE", L + 37, y + 83, 101, paper, 1);
            Label(
                gridSize.Show(r.Count, static n => "2.7 KM    /    " + Nos[n - 1] + " CARS"),
                W - L,
                H - 97,
                30,
                paper,
                0,
                2
            );
            if (r.seconds >= -3)
                Countdown();
        }

        void Countdown()
        {
            float t = g.race.seconds;
            if (t < -3 || t > .68f)
                return;
            int k = Clamp(CeilToInt(-t), 0, 3);
            float a = 1 - SmoothStep(0, 1, (t - .23f) / .45f);
            float x = W * .5f,
                y = H * .25f;
            float pulse = 1 - Clamp01((t + k) * 4.7f);
            art.Rect(x - 88, y - 92, 158, 174, A(night, .79f * a), 27);
            art.Rect(x - 88, y + 76, 158, 7, A(k == 0 ? mint : vermilion, a), 1);
            Label(lightText[k], x + 5, y - 14, RoundToInt(137 + 18 * pulse), A(k == 0 ? mint : paper, a), 1, 1);
        }

        void RaceHUD()
        {
            var r = g.race;
            var me = r.me;
            float s = me.Distance;
            int left = CeilToInt(Max(0, r.track.finish - s));
            art.Rect(59, 55, 327, 95, A(night, .84f), 17);
            art.Rect(59, 55, 7, 95, vermilion, 17);
            Label(FormatsLarge[(int)r.mode], 92, 79, 20, steel);
            Timer(RallyRun.Hundredths(me.Finished ? me.finish : Max(0, r.seconds)));
            Label(
                mySpot.Show((me.place, r.Count), static v => v.Item1 + " / " + v.Item2),
                365,
                106,
                38,
                amber,
                1,
                2
            );
            art.Rect(50, 155, 327, 49, A(night, .71f), 9);
            if (me.Finished)
                Label("ACROSS THE LINE", 74, 179, 21, paper);
            else
                FinishDistance(left, 74, 179, 21, paper);
            art.Rect(50, 204, 327, 6, A(night, .69f));
            art.Rect(50, 204, 327 * Clamp01(s / r.track.finish), 6, amber);
            int start = Clamp(me.place - 3, 0, Max(0, r.Count - 5));
            for (int i = start; i < Min(r.Count, start + 5); i++)
            {
                var driver = r.order[i];
                float y = 220 + (i - start) * 34;
                art.Rect(50, y, 242, 31, driver == me ? vermilion : A(night, .62f), 6);
                Label(Nos[i], 66, y + 14, 21, paper, 1);
                Label(driver.Name, 100, y + 15, 19, driver.retired ? steel : paper);
                if (driver.retired)
                    Label("OUT", 281, y + 14, 16, steel, 2, 2);
                else if (driver.Finished)
                    ink.Icon(9, 269, y + 16, .7f, cream);
                else if (r.track.Divided(driver.Distance))
                    art.Rect(262, y + 8, 13, 14, CourseArt.Sign(driver.line), 4);
            }
            if (r.seconds > -1)
                Tags(r);
            if (r.Online && r.cutoff > 0 && (me.Finished || r.cutoff - r.seconds < 36))
            {
                string title = "FINISH WITHIN";
                if (me.Finished)
                {
                    title = "WAITING FOR RESULTS";
                    for (int i = 0; i < r.Count; i++)
                        if (r.order[i].Racing)
                        {
                            if (watched != r.order[i].Name)
                            {
                                watched = r.order[i].Name;
                                watching = "WATCHING    /    " + watched;
                            }
                            title = watching;
                            break;
                        }
                }
                art.Rect(W * .5f - 238, 55, 476, 70, A(night, .87f), 10);
                Label(title, W * .5f - 201, 90, 22, paper);
                Label(
                    graceSeconds.Show(CeilToInt(Max(0, r.cutoff - r.seconds)), static v => v + " S"),
                    W * .5f + 208,
                    90,
                    28,
                    amber,
                    1,
                    2
                );
                if (me.Finished)
                    return;
            }
            Plot(r);
            if (r.seconds > .35f)
                Caution(r, s);
            if (r.seconds > 0 && g.run.noteTime > 0 && !string.IsNullOrEmpty(g.run.note))
            {
                art.Rect(W * .5f - 222, 187, 438, 48, A(night, .79f), 9);
                Label(g.run.note, W * .5f, 210, 21, paper, 0, 1);
            }
            Countdown();
        }

        void Caution(RaceHeat r, float s)
        {
            var me = r.me;
            var j = r.track.jump;
            var eventSite = r.events.Next(s);
            float x = W - 439;
            void Tile(string top, string bottom, Color accent, int metres = -1)
            {
                art.Rect(x, 55, 353, 101, A(night, .84f), 18);
                art.Rect(x, 55, 7, 101, accent, 18);
                Label(top, x + 34, 85, 32, paper, 1);
                Label(bottom, x + 28, 126, 21, accent);
                if (metres >= 0)
                    Label(MarkerDistance(metres), x + 338, 85, 21, paper, 2, 2);
            }
            if (g.run.wrongWay > .65f)
                Tile("WRONG WAY", "Turn around", vermilion);
            else if (me.grace > 0)
                Tile("RECOVERY", "Clear the racing line", mint);
            else if (me.line == Fork.Jump && s >= j.at - 198 && s <= j.Far + 114)
            {
                if (me.landed)
                    Tile("LANDED", "Valley jump    +65 CR", mint);
                else if (s < j.at)
                    Tile("VALLEY JUMP", "Line up at 116 km/h", amber, CeilToInt(j.at - s));
                else
                    Tile("IN FLIGHT", "Hold your line", mint);
            }
            else if (eventSite != null)
                Tile(
                    eventSite.Label,
                    eventSite.side > 0 ? "Keep left" : "Keep right",
                    amber,
                    CeilToInt(Max(0, eventSite.at - s))
                );
            else if (s >= r.track.divide - 220 && s <= r.track.divide + 19)
            {
                art.Rect(x - 101, 55, 454, 104, A(night, .84f), 19);
                Label("CHOOSE YOUR LINE", x - 67, 83, 31, paper, 1);
                for (int i = 0; i < 3; i++)
                {
                    float left = x - 75 + i * 139;
                    var tint = CourseArt.Sign((Fork)i);
                    art.Rect(left, 116, 7, 23, tint, 4);
                    Label(Ways[i], left + 17, 127, 22, paper, 2);
                }
            }
            else if (s > r.track.merge - 119 && s < r.track.merge + 3)
                Tile("MERGE", "Watch both sides", amber, CeilToInt(Max(0, r.track.merge - s)));
            else
            {
                int at = (int)s;
                var a = r.track.Row(at, me.line);
                float bend = Vector3.Dot(r.track.Row(at + 107, me.line).fwd, a.side);
                if (Abs(bend) > .47f)
                    Tile(
                        bend > 0 ? "RIGHT" : "LEFT",
                        r.track.Material(s + 75, me.line) == Surface.Gravel ? "Gravel" : "Asphalt",
                        mint
                    );
            }
        }

        void Tags(RaceHeat r)
        {
            var view = g.rig.camera;
            int n = 0;
            var eye = view.transform.position;
            for (int i = 0; i < r.Count; i++)
            {
                var who = r.order[i];
                if (who.local || !who.Racing || who.shell.Occlusion > .25f || who == r.Subject)
                    continue;
                if (
                    who.line != r.me.line
                    && (who.line == Fork.Tunnel || r.me.line == Fork.Tunnel)
                    && Min(who.Distance, r.me.Distance) < SummitDivide.Exit
                    && Max(who.Distance, r.me.Distance) > SummitDivide.Portal
                )
                    continue;
                var target = who.car.transform.position + Vector3.up * (who.car.spec.height + .67f);
                var screen = view.WorldToViewportPoint(target);
                if (
                    screen.z < 4
                    || screen.z > 108
                    || screen.x < .065f
                    || screen.x > .935f
                    || screen.y < .3f
                    || screen.y > .805f
                )
                    continue;
                var p = new Vector2(screen.x * W, (1 - screen.y) * H);
                if (
                    p.x < 411 && p.y < 427
                    || Physics.Linecast(eye, target, (1 << 8) | (1 << 9), QueryTriggerInteraction.Ignore)
                )
                    continue;
                // Moving up to avoid one label can put us on a previous one.
                // Recheck the stack. Each move clears at least one more label.
                for (int j = 0; j < n; j++)
                {
                    if (Abs(markers[j].x - p.x) >= 155 || Abs(markers[j].y - p.y) >= 36)
                        continue;
                    p.y = markers[j].y - 37;
                    j = -1;
                }
                if (p.y < 215)
                    continue;
                markers[n++] = p;
                float alpha = 1 - InverseLerp(73, 108, screen.z);
                art.Rect(p.x - 74, p.y - 37, 145, 32, A(night, .78f * alpha), 6);
                art.Rect(p.x - 74, p.y - 37, 31, 32, A(who.entry.trim.Body, alpha), 6);
                Label(
                    Nos[i],
                    p.x - 55,
                    p.y - 22,
                    21,
                    A(who.entry.trim.Body.grayscale > .56f ? night : paper, alpha),
                    1,
                    1
                );
                Label(who.Name, p.x + 16, p.y - 21, who.Name.Length > 7 ? 14 : 18, A(paper, alpha), 0, 1);
            }
        }

        void Plot(RaceHeat r)
        {
            var origin = new Vector2(177, H - 155);
            for (int i = 0; i < 24; i++)
            {
                float a = i * PI / 12,
                    d = a + PI / 12;
                art.Tri(
                    origin,
                    origin + new Vector2(Cos(a), Sin(a)) * 111,
                    origin + new Vector2(Cos(d), Sin(d)) * 111,
                    A(night, .58f)
                );
            }
            var who = r.me;
            float s = who.Distance;
            var row = r.track.Row((int)s, who.line);
            var p = who.car.transform.position;
            Vector2 ScreenPoint(Vector3 v)
            {
                var d = v - p;
                return new Vector2(Vector3.Dot(d, row.side), -Vector3.Dot(d, row.fwd)) * .72f;
            }
            bool fork = s > r.track.divide - 142 && s < r.track.merge + 131;
            for (int k = fork ? 0 : 1; k < (fork ? 3 : 2); k++)
            {
                var line = (Fork)k;
                var last = Vector2.zero;
                for (int j = -12; j <= 31; j++)
                {
                    float at = s + j * 5;
                    var offset = ScreenPoint(r.track.Guide(at, line));
                    if (
                        j > -12
                        && at <= r.track.finish
                        && offset.sqrMagnitude < 11449
                        && last.sqrMagnitude < 11449
                        && !(line == Fork.Jump && r.track.jump.Hole((int)at))
                    )
                    {
                        var tone = fork ? CourseArt.Sign(line) : paper;
                        art.Line(
                            origin.x + last.x,
                            origin.y + last.y,
                            origin.x + offset.x,
                            origin.y + offset.y,
                            5,
                            A(tone, j < 0 ? .45f : .9f)
                        );
                    }
                    last = offset;
                }
            }
            for (int i = 0; i < r.Count; i++)
            {
                var other = r.grid[i];
                if (!other.Racing || other.local)
                    continue;
                var at = ScreenPoint(other.car.transform.position);
                if (at.sqrMagnitude < 10816)
                    art.Rect(origin.x + at.x - 4, origin.y + at.y - 4, 9, 9, amber);
            }
            float angle = Atan2(
                Vector3.Dot(who.car.transform.forward, row.side),
                Vector3.Dot(who.car.transform.forward, row.fwd)
            );
            Vector2 nose = new(Sin(angle), -Cos(angle)),
                side = new(Cos(angle), Sin(angle));
            art.Tri(origin + nose * 14, origin - nose * 9 + side * 9, origin - nose * 9 - side * 9, vermilion);
        }
    }
}
