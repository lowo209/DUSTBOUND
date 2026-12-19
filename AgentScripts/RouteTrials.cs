using System;
using System.IO;
using System.Reflection;
using System.Text;
using Dustbound;
using UnityEngine;
using static UnityEngine.Mathf;

// Run in Play Mode at Home. Each car launches with its own tune, suspension
// and zero initial speed. The flight test supplies no additional forces.
public static class RouteTrials
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static string Sandbox(Action<DustGame, Action, FieldInfo, StringBuilder> body)
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        if (g == null || g.page != Page.Home || g.InRun)
            throw new Exception("Test from home");
        var type = typeof(DustGame);
        var save = type.GetField("saveFile", Hidden);
        var profile = type.GetProperty("career");
        var input = type.GetField("input", Hidden);
        var tick = (Action)type.GetMethod("FixedUpdate", Hidden).CreateDelegate(typeof(Action), g);
        string file = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".json");
        var old = g.career;
        var path = save.GetValue(g);
        var sim = Physics.simulationMode;
        var result = new StringBuilder();
        try
        {
            var c = Career.Fresh();
            c.garage = 255;
            c.options.damage = true;
            c.options.ghost = false;
            c.journey = Championship.New(732771);
            c.journey.secrets = 63;
            for (int r = 0; r < 6; r++)
                c.journey.sheet[r] = c.journey.wins[r] = 127;
            profile.SetValue(g, c);
            save.SetValue(g, file);
            Physics.simulationMode = SimulationMode.Script;
            void Step()
            {
                tick();
                Physics.SyncTransforms();
                Physics.Simulate(.01f);
            }
            body(g, Step, input, result);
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
        return result.ToString();
    }

    static void Approach(DustGame g, int at)
    {
        int now = FloorToInt(g.loc.distance);
        int delta = now < at ? 96 : -96;
        for (int s = now; delta > 0 ? s <= at : s >= at; s += delta)
            g.road.Stream(s, g.road.Point(s), 2);
        g.road.Stream(at, g.road.Point(at), 2);
        Physics.SyncTransforms();
        g.ResetAt(at);
        g.car.body.interpolation = RigidbodyInterpolation.None;
        Physics.SyncTransforms();
    }

    public static string Starter() => Flights(0, 1, false);

    public static string Field() => Flights(1, 8, false);

    public static string Targets() => Flights(0, 8, true);

    static string Flights(int first, int end, bool controlled) =>
        Sandbox(
            (g, tick, input, report) =>
            {
                int pass = 0,
                    voids = 0,
                    failed = 0;
                for (int car = first; car < end; car++)
                for (int r = 0; r < 6; r++)
                {
                    g.career.journey.current = r;
                    g.preview = g.career.selected = car;
                    g.StartStage(Championship.Boss);
                    var card = g.plan.card;
                    for (int k = 0; k < card.Challenges; k++)
                    {
                        var j = card.Jump(k);
                        Approach(g, j.Reset);
                        for (int at = j.at + 1; at < j.Far; at += 2)
                        {
                            if (Physics.Raycast(g.road.Point(at) + Vector3.up * 5, Vector3.down, 14, 1 << 8))
                                throw new Exception("Hidden surface at " + at);
                            voids++;
                        }
                        float longest = 0,
                            kmh = 0,
                            up = 0;
                        int resets = g.run.recoveries;
                        for (int n = 0; n < 1700 && g.stage.passed == k && g.run.recoveries == resets; n++)
                        {
                            float gas = 1;
                            float brake = 0;
                            if (controlled && g.car.speed > 10)
                            {
                                float near = (j.target + 4) * .27778f - g.car.speed;
                                gas = Clamp01(.34f + near * .74f);
                                brake = Clamp01(-near * .38f);
                            }
                            input.SetValue(g, new DriveInput(0, gas, brake));
                            tick();
                            if (g.loc.distance < j.at)
                            {
                                kmh = g.car.speed * 3.6f;
                                up = g.car.body.linearVelocity.y;
                            }
                            longest = Max(longest, g.car.airborne);
                        }
                        bool done = g.stage.passed == k + 1;
                        report.AppendLine(
                            $"{car} R{r + 1} {j.gap}m {(done ? "OK" : "MISS")} {kmh:F1} km/h up {up:F1}m/s air {longest:F2}s at {g.loc.distance - j.at:F1} off {g.loc.offset:F1}"
                        );
                        if (!done)
                        {
                            failed++;
                            break;
                        }
                        pass++;
                    }
                    g.Switch(Page.Home);
                }
                report.AppendLine($"{pass} landings / {failed} misses / {voids} probes over empty air");
            }
        );

    public static string Retry() =>
        Sandbox(
            (g, tick, input, report) =>
            {
                foreach (int n in new[] { 6, 7 })
                {
                    g.career.journey.current = 4;
                    g.StartStage(n);
                    int at = g.stage.Next;
                    Approach(g, at - 22);
                    if (n == 7)
                    {
                        var row = g.road.Get(at - 22);
                        g.car.Place(row.At(-3.8f), row.Facing(g.plan));
                        Physics.SyncTransforms();
                    }
                    input.SetValue(g, new DriveInput(0, .66f));
                    for (int i = 0; i < 1100 && g.run.recoveries == 0; i++)
                        tick();
                    float checkpoint = g.loc.distance;
                    if (g.run.recoveries != 1 || g.stage.passed != 0 || checkpoint > at - 85 || g.run.done)
                        throw new Exception("Checkpoint lost " + checkpoint);
                    if (n == 7)
                    {
                        var row = g.road.Get(at - 42);
                        g.car.Place(row.At(g.plan.card.Lane(0)), row.Facing(g.plan));
                        Physics.SyncTransforms();
                    }
                    input.SetValue(g, new DriveInput(0, 1));
                    for (int i = 0; i < 1600 && g.stage.passed == 0; i++)
                        tick();
                    if (g.stage.passed != 1 || g.run.recoveries != 1)
                        throw new Exception("Could not retry " + n);
                    report.AppendLine(
                        $"Trial {n} missed, returned to {checkpoint:F0}m, cleared with one penalty."
                    );
                    g.Switch(Page.Home);
                }
            }
        );

    public static string Discoveries() =>
        Sandbox(
            (g, tick, input, report) =>
            {
                for (int r = 0; r < 6; r++)
                {
                    int s = StageCard.Marker;
                    var j = g.career.journey;
                    j.current = r;
                    j.secrets = 0;
                    g.StartStage(0);
                    Approach(g, s - 18);
                    var knot = g.road.Get(s - 18);
                    g.car.Place(knot.At(knot.half + 3.46f), knot.Facing(g.plan));
                    Physics.SyncTransforms();
                    input.SetValue(g, new DriveInput(0, .69f));
                    for (int t = 0; t < 500 && !j.Found(r); t++)
                        tick();
                    if (!j.Found(r))
                        throw new Exception($"Missed secret {r} {g.loc.distance:F1} offset {g.loc.offset:F2}");
                    g.Map();
                    if (!j.Available(r, 7))
                        throw new Exception("Not retained");
                    g.StartStage(7);
                    for (int n = 0; n < 3; n++)
                    {
                        int at = g.plan.card.Stamp(n);
                        Approach(g, at - 35);
                        var row = g.road.Get(at - 34);
                        g.car.Place(row.At(g.plan.card.Lane(n)), row.Facing(g.plan));
                        Physics.SyncTransforms();
                        input.SetValue(g, new DriveInput(0, .8f));
                        for (int t = 0; t < 700 && g.stage.passed == n; t++)
                            tick();
                        if (g.stage.passed != n + 1)
                            throw new Exception(
                                $"Seal {n} region {r} position {g.loc.distance} offset {g.loc.offset}"
                            );
                    }
                    report.AppendLine(
                        $"{g.plan.card.name} discovered and {g.stage.passed} seals collected, {g.run.crashes} impacts."
                    );
                    g.Switch(Page.Home);
                }
            }
        );
}
