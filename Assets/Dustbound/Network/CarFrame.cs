using System.Runtime.InteropServices;
using Unity.Netcode;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Unreliable samples stand alone. A lost packet is replaced by the next
    // pose, and a recovery starts a new strip instead of drawing a teleport.
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CarFrame : INetworkSerializeByMemcpy
    {
        public float time;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 velocity;
        public ushort rpm;
        public sbyte steering,
            angle;
        public byte throttle,
            brake,
            damage,
            tyres,
            epoch;
        public ushort reset;
        public ulong panels;
        public byte dust;

        public static CarFrame Read(Racer who, float clock, byte step)
        {
            var car = who.car;
            return new CarFrame
            {
                time = clock,
                position = car.body.position,
                rotation = car.body.rotation,
                velocity = car.body.linearVelocity,
                rpm = (ushort)Clamp(car.rpm, 0, 12000),
                steering = (sbyte)Clamp(RoundToInt(car.wheels[0].steering), -60, 60),
                angle = (sbyte)Clamp(RoundToInt(car.angle), -100, 100),
                throttle = (byte)(Clamp01(car.throttle) * 255),
                brake = (byte)(Clamp01(Max(car.hand, car.braking)) * 255),
                damage = (byte)(Clamp01(car.damage) * 255),
                tyres = (byte)car.planted,
                epoch = step,
                reset = (ushort)who.resets,
                panels = who.shell.PanelState,
                dust = (byte)RoundToInt(Clamp01(car.grime) * 255),
            };
        }

        public bool Valid
        {
            get
            {
                var n = Quaternion.Dot(rotation, rotation);
                return time >= 0
                    && time <= 600
                    && position.sqrMagnitude < 5000 * 5000
                    && n > .975f
                    && n < 1.025f
                    && velocity.sqrMagnitude < 105 * 105
                    && rpm <= 12000
                    && tyres <= 4;
            }
        }
    }

    // A small ordered window. The presentation clock only moves forward and
    // extrapolation stops quickly when packets dry up. Physics never acts on
    // these kinematic bodies.
    public sealed class CarTrail
    {
        readonly CarFrame[] recent = new CarFrame[12];
        int count;
        float cursor = -1;
        public int Received { get; private set; }
        public float Latest => count == 0 ? -1 : recent[count - 1].time;

        public void Add(in CarFrame f)
        {
            if (f.time <= Latest)
                return;
            if (count > 0 && recent[count - 1].reset != f.reset)
                count = 0;
            if (count == recent.Length)
                Shift();
            recent[count++] = f;
            Received++;
        }

        void Shift()
        {
            count--;
            for (int i = 0; i < count; i++)
                recent[i] = recent[i + 1];
        }

        public void Show(Racer actor, RaceTrack road, float target, float dt)
        {
            if (count == 0 || !actor.Racing)
                return;
            cursor = Max(cursor, target);
            while (count > 1 && recent[1].time <= cursor)
                Shift();
            var a = recent[0];
            var b = recent[count > 1 ? 1 : 0];
            float u = InverseLerp(a.time, b.time, cursor);
            Vector3 p = Vector3.Lerp(a.position, b.position, u) + b.velocity * Clamp(cursor - b.time, 0, .082f);
            var q = Quaternion.Slerp(a.rotation, b.rotation, u);
            var car = actor.car;
            car.transform.SetPositionAndRotation(p, q);
            car.body.position = p;
            car.body.rotation = q;
            Vector3 v = Vector3.Lerp(a.velocity, b.velocity, u);
            car.speed = v.magnitude;
            car.forward = Vector3.Dot(q * Vector3.forward, v);
            car.rpm = Lerp(a.rpm, b.rpm, u);
            car.angle = Lerp(a.angle, b.angle, u);
            car.throttle = Lerp(a.throttle, b.throttle, u) / 255f;
            car.braking = Lerp(a.brake, b.brake, u) / 255f;
            car.damage = b.damage / 255f;
            car.dirt.left.x = car.dirt.right.x = b.dust / 255f;
            if (car.damageOn)
                actor.shell.RemotePanels(b.panels);
            actor.resets = b.reset;
            car.planted = b.tyres;
            actor.loc = road.Locate(p, out actor.line);
            if (actor.Distance < road.divide + 7)
                actor.committed = false;
            if (actor.Distance > road.divide + 18 && actor.Distance < road.merge - 18)
            {
                actor.route = actor.line;
                actor.committed = true;
            }
            float slip = Lerp(a.steering, b.steering, u);
            for (int i = 0; i < 4; i++)
            {
                ref var w = ref car.wheels[i];
                w.steering = i < 2 ? slip : 0;
                w.roll = (w.roll + car.forward * dt / car.spec.radius * Rad2Deg) % 360;
                w.extension = MoveTowards(
                    w.extension,
                    car.ride + (car.planted == 0 ? car.spec.travel : 0),
                    dt * 2
                );
            }
        }
    }

    // The host independently projects a driver's samples onto the surveyed
    // course. Ignoring invalid input never advances the driver's next gate.
    public sealed class CourseJudge
    {
        public int gates { get; private set; }
        public bool committed,
            launched,
            landed;
        public Fork route = Fork.Tunnel;
        public float at { get; private set; }
        public float stamp { get; private set; } = -1;
        public float finish { get; private set; } = -1;
        public byte epoch;
        public ushort resets;
        Vector3 position;

        public CourseJudge(Racer driver)
        {
            at = driver.Distance;
            position = driver.car.body.position;
        }

        public bool Accept(RaceTrack track, in CarFrame f, float now, bool landmark)
        {
            if (
                finish >= 0
                || !f.Valid
                || f.time <= stamp
                || f.time > now + .26f
                || f.time < now - (landmark ? 9 : 1.6f)
                || f.reset < resets
                || (!landmark && epoch != f.epoch)
            )
                return false;
            var loc = track.Locate(f.position, out var line);
            float s = loc.distance;
            bool recovery = f.reset != resets;
            float age = f.time - Max(0, stamp);
            float gain = age * 88f + 3;
            if (
                Abs(loc.offset) > loc.half + 7.5f
                || f.position.y < loc.p.y - 10
                || f.position.y > loc.p.y + 34
                || s < RaceTrack.First + 4
                || s > Max(at, recovery ? 0 : at) + gain
                || s > f.time * 84 + 5
                || !recovery && (f.position - position).sqrMagnitude > gain * gain
            )
                return false;
            if (recovery && (!landmark || s > (gates + 1) * 200 - 4 || s > Max(at, 0) + gain))
                return false;
            bool resetFork = s < track.divide + 7;
            bool locked = committed && !resetFork;
            if (locked && s > track.divide + 30 && s < track.merge - 30 && line != route)
                return false;
            int checks = recovery ? Min(gates, Max(0, (int)s / 200)) : gates;
            int next = (checks + 1) * 200;
            if (s > next + 68)
                return false;
            if (s >= next && Abs(loc.offset) <= loc.half + 2.7f)
                checks++;
            if (s >= track.merge - 16 && !locked)
                return false;
            if (!locked && s > track.divide + 18 && s < track.merge - 16)
            {
                route = line;
                locked = true;
            }
            var j = track.jump;
            if (resetFork || s < j.at - 48)
                launched = landed = false;
            if (locked && route == Fork.Jump && !landed)
            {
                if (s > j.at + 1 && s < j.Far && loc.OnRoad && f.tyres == 0)
                    launched = true;
                if (
                    s > j.Far
                    && s <= j.Far + 155
                    && launched
                    && loc.OnRoad
                    && f.tyres >= 2
                    && f.position.y <= loc.p.y + 2.3f
                )
                    landed = true;
                if (s > j.Far + 155 && !landed)
                    return false;
            }
            if (
                s >= track.finish
                && s > at
                && checks >= track.finish / 200
                && locked
                && (route != Fork.Jump || landed)
                && Abs(loc.offset) < loc.half + 1.6f
            )
            {
                finish = Max(.01f, Lerp(Max(0, stamp), f.time, InverseLerp(at, s, track.finish)));
            }
            committed = locked;
            gates = checks;
            stamp = f.time;
            at = s;
            position = f.position;
            epoch = f.epoch;
            resets = f.reset;
            return true;
        }
    }
}
