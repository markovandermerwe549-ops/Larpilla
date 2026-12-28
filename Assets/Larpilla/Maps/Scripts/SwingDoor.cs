using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Characters;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>
    /// Half of a pair of shop doors. It gives way to whoever comes, from either side, swings back a few times and stays
    /// shut. Nobody can be caught in it: it is only something to look at, and every player's own copy moves by itself.
    /// </summary>
    public sealed class SwingDoor : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.2f, 1.75f); [Tooltip("Hangs on the reader's right instead of the left.")] public bool right; public Color color = new Color(0.09f, 0.65f, 0.59f);
        Transform leaf; float angle, speed, look, sound; static readonly List<ApeAvatar> apes = new List<ApeAvatar>(); static float listed;

        void Start()
        {
            float side = right ? -1f : 1f, w = size.x, h = size.y; leaf = new GameObject("Leaf").transform; leaf.SetParent(transform, false); leaf.gameObject.layer = gameObject.layer; var parts = new List<(Vector3, Vector3, Color)>(); void Part(float x, float y, float sx, float sy, float sz, Color c) => parts.Add((new Vector3(side * x, y, 0f), new Vector3(sx, sy, sz), c));
            Color frame = Palette.Bone; Part(0.06f, 0.30f + h * 0.5f, 0.10f, h, 0.06f, frame); Part(w - 0.06f, 0.30f + h * 0.5f, 0.10f, h * 0.94f, 0.06f, frame); foreach (float y in new[] { 0.05f, 0.52f, 0.95f }) Part(w * 0.5f, 0.30f + h * y, w - 0.10f, 0.11f, 0.05f, frame); for (int i = 0; i < 7; i++) Part(w * (0.17f + i * 0.11f), 0.30f + h * 0.285f, w * 0.095f, h * 0.40f, 0.03f, color); for (int i = 0; i < 5; i++) { float y = 0.60f + i * 0.072f; Part(w * 0.5f, 0.30f + h * y, w - 0.18f, h * 0.045f, 0.03f, Color.Lerp(color, frame, 0.35f)); }
            UiKit.AddMerged(leaf, parts, 0.22f);
        }
        void Update()
        {
            var eye = Camera.main; if (eye == null || (eye.transform.position - transform.position).sqrMagnitude > 900f) return; if (Time.time > listed) { listed = Time.time + 1.5f; apes.Clear(); apes.AddRange(FindObjectsByType<ApeAvatar>(FindObjectsSortMode.None)); }
            float side = right ? -1f : 1f, want = 0f, most = 0f; void Feel(Vector3 at)
            {
                Vector3 q = transform.InverseTransformPoint(at); float along = -q.x * side; if (along < -0.25f || along > size.x + 0.35f || q.y < -0.3f || q.y > size.y + 0.9f || Mathf.Abs(q.z) > 0.85f) return; float near = Mathf.Clamp01(1.25f - Mathf.Abs(q.z) / 0.85f); if (near > most) { most = near; want = Mathf.Sign(q.z) * near * 84f; }
            }
            var me = LocalPlayer.Instance; if (me != null && me.Body != null) { Feel(me.Body.HeadPosition); Feel(me.Body.Left.Position); Feel(me.Body.Right.Position); } foreach (var a in apes) if (a != null && a.isActiveAndEnabled && !a.isLocal) Feel(a.Bone(ApeBone.Head).position);
            float dt = Mathf.Min(Time.deltaTime, 0.05f), pull = most > 0f ? 90f : 26f; speed += ((want - angle) * pull - speed * (most > 0f ? 16f : 3.2f)) * dt; angle = Mathf.Clamp(angle + speed * dt, -96f, 96f); leaf.localRotation = Quaternion.Euler(0f, -side * angle, 0f);
            if (Mathf.Abs(speed) > 160f && Time.time > sound) { sound = Time.time + 0.9f; Sfx.Play("cloth", transform.position, 0.35f, 0.7f, 8f); }
        }
    }
}
