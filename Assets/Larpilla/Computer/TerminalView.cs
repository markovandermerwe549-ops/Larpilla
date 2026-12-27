using Larpilla.Audio;
using Larpilla.Moderation;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Computer
{
    /// <summary>The physical computer: a screen, keys you really press, and three sliders for the colour of your fur.</summary>
    public sealed class TerminalView : MonoBehaviour, ITerminalHost
    {
        [Tooltip("Centre of the glass, +Z toward the player.")] public Transform screen;
        [Tooltip("Centre of the key panel, +Z out of the keys, +Y away from the player.")] public Transform keyBed;
        [Tooltip("Centre of the slider panel, the same way round.")] public Transform sliders;
        [Tooltip("Where the colour you have made is shown.")] public Transform swatch;
        public AudioSource hum;

        const float Pitch = 0.050f, Left = -0.272f; static readonly Color Dim = new Color32(0x1F, 0x86, 0x74, 255), Glass = new Color32(0x06, 0x1A, 0x18, 255), Lit = new Color32(0x0E, 0x4A, 0x42, 255);
        static readonly Color[] Channel = { new Color32(0xF0, 0x3A, 0x32, 255), new Color32(0x3F, 0xC8, 0x4E, 255), new Color32(0x3B, 0x82, 0xF6, 255) };
        Terminal terminal; LarpText nameLabel, nameText, codeText, status, help; MeshRenderer nameBox, codeBox, paint; KeyPad pad; PressButton nameKey, codeKey;
        readonly PressSlider[] knobs = new PressSlider[3]; readonly LarpText[] numbers = new LarpText[3];
        int drawn = -1; bool blink; float next, saveAt; static NameFilter filter;

        public static NameFilter Filter => filter ??= new NameFilter(Resources.Load<TextAsset>("NameFilter").bytes);
        public Terminal Terminal => terminal; public KeyPad Pad => pad; public PressSlider Slider(int channel) => knobs[channel];

        void Start()
        {
            terminal = new Terminal(this); BuildScreen(); BuildKeys(); BuildSliders();
            Services.Session.Changed += Dirty; PlayerProfile.Changed += OnProfile; OnProfile(); if (Filter.Check(P.name, Passport.IsOwner) == NameProblem.Reserved) terminal.AskOwner(P.name);
        }
        void OnDestroy() { Services.Session.Changed -= Dirty; PlayerProfile.Changed -= OnProfile; }
        void Dirty() => drawn = -1;

        void BuildScreen()
        {
            LarpText Say(string text, float x, float y, float size, Color color, Align align = Align.Left, Face face = Face.Body) => LarpText.Create(screen, text, new Vector3(x, y, 0.004f), size, color, align, face);
            Say("LARPILLA", Left, 0.160f, 0.038f, Palette.Phosphor, Align.Left, Face.Title); Say("VERY EARLY BETA " + Application.version, -Left, 0.160f, 0.0195f, Palette.Hazard, Align.Right); UiKit.AddSlab(screen, new Vector3(0f, 0.130f, 0.001f), new Vector3(0.556f, 0.003f, 0.002f), Dim, 1f);
            nameBox = UiKit.AddSlab(screen, new Vector3(0f, 0.066f, 0.0008f), new Vector3(0.572f, 0.106f, 0.002f), Glass, 0.6f); codeBox = UiKit.AddSlab(screen, new Vector3(0f, -0.048f, 0.0008f), new Vector3(0.572f, 0.106f, 0.002f), Glass, 0.6f);
            nameLabel = Say("NAME", Left, 0.098f, 0.0215f, Dim); nameText = Say("", Left, 0.050f, 0.056f, Palette.Phosphor, Align.Left, Face.Mono); Say("ROOM CODE", Left, -0.016f, 0.0215f, Dim); codeText = Say("", Left, -0.064f, 0.056f, Palette.Phosphor, Align.Left, Face.Mono);
            status = Say("", Left, -0.126f, 0.0235f, Palette.Bone); help = Say("", Left, -0.162f, 0.0205f, Palette.Hazard);
            // touching a line on the glass picks it, just like its key does
            Touch(new Vector3(0f, 0.066f, 0f), TerminalKey.Name); Touch(new Vector3(0f, -0.048f, 0f), TerminalKey.Code);
        }
        void Touch(Vector3 at, TerminalKey key) { var g = new GameObject("Touch " + key); g.transform.SetParent(screen, false); g.transform.localPosition = UiKit.At(at); g.layer = gameObject.layer; var b = g.AddComponent<PressButton>(); b.size = new Vector3(0.56f, 0.10f, 0.014f); b.sound = "click"; b.Pressed += () => terminal.Press(key); }

        void BuildKeys()
        {
            pad = new GameObject("Keys").AddComponent<KeyPad>(); pad.gameObject.layer = gameObject.layer; pad.transform.SetParent(keyBed, false);
            string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM_-" }; float[] shift = { 0f, 0.010f, 0.022f, 0.040f }; var cap = new Vector2(Pitch * 0.90f, Pitch * 0.90f);
            for (int r = 0; r < rows.Length; r++) for (int i = 0; i < rows[r].Length; i++) { char c = rows[r][i]; pad.Add(c.ToString(), new Vector2(-0.300f + shift[r] + i * Pitch, 0.060f - r * Pitch), cap, r == 0 ? Palette.Card : Palette.Bone, Palette.Ink, 0.026f, () => terminal.Press(TerminalKey.Character, c)); }
            pad.Add("DELETE", new Vector2(0.262f, 0.060f), new Vector2(0.108f, Pitch * 0.90f), Palette.Alarm, Color.white, 0.0195f, () => terminal.Press(TerminalKey.Delete));
            pad.Add("ENTER", new Vector2(0.262f, -0.015f), new Vector2(0.108f, Pitch * 1.90f), Palette.Teal, Color.white, 0.024f, () => { terminal.Press(TerminalKey.Enter); Sfx.Play("beep", transform.position, 0.4f, 1f, 6f); });
            nameKey = pad.Add("NAME", new Vector2(-0.205f, 0.119f), new Vector2(0.235f, 0.044f), Palette.Steel, Color.white, 0.024f, () => terminal.Press(TerminalKey.Name)); codeKey = pad.Add("ROOM CODE", new Vector2(0.045f, 0.119f), new Vector2(0.235f, 0.044f), Palette.Steel, Color.white, 0.024f, () => terminal.Press(TerminalKey.Code));
        }

        void BuildSliders()
        {
            LarpText.Create(sliders, "COLOR", new Vector3(0f, 0.121f, 0.004f), 0.030f, Palette.Bone, Align.Centre, Face.Title);
            for (int i = 0; i < 3; i++)
            {
                int channel = i; float y = 0.058f - i * 0.074f; LarpText.Create(sliders, "RGB"[i].ToString(), new Vector3(-0.182f, y, 0.004f), 0.034f, Channel[i], Align.Centre, Face.Title);
                UiKit.AddSlab(sliders, new Vector3(-0.036f, y, 0.003f), new Vector3(0.252f, 0.016f, 0.006f), Palette.Steel, 0.15f); var g = new GameObject("Slider " + "RGB"[i]); g.transform.SetParent(sliders, false); g.transform.localPosition = UiKit.At(new Vector3(-0.036f, y, 0f)); g.layer = gameObject.layer;
                var knob = UiKit.AddSlab(g.transform, new Vector3(0f, 0f, 0.016f), new Vector3(0.036f, 0.056f, 0.026f), Channel[i], 0.35f); var s = knobs[i] = g.AddComponent<PressSlider>(); s.length = 0.215f; s.lane = 0.072f; s.knob = knob.transform; numbers[i] = LarpText.Create(sliders, "000", new Vector3(0.158f, y, 0.004f), 0.034f, Palette.Bone, Align.Centre, Face.Mono);
                s.Changed += _ => Mix(); s.Released += () => saveAt = 0.01f;
            }
            paint = UiKit.AddSlab(swatch, new Vector3(0f, 0f, 0.010f), new Vector3(0.200f, 0.200f, 0.020f), Color.white, 0.25f);
        }

        /// <summary>The fur follows the sliders at once. The rest of the world hears about it when things settle.</summary>
        void Mix()
        {
            var p = PlayerProfile.Current; p.furR = knobs[0].Value; p.furG = knobs[1].Value; p.furB = knobs[2].Value; ShowColour(); if (LocalPlayer.Instance != null) LocalPlayer.Instance.avatar.SetFur(p.Fur); saveAt = Time.time + 0.25f;
        }
        void ShowColour() { var p = PlayerProfile.Current; numbers[0].Text = p.furR.ToString("000"); numbers[1].Text = p.furG.ToString("000"); numbers[2].Text = p.furB.ToString("000"); UiKit.Paint(paint, p.Fur, 0.25f); }
        void OnProfile() { var p = PlayerProfile.Current; if (!knobs[0].Held) knobs[0].Set(p.furR); if (!knobs[1].Held) knobs[1].Set(p.furG); if (!knobs[2].Held) knobs[2].Set(p.furB); ShowColour(); Dirty(); }

        void Update()
        {
            if (saveAt > 0f && Time.time >= saveAt) { saveAt = 0f; PlayerProfile.Touch(); }
            if (drawn == terminal.Version && Time.time < next) return; Camera eye = Camera.main; if (eye != null && (eye.transform.position - screen.position).sqrMagnitude > 100f) return; // nobody can read it from there
            if (Time.time >= next) { next = Time.time + 0.45f; blink = !blink; } drawn = terminal.Version; bool naming = terminal.Field != TerminalField.Code; nameLabel.Text = terminal.Field == TerminalField.Owner ? "OWNER CODE" : "NAME"; string cursor = blink ? "_" : "";
            nameText.Text = terminal.NameLine + (naming ? cursor : ""); codeText.Text = terminal.CodeLine + (naming ? "" : cursor); status.Text = terminal.StatusLine; help.Text = terminal.HelpLine; UiKit.Paint(nameBox, naming ? Lit : Glass, 0.6f); UiKit.Paint(codeBox, naming ? Glass : Lit, 0.6f);
            pad.Light(nameKey, naming ? Palette.Hazard : (Color?)null); pad.Light(codeKey, naming ? (Color?)null : Palette.Hazard);
        }

        // ---- ITerminalHost ------------------------------------------------------------------------------------------

        static PlayerProfile P => PlayerProfile.Current; static ISessionService S => Services.Session;
        public string PlayerName => P.name;
        public async void Claim(string code, System.Action<bool> done) { bool ok = await Passport.Claim(code); if (this == null) return; if (ok) Sfx.Play("treasure", transform.position, 0.8f, 1f, 8f); done(ok); }
        public NameProblem TrySetName(string name) { var bad = Filter.Check(name, Passport.IsOwner); if (bad == NameProblem.None) { P.name = name; PlayerProfile.Touch(); } return bad; }
        public bool Online => S.Available; public bool InRoom => S.InRoom; public bool RoomIsPrivate => S.IsPrivate; public bool IsBusy => S.IsBusy; public string RoomCode => S.Code; public int PlayerCount => S.PlayerCount; public int MaxPlayers => S.MaxPlayers; public string ConnectionStatus => S.Status;
        public void JoinPrivate(string code) => S.JoinPrivate(code); public void JoinPublic() => S.JoinPublic();
    }
}
