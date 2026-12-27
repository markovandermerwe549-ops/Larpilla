using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Close a hand on the cable and go. Let go whenever you like: you keep the speed.</summary>
    public sealed class ZipLine : MonoBehaviour
    {
        public Vector3 end; public AudioSource whirr;
        const float Top = 11f; int hand = -1; float speed, from;
        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return;
            Vector3 a = transform.position, d = end - a; float len = d.magnitude; d /= len;
            if (hand < 0)
            {
                for (int h = 0; h < 2; h++)
                {
                    if (!(h == 0 ? p.Frame.LeftGrab : p.Frame.RightGrab)) continue;
                    Vector3 q = h == 0 ? p.Body.Left.Position : p.Body.Right.Position; float t = Vector3.Dot(q - a, d); if (t < 0f || t > len - 1.2f || (a + d * t - q).magnitude > 0.24f) continue;
                    hand = h; from = t; speed = Mathf.Max(1.5f, Vector3.Dot(p.Body.Velocity, d)); Sfx.Play("zip_on", q, 0.8f); p.Input.Rumble(h == 0, 0.8f, 0.05f); break;
                }
                if (hand < 0) return;
            }
            Vector3 grip = hand == 0 ? p.Body.Left.Target : p.Body.Right.Target; float along = Vector3.Dot(grip - a, d); bool holding = hand == 0 ? p.Frame.LeftGrab : p.Frame.RightGrab;
            if (!holding || along > len - 1f || p.Held) { if (along - from > len * 0.6f) Savings.Career.Count(Economy.Stat.ZipLines); hand = -1; p.Body.GravityScale = 1f; if (whirr != null) whirr.Stop(); return; }
            speed = Mathf.Min(Top, speed + (9.81f * -d.y * 1.4f + 1.2f) * Time.deltaTime); p.Body.GravityScale = 0f;
            p.Body.Velocity = d * speed + Vector3.ClampMagnitude(a + d * along - grip, 0.4f) * 9f; p.Input.Rumble(hand == 0, 0.08f + speed * 0.02f, 0.03f);
            if (whirr != null) { whirr.transform.position = grip; whirr.pitch = 0.6f + speed * 0.09f; whirr.volume = PlayerProfile.Current.settings.effectsVolume / 9f * Mathf.Clamp01(speed / 8f); if (!whirr.isPlaying) whirr.Play(); }
        }
        void OnDisable() { if (hand >= 0 && LocalPlayer.Instance != null && LocalPlayer.Instance.Body != null) LocalPlayer.Instance.Body.GravityScale = 1f; hand = -1; }
    }
}
