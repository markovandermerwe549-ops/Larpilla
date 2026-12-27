using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace Larpilla.EditorTools
{
    /// <summary>Project settings as code: identity, Android, rendering and OpenXR. Safe to run as often as you like.</summary>
    public static class ProjectForge
    {
        public const string Package = "com.larpilla.vr";

        public static void All() { Identity(); LayersAndPhysics(); Rendering(); Xr(BuildTargetGroup.Android); Xr(BuildTargetGroup.Standalone); AssetDatabase.SaveAssets(); }

        // ---- who we are --------------------------------------------------------------------------------------------

        static void Identity()
        {
            var android = NamedBuildTarget.Android; var pc = NamedBuildTarget.Standalone; PlayerSettings.companyName = "LARPILLA"; PlayerSettings.legacyClampBlendShapeWeights = false; /* talking opens a mouth to 200% */ PlayerSettings.productName = "LARPILLA"; if (PlayerSettings.bundleVersion == "0.1" || PlayerSettings.bundleVersion == "1.0") PlayerSettings.bundleVersion = "0.10.0"; if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(android, Package); PlayerSettings.SetApplicationIdentifier(pc, Package); PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP); PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Release); PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan }); PlayerSettings.SetMobileMTRendering(android, true); PlayerSettings.Android.forceInternetPermission = true; PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; PlayerSettings.gpuSkinning = true; PlayerSettings.bakeCollisionMeshes = true; PlayerSettings.enableFrameTimingStats = true;
            // Textures repeat over whole maps here. Half-precision UVs would make them swim, so only normals and tangents are packed.
            PlayerSettings.stripUnusedMeshComponents = false; Settings("ProjectSettings/ProjectSettings.asset", s => { Set(s, "VertexChannelCompressionMask", 1 << 1 | 1 << 2); Set(s, "activeInputHandler", 1); });
            var icon = Forge.TryLoad<Texture2D>(Forge.Root + "UserInterface/Branding/T_Icon.png"); if (icon != null) foreach (var t in new[] { android, pc, NamedBuildTarget.Unknown }) { int n = Mathf.Max(1, PlayerSettings.GetIconSizes(t, IconKind.Any).Length); PlayerSettings.SetIcons(t, Enumerable.Repeat(icon, n).ToArray(), IconKind.Any); }
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
        }

        static void Settings(string file, Action<SerializedObject> change) { var all = AssetDatabase.LoadAllAssetsAtPath(file); if (all.Length == 0) { Debug.LogWarning(file + " could not be opened, so some settings were left alone."); return; } var s = new SerializedObject(all[0]); change(s); s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(all[0]); }
        static void Set(SerializedObject s, string name, int value) { var p = s.FindProperty(name); if (p != null) p.intValue = value; else Debug.LogWarning($"This Unity version has no setting called {name}."); }

        static void LayersAndPhysics()
        {
            Settings("ProjectSettings/TagManager.asset", s => { var l = s.FindProperty("layers"); foreach (var (i, n) in new[] { (Layers.Loose, "Loose"), (Layers.Body, "Body"), (Layers.Block, "Block"), (Layers.Stage, "Stage"), (Layers.Private, "Private"), (Layers.Target, "Target") }) l.GetArrayElementAtIndex(i).stringValue = n; });
            UnityEngine.Physics.defaultContactOffset = 0.005f; UnityEngine.Physics.sleepThreshold = 0.01f; UnityEngine.Physics.bounceThreshold = 0.6f; UnityEngine.Physics.reuseCollisionCallbacks = true; Settings("ProjectSettings/TimeManager.asset", s => { var p = s.FindProperty("Fixed Timestep"); if (p != null && p.propertyType == SerializedPropertyType.Float) p.floatValue = 1f / 72f; });
        }

        // ---- rendering ---------------------------------------------------------------------------------------------

        static void Rendering()
        {
            var quest = Pipeline("Quest", 4, 1024, 12f, 1f); var pc = Pipeline("PC", 4, 2048, 22f, 1f); GraphicsSettings.defaultRenderPipeline = quest;
            Settings("ProjectSettings/QualitySettings.asset", s =>
            {
                var levels = s.FindProperty("m_QualitySettings"); levels.arraySize = 2; var both = new[] { ("Quest", quest), ("PC", pc) };
                for (int i = 0; i < 2; i++)
                {
                    var q = levels.GetArrayElementAtIndex(i); void I(string n, int v) { var p = q.FindPropertyRelative(n); if (p == null) return; if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; }
                    q.FindPropertyRelative("name").stringValue = both[i].Item1; q.FindPropertyRelative("customRenderPipeline").objectReferenceValue = both[i].Item2; I("pixelLightCount", 1); I("antiAliasing", 4); I("anisotropicTextures", 1); I("vSyncCount", 0); I("skinWeights", 4); I("softParticles", 0); I("realtimeReflectionProbes", 0); I("globalTextureMipmapLimit", 0); I("particleRaycastBudget", i == 0 ? 96 : 512); I("asyncUploadTimeSlice", 1); I("asyncUploadBufferSize", 16); I("streamingMipmapsActive", 0);
                    var bias = q.FindPropertyRelative("lodBias"); if (bias != null) bias.floatValue = 1.1f; var skip = q.FindPropertyRelative("excludedTargetPlatforms"); if (skip != null) { skip.arraySize = 1; skip.GetArrayElementAtIndex(0).stringValue = i == 0 ? "Standalone" : "Android"; }
                }
                Set(s, "m_CurrentQuality", 0); var each = s.FindProperty("m_PerPlatformDefaultQuality"); if (each != null && each.isArray) for (int i = 0; i < each.arraySize; i++) { var p = each.GetArrayElementAtIndex(i); var name = p.FindPropertyRelative("first"); var level = p.FindPropertyRelative("second"); if (name != null && level != null) level.intValue = name.stringValue == "Standalone" ? 1 : 0; }
            });
        }

        /// <summary>Made from nothing instead of copied from a template, whose desktop extras cost a headset dearly.</summary>
        static UniversalRenderPipelineAsset Pipeline(string name, int samples, int shadowMap, float shadowReach, float scale)
        {
            string folder = Forge.Root + "Settings/Rendering/"; Forge.Folder(folder); string rendererPath = folder + $"Renderer_{name}.asset", path = folder + $"URP_{name}.asset"; var renderer = Forge.TryLoad<UniversalRendererData>(rendererPath);
            if (renderer == null) { renderer = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(renderer, rendererPath); }
            renderer.postProcessData = null; renderer.renderingMode = RenderingMode.Forward; renderer.depthPrimingMode = DepthPrimingMode.Disabled; renderer.intermediateTextureMode = IntermediateTextureMode.Auto; renderer.shadowTransparentReceive = false; EditorUtility.SetDirty(renderer);
            var asset = Forge.TryLoad<UniversalRenderPipelineAsset>(path); if (asset == null) { asset = UniversalRenderPipelineAsset.Create(renderer); AssetDatabase.CreateAsset(asset, path); }
            asset.supportsHDR = false; asset.supportsCameraDepthTexture = false; asset.supportsCameraOpaqueTexture = false; asset.msaaSampleCount = samples; asset.renderScale = scale; asset.useSRPBatcher = true; asset.supportsDynamicBatching = false; asset.shadowDistance = shadowReach; asset.shadowCascadeCount = 1; asset.shadowDepthBias = 1.2f; asset.shadowNormalBias = 0.6f;
            var s = new SerializedObject(asset); void I(string n, int v) { var p = s.FindProperty(n); if (p != null) p.intValue = v; } void B(string n, bool v) { var p = s.FindProperty(n); if (p != null) p.boolValue = v; }
            I("m_GPUResidentDrawerMode", 0); I("m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel); B("m_MainLightShadowsSupported", true); I("m_MainLightShadowmapResolution", shadowMap); I("m_AdditionalLightsRenderingMode", (int)LightRenderingMode.Disabled); B("m_AdditionalLightShadowsSupported", false); B("m_SoftShadowsSupported", true); I("m_SoftShadowQuality", (int)SoftShadowQuality.Low); B("m_MixedLightingSupported", false); B("m_SupportsLightCookies", false); B("m_SupportsLightLayers", false); B("m_ReflectionProbeBlending", false); B("m_ReflectionProbeBoxProjection", false); B("m_ReflectionProbeAtlas", false);
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset); return asset;
        }

        // ---- headsets ----------------------------------------------------------------------------------------------

        static readonly string[] Quest = { "MetaQuestFeature", "OculusTouchControllerProfile", "MetaQuestTouchPlusControllerProfile", "MetaQuestTouchProControllerProfile", "FoveatedRenderingFeature", "XrPerformanceSettingsFeature", "RefreshRateFeature" };
        static readonly string[] Desk = { "OculusTouchControllerProfile", "MetaQuestTouchPlusControllerProfile", "MetaQuestTouchProControllerProfile", "ValveIndexControllerProfile", "HTCViveControllerProfile", "MicrosoftMotionControllerProfile", "KHRSimpleControllerProfile", "RefreshRateFeature" };

        static void Xr(BuildTargetGroup group)
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget all);
            if (all == null) { Forge.Folder("Assets/XR"); all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>(); AssetDatabase.CreateAsset(all, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset"); EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, all, true); }
            var s = all.SettingsForBuildTarget(group); if (s == null) { s = ScriptableObject.CreateInstance<XRGeneralSettings>(); s.name = group + " Settings"; AssetDatabase.AddObjectToAsset(s, all); all.SetSettingsForBuildTarget(group, s); }
            if (s.Manager == null) { var m = ScriptableObject.CreateInstance<XRManagerSettings>(); m.name = group + " Providers"; AssetDatabase.AddObjectToAsset(m, all); s.Manager = m; } s.InitManagerOnStart = true; EditorUtility.SetDirty(all); AssetDatabase.SaveAssets();
            if (!s.Manager.activeLoaders.Any(l => l is OpenXRLoader) && !XRPackageMetadataStore.AssignLoader(s.Manager, typeof(OpenXRLoader).FullName, group)) throw new InvalidOperationException($"OpenXR could not be switched on for {group}. Is com.unity.xr.openxr installed?");
            UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(group); var xr = OpenXRSettings.GetSettingsForBuildTargetGroup(group); if (xr == null) throw new InvalidOperationException($"No OpenXR settings for {group}. Open Project Settings > XR Plug-in Management once, then run this again.");
            var want = group == BuildTargetGroup.Android ? Quest : Desk; var on = new List<string>(); foreach (var f in xr.GetFeatures<OpenXRFeature>()) if (f != null && want.Contains(f.GetType().Name)) { f.enabled = true; EditorUtility.SetDirty(f); on.Add(f.GetType().Name); }
            if (group == BuildTargetGroup.Android) Headsets(xr.GetFeatures<OpenXRFeature>().First(f => f != null && f.GetType().Name == "MetaQuestFeature"));
            xr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced; EditorUtility.SetDirty(xr); AssetDatabase.SaveAssets(); foreach (string must in group == BuildTargetGroup.Android ? new[] { "MetaQuestFeature", "OculusTouchControllerProfile" } : new[] { "OculusTouchControllerProfile" }) if (!on.Contains(must)) throw new InvalidOperationException($"OpenXR feature {must} is missing for {group}.");
            var absent = want.Except(on).ToArray(); if (absent.Length > 0) Debug.Log($"OpenXR on {group}: this package version does not offer {string.Join(", ", absent)}. Carrying on without.");
        }

        /// <summary>Quest 2, 3 and 3S. Leaving Quest Pro out also keeps the plugin from asking players for eye tracking, which this game has no use for.</summary>
        static void Headsets(OpenXRFeature quest)
        {
            var s = new SerializedObject(quest); var all = s.FindProperty("targetDevices"); if (all == null) return; string[] ours = { "quest2", "eureka", "quest3s" };
            for (int i = 0; i < all.arraySize; i++) { var d = all.GetArrayElementAtIndex(i); d.FindPropertyRelative("enabled").boolValue = ours.Contains(d.FindPropertyRelative("manifestName").stringValue); }
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(quest);
        }
    }
}
