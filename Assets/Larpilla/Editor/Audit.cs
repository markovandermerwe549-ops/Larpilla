using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Larpilla.Maps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Larpilla.EditorTools
{
    /// <summary>Walks every prefab and scene and lists missing scripts and empty references. Runs after each assembly, and from the menu.</summary>
    public static class Audit
    {
        /// <summary>References that are allowed to be empty, as Type.field.</summary>
        static readonly HashSet<string> Optional = new HashSet<string> { "GearModel.crank", "GearModel.spool", "ProbeLit.point", "SurfaceAudio.player", "SurfaceAudio.slide", "SurfaceAudio.wind", "WeatherFollow.sound", "PressButton.cap", "Launcher.bed", "ApeAvatar.Interest", "ArcadeCabinet.screen" };

        [MenuItem("Larpilla/Check Project", priority = 1)]
        public static void Menu() { var found = Run(); if (found.Count == 0) Debug.Log("LARPILLA: every prefab and scene is complete."); }

        public static List<string> Run()
        {
            var found = new List<string>(); foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Larpilla" })) { string path = AssetDatabase.GUIDToAssetPath(guid); var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g != null) Look(g, path, found); }
            foreach (string scene in new[] { BootForge.Path }.Concat(MapStreamer.All.Select(m => Forge.Scenes + m + ".unity"))) { var s = EditorSceneManager.OpenScene(scene, OpenSceneMode.Single); foreach (var g in s.GetRootGameObjects()) Look(g, scene, found); }
            EditorSceneManager.OpenScene(BootForge.Path, OpenSceneMode.Single); foreach (string f in found.Take(40)) Debug.LogError("LARPILLA: " + f); if (found.Count > 40) Debug.LogError($"LARPILLA: and {found.Count - 40} more."); return found;
        }

        static void Look(GameObject root, string where, List<string> found)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) found.Add($"{where}: '{t.name}' has a script that no longer exists.");
                if (t.TryGetComponent(out Renderer r) && !(r is ParticleSystemRenderer) && r.sharedMaterials.Any(m => m == null)) found.Add($"{where}: '{t.name}' has no material."); if (t.TryGetComponent(out MeshFilter f) && f.sharedMesh == null && !t.TryGetComponent(out UI.LarpText _)) found.Add($"{where}: '{t.name}' has no mesh.");
                foreach (var c in t.GetComponents<MonoBehaviour>())
                {
                    if (c == null || c.GetType().Namespace?.StartsWith("Larpilla") != true) continue;
                    foreach (var field in c.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                    {
                        if (field.IsNotSerialized || Optional.Contains(c.GetType().Name + "." + field.Name)) continue; string name = $"{where}: {c.GetType().Name}.{field.Name} on '{t.name}'";
                        if (typeof(Object).IsAssignableFrom(field.FieldType)) { if ((Object)field.GetValue(c) == null) found.Add(name + " is empty."); }
                        else if (field.FieldType.IsArray && typeof(Object).IsAssignableFrom(field.FieldType.GetElementType()) && field.GetValue(c) is Object[] list && list.Any(o => o == null)) found.Add(name + " has an empty slot.");
                    }
                }
            }
        }
    }
}
