using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One fixed-step race. Clock, checkpoints and placings are independent of
    // the canvas and of any particular transport.
    public sealed partial class RaceHeat
    {
        public readonly RaceTrack track;
        public readonly CourseArt scenery;
        public readonly RaceEvents events;
        public readonly Racer[] grid,
            order;
        public readonly Racer me;
        public readonly RaceMode mode;
        public readonly Pace level;
        public readonly bool contact;
        public readonly int round;
        public readonly DustGame game;
        public const float Intro = 1.96f;
        public bool started,
            complete;
        public float seconds,
            cutoff;
        public int finishers;
        public int lastCue = int.MaxValue;
        double stopwatch;
        public float Leader => order[0].Distance;
        public int Count => grid.Length;
        public bool Solo => Count == 1;
        public Racer Subject
        {
            get
            {
                if (Online && me.Finished && seconds - me.finish > 1.3f && !complete)
                    for (int i = 0; i < Count; i++)
                        if (order[i].Racing)
                            return order[i];
                return me;
            }
        }

        // A non-contact rival can pass through the chase camera. Test the
        // full sight line in the rival's local frame, including the bonnet.
        public void ClearSight(Vector3 eye)
        {
            if (contact)
                return;
            var subject = Subject;
            var focus = subject.car.transform.position + Vector3.up * .83f;
            for (int i = 0; i < Count; i++)
            {
                var who = grid[i];
                float fade = 0;
                if (
                    who != subject
                    && who.Racing
                    && started
                    && !complete
                    && (who.car.transform.position - focus).sqrMagnitude < 24 * 24
                )
                {
                    var t = who.car.transform;
                    var size = who.car.spec;
                    var extent = new Vector3(
                        1 / (size.track * .5f + .74f),
                        1 / (size.height * .5f + .52f),
                        1 / (size.length * .5f + 1.26f)
                    );
                    var centre = t.position + t.up * (size.height * .5f);
                    var inv = Quaternion.Inverse(t.rotation);
                    var a = Vector3.Scale(inv * (eye - centre), extent);
                    var ray = Vector3.Scale(inv * (focus - eye), extent);
                    float u = Clamp01(-Vector3.Dot(a, ray) / Max(.001f, ray.sqrMagnitude));
                    float clearance = (a + ray * u).magnitude;
                    float along = Vector3.Dot(centre - focus, (focus - eye).normalized);
                    float clearsFront = 1 - SmoothStep(0, 1, InverseLerp(.75f, 3.55f, along));
                    fade = .94f * clearsFront * (1 - SmoothStep(0, 1, InverseLerp(.62f, 1.53f, clearance)));
                }
                who.shell.PassThrough(fade);
            }
        }

        public bool Online { get; private set; }

        public RaceHeat(
            DustGame root,
            Seat[] seats,
            int local,
            RaceMode format,
            Pace difficulty,
            int restart,
            bool online = false
        )
        {
            game = root;
            level = difficulty;
            mode = format;
            round = restart;
            Online = online;
            contact = mode != RaceMode.TimeAttack && !online;
            scenery = game.TakeVenue();
            track = scenery.road;
            events = new RaceEvents(scenery, game.lightRig, mode);
            grid = new Racer[seats.Length];
            order = new Racer[seats.Length];
            for (int i = 0; i < grid.Length; i++)
                order[i] = grid[i] = new Racer(
                    game,
                    track,
                    i,
                    seats[i],
                    i == local,
                    level,
                    round,
                    seats.Length - 1
                );
            me = grid[local];
            seconds = -3 - Intro;
            stopwatch = seconds;
            Physics.SyncTransforms();
            if (!contact && !Online)
                foreach (var who in grid)
                    Ignore(who, true);
            Sort();
        }

        void Ignore(Racer who, bool state)
        {
            for (int i = 0; i < grid.Length; i++)
            {
                var other = grid[i];
                if (who == other || other.Proxy || !other.Racing || !state && other.grace > 0)
                    continue;
                foreach (var own in who.colliders)
                foreach (var theirs in other.colliders)
                    Physics.IgnoreCollision(own, theirs, state);
            }
        }

        static bool Ahead(Racer a, Racer b)
        {
            if (a.retired != b.retired)
                return b.retired;
            if (a.Finished != b.Finished)
                return a.Finished;
            if (a.Finished && a.finish != b.finish)
                return a.finish < b.finish;
            if (a.retired && b.retired)
                return a.slot < b.slot;
            if (!a.Finished && a.Distance != b.Distance)
                return a.Distance > b.Distance;
            return a.slot < b.slot;
        }

        public void Sort()
        {
            for (int i = 1; i < order.Length; i++)
            {
                var who = order[i];
                int j = i;
                while (j > 0 && Ahead(who, order[j - 1]))
                {
                    order[j] = order[j - 1];
                    j--;
                }
                order[j] = who;
            }
            for (int i = 0; i < order.Length; i++)
                order[i].place = i + 1;
        }

        public void Recover(Racer who)
        {
            if (!started || !who.Racing)
                return;
            int s = who.RecoveryPoint();
            var knot = track.Row(s, who.route);
            float best = -1,
                lane = 0;
            for (int i = 0; i < 5; i++)
            {
                float x = (i == 0 ? 0 : (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .34f) * knot.half;
                var p = knot.At(x);
                float clear = Min(140, 90 - Abs(x));
                for (int n = 0; n < Count; n++)
                {
                    if (grid[n] != who && grid[n].Racing)
                        clear = Min(clear, (grid[n].car.body.position - p).sqrMagnitude);
                }
                var e = events.Next(s, 38);
                if (e != null && x * e.side > 0)
                    clear *= .1f;
                if (clear > best)
                {
                    lane = x;
                    best = clear;
                }
            }
            if (contact)
                Ignore(who, true);
            who.Recover(s, lane);
            if (who.local)
            {
                game.run.Recover();
                game.run.Notice("BACK ON TRACK", 1.3f);
                game.rig.location = who.loc;
                game.rig.Follow(who.car, 0, true);
            }
        }

        void RestoreContact(Racer who, float dt)
        {
            if (who.grace <= 0)
                return;
            who.grace = Max(0, who.grace - dt);
            if (!contact || who.grace > 0)
                return;
            for (int n = 0; n < Count; n++)
            {
                var other = grid[n];
                if (other == who || !other.Racing)
                    continue;
                var delta = other.car.body.position - who.car.body.position;
                if (delta.sqrMagnitude < 29 && Abs(Vector3.Dot(delta, who.car.transform.right)) < 2.71f)
                {
                    who.grace = .2f;
                    return;
                }
            }
            Ignore(who, false);
        }

        internal void Lights()
        {
            if (started)
                return;
            if (seconds >= 0)
            {
                started = true;
                game.run.ready = false;
                for (int i = 0; i < Count; i++)
                    grid[i].ReleaseBrake();
                game.sounds.Restored();
            }
            else
            {
                int value = CeilToInt(-seconds);
                if (value <= 3 && value != lastCue)
                {
                    game.sounds.Alert(false);
                    lastCue = value;
                }
            }
        }

        void Finish(Racer who, float stamp)
        {
            if (!who.Racing)
                return;
            who.finish = Max(.01f, stamp);
            finishers++;
            who.Park();
        }

        internal void Simulate(Racer who, DriveInput input, float dt)
        {
            var car = who.car;
            RestoreContact(who, dt);
            float before = who.Distance;
            car.Step(input, dt);
            if (!who.Observe(dt))
            {
                Recover(who);
                return;
            }
            if (!Online)
                events.Contacts(game, car, who.Distance, dt);
            if (who.local)
                game.run.Tick(dt, car, who.loc, game.road);
            if (who.CanFinish)
            {
                float since = dt * InverseLerp(who.Distance, before, track.finish);
                Finish(who, seconds - since);
            }
        }

        public void Step(DriveInput input, float dt)
        {
            if (complete)
                return;
            if (Online)
            {
                var wire = game.room.wire;
                if (wire)
                    wire.Step(this, input, dt);
                return;
            }
            stopwatch += System.Math.Round((double)dt, 6);
            seconds = (float)stopwatch;
            Lights();
            if (!started)
                return;
            events.Advance(game, seconds, Leader, me.Distance, true);
            for (int i = 0; i < Count; i++)
            {
                var who = grid[i];
                if (who.Finished)
                {
                    who.RunOut(seconds);
                    continue;
                }
                if (!who.Racing || who.Proxy)
                    continue;
                Simulate(who, who.local ? input : who.brain.Drive(this, dt), dt);
            }
            Sort();
            if (me.Finished)
                complete = true;
        }

        public void Animate()
        {
            var subject = Subject;
            for (int i = 0; i < Count; i++)
            {
                var who = grid[i];
                if (
                    !who.retired
                    && (
                        who.local
                        || (who.car.transform.position - subject.car.transform.position).sqrMagnitude < 210 * 210
                    )
                )
                    who.shell.Animate(who.car);
            }
        }

        public void Release()
        {
            for (int i = 0; i < Count; i++)
                grid[i].Dispose();
            events.Release();
            scenery.Release();
        }
    }
}
