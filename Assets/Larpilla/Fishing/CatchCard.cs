using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>The moment you see what it is: name, weight, what it is worth, and what to do with it.</summary>
    [DefaultExecutionOrder(170)]
    public sealed class CatchCard : MonoBehaviour
    {
        public LocalPlayer player; FishProp fish; Transform board; MeshRenderer strip; LarpText kind, name_, facts, news, words; float until, shown; Vector3 at; bool jump;
        public bool IsOpen => fish != null; public FishProp Fish => fish; public UiKit.Button KeepButton { get; private set; } public UiKit.Button FreeButton { get; private set; }

        void OnEnable() => Angler.Caught += Show; void OnDisable() => Angler.Caught -= Show;

        void Build()
        {
            board = new GameObject("Catch") { layer = Layers.Private }.transform; board.SetParent(transform, false); UiKit.AddSlab(board, new Vector3(0f, 0f, -0.012f), new Vector3(0.40f, 0.30f, 0.018f), Palette.Ink, 0.5f); strip = UiKit.AddSlab(board, new Vector3(0f, 0.121f, 0f), new Vector3(0.376f, 0.036f, 0.010f), Palette.Bone, 0.9f);
            kind = LarpText.Create(board, "", new Vector3(0f, 0.121f, 0.007f), 0.022f, Palette.Ink, Align.Centre, Face.Title); name_ = LarpText.Create(board, "", new Vector3(0f, 0.078f, 0.002f), 0.034f, Palette.Bone, Align.Centre, Face.Title, 0.37f); facts = LarpText.Create(board, "", new Vector3(0f, 0.042f, 0.002f), 0.019f, Palette.Teal, Align.Centre, Face.Body, 0.37f); news = LarpText.Create(board, "", new Vector3(0f, 0.016f, 0.002f), 0.018f, Palette.Hazard, Align.Centre, Face.Title, 0.37f); words = LarpText.Create(board, "", new Vector3(0f, -0.014f, 0.002f), 0.0125f, Palette.Bone, Align.Centre, Face.Body, 0.365f);
            KeepButton = UiKit.AddButton(board, "KEEP", new Vector3(-0.094f, -0.098f, 0f), new Vector2(0.176f, 0.072f), Palette.Teal, Keep, 0.028f); FreeButton = UiKit.AddButton(board, "LET GO", new Vector3(0.094f, -0.098f, 0f), new Vector2(0.176f, 0.072f), Palette.Steel, Free, 0.028f);
        }

        void Show(FishProp f, CatchNews n)
        {
            if (board == null) Build(); fish = f; until = Time.time + 40f; jump = true; var s = f.Kind; var col = FishBook.RarityColours[s.rarity]; UiKit.Paint(strip, col, 0.9f); kind.Text = FishBook.RarityNames[s.rarity]; name_.Text = s.name; facts.Text = FishBook.Weight(f.Tag.Grams) + "   " + Mathf.RoundToInt(s.Metres(f.Tag.Grams) * 100f) + " CM   " + f.Price + " BUX"; news.Text = (n.First && !s.IsJunk ? "NEW SPECIES!  " : n.Record ? "YOUR BIGGEST ONE!  " : "") + "+" + n.Xp + " XP"; words.Text = s.text;
        }
        void Keep() { if (fish == null) return; var a = Angler.One; bool ok = a != null && (a.OnHook == fish ? a.Keep() : a.Keep(fish)); if (ok) fish = null; }
        void Free() { if (fish == null) return; fish.LetGo(); fish = null; }

        void LateUpdate()
        {
            if (board == null) return; if (fish != null && (fish.Leaving || Time.time > until || (fish.transform.position - player.Body.HeadPosition).sqrMagnitude > 9f)) fish = null;
            shown = Mathf.MoveTowards(shown, fish != null ? 1f : 0f, Time.deltaTime * 6f); if (board.gameObject.activeSelf != shown > 0.01f) board.gameObject.SetActive(shown > 0.01f); if (shown <= 0.01f) return;
            Transform eye = player.eyes.transform; Vector3 ahead = eye.forward; ahead.y = 0f; ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.forward; Vector3 side = Vector3.Cross(Vector3.up, ahead) * (Angler.One != null && Angler.One.Left ? 1f : -1f);
            Vector3 want = eye.position + ahead * 0.50f + side * 0.20f + Vector3.down * 0.16f; if (jump) { jump = false; at = want; } if ((want - at).sqrMagnitude > 0.35f * 0.35f) at = Vector3.Lerp(at, want, 1f - Mathf.Exp(-Time.deltaTime * 5f)); // stays put while a finger looks for a button
            board.SetPositionAndRotation(at, Quaternion.LookRotation(eye.position - at)); board.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, shown);
        }
    }
}
