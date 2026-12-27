using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Larpilla.Characters;
using Larpilla.Cosmetics;
using Larpilla.Player;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Clip-on legs in the running game: worn from the start, in the fur colour, off and on with the switch on the mirror.</summary>
    public sealed class LegPlayTests
    {
        readonly List<string> errors = new List<string>(); string kept;
        void Hear(string text, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(text + "\n" + stack); }
        static void Forget() => typeof(Closet).GetMethod("Fresh", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        [SetUp] public void Begin() { Services.StayOffline = true; LogAssert.ignoreFailingMessages = true; errors.Clear(); Application.logMessageReceived += Hear; kept = JsonUtility.ToJson(PlayerProfile.Current); }
        [TearDown] public void End() { Application.logMessageReceived -= Hear; JsonUtility.FromJsonOverwrite(kept, PlayerProfile.Current); PlayerProfile.Touch(); PlayerProfile.SaveIfNeeded(); Forget(); Services.StayOffline = false; }

        static IEnumerator Wait(float s) { float until = Time.time + s; while (Time.time < until) yield return null; }

        [UnityTest, Timeout(170000)]
        public IEnumerator TheSwitchOnTheMirrorClipsThemOnAndOff()
        {
            var me = PlayerProfile.Current; me.agreed = TermsPanel.Stamp; me.outfit = new ushort[12]; me.outfit[0] = 1; Forget(); // saved by a version without legs
            yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup; while (UnityEngine.Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f, "The titles never ended."); yield return null; }
            var p = LocalPlayer.Instance; var hands = new Puppet(); p.Drive(hands); ApeLegs Legs() => p.avatar.GetComponentInChildren<ApeLegs>(); Transform Foot(int leg) => Legs().bones[leg * 5 + 3];
            var way = UnityEngine.Object.FindAnyObjectByType<LegsSwitch>(); Assert.IsNotNull(way, "The mirror has no switch."); Vector3 stand = way.transform.position + way.transform.forward * 0.42f + way.transform.right * 0.10f; stand.y = 0.55f; p.Teleport(stand, Quaternion.LookRotation(-way.transform.forward).eulerAngles.y); yield return Wait(1.2f);

            Assert.IsNotNull(Legs(), "An old save starts with legs."); Assert.IsTrue(Closet.Mine.IsWearing(1), "and keeps its hat."); float floor = UnityEngine.Physics.Raycast(p.Body.HeadPosition, Vector3.down, out var hit, 2f, Layers.Solid) ? hit.point.y : 0f;
            for (int i = 0; i < 2; i++) Assert.AreEqual(floor + 0.054f, Foot(i).position.y, 0.035f, "A foot stands on the floor."); var block = new MaterialPropertyBlock(); Legs().skins[0].GetPropertyBlock(block); Color fur = block.GetColor("_FurColor"); Assert.Less(Mathf.Abs(fur.r - me.Fur.r) + Mathf.Abs(fur.g - me.Fur.g) + Mathf.Abs(fur.b - me.Fur.b), 0.02f, "They are not in the fur colour.");
            Assert.AreEqual(1, Legs().skins.Count(s => !s.forceRenderingOff), "One level of detail at a time."); foreach (var s in Legs().skins) Assert.AreEqual(p.avatar.gameObject.layer, s.gameObject.layer); Keep("legs_mirror", p.eyes.transform.position, p.eyes.transform.rotation); Vector3 low = p.Body.HeadPosition; Quaternion yaw = Quaternion.Euler(0f, p.eyes.transform.eulerAngles.y, 0f); Keep("legs_down", low, yaw * Quaternion.Euler(64f, 0f, 0f)); Vector3 friend = low - yaw * Vector3.forward * 1.1f + yaw * Vector3.right * 0.9f + Vector3.down * 0.05f; Keep("legs_friend", friend, Quaternion.LookRotation(low + Vector3.down * 0.25f - friend));

            var button = way.GetComponentInChildren<PressButton>(); yield return hands.Press(button.transform); yield return null; Assert.IsFalse(Closet.HasLegs, "The switch does nothing."); Assert.IsNull(Legs(), "They are still there."); Assert.AreEqual(Wardrobe.Slots, me.outfit.Length); Forget(); Assert.IsFalse(Closet.HasLegs, "Without legs is remembered."); Assert.IsTrue(Closet.Mine.IsWearing(1)); Assert.AreEqual(4, p.avatar.probes.renderers.Length, "The body is as it was.");
            Closet.Toggle(CosmeticCatalog.Legs); Closet.Toggle(CosmeticCatalog.Legs); p.avatar.GetComponent<CosmeticMount>().enabled = false; p.avatar.GetComponent<CosmeticMount>().enabled = true; yield return Wait(0.3f); hands.Rest(1); yield return Wait(0.3f); yield return hands.Press(button.transform); yield return null; Assert.IsTrue(Closet.HasLegs, "And back on."); Assert.IsNotNull(Legs());

            var menu = UnityEngine.Object.FindAnyObjectByType<WristMenu>(); hands.Rest(0); hands.Rest(1); p.Teleport(new Vector3(0f, 0.6f, 0f), 0f); yield return Wait(0.5f); menu.Toggle(); yield return Wait(0.6f); var line = menu.GetComponentsInChildren<PressButton>().First(b => b.name.StartsWith("Button LEGS")); Keep("legs_menu", p.eyes.transform.position, p.eyes.transform.rotation);
            yield return hands.Press(line.transform); yield return null; Assert.IsFalse(Closet.HasLegs, "The menu takes them off."); yield return hands.Press(line.transform); yield return null; Assert.IsTrue(Closet.HasLegs, "The menu puts them on."); menu.Toggle(); hands.Rest(1); yield return Wait(0.3f);

            var plinth = UnityEngine.Object.FindObjectsByType<ShopStand>(FindObjectsSortMode.None).First(s => s.index % CosmeticCatalog.All.Length == 0); stand = plinth.transform.position + plinth.transform.forward * 0.95f; stand.y = 0.75f; p.Teleport(stand, Quaternion.LookRotation(-plinth.transform.forward).eulerAngles.y); yield return Wait(0.5f);
            yield return hands.Press(plinth.GetComponentsInChildren<PressButton>().First(b => b.name == "Button <").transform); yield return Wait(0.4f); Assert.IsNotNull(plinth.GetComponentInChildren<ApeLegs>(), "The last thing on the stand is a pair of legs."); foreach (var s in plinth.GetComponentInChildren<ApeLegs>().skins) Assert.Less(s.transform.lossyScale.x / s.transform.localScale.x, 3f); hands.Rest(1); Vector3 look = plinth.pivot.position; Keep("legs_stand", stand + Vector3.up * 0.2f, Quaternion.LookRotation(look - stand - Vector3.up * 0.2f));

            stand.y = 0f; p.Teleport(new Vector3(0f, 2.6f, 0f), 0f); for (int i = 0; i < 12; i++) yield return null; float hips = p.avatar.Bone(ApeBone.Hips).position.y; for (int i = 0; i < 2; i++) Assert.Less(Foot(i).position.y, hips - 0.12f, "They hang down in the air.");
            Assert.IsEmpty(errors, string.Join("\n", errors.Take(5)));
        }

        /// <summary>A picture, if somebody asked for pictures.</summary>
        static void Keep(string name, Vector3 at, Quaternion turn)
        {
            string folder = Environment.GetEnvironmentVariable("LARPILLA_SHOTS"); if (string.IsNullOrEmpty(folder) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return; var cam = LocalPlayer.Instance.eyes; Vector3 p = cam.transform.position; Quaternion q = cam.transform.rotation; cam.transform.SetPositionAndRotation(at, turn); var rt = UiKit.Canvas("Shot", 1280, 720); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; cam.transform.SetPositionAndRotation(p, q);
            RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(90)); rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(t);
        }
    }
}
