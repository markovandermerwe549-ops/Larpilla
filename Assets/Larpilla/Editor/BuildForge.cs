using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Larpilla.Maps;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Larpilla.EditorTools
{
    /// <summary>
    /// The Larpilla menu. "Build Everything" assembles scenes and prefabs from the art; the rest make players. From a
    /// terminal: -executeMethod Larpilla.EditorTools.BuildForge.Assemble, .Apk or .Windows.
    /// </summary>
    public static class BuildForge
    {
        public const string ApkPath = "Builds/Larpilla.apk", WindowsPath = "Builds/PCVR/Larpilla.exe";

        [MenuItem("Larpilla/Build Everything", priority = 0)]
        public static void Assemble()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return; if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var steps = new (string say, Action run)[] { ("Project settings", ProjectForge.All), ("Prefabs", PrefabForge.All), ("Maps", MapForge.All), ("First scene", BootForge.Build), ("Occlusion culling", BootForge.Occlude), ("Scene list", Scenes), ("Final check", () => Audit.Run()) };
            var clock = System.Diagnostics.Stopwatch.StartNew(); Forge.Forget();
            try
            {
                for (int i = 0; i < steps.Length; i++) { EditorUtility.DisplayProgressBar("LARPILLA", steps[i].say, i / (float)steps.Length); steps[i].run(); AssetDatabase.SaveAssets(); Debug.Log($"LARPILLA: {steps[i].say} done, {clock.Elapsed.TotalSeconds:0} s in."); }
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.Refresh(); EditorSceneManager.OpenScene(BootForge.Path); Debug.Log("LARPILLA is assembled. Press Play.");
        }

        static void Scenes() => EditorBuildSettings.scenes = new[] { BootForge.Path }.Concat(MapStreamer.All.Select(m => Forge.Scenes + m + ".unity")).Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        static bool Assembled => File.Exists(BootForge.Path) && EditorBuildSettings.scenes.Length > MapStreamer.All.Length;

        [MenuItem("Larpilla/Build Quest APK", priority = 20)]
        public static void Apk() => Make(BuildTarget.Android, BuildTargetGroup.Android, ApkPath, BuildOptions.None);
        [MenuItem("Larpilla/Build Quest APK (development)", priority = 21)]
        public static void DevelopmentApk() => Make(BuildTarget.Android, BuildTargetGroup.Android, ApkPath, BuildOptions.Development);
        [MenuItem("Larpilla/Build PC VR and Desktop", priority = 22)]
        public static void Windows() => Make(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, WindowsPath, BuildOptions.None);

        static void Make(BuildTarget target, BuildTargetGroup group, string path, BuildOptions options)
        {
            if (!BuildPipeline.IsBuildTargetSupported(group, target)) { Stop($"This Unity installation cannot build for {target}. Add its module in Unity Hub (for Quest: Android Build Support with OpenJDK and SDK & NDK Tools)."); return; }
            if (!Assembled) Assemble(); if (EditorUserBuildSettings.activeBuildTarget != target) EditorUserBuildSettings.SwitchActiveBuildTarget(group, target); if (target == BuildTarget.Android) { EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; EditorUserBuildSettings.buildAppBundle = false; }
            Directory.CreateDirectory(Path.GetDirectoryName(path)); var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = path, target = target, targetGroup = group, options = options });
            if (report.summary.result != BuildResult.Succeeded) { Stop($"The {target} build failed with {report.summary.totalErrors} errors. The first ones are above."); return; }
            Debug.Log($"LARPILLA: built {path}, {(File.Exists(path) ? new FileInfo(path).Length : (long)report.summary.totalSize) / 1048576f:0} MB, in {report.summary.totalTime.TotalMinutes:0.0} minutes."); if (!Application.isBatchMode) EditorUtility.RevealInFinder(path);
        }
        static void Stop(string why) { if (Application.isBatchMode) { Debug.LogError(why); EditorApplication.Exit(1); } else { Debug.LogError(why); EditorUtility.DisplayDialog("LARPILLA", why, "OK"); } }

        /// <summary>The first time the project opens there are no scenes yet, only what they are made of.</summary>
        [InitializeOnLoadMethod]
        static void Welcome()
        {
            if (Application.isBatchMode || Assembled || SessionState.GetBool("Larpilla.Asked", false)) return; SessionState.SetBool("Larpilla.Asked", true);
            EditorApplication.delayCall += () => { if (EditorUtility.DisplayDialog("Welcome to LARPILLA", "The scenes and prefabs have not been assembled yet. It is done once, takes a few minutes, and can be repeated from the Larpilla menu.", "Assemble now", "Later")) Assemble(); };
        }
    }
}
