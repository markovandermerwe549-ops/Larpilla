using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Audio;
using Larpilla.Room;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// The owner's corner of the wall: who is here, what role they have, and out with whoever spoils it. It only exists
    /// where the owner code was typed; everybody else sees a bare wall. Rooms check the signature again before they obey.
    /// </summary>
    public sealed class OwnerWall : MonoBehaviour
    {
        public enum Page { Here, Person, Ban, Roles, Book }
        public Vector2 size = new Vector2(1.36f, 1.14f);

        const int Rows = 7, Most = 6; const float Pitch = 0.098f, Third = 0.41f; // everything to press hangs between the floor and as high as an ape can reach
        static readonly Color Gold = Tint(Rank.Owner);
        static readonly Color[] Channel = { new Color32(0xF0, 0x3A, 0x32, 255), new Color32(0x3F, 0xC8, 0x4E, 255), new Color32(0x3B, 0x82, 0xF6, 255) };
        static readonly (string text, int hours)[] Terms = { ("1 HOUR", 1), ("1 DAY", 24), ("7 DAYS", 168), ("FOREVER", 0) };

        sealed class Line { public GameObject root; public UiKit.Button act; public MeshRenderer swatch; public LarpText name, note; public string key = "", who = ""; }
        readonly List<Line> lines = new List<Line>(); readonly UiKit.Button[] tabs = new UiKit.Button[3], kept = new UiKit.Button[Most]; readonly PressSlider[] knobs = new PressSlider[3]; readonly LarpText[] numbers = new LarpText[3];
        Transform board, sheet; LarpText status, headline, note; UiKit.Button more, silence, kick, give; MeshRenderer paint; string key = "", who = "", label = "", said = ""; int from; float next, saidUntil;

        public Page Showing { get; private set; }

        void Start() { Passport.Changed += Appear; Appear(); }
        void OnDestroy() => Passport.Changed -= Appear;
        void Appear() { bool mine = Passport.IsOwner; if (mine && board == null) Build(); if (board != null) board.gameObject.SetActive(mine); }

        static Color Tint(Rank r) { var (x, y, z) = Decree.Colour(r); return new Color32(x, y, z, 255); }
        static Transform Child(Transform of, string name) { var t = new GameObject(name).transform; t.SetParent(of, false); t.gameObject.layer = of.gameObject.layer; return t; }
        LarpText Say(Transform on, string text, float x, float y, float tall, Color color, Align align = Align.Left, Face face = Face.Title, float fit = 0f) => LarpText.Create(on, text, new Vector3(x, y, 0.002f), tall, color, align, face, fit);
        UiKit.Button Button(string text, float x, float y, float wide, float tall, Color color, Action act, float print = 0.040f) => UiKit.AddButton(sheet, text, new Vector3(x, y, 0f), new Vector2(wide, tall), color, () => { act(); next = 0f; }, print);
        /// <summary>One of three columns.</summary>
        static float Column(int i) => (i - 1) * (Third + 0.02f);

        void Build()
        {
            board = Child(transform, "Board"); float w = size.x, h = size.y, top = h * 0.5f - 0.080f, bar = -h * 0.5f + 0.145f; UiKit.AddSlab(board, new Vector3(0f, 0f, -0.030f), new Vector3(w + 0.05f, h + 0.05f, 0.030f), Gold, 0.7f); UiKit.AddSlab(board, new Vector3(0f, 0f, -0.018f), new Vector3(w, h, 0.030f), Palette.Ink, 0.5f);
            Say(board, "OWNER", -w * 0.5f + 0.095f, top, 0.075f, Gold); string[] names = { "PLAYERS", "ROLES", "LIST" }; Page[] pages = { Page.Here, Page.Roles, Page.Book };
            for (int i = 0; i < 3; i++) { var p = pages[i]; tabs[i] = UiKit.AddButton(board, names[i], new Vector3(-0.510f + i * 0.255f, bar, 0f), new Vector2(0.24f, 0.090f), Palette.Steel, () => { key = ""; Open(p); }, 0.038f); }
            status = Say(board, "", w * 0.5f - 0.095f, top - 0.006f, 0.034f, Palette.Bone, Align.Right, Face.Body, w * 0.60f); UiKit.AddButton(board, "DEV PANEL", new Vector3(0.510f, bar, 0f), new Vector2(0.24f, 0.090f), Palette.Steel, () => { var d = FindAnyObjectByType<DeveloperTools.DevPanel>(); if (d != null) d.Toggle(); }, 0.030f);
            Open(Page.Here);
        }

        /// <summary>Turns to another page.</summary>
        public void Open(Page p)
        {
            if (sheet != null) { sheet.gameObject.SetActive(false); Destroy(sheet.gameObject); } sheet = Child(board, p.ToString()); Showing = p; from = 0; next = 0f; lines.Clear(); more = silence = kick = give = null; headline = note = null;
            for (int i = 0; i < 3; i++) UiKit.Paint(tabs[i].Face, i == (p == Page.Roles ? 1 : p == Page.Book ? 2 : 0) ? Palette.Teal : Palette.Steel);
            switch (p) { case Page.Here: case Page.Book: List(p == Page.Here); break; case Page.Person: Person(); break; case Page.Ban: Ban(); break; default: Roles(); break; }
        }
        /// <summary>Chooses somebody, by the fingerprint of their key.</summary>
        public void Pick(string whom, string name) { key = whom; who = name; Open(Page.Person); }

        // ---- lists -------------------------------------------------------------------------------------------------

        void List(bool here)
        {
            float w = size.x, y = 0.315f;
            for (int i = 0; i < Rows; i++)
            {
                var l = new Line { root = Child(sheet, "Line " + i).gameObject }; lines.Add(l); var b = UiKit.AddButton(l.root.transform, "", new Vector3(-0.125f, y - i * Pitch, 0f), new Vector2(1.03f, 0.090f), Palette.Steel, () => Pick(l.key, l.who)); var cap = b.Face.transform.parent; const float Proud = 0.011f;
                l.swatch = UiKit.AddSlab(cap, new Vector3(-0.462f, 0f, 0.008f), new Vector3(0.056f, 0.056f, 0.012f), Palette.Teal, 0.5f); l.name = LarpText.Create(cap, "", new Vector3(-0.415f, 0f, Proud), 0.048f, Palette.Bone, Align.Left, Face.Title); l.note = LarpText.Create(cap, "", new Vector3(0.495f, 0f, Proud), 0.036f, Palette.Bone, Align.Right, Face.Title);
                l.act = UiKit.AddButton(l.root.transform, "", new Vector3(w * 0.5f - 0.150f, y - i * Pitch, 0f), new Vector2(0.215f, 0.090f), Palette.Alarm, () => { if (here) { key = l.key; who = l.who; Open(Page.Ban); } else Decide(l.key, l.who, Rank.None, "", default, 0, l.who + " IS NOBODY SPECIAL NOW"); next = 0f; }, 0.042f); l.root.SetActive(false);
            }
            more = Button("MORE", 0.255f, -size.y * 0.5f + 0.145f, 0.24f, 0.090f, Palette.Steel, () => from += Rows, 0.034f); more.Root.SetActive(false); note = Say(sheet, "", 0f, 0.05f, 0.050f, Palette.Card, Align.Centre, Face.Body, w * 0.9f);
        }

        void Fill()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); bool here = Showing == Page.Here;
            var all = here ? Services.Roster.Players.Where(p => !p.IsLocal && !string.IsNullOrEmpty(p.Key)).Select(p => (p.Key, p.Name, p.Fur, p.Label, p.Tag, "BAN")).ToList() : Passport.Book.Everything.Where(d => d.Rank != Rank.None || d.Banned(now)).Select(d => (Key: d.Subject, d.Name, Fur: d.Banned(now) ? Palette.Alarm : ColourOf(d), Label: d.Banned(now) ? RoomHost.Banned(d, now).Replace(" FROM LARPILLA", " FOREVER") : LabelOf(d), Tag: d.Banned(now) ? Palette.Alarm : ColourOf(d), d.Banned(now) ? "UNBAN" : "TAKE OFF")).ToList();
            if (from >= all.Count) from = 0; more.Root.SetActive(all.Count > Rows); note.Text = all.Count > 0 ? "" : !here ? "NOBODY HAS A ROLE OR A BAN YET" : Services.Session.InRoom ? "NOBODY ELSE IS HERE YET" : "JOIN A ROOM TO SEE WHO IS IN IT";
            for (int i = 0; i < lines.Count; i++) { var l = lines[i]; bool on = from + i < all.Count; if (l.root.activeSelf != on) l.root.SetActive(on); if (!on) continue; var (k, name, fur, role, tag, act) = all[from + i]; l.key = k; l.who = name; UiKit.Paint(l.swatch, fur, 0.5f); l.name.Text = name; l.note.Text = role; l.note.Color = tag; l.act.Set(act, here ? Palette.Alarm : Palette.Teal); }
            if (Time.time > saidUntil) status.Text = here ? "PRESS A NAME TO GIVE A ROLE" : "EVERYBODY YOU GAVE A ROLE OR A BAN";
        }
        static string LabelOf(Decree d) => d.Rank == Rank.Custom ? d.Label : Decree.Title(d.Rank);
        static Color ColourOf(Decree d) => d.Rank == Rank.Custom ? new Color32(d.R, d.G, d.B, 255) : Tint(d.Rank);

        // ---- one person --------------------------------------------------------------------------------------------

        void Person()
        {
            headline = Say(sheet, who, -0.635f, 0.400f, 0.072f, Palette.Bone); note = Say(sheet, "", 0.635f, 0.400f, 0.046f, Palette.Bone, Align.Right); void Role(Rank r, int column, float y) => Button(Decree.Title(r), Column(column), y, Third, 0.095f, Color.Lerp(Tint(r), Color.black, 0.32f), () => Give(r), 0.044f);
            Role(Rank.Moderator, 0, 0.295f); Role(Rank.Admin, 1, 0.295f); Role(Rank.CoOwner, 2, 0.295f); Role(Rank.Tester, 0, 0.190f); Button("NEW ROLE...", Column(1), 0.190f, Third, 0.095f, Palette.Card, () => Open(Page.Roles), 0.044f); Button("NO ROLE", Column(2), 0.190f, Third, 0.095f, Palette.Steel, () => Give(Rank.None), 0.044f);
            Presets(0.086f, r => Decide(key, who, Rank.Custom, r.label, new Color32((byte)r.r, (byte)r.g, (byte)r.b, 255), 0, who + " IS NOW " + r.label));
            silence = Button("SILENCE", Column(0), -0.145f, Third, 0.110f, Palette.Steel, () => { if (There(out var p)) { Services.Roster.Silence(p.Id); Tell(p.Silenced ? who + " CAN TALK AGAIN" : "NOBODY HEARS " + who + " NOW"); } }, 0.046f);
            kick = Button("KICK", Column(1), -0.145f, Third, 0.110f, Color.Lerp(Palette.Alarm, Palette.Hazard, 0.45f), () => { if (There(out var p)) { Services.Roster.Remove(p.Id); Tell(who + " IS OUT OF THIS ROOM"); Open(Page.Here); } }, 0.046f); Button("BAN", Column(2), -0.145f, Third, 0.110f, Palette.Alarm, () => Open(Page.Ban), 0.052f);
            Button("BACK", Column(0), -0.270f, Third, 0.085f, Palette.Steel, () => Open(Page.Here), 0.040f);
        }

        /// <summary>The roles the owner made, two rows of three.</summary>
        void Presets(float y, Action<CustomRole> use)
        {
            var mine = PlayerProfile.Current.roles; for (int i = 0; i < Most; i++) { kept[i] = null; if (i >= mine.Length) continue; var r = mine[i]; kept[i] = Button(r.label, Column(i % 3), y - i / 3 * 0.092f, Third, 0.082f, Color.Lerp(PlayerProfile.FurFrom(r.r, r.g, r.b), Color.black, 0.32f), () => use(r), 0.040f); }
        }
        bool There(out RosterEntry p) { foreach (var q in Services.Roster.Players) if (q.Key == key) { p = q; return true; } p = default; return false; }
        void Give(Rank r) => Decide(key, who, r, "", default, 0, r == Rank.None ? who + " HAS NO ROLE NOW" : who + " IS NOW " + Decree.Title(r));
        void Describe()
        {
            bool there = There(out var p); if (there) { headline.Text = who = p.Name; note.Text = p.Label; note.Color = p.Tag; } else { var d = Passport.Book.Find(key); note.Text = d != null ? LabelOf(d) : ""; if (d != null) note.Color = ColourOf(d); }
            silence.Root.SetActive(there); kick.Root.SetActive(there); if (there) silence.Set(p.Silenced ? "LET TALK" : "SILENCE", p.Silenced ? Palette.Teal : Palette.Steel); if (Time.time > saidUntil) status.Text = there ? "THEY KEEP IT IN EVERY ROOM" : "NOT HERE NOW. THEY FIND OUT WHEN YOU MEET";
        }

        void Ban()
        {
            Say(sheet, "BAN " + who + "?", 0f, 0.385f, 0.085f, Palette.Alarm, Align.Centre, Face.Title, size.x * 0.9f); Say(sheet, "THEY CAN NOT PLAY WITH ANYBODY UNTIL IT IS OVER", 0f, 0.300f, 0.036f, Palette.Bone, Align.Centre, Face.Body, size.x * 0.9f);
            for (int i = 0; i < Terms.Length; i++) { var (text, hours) = Terms[i]; bool last = i == 3; Button(text, last ? 0f : Column(i), last ? 0.035f : 0.190f, last ? 1.27f : Third, last ? 0.150f : 0.115f, Palette.Alarm, () => { Decide(key, who, Rank.None, "", default, Passport.In(hours), who + " IS BANNED" + (hours == 0 ? " FOREVER" : " FOR " + text)); Open(Page.Here); }, last ? 0.080f : 0.050f); }
            Button("NO, GO BACK", 0f, -0.145f, 1.27f, 0.110f, Palette.Steel, () => Open(Page.Person), 0.050f);
        }

        // ---- making a role -----------------------------------------------------------------------------------------

        void Roles()
        {
            headline = Say(sheet, "", -0.635f, 0.404f, 0.068f, Color.white); note = Say(sheet, "", 0.635f, 0.404f, 0.030f, Palette.Card, Align.Right, Face.Body); var pad = Child(sheet, "Keys").gameObject.AddComponent<KeyPad>(); const float P = 0.074f; var cap = new Vector2(P * 0.92f, P * 0.92f); string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM-" }; float[] shift = { 0f, 0.012f, 0.026f, 0.045f };
            for (int r = 0; r < rows.Length; r++) for (int i = 0; i < rows[r].Length; i++) { char c = rows[r][i]; pad.Add(c.ToString(), new Vector2(-0.602f + shift[r] + i * P, 0.325f - r * P), cap, r == 0 ? Palette.Card : Palette.Bone, Palette.Ink, 0.038f, () => Type(c)); }
            pad.Add("SPACE", new Vector2(-0.405f, 0.325f - 4 * P), new Vector2(0.330f, P * 0.92f), Palette.Bone, Palette.Ink, 0.030f, () => Type(' ')); pad.Add("DELETE", new Vector2(-0.105f, 0.325f - 4 * P), new Vector2(0.230f, P * 0.92f), Palette.Alarm, Color.white, 0.030f, () => { if (label.Length > 0) label = label.Substring(0, label.Length - 1); Mix(); });
            for (int i = 0; i < 3; i++)
            {
                float y = 0.312f - i * 0.082f; Say(sheet, "RGB"[i].ToString(), 0.185f, y, 0.042f, Channel[i], Align.Centre); UiKit.AddSlab(sheet, new Vector3(0.375f, y, 0.003f), new Vector3(0.300f, 0.018f, 0.006f), Palette.Steel, 0.15f); var g = Child(sheet, "Slider " + "RGB"[i]).gameObject; g.transform.localPosition = UiKit.At(new Vector3(0.375f, y, 0.004f));
                var knob = UiKit.AddSlab(g.transform, new Vector3(0f, 0f, 0.016f), new Vector3(0.040f, 0.060f, 0.026f), Channel[i], 0.35f); var s = knobs[i] = g.AddComponent<PressSlider>(); s.length = 0.260f; s.lane = 0.078f; s.knob = knob.transform; numbers[i] = Say(sheet, "", 0.640f, y, 0.036f, Palette.Bone, Align.Right, Face.Mono); s.Changed += _ => Mix();
            }
            paint = UiKit.AddSlab(sheet, new Vector3(0.400f, 0.054f, 0.004f), new Vector3(0.480f, 0.080f, 0.012f), Color.white, 0.5f); Say(sheet, "YOUR ROLES", 0f, -0.044f, 0.032f, Palette.Card, Align.Centre); Presets(-0.107f, Load);
            Button("SAVE", Column(0), -0.296f, Third, 0.088f, Palette.Teal, () => Save(), 0.044f); give = Button("", Column(1), -0.296f, Third, 0.088f, Color.Lerp(Gold, Color.black, 0.32f), () => { if (Save()) { var c = Colour; Decide(key, who, Rank.Custom, label, c, 0, who + " IS NOW " + label); Pick(key, who); } }, 0.036f); Button("DELETE", Column(2), -0.296f, Third, 0.088f, Palette.Alarm, Forget, 0.044f);
            var mine = PlayerProfile.Current.roles; Load(label.Length == 0 && mine.Length > 0 ? mine[0] : new CustomRole { label = label, r = picked.r, g = picked.g, b = picked.b });
        }
        Color32 picked = new Color32(255, 90, 180, 255); Color32 Colour => new Color32((byte)knobs[0].Value, (byte)knobs[1].Value, (byte)knobs[2].Value, 255);
        void Type(char c) { if (label.Length < Decree.MaxLabel && (c != ' ' || label.Length > 0 && !label.EndsWith(" "))) label += c; Mix(); }
        void Load(CustomRole r) { label = r.label; knobs[0].Set(r.r); knobs[1].Set(r.g); knobs[2].Set(r.b); Mix(); }
        void Mix() { picked = Colour; headline.Text = label.Length > 0 ? label : "TYPE A NAME"; headline.Color = picked; UiKit.Paint(paint, picked, 0.5f); for (int i = 0; i < 3; i++) numbers[i].Text = knobs[i].Value.ToString("000"); note.Text = label.Length + "/" + Decree.MaxLabel; give.Root.SetActive(key.Length > 0); if (key.Length > 0) give.Label.Text = "GIVE TO " + who; next = 0f; }

        bool Save()
        {
            label = label.Trim(); if (label.Length == 0) { Tell("FIRST TYPE WHAT THE ROLE IS CALLED"); return false; } var p = PlayerProfile.Current; var all = p.roles.ToList(); var c = Colour; var made = new CustomRole { label = label, r = c.r, g = c.g, b = c.b }; int at = all.FindIndex(r => r.label == label);
            if (at < 0 && all.Count >= Most) { Tell(Most + " ROLES IS THE MOST. DELETE ONE FIRST"); return false; } if (at < 0) all.Add(made); else all[at] = made; p.roles = all.ToArray(); PlayerProfile.Touch(); Tell(label + " IS SAVED"); if (Showing == Page.Roles) Open(Page.Roles);
            foreach (var d in Passport.Book.Everything) if (d.Rank == Rank.Custom && d.Label == label && !(d.R == c.r && d.G == c.g && d.B == c.b)) Decide(d.Subject, d.Name, Rank.Custom, label, c, 0, label + " HAS A NEW COLOR"); return true; // whoever has it already gets the new colour
        }
        void Forget() { var p = PlayerProfile.Current; string gone = label.Trim(); if (p.roles.All(r => r.label != gone)) { label = ""; Mix(); return; } p.roles = p.roles.Where(r => r.label != gone).ToArray(); PlayerProfile.Touch(); label = ""; Tell(gone + " IS DELETED"); Open(Page.Roles); }

        // ---- doing it ----------------------------------------------------------------------------------------------

        async void Decide(string whom, string name, Rank rank, string title, Color32 c, uint until, string done)
        {
            var d = await Passport.Decide(whom, name, rank, title, c.r, c.g, c.b, until); if (this == null) return; Tell(d != null ? done : "THAT DID NOT WORK"); if (d != null) Sfx.Play("treasure", transform.position, 0.5f, until != 0 ? 0.7f : 1.15f, 6f); next = 0f;
        }
        void Tell(string text) { said = text; status.Text = said; saidUntil = Time.time + 4f; }

        void Update()
        {
            if (board == null || !board.gameObject.activeSelf || Time.time < next) return; next = Time.time + 0.3f; Camera eye = Camera.main; if (eye != null && (eye.transform.position - transform.position).sqrMagnitude > 150f) return;
            switch (Showing) { case Page.Here: case Page.Book: Fill(); break; case Page.Person: Describe(); break; default: if (Time.time > saidUntil) status.Text = Showing == Page.Roles ? "TYPE A NAME, PICK A COLOR, PRESS SAVE" : ""; break; }
        }
    }
}
