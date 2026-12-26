using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Larpilla.GameModes;
using Larpilla.Networking;
using Larpilla.Room;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using UnityEngine;

namespace Larpilla.Online
{
    /// <summary>
    /// Finding each other: public matchmaking by mode, version, region and hardware; private rooms by code; and getting
    /// back in when a connection drops or the host leaves.
    /// </summary>
    public sealed class SessionService : ISessionService
    {
        enum Goal { None, Public, Private }
        const int Retries = 5;
        readonly NetRoom room; readonly List<string> regions = new List<string> { "Automatic" }; readonly List<string> regionIds = new List<string> { null }; readonly System.Security.Cryptography.RSAParameters key;
        ISession session; Goal goal; string code = ""; int attempt, ticket; bool busy;

        public bool InRoom => room.IsOpen; public bool IsPrivate => room.IsOpen && room.Client.Private; public bool IsBusy => busy; public bool IsHost => room.IsOpen && room.IsHost;
        public string Code => room.IsOpen ? room.Client.Code : ""; public string Status { get; private set; } = "ONLINE";
        public int PlayerCount => room.IsOpen ? room.Client.Count : 1; public int MaxPlayers => RoomHost.Seats; public int Ping => room.IsOpen ? Mathf.RoundToInt(room.Client.Ping * 1000f) : 0;
        public IReadOnlyList<string> Regions => regions; public int Region { get; set; }
        public event Action Changed;

        public SessionService(NetRoom room, string publicKey) { this.room = room; key = PlayerPass.ParseKey(publicKey); Region = PlayerProfile.Current.region; room.Opened += () => { busy = false; attempt = 0; Say("CONNECTED"); }; room.Closed += OnClosed; }
        void Say(string s) { Status = s; Changed?.Invoke(); }

        public async Task LoadRegions() { try { foreach (var r in await RelayService.Instance.ListRegionsAsync()) { regions.Add(string.IsNullOrEmpty(r.Description) ? r.Id : r.Description); regionIds.Add(r.Id); } } catch (Exception e) { Debug.Log("Regions could not be listed: " + e.Message); } if (Region >= regions.Count) Region = 0; Changed?.Invoke(); }

        public void JoinPublic() { goal = Goal.Public; attempt = 0; _ = Go(); }
        public void JoinPrivate(string c) { c = RoomCode.Clean(c); if (!RoomCode.IsValid(c)) { Say("CODES HAVE 4 TO 10 CHARACTERS"); return; } goal = Goal.Private; code = c; attempt = 0; _ = Go(); }
        public void Leave() { goal = Goal.None; ticket++; busy = false; room.Leave(); _ = Abandon(); Say("ONLINE"); }

        // Rooms are only shared with builds and hardware they can play fairly with.
        static string Pool => Player.LocalPlayer.Instance != null && !Player.LocalPlayer.Instance.IsVR ? "desk" : "vr";
        static string Build => "v" + JoinTicket.ProtocolVersion;
        /// <summary>Private codes are never published; only this fingerprint is, so rooms can be found by people who know the code.</summary>
        static string Fingerprint(string c) { using var sha = SHA256.Create(); var h = sha.ComputeHash(Encoding.UTF8.GetBytes("larpilla/" + Build + "/" + c)); var b = new StringBuilder(); for (int i = 0; i < 12; i++) b.Append(h[i].ToString("x2")); return b.ToString(); }

        async Task Go()
        {
            int mine = ++ticket; busy = true; bool isPrivate = goal == Goal.Private; Say(attempt > 0 ? $"RECONNECTING {attempt}/{Retries}" : isPrivate ? "JOINING " + code : "FINDING A ROOM");
            try
            {
                if (room.IsOpen || room.network.IsListening) { room.Leave(); while (room.network.IsListening || room.network.ShutdownInProgress) await Task.Yield(); }
                await Abandon(); if (mine != ticket) return;
                string mode = ((int)ModeView.Mode).ToString(), region = Region > 0 && Region < regionIds.Count ? regionIds[Region] : null, print = isPrivate ? Fingerprint(code) : "";
                room.Prepare(new RoomRules { Private = isPrivate, Code = isPrivate ? code : "", RoomId = Guid.NewGuid().ToString("N"), AllowDesktop = isPrivate || Pool == "desk", RequirePass = !isPrivate && key.Modulus != null, ServerKey = key, Mode = ModeView.Mode }, AuthenticationService.Instance.PlayerId);
                var options = new SessionOptions
                {
                    Name = isPrivate ? "private" : "public", MaxPlayers = RoomHost.Seats, IsPrivate = false,
                    SessionProperties = new Dictionary<string, SessionProperty>
                    {
                        ["pool"] = new SessionProperty(isPrivate ? "private" : Pool, VisibilityPropertyOptions.Public, PropertyIndex.String1), ["build"] = new SessionProperty(Build, VisibilityPropertyOptions.Public, PropertyIndex.String2),
                        ["mode"] = new SessionProperty(mode, VisibilityPropertyOptions.Public, PropertyIndex.String3), ["region"] = new SessionProperty(region ?? "any", VisibilityPropertyOptions.Public, PropertyIndex.String4), ["room"] = new SessionProperty(print, VisibilityPropertyOptions.Public, PropertyIndex.String5)
                    }
                }.WithRelayNetwork(region);

                ISession got;
                if (isPrivate) got = await JoinOrOpen(print, options);
                else
                {
                    var filters = new List<FilterOption> { new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater), new FilterOption(FilterField.StringIndex1, Pool, FilterOperation.Equal), new FilterOption(FilterField.StringIndex2, Build, FilterOperation.Equal), new FilterOption(FilterField.StringIndex3, mode, FilterOperation.Equal) };
                    if (region != null) filters.Add(new FilterOption(FilterField.StringIndex4, region, FilterOperation.Equal));
                    got = await MultiplayerService.Instance.MatchmakeSessionAsync(new QuickJoinOptions { Filters = filters, Timeout = TimeSpan.FromSeconds(6), CreateSession = true }, options);
                }
                if (mine != ticket) { await got.LeaveAsync(); return; }
                session = got; session.RemovedFromSession += OnRemoved; if (!room.IsOpen) Say("SAYING HELLO");
            }
            catch (Exception e) { Debug.LogWarning("Could not join: " + e.Message); if (mine == ticket) { busy = false; await Again(Explain(e)); } }
        }

        /// <summary>Finds the room by its code's fingerprint, or opens it. Two people typing the same new code at once still meet.</summary>
        static async Task<ISession> JoinOrOpen(string print, SessionOptions options)
        {
            var found = await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions { Count = 5, SortOptions = new List<SortOption> { new SortOption(SortOrder.Descending, SortField.CreationTime) }, FilterOptions = new List<FilterOption> { new FilterOption(FilterField.StringIndex5, print, FilterOperation.Equal), new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater) } });
            foreach (var s in found.Sessions) { try { return await MultiplayerService.Instance.JoinSessionByIdAsync(s.Id); } catch (SessionException e) { Debug.Log("That copy of the room has gone: " + e.Message); } }
            // Minutes-long buckets give everyone who lost the same host the same new id, without reusing a dying one.
            return await MultiplayerService.Instance.CreateOrJoinSessionAsync($"larp-{print}-{DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 120}", options);
        }

        static string Explain(Exception e) => e is SessionException s && s.Error == SessionError.RateLimitExceeded ? "TOO MANY TRIES. WAIT A MOMENT" : Application.internetReachability == NetworkReachability.NotReachable ? "NO INTERNET CONNECTION" : "COULD NOT CONNECT";

        async Task Abandon() { var s = session; session = null; if (s == null) return; s.RemovedFromSession -= OnRemoved; try { await s.LeaveAsync(); } catch (Exception) { /* it may already be gone */ } }
        void OnRemoved() { if (session != null) { session = null; if (room.IsOpen) room.Leave(); } }

        async void OnClosed(bool meant, string why)
        {
            busy = false; if (meant || goal == Goal.None) { if (goal != Goal.None) return; Say("ONLINE"); return; }
            bool lost = why == "THE HOST LEFT" || why == "CONNECTION LOST"; if (!lost) { goal = Goal.None; await Abandon(); Say(why); return; } // told to go: do not come straight back
            await Again(why);
        }

        /// <summary>Tries again with growing pauses. After the host leaves, whoever gets there first opens the room again.</summary>
        async Task Again(string why)
        {
            if (goal == Goal.None || attempt >= Retries) { goal = Goal.None; await Abandon(); Say(why); return; }
            attempt++; int mine = ++ticket; Say(why); float until = Time.unscaledTime + Mathf.Min(8f, 0.6f * (1 << attempt)) * UnityEngine.Random.Range(0.8f, 1.2f); while (Time.unscaledTime < until) await Task.Yield();
            if (mine == ticket && goal != Goal.None) await Go();
        }
    }
}
