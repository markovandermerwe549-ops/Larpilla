using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Larpilla.Characters;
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
        string host, join, room, then; float next, modeAt = -1f, thenAt = -1f; bool started; LocalPlayer player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if (!Debug.isDebugBuild || Application.isEditor) return; string[] a = Environment.GetCommandLineArgs(); string Of(string key) { int i = Array.IndexOf(a, key); return i < 0 ? null : i + 1 < a.Length && !a[i + 1].StartsWith("-") ? a[i + 1] : ""; }
            string host = Of("-larpilla-host"), join = Of("-larpilla-join"), room = Of("-larpilla-room"); if (host == null && join == null && room == null) return;
            string name = Of("-larpilla-name") ?? "PAIR" + System.Diagnostics.Process.GetCurrentProcess().Id % 1000; Services.StayOffline = room == null; Services.LocalNetwork = Of("-larpilla-direct") != null; Services.Identity = name.ToLowerInvariant();
            var p = PlayerProfile.Current; PlayerProfile.Frozen = true; p.name = name; p.agreed = Application.version; Application.targetFrameRate = 72; var g = new GameObject("Local Pair"); DontDestroyOnLoad(g); var me = g.AddComponent<LocalPair>(); me.host = host; me.join = join; me.room = room; string later = Of("-larpilla-then"); if (later != null) { var part = later.Split(':'); me.thenAt = float.Parse(part[0], CultureInfo.InvariantCulture); me.then = part.Length > 1 ? part[1] : ""; }
        }

        void Update()
        {
            player = LocalPlayer.Instance; if (player == null || player.Body == null || BootScreen.Showing) return; var session = Services.Session;
            if (!started)
            {
                if (room != null && !session.Available) return; started = true; player.Drive(new Stroll(player.World, host != null ? 38f : -52f)); next = Time.unscaledTime + 0.5f;
                if (host != null) Services.Diagnostics.HostLocal(); else if (join != null) Services.Diagnostics.JoinLocal(join.Length > 0 ? join : "127.0.0.1"); else if (room.Length > 0) session.JoinPrivate(room); else session.JoinPublic();
                if (host != null && Enum.TryParse(host, true, out GameModeId mode)) { wanted = mode; modeAt = Time.unscaledTime + 6f; }
            }
            if (thenAt > 0f && Time.unscaledTime > thenAt) { thenAt = -1f; if (then.Length > 0) session.JoinPrivate(then); else session.Leave(); }
            if (modeAt > 0f && Time.unscaledTime > modeAt) { modeAt = -1f; ModeView.Choose(wanted); }
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.25f; var s = new StringBuilder("PAIR|"); string N(float f) => f.ToString("0.000", CultureInfo.InvariantCulture); string V(Vector3 v) => N(v.x) + "," + N(v.y) + "," + N(v.z);
            var people = Services.Roster.Players; s.Append(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).Append('|').Append(PlayerProfile.Current.name).Append('|').Append(people.Count).Append('|').Append(ModeView.Mode).Append(' ').Append(ModeView.Phase).Append(' ').Append(ModeView.Local.Role).Append('|').Append(session.Status).Append('|').Append(V(player.Body.HeadPosition)).Append('|');
            s.Append(string.Join(";", FindObjectsByType<ApeAvatar>(FindObjectsSortMode.None).Where(x => x != player.avatar && x.isActiveAndEnabled).Select(x => (x.transform.parent != null ? x.transform.parent.name : x.name) + ":" + V(x.Pose.Head)))); Debug.Log(s.ToString());
        }
        GameModeId wanted;

        /// <summary>Walks in circles on real virtual arms.</summary>
        sealed class Stroll : IPlayerInput
        {
            readonly DesktopHandSimulator arms; readonly float turn; public Stroll(ILocomotionWorld world, float turn) { arms = new DesktopHandSimulator(world); this.turn = turn; }
            public bool IsVR => false; public void Rumble(bool left, float strength, float seconds) { } public void Dispose() { }
            public PlayerFrame Read(ArmLocomotionSolver body, float dt) { var f = new PlayerFrame { HeadRotation = Quaternion.identity, LeftRotation = Quaternion.identity, RightRotation = Quaternion.identity, Turn = turn * dt }; f.Pose = arms.Tick(new DesktopIntent { Move = Vector2.up, Look = Vector3.forward, AimDistance = 3f }, body, dt); return f; }
        }
    }
}
