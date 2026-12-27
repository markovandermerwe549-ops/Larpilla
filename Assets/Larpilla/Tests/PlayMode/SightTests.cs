using System.Collections;
using System.Collections.Generic;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Looks around from hundreds of random places with the player's own camera settings. Whatever is there must be drawn.</summary>
    public sealed class SightTests
    {
        [UnityTest, Timeout(280000)]
        public IEnumerator NothingInSightIsEverHidden()
        {
            Services.StayOffline = true; LogAssert.ignoreFailingMessages = true; string agreed = PlayerProfile.Current.agreed; PlayerProfile.Current.agreed = TermsPanel.Stamp; yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup; while (Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 90f); yield return null; }
            var p = LocalPlayer.Instance; foreach (var m in Object.FindObjectsByType<Cosmetics.Mirror>(FindObjectsSortMode.None)) m.enabled = false; Capture.CameraPad.Instance.gameObject.SetActive(false); p.avatar.gameObject.SetActive(false); var gone = new List<string>();
            yield return Look(p, "the room", new Vector3(-5.6f, 0.15f, -5.6f), new Vector3(5.6f, 3.6f, 4.6f), 420, gone); MapStreamer.Instance.Request("Grid", true); while (!MapStreamer.Instance.IsReady("Grid")) yield return null; yield return null;
            yield return Look(p, "the room, with the Grid loaded", new Vector3(-5.6f, 0.15f, -5.6f), new Vector3(5.6f, 3.6f, 4.6f), 120, gone); yield return Look(p, "the Grid", new Vector3(-12.5f, 0.2f, -212.5f), new Vector3(12.5f, 7f, -187.5f), 160, gone); Services.StayOffline = false; PlayerProfile.Current.agreed = agreed; Assert.IsEmpty(gone, string.Join("\n", gone));
        }

        static IEnumerator Look(LocalPlayer p, string where, Vector3 lo, Vector3 hi, int views, List<string> gone)
        {
            var g = new GameObject("Eye"); var cam = g.AddComponent<Camera>(); cam.CopyFrom(p.eyes); cam.enabled = false; bool hides = cam.useOcclusionCulling; cam.fieldOfView = 100f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta; cam.cullingMask = 1; const int W = 96, H = 72; var rt = new RenderTexture(W, H, 24); var t = new Texture2D(W, H, TextureFormat.RGB24, false); cam.targetTexture = rt; var dice = new System.Random(3); int bad = 0;
            Color32[] Shot(bool hide) { cam.useOcclusionCulling = hide; cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null; return t.GetPixels32(); } float Any(float a, float b) => Mathf.Lerp(a, b, (float)dice.NextDouble());
            for (int i = 0; i < views; i++)
            {
                var at = new Vector3(i % 3 == 0 ? dice.Next(2) == 0 ? lo.x : hi.x : Any(lo.x, hi.x), Any(lo.y, hi.y), i % 5 == 0 ? dice.Next(2) == 0 ? lo.z : hi.z : Any(lo.z, hi.z)); g.transform.SetPositionAndRotation(at, Quaternion.Euler(Any(-40f, 40f), Any(0f, 360f), 0f)); var a = Shot(hides); var b = Shot(false); int off = 0;
                for (int k = 0; k < a.Length; k++) if (Mathf.Abs(a[k].r - b[k].r) + Mathf.Abs(a[k].g - b[k].g) + Mathf.Abs(a[k].b - b[k].b) > 40) off++; if (off > a.Length * 0.004f) { bad++; if (gone.Count < 8) gone.Add($"{where}: at {at:0.0}, {100f * off / a.Length:0}% of the picture was missing"); } if (i % 40 == 0) yield return null;
            }
            Debug.Log($"SIGHT {where}: {bad} of {views} views lacked something"); Object.Destroy(g); rt.Release();
        }
    }
}
