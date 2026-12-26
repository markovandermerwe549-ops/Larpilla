using Unity.Services.CloudCode.Apis.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace LarpillaCloud
{
    public sealed class Startup : ICloudCodeSetup { public void Setup(ICloudCodeConfig config) => config.AddGameApiClient(); }

    /// <summary>
    /// The only authority on rights, bans and trophies. Every function acts for the signed-in caller; nothing a client
    /// sends is believed about who they are.
    /// </summary>
    public sealed class Module
    {
        const byte Moderator = 1, Staff = 2;
        const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789", People = "larp-friends", Reports = "larp-reports", Audit = "larp-audit";
        public static Func<long> Now = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>Signs a host's challenge: this account, these rights, valid for two minutes, good for that one door.</summary>
        [CloudCodeFunction("IssuePass")]
        public async Task<string> IssuePass(IExecutionContext c, IGameApiClient api, string challenge)
        {
            if (string.IsNullOrEmpty(challenge) || challenge.Length > 64) throw new ArgumentException("bad challenge");
            var store = new Store(c, api); var a = await store.AccountOf(c.PlayerId!); return Convert.ToBase64String(PassWriter.Sign(await store.SigningKey(), c.PlayerId!, challenge, a.Rights, a.Unlocks | 1u, (uint)(Now() + 120), a.BannedUntil));
        }

        /// <summary>Records a trophy. The game decides when one is due, so the server only stops it being absurd: known rules, one at a time.</summary>
        [CloudCodeFunction("Earn")]
        public async Task<long> Earn(IExecutionContext c, IGameApiClient api, long rule)
        {
            var store = new Store(c, api); var a = await store.AccountOf(c.PlayerId!); if (rule < 1 || rule > 5 || Now() - a.LastEarned < 20) return a.Unlocks;
            a.Unlocks |= 1u << (int)rule; a.LastEarned = Now(); await store.Save(c.PlayerId!, a); return a.Unlocks;
        }

        [CloudCodeFunction("Report")]
        public async Task<string> Report(IExecutionContext c, IGameApiClient api, string target, string reason)
        {
            if (string.IsNullOrEmpty(target) || target.Length > 64 || target == c.PlayerId || !new[] { "Harassment", "HateSpeech", "Cheating", "InappropriateName", "Other" }.Contains(reason)) return "IGNORED";
            var store = new Store(c, api); var me = await store.AccountOf(c.PlayerId!); long day = Now() / 86400; if (me.ReportDay != day) { me.ReportDay = day; me.ReportsToday = 0; } if (me.ReportsToday >= 10) return "LIMIT"; me.ReportsToday++; await store.Save(c.PlayerId!, me);
            var file = await store.Shared<ReportFile>(Reports, target) ?? new ReportFile(); if (file.By.Contains(c.PlayerId!)) return "OK"; // one voice each
            file.Count++; file.Reasons[reason] = file.Reasons.GetValueOrDefault(reason) + 1; file.By.Add(c.PlayerId!); if (file.By.Count > 200) file.By.RemoveAt(0); file.Last = Now(); await store.Share(Reports, target, file); return "OK";
        }

        /// <summary>Moderators suspend players; only staff may touch moderators. Zero hours lifts it. Everything is written down.</summary>
        [CloudCodeFunction("Suspend")]
        public async Task<string> Suspend(IExecutionContext c, IGameApiClient api, string target, long hours)
        {
            var store = new Store(c, api); var me = await store.AccountOf(c.PlayerId!); if (me.Rights == 0) throw new UnauthorizedAccessException("moderators only"); if (target == c.PlayerId || hours < 0) return "IGNORED";
            var them = await store.AccountOf(target); if (them.Rights != 0 && (me.Rights & Staff) == 0) throw new UnauthorizedAccessException("staff only");
            long most = (me.Rights & Staff) != 0 ? 24 * 3650 : 24 * 7; them.BannedUntil = hours == 0 ? 0 : (uint)(Now() + Math.Min(hours, most) * 3600); await store.Save(target, them); await store.Share(Audit, $"{Now()}-{target}", new { by = c.PlayerId, target, hours }); return "OK";
        }

        [CloudCodeFunction("Grant")]
        public async Task<string> Grant(IExecutionContext c, IGameApiClient api, string target, long rights)
        {
            var store = new Store(c, api); if (((await store.AccountOf(c.PlayerId!)).Rights & Staff) == 0) throw new UnauthorizedAccessException("staff only");
            var a = await store.AccountOf(target); a.Rights = (byte)(rights & (Moderator | Staff)); if ((a.Rights & Staff) != 0) a.Unlocks |= 1u << 6; await store.Save(target, a); await store.Share(Audit, $"{Now()}-{target}", new { by = c.PlayerId, target, rights }); return "OK";
        }

        [CloudCodeFunction("News")] public async Task<string> News(IExecutionContext c, IGameApiClient api) => await new Store(c, api).Shared<string>("larp-news", "text") ?? "";

        [CloudCodeFunction("FriendCode")]
        public async Task<string> FriendCode(IExecutionContext c, IGameApiClient api)
        {
            var store = new Store(c, api); var a = await store.AccountOf(c.PlayerId!); if (a.FriendCode.Length > 0) return a.FriendCode;
            string code; do code = new string(Enumerable.Range(0, 8).Select(_ => Letters[RandomNumberGenerator.GetInt32(Letters.Length)]).ToArray()); while (await store.Shared<Card>(People, code) != null);
            a.FriendCode = code; await store.Share(People, code, new Card { Player = c.PlayerId! }); await store.Save(c.PlayerId!, a); return code;
        }

        public sealed class Presence { public string code { get; set; } = ""; public string name { get; set; } = ""; public string room { get; set; } = ""; public bool online { get; set; } }
        /// <summary>I am here; how are my friends? Only people who have added each other can see each other.</summary>
        [CloudCodeFunction("Hello")]
        public async Task<List<Presence>> Hello(IExecutionContext c, IGameApiClient api, string name, string room, string[] friends)
        {
            var store = new Store(c, api); string mine = await FriendCode(c, api); friends = friends.Where(f => f.Length == 8 && f.All(Letters.Contains)).Distinct().Take(24).ToArray();
            await store.Share(People, mine, new Card { Player = c.PlayerId!, Name = Short(name, 12), Room = Short(room, 10), At = Now(), Friends = friends }); var list = new List<Presence>();
            foreach (var card in await Task.WhenAll(friends.Select(async f => (code: f, card: await store.Shared<Card>(People, f))))) if (card.card != null && card.card.Friends.Contains(mine)) { bool on = Now() - card.card.At < 150; list.Add(new Presence { code = card.code, name = card.card.Name, online = on, room = on ? card.card.Room : "" }); }
            return list;
        }
        static string Short(string s, int n) { s = new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()); return s.Length > n ? s[..n] : s; }
    }
}
