using System;
using Larpilla.Networking;
using Larpilla.Player;
using Larpilla.UI;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

namespace Larpilla.Online
{
    /// <summary>Signs in and swaps the offline services for real ones. If any of it fails, the game simply stays offline.</summary>
    public sealed class OnlineServices : MonoBehaviour
    {
        public LocalPlayer player; public NetRoom room;
        AccountService account; SocialService social; VoiceService voice; SessionService session; bool wasOpen;

        async void Start()
        {
            if (Services.StayOffline) { BootScreen.Online = "OFFLINE"; return; }
            if (string.IsNullOrEmpty(Application.cloudProjectId)) { BootScreen.Online = "OFFLINE: NO UNITY CLOUD PROJECT LINKED"; Debug.Log("LARPILLA is running offline. Link a Unity Cloud project (Edit > Project Settings > Services) for online play."); return; }
            try
            {
                for (int tries = 1; ; tries++) // the Wi-Fi may still be waking up when the game starts
                {
                    try { BootScreen.Online = "SIGNING IN"; var who = new InitializationOptions(); if (Services.Identity.Length > 0) who.SetProfile(Services.Identity); if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync(who); if (this == null) return; if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync(); break; }
                    catch (Exception e) { BootScreen.Online = "OFFLINE"; Debug.LogWarning("Signing in did not work, trying again: " + e.Message); }
                    for (float until = Time.unscaledTime + Mathf.Min(30f, tries * 5f); this != null && Time.unscaledTime < until;) await System.Threading.Tasks.Task.Yield(); if (this == null) return;
                }
                if (this == null) return;
                var key = Resources.Load<TextAsset>("ServerKey");
                account = new AccountService(); Services.Account = account; room.Prove = account.ProveAsync; session = new SessionService(room, key != null ? key.text : ""); Services.Session = session; social = new SocialService(); Services.Social = social; voice = new VoiceService(room); Services.Voice = voice; BootScreen.Online = "ONLINE";
                PlayerProfile.Changed += voice.SettingsChanged; await account.Open(); if (this == null) return; await session.LoadRegions(); if (this == null) return; _ = voice.Open(); while (!TermsPanel.Accepted || BootScreen.Showing) { await System.Threading.Tasks.Task.Yield(); if (this == null) return; } if (!session.InRoom && !session.IsBusy) session.JoinPublic(); // straight in among others, like walking into a playground, unless a code was typed first
            }
            catch (Exception e) { BootScreen.Online = "OFFLINE"; Debug.LogWarning("Online services are unavailable: " + e.Message); }
        }

        void Update()
        {
            if (voice != null) { voice.Tick(player); if (room.IsOpen != wasOpen) { wasOpen = room.IsOpen; if (wasOpen) voice.Join(room.Client.RoomId); else voice.Leave(); } }
            session?.Tick(); social?.Tick();
        }
        void OnDestroy() { if (voice != null) PlayerProfile.Changed -= voice.SettingsChanged; }
    }
}
