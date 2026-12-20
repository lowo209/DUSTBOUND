using System.Runtime.InteropServices;
using Unity.Netcode;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct FinishMark : INetworkSerializeByMemcpy
    {
        // Zero is running. Positive is an official time, negative is a DNF.
        public float time;
        public Fork route;
        public byte flags;
        public bool Committed => (flags & 1) != 0;
        public bool Landed => (flags & 2) != 0;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct RaceReport : INetworkSerializeByMemcpy
    {
        public int heat;
        public float limit;
        public byte closed;
        FinishMark a,
            b,
            c,
            d;
        public FinishMark this[int slot]
        {
            get =>
                slot switch
                {
                    0 => a,
                    1 => b,
                    2 => c,
                    3 => d,
                    _ => default,
                };
            set
            {
                switch (slot)
                {
                    case 0:
                        a = value;
                        break;
                    case 1:
                        b = value;
                        break;
                    case 2:
                        c = value;
                        break;
                    case 3:
                        d = value;
                        break;
                }
            }
        }
    }

    public sealed partial class RaceWire
    {
        public const int TickRate = 20;
        const float FinishGrace = 36,
            TimeLimit = 360;
        CarTrail[] strips;
        CourseJudge[] judges;
        int sentTick,
            checkpoint,
            reset;
        byte epoch;
        bool sentFork,
            sentLaunch,
            sentLanding,
            sentFinish;
        float smoothedTime;
        public int SamplesSent { get; private set; }
        public int MilestonesSent { get; private set; }

        public int Received(int slot) => strips[slot].Received;

        void PrepareStreams(RaceHeat race)
        {
            strips = new CarTrail[race.Count];
            judges = new CourseJudge[race.Count];
            for (int i = 0; i < race.Count; i++)
            {
                strips[i] = new CarTrail();
                judges[i] = new CourseJudge(race.grid[i]);
            }
            checkpoint = reset = SamplesSent = MilestonesSent = 0;
            epoch = 0;
            sentFork = sentLaunch = sentLanding = sentFinish = false;
            sentTick = -1;
            smoothedTime = -3 - RaceHeat.Intro;
        }

        // The driver sends input to their own car only. Reliable samples at
        // gates, jumps, recoveries and the line fence the unreliable stream.
        // Old packets from the previous heat cannot affect a rematch.
        void Publish(RaceHeat r)
        {
            if (sentFinish || r.me.retired)
                return;
            var who = r.me;
            bool reliable =
                who.checks != checkpoint
                || who.resets != reset
                || who.committed != sentFork
                || who.launched != sentLaunch
                || who.landed != sentLanding
                || who.Finished;
            int tick = NetworkManager.LocalTime.Tick;
            // Under jitter NGO can correct LocalTime in either direction.
            // Never reuse a tick after a backstep or borrow from a future
            // race interval on a forward correction. Gate RPCs still go now.
            if (!reliable && (tick <= sentTick || SamplesSent > r.seconds * TickRate))
                return;
            sentTick = Max(sentTick, tick);
            if (reliable)
            {
                epoch++;
                MilestonesSent++;
                checkpoint = who.checks;
                reset = who.resets;
                sentFork = who.committed;
                sentLaunch = who.launched;
                sentLanding = who.landed;
                sentFinish = who.Finished;
            }
            else
                SamplesSent++;
            var frame = CarFrame.Read(who, r.seconds, epoch);
            if (IsServer)
            {
                BroadcastRpc(r.round, who.slot, frame);
                if (who.Finished)
                    Credit(who.slot, who.finish, who.route, who.committed, who.landed);
            }
            else if (reliable)
                GateRpc(r.round, frame);
            else
                DriveRpc(r.round, frame);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone, Delivery = RpcDelivery.Unreliable)]
        void DriveRpc(int heat, CarFrame sample, RpcParams context = default) =>
            Inspect(context.Receive.SenderClientId, heat, sample, false);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void GateRpc(int heat, CarFrame sample, RpcParams context = default) =>
            Inspect(context.Receive.SenderClientId, heat, sample, true);

        void Inspect(ulong sender, int heat, in CarFrame sample, bool landmark)
        {
            var grid = Roster.Value;
            if (
                active == null
                || grid.state != RoundState.Running
                || heat != active.round
                || Board.Value.closed != 0
            )
                return;
            int slot = grid.Slot(sender);
            if (slot < 1 || grid[slot].Gone || Board.Value[slot].time != 0)
                return;
            var judge = judges[slot];
            float now = (float)(Now - grid.green);
            if (now < -.09f || !judge.Accept(active.track, sample, now, landmark))
                return;
            strips[slot].Add(sample);
            Strike(active.grid[slot], sample, judge.at);
            BroadcastRpc(heat, slot, sample);
            if (judge.finish > 0)
            {
                float allowance = Clamp(
                    .09f + NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(sender) * .00065f,
                    .11f,
                    .52f
                );
                float elapsed = Clamp(judge.finish, now - allowance, now + .03f);
                Credit(slot, elapsed, judge.route, judge.committed, judge.landed);
            }
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server, Delivery = RpcDelivery.Unreliable)]
        void BroadcastRpc(int heat, int slot, CarFrame sample)
        {
            if (
                active != null
                && heat == active.round
                && !active.complete
                && (uint)slot < active.Count
                && slot != active.me.slot
                && sample.Valid
            )
                strips[slot].Add(sample);
        }

        void Credit(int slot, float time, Fork route, bool committed, bool landed)
        {
            var board = Board.Value;
            if (board[slot].time != 0)
                return;
            board[slot] = new FinishMark
            {
                time = time,
                route = route,
                flags = (byte)((committed ? 1 : 0) | (landed ? 2 : 0)),
            };
            if (time > 0 && board.limit <= 0)
                board.limit = Min(TimeLimit, active.seconds + FinishGrace);
            Board.Value = board;
        }

        void Classify(RaceHeat r, Lineup grid)
        {
            var board = Board.Value;
            float limit = board.limit > 0 ? board.limit : TimeLimit;
            bool ended = true;
            foreach (var who in r.grid)
            {
                if (board[who.slot].time != 0)
                    continue;
                if (grid[who.slot].Gone || r.seconds >= limit)
                {
                    Credit(who.slot, -1, who.route, who.committed, who.landed);
                }
                else
                    ended = false;
            }
            if (!ended)
                return;
            board = Board.Value;
            board.closed = 1;
            Board.Value = board;
            Reopen(grid);
        }

        static void ReadBoard(RaceHeat r, in RaceReport board)
        {
            if (board.heat != r.round)
                return;
            int n = 0;
            foreach (var who in r.grid)
            {
                var mark = board[who.slot];
                if (mark.time == 0)
                    continue;
                who.committed = mark.Committed;
                who.route = mark.route;
                who.landed = mark.Landed;
                if (mark.time < 0)
                {
                    who.finish = -1;
                    if (!who.retired)
                        who.Park(true);
                    who.retired = true;
                    continue;
                }
                n++;
                if (!who.Finished)
                {
                    who.loc = r.track.Locate(r.track.Point(r.track.finish, Fork.Tunnel), out who.line);
                    who.Park();
                }
                who.finish = mark.time;
            }
            r.finishers = n;
            r.cutoff = board.limit > 0 ? board.limit : TimeLimit;
            r.complete = board.closed != 0;
            r.Sort();
        }

        public void Step(RaceHeat race, DriveInput input, float dt)
        {
            if (!IsSpawned || active != race || race.complete)
                return;
            var g = Roster.Value;
            if (g.heat != race.round || Board.Value.heat != race.round)
                return;
            if (Board.Value.closed != 0)
            {
                StageClock(race);
                ReadBoard(race, Board.Value);
                return;
            }
            if (g.state != RoundState.Running)
                return;
            float clock = (float)(Now - g.green);
            // Network time is advanced in the render loop. Smooth the fixed
            // substeps without accumulating timing drift or rewinding the car.
            if (!race.started || clock > smoothedTime + .24f)
                smoothedTime = clock;
            else
                smoothedTime += Clamp(clock - smoothedTime, dt * .97f, dt * 1.03f);
            race.seconds = smoothedTime;
            race.Lights();
            if (!race.started)
                return;
            ReadBoard(race, Board.Value);
            float display = race.seconds - Clamp(.105f + race.game.room.Ping * .00055f, .105f, .225f);
            foreach (var who in race.grid)
            {
                if (who.Finished)
                    who.RunOut(race.seconds);
                else if (who.Proxy)
                    strips[who.slot].Show(who, race.track, display, dt);
            }
            StageClock(race);
            if (race.me.Racing)
            {
                race.Simulate(race.me, input, dt);
                if (IsServer)
                    Strike(race.me, CarFrame.Read(race.me, race.seconds, epoch), race.me.Distance);
                Publish(race);
            }
            if (IsServer)
                Classify(race, g);
            ReadBoard(race, Board.Value);
        }
    }
}
