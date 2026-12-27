using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Larpilla.Networking;
using Larpilla.Room;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace Larpilla.Online
{
    /// <summary>
    /// Finding each other: public rooms by version and hardware, private rooms by code, and getting back in when a connection
    /// drops or the host leaves. Built for how people really play: they close the game without leaving, take the headset off
    /// while hosting, start at the same moment, and sit on networks that block game traffic.
    /// </summary>
    public sealed class SessionService : ISessionService
    {
        enum Goal { None, Public, Private }
        const int Retries = 5; const float Patience = 12f, LookForCompany = 18f, Rest = 30f;
        readonly NetRoom room; readonly List<string> regions = new List<string> { "Automatic" }; readonly List<string> regionIds = new List<string> { null }; readonly RSAParameters key;
        /// <summary>Rooms whose host did not answer, and until when to pass them by. Unity forgets a silent room after half a minute.</summary>
        readonly Dictionary<string, float> dead = new Dictionary<string, float>();
        /// <summary>The last room we were in for each code, and when. Its name is where everybody who lost it meets again.</summary>
        readonly Dictionary<string, (string id, float at)> last = new Dictionary<string, (string, float)>();
        ISession session; Goal goal; string code = "", refusal; int attempt, ticket; bool busy, tidied, webSockets, moving, heard; float lookAt; Task running = Task.CompletedTask;

        public bool Available => true; public bool InRoom => room.IsOpen; public bool IsPrivate => room.IsOpen && room.Client.Private; public bool IsBusy => busy; public bool IsHost => room.IsOpen && room.IsHost;
        public string Code => room.IsOpen ? room.Client.Code : ""; public string Status { get; private set; } = "ONLINE";
        public int PlayerCount => room.IsOpen ? room.Client.Count : 1; public int MaxPlayers => RoomHost.Seats; public int Ping => room.IsOpen ? Mathf.RoundToInt(room.Client.Ping * 1000f) : 0;
        public IReadOnlyList<string> Regions => regions; public int Region { get; set; }
        public event Action Changed;

        public SessionService(NetRoom room, string publicKey) { this.room = room; key = PlayerPass.ParseKey(publicKey); room.Opened += () => { attempt = 0; lookAt = Time.unscaledTime + LookForCompany; Say("CONNECTED"); }; room.Closed += OnClosed; }
        void Say(string s) { Status = s; Changed?.Invoke(); }

        public async Task LoadRegions() { try { foreach (var r in await RelayService.Instance.ListRegionsAsync()) { regions.Add(string.IsNullOrEmpty(r.Description) ? r.Id : r.Description); regionIds.Add(r.Id); } } catch (Exception e) { Debug.Log("Regions could not be listed: " + e.Message); } if (Region >= regions.Count) Region = 0; Changed?.Invoke(); }

        public void JoinPublic() { if (goal == Goal.Public && busy) return; goal = Goal.Public; attempt = 0; _ = Go(); }
        public void JoinPrivate(string c) { c = RoomCode.Clean(c); if (!RoomCode.IsValid(c)) { Say("CODES HAVE 4 TO 10 CHARACTERS"); return; } if (goal == Goal.Private && busy && c == code) return; goal = Goal.Private; code = c; attempt = 0; _ = Go(); }
        public void Leave() { goal = Goal.None; ticket++; busy = false; room.Leave(); running = Task.WhenAll(running, Abandon()); Say("ONLINE"); }
        bool Recent(string print, out string id) { bool known = last.TryGetValue(print, out var l) && Time.unscaledTime - l.at < 150f; id = known ? l.id : ""; return known; }
        bool Silent(string id) => dead.TryGetValue(id, out float until) && Time.unscaledTime < until;

        // Rooms are only shared with builds and hardware they can play fairly with.
        static string Pool => Player.LocalPlayer.Instance != null && !Player.LocalPlayer.Instance.IsVR ? "desk" : "vr";
        static string Build => "v" + JoinTicket.ProtocolVersion;
        /// <summary>Private codes are never published; only this fingerprint is, so rooms can be found by people who know the code.</summary>
        static string Fingerprint(string c) => Hash("larpilla/" + Build + "/" + c);
        static string Hash(string of) { using var sha = SHA256.Create(); var h = sha.ComputeHash(Encoding.UTF8.GetBytes(of)); var b = new StringBuilder(); for (int i = 0; i < 12; i++) b.Append(h[i].ToString("x2")); return b.ToString(); }

        // ---- getting in --------------------------------------------------------------------------------------------

        /// <summary>One go at reaching the current goal. A newer wish always wins, but waits its turn, because Unity's kit holds one room at a time.</summary>
        async Task Go()
        {
            int mine = ++ticket; var before = running; var done = new TaskCompletionSource<bool>(); running = done.Task; busy = true; refusal = null; bool isPrivate = goal == Goal.Private; string trouble = null;
            Say(attempt > 0 ? $"RECONNECTING {attempt}/{Retries}" : isPrivate ? "JOINING " + code : moving ? "FOUND SOMEBODY" : "FINDING A ROOM"); moving = false;
            try
            {
                await before; if (mine != ticket) return;
                await Quiet();
                await Abandon(); if (mine != ticket) return; if (!tidied) { await LeaveLeftovers(); tidied = true; if (mine != ticket) return; }
                string print = isPrivate ? Fingerprint(code) : ""; Ready(isPrivate);
                var got = await FindOrOpen(isPrivate, print); if (mine != ticket) { await Drop(got); return; }
                session = got; last[print] = (got.Id, Time.unscaledTime); PlayerPrefs.SetString(Hosted, got.IsHost ? got.Id : ""); got.RemovedFromSession += OnRemoved; got.Deleted += OnRemoved; if (!room.IsOpen) Say("SAYING HELLO"); heard = Services.LocalNetwork;
                for (float until = Time.unscaledTime + Patience; mine == ticket && session == got && refusal == null && Time.unscaledTime < until && !(room.IsOpen && heard); await Task.Yield()) heard |= room.ReachesRelay;
                if (mine != ticket || session != got || refusal != null) return; // somebody wanted something else, the room closed, or the door was shut in our face
                if (!heard) throw new BlockedException();
                else if (!room.IsOpen) { dead[got.Id] = Time.unscaledTime + 90f; trouble = "NOBODY ANSWERED"; }
            }
            catch (Exception e) { Debug.LogWarning("Could not join: " + e.Message); if (e.Message.Contains(AlreadyIn)) tidied = false; if (e is FullException || e is BannedException) refusal = e.Message; if (e is BlockedException || webSockets && !heard) { trouble = webSockets ? "THIS NETWORK BLOCKS ONLINE PLAY" : "TRYING ANOTHER WAY"; webSockets = !webSockets; } else trouble = Explain(e); }
            finally { done.TrySetResult(true); if (mine == ticket) { busy = false; Changed?.Invoke(); } }
            if (mine != ticket) return; if (refusal != null) await Refused(refusal); else if (trouble != null) await Again(trouble);
        }

        /// <summary>Nothing may still be running when the next connection starts, or Unity's kit takes the old one for the new and nobody ever answers.</summary>
        async Task Quiet() { if (room.IsOpen || room.network.IsListening) room.Leave(); while (room.network.IsListening || room.network.ShutdownInProgress) await Task.Yield(); }
        void Ready(bool isPrivate)
        {
            room.transport.UseWebSockets = webSockets;
            room.Prepare(new RoomRules { Private = isPrivate, Code = isPrivate ? code : "", RoomId = Guid.NewGuid().ToString("N"), AllowDesktop = isPrivate || Pool == "desk", RequirePass = !isPrivate && key.Modulus != null, ServerKey = key }, AuthenticationService.Instance.PlayerId);
        }

        static NetworkOptions Wires(bool web) => new NetworkOptions { RelayProtocol = web ? RelayProtocol.WSS : RelayProtocol.DTLS };
        /// <summary>Unity's relay does not hear us. Many schools and hotels only let web traffic out, so the next try dresses up as that.</summary>
        sealed class BlockedException : Exception { public BlockedException() : base("the relay did not answer") { } }
        sealed class FullException : Exception { public FullException() : base("THAT ROOM IS FULL") { } }
        sealed class BannedException : Exception { public BannedException(string why) : base(why) { } }
        static List<FilterOption> Suitable(bool isPrivate, string print)
        {
            var f = new List<FilterOption> { new FilterOption(FilterField.StringIndex2, Build, FilterOperation.Equal), isPrivate ? new FilterOption(FilterField.StringIndex5, print, FilterOperation.Equal) : new FilterOption(FilterField.StringIndex1, Pool, FilterOperation.Equal) };
            if (!isPrivate) f.Add(new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater)); return f; // a friend's full room is worth knowing about
        }
        /// <summary>The fullest room first and then the oldest, so that everybody looking ends up in the same place.</summary>
        static async Task<IList<ISessionInfo>> Look(bool isPrivate, string print) => (await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions { Count = 10, FilterOptions = Suitable(isPrivate, print), SortOptions = new List<SortOption> { new SortOption(SortOrder.Ascending, SortField.AvailableSlots), new SortOption(SortOrder.Ascending, SortField.CreationTime) } })).Sessions;

        async Task<ISession> FindOrOpen(bool isPrivate, string print)
        {
            var rooms = (await Look(isPrivate, print)).Where(s => !Silent(s.Id)).ToList();
            foreach (var s in rooms.Where(s => s.AvailableSlots > 0).Take(2)) { try { return await Enter(s.Id, Recent(print, out string old) && old == s.Id); } catch (SessionException e) when (e.Error != SessionError.RateLimitExceeded) { Debug.Log("That room did not work out: " + e.Message); if (!heard) throw new BlockedException(); dead[s.Id] = Time.unscaledTime + 90f; last[print] = (s.Id, Time.unscaledTime); await Quiet(); Ready(isPrivate); } }
            if (Passport.Banned(out string why)) throw new BannedException(why); // they may knock, in case they were forgiven, but not open rooms
            if (isPrivate && rooms.Any(s => s.AvailableSlots == 0)) throw new FullException(); // not a second room under the same code
            string region = Region > 0 && Region < regionIds.Count ? regionIds[Region] : null, pool = isPrivate ? "private" : Pool; SessionProperty Open(string value, PropertyIndex index) => new SessionProperty(value, VisibilityPropertyOptions.Public, index);
            var options = new SessionOptions { Name = isPrivate ? "private" : "public", MaxPlayers = RoomHost.Seats, IsPrivate = false, SessionProperties = new Dictionary<string, SessionProperty> { ["pool"] = Open(pool, PropertyIndex.String1), ["build"] = Open(Build, PropertyIndex.String2), ["room"] = Open(print, PropertyIndex.String5) } }.WithNetworkOptions(Wires(webSockets));
            options = Services.LocalNetwork ? options.WithDirectNetwork() : options.WithRelayNetwork(region);
            // People who start at the same moment, or have just lost the same room, all arrive at the same name for the new one and meet there.
            string name = "larp-" + Hash((isPrivate ? print : Pool + Build) + "/" + (Recent(print, out string lost) ? lost : (DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 120).ToString())); room.transport.MaxConnectAttempts = 12;
            try { return await MultiplayerService.Instance.CreateOrJoinSessionAsync(name, options); } catch (SessionException e) when (!isPrivate && e.Error != SessionError.RateLimitExceeded) { Debug.Log("Opening a room of our own instead: " + e.Message); await Quiet(); Ready(isPrivate); return await MultiplayerService.Instance.CreateSessionAsync(options); }
        }

        const string AlreadyIn = "already a member";
        const string Hosted = "Larpilla.Hosted";
        async Task<ISession> Enter(string id, bool wasThere)
        {
            async Task<ISession> Knock()
            {
                heard = Services.LocalNetwork; room.transport.MaxConnectAttempts = wasThere ? 5 : 12; // a room that just dropped us is probably gone
                var knock = MultiplayerService.Instance.JoinSessionByIdAsync(id, new JoinSessionOptions().WithNetworkOptions(Wires(webSockets))); while (!knock.IsCompleted) { heard |= room.ReachesRelay; await Task.Yield(); } return await knock;
            }
            try { return await Knock(); } catch (SessionException e) when (e.Message.Contains(AlreadyIn)) { await LobbyService.Instance.RemovePlayerAsync(id, AuthenticationService.Instance.PlayerId); await Quiet(); Ready(goal == Goal.Private); return await Knock(); }
        }

        /// <summary>If the game was closed without leaving, the old room still counts us in and will not let us in twice.</summary>
        async Task LeaveLeftovers()
        {
            string mine = PlayerPrefs.GetString(Hosted, ""); if (mine.Length > 0) dead[mine] = Time.unscaledTime + 90f; // it was running on this headset, so nobody is home
            try { foreach (string id in await LobbyService.Instance.GetJoinedLobbiesAsync()) { try { var old = await LobbyService.Instance.GetLobbyAsync(id); if (old.Data != null && old.Data.TryGetValue("room", out var of)) last[of.Value ?? ""] = (id, Time.unscaledTime); if (old.HostId == AuthenticationService.Instance.PlayerId) await LobbyService.Instance.DeleteLobbyAsync(id); else await LobbyService.Instance.RemovePlayerAsync(id, AuthenticationService.Instance.PlayerId); Debug.Log("Left an old room that still counted us in."); } catch (LobbyServiceException e) { Debug.Log("An old room would not let go: " + e.Message); } } }
            catch (Exception e) { Debug.Log("Old rooms could not be checked: " + e.Message); }
        }

        /// <summary>Call every frame. Somebody alone in a room keeps an eye out for a better one, so two people who each opened their own still meet.</summary>
        public async void Tick()
        {
            if (busy || session == null || !room.IsOpen || !room.IsHost || room.Client.Count > 1 || Time.unscaledTime < lookAt) return; lookAt = Time.unscaledTime + LookForCompany * UnityEngine.Random.Range(0.8f, 1.3f); int mine = ticket; string own = session.Id;
            try
            {
                var all = await Look(goal == Goal.Private, goal == Goal.Private ? Fingerprint(code) : ""); if (mine != ticket || busy || !room.IsOpen || room.Client.Count > 1) return; var me = all.FirstOrDefault(s => s.Id == own);
                if (me != null && all.Any(s => s.Id != own && !Silent(s.Id) && s.AvailableSlots > 0 && (s.AvailableSlots < me.AvailableSlots || s.AvailableSlots == me.AvailableSlots && s.Created < me.Created))) { moving = true; attempt = 0; await Go(); }
            }
            catch (Exception e) { Debug.Log("Could not look for company: " + e.Message); }
        }

        // ---- getting out, and back in ------------------------------------------------------------------------------

        static string Explain(Exception e) => e is SessionException s && s.Error == SessionError.RateLimitExceeded ? "TOO MANY TRIES. WAIT A MOMENT" : Application.internetReachability == NetworkReachability.NotReachable ? "NO INTERNET CONNECTION" : "COULD NOT CONNECT";
        /// <summary>A room without its host is no use to anyone, so the host takes it down. Whoever was in it meets again in a new one.</summary>
        static async Task Drop(ISession s) { try { if (s.IsHost) await s.AsHost().DeleteAsync(); else await s.LeaveAsync(); } catch (Exception) { /* it may already be gone */ } }
        async Task Abandon() { var s = session; session = null; if (s == null) return; s.RemovedFromSession -= OnRemoved; s.Deleted -= OnRemoved; await Drop(s); }
        /// <summary>Unity says the room is gone, which can reach us before the connection itself drops.</summary>
        async void OnRemoved() { if (session == null) return; session = null; if (busy || goal == Goal.None) return; ticket++; if (room.IsOpen) room.Leave(); await Again("THE HOST LEFT"); }

        async void OnClosed(bool meant, string why)
        {
            bool lost = why == "THE HOST LEFT" || why == "CONNECTION LOST"; if (meant || goal == Goal.None) return;
            if (busy) { if (!lost) refusal = why; return; } // Go is watching and decides
            ticket++; if (lost) await Again(why); else await Refused(why);
        }
        /// <summary>Told to go: say why, and do not come straight back.</summary>
        async Task Refused(string why) { goal = Goal.None; await Abandon(); Say(why); }

        /// <summary>Tries again with growing pauses. After the host leaves, whoever gets there first opens the room again.</summary>
        async Task Again(string why)
        {
            if (goal == Goal.None) return; bool rest = attempt >= Retries; if (rest && goal == Goal.Private) { goal = Goal.None; await Abandon(); Say(why); return; }
            attempt = rest ? 0 : attempt + 1; int mine = ++ticket; Say(why); float until = Time.unscaledTime + (rest ? Rest : Mathf.Min(8f, 0.6f * (1 << attempt))) * UnityEngine.Random.Range(0.8f, 1.2f); while (Time.unscaledTime < until) await Task.Yield();
            if (mine == ticket && goal != Goal.None) await Go();
        }
    }
}
