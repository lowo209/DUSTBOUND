using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Dustbound;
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
            g.career.garage = 63;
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

    static void Move(DustGame g, int station, float lane, float speed)
    {
        var k = g.road.Get(station);
        var p = k.At(lane);
        var q = k.Facing(g.plan);
        g.car.Place(p, q);
        g.car.speed = speed;
        g.car.body.linearVelocity = q * Vector3.forward * speed;
        typeof(DustGame).GetProperty("loc").SetValue(g, g.road.Locate(p));
        g.road.Stream(station, p, 2);
        g.road.React(g, Time.fixedDeltaTime);
        Physics.SyncTransforms();
    }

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
                            Move(g, s, -e.side * 1.35f, 32);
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
                        Move(g, 162, 0, 20);
                        Check(verge.Progress == phase, "Hazard rewound");
                        g.road.RestoreProps();
                        Check(verge.Progress == 0, "Hazard did not reset");
                        for (int s = 146; s < 250; s += 2)
                            Move(g, s, e.side * 3.4f, 29);
                        g.pieces.Step(.016f);
                        int count = verge.Broken;
                        if (e.kind is Incident.Works or Incident.Timber or Incident.Harvest or Incident.Rockfall)
                        {
                            Check(count > 0 && g.pieces.Active > 0, "No impact for " + e.kind);
                            broken += count;
                            for (int s = 146; s < 250; s += 2)
                                Move(g, s, e.side * 3.4f, 29);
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
                for (int car = 0; car < 6; car++)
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
