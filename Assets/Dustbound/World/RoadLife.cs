using System.Collections.Generic;
using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One resident cast for every stage. None of these meshes have rigidbodies
    // or colliders, and no animation changes the route, seed or hazard state.
    public sealed partial class RoadLife
    {
        public enum Motor
        {
            None,
            Propeller,
            Rotor,
            Diesel,
        }

        public Motor engine { get; private set; }
        public float volume { get; private set; }
        public float pan { get; private set; }
        public float pitch { get; private set; }
        public int visible { get; private set; }

        enum Show
        {
            Plane,
            Wing,
            Load,
            Patrol,
            Rescue,
            LiftOff,
            Team,
            Gliders,
            Balloons,
            Flock,
            Kites,
            Fleet,
            Quiet,
            Tow,
            Migration,
            Roll,
            Crossing,
            Skydivers,
        }

        sealed class Rig
        {
            public Transform body,
                spin,
                tail,
                load;
            public bool used;
            public int station = -1;
            public readonly float[] clearance = new float[Horizon * 2 + 1];

            public void Pose(Vector3 position, Quaternion rotation)
            {
                body.SetPositionAndRotation(position, rotation);
                used = true;
            }
        }

        // Every encounter has its own clock once it has begun. In particular,
        // hitting the brakes won't pause a plane or send it flying backwards.
        struct Cue
        {
            public int key;
            public float crossing;
            public bool started;
        }

        readonly Cue[] cues = new Cue[8];
        readonly List<Rig> rigs = new(44);
        readonly List<Mesh> owned = new(144);
        readonly Transform root;
        readonly Material paint;
        readonly Spray fumes;
        static readonly Vector3 up = Vector3.up,
            right = Vector3.right,
            forward = Vector3.forward;
        static readonly Color Gold = Hex(0xffbb28),
            Ocean = Hex(0x136580),
            Aqua = Hex(0x52d3bb),
            Carbon = Hex(0x252c39),
            Glass = Hex(0x164463),
            Red = Hex(0xe83e2a),
            Aluminium = Hex(0xbcced2);
        Shapes b;
        RallyRun session;
        DustGame game;
        Vector3 eye,
            ear;
        float deltaTime,
            clock,
            travel,
            last;
        int detail;

        public RoadLife(Look style, Spray effects)
        {
            root = new GameObject("Roadside activity").transform;
            paint = style.paint;
            fumes = effects;
            root.gameObject.SetActive(false);
            b = new Shapes();
            BuildAircraft();
            BuildWildlife();
            BuildDisplay();
            BuildGround();
            BuildScenes();
            b = null;
        }

        Transform Part(string name, Transform parent, bool shadow = true)
        {
            var mf = b.Attach(parent, name, paint, shadow);
            owned.Add(mf.sharedMesh);
            b.Clear();
            return mf.transform;
        }

        Rig Actor(string name, bool shadow = true)
        {
            var actor = new Rig { body = Part(name, root, shadow) };
            rigs.Add(actor);
            actor.body.gameObject.SetActive(false);
            return actor;
        }

        public void Release()
        {
            // During an Editor play-mode exit the root may already be gone.
            foreach (var mesh in owned)
                if (mesh)
                    Object.Destroy(mesh);
            if (root)
                Object.Destroy(root.gameObject);
        }

        public void Hide()
        {
            session = null;
            volume = 0;
            visible = 0;
            engine = Motor.None;
            if (root.gameObject.activeSelf)
                root.gameObject.SetActive(false);
        }

        public void Step(DustGame context, float dt)
        {
            game = context;
            deltaTime = dt;
            var race = game.race;
            if (!game.InRun || game.page == Page.Results)
            {
                Hide();
                return;
            }
            if (game.page != Page.Race && race?.Online != true)
                return;
            travel = race == null ? game.loc.distance : race.Subject.Distance;
            if (session != game.run || Abs(travel - last) > 50)
            {
                System.Array.Clear(cues, 0, cues.Length);
                foreach (var actor in rigs)
                    actor.station = -1;
                root.gameObject.SetActive(true);
                clock = 0;
                if (race == null && game.plan.card != null)
                    PrepareScenes(game.plan.card);
                session = game.run;
            }
            last = travel;
            detail = game.prefs.quality;
            var listener = game.rig.camera.transform;
            eye = listener.position;
            ear = listener.right;
            engine = Motor.None;
            volume = 0;
            if (race != null)
            {
                clock = race.seconds;
                Summit(race.track);
            }
            else
            {
                if (!game.run.ready)
                    clock += deltaTime;
                Road();
            }
            visible = 0;
            foreach (var actor in rigs)
            {
                if (actor.used != actor.body.gameObject.activeSelf)
                    actor.body.gameObject.SetActive(actor.used);
                if (actor.used)
                    visible++;
                actor.used = false;
            }
        }

        void MotorAt(Motor type, Vector3 position, Vector3 velocity, float strength)
        {
            Vector3 offset = position - eye;
            float distance = offset.magnitude;
            float level =
                strength * (1 - SmoothStep(0, 1, InverseLerp(6, 165, distance))) / (1 + distance * .018f);
            if (level <= volume)
                return;
            var direction = offset / Max(1, distance);
            volume = level;
            pan = Dot(ear, direction) * .86f;
            var car = game.race == null ? game.car : game.race.Subject.car;
            float doppler = 346 / Max(200, 346 + Dot(velocity - car.body.linearVelocity, direction));
            float rpm =
                type == Motor.Diesel && velocity.sqrMagnitude < 100 ? .78f
                : type == Motor.Propeller && velocity.sqrMagnitude < 1 ? .65f
                : 1;
            pitch = rpm * Clamp(doppler, .72f, 1.31f);
            engine = type;
        }

        static float Dot(Vector3 a, Vector3 c) => Vector3.Dot(a, c);

        // Keep authored airspace around runway thresholds and jump lips.
        // On regular legs vary the flight line as well as the cast.
        void Road()
        {
            var card = game.plan.card;
            if (card != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    // Let the chase camera settle after the last ski jump.
                    // Otherwise the display team crosses above the top of the frame.
                    int s =
                        card.Finale && card.Boss && i == 4 ? 1932
                        : card.Finale ? 180 + i * 400
                        : i switch
                        {
                            0 => 194,
                            1 => card.Secret ? card.Stamp(0) : 602,
                            2 => card.Secret ? card.Stamp(1) : 1048,
                            3 => card.Secret ? card.Stamp(2) : 1480,
                            _ => 1880,
                        };
                    if (card.Boss && !card.Finale && i == 3)
                        s = 1402;
                    if (card.Clue)
                        s += FlightOffset(card, i);
                    if (travel < s - 396 || travel > s + 244)
                        continue;
                    Show show = Select(card, i, s);
                    if (show != Show.Quiet)
                        Visit(show, i, s);
                }
                Sites(card);
            }
            else
            {
                const int interval = 4 * Itinerary.Length;
                int first = Max(0, FloorToInt((travel - 192) / interval));
                for (int i = first; i <= first + 1; i++)
                {
                    int s = 192 + i * interval;
                    Visit(Regular(game.plan.Region(s), i + game.plan.seed % 4), i, s);
                }
            }
        }

        static Show Regular(Biome region, int pattern)
        {
            int k = pattern & 3;
            return region switch
            {
                Biome.Meadow => k switch
                {
                    0 => Show.Plane,
                    1 => Show.Flock,
                    2 => Show.Balloons,
                    _ => Show.Wing,
                },
                Biome.Forest => k switch
                {
                    0 => Show.Flock,
                    1 => Show.Load,
                    2 => Show.Patrol,
                    _ => Show.Kites,
                },
                Biome.Desert => k switch
                {
                    0 => Show.Balloons,
                    1 => Show.Kites,
                    2 => Show.Gliders,
                    _ => Show.Plane,
                },
                Biome.Alpine => k switch
                {
                    0 => Show.Gliders,
                    1 => Show.Wing,
                    2 => Show.Kites,
                    _ => Show.Rescue,
                },
                _ => k switch
                {
                    0 => Show.Rescue,
                    1 => Show.Flock,
                    2 => Show.Wing,
                    _ => Show.Gliders,
                },
            };
        }

        Show Select(StageCard c, int i, int at)
        {
            if (c.Clue)
                return Airshows[c.region * 6 + c.layout, i];
            if (c.Finale)
                return i switch
                {
                    0 => Show.Plane,
                    1 => Show.Load,
                    2 => Show.Balloons,
                    3 => Show.Gliders,
                    _ => Show.Team,
                };
            if (c.Secret)
                return c.region switch
                {
                    0 => i switch
                    {
                        0 => Show.Flock,
                        1 => Show.LiftOff,
                        2 => Show.Plane,
                        3 => Show.Team,
                        _ => Show.Kites,
                    },
                    1 => i switch
                    {
                        0 => Show.Flock,
                        1 => Show.Load,
                        2 => Show.Kites,
                        3 => Show.Patrol,
                        _ => Show.Flock,
                    },
                    2 => i switch
                    {
                        0 => Show.Balloons,
                        1 => Show.Kites,
                        2 => Show.Fleet,
                        3 => Show.Wing,
                        _ => Show.Balloons,
                    },
                    3 => i switch
                    {
                        0 => Show.Wing,
                        1 => Show.Gliders,
                        2 => Show.Rescue,
                        3 => Show.Kites,
                        _ => Show.Gliders,
                    },
                    _ => i switch
                    {
                        0 => Show.Gliders,
                        1 => Show.Rescue,
                        2 => Show.Flock,
                        3 => Show.Wing,
                        _ => Show.Kites,
                    },
                };
            if (c.Boss && i == 2)
                return c.region switch
                {
                    0 => Show.Plane,
                    1 => Show.Load,
                    2 => Show.Balloons,
                    3 => Show.Rescue,
                    _ => Show.Wing,
                };
            if (c.Boss && i == 3)
                return c.region == 2 ? Show.Kites : Show.Gliders;
            return Regular(game.plan.Region(at), c.region + i);
        }

        void Visit(Show show, int index, int at)
        {
            float gap = at - travel;
            if (gap > 328 || gap < -180)
                return;
            // A single flock serves the whole route. Release it behind the
            // player before two nearby flight paths can claim the same birds.
            if (gap < -44 && show is Show.Kites or Show.Flock or Show.Migration)
                return;
            var row = game.road.Get(at);
            int sign = game.plan.Pick(at, 81) < .5f ? -1 : 1;
            if (game.plan.Region(at) == Biome.Alpine)
                sign = -1;
            ref var cue = ref cues[index & 7];
            if (cue.key != at || gap > 312)
                cue = new Cue { key = at };
            float speed = Clamp(game.car.speed, 16, 58);
            bool runway = show == Show.LiftOff;
            float ahead =
                runway ? 18
                : show == Show.Team && game.plan.card.Finale ? 100
                : show == Show.Load || show == Show.Rescue ? 80
                : 67;
            if (!cue.started && gap <= ahead + speed * (runway ? 2.15f : 3.37f))
            {
                cue.started = true;
                cue.crossing = clock + Max(-.8f, (gap - ahead) / speed);
            }

            // Continuous ambient motion is visible from well outside the
            // fly-by window. Recompute the anchor in the streamed road frame.
            if (show == Show.Balloons || show == Show.Fleet)
            {
                if (gap < 303 && gap > -172)
                    Balloons(row, clock, show == Show.Fleet);
                return;
            }
            if (show == Show.Kites)
            {
                if (gap < 239 && gap > -157)
                    Birds(row, clock, sign, true);
                return;
            }
            if (!cue.started)
            {
                if (runway && gap < 258)
                    TakeOff(row, -2.15f);
                return;
            }
            float t = runway ? clock - cue.crossing : Repeat(clock - cue.crossing + 4, 22) - 4;
            if (t > 8 || runway && t > 5)
                return;
            switch (show)
            {
                case Show.LiftOff:
                    TakeOff(row, t);
                    break;
                case Show.Roll:
                case Show.Tow:
                case Show.Crossing:
                case Show.Team:
                case Show.Plane:
                case Show.Wing:
                    Fly(row, t, sign, show);
                    break;
                case Show.Rescue:
                case Show.Patrol:
                case Show.Load:
                    Helicopter(row, t, sign, show);
                    break;
                case Show.Flock:
                    Birds(row, t, sign, false);
                    break;
                case Show.Migration:
                    Formation(row, t, sign);
                    break;
                case Show.Skydivers:
                    JumpTeam(row, t, sign);
                    break;
                case Show.Gliders:
                    Gliders(row, t, sign);
                    break;
            }
        }

        // A shared course uses the heat clock and fixed survey coordinates.
        // No network messages, local player distance or scene time drive poses.
        void Summit(RaceTrack track)
        {
            if (clock >= -1 && clock < 11)
                Fly(track.Main(228), clock - 4.93f, 1, Show.Team);
            if (clock > 7 && clock < 23)
                Helicopter(track.Main(647), clock - 14.4f, 1, Show.Patrol);
            if (Abs(travel - 1220) < 726)
            {
                var row = track.Row(1220, Fork.Jump);
                row.p += new Vector3(-35, 20, 0);
                Balloons(row, clock, true);
                row.p += new Vector3(-62, -13, 0);
                Gliders(row, clock - 29.5f, -1);
            }
            if (clock > 26 && clock < 55)
                Helicopter(track.Main(1690), clock - 37.3f, -1, Show.Patrol);
            if (clock > 35 && clock < 72)
                Birds(track.Main(2212), clock, 1, true);
            if (Abs(travel - track.finish) < 472)
                Fly(track.Main(track.finish - 30), Repeat(clock - 52.8f, 15) - 4, -1, Show.Team);
        }
    }
}
