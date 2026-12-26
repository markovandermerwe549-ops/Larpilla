using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>Feeds baked light to an object that can move. Still objects check in rarely; nothing allocates.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class ProbeLit : MonoBehaviour
    {
        [Tooltip("Left empty, every renderer below this object is used.")] public Renderer[] renderers;
        [Tooltip("Where to sample. Defaults to this transform.")] public Transform point;
        [Tooltip("Never moves, so one reading is enough.")] public bool still;

        static readonly int AmbientId = Shader.PropertyToID("_Ambient");
        static readonly Vector4[] Now = new Vector4[6];
        readonly Vector4[] shown = new Vector4[6];
        MaterialPropertyBlock block;
        Vector3 last;
        float next;
        bool first = true;

        public MaterialPropertyBlock Block => block ??= new MaterialPropertyBlock();
        /// <summary>Call after adding or removing renderers, such as a hat.</summary>
        public void Refresh() { renderers = GetComponentsInChildren<Renderer>(true); first = true; }

        void OnEnable() { if (renderers == null || renderers.Length == 0) Refresh(); if (point == null) point = transform; first = true; next = 0f; }

        void LateUpdate()
        {
            if (Time.time < next) return;
            Vector3 p = point.position;
            bool moved = (p - last).sqrMagnitude > 0.0025f;
            next = Time.time + (still ? 2f : moved ? 0f : 0.15f) + Random.value * 0.02f;
            last = p;
            LightVolume.Sample(p, Now);
            float k = first ? 1f : 1f - Mathf.Exp(-Time.deltaTime * 12f);
            first = false;
            for (int i = 0; i < 6; i++) shown[i] = Vector4.Lerp(shown[i], Now[i], still ? 1f : k);
            Block.SetVectorArray(AmbientId, shown);
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].SetPropertyBlock(block);
        }
    }
}
