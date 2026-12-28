using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>A fish you can look at: swimming, sulking or flopping about.</summary>
    [DefaultExecutionOrder(210)]
    public sealed class FishView : MonoBehaviour
    {
        public Species Kind { get; private set; } public MeshRenderer Face { get; private set; }
        /// <summary>1 swims along, 2 fights, 0 hangs there.</summary>
        public float Effort = 1f;
        /// <summary>1 out of the water and not happy about it.</summary>
        public float Panic;
        /// <summary>1 shows only a dark shape.</summary>
        public float Dark;
        MeshFilter shape; Maps.ProbeLit lit; bool fresh; float beat, flop, flopTo, flopAt; bool near;
        static readonly int BodyId = Shader.PropertyToID("_Body"), SwimId = Shader.PropertyToID("_Swim"), FlopId = Shader.PropertyToID("_Flop");

        /// <summary>A child object showing one species. Scale it by metres with <see cref="Species.Scale"/>.</summary>
        public static FishView Make(Transform parent, int layer = 0, bool sampled = true)
        {
            var g = new GameObject("Fish", typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer }; g.transform.SetParent(parent, false); var v = g.AddComponent<FishView>(); v.shape = g.GetComponent<MeshFilter>(); v.Face = g.GetComponent<MeshRenderer>(); v.Face.sharedMaterial = FishMeshes.Skin; v.Face.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; v.Face.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            v.lit = g.AddComponent<Maps.ProbeLit>(); v.lit.renderers = new Renderer[] { v.Face }; v.lit.enabled = sampled; v.beat = UnityEngine.Random.value * 10f; return v;
        }
        public void Show(Species s, bool closeUp = true) { if (Kind == s && near == closeUp) return; Kind = s; fresh = true; near = closeUp; shape.sharedMesh = s != null ? FishMeshes.Get(s.id, closeUp) : null; Face.enabled = s != null; }
        /// <summary>Panels bring their own light.</summary>
        public void LightWith(Vector4[] cube) { lit.enabled = false; lit.Block.SetVectorArray("_Ambient", cube); }

        void LateUpdate()
        {
            if (Kind == null || !Face.isVisible && !fresh) return; fresh = false; // whoever sees it first must not see it naked
            float dt = Time.deltaTime; beat += dt * Kind.pace * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(Effort)) * Mathf.Max(1f, Effort) * (1f + Panic * 2.2f); if (beat > 1000f) beat -= 1000f;
            if (Panic > 0f) { if (Time.time > flopAt) { flopAt = Time.time + UnityEngine.Random.Range(0.10f, 0.55f) / Mathf.Max(0.3f, Panic); flopTo = UnityEngine.Random.Range(-1f, 1f) * Panic; } } else flopTo = 0f; flop = Mathf.Lerp(flop, flopTo, 1f - Mathf.Exp(-dt * 16f));
            var b = lit.Block; b.SetVector(BodyId, new Vector4(Kind.max.z, 1f / Mathf.Max(0.05f, Kind.max.z - Kind.min.z), Dark, Kind.style)); b.SetVector(SwimId, new Vector4(Kind.amp * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(Effort)) * (Effort > 1f ? 1f + (Effort - 1f) * 0.5f : 1f), Kind.waves, beat, 0f)); b.SetFloat(FlopId, Kind.style == 3 ? 0f : flop); Face.SetPropertyBlock(b);
        }
    }
}
