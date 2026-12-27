using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>A board full of buttons is hundreds of small things to draw. From far away nobody can read it, so it is not drawn at all.</summary>
    public sealed class NearOnly : MonoBehaviour
    {
        public float range = 26f; readonly List<Renderer> all = new List<Renderer>(); bool shown = true; float next; static float stagger;
        void Start() => next = Time.time + 0.5f + (stagger = (stagger + 0.07f) % 0.4f);
        void Update()
        {
            if (Time.time < next || Camera.main == null) return; next = Time.time + 0.4f; float d = (Camera.main.transform.position - transform.position).sqrMagnitude, r = shown ? range + 2f : range; bool want = d < r * r; if (want == shown && (all.Count == 0 || all[0] == null || all[0].forceRenderingOff == !want)) return;
            shown = want; GetComponentsInChildren(true, all); foreach (var x in all) x.forceRenderingOff = !want;
        }
    }
}
