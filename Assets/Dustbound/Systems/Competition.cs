using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class DustGame
    {
        public RaceHeat race { get; private set; }
        public RaceMode format;
        public Pace difficulty = Pace.Rally;
        public int opponents = 5;
        public Sun raceLight = Sun.Afternoon;
        static readonly string[] Drivers =
        {
            "Rue",
            "Juno",
            "Hayes",
            "Leon",
            "Sable",
            "Kai",
            "Remy",
            "Ines",
            "Olli",
            "Eli",
            "Sol",
            "Mara",
        };
        static readonly int[] RacePaint = { 2, 3, 4, 8, 1, 6, 9, 5, 7, 0 };

        // Two same-model benchmarks in a full field. Fill the other seats
        // from the same performance class and rotate liveries between heats.
        static readonly int[] Light = { 1, 0, 4, 1, 0 };
        static readonly int[] Touring = { 4, 2, 1, 0, 2 };
        static readonly int[] Sport = { 3, 7, 6, 2, 7 };
        static readonly int[] Works = { 3, 7, 6, 5, 3 };

        static int Rival(int model, int seat, int heat)
        {
            if (seat == 1 || seat == 3)
                return model;
            var cars = model switch
            {
                0 or 1 => Light,
                2 or 4 => Touring,
                5 => Works,
                _ => Sport,
            };
            return cars[(heat + (seat == 2 ? 0 : seat - 3)) % cars.Length];
        }

        public void StartOffline(int count, RaceMode mode, Pace pace, int heat = 0)
        {
            if (InRun)
                Leave();
            opponents = Clamp(count, 1, 7);
            format = mode;
            difficulty = pace;
            var grid = new Seat[opponents + 1];
            int owner = career.selected;
            grid[0] = new Seat("You", owner, career.outfits[owner]);
            for (int i = 1; i < grid.Length; i++)
            {
                int colour = RacePaint[(i + heat - 1) % RacePaint.Length];
                if (colour == grid[0].trim.paint)
                    colour = RacePaint[(heat + 8) % RacePaint.Length];
                int carId = Rival(owner, i, heat);
                // Match fitted parts, including the player's choice to leave an upgrade off.
                var outfit = new Outfit
                {
                    ownedParts = grid[0].trim.parts,
                    parts = grid[0].trim.parts,
                    paint = colour,
                    number = 11 + (i * 9 + heat * 5) % 87,
                    finish = i % 3,
                    pattern = (i + heat) % 5,
                    wheel = i % 4,
                    spoiler = i % 3,
                    rim = i % 4,
                    decal = 1,
                };
                grid[i] = new Seat(Drivers[(i + heat - 1) % Drivers.Length], carId, outfit, true);
            }
            StartGrid(grid, 0, heat, false);
        }

        void StartGrid(Seat[] grid, int local, int heat, bool online)
        {
            if (InRun)
                Leave();
            preview = grid[local].model;
            shell?.Dispose();
            shell = null;
            podium.gameObject.SetActive(false);
            road.Hide(true);
            hills.Hide(true);
            bay.Show(false);
            excursion = SummitDivide.Atmosphere(raceLight);
            lightRig.Set(plan, 0, false, true);
            input = default;
            stage = null;
            warning = zone = default;
            service = -1;
            pitProgress = refresh = stuck = season = 0;
            rig.route = null;
            rig.jump = default;
            run = new RallyRun(career, plan, preview) { ready = true, previousBest = TrackBest };
            race = new RaceHeat(this, grid, local, format, difficulty, heat, online);
            rig.circuit = race.track;
            car = race.me.car;
            shell = race.me.shell;
            car.Hit += run.Impact;
            car.Hit += sounds.Crash;
            car.Contacted = Collision;
            loc = race.me.loc;
            ApplyPreferences();
            rig.location = loc;
            rig.Follow(car, 0, true);
            Switch(Page.Race);
            Save();
        }

        internal void StartPrivate(Lineup seats, int mine)
        {
            format = seats.mode;
            raceLight = seats.light;
            StartGrid(seats.Seats(), mine, seats.heat, true);
        }

        public void Rematch()
        {
            if (race == null)
                return;
            if (race.Online)
            {
                if (!race.complete)
                    return;
                Switch(Page.Multiplayer);
                room.Choose(true);
            }
            else
                StartOffline(opponents, format, difficulty, race.round + 1);
        }

        void EndHeat()
        {
            if (race == null)
                return;
            race.Release();
            race = null;
            rig.jump = default;
            rig.circuit = null;
            rig.route = road;
            car = null;
            shell = null;
            road.Hide(false);
            hills.Hide(false);
        }

        void TickGrid(float dt)
        {
            race.Step(input, dt);
            loc = race.me.loc;
            if (race.complete)
            {
                var pilot = race.me;
                run.done = true;
                run.seconds = Max(0, pilot.finish);
                int award =
                    120
                    + Max(0, race.Count - pilot.place) * 26
                    + (pilot.place == 1 ? 150 : 0)
                    + (pilot.landed ? 65 : 0)
                    + (race.mode == RaceMode.Chaos ? 65 : 0);
                if (pilot.Finished)
                {
                    career.Earn(award);
                    career.races++;
                    if (pilot.place == 1)
                        career.wins++;
                    if (
                        race.mode == RaceMode.TimeAttack
                        && (
                            run.previousBest <= 0
                            || RallyRun.Hundredths(run.seconds) < RallyRun.Hundredths(run.previousBest)
                        )
                    )
                    {
                        run.personalBest = true;
                        career.summitBest = run.seconds;
                    }
                }
                Switch(Page.Results);
                ArrangePodium();
                Save();
            }
        }

        void ShowGrid()
        {
            race.Animate();
            pieces.Step(Time.deltaTime);
            GridCamera();
            race.ClearSight(view.transform.position);
        }
    }
}
