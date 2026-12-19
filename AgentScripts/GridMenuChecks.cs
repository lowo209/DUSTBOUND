using System;
using System.IO;
using System.Reflection;
using Dustbound;
using UnityEngine;

// Runtime menu-to-results path on a throwaway profile. No persistent user data.
public static class GridMenuChecks
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string RoundTrip()
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        if (!g || g.InRun || g.page != Page.Home)
            throw new Exception("Test at Home");
        var type = typeof(DustGame);
        var profile = type.GetProperty("career");
        var save = type.GetField("saveFile", Hidden);
        var input = type.GetField("input", Hidden);
        var tick = (Action)type.GetMethod("FixedUpdate", Hidden).CreateDelegate(typeof(Action), g);
        var late = (Action)type.GetMethod("LateUpdate", Hidden).CreateDelegate(typeof(Action), g);
        var act = typeof(RallyUI).GetMethod("Act", Hidden);
        int checks = 0;
        var old = g.career;
        string file = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".json");
        var path = save.GetValue(g);
        var sim = Physics.simulationMode;
        var mode = g.format;
        var skill = g.difficulty;
        var field = g.opponents;
        var light = g.raceLight;
        void Require(bool ok, string msg)
        {
            if (!ok)
                throw new Exception(msg);
            checks++;
        }
        void Button(int id, int dx = 1)
        {
            g.menus.Select(id);
            late();
            int choices = (int)typeof(RallyUI).GetField("count", Hidden).GetValue(g.menus);
            Require(id < choices, $"{g.page} missing button {id}");
            act.Invoke(g.menus, new object[] { dx, true });
            late();
        }
        try
        {
            var c = Career.Fresh();
            c.garage = 255;
            profile.SetValue(g, c);
            save.SetValue(g, file);
            g.format = RaceMode.Standard;
            g.opponents = 7;
            g.SetRaceLight(Sun.Afternoon);
            g.difficulty = Pace.Rally;
            g.preview = c.selected;
            g.Generate();
            g.Preview();
            Physics.simulationMode = SimulationMode.Script;
            Button(3);
            Require(g.page == Page.Grid && g.vista != null && !g.road.parent.gameObject.activeSelf, "grid menu");
            var venue = g.vista;
            Button(1);
            Button(2);
            Button(3);
            Button(4, -1);
            Button(5);
            Require(
                g.format == RaceMode.TimeAttack
                    && c.selected == 1
                    && g.opponents == 1
                    && g.difficulty == Pace.Club
                    && g.raceLight == Sun.Dawn,
                "setup options"
            );
            Button(0);
            Require(
                g.race.scenery == venue && g.race.Count == 2 && !g.race.contact && g.page == Page.Race,
                "venue reuse"
            );
            g.Back();
            Require(g.page == Page.Pause && Time.timeScale == 0, "pause");
            Button(2);
            Require(g.page == Page.Photo, "photo");
            g.Back();
            Button(3);
            Require(g.page == Page.Settings, "options");
            g.Back();
            Button(0);
            var me = g.race.me;
            foreach (var who in g.race.grid)
                who.car.body.interpolation = RigidbodyInterpolation.None;
            var ai = new Opponent(me, Pace.Expert, 0);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 18000 && g.page == Page.Race; i++)
            {
                if (g.race.started)
                    input.SetValue(g, ai.Drive(g.race, .01f));
                tick();
                Physics.SyncTransforms();
                Physics.Simulate(.01f);
                if (i % 30 == 0)
                    late();
            }
            late();
            watch.Stop();
            Require(
                g.page == Page.Results && g.run.personalBest && g.TrackBest > 1 && c.races == 1 && me.place == 1,
                "finish with new best"
            );
            var snapshot = Career.Load(file);
            Require(
                snapshot.races == 1 && snapshot.wins == 1 && snapshot.summitBest == g.TrackBest,
                "persisted race"
            );
            Button(0);
            Require(g.race.round == 1 && g.run.ready && g.run.previousBest == snapshot.summitBest, "rematch PB");
            g.Back();
            Button(5);
            Require(g.page == Page.Grid && !g.InRun && g.race == null, "new setup");
            g.Back();
            late();
            Require(
                g.page == Page.Home
                    && g.rig.circuit == null
                    && g.vista == null
                    && g.road.parent.gameObject.activeSelf
                    && ReferenceEquals(g.plan, c.route),
                "return to daily route"
            );
            Button(2);
            Require(g.page == Page.Tour, "career after race");
            g.StartStage(0);
            late();
            Require(g.OnTour && g.race == null && g.car.ground == g.road, "stage after race");
            return $"{checks} menu and race checks, time attack {snapshot.summitBest:F2}s, {snapshot.credits} credits, podium, pause, rematch, storage, venue release and career OK";
        }
        finally
        {
            if (g.InRun || g.page != Page.Home)
                g.Switch(Page.Home);
            Physics.simulationMode = sim;
            profile.SetValue(g, old);
            save.SetValue(g, path);
            g.format = mode;
            g.opponents = field;
            g.raceLight = light;
            g.difficulty = skill;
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
