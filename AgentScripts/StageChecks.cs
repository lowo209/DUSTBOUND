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

    static DriveInput Follow(DustGame g, bool warnings)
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

    static string Exercise(Route profile, bool fleet, bool warnings = false, int seed = 4317, int tour = -1)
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
        c.garage = 255;
        c.journey = Championship.New(seed);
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
        try
        {
            save.SetValue(g, Path.Combine(folder, "test.json"));
            profileProperty.SetValue(g, c);
            Physics.simulationMode = SimulationMode.Script;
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
                if (g.OnTour && (!g.stage.Complete || g.run.stageCredit <= 0))
                    throw new Exception($"Missing challenges {desc} {g.stage.passed} @ {g.loc.distance}m");
                summary.AppendLine(
                    $"{desc}, {g.plan.start}, {g.plan.profile} | {run.seconds:F2}s {RallyRun.Medals[run.medal]} | {run.gates} gates, {run.crashes} impacts, {run.recoveries} resets, air {air * .01f:F2}s, off {outside * .01f:F2}s, max offset {high:F2}m"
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
