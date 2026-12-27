using System.Collections.Generic;
using System.Linq;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>Your three best catches, stuffed. Not really stuffed.</summary>
    public sealed class TrophyWall : MonoBehaviour
    {
        public Vector2 size = new Vector2(3f, 2f); readonly FishView[] fish = new FishView[3]; readonly LarpText[] what = new LarpText[3], how = new LarpText[3]; int seen = -1; float next;
        static readonly string[] Titles = { "YOUR HEAVIEST", "YOUR RAREST", "YOUR FAVOURITE" };
        void Start()
        {
            float w = size.x, h = size.y; LarpText.Create(transform, "YOUR TROPHIES", new Vector3(0f, h * 0.5f - 0.09f, 0.03f), 0.095f, Palette.Teal, Align.Centre, Face.Title); for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(i == 0 ? 0f : i == 1 ? -w * 0.26f : w * 0.26f, i == 0 ? h * 0.13f : -h * 0.27f, 0f); float bw = i == 0 ? w * 0.72f : w * 0.47f, bh = h * 0.36f; UiKit.AddSlab(transform, p, new Vector3(bw, bh, 0.05f), Palette.Card, 0.25f); UiKit.AddSlab(transform, p + new Vector3(0f, -bh * 0.36f, 0.028f), new Vector3(bw * 0.80f, bh * 0.22f, 0.012f), Palette.Ink, 0.5f);
                what[i] = LarpText.Create(transform, Titles[i], p + new Vector3(0f, -bh * 0.315f, 0.036f), 0.036f, Palette.Bone, Align.Centre, Face.Title, bw * 0.76f); how[i] = LarpText.Create(transform, "", p + new Vector3(0f, -bh * 0.405f, 0.036f), 0.028f, Palette.Hazard, Align.Centre, Face.Body, bw * 0.76f); fish[i] = FishView.Make(transform); fish[i].transform.localPosition = UiKit.At(p + new Vector3(0f, bh * 0.10f, 0.10f)); fish[i].Effort = 0.25f;
            }
        }
        void Update()
        {
            if (Time.time < next) return; next = Time.time + 1f; if (seen == Savings.Career.Version) return; seen = Savings.Career.Version; var all = Savings.Career.Save.fish.Where(r => FishBook.Shipped.Find(r.id) is Species s && !s.IsJunk).ToArray();
            for (int i = 0; i < 3; i++)
            {
                bool any = all.Length > 0; fish[i].gameObject.SetActive(any); if (!any) { how[i].Text = "AN EMPTY PLACE"; what[i].Text = Titles[i]; continue; } var r = i == 0 ? all.OrderByDescending(x => x.most).First() : i == 1 ? all.OrderByDescending(x => FishBook.Shipped.Find(x.id).rarity).ThenByDescending(x => x.most).First() : all.OrderByDescending(x => x.count).First(); var s = FishBook.Shipped.Find(r.id);
                fish[i].Show(s); Vector3 d = s.max - s.min; float k = Mathf.Min((i == 0 ? 1.7f : 1.05f) / Mathf.Max(d.z, 0.2f), 0.44f / Mathf.Max(0.1f, d.y)); fish[i].transform.localScale = Vector3.one * k; fish[i].transform.localRotation = Quaternion.Euler(0f, -90f, 0f); what[i].Text = Titles[i] + ": " + s.name; how[i].Text = i == 2 ? "CAUGHT " + r.count + (r.count == 1 ? " TIME" : " TIMES") : FishBook.Weight(r.most) + "   " + FishBook.RarityNames[s.rarity];
            }
        }
    }
}
