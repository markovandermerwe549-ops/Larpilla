using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Fishing;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>Quests, achievements and where your money went, on a board you can press.</summary>
    public sealed class QuestBoard : MonoBehaviour
    {
        public Vector2 size = new Vector2(2.4f, 1.5f); int page, sheet; float next; readonly List<UiKit.Button> tabs = new List<UiKit.Button>(), claims = new List<UiKit.Button>(); readonly List<LarpText> lines = new List<LarpText>(), notes = new List<LarpText>(); readonly List<MeshRenderer> bars = new List<MeshRenderer>(); LarpText level, money, title, foot; MeshRenderer xp; UiKit.Button back, on; const int Rows = 6, First = 2; float barWidth; /// <summary>Quests start at the third row, where an ape can reach the button.</summary>
        float RowAt(int i) => size.y * 0.5f - 0.250f - i * 0.158f;
        public IReadOnlyList<UiKit.Button> Tabs => tabs; public UiKit.Button Claim(int quest) => claims[First + quest]; static string N(long v) => v.ToString("#,0", CultureInfo.InvariantCulture);

        void Start()
        {
            float w = size.x, h = size.y; barWidth = w * 0.56f; UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.02f), new Vector3(w, h, 0.03f), Palette.Ink, 0.45f); level = LarpText.Create(transform, "", new Vector3(-w * 0.5f + 0.05f, h * 0.5f - 0.075f, 0.002f), 0.070f, Palette.Teal, Align.Left, Face.Title); title = LarpText.Create(transform, "", new Vector3(-w * 0.5f + 0.62f, h * 0.5f - 0.070f, 0.002f), 0.040f, Palette.Bone, Align.Left, Face.Body); money = LarpText.Create(transform, "", new Vector3(w * 0.5f - 0.05f, h * 0.5f - 0.075f, 0.002f), 0.062f, Palette.Hazard, Align.Right, Face.Title);
            UiKit.AddSlab(transform, new Vector3(0f, h * 0.5f - 0.145f, 0f), new Vector3(w * 0.96f, 0.022f, 0.006f), Palette.Steel); xp = UiKit.AddSlab(transform, new Vector3(0f, h * 0.5f - 0.145f, 0.004f), new Vector3(w * 0.96f, 0.016f, 0.006f), Palette.Teal, 1.2f);
            string[] names = { "TODAY", "THIS WEEK", "ACHIEVEMENTS", "MONEY" }; for (int i = 0; i < names.Length; i++) { int n = i; tabs.Add(UiKit.AddButton(transform, names[i], new Vector3(-w * 0.36f + i * w * 0.24f, -h * 0.5f + 0.185f, 0f), new Vector2(w * 0.225f, 0.110f), Palette.Steel, () => { page = n; sheet = 0; next = 0f; }, 0.036f)); }
            for (int i = 0; i < Rows; i++)
            {
                int n = i; float y = RowAt(i); lines.Add(LarpText.Create(transform, "", new Vector3(-w * 0.5f + 0.05f, y + 0.024f, 0.002f), 0.042f, Palette.Bone, Align.Left, Face.Body, w * 0.66f)); notes.Add(LarpText.Create(transform, "", new Vector3(-w * 0.5f + 0.05f + barWidth + 0.03f, y - 0.034f, 0.002f), 0.030f, Palette.Hazard, Align.Left, Face.Body));
                UiKit.AddSlab(transform, new Vector3(-w * 0.5f + 0.05f + barWidth * 0.5f, y - 0.034f, 0f), new Vector3(barWidth, 0.018f, 0.004f), Palette.Steel).name = "Track " + i; bars.Add(UiKit.AddSlab(transform, new Vector3(-w * 0.5f + 0.05f + barWidth * 0.5f, y - 0.034f, 0.003f), new Vector3(barWidth, 0.014f, 0.005f), Palette.Teal, 1.1f)); claims.Add(UiKit.AddButton(transform, "CLAIM", new Vector3(w * 0.5f - 0.24f, y, 0f), new Vector2(0.40f, 0.115f), Palette.Teal, () => Collect(n), 0.044f));
            }
            back = UiKit.AddButton(transform, "<", new Vector3(-w * 0.5f + 0.13f, -h * 0.5f + 0.070f, 0f), new Vector2(0.18f, 0.095f), Palette.Steel, () => { sheet--; next = 0f; }, 0.045f); on = UiKit.AddButton(transform, ">", new Vector3(w * 0.5f - 0.13f, -h * 0.5f + 0.070f, 0f), new Vector2(0.18f, 0.095f), Palette.Steel, () => { sheet++; next = 0f; }, 0.045f); foot = LarpText.Create(transform, "", new Vector3(0f, -h * 0.5f + 0.050f, 0.002f), 0.034f, Palette.Bone);
        }
        int drawn = -1, drawnSheet, drawnFor; float again;
        Quest[] Shown => page == 0 ? Savings.Career.Daily : Savings.Career.Weekly;
        void Collect(int row) { row -= First; if (page > 1 || row < 0 || row >= Shown.Length) return; var q = Shown[row]; if (Savings.Career.Claim(q)) { CoinBurst.Play(claims[row].Root.transform.position, q.Bux); Sfx.Play("register", transform.position, 0.8f); } else Sfx.Play("no", transform.position, 0.5f); next = 0f; }

        void Update()
        {
            if (Time.time < next || Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 144f) return; next = Time.time + 0.4f; var c = Savings.Career; c.Roll(); level.Text = "LEVEL " + c.Level; title.Text = c.Title; money.Text = N(c.Bank.Balance) + " LARPBUX"; float part = Mathf.Max(0.002f, Levels.Part(c.Save.xp)), full = size.x * 0.96f; xp.transform.localScale = new Vector3(part, 1f, 1f); xp.transform.localPosition = UiKit.At(new Vector3((part - 1f) * full * 0.5f, size.y * 0.5f - 0.145f, 0.004f)); for (int i = 0; i < tabs.Count; i++) UiKit.Paint(tabs[i].Face, i == page ? Palette.Teal : Palette.Steel);
            if (page == drawn && sheet == drawnSheet && c.Version == drawnFor && Time.time < again) return; drawn = page; drawnFor = c.Version; again = Time.time + 20f; if (page < 2) Tasks(); else if (page == 2) Goals(); else Book(); drawnSheet = sheet;
        }
        void Row(int i, string text, string note, float part, bool bar, bool claim) { lines[i].Text = text; notes[i].Text = note; float x = -size.x * 0.5f + 0.05f + barWidth * 0.5f, y = RowAt(i) - 0.034f; bars[i].enabled = bar && part > 0.004f; transform.Find("Track " + i).GetComponent<Renderer>().enabled = bar; if (bar) { part = Mathf.Clamp(part, 0.004f, 1f); bars[i].transform.localScale = new Vector3(part, 1f, 1f); bars[i].transform.localPosition = UiKit.At(new Vector3(x + (part - 1f) * barWidth * 0.5f, y, 0.003f)); UiKit.Paint(bars[i], part >= 1f ? Palette.Hazard : Palette.Teal, 1.1f); } if (claims[i].Root.activeSelf != claim) claims[i].Root.SetActive(claim); }
        void Paging(bool show, string text) { if (back.Root.activeSelf != show) { back.Root.SetActive(show); on.Root.SetActive(show); } foot.Text = text; for (int i = 0; i < Rows; i++) lines[i].Color = Palette.Bone; }

        void Tasks()
        {
            var c = Savings.Career; for (int i = 0; i < Rows; i++) { int k = i - First; if (k < 0 || k >= Shown.Length) { Row(i, i == 0 ? page == 0 ? "QUESTS FOR TODAY" : "QUESTS FOR THIS WEEK" : "", "", 0f, false, false); continue; } var q = Shown[k]; int p = c.Progress(q); bool got = c.IsClaimed(q); Row(i, q.Text, p + " / " + q.Goal, p / (float)q.Goal, true, true); claims[i].Set(got ? "DONE" : c.IsDone(q) ? "GET " + q.Bux + " BUX" : q.Bux + " BUX", !got && c.IsDone(q) ? Palette.Teal : Palette.Steel); }
            var now = DateTime.UtcNow; double left = page == 0 ? 24 - now.TimeOfDay.TotalHours : ((8 - (int)now.DayOfWeek) % 7 is var d && d == 0 ? 7 : d) * 24 - now.TimeOfDay.TotalHours; Paging(false, "NEW ONES IN " + (left >= 48 ? (int)(left / 24) + " DAYS" : left >= 1 ? ((int)left == 1 ? "1 HOUR" : (int)left + " HOURS") : "LESS THAN AN HOUR") + ".   COINS FOUND TODAY: " + Maps.CoinHunt.Found + " OF " + Maps.CoinHunt.PerDay);
        }
        void Goals()
        {
            var c = Savings.Career; var all = Achievements.All.Where(a => !c.Has(a.Id)).OrderByDescending(a => Mathf.Min(1f, c.Progress(a) / (float)a.Goal)).ThenBy(a => a.Bux).ToArray(); int last = Mathf.Max(0, (all.Length - 1) / Rows); sheet = sheet < 0 ? last : sheet > last ? 0 : sheet;
            for (int i = 0; i < Rows; i++) { int k = sheet * Rows + i; if (k >= all.Length) { Row(i, "", "", 0f, false, false); continue; } var a = all[k]; long p = Math.Min(a.Goal, c.Progress(a)); Row(i, a.Name + ": " + a.Text, N(p) + " / " + N(a.Goal) + "   " + N(a.Bux) + " BUX", p / (float)a.Goal, true, false); } Paging(true, c.Reached + " OF " + Achievements.All.Count + " REACHED.  CLOSEST FIRST");
        }
        void Book()
        {
            var h = Savings.Career.Bank.History; int n = h.Count, last = Mathf.Max(0, (n - 1) / Rows); sheet = sheet < 0 ? last : sheet > last ? 0 : sheet;
            Paging(true, "EVERY LARPBUCK, NEWEST FIRST"); for (int i = 0; i < Rows; i++) { int k = n - 1 - sheet * Rows - i; if (k < 0) { Row(i, i == 0 && n == 0 ? "NOTHING HAS HAPPENED YET" : "", "", 0f, false, false); continue; } var e = h[k]; Row(i, (e.amount > 0 ? "+" : "") + N(e.amount) + " BUX   " + e.what, "", 0f, false, false); } for (int i = 0; i < Rows; i++) { int k = n - 1 - sheet * Rows - i; if (k >= 0) lines[i].Color = h[k].amount > 0 ? Palette.Teal : Palette.Hazard; }
        }
    }
}
