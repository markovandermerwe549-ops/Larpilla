using System.Collections.Generic;
using System.Linq;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Training
{
    /// <summary>The board behind the pads: every run, your best times and medals, and who is fastest in this room.</summary>
    public sealed class RunBoard : MonoBehaviour
    {
        static readonly Color[] Metal = { Palette.Steel, new Color32(205, 127, 72, 255), new Color32(205, 214, 222, 255), new Color32(255, 200, 58, 255) };
        public Vector2 size = new Vector2(3.6f, 1.86f); public IReadOnlyList<UiKit.Button> Rows => rows; public UiKit.Button Ghost { get; private set; } readonly List<UiKit.Button> rows = new List<UiKit.Button>(); readonly List<LarpText> times = new List<LarpText>(), lines = new List<LarpText>(); readonly List<MeshRenderer> coins = new List<MeshRenderer>(); LarpText name_, facts, goals, room; int chosen; float next; Course seen;
        public int Chosen => chosen; static CourseBook Book => CourseBook.Shipped;

        void Start()
        {
            float w = size.x, h = size.y, l = -w * 0.5f, split = l + 1.86f; UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.02f), new Vector3(w, h, 0.03f), Palette.Ink, 0.5f); LarpText.Create(transform, "TIMED RUNS", new Vector3(l + 0.09f, h * 0.5f - 0.13f, 0.002f), 0.125f, Palette.Teal, Align.Left, Face.Title); LarpText.Create(transform, "STEP ON A PAD. LEAVE IT, AND THE CLOCK RUNS.", new Vector3(l + 0.09f, h * 0.5f - 0.26f, 0.002f), 0.048f, Palette.Hazard, Align.Left);
            for (int i = 0; i < Book.All.Length; i++)
            {
                var c = Book.All[i]; float y = h * 0.5f - 0.46f - i * 0.255f; int k = i; UiKit.AddSlab(transform, new Vector3(l + 0.14f, y, 0.002f), new Vector3(0.11f, 0.20f, 0.02f), RunYard.Colours[i % RunYard.Colours.Length], 1.1f); rows.Add(UiKit.AddButton(transform, c.name, new Vector3(l + 0.72f, y, 0f), new Vector2(0.98f, 0.20f), Palette.Steel, () => Choose(k), 0.064f));
                times.Add(LarpText.Create(transform, "", new Vector3(l + 1.52f, y, 0.004f), 0.080f, Palette.Bone, Align.Right, Face.Title)); var coin = UiKit.AddSlab(transform, new Vector3(l + 1.64f, y, 0.006f), new Vector3(0.12f, 0.12f, 0.02f), Palette.Steel, 0.6f); coins.Add(coin);
            }
            UiKit.AddSlab(transform, new Vector3(split, -0.02f, 0.002f), new Vector3(0.010f, h * 0.86f, 0.01f), Palette.Steel, 0.6f); float m = split + (w * 0.5f - split) * 0.5f; name_ = LarpText.Create(transform, "", new Vector3(m, h * 0.5f - 0.15f, 0.002f), 0.120f, Palette.Bone, Align.Centre, Face.Title, 1.6f); facts = LarpText.Create(transform, "", new Vector3(m, h * 0.5f - 0.28f, 0.002f), 0.050f, Palette.Hazard, Align.Centre); goals = LarpText.Create(transform, "", new Vector3(m, h * 0.5f - 0.40f, 0.002f), 0.058f, Palette.Bone, Align.Centre);
            room = LarpText.Create(transform, "FASTEST IN THIS ROOM", new Vector3(m, h * 0.5f - 0.58f, 0.002f), 0.056f, Palette.Teal, Align.Centre, Face.Title); for (int i = 0; i < 5; i++) lines.Add(LarpText.Create(transform, "", new Vector3(split + 0.10f, h * 0.5f - 0.72f - i * 0.115f, 0.002f), 0.066f, Palette.Bone, Align.Left)); Ghost = UiKit.AddButton(transform, "", new Vector3(m, -h * 0.5f + 0.15f, 0f), new Vector2(1.30f, 0.19f), Palette.Steel, () => { var s = PlayerProfile.Current.settings; s.ghost = !s.ghost; PlayerProfile.Touch(); next = 0f; }, 0.060f); Choose(0);
        }
        public void Choose(int i) { chosen = Mathf.Clamp(i, 0, Mathf.Max(0, Book.All.Length - 1)); next = 0f; }

        void Update()
        {
            if (Time.time < next || Book.All.Length == 0) return; next = Time.time + 0.35f; var yard = RunYard.Here; var now = yard != null ? yard.Eyes.Course : null; if (now != null && now != seen) chosen = now.Index; seen = now; var career = Savings.Career;
            for (int i = 0; i < rows.Count; i++) { var r = career.RunOf(Book.All[i].id); times[i].Text = CourseBook.Clock(r.best); times[i].Color = r.best > 0 ? Palette.Bone : Palette.Card; UiKit.Paint(coins[i], Metal[Mathf.Clamp(r.medal, 0, 3)], r.medal > 0 ? 1.1f : 0.25f); UiKit.Paint(rows[i].Face, i == chosen ? Palette.Teal : Palette.Steel); }
            var c = Book.All[chosen]; name_.Text = c.name; facts.Text = $"{c.level}   {c.rings.Length} RINGS   {c.Length:0} METRES   PAYS {c.pay} THE FIRST TIME"; goals.Text = $"GOLD {c.gold:0}    SILVER {c.silver:0}    BRONZE {c.bronze:0}"; Ghost.Set(PlayerProfile.Current.settings.ghost ? "GHOST OF MY BEST RUN: ON" : "GHOST OF MY BEST RUN: OFF", PlayerProfile.Current.settings.ghost ? Palette.Teal : Palette.Steel);
            var t = Table.Client; var top = t == null ? null : t.Cards.Where(x => x != null && t.BestOf(x.Slot, chosen) > 0).OrderBy(x => t.BestOf(x.Slot, chosen)).Take(lines.Count).ToArray(); for (int i = 0; i < lines.Count; i++) { bool any = top != null && i < top.Length; lines[i].Text = any ? $"{i + 1}.  {CourseBook.Clock(t.BestOf(top[i].Slot, chosen))}   {(top[i].Name.Length > 0 ? top[i].Name : "YOU")}" : i == 0 ? "NOBODY YET" : ""; lines[i].Color = any && top[i].Slot == t.Slot ? Palette.Hazard : any ? Palette.Bone : Palette.Card; }
        }
    }
}
