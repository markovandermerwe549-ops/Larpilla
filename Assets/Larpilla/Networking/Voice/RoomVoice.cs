using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Concentus;
using Concentus.Enums;
using Larpilla.Player;
using Larpilla.Room;
using UnityEngine;

namespace Larpilla.Networking
{
    /// <summary>
    /// Proximity voice through the room's own connection: whoever is in the room can be heard, with nothing to set up. You
    /// hear people from where their head is. Speech is packed with Opus on a thread of its own, and nothing is sent, or even
    /// listened to, while the microphone is off.
    /// </summary>
    public sealed class RoomVoice : IVoiceService, IDisposable
    {
        public const int Rate = 16000, Frame = 320, Packet = Frame * 2; const int Bits = 20000; const float Audible = 26f, Hang = 0.35f;
        struct Job { public Speaker From; public int Missing; public byte[] Data; public float[] Sound; public int Number; }

        readonly NetRoom room; readonly Speaker[] speakers = new Speaker[RoomHost.Seats]; readonly BlockingCollection<Job> work = new BlockingCollection<Job>(128); readonly ConcurrentQueue<(int number, byte[] data)> packed = new ConcurrentQueue<(int, byte[])>(); readonly ConcurrentQueue<(Speaker from, float[] sound)> heard = new ConcurrentQueue<(Speaker, float[])>(); readonly Thread thread;
        AudioClip mic; int micRate, readAt, number; float[] raw = Array.Empty<float>(); float floor = 0.004f, peak = 0.03f, talkUntil, level, retryAt, toneAt; bool asked;

        public bool Available => true; public string Status { get; private set; } = "VOICE OFF"; public float LocalLevel => level;
        public float LevelOf(string accountId) { if (!room.IsOpen) return 0f; for (int i = 0; i < speakers.Length; i++) if (speakers[i] != null && room.Client.Cards[i]?.AccountId == accountId) return speakers[i].Level; return 0f; }
        /// <summary>One line per speaker for the developer panel: how loud, and how far behind.</summary>
        public string Details { get { var s = new StringBuilder(Status); for (int i = 0; i < speakers.Length; i++) if (speakers[i] != null && room.IsOpen && room.Client.Cards[i] != null) s.Append($" | {room.Client.Cards[i].Name} {speakers[i].Level:0.00} {speakers[i].Behind * 1000f:0} MS {speakers[i].Packets} PACKETS"); return s.ToString(); } }

        public RoomVoice(NetRoom room) { this.room = room; OpusCodecFactory.AttemptToUseNativeLibrary = false; thread = new Thread(Work) { IsBackground = true, Name = "Voice", Priority = System.Threading.ThreadPriority.AboveNormal }; thread.Start(); }
        public void Dispose() { Close(); for (int i = 0; i < speakers.Length; i++) Forget(i); work.CompleteAdding(); }

        // ---- the thread --------------------------------------------------------------------------------------------

        void Work()
        {
            var encoder = OpusCodecFactory.CreateEncoder(Rate, 1, OpusApplication.OPUS_APPLICATION_VOIP); encoder.Bitrate = Bits; encoder.Complexity = 3; encoder.UseVBR = true; encoder.SignalType = OpusSignal.OPUS_SIGNAL_VOICE; var space = new byte[400];
            foreach (var j in work.GetConsumingEnumerable())
            {
                try
                {
                    if (j.From == null)
                    {
                        int at = 0; for (int f = 0; f < 2; f++) { int n = encoder.Encode(j.Sound.AsSpan(f * Frame, Frame), Frame, space.AsSpan(at + 1, 180), 180); space[at] = (byte)n; at += n + 1; }
                        packed.Enqueue((j.Number, space.AsSpan(0, at).ToArray())); continue;
                    }
                    for (int m = 0; m < j.Missing; m++) { var gap = new float[Packet]; for (int f = 0; f < 2; f++) j.From.Decoder.Decode(ReadOnlySpan<byte>.Empty, gap.AsSpan(f * Frame, Frame), Frame, false); heard.Enqueue((j.From, gap)); } // the codec guesses what a lost packet said
                    var sound = new float[Packet]; for (int f = 0, at = 0; f < 2 && at < j.Data.Length; f++) { int n = j.Data[at++]; if (n == 0 || at + n > j.Data.Length) break; j.From.Decoder.Decode(j.Data.AsSpan(at, n), sound.AsSpan(f * Frame, Frame), Frame, false); at += n; }
                    heard.Enqueue((j.From, sound));
                }
                catch (Exception) { /* a damaged packet is a moment of silence, never more */ }
            }
        }

        // ---- talking -----------------------------------------------------------------------------------------------

        void Open()
        {
            if (Time.unscaledTime < retryAt) return; retryAt = Time.unscaledTime + 2f;
            if (Services.TestTone > 0f) { micRate = Rate; toneAt = Time.unscaledTime; Status = "VOICE ON"; return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            const string Permit = UnityEngine.Android.Permission.Microphone;
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(Permit)) { if (!asked) { asked = true; UnityEngine.Android.Permission.RequestUserPermission(Permit); } Status = "THE GAME MAY NOT USE THE MICROPHONE"; return; }
#endif
            if (Microphone.devices.Length == 0) { Status = "NO MICROPHONE"; return; }
            Microphone.GetDeviceCaps(null, out int low, out int high); int rate = low == 0 && high == 0 || low <= Rate && Rate <= high ? Rate : high; mic = Microphone.Start(null, true, 1, rate); if (mic == null) { Status = "THE MICROPHONE DID NOT START"; return; }
            micRate = mic.frequency; readAt = 0; Status = "VOICE ON"; asked = false;
        }
        void Close() { if (mic != null) { Microphone.End(null); UnityEngine.Object.Destroy(mic); mic = null; } micRate = 0; level = 0f; }

        void Listen(LocalPlayer player, MicMode mode, float others)
        {
            int chunk = micRate / (Rate / Packet); if (raw.Length != chunk) raw = new float[chunk]; // forty milliseconds, however the microphone counts them
            for (int turn = 0; turn < 6; turn++)
            {
                if (mic != null) { int at = Microphone.GetPosition(null), waiting = (at - readAt + mic.samples) % mic.samples; if (waiting < chunk) break; mic.GetData(raw, readAt); readAt = (readAt + chunk) % mic.samples; }
                else { if (Time.unscaledTime - toneAt < chunk / (float)micRate) break; toneAt += chunk / (float)micRate; for (int i = 0; i < chunk; i++) raw[i] = (toneAt % 1.5f < 1.2f ? 0.35f : 0f) * Mathf.Sin(2f * Mathf.PI * Services.TestTone * (float)((readAt + i) % (micRate * 10)) / micRate); readAt = (readAt + chunk) % (micRate * 10); }
                float sum = 0f; for (int i = 0; i < chunk; i++) sum += raw[i] * raw[i]; float loud = Mathf.Sqrt(sum / chunk);
                floor = loud < floor ? Mathf.Lerp(floor, loud, 0.2f) : Mathf.Lerp(floor, loud, 0.0012f); // what the room sounds like when nobody speaks
                if (loud > Mathf.Max(0.007f, floor * 2.6f) + others * 0.10f) talkUntil = Time.unscaledTime + Hang; // friends coming out of the headset's own speakers must not echo back to them
                bool talk = mode == MicMode.PushToTalk ? player.Frame.Talk : Time.unscaledTime < talkUntil; peak = Mathf.Max(loud, Mathf.Lerp(peak, 0.02f, 0.008f)); level = talk ? Openness(loud, floor, peak) : 0f; if (!talk) continue;
                var sound = new float[Packet]; if (chunk == Packet) Array.Copy(raw, sound, Packet); else { float step = chunk / (float)Packet; for (int i = 0; i < Packet; i++) { int a = (int)(i * step), b = Mathf.Max(a + 1, (int)((i + 1) * step)); float s = 0f; for (int k = a; k < b && k < chunk; k++) s += raw[k]; sound[i] = s / (b - a); } }
                work.TryAdd(new Job { Sound = sound, Number = number = (number + 1) & 0xFFFF });
            }
        }

        // ---- hearing -----------------------------------------------------------------------------------------------

        /// <summary>
        /// How far a mouth is open, 0 to 1. Measured against this person's own loudest, so whoever speaks softly or has a weak
        /// microphone opens wide as well, and falls shut between one syllable and the next.
        /// </summary>
        public static float Openness(float loud, float quiet, float loudest) => Mathf.Pow(Mathf.InverseLerp(quiet * 1.5f, Mathf.Max(loudest * 0.75f, quiet * 3f), loud), 0.6f);

        /// <summary>A packet from the host: somebody said something.</summary>
        public void Said(int slot, int no, byte[] data)
        {
            var card = room.Client.Cards[slot]; var p = PlayerProfile.Current; if (card == null || !p.settings.hearOthers || Array.IndexOf(p.muted, card.AccountId) >= 0 || Array.IndexOf(p.blocked, card.AccountId) >= 0) { speakers[slot]?.Hush(); return; }
            var s = speakers[slot] ??= new Speaker(room.transform, slot); int gap = s.Started ? (no - s.Next) & 0xFFFF : 0; if (gap > 0x8000) return; // late, and its place has been filled already
            s.Started = true; s.Next = (no + 1) & 0xFFFF; s.Packets++; work.TryAdd(new Job { From = s, Data = data, Missing = gap <= 3 ? gap : 0 });
        }
        public void Forget(int slot) { if (speakers[slot] == null) return; speakers[slot].Dispose(); speakers[slot] = null; }

        public void Tick(LocalPlayer player)
        {
            if (player == null) { if (micRate > 0) Close(); return; } // the scene is going away
            var set = PlayerProfile.Current.settings; bool open = room.IsOpen && player.Body != null;
            if (!open || set.micMode == MicMode.Off) { if (micRate > 0) Close(); level = 0f; Status = open ? "MICROPHONE OFF" : "VOICE OFF"; }
            else { if (mic != null && !Microphone.IsRecording(null)) Close(); if (micRate == 0) Open(); }
            while (heard.TryDequeue(out var h)) if (Array.IndexOf(speakers, h.from) >= 0) h.from.Play(h.sound);
            float others = 0f; for (int i = 0; i < speakers.Length; i++) { var s = speakers[i]; if (s == null) continue; if (!open) { Forget(i); continue; } bool there = room.Others.TryGetValue(i, out var o) && o.HasPose; s.Tick(there ? o.Pose.Head : player.eyes.transform.position, set.voiceVolume / 9f); others = Mathf.Max(others, s.Level / Mathf.Max(1f, there ? (o.Pose.Head - player.Body.HeadPosition).magnitude * 0.6f : 1f) * set.voiceVolume / 9f); }
            if (micRate > 0) Listen(player, set.micMode, others); while (packed.TryDequeue(out var p)) if (open) room.Client.SendVoice(p.number, p.data);
            player.VoiceLevel = level;
        }

        /// <summary>One voice in the room: its decoder, a second of sound going round, and where it comes from.</summary>
        sealed class Speaker : IDisposable
        {
            const int Loop = Rate, Ahead = Packet * 5 / 2; readonly AudioSource source; readonly AudioClip clip; readonly float[] silence = new float[Rate / 4]; int writeAt; bool playing; float lastAt; int waiting;
            public readonly IOpusDecoder Decoder = OpusCodecFactory.CreateDecoder(Rate, 1); public bool Started; public int Next, Packets; public float Level { get; private set; } public float Behind { get; private set; }

            public Speaker(Transform parent, int slot)
            {
                var g = new GameObject("Voice " + slot); g.transform.SetParent(parent, false); clip = AudioClip.Create("Voice", Loop, 1, Rate, false); source = g.AddComponent<AudioSource>(); source.clip = clip; source.loop = true; source.playOnAwake = false;
                source.spatialBlend = 1f; source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 1.8f; source.maxDistance = Audible; source.dopplerLevel = 0f; source.spread = 25f; source.reverbZoneMix = 0.3f; source.priority = 10;
            }

            public void Play(float[] sound)
            {
                float sum = 0f; foreach (float f in sound) sum += f * f; Level = Mathf.Max(Level, Mathf.Clamp01(Mathf.Sqrt(sum / sound.Length) * 7f)); lastAt = Time.unscaledTime;
                if (!playing) { if (waiting == 0) { writeAt = 0; source.Stop(); clip.SetData(new float[Loop], 0); } Put(sound); waiting += sound.Length; if (waiting < Ahead) return; waiting = 0; playing = true; source.timeSamples = 0; source.Play(); return; } // a little in hand first, so that an uneven connection still sounds smooth
                int lead = (writeAt - source.timeSamples + Loop) % Loop; if (lead > Loop / 2) { writeAt = (source.timeSamples + Ahead) % Loop; lead = Ahead; } // it ran dry
                else if (lead > Rate * 3 / 10) return; // too far behind: skip a moment to catch up
                Behind = lead / (float)Rate; Put(sound);
            }
            void Put(float[] sound) { clip.SetData(sound, writeAt); writeAt = (writeAt + sound.Length) % Loop; clip.SetData(silence, writeAt); }

            public void Tick(Vector3 at, float volume) { source.transform.position = at; source.volume = volume; Level = Mathf.MoveTowards(Level, 0f, Time.unscaledDeltaTime * 3f); if (playing && Time.unscaledTime - lastAt > 0.6f) Hush(); else if (!playing && waiting > 0 && Time.unscaledTime - lastAt > 0.3f) waiting = 0; }
            public void Hush() { if (playing) source.Stop(); playing = false; waiting = 0; Started = false; }
            public void Dispose() { if (source != null) UnityEngine.Object.Destroy(source.gameObject); if (clip != null) UnityEngine.Object.Destroy(clip); }
        }
    }
}
