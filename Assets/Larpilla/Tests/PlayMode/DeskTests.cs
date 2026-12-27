using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Computer;
using Larpilla.Player;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Plays without a headset, on what the game takes for a keyboard and a mouse: rules, menu, computer, colours, walking.</summary>
    public sealed class DeskTests
    {
        Keyboard keys; Mouse mouse; string kept; InputSettings.BackgroundBehavior asleep; InputSettings.EditorInputBehaviorInPlayMode focus; readonly List<string> errors = new List<string>();
        void Hear(string text, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(text + "\n" + stack); }

        [SetUp] public void Begin()
        {
            Services.StayOffline = true; LogAssert.ignoreFailingMessages = true; errors.Clear(); Application.logMessageReceived += Hear; kept = JsonUtility.ToJson(PlayerProfile.Current); var s = InputSystem.settings; asleep = s.backgroundBehavior; focus = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; keys = InputSystem.AddDevice<Keyboard>("Desk Keys"); mouse = InputSystem.AddDevice<Mouse>("Desk Mouse");
        }
        [TearDown] public void End()
        {
            InputSystem.RemoveDevice(keys); InputSystem.RemoveDevice(mouse); InputSystem.settings.backgroundBehavior = asleep; InputSystem.settings.editorInputBehaviorInPlayMode = focus;
            Application.logMessageReceived -= Hear; JsonUtility.FromJsonOverwrite(kept, PlayerProfile.Current); PlayerProfile.Touch(); PlayerProfile.SaveIfNeeded(); Services.StayOffline = false;
        }

        static IEnumerator Wait(float s) { float until = Time.time + s; while (Time.time < until) yield return null; }
        static Transform Named(string name) { var t = Object.FindObjectsByType<PressButton>(FindObjectsSortMode.None).FirstOrDefault(b => b.name.StartsWith(name)); Assert.IsNotNull(t, "There is no " + name); return t.transform; }

        /// <summary>Moves the mouse until the middle of the view rests on a point.</summary>
        IEnumerator Aim(Vector3 at)
        {
            for (int i = 0; i < 60; i++)
            {
                var e = LocalPlayer.Instance.eyes.transform; Vector3 want = Quaternion.LookRotation(at - e.position).eulerAngles, now = e.rotation.eulerAngles; float yaw = Mathf.DeltaAngle(now.y, want.y), pitch = Mathf.DeltaAngle(now.x, want.x); if (Mathf.Abs(yaw) < 0.2f && Mathf.Abs(pitch) < 0.2f) yield break;
                InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(yaw, -pitch) / 0.11f); yield return null; yield return null;
            }
            Assert.Fail("The mouse never got there.");
        }
        IEnumerator Hold(bool down) { InputSystem.QueueStateEvent(mouse, down ? new MouseState().WithButton(MouseButton.Left) : new MouseState()); yield return null; yield return null; }
        IEnumerator Click(Transform t) { yield return Aim(t.position); yield return Hold(true); yield return Hold(false); yield return Wait(0.45f); }
        IEnumerator Press(Key key, float seconds = 0.06f) { InputSystem.QueueStateEvent(keys, new KeyboardState(key)); yield return Wait(seconds); InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return Wait(0.45f); }

        // The PC version is on hold. A click on the computer still misses its key now and then; Documentation/Status.md says so too.
        [UnityTest, Timeout(170000), Explicit("Known to fail: PC only, on hold")]
        public IEnumerator EverythingCanBeDoneWithAMouse()
        {
            var me = PlayerProfile.Current; me.agreed = "0.0.1"; me.name = "MONKEY1"; me.furR = 10; yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup; while (Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f); yield return null; } yield return Wait(1f);
            // Nothing here is about pictures, and drawing them on a machine without a graphics card takes minutes.
            var p = LocalPlayer.Instance; p.eyes.cullingMask = 0; foreach (var m in Object.FindObjectsByType<Cosmetics.Mirror>(FindObjectsSortMode.None)) m.enabled = false; Capture.CameraPad.Instance.gameObject.SetActive(false); Assert.IsInstanceOf<DesktopPlayerInput>(p.Input); var terms = Object.FindAnyObjectByType<TermsPanel>(); Assert.IsTrue(terms.Open);
            for (int page = 0; page < TermsPanel.Count; page++) { Assert.AreEqual(page, terms.Page); if (page == 2) { yield return Aim(Named("Button NEXT").position); yield return Press(Key.F); } else yield return Click(Named("Button NEXT")); } yield return Wait(0.6f); Assert.AreEqual(TermsPanel.Stamp, me.agreed, "I AGREE was clicked."); Assert.IsFalse(p.Held);

            int sound = me.settings.effectsVolume; yield return Press(Key.Tab); yield return Wait(0.4f); yield return Click(Named("Button SOUND")); Assert.AreNotEqual(sound, me.settings.effectsVolume, "The menu can be clicked."); yield return Press(Key.Escape);

            Vector3 stood = p.Body.HeadPosition; yield return Press(Key.W, 1.2f); Assert.Greater((p.Body.HeadPosition - stood).magnitude, 1f, "W walks.");

            var pc = Object.FindAnyObjectByType<TerminalView>(); Vector3 face = pc.screen.forward; face.y = 0f; Vector3 stand = pc.transform.position + face.normalized * 0.82f; stand.y = 0.6f; p.Teleport(stand, Quaternion.LookRotation(-face).eulerAngles.y); yield return Wait(0.8f);
            foreach (char c in "BONGO") yield return Click(Named("Key " + c)); Assert.AreEqual("BONGO", pc.Terminal.Typed); yield return Click(Named("Key ENTER")); Assert.AreEqual("BONGO", me.name);
            var s = pc.Slider(0); Transform k = s.transform; Vector3 right = -k.right; yield return Aim(k.position + right * ((s.Value / 255f - 0.5f) * s.length * k.lossyScale.x)); yield return Hold(true); yield return Aim(k.position + right * (0.5f * s.length * k.lossyScale.x)); yield return Wait(0.1f); yield return Hold(false); Assert.AreEqual(255, me.furR, 3, "A slider follows the mouse.");
            Assert.IsEmpty(errors, string.Join("\n", errors.Take(4)));
        }

        [UnityTest, Timeout(170000)]
        public IEnumerator TheGridIsPlayedWithAMouse()
        {
            var me = PlayerProfile.Current; me.agreed = TermsPanel.Stamp; yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup; while (Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f); yield return null; }
            var p = LocalPlayer.Instance; p.eyes.cullingMask = 0; foreach (var m in Object.FindObjectsByType<Cosmetics.Mirror>(FindObjectsSortMode.None)) m.enabled = false; Capture.CameraPad.Instance.gameObject.SetActive(false);
            Transform go = Object.FindObjectsByType<Arena.GridBoard>(FindObjectsSortMode.None).SelectMany(b => b.GetComponentsInChildren<PressButton>()).First(b => b.name == "Button GRID").transform; Vector3 face = go.forward; face.y = 0f; Vector3 stand = go.position + face.normalized * 0.75f; stand.y = 0.6f; p.Teleport(stand, Quaternion.LookRotation(-face).eulerAngles.y); yield return Wait(0.8f); yield return Click(go);
            start = Time.realtimeSinceStartup; while (!(GameModes.GridView.Local.InGrid && Arena.Shooter.Armed)) { Assert.Less(Time.realtimeSinceStartup - start, 60f, "The click never led to the Grid."); yield return null; } yield return Wait(0.6f);
            var mark = GridPlayTests.Nearest(); Assert.IsNotNull(mark, "Nothing to shoot at from here."); yield return Aim(mark.transform.position + Vector3.up * 0.35f); yield return Hold(true); yield return Hold(false); yield return Wait(0.2f); Assert.AreEqual(1, Arena.Shooter.Knocked, "Left click shoots."); Assert.IsFalse(mark.Up);
            var gun = Object.FindAnyObjectByType<Arena.Shooter>(); int left = gun.Loaded; yield return Press(Key.R); yield return Wait(GameModes.GridRules.ReloadSeconds + 0.3f); Assert.AreEqual(GameModes.GridRules.Magazine, gun.Loaded, "R reloads. There were " + left); Assert.IsEmpty(errors, string.Join("\n", errors.Take(4)));
        }
    }
}
