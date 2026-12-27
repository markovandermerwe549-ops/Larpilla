using Larpilla.Characters;
using Larpilla.Cosmetics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Larpilla.UI
{
    /// <summary>A name above an ape. Turns to face you, fades with distance, and shows who is talking.</summary>
    public sealed class NameTag : MonoBehaviour
    {
        public ApeAvatar avatar;
        LarpText label, role;
        bool wanted = true;

        /// <summary>The name, and above it the role the owner gave them, in its own colour.</summary>
        public void Show(string name, Color color, string title = "", Color tint = default) { Make(); label.Text = name; label.Color = color; role.Text = title; role.Color = tint; }
        public bool Visible { set => wanted = value; }
        void Make() { if (label != null) return; label = LarpText.Create(transform, "", Vector3.zero, 0.062f, Palette.Bone, Align.Centre, Face.Title); role = LarpText.Create(label.transform, "", new Vector3(0f, 0.062f, 0f), 0.046f, Palette.Bone, Align.Centre, Face.Title); }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Turn;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Turn;
        /// <summary>Every camera that films reads it from the front. A mirror already turns the back of it round.</summary>
        void Turn(ScriptableRenderContext context, Camera cam)
        {
            Camera eye = Camera.main; if (label == null || eye == null || !label.gameObject.activeSelf) return;
            Vector3 to = transform.position - (Mirror.Rendering ? eye : cam).transform.position; if (to.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(-to, Vector3.up);
        }

        void LateUpdate()
        {
            Camera eye = Camera.main; if (label == null || avatar == null || eye == null) return;
            Vector3 at = avatar.Pose.Head + Vector3.up * 0.36f, to = at - eye.transform.position; float d = to.magnitude;
            bool on = wanted && d > 0.4f && d < 22f; if (label.gameObject.activeSelf != on) label.gameObject.SetActive(on);
            if (!on) return;
            transform.position = at;
            // Grows a little with distance so it stays readable, then shrinks away instead of popping.
            transform.localScale = Vector3.one * (Mathf.Clamp(d / 4f, 0.8f, 2.4f) * Mathf.Clamp01((22f - d) / 3f) * (1f + 0.12f * avatar.Pose.Voice));
        }
    }
}
