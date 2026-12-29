using System;
using System.IO;
using System.Reflection;
using System.Text;
using Dustbound;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.Mathf;
using EventType = Dustbound.EventType;

// Invoke via com.unity.pipeline only. These tests are outside the game's assembly.
public static class SessionChecks
{
    static int checks;

    static void Check(bool ok, string message)
    {
        if (!ok)
            throw new Exception("Test failed: " + message);
        checks++;
    }

    static DustGame Game()
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        Check(g != null && g.career != null && !g.InRun, "Run from the menu in Play mode");
        return g;
    }

    public static string Controller()
    {
        if (!Application.isBatchMode || Application.isFocused)
            return CheckController();

        // Without a focused Game view the editor consumes the synthetic device events.
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var routing = settings.editorInputBehaviorInPlayMode;
        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings
                .EditorInputBehaviorInPlayMode
                .AllDeviceInputAlwaysGoesToGameView;
            return CheckController();
        }
        finally
        {
            settings.editorInputBehaviorInPlayMode = routing;
            settings.backgroundBehavior = background;
        }
    }

    static string CheckController()
    {
        checks = 0;
        var g = Game();
        var pad = InputSystem.AddDevice<Gamepad>();
        try
        {
            void set(GamepadState state)
            {
                InputSystem.QueueStateEvent(pad, state);
                InputSystem.Update();
            }
            set(
                new GamepadState
                {
                    leftStick = new Vector2(.05f, .01f),
                    rightTrigger = .69f,
                    leftTrigger = .23f,
                }
            );
            var tiny = Controls.Drive(.12f);
            Check(
                tiny.steer == 0 && Abs(tiny.gas - .69f) < .005f && Abs(tiny.brake - .23f) < .005f,
                "Dead zone and trigger levels"
            );
            set(new GamepadState { leftStick = new Vector2(-.55f, 0) }.WithButton(GamepadButton.South));
            var analog = Controls.Drive(.12f);
            Check(Abs(analog.steer + .5f) < .01f && analog.hand == 1 && Controls.Accept, "Mid-stick and A");
            set(new GamepadState().WithButton(GamepadButton.Y));
            Check(Controls.Reset, "Reset");
            set(new GamepadState().WithButton(GamepadButton.RightShoulder));
            Check(Controls.View, "Camera");
            set(new GamepadState().WithButton(GamepadButton.Select));
            Check(Controls.Photo, "Photo");
            set(new GamepadState().WithButton(GamepadButton.Start));
            Check(Controls.Back, "Pause");
            set(default);
            return $"{checks} checks, virtual gamepad. Steering {analog.steer:F3}, throttle {tiny.gas:F3}, brake {tiny.brake:F3}";
        }
        finally
        {
            InputSystem.RemoveDevice(pad);
        }
    }

    public static string Shortcuts()
    {
        checks = 0;
        var g = Game();
        var original = g.career;
        const BindingFlags both = BindingFlags.Instance | BindingFlags.NonPublic;
        var path = typeof(DustGame).GetField("saveFile", both);
        var originalPath = path.GetValue(g);
        var driver = typeof(DustGame).GetProperty("career");
        var tmp = Path.Combine(
            Application.temporaryCachePath,
            "display-check-" + Guid.NewGuid().ToString("N") + ".json"
        );
        var preferences = InputSystem.settings;
        var routing = preferences.editorInputBehaviorInPlayMode;
        var background = preferences.backgroundBehavior;
        var keys = InputSystem.AddDevice<Keyboard>();
        var pad = InputSystem.AddDevice<Gamepad>();
        try
        {
            if (Application.isBatchMode && !Application.isFocused)
            {
                preferences.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                preferences.editorInputBehaviorInPlayMode = InputSettings
                    .EditorInputBehaviorInPlayMode
                    .AllDeviceInputAlwaysGoesToGameView;
            }
            path.SetValue(g, tmp);
            var c = Career.Fresh();
            c.options.ghost = false;
            driver.SetValue(g, c);
            g.preview = c.selected;
            var tick = (Action)typeof(DustGame).GetMethod("Update", both).CreateDelegate(typeof(Action), g);
            var hold =
                (Func<float, bool>)
                    typeof(DustGame).GetMethod("QuickRetry", both).CreateDelegate(typeof(Func<float, bool>), g);
            void Send(KeyboardState keyboard = default, GamepadState gamepad = default)
            {
                InputSystem.QueueStateEvent(keys, keyboard);
                InputSystem.QueueStateEvent(pad, gamepad);
                InputSystem.Update();
            }

            // The unfocused Editor may disable newly created synthetic devices
            // before it sees the routing change. Enable only our test pair.
            InputSystem.EnableDevice(keys);
            InputSystem.EnableDevice(pad);
            Send();
            g.Switch(Page.Controls, 9);
            g.menus.Draw();
            Send(new KeyboardState(Key.Enter));
            g.menus.Input(.02f);
            Check(c.options.mph && Career.Load(tmp).options.mph, "Saved speed choice");
            Send();
            g.Switch(Page.Home);
            g.menus.Draw();
            Send(new KeyboardState(Key.N));
            g.menus.Input(.02f);
            Check(
                g.page == Page.Race && g.OnTour && g.plan.card.region == 0 && g.plan.card.node == 0,
                "Continue Career"
            );
            Send();
            int seed = g.plan.seed;
            var first = g.run;
            Send(new KeyboardState(Key.T));
            Check(!hold(.09f) && g.retryHold == 0, "Protected start line");
            Send();
            g.run.ready = false;
            for (int i = 1; i <= 3; i++)
            {
                if (i == 2)
                    Send(gamepad: new GamepadState().WithButton(GamepadButton.DpadDown));
                else
                    Send(new KeyboardState(Key.H));
                tick();
                Check(g.hudMode == i % 3, "Display cycle " + i);
                Send();
            }
            Send(new KeyboardState(Key.T));
            for (int i = 0; i < 5; i++)
                Check(!hold(.1f), "Short hold");
            Send();
            Check(!hold(.1f) && g.retryHold == 0 && g.run == first, "Released");
            Send(gamepad: new GamepadState().WithButton(GamepadButton.DpadUp));
            for (int i = 0; i < 9; i++)
                Check(!hold(.1f), "Too early");
            Check(hold(.1f) && g.run != first && g.plan.seed == seed && g.retryHold == 0, "Held retry");
            Send(gamepad: new GamepadState().WithButton(GamepadButton.DpadUp));
            g.run.ready = false;
            Check(!hold(.1f) && g.retryHold == 0, "Latched until release");
            Send();
            var j = c.journey;
            j.sheet[0] = j.wins[0] = 127;
            g.Switch(Page.Results);
            Send(gamepad: new GamepadState().WithButton(GamepadButton.West));
            g.menus.Input(.02f);
            Check(g.page == Page.Race && g.plan.card.region == 1 && g.plan.card.node == 0, "Next region");
            Send();
            g.Switch(Page.Home);
            for (int i = 0; i < 6; i++)
                j.sheet[i] = j.wins[i] = 127;
            Check(!j.ContinueAt(out _, out _), "No hidden secret");
            j.Discover(2);
            Check(j.ContinueAt(out int r, out int n) && r == 2 && n == 7, "Open secret");
            j.sheet[2] |= 128;
            Check(!j.ContinueAt(out _, out _), "No completed route");
            j.Reshuffle(4);
            Check(j.ContinueAt(out r, out n) && r == 4 && n == 0, "Fresh sheet");
            return $"{checks} passed. Keyboard and gamepad, three displays, protected hold, saved mph, Continue Career and unlocked secret.";
        }
        finally
        {
            InputSystem.RemoveDevice(pad);
            InputSystem.RemoveDevice(keys);
            preferences.backgroundBehavior = background;
            preferences.editorInputBehaviorInPlayMode = routing;
            if (g.InRun)
                g.Switch(Page.Home);
            driver.SetValue(g, original);
            path.SetValue(g, originalPath);
            g.preview = original.selected;
            g.ApplyPreferences();
            g.Generate();
            g.Preview();
            g.Switch(Page.Home);
            foreach (string suffix in new[] { "", ".bak", ".new" })
                if (File.Exists(tmp + suffix))
                    File.Delete(tmp + suffix);
        }
    }

    public static string Session()
    {
        checks = 0;
        var g = Game();
        var original = g.career;
        const BindingFlags both = BindingFlags.Instance | BindingFlags.NonPublic;
        var path = typeof(DustGame).GetField("saveFile", both);
        var set = typeof(DustGame).GetProperty("career");
        var action = typeof(RallyUI).GetMethod("Act", both);
        var originalPath = path.GetValue(g);
        var tmp = Path.Combine(
            Application.temporaryCachePath,
            "dustbound-check-" + Guid.NewGuid().ToString("N") + ".json"
        );
        var test = Career.Fresh();
        path.SetValue(g, tmp);
        set.SetValue(g, test);
        try
        {
            void press(int item, int direction = 1, bool accept = true)
            {
                g.menus.Select(item);
                action.Invoke(g.menus, new object[] { direction, accept });
            }
            g.preview = 0;
            g.Generate();
            g.Switch(Page.Home);
            press(1);
            Check(ReferenceEquals(g.road.plan, test.route), "New profile owns the active route");
            Check(g.page == Page.Garage, "Garage");
            press(0);
            press(1);
            Check(!test.Own(1) && test.credits == 400, "Fail without funds");
            test.Earn(15000);
            press(1);
            Check(test.Own(1) && test.selected == 1 && test.credits == 14700, "Purchase Riva once");
            press(1);
            Check(test.credits == 14700, "No duplicate spend");
            press(2);
            Check(g.page == Page.Paint, "Customize");
            int prev = g.trim.paint;
            press(0, 1, false);
            Check(g.trim.paint == prev, "Locked paint preview");
            action.Invoke(g.menus, new object[] { 1, true });
            Check(g.trim.paint == 4 && test.credits == 14545, "Purchase paint");
            press(2, 1, false);
            action.Invoke(g.menus, new object[] { 1, true });
            Check(g.trim.wheel == 2 && test.credits == 14290, "Purchase wheels");
            press(5, 1, false);
            action.Invoke(g.menus, new object[] { 1, true });
            Check(g.trim.pattern == 2 && test.credits == 13965, "Purchase livery");
            press(4);
            press(8);
            press(9);
            Check(g.trim.number == 37 && g.trim.flap == 2 && g.trim.Ride > 0, "Other cosmetics");
            g.Back();
            press(3);
            Check(g.page == Page.Tune, "Tuning");
            int budget = test.credits;
            for (int i = 0; i < 6; i++)
            {
                press(i);
                budget -= Outfit.Prices[i];
                Check(test.credits == budget && g.trim.parts == (2 << i) - 1, "Upgrade " + i);
                press(i);
                Check((g.trim.parts & (1 << i)) == 0, "Remove " + i);
                press(i);
                Check(test.credits == budget, "Free refit " + i);
            }
            g.Back();
            press(4);
            Check(g.page == Page.Play && test.selected == 1, "Garage play");
            press(1);
            press(1);
            Check(g.plan.mode == EventType.TimeAttack, "Timed stage");
            press(0);
            var spec = g.car.spec;
            var baseCar = g.handling.cars[1];
            Check(g.run.ready && g.car.body.isKinematic, "Wait for pedals");
            Check(
                spec.mass < baseCar.mass
                    && spec.hp > baseCar.hp
                    && spec.grip > baseCar.grip
                    && spec.spring > baseCar.spring
                    && spec.balance > baseCar.balance
                    && g.car.ride > 0,
                "Installed performance changes"
            );
            g.Back();
            Check(Time.timeScale == 0 && g.page == Page.Pause, "Pause");
            press(2);
            Check(Time.timeScale == 0 && g.page == Page.Photo, "Photo freeze");
            g.Back();
            Check(g.page == Page.Pause, "Return to pause");
            press(3);
            press(5);
            press(0);
            press(1);
            press(3);
            g.Back();
            g.Back();
            Check(
                g.page == Page.Pause
                    && test.options.camera == 1
                    && test.options.steering > 1
                    && test.options.deadZone > .12f,
                "Control settings"
            );
            g.Back();
            Check(g.page == Page.Race && Time.timeScale > 0, "Resume");
            var r = g.run;
            r.seconds = 83;
            for (int i = 1; i <= 4; i++)
                r.Tick(.01f, g.car, new Location { distance = i * 500, half = 5 }, g.road);
            Check(r.done && r.medal == 3 && r.gates == 4 && r.personalBest, "Stage and gold");
            Check(test.Done(2) && test.Done(3) && test.gold == 1 && test.cleanStages == 1, "Rewards");
            Check((g.trim.ownedPaint & 512) != 0, "Exclusive paint");
            Check(!test.Complete(g.plan, 115, 2, false) && test.Best(g.plan).seconds < 84, "Keep faster record");
            int cash = test.credits;
            test.CheckGoals();
            Check(test.credits == cash, "No repeat challenge reward");
            g.Save();
            g.Save();
            var restored = Career.Load(tmp);
            Check(
                restored.selected == 1
                    && restored.credits == cash
                    && restored.options.camera == 1
                    && restored.options.steering > 1
                    && restored.outfits[1].parts == 63
                    && restored.outfits[1].paint == 4
                    && restored.Best(restored.route).medal == 3,
                "Disk reload"
            );
            File.WriteAllText(tmp, "{\"version\":-1}");
            Check(Career.Load(tmp).credits == cash, "Backup recovery");
            g.Switch(Page.Home);
            test.route.mode = EventType.DriftChallenge;
            g.StartRun();
            var d = g.run;
            g.car.forward = 18;
            g.car.speed = 20;
            g.car.angle = 31;
            g.car.planted = 4;
            void tick(int frames)
            {
                for (int i = 0; i < frames; i++)
                    d.Tick(.01f, g.car, new Location { distance = 100, half = 5 }, g.road);
            }
            tick(100);
            Check(d.pending > 100, "Slide accrual");
            d.Impact(8);
            Check(d.crashes == 1 && d.pending == 0, "Impact cancels unbanked score");
            tick(240);
            g.car.angle = -27;
            tick(110);
            Check(d.chain == 1 && test.Done(1), "Linked drift and unlock");
            g.car.angle = 0;
            tick(60);
            Check(d.pending == 0 && d.Total > 500, "Bank slide");
            d.seconds = 89.999f;
            tick(1);
            Check(d.done && d.personalBest && d.Total == test.bestDriftScore, "Drift completion");
            g.Switch(Page.Home);
            test.route.mode = EventType.EndlessRally;
            g.StartRun();
            var e = g.run;
            g.car.forward = 25;
            g.car.speed = 25;
            g.car.planted = 4;
            for (int i = 1; i <= 2100; i++)
                e.Tick(.01f, g.car, new Location { distance = i * .25f, half = 5 }, g.road);
            Check(
                e.gates == 1 && e.Total > 1000 && e.combo > 1.5f && test.bestScore == e.Total,
                "Endless bonuses"
            );
            e.Impact(10);
            Check(e.combo == 1, "Endless impact");
            return $"{checks} passed. Purchases, upgrades, 3 modes, linked drift {d.Total}, endless {e.Total}, disk and backup.";
        }
        finally
        {
            if (g.InRun)
                g.Switch(Page.Home);
            set.SetValue(g, original);
            path.SetValue(g, originalPath);
            g.preview = original.selected;
            g.ApplyPreferences();
            g.Generate();
            g.Preview();
            g.Switch(Page.Home);
            foreach (string suffix in new[] { "", ".bak", ".new" })
                if (File.Exists(tmp + suffix))
                    File.Delete(tmp + suffix);
        }
    }

    public static string Timing()
    {
        checks = 0;
        var g = Game();
        var body = new GameObject("Timing check");
        try
        {
            var car = body.AddComponent<RallyCar>();
            var waypoint = new Location { distance = 2000, half = 5 };
            foreach (Route route in Enum.GetValues(typeof(Route)))
            {
                var stage = new Itinerary { profile = route, mode = EventType.TimeAttack };
                var basis = new RallyRun(Career.Fresh(), stage, 0);
                foreach (int medal in new[] { 3, 2, 1 })
                {
                    float target =
                        medal == 3 ? basis.Gold
                        : medal == 2 ? basis.Silver
                        : basis.Bronze;
                    for (int offset = -1; offset <= 1; offset++)
                    {
                        var r = new RallyRun(Career.Fresh(), stage, 0);
                        r.sector = 4;
                        r.seconds = target + (offset - 1) * .01f;
                        r.Tick(.01f, car, waypoint, g.road);
                        Check(
                            r.done && r.medal == (offset <= 0 ? medal : medal - 1),
                            "Medal boundary " + route + " " + medal + " " + offset
                        );
                        Check(
                            RallyRun.Hundredths(r.seconds) == RallyRun.Hundredths(target) + offset,
                            "Clock matches medal"
                        );
                    }
                }
            }
            var odometer = Career.Fresh();
            odometer.odometer = 10000000;
            var trip = new RallyRun(odometer, new Itinerary(), 0);
            car.speed = car.forward = 10;
            car.planted = 4;
            for (int i = 0; i < 1000; i++)
                trip.Tick(.01f, car, waypoint, g.road);
            Check(System.Math.Abs(odometer.odometer - 10000100) < .001, "Precision after 10,000 km");
            car.speed = car.forward = 0;
            car.planted = 0;
            var drift = new RallyRun(Career.Fresh(), new Itinerary { mode = EventType.DriftChallenge }, 0);
            for (int tick = 0; tick < 8999; tick++)
                drift.Tick(Time.fixedDeltaTime, car, waypoint, g.road);
            Check(!drift.done && RallyRun.Clock(drift.seconds) == "01:29.99", "Last playable tick");
            drift.Tick(Time.fixedDeltaTime, car, waypoint, g.road);
            Check(drift.done && drift.seconds == 90, "Drift ends at exactly 90 seconds");
            var run = new RallyRun(Career.Fresh(), new Itinerary { mode = EventType.TimeAttack }, 0);
            waypoint.distance = 0;
            for (int i = 0; i < 360000; i++)
                run.Tick(Time.fixedDeltaTime, car, waypoint, g.road);
            Check(RallyRun.Clock(run.seconds) == "60:00.00", "One hour clock");
            waypoint.distance = 500;
            run.Tick(.01f, car, waypoint, g.road);
            run.Impact(8);
            Check(
                RallyRun.Clock(run.lastSplit) == "60:00.01" && RallyRun.Clock(run.seconds) == "60:02.01",
                "Split survives impact penalty"
            );
            run.Recover();
            Check(RallyRun.Clock(run.seconds) == "60:06.01" && run.clean == 0, "Recovery");
            waypoint.distance = 1000;
            waypoint.offset = 13;
            run.Tick(.01f, car, waypoint, g.road);
            Check(RallyRun.Clock(run.seconds) == "60:14.02" && run.gates == 1, "Missed gate");
            return $"{checks} passed. One hour, all medal thresholds, fixed gate split and time penalties.";
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(body);
        }
    }

    public static string Notes()
    {
        checks = 0;
        int tested = 0;
        foreach (Route profile in new[] { Route.Scenic, Route.Rally, Route.Extreme })
            for (int i = 0; i < 24; i++)
            {
                var p = new Itinerary { profile = profile, seed = 5222 * i + 6 };
                for (int n = 0; n < 200; n++)
                {
                    p.Curve(n, out float a, out float b, out float len, out float entry);
                    if (Abs(b - a) < 14)
                        continue;
                    Check(p.NextCorner(entry, 25, out int dir, out int grade, out int toGo), "Warn at turn-in");
                    Check(dir == Sign(b - a) && toGo == 0, "Correct direction");
                    Check(
                        p.NextCorner(entry + len * .49f, 25, out int lateDir, out int lateGrade, out toGo)
                            && lateDir == dir
                            && lateGrade == grade,
                        "Consistent grade"
                    );
                    if (Abs(b - a) > 110)
                        Check(grade == 1, "Hairpin class");
                    tested++;
                }
            }
        return $"{tested} corners, {checks} checks";
    }
}
