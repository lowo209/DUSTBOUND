using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Dustbound;
using Unity.Profiling;
using UnityEngine;
using static UnityEngine.Mathf;

// In a muted batch Editor at Home. Scripted station sweeps isolate the visual
// director and effects bus from the vehicle trials in StageChecks / GridChecks.
public static class LifeChecks
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly PropertyInfo Location = typeof(DustGame).GetProperty("loc");

    static void Check(bool state, string text)
    {
        if (!state)
            throw new InvalidOperationException(text);
    }

    static string Sandbox(Action<DustGame, StringBuilder> exercise)
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        Check(
            g && g.page == Page.Home && Application.isBatchMode && AudioListener.volume == 0,
            "Start in muted Play Mode at Home"
        );
        var save = typeof(DustGame).GetField("saveFile", Hidden);
        var address = save.GetValue(g);
        var career = typeof(DustGame).GetProperty("career");
        var driver = g.career;
        var mode = g.format;
        var skill = g.difficulty;
        var count = g.opponents;
        var temp = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".json");
        var result = new StringBuilder();
        try
        {
            save.SetValue(g, temp);
            // Preserve the preferences instance used by the audio bus.
            var prefs = g.prefs;
            var alternate = Career.Fresh();
            alternate.options = prefs;
            alternate.garage = 255;
            var j = alternate.journey = Championship.New(732771);
            j.secrets = 63;
            for (int i = 0; i < 6; i++)
                j.sheet[i] = j.wins[i] = 255;
            career.SetValue(g, alternate);
            float gain = g.prefs.effects;
            int draw = g.prefs.quality;
            try
            {
                g.prefs.effects = .82f;
                exercise(g, result);
                Check(AudioListener.volume == 0, "Batch audio");
            }
            finally
            {
                g.prefs.effects = gain;
                g.prefs.quality = draw;
            }
            return result.ToString();
        }
        finally
        {
            g.Switch(Page.Home);
            career.SetValue(g, driver);
            g.format = mode;
            g.difficulty = skill;
            g.opponents = count;
            save.SetValue(g, address);
            g.preview = driver.selected;
            g.Generate();
            g.Preview();
            g.Switch(Page.Home);
            foreach (string extra in new[] { "", ".new", ".bak" })
                if (File.Exists(temp + extra))
                    File.Delete(temp + extra);
        }
    }

    static Transform Start(DustGame g, int region, int node)
    {
        g.Map(region);
        g.StartStage(node);
        Check(g.stage?.card.region == region && g.stage.card.node == node, "Failed to start stage");
        g.run.ready = false;
        g.car.body.isKinematic = false;
        g.life.Step(g, 0);
        return GameObject.Find("Roadside activity").transform;
    }

    static void Visit(DustGame g, int at, float speed, float dt)
    {
        var road = g.road;
        while (road.First + 4 < at / Itinerary.Length)
        {
            int s = (road.First + 5) * Itinerary.Length;
            road.Stream(s, road.Get(s).p, g.prefs.quality);
        }
        var k = road.Get(at);
        var pos = k.p + Vector3.up * .39f;
        g.car.body.position = pos;
        g.car.speed = speed;
        g.car.body.linearVelocity = speed * k.fwd;
        Location.SetValue(
            g,
            new Location
            {
                distance = at,
                p = k.p,
                half = k.half,
            }
        );
        g.rig.camera.transform.SetPositionAndRotation(
            k.p + Vector3.up * 3 - k.fwd * 7,
            Quaternion.LookRotation(k.fwd)
        );
        g.life.Step(g, dt);
    }

    public static string Routes() =>
        Sandbox(
            (g, log) =>
            {
                var names = new HashSet<string>();
                var cast = new HashSet<Transform>();
                int stages = 0,
                    poses = 0,
                    maxActive = 0;
                for (int r = 0; r < 6; r++)
                {
                    int passing = 0;
                    for (int n = 0; n < 8; n++)
                    {
                        g.prefs.quality = (r + n) % 3;
                        var root = Start(g, r, n);
                        int terrain = g.plan.seed;
                        int motions = 0;
                        float speed =
                            n % 3 == 0 ? 22
                            : n % 3 == 1 ? 34
                            : 52;
                        for (int s = 0; s < 2000; s += 6)
                        {
                            Visit(g, s, speed, 6 / speed);
                            if (g.life.visible == 0)
                                continue;
                            motions++;
                            if (g.life.engine != RoadLife.Motor.None)
                            {
                                passing++;
                                Check(
                                    g.life.volume > 0
                                        && g.life.volume <= 1
                                        && Abs(g.life.pan) <= 1
                                        && g.life.pitch is > .4f and < 1.4f,
                                    "Spatial range"
                                );
                            }
                            int actors = 0;
                            foreach (Transform actor in root)
                            {
                                if (!actor.gameObject.activeSelf)
                                    continue;
                                names.Add(actor.name);
                                cast.Add(actor);
                                Check(
                                    float.IsFinite(actor.position.sqrMagnitude)
                                        && actor.position.sqrMagnitude < 2.8e7f,
                                    "Bad pose " + actor.name
                                );
                                actors++;
                                poses++;
                            }
                            Check(actors == g.life.visible, "Stale visibility");
                            maxActive = Max(actors, maxActive);
                        }
                        Check(motions > 80, g.stage.card.name + " lacks activity");
                        Check(
                            g.plan.seed == terrain && g.run.crashes == 0 && g.run.recoveries == 0,
                            "Simulation modified"
                        );
                        g.Switch(Page.Home);
                        Check(
                            !root.gameObject.activeSelf && g.life.visible == 0 && g.life.volume == 0,
                            "Still active in menu"
                        );
                        stages++;
                    }
                    log.AppendLine(
                        $"{Championship.Regions[r]} / eight stages / {passing} sampled motor positions"
                    );
                }
                foreach (
                    string expected in new[]
                    {
                        "Combine harvester",
                        "Log loader",
                        "Walking beam pump",
                        "Gondola",
                        "Snow groomer",
                        "Service park grandstand",
                        "Midnight Express",
                        "Courier 09",
                        "Ridge sailplane",
                        "Cedar sky crane",
                        "Pass rescue",
                        "Scanning dish",
                        "Ice yacht",
                        "Land yacht",
                        "Valley swift",
                        "Festival balloon",
                        "Canopy pilot",
                        "Windsock",
                        "Broadcast helicopter",
                    }
                )
                    Check(names.Contains(expected), "Unused model " + expected);
                log.Append(
                    $"{stages} stages / {poses} poses / {names.Count} different models / {cast.Count} pooled actors / peak {maxActive} active"
                );
            }
        );

    public static string Motion() =>
        Sandbox(
            (g, log) =>
            {
                Transform Find(Transform parent, string name)
                {
                    foreach (Transform child in parent)
                        if (child.name == name && child.gameObject.activeSelf)
                            return child;
                    throw new InvalidOperationException(name + " missing");
                }
                void Voice(string expected)
                {
                    var motor = GameObject.Find("Rally radio/" + expected).GetComponent<AudioSource>();
                    g.sounds.Update(g, .16f);
                    Check(
                        g.life.engine.ToString() == expected
                            && motor.isPlaying
                            && motor.clip
                            && motor.clip.name == expected
                            && motor.loop
                            && motor.volume > .012f,
                        "Motor " + expected
                    );
                    Check(
                        motor.clip.frequency == 44100
                            && motor.clip.channels == 1
                            && Abs(motor.clip.length - 4) < .02f,
                        "Clip " + expected
                    );
                    Check(
                        Abs(motor.panStereo - g.life.pan) < .14f && Abs(motor.pitch - g.life.pitch) < .14f,
                        "Perspective " + expected
                    );
                    g.prefs.effects = 0;
                    g.sounds.Update(g, .1f);
                    Check(motor.volume == 0 && !motor.isPlaying, "Mute " + expected);
                    g.prefs.effects = .82f;
                }

                var root = Start(g, 0, 7);
                var parts = root.GetComponentsInChildren<MeshFilter>(true);
                int vertices = 0;
                foreach (var part in parts)
                    vertices += part.sharedMesh.vertexCount;
                Check(
                    root.GetComponentsInChildren<Collider>(true).Length == 0
                        && root.GetComponentsInChildren<Rigidbody>(true).Length == 0,
                    "Physical interference"
                );
                log.AppendLine(
                    $"{root.childCount} actors / {parts.Length} meshes / {vertices} vertices / no collision bodies"
                );
                Visit(g, 500, 30, .01f);
                var plane = Find(root, "Courier 09");
                var gate = g.road.Get(626).p;
                Check(
                    Abs(plane.position.y - gate.y - 1.365f) < .03f
                        && Abs(plane.position.x - gate.x + 19.5f) < .05f,
                    "Wheels above tarmac"
                );
                Visit(g, 548, 30, .5f);
                var start = plane.position;
                var spin = plane.GetChild(0).localRotation;
                for (int i = 0; i < 60; i++)
                    Visit(g, 548, 0, 1f / 60);
                Check(
                    plane.position.z > start.z + 13 && Abs(plane.position.y - start.y) < .2f,
                    "Rolling straight"
                );
                Check(Quaternion.Angle(spin, plane.GetChild(0).localRotation) > 12, "Propeller");
                Voice("Propeller");
                for (int i = 0; i < 60; i++)
                    Visit(g, 548, 0, 1f / 60);
                var p = plane.position;
                Check(p.y > gate.y + 6 && p.z > start.z + 36, "Should be airborne with player stopped");
                g.Switch(Page.Pause);
                g.life.Step(g, .55f);
                g.sounds.Update(g, .1f);
                Check(
                    plane.position == p
                        && !GameObject.Find("Rally radio/Propeller").GetComponent<AudioSource>().isPlaying,
                    "Pause"
                );
                g.Switch(Page.Photo);
                g.life.Step(g, .55f);
                Check(plane.position == p, "Photo");
                g.Switch(Page.Race);
                g.life.Step(g, 1.33f);
                var flying = plane.position;
                Check(flying.x > p.x + 14 && flying.y > p.y + 8, "Bank must continue");
                g.life.Step(g, 4.1f);
                Check(!plane.gameObject.activeSelf, "Cleared airfield");
                Visit(g, 1080, 25, .01f);
                Check(Find(root, "Courier 09").position.y > g.road.Get(1104).p.y + 7, "Low pass");
                Visit(g, 1612, 25, .01f);
                int team = 0;
                foreach (Transform actor in root)
                    if (actor.gameObject.activeSelf && actor.name == "Courier 09")
                        team++;
                Check(team == 3, "Formation");
                g.Switch(Page.Results);
                g.life.Step(g, .01f);
                Check(g.life.visible == 0 && !root.gameObject.activeSelf, "Results");
                log.AppendLine(
                    "Takeoff, propeller, brake, pause, photo, bank, low pass, formation and results passed"
                );
                var retry = Start(g, 0, 7);
                Check(retry == root && retry.childCount == root.childCount, "Resident root reused");
                Visit(g, 500, 23, .016f);
                Check(Find(root, "Courier 09") == plane && plane.position.y == start.y, "Plane reset");
                var wood = Start(g, 1, 7);
                Visit(g, 546, 28, .01f);
                var sling = Find(wood, "Cedar sky crane");
                Voice("Rotor");
                var logs = sling.Find("Log sling");
                var swing = logs.rotation;
                var pos = sling.position;
                g.life.Step(g, .58f);
                Check(
                    Vector3.Distance(pos, sling.position) > 6 && Quaternion.Angle(swing, logs.rotation) > 3,
                    "Sling motion"
                );
                var meadow = Start(g, 0, 6);
                Visit(g, 1260, 29, .01f);
                var train = Find(meadow, "Midnight Express");
                var x = train.position.x;
                Voice("Diesel");
                g.life.Step(g, .83f);
                Check(train.position.x > x + 17 && train.position.y < g.road.Get(1272).p.y - 6, "Train");
                var finale = Start(g, 5, 6);
                Visit(g, 1690, 30, .01f);
                Check(!plane.gameObject.activeSelf, "Formation is too early for the landing");
                Visit(g, 1832, 30, .01f);
                int ahead = 0;
                foreach (Transform actor in finale)
                {
                    if (!actor.gameObject.activeSelf || actor.name != "Courier 09")
                        continue;
                    var point = g.rig.camera.WorldToViewportPoint(actor.position);
                    if (point.z > 65 && point.x is > .05f and < .95f && point.y is > .2f and < .98f)
                        ahead++;
                }
                Check(ahead == 3, "Missing display team after the last ski jump");
                log.AppendLine("All three aircraft ahead after the final landing");
                var summit = Start(g, 3, 7);
                Visit(g, 567, 25, .01f);
                var dish = Find(summit, "Scanning dish");
                var rot = dish.rotation;
                g.life.Step(g, .5f);
                Check(Quaternion.Angle(rot, dish.rotation) > 12, "Dish");
                Check(
                    root.GetComponentsInChildren<MeshFilter>(true).Length == parts.Length,
                    "Scenery count changed"
                );
                log.Append(
                    "Retry, helicopter sling, express, dish, all three motor loops, panning and mute passed"
                );
            }
        );

    public static string Budget() =>
        Sandbox(
            (g, log) =>
            {
                void Scenario(int region, int node, int station, string label)
                {
                    Start(g, region, node);
                    Visit(g, station, 30, .01f);
                    for (int i = 0; i < 32; i++)
                    {
                        g.life.Step(g, .0001f);
                        g.sounds.Update(g, .01f);
                    }
                    int actors = g.life.visible;
                    Check(actors > 0, label + " inactive");
                    const int count = 1024;
                    using var gc = ProfilerRecorder.StartNew(
                        ProfilerCategory.Internal,
                        "GC.Alloc",
                        8192,
                        ProfilerRecorderOptions.CollectOnlyOnCurrentThread
                    );
                    Check(gc.Valid, "Profiler unavailable");
                    var tick = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (int i = 0; i < count; i++)
                        g.life.Step(g, .0005f);
                    var elapsed =
                        (System.Diagnostics.Stopwatch.GetTimestamp() - tick)
                        * 1e6
                        / System.Diagnostics.Stopwatch.Frequency;
                    gc.Stop();
                    log.AppendLine(
                        $"{label} / {actors} actors / {gc.Count} allocations in {count} calls / {elapsed / count:F2} us per call"
                    );
                    Check(gc.Count == 0, label + " allocated " + gc.Count);
                }
                g.prefs.quality = 2;
                Scenario(0, 7, 1608, "Formation and smoke");
                Scenario(1, 7, 542, "Rotor and sling");
                Scenario(0, 7, 127, "Flock");
                Scenario(0, 6, 1270, "Train");
                Scenario(2, 7, 1098, "Balloon festival and land yacht");
                Scenario(3, 0, 785, "Gondola");
            }
        );

    public static string Continuity() =>
        Sandbox(
            (g, log) =>
            {
                g.career.route.mode = Dustbound.EventType.FreeDrive;
                g.career.route.tour = true;
                g.career.route.seed = 4317;
                g.Generate();
                g.StartRun();
                g.run.ready = false;
                g.car.body.isKinematic = false;
                g.life.Step(g, 0);
                var root = GameObject.Find("Roadside activity").transform;
                int moving = 0;
                var samples = new Dictionary<Transform, Vector3>();
                for (int s = 0; s < 12000; s += 8)
                {
                    Visit(g, s, 31, 8f / 31);
                    if (g.life.visible > 0)
                        moving++;
                    if (s == 800)
                    {
                        foreach (Transform actor in root)
                            if (actor.gameObject.activeSelf)
                                samples[actor] = actor.position;
                        Check(samples.Count > 0, "No motion at rebase");
                        var shift = g.road.Stream(s, new Vector3(1930, 0, 1903), g.prefs.quality);
                        Visit(g, s, 31, 0);
                        foreach (var pair in samples)
                            Check(
                                (pair.Key.position - pair.Value - shift).sqrMagnitude < .00001f,
                                "Lost rebase " + pair.Key
                            );
                    }
                }
                Check(g.road.shifts > 3 && moving > 400, "Free drive streaming");
                log.AppendLine(
                    $"12 km / {g.road.shifts} origin shifts / {moving} active samples / manual shift of {samples.Count} actors"
                );
                g.Switch(Page.Home);
                g.StartOffline(5, RaceMode.Standard, Pace.Expert);
                var heat = g.race;
                var at = new Vector3[3];
                int i = 0;
                void Observe(bool replay)
                {
                    i = 0;
                    heat.seconds = 5.1f;
                    g.life.Step(g, replay ? .84f : .013f);
                    foreach (Transform actor in root)
                        if (actor.gameObject.activeSelf && actor.name == "Courier 09")
                        {
                            if (replay)
                                Check(
                                    Vector3.Distance(at[i], actor.position) < .001f,
                                    "Local clocks affecting formation"
                                );
                            else
                                at[i] = actor.position;
                            i++;
                        }
                    Check(i == 3, "Missing formation");
                }
                Observe(false);
                heat.seconds = 14.2f;
                g.life.Step(g, .71f);
                Check(g.life.visible > 0, "No TV helicopter");
                Observe(true);
                g.Switch(Page.Home);
                Check(!root.gameObject.activeSelf && g.life.visible == 0, "Grid clean-up");
                log.Append(
                    "Summit Divide formation at same race timestamp agrees within 1 mm across different frame deltas"
                );
            }
        );
}
