using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>Darkens the edge of view while moving fast or turning, and reddens it when something hurts. A dark ring just ahead of the eyes, no post-processing.</summary>
    public sealed class Vignette : MonoBehaviour
    {
        public LocalPlayer player;
        public Material material;
        static readonly int AmountId = Shader.PropertyToID("_Amount"), ColorId = Shader.PropertyToID("_Color"); static readonly Color Red = new Color(0.55f, 0.01f, 0.03f, 1f);
        /// <summary>Knocked out: the red stays until this is off.</summary>
        public bool Out; float pain;
        public void Hurt(float strength) => pain = Mathf.Clamp01(Mathf.Max(pain, 0.35f) + strength * 0.5f);
        MeshRenderer ring; MaterialPropertyBlock block; float amount; Vector3 lastForward = Vector3.forward;

        void Start()
        {
            const int N = 48; var v = new Vector3[N * 3]; var c = new Color32[N * 3]; var t = new int[N * 12]; float[] radius = { 0.12f, 0.24f, 1.2f }; byte[] alpha = { 0, 255, 255 };
            for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2f / N; for (int k = 0; k < 3; k++) { v[i * 3 + k] = new Vector3(Mathf.Cos(a) * radius[k], Mathf.Sin(a) * radius[k], 0.2f); c[i * 3 + k] = new Color32(0, 0, 0, alpha[k]); } int j = (i + 1) % N, q = i * 12; for (int k = 0; k < 2; k++) { t[q++] = i * 3 + k; t[q++] = j * 3 + k; t[q++] = i * 3 + k + 1; t[q++] = j * 3 + k; t[q++] = j * 3 + k + 1; t[q++] = i * 3 + k + 1; } }
            var m = new Mesh { name = "Vignette", vertices = v, colors32 = c, triangles = t }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = m; ring = gameObject.AddComponent<MeshRenderer>(); ring.sharedMaterial = material; ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ring.enabled = false; block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            if (ring == null) return; pain = Mathf.Max(Out ? 0.85f : 0f, Mathf.MoveTowards(pain, 0f, Time.deltaTime * 1.5f)); if (player == null || player.Body == null || (!player.IsVR && pain <= 0f)) { ring.enabled = false; return; }
            float level = player.IsVR ? PlayerProfile.Current.settings.vignette / 9f : 0f, dt = Mathf.Max(Time.deltaTime, 0.001f);
            Vector3 f = player.Body.Yaw * Vector3.forward; float turning = Vector3.Angle(f, lastForward) / dt; lastForward = f;
            float want = level * Mathf.Clamp01((player.Body.Velocity.magnitude - 2.5f) / 7f + Mathf.Clamp01(turning / 240f));
            amount = Mathf.Lerp(amount, want, 1f - Mathf.Exp(-dt * (want > amount ? 9f : 4f)));
            float show = Mathf.Max(amount, pain); ring.enabled = show > 0.02f; if (!ring.enabled) return; block.SetColor(ColorId, Color.Lerp(Color.black, Red, pain > 0f ? pain / show : 0f));
            float close = Mathf.Lerp(3.2f, 1f, show); transform.localScale = new Vector3(close, close, 1f); block.SetFloat(AmountId, Mathf.Clamp01(show * 1.4f)); ring.SetPropertyBlock(block);
        }
    }
}
