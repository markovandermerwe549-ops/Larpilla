using Larpilla.Audio;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>Hit the lit pad. Thirty seconds, fifteen pads, no excuses.</summary>
    public sealed class ReflexWall : MonoBehaviour
    {
        public Vector2 size = new Vector2(3f, 1.7f); const int Across = 5, Down = 3; const float Seconds = 30f;
        readonly UiKit.Button[] pads = new UiKit.Button[Across * Down]; LarpText line; int lit = -1, score; float left; static int best;
        void Start()
        {
            for (int i = 0; i < pads.Length; i++) { int k = i; var at = new Vector3((i % Across - (Across - 1) * 0.5f) * size.x / Across, ((Down - 1) * 0.5f - i / Across) * size.y * 0.84f / Down - size.y * 0.07f, 0f); pads[i] = UiKit.AddButton(transform, "", at, new Vector2(size.x / Across * 0.86f, size.y * 0.84f / Down * 0.84f), Palette.Steel, () => Hit(k)); }
            line = LarpText.Create(transform, "HIT ANY PAD TO START", new Vector3(0f, size.y * 0.44f, 0.01f), size.y * 0.075f, Palette.Hazard, Align.Centre, Face.Title);
        }
        void Hit(int k)
        {
            if (left <= 0f) { if (Time.time < cool) return; score = 0; left = Seconds; Light(); Sfx.Play("round_start", transform.position, 0.7f); return; }
            if (k == lit) { score++; Sfx.Play("arcade_note", transform.position, 0.8f, 0.8f + Mathf.Min(score, 40) * 0.02f); Light(); } else { left -= 1f; Sfx.Play("denied", transform.position, 0.4f); }
        }
        float cool;
        void Light() { if (lit >= 0) UiKit.Paint(pads[lit].Face, Palette.Steel); int n; do n = UnityEngine.Random.Range(0, pads.Length); while (n == lit); lit = n; UiKit.Paint(pads[lit].Face, (score / 5 % 3) switch { 0 => Palette.Teal, 1 => Palette.Hazard, _ => Palette.Alarm }, 2.4f); }
        void Update()
        {
            if (left <= 0f) return; left -= Time.deltaTime; line.Text = $"{score} HITS   {Mathf.CeilToInt(Mathf.Max(0f, left))}";
            if (left > 0f) return; UiKit.Paint(pads[lit].Face, Palette.Steel); lit = -1; bool record = score > best; best = Mathf.Max(best, score); line.Text = record ? $"NEW BEST: {score}" : $"{score} HITS   BEST {best}"; cool = Time.time + 2f; Sfx.Play(record ? "win" : "round_end", transform.position, 0.8f);
        }
    }
}
