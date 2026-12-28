using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Pets
{
    /// <summary>Feels whether one of our open hands is stroking a pet: close to it, moving, not hitting.</summary>
    public sealed class StrokeSense
    {
        float stroked, again, buzz; readonly Vector3[] was = new Vector3[2];
        /// <summary>True about once a second while it is being stroked. The hand passes through and does not push us away.</summary>
        public bool Feel(LocalPlayer me, PetBody body, Vector3 at, int not = -1)
        {
            bool any = false; Vector3 head = body.Head.position + Vector3.up * 0.03f, middle = at + Vector3.up * (body.Kind.Tall * 0.45f); for (int h = 0; h < 2; h++)
            {
                Vector3 p = h == 0 ? me.Body.Left.Target : me.Body.Right.Target; float v = ((p - was[h]) / Mathf.Max(Time.deltaTime, 0.001f) - me.Body.Velocity).magnitude; was[h] = p; if (h == not || (h == 0 ? me.Frame.LeftGrab : me.Frame.RightGrab) || Mathf.Min((p - head).magnitude, (p - middle).magnitude) > 0.17f) continue;
                me.KeepFree(h == 0); if (v < 0.05f || v > 2.6f) continue; any = true; if (Time.time > buzz) { buzz = Time.time + 0.12f; me.Input.Rumble(h == 0, 0.13f, 0.03f); }
            }
            stroked = any ? stroked + Time.deltaTime : Mathf.Max(0f, stroked - Time.deltaTime * 2f); if (stroked < 0.22f || Time.time < again) return false; again = Time.time + 1.1f; Sfx.Play("pet_purr", body.Head.position, 0.5f, 1f, 5f); PetJoyBurst.Hearts(body.Head.position + Vector3.up * 0.08f, 3); return true;
        }
    }
}
