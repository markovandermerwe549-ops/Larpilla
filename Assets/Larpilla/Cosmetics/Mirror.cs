using System;
using Larpilla.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

namespace Larpilla.Cosmetics
{
    /// <summary>
    /// A real mirror. For each eye a camera stands where that eye's reflection is and looks back out through the glass,
    /// so depth and parallax are right in the headset. It only costs anything while somebody is close enough to look.
    /// </summary>
    public sealed class Mirror : MonoBehaviour
    {
        [Tooltip("Width and height of the glass, which faces +Z.")] public Vector2 size = new Vector2(1.6f, 2f);
        public Renderer glass;
        public LayerMask layers = ~0;
        public float range = 4.5f;

        static readonly int LeftId = Shader.PropertyToID("_MainTex"), RightId = Shader.PropertyToID("_RightTex"), TintId = Shader.PropertyToID("_Color");
        readonly RenderTexture[] image = new RenderTexture[2];
        Camera cam;
        MaterialPropertyBlock block;
        float shown;
        int turn;

        void Start()
        {
            block = new MaterialPropertyBlock();
            var g = new GameObject("Mirror Camera") { hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform, false);
            cam = g.AddComponent<Camera>(); cam.enabled = false; cam.cullingMask = layers; cam.stereoTargetEye = StereoTargetEyeMask.None; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.useOcclusionCulling = false;
            var data = cam.GetUniversalAdditionalCameraData(); data.renderShadows = false; data.renderPostProcessing = false; data.requiresColorOption = CameraOverrideOption.Off; data.requiresDepthOption = CameraOverrideOption.Off; data.allowXRRendering = false;
            Tint(0f);
        }

        void OnDisable() { for (int i = 0; i < 2; i++) if (image[i] != null) { image[i].Release(); Destroy(image[i]); image[i] = null; } }

        void Tint(float k) { shown = k; glass.GetPropertyBlock(block); block.SetColor(TintId, Color.white * (0.94f * k)); if (image[0] != null) { block.SetTexture(LeftId, image[0]); block.SetTexture(RightId, image[1] != null ? image[1] : image[0]); } glass.SetPropertyBlock(block); }

        void LateUpdate()
        {
            var player = LocalPlayer.Instance; if (player == null || player.eyes == null || cam == null) return;
            Camera eyes = player.eyes; Vector3 to = eyes.transform.position - transform.position;
            bool active = to.magnitude < range && Vector3.Dot(to, transform.forward) > 0.05f && Vector3.Dot(eyes.transform.forward, -to.normalized) > -0.2f && glass.isVisible;
            float k = Mathf.MoveTowards(shown, active ? 1f : 0f, Time.deltaTime * 4f);
            if (active)
            {
                bool stereo = XRSettings.isDeviceActive && eyes.stereoEnabled;
                int height = PlayerProfile.Current.settings.quality == QualityLevel.Low ? 512 : 768, width = Mathf.RoundToInt(height * size.x / size.y);
                Ensure(0, width, height); if (stereo) Ensure(1, width, height);
                if (!stereo) Render(0, eyes.transform.position);
                else
                {   // one eye per frame on slower headsets: at 72 Hz nobody can tell, and it halves the cost
                    bool both = PlayerProfile.Current.settings.quality == QualityLevel.High || shown < 1f; turn ^= 1;
                    for (int e = 0; e < 2; e++) if (both || e == turn) Render(e, eyes.GetStereoViewMatrix(e == 0 ? Camera.StereoscopicEye.Left : Camera.StereoscopicEye.Right).inverse.MultiplyPoint(Vector3.zero));
                }
            }
            if (active || k != shown) Tint(k);
        }

        void Ensure(int i, int w, int h) { if (image[i] != null && image[i].width == w && image[i].height == h) return; if (image[i] != null) { image[i].Release(); Destroy(image[i]); } image[i] = new RenderTexture(w, h, 24, RenderTextureFormat.Default) { name = "Mirror", antiAliasing = 2, useMipMap = false }; }

        void Render(int eye, Vector3 viewer)
        {
            Vector3 n = transform.forward, c = transform.position; float d = Vector3.Dot(viewer - c, n); if (d < 0.02f) return;
            Vector3 from = viewer - n * (2f * d);                     // the eye's reflection, behind the glass
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(n, transform.up));
            Vector3 p = cam.transform.InverseTransformPoint(c); float near = p.z, far = 90f, hx = size.x * 0.5f, hy = size.y * 0.5f;
            cam.nearClipPlane = near; cam.farClipPlane = near + far;
            cam.projectionMatrix = Matrix4x4.Frustum(p.x - hx, p.x + hx, p.y - hy, p.y + hy, near, near + far); // exactly the glass, from here
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = image[eye] };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        }
    }
}
