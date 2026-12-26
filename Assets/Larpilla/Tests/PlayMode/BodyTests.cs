using System;
using System.Collections;
using System.IO;
using System.Linq;
using Larpilla.Player;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>You must be able to see your own arms and chest, but not the inside of your own face.</summary>
    public sealed class BodyTests
    {
        [SetUp] public void Begin() => Services.StayOffline = true;
        [TearDown] public void End() => Services.StayOffline = false;

        [UnityTest, Timeout(120000)]
        public IEnumerator YouCanSeeYourOwnBody()
        {
            LogAssert.ignoreFailingMessages = true; if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Needs a graphics device.");
            yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup; while (UnityEngine.Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f, "The titles never ended."); yield return null; }
            var player = LocalPlayer.Instance; var ape = player.avatar; float until = Time.time + 1f; while (Time.time < until) yield return null;
            var fine = ape.bodies[0]; Vector3 head = player.Body.HeadPosition;
            var eye = player.eyes.transform; Quaternion yaw = Quaternion.Euler(0f, eye.eulerAngles.y, 0f);
            float down = Seen(player.eyes, ape, head, yaw * Quaternion.Euler(62f, 0f, 0f), "body_down"), ahead = Seen(player.eyes, ape, head, yaw * Quaternion.Euler(20f, 0f, 0f), "body_ahead"); Seen(player.eyes, ape, head, yaw * Quaternion.Euler(86f, 0f, 0f), "body_straight");
            var go = new GameObject("Friend"); var friend = go.AddComponent<Camera>(); friend.CopyFrom(player.eyes); friend.fieldOfView = 55f; Vector3 f = yaw * Vector3.forward, at = head + f * 1.7f + yaw * Vector3.right * 0.7f; float outside = Seen(friend, ape, at, Quaternion.LookRotation(head + Vector3.down * 0.2f - at), "body_friend"); UnityEngine.Object.Destroy(go);
            Debug.Log($"BODY seen looking down {down:P1}, ahead {ahead:P1}, by a friend {outside:P1}");
            Assert.IsEmpty(ape.GetComponentsInChildren<LODGroup>(true), "A LODGroup is hiding the ape."); Assert.Greater(outside, 0.04f, "Others cannot see this ape."); Assert.Greater(down, 0.08f, "Looking down shows no body.");
        }

        /// <summary>How much of the picture changes when the ape is taken away.</summary>
        static float Seen(Camera cam, Characters.ApeAvatar ape, Vector3 at, Quaternion turn, string name)
        {
            cam.transform.SetPositionAndRotation(at, turn); var with = Picture(cam); var all = ape.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); foreach (var r in all) r.enabled = false; var without = Picture(cam); foreach (var r in all) r.enabled = true;
            string folder = Environment.GetEnvironmentVariable("LARPILLA_SHOTS"); if (!string.IsNullOrEmpty(folder)) File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), with.EncodeToJPG(90));
            var a = with.GetPixels32(); var b = without.GetPixels32(); int n = 0; for (int i = 0; i < a.Length; i++) if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 24) n++; UnityEngine.Object.Destroy(with); UnityEngine.Object.Destroy(without); return n / (float)a.Length;
        }
        static Texture2D Picture(Camera cam)
        {
            var rt = new RenderTexture(960, 600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; RenderTexture.active = rt;
            var t = new Texture2D(960, 600, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 960, 600), 0, 0); t.Apply(); RenderTexture.active = null; UnityEngine.Object.Destroy(rt); return t;
        }
    }
}
