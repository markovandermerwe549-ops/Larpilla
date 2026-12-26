using System;
using System.Threading.Tasks;
using Larpilla.Room;
using Unity.Services.Authentication;
using UnityEngine;

namespace Larpilla.Online
{
    /// <summary>This player's standing with the backend. What it says is only shown here; hosts check the signature themselves.</summary>
    public sealed class AccountService : IAccountService
    {
        PlayerRights rights; uint unlocks = PlayerProfile.Current.unlocks | 1u;
        public string PlayerId => AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.PlayerId : "OFFLINE";
        public bool IsStaff => (rights & PlayerRights.Staff) != 0; public bool IsModerator => rights != PlayerRights.None;
        public uint Unlocks => unlocks | PlayerProfile.Current.unlocks; public string News { get; private set; } = "";
        public event Action Changed;

        /// <summary>First contact: who am I, and is there any news?</summary>
        public async Task Open() { try { Learn(await ProveAsync("hello")); News = await Cloud.TextAsync("News") ?? ""; } catch (Exception e) { Debug.Log("The backend module did not answer, so rights and trophies stay local: " + e.Message); } Changed?.Invoke(); }

        /// <summary>Answers a host's challenge with a signed pass.</summary>
        public async Task<byte[]> ProveAsync(string challenge) { if (!Cloud.Ready) return Array.Empty<byte>(); string s = await Cloud.TextAsync("IssuePass", ("challenge", challenge)); return string.IsNullOrEmpty(s) ? Array.Empty<byte>() : Convert.FromBase64String(s); }

        void Learn(byte[] pass)
        {
            if (pass.Length <= PlayerPass.SignatureBytes) return;
            var r = new NetReader(new ReadOnlySpan<byte>(pass, 0, pass.Length - PlayerPass.SignatureBytes)); if (r.Byte() != PlayerPass.Version) return;
            rights = (PlayerRights)r.Byte(); unlocks = r.UInt() | 1u; PlayerProfile.Current.unlocks |= unlocks & ~(1u << 6); PlayerProfile.Touch();
        }

        public async void Earn(int rule)
        {
            if ((Unlocks & 1u << rule) != 0) return;
            PlayerProfile.Current.unlocks |= 1u << rule; PlayerProfile.Touch(); Changed?.Invoke();
            try { unlocks = (uint)await Cloud.NumberAsync("Earn", ("rule", rule)); } catch (Exception e) { Debug.Log("Trophy kept locally for now: " + e.Message); }
        }
        public async void Report(string accountId, ReportReason reason) { try { await Cloud.TextAsync("Report", ("target", accountId), ("reason", reason.ToString())); } catch (Exception e) { Debug.LogWarning("Report not delivered: " + e.Message); } }
        public async void Suspend(string accountId, int hours) { try { await Cloud.TextAsync("Suspend", ("target", accountId), ("hours", hours)); } catch (Exception e) { Debug.LogWarning("Suspension not applied: " + e.Message); } }
    }
}
