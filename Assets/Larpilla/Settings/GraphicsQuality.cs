using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

namespace Larpilla
{
    /// <summary>
    /// Turns the graphics page into real settings: resolution, foveation, refresh rate and which version of the world
    /// shader runs. Automatic picks by headset. If frames keep arriving late, resolution steps down before anything else.
    /// </summary>
    public sealed class GraphicsQuality : MonoBehaviour
    {
        /// <summary>Set by the OpenXR feature when the headset can do it.</summary>
        public static Func<float, bool> RequestRefreshRate = _ => false;
        readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        float scale = 1f, basis = 1f, slow, asked; int seen = -1;

        static bool Is(string s) => SystemInfo.deviceModel.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0;
        public static QualityLevel Resolve(QualityLevel q) => q != QualityLevel.Auto ? q : !Application.isMobilePlatform ? QualityLevel.High : Is("Quest 3") ? QualityLevel.High : QualityLevel.Medium;
        /// <summary>Real-time shadows from apes and loose things: Quest 3 and PC only.</summary>
        public static bool Shadows { get; private set; }
        static float DefaultRate => !Application.isMobilePlatform ? 0f : Is("Quest 3") ? 90f : 72f;

        // The pipeline sets the headset's resolution from its own asset every frame, so that is what has to change. In the
        // editor that asset is a file, so it gets its own value back at the end.
        float authored = 1f;
        static float Scale { get => UniversalRenderPipeline.asset != null ? UniversalRenderPipeline.asset.renderScale : 1f; set { var a = UniversalRenderPipeline.asset; if (a != null && Mathf.Abs(a.renderScale - value) > 0.01f) a.renderScale = value; } }
        void OnEnable() { QualitySettings.SetQualityLevel(Mathf.Min(Application.isMobilePlatform ? 0 : 1, QualitySettings.count - 1), true); authored = Scale; PlayerProfile.Changed += Apply; }
        void OnDisable() { PlayerProfile.Changed -= Apply; Scale = authored; }

        void Apply()
        {
            var s = PlayerProfile.Current.settings; var q = Resolve(s.quality);
            Shadows = q == QualityLevel.High; basis = q == QualityLevel.Low ? 0.85f : q == QualityLevel.Medium ? 1f : Application.isMobilePlatform ? 1.1f : 1.25f; scale = Mathf.Min(scale, basis); if (slow <= 0f) scale = basis;
            QualitySettings.lodBias = q == QualityLevel.Low ? 0.8f : q == QualityLevel.Medium ? 1.1f : 1.6f; QualitySettings.vSyncCount = XRSettings.isDeviceActive ? 0 : 1;
            if (q == QualityLevel.Low) Shader.EnableKeyword("LARP_LOW"); else Shader.DisableKeyword("LARP_LOW");
            if (Shadows) Shader.EnableKeyword("LARP_SHADOWS"); else Shader.DisableKeyword("LARP_SHADOWS");
            Scale = XRSettings.isDeviceActive ? scale : 1f;
            SubsystemManager.GetSubsystems(displays); foreach (var d in displays) if (d.running) d.foveatedRenderingLevel = s.foveation / 3f;
            float hz = s.refreshRate > 0 ? s.refreshRate : DefaultRate; if (hz > 0f && hz != asked && RequestRefreshRate(hz)) asked = hz;
        }

        void Update()
        {
            // The display starts a few frames after we do.
            SubsystemManager.GetSubsystems(displays); int running = 0; foreach (var d in displays) if (d.running) running++; if (running != seen) { seen = running; Apply(); }
            if (!XRSettings.isDeviceActive || Time.timeSinceLevelLoad < 8f) return;
            float hz = 72f; foreach (var d in displays) if (d.running && d.TryGetDisplayRefreshRate(out float now) && now > 0f) hz = now; float budget = 1f / hz; slow = Mathf.Clamp(slow + (Time.unscaledDeltaTime > budget * 1.35f ? 0.05f : -0.012f), 0f, 3f);
            if (slow >= 3f && scale > 0.72f) { slow = 0f; scale -= 0.08f; Scale = scale; Debug.Log($"Frames were late, so resolution is now {scale:0.00}."); }
        }
    }
}
