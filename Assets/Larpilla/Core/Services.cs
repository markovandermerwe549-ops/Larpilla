using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla
{
    /// <summary>Someone in the room, as menus see them.</summary>
    public struct RosterEntry
    {
        public ulong Id;
        /// <summary>Stable account id, used for mutes, blocks and reports.</summary>
        public string AccountId;
        public string Name;
        public Color Fur;
        public bool IsLocal, IsHost, IsStaff, Muted, Blocked, Talking;
        /// <summary>Fingerprint of their key, the role the owner gave them, and what this player may do to them because of their own.</summary>
        public string Key, Label; public Color Tag; public bool MayRemove, MaySilence, Silenced;
        public int Ping;
    }

    public enum ReportReason : byte { Harassment, HateSpeech, Cheating, InappropriateName, Other }

    public interface ISessionService
    {
        /// <summary>False while the game has no way to reach other players.</summary>
        bool Available { get; }
        bool InRoom { get; } bool IsPrivate { get; } bool IsBusy { get; } bool IsHost { get; }
        string Code { get; } string Status { get; }
        int PlayerCount { get; } int MaxPlayers { get; } int Ping { get; }
        IReadOnlyList<string> Regions { get; } int Region { get; set; }
        event Action Changed;
        void JoinPublic(); void JoinPrivate(string code); void Leave();
    }

    public interface IRosterService
    {
        IReadOnlyList<RosterEntry> Players { get; }
        event Action Changed;
        void SetMuted(string accountId, bool muted);
        void SetBlocked(string accountId, bool blocked);
        void Report(string accountId, ReportReason reason);
        /// <summary>Host and staff only; the server checks.</summary>
        void Remove(ulong id);
        /// <summary>For moderators: nobody hears them any more, or they are heard again.</summary>
        void Silence(ulong id);
    }

    /// <summary>What the developer panel can see and do on the network.</summary>
    public interface IDiagnosticsService { string Summary { get; } IEnumerable<string> HostLog { get; } void HostLocal(); void JoinLocal(string address); void PullEveryone(Vector3 to); }

    public interface IVoiceService { float LocalLevel { get; } bool Available { get; } string Status { get; } string Details { get; } float LevelOf(string accountId); }

    public interface ISocialService
    {
        string FriendCode { get; }
        IReadOnlyList<(string name, bool online, string room)> Friends { get; }
        void Add(string code); void Join(int index);
    }

    public interface IAccountService { string PlayerId { get; } bool IsStaff { get; } bool IsModerator { get; } uint Unlocks { get; } string News { get; } event Action Changed;
        void Earn(int rule);
        void Report(string accountId, ReportReason reason);
        /// <summary>Moderators only; the backend checks. Zero hours lifts a suspension.</summary>
        void Suspend(string accountId, int hours);
    }

    /// <summary>
    /// Where systems find each other. Everything has a working offline version, so the game runs, and can be tested,
    /// with no network, no account and no headset.
    /// </summary>
    public static class Services
    {
        /// <summary>Tests set this so that nothing they do ever reaches the real servers.</summary>
        public static bool StayOffline;
        /// <summary>Development only: rooms are found online as usual, but the players' machines talk straight to each other.</summary>
        public static bool LocalNetwork;
        /// <summary>Development only: hum this many hertz instead of using a microphone.</summary>
        public static float TestTone;
        /// <summary>Lets two copies on one machine sign in as two people. Development only; empty means the usual one.</summary>
        public static string Identity = "";
        public static ISessionService Session = new OfflineSession();
        public static IRosterService Roster = new OfflineRoster();
        public static IVoiceService Voice = new OfflineVoice();
        public static ISocialService Social = new OfflineSocial();
        public static IAccountService Account = new OfflineAccount();
        public static IDiagnosticsService Diagnostics = new NoDiagnostics();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { Session = new OfflineSession(); Roster = new OfflineRoster(); Voice = new OfflineVoice(); Social = new OfflineSocial(); Account = new OfflineAccount(); Diagnostics = new NoDiagnostics(); }

        sealed class NoDiagnostics : IDiagnosticsService { public string Summary => "NO CONNECTION"; public IEnumerable<string> HostLog => Array.Empty<string>(); public void HostLocal() { } public void JoinLocal(string a) { } public void PullEveryone(Vector3 to) { } }
        sealed class OfflineSession : ISessionService
        {
            static readonly string[] Auto = { "Automatic" };
            public bool Available => false; public bool InRoom => false; public bool IsPrivate => false; public bool IsBusy => false; public bool IsHost => true;
            public string Code => ""; public string Status => "OFFLINE"; public int PlayerCount => 1; public int MaxPlayers => 16; public int Ping => 0;
            public IReadOnlyList<string> Regions => Auto; public int Region { get; set; }
            public event Action Changed { add { } remove { } }
            public void JoinPublic() { } public void JoinPrivate(string code) { } public void Leave() { }
        }
        sealed class OfflineRoster : IRosterService
        {
            public IReadOnlyList<RosterEntry> Players => Array.Empty<RosterEntry>();
            public event Action Changed { add { } remove { } }
            public void SetMuted(string a, bool m) { } public void SetBlocked(string a, bool b) { } public void Report(string a, ReportReason r) { } public void Remove(ulong id) { } public void Silence(ulong id) { }
        }
        sealed class OfflineVoice : IVoiceService { public float LocalLevel => 0f; public bool Available => false; public string Status => "VOICE OFFLINE"; public string Details => ""; public float LevelOf(string a) => 0f; }
        sealed class OfflineSocial : ISocialService { public string FriendCode => "------"; public IReadOnlyList<(string name, bool online, string room)> Friends => Array.Empty<(string, bool, string)>(); public void Add(string c) { } public void Join(int i) { } }
        sealed class OfflineAccount : IAccountService
        {
            public string PlayerId => "OFFLINE"; public bool IsStaff => Application.isEditor; public bool IsModerator => false; public uint Unlocks => PlayerProfile.Current.unlocks | 1u; public string News => "";
            public event Action Changed;
            public void Earn(int rule) { uint had = Unlocks; PlayerProfile.Current.unlocks = had | 1u << rule; if (had != Unlocks) { PlayerProfile.Touch(); Changed?.Invoke(); } }
            public void Report(string a, ReportReason r) { } public void Suspend(string a, int h) { }
        }
    }
}
