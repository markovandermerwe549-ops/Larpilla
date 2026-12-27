using System.Collections.Generic;
using System.Linq;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>The fish book on the market wall: every species, swimming, with everything you have found out about it.</summary>
    public sealed class Larpopedia : MonoBehaviour
    {
        public Vector2 size = new Vector2(3.2f, 2f); const int High = 5, Columns = 4, PerPage = High * Columns;
        static readonly (Water w, string name)[] Places = { (Water.None, "ALL"), (Water.Shore, "SHORE"), (Water.Deep, "DEEP"), (Water.River, "RIVER"), (Water.Cave, "CAVE"), (Water.Ice, "ICE"), (Water.Cove, "COVE"), (Water.Sea, "SEA"), (Water.MoonPool, "MOON") };
        readonly List<UiKit.Button> rows = new List<UiKit.Button>(), tabs = new List<UiKit.Button>(); List<Species> list = new List<Species>(); int page, tab, seen = -1; Species open; FishView fish; Transform tank; LarpText head, name_, rarity, where, when_, mine, words, pages; float next;
        public IReadOnlyList<UiKit.Button> Rows => rows; public IReadOnlyList<UiKit.Button> Tabs => tabs; public Species Open => open; public int Listed => list.Count;

        void Start()
        {
            // an ape's arms are short: what can be pressed is in the lower half, what can be looked at above it
            float w = size.x, h = size.y, left = -w * 0.5f; UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.025f), new Vector3(w, h, 0.04f), Palette.Ink, 0.45f); float x = left + 0.80f, r = w * 0.5f - 0.79f; UiKit.AddSlab(transform, new Vector3(x, h * 0.5f - 0.49f, -0.004f), new Vector3(1.48f, 0.88f, 0.008f), Palette.Steel, 0.22f); tank = new GameObject("Tank").transform; tank.SetParent(transform, false); tank.localPosition = UiKit.At(new Vector3(x, h * 0.5f - 0.49f, 0.28f)); fish = FishView.Make(tank); fish.LightWith(new[] { V(0.9f), V(0.9f), V(1.35f), V(0.45f), V(1.0f), V(1.0f) });
            LarpText.Create(transform, "LARPOPEDIA", new Vector3(r, h * 0.5f - 0.095f, 0.002f), 0.105f, Palette.Teal, Align.Centre, Face.Title); head = LarpText.Create(transform, "", new Vector3(r, h * 0.5f - 0.195f, 0.002f), 0.046f, Palette.Hazard, Align.Centre, Face.Title); name_ = LarpText.Create(transform, "", new Vector3(r, h * 0.5f - 0.335f, 0.002f), 0.085f, Palette.Bone, Align.Centre, Face.Title, 1.46f); rarity = LarpText.Create(transform, "", new Vector3(r, h * 0.5f - 0.430f, 0.002f), 0.050f, Palette.Bone, Align.Centre, Face.Title, 1.46f);
            where = LarpText.Create(transform, "", new Vector3(r, h * 0.5f - 0.525f, 0.002f), 0.040f, Palette.Teal, Align.Centre, Face.Body, 1.46f); when_ = LarpText.Create(transform, "", new Vector3(r, h * 0.5f - 0.595f, 0.002f), 0.040f, Palette.Teal, Align.Centre, Face.Body, 1.46f); mine = LarpText.Create(transform, "", new Vector3(r, h * 0.5f - 0.690f, 0.002f), 0.043f, Palette.Hazard, Align.Centre, Face.Body, 1.46f); words = LarpText.Create(transform, "", new Vector3(r, h * 0.5f - 0.800f, 0.002f), 0.034f, Palette.Bone, Align.Centre, Face.Body, 1.46f);
            for (int i = 0; i < Places.Length; i++) { int n = i; tabs.Add(UiKit.AddButton(transform, Places[i].name, new Vector3(left + 0.05f + (i + 0.5f) * (w - 0.10f) / Places.Length, -0.035f, 0f), new Vector2((w - 0.10f) / Places.Length - 0.012f, 0.100f), Palette.Steel, () => { tab = n; page = 0; Fill(); }, 0.042f)); }
            for (int i = 0; i < PerPage; i++) { int n = i; float cw = (w - 0.10f) / Columns; rows.Add(UiKit.AddButton(transform, "", new Vector3(left + 0.05f + (i / High + 0.5f) * cw, -0.185f - i % High * 0.138f, 0f), new Vector2(cw - 0.014f, 0.122f), Palette.Steel, () => { int k = page * PerPage + n; if (k < list.Count) Pick(list[k]); }, 0.040f)); }
            UiKit.AddButton(transform, "<", new Vector3(-0.42f, -h * 0.5f + 0.080f, 0f), new Vector2(0.24f, 0.100f), Palette.Steel, () => { page--; Fill(); }, 0.06f); UiKit.AddButton(transform, ">", new Vector3(0.42f, -h * 0.5f + 0.080f, 0f), new Vector2(0.24f, 0.100f), Palette.Steel, () => { page++; Fill(); }, 0.06f); pages = LarpText.Create(transform, "", new Vector3(0f, -h * 0.5f + 0.080f, 0.002f), 0.044f, Palette.Bone); Fill(); Pick(list[0]);
        }
        static Vector4 V(float v) => new Vector4(v, v, v, 1f);

        void Fill()
        {
            var w = Places[tab].w; list = FishBook.Shipped.All.Where(s => w == Water.None || (s.places & (int)w) != 0 && !s.IsJunk).OrderBy(s => s.IsJunk).ThenBy(s => s.id).ToList(); int last = Mathf.Max(0, (list.Count - 1) / PerPage); page = page < 0 ? last : page > last ? 0 : page; seen = Savings.Career.Version;
            for (int i = 0; i < PerPage; i++) { int k = page * PerPage + i; bool on = k < list.Count; if (rows[i].Root.activeSelf != on) rows[i].Root.SetActive(on); if (!on) continue; var s = list[k]; bool got = Savings.Career.CountOf(s.id) > 0; rows[i].Set(got ? s.name : "? ? ?", s == open ? Palette.Teal : Palette.Steel); rows[i].Label.Color = got ? FishBook.RarityColours[s.rarity] : new Color(0.55f, 0.57f, 0.60f); }
            for (int i = 0; i < tabs.Count; i++) UiKit.Paint(tabs[i].Face, i == tab ? Palette.Teal : Palette.Steel); pages.Text = "PAGE " + (page + 1) + " OF " + (last + 1); head.Text = Savings.Career[Stat.SpeciesFound] + " OF " + FishBook.Shipped.Real + " FOUND";
        }

        public void Pick(Species s)
        {
            open = s; bool got = Savings.Career.TryRecord(s.id, out var r); fish.Show(s); fish.Dark = got ? 0f : 1f; Vector3 d = s.max - s.min; float k = Mathf.Min(1.25f / Mathf.Max(0.3f, Mathf.Max(d.x, d.z)), 0.74f / Mathf.Max(0.1f, d.y)); fish.transform.localScale = Vector3.one * k; fish.transform.localPosition = -(s.max + s.min) * 0.5f * k;
            name_.Text = got ? s.name : "? ? ?"; rarity.Text = FishBook.RarityNames[s.rarity]; rarity.Color = FishBook.RarityColours[s.rarity]; bool hidden = !got && s.rarity >= 6; where.Text = hidden ? "NOBODY KNOWS WHERE" : "LIVES IN: " + FishBook.PlaceName(s.Places);
            string time = s.hour == 1 ? "BY DAY" : s.hour == 2 ? "AT NIGHT" : "DAY AND NIGHT", sky = s.sky == 1 ? ", IN THE RAIN" : s.sky == 2 ? ", IN CLEAR WEATHER" : ""; when_.Text = hidden ? "OR WHEN" : time + sky + (got ? "   LIKES " + FishBook.BaitNames[s.bait] : "");
            mine.Text = got ? "CAUGHT " + r.count + (r.count > 1 ? "   SMALLEST " + FishBook.Weight(r.least) + "   BIGGEST " : "   ") + FishBook.Weight(r.most) : "NOT FOUND YET"; words.Text = got ? s.text : "CATCH ONE TO READ ABOUT IT"; Fill();
        }

        void Update()
        {
            tank.localRotation = Quaternion.Euler(-4f, 90f + Mathf.Sin(Time.time * 0.45f) * 62f, 0f); if (Time.time < next) return; next = Time.time + 0.5f; if (seen != Savings.Career.Version && Camera.main != null && (Camera.main.transform.position - transform.position).sqrMagnitude < 100f) { if (open != null) Pick(open); else Fill(); }
        }
    }
}
