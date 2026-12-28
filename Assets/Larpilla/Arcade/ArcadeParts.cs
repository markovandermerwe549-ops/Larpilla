using System.Collections.Generic;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>The things in the arcade that move, by name. Each is a small prefab in Resources/Arcade.</summary>
    public static class ArcadeParts
    {
        static readonly Dictionary<string, GameObject> Known = new Dictionary<string, GameObject>();
        public static readonly string[] Toys = { "BEAR", "BUNNY", "DUCK", "FROG", "WHALE", "OCTOPUS", "MUSHROOM", "BANANA", "DONUT", "GHOST", "CACTUS", "MONKEY" };

        /// <summary>A fresh one, x to the right of whoever stands in front, y up, z towards them.</summary>
        public static Transform Take(string key, Transform parent, Vector3 local = default, float scale = 1f)
        {
            if (!Known.TryGetValue(key, out var p) || p == null) Known[key] = p = Resources.Load<GameObject>("Arcade/" + key); var g = p != null ? Object.Instantiate(p, parent, false) : new GameObject(key); if (p == null) { Debug.LogError("Nothing called " + key + " in the arcade"); g.transform.SetParent(parent, false); } g.name = key;
            g.transform.localPosition = UiKit.At(local); g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one * scale; return g.transform;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => Known.Clear();
    }

    /// <summary>
    /// Many small flat or solid blocks in one mesh and one draw: the lamps of a screen, falling notes, the keys of a piano. Say where
    /// each is and what colour, then Flush.
    /// </summary>
    public sealed class Blocks
    {
        readonly Mesh mesh; readonly Vector3[] v; readonly Color32[] c; readonly bool solid; readonly int per; bool moved, painted; public readonly MeshRenderer Face; public int Count { get; }
        static readonly Vector3[] Sides = { Vector3.forward, Vector3.up, Vector3.down, Vector3.right, Vector3.left };

        /// <summary>solid: five sides each (nobody sees the back), otherwise only the front.</summary>
        public Blocks(Transform parent, int count, bool solid, float glow, string name = "Blocks")
        {
            Count = count; this.solid = solid; per = solid ? 20 : 4; v = new Vector3[count * per]; c = new Color32[count * per]; var n = new Vector3[count * per]; var t = new int[count * (solid ? 30 : 6)]; int q = 0;
            for (int i = 0; i < count; i++) for (int s = 0; s < (solid ? 5 : 1); s++) { int a = i * per + s * 4; for (int k = 0; k < 4; k++) n[a + k] = Sides[s]; t[q++] = a; t[q++] = a + 1; t[q++] = a + 2; t[q++] = a; t[q++] = a + 2; t[q++] = a + 3; }
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave }; mesh.MarkDynamic(); mesh.vertices = v; mesh.normals = n; mesh.uv = new Vector2[v.Length]; mesh.colors32 = c; mesh.triangles = t; var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = parent.gameObject.layer }; g.transform.SetParent(parent, false); g.GetComponent<MeshFilter>().sharedMesh = mesh; Face = g.GetComponent<MeshRenderer>(); Face.sharedMaterial = Resources.Load<Material>("M_Panel"); Face.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; UiKit.Paint(Face, Color.white, glow); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6f);
        }
        /// <summary>The middle of its front and its size, as somebody in front sees it.</summary>
        public void Place(int i, Vector3 at, Vector3 size, float turn = 0f)
        {
            at = UiKit.At(at); Vector3 r = Vector3.right * (size.x * 0.5f), u = Vector3.up * (size.y * 0.5f), d = Vector3.back * size.z; if (turn != 0f) { var q = Quaternion.Euler(0f, 0f, turn); r = q * r; u = q * u; } int a = i * per;
            void Side(int s, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3) { int k = a + s * 4; v[k] = p0; v[k + 1] = p1; v[k + 2] = p2; v[k + 3] = p3; }
            Side(0, at - r - u, at + r - u, at + r + u, at - r + u); if (solid) { Side(1, at - r + u, at + r + u, at + r + u + d, at - r + u + d); Side(2, at + r - u, at - r - u, at - r - u + d, at + r - u + d); Side(3, at + r - u, at + r - u + d, at + r + u + d, at + r + u); Side(4, at - r - u + d, at - r - u, at - r + u, at - r + u + d); } moved = true;
        }
        public void Hide(int i) { int a = i * per; if (v[a] == Vector3.zero && v[a + 2] == Vector3.zero) return; for (int k = 0; k < per; k++) v[a + k] = Vector3.zero; moved = true; }
        /// <summary>glow: how much of it shines by itself, 0 to 1.</summary>
        public void Colour(int i, Color k, float glow = 1f) { var q = new Color32((byte)(Mathf.Clamp01(k.r) * 181f), (byte)(Mathf.Clamp01(k.g) * 181f), (byte)(Mathf.Clamp01(k.b) * 181f), (byte)(255f * (1f - Mathf.Clamp01(glow)))); int a = i * per; if (c[a].r == q.r && c[a].g == q.g && c[a].b == q.b && c[a].a == q.a) return; for (int s = 0; s < per; s++) c[a + s] = q; painted = true; }
        public void Flush() { if (moved) mesh.vertices = v; if (painted) mesh.colors32 = c; moved = painted = false; }
        public void Bounds(Vector3 middle, Vector3 size) => mesh.bounds = new Bounds(UiKit.At(middle), size);
        public void Drop() { if (mesh != null) Object.Destroy(mesh); }
    }
}
