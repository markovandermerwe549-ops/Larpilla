using System.Globalization;
using System.Text;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>The best scores: your own, and the best anybody has made since they came into this room.</summary>
    public sealed class ArcadeBoard : MonoBehaviour
    {
        public Vector2 size = new Vector2(3.76f, 1.78f); LarpText names, mine, best, who, busy; float next; public string Lines => names != null ? best.Text : "";
        void Start()
        {
            float w = size.x, h = size.y; UiKit.AddSlab(transform, new Vector3(0f, 0f, 0.004f), new Vector3(w, h, 0.02f), Palette.Ink, 0.4f); const float Z = 0.018f; float x0 = -w * 0.5f + 0.16f, y0 = h * 0.5f - 0.16f; LarpText.Create(transform, "HIGH SCORES", new Vector3(x0, y0, Z), 0.17f, Palette.Teal, Align.Left, Face.Title);
            LarpText.Create(transform, "YOU", new Vector3(-0.30f, y0 - 0.015f, Z), 0.085f, Palette.Hazard, Align.Centre, Face.Title); LarpText.Create(transform, "BEST IN THIS ROOM", new Vector3(0.90f, y0 - 0.015f, Z), 0.085f, Palette.Hazard, Align.Centre, Face.Title);
            LarpText Column(float x, Color c, Align a, Face f) => LarpText.Create(transform, "", new Vector3(x, -0.135f, Z), 0.122f, c, a, f); names = Column(x0, Palette.Bone, Align.Left, Face.Body); mine = Column(-0.30f, Palette.Bone, Align.Centre, Face.Mono); best = Column(0.34f, Palette.Hazard, Align.Centre, Face.Mono); who = Column(0.68f, Palette.Bone, Align.Left, Face.Body); Fill();
        }
        static string Number(int n) => n > 0 ? n.ToString("#,0", CultureInfo.InvariantCulture) : "-";
        void Fill()
        {
            var a = new StringBuilder(); var b = new StringBuilder(); var c = new StringBuilder(); var d = new StringBuilder(); var t = Table.Client; for (int i = 0; i < Machines.Count; i++)
            {
                var k = (MachineId)i; int top = 0; string name = ""; if (t != null) for (int s = 0; s < t.Cards.Count; s++) { var card = t.Cards[s]; if (card == null) continue; int q = t.ScoreOf(card.Slot, k); if (q > top) { top = q; name = card.Name; } }
                string end = i < Machines.Count - 1 ? "\n" : ""; a.Append(Machines.Of(k).Name).Append(end); b.Append(Number(Savings.Career.ScoreOf(k.ToString()).best)).Append(end); c.Append(Number(top)).Append(end); d.Append(name.Length > 0 ? name : " ").Append(end);
            }
            void Put(LarpText x, StringBuilder s) { string q = s.ToString(); if (x.Text != q) x.Text = q; } Put(names, a); Put(mine, b); Put(best, c); Put(who, d);
        }
        void Update() { if (Time.time < next || names == null) return; next = Time.time + 1f; var p = LocalPlayer.Instance; if (p != null && p.Body != null && (p.Body.HeadPosition - transform.position).sqrMagnitude < 225f) Fill(); }
    }
}
