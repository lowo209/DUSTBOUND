using System;
using System.Text;
using Dustbound;
using UnityEngine;
using EventType = Dustbound.EventType;

public static class EncounterChecks
{
    static void Check(bool ok, string reason)
    {
        if (!ok)
            throw new InvalidOperationException(reason);
    }

    public static string Surfaces()
    {
        var baseline = new Rubber("Dry", 1, 1, 1, .1f, 1, .2f, 1);
        int checks = 0;
        var log = new StringBuilder();
        foreach (Incident kind in Enum.GetValues(typeof(Incident)))
        {
            foreach (int side in new[] { 1, -1 })
            {
                var e = new Encounter(kind, 224, side);
                var other = new Encounter(kind, 224, -side);
                var tyre = baseline;
                float mix = e.Coverage(224, side),
                    clean = e.Coverage(224, -side);
                if (kind == Incident.None)
                {
                    Check(mix == 0 && clean == 0 && e.Wind(224) == 0, "Effects outside site");
                    continue;
                }
                Check(
                    mix == 1 && clean >= 0 && clean <= (kind == Incident.Gust ? 1 : .25f),
                    "Inaccessible line " + kind
                );
                Check(
                    e.Coverage(224 - e.Radius, side) == 0 && e.Coverage(224 + e.Radius, side) == 0,
                    "Patch edges"
                );
                e.Tyre(ref tyre, mix);
                Check(
                    tyre.lateral > 0
                        && tyre.lateral <= 1
                        && tyre.braking == tyre.lateral
                        && tyre.cornering >= tyre.lateral,
                    "Grip range"
                );
                if (kind != Incident.Gust)
                    Check(tyre.lateral < 1, "Missing surface effect " + kind);
                if (kind == Incident.Ice)
                    Check(tyre.braking <= .5f, "Ice grip");
                if (kind == Incident.Ford || kind == Incident.Sand)
                    Check(tyre.drag > 2, "No extra drag " + kind);
                if (kind == Incident.Gust || kind == Incident.Whirlwind || kind == Incident.Squall)
                    Check(Mathf.Abs(e.Wind(218)) > 1 && e.Wind(218) == -other.Wind(218), "Wrong wind direction");
                for (int i = -60; i <= 60; i++)
                {
                    float d = 224 + i * .5f;
                    var patch = baseline;
                    float m = e.Coverage(d, .2f * side);
                    Check(m == other.Coverage(d, -.2f * side) && m >= 0 && m <= 1, "Asymmetric patch");
                    e.Tyre(ref patch, m);
                    Check(
                        patch.lateral >= tyre.lateral
                            && patch.longitudinal <= 1
                            && patch.drag >= baseline.drag
                            && patch.roughness >= 0,
                        "Blended tyre"
                    );
                    if (Math.Abs(i * .5f) >= e.Radius)
                        Check(e.Wind(d) == 0 && m == 0 && patch.Equals(baseline), "Effect beyond edge");
                    checks++;
                }
                if (side > 0)
                    log.AppendLine(kind + " grip=" + tyre.lateral + " drag=" + tyre.drag + " clean mix=" + clean);
            }
        }
        log.Append(checks + " tyre samples on mirrored sites");
        return log.ToString();
    }

    public static string Distribution()
    {
        int tests = 0,
            events = 0,
            majors = 0,
            minimum = int.MaxValue,
            noStart = 0;
        var counts = new int[11];
        var result = new StringBuilder();
        var route = new Itinerary();
        foreach (
            var density in new[]
            {
                EventDensity.Sparse,
                EventDensity.Standard,
                EventDensity.Frequent,
                EventDensity.Off,
            }
        )
        {
            route.events = density;
            int old = events;
            for (int seed = 0; seed < 32; seed++)
            for (int profile = 0; profile < 3; profile++)
            for (int area = 0; area < 5; area++)
            {
                route.seed =
                    seed == 0 ? 4317
                    : seed == 1 ? 9999999
                    : seed * 7853;
                route.profile = (Route)profile;
                route.start = (Biome)area;
                route.tour = (seed & 1) == 0;
                route.mode = EventType.FreeDrive;
                int last = -1000,
                    first = 9999;
                for (int tile = -2; tile < 106; tile++)
                {
                    tests++;
                    var e = Encounter.Plan(route, tile);
                    if (!e.Active)
                        continue;
                    Check(density != EventDensity.Off, "Disabled incursions");
                    Check(
                        !route.Crossing(tile) && e.at - e.Radius >= 196 && e.at / 96 == tile,
                        "Invalid placement"
                    );
                    Check(e.at % 96 > e.Radius && 96 - e.at % 96 > e.Radius, "Event crosses sector");
                    Check(Math.Abs((e.at + 250) % 500 - 250) >= 52, "Gate conflict");
                    Check(e.at - last >= 250, "Warning overlap");
                    minimum = Math.Min(minimum, e.at - last);
                    first = Math.Min(first, e.at);
                    last = e.at;
                    var r = Encounter.Plan(route, tile);
                    Check(e.at == r.at && e.kind == r.kind && e.side == r.side, "Changed on second visit");
                    Check(((int)e.kind - 1) / 2 == (int)route.Region(e.at), "Wrong biome");
                    Check(
                        e.Coverage(e.at, e.side * .75f) > .99f && e.Envelope(e.at + e.Radius + 1) == 0,
                        "Invalid envelope"
                    );
                    counts[(int)e.kind]++;
                    if (e.Major)
                        majors++;
                    events++;
                    route.relaxed = true;
                    var gentle = Encounter.Plan(route, tile);
                    Check(!gentle.Major && gentle.at == e.at, "Major event or changed site in relaxed mode");
                    route.relaxed = false;
                }
                if (first >= 1000 && density != EventDensity.Off)
                    noStart++;
            }
            result.AppendLine(density + " " + (events - old) + " events in 480 routes of 10.176 km");
        }
        for (int i = 1; i < counts.Length; i++)
        {
            Check(counts[i] > 0, "Missing " + (Incident)i);
            result.AppendLine((Incident)i + " " + counts[i]);
        }
        result.AppendLine(
            "tested="
                + tests
                + " events="
                + events
                + " major="
                + majors
                + " minimum="
                + minimum
                + "m late first="
                + noStart
        );
        return result.ToString();
    }

    public static string Examples()
    {
        var route = new Itinerary { tour = false };
        var output = new StringBuilder();
        for (int k = 0; k < 2; k++)
        {
            int found = 0;
            for (int seed = 4317; seed < 4500 && found < 4; seed++)
            {
                route.seed = seed;
                for (int i = 2; i <= 5; i++)
                {
                    var e = Encounter.Plan(route, i);
                    if (e.Active && e.Major == (k == 1))
                    {
                        output.AppendLine(seed + " " + e.kind + " at " + e.at + " side " + e.side);
                        found++;
                    }
                }
            }
        }
        return output.ToString();
    }
}
