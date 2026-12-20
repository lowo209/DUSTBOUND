using System;
using System.Text;
using Dustbound;
using Unity.Profiling;
using UnityEngine;
using EventType = Dustbound.EventType;

// Exercise just the same UI code that LateUpdate calls. The render pipeline,
// layout pass and engine loop are outside this isolated sample.
public static class HudChecks
{
    const int Frames = 600;

    public static string Clock()
    {
        // Exercise every centisecond displayed during a three-minute stage,
        // then sample long runs and the transition to triple digit minutes.
        int count = 0;
        void Verify(int n)
        {
            string expected = $"{n / 6000:00}:{n / 100 % 60:00}.{n % 100:00}";
            string actual = RallyRun.Clock(n / 100f);
            if (actual != expected)
                throw new Exception($"Clock at tick {n}: {actual}, expected {expected}");
            count++;
        }
        for (int n = 0; n <= 18000; n++)
            Verify(n);
        foreach (int centre in new[] { 360000, 594000, 600000, 720000 })
            for (int n = centre - 1; n <= centre + 1; n++)
                Verify(n);
        return $"{count} matched, through {RallyRun.Clock(7200.01f)}.";
    }

    // Run in a stationary boss stage, or at a paused point within an AI race
    // (timeScale 0, page Race). Sample the distance and clock changing at 120 Hz.
    public static string LiveCalls()
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        if (!g || g.page != Page.Race || (!g.OnTour && g.race == null))
            throw new InvalidOperationException("Run during a career stage or offline heat.");
        var race = g.race;
        var run = g.run;
        float clock = run.seconds,
            speed = g.car.speed,
            seconds = race?.seconds ?? 0;
        var old = g.loc;
        var at = race == null ? old : race.me.loc;
        var ready = run.ready;
        var setter =
            (Action<Location>)
                typeof(DustGame).GetProperty("loc").GetSetMethod(true).CreateDelegate(typeof(Action<Location>), g);
        var report = new StringBuilder();
        void Draw(int frame, bool moving)
        {
            var current = at;
            if (moving)
            {
                current.distance += frame / 4f;
                g.car.speed = 29f + frame * .006f;
                run.seconds = 39 + frame / 120f;
                if (race != null)
                    race.seconds = run.seconds;
            }
            if (race != null)
                race.me.loc = current;
            setter(current);
            g.menus.Draw();
        }
        try
        {
            run.ready = false;
            for (int i = 0; i < 20; i++)
                Draw(0, false);
            for (int pass = 0; pass < 3; pass++)
            {
                using var counter = ProfilerRecorder.StartNew(
                    ProfilerCategory.Internal,
                    "GC.Alloc",
                    60000,
                    ProfilerRecorderOptions.CollectOnlyOnCurrentThread
                );
                if (!counter.Valid)
                    throw new Exception("GC.Alloc unavailable");
                for (int i = 0; i < Frames; i++)
                    Draw(i, pass > 0);
                counter.Stop();
                if (counter.Count >= counter.Capacity)
                    throw new Exception("Too many samples");
                report.AppendLine(
                    $"{(race == null ? "Career" : "Summit")} {(pass == 0 ? "held" : pass == 1 ? "new numbers" : "repeat")}: {counter.Count} managed allocations in {Frames} draws"
                );
            }
            return report.ToString();
        }
        finally
        {
            if (race != null)
            {
                race.me.loc = at;
                race.seconds = seconds;
            }
            setter(old);
            run.ready = ready;
            run.seconds = clock;
            g.car.speed = speed;
            g.menus.Draw();
        }
    }

    public static string Allocations()
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        if (g == null || !g.InRun || g.page != Page.Race || g.run.seconds > .01f || !g.run.ready)
            throw new InvalidOperationException("Run from Time Attack before accelerating in Play mode.");

        var mode = g.plan.mode;
        var run = g.run;
        float speed = g.car.speed,
            rpm = g.car.rpm,
            elapsed = run.seconds;
        int gear = g.car.gear;
        bool ready = run.ready;
        var output = new StringBuilder();
        try
        {
            void Draw(int frame, bool moving)
            {
                if (moving)
                {
                    run.seconds = 8f + frame / 120f;
                    g.car.speed = 16f + frame * .012f;
                    g.car.rpm = 3200 + frame * 2.4f;
                    g.car.gear = 3;
                }
                g.menus.Draw();
            }
            void Measure(EventType next, bool moving)
            {
                g.plan.mode = next;
                run.ready = !moving;
                for (int i = 0; i < 10; i++)
                    Draw(i, moving);
                using var counter = ProfilerRecorder.StartNew(
                    ProfilerCategory.Internal,
                    "GC.Alloc",
                    60000,
                    ProfilerRecorderOptions.CollectOnlyOnCurrentThread
                );
                if (!counter.Valid)
                    throw new Exception("GC.Alloc unavailable in this Editor");
                for (int i = 0; i < Frames; i++)
                    Draw(i, moving);
                counter.Stop();
                if (counter.Count >= counter.Capacity)
                    throw new Exception("Too many samples");
                output.AppendLine(
                    $"{next} {(moving ? "changing" : "held")}: {counter.Count} managed allocations across {Frames} draws"
                );
            }
            Measure(EventType.TimeAttack, false);
            Measure(EventType.FreeDrive, true);
            Measure(EventType.EndlessRally, true);
            Measure(EventType.TimeAttack, true);
            Measure(EventType.DriftChallenge, true);
            return output.ToString();
        }
        finally
        {
            g.plan.mode = mode;
            g.car.speed = speed;
            g.car.rpm = rpm;
            g.car.gear = gear;
            run.seconds = elapsed;
            run.ready = ready;
            g.menus.Draw();
        }
    }
}
