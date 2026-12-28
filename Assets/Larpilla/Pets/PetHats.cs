using Larpilla.Characters;
using Larpilla.Cosmetics;
using Larpilla.Maps;
using UnityEngine;

namespace Larpilla.Pets
{
    /// <summary>Our hats on their heads: the same model, as much smaller as their skull is smaller than ours.</summary>
    public static class PetHats
    {
        /// <summary>The middle of an ape's skull, measured from the floor it stands on, and half as wide as that is. Hats are modelled around it.</summary>
        static readonly Vector3 Skull = new Vector3(0f, 0.7666f, -0.0012f); const float Wide = 0.174f;
        /// <summary>Where each pet's skull is, in its own space, and how wide. The frog's hat sits behind its eyes, the crab's on its shell.</summary>
        static (Vector3 at, float r) Of(string key) => key switch
        {
            "frog" => (new Vector3(0f, 0.166f, 0.050f), 0.074f), "cat" => (new Vector3(0f, 0.249f, 0.133f), 0.082f), "dog" => (new Vector3(0f, 0.252f, 0.130f), 0.087f), "crab" => (new Vector3(0f, 0.078f, -0.010f), 0.078f), "penguin" => (new Vector3(0f, 0.264f, 0.004f), 0.069f), "robot" => (new Vector3(0f, 0.226f, 0.002f), 0.086f), "dragon" => (new Vector3(0f, 0.270f, 0.100f), 0.069f), "mini" => (new Vector3(0f, 0.244f, 0.008f), 0.097f), "slime" => (new Vector3(0f, 0.092f, 0f), 0.080f), "ghost" => (new Vector3(0f, 0.142f, 0f), 0.096f), "bubble" => (new Vector3(0f, 0.130f, 0f), 0.128f), "hedgehog" => (new Vector3(0f, 0.086f, 0.070f), 0.055f), "mushroom" => (new Vector3(0f, 0.136f, 0f), 0.112f), "duck" => (new Vector3(0f, 0.208f, 0.059f), 0.064f), _ => (new Vector3(0f, 0.2f, 0f), 0.07f)
        };
        public static GameObject Make(CosmeticPiece piece, Transform head, PetKind kind)
        {
            var (at, r) = Of(kind.Key); var g = new GameObject("Hat"); float k = r / Wide; var rest = Vector3.zero; for (var t = head; t != null && t.name != "Model"; t = t.parent) rest += t.GetComponent<PetBone>() is PetBone b ? b.rest : t.localPosition; g.transform.SetParent(head, false); g.transform.localScale = Vector3.one * k; g.transform.localPosition = at - rest - Skull * k;
            foreach (var p in piece.parts) { if (p.root == null || p.bone != ApeBone.Head && p.bone != ApeBone.Neck) continue; var t = Object.Instantiate(p.root.gameObject, g.transform).transform; t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one; }
            var l = g.AddComponent<ProbeLit>(); l.renderers = g.GetComponentsInChildren<Renderer>(); return g;
        }
    }
}
