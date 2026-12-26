using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Playground swings and ropes to leap from. Grab on and your own speed sets it going.</summary>
    public sealed class Pendulum : MonoBehaviour
    {
        [Tooltip("Metres from the pivot to the grip.")] public float length = 4f;
        Vector2 lean, rate; Quaternion home; bool held;
        void Start() { home = transform.rotation; lean = new Vector2(0.06f, 0.03f); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.04f); var p = LocalPlayer.Instance; bool now = false;
            if (p != null && p.Body != null) { now = (p.Body.Left.Touching && p.World.BodyOf(p.Body.Left.BodyId) == transform) || (p.Body.Right.Touching && p.World.BodyOf(p.Body.Right.BodyId) == transform); if (now && !held) { Vector3 v = Quaternion.Inverse(home) * p.Body.Velocity; rate += new Vector2(v.x, v.z) * (0.75f / length); } }
            held = now; rate += -lean * (9.81f / length * dt); rate *= Mathf.Exp(-dt * (held ? -0.05f : 0.12f)); lean += rate * dt;
            if (lean.magnitude > 1.05f) { lean = lean.normalized * 1.05f; rate *= 0.6f; }
            transform.rotation = home * Quaternion.FromToRotation(Vector3.down, new Vector3(lean.x, -1f, lean.y).normalized);
        }
    }
}
