using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Dustbound;
using Unity.Profiling;
using UnityEngine;
using static UnityEngine.Mathf;
using EventType = Dustbound.EventType;

// Play mode only. Run at Home. Each check is confined to a temporary career.
public static class WorldChecks
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static List<Sector> Tiles(DustGame g) =>
        (List<Sector>)typeof(Highway).GetField("track", Hidden).GetValue(g.road);

    static void Check(bool state, string text)
    {
        if (!state)
            throw new InvalidOperationException(text);
    }

    static string Sandbox(Action<DustGame, StringBuilder> exercise)
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        Check(g != null && g.page == Page.Home && !g.InRun, "Run from Home in Play Mode");
        var save = typeof(DustGame).GetField("saveFile", Hidden);
        var career = typeof(DustGame).GetProperty("career");
        var original = save.GetValue(g);
        var driver = g.career;
        var mode = Physics.simulationMode;
        var test = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".json");
        try
        {
            save.SetValue(g, test);
            career.SetValue(g, Career.Fresh());
            g.career.garage = (1 << Career.Fleet) - 1;
            g.prefs.ghost = false;
            g.prefs.damage = true;
            g.plan.profile = Route.Rally;
            g.plan.mode = EventType.FreeDrive;
            g.plan.tour = false;
            Physics.simulationMode = SimulationMode.Script;
            var summary = new StringBuilder();
            exercise(g, summary);
            return summary.ToString();
        }
        finally
        {
            Physics.simulationMode = mode;
            if (g.InRun)
                g.Switch(Page.Home);
            career.SetValue(g, driver);
            save.SetValue(g, original);
            g.preview = driver.selected;
            g.ApplyPreferences();
            g.Generate();
            g.Preview();
            g.Switch(Page.Home);
            foreach (string suffix in new[] { "", ".bak", ".new" })
                if (File.Exists(test + suffix))
                    File.Delete(test + suffix);
        }
    }

    static void Begin(DustGame g, Biome area, int seed, int car = 0)
    {
        if (g.InRun)
            g.Switch(Page.Home);
        g.plan.seed = seed;
        g.plan.start = area;
        g.career.selected = g.preview = car;
        g.Generate();
        g.StartRun();
        g.car.body.interpolation = RigidbodyInterpolation.None;
        Physics.SyncTransforms();
    }

    static void Move(DustGame g, int station, float lane, float speed, float dt = .01f)
    {
        var k = g.road.Get(station);
        var p = k.At(lane);
        var q = k.Facing(g.plan);
        g.car.Place(p, q);
        g.car.speed = speed;
        g.car.body.linearVelocity = q * Vector3.forward * speed;
        typeof(DustGame).GetProperty("loc").SetValue(g, g.road.Locate(p));
        g.road.Stream(station, p, 2);
        g.road.React(g, dt);
        Physics.SyncTransforms();
    }

    // Sample complete animated incidents and a live flight meter, with one warm up pass.
    // Includes first contact effects. Excludes rendering and the rest of the player loop.
    public static string MovingBudget() =>
        Sandbox(
            (g, log) =>
            {
                int frames = 0,
                    events = 0;
                void Sample(string label, int ticks, Action run)
                {
                    run();
                    using var counter = ProfilerRecorder.StartNew(
                        ProfilerCategory.Internal,
                        "GC.Alloc",
                        4096,
                        ProfilerRecorderOptions.CollectOnlyOnCurrentThread
                    );
                    Check(counter.Valid, "GC recorder unavailable");
                    long clock = System.Diagnostics.Stopwatch.GetTimestamp();
                    run();
                    long elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - clock;
                    counter.Stop();
                    Check(counter.Count < counter.Capacity, "Allocation sample overflow");
                    log.AppendLine(
                        $"{label} | {counter.Count} managed allocations / {ticks} steps | {elapsed * 1e6 / System.Diagnostics.Stopwatch.Frequency / ticks:F1} us per step"
                    );
                    frames += ticks;
                }
                foreach (Incident kind in Enum.GetValues(typeof(Incident)))
                {
                    if (new Encounter(kind, 224, 1).Duration == 0)
                        continue;
                    var e = Visit(g, kind);
                    var sector = Tiles(g)[2 - g.road.First];
                    var verge = sector.roadside;
                    Move(g, e.at - 29, 0, 31);
                    g.car.speed = 0;
                    g.car.body.linearVelocity = Vector3.zero;
                    int ticks = CeilToInt(e.Duration * 100) + 2;
                    Sample(kind.ToString(), ticks, () =>
                    {
                        verge.Restore();
                        for (int i = 0; i < ticks; i++)
                            verge.Step(g, sector.origin, e, .01f);
                    });
                    Check(verge.Progress == 1 && verge.Broken == 0, "Bad sample " + kind);
                    events++;
                }
                Check(events == 10, "Moving event count");
                g.plan.mode = EventType.FreeDrive;
                g.plan.tour = false;
                Begin(g, Biome.Forest, 1136, 5);
                var car = g.car;
                var body = car.body;
                var at = g.loc;
                g.run.ready = false;
                body.isKinematic = false;
                body.rotation = Quaternion.identity;
                car.speed = car.forward = 34;
                car.angle = 0;
                at.half = 5;
                at.offset = 0;
                var air = g.run.air;
                int lap = 0;
                void Jump()
                {
                    lap++;
                    for (int i = -24; i < 376; i++)
                    {
                        float t = i * .01f;
                        bool up = i >= 0 && i < 202;
                        car.planted = up ? 0 : 4;
                        at.distance = lap * 250 + 34 * t;
                        body.position = new Vector3(0, up ? 4.905f * t * (2.02f - t) : 0, at.distance);
                        body.linearVelocity = new Vector3(0, up ? 4.905f * (2.02f - 2 * t) : 0, 34);
                        air.Step(.01f, car, at, g.career);
                        g.menus.Draw();
                    }
                }
                Sample("Airtime gauge and HUD", 400, Jump);
                Check(air.Count == 2 && air.LastPoints == 254, "Meter not exercised");
                log.AppendLine($"{events} scenes plus one flight, {frames} measured updates.");
            }
        );

    public static string StreamCost() =>
        Sandbox(
            (g, log) =>
            {
                Begin(g, Biome.Forest, 4317);
                g.plan.tour = true;
                var road = g.road;
                var list = Tiles(g);
                var art = new Shapes();
                var run = new long[4];
                var parts = new long[4];
                void Measure(int id, Action visit)
                {
                    using var counter = ProfilerRecorder.StartNew(
                        ProfilerCategory.Internal,
                        "GC.Alloc",
                        4096,
                        ProfilerRecorderOptions.CollectOnlyOnCurrentThread
                    );
                    Check(counter.Valid, "Unity profiler unavailable");
                    var clock = System.Diagnostics.Stopwatch.GetTimestamp();
                    visit();
                    run[id] += System.Diagnostics.Stopwatch.GetTimestamp() - clock;
                    counter.Stop();
                    parts[id] += counter.Count;
                    Check(counter.Count < counter.Capacity, "Sample overflow");
                }
                Measure(0, () => GC.KeepAlive(new byte[64]));
                Check(parts[0] >= 1, "GC.Alloc control failed");
                for (int tile = 1; tile <= 330; tile++)
                {
                    if (tile == 31)
                    {
                        Array.Clear(parts, 0, 4);
                        Array.Clear(run, 0, 4);
                    }
                    int s = tile * 96;
                    var p = road.Point(s);
                    Measure(0, () => road.Stream(s, p, 2));
                    var sector = list[list.Count - 1];
                    var near = list[7];
                    if (sector.stage == 0)
                        Measure(1, () => sector.Decorate(art));
                    if (near.stage == 1)
                        Measure(2, () => near.Decorate(art));
                    Measure(3, Physics.SyncTransforms);
                }
                string[] names = { "Terrain", "Scenery", "Verge", "Sync" };
                for (int i = 0; i < 4; i++)
                    log.AppendLine(
                        $"{names[i]} per sector, {parts[i] / 300d:F2} managed allocations, {run[i] * 1e6 / 300 / System.Diagnostics.Stopwatch.Frequency:F1} us"
                    );
                log.AppendLine("300 sectors after warm-up, ring " + g.road.Count + ", shifts " + road.shifts);
            }
        );

    public static string Budget() =>
        Sandbox(
            (g, log) =>
            {
                var game = typeof(DustGame);
                var tick = (Action)game.GetMethod("FixedUpdate", Hidden).CreateDelegate(typeof(Action), g);
                var frame = (Action)game.GetMethod("LateUpdate", Hidden).CreateDelegate(typeof(Action), g);
                var spray = (Spray)game.GetField("spray", Hidden).GetValue(g);
                void Sample(string label, Action visit, int calls = 480)
                {
                    for (int i = 0; i < 10; i++)
                        visit();
                    using var gc = ProfilerRecorder.StartNew(
                        ProfilerCategory.Internal,
                        "GC.Alloc",
                        60000,
                        ProfilerRecorderOptions.CollectOnlyOnCurrentThread
                    );
                    Check(gc.Valid, "Unity profiler unavailable");

                    var clock = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (int i = 0; i < calls; i++)
                        visit();
                    var elapsed =
                        (System.Diagnostics.Stopwatch.GetTimestamp() - clock)
                        * 1e6
                        / System.Diagnostics.Stopwatch.Frequency;

                    gc.Stop();
                    log.AppendLine(
                        $"{label} | {gc.Count} allocations / {calls} calls | {elapsed / calls:F1} us per call"
                    );
                }
                Begin(g, Biome.Forest, 4317);
                Move(g, 120, 0, 20);
                tick();
                var shell = (Coachwork)game.GetField("shell", Hidden).GetValue(g);
                Sample("Control", () => GC.KeepAlive(new byte[64]), 100);
                Sample("Roadside", () => g.road.React(g, .01f));
                Sample("Ahead", () => g.road.Ahead(g.loc.distance, 26));
                Sample("Coachwork", () => shell.Animate(g.car));
                Sample("Skids and spray", () => spray.Step(g, .0083f));
                Sample("Audio mix", () => g.sounds.Update(g, .0083f));
                Sample("Physics tick", tick);
                Sample("LateUpdate incl. HUD", frame);
                g.pieces.Chips(g.car.body.position, Vector3.forward, Color.red, 32, .07f);
                Sample("32 fragments", () => g.pieces.Step(.001f));
                Begin(g, Biome.Desert, 4324);
                Move(g, 194, 0, 21);
                tick();
                Sample("Dust devil", () => spray.Step(g, .0083f));
                var plan = g.plan;
                int tile = 0;
                Sample("Plan", () => Encounter.Plan(plan, tile++), 1536);
                Sample("Plan service", () => ServicePoint.Available(plan, tile++), 1536);
            }
        );

    public static string ScenicClear() => Corridor(Route.Scenic);

    public static string RallyClear() => Corridor(Route.Rally);

    public static string ExtremeClear() => Corridor(Route.Extreme);

    static string Corridor(Route profile) =>
        Sandbox(
            (g, log) =>
            {
                int sites = 0,
                    probes = 0,
                    checks = 0,
                    stops = 0,
                    shifts = 0;
                ulong seen = 0;
                var loc = typeof(DustGame).GetProperty("loc");
                g.plan.events = EventDensity.Frequent;
                g.plan.profile = profile;
                g.plan.tour = true;
                foreach (int seed in new[] { 4317, 4324, 77757, 9999999 })
                {
                    Begin(g, (Biome)(seed % 5), seed, 4);
                    var road = g.road;
                    var list = Tiles(g);
                    for (int tile = 0; tile < 146; tile++)
                    {
                        int position = tile * 96;
                        road.Stream(position, road.Point(position), 2);
                        Physics.SyncTransforms();
                        Check(road.Count == 15, "Unbounded sector count");
                        var sec = list[tile - road.First];
                        var e = sec.encounter;
                        if (!sec.service && !e.Active)
                            continue;
                        if (sec.service)
                            stops++;
                        else
                        {
                            sites++;
                            seen |= 1UL << (int)e.kind;
                        }
                        var verge = sec.roadside;
                        int at = sec.service ? position + 48 : e.at;
                        if (e.Active)
                            Check(road.Ahead(at - 172, 42).at == at, "Late warning " + e.kind);
                        for (int j = -32; j <= 32; j += 2)
                        {
                            int s = at + j;
                            var k = road.Get(s);
                            var q = k.Facing(g.plan);
                            // Widest car envelope, two lines, short and long wheelbases.
                            for (int h = 0; h < 2; h++)
                            {
                                float lane =
                                    h == 0 ? 0
                                    : sec.service ? k.half + 1.88f
                                    : -e.side * Min(1.59f, k.half * .44f);
                                var p = k.At(lane);
                                if (sec.service && h == 1)
                                    p = k.At(k.half) + k.side * 1.88f;
                                if (sec.service && h == 1 && Abs(j) > 14)
                                    continue;
                                loc.SetValue(g, road.Locate(p));
                                g.car.Place(p, q);
                                g.car.speed = 29;
                                g.car.body.linearVelocity = k.fwd * 29;
                                verge.Step(g, sec.origin, e, .01f);
                                if (verge.Broken != 0)
                                    throw new InvalidOperationException(
                                        $"{profile} {seed} {e.kind} {at} clipped at {s} lane {lane}"
                                    );
                                Physics.SyncTransforms();
                                if (
                                    Physics.CheckBox(
                                        p + q * Vector3.up * .71f,
                                        new Vector3(1, .51f, 2.38f),
                                        q,
                                        1 << 9
                                    )
                                )
                                    throw new InvalidOperationException(
                                        $"{profile} {seed} {e.kind} {at} wall at {s} lane {lane}"
                                    );
                                checks++;
                                if (sec.service && h == 1)
                                {
                                    Check(
                                        Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var hit, 4, 1 << 8),
                                        "Apron gap"
                                    );
                                    Check(Abs(hit.point.y - p.y) < .16f, "Apron step");
                                    probes++;
                                }
                            }
                        }
                    }
                    shifts += road.shifts;
                }
                log.AppendLine(
                    $"{profile} - {sites} incidents, mask {seen:X}, {checks} clearance boxes, {stops} pullouts, {probes} surface probes, {shifts} rebases"
                );
            }
        );

    public static string Service() =>
        Sandbox(
            (g, log) =>
            {
                var tick = (Action)
                    typeof(DustGame).GetMethod("FixedUpdate", Hidden).CreateDelegate(typeof(Action), g);
                void Run(int steps)
                {
                    for (int i = 0; i < steps; i++)
                    {
                        tick();
                        Physics.SyncTransforms();
                        Physics.Simulate(Time.fixedDeltaTime);
                    }
                }
                void To(int s)
                {
                    g.road.Stream(s, g.road.Point(s), 2);
                    Physics.SyncTransforms();
                }
                foreach (var mode in new[] { EventType.FreeDrive, EventType.EndlessRally })
                {
                    g.plan.mode = mode;
                    Begin(g, Biome.Forest, 4317);
                    const int at = 912;
                    for (int i = 96; i < at; i += 96)
                        To(i);
                    To(at);
                    Check(g.road.NextService(at - 120) == at, "Missing pit board");
                    var k = g.road.Get(at);
                    Move(g, at, 0, 0);
                    g.car.damage = .7f;
                    g.car.dirt.left = new Vector4(1, 0, 0, 0);
                    Run(155);
                    Check(g.pitProgress == 0 && g.car.damage > .69f, "Auto-repaired on the road");
                    var side = k.At(k.half) + k.side * 1.95f - Vector3.up * .015f;
                    Check(g.road.Sample(side) == Surface.Asphalt, "Loose surface on apron");
                    g.car.Place(side, k.Facing(g.plan));
                    Run(54);
                    Check(
                        g.InBox && g.pitProgress > .25f && g.pitProgress < .55f && g.car.damage > .69f,
                        "Service did not wait for a stop"
                    );
                    g.car.Place(k.p, k.Facing(g.plan));
                    Run(10);
                    Check(g.pitProgress == 0, "Interrupted pit stop");
                    g.car.Place(side, k.Facing(g.plan));
                    int credits = g.career.earned;
                    Run(158);
                    Check(g.car.damage == 0 && g.car.grime < .001f && g.pitProgress == 1, "Pit missed");
                    Check(credits == g.career.earned, "Service changed credits");
                    for (int s = 960; s <= 1920; s += 96)
                        To(s);
                    for (int s = 1824; s >= 864; s -= 96)
                        To(s);
                    Check(g.road.NextService(at) == at && g.road.Count == 15, "Service not restored on return");
                    log.AppendLine(
                        mode + " passed, asphalt, interrupted stop, full service, backtrack and no cost"
                    );
                }
            }
        );

    public static string Props() =>
        Sandbox(
            (g, log) =>
            {
                var tested = new HashSet<Prop>();
                foreach (var seed in new[] { 4317, 4324 })
                foreach (
                    var region in new[] { Biome.Meadow, Biome.Desert, Biome.Alpine, Biome.Forest, Biome.Snow }
                )
                {
                    Begin(g, region, seed);
                    Probe();
                }
                foreach (Incident kind in Enum.GetValues(typeof(Incident)))
                {
                    if (kind < Incident.Leaves)
                        continue;
                    if (Visit(g, kind).Duration > 0)
                        Probe();
                }
                void Probe()
                {
                    // Exercise each category against its own generated bounds and authored orientation.
                    foreach (Sector tile in Tiles(g))
                    {
                        if (tile.number < 0 || tile.number > 4)
                            continue;
                        Roadside verge = tile.roadside;
                        for (int i = 0; i < verge.Count; i++)
                        {
                            var item = verge.Get(i);
                            if (!tested.Add(item.prop))
                                continue;
                            Check(
                                Mathf.Abs(Quaternion.Dot(item.facing, item.facing) - 1) < .001f,
                                "Invalid direction " + item.prop
                            );
                            Check(
                                Mathf.Abs(Quaternion.Dot(item.start, item.start) - 1) < .001f,
                                "Invalid pose " + item.prop
                            );
                            var pos = tile.origin + item.centre;
                            g.car.Place(pos - Vector3.up * .63f, item.facing);
                            g.car.speed = 18;
                            g.car.body.linearVelocity = item.facing * Vector3.forward * g.car.speed;
                            typeof(DustGame).GetProperty("loc").SetValue(g, g.road.Locate(pos));
                            if (tile.encounter.Active)
                            {
                                var at = g.loc;
                                at.distance = tile.encounter.at;
                                typeof(DustGame).GetProperty("loc").SetValue(g, at);
                            }
                            g.pieces.Clear();
                            verge.Step(g, tile.origin, tile.encounter, .01f);
                            g.pieces.Step(.01f);
                            var after = verge.Get(i);
                            switch (item.Response)
                            {
                                case Reaction.Wildlife:
                                    Check(
                                        !after.gone && verge.Broken == 0 && g.pieces.Active == 0,
                                        "Wildlife contact"
                                    );
                                    break;
                                case Reaction.Soft:
                                    Check(after.lean > .8f && !after.gone, "No bend");
                                    g.car.speed = 0;
                                    for (int j = 0; j < 110; j++)
                                        verge.Step(g, tile.origin, tile.encounter, .01f);
                                    Check(verge.Get(i).lean == 0 && !verge.Get(i).gone, "No rebound");
                                    break;
                                case Reaction.Solid:
                                    Check(
                                        !after.gone && item.solid && item.solid.enabled,
                                        "Solid obstacle disappeared"
                                    );
                                    Check(
                                        Vector3.Distance(item.solid.transform.localPosition, item.rest) < .001f,
                                        "Collision box did not follow vehicle"
                                    );
                                    break;
                                default:
                                    Check(after.gone && g.pieces.Active > 0, "Missing pieces for " + item.prop);
                                    int count = verge.Broken;
                                    verge.Step(g, tile.origin, tile.encounter, .01f);
                                    Check(verge.Broken == count, "Debris retriggered " + item.prop);
                                    break;
                            }
                            log.AppendLine(item.prop + " " + item.Response + " pieces=" + g.pieces.Active);
                            verge.Restore();
                            Check(
                                !verge.Get(i).gone && verge.Broken == 0 && verge.Progress == 0,
                                "Restart: " + item.prop
                            );
                        }
                    }
                }
                foreach (Prop item in Enum.GetValues(typeof(Prop)))
                    Check(tested.Contains(item), "No fixture for " + item);
                log.AppendLine(tested.Count + " prop types restored.");
            }
        );

    // Drive into range and stop. Sample the combined mesh directly so the
    // test covers visible movement, not just a counter in the simulation.
    public static string Falls() =>
        Sandbox(
            (g, log) =>
            {
                var positions = typeof(Roadside).GetField("position", Hidden);
                foreach (var pair in new[] { (Biome.Forest, Prop.Timber), (Biome.Alpine, Prop.Scree) })
                {
                    Begin(g, pair.Item1, 4324, 5);
                    var sector = Tiles(g)[2 - g.road.First];
                    var verge = sector.roadside;
                    int count = pair.Item2 == Prop.Timber ? 1 : 7;
                    var matching = Enumerable
                        .Range(0, verge.Count)
                        .Select(verge.Get)
                        .Where(i => i.prop == pair.Item2)
                        .ToArray();
                    Check(matching.Length == count, "Missing loose detail");
                    var points = (List<Vector3>)positions.GetValue(verge);
                    Vector3 Centre(Roadside.Item item)
                    {
                        Vector3 sum = default;
                        for (int i = item.first; i < item.end; i++)
                            sum += points[i];
                        return sum / (item.end - item.first);
                    }
                    var home = matching.Select(Centre).ToArray();
                    var dust = (ParticleSystem)
                        typeof(Spray)
                            .GetField("dust", Hidden)
                            .GetValue(typeof(DustGame).GetField("spray", Hidden).GetValue(g));
                    int systems = UnityEngine
                        .Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include)
                        .Length;
                    Move(g, 103, 0, 20);
                    Check(verge.Progress == 0, "Event started out of view");
                    Move(g, 180, 0, 22);
                    Check(verge.Progress > 0, "Not triggered");
                    g.car.speed = 0;
                    g.car.body.linearVelocity = Vector3.zero;
                    float last = verge.Progress;
                    var firstMoves = new HashSet<int>();
                    var moved = new bool[count];
                    float fastest = 0;
                    for (int n = 1; n <= 255; n++)
                    {
                        var before = Centre(matching[0]);
                        verge.Step(g, sector.origin, sector.encounter, .01f);
                        Check(
                            verge.Progress >= last && (last >= 1 || verge.Progress > last),
                            "Fall stalled on brake"
                        );
                        last = verge.Progress;
                        var after = Centre(matching[0]);
                        fastest = Max(fastest, Vector3.Distance(after, before) / .01f);
                        for (int i = 0; i < count; i++)
                            if (!moved[i] && (Centre(matching[i]) - home[i]).sqrMagnitude > .0009f)
                            {
                                firstMoves.Add(n);
                                moved[i] = true;
                            }
                    }
                    var rest = matching.Select(Centre).ToArray();
                    Check(
                        verge.Progress == 1 && moved.All(v => v) && fastest < 36 && fastest > 1.3f,
                        "Motion discontinuity " + fastest
                    );
                    Check(firstMoves.Count >= (count == 1 ? 1 : 5), "All rocks moved together");
                    Check(dust.particleCount > 0, "No ground effects");
                    Check(verge.Broken == 0, "Stopped car hit");
                    Move(g, 154, 0, 12);
                    Check(verge.Progress == 1, "Rewound");
                    for (int i = 0; i < count; i++)
                        Check(
                            Vector3.Distance(rest[i], Centre(matching[i])) < .001f
                                && home[i].y > rest[i].y + 1.15f,
                            "Did not land"
                        );
                    for (int repeat = 0; repeat < 10; repeat++)
                    {
                        verge.Restore();
                        for (int i = 0; i < count; i++)
                            Check(Vector3.Distance(Centre(matching[i]), home[i]) < .001f, "Did not re-arm");
                        for (int i = 0; i < 17; i++)
                            verge.Advance(g, sector.origin, (float)(i + 1) / 17, true);
                        for (int i = 0; i < count; i++)
                            Check(Vector3.Distance(Centre(matching[i]), rest[i]) < .001f, "Drift after retry");
                    }
                    Check(
                        systems
                            == UnityEngine
                                .Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include)
                                .Length,
                        "Extra particle systems"
                    );
                    log.AppendLine(
                        $"{pair.Item2} / {count} parts / {firstMoves.Count} releases / {fastest:F2} m/s peak on first mesh / 10 identical landings, all effects pooled"
                    );
                }
            }
        );

    // Each entry is reached by the production planner. No test-only encounter
    // override or rendering component is part of the player.
    static Encounter Visit(DustGame g, Incident kind)
    {
        if (g.InRun)
            g.Switch(Page.Home);
        int region = kind >= Incident.Confetti ? 5 : (((int)kind - 11) / 4 + 1) % 5;
        bool tour = region == 5;
        int seed;
        Encounter e = default;
        for (seed = 1124; seed < 10000; seed++)
        {
            var route = tour
                ? Championship.New(seed).Card(5, seed % 6).MakeRoute()
                : new Itinerary
                {
                    mode = EventType.FreeDrive,
                    start = Championship.Landscapes[region],
                    tour = false,
                    profile = Route.Rally,
                    seed = seed,
                };
            e = Encounter.Plan(route, 2);
            if (e.kind == kind)
                break;
        }
        Check(e.kind == kind, "No route for " + kind);
        if (tour)
        {
            var j = g.career.journey = Championship.New(seed);
            for (int i = 0; i < 6; i++)
                j.sheet[i] = j.wins[i] = 127;
            j.current = 5;
            g.StartStage(seed % 6);
            g.car.body.isKinematic = false;
            g.run.ready = false;
        }
        else
            Begin(g, Championship.Landscapes[region], seed, 5);
        Check(g.road.EventAt(e.at).kind == kind, "Recreated the wrong site " + kind);
        return e;
    }

    public static string Surprises() =>
        Sandbox(
            (g, log) =>
            {
                int passes = 0,
                    movers = 0,
                    struck = 0,
                    touched = 0;
                var trace = (FieldInfo)typeof(Roadside).GetField("position", Hidden);
                foreach (Incident kind in Enum.GetValues(typeof(Incident)))
                {
                    if (kind < Incident.Leaves)
                        continue;
                    var e = Visit(g, kind);
                    var sector = Tiles(g)[2 - g.road.First];
                    var verge = sector.roadside;
                    for (int path = 0; path < 2; path++)
                    {
                        float speed = path == 0 ? 21 : 53;
                        for (int s = e.at - 169; s <= e.at + 25; s += 2)
                        {
                            Move(g, s, -path * e.side * 1.52f, speed, 2 / speed);
                            Check(
                                !Physics.CheckBox(
                                    g.car.body.position + g.car.transform.up * .67f,
                                    new Vector3(1, .51f, 2.4f),
                                    g.car.body.rotation,
                                    1 << 9
                                ),
                                kind + " blocked"
                            );
                            Check(verge.Broken == 0, kind + " hit on safe path");
                            Check(g.run.noteTime == 0, "Event text before contact");
                            passes++;
                        }
                        g.road.RestoreProps();
                    }
                    if (e.Duration == 0)
                        continue;
                    var all = Enumerable
                        .Range(0, verge.Count)
                        .Select(verge.Get)
                        .Where(p => p.prop >= Prop.Sawlog)
                        .ToArray();
                    var vertices = (List<Vector3>)trace.GetValue(verge);
                    Check(all.Length > 0, "No motion " + kind);
                    Vector3 Sample(Roadside.Item p)
                    {
                        Vector3 centre = default;
                        for (int i = p.first; i < p.end; i++)
                            centre += vertices[i];
                        return centre / (p.end - p.first);
                    }
                    var home = all.Select(Sample).ToArray();
                    var prev = home.ToArray();
                    var moved = new bool[all.Length];
                    float fastest = 0;
                    // Trigger, park, then let the same fixed clock finish while stationary.
                    Move(g, e.at - 29, 0, 31);
                    Check(verge.Progress > 0 && verge.Progress < .1f, "Bad approach " + kind);
                    g.car.speed = 0;
                    for (int n = 0; n < Mathf.CeilToInt(e.Duration * 100) + 3; n++)
                    {
                        verge.Step(g, sector.origin, e, .01f);
                        for (int i = 0; i < all.Length; i++)
                        {
                            var p = Sample(all[i]);
                            Check(float.IsFinite(p.sqrMagnitude), "Nonfinite " + kind);
                            fastest = Max(fastest, Vector3.Distance(p, prev[i]) * 100);
                            if ((p - home[i]).sqrMagnitude > .04f)
                                moved[i] = true;
                            prev[i] = p;
                        }
                        if (n == 4)
                            g.car.body.linearVelocity = Vector3.zero;
                    }
                    Check(verge.Progress == 1 && moved.All(v => v), "Motion did not finish " + kind);
                    Check(fastest < 46, "Motion discontinuity " + kind + " " + fastest);
                    Check(verge.Broken == 0, "Parked driver hit " + kind);
                    movers += all.Length;
                    // March along the affected lane and check each object can break only once.
                    for (int s = e.at - 21; s <= e.at + 19; s++)
                        Move(g, s, e.side * 2.52f, 29, 1f / 29);
                    int hits = verge.Broken;
                    bool wildlife = kind == Incident.Flock;
                    Check(wildlife ? hits == 0 : hits > 0, "Contact result " + kind + " " + hits);
                    struck += hits;
                    for (int s = e.at - 21; s <= e.at + 19; s++)
                        Move(g, s, e.side * 2.52f, 29, 1f / 29);
                    Check(hits == verge.Broken, "Re-hit " + kind);
                    g.road.RestoreProps();
                    Check(verge.Progress == 0 && verge.Broken == 0, "Restore " + kind);
                    foreach (var p in all)
                    {
                        Check(Vector3.Distance(Sample(p), home[touched++]) < .001f, "Rest pose " + kind);
                    }
                    touched = 0;
                    log.AppendLine(
                        $"{kind}: {all.Length} objects, {hits} contacts, fastest mesh centre {fastest:F2} m/s"
                    );
                }
                log.AppendLine(
                    $"24 event types. {passes} clear positions. {movers} moving objects. {struck} contacts."
                );
            }
        );

    public static string Lanes() =>
        Sandbox(
            (g, log) =>
            {
                int safe = 0,
                    broken = 0;
                foreach (var seed in new[] { 4317, 4324 })
                    for (int area = 0; area < 5; area++)
                    {
                        Begin(g, (Biome)area, seed, 5);
                        var e = g.road.EventAt(224);
                        Check(e.Active && e.at == 224, "Reference site missing");
                        var list = Tiles(g);
                        var verge = list[2 - g.road.First].roadside;
                        var alert = g.road.Ahead(64, 36);
                        Check(alert.kind == e.kind, "Late warning");
                        for (int s = 132; s < 258; s += 2)
                        {
                            Move(g, s, -e.side * 1.35f, 32, 2f / 32);
                            Check(
                                !Physics.CheckBox(
                                    g.car.body.position + g.car.transform.up * .64f,
                                    new Vector3(1, .51f, 2.4f),
                                    g.car.body.rotation,
                                    1 << 9
                                ),
                                e.kind + " blocked at " + s
                            );
                            Check(verge.Broken == 0, e.kind + " hit in clear lane at " + s);
                            safe++;
                        }
                        float phase = verge.Progress;
                        bool moves = e.kind is Incident.Timber or Incident.Harvest or Incident.Rockfall;
                        Check(phase == (moves ? 1 : 0), "Unexpected animation for " + e.kind);
                        Move(g, 162, 0, 20);
                        Check(verge.Progress == phase, "Hazard rewound");
                        g.road.RestoreProps();
                        Check(verge.Progress == 0, "Hazard did not reset");
                        for (int s = 146; s < 250; s += 2)
                            Move(g, s, e.side * 3.4f, 29, 2f / 29);
                        g.pieces.Step(.016f);
                        int count = verge.Broken;
                        if (e.kind is Incident.Works or Incident.Timber or Incident.Harvest or Incident.Rockfall)
                        {
                            Check(count > 0 && g.pieces.Active > 0, "No impact for " + e.kind);
                            broken += count;
                            for (int s = 146; s < 250; s += 2)
                                Move(g, s, e.side * 3.4f, 29, 2f / 29);
                            Check(verge.Broken == count, "Object broke twice");
                        }
                        log.AppendLine(
                            e.kind + " clear, affected side " + count + " moved/broken, pieces " + g.pieces.Active
                        );
                        for (int i = 0; i < 80; i++)
                            g.pieces.Step(.05f);
                        Check(g.pieces.Active == 0, "Pool failed to drain");
                        g.road.RestoreProps();
                        Check(verge.Broken == 0, "Restart failed to restore");
                    }
                g.pieces.Chips(g.car.body.position, Vector3.forward, Color.red, 84, .18f);
                g.pieces.Step(.01f);
                Check(g.pieces.Active == LooseParts.Limit, "Debris upper bound");
                log.AppendLine(
                    "Passed " + safe + " clear positions, " + broken + " reactions. Limit " + LooseParts.Limit
                );
            }
        );

    static Mesh Shell(DustGame g) => g.car.transform.Find("Coachwork/Shell").GetComponent<MeshFilter>().sharedMesh;

    public static string Panels() =>
        Sandbox(
            (g, log) =>
            {
                int cases = 0;
                for (int car = 0; car < Career.Fleet; car++)
                for (int spec = 0; spec < 3; spec++)
                {
                    var trim = g.career.outfits[car];
                    trim.spoiler = spec;
                    trim.pattern = (car + spec) % 5;
                    trim.paint = (car + spec) % Outfit.Colours.Length;
                    trim.decal = spec;
                    trim.number = 47 + car;
                    trim.wheel = car % 4;
                    var original = JsonUtility.ToJson(trim);
                    g.prefs.damage = true;
                    Begin(g, Biome.Forest, 4317, car);
                    var c = g.car;
                    var mesh = Shell(g);
                    var pos = mesh.vertices;
                    var colors = mesh.colors32;
                    var tags = mesh.uv;
                    var indices = mesh.triangles;
                    var norms = mesh.normals;
                    bool Restored() =>
                        pos.SequenceEqual(mesh.vertices)
                        && colors.SequenceEqual(mesh.colors32)
                        && indices.SequenceEqual(mesh.triangles)
                        && tags.SequenceEqual(mesh.uv)
                        && norms.SequenceEqual(mesh.normals);
                    Action<float> cool = (v) => typeof(RallyCar).GetField("impactDelay", Hidden).SetValue(c, v);
                    void Hit(float x, float z, float kick)
                    {
                        cool(0);
                        c.Impact(
                            c.transform.TransformPoint(x, .5f, z),
                            c.transform.TransformDirection(z == 0 ? -Sign(x) : 0, 0, z == 0 ? 0 : -Sign(z)),
                            kick
                        );
                    }
                    Hit(-.74f, c.spec.length * .5f, 2.4f);
                    Check(Restored() && c.damage == 0, "Tiny contact changed shell");
                    Hit(-.74f, c.spec.length * .5f, 14);
                    var hit = mesh.vertices;
                    Check(!Restored() && c.damage > 0, "Impact was invisible");
                    Check(hit.All(p => float.IsFinite(p.sqrMagnitude)), "Non-finite vertices");
                    g.Recover();
                    Check(hit.SequenceEqual(mesh.vertices), "Reset cleared visible damage");
                    g.prefs.damage = false;
                    g.ApplyPreferences();
                    Check(Restored(), "Disable failed to hide damage");
                    float score = c.damage;
                    Hit(.8f, 0, 38);
                    Check(Restored() && c.damage == score, "Disabled contact changed shell");
                    g.prefs.damage = true;
                    g.ApplyPreferences();
                    Check(hit.SequenceEqual(mesh.vertices), "Re-enable lost damage");
                    Hit(.81f, 0, 29);
                    Hit(.7f, -c.spec.length * .5f, 33);
                    g.pieces.Step(.01f);
                    Check(g.pieces.Active >= 3, "No debris from rear and side");
                    Check(mesh.bounds.size.magnitude < 9, "Escaped vertex");
                    Check(g.car.GetComponents<Collider>().Length == 2, "Visual damage changed physics");
                    g.Repair();
                    Check(Restored() && c.damage == 0 && g.pieces.Active == 0, "Incomplete repair");
                    Check(JsonUtility.ToJson(trim) == original, "Outfit mutated");
                    cases++;
                }
                log.AppendLine(
                    "Passed "
                        + cases
                        + " stock and customized shells, mirror/wing loss, recovery, toggle, exact repair and unchanged outfits."
                );
            }
        );

    public static string Impact() =>
        Sandbox(
            (g, log) =>
            {
                var tick = (Action)
                    typeof(DustGame).GetMethod("FixedUpdate", Hidden).CreateDelegate(typeof(Action), g);
                foreach (bool damage in new[] { true, false })
                {
                    g.prefs.damage = damage;
                    Begin(g, Biome.Meadow, 4324);
                    var obstacle = new GameObject("Test collision plane") { layer = 9 };
                    try
                    {
                        var wall = obstacle.AddComponent<BoxCollider>();
                        var row = g.road.Get(20);
                        var dir = row.Facing(g.plan);
                        wall.size = new Vector3(4, 3, .77f);
                        obstacle.transform.SetPositionAndRotation(row.p + dir * new Vector3(0, 1.3f, 17), dir);
                        Move(g, 20, 0, 25);
                        int hits = 0;
                        float strength = 0;
                        Vector3 contact = default;
                        g.car.Contacted += (p, n, f) =>
                        {
                            hits++;
                            contact = Quaternion.Inverse(g.car.body.rotation) * (p - g.car.body.position);
                            strength = f;
                        };
                        for (int i = 0; i < 120; i++)
                        {
                            tick();
                            Physics.SyncTransforms();
                            Physics.Simulate(Time.fixedDeltaTime);
                        }
                        Check(
                            hits == 1 && strength > 13 && contact.z > 1,
                            "No single front impact: " + hits + " " + strength + " " + contact
                        );
                        float stored = g.car.damage;
                        Check(damage ? stored > .1f : stored == 0, "Damage option ignored");
                        g.Recover();
                        Check(g.car.damage == stored, "Recovery was a repair");
                        log.AppendLine(
                            $"Damage {damage} | {hits} contact at {contact} | impulse/mass {strength:F1} m/s | {stored:P0} after recovery"
                        );
                    }
                    finally
                    {
                        obstacle.SetActive(false);
                        UnityEngine.Object.Destroy(obstacle);
                    }
                }
            }
        );
}
