using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.UI
{
    public enum Align : byte { Left, Centre, Right }

    /// <summary>World-space text as one small mesh, read from its +Z side. Rebuilds only when something changes.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class LarpText : MonoBehaviour
    {
        [SerializeField, TextArea] string text = "";
        public Face face = Face.Body;
        [Tooltip("Capital height plus a little, in metres.")] public float size = 0.05f;
        public Color color = Color.white;
        public Align align = Align.Centre;
        [Tooltip("Wrap width in metres. 0 keeps lines as written.")] public float width;
        [Tooltip("Anchor the block by its middle instead of its top.")] public bool centreVertically = true;

        static readonly List<Vector3> V = new List<Vector3>(); static readonly List<Vector2> U = new List<Vector2>(); static readonly List<Color32> C = new List<Color32>(); static readonly List<int> T = new List<int>();
        static readonly List<string> Lines = new List<string>();
        Mesh mesh;
        bool dirty = true;

        public string Text { get => text; set { value ??= ""; if (text == value) return; text = value; dirty = true; } }
        public Color Color { get => color; set { if (color == value) return; color = value; dirty = true; } }
        public void Redraw() => dirty = true;

        void OnEnable() => dirty = true;
        void OnValidate() => dirty = true;
        void OnDestroy() { if (mesh != null) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); } }
        void LateUpdate() { if (dirty) Build(); if (--rest < 0) See(); }
        int rest; Renderer own; static int turn;
        /// <summary>Letters smaller than a seventh of a degree cannot be read by anybody, so they are not drawn. Looked at about twice a second.</summary>
        void See()
        {
            rest = 30 + (++turn & 15); var cam = Camera.main; if (cam == null) return; if (own == null) own = GetComponent<Renderer>(); float far = (cam.transform.position - transform.position).magnitude, reach = Mathf.Max(8f, size * transform.lossyScale.y * 400f); if (own.enabled) reach *= 1.06f; if (own.enabled != far < reach) own.enabled = far < reach;
        }

        public void Build()
        {
            dirty = false;
            if (mesh == null) { mesh = new Mesh { name = "Text", hideFlags = HideFlags.DontSave }; mesh.MarkDynamic(); GetComponent<MeshFilter>().sharedMesh = mesh; }
            LarpFont font = LarpFont.Get(face);
            Split(font);
            V.Clear(); U.Clear(); C.Clear(); T.Clear();
            Color32 tint = color;
            float y = centreVertically ? Lines.Count * font.Line * size * 0.5f : 0f;
            foreach (string line in Lines)
            {
                float w = Measure(font, line), x = align == Align.Left ? 0f : align == Align.Right ? -w : w * -0.5f;
                float baseline = y - font.Ascent * size;
                foreach (char ch in line)
                {
                    if (ch != ' ' && font.TryGet(ch, out var g)) Quad(g, -x, baseline, 0f, size, tint, V, U, C, T); // reads toward local -X, see UiKit.At
                    x += font.Advance(ch) * size;
                }
                y -= font.Line * size;
            }
            mesh.Clear();
            mesh.SetVertices(V); mesh.SetUVs(0, U); mesh.SetColors(C); mesh.SetTriangles(T, 0);
            mesh.RecalculateBounds();
        }

        float Measure(LarpFont f, string s) => Width(f, s, size);
        static float Width(LarpFont f, string s, float size) { float w = 0f; foreach (char c in s) w += f.Advance(c); return w * size; }

        /// <summary>One line of text centred on a point, added to a mesh someone else is building. Reads toward local -X, like everything here.</summary>
        public static void Append(string line, Face face, float size, Vector3 centre, Color32 tint, List<Vector3> v, List<Vector2> u, List<Color32> c, List<int> t)
        {
            LarpFont font = LarpFont.Get(face); float x = Width(font, line, size) * -0.5f, baseline = centre.y + (font.Line * 0.5f - font.Ascent) * size;
            foreach (char ch in line) { if (ch != ' ' && font.TryGet(ch, out var g)) Quad(g, centre.x - x, baseline, centre.z, size, tint, v, u, c, t); x += font.Advance(ch) * size; }
        }
        static void Quad(in LarpFont.Glyph g, float left, float baseline, float z, float size, Color32 tint, List<Vector3> v, List<Vector2> u, List<Color32> c, List<int> t)
        {
            int i = v.Count; float x0 = left - g.x * size, y0 = baseline + g.y * size, x1 = x0 - g.w * size, y1 = y0 + g.h * size;
            v.Add(new Vector3(x0, y0, z)); v.Add(new Vector3(x0, y1, z)); v.Add(new Vector3(x1, y1, z)); v.Add(new Vector3(x1, y0, z)); u.Add(new Vector2(g.u0, g.v0)); u.Add(new Vector2(g.u0, g.v1)); u.Add(new Vector2(g.u1, g.v1)); u.Add(new Vector2(g.u1, g.v0));
            for (int k = 0; k < 4; k++) c.Add(tint); t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        void Split(LarpFont font)
        {
            Lines.Clear();
            foreach (string para in text.Split('\n'))
            {
                if (width <= 0f) { Lines.Add(para); continue; }
                string line = "";
                foreach (string word in para.Split(' ')) { string next = line.Length == 0 ? word : line + " " + word; if (line.Length > 0 && Measure(font, next) > width) { Lines.Add(line); line = word; } else line = next; }
                Lines.Add(line);
            }
        }

        /// <summary>Makes a text object in code, for panels that build themselves.</summary>
        public static LarpText Create(Transform parent, string text, Vector3 local, float size, Color color, Align align = Align.Centre, Face face = Face.Body, float width = 0f)
        {
            var g = new GameObject("Text", typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(parent, false); g.transform.localPosition = UiKit.At(local);
            g.layer = parent.gameObject.layer;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = Resources.Load<Material>("M_Text"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var t = g.AddComponent<LarpText>();
            t.text = text; t.size = size; t.color = color; t.align = align; t.face = face; t.width = width;
            return t;
        }
    }
}
