using System;
using Larpilla.Player;
using Larpilla.UI;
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
        public float range = 11f;

        static readonly int LeftId = Shader.PropertyToID("_MainTex"), RightId = Shader.PropertyToID("_RightTex"), TintId = Shader.PropertyToID("_Color");
        readonly RenderTexture[] image = new RenderTexture[2];
        /// <summary>True while any mirror is drawing its picture.</summary>
        public static bool Rendering { get; private set; }
        Camera cam;
        MaterialPropertyBlock block;
        int turn; float due;

        static Texture2D sheen;
        /// <summary>What the glass shows before anybody has come close: a pale sky, not a black hole.</summary>
        static Texture2D Sheen { get { if (sheen != null) return sheen; const int N = 32; sheen = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Sheen", wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float t = y / (N - 1f), s = Mathf.Abs((x + y) % 21 - 10.5f) < 2.4f ? 0.06f : 0f; sheen.SetPixel(x, y, new Color(0.62f + 0.16f * t + s, 0.72f + 0.14f * t + s, 0.78f + 0.14f * t + s, 1f)); } sheen.Apply(false, true); return sheen; } }
        void Start()
        {
            block = new MaterialPropertyBlock(); glass.GetPropertyBlock(block); block.SetTexture(LeftId, Sheen); block.SetTexture(RightId, Sheen); glass.SetPropertyBlock(block);
            var g = new GameObject("Mirror Camera") { hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform, false);
            cam = g.AddComponent<Camera>(); cam.enabled = false; cam.cullingMask = layers; cam.stereoTargetEye = StereoTargetEyeMask.None; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.useOcclusionCulling = false;
            var data = cam.GetUniversalAdditionalCameraData(); data.renderShadows = false; data.renderPostProcessing = false; data.requiresColorOption = CameraOverrideOption.Off; data.requiresDepthOption = CameraOverrideOption.Off; data.allowXRRendering = false;
        }

        void OnDisable() { for (int i = 0; i < 2; i++) if (image[i] != null) { image[i].Release(); Destroy(image[i]); image[i] = null; } }

        void Show() { glass.GetPropertyBlock(block); block.SetColor(TintId, Color.white * 0.94f); block.SetTexture(LeftId, image[0]); block.SetTexture(RightId, image[1] != null ? image[1] : image[0]); glass.SetPropertyBlock(block); }

        void LateUpdate()
        {
            var player = LocalPlayer.Instance; if (player == null || player.eyes == null || cam == null) return;
            Camera eyes = player.eyes; Vector3 to = eyes.transform.position - transform.position; float far = to.magnitude;
            if (far > range || Vector3.Dot(to, transform.forward) < 0.03f || !UiKit.InView(eyes, glass.bounds)) return; // the last picture stays, so it never goes black
            bool stereo = XRSettings.isDeviceActive && eyes.stereoEnabled, first = image[0] == null; int height = PlayerProfile.Current.settings.quality == QualityLevel.Low ? 512 : 768, width = Mathf.RoundToInt(height * size.x / size.y);
            bool fresh = Ensure(0, width, height); if (stereo) fresh |= Ensure(1, width, height); if (fresh) Show();
            // Up close every frame, or one eye per frame on slower headsets, which nobody can tell. Across the room, about 18 times a second for each eye.
            if (!first && Time.unscaledTime < due) return; due = Time.unscaledTime + (far < 3f ? 0.006f : 0.028f);
            if (!stereo) { Render(0, eyes.transform.position); return; }
            bool both = first || PlayerProfile.Current.settings.quality == QualityLevel.High && far < 3f; turn ^= 1;
            for (int e = 0; e < 2; e++) if (both || e == turn) Render(e, eyes.GetStereoViewMatrix(e == 0 ? Camera.StereoscopicEye.Left : Camera.StereoscopicEye.Right).inverse.MultiplyPoint(Vector3.zero));
        }

        bool Ensure(int i, int w, int h) { if (image[i] != null && image[i].width == w && image[i].height == h) return false; if (image[i] != null) { image[i].Release(); Destroy(image[i]); } image[i] = UiKit.Canvas("Mirror", w, h); return true; }

        void Render(int eye, Vector3 viewer)
        {
            Vector3 n = transform.forward, c = transform.position; float d = Vector3.Dot(viewer - c, n); if (d < 0.02f) return;
            Vector3 from = viewer - n * (2f * d);                     // the eye's reflection, behind the glass
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(n, transform.up));
            Vector3 p = cam.transform.InverseTransformPoint(c); float near = p.z, far = 90f, hx = size.x * 0.5f, hy = size.y * 0.5f;
            cam.nearClipPlane = near; cam.farClipPlane = near + far;
            cam.projectionMatrix = Matrix4x4.Frustum(p.x - hx, p.x + hx, p.y - hy, p.y + hy, near, near + far); // exactly the glass, from here
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = image[eye] };
            if (!RenderPipeline.SupportsRenderRequest(cam, request)) return; Rendering = true; try { RenderPipeline.SubmitRenderRequest(cam, request); } finally { Rendering = false; }
        }
    }
}
