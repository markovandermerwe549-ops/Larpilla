using System;
using System.Collections.Generic;
using Larpilla.GameModes;
using Larpilla.Moderation;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using UnityEngine;

namespace Larpilla.Networking
{
    /// <summary>
    /// Joins the room logic to the game: starts and stops the connection, sends this player's movement, draws the
    /// others, and hands the round over to the host while a room is open.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class NetRoom : MonoBehaviour
    {
        public static NetRoom Instance { get; private set; }
        public NetworkManager network; public UnityTransport transport; public LocalPlayer player; public RemotePlayer remotePrefab;

        public RoomHost Host => link?.Host;
        public RoomClient Client { get; private set; }
        public NetLink Link => link;
        public bool IsOpen => Client != null && Client.Joined;
        public bool IsHost => network != null && network.IsServer;
        /// <summary>Whether Unity's relay has answered us. Without that nobody can reach us, however fine things look from here.</summary>
        public bool ReachesRelay => network != null && network.IsListening && transport.GetNetworkDriver().IsCreated && transport.GetNetworkDriver().GetRelayConnectionStatus() == RelayConnectionStatus.Established;
        public IReadOnlyDictionary<int, RemotePlayer> Others => others;
        /// <summary>Gets a challenge signed by the backend. Set by the online services; empty means no proof.</summary>
        public Func<string, System.Threading.Tasks.Task<byte[]>> Prove = _ => System.Threading.Tasks.Task.FromResult(Array.Empty<byte>());
        /// <summary>We are in: the host has let us through and told us who is here.</summary>
        public event Action Opened;
        /// <summary>The room is gone. True when we meant to leave; the text says why otherwise.</summary>
        public event Action<bool, string> Closed;
        public event Action PeopleChanged;

        const float PoseRate = 1f / InterestPolicy.FullRate;
        readonly Dictionary<int, RemotePlayer> others = new Dictionary<int, RemotePlayer>();
        readonly Dictionary<ulong, PlayerCard> waiting = new Dictionary<ulong, PlayerCard>();
        readonly float[] touchReady = new float[RoomHost.Seats + 1];
        NetLink link; RoomRules rules; float poseClock, pingClock, propClock; bool teleported, leaving, wired; string lastReason = "";

        void Awake() { if (Instance != null) { Instance.player = player; player.Teleported += () => Instance.teleported = true; Destroy(gameObject); return; } // the scene was loaded again: the connection stays, the player is new
            Instance = this; Services.Roster = new NetRoster(this); Services.Diagnostics = new NetDiagnostics(this); Services.Voice = voice = new RoomVoice(this); }
        RoomVoice voice;
        void Start()
        {
            transport.ConnectTimeoutMS = 1000; transport.MaxConnectAttempts = 12; transport.DisconnectTimeoutMS = 10000; // half a minute of a frozen friend is too long
            network.NetworkConfig.ConnectionApproval = true; network.NetworkConfig.EnableSceneManagement = false; network.NetworkConfig.ForceSamePrefabs = false; network.NetworkConfig.PlayerPrefab = null;
            network.ConnectionApprovalCallback = Approve; network.OnServerStarted += OnStarted; network.OnClientStarted += OnStarted; network.OnClientConnectedCallback += OnConnected; network.OnClientDisconnectCallback += OnDisconnected; network.OnClientStopped += OnStopped; network.OnTransportFailure += OnFailure;
            player.Teleported += () => teleported = true; PlayerProfile.Changed += OnProfile; Throwable.Taken += OnTaken; Throwable.Dropped += OnDropped; wired = true;
        }
        void OnDestroy()
        {
            if (Instance == this) { Instance = null; voice?.Dispose(); } if (!wired) return;
            PlayerProfile.Changed -= OnProfile; Throwable.Taken -= OnTaken; Throwable.Dropped -= OnDropped;
            if (network != null) { network.OnServerStarted -= OnStarted; network.OnClientStarted -= OnStarted; network.OnClientConnectedCallback -= OnConnected; network.OnClientDisconnectCallback -= OnDisconnected; network.OnClientStopped -= OnStopped; network.OnTransportFailure -= OnFailure; }
        }

        // ---- opening and closing -----------------------------------------------------------------------------------

        /// <summary>Must be called before the connection starts, by whoever is about to start it.</summary>
        public void Prepare(RoomRules roomRules, string accountId)
        {
            rules = roomRules; leaving = false; lastReason = ""; var p = PlayerProfile.Current;
            network.NetworkConfig.ConnectionData = new JoinTicket { Desktop = !player.IsVR, AccountId = accountId ?? "", Name = p.name, FurR = (byte)p.furR, FurG = (byte)p.furG, FurB = (byte)p.furB, Outfit = Cosmetics.Closet.Mine.Export(), ClaimedUnlocks = p.unlocks }.Pack();
        }

        /// <summary>A room on the local network, for testing without any online service.</summary>
        public bool StartLocal(bool host, string address = "127.0.0.1", ushort port = 7777)
        {
            if (network.IsListening) return false;
            Prepare(new RoomRules { RoomId = "local", Code = "LOCAL", Private = true, TrustClaims = true }, "local-" + Guid.NewGuid().ToString("N").Substring(0, 10));
            transport.SetConnectionData(host ? "0.0.0.0" : address, port, "0.0.0.0"); return host ? network.StartHost() : network.StartClient();
        }

        public void Leave() { leaving = true; if (network != null && network.IsListening) network.Shutdown(); else Finish(); }

        void OnStarted()
        {
            if (Client != null) return; // a host starts twice: once as server, once as client
            link ??= new NetLink(network); link.Open(); MakeClient(); if (network.IsServer) MakeHost();
        }
        void MakeClient()
        {
            Client = new RoomClient(link.SendUp); link.Client = Client;
            Client.Challenged += OnChallenged; Client.Welcomed += OnWelcomed; Client.PlayerJoined += AddOther; Client.LooksChanged += c => { if (others.TryGetValue(c.Slot, out var o)) o.Dress(c); PeopleChanged?.Invoke(); }; Client.Spoke += voice.Said; Client.PlayerLeft += (c, why) => { voice.Forget(c.Slot); RemoveOther(c.Slot); PeopleChanged?.Invoke(); };
            Client.ModeChanged += ApplyMode; Client.Raised += ModeView.Raise; Client.PropChanged += OnPropChanged; Client.PropSpawned += (s, kind) => SandboxToys.Spawn(kind, s.Id, s.Position, s.Rotation); Client.PropRemoved += SandboxToys.Remove; Client.Pulled += to => player.Teleport(to, player.Body.Yaw.eulerAngles.y); Client.VarChanged += (v, n) => { if (v == RoomVar.GravityTenths) GravityZone.Tenths = n; };
        }
        async void OnChallenged(string challenge) { var asked = Client; byte[] pass = Array.Empty<byte>(); try { pass = await Prove(challenge) ?? pass; } catch (Exception e) { Debug.LogWarning("Could not get a pass: " + e.Message); } if (Client == asked && Client != null) Client.Answer(pass); }
        void MakeHost() { if (link.Host == null) link.Host = new RoomHost(link, rules ?? new RoomRules(), WorldFacts.Shipped, Computer.TerminalView.Filter, Environment.TickCount); }

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            link ??= new NetLink(network); MakeHost(); bool self = request.ClientNetworkId == NetworkManager.ServerClientId; // the host's own request comes first, before anything has started
            var card = Host.Approve(request.Payload, self, out string refusal);
            if (card == null && self) { Debug.LogWarning("The host's own ticket was refused: " + refusal); card = new PlayerCard { Host = true, Name = PlayerProfile.Current.name }; }
            response.Approved = card != null; response.Reason = refusal; response.CreatePlayerObject = false; if (card != null) waiting[request.ClientNetworkId] = card;
        }

        void OnConnected(ulong id) { if (network.IsServer && waiting.TryGetValue(id, out var card)) { waiting.Remove(id); Host.Greet(id, card, Time.unscaledTime); } }
        void OnDisconnected(ulong id) { if (network.IsServer) { waiting.Remove(id); Host?.Drop(id); } else lastReason = Said(network.DisconnectReason); }
        /// <summary>What a host tells someone on purpose is written in capitals. Everything else is Netcode explaining that the line went dead, in ever new words.</summary>
        public static string Said(string why) => string.IsNullOrEmpty(why) ? "" : why.StartsWith("[") || why != why.ToUpperInvariant() ? "CONNECTION LOST" : why;
        void OnFailure() => lastReason = "CONNECTION LOST";
        void OnStopped(bool wasHost) => Finish();

        void Finish()
        {
            bool had = Client != null; string why = string.IsNullOrEmpty(lastReason) ? (leaving ? "" : "THE HOST LEFT") : lastReason;
            link?.Close(); link = null; Client = null; waiting.Clear(); foreach (int s in new List<int>(others.Keys)) RemoveOther(s); SandboxToys.Clear();
            foreach (var t in new List<Throwable>(Throwable.Everything)) if (t.Remote) t.Free();
            ModePresenter.NetworkInCharge = false; ModeBoard.Ballot = null; GravityZone.Request = v => GravityZone.Tenths = v; GravityZone.Tenths = 2; SandboxToys.Request = null; SandboxToys.ClearRequest = null;
            if (had) Closed?.Invoke(leaving, why); PeopleChanged?.Invoke();
        }

        void OnWelcomed()
        {
            foreach (var c in Client.Cards) if (c != null && c.Slot != Client.Slot) AddOther(c);
            ModePresenter.NetworkInCharge = true; ModeView.LocalId = (ulong)(Client.Slot + 1); ModeView.TouchedPlayer = Client.ReportTouch; ModeView.TouchedLava = () => Client?.Report(WorldReport.Lava); ModeView.Caught = () => { };
            ModeView.ReachedCheckpoint = i => Client?.Report(WorldReport.Checkpoint, i); ModeView.CompletedObjective = i => Client?.Report(WorldReport.Objective, i); ModeView.Choose = m => { Client?.Vote(m); return IsHost && Client != null && Client.Private; };
            ModeView.NameOf = id => id >= 1 && id <= RoomHost.Seats && Client?.Cards[(int)id - 1] is PlayerCard c ? c.Name : "SOMEBODY"; GravityZone.Request = v => Client?.SetVar(RoomVar.GravityTenths, v); SandboxToys.Request = (kind, at) => Client?.SpawnProp(kind, at); SandboxToys.ClearRequest = () => Client?.ClearProps();
            ApplyMode(); Opened?.Invoke(); PeopleChanged?.Invoke();
        }

        void ApplyMode() { if (!IsOpen) return; ModeView.Apply(Client.Mode, Client.Phase, Client.Remaining, Client.Round, Client.Progress, Client.Goal, Client.Flags, Client.Players, Client.Held, Client.SpeedFactor); ModeBoard.Ballot = Client.Ballot; }

        void AddOther(PlayerCard c) { if (!Client.Joined || c.Slot == Client.Slot) return; RemoveOther(c.Slot); var o = Instantiate(remotePrefab, transform); o.name = c.Name; o.Bind(c, Client.MotionOf(c.Slot)); others[c.Slot] = o; PeopleChanged?.Invoke(); }
        void RemoveOther(int slot) { if (others.TryGetValue(slot, out var o)) { others.Remove(slot); if (o != null) Destroy(o.gameObject); } }
        /// <summary>After blocking or unblocking someone.</summary>
        public void Redress() { foreach (var o in others.Values) o.Dress(o.Card); PeopleChanged?.Invoke(); }

        void OnProfile() { if (!IsOpen) return; var p = PlayerProfile.Current; var me = Client.Me; var worn = Cosmetics.Closet.Mine.Export(); bool same = me.Name == p.name && me.FurR == p.furR && me.FurG == p.furG && me.FurB == p.furB; for (int i = 0; same && i < worn.Length; i++) same = worn[i] == me.Outfit[i]; if (!same) looksDue = Time.time + 0.4f; }
        float looksDue;

        // ---- every frame -------------------------------------------------------------------------------------------

        void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime; voice.Tick(player); if (link == null) return;
            link.Pump(now); Host?.Tick(now, dt); if (!IsOpen) return;
            Client.Tick(dt); ModeView.Remaining = Client.Remaining; if (Client.Mode == GameModeId.Horror) { var c = Client.Creature; Maps.Understudy.Feed = (c.mood, c.position, c.yaw); }
            pingClock -= dt; if (pingClock <= 0f) { pingClock = 1f; Client.SendPing(now); }
            if (looksDue > 0f && Time.time > looksDue) { looksDue = 0f; var p = PlayerProfile.Current; Client.SendLooks(p.name, p.furR, p.furG, p.furB, Cosmetics.Closet.Mine.Export()); }
            Vector3 me = player.Body != null ? player.Body.HeadPosition : Vector3.zero; float space = PlayerProfile.Current.settings.personalSpace * 0.1f; foreach (var o in others.Values) o.Tick(now, dt, me, space);
            if (player.Body != null) Touches(now);
        }

        void LateUpdate()
        {
            if (!IsOpen || player.Body == null) return; float dt = Time.unscaledDeltaTime;
            poseClock += dt; if (poseClock >= PoseRate) { poseClock = Mathf.Min(poseClock - PoseRate, PoseRate); var s = player.avatar.Pose; s.Time = Time.unscaledTime; s.Teleported = teleported; teleported = false; Client.SendPose(s); }
            propClock += dt; if (propClock >= 1f / 15f) { propClock = 0f; foreach (var t in Throwable.Everything) if (!t.Remote && mine.Contains(t.id)) { bool still = !t.HeldHere && t.Body.IsSleeping(); Client.MoveProp(StateOf(t), still); if (still) mine.Remove(t.id); if (still) break; } }
        }

        void Touches(float now)
        {
            foreach (var o in others.Values)
            {
                if (!o.HasPose || now < touchReady[o.Card.Slot] || (o.Pose.Head - player.Body.HeadPosition).sqrMagnitude > 9f) continue;
                bool left = Reach(player.Body.Left.Position, o.Pose), right = Reach(player.Body.Right.Position, o.Pose); if (!left && !right) continue;
                touchReady[o.Card.Slot] = now + 0.35f; Client.ReportTouch(o.Card.Id); player.Input.Rumble(left, 0.25f, 0.03f);
            }
        }
        static bool Reach(Vector3 hand, in RigSnapshot s) { Vector3 d = Vector3.down * 0.42f; float t = Mathf.Clamp01(Vector3.Dot(hand - s.Head, d) / d.sqrMagnitude); return (hand - s.Head - d * t).sqrMagnitude < 0.1f; }

        // ---- loose things ------------------------------------------------------------------------------------------

        readonly HashSet<ushort> mine = new HashSet<ushort>();
        PropState StateOf(Throwable t) => new PropState { Id = t.id, Owner = (byte)Client.Slot, Held = t.HeldHere, LeftHand = t.HeldLeft, Position = t.transform.position, Rotation = t.transform.rotation, Velocity = t.HeldHere ? Vector3.zero : Vector3.ClampMagnitude(t.Body.linearVelocity, 29f), Spin = t.HeldHere ? Vector3.zero : Vector3.ClampMagnitude(t.Body.angularVelocity, 59f) };
        void OnTaken(Throwable t) { if (!IsOpen) return; mine.Add(t.id); Client.ClaimProp(t.id, t.HeldLeft); }
        void OnDropped(Throwable t) { if (IsOpen && mine.Contains(t.id)) Client.MoveProp(StateOf(t), true); }
        void OnPropChanged(PropState s, bool ownership)
        {
            var t = Throwable.Find(s.Id); if (t == null) return; // its map is not loaded here
            if (s.Owner == Client.Slot) return;
            mine.Remove(s.Id); if (s.Owner == PropState.Nobody) { if (t.Remote || (t.HeldHere && ownership)) t.Free(); return; } // the host may have refused our claim
            t.Show(s.Position, s.Rotation, s.Velocity);
        }
    }
}
