#if UNITY_EDITOR
using System.IO;
using System.Linq;
using Larpilla.EditorTools;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>Things only the real engine can answer. The rest of the tests also run without it.</summary>
    public sealed class ProjectTests
    {
        GameObject panel;
        [SetUp] public void Make() => panel = new GameObject("Panel");
        [TearDown] public void Clear() => Object.DestroyImmediate(panel);

        /// <summary>Someone standing on the +Z side, looking at the panel.</summary>
        static float ReadersRight(Vector3 local) => Vector3.Dot(local, Quaternion.LookRotation(Vector3.back) * Vector3.right);

        [Test]
        public void TextReadsFromTheReadersLeft()
        {
            var t = LarpText.Create(panel.transform, "AB", Vector3.zero, 0.1f, Color.white); t.Build(); var v = t.GetComponent<MeshFilter>().sharedMesh.vertices; Assert.AreEqual(8, v.Length, "two glyphs");
            Assert.Less(ReadersRight(v[0]), ReadersRight(v[4]), "A comes before B"); Assert.Less(ReadersRight(v[0]), ReadersRight(v[2]), "and is not mirrored");
        }

        [Test]
        public void PanelsPutThingsWhereTheReaderExpects()
        {
            var b = UiKit.AddButton(panel.transform, "RIGHT", new Vector3(0.2f, 0f, 0f), new Vector2(0.1f, 0.05f), Color.white, null); Assert.Greater(ReadersRight(b.Root.transform.localPosition), 0.1f);
        }

        [Test]
        public void SlabsFaceTheReader()
        {
            var m = UiKit.Slab(new Vector3(0.2f, 0.1f, 0.02f)); var v = m.vertices; var t = m.triangles; int seen = 0;
            for (int i = 0; i < t.Length; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; if (Mathf.Min(a.z, Mathf.Min(b.z, c.z)) < 0.0099f) continue; seen++; Assert.Greater(Vector3.Cross(b - a, c - a).z, 0f); }
            Assert.Greater(seen, 4);
        }

        [Test]
        public void NothingIsMissingFromTheAssembledGame()
        {
            if (!File.Exists(BootForge.Path)) Assert.Ignore("Not assembled yet. Run Larpilla > Build Everything first."); var found = Audit.Run(); Assert.IsEmpty(found, string.Join("\n", found.Take(20)));
        }
    }
}
#endif
