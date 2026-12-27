using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>For players without a headset: a dot where the mouse points, a word when there is something to press, and the keys for the first half minute.</summary>
    public sealed class DeskAim : MonoBehaviour
    {
        MeshRenderer dot; LarpText word, keys; bool over; float seen;

        public static DeskAim Attach(Transform eyes)
        {
            var a = new GameObject("Desk Aim") { layer = Layers.Private }.AddComponent<DeskAim>(); a.transform.SetParent(eyes, false); a.transform.localPosition = new Vector3(0f, 0f, 0.30f); a.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            a.dot = UiKit.AddSlab(a.transform, Vector3.zero, new Vector3(0.0022f, 0.0022f, 0.0003f), Palette.Bone, 1.4f); a.word = LarpText.Create(a.transform, "", new Vector3(0f, -0.0105f, 0f), 0.0070f, Palette.Hazard, Align.Centre, Face.Title);
            a.keys = LarpText.Create(a.transform, "WASD  WALK     SPACE  JUMP     SHIFT  RUN     CLICK OR F  PRESS     TAB  MENU", new Vector3(0f, -0.196f, 0f), 0.0078f, Palette.Bone, Align.Centre, Face.Body); return a;
        }

        /// <summary>Whether there is a button or a slider under the dot.</summary>
        public void Show(bool pressable, bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible); if (over == pressable) return; over = pressable;
            word.Text = pressable ? "CLICK" : ""; UiKit.Paint(dot, pressable ? Palette.Hazard : Palette.Bone, 1.4f); dot.transform.localScale = pressable ? new Vector3(1.9f, 1.9f, 1f) : Vector3.one;
        }

        void Update() { if (keys == null || !TermsPanel.Accepted) return; seen += Time.deltaTime; if (seen > 30f) { Destroy(keys.gameObject); keys = null; } }
    }
}
