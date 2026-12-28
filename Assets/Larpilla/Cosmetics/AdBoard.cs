using System.Globalization;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>An advertisement that is true: today's offers, one after the other, the real things turning in front of it.</summary>
    public sealed class AdBoard : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.9f, 2.3f); [Tooltip("Which offer it starts with.")] public int first; const float Each = 7f;
        Transform pivot; CosmeticPiece shown; LarpText name_, price, was; MeshRenderer glow; int at = -1;

        void Start()
        {
            float w = size.x, h = size.y; UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.03f), new Vector3(w + 0.14f, h + 0.14f, 0.05f), Palette.Bone, 0.3f); UiKit.AddSlab(transform, Vector3.zero, new Vector3(w, h, 0.03f), Palette.Ink, 0.5f); glow = UiKit.AddSlab(transform, new Vector3(0f, h * 0.10f, 0.008f), new Vector3(w * 0.86f, h * 0.56f, 0.03f), Palette.Teal, 0.7f);
            LarpText.Create(transform, "TODAY ONLY", new Vector3(0f, h * 0.43f, 0.02f), h * 0.075f, Palette.Hazard, Align.Centre, Face.Title, w * 0.9f); name_ = LarpText.Create(transform, "", new Vector3(0f, -h * 0.265f, 0.02f), h * 0.070f, Palette.Bone, Align.Centre, Face.Title, w * 0.9f); price = LarpText.Create(transform, "", new Vector3(0f, -h * 0.365f, 0.02f), h * 0.085f, Palette.Hazard, Align.Centre, Face.Title, w * 0.9f); was = LarpText.Create(transform, "", new Vector3(0f, -h * 0.445f, 0.02f), h * 0.036f, Palette.Bone, Align.Centre, Face.Body, w * 0.9f);
            pivot = new GameObject("Item").transform; pivot.SetParent(transform, false); pivot.localPosition = new Vector3(0f, h * 0.10f, 0.42f); pivot.gameObject.layer = gameObject.layer;
        }
        void Update()
        {
            var eye = Camera.main; if (eye == null) return; bool near = (eye.transform.position - transform.position).sqrMagnitude < 38f * 38f; if (pivot.gameObject.activeSelf != near) pivot.gameObject.SetActive(near); if (!near) return;
            var list = CostumeTill.Today; if (list.Count == 0) return; float t = Time.time / Each; int now = ((int)t + first) % list.Count; for (int i = 1; i < list.Count && list[now].Slot == CosmeticSlot.Aura; i++) now = (now + 1) % list.Count; // a few sparks make a poor poster
            float part = t - Mathf.Floor(t), grow = Mathf.SmoothStep(0f, 1f, Mathf.Min(part * 9f, (1f - part) * 9f)); pivot.localRotation = Quaternion.Euler(0f, 42f * Mathf.Sin(Time.time * 1.1f) + 540f * (1f - grow) * (1f - grow), 0f); pivot.localScale = Vector3.one * Mathf.Max(0.02f, grow);
            if (now == at) return; at = now; var d = list[now]; if (shown != null) Destroy(shown.gameObject); pivot.localScale = Vector3.one; shown = Showcase.Show(d, pivot, size.x * 0.52f, 14f); pivot.localScale = Vector3.one * 0.02f; string N(int v) => v.ToString("#,0", CultureInfo.InvariantCulture); name_.Text = d.Name; price.Text = N(CostumeTill.Price(d)) + " BUX"; was.Text = "INSTEAD OF " + N(d.Price); UiKit.Paint(glow, Color.Lerp(CostumeTill.KindColour(d), Palette.Ink, 0.35f), 0.7f);
        }
    }
}
