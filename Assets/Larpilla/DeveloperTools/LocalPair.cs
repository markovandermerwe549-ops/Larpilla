using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Larpilla.Characters;
using Larpilla.Arena;
using Larpilla.GameModes;
using Larpilla.Locomotion;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.DeveloperTools
{
    /// <summary>
    /// Several copies of the game on one machine, to test rooms for real without a headset. Development builds only.
    /// Start one with <c>-larpilla-host</c> and others with <c>-larpilla-join 127.0.0.1</c>, or all with
    /// <c>-larpilla-room CODE</c> to meet through the online services (add <c>-larpilla-direct</c> where the relay is out of reach). Each strolls about and writes down who it sees.
    /// </summary>
    public sealed class LocalPair : MonoBehaviour
    {
        string host, join, room, then, fish; bool fishing; float next, gridAt = -1f, thenAt = -1f, again; bool started, grid; LocalPlayer player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if (!Debug.isDebugBuild || Application.isEditor) return; string[] a = Environment.GetCommandLineArgs(); string Of(string key) { int i = Array.IndexOf(a, key); return i < 0 ? null : i + 1 < a.Length && !a[i + 1].StartsWith("-") ? a[i + 1] : ""; }
            string host = Of("-larpilla-host"), join = Of("-larpilla-join"), room = Of("-larpilla-room"); if (host == null && join == null && room == null) return;
            string name = Of("-larpilla-name") ?? "PAIR" + System.Diagnostics.Process.GetCurrentProcess().Id % 1000; Services.StayOffline = room == null; Services.LocalNetwork = Of("-larpilla-direct") != null; if (Of("-larpilla-hum") is string hum) Services.TestTone = float.Parse(hum, CultureInfo.InvariantCulture); if (Of("-larpilla-listen") is string for_) tones = for_.Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray(); Services.Identity = name.ToLowerInvariant();
            var p = PlayerProfile.Current; PlayerProfile.Frozen = Savings.Frozen = true; p.name = name; p.agreed = Application.version; Application.targetFrameRate = 72; var g = new GameObject("Local Pair"); DontDestroyOnLoad(g); var me = g.AddComponent<LocalPair>(); me.fish = Of("-larpilla-fish"); me.host = host; me.join = join; me.room = room; me.grid = Of("-larpilla-grid") != null; Stroll.Duel = Of("-larpilla-duel") != null; string later = Of("-larpilla-then"); if (later != null) { var part = later.Split(':'); me.thenAt = float.Parse(part[0], CultureInfo.InvariantCulture); me.then = part.Length > 1 ? part[1] : ""; }
        }

        void Update()
        {
            player = LocalPlayer.Instance; if (player == null || player.Body == null || BootScreen.Showing) return; var session = Services.Session;
            if (!started)
            {
                if (room != null && !session.Available) return; started = true; player.Drive(new Stroll(player.World, host != null ? 38f : -52f)); next = Time.unscaledTime + 0.5f;
                if (host != null) Services.Diagnostics.HostLocal(); else if (join == null) { if (room.Length > 0) session.JoinPrivate(room); else session.JoinPublic(); }
                if (grid) gridAt = Time.unscaledTime + 4f;
            }
            if (join != null && Services.Roster.Players.Count > 0) again = Time.unscaledTime + 25f; else if (join != null && Time.unscaledTime > again) { again = Time.unscaledTime + 25f; Services.Diagnostics.JoinLocal(join.Length > 0 ? join : "127.0.0.1"); } // a slow machine may miss the first try
            if (thenAt > 0f && Time.unscaledTime > thenAt) { thenAt = -1f; if (then.Length > 0) session.JoinPrivate(then); else session.Leave(); }
            if (fish != null && !fishing && Services.Roster.Players.Count > 0)
            {   // right|left and where to stand: x,y,z,yaw
                if (Travel.Here != Room.Places.Lake) { if (!Travel.OnTheWay) Travel.To(Room.Places.Lake); } else { fishing = true; var f = fish.Split(','); float F(int i) => float.Parse(f[i], CultureInfo.InvariantCulture); player.Teleport(new Vector3(F(1), F(2), F(3)), F(4)); player.Drive(new PairFisher(f[0] == "left")); }
            }
            if (gridAt > 0f && Time.unscaledTime > gridAt) { gridAt = -1f; GridPresenter.Travel(true); }
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.25f; var s = new StringBuilder("PAIR|"); string N(float f) => f.ToString("0.000", CultureInfo.InvariantCulture); string V(Vector3 v) => N(v.x) + "," + N(v.y) + "," + N(v.z);
            var people = Services.Roster.Players; s.Append(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).Append('|').Append(PlayerProfile.Current.name).Append('|').Append(people.Count).Append('|').Append(GridView.Local.InGrid ? "GRID" : "HOME").Append(' ').Append(GridView.Inside).Append(' ').Append(string.Join(",", GridView.Players.Select(p => GridView.NameOf(p.Id) + "=" + p.Score + "/" + p.Health))).Append('|').Append(session.Status).Append('|').Append(V(player.Body.HeadPosition)).Append('|');
            s.Append(string.Join(";", FindObjectsByType<ApeAvatar>(FindObjectsSortMode.None).Where(x => x != player.avatar && x.isActiveAndEnabled).Select(x => (x.transform.parent != null ? x.transform.parent.name : x.name) + ":" + V(x.Pose.Head)))); if (fish != null) s.Append("|LAKE rods ").Append(FindObjectsByType<Fishing.RodView>(FindObjectsSortMode.None).Count(r => r.isActiveAndEnabled)).Append(" lines ").Append(FindObjectsByType<Fishing.RodView>(FindObjectsSortMode.None).Count(r => r.LineOut)).Append(" fish ").Append(string.Join(" ", Fishing.FishProp.All.Select(x => x.Name.Replace(' ', '_') + ":" + x.Tag.Grams + "@" + V(x.transform.position)))).Append(" mine ").Append(Savings.Career[Economy.Stat.FishCaught] + Savings.Career[Economy.Stat.Junk]).Append(" here ").Append(Table.Client.InPlace(Room.Places.Lake)).Append(" fps ").Append(Mathf.RoundToInt(1f / Mathf.Max(0.001f, Time.smoothDeltaTime))).Append(' ').Append(Fishing.Angler.One != null ? Fishing.Angler.One.State.ToString() : ""); s.Append("|").Append(Services.Voice.Details.Replace('|', '/')).Append(Listen()); Debug.Log(s.ToString());
        }
        static float[] tones = Array.Empty<float>(); Capture.Ear ear; readonly System.Collections.Generic.List<float> sound = new System.Collections.Generic.List<float>();

        /// <summary>How strongly each tone comes through in what the player hears, against a pitch nobody hums.</summary>
        string Listen()
        {
            if (tones.Length == 0) return ""; if (ear == null) { var l = FindAnyObjectByType<AudioListener>(); if (l == null) return ""; ear = l.gameObject.AddComponent<Capture.Ear>(); }
            while (ear.Take(out var b, out int n)) for (int i = 0; i + 1 < n; i += 2) sound.Add((b[i] + b[i + 1]) * 0.5f); int m = Mathf.Min(sound.Count, AudioSettings.outputSampleRate / 4); if (m < 4000) return "";
            float Power(float hz) { double re = 0, im = 0, w = 2 * Math.PI * hz / AudioSettings.outputSampleRate; for (int i = 0; i < m; i++) { float v = sound[sound.Count - m + i] * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * i / m)); re += v * Math.Cos(w * i); im += v * Math.Sin(w * i); } return (float)(2 * Math.Sqrt(re * re + im * im) / m); }
            string s = "|HEARS " + string.Join(" ", tones.Select(t => t + "HZ:" + Power(t).ToString("0.00000", CultureInfo.InvariantCulture))) + " NOTHING:" + Power(1234f).ToString("0.00000", CultureInfo.InvariantCulture); sound.Clear(); return s;
        }

        /// <summary>Walks in circles on real virtual arms. In a duel it stands still, looks for the nearest ape and shoots at it.</summary>
        sealed class Stroll : IPlayerInput
        {
            public static bool Duel; float clock; readonly DesktopHandSimulator arms; readonly float turn; public Stroll(ILocomotionWorld world, float turn) { arms = new DesktopHandSimulator(world); this.turn = turn; }
            public bool IsVR => false; public void Rumble(bool left, float strength, float seconds) { } public void Dispose() { }
            public PlayerFrame Read(ArmLocomotionSolver body, float dt)
            {
                bool duel = Duel && Shooter.Armed; clock += dt; var f = new PlayerFrame { HeadRotation = Quaternion.identity, LeftRotation = Quaternion.identity, RightRotation = Quaternion.identity, Turn = duel ? 0f : turn * dt };
                f.Pose = arms.Tick(new DesktopIntent { Move = duel ? Vector2.zero : Vector2.up, Look = Vector3.forward, AimDistance = 0.6f, RightReach = duel }, body, dt); if (!duel) return f;
                IGridApe prey = null; float near = 99f; foreach (var a in GridApes.All) if (a.Shootable && (a.Avatar.Pose.Head - body.HeadPosition).magnitude is float d && d < near) { near = d; prey = a; } if (prey == null) return f;
                Vector3 from = body.Right.Position + Vector3.up * 0.1f, to = prey.Avatar.Pose.Head + Vector3.down * 0.25f - from; f.RightAim = f.LeftAim = f.HeadRotation = Quaternion.Inverse(body.Yaw) * Quaternion.LookRotation(to); f.RightTrigger = clock % 0.45f < 0.12f ? 1f : 0f; return f;
            }
        }
    }
}
