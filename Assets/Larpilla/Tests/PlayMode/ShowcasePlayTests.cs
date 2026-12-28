using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Larpilla.Cosmetics;
using Larpilla.Economy;
using Larpilla.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Puts every costume on show, one after the other, and looks whether it is really there: in the middle, whole, and as big as it should be.</summary>
    public sealed class ShowcasePlayTests
    {
        [TearDown] public void Restore() => new FishingPlayTests().Restore();

        /// <summary>What bends carries an oversized box so that it is never culled by mistake. Here the mesh itself counts.</summary>
        static Bounds Real(Renderer r) { if (!(r is SkinnedMeshRenderer s)) return r.bounds; Bounds m = s.sharedMesh.bounds, b = new Bounds(s.transform.TransformPoint(m.center), Vector3.zero); for (int i = 0; i < 8; i++) b.Encapsulate(s.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))); return b; }

        [UnityTest, Timeout(240000)]
        public IEnumerator EverythingOnShowIsWholeAndInTheMiddle()
        {
            yield return FishingPlayTests.Begin(new Puppet { Headset = true }); const float Size = 1f; const int Tile = 240, Wide = 18; var all = CosmeticCatalog.All.ToArray(); var stage = new GameObject("Stage").transform; stage.position = new Vector3(0f, 60f, 0f); stage.rotation = Quaternion.Euler(0f, 180f, 0f);
            var pivot = new GameObject("Item").transform; pivot.SetParent(stage, false); var cam = new GameObject("Eye").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 30f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 12f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.93f, 0.86f, 0.75f); cam.transform.position = stage.position + stage.forward * 2.6f + Vector3.up * 0.25f; cam.transform.LookAt(stage.position);
            string to = System.Environment.GetEnvironmentVariable("LARP_SHOTS"); int rows = (all.Length + Wide - 1) / Wide; var sheet = to != null ? new Texture2D(Tile * Wide, Tile * rows, TextureFormat.RGB24, false) : null; var rt = to != null ? new RenderTexture(Tile, Tile, 24, RenderTextureFormat.ARGB32) : null; cam.targetTexture = rt; var wrong = new List<string>();
            for (int i = 0; i < all.Length; i++)
            {
                var d = all[i]; pivot.localScale = Vector3.one; var piece = Showcase.Show(d, pivot, Size, 14f); if (piece == null) { wrong.Add(d.Name + ": nothing there"); continue; } yield return null; var solid = piece.renderers.Where(r => r != null && r.enabled && !(r is ParticleSystemRenderer)).ToArray();
                if (solid.Length > 0) { var b = Real(solid[0]); foreach (var r in solid) b.Encapsulate(Real(r)); float most = Mathf.Max(b.size.x, b.size.y, b.size.z), off = (b.center - pivot.position).magnitude; if (off > 0.22f || most > Size * 1.5f || most < Size * 0.55f) wrong.Add($"{d.Name} ({d.Slot}): {off:0.00} m off the middle, {most:0.00} m big"); }
                if (sheet != null) { cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, Tile, Tile), i % Wide * Tile, (rows - 1 - i / Wide) * Tile); RenderTexture.active = old; } Object.Destroy(piece.gameObject);
            }
            if (sheet != null) { sheet.Apply(); File.WriteAllBytes(Path.Combine(to, "showcase.jpg"), sheet.EncodeToJPG(88)); } foreach (string w in wrong) Debug.Log("SHOW " + w); Assert.AreEqual(0, wrong.Count, string.Join("\n", wrong.Take(20)));
        }
    }
}
