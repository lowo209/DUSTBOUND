using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Dustbound;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

// Read a real session, or validate the input and progress rules offline from Home.
// No log messages, synthetic network clients or production diagnostics.
public static class RoomChecks
{
    static int checks;

    static void Check(bool state, string note)
    {
        if (!state)
            throw new Exception(note);
        checks++;
    }

    public static string Live()
    {
        checks = 0;
        var game = Object.FindAnyObjectByType<DustGame>();
        var n = game.room;
        Check(n.Joined && game.race?.Online == true, "Start a private heat");
        var wire = n.wire;
        var m = NetworkManager.Singleton;
        var r = game.race;
        Check(m.IsConnectedClient && wire.IsSpawned && wire.IsOwnedByServer, "Host authority");
        Check(m.SpawnManager.SpawnedObjects.Count == 1, "Exactly one network object");
        Check(m.NetworkConfig.TickRate == 20 && m.LocalTime.TickRate == RaceWire.TickRate, "Tick rate");
        Check(Application.runInBackground, "Focus policy");
        Check(Mathf.Abs(Time.fixedDeltaTime - .01f) < 1e-6f, "Local physics");
        Check(r.Count >= 2 && r.Count <= Lineup.Capacity && r.Count <= 4, "Grid size");
        Check(!r.contact && r.me.local && !r.me.Proxy, "Local control");
        Check(r.round == wire.Heat.Value && wire.Board.Value.heat == r.round, "Heat identity");
        Check(
            wire.SamplesSent <= Mathf.Max(0, r.seconds) * RaceWire.TickRate + 3,
            "At most one ordinary sample per tick"
        );
        foreach (var other in r.grid)
        {
            if (other == r.me)
                continue;
            Check(
                other.Proxy && other.car.body.isKinematic && !other.car.body.detectCollisions,
                "Remote isolation"
            );
            if (r.seconds > 4 && !other.retired)
                Check(wire.Received(other.slot) > 0, "Remote samples");
        }
        var sites = r.events.sites;
        Check(sites.Count <= 7, "Site capacity");
        for (int i = 0; i < sites.Count; i++)
        {
            Check(sites[i].props.Count <= 32, "32 prop mask");
            if (r.complete)
            {
                var mark = wire.Incidents.Value[i];
                Check(mark.gone == sites[i].props.Removed, "Prop mask " + i);
                Check(
                    (mark.start == 0 && sites[i].start == -1) || mark.start == sites[i].start,
                    "Rock clock " + i
                );
            }
        }
        if (r.complete)
        {
            Check(wire.Board.Value.closed == 1, "Classified");
            foreach (var who in r.grid)
            {
                var flag = wire.Board.Value[who.slot];
                Check(
                    who.retired ? flag.time < 0 : flag.time > 0 && flag.time == who.finish,
                    "Time on profile and server"
                );
                Check(flag.Committed == who.committed && flag.Landed == who.landed, "Route");
            }
        }
        return $"{checks} live checks, {r.Count} drivers, {wire.SamplesSent} regular sends in {r.seconds:F2}s, {wire.MilestonesSent} reliable marks. Slot {r.me.slot}.";
    }

    // Supply the sent and received byte totals plus seconds from
    // netcode.gameobjects.profiler get_stats on the active client.
    public static string Budget(long sent, long received, double seconds)
    {
        const int cap = 24 * 1024;
        Check(seconds > 0 && sent > 0 && received > 0, "Empty client traffic sample");
        Check(sent / seconds <= cap && received / seconds <= cap, "Traffic budget exceeded");
        return $"NGO sent {sent / seconds:F0} and received {received / seconds:F0} bytes/s, both within {cap}.";
    }

    public static string Entry()
    {
        if (!Application.isBatchMode || Application.isFocused)
            return CheckEntry();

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
            return CheckEntry();
        }
        finally
        {
            settings.editorInputBehaviorInPlayMode = routing;
            settings.backgroundBehavior = background;
        }
    }

    static string CheckEntry()
    {
        checks = 0;
        var game = Object.FindAnyObjectByType<DustGame>();
        Check(game.page == Page.Home && !game.room.Active, "Start offline at Home");
        var room = game.room;
        var ui = game.menus;
        var action = typeof(RallyUI).GetMethod("Act", BindingFlags.Instance | BindingFlags.NonPublic);
        string previous = room.Name,
            address = room.Address,
            code = room.Code;
        var save = typeof(DustGame).GetField("saveFile", BindingFlags.Instance | BindingFlags.NonPublic);
        var original = save.GetValue(game);
        string temporary = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".json");
        var keyboard = InputSystem.AddDevice<Keyboard>();
        void Button(int id)
        {
            ui.Select(id);
            ui.Draw();
            action.Invoke(ui, new object[] { 1, true });
            ui.Draw();
        }
        void Input(string text, Key key)
        {
            foreach (char c in text)
                InputSystem.QueueTextEvent(keyboard, c);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            InputSystem.Update();
            ui.Input(.016f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            ui.Draw();
        }
        try
        {
            save.SetValue(game, temporary);
            Button(4);
            Check(game.page == Page.Multiplayer && game.vista != null, "Private venue");
            Button(1);
            Input("aLPine-7", Key.Enter);
            Check(room.Name == "ALPINE-7", "Driver entry");
            Button(1);
            Input("ignored", Key.Escape);
            Check(room.Name == "ALPINE-7", "Cancel edit");
            Button(3);
            Input("192.0.2.45", Key.Tab);
            Input("018043", Key.Enter);
            Check(room.Invite == "192.0.2.45#018043" && ui.Focus == 5, "Address to code to Join");
            Button(4);
            Input("5", Key.Backspace);
            Input("52", Key.Enter);
            Button(5);
            Check(!room.Active && room.Message.Length > 0, "Reject short code before opening a socket");
            game.Back();
            Check(game.page == Page.Home && game.vista == null && ui.Focus == 4, "Back to Home");
            Button(5);
            Check(game.page == Page.Challenges, "Challenges");
            game.Back();
            Check(ui.Focus == 5, "Challenges focus");
            Button(6);
            Check(game.page == Page.Settings, "Settings");
            game.Back();
            Check(ui.Focus == 6, "Settings focus");
            Button(7);
            Check(game.page == Page.Quit, "Quit choice");
            game.Back();
            return $"{checks} menu and keyboard checks, including leading zero and cancellation";
        }
        finally
        {
            save.SetValue(game, original);
            ui.EndEdit(false);
            room.Close();
            room.Edit(address, code);
            room.Identify(previous);
            if (game.page != Page.Home)
                game.Switch(Page.Home);
            InputSystem.RemoveDevice(keyboard);
            foreach (string suffix in new[] { "", ".new", ".bak" })
                if (File.Exists(temporary + suffix))
                    File.Delete(temporary + suffix);
        }
    }

    // Feed the host survey and client interpolation window without opening a socket.
    // The full physics and wire tests use independent running players.
    public static string Survey()
    {
        checks = 0;
        var game = Object.FindAnyObjectByType<DustGame>();
        Check(game.page == Page.Home && !game.room.Active, "Start offline at Home");
        var track = new SummitDivide();
        var entry = new Seat("CHECK", 0, Career.Fresh().outfits[0]);
        var driver = new Racer(game, track, 1, entry, false, Pace.Club, 1);
        try
        {
            CarFrame Pose(int s, Fork line, float time) =>
                new CarFrame
                {
                    position = track.Point(s, line) + Vector3.up * .6f,
                    rotation = track.Facing(s, line),
                    velocity = track.Row(s, line).fwd * 36,
                    time = time,
                    tyres = (byte)(line == Fork.Jump && s > track.jump.at && s < track.jump.Far ? 0 : 4),
                };
            foreach (var lane in new[] { Fork.Bridge, Fork.Tunnel, Fork.Jump })
            {
                var judge = new CourseJudge(driver);
                for (int s = 0; s <= track.finish; s += 10)
                {
                    float t = (s + 12) / 36f;
                    var frame = Pose(s, lane, t);
                    if (s == 100)
                    {
                        Check(!judge.Accept(track, Pose(400, lane, t), t, false), "Station skip");
                        Check(!judge.Accept(track, frame, t - .5f, false), "Future sample");
                        Check(!judge.Accept(track, frame, t + 2, false), "Stale sample");
                        var high = frame;
                        high.position += Vector3.up * 40;
                        Check(!judge.Accept(track, high, t, true), "Vertical clearance");
                    }
                    if (s == 1140)
                    {
                        var other = Pose(1140, lane == Fork.Bridge ? Fork.Tunnel : Fork.Bridge, t + 5);
                        Check(!judge.Accept(track, other, t + 5, false), "Swapped branches");
                    }
                    Check(judge.Accept(track, frame, t, false), $"Station {s} on {lane}");
                    Check(!judge.Accept(track, frame, t, false), "Repeated frame");
                }
                Check(
                    judge.gates == 13 && judge.committed && judge.route == lane && judge.finish > 0,
                    "Verified finish " + lane
                );
                Check(judge.landed == (lane == Fork.Jump), "Landing credit");
            }
            var fail = new CourseJudge(driver);
            for (int s = 0; s <= track.jump.Far + 150; s += 10)
            {
                float t = (s + 12) / 36f;
                var frame = Pose(s, Fork.Jump, t);
                frame.tyres = 4;
                Check(fail.Accept(track, frame, t, false), "Missed approach");
            }
            Check(
                !fail.landed && !fail.Accept(track, Pose(track.jump.Far + 162, Fork.Jump, 42), 42, true),
                "Missed gap must recover"
            );
            var recovery = Pose(track.jump.Reset, Fork.Jump, 43);
            recovery.reset = 1;
            recovery.epoch = 1;
            Check(!fail.Accept(track, recovery, 43, false), "Recovery requires a reliable mark");
            Check(
                fail.Accept(track, recovery, 43, true) && fail.gates == track.jump.Reset / 200,
                "Recovery returns to a passed gate"
            );
            Check(
                !fail.Accept(track, Pose(track.jump.Reset + 1, Fork.Jump, 43.04f), 43.04f, false),
                "Old reset epoch"
            );
            driver.car.damageOn = true;
            var stream = new CarTrail();
            var a = Pose(20, Fork.Bridge, 1);
            var b = Pose(30, Fork.Bridge, 1.25f);
            b.dust = 128;
            b.panels = 0x40a0021fUL;
            stream.Add(a);
            stream.Add(b);
            stream.Show(driver, track, 1.125f, .01f);
            var p = Vector3.Lerp(a.position, b.position, .5f);
            Check(Vector3.Distance(driver.car.body.position, p) < .01f, "Interpolated position");
            Check(
                driver.shell.PanelState == b.panels && Mathf.Abs(driver.car.dirt.left.x - 128f / 255) < .001f,
                "Proxy damage"
            );
            stream.Show(driver, track, 1.05f, .01f);
            Check(Vector3.Distance(driver.car.body.position, p) < .01f, "No rewind on jitter");
            stream.Show(driver, track, 2, .01f);
            Check(
                Vector3.Distance(driver.car.body.position, b.position + b.velocity * .082f) < .01f,
                "Limited coasting"
            );
            stream.Add(recovery);
            stream.Show(driver, track, 3, .01f);
            Check(
                Vector3.Distance(driver.car.body.position, recovery.position) < .01f
                    && driver.shell.PanelState == 0,
                "Immediate reset"
            );
            Check(!driver.car.body.detectCollisions && driver.car.body.isKinematic, "Proxy has no physics");
            return $"{checks} survey and interpolation checks. Three classified routes, missed landing and recovery, proxy reset and damage.";
        }
        finally
        {
            driver.Dispose();
        }
    }

    public static string Local()
    {
        checks = 0;
        var game = Object.FindAnyObjectByType<DustGame>();
        Check(
            game.page == Page.Home && !game.room.Active && !NetworkManager.Singleton.IsListening,
            "Test from offline Home"
        );
        Check(NetworkManager.Singleton.NetworkConfig.TickRate == 20 && RaceWire.TickRate == 20, "20 Hz stream");
        Check(Mathf.Abs(Time.fixedDeltaTime - .01f) < 1e-6f, "Physics step");
        Check(Lineup.Capacity == 4, "Room limit");
        Check(
            Marshal.SizeOf<CarFrame>() <= 64
                && Marshal.SizeOf<Lineup>() < 160
                && Marshal.SizeOf<IncidentSheet>() < 128,
            "Wire sizes"
        );
        var room = new RaceRoom(game);
        Check(room.InviteFrom("192.0.2.18#035790") && room.Invite == "192.0.2.18#035790", "Invite round trip");
        foreach (
            string value in new[]
            {
                null,
                "",
                "..#123456",
                "0.0.0.0#123456",
                "255.255.255.255#012345",
                "1.2.3.4#ABCDE6",
                "192.0.2.18#1234567",
                "127.1#321456",
                "127.0.0.1#1234",
                "1.2.3.4#123456#",
                "http://localhost",
            }
        )
        {
            Check(!room.InviteFrom(value), "Malformed invitation");
        }
        Check(room.Invite == "192.0.2.18#035790", "Bad paste did not clobber good invite");
        var lineup = new Lineup { count = 4 };
        for (int i = 0; i < Career.Fleet; i++)
        {
            var outfit = Career.Fresh().outfits[i];
            outfit.parts = 63;
            var card = DriverCard.From("StAr-9", i, outfit);
            Check(card.Valid && card.Name == "STAR-9" && card.car == i, "Card round trip");
            var seat = card.Seat(card.Name);
            Check(
                seat.trim.parts == 63
                    && seat.trim.paint == outfit.paint
                    && seat.trim.wheel == outfit.wheel
                    && seat.trim.number == outfit.number
                    && seat.trim.pattern == outfit.pattern,
                "Trim"
            );
            lineup[i % 4] = new GridEntry
            {
                owner = (ulong)(i % 4),
                driver = card,
                flags = 1,
            };
        }
        Check(
            lineup.CanLaunch && lineup.Display(0) == "STAR-9-1" && lineup.Display(3) == "STAR-9-4",
            "Identity and readiness"
        );
        lineup.Remove(2);
        Check(lineup.count == 3 && lineup.Slot(3) == 2 && lineup.Slot(2) == -1, "Leave and reindex");
        lineup.ResetReady();
        Check(!lineup.CanLaunch, "Consent after mode changes");
        var invalid = lineup[0].driver;
        invalid.car = 255;
        Check(!invalid.Valid, "Missing vehicle");
        invalid.car = 0;
        invalid.paint = 255;
        Check(!invalid.Valid, "Missing paint");
        invalid.paint = 0;
        invalid.tag = ulong.MaxValue;
        Check(!invalid.Valid, "Untrusted name");
        Check(DriverCard.Encode("<>=") == 0, "Invalid symbols");
        var s = new SiteState();
        s.Add(5, 2);
        s.Add(3, 3);
        Check(s.gone == 7 && s.struckBy == 46, "Overlapping impacts apply only once");
        var frame = new CarFrame { rotation = Quaternion.identity };
        Check(frame.Valid, "Finite sample");
        frame.position.x = float.NaN;
        Check(!frame.Valid, "NaN");
        frame.position = Vector3.zero;
        frame.velocity.y = float.PositiveInfinity;
        Check(!frame.Valid, "Infinity");
        frame.velocity = Vector3.zero;
        frame.rotation = default;
        Check(!frame.Valid, "Degenerate rotation");
        var trail = new CarTrail();
        trail.Add(new CarFrame { time = 1 });
        trail.Add(new CarFrame { time = 2 });
        trail.Add(new CarFrame { time = 1.5f });
        Check(trail.Received == 2 && trail.Latest == 2, "Reordered packet");
        return $"{checks} offline network checks. Car {Marshal.SizeOf<CarFrame>()} bytes. Roster {Marshal.SizeOf<Lineup>()}. Event sheet {Marshal.SizeOf<IncidentSheet>()}.";
    }
}
