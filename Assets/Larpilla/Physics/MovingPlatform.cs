using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Slides back and forth. Hands holding it are carried by the solver; a body resting on it is carried here.</summary>
    public sealed class MovingPlatform : MonoBehaviour
    {
        public float distance = 5f, period = 9f, phase; public Vector3 halfSize = new Vector3(1.3f, 0.2f, 1.3f);
        Vector3 home, last;
        void Start() { home = last = transform.position; }
        void Update()
        {
            float t = Mathf.Repeat(SharedClock.Now / period + phase, 1f), k = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(t * 2f, 1f)) * 2f - 1f;
            transform.position = home + transform.right * (k * distance * 0.5f); Vector3 moved = transform.position - last; last = transform.position;
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || p.Body.AnyHandTouching || !p.Body.BodyGrounded) return;
            Vector3 q = transform.InverseTransformPoint(p.Body.TorsoPosition); if (Mathf.Abs(q.x) < halfSize.x + 0.1f && Mathf.Abs(q.z) < halfSize.z + 0.1f && q.y > 0f && q.y < 0.7f) p.Body.Origin += moved;
        }
    }
}
