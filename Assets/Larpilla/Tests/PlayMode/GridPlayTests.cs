using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Arena;
using Larpilla.GameModes;
using Larpilla.Player;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Presses GRID with a finger, shoots cardboard apes until the magazine is empty, and goes home again.</summary>
    public sealed class GridPlayTests
    {
        readonly List<string> errors = new List<string>(); string kept;
        void Hear(string text, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(text + "\n" + stack); }
        [SetUp] public void Begin() { Services.StayOffline = true; LogAssert.ignoreFailingMessages = true; errors.Clear(); Application.logMessageReceived += Hear; kept = JsonUtility.ToJson(PlayerProfile.Current); }
        [TearDown] public void End() { Application.logMessageReceived -= Hear; JsonUtility.FromJsonOverwrite(kept, PlayerProfile.Current); PlayerProfile.Touch(); PlayerProfile.SaveIfNeeded(); Services.StayOffline = false; }
        static IEnumerator Wait(float s) { float until = Time.time + s; while (Time.time < until) yield return null; }
        static Transform Named(string name) { var t = Object.FindObjectsByType<PressButton>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == name); Assert.IsNotNull(t, "There is no " + name); return t.transform; }

        /// <summary>The closest cardboard ape that stands in plain sight.</summary>
        public static PracticeTarget Nearest()
        {
            Vector3 eye = LocalPlayer.Instance.eyes.transform.position, hand = LocalPlayer.Instance.Body.Right.Position; bool Sees(Vector3 from, PracticeTarget t) => Shooter.Trace(from, (t.transform.position + Vector3.up * 0.35f - from).normalized, GridRules.Range).Target == t; // the gun is lower than the eye, and there may be something in its way
            return Object.FindObjectsByType<PracticeTarget>(FindObjectsSortMode.None).Where(t => t.Up && Sees(eye, t) && Sees(hand, t)).OrderBy(t => (t.transform.position - eye).sqrMagnitude).FirstOrDefault();
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator GridButtonGunTargetsAndHome()
        {
            PlayerProfile.Current.agreed = TermsPanel.Stamp; yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup; while (Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f); yield return null; }
            var p = LocalPlayer.Instance; var me = new Puppet(); p.Drive(me); p.eyes.cullingMask = 0; foreach (var m in Object.FindObjectsByType<Cosmetics.Mirror>(FindObjectsSortMode.None)) m.enabled = false; Assert.IsFalse(Shooter.Armed, "No guns at home."); Vector3 home = p.Body.HeadPosition;
            Transform go = Named("Button GRID"); Vector3 face = go.forward; face.y = 0f; Vector3 stand = go.position + face.normalized * 0.62f; stand.y = 0.52f; p.Teleport(stand, Quaternion.LookRotation(-face).eulerAngles.y); yield return Wait(0.8f); yield return me.Press(go);
            start = Time.realtimeSinceStartup; while (!(GridView.Local.InGrid && Shooter.Armed)) { Assert.Less(Time.realtimeSinceStartup - start, 60f, "Pressing GRID led nowhere."); yield return null; } me.Rest(1); yield return Wait(0.6f);
            Vector3 centre = Larpilla.Room.WorldFacts.Shipped.Find(GridPresenter.Map).Centre; Assert.Less(Mathf.Abs(p.Body.HeadPosition.x - centre.x), 15f); Assert.Less(Mathf.Abs(p.Body.HeadPosition.z - centre.z), 15f); Assert.AreEqual(GridRules.FullHealth, GridView.Local.Health);

            var gun = Object.FindAnyObjectByType<Shooter>(); Assert.AreEqual(GridRules.Magazine, gun.Loaded); Assert.IsTrue(gun.Gun.gameObject.activeInHierarchy); int hits = 0;
            for (int shot = 0; shot < GridRules.Magazine; shot++)
            {
                var mark = Nearest(); Vector3 eye = p.eyes.transform.position; if (mark != null && shot < 3) me.Aim = Quaternion.LookRotation(mark.transform.position + Vector3.up * 0.35f - eye); yield return null; yield return null;
                me.Trigger = 1f; yield return Wait(0.06f); me.Trigger = 0f; yield return Wait(GridRules.ShotGap + 0.06f); if (mark != null && shot < 3) { hits++; Assert.AreEqual(hits, Shooter.Knocked, "Shot " + shot + " was on target."); Assert.IsFalse(mark.Up); }
            }
            Assert.Greater(hits, 0, "Nothing to shoot at from here."); Assert.Greater(me.Buzzes, 10, "Every shot is felt."); yield return Wait(GridRules.ReloadSeconds + 0.4f); Assert.AreEqual(GridRules.Magazine, gun.Loaded, "An empty magazine is changed for you.");
            me.Trigger = 1f; yield return Wait(1f); Assert.AreEqual(GridRules.Magazine - 1, gun.Loaded, "One pull, one shot."); me.Trigger = 0f; me.Aim = null; yield return null;

            Transform back = Named("Button GO HOME"); face = back.forward; face.y = 0f; stand = back.position + face.normalized * 0.62f; stand.y = Mathf.Min(back.position.y, 0.6f); p.Teleport(stand, Quaternion.LookRotation(-face).eulerAngles.y); yield return Wait(0.8f); yield return me.Press(back, 0.003f, 0); yield return Wait(1.2f);
            Assert.IsFalse(Shooter.Armed, "The gun stays there."); Assert.IsFalse(GridView.Local.InGrid); Assert.Less((p.Body.HeadPosition - home).magnitude, 12f, "Back in the room."); Assert.IsEmpty(errors, string.Join("\n", errors.Take(5)));
        }
    }
}
