using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Hands that hold things. Close a hand on something loose to take it, open it to throw.</summary>
    public sealed class Grabber : MonoBehaviour
    {
        public LocalPlayer player;
        public LayerMask loose = ~0;
        /// <summary>Hands that are busy with something this component does not manage, such as the camera.</summary>
        public static readonly bool[] Taken = new bool[2]; static Grabber one;
        public static bool Holding(int hand) => one != null && one.held[hand] != null;
        /// <summary>Puts something straight into a hand that has just closed.</summary>
        public static void Give(bool left, Throwable t) { if (one == null) return; int h = left ? 0 : 1; t.Take(left); one.held[h] = t; one.was[h] = true; one.player.Input.Rumble(left, 0.4f, 0.04f); Sfx.Play("grab", t.transform.position, 0.5f); }
        void OnEnable() { one = this; Taken[0] = Taken[1] = false; }
        readonly Throwable[] held = new Throwable[2]; readonly bool[] was = new bool[2]; readonly Collider[] near = new Collider[12];
        readonly Vector3[,] trail = new Vector3[2, 6]; readonly Quaternion[] lastTurn = { Quaternion.identity, Quaternion.identity }; readonly Vector3[] spin = new Vector3[2]; int at;

        void Update()
        {
            if (player.Body == null) return;
            at = (at + 1) % 6; float dt = Mathf.Max(Time.deltaTime, 0.001f);
            for (int h = 0; h < 2; h++)
            {
                bool left = h == 0, grab = left ? player.Frame.LeftGrab : player.Frame.RightGrab; Vector3 p = left ? player.Body.Left.Position : player.Body.Right.Position; Quaternion q = left ? player.LeftHandRotation : player.RightHandRotation;
                (q * Quaternion.Inverse(lastTurn[h])).ToAngleAxis(out float angle, out Vector3 axis); if (angle > 180f) angle -= 360f; spin[h] = Vector3.Lerp(spin[h], float.IsInfinity(axis.x) ? Vector3.zero : axis * (angle * Mathf.Deg2Rad / dt), 0.4f); lastTurn[h] = q; trail[h, at] = p;
                if (held[h] != null && !held[h].HeldHere) held[h] = null; // someone else took it
                if (grab && !was[h] && held[h] == null && !Taken[h])
                {
                    int n = UnityEngine.Physics.OverlapSphereNonAlloc(p + q * new Vector3(0f, -0.02f, 0.06f), 0.17f, near, loose, QueryTriggerInteraction.Collide); Throwable best = null; float far = 99f;
                    for (int i = 0; i < n; i++) { var t = near[i].GetComponentInParent<Throwable>(); if (t == null || t.HeldHere) continue; float d = (t.transform.position - p).sqrMagnitude; if (d < far) { far = d; best = t; } }
                    if (best != null) { best.Take(left); held[h] = best; player.Input.Rumble(left, 0.4f, 0.04f); Sfx.Play("grab", p, 0.5f); }
                }
                else if (!grab && held[h] != null) { Vector3 v = (trail[h, at] - trail[h, (at + 2) % 6]) / (dt * 4f); held[h].Drop(v * 1.15f, spin[h]); held[h] = null; }
                was[h] = grab;
            }
        }
    }
}
