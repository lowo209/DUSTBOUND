using Unity.Netcode;
using UnityEngine;

namespace Dustbound
{
    // One coordinator per room. Only the server writes durable network state.
    public sealed partial class RaceWire : NetworkBehaviour
    {
        public readonly NetworkVariable<int> Heat = new();
        public readonly NetworkVariable<Lineup> Roster = new();
        public readonly NetworkVariable<RaceReport> Board = new();
        public readonly NetworkVariable<IncidentSheet> Incidents = new();

        int loaded;
        double loadDeadline;
        RaceHeat active;

        // NGO's LocalTime includes its outgoing message lead. Remove this
        // buffer to estimate the host clock at the local display.
        public double Now =>
            IsServer
                ? NetworkManager.ServerTime.Time
                : NetworkManager.LocalTime.Time - NetworkManager.NetworkTimeSystem.LocalBufferSec;

        public override void OnNetworkSpawn()
        {
            var game = FindAnyObjectByType<DustGame>();
            game?.room?.Adopt(this);
        }

        public override void OnNetworkDespawn()
        {
            active = null;
        }

        internal void CreateRoom(DriverCard host, RaceMode format, Sun light)
        {
            var grid = new Lineup
            {
                count = 1,
                mode = format,
                light = light,
                revision = 1,
            };
            grid[0] = new GridEntry { owner = OwnerClientId, driver = host };
            Roster.Value = grid;
        }

        internal bool Accept(ulong id)
        {
            var g = Roster.Value;
            if (g.state != RoundState.Open || g.count >= Lineup.Capacity || g.Slot(id) >= 0)
                return false;
            g[g.count] = new GridEntry { owner = id };
            g.count++;
            Roster.Value = g;
            return true;
        }

        internal void Depart(ulong id)
        {
            var g = Roster.Value;
            int slot = g.Slot(id);
            if (slot < 1)
                return;
            if (g.state == RoundState.Open)
                g.Remove(slot);
            else
            {
                var e = g[slot];
                e.flags |= 4;
                g[slot] = e;
            }
            Roster.Value = g;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void OfferRpc(int revision, DriverCard card, bool ready, RpcParams context = default)
        {
            var g = Roster.Value;
            int i = g.Slot(context.Receive.SenderClientId);
            if (g.state != RoundState.Open || i < 0 || !card.Valid)
                return;
            var e = g[i];
            e.driver = card;
            // A simultaneous mode change cancels consent but must not swallow a
            // newly joined driver's first vehicle announcement.
            e.flags = (byte)(ready && revision == g.revision ? 1 : 0);
            g[i] = e;
            Roster.Value = g;
        }

        public void Rules(RaceMode format, Sun light)
        {
            var g = Roster.Value;
            if (!IsServer || g.state != RoundState.Open || (uint)format > 2 || (uint)light > 2)
                return;
            g.mode = format;
            g.light = light;
            g.ResetReady();
            Roster.Value = g;
        }

        internal bool Begin()
        {
            var g = Roster.Value;
            if (!IsServer || !g.CanLaunch || g.count != NetworkManager.ConnectedClientsIds.Count)
                return false;
            g.state = RoundState.Loading;
            g.green = 0;
            g.ResetReady();
            Heat.Value++;
            g.heat = Heat.Value;
            loadDeadline = Now + 22;
            Roster.Value = g;
            Board.Value = new RaceReport { heat = g.heat };
            Incidents.Value = new IncidentSheet { heat = g.heat };
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void LoadedRpc(int heat, RpcParams context = default)
        {
            var g = Roster.Value;
            int i = g.Slot(context.Receive.SenderClientId);
            if (g.state != RoundState.Loading || heat != g.heat || i < 0)
                return;
            var e = g[i];
            e.flags |= 2;
            g[i] = e;
            Roster.Value = g;
        }

        void Schedule()
        {
            var g = Roster.Value;
            int players = 0;
            bool waiting = false;
            for (int i = 0; i < g.count; i++)
            {
                var e = g[i];
                if (e.Gone)
                    continue;
                if (!e.Loaded)
                {
                    if (Now > loadDeadline && i > 0)
                    {
                        NetworkManager.DisconnectClient(e.owner, "Grid could not load");
                        Depart(e.owner);
                        return;
                    }
                    waiting = true;
                }
                players++;
            }
            if (players < 2)
            {
                Reopen(g);
                return;
            }
            if (waiting)
                return;
            g.green = Now + 3 + RaceHeat.Intro;
            g.state = RoundState.Running;
            Roster.Value = g;
        }

        void Reopen(Lineup g)
        {
            for (int i = g.count - 1; i > 0; i--)
                if (g[i].Gone)
                    g.Remove(i);
            g.state = RoundState.Open;
            g.ResetReady();
            Roster.Value = g;
        }

        internal void Poll(DustGame game)
        {
            var g = Roster.Value;
            if (g.state == RoundState.Loading && g.heat == Heat.Value && loaded != g.heat)
            {
                loaded = g.heat;
                int me = g.Slot(NetworkManager.LocalClientId);
                if (me < 0 || g[me].Gone)
                    return;
                game.StartPrivate(g, me);
                active = game.race;
                PrepareStreams(active);
                LoadedRpc(g.heat);
            }
            if (g.state == RoundState.Loading && IsServer)
                Schedule();
            if (
                g.state == RoundState.Open
                && game.race != null
                && game.race.Online
                && !game.race.started
                && !game.race.complete
                && loaded == g.heat
            )
            {
                active = null;
                game.Switch(Page.Multiplayer);
                game.Say("Waiting for another driver");
            }
        }
    }
}
