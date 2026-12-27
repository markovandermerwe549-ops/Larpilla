using Larpilla.Arena;
using Larpilla.Characters;
using Larpilla.Maps;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>What the game needs to know about a piece of tackle's model.</summary>
    public sealed class GearModel : MonoBehaviour
    {
        [Tooltip("Rods: from the paw to the tip.")] public float length; [Tooltip("Rods: where the reel is screwed on.")] public Vector3 seat;
        [Tooltip("Reels: what turns, and where the knob is, seen from the crank. Everything else has neither.")] public Transform crank, spool; public Vector3 knob; public ProbeLit lit;
        public static GearModel Make(Gear g, Transform parent, int layer = 0)
        {
            var p = g != null ? Resources.Load<GameObject>("Gear/" + g.Key) : null; if (p == null) { Debug.LogError("No model for " + g?.Key); return null; }
            var o = Instantiate(p, parent, false); if (layer != 0) foreach (var t in o.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; return o.GetComponent<GearModel>();
        }
    }
}
