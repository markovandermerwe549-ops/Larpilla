using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>Brand colours, straight from the art bible. Nothing on a panel uses any other.</summary>
    public static class Palette
    {
        public static readonly Color Teal = Hex(0x17A596), Bone = Hex(0xE9DDC6), Hazard = Hex(0xE9B51B), Alarm = Hex(0xE3281D), Ink = Hex(0x1D2127), Steel = Hex(0x3A3F47), Card = Hex(0xB98A55), Phosphor = Hex(0x4DF2C8);
        static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    }

    /// <summary>
    /// Builds chunky, pressable panels in code: rounded slabs, real travel, readable type. Panel coordinates are the
    /// reader's: x to their right, y up, z toward them. Unity's local X runs the other way on anything that faces you
    /// with +Z, so everything placed on a panel goes through <see cref="At"/>.
    /// </summary>
    public static class UiKit
    {
        /// <summary>A picture for a second camera to draw into, with the smoothest edges this graphics chip says it can do. Asking for more than that draws nothing at all.</summary>
        public static RenderTexture Canvas(string name, int width, int height)
        {
            var d = new RenderTextureDescriptor(width, height, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB, 24) { msaaSamples = 4 }; int smooth = SystemInfo.GetRenderTextureSupportedMSAASampleCount(d); d.msaaSamples = smooth >= 4 ? 4 : 1; var t = new RenderTexture(d) { name = name }; t.Create(); return t;
        }

        static readonly Plane[] Sides = new Plane[6];
        /// <summary>Whether a camera is looking at something, asked of its view rather than of the renderer, which only knows a frame later.</summary>
        public static bool InView(Camera cam, Bounds what) { GeometryUtility.CalculateFrustumPlanes(cam, Sides); return GeometryUtility.TestPlanesAABB(Sides, what); }

        static readonly Dictionary<Vector3, Mesh> Slabs = new Dictionary<Vector3, Mesh>();
        static readonly int ColorId = Shader.PropertyToID("_Color"), EmissionId = Shader.PropertyToID("_Emission"), AmbientId = Shader.PropertyToID("_Ambient");
        /// <summary>Panels bring their own soft light from above, so they look the same in every corner of the map.</summary>
        static readonly Vector4[] Lamp = { new Vector4(0.62f, 0.62f, 0.62f), new Vector4(0.62f, 0.62f, 0.62f), new Vector4(1.0f, 1.0f, 1.0f), new Vector4(0.38f, 0.38f, 0.38f), new Vector4(0.72f, 0.72f, 0.72f), new Vector4(0.72f, 0.72f, 0.72f) };
        static MaterialPropertyBlock block;

        /// <summary>From the reader's coordinates to the panel's local space.</summary>
        public static Vector3 At(Vector3 panel) => new Vector3(-panel.x, panel.y, panel.z);

        /// <summary>A rounded slab, thick along Z, facing +Z.</summary>
        public static Mesh Slab(Vector3 size)
        {
            if (Slabs.TryGetValue(size, out var m) && m != null) return m;
            float r = Mathf.Min(size.x, size.y) * 0.16f, bevel = Mathf.Min(size.z * 0.35f, r * 0.6f), hz = size.z * 0.5f;
            const int Corner = 4; int ring = 4 * (Corner + 1);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var c = new List<Color32>();
            Vector2 Edge(int i, float inset, out Vector2 dir)
            {
                int q = i / (Corner + 1); float a = (q + (i % (Corner + 1)) / (float)Corner) * Mathf.PI * 0.5f; dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var centre = new Vector2((q == 0 || q == 3 ? 1f : -1f) * (size.x * 0.5f - r), (q < 2 ? 1f : -1f) * (size.y * 0.5f - r));
                return centre + dir * (r - inset);
            }
            void Ring(float inset, float z, float tilt) { for (int i = 0; i < ring; i++) { Vector2 p = Edge(i, inset, out Vector2 d); v.Add(new Vector3(p.x, p.y, z)); n.Add(new Vector3(d.x * (1f - tilt), d.y * (1f - tilt), tilt).normalized); } }
            Ring(0f, -hz, 0f); Ring(0f, hz - bevel, 0f); Ring(0f, hz - bevel, 0.25f); Ring(bevel, hz, 0.75f); Ring(bevel, hz, 1f);
            for (int b = 0; b < 4; b += 2) for (int i = 0; i < ring; i++) { int j = (i + 1) % ring, a0 = b * ring + i, a1 = b * ring + j, b0 = a0 + ring, b1 = a1 + ring; t.AddRange(new[] { a0, b1, b0, a0, a1, b1 }); }
            int top = 4 * ring; for (int i = 1; i < ring - 1; i++) { t.Add(top); t.Add(top + i); t.Add(top + i + 1); }
            byte half = 181; for (int i = 0; i < v.Count; i++) c.Add(new Color32(half, half, half, 0)); // white, fully emissive when lit
            m = new Mesh { name = "Slab", hideFlags = HideFlags.DontSave }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(t, 0); m.RecalculateBounds();
            return Slabs[size] = m;
        }

        public static MeshRenderer AddSlab(Transform parent, Vector3 local, Vector3 size, Color color, float glow = 0.35f)
        {
            var g = new GameObject("Slab", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false); g.transform.localPosition = At(local); g.layer = parent.gameObject.layer;
            g.GetComponent<MeshFilter>().sharedMesh = Slab(size);
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = Resources.Load<Material>("M_Panel"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Paint(r, color, glow);
            return r;
        }

        /// <summary>Colours a slab. Glow keeps panels legible in dark maps.</summary>
        /// <summary>Many slabs that always move together, as one thing to draw. Their colours go into the mesh.</summary>
        public static MeshRenderer AddMerged(Transform parent, IReadOnlyList<(Vector3 at, Vector3 size, Color color)> parts, float glow = 0.35f)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); foreach (var (at, size, color) in parts) { var m = Slab(size); int first = v.Count; Vector3 o = At(at); Color l = color.linear; var baked = new Color(Mathf.Sqrt(l.r * 0.5f), Mathf.Sqrt(l.g * 0.5f), Mathf.Sqrt(l.b * 0.5f), 0f); foreach (var p in m.vertices) { v.Add(p + o); c.Add(baked); } n.AddRange(m.normals); foreach (int i in m.triangles) t.Add(first + i); }
            var all = new Mesh { name = "Merged", hideFlags = HideFlags.DontSave }; if (v.Count > 65000) all.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; all.SetVertices(v); all.SetNormals(n); all.SetColors(c); all.SetUVs(0, new Vector2[v.Count]); all.SetTriangles(t, 0); all.RecalculateBounds(); var r = AddSlab(parent, Vector3.zero, Vector3.one * 0.1f, Color.white, glow); r.GetComponent<MeshFilter>().sharedMesh = all; return r;
        }
        public static void Paint(Renderer r, Color color, float glow = 0.35f)
        {
            block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(block); block.SetColor(ColorId, color); block.SetColor(EmissionId, Color.white * glow); block.SetVectorArray(AmbientId, Lamp); r.SetPropertyBlock(block);
        }

        public sealed class Button { public PressButton Press; public LarpText Label; public MeshRenderer Face; public GameObject Root => Press.gameObject; public void Set(string text, Color color) { Label.Text = text; Paint(Face, color); } }

        public static Button AddButton(Transform parent, string label, Vector3 local, Vector2 size, Color color, Action pressed, float textSize = 0f)
        {
            var g = new GameObject("Button " + label); g.transform.SetParent(parent, false); g.transform.localPosition = At(local); g.layer = parent.gameObject.layer;
            var cap = new GameObject("Cap").transform; cap.SetParent(g.transform, false); cap.gameObject.layer = g.layer;
            const float Depth = 0.018f;
            var face = AddSlab(cap, new Vector3(0f, 0f, 0f), new Vector3(size.x, size.y, Depth), color);
            var text = LarpText.Create(cap, label, new Vector3(0f, 0f, Depth * 0.5f + 0.0015f), textSize > 0f ? textSize : Mathf.Min(size.y * 0.5f, 0.03f), Palette.Bone, Align.Centre, UI.Face.Body, size.x * 0.94f);
            var b = g.AddComponent<PressButton>(); b.size = new Vector3(size.x, size.y, 0.014f); b.sound = "click"; b.cap = cap;
            cap.localPosition = Vector3.back * (Depth * 0.5f) + Vector3.forward * 0.014f; // rest pose: proud of the panel by the travel
            b.SetRest(cap.localPosition);
            if (pressed != null) b.Pressed += pressed;
            return new Button { Press = b, Label = text, Face = face };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { Slabs.Clear(); block = null; }
    }
}
