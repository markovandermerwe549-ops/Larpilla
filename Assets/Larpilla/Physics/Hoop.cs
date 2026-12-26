using System.Collections.Generic;
using Larpilla.Audio;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Counts baskets, whoever throws them.</summary>
    public sealed class Hoop : MonoBehaviour
    {
        public float radius = 0.29f; public UI.LarpText score; public ParticleSystem confetti;
        readonly Dictionary<Throwable, float> last = new Dictionary<Throwable, float>(); int points;
        void Update()
        {
            foreach (var t in Throwable.Everything)
            {
                Vector3 d = t.transform.position - transform.position; if (d.sqrMagnitude > 9f) { last.Remove(t); continue; }
                if (last.TryGetValue(t, out float y) && y > 0f && d.y <= 0f && y - d.y < 0.6f && new Vector2(d.x, d.z).magnitude < radius) { points++; if (score != null) score.Text = points.ToString(); if (confetti != null) confetti.Play(); Sfx.Play("swish", transform.position, 0.9f); }
                last[t] = d.y;
            }
        }
    }
}
