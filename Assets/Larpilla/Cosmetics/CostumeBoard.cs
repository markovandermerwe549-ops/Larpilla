using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>The whole wardrobe on one wall: every piece by where it goes, turning in the window, to try, buy, wear, like, and keep as an outfit.</summary>
    public sealed class CostumeBoard : MonoBehaviour
    {
        const int Rows = 5, PerPage = Rows * 2;
        static readonly (string name, Func<CosmeticDef, bool> of)[] Shelves =
        {
            ("TODAY", CostumeTill.IsOffer), ("HATS", d => d.Slot == CosmeticSlot.Head), ("GLASSES", d => d.Slot == CosmeticSlot.Eyes), ("MASKS", d => d.Slot == CosmeticSlot.Mask), ("EARS", d => d.Slot == CosmeticSlot.Ears), ("NECK", d => d.Slot == CosmeticSlot.Neck), ("BODY", d => d.Slot == CosmeticSlot.Torso), ("BACK", d => d.Slot == CosmeticSlot.Back),
            ("PETS", d => d.Slot == CosmeticSlot.Shoulder), ("HANDS", d => d.Slot == CosmeticSlot.Hands), ("WRISTS", d => d.Slot == CosmeticSlot.Wrist), ("HELD", d => d.Slot == CosmeticSlot.Held), ("GLITTER", d => d.Slot == CosmeticSlot.Aura), ("MINE", Closet.Has), ("LIKED", d => Savings.Career.Likes(d.Id)), ("ALL", d => true)
        };
        public Vector2 size = new Vector2(1.96f, 1.12f); [Tooltip("The shelf it opens with.")] public int first;
        sealed class Row { public UiKit.Button b; public LarpText price; public MeshRenderer strip; public CosmeticDef item; }
        readonly List<UiKit.Button> tabs = new List<UiKit.Button>(); readonly List<Row> rows = new List<Row>(); readonly UiKit.Button[] outfits = new UiKit.Button[Career.OutfitPlaces]; List<CosmeticDef> list = new List<CosmeticDef>(); int shelf = -1, page, version = -1; float next; bool keeping; CosmeticDef open; CosmeticPiece shown; Transform window;
        LarpText name_, kind, note, purse, pages, count; UiKit.Button wear, tryOn, like, keep, off;
        public IReadOnlyList<UiKit.Button> Tabs => tabs; public UiKit.Button ItemButton(int i) => rows[i].b; public CosmeticDef ItemAt(int i) => rows[i].item; public CosmeticDef Open => open; public UiKit.Button WearButton => wear; public UiKit.Button TryButton => tryOn; public UiKit.Button LikeButton => like; public UiKit.Button KeepButton => keep; public UiKit.Button OffButton => off; public UiKit.Button OutfitButton(int i) => outfits[i]; public UiKit.Button NextPage { get; private set; } public int Count => list.Count; public bool Keeping => keeping;

        void Start()
        {
            float w = size.x, h = size.y, x0 = -w * 0.5f; UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.020f), new Vector3(w, h, 0.030f), Palette.Ink, 0.5f);
            LarpText.Create(transform, "COSTUMES", new Vector3(x0 + 0.12f, h * 0.5f - 0.064f, 0.002f), 0.052f, Palette.Bone, Align.Left, Face.Title); purse = LarpText.Create(transform, "", new Vector3(w * 0.5f - 0.12f, h * 0.5f - 0.064f, 0.002f), 0.040f, Palette.Hazard, Align.Right, Face.Title); count = LarpText.Create(transform, "", new Vector3(x0 + 0.60f, h * 0.5f - 0.068f, 0.002f), 0.022f, Palette.Teal, Align.Left);
            float tw = (w - 0.08f) / 8f; for (int i = 0; i < Shelves.Length; i++) { int n = i; tabs.Add(UiKit.AddButton(transform, Shelves[i].name, new Vector3(x0 + 0.04f + tw * (i % 8 + 0.5f), h * 0.5f - 0.150f - i / 8 * 0.086f, 0f), new Vector2(tw - 0.012f, 0.074f), Palette.Steel, () => Turn(n, 0), 0.026f)); }
            const float Wide = 0.525f, High = 0.098f; for (int i = 0; i < PerPage; i++)
            {
                int n = i; var r = new Row(); var at = new Vector3(x0 + 0.045f + Wide * 0.5f + i / Rows * (Wide + 0.014f), h * 0.5f - 0.340f - i % Rows * (High + 0.010f), 0f); r.b = UiKit.AddButton(transform, "ITEM " + i, at, new Vector2(Wide, High), Palette.Steel, () => { if (rows[n].item != null) Pick(rows[n].item); }, 0.027f);
                Transform cap = r.b.Label.transform.parent; r.b.Label.transform.localPosition += new Vector3(0f, 0.017f, 0f); r.price = LarpText.Create(cap, "", new Vector3(0f, -0.022f, 0.0105f), 0.020f, Palette.Bone, Align.Centre, Face.Body, Wide * 0.88f); r.strip = UiKit.AddSlab(cap, new Vector3(-Wide * 0.5f + 0.014f, 0f, 0.004f), new Vector3(0.014f, High * 0.74f, 0.014f), Palette.Bone, 0.9f); rows.Add(r);
            }
            float left = x0 + 0.045f + Wide + 0.007f, low = -h * 0.5f; UiKit.AddButton(transform, "<", new Vector3(left - 0.24f, low + 0.150f, 0f), new Vector2(0.14f, 0.080f), Palette.Steel, () => Turn(shelf, page - 1), 0.046f); NextPage = UiKit.AddButton(transform, ">", new Vector3(left + 0.24f, low + 0.150f, 0f), new Vector2(0.14f, 0.080f), Palette.Steel, () => Turn(shelf, page + 1), 0.046f); pages = LarpText.Create(transform, "", new Vector3(left, low + 0.150f, 0.002f), 0.026f, Palette.Bone);
            LarpText.Create(transform, "OUTFITS", new Vector3(x0 + 0.09f, low + 0.062f, 0.002f), 0.026f, Palette.Bone, Align.Left); for (int i = 0; i < outfits.Length; i++) { int n = i; outfits[i] = UiKit.AddButton(transform, (i + 1).ToString(), new Vector3(x0 + 0.310f + i * 0.094f, low + 0.062f, 0f), new Vector2(0.084f, 0.078f), Palette.Steel, () => Outfit(n), 0.036f); }
            keep = UiKit.AddButton(transform, "KEEP THIS LOOK", new Vector3(x0 + 0.990f, low + 0.062f, 0f), new Vector2(0.240f, 0.078f), Palette.Teal, () => { keeping = !keeping; next = 0f; }, 0.024f);

            float rx = w * 0.5f - 0.045f - 0.385f; UiKit.AddSlab(transform, new Vector3(rx, 0.052f, -0.004f), new Vector3(0.77f, 0.400f, 0.010f), Palette.Steel, 0.28f); window = new GameObject("Window").transform; window.SetParent(transform, false); window.localPosition = UiKit.At(new Vector3(rx, 0.052f, 0.17f)); window.gameObject.layer = gameObject.layer;
            name_ = LarpText.Create(transform, "", new Vector3(rx, -0.190f, 0.002f), 0.044f, Palette.Bone, Align.Centre, Face.Title, 0.76f); kind = LarpText.Create(transform, "", new Vector3(rx, -0.240f, 0.002f), 0.024f, Palette.Bone, Align.Centre, Face.Body, 0.76f); note = LarpText.Create(transform, "", new Vector3(rx, -0.276f, 0.002f), 0.020f, Palette.Bone, Align.Centre, Face.Body, 0.76f);
            wear = UiKit.AddButton(transform, "WEAR", new Vector3(rx + 0.130f, -0.352f, 0f), new Vector2(0.50f, 0.110f), Palette.Teal, () => { CostumeTill.Press(open, transform.position); next = 0f; }, 0.042f); like = UiKit.AddButton(transform, "LIKE", new Vector3(rx - 0.260f, -0.352f, 0f), new Vector2(0.25f, 0.110f), Palette.Steel, () => { Savings.Career.Like(open.Id); Sfx.Play("click", transform.position, 0.5f); next = 0f; }, 0.030f);
            tryOn = UiKit.AddButton(transform, "TRY IT ON", new Vector3(rx - 0.195f, -0.466f, 0f), new Vector2(0.38f, 0.096f), Palette.Steel, () => { if (ShopStand.Mount is CosmeticMount m) { m.TryOn(open.Id); Sfx.Play("cloth", transform.position, 0.8f, 1f, 6f); } }, 0.030f); off = UiKit.AddButton(transform, "TAKE ALL OFF", new Vector3(rx + 0.165f, -0.466f, 0f), new Vector2(0.31f, 0.096f), Palette.Steel, () => { Closet.TakeEverythingOff(); Sfx.Play("cloth", transform.position, 0.8f, 1f, 6f); }, 0.026f);
            shelf = -1; Turn(Mathf.Clamp(first, 0, Shelves.Length - 1), 0);
        }

        void Turn(int s, int p)
        {
            bool fresh = s != shelf; shelf = s; list = CosmeticCatalog.All.Where(d => d.Slot != CosmeticSlot.Legs && Shelves[s].of(d)).ToList(); if (s != 0) list = list.OrderBy(d => d.Unlock != UnlockRule.Owned ? 1 : 0).ThenBy(d => d.Rarity).ThenBy(d => d.Price).ThenBy(d => d.Id).ToList();
            int last = Mathf.Max(0, (list.Count - 1) / PerPage); page = p < 0 ? last : p > last ? 0 : p; for (int i = 0; i < PerPage; i++) { int k = page * PerPage + i; bool on = k < list.Count; rows[i].item = on ? list[k] : null; if (rows[i].b.Root.activeSelf != on) rows[i].b.Root.SetActive(on); }
            pages.Text = list.Count == 0 ? s == 14 ? "PRESS LIKE ON SOMETHING" : "NOTHING YET" : $"PAGE {page + 1} OF {last + 1}"; next = 0f; if (fresh && list.Count > 0) Pick(list[0]);
        }
        void Pick(CosmeticDef d) { open = d; next = 0f; if (shown != null) Destroy(shown.gameObject); shown = Showcase.Show(d, window, 0.34f, 8f); }
        void Outfit(int i)
        {
            var c = Savings.Career; var me = PlayerProfile.Current; next = 0f; if (keeping) { c.KeepOutfit(i, Closet.Mine.Export(), me.furR, me.furG, me.furB); keeping = false; Sfx.Play("equip", transform.position, 0.8f, 1f, 6f); return; }
            var o = c.OutfitAt(i); if (o == null) { Sfx.Play("no", transform.position, 0.6f, 1f, 6f); return; } Closet.Wear(o.worn); me.furR = o.r; me.furG = o.g; me.furB = o.b; PlayerProfile.Touch(); var p = LocalPlayer.Instance; if (p != null) p.avatar.SetFur(me.Fur); Sfx.Play("cloth", transform.position, 0.9f, 1f, 6f);
        }

        void Update()
        {
            var eye = Camera.main; if (eye == null || (eye.transform.position - transform.position).sqrMagnitude > 64f) return; window.localRotation = Quaternion.Euler(0f, 180f + Time.time * 34f, 0f); if (Time.time < next) return; next = Time.time + 0.3f; var c = Savings.Career;
            if (version != c.Version) { version = c.Version; if (shelf >= 13 && shelf <= 14) Turn(shelf, page); } purse.Text = c.Bank.Balance.ToString("#,0", CultureInfo.InvariantCulture) + " BUX"; int have = CosmeticCatalog.All.Count(d => d.Slot != CosmeticSlot.Legs && Closet.Has(d)); count.Text = $"YOU HAVE {have} OF {CosmeticCatalog.All.Length - 1}";
            for (int i = 0; i < tabs.Count; i++) UiKit.Paint(tabs[i].Face, i == shelf ? Palette.Teal : Palette.Steel);
            foreach (var r in rows) { if (r.item == null) continue; var d = r.item; bool mine = Closet.Has(d), on = Closet.Mine.IsWearing(d.Id); r.b.Set(d.Name, d == open ? Palette.Teal : Palette.Steel); r.price.Text = on ? "YOU WEAR IT" : mine ? "YOURS" : d.ForSale ? CostumeTill.Price(d).ToString("#,0", CultureInfo.InvariantCulture) + " BUX" + (CostumeTill.IsOffer(d) ? "  TODAY ONLY" : "") : "TO BE EARNED"; r.price.Color = mine ? Palette.Phosphor : CostumeTill.IsOffer(d) ? Palette.Hazard : Palette.Bone; UiKit.Paint(r.strip, CostumeTill.KindColour(d), 0.9f); }
            for (int i = 0; i < outfits.Length; i++) UiKit.Paint(outfits[i].Face, keeping ? Palette.Hazard : c.OutfitAt(i) != null ? Palette.Teal : Palette.Steel); keep.Set(keeping ? "WHICH NUMBER?" : "KEEP THIS LOOK", keeping ? Palette.Alarm : Palette.Teal);
            if (open == null) return; name_.Text = open.Name; kind.Text = CostumeTill.Kind(open) + (open.Set.Length > 0 ? "   " + open.Set : ""); kind.Color = CostumeTill.KindColour(open); note.Text = CostumeTill.Note(open) == open.Set ? "" : CostumeTill.Note(open); wear.Set(CostumeTill.Say(open), CostumeTill.Colour(open)); like.Set(c.Likes(open.Id) ? "LIKED" : "LIKE", c.Likes(open.Id) ? Palette.Hazard : Palette.Steel);
        }
    }
}
