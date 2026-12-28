using System;
using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Cosmetics;
using Larpilla.Economy;
using Larpilla.Moderation;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Pets
{
    /// <summary>Everything about pets in one place: who there is, taking one along, its coat, its hat, and what you call it.</summary>
    public sealed class PetBoard : MonoBehaviour
    {
        public Vector2 size = new Vector2(2.9f, 1.5f); const float Z = 0.002f; int page; float sure, next, moodAt; PetMood mood = PetMood.Sit; int trick; bool typing; string draft = "", trouble = ""; PetBody show; Transform plate, sheet, card, fill; LarpText name_, about, price, count, friends, hatText, typed, hint; KeyPad pad; readonly List<ushort> hats = new List<ushort>();
        public UiKit.Button Main { get; private set; } public UiKit.Button Next { get; private set; } public UiKit.Button Back { get; private set; } public UiKit.Button Call { get; private set; } public UiKit.Button HatNext { get; private set; } public UiKit.Button HatBack { get; private set; } public readonly UiKit.Button[] Coats = new UiKit.Button[4]; public readonly Dictionary<char, PressButton> Keys = new Dictionary<char, PressButton>();
        public PetKind Kind => PetKinds.All[page]; static Career C => Savings.Career; public PetBody Shown => show;
        public void Open(int id) { page = Mathf.Max(0, Array.FindIndex(PetKinds.All, k => k.Id == id)); Fill(); }

        void Start()
        {
            float w = size.x, h = size.y, x = w * 0.13f; UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.034f), new Vector3(w + 0.12f, h + 0.12f, 0.03f), Palette.Card, 0.35f); UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.02f), new Vector3(w, h, 0.03f), Palette.Ink, 0.5f); LarpText.Create(transform, "PET PALS", new Vector3(-w * 0.5f + 0.10f, h * 0.5f - 0.13f, Z), 0.13f, Palette.Teal, Align.Left, Face.Title); count = LarpText.Create(transform, "", new Vector3(-w * 0.5f + 1.14f, h * 0.5f - 0.13f, Z), 0.060f, Palette.Hazard, Align.Right, Face.Title);
            // the pet stands on a plate in front of the left half
            plate = new GameObject("Plate").transform; plate.SetParent(transform, false); plate.localPosition = UiKit.At(new Vector3(-w * 0.29f, -h * 0.36f, 0.26f)); plate.localScale = Vector3.one * 1.45f; UiKit.AddSlab(transform, new Vector3(-w * 0.29f, -h * 0.36f - 0.02f, 0.22f), new Vector3(0.72f, 0.04f, 0.46f), Palette.Card, 0.35f); show = new GameObject("Show") { layer = gameObject.layer }.AddComponent<PetBody>(); show.transform.SetParent(plate, false);
            Back = UiKit.AddButton(transform, "<", new Vector3(-w * 0.445f, 0.30f, 0f), new Vector2(0.24f, 0.20f), Palette.Steel, () => Turn(-1), 0.11f); Next = UiKit.AddButton(transform, ">", new Vector3(-w * 0.135f, 0.30f, 0f), new Vector2(0.24f, 0.20f), Palette.Teal, () => Turn(1), 0.11f);
            card = new GameObject("Card").transform; card.SetParent(transform, false); float l = -w * 0.03f, r = w * 0.5f - 0.10f, m = (l + r) * 0.5f, y = h * 0.5f;
            name_ = LarpText.Create(card, "", new Vector3(l, y - 0.14f, Z), 0.125f, Palette.Bone, Align.Left, Face.Title); about = LarpText.Create(card, "", new Vector3(l, y - 0.335f, Z), 0.052f, Palette.Bone, Align.Left, Face.Body, r - l); friends = LarpText.Create(card, "", new Vector3(l, y - 0.505f, Z), 0.050f, Palette.Hazard, Align.Left, Face.Title);
            UiKit.AddSlab(card, new Vector3(m + 0.22f, y - 0.505f, -0.004f), new Vector3((r - l) * 0.52f, 0.045f, 0.012f), Palette.Steel); var f = UiKit.AddSlab(card, Vector3.zero, new Vector3((r - l) * 0.52f, 0.035f, 0.014f), Palette.Hazard, 0.9f); fill = f.transform; fillAt = new Vector3(m + 0.22f, y - 0.505f, 0f); fillWide = (r - l) * 0.52f;
            float bw = (r - l - 0.06f) / 4f; for (int i = 0; i < 4; i++) { int k = i; Coats[i] = UiKit.AddButton(card, "", new Vector3(l + bw * (i + 0.5f) + 0.02f * i, y - 0.655f, 0f), new Vector2(bw, 0.13f), Palette.Steel, () => Coat(k), 0.036f); }
            LarpText.Create(card, "HAT", new Vector3(l, y - 0.835f, Z), 0.050f, Palette.Teal, Align.Left, Face.Title); HatBack = UiKit.AddButton(card, "<", new Vector3(l + 0.28f, y - 0.835f, 0f), new Vector2(0.16f, 0.12f), Palette.Steel, () => Hat(-1), 0.07f); hatText = LarpText.Create(card, "", new Vector3(m + 0.10f, y - 0.835f, Z), 0.046f, Palette.Bone, Align.Centre, Face.Title); HatNext = UiKit.AddButton(card, ">", new Vector3(r - 0.08f, y - 0.835f, 0f), new Vector2(0.16f, 0.12f), Palette.Steel, () => Hat(1), 0.07f);
            LarpText.Create(card, "NAME", new Vector3(l, y - 0.995f, Z), 0.050f, Palette.Teal, Align.Left, Face.Title); Call = UiKit.AddButton(card, "", new Vector3(m + 0.12f, y - 0.995f, 0f), new Vector2(r - l - 0.26f, 0.13f), Palette.Steel, () => Type(true), 0.060f);
            Main = UiKit.AddButton(card, "", new Vector3(m, -y + 0.20f, 0f), new Vector2(r - l, 0.20f), Palette.Teal, Press, 0.085f); price = LarpText.Create(card, "", new Vector3(m, -y + 0.055f, Z), 0.040f, Palette.Bone, Align.Centre, Face.Body);

            // typing its name
            sheet = new GameObject("Sheet").transform; sheet.SetParent(transform, false); LarpText.Create(sheet, "WHAT DO YOU CALL IT?", new Vector3(m, y - 0.15f, Z), 0.075f, Palette.Teal, Align.Centre, Face.Title); typed = LarpText.Create(sheet, "", new Vector3(m, y - 0.35f, Z), 0.13f, Palette.Bone, Align.Centre, Face.Mono); hint = LarpText.Create(sheet, "", new Vector3(m, y - 0.50f, Z), 0.045f, Palette.Hazard, Align.Centre); pad = new GameObject("Keys").AddComponent<KeyPad>(); pad.transform.SetParent(sheet, false); pad.gameObject.layer = gameObject.layer;
            string[] rows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" }; const float P = 0.128f; for (int j = 0; j < 3; j++) for (int i = 0; i < rows[j].Length; i++) { char ch = rows[j][i]; Keys[ch] = pad.Add(ch.ToString(), new Vector2(m + (i - (rows[j].Length - 1) * 0.5f) * P, y - 0.66f - j * P), new Vector2(P * 0.90f, P * 0.90f), Palette.Bone, Palette.Ink, 0.060f, () => Key(ch)); }
            Keys['<'] = pad.Add("DEL", new Vector2(m - 0.42f, y - 0.66f - 3f * P - 0.02f), new Vector2(0.34f, P), Palette.Alarm, Palette.Bone, 0.055f, () => Key('<')); Keys[' '] = pad.Add("BACK", new Vector2(m, y - 0.66f - 3f * P - 0.02f), new Vector2(0.42f, P), Palette.Steel, Palette.Bone, 0.055f, () => Type(false)); Keys['!'] = pad.Add("OK", new Vector2(m + 0.42f, y - 0.66f - 3f * P - 0.02f), new Vector2(0.34f, P), Palette.Teal, Palette.Bone, 0.055f, Done); sheet.gameObject.SetActive(false); page = Mathf.Max(0, Array.FindIndex(PetKinds.All, k => k.Id == C.PetOn)); Fill();
        }
        Vector3 fillAt; float fillWide;
        void OnEnable() { C.Changed += Soon; } void OnDisable() { C.Changed -= Soon; } void Soon() => next = 0f;

        void Turn(int by) { page = (page + by + PetKinds.All.Length) % PetKinds.All.Length; sure = 0f; Type(false); mood = PetMood.Trick; trick = UnityEngine.Random.Range(0, 3); moodAt = Time.time; Fill(); show.Say(); }
        void Press()
        {
            var k = Kind; if (C.HasPet(k.Id)) { bool along = C.PetOn == k.Id; C.TakePet(along ? (byte)0 : k.Id); Sfx.Play(along ? "cloth" : "pet_friend", transform.position, 0.8f, 1f, 9f); if (!along) show.Say(); Fill(); return; }
            if (k.Price == 0) { if (PetKinds.Earned(k, C)) { C.GivePet(k.Id); C.TakePet(k.Id); Sfx.Play("pet_friend", transform.position, 0.9f, 1f, 9f); PetJoyBurst.Hearts(show.Head.position, 10); } else Sfx.Play("denied", transform.position, 0.7f, 1f, 8f); Fill(); return; }
            if (C.Bank.Balance < k.Price) { trouble = "YOU NEED " + (k.Price - C.Bank.Balance) + " MORE"; sure = 0f; Sfx.Play("denied", transform.position, 0.7f, 1f, 8f); Fill(); return; } if (Time.time > sure) { sure = Time.time + 3.5f; Fill(); return; } sure = 0f; if (C.BuyPet(k.Id, k.Price, k.Name) == Bought.Done) { C.TakePet(k.Id); Sfx.Play("register", transform.position, 0.9f, 1f, 9f); PetJoyBurst.Hearts(show.Head.position, 10); } Fill();
        }
        void Coat(int i) { var r = C.PetOf(Kind.Id); if (!C.HasPet(Kind.Id) || PetJoys.Level(r.hearts) < PetJoys.CoatAt(i)) { show.Dress(Kind, i, PlayerProfile.Current.Fur); peek = Time.time + 4f; Sfx.Play("denied", transform.position, 0.4f, 1f, 8f); return; } r.coat = (byte)i; C.DressPet(r); Fill(); } float peek;
        void Hat(int by)
        {
            var r = C.PetOf(Kind.Id); if (!C.HasPet(Kind.Id) || PetJoys.Level(r.hearts) < PetJoys.HatAt) { Sfx.Play("denied", transform.position, 0.5f, 1f, 8f); return; } hats.Clear(); hats.Add(0); foreach (var d in CosmeticCatalog.All) if (d.Slot == CosmeticSlot.Head && Closet.Has(d)) hats.Add(d.Id); int i = Mathf.Max(0, hats.IndexOf(r.hat)); r.hat = hats[(i + by + hats.Count) % hats.Count]; C.DressPet(r); Fill();
        }
        void Type(bool on) { if (on && !C.HasPet(Kind.Id)) { Sfx.Play("denied", transform.position, 0.5f, 1f, 8f); return; } typing = on; draft = ""; card.gameObject.SetActive(!on); sheet.gameObject.SetActive(on); trouble = ""; Letters(); }
        void Key(char c) { if (c == '<') { if (draft.Length > 0) draft = draft.Substring(0, draft.Length - 1); } else if (draft.Length < 10) draft += c; trouble = ""; Letters(); }
        void Letters() { typed.Text = draft.Length > 0 ? draft : "_"; hint.Text = trouble; }
        void Done() { if (draft.Length < 2) { trouble = "AT LEAST TWO LETTERS"; Letters(); return; } if (Larpilla.Computer.TerminalView.Filter.Check(draft, false) != NameProblem.None) { trouble = "SOMETHING NICER, PLEASE"; Letters(); return; } var r = C.PetOf(Kind.Id); r.name = draft; C.DressPet(r); Type(false); Fill(); show.Say(); PetJoyBurst.Hearts(show.Head.position, 5); }

        void Fill()
        {
            if (name_ == null) return; next = Time.time + 1f; var k = Kind; bool have = C.HasPet(k.Id), along = C.PetOn == k.Id; var r = C.PetOf(k.Id); int level = PetJoys.Level(r.hearts); name_.Text = k.Name; about.Text = k.About; count.Text = page + 1 + " OF " + PetKinds.All.Length; if (Time.time > peek) show.Dress(k, have ? r.coat : 0, PlayerProfile.Current.Fur); show.Wear(have ? r.hat : (ushort)0);
            friends.Text = have ? "FRIENDS " + level : ""; float way = have ? PetJoys.Way(r.hearts) : 0f; fill.gameObject.SetActive(way > 0.01f); fill.localScale = new Vector3(Mathf.Max(0.01f, way), 1f, 1f); fill.localPosition = UiKit.At(fillAt + Vector3.right * ((way - 1f) * 0.5f * fillWide));
            for (int i = 0; i < 4; i++) { bool open = have && level >= PetJoys.CoatAt(i); Coats[i].Set(open || i == 0 ? k.Coats[i] : k.Coats[i] + "\nFRIENDS " + PetJoys.CoatAt(i), have && r.coat == i ? Palette.Teal : Palette.Steel); } hatText.Text = !have ? "-" : level < PetJoys.HatAt ? "WHEN YOU ARE FRIENDS 2" : r.hat == 0 ? "NONE" : CosmeticCatalog.TryGet(r.hat, out var worn) ? worn.Name : "NONE"; Call.Set(have ? string.IsNullOrEmpty(r.name) ? "GIVE IT ONE" : r.name : "-", Palette.Steel);
            bool earned = PetKinds.Earned(k, C); if (have) { Main.Set(along ? "LEAVE AT HOME" : "TAKE ALONG", along ? Palette.Steel : Palette.Teal); price.Text = "STROKE IT, FEED IT A FISH, WALK WITH IT"; } else if (k.Price == 0) { Main.Set(earned ? "IT WANTS TO COME WITH YOU" : "NOT YET", earned ? Palette.Teal : Palette.Steel); price.Text = earned ? "PRESS TO TAKE IT ALONG" : k.How; } else { Main.Set(Time.time < sure ? "SURE? PRESS AGAIN" : "BUY FOR " + k.Price, Time.time < sure ? Palette.Hazard : Palette.Teal); price.Text = trouble.Length > 0 ? trouble : "YOU HAVE " + C.Bank.Balance + " LARPBUX"; }
        }
        void Update()
        {
            var me = LocalPlayer.Instance; if (me == null || me.Body == null || (me.Body.HeadPosition - transform.position).sqrMagnitude > 150f) return; if (Time.time > next) { if (Time.time > sure) trouble = ""; Fill(); }
            if (Time.time - moodAt > (mood == PetMood.Trick ? 2.2f : 3.4f)) { mood = mood == PetMood.Sit ? PetMood.Look : mood == PetMood.Look ? PetMood.Trick : PetMood.Sit; trick = (trick + 1) % 3; moodAt = Time.time; } show.Pose(Mathf.Min(Time.deltaTime, 0.05f), plate.position, transform.eulerAngles.y + Mathf.Sin(Time.time * 0.5f) * 24f, Vector3.zero, true, mood, Time.time - moodAt, trick, me.eyes.transform.position);
        }
    }
}
