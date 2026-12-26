using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Trampolines give back what you bring, plus a little. Launch pads simply throw.</summary>
    public sealed class Launcher : MonoBehaviour
    {
        public float radius = 1.2f, speed = 8f;
        [Tooltip("On for trampolines: answers to how hard you land.")] public bool spring;
        public Transform bed;
        float ready, dip; Vector3 rest;

        void Start() { if (bed != null) rest = bed.localPosition; }
        void Update()
        {
            dip = Mathf.MoveTowards(dip, 0f, Time.deltaTime * 1.6f); if (bed != null) bed.localPosition = rest + Vector3.down * (dip * Mathf.Cos(dip * 30f));
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || Time.time < ready) return;
            Vector3 d = p.Body.TorsoPosition - transform.position; float vy = p.Body.Velocity.y;
            if (new Vector2(d.x, d.z).sqrMagnitude > radius * radius || d.y < -0.3f || d.y > 0.42f || vy > (spring ? -0.8f : 1f)) return;
            float up = spring ? Mathf.Clamp(-vy * 0.9f + 2.6f, 4.5f, speed) : speed;
            p.Body.Velocity = new Vector3(p.Body.Velocity.x, up, p.Body.Velocity.z);
            ready = Time.time + 0.35f; dip = 0.16f; Sfx.Play(spring ? "boing" : "launch", transform.position, 0.6f + up * 0.04f, 1.25f - up * 0.03f); p.Input.Rumble(true, 0.7f, 0.08f); p.Input.Rumble(false, 0.7f, 0.08f);
        }
    }
}
