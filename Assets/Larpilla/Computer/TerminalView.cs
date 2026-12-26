using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.GameModes;
using Larpilla.Moderation;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Computer
{
    /// <summary>The physical computer: a glass screen, 47 keys you really press, and the game behind it.</summary>
    public sealed class TerminalView : MonoBehaviour, ITerminalHost
    {
        [Tooltip("Centre of the glass, +Z toward the player.")] public Transform screen;
        [Tooltip("Centre of the key bed, +Z out of the keys, +Y away from the player.")] public Transform keyBed;
        public Mesh keycap;
        public Material keyMaterial;
        public AudioSource hum;

        const float Pitch = 0.047f;
        Terminal terminal;
        LarpText text;
        int drawn = -1;
        float refresh;
        static NameFilter filter;

        public static NameFilter Filter => filter ??= new NameFilter(Resources.Load<TextAsset>("NameFilter").bytes);

        void Start()
        {
            terminal = new Terminal(this);
            text = LarpText.Create(screen, "", new Vector3(-0.262f, 0.0f, 0.004f), 0.0225f, Palette.Phosphor, Align.Left, Face.Mono);
            BuildKeys();
            ModeView.Changed += Dirty; Services.Session.Changed += Dirty; PlayerProfile.Changed += Dirty;
        }
        void OnDestroy() { ModeView.Changed -= Dirty; Services.Session.Changed -= Dirty; PlayerProfile.Changed -= Dirty; }
        void Dirty() => drawn = -1;

        void BuildKeys()
        {
            string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL-", "ZXCVBNM_" };
            float[] shift = { 0f, 0.25f, 0.5f, 0.9f };
            for (int r = 0; r < rows.Length; r++)
                for (int i = 0; i < rows[r].Length; i++) { char c = rows[r][i]; Key(c.ToString(), new Vector2(-0.335f + (i + shift[r]) * Pitch, (1.5f - r) * Pitch), 1f, Palette.Bone, Palette.Ink, KeyCode2.Character, c); }
            float x = 0.245f;
            Key("DELETE", new Vector2(x, 1.5f * Pitch), 1.9f, Palette.Alarm, Palette.Bone, KeyCode2.Delete); Key("ENTER", new Vector2(x, 0.5f * Pitch), 1.9f, Palette.Teal, Palette.Bone, KeyCode2.Enter);
            Key("\u2191", new Vector2(x - 0.0225f, -0.5f * Pitch), 0.95f, Palette.Steel, Palette.Bone, KeyCode2.Up); Key("\u2193", new Vector2(x + 0.0225f, -0.5f * Pitch), 0.95f, Palette.Steel, Palette.Bone, KeyCode2.Down);
            for (int o = 0; o < 3; o++) Key("OPTION " + (o + 1), new Vector2(x + 2.02f * Pitch, (1.5f - o) * Pitch), 1.9f, Palette.Hazard, Palette.Ink, (KeyCode2)((int)KeyCode2.Option1 + o));
        }

        void Key(string label, Vector2 at, float wide, Color color, Color ink, KeyCode2 code, char c = '\0')
        {
            var g = new GameObject("Key " + label); g.transform.SetParent(keyBed, false); g.transform.localPosition = UiKit.At(at); g.layer = gameObject.layer;
            var cap = new GameObject("Cap", typeof(MeshFilter), typeof(MeshRenderer)); cap.transform.SetParent(g.transform, false); cap.layer = g.layer;
            var size = new Vector3(Pitch * wide * 0.92f, Pitch * 0.92f, 0.02f);
            cap.GetComponent<MeshFilter>().sharedMesh = keycap != null ? keycap : UiKit.Slab(size);
            if (keycap != null) cap.transform.localScale = new Vector3(wide, 1f, 1f);
            var rend = cap.GetComponent<MeshRenderer>(); rend.sharedMaterial = keyMaterial != null ? keyMaterial : Resources.Load<Material>("M_Panel"); UiKit.Paint(rend, color, 0.12f);
            var rest = new Vector3(0f, 0f, 0.016f);
            var t = LarpText.Create(cap.transform, label, new Vector3(0f, 0f, 0.0118f), label.Length > 1 ? 0.0125f : 0.022f, ink);
            if (keycap != null) t.transform.localScale = new Vector3(1f / wide, 1f, 1f);
            var b = g.AddComponent<PressButton>(); b.size = new Vector3(size.x, size.y, 0.026f); b.cap = cap.transform; b.sound = "key"; b.SetRest(rest);
            b.Pressed += () => { terminal.Press(code, c); if (code == KeyCode2.Enter) Sfx.Play("beep", transform.position, 0.4f, 1f, 6f); };
        }

        void Update()
        {
            refresh -= Time.deltaTime;
            bool live = terminal.Page == TerminalPage.Voice || terminal.Page == TerminalPage.Room || terminal.Page == TerminalPage.Friends;
            if (refresh > 0f || (drawn == terminal.Version && !live)) return;
            Camera eye = Camera.main;
            if (eye != null && (eye.transform.position - screen.position).sqrMagnitude > 64f) return; // nobody can read it from there
            refresh = live ? 0.12f : 0.03f;
            drawn = terminal.Version;
            text.Text = terminal.Render();
        }

        // ---- ITerminalHost ------------------------------------------------------------------------------------------

        static PlayerProfile P => PlayerProfile.Current;
        public string PlayerName => P.name;
        public NameProblem TrySetName(string name) { var bad = Filter.Check(name); if (bad == NameProblem.None) { P.name = name; PlayerProfile.Touch(); } return bad; }
        public (int r, int g, int b) Fur { get => (P.furR, P.furG, P.furB); set { P.furR = value.r; P.furG = value.g; P.furB = value.b; PlayerProfile.Touch(); if (LocalPlayer.Instance != null) LocalPlayer.Instance.avatar.SetFur(P.Fur); } }
        public bool InRoom => Services.Session.InRoom; public bool RoomIsPrivate => Services.Session.IsPrivate; public bool IsBusy => Services.Session.IsBusy; public bool IsRoomHost => Services.Session.IsHost;
        public string RoomCode => Services.Session.Code; public int PlayerCount => Services.Session.PlayerCount; public int MaxPlayers => Services.Session.MaxPlayers; public string ConnectionStatus => Services.Session.Status; public int Ping => Services.Session.Ping;
        public void JoinPrivate(string code) => Services.Session.JoinPrivate(code); public void JoinPublic() => Services.Session.JoinPublic(); public void LeaveRoom() => Services.Session.Leave();
        public GameModeId Mode => ModeView.Mode; public bool TrySetMode(GameModeId mode) => ModeView.Choose(mode);
        public IReadOnlyList<string> Regions => Services.Session.Regions; public int Region { get => Services.Session.Region; set { Services.Session.Region = value; P.region = value; PlayerProfile.Touch(); } }
        public GameSettings Settings => P.settings; public void SettingsChanged() { P.settings.Clamp(); PlayerProfile.Touch(); }
        public float MicLevel => Services.Voice.LocalLevel; public string PlayerId => Services.Account.PlayerId; public string FriendCode => Services.Social.FriendCode;
        readonly List<FriendInfo> friends = new List<FriendInfo>();
        public IReadOnlyList<FriendInfo> Friends { get { friends.Clear(); foreach (var (name, online, room) in Services.Social.Friends) friends.Add(new FriendInfo(name, online, online && !string.IsNullOrEmpty(room))); return friends; } }
        public void AddFriend(string code) => Services.Social.Add(code); public void JoinFriend(int index) => Services.Social.Join(index);
        readonly string[] stats = new string[5];
        public IReadOnlyList<string> PlayerStats { get { stats[0] = "TAGS            " + P.tags; stats[1] = "ROUNDS SURVIVED " + P.survived; stats[2] = "LAPS            " + P.laps; stats[3] = "BEST LAP        " + (P.bestLap > 0f ? ModePresenter.Clock(P.bestLap) : "-"); stats[4] = "CLIMBED         " + (int)P.metresClimbed + " M"; return stats; } }
        public string News => Services.Account.News; public string Version => Application.version;
    }
}
