using System;
using Dustbound;
using UnityEngine;
using EventType = Dustbound.EventType;

// Play mode. Controlled poses test the scoring boundaries. StageChecks and
// GridChecks separately exercise takeoffs and landings with the actual solver.
public static class AirChecks
{
    static int checks;

    static void Check(bool state, string text)
    {
        if (!state)
            throw new InvalidOperationException(text);
        checks++;
    }

    public static string Flights()
    {
        checks = 0;
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        Check(g != null && g.page == Page.Home && !g.InRun, "Run from Home");
        var root = new GameObject("Air score checks");
        try
        {
            var car = root.AddComponent<RallyCar>();
            car.Prepare(g.handling, 0, g.road);
            var body = car.body;
            body.interpolation = RigidbodyInterpolation.None;
            var career = Career.Fresh();
            RallyRun run = null;
            void Begin(EventType mode = EventType.FreeDrive)
            {
                run = new RallyRun(career, new Itinerary { mode = mode }, 0);
            }

            void Flight(
                int length = 100,
                float v = 24,
                int approach = 34,
                int landing = 35,
                int tyres = 4,
                float slope = 0,
                int fault = 0,
                float start = 120,
                float dt = .01f
            )
            {
                float duration = dt * length;
                for (int i = -approach; i < length + landing; i++)
                {
                    bool up = i >= 0 && i < length;
                    bool down = i >= length;
                    float t = i * dt;
                    float station = start + v * t;
                    float h = t * slope + (up && fault != 9 ? 4.905f * t * (duration - t) : 0);
                    var loc = new Location
                    {
                        distance = station,
                        half = 5,
                        p = new Vector3(0, t * slope, station),
                    };
                    if (fault == 1 && down)
                        loc.offset = 6;
                    if (fault == 2)
                        loc.distance = start - v * t;
                    if (fault == 3 && i == length + 7)
                        run.Impact(4);
                    if (fault == 4 && i == length / 2)
                        run.Recover();
                    if (fault == 5 && i == length - 1)
                        run.air.Reset();
                    if (fault == 6 && down)
                        loc.distance += 125;
                    if (fault == 10 && up)
                        loc.offset = 15;
                    car.speed = Mathf.Abs(v);
                    car.forward = v;
                    car.planted =
                        up ? 0
                        : down ? tyres
                        : 4;
                    car.angle = fault == 7 && down ? 79 : 0;
                    body.position = new Vector3(loc.offset, h, station);
                    if (fault == 11 && up && i > length / 2)
                        body.position -= Vector3.forward * 2048;
                    body.rotation = fault == 8 && up ? Quaternion.Euler(0, 0, 180) : Quaternion.identity;
                    body.linearVelocity = new Vector3(0, slope + (up ? 4.905f * (duration - 2 * t) : 0), v);
                    run.Tick(dt, car, loc, g.road);
                }
            }

            Begin();
            Flight(landing: 0);
            Check(run.air.Flying && run.air.Count == 0 && run.Total == 0, "Paid before landing");
            run.air.Cancel();
            Flight(landing: 12);
            Check(run.air.Settling && run.Total == 0 && career.jumps == 0, "Paid on the first contact");
            Begin();
            Flight(length: 34);
            Check(run.Total == 0, "Road bob");
            Flight(length: 35, v: 12);
            Check(run.Total == 0, "Short distance");
            Begin();
            Flight(approach: 0);
            Check(run.Total == 0, "Spawned in mid-air");
            Flight(tyres: 2, landing: 110);
            Check(run.Total == 0, "Two wheel landing");
            Flight(length: 465);
            Check(run.Total == 0, "Cliff fall");
            Flight(v: -12);
            Check(run.Total == 0, "Reverse");
            for (int i = 1; i <= 10; i++)
            {
                Begin();
                Flight(fault: i);
                Check(
                    run.Total == 0 && run.air.Count == 0 && career.jumps == 0,
                    "Invalid landing scored, fault " + i
                );
            }

            Begin();
            Flight(length: 35);
            Check(run.air.Count == 1 && run.Total == 41, "35 hundredths boundary");
            Begin();
            Flight(slope: -5);
            Check(run.Total == 118 && run.air.Receipt > 0, "Descending approach");
            Flight(slope: -5);
            Check(run.Total == 118 && run.air.Count == 1, "Duplicate jump");
            run.Recover();
            Flight(start: 240, slope: 6);
            Check(run.Total == 236 && run.air.Count == 2, "Climbing off the following crest");
            Begin();
            Flight(length: 50, dt: .02f);
            Check(run.Total == 118, "50 Hz");
            Begin();
            Flight(length: 200, dt: .005f, approach: 50, landing: 62);
            Check(run.Total == 118, "200 Hz");
            Begin();
            Flight(fault: 11);
            Check(run.Total == 118 && Mathf.Abs(run.air.LastSpan - 24) < .001f, "Origin shift");
            Begin(EventType.TimeAttack);
            Flight();
            Check(run.Total == 118 && RallyRun.Hundredths(run.seconds) == 169, "Changed time");
            Begin(EventType.DriftChallenge);
            Flight();
            Check(run.Total == 118 && run.style == 0, "Drift challenge");
            Begin(EventType.EndlessRally);
            Flight(length: 200, v: 36);
            Check(run.air.Points == 254 && run.Total == Mathf.RoundToInt(run.points) + 254, "Endless");
            Check(
                career.jumps == 9
                    && career.airPoints == 41 + 7 * 118 + 254
                    && career.longestAir == 2
                    && Mathf.Abs(career.farthestAir - 72) < .001f,
                "Driver log"
            );
            string copy = JsonUtility.ToJson(career);
            var loaded = JsonUtility.FromJson<Career>(copy);
            Check(
                loaded.jumps == 9
                    && loaded.airPoints == career.airPoints
                    && loaded.farthestAir == career.farthestAir,
                "Save fields"
            );
            return $"{checks} passed. {career.jumps} valid landings, {career.airPoints} points. 1s over 24m = 118 points at 50/100/200 Hz.";
        }
        finally
        {
            root.SetActive(false);
            UnityEngine.Object.Destroy(root);
        }
    }
}
