using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Water you can swim in: it slows you, holds you up, and pushing it away moves you.</summary>
    public sealed class WaterVolume : MonoBehaviour
    {
        public float radius = 3f, depth = 1.2f;
        [Tooltip("Covers every lake, river and sea on the water map instead of one round pool.")] public bool charted; float level;
        bool inside; Vector3 lastLeft, lastRight; float splash;
        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.001f); Vector3 torso = p.Body.TorsoPosition, l = p.Body.Left.Position, r = p.Body.Right.Position;
            bool wet = Wet(torso, 0.05f); splash -= dt;
            Splash(l, lastLeft, dt); Splash(r, lastRight, dt);
            if (wet)
            {
                if (!inside) { float v = -p.Body.Velocity.y; if (v > 1.5f) Sfx.Play("splash", torso, Mathf.Clamp01(v / 8f)); }
                float under = Mathf.Clamp01(((charted ? level : transform.position.y) - torso.y) / 0.5f); p.Body.Velocity *= Mathf.Exp(-dt * 1.8f * under); p.Body.GravityScale = Mathf.Lerp(0.55f, -0.10f, under);
                Vector3 stroke = Vector3.zero; if (Wet(l, 0f)) stroke += (l - lastLeft) / dt - p.Body.Velocity; if (Wet(r, 0f)) stroke += (r - lastRight) / dt - p.Body.Velocity;
                if (stroke.magnitude > 1f) p.Body.AddImpulse(-Vector3.ClampMagnitude(stroke, 9f) * (dt * 1.5f));
            }
            else if (inside) p.Body.GravityScale = 1f;
            inside = wet; lastLeft = l; lastRight = r;
        }
        void Splash(Vector3 now, Vector3 was, float dt) { if (splash <= 0f && Wet(now, 0f) != Wet(was, 0f)) { splash = 0.12f; Sfx.Play("hit_water", now, Mathf.Clamp01((now - was).magnitude / dt / 6f + 0.15f)); } }
        bool Wet(Vector3 q, float margin)
        {
            if (!charted) return Pool(q, margin); var s = Fishing.WaterMap.Shipped.At(q); if (!s.Wet || q.y > s.Level - margin) return false; level = s.Level; return q.y > s.Level - s.Depth - 1.2f;
        }
        bool Pool(Vector3 q, float margin) { Vector3 d = q - transform.position; return d.y < -margin && d.y > -depth - 0.6f && d.x * d.x + d.z * d.z < radius * radius; }
        void OnDisable() { if (inside && LocalPlayer.Instance != null && LocalPlayer.Instance.Body != null) LocalPlayer.Instance.Body.GravityScale = 1f; inside = false; }
    }
}
