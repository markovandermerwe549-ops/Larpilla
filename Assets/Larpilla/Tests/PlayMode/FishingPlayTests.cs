using System;
using System.Collections;
using System.IO;
using System.Linq;
using Larpilla.Economy;
using Larpilla.Fishing;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Goes to the lake and fishes with two moving hands: rod from the back, swing, wait, pull, crank, keep, sell.</summary>
    public sealed class FishingPlayTests
    {
        static readonly string Shots = Environment.GetEnvironmentVariable("LARP_SHOTS"); static LocalPlayer P => LocalPlayer.Instance;

        /// <summary>Into the game with an empty purse that is never written down.</summary>
        internal static IEnumerator Begin(Puppet me)
        {
            Services.StayOffline = true; LogAssert.ignoreFailingMessages = true; Savings.Forget(); Savings.Frozen = true; PlayerProfile.Frozen = true; PlayerProfile.Current.agreed = TermsPanel.Stamp; Skies.HeldHour = 11f; Skies.HeldRain = 0f; yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup;
            while (UnityEngine.Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f, "still on the titles"); yield return null; } QualitySettings.vSyncCount = 0; Application.targetFrameRate = 72; if (Shots == null) P.eyes.cullingMask = 0; Capture.CameraPad.Instance.gameObject.SetActive(false); P.Drive(me); yield return null;
        }
        [TearDown] public void Restore() { Savings.Forget(); Savings.Frozen = PlayerProfile.Frozen = false; Skies.HeldHour = Skies.HeldRain = -1f; Services.StayOffline = false; }

        internal static IEnumerator To(byte place) { Travel.To(place); float start = Time.realtimeSinceStartup; while (Travel.Here != place) { Assert.Less(Time.realtimeSinceStartup - start, 60f, "never arrived at " + Places.Maps[place]); yield return null; } yield return new WaitForSeconds(0.5f); }

        /// <summary>A picture from somewhere, when somebody wants to look at the test.</summary>
        internal static void Shoot(string name, Vector3 from, Vector3 at, float fov = 60f, bool own = false)
        {
            if (Shots == null) return; var g = new GameObject("Photo"); var cam = g.AddComponent<Camera>(); cam.CopyFrom(P.eyes); cam.enabled = false; if (own) { LocalPlayer.ThroughMyEyes = cam; g.transform.SetPositionAndRotation(P.eyes.transform.position, P.eyes.transform.rotation); } else { cam.cullingMask = ~Layers.Unseen; g.transform.position = from; g.transform.LookAt(at); }
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; var rt = UiKit.Canvas("Photo", 1280, 720); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(Shots, name + ".jpg"), t.EncodeToJPG(90)); LocalPlayer.ThroughMyEyes = null; rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(t); UnityEngine.Object.Destroy(g);
        }

        static void Stand(Vector3 feet, float yaw) => P.Teleport(feet + Vector3.up * 0.55f, yaw);
        static readonly Vector3 Dock = new Vector3(-258f, 0.8f, 7.3f);

        /// <summary>The right hand in front of the body with the rod pointing out, the way anybody holds one.</summary>
        static void Hold(Puppet me, float pitch, float yaw = 0f) { Quaternion q = P.Body.Yaw * Quaternion.Euler(pitch, yaw, 0f); me.Aim = q; me.Put(1, P.Body.HeadPosition + P.Body.Yaw * new Vector3(0.22f, -0.32f + 0.10f * Mathf.Clamp01(-pitch / 60f), 0.34f), q); }

        internal static IEnumerator Cast(Puppet me)
        {
            Hold(me, 0f); yield return new WaitForSeconds(0.3f); me.Trigger = 1f; for (float t = 0f; t < 1f; t += Time.deltaTime / 0.30f) { Hold(me, Mathf.Lerp(0f, -72f, t)); yield return null; } for (float t = 0f; t < 1f; t += Time.deltaTime / 0.20f) { Hold(me, Mathf.Lerp(-72f, 14f, t * t)); if (t > 0.72f) me.Trigger = 0f; yield return null; } me.Trigger = 0f; Hold(me, 0f);
        }

        /// <summary>Winds with the other hand, round and round, slower when the line gets tight.</summary>
        internal static IEnumerator Land(Puppet me, float care, Action<float> each = null)
        {
            var a = Angler.One; float angle = 0f, began = Time.time; me.Grip(0, false); yield return null; while (a.State == Angler.Line.Fighting && Time.time - began < 90f)
            {
                var f = a.Fight; Hold(me, f.Running ? 4f : -12f, f.Running ? -Mathf.Sign(f.Run) * 32f * care : 0f); float pace = f.Tension > 0.74f ? 0f : f.Running ? 0.8f : 2.7f; angle += pace * 360f * Time.deltaTime; var reel = a.Rod.Reel; Vector3 pivot = reel.crank.position, r = a.Rod.transform.TransformDirection(new Vector3(0f, Mathf.Sin(-angle * Mathf.Deg2Rad), Mathf.Cos(-angle * Mathf.Deg2Rad))) * 0.085f; me.Put(0, pivot + r - a.Rod.transform.right * 0.04f, P.Body.Yaw); me.Grip(0, true); each?.Invoke(Time.time - began); yield return null;
            }
            me.Grip(0, false); me.Rest(0); yield return null;
        }

        /// <summary>The scripted angler that test copies of the game use, with the rod in either hand.</summary>
        [UnityTest, Timeout(230000)]
        public IEnumerator EitherHandCanHoldTheRod([Values(false, true)] bool left)
        {
            var me = new Puppet { Headset = true }; yield return Begin(me); yield return To(Places.Lake); Stand(Dock, 180f); yield return new WaitForSeconds(0.4f); int had = Savings.Career.Save.cooler.Length; var bot = new DeveloperTools.PairFisher(left); P.Drive(bot); float start = Time.time, say = 0f; var a = Angler.One; while (bot.Landed == 0 && Time.time - start < 120f) { if (Time.time > say) { say = Time.time + 1f; Debug.Log($"BOT {Time.time - start:0} s, {a.State}, biting {a.Biting}, cranking {a.Cranking}, wind {a.Wind:0.00}" + (a.Fight != null ? $", tension {a.Fight.Tension:0.00}, {a.Fight.Distance:0.0} m, strength {a.Fight.Strength:0.00}, {a.Fight.Fish.name}" : "")); } yield return null; }
            Assert.Greater(bot.Landed, 0, "nothing landed in two minutes"); Assert.AreEqual(left, a.Left); Assert.AreEqual(had + 1, Savings.Career.Save.cooler.Length);
        }

        [UnityTest, Timeout(230000)]
        public IEnumerator FromTheRodOnYourBackToMoneyInYourPurse()
        {
            var me = new Puppet { Headset = true }; yield return Begin(me); long had = Savings.Career.Bank.Balance; yield return To(Places.Lake); Assert.AreEqual("Lake", MapAtmosphere.CurrentMap); Assert.IsTrue(Angler.Allowed); var a = Angler.One; Stand(Dock, 180f); yield return new WaitForSeconds(0.6f); Shoot("lake_eyes", default, default, 78f, true);
            Vector3 head = P.Body.HeadPosition; me.Put(1, head + P.Body.Yaw * new Vector3(0.16f, 0.02f, -0.14f), P.Body.Yaw); yield return new WaitForSeconds(0.2f); me.Grip(1, true); yield return null; yield return null; me.Grip(1, false); Assert.IsTrue(a.Out, "reaching over the shoulder brings out the rod"); Assert.IsFalse(a.Left);
            for (int fish = 0, lost = 0; fish < 2; fish++)
            {
                yield return Cast(me); float t0 = Time.time; while (a.State == Angler.Line.Flying && Time.time - t0 < 6f) yield return null; Assert.AreEqual(Angler.Line.Floating, a.State, $"the bobber is on the water: it is at {a.Rod.Float - P.Body.HeadPosition} from the head, the tip at {a.Rod.Tip - P.Body.HeadPosition}, thrown with {a.Thrown}"); float far = new Vector2(a.Rod.Float.x - P.Body.HeadPosition.x, a.Rod.Float.z - P.Body.HeadPosition.z).magnitude; Debug.Log($"FISH cast {far:0.0} m into {a.Water}"); Assert.Greater(far, 5f); if (fish == 0) { yield return new WaitForSeconds(0.8f); Shoot("lake_cast", P.Body.HeadPosition + new Vector3(3.2f, 0.9f, 2.6f), a.Rod.Float + Vector3.up, 62f); Shoot("lake_cast_eyes", default, default, 78f, true); }
                t0 = Time.time; while (!a.Biting && Time.time - t0 < 60f) yield return null; Assert.IsTrue(a.Biting, "something bites sooner or later"); Debug.Log($"FISH bite after {Time.time - t0:0.0} s"); yield return new WaitForSeconds(0.25f); if (fish == 0) Shoot("lake_bite", default, default, 60f, true); me.Trigger = 1f; yield return null; yield return null; me.Trigger = 0f; t0 = Time.time; while (a.State != Angler.Line.Fighting && Time.time - t0 < 2f) yield return null; Assert.AreEqual(Angler.Line.Fighting, a.State, "hooked");
                string what = a.Fight.Fish.name; int grams = a.Fight.Grams; bool giant = a.Fight.TooStrong; t0 = Time.time; int shot = 0; yield return Land(me, 1f, t => { if (fish == 0 && t > 2f && shot == 0) { shot = 1; Shoot("lake_fight", P.Body.HeadPosition + new Vector3(-1.3f, 0.35f, -0.9f), P.Body.HeadPosition + new Vector3(0.1f, -0.15f, -0.3f), 62f); Shoot("lake_fight_eyes", default, default, 78f, true); } }); float fought = Time.time - t0; t0 = Time.time; while (a.OnHook == null && Time.time - t0 < 6f) { Hold(me, -20f); yield return null; }
                if (a.OnHook == null && giant && lost++ < 3) { Debug.Log($"FISH {what} of {grams} g was too strong for the first rod, after {fought:0.0} s"); fish--; yield return new WaitForSeconds(1.5f); continue; } // that happens to everybody
                Assert.IsNotNull(a.OnHook, $"{what} of {grams} g is on the hook after {fought:0} s"); Assert.AreEqual(what, a.OnHook.Name); Assert.AreEqual(grams, a.OnHook.Tag.Grams); Debug.Log($"FISH landed {what}, {grams} g, in {fought:0.0} s, worth {a.OnHook.Price}"); Hold(me, -14f); yield return new WaitForSeconds(0.9f); Shoot("lake_catch" + fish, P.Body.HeadPosition + new Vector3(0.9f, 0.10f, -1.5f), P.Body.HeadPosition + new Vector3(0f, -0.05f, -0.4f), 58f); Shoot("lake_catch_eyes" + fish, default, default, 82f, true);
                var card = UnityEngine.Object.FindAnyObjectByType<CatchCard>(); Assert.IsTrue(card.IsOpen); Transform keep = card.KeepButton.Root.transform; me.Reach(0, keep.position + keep.forward * 0.05f, -keep.forward, keep.up); yield return new WaitForSeconds(0.5f); me.Reach(0, keep.position - keep.forward * 0.03f, -keep.forward, keep.up, 0.5f); t0 = Time.time; while (card.IsOpen && Time.time - t0 < 3f) yield return null; Assert.IsFalse(card.IsOpen, "KEEP was pressed"); me.Rest(0); Assert.AreEqual(fish + 1, Savings.Career.Save.cooler.Length); yield return new WaitForSeconds(0.4f); Assert.IsNull(a.OnHook);
            }
            Assert.AreEqual(2, Savings.Career[Stat.FishCaught] + Savings.Career[Stat.Junk]); Assert.Greater(Savings.Career.Save.xp, 0);

            // to the market: one fish over the scale, the rest at once
            me.Rest(0); var market = UnityEngine.Object.FindAnyObjectByType<FishMarket>(); Assert.IsNotNull(market); Transform m = market.transform; a.PutAway(); me.Rest(1); Stand(m.TransformPoint(UiKit.At(new Vector3(-0.72f, 0f, 1.0f))), Quaternion.LookRotation(-m.forward).eulerAngles.y); yield return new WaitForSeconds(0.8f); Shoot("market", m.TransformPoint(UiKit.At(new Vector3(0.6f, 1.55f, 2.9f))), m.TransformPoint(new Vector3(0.2f, 0.85f, 0f)), 60f); Shoot("market_eyes", default, default, 82f, true);
            IEnumerator Push(UiKit.Button b) { Transform t = b.Root.transform; me.Reach(1, t.position + t.forward * 0.06f, -t.forward, t.up); yield return new WaitForSeconds(0.45f); me.Reach(1, t.position - t.forward * 0.03f, -t.forward, t.up, 0.6f); yield return new WaitForSeconds(0.25f); me.Reach(1, t.position + t.forward * 0.08f, -t.forward, t.up); yield return new WaitForSeconds(0.25f); }
            yield return Push(market.TakeButton); yield return new WaitForSeconds(1.2f); Assert.IsNotNull(market.OnTray, "a fish out of the box lies on the scale"); Shoot("market_scale", m.TransformPoint(UiKit.At(new Vector3(0.35f, 1.35f, 1.5f))), m.TransformPoint(new Vector3(0f, 0.95f, 0f)), 55f); int price = market.OnTray.Price; long before = Savings.Career.Bank.Balance; yield return Push(market.SellButton); Assert.GreaterOrEqual(Savings.Career.Bank.Balance - before, price); Assert.IsNull(market.OnTray); Shoot("market_coins", default, default, 82f, true);
            before = Savings.Career.Bank.Balance; yield return Push(market.AllButton); Assert.AreEqual(before, Savings.Career.Bank.Balance, "asks first"); yield return Push(market.AllButton); Assert.Greater(Savings.Career.Bank.Balance, before); Assert.AreEqual(0, Savings.Career.Save.cooler.Length); Assert.AreEqual(2, Savings.Career[Stat.FishSold]); Debug.Log($"FISH purse went from {had} to {Savings.Career.Bank.Balance}, level {Savings.Career.Level}");
        }
    }
}
