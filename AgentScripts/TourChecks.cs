using System;
using System.IO;
using Dustbound;
using UnityEngine;
using static Dustbound.Championship;

public static class TourChecks
{
    static int checks;

    static void Check(bool ok, string what)
    {
        if (!ok)
            throw new InvalidOperationException(what);
        checks++;
    }

    // Edit-mode, self-contained v0.2.0-shaped fixture with no progression ledger.
    public static string Grades()
    {
        float rise = 0,
            bend = 0;
        int n = 0;
        string worst = "";
        // Check the joins as well as the centres of the stunt sites. The air
        // between a take-off and its landing must not be sampled as a road.
        for (int key = 1; key <= 48; key++)
        {
            var j = New(1427 * key);
            for (int r = 0; r < 6; r++)
                foreach (int slot in new[] { 0, 6, 7 })
                {
                    var card = j.Card(r, slot);
                    var p = card.MakeRoute();
                    float old = p.Altitude(-2),
                        dy = 0;
                    for (int s = 0; s <= 2000; s += 2)
                    {
                        float alt = p.Altitude(s);
                        var jump = card.Nearby(s);
                        float slope = (alt - old) * .5f;
                        if (!jump.Active || !jump.Hole(s) && !jump.Hole(s - 2) && !jump.Hole(s - 4))
                        {
                            if (Mathf.Abs(slope - dy) > bend)
                            {
                                bend = Mathf.Abs(slope - dy);
                                worst = $"{p.seed}/{r}/{slot}@{s}";
                            }
                            rise = Mathf.Max(rise, Mathf.Abs(slope));
                            n++;
                        }
                        dy = slope;
                        old = alt;
                    }
                }
        }
        Check(rise < .54f && bend < .37f, $"Slope {rise:F3}, change {bend:F3} {worst}");
        return $"{n} road samples, highest grade {rise:P1}, biggest slope change {bend:F3} at {worst}";
    }

    public static string Ledger()
    {
        checks = 0;
        var file = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var a = Career.Fresh();
            a.journey = null;
            a.selected = 5;
            a.credits = 2543;
            a.garage = 35;
            a.outfits[5].pattern = 3;
            a.outfits[5].parts = a.outfits[5].ownedParts = 3;
            a.options.damage = true;
            a.driven[5] = 998.78;
            a.route.seed = 6187;
            a.route.events = EventDensity.Off;
            a.Complete(a.route, 87.36f, 3, true);
            Array.Resize(ref a.outfits, 6);
            Array.Resize(ref a.driven, 6);
            Check(a.Save(file), "Old save write");
            var c = Career.Load(file);
            Check(
                c.credits == 2543 && c.garage == 35 && c.options.damage,
                "Existing ownership, settings and credits"
            );
            Check(
                c.selected == 5 && c.outfits[5].pattern == 3 && c.outfits[5].parts == 3 && c.driven[5] == 998.78,
                "Garage"
            );
            Check(c.Best(c.route)?.seconds == 87.36f && c.route.seed == 6187, "Existing time");
            Check(c.outfits.Length == 8 && c.driven.Length == 8 && c.journey.Valid(), "Migration");
            var j = c.journey;
            Check(j.Open(0) && j.Available(0, 0) && !j.Available(0, 1) && !j.Available(0, 6), "Start");
            Check(!j.Open(-1) && !j.Open(6) && !j.Discover(2), "Locked");
            for (int r = 0; r < Count; r++)
            {
                Check(j.Open(r) && !j.Open(r + 1), "Region order");
                Check(j.Finish(c, j.Card(r, Boss), out _) == 0, "No skipping");
                Check(!j.Available(r, Secret) && j.Discover(r) && !j.Discover(r), "Reveal once");
                int first = (r & 1) == 0 ? 1 : 2;
                foreach (int n in new[] { 0, first, 3, 7 - first - 1, 6, 7, 3 - first, 3 + first })
                {
                    var card = j.Card(r, n);
                    Check(j.Available(r, n), "Fork " + n);
                    Check(
                        card.seed == j.Card(r, n).seed
                            && Career.CourseKey(card.MakeRoute()) != Career.CourseKey(c.route),
                        "Reproducible route"
                    );
                    int before = c.credits;
                    int pay = j.Finish(c, card, out var reward);
                    Check(c.credits == before + pay && pay >= card.reward && j.Won(r, n), "Economy");
                    Check(
                        j.Finish(c, card, out var duplicate) == card.reward / 4 && duplicate == null,
                        "Single issue"
                    );
                    if (n == first || n == 7 - first - 1)
                        Check(j.Next(r) == (n == first ? 3 : Boss), "Skip the other fork");
                    Check(n < 6 || !String.IsNullOrEmpty(reward), "Prize");
                }
                Check(j.Cleared(r) == 8 && j.Reshuffle(r), "Fresh routes");
                int oldKey = j.Card(r, 0).seed;
                Check(
                    j.Available(r, Secret) && j.Won(r, Boss) && !j.Done(r, Boss) && !j.Reshuffle(r),
                    "Keep discoveries"
                );
                Check(c.Save(file), "Write");
                c = Career.Load(file);
                j = c.journey;
                Check(j.Card(r, 0).seed == oldKey && j.Found(r) && j.Won(r, Boss), "Resume");
            }
            Check(c.garage == 255, "All cars");
            foreach (var o in c.outfits)
                Check(
                    (o.ownedLiveries & 96) == 96 && (o.ownedWheels & 48) == 48 && (o.ownedPaint & 1024) != 0,
                    "All cosmetics"
                );
            Check(c.route.seed == 6187 && c.Best(c.route)?.seconds == 87.36f, "Free play isolated");
            return checks
                + " checks. Six regions, 48 stages, both choices, non-stacking awards, discoveries and legacy save round trips.";
        }
        finally
        {
            foreach (var suffix in new[] { "", ".new", ".bak" })
                if (File.Exists(file + suffix))
                    File.Delete(file + suffix);
        }
    }
}
