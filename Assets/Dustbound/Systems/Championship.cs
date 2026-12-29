using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One small ledger per driver. Re-dealing a region changes only its current
    // routes. First-clear awards, discoveries, and the next region are permanent.
    [Serializable]
    public sealed class Championship
    {
        public const int Count = 6,
            Boss = 6,
            Secret = 7;
        public int root,
            current,
            secrets;
        public int[] tours = new int[Count],
            wins = new int[Count],
            sheet = new int[Count];

        public static readonly string[] Regions =
        {
            "Sunfields",
            "Cedar Valley",
            "Copper Sands",
            "High Pass",
            "Frostline",
            "The Traverse",
        };
        public static readonly Biome[] Landscapes =
        {
            Biome.Meadow,
            Biome.Forest,
            Biome.Desert,
            Biome.Alpine,
            Biome.Snow,
            Biome.Meadow,
        };
        public static readonly string[] BossNames =
        {
            "Midnight Express",
            "Redwood Ravine",
            "Copper Canyon",
            "Broken Viaduct",
            "Nordic Flight",
            "Triple Crown",
        };
        public static readonly string[] Secrets =
        {
            "Airstrip 09",
            "Sawyers' Cut",
            "Dry Lake",
            "Signal Station",
            "Blue Ice",
            "The Last Post",
        };
        public static readonly string[] BossPrizes =
        {
            "Riva S",
            "Vanta 4",
            "Tempest T",
            "Mesa X",
            "Ion RS",
            "Champion gold",
        };
        public static readonly string[] SecretPrizes =
        {
            "Airmail livery",
            "Forge wheels",
            "Kestrel R",
            "Aurora livery",
            "Lynx 4",
            "Comet wheels",
        };
        public static readonly string[] Captions =
        {
            "Follow the hedges to the freight line.",
            "Find a way through the old logging country.",
            "Climb out of the basin before the light fades.",
            "Run the cliff road above the reservoirs.",
            "Keep a straight line over the frozen ridges.",
            "Five regions. One final crossing.",
        };
        static readonly string[,] Names =
        {
            { "Hay Run", "Orchard Lane", "Silo Slalom", "Harvest Line", "North Fields", "The Switchyard" },
            { "First Light", "Pine Trail", "Creek Bend", "Cedar Falls", "Lookout Road", "Ridge Runner" },
            { "Dry River", "Sand Flats", "Quarry Run", "Dust Bowl", "Painted Hills", "Sidewinder" },
            { "Lower Pass", "Lake Road", "Wind Gap", "Highline", "Cable Car Road", "The Needle" },
            { "Snow Line", "White River", "Cold Front", "Ice Shelf", "Glacier Way", "Avalanche Run" },
            { "Grand Départ", "Golden Hour", "High Country", "Northbound", "Cold Summit", "Final Approach" },
        };

        public static Championship New(int seed)
        {
            return new Championship { root = seed == 0 ? 1 : seed };
        }

        public bool Valid() =>
            root != 0
            && tours?.Length == Count
            && sheet?.Length == Count
            && wins?.Length == Count
            && Open(current);

        public bool Open(int region) => (uint)region < Count && (region == 0 || Won(region - 1, Boss));

        public bool Found(int region) => (secrets & (1 << region)) != 0;

        public bool Won(int r, int n) => (wins[r] & (1 << n)) != 0;

        public bool Done(int r, int n) => (sheet[r] & (1 << n)) != 0;

        public int Cleared(int r)
        {
            int n = 0;
            for (int i = 0; i < 8; i++)
                if (Won(r, i))
                    n++;
            return n;
        }

        public bool Available(int r, int node)
        {
            if (!Open(r))
                return false;
            return node switch
            {
                0 => true,
                1 or 2 => Done(r, 0),
                3 => Done(r, 1) || Done(r, 2),
                4 or 5 => Done(r, 3),
                Boss => Done(r, 4) || Done(r, 5),
                Secret => Found(r),
                _ => false,
            };
        }

        public int Next(int r)
        {
            // The other fork stays optional, whichever branch was taken.
            if (!Done(r, 0))
                return 0;
            if (!Available(r, 3))
                return 1;
            if (!Done(r, 3))
                return 3;
            if (!Available(r, Boss))
                return 4;
            if (!Done(r, Boss))
                return Boss;
            if (Found(r) && !Done(r, Secret))
                return Secret;
            for (int i = 1; i <= 5; i++)
                if (!Done(r, i))
                    return i;
            return Boss;
        }

        // Follow the current championship first. Only offer a side route once
        // every available main path has been cleared. No hidden node is named.
        public bool ContinueAt(out int region, out int node)
        {
            for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < Count; i++)
            {
                region = (current + i) % Count;
                if (!Open(region) || (pass == 0 && Done(region, Boss)))
                    continue;
                node = Next(region);
                if (!Done(region, node) && Available(region, node))
                    return true;
            }
            region = node = -1;
            return false;
        }

        public bool Discover(int r)
        {
            if (!Open(r) || Found(r))
                return false;
            secrets |= 1 << r;
            return true;
        }

        public bool Reshuffle(int r)
        {
            if (!Open(r) || !Done(r, Boss))
                return false;
            tours[r]++;
            sheet[r] = 0;
            return true;
        }

        public StageCard Card(int r, int n)
        {
            uint draw = Itinerary.Mash(unchecked((uint)(root + 104729 * r + 1049 * tours[r])));
            int kind = n;
            if ((n == 1 || n == 2) && (draw & 1) != 0)
                kind = 3 - n;
            if ((n == 4 || n == 5) && (draw & 2) != 0)
                kind = 9 - n;
            uint h = Itinerary.Mash(draw + (uint)(613 * n));
            int seed = 1000 + (int)(h % 9999000u);
            string name =
                n == Boss ? BossNames[r]
                : n == Secret ? Secrets[r]
                : Names[r, kind];
            Route profile = kind switch
            {
                0 => r < 3 ? Route.Scenic : Route.Rally,
                1 => Route.Scenic,
                2 => r < 2 ? Route.Rally : Route.Extreme,
                3 => Route.Rally,
                4 => r == 0 ? Route.Scenic : Route.Rally,
                5 => Route.Extreme,
                Boss => r < 1 ? Route.Scenic : Route.Rally,
                _ => r == 1 || r == 3 ? Route.Extreme : Route.Rally,
            };
            var rate = kind switch
            {
                0 or 1 => EventDensity.Sparse,
                2 or 5 => EventDensity.Frequent,
                Boss => r < 2 ? EventDensity.Sparse : EventDensity.Standard,
                Secret => r == 1 || r == 3 ? EventDensity.Frequent : EventDensity.Sparse,
                _ => EventDensity.Standard,
            };
            Weather sky = Weather.Clear;
            if (kind == 2 || kind == 3 || kind == 5)
                sky = ((h >> 8) % 4) switch
                {
                    0 => Weather.Changing,
                    1 => r == 4 ? Weather.Snow
                    : r == 2 ? Weather.Overcast
                    : Weather.Rain,
                    2 => Weather.Overcast,
                    _ => Weather.Clear,
                };
            if (n == Secret && (r == 1 || r == 3))
                sky = Weather.Mist;
            Sun sun = (Sun)((h >> 11) % 3);
            if (n == 0 && r == 0)
                sun = Sun.Afternoon;
            if (n == Boss)
                sun = r % 2 == 0 ? Sun.Sunset : Sun.Afternoon;
            int prize = kind switch
            {
                0 => 140,
                1 => 160,
                2 => 350,
                3 => 250,
                4 => 240,
                5 => 480,
                Boss => 800,
                _ => 560,
            };
            return new StageCard(r, n, name, seed, profile, rate, sky, sun, prize + r * 35, kind, draw);
        }

        public int Finish(Career owner, StageCard card, out string prize)
        {
            prize = null;
            int r = card.region,
                n = card.node;
            if (!Available(r, n) || Card(r, n).seed != card.seed)
                return 0;
            sheet[r] |= 1 << n;
            bool first = !Won(r, n);
            wins[r] |= 1 << n;
            int credit = first ? card.reward : card.reward / 4;
            if (first && n == Boss)
            {
                if (r < 5)
                {
                    if (owner.Own(r + 1))
                    {
                        credit += 400;
                        prize = "Already owned   /   +400 CR";
                    }
                    else
                    {
                        owner.garage |= 1 << (r + 1);
                        prize = BossPrizes[r];
                    }
                }
                else
                {
                    foreach (var trim in owner.outfits)
                        trim.ownedPaint |= 1 << 10;
                    prize = BossPrizes[r];
                }
            }
            if (first && n == Secret)
            {
                prize = SecretPrizes[r];
                if (r == 2 || r == 4)
                    owner.garage |= 1 << (r == 2 ? 6 : 7);
                foreach (var trim in owner.outfits)
                {
                    if (r == 0 || r == 3)
                        trim.ownedLiveries |= 1 << (r == 0 ? 5 : 6);
                    if (r == 1 || r == 5)
                        trim.ownedWheels |= 1 << (r == 1 ? 4 : 5);
                }
            }
            owner.Earn(credit);
            return credit;
        }
    }

    // Transient route data never overwrite the driver's free-play setup.
    public sealed partial class StageCard
    {
        public readonly int region,
            node,
            layout,
            seed,
            reward;
        public readonly string name;
        public readonly uint deck;
        public readonly Route profile;
        public readonly EventDensity events;
        public readonly Weather weather;
        public readonly Sun light;
        public bool Boss => node == Championship.Boss;
        public bool Secret => node == Championship.Secret;
        public bool Finale => region == 5;
        public string Tier =>
            Boss ? "BOSS"
            : Secret ? "SECRET"
            : profile == Route.Scenic ? "CRUISE"
            : profile == Route.Extreme ? "EXTREME"
            : events == EventDensity.Frequent ? "ATTACK"
            : "TECHNICAL";

        public StageCard(
            int r,
            int n,
            string title,
            int key,
            Route road,
            EventDensity rate,
            Weather sky,
            Sun sun,
            int pay,
            int identity = -1,
            uint regionSeed = 0
        )
        {
            region = r;
            node = n;
            layout = identity < 0 ? n : identity;
            deck = regionSeed;
            name = title;
            seed = key;
            profile = road;
            events = rate;
            weather = sky;
            light = sun;
            reward = pay;
        }

        public Itinerary MakeRoute() =>
            new Itinerary
            {
                card = this,
                seed = seed,
                mode = EventType.TimeAttack,
                profile = profile,
                start = Championship.Landscapes[region],
                events = events,
                tour = Finale,
                light = light,
                weather = weather,
            };
    }
}
