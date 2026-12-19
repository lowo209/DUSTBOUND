using System;
using System.Text;
using Dustbound;
using UnityEngine;
using static UnityEngine.Mathf;

// Play Mode at Home, no profile edits. Probe the actual collider at both
// edges and the centre, then launch from rest on the final approach.
public static class PassChecks
{
    static string WithPass(Func<DustGame, RaceTrack, CourseArt, string> test)
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        if (!g || g.InRun || g.page != Page.Home)
            throw new Exception("Test at Home");
        var mode = Physics.simulationMode;
        CourseArt art = null;
        try
        {
            Physics.simulationMode = SimulationMode.Script;
            g.road.Hide(true);
            var track = new SummitDivide();
            art = new CourseArt(track, g.lightRig);
            return test(g, track, art);
        }
        finally
        {
            art?.Release();
            Physics.simulationMode = mode;
            g.road.Hide(false);
            Physics.SyncTransforms();
        }
    }

    public static string Events() =>
        WithPass(
            (g, track, art) =>
            {
                var text = new StringBuilder();
                var rider = new GameObject("Contact").AddComponent<RallyCar>();
                rider.Prepare(g.handling, 0, track);
                try
                {
                    for (int m = 0; m < 3; m++)
                    {
                        var mode = (RaceMode)m;
                        var events = new RaceEvents(art, g.lightRig, mode);
                        int slides = 0,
                            broken = 0,
                            count = 0;
                        foreach (var site in events.sites)
                        {
                            var r = site.props;
                            if (r.Count > 64)
                                throw new Exception("Prop mask exceeded");
                            if (site.rocks > 0)
                            {
                                slides++;
                                site.Advance(g, 1, site.at - 210, 0, true);
                                if (site.start >= 0)
                                    throw new Exception("Start too soon");
                                site.Advance(g, 2, site.at - 199, 0, false);
                                if (site.start >= 0)
                                    throw new Exception("Client started an event");
                                site.Advance(g, 2, site.at - 199, 0, true);
                                site.Advance(g, 3, site.at - 171, 0, true);
                                float halfway = r.Progress;
                                site.Advance(g, 2, site.at - 205, 0, true);
                                if (r.Progress != halfway || halfway < .3f || halfway > .7f)
                                    throw new Exception("Not monotone");
                                site.Advance(g, 5, site.at - 145, 0, true);
                                if (r.Progress != 1)
                                    throw new Exception("Did not settle");
                            }
                            for (int i = 0; i < r.Count; i++)
                            {
                                var item = r.Get(i);
                                var loc = track.Locate(item.centre, out _);
                                if (site.side != 0 && loc.offset * site.side - item.half.x < -.6f)
                                    throw new Exception($"Unsafe {site.at} {i}");
                                count++;
                            }
                            var first = r.Get(0);
                            var pos = first.centre;
                            rider.Place(pos - Vector3.up * first.half.y, first.facing);
                            rider.body.linearVelocity = first.facing * Vector3.forward * 24;
                            rider.speed = 24;
                            r.Interact(g, Vector3.zero, rider, .01f, false);
                            if (r.Broken < 1 || (r.Removed & 1UL) != 1)
                                throw new Exception("No impact " + site.at);
                            ulong bits = r.Removed;
                            int hits = r.Broken;
                            r.Restore();
                            r.RemoveShared(bits);
                            r.RemoveShared(bits);
                            if (r.Broken != hits || !r.Get(0).gone)
                                throw new Exception("Bad restore");
                            broken += hits;
                        }
                        text.AppendLine($"{mode} {slides} slides, {count} props, {broken} removals restored");
                        events.Release();
                    }
                }
                finally
                {
                    rider.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(rider.gameObject);
                }
                return text.ToString();
            }
        );

    public static string Survey() =>
        WithPass(
            (g, track, art) =>
            {
                var text = new StringBuilder();
                int reads = 0,
                    holes = 0,
                    barriers = 0;
                float range = 0,
                    worst = 0,
                    width = 100;
                int outside = 0;
                for (int i = 0; i < 3; i++)
                {
                    var lane = (Fork)i;
                    for (int s = -42; s <= track.finish + 28; s++)
                    {
                        var a = track.Row(s, lane);
                        width = Min(width, a.half * 2);
                        for (int n = -1; n <= 1; n++)
                        {
                            float d = n * (a.half - .78f);
                            var p = track.Point(s, lane, d);
                            var where = track.Locate(p, out var route);
                            if (s > track.divide + 3 && s < track.merge - 3 && route != lane)
                            {
                                if (outside++ < 3)
                                    text.AppendLine($"wrong branch {s}/{d:F1} {lane}->{route}");
                            }
                            if (s == track.merge || s == track.divide)
                                continue;
                            float error = Max(Abs(where.distance - s), Abs(where.offset - d));
                            if (error > range)
                                range = error;
                            bool gap = lane == Fork.Jump && s > track.jump.at && s < track.jump.Far;
                            if (s == track.jump.at || s == track.jump.Far)
                                continue;
                            bool hit = Physics.Raycast(
                                p + Vector3.up * 3,
                                Vector3.down,
                                out var contact,
                                7,
                                1 << 8
                            );
                            if (hit == gap)
                                throw new Exception($"Road contact {hit} {lane} at {s} edge {n}");
                            if (gap)
                                holes++;
                            else
                            {
                                worst = Max(worst, Abs(p.y - contact.point.y));
                                reads++;
                            }
                        }
                        if (
                            s % 8 == 0
                            && (
                                s < track.divide - 25
                                || s > track.merge + 25
                                || (s > track.divide + 40 && s < track.merge - 40)
                            )
                            && (lane != Fork.Jump || Abs(track.jump.at - s) > 64)
                        )
                        {
                            for (int side = -1; side <= 1; side += 2)
                            {
                                Vector3 dir = (a.side - a.camber * Vector3.up) * side;
                                if (!Physics.Raycast(a.p + Vector3.up * .63f, dir, a.half + 2.35f, 1 << 9))
                                    throw new Exception($"Rail {s} {lane} {side}");
                                barriers++;
                            }
                        }
                    }
                }
                if (range > .32f || worst > .152f || outside != 0)
                    text.Append("CHECK ");
                return text.Append(
                        $"Floor={reads}, void={holes}, barriers={barriers}, error={range:F3}m, height={worst:F3}m, width >= {width:F1}m"
                    )
                    .ToString();
            }
        );

    public static string Drive() =>
        WithPass(
            (g, track, art) =>
            {
                var text = new StringBuilder();
                for (int i = 0; i < 3; i++)
                {
                    var line = (Fork)i;
                    var car = new GameObject("Road test").AddComponent<RallyCar>();
                    try
                    {
                        car.Prepare(g.handling, 0, track);
                        car.body.interpolation = RigidbodyInterpolation.None;
                        car.damageOn = true;
                        car.Place(track.Point(-8, line), track.Facing(-8, line));
                        Physics.SyncTransforms();
                        float error = 0,
                            air = 0,
                            time = 0,
                            launch = 0;
                        int hits = 0,
                            apex = 0;
                        car.Hit += _ => hits++;
                        for (int n = 0; n < 15000; n++)
                        {
                            var loc = track.Locate(car.body.position, out var fork);
                            float s = loc.distance,
                                v = car.speed;
                            if (s > track.divide + 4 && s < track.merge - 4 && fork != line)
                                throw new Exception($"Off route {line}/{fork} @ {s}");
                            if (s >= track.finish)
                            {
                                time = n * .01f;
                                break;
                            }
                            float ahead = Clamp(4 + v * .63f, 5, 24);
                            var target = track.Guide(s + ahead, line) - car.body.position;
                            float d = Abs(
                                Vector3.Dot(track.Guide(s, line) - car.body.position, track.Row((int)s, line).side)
                            );
                            if (d > error)
                            {
                                error = d;
                                apex = (int)s;
                            }
                            target.y = 0;
                            var aim = Vector3.Slerp(
                                car.transform.forward,
                                Vector3.ProjectOnPlane(car.body.linearVelocity, Vector3.up).normalized,
                                InverseLerp(6, 15, v) * .62f
                            );
                            float angle = Clamp(Vector3.SignedAngle(aim, target, Vector3.up), -88, 88);
                            float steer = Atan2(2 * car.spec.wheelbase * Sin(angle * Deg2Rad), ahead) * Rad2Deg;
                            float limit = Max(4.5f, car.spec.steer / (1 + .0078f * v * v));
                            steer = Clamp(steer * 1.14f / limit - car.body.angularVelocity.y * .11f, -1, 1);
                            float desired = 36;
                            for (int j = 0; j <= 96; j += 8)
                            {
                                float bend = (
                                    track.Row((int)s + j, line).fwd - track.Row((int)s + j + 16, line).fwd
                                ).magnitude;
                                float accel = track.Material(s + j, line) == Surface.Gravel ? 6.4f : 7.6f;
                                desired = Min(desired, Sqrt(16 * accel / Max(.006f, bend) + Max(j - 5, 0) * 12));
                            }
                            if (s < track.jump.at)
                                launch = v * 3.6f;
                            air = Max(air, car.airborne);
                            car.Step(
                                new DriveInput(
                                    steer,
                                    Clamp01(.17f + (desired - v) * .68f),
                                    Clamp01((v - desired - 1) * .39f)
                                ),
                                .01f
                            );
                            Physics.Simulate(.01f);
                        }
                        text.AppendLine(
                            $"{line}: {time:F2}s, {hits} impacts, peak error {error:F2} m at {apex}, air {air:F2}s, lip {launch:F1} km/h"
                        );
                    }
                    finally
                    {
                        car.gameObject.SetActive(false);
                        UnityEngine.Object.Destroy(car.gameObject);
                    }
                }
                return text.ToString();
            }
        );

    public static string Jump() =>
        WithPass(
            (g, track, art) =>
            {
                var text = new StringBuilder();
                for (int i = 0; i < 8; i++)
                {
                    var r = new GameObject("Stunt test").AddComponent<RallyCar>();
                    try
                    {
                        r.Prepare(g.handling, i, track);
                        r.body.interpolation = RigidbodyInterpolation.None;
                        r.damageOn = true;
                        var j = track.jump;
                        for (int k = 0; k < 2; k++)
                        {
                            int s = k == 0 ? j.Reset : 1088;
                            r.Place(track.Point(s, Fork.Jump), track.Facing(s, Fork.Jump));
                            Physics.SyncTransforms();
                            float speed = 0,
                                highest = 0,
                                air = 0,
                                minClearance = 100;
                            bool landed = false;
                            var loc = default(Location);
                            for (int n = 0; n < 1600; n++)
                            {
                                loc = track.Locate(r.body.position, out var line);
                                if (loc.distance < j.at)
                                    speed = r.speed * 3.6f;
                                if (loc.distance >= j.at && loc.distance <= j.Far)
                                {
                                    highest = Max(highest, r.body.position.y - loc.p.y);
                                    if (loc.distance >= j.Far - 2)
                                        minClearance = Min(minClearance, r.body.position.y - loc.p.y);
                                }
                                air = Max(air, r.airborne);
                                if (loc.distance > j.Far && air > .35f && r.planted >= 2)
                                {
                                    landed = loc.OnRoad && r.body.position.y > loc.p.y - .5f;
                                    break;
                                }
                                float v = (j.target + 4) * .27778f - r.speed;
                                r.Step(
                                    new DriveInput(
                                        0,
                                        k < 1 ? 1 : Clamp01(.34f + v * .74f),
                                        k < 1 ? 0 : Clamp01(-v * .38f)
                                    ),
                                    .01f
                                );
                                Physics.Simulate(.01f);
                            }
                            if (!landed)
                                throw new Exception($"Miss {i} {speed:F1} {air:F1} at {loc.distance:F1}");
                            text.AppendLine(
                                $"{i} {speed:F1} km/h air {air:F2}s height +{highest:F1}m over lip {minClearance:F2}m touchdown {loc.distance - j.at:F1}m"
                            );
                        }
                    }
                    finally
                    {
                        r.gameObject.SetActive(false);
                        UnityEngine.Object.Destroy(r.gameObject);
                    }
                }
                return text.ToString();
            }
        );
}
