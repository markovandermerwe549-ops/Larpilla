using System;
using System.Collections.Generic;
using Larpilla.Arena;
using Larpilla.GameModes;
using Larpilla.Maps;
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
    /// others, and hands the Grid over to the host while a room is open.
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
            player.Teleported += () => teleported = true; PlayerProfile.Changed += OnProfile; Passport.Decided += OnDecided; Passport.Changed += OnPassport; Throwable.Taken += OnTaken; Throwable.Dropped += OnDropped; wired = true;
        }
        void OnDestroy()
        {
            if (Instance == this) { Instance = null; voice?.Dispose(); } if (!wired) return;
            PlayerProfile.Changed -= OnProfile; Passport.Decided -= OnDecided; Passport.Changed -= OnPassport; Throwable.Taken -= OnTaken; Throwable.Dropped -= OnDropped;
            if (network != null) { network.OnServerStarted -= OnStarted; network.OnClientStarted -= OnStarted; network.OnClientConnectedCallback -= OnConnected; network.OnClientDisconnectCallback -= OnDisconnected; network.OnClientStopped -= OnStopped; network.OnTransportFailure -= OnFailure; }
        }

        // ---- opening and closing -----------------------------------------------------------------------------------

        /// <summary>Must be called before the connection starts, by whoever is about to start it.</summary>
        public void Prepare(RoomRules roomRules, string accountId)
        {
            rules = roomRules; rules.OwnerKey = Passport.OwnerKey; rules.Book = Passport.Book; leaving = false; lastReason = ""; var p = PlayerProfile.Current;
            network.NetworkConfig.ConnectionData = new JoinTicket { Desktop = !player.IsVR, AccountId = accountId ?? "", Name = p.name, FurR = (byte)p.furR, FurG = (byte)p.furG, FurB = (byte)p.furB, Outfit = Cosmetics.Closet.Mine.Export(), ClaimedUnlocks = p.unlocks, Level = (ushort)LevelNow, Key = Passport.PublicKey, Decree = Passport.Mine?.Raw ?? Array.Empty<byte>() }.Pack();
        }

        static int LevelNow => Savings.Level;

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
            Client = new RoomClient(link.SendUp) { Seal = Passport.Seal }; link.Client = Client; Client.Decreed += raw => Passport.Book.Offer(raw);
            Client.Challenged += OnChallenged; Client.Welcomed += OnWelcomed; Client.PlayerJoined += c => { AddOther(c); Remind(); }; Client.LooksChanged += c => { if (others.TryGetValue(c.Slot, out var o)) o.Dress(c); else if (c.Slot == Client.Slot) AboutMe(c); PeopleChanged?.Invoke(); }; Client.Spoke += voice.Said; Client.PlayerLeft += (c, why) => { voice.Forget(c.Slot); RemoveOther(c.Slot); PeopleChanged?.Invoke(); };
            Client.GridChanged += ApplyGrid; Client.Raised += GridView.Raise; Client.Fired += GridView.Fire; Client.PropChanged += OnPropChanged; Client.PropSpawned += (s, kind) => SandboxToys.Spawn(kind, s.Id, s.Position, s.Rotation); Client.PropRemoved += SandboxToys.Remove; Client.Placed += (to, yaw) => player.Teleport(to, yaw); Client.RodSeen += (c, s) => { if (others.TryGetValue(c.Slot, out var o)) o.ShowRod(s); }; Client.PetSeen += (c, s) => { if (others.TryGetValue(c.Slot, out var o)) o.Pet.Show(s); }; Client.Moved += _ => PeopleChanged?.Invoke();
        }
        async void OnChallenged(string challenge) { var asked = Client; byte[] pass = Array.Empty<byte>(); var (proof, crown) = Passport.Prove(challenge); if (asked.WantsPass) try { pass = await Prove(challenge) ?? pass; } catch (Exception e) { Debug.LogWarning("Could not get a pass: " + e.Message); } if (Client == asked && Client != null) Client.Answer(pass, proof, crown); }
        void MakeHost()
        {
            if (link.Host != null) return; link.Host = new RoomHost(link, rules ?? new RoomRules(), WorldFacts.Shipped, Computer.TerminalView.Filter, Environment.TickCount) { Clear = InSight };
            link.Host.HostBanned += d => { lastReason = RoomHost.Banned(d, DateTimeOffset.UtcNow.ToUnixTimeSeconds()); network.Shutdown(); };
        }

        /// <summary>The code was typed while already in a room: the host may know at once.</summary>
        void OnPassport() { if (!IsOpen || !Passport.IsOwner || Client.Me.Rank == Rank.Owner || Client.Challenge.Length == 0) return; var (proof, crown) = Passport.Prove(Client.Challenge); Client.Answer(Array.Empty<byte>(), proof, crown); }
        /// <summary>Somebody gave this player a role, or took their voice away. They should know.</summary>
        void AboutMe(PlayerCard c)
        {
            if (c.Label != role) { role = c.Label; if (role.Length > 0) { Tell("YOU ARE NOW " + role + "!", new Color32(c.TagR, c.TagG, c.TagB, 255)); Audio.Sfx.Play("treasure", player.eyes.transform.position, 0.7f, 1.1f, 6f); } }
            if (c.Silenced != hushed) { hushed = c.Silenced; Tell(hushed ? "NOBODY CAN HEAR YOU NOW" : "YOU CAN TALK AGAIN", hushed ? Palette.Alarm : Palette.Teal); }
        }
        static void Tell(string text, Color color) { var t = FindAnyObjectByType<Toast>(); if (t != null) t.Show(text, color, 4.5f); }
        void OnDecided(Decree d) { if (IsOpen) Client.SendDecrees(new[] { d }); }
        /// <summary>The owner gave somebody a role while they were away: now they are here, and hear of it.</summary>
        void Remind() { if (!IsOpen || !Passport.IsOwner) return; foreach (var c in Client.Cards) if (c != null && c.Slot != Client.Slot && Passport.Book.Find(c.Key) is Decree d && (d.Rank != c.Rank || d.Rank == Rank.Custom && (d.Label != c.Label || d.R != c.TagR || d.G != c.TagG || d.B != c.TagB))) Client.SendDecrees(new[] { d }); }
        /// <summary>Whether a bullet could fly from one point to another. A host who is not in the arena has no walls to ask.</summary>
        static bool InSight(Vector3 a, Vector3 b) => MapStreamer.Instance == null || !MapStreamer.Instance.IsReady(GridPresenter.Map) || !UnityEngine.Physics.Linecast(a, b, Layers.Solid, QueryTriggerInteraction.Ignore);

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
            bool had = Client != null; if (had) Table.Sit(null); string why = string.IsNullOrEmpty(lastReason) ? (leaving ? "" : "THE HOST LEFT") : lastReason;
            link?.Close(); link = null; Client = null; waiting.Clear(); foreach (int s in new List<int>(others.Keys)) RemoveOther(s); SandboxToys.Clear();
            foreach (var t in new List<Throwable>(Throwable.Everything)) if (t.Remote) t.Free();
            GridPresenter.NetworkInCharge = false; SandboxToys.Request = null; SandboxToys.ClearRequest = null;
            if (had && !leaving && why.Length > 0 && why != "THE HOST LEFT" && why != "CONNECTION LOST") Tell(why, Palette.Alarm); // shown the door
            if (had) Closed?.Invoke(leaving, why); PeopleChanged?.Invoke();
        }

        void OnWelcomed()
        {
            foreach (var c in Client.Cards) if (c != null && c.Slot != Client.Slot) AddOther(c);
            GridPresenter.NetworkInCharge = true; GridView.LocalId = (ulong)(Client.Slot + 1); GridView.Go = grid => Client?.Go(grid); GridView.UseHand = left => Client?.UseHand(left); GridView.Shoot = s => Client?.Shoot(s); GridView.Reload = () => Client?.Reload();
            GridView.NameOf = id => id >= 1 && id <= RoomHost.Seats && Client?.Cards[(int)id - 1] is PlayerCard c ? c.Name : "SOMEBODY"; SandboxToys.Request = (kind, at) => Client?.SpawnProp(kind, at); SandboxToys.ClearRequest = () => Client?.ClearProps();
            Table.Sit(Client); Client.SendDecrees(Passport.Book.ToSpread(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 40)); Remind(); OnPassport(); role = Client.Me.Label; hushed = false; ApplyGrid(); Opened?.Invoke(); PeopleChanged?.Invoke();
        }

        void ApplyGrid() { if (IsOpen) GridView.Apply(Client.Grid, Client.Winner, Client.NextGame); }

        void AddOther(PlayerCard c) { if (!Client.Joined || c.Slot == Client.Slot) return; RemoveOther(c.Slot); var o = Instantiate(remotePrefab, transform); o.name = c.Name; o.Bind(c, Client.MotionOf(c.Slot)); others[c.Slot] = o; PeopleChanged?.Invoke(); }
        void RemoveOther(int slot) { if (others.TryGetValue(slot, out var o)) { others.Remove(slot); if (o != null) Destroy(o.gameObject); } }
        /// <summary>After blocking or unblocking someone.</summary>
        public void Redress() { foreach (var o in others.Values) o.Dress(o.Card); PeopleChanged?.Invoke(); }

        void OnProfile() { if (!IsOpen) return; var p = PlayerProfile.Current; var me = Client.Me; var worn = Cosmetics.Closet.Mine.Export(); bool same = me.Name == p.name && me.FurR == p.furR && me.FurG == p.furG && me.FurB == p.furB; for (int i = 0; same && i < worn.Length; i++) same = worn[i] == me.Outfit[i]; if (!same) looksDue = Time.time + 0.4f; }
        float looksDue, petAsked; string role = ""; bool hushed; PetLook petTold; RoomClient petTo;
        /// <summary>Another pet, another hat, another name: everybody should know. Said once, whatever the host makes of it.</summary>
        void AboutPet() { if (Time.time < petAsked) return; petAsked = Time.time + 0.5f; if (petTo != Client) { petTo = Client; petTold = default; } var l = Pets.PetKeeper.Look; if (l.Same(petTold)) return; petTold = l; looksDue = Time.time + 0.2f; }

        // ---- every frame -------------------------------------------------------------------------------------------

        void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime; Passport.Tick(now); voice.Tick(player); if (link == null) return;
            link.Pump(now); Host?.Tick(now, dt); if (!IsOpen) return;
            Client.Tick(dt); GridView.NextGame = Client.NextGame;
            pingClock -= dt; if (pingClock <= 0f) { pingClock = 1f; Client.SendPing(now); }
            AboutPet(); if (looksDue > 0f && Time.time > looksDue) { looksDue = 0f; var p = PlayerProfile.Current; Client.SendLooks(p.name, p.furR, p.furG, p.furB, Cosmetics.Closet.Mine.Export(), LevelNow, Pets.PetKeeper.Look); }
            Vector3 me = player.Body != null ? player.Body.HeadPosition : Vector3.zero; float space = GridView.Local.InGrid ? 0f : PlayerProfile.Current.settings.personalSpace * 0.1f; foreach (var o in others.Values) o.Tick(now, dt, me, space);
            if (player.Body != null) Touches(now);
        }

        void LateUpdate()
        {
            if (!IsOpen || player.Body == null) return; float dt = Time.unscaledDeltaTime;
            poseClock += dt; if (poseClock >= PoseRate) { poseClock = Mathf.Min(poseClock - PoseRate, PoseRate); var s = player.avatar.Pose; s.Time = Time.unscaledTime; s.Teleported = teleported; teleported = false; Client.SendPose(s); }
            propClock += dt; if (propClock >= 1f / 15f) { propClock = 0f; foreach (var t in Throwable.Everything) if (!t.Remote && mine.Contains(t.id)) { bool still = !t.HeldHere && t.Body.IsSleeping(); Client.MoveProp(StateOf(t), still); if (still) mine.Remove(t.id); if (still) break; } }
        }

        /// <summary>A high five is felt.</summary>
        void Touches(float now)
        {
            foreach (var o in others.Values)
            {
                if (!o.HasPose || now < touchReady[o.Card.Slot] || (o.Pose.Head - player.Body.HeadPosition).sqrMagnitude > 9f) continue;
                bool left = Reach(player.Body.Left.Position, o.Pose), right = Reach(player.Body.Right.Position, o.Pose); if (!left && !right) continue;
                touchReady[o.Card.Slot] = now + 0.35f; player.Input.Rumble(left, 0.25f, 0.03f); if (Five(player.Body.Left.Position, o.Pose) || Five(player.Body.Right.Position, o.Pose)) { touchReady[o.Card.Slot] = now + 2f; player.Input.Rumble(left, 0.9f, 0.08f); Audio.Sfx.Play("slap", left ? player.Body.Left.Position : player.Body.Right.Position, 0.8f); Savings.Career.Count(Economy.Stat.HighFives); }
            }
        }
        static bool Five(Vector3 hand, in RigSnapshot s) => hand.y > s.Head.y - 0.25f && ((hand - s.Left).sqrMagnitude < 0.02f || (hand - s.Right).sqrMagnitude < 0.02f);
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
