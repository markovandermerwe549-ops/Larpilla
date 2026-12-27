using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// Any number of keys drawn as just two meshes, one for the caps and one for what is printed on them. Each key is
    /// still a real <see cref="PressButton"/>; only the drawing is shared, which a headset thanks you for.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed class KeyPad : MonoBehaviour
    {
        const float Tall = 0.018f, Travel = 0.016f;
        sealed class Key { public PressButton Button; public int CapFrom, CapTo, InkFrom, InkTo; public float Shown; public Color32 Base, Lit; }
        readonly List<Key> keys = new List<Key>();
        readonly List<Vector3> cv = new List<Vector3>(), cn = new List<Vector3>(), iv = new List<Vector3>(); readonly List<Color32> cc = new List<Color32>(), ic = new List<Color32>(); readonly List<Vector2> iu = new List<Vector2>(); readonly List<int> ct = new List<int>(), it = new List<int>();
        readonly List<Vector3> moved = new List<Vector3>(); Mesh caps, ink; bool dirty;

        /// <summary>Adds a key. Positions are the reader's: x right, y up, on this object's +Z face.</summary>
        public PressButton Add(string label, Vector2 at, Vector2 size, Color color, Color print, float text, Action pressed)
        {
            var g = new GameObject("Key " + label); g.transform.SetParent(transform, false); g.transform.localPosition = UiKit.At(at); g.layer = gameObject.layer;
            var b = g.AddComponent<PressButton>(); b.size = new Vector3(size.x, size.y, Tall + 0.012f); b.sound = "key"; if (pressed != null) b.Pressed += pressed;
            var k = new Key { Button = b, CapFrom = cv.Count, InkFrom = iv.Count, Base = Tint(color), Lit = Tint(color) }; var slab = UiKit.Slab(new Vector3(size.x, size.y, Tall)); Vector3 centre = UiKit.At(new Vector3(at.x, at.y, Tall * 0.5f + 0.002f)); int from = cv.Count;
            foreach (var v in slab.vertices) cv.Add(v + centre); cn.AddRange(slab.normals); for (int i = 0; i < slab.vertexCount; i++) cc.Add(k.Base); foreach (int t in slab.triangles) ct.Add(from + t);
            LarpText.Append(label, Face.Body, text, UiKit.At(new Vector3(at.x, at.y, Tall + 0.0035f)), print, iv, iu, ic, it); k.CapTo = cv.Count; k.InkTo = iv.Count; keys.Add(k); dirty = true; return b;
        }

        /// <summary>Lights a key up, or puts it back to its own colour.</summary>
        public void Light(PressButton b, Color? color) { foreach (var k in keys) if (k.Button == b) k.Lit = color.HasValue ? Tint(color.Value) : k.Base; }
        /// <summary>The key a finger is over shows it, so nobody has to guess which one they will hit.</summary>
        void Shine() { bool change = false; foreach (var k in keys) { var c = k.Button.Hovered ? Color32.Lerp(k.Lit, new Color32(255, 255, 255, 0), 0.55f) : k.Lit; if (cc[k.CapFrom].Equals(c)) continue; for (int i = k.CapFrom; i < k.CapTo; i++) cc[i] = c; change = true; } if (change) caps.SetColors(cc); }
        /// <summary>Vertex colours are stored square-rooted over a range of two, like every prop's.</summary>
        static Color32 Tint(Color c) { c = c.linear; return new Color(Mathf.Sqrt(c.r * 0.5f), Mathf.Sqrt(c.g * 0.5f), Mathf.Sqrt(c.b * 0.5f), 0f); }

        void Build()
        {
            dirty = false; var a = new GameObject("Caps", typeof(MeshFilter), typeof(MeshRenderer)); a.transform.SetParent(transform, false); a.layer = gameObject.layer; caps = new Mesh { name = "Keys", hideFlags = HideFlags.DontSave }; caps.MarkDynamic(); caps.SetVertices(cv); caps.SetNormals(cn); caps.SetColors(cc); caps.SetUVs(0, new Vector2[cv.Count]); caps.SetTriangles(ct, 0); caps.RecalculateBounds();
            a.GetComponent<MeshFilter>().sharedMesh = caps; var look = a.GetComponent<MeshRenderer>(); look.sharedMaterial = Resources.Load<Material>("M_Panel"); look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; UiKit.Paint(look, Color.white, 0.10f);
            var b = new GameObject("Print", typeof(MeshFilter), typeof(MeshRenderer)); b.transform.SetParent(transform, false); b.layer = gameObject.layer; ink = new Mesh { name = "Key Print", hideFlags = HideFlags.DontSave }; ink.MarkDynamic(); ink.SetVertices(iv); ink.SetUVs(0, iu); ink.SetColors(ic); ink.SetTriangles(it, 0); ink.RecalculateBounds(); b.GetComponent<MeshFilter>().sharedMesh = ink; var r = b.GetComponent<MeshRenderer>(); r.sharedMaterial = Resources.Load<Material>("M_Text"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            if (dirty) Build(); if (caps == null) return; Shine(); bool change = false;
            foreach (var k in keys) { float d = Mathf.Min(k.Button.Depth, Travel); if (Mathf.Abs(d - k.Shown) > 0.0004f) { k.Shown = d; change = true; } }
            if (!change) return;
            moved.Clear(); moved.AddRange(cv); foreach (var k in keys) if (k.Shown > 0f) for (int i = k.CapFrom; i < k.CapTo; i++) moved[i] += Vector3.back * k.Shown; caps.SetVertices(moved);
            moved.Clear(); moved.AddRange(iv); foreach (var k in keys) if (k.Shown > 0f) for (int i = k.InkFrom; i < k.InkTo; i++) moved[i] += Vector3.back * k.Shown; ink.SetVertices(moved);
        }
        void OnDestroy() { if (caps != null) Destroy(caps); if (ink != null) Destroy(ink); }
    }
}
