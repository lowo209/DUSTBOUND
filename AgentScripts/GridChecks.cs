using System;
using System.IO;
using System.Reflection;
using System.Text;
using Dustbound;
using UnityEngine;
using static UnityEngine.Mathf;

// Play Mode, at Home. Each entry simulates a separate 100 Hz heat, including
// the rigidbody solver, fixed update, actual input path and profile rewards.
public static class GridChecks
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string Coast() => Trial(7, Pace.Club, RaceMode.Chaos, 24);

    public static string Bend() => Trial(7, Pace.Expert, RaceMode.Standard, 15);

    public static string Late() => Trial(7, Pace.Rally, RaceMode.Chaos, 21);

    public static string Sprint() => Trial(7, Pace.Expert, RaceMode.Chaos, 46);

    public static string Club() => Trial(7, Pace.Club, RaceMode.Standard, 0);

    public static string Rally() => Trial(7, Pace.Rally, RaceMode.Standard, 0);

    public static string Expert() => Trial(7, Pace.Expert, RaceMode.Standard, 0);

    public static string WorksClub() => Trial(5, Pace.Club, RaceMode.Standard, 0, works: true);

    public static string WorksRally() => Trial(5, Pace.Rally, RaceMode.Standard, 0, works: true);

    public static string WorksExpert() => Trial(5, Pace.Expert, RaceMode.Standard, 0, works: true);

    public static string Duel() => Trial(1, Pace.Expert, RaceMode.Standard, 1, works: true);

    public static string Chaos() => Trial(7, Pace.Rally, RaceMode.Chaos, 1);

    public static string Rush() => Trial(7, Pace.Expert, RaceMode.Chaos, 2);

    public static string Attack() => Trial(7, Pace.Expert, RaceMode.TimeAttack, 0);

    public static string Block() => Trial(7, Pace.Rally, RaceMode.Standard, 0, true);

    public static string Pair() => Trial(1, Pace.Club, RaceMode.Chaos, 3);

    public static string Trio() => Trial(2, Pace.Rally, RaceMode.Standard, 4);

    public static string Four() => Trial(3, Pace.Expert, RaceMode.Chaos, 5);

    public static string Five() => Trial(4, Pace.Club, RaceMode.TimeAttack, 6);

    public static string Six() => Trial(5, Pace.Rally, RaceMode.Chaos, 7);

    public static string Seven() => Trial(6, Pace.Expert, RaceMode.Standard, 8);

    public static string Race() => Trial(7, Pace.Rally, RaceMode.Standard, 0, false, true);

    public static string Regrid() => Trial(3, Pace.Rally, RaceMode.Chaos, 1, false, true, true);

    static string Trial(
        int count,
        Pace pace,
        RaceMode mode,
        int heat,
        bool block = false,
        bool play = false,
        bool rollover = false,
        bool works = false
    )
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        if (!g || g.InRun || g.page != Page.Home)
            throw new Exception("Test at Home");
        var type = typeof(DustGame);
        var profile = type.GetProperty("career");
        var save = type.GetField("saveFile", Hidden);
        var input = type.GetField("input", Hidden);
        var tick = (Action)type.GetMethod("FixedUpdate", Hidden).CreateDelegate(typeof(Action), g);
        var old = g.career;
        string file = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".json");
        var path = save.GetValue(g);
        var sim = Physics.simulationMode;
        var report = new StringBuilder();
        try
        {
            var c = Career.Fresh();
            if (works)
            {
                c.garage = 255;
                c.selected = 5;
                c.outfits[5].parts = c.outfits[5].ownedParts = 63;
            }
            c.options.damage = true;
            profile.SetValue(g, c);
            save.SetValue(g, file);
            Physics.simulationMode = SimulationMode.Script;
            g.StartOffline(count, mode, pace, heat);
            var race = g.race;
            var pilot = race.me;
            if (pilot.entry.model != race.grid[1].entry.model)
                throw new Exception("Missing matched challenger");
            foreach (var who in race.grid)
            {
                if (who.entry.cpu && who.entry.trim.parts != pilot.entry.trim.parts)
                    throw new Exception("Unfair upgrade");
                who.car.body.interpolation = RigidbodyInterpolation.None;
            }
            if (!play && !block)
                pilot.Place(-62, Fork.Tunnel, 8, true);
            Physics.SyncTransforms();
            var autopilot = new Opponent(pilot, Pace.Rally, heat);
            var previous = new int[count + 1];
            int restarts = 0,
                staged = 0;
            float peak = 0;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int n = 0; n < 18500 && !race.complete && (play || race.finishers < count); n++)
            {
                if (play && race.started)
                    input.SetValue(g, autopilot.Drive(race, .01f));
                if (rollover && n == 1700)
                {
                    race.grid[1].car.body.rotation *= Quaternion.Euler(0, 0, 180);
                    pilot.car.body.rotation *= Quaternion.Euler(0, 0, 180);
                }
                tick();
                if (!race.started && Abs(race.grid[1].car.body.position.z - race.grid[1].Grid) > .13f)
                    throw new Exception("Early movement");
                foreach (var who in race.grid)
                {
                    if (who.resets != previous[who.slot])
                    {
                        if (restarts++ < 10)
                            report.AppendLine(
                                $"reset at {race.seconds:F2}s #{who.slot} {who.Distance:F1}m {who.route}"
                            );
                        previous[who.slot] = who.resets;
                    }
                    if (
                        who.committed
                        && who.Distance > race.track.jump.Far + 161
                        && who.route == Fork.Jump
                        && !who.landed
                        && who.Racing
                    )
                        throw new Exception("Missed landing counted");
                    peak = Max(peak, who.car.speed);
                }
                if (n % 35 == 0)
                    race.Animate();
                Physics.SyncTransforms();
                Physics.Simulate(.01f);
                staged = n;
            }
            timer.Stop();
            int finished = 0,
                contacts = 0,
                passed = 0,
                landed = 0;
            foreach (var who in race.order)
            {
                if (!play && who.local)
                    continue;
                if (who.Finished)
                    finished++;
                contacts += who.hits;
                passed += who.brain?.passes ?? 0;
                if (who.landed)
                    landed++;
                report.AppendLine(
                    $"{who.place} {who.Name, -6} {who.finish:F2}s {who.Distance:F1}m {who.route} air {who.landing:F1}s / {who.hits} hits / {who.resets} resets / {who.brain?.passes} passes"
                );
            }
            report.AppendLine(
                $"{mode} {pace} {finished} finished, {restarts} resets, {contacts} hits, {passed} passes, {landed} landings, {peak * 3.6f:F0} km/h; {staged} steps in {timer.ElapsedMilliseconds}ms"
            );
            if (works)
            {
                float target =
                    pace == Pace.Club ? 77
                    : pace == Pace.Rally ? 61
                    : 58.66f;
                if (!race.order[0].Finished || race.order[0].finish > target || restarts > 0)
                    throw new Exception("Check pace or recovery in the Works field: " + report);
            }
            if (play)
            {
                if (!pilot.Finished || g.page != Page.Results || !g.run.done || g.run.Earned < 120)
                    report.AppendLine("CHECK results");
                if (rollover && (pilot.resets < 1 || race.grid[1].resets < 1))
                    report.AppendLine("CHECK recovery");
                var score = g.run.air;
                if (
                    pilot.landed
                    && (score.Count < 1 || score.Points < 100 || score.Longest < 1 || c.airPoints != score.Points)
                )
                    throw new Exception("Jump not credited to the local player. " + report);
                report.AppendLine(
                    $"Player {pilot.place}/{race.Count}, +{g.run.Earned} credits, air {score.Longest:F2}s, {score.Points} points"
                );
                g.Rematch();
                if (g.run.air.Points != 0 || g.run.air.Count != 0)
                    throw new Exception("Airtime carried over");
                if (g.race == race || !g.run.ready || g.race.Count != count + 1 || g.race.round != heat + 1)
                    throw new Exception("Rematch");
            }
            else if (finished != count)
                report.AppendLine("CHECK unfinished grid");
            return report.ToString();
        }
        finally
        {
            if (g.InRun)
                g.Switch(Page.Home);
            Physics.simulationMode = sim;
            profile.SetValue(g, old);
            save.SetValue(g, path);
            g.preview = old.selected;
            g.Generate();
            g.Preview();
            g.ApplyPreferences();
            g.Switch(Page.Home);
            foreach (string n in new[] { "", ".new", ".bak" })
                if (File.Exists(file + n))
                    File.Delete(file + n);
        }
    }
}
