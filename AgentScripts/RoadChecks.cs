using System;
using System.Text;
using Dustbound;
using UnityEngine;
using static UnityEngine.Mathf;

public static class RoadChecks
{
    public static string Geometry()
    {
        var sb = new StringBuilder();
        for (int mode = 0; mode < 3; mode++)
        {
            float min = 10,
                maxRise = 0,
                minTurn = 99999,
                minWidth = 9999;
            int faults = 0;
            var road = new Itinerary { profile = (Route)mode };
            for (int seed = 1; seed <= 24; seed++)
            {
                road.seed = seed * 7349;
                for (int s = -192; s < 20000; s += 2)
                {
                    var p = road.Row(s, Vector3.zero);
                    var q = road.Row(s + 2, road.Advance(s));
                    float rise = Abs(q.p.y - p.p.y) * .5f;
                    maxRise = Max(rise, maxRise);
                    minTurn = Min(minTurn, 2 / Max(.0001f, Vector3.Angle(p.fwd, q.fwd) * Deg2Rad));
                    minWidth = Min(minWidth, p.half * 2);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        float step = q.At(i * (q.half + 3.1f)).z - p.At(i * (p.half + 3.1f)).z;
                        min = Min(step, min);
                        if (step <= 0)
                            faults++;
                    }
                }
            }
            sb.AppendLine(
                $"{road.profile}: inverted={faults}, min dz={min:F3}, max slope={maxRise:P1}, min R={minTurn:F2}, width>={minWidth:F2}"
            );
            if (faults > 0)
                throw new Exception(sb.ToString());
        }
        return sb.ToString();
    }

    public static string Stream()
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        if (g == null || !g.InRun || g.plan.mode != Dustbound.EventType.FreeDrive || Abs(g.loc.distance) > 20)
            throw new InvalidOperationException("Run the stream test from a fresh Free Drive start.");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int gaps = 0,
            joints = 0;
        var dump = new StringBuilder();
        int[] misses = new int[5];
        int[] hist = new int[25];
        float maxError = 0;
        long max = 0;
        var road = g.road;
        for (int i = 0; i < 500; i++)
        {
            int s = (i < 250 ? i : 499 - i) * 96;
            var v = road.Get(s);
            long start = sw.ElapsedTicks;
            road.Stream(s, v.p, 2);
            max = Math.Max(max, sw.ElapsedTicks - start);
            Physics.SyncTransforms();
            for (int a = -2; a <= 2; a++)
            {
                var j = road.Get(s + a * 2);
                for (int x = -6; x <= 6; x++)
                {
                    var t = j.At(x);
                    if (!Physics.Raycast(t + Vector3.up * 3, Vector3.down, out var hit, 6f, 1 << 8))
                    {
                        gaps++;
                        misses[a + 2]++;
                        hist[s / 960]++;
                        if (gaps % 65 == 1)
                            dump.AppendLine(
                                $"miss {s} {a} {x} {t}, first={road.First}, origin={road.Get(road.First * 96).p}"
                            );
                    }
                    else if (Abs(x) < j.half)
                    {
                        if (Abs(t.y - hit.point.y) > maxError && Abs(t.y - hit.point.y) > .2f)
                            dump.AppendLine(
                                "bad y on " + hit.collider.name + " at " + s + " " + t + " " + hit.point
                            );
                        maxError = Max(maxError, Abs(t.y - hit.point.y));
                    }
                    joints++;
                }
            }
        }
        g.ResetAt(0);
        if (gaps != 0 || maxError > .05f || road.Count != 15)
            throw new Exception(
                $"Road continuity: {gaps} missed, {maxError:F3}m error, {road.Count} sectors. " + dump
            );
        return dump.ToString()
            + string.Join(" ", hist)
            + "|"
            + string.Join(" ", misses)
            + "|"
            + $"{joints} wheel probes, {gaps} missed, peak height error {maxError:F3}m, {road.Count} sectors, shifts={road.shifts}, {sw.ElapsedMilliseconds}ms total, worst stream {max * 1000d / System.Diagnostics.Stopwatch.Frequency:F2}ms";
    }
}
