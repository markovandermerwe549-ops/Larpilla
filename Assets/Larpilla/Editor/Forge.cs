using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Larpilla.Characters;
using Larpilla.Maps;
using Larpilla.Physics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Larpilla.EditorTools
{
    /// <summary>Shared tools for the builders: finding art, making materials, hanging meshes, saving prefabs.</summary>
    public static class Forge
    {
        public const string Root = "Assets/Larpilla/", Materials = Root + "Materials/", Prefabs = Root + "Prefabs/", Scenes = Root + "Scenes/", Resources = Root + "Resources/", Models = Prefabs + "Models/";

        public static void Folder(string path) { path = path.TrimEnd('/'); if (AssetDatabase.IsValidFolder(path)) return; Folder(Path.GetDirectoryName(path).Replace('\\', '/')); AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path)); }
        public static T Load<T>(string path) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a == null) throw new FileNotFoundException($"{typeof(T).Name} not found at {path}. Is the art missing, or did it fail to import?"); return a; }
        public static T TryLoad<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);
        public static Texture2D Tex(string name) => Load<Texture2D>(Root + "Textures/" + name + ".png");
        public static AudioClip Loop(string name) => Load<AudioClip>(Root + "Audio/Loops/" + name + ".ogg");

        // ---- materials ---------------------------------------------------------------------------------------------

        public static Material Mat(string name, string shader, Action<Material> set = null, string folder = null)
        {
            string path = (folder ?? Materials) + name + ".mat"; Folder(folder ?? Materials); var s = Shader.Find(shader); if (s == null) throw new InvalidOperationException($"Shader '{shader}' did not compile.");
            var m = TryLoad<Material>(path); if (m == null) { m = new Material(s) { name = name }; AssetDatabase.CreateAsset(m, path); } else m.shader = s;
            m.enableInstancing = true; set?.Invoke(m); EditorUtility.SetDirty(m); return m;
        }
        public static Material Props => Mat("M_Props", "Larpilla/Prop", m => { m.SetTexture("_MainTex", Tex("T_Props")); m.SetColor("_Emission", new Color(3f, 3f, 3f)); m.SetFloat("_Gloss", 0.35f); });
        public static Material Cloth => Mat("M_Cloth", "Larpilla/Prop", m => { m.SetTexture("_MainTex", Tex("T_Cloth")); m.SetColor("_Emission", Color.black); m.SetFloat("_Gloss", 0.08f); m.SetFloat("_Cull", 0f); });
        public static Material Knit => Mat("M_Knit", "Larpilla/Prop", m => { m.SetTexture("_MainTex", Tex("T_Knit")); m.SetColor("_Emission", Color.black); m.SetFloat("_Gloss", 0.05f); m.SetFloat("_Cull", 0f); });
        /// <summary>Stiff things that bend with the body: armour, a space suit, a superhero's costume.</summary>
        public static Material Shiny => Mat("M_Shiny", "Larpilla/Prop", m => { m.SetTexture("_MainTex", Tex("T_Cloth")); m.SetColor("_Emission", Color.black); m.SetFloat("_Gloss", 0.42f); m.SetFloat("_Cull", 0f); });
        public static Material Armour => Mat("M_Armour", "Larpilla/Prop", m => { m.SetTexture("_MainTex", Tex("T_Cloth")); m.SetColor("_Emission", Color.black); m.SetFloat("_Gloss", 0.75f); m.SetFloat("_Cull", 0f); });
        public static Material Glow(string name, string texture, Color color, float near = 0.6f, float far = 60f, float flicker = 0f) => Mat(name, "Larpilla/Glow", m => { m.SetTexture("_MainTex", Tex(texture)); m.SetColor("_Color", color); m.SetFloat("_FadeNear", near); m.SetFloat("_FadeFar", far); m.SetFloat("_Flicker", flicker); });
        public static Material Sprite(string name, Color tint) => Mat(name, "Larpilla/Particle", m => { m.SetTexture("_MainTex", Tex("T_Particles")); m.SetColor("_Color", tint); });

        /// <summary>1 when the importer numbers flipbook rows from the bottom. Measured, because the manual does not say.</summary>
        public static float RowFlip()
        {
            var a = Load<Texture2DArray>(Root + "Textures/T_OrderProbe.png"); float first = a.GetPixels(0)[0].r, last = a.GetPixels(a.depth - 1)[0].r;
            if (a.depth != 20) throw new InvalidOperationException($"Texture arrays were sliced into {a.depth} layers instead of 20. Check T_OrderProbe's import settings."); return first < last && first < 0.1f ? 0f : 1f;
        }

        // ---- meshes ------------------------------------------------------------------------------------------------

        static readonly Dictionary<string, Dictionary<string, Mesh>> Cache = new Dictionary<string, Dictionary<string, Mesh>>();
        public static void Forget() => Cache.Clear();
        /// <summary>Every mesh in a model by the name of the object that carried it.</summary>
        public static Dictionary<string, Mesh> Meshes(string path)
        {
            if (Cache.TryGetValue(path, out var d) && d.Values.All(m => m != null)) return d;
            d = new Dictionary<string, Mesh>(); foreach (var f in Load<GameObject>(path).GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) d[f.name] = f.sharedMesh; return Cache[path] = d;
        }
        /// <summary>A mesh built in code and kept as an asset, so scenes and prefabs can refer to it.</summary>
        public static Mesh Keep(string name, Func<Mesh> make) { string path = Root + "Prefabs/Shapes/" + name + ".asset"; Folder(Root + "Prefabs/Shapes"); var m = TryLoad<Mesh>(path); var fresh = make(); fresh.name = name; if (m == null) { AssetDatabase.CreateAsset(fresh, path); return fresh; } EditorUtility.CopySerialized(fresh, m); m.name = name; EditorUtility.SetDirty(m); return m; }
        /// <summary>A pane facing +Z with u running along +X.</summary>
        public static Mesh Pane(float w, float h) => Keep($"Pane_{Mathf.RoundToInt(w * 100)}_{Mathf.RoundToInt(h * 100)}", () => { var m = new Mesh { vertices = new[] { new Vector3(-w / 2, -h / 2), new Vector3(w / 2, -h / 2), new Vector3(w / 2, h / 2), new Vector3(-w / 2, h / 2) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, colors = Enumerable.Repeat(Color.white, 4).ToArray() }; m.RecalculateNormals(); if (m.normals[0].z < 0) { m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; m.RecalculateNormals(); } m.RecalculateBounds(); return m; });
        public static Mesh Ball(string name, bool inward) => Keep(name, () => { const int A = 24, B = 14; var v = new List<Vector3>(); var t = new List<int>(); for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { float p = Mathf.PI * j / B, q = 2f * Mathf.PI * i / A; v.Add(new Vector3(Mathf.Sin(p) * Mathf.Cos(q), Mathf.Cos(p), Mathf.Sin(p) * Mathf.Sin(q))); } for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int a = j * (A + 1) + i, b = a + A + 1; t.AddRange(inward ? new[] { a, b, a + 1, a + 1, b, b + 1 } : new[] { a, a + 1, b, a + 1, b + 1, b }); } var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.SetColors(Enumerable.Repeat(Color.white, v.Count).ToList()); m.RecalculateNormals(); m.RecalculateBounds(); return m; });

        // ---- objects -----------------------------------------------------------------------------------------------

        public static GameObject Child(Transform parent, string name, Vector3 local = default, Quaternion? turn = null, int layer = 0) { var g = new GameObject(name) { layer = layer }; g.transform.SetParent(parent, false); g.transform.localPosition = local; g.transform.localRotation = turn ?? Quaternion.identity; return g; }
        public static MeshRenderer Skin(GameObject g, Mesh mesh, Material m)
        {
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; return r;
        }
        [Serializable] public sealed class PartInfo { public string name, bone; public Vector3 pivot; }
        [Serializable] public sealed class MotionInfo { public string name; public Vector3 axis; public float speed, swing; }
        [Serializable] public sealed class SkinInfo { public string name, material; }
        [Serializable] public sealed class AnchorInfo { public string name; public Vector3 position, forward, up; public Quaternion Turn => Quaternion.LookRotation(forward, up); }
        [Serializable] public sealed class ModelInfo { public string key, preset; public bool hideFromWearer; public PartInfo[] parts; public MotionInfo[] motions; public SkinInfo[] skins; public AnchorInfo[] anchors; }
        /// <summary>Where the ape's texture has a patch of plain fur, for the collar its wearer sees.</summary>
        [Serializable] public sealed class FurPatch { public float u, v, half; }
        public static ModelInfo Info(string path) => JsonUtility.FromJson<ModelInfo>(File.ReadAllText(path));

        /// <summary>Instantiates a prop from the art pipeline: one child per part, sitting at its pivot.</summary>
        public static GameObject Prop(string key, Transform parent, string name = null, Material material = null, int layer = 0, bool lit = true, bool still = false)
        {   // things that stay put are shaded by the bake; things that move throw real shadows where the headset can afford it
            var info = Info(Models + key + ".json"); var meshes = Meshes(Models + key + ".fbx"); var g = Child(parent, name ?? key, layer: layer);
            foreach (var p in info.parts) Skin(Child(g.transform, p.name, p.pivot, layer: layer), meshes[p.name], material != null ? material : Props);
            var all = g.GetComponentsInChildren<Renderer>(); foreach (var r in all) r.shadowCastingMode = still ? ShadowCastingMode.Off : ShadowCastingMode.On;
            if (lit) { var l = g.AddComponent<ProbeLit>(); l.still = still; l.renderers = all; } return g;
        }
        /// <summary>Everything under an object that never moves by itself becomes one thing to draw.</summary>
        public static void Merge(GameObject g, string name)
        {
            var parts = g.GetComponentsInChildren<MeshFilter>(); var skin = parts[0].GetComponent<Renderer>().sharedMaterial; if (parts.Any(p => p.GetComponent<Renderer>().sharedMaterial != skin)) throw new InvalidOperationException(name + ": more than one material");
            var mesh = Keep(name, () => { var m = new Mesh(); m.CombineMeshes(parts.Select(p => new CombineInstance { mesh = p.sharedMesh, transform = g.transform.worldToLocalMatrix * p.transform.localToWorldMatrix }).ToArray(), true, true); m.RecalculateBounds(); return m; });
            while (g.transform.childCount > 0) UnityEngine.Object.DestroyImmediate(g.transform.GetChild(0).gameObject); var r = Skin(g, mesh, skin); r.shadowCastingMode = ShadowCastingMode.Off; var l = g.AddComponent<ProbeLit>(); l.still = true; l.renderers = new Renderer[] { r };
        }
        public static AnchorInfo Anchor(string key, string name) => Info(Models + key + ".json").anchors.First(a => a.name == name);
        public static T Tagged<T>(T c, SurfaceType type, bool moves = false) where T : Component { var t = c.GetComponent<SurfaceTag>(); if (t == null) t = c.gameObject.AddComponent<SurfaceTag>(); t.type = type; t.moves = moves; return c; }
        public static BoxCollider Box(GameObject g, Vector3 centre, Vector3 size) { var b = g.AddComponent<BoxCollider>(); b.center = centre; b.size = size; return b; }
        public static AudioSource Speaker(GameObject g, AudioClip clip, float volume, float spatial, float min = 1.5f, float max = 22f, bool playing = false) { var a = g.AddComponent<AudioSource>(); a.clip = clip; a.loop = true; a.playOnAwake = playing; a.volume = volume; a.spatialBlend = spatial; a.minDistance = min; a.maxDistance = max; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0f; return a; }
        public static GameObject Save(GameObject g, string path) { Folder(Path.GetDirectoryName(path).Replace('\\', '/')); var p = PrefabUtility.SaveAsPrefabAsset(g, path, out bool ok); UnityEngine.Object.DestroyImmediate(g); if (!ok) throw new IOException("Could not save " + path); return p; }
        public static GameObject Use(string prefab, Transform parent, Vector3 at, Quaternion turn) { var g = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Prefabs + prefab + ".prefab"), parent); g.transform.SetPositionAndRotation(at, turn); return g; }

        // ---- particles ---------------------------------------------------------------------------------------------

        /// <summary>Sprite 0 dot, 1 leaf, 2 snowflake, 3 paper.</summary>
        public static ParticleSystem Particles(GameObject g, Material m, int sprite, float rate, float life, float size, float speed, int max, Color color, bool world = true)
        {
            var p = g.AddComponent<ParticleSystem>(); var main = p.main; main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.3f); main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f); main.startSpeed = speed; main.maxParticles = max; main.startColor = color; main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local; main.playOnAwake = true;
            var e = p.emission; e.rateOverTime = rate; var sheet = p.textureSheetAnimation; sheet.enabled = sprite > 0 || m.mainTexture != null && m.mainTexture.name == "T_Particles"; if (sheet.enabled) { sheet.numTilesX = 4; sheet.numTilesY = 1; sheet.animation = ParticleSystemAnimationType.WholeSheet; sheet.frameOverTime = 0f; sheet.startFrame = sprite / 4f + 0.01f; }
            var fade = p.colorOverLifetime; fade.enabled = true; var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) }); fade.color = gradient;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; return p;
        }
        public static void Emit(ParticleSystem p, ParticleSystemShapeType type, Vector3 scale, float radius = 1f) { var s = p.shape; s.enabled = true; s.shapeType = type; s.scale = scale; s.radius = radius; }
        public static void Drift(ParticleSystem p, Vector3 a, Vector3 b) { var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(a.x, b.x); v.y = new ParticleSystem.MinMaxCurve(a.y, b.y); v.z = new ParticleSystem.MinMaxCurve(a.z, b.z); }
        public static void Wander(ParticleSystem p, float strength, float frequency) { var n = p.noise; n.enabled = true; n.strength = strength; n.frequency = frequency; n.octaveCount = 1; }
    }
}
