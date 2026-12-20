using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustbound
{
    // One session per running game. No socket is created until Host or Join.
    public sealed class RaceRoom
    {
        public const ushort Port = 29467;
        const double ConnectLimit = 12;
        public const string Full = "Room is full";
        public const string Locked = "Race in progress";
        public const string Wrong = "Check the room code";
        public const string Version = "Both racers need the same build";
        const string Busy = "Finishing previous connection";
        const string Offline = "Host unavailable. Check the address";
        const string Lost = "Host disconnected";
        const string Bind = "Cannot start. Is UDP 29467 in use?";
        const string Hardware = "Network unavailable";
        const string Setup = "Grid could not load";
        readonly DustGame game;
        readonly NetworkManager manager;
        readonly UnityTransport link;
        readonly Dictionary<ulong, double> pending = new();
        public RaceWire wire { get; private set; }
        public string Name { get; private set; } = "DRIVER";
        public string Address { get; private set; } = "";
        public string Code { get; private set; } = "";
        public string Local { get; private set; } = "";
        public string Message { get; private set; } = "";
        public string Invite => (Host ? Local : Address) + "#" + Code;
        public bool Active { get; private set; }
        public bool Host { get; private set; }
        public bool Joined => Active && linked && wire && wire.IsSpawned && Slot >= 0;
        public int Slot => wire && wire.IsSpawned ? wire.Roster.Value.Slot(manager.LocalClientId) : -1;
        public Lineup Grid => wire && wire.IsSpawned ? wire.Roster.Value : default;
        public uint Ping => !Host && Joined ? (uint)link.GetCurrentRtt(NetworkManager.ServerClientId) : 0;
        public bool Waiting => Active && !Joined;
        bool linked,
            wasBackground,
            announced;
        double deadline;
        string failure;
        string Header => "DB/" + Application.version + "/";

        public RaceRoom(DustGame root)
        {
            game = root;
            manager = Object.FindAnyObjectByType<NetworkManager>();
            if (manager)
                link = manager.GetComponent<UnityTransport>();
        }

        public void Identify(string name)
        {
            if (Active)
                return;
            var clean = new DriverCard { tag = DriverCard.Encode(name) };
            Name = clean.tag == 0 ? "DRIVER" : clean.Name;
        }

        public static bool IsAddress(string address)
        {
            if (
                string.IsNullOrEmpty(address)
                || address.Length > 15
                || !IPAddress.TryParse(address, out var ip)
                || ip.AddressFamily != AddressFamily.InterNetwork
                || ip.ToString() != address
            )
                return false;
            var bytes = ip.GetAddressBytes();
            return bytes[0] > 0 && bytes[0] < 224 && bytes[3] != 255;
        }

        readonly List<string> addresses = new();
        public bool MultipleAddresses => addresses.Count > 1;

        public void CycleAddress(int direction)
        {
            if (!Host || !MultipleAddresses)
                return;
            Local = addresses[(addresses.IndexOf(Local) + direction + addresses.Count) % addresses.Count];
        }

        void FindAddress()
        {
            addresses.Clear();
            try
            {
                foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                {
                    if (ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip))
                        continue;
                    byte[] b = ip.GetAddressBytes();
                    if (b[0] == 169 && b[1] == 254)
                        continue;
                    string address = ip.ToString();
                    if (!IsAddress(address) || addresses.Contains(address))
                        continue;
                    if (b[0] == 192 && b[1] == 168 || b[0] == 10 || b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                        addresses.Insert(0, address);
                    else
                        addresses.Add(address);
                }
            }
            catch (SocketException) { }
            catch (ArgumentException) { }
            Local = addresses.Count == 0 ? "" : addresses[0];
        }

        public static bool ValidCode(string value)
        {
            if (value == null || value.Length != 6)
                return false;
            foreach (char c in value)
                if (c < '0' || c > '9')
                    return false;
            return true;
        }

        public bool InviteFrom(string text)
        {
            if (Active || string.IsNullOrWhiteSpace(text) || text.Length > 48)
                return false;
            var parts = text.Trim().Split('#');
            if (parts.Length != 2 || !IsAddress(parts[0]) || !ValidCode(parts[1]))
                return false;
            Address = parts[0];
            Code = parts[1];
            Message = "";
            return true;
        }

        public void Edit(string address, string code)
        {
            if (Active)
                return;
            Address = address ?? "";
            Code = code ?? "";
            Message = "";
        }

        static string NewCode()
        {
            using var generator = System.Security.Cryptography.RandomNumberGenerator.Create();
            var digits = new byte[4];
            generator.GetBytes(digits);
            return (BitConverter.ToUInt32(digits, 0) % 900000 + 100000).ToString(
                System.Globalization.CultureInfo.InvariantCulture
            );
        }

        public bool Open(bool host)
        {
            if (Active || game.InRun)
                return false;
            if (!manager || !link)
                return Error(Hardware);
            if (manager.IsListening || manager.ShutdownInProgress)
                return Error(Busy);
            if (!host && (!IsAddress(Address) || !ValidCode(Code)))
                return Error("Enter an IPv4 address and six digits");
            if (host)
            {
                FindAddress();
                Code = NewCode();
            }
            Message = "";
            Host = host;
            Active = true;
            announced = linked = false;
            failure = null;
            deadline = Time.realtimeSinceStartupAsDouble + ConnectLimit;
            wasBackground = Application.runInBackground;
            Application.runInBackground = true;
            pending.Clear();
            link.MaxConnectAttempts = 8;
            link.ConnectTimeoutMS = 900;
            link.DisconnectTimeoutMS = 9000;
            link.SetConnectionData(host ? "127.0.0.1" : Address, Port, host ? "0.0.0.0" : null);
            manager.NetworkConfig.ConnectionApproval = true;
            manager.NetworkConfig.ConnectionData = Encoding.ASCII.GetBytes(Header + Code);
            manager.ConnectionApprovalCallback = Approve;
            manager.OnClientConnectedCallback += Connected;
            manager.OnClientDisconnectCallback += Dropped;
            manager.OnTransportFailure += Failed;
            bool began = host ? manager.StartHost() : manager.StartClient();
            if (!began || !manager.IsListening)
            {
                Close();
                return Error(host ? Bind : Offline);
            }
            if (host)
            {
                var prefab = Resources.Load<GameObject>("RaceWire");
                if (!prefab)
                {
                    Close();
                    return Error(Setup);
                }
                var obj = Object.Instantiate(prefab);
                obj.GetComponent<NetworkObject>().Spawn();
                if (!wire)
                {
                    Object.Destroy(obj);
                    Close();
                    return Error(Setup);
                }
                wire.CreateRoom(CurrentDriver(), game.format, game.raceLight);
                announced = linked = true;
            }
            game.menus.Select();
            return true;
        }

        bool Error(string reason)
        {
            Message = reason;
            return false;
        }

        public void ClearMessage() => Message = "";

        // The address and room invitation are ephemeral. No credentials,
        // personal identifiers or profile contents travel in this handshake.
        void Approve(
            NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response
        )
        {
            string reason = null;
            ulong id = request.ClientNetworkId;
            response.CreatePlayerObject = false;
            response.Pending = false;
            if (id != NetworkManager.ServerClientId)
            {
                var data = request.Payload;
                var prefix = Header;
                string proof = data != null && data.Length <= 64 ? Encoding.ASCII.GetString(data) : "";
                if (!proof.StartsWith(prefix, StringComparison.Ordinal))
                    reason = Version;
                else if (proof != prefix + Code)
                    reason = Wrong;
                else if (!wire || Grid.state != RoundState.Open)
                    reason = Locked;
                else if (Grid.count + pending.Count >= Lineup.Capacity)
                    reason = Full;
                else
                    pending[id] = Time.realtimeSinceStartupAsDouble + ConnectLimit;
            }
            response.Approved = reason == null;
            response.Reason = reason ?? "";
        }

        void Connected(ulong id)
        {
            if (!Active)
                return;
            if (Host && id != NetworkManager.ServerClientId)
            {
                pending.Remove(id);
                if (!wire || !wire.Accept(id))
                    manager.DisconnectClient(id, Locked);
            }
            else
                linked = true;
        }

        void Failed() => failure = Host ? Bind : Hardware;

        void Dropped(ulong id)
        {
            if (!Active)
                return;
            if (Host && id != NetworkManager.ServerClientId)
            {
                pending.Remove(id);
                if (wire && wire.IsSpawned)
                    wire.Depart(id);
                return;
            }
            failure = manager.DisconnectReason switch
            {
                Full => Full,
                Locked => Locked,
                Wrong => Wrong,
                Version => Version,
                Setup => Setup,
                _ => linked ? Lost : Offline,
            };
        }

        internal void Adopt(RaceWire instance)
        {
            if (Active && !wire)
                wire = instance;
        }

        DriverCard CurrentDriver()
        {
            int id = game.career.selected;
            return DriverCard.From(Name, id, game.career.outfits[id]);
        }

        public void Update()
        {
            if (!Active)
                return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (failure == null && (!manager.IsListening || manager.ShutdownInProgress))
                failure = linked ? Lost : Offline;
            if (failure == null && !Joined && now > deadline)
                failure = Offline;
            if (failure != null)
            {
                string note = failure;
                Close();
                game.Switch(Page.Multiplayer);
                Message = note;
                return;
            }
            if (Host && pending.Count > 0)
            {
                ulong expired = 0;
                foreach (var pair in pending)
                    if (pair.Value < now)
                    {
                        expired = pair.Key;
                        break;
                    }
                if (expired != 0)
                    pending.Remove(expired);
            }
            if (!Joined)
                return;
            if (!announced)
            {
                announced = true;
                Choose(false);
                game.menus.Select();
            }
            if (Grid.mode != game.format)
                game.format = Grid.mode;
            if (Grid.light != game.raceLight)
                game.SetRaceLight(Grid.light);
            wire.Poll(game);
        }

        public void Choose(bool ready)
        {
            if (Joined && Grid.state == RoundState.Open)
                wire.OfferRpc(Grid.revision, CurrentDriver(), ready);
        }

        public void StartRound()
        {
            if (!Host || !Joined || pending.Count > 0 || !wire.Begin())
            {
                game.Say("Wait for two drivers and all ready lights");
            }
        }

        public void Change(RaceMode mode, Sun light)
        {
            if (Host && Joined)
                wire.Rules(mode, light);
        }

        public void Close()
        {
            if (!Active)
                return;
            Active = linked = announced = Host = false;
            pending.Clear();
            if (manager)
            {
                manager.OnClientConnectedCallback -= Connected;
                manager.OnClientDisconnectCallback -= Dropped;
                manager.OnTransportFailure -= Failed;
                manager.ConnectionApprovalCallback = null;
                if (manager.IsListening && !manager.ShutdownInProgress)
                    manager.Shutdown();
                manager.NetworkConfig.ConnectionData = Array.Empty<byte>();
            }
            wire = null;
            Application.runInBackground = wasBackground;
        }
    }
}
