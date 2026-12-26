using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Larpilla.Networking;
using Larpilla.Player;
using Unity.Services.Authentication;
using Unity.Services.Vivox;
using UnityEngine;

namespace Larpilla.Online
{
    /// <summary>Proximity voice through Vivox. You hear people where they stand, and not at all past a shout's distance.</summary>
    public sealed class VoiceService : IVoiceService
    {
        const int Audible = 26, Conversational = 3;
        readonly NetRoom room; readonly Dictionary<string, VivoxParticipant> people = new Dictionary<string, VivoxParticipant>(); readonly GameObject ears;
        VivoxParticipant me; string channel = ""; bool ready, micOpen = true; float level, placeAt; int volume = -1;
        public bool Available => ready; public string Status { get; private set; } = "VOICE OFFLINE"; public float LocalLevel => level;
        public float LevelOf(string accountId) => people.TryGetValue(accountId, out var p) ? Level(p) : 0f;

        public VoiceService(NetRoom room) { this.room = room; ears = new GameObject("Voice Position") { hideFlags = HideFlags.HideInHierarchy }; UnityEngine.Object.DontDestroyOnLoad(ears); }

        public async Task Open()
        {
            try
            {
                if (VivoxService.Instance == null) { Status = "VOICE IS NOT SET UP"; Debug.Log("Voice chat is not switched on for this Unity Cloud project."); return; }
                await VivoxService.Instance.InitializeAsync(); VivoxService.Instance.ParticipantAddedToChannel += Added; VivoxService.Instance.ParticipantRemovedFromChannel += p => { if (!p.IsSelf) people.Remove(p.PlayerId); else me = null; };
                await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = "ape", PlayerId = AuthenticationService.Instance.PlayerId }); ready = true; Status = "VOICE READY";
                Services.Roster.Changed += Filter; if (room.IsOpen) Join(room.Client.RoomId);
            }
            catch (Exception e) { Status = "VOICE UNAVAILABLE"; Debug.LogWarning("Voice chat could not start: " + e.Message); }
        }

        public async void Join(string roomId)
        {
            if (!ready || roomId == "local") return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
            channel = "larp-" + roomId; Status = "VOICE CONNECTING";
            try { await VivoxService.Instance.JoinPositionalChannelAsync(channel, ChatCapability.AudioOnly, new Channel3DProperties(Audible, Conversational, 1f, AudioFadeModel.InverseByDistance)); Status = "VOICE ON"; }
            catch (Exception e) { channel = ""; Status = "VOICE UNAVAILABLE"; Debug.LogWarning("Could not join voice: " + e.Message); }
        }
        public async void Leave() { if (!ready || channel.Length == 0) return; channel = ""; people.Clear(); me = null; Status = "VOICE READY"; try { await VivoxService.Instance.LeaveAllChannelsAsync(); } catch (Exception e) { Debug.LogWarning(e.Message); } }

        void Added(VivoxParticipant p) { if (p.IsSelf) me = p; else { people[p.PlayerId] = p; Filter(); } }
        void Filter()
        {
            var prof = PlayerProfile.Current; bool deaf = !prof.settings.hearOthers;
            foreach (var p in people.Values) { bool quiet = deaf || Array.IndexOf(prof.muted, p.PlayerId) >= 0 || Array.IndexOf(prof.blocked, p.PlayerId) >= 0; if (quiet != p.IsMuted) { if (quiet) p.MutePlayerLocally(); else p.UnmutePlayerLocally(); } }
        }

        static float Level(VivoxParticipant p) => p == null ? 0f : Mathf.Max((float)p.AudioEnergy, p.SpeechDetected ? 0.35f + 0.35f * Mathf.PerlinNoise(Time.time * 9f, 0.5f) : 0f);

        public void Tick(LocalPlayer player)
        {
            if (!ready || player.Body == null) return; var s = PlayerProfile.Current.settings;
            bool open = channel.Length > 0 && (s.micMode == MicMode.Open || (s.micMode == MicMode.PushToTalk && player.Frame.Talk)); if (open != micOpen) { micOpen = open; if (open) VivoxService.Instance.UnmuteInputDevice(); else VivoxService.Instance.MuteInputDevice(); }
            level = micOpen ? Mathf.Lerp(level, Level(me), 1f - Mathf.Exp(-Time.deltaTime * 25f)) : 0f; player.VoiceLevel = level;
            if (volume != s.voiceVolume) { volume = s.voiceVolume; VivoxService.Instance.SetOutputDeviceVolume(volume == 0 ? -50 : Mathf.RoundToInt(Mathf.Lerp(-30f, 18f, volume / 9f))); }
            if (channel.Length == 0 || Time.unscaledTime < placeAt) return;
            placeAt = Time.unscaledTime + 0.1f; ears.transform.SetPositionAndRotation(player.eyes.transform.position, player.eyes.transform.rotation); try { VivoxService.Instance.Set3DPosition(ears, channel); } catch (Exception) { placeAt = Time.unscaledTime + 1f; } // still connecting
        }
        public void SettingsChanged() => Filter();
    }
}
