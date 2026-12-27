using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>One line of text that floats ahead of you, trails your gaze and gets out of the way.</summary>
    public sealed class Toast : MonoBehaviour
    {
        public Transform eyes;
        LarpText text; Transform back;
        float until, born;
        Vector3 at;

        void Awake() { text = LarpText.Create(transform, "", new Vector3(0f, 0f, 0.006f), 0.075f, Palette.Bone, Align.Centre, Face.Title, 1.7f); text.gameObject.SetActive(false); }

        public void Show(string message, Color color, float seconds = 2.8f)
        {
            text.Text = message; text.Color = color; born = Time.time; until = Time.time + seconds;
            text.gameObject.SetActive(true); text.Build(); Vector3 s = text.GetComponent<MeshFilter>().sharedMesh.bounds.size; if (back != null) Destroy(back.gameObject); back = UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.008f), new Vector3(Mathf.Ceil((s.x + 0.16f) * 10f) / 10f, Mathf.Ceil((s.y + 0.09f) * 20f) / 20f, 0.012f), Palette.Ink, 0.35f).transform; // readable in front of a bright sky
            at = Target();
        }

        Vector3 Target() { Vector3 f = eyes.forward; f.y = Mathf.Clamp(f.y, -0.35f, 0.35f); return eyes.position + f.normalized * 1.7f + Vector3.up * 0.28f; }

        void LateUpdate()
        {
            if (!text.gameObject.activeSelf || eyes == null) return;
            float left = until - Time.time, age = Time.time - born;
            if (left <= 0f) { text.gameObject.SetActive(false); if (back != null) back.gameObject.SetActive(false); return; }
            at = Vector3.Lerp(at, Target(), 1f - Mathf.Exp(-Time.deltaTime * 7f));
            Vector3 away = at - eyes.position;
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(-away.normalized, Vector3.up));
            float pop = Mathf.Clamp01(age / 0.14f), fade = Mathf.Clamp01(left / 0.3f);
            transform.localScale = Vector3.one * (Mathf.Lerp(0.7f, 1f, pop * (2f - pop)) * fade);
        }
    }
}
