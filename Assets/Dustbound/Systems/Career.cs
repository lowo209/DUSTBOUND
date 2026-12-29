using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    [Serializable]
    public sealed class Preferences
    {
        public int quality = 2,
            limit = 120,
            resolution = 0,
            camera,
            screen;
        public float steering = 1,
            deadZone = .12f,
            assist = .75f,
            fov = 56,
            volume = .72f,
            music = .37f,
            effects = .83f;
        public bool mph;
        public bool damage,
            notes = true,
            ghost = true;
        public float chaseDistance = 1,
            cornerLook = .65f;
    }

    [Serializable]
    public sealed class Record
    {
        public string key;
        public float seconds;
        public int medal;
    }

    [Serializable]
    public sealed class Career
    {
        public const int Fleet = 8;
        public Championship journey;
        public int version = 1,
            selected,
            garage = 1,
            credits = 400,
            earned,
            badges,
            stages,
            gold,
            cleanStages;
        public int jumps,
            airPoints;
        public float longestAir,
            farthestAir;
        public float summitBest;
        public int races,
            wins;
        public int bestScore,
            bestDriftScore;

        // The per-step increments are centimetres. Double precision keeps the
        // odometer moving accurately even after thousands of kilometres.
        public double odometer,
            endless;
        public float fastest,
            longest;
        public double[] driven = new double[Fleet],
            regions = new double[5];
        public Outfit[] outfits = new Outfit[Fleet];
        public List<Record> records = new List<Record>();
        public Preferences options = new Preferences();
        public Itinerary route = new Itinerary();
        public static string FileName =>
            Path.Combine(Application.persistentDataPath, Application.isEditor ? "workshop.json" : "career.json");
        public static readonly string[] Titles =
        {
            "Full throttle",
            "Sideways",
            "Clean sheet",
            "Top step",
            "Long way home",
            "Postcards",
        };
        public static readonly string[] Goals =
        {
            "Reach 140 km/h",
            "Hold a drift for 3 seconds",
            "Finish a clean timed stage",
            "Win a gold medal",
            "Drive 25 km in Endless Rally",
            "Drive 1 km in every region",
        };
        public static readonly int[] Reward = { 220, 350, 480, 750, 1200, 900 };

        public bool Own(int id) => (garage & (1 << id)) != 0;

        public bool Done(int n) => (badges & (1 << n)) != 0;

        public int Favourite
        {
            get
            {
                int best = 0;
                for (int i = 1; i < driven.Length; i++)
                    if (driven[i] > driven[best])
                        best = i;
                return best;
            }
        }

        public bool Buy(int cost)
        {
            if (cost < 0 || credits < cost)
                return false;
            credits -= cost;
            return true;
        }

        public void Earn(int amount)
        {
            if (amount > 0)
            {
                credits += amount;
                earned += amount;
            }
        }

        public int CheckGoals()
        {
            int finished = -1;
            for (int i = 0; i < 6; i++)
            {
                if (Done(i))
                    continue;
                bool won = i switch
                {
                    0 => fastest >= 140,
                    1 => longest >= 3,
                    2 => cleanStages > 0,
                    3 => gold > 0,
                    4 => endless >= 25000,
                    _ => regions[0] >= 1000
                        && regions[1] >= 1000
                        && regions[2] >= 1000
                        && regions[3] >= 1000
                        && regions[4] >= 1000,
                };
                if (!won)
                    continue;
                finished = i;
                badges |= 1 << i;
                Earn(Reward[i]);
                if (i == 1 || i == 3 || i == 5)
                    foreach (var v in outfits)
                        v.ownedPaint |=
                            1
                            << (
                                i == 1 ? 8
                                : i == 3 ? 9
                                : 7
                            );
            }
            return finished;
        }

        public static string CourseKey(Itinerary plan)
        {
            string key =
                $"{plan.seed}.{(int)plan.profile}.{(int)plan.start}.{(int)plan.weather}.{(plan.tour ? 1 : 0)}";
            if (plan.card != null)
                return $"tour.{plan.card.region}.{plan.card.node}.{key}";
            // v0.1 courses were run without hazards. Their personal bests and
            // replay filenames remain valid on the original course.
            return plan.events == EventDensity.Off ? key : key + ".e" + (int)plan.events;
        }

        public Record Best(Itinerary plan)
        {
            var key = CourseKey(plan);
            return records.Find(r => r.key == key);
        }

        public bool Complete(Itinerary plan, float time, int medal, bool clean)
        {
            stages++;
            if (medal == 3)
                gold++;
            if (clean)
                cleanStages++;
            var record = Best(plan);
            if (record != null && RallyRun.Hundredths(record.seconds) <= RallyRun.Hundredths(time))
                return false;
            if (record == null)
            {
                record = new Record { key = CourseKey(plan) };
                records.Add(record);
            }
            record.seconds = time;
            record.medal = medal;
            return true;
        }

        public static Career Fresh()
        {
            var c = new Career { journey = Championship.New(Guid.NewGuid().GetHashCode()) };
            int[] paints =  { 0, 3, 2, 1, 3, 2, 1, 2 },
                liveries =  { 1, 1, 2, 3, 1, 4, 3, 4 };
            for (int i = 0; i < Fleet; i++)
                c.outfits[i] = new Outfit
                {
                    paint = paints[i],
                    number = 27 + i * 9,
                    pattern = liveries[i],
                    ownedLiveries = 3 | (1 << liveries[i]),
                    spoiler =
                        i == 1 ? 0
                        : i == 5 ? 2
                        : 1,
                    wheel = i % 2,
                    rim =
                        i == 2 ? 2
                        : i == 5 ? 1
                        : 0,
                };
            return c;
        }

        static bool Valid(Career c)
        {
            if (c != null && c.version == 1 && c.outfits?.Length == 6 && c.driven?.Length == 6)
            {
                // Preserve every original slot. Only the two secret chassis are new.
                var defaults = Fresh();
                Array.Resize(ref c.outfits, Fleet);
                Array.Resize(ref c.driven, Fleet);
                for (int i = 6; i < Fleet; i++)
                    c.outfits[i] = defaults.outfits[i];
                c.garage &= 63;
            }
            if (
                c == null
                || c.version != 1
                || c.outfits?.Length != Fleet
                || c.driven?.Length != Fleet
                || c.regions?.Length != 5
                || c.selected < 0
                || c.selected >= Fleet
                || !c.Own(c.selected)
                || c.options == null
                || c.route == null
                || c.records == null
            )
                return false;
            c.jumps = Max(0, c.jumps);
            c.airPoints = Max(0, c.airPoints);
            if (!(c.longestAir >= 0 && c.longestAir <= 4.51f))
                c.longestAir = 0;
            if (!(c.farthestAir >= 0 && c.farthestAir <= 240))
                c.farthestAir = 0;
            if (!float.IsFinite(c.summitBest) || c.summitBest < 0)
                c.summitBest = 0;
            if (c.journey == null || c.journey.root == 0)
                c.journey = Championship.New(Guid.NewGuid().GetHashCode());
            if (!c.journey.Valid())
                return false;
            foreach (var r in c.records)
                if (
                    r == null
                    || r.key == null
                    || r.medal < 0
                    || r.medal > 3
                    || !float.IsFinite(r.seconds)
                    || r.seconds < 0
                )
                    return false;
            foreach (var v in c.outfits)
                if (
                    v == null
                    || (uint)v.paint >= Outfit.Colours.Length
                    || (uint)v.number > 99
                    || (uint)v.wheel >= Outfit.WheelNames.Length
                    || (uint)v.finish >= Outfit.Finishes.Length
                    || (uint)v.rim >= Outfit.RimNames.Length
                    || (uint)v.flap >= Outfit.Flaps.Length
                    || (uint)v.spoiler >= Outfit.Wings.Length
                    || (uint)v.decal >= Outfit.Decals.Length
                    || (uint)v.pattern >= Outfit.LiveryNames.Length
                    || (uint)v.lift >= Outfit.Heights.Length
                )
                    return false;
            var o = c.options;
            var p = c.route;
            if ((uint)p.events > (uint)EventDensity.Sparse)
                p.events = EventDensity.Standard;
            if (!(o.chaseDistance >= .8f && o.chaseDistance <= 1.301f))
                o.chaseDistance = 1;
            if (
                !(
                    o.volume >= 0
                    && o.volume <= 1
                    && o.effects >= 0
                    && o.effects <= 1
                    && o.music >= 0
                    && o.music <= 1
                    && o.assist >= 0
                    && o.assist <= 1
                )
            )
                return false;
            if (!(o.cornerLook >= 0 && o.cornerLook <= 1))
                o.cornerLook = .65f;
            if (
                (uint)o.quality > 2
                || (uint)o.resolution >= DustGame.Sizes.Length
                || (uint)o.screen > 1
                || (uint)o.camera > 3
                || Array.IndexOf(DustGame.Limits, o.limit) < 0
                || !(o.deadZone >= 0 && o.deadZone <= .4f)
                || !(o.fov >= 44 && o.fov <= 78)
                || !(o.steering >= .4f && o.steering <= 1.8f)
            )
                return false;
            return (uint)p.mode <= 3
                && (uint)p.start <= 4
                && (uint)p.profile <= 2
                && (uint)p.weather <= 5
                && (uint)p.light <= 2
                && (uint)p.seed < 10000000;
        }

        public static Career Load(string file)
        {
            foreach (string path in new[] { file, file + ".bak" })
            {
                try
                {
                    if (!File.Exists(path))
                        continue;
                    var c = JsonUtility.FromJson<Career>(File.ReadAllText(path));
                    if (Valid(c))
                        return c;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Cannot read rally profile: " + e.Message);
                }
            }
            return Fresh();
        }

        public bool Save(string file)
        {
            try
            {
                string tmp = file + ".new";
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(tmp, JsonUtility.ToJson(this, true));
                if (File.Exists(file))
                    File.Replace(tmp, file, file + ".bak");
                else
                    File.Move(tmp, file);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Profile save failed: " + e.Message);
                return false;
            }
        }
    }
}
