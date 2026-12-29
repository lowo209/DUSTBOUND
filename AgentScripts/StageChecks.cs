using System;
using System.IO;
using System.Reflection;
using System.Text;
using Dustbound;
using UnityEngine;
using static UnityEngine.Mathf;
using EventType = Dustbound.EventType;

// Drive the actual FixedUpdate with a simple path follower. The Physics scene,
// controller and route are live but no graphics are drawn between ticks.
// Use a new throwaway career and restore the workshop even on a failed check.
public static class StageChecks
{
    public static string Scenic() => Exercise(Route.Scenic, false);

    public static string Rally() => Exercise(Route.Rally, false);

    public static string Extreme() => Exercise(Route.Extreme, false);

    public static string Fleet() => Exercise(Route.Rally, true);

    public static string Warnings() => Exercise(Route.Extreme, false, true);

    public static string Major() => Exercise(Route.Rally, false, true, 4324);

    public static string Bosses() => Exercise(Route.Rally, false, true, 732771, 6);

    public static string Secrets() => Exercise(Route.Rally, false, true, 732771, 7);

    public static string Sunfields() => Exercise(Route.Rally, false, true, 732771, 8);

    public static string Cedar() => Exercise(Route.Rally, false, true, 732771, 9);

    public static string Copper() => Exercise(Route.Rally, false, true, 732771, 10);

    public static string Pass() => Exercise(Route.Rally, false, true, 732771, 11);

    public static string Frost() => Exercise(Route.Rally, false, true, 732771, 12);

    public static string Traverse() => Exercise(Route.Rally, false, true, 732771, 13);

    public static string Playthrough() => Exercise(Route.Rally, false, true, 732771, playthrough: true);

    static DriveInput Follow(DustGame g, bool warnings, bool findSpur = false)
    {
        RallyCar car = g.car;
        float speed = car.speed,
            s = g.loc.distance;
        float ahead = Clamp(4 + speed * .63f, 5, 21);
        var target = g.road.Point(s + ahead) - car.body.position;
        float limitAtSite = 36;
        if (warnings && g.warning.Active)
        {
            var e = g.warning;
            float approach = e.at - e.Radius - s;
            float danger = 1 - SmoothStep(0, 1, InverseLerp(6, 54, approach - ahead));
            if (e.kind != Incident.Gust && e.kind != Incident.Squall)
                target -= g.road.Get(FloorToInt(s + ahead)).side * e.side * 1.39f * danger;
            float cap = e.kind == Incident.Ice || e.kind == Incident.Squall ? 12 : 19;
            limitAtSite = Sqrt(cap * cap + Max(0, approach - 4) * 9);
        }
        if (findSpur)
        {
            float approach = StageCard.Marker - s - ahead;
            var row = g.road.Get(FloorToInt(s + ahead));
            float w = 1 - SmoothStep(0, 1, InverseLerp(6, 48, Abs(approach)));
            target += row.side * (row.half + 3.54f) * w;
            if (approach > -45)
                limitAtSite = Min(limitAtSite, Sqrt(225 + Max(0, approach - 25) * 8));
        }
        if (g.OnTour && g.stage.card.Secret && !g.stage.Complete)
        {
            float approach = g.stage.Next - s - ahead;
            float w = 1 - SmoothStep(0, 1, InverseLerp(6, 47, Abs(approach)));
            target += g.road.Get(FloorToInt(s + ahead)).side * g.stage.card.Lane(g.stage.passed) * w;
            limitAtSite = Min(limitAtSite, Sqrt(225 + Max(0, approach - 4) * 8));
        }
        target.y = 0;
        var velocity = Vector3.ProjectOnPlane(car.body.linearVelocity, Vector3.up);
        var aim = Vector3.Slerp(car.transform.forward, velocity.normalized, InverseLerp(6, 15, speed) * .62f);
        float angle = Clamp(Vector3.SignedAngle(aim, target, Vector3.up), -88, 88);
        float steer = Atan2(2 * car.spec.wheelbase * Sin(angle * Deg2Rad), ahead) * Rad2Deg;
        float limit = Max(4.5f, car.spec.steer / (1 + .0078f * speed * speed));
        steer = Clamp(steer * 1.14f / limit - car.body.angularVelocity.y * .11f, -1, 1);

        // Conservative speed plan, capped at 129.6 km/h. This is a repeatable
        // cornering test and does not attempt to estimate a human record.
        float desired = Min(36, limitAtSite);
        float grip = g.handling.surfaces[(int)car.wheels[0].surface].lateral;
        for (int i = 0; i < 80; i += 5)
        {
            float arc = Abs(g.road.Bend(s + i - 1, 12)) * Deg2Rad;
            float cornerSq = 12 * (g.OnTour ? 4.75f : 7.3f) * grip / Max(.006f, arc);
            desired = Min(desired, Sqrt(cornerSq + Max(i - 4, 0) * (g.OnTour ? 7.53f : 12) * grip));
        }
        if (Abs(g.loc.offset) > 3)
            desired *= .65f;
        return new DriveInput(
            steer,
            Clamp01((desired - speed) * .68f + .15f),
            Clamp01((speed - desired - 1) * .39f)
        );
    }

    static string FirstRegion(DustGame g, FieldInfo input, Action tick, string file)
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var late = (Action)typeof(DustGame).GetMethod("LateUpdate", hidden).CreateDelegate(typeof(Action), g);
        var act = typeof(RallyUI).GetMethod("Act", hidden);
        var move = typeof(RallyUI).GetMethod("NavigateMap", hidden);
        int checks = 0;
        var summary = new StringBuilder();
        void Require(bool ok, string msg)
        {
            if (!ok)
                throw new Exception(msg + " / " + g.page + " / " + g.menus.Focus + " / " + summary);
            checks++;
        }
        void Button(int id)
        {
            g.menus.Select(id);
            late();
            int choices = (int)typeof(RallyUI).GetField("count", hidden).GetValue(g.menus);
            Require(id < choices, $"Button {id} unavailable");
            act.Invoke(g.menus, new object[] { 1, true });
            late();
        }
        void Move(int dx, int dy, int expected)
        {
            move.Invoke(g.menus, new object[] { dx, dy });
            late();
            Require(g.menus.Focus == expected, $"Map navigation to {expected}");
        }
        var c = g.career;
        var j = c.journey;
        g.preview = c.selected;
        g.Generate();
        g.Preview();
        g.Switch(Page.Home);
        Button(2);
        Require(g.page == Page.Tour && g.menus.Focus == 0 && !j.Open(1) && c.garage == 1, "Fresh map");
        Move(0, -1, 8);
        Move(1, 0, 9);
        Button(9);
        Require(j.current == 0 && g.page == Page.Tour, "Locked region");
        Button(6);
        Button(7);
        Require(!g.InRun && g.page == Page.Tour && !j.Available(0, 7), "Locked stage");
        int count = 0;
        foreach (int n in new[] { 0, 7, 2, 3, 4, 6 })
        {
            if (n == 7)
            {
                Require(j.Found(0) && j.Available(0, 7), "Discovery");
                Require(g.menus.Focus == 1, "First fork");
                Move(1, 0, 3);
                Move(0, 1, 7);
            }
            if (n == 2)
            {
                foreach (var trim in c.outfits)
                    Require((trim.ownedLiveries & 32) != 0, "Airmail");
                Move(0, 1, 2);
            }
            if (n == 3 || n == 4 || n == 6)
                Require(g.menus.Focus == n, "Suggested next stage");
            Button(n);
            Require(g.page == Page.Race && g.OnTour && g.stage.card.node == n, "Start stage " + n);
            g.car.body.interpolation = RigidbodyInterpolation.None;
            Physics.SyncTransforms();
            for (int t = 0; g.page == Page.Race && t < 24000; t++)
            {
                input.SetValue(g, Follow(g, true, n == 0));
                tick();
                Physics.SyncTransforms();
                Physics.Simulate(Time.fixedDeltaTime);
            }
            late();
            count++;
            summary.AppendLine(
                $"{g.plan.card.name} {g.run.seconds:F2}s, {g.run.crashes} impacts, {g.run.recoveries} retries, {g.run.stageCredit} CR."
            );
            Require(
                g.page == Page.Results
                    && g.run.done
                    && g.stage.Complete
                    && g.run.personalBest
                    && g.run.stageCredit > 0,
                "Finish"
            );
            var snapshot = Career.Load(file);
            Require(
                snapshot.journey.Won(0, n)
                    && snapshot.journey.Found(0)
                    && snapshot.records.Count == count
                    && snapshot.credits == c.credits,
                "Persisted finish"
            );
            Button(0);
            Require(g.page == Page.Tour && !g.InRun && ReferenceEquals(g.plan, c.route), "Return to map");
        }
        Require(j.current == 1 && j.Open(1) && !j.Open(2) && c.Own(1), "Boss reward");
        Button(14);
        Require(c.selected == 1, "New vehicle selection");
        Button(8);
        int oldRoad = j.Card(0, 0).seed;
        Button(16);
        Require(
            j.Card(0, 0).seed != oldRoad && !j.Done(0, 0) && j.Available(0, 7) && j.Open(1) && j.Cleared(0) == 6,
            "Fresh draw with unlocks"
        );
        Button(9);
        g.Back();
        Require(g.page == Page.Home, "Exit to Home");
        var reloaded = Career.Load(file);
        typeof(DustGame).GetProperty("career").SetValue(g, reloaded);
        g.Generate();
        g.Preview();
        Button(2);
        j = reloaded.journey;
        Require(
            j.current == 1
                && j.Open(0)
                && j.Open(1)
                && !j.Open(2)
                && j.Found(0)
                && j.Won(0, 6)
                && j.Won(0, 7)
                && j.tours[0] == 1,
            "Reloaded map"
        );
        Require(
            reloaded.selected == 1
                && reloaded.Own(1)
                && (reloaded.outfits[1].ownedLiveries & 32) != 0
                && reloaded.route.seed == 6312
                && reloaded.records.Count == 6,
            "Reloaded garage and route"
        );
        g.Back();
        return summary
            .AppendLine(
                $"{checks} checks passed, {reloaded.credits} CR, six records and both rewards retained after reload."
            )
            .ToString();
    }

    static string Exercise(
        Route profile,
        bool fleet,
        bool warnings = false,
        int seed = 4317,
        int tour = -1,
        bool playthrough = false
    )
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        if (g == null || g.career == null || g.page != Page.Home || g.InRun)
            throw new InvalidOperationException("Run from the home screen in Play mode.");
        var game = typeof(DustGame);
        const BindingFlags field = BindingFlags.Instance | BindingFlags.NonPublic;
        var input = game.GetField("input", field);
        var tick = (Action)game.GetMethod("FixedUpdate", field).CreateDelegate(typeof(Action), g);
        var save = game.GetField("saveFile", field);
        var profileProperty = game.GetProperty("career");
        var oldCareer = g.career;
        var oldFile = save.GetValue(g);
        var sim = Physics.simulationMode;
        string folder = Path.Combine(Application.temporaryCachePath, "drive-" + Guid.NewGuid().ToString("N"));
        var summary = new StringBuilder();
        var c = Career.Fresh();
        c.journey = Championship.New(seed);
        c.route.seed = 6312;
        if (!playthrough)
        {
            c.garage = 255;
            c.journey.secrets = 63;
            for (int i = 0; i < 6; i++)
                c.journey.wins[i] = c.journey.sheet[i] = 63;
            if (tour >= 0)
                for (int i = 0; i < 6; i++)
                    c.journey.wins[i] |= 64;
            c.options.ghost = false;
            c.options.damage = true;
            c.route.profile = profile;
            c.route.seed = seed;
            c.route.mode = EventType.TimeAttack;
            c.route.tour = true;
        }
        try
        {
            save.SetValue(g, Path.Combine(folder, "test.json"));
            profileProperty.SetValue(g, c);
            Physics.simulationMode = SimulationMode.Script;
            if (playthrough)
                return FirstRegion(g, input, tick, (string)save.GetValue(g));
            for (
                int i = 0;
                i
                    < (
                        fleet ? Career.Fleet
                        : tour >= 0 ? 6
                        : 5
                    );
                i++
            )
            {
                c.selected = fleet ? i : 0;
                c.route.start = fleet || tour >= 0 ? Biome.Forest : (Biome)i;
                c.records.Clear();
                g.preview = c.selected;
                if (tour < 0)
                {
                    g.Generate();
                    g.StartRun();
                }
                else
                {
                    c.journey.current = tour >= 8 ? tour - 8 : i;
                    g.StartStage(tour >= 8 ? i : tour);
                }
                g.car.body.interpolation = RigidbodyInterpolation.None;
                Physics.SyncTransforms();
                int ticks = 0,
                    air = 0,
                    outside = 0;
                float high = 0;
                while (g.page == Page.Race && ++ticks < 24000)
                {
                    if (g.run.blocked > 2.1f)
                        g.Recover();
                    input.SetValue(g, Follow(g, warnings));
                    tick();
                    Physics.SyncTransforms();
                    Physics.Simulate(Time.fixedDeltaTime);
                    if (!float.IsFinite(g.car.speed) || !float.IsFinite(g.loc.distance))
                        throw new Exception("Non-finite physics state");
                    if (g.car.planted == 0)
                        air++;
                    if (!g.loc.OnRoad)
                        outside++;
                    high = Max(high, Abs(g.loc.offset));
                }
                var run = g.run;
                string desc = g.OnTour ? g.stage.card.name : g.machine.name;
                if (
                    tour == 6
                    && (
                        run.air.Count < g.plan.card.Challenges
                        || run.air.Points < 100 * g.plan.card.Challenges
                        || run.air.Longest < 1
                        || run.air.Farthest < 19
                    )
                )
                    throw new Exception("Airtime not recorded " + desc);
                if (g.OnTour && (!g.stage.Complete || g.run.stageCredit <= 0))
                    throw new Exception($"Missing challenges {desc} {g.stage.passed} @ {g.loc.distance}m");
                summary.AppendLine(
                    $"{desc}, {g.plan.start}, {g.plan.profile} | {run.seconds:F2}s {RallyRun.Medals[run.medal]} | {run.gates} gates, {run.crashes} impacts, {run.recoveries} resets, air {air * .01f:F2}s, {run.air.Count} banked for {run.air.Points} points, longest {run.air.Longest:F2}s, off {outside * .01f:F2}s, max offset {high:F2}m"
                );
                if (!run.done || g.road.Count != 15 || !run.personalBest || g.loc.distance < Itinerary.StageLength)
                    throw new Exception("Stage did not finish. " + summary);
                g.Switch(Page.Home);
            }
            return summary.ToString();
        }
        finally
        {
            Physics.simulationMode = sim;
            if (g.InRun)
                g.Switch(Page.Home);
            profileProperty.SetValue(g, oldCareer);
            save.SetValue(g, oldFile);
            g.preview = oldCareer.selected;
            g.ApplyPreferences();
            g.Generate();
            g.Preview();
            g.Switch(Page.Home);
            foreach (var suffix in new[] { "", ".bak", ".new" })
            {
                string file = Path.Combine(folder, "test.json" + suffix);
                if (File.Exists(file))
                    File.Delete(file);
            }
            string ghosts = Path.Combine(folder, "test-ghosts");
            if (Directory.Exists(ghosts))
            {
                foreach (var file in Directory.GetFiles(ghosts, "*.dbt"))
                    File.Delete(file);
                if (Directory.GetFileSystemEntries(ghosts).Length == 0)
                    Directory.Delete(ghosts);
            }
            if (Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length == 0)
                Directory.Delete(folder);
        }
    }
}
