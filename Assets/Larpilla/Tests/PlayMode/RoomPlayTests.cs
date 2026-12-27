using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Larpilla.Capture;
using Larpilla.Computer;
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
    /// <summary>Uses the room the way a player does, with hands: reads the terms, types on the computer, mixes a colour, picks up the camera.</summary>
    public sealed class RoomPlayTests
    {
        readonly List<string> errors = new List<string>(); string kept;
        void Hear(string text, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(text + "\n" + stack); }
        [SetUp] public void Begin() { Services.StayOffline = true; LogAssert.ignoreFailingMessages = true; errors.Clear(); Application.logMessageReceived += Hear; kept = JsonUtility.ToJson(PlayerProfile.Current); }
        [TearDown] public void End() { Application.logMessageReceived -= Hear; JsonUtility.FromJsonOverwrite(kept, PlayerProfile.Current); PlayerProfile.Touch(); PlayerProfile.SaveIfNeeded(); Services.StayOffline = false; }

        static IEnumerator Boot() { yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup; while (UnityEngine.Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f, "The titles never ended."); yield return null; } }
        static IEnumerator Wait(float s) { float until = Time.time + s; while (Time.time < until) yield return null; }
        static Transform Named(string name) { var t = UnityEngine.Object.FindObjectsByType<PressButton>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == name); Assert.IsNotNull(t, "There is no " + name); return t.transform; }

        [UnityTest, Timeout(150000)]
        public IEnumerator TheTermsComeFirstAndEveryPageTurns()
        {
            PlayerProfile.Current.agreed = "0.0.1"; yield return Boot(); var p = LocalPlayer.Instance; var me = new Puppet(); p.Drive(me); var terms = UnityEngine.Object.FindAnyObjectByType<TermsPanel>(); yield return Wait(0.8f);
            Assert.IsTrue(terms.Open, "An update must bring the terms back."); Assert.IsTrue(p.Held, "Nobody moves before agreeing."); Vector3 stood = p.Body.HeadPosition; Assert.Less((Named("Button NEXT").position - p.eyes.transform.position).magnitude, 0.75f, "within arm's reach");
            for (int page = 0; page < TermsPanel.Count - 1; page++) { Assert.AreEqual(page, terms.Page); Keep("terms_" + page); yield return me.Press(Named("Button NEXT")); } yield return Wait(0.2f); Keep("terms_last");
            Assert.AreEqual(TermsPanel.Count - 1, terms.Page); Assert.AreNotEqual(TermsPanel.Stamp, PlayerProfile.Current.agreed, "Reading is not agreeing."); yield return me.Press(Named("Button NEXT")); yield return Wait(0.5f);
            Assert.AreEqual(TermsPanel.Stamp, PlayerProfile.Current.agreed); Assert.IsFalse(p.Held); Assert.IsFalse(terms.Open); Assert.Less((p.Body.HeadPosition - stood).magnitude, 0.3f); Assert.IsEmpty(errors, string.Join("\n", errors.Take(5)));

            yield return Boot(); yield return Wait(0.6f); Assert.IsFalse(LocalPlayer.Instance.Held, "Once is enough until the next update.");
        }

        [UnityTest, Timeout(170000)]
        public IEnumerator TheComputerTakesANameACodeAndAColour()
        {
            var profile = PlayerProfile.Current; profile.agreed = TermsPanel.Stamp; profile.name = "MONKEY1"; profile.furR = 40; profile.furG = 90; profile.furB = 200; yield return Boot(); var p = LocalPlayer.Instance; var me = new Puppet(); p.Drive(me); var pc = UnityEngine.Object.FindAnyObjectByType<TerminalView>();
            Vector3 face = pc.screen.forward; face.y = 0f; Vector3 stand = pc.transform.position + face.normalized * 0.62f; stand.y = 0.6f; p.Teleport(stand, Quaternion.LookRotation(-face).eulerAngles.y); yield return Wait(0.8f);
            foreach (char c in "BONGO7") yield return me.Press(Named("Key " + c)); Assert.AreEqual("BONGO7", pc.Terminal.Typed, "What was typed is what the keys say."); yield return me.Press(Named("Key DELETE")); Assert.AreEqual("BONGO", pc.Terminal.Typed); Assert.AreEqual("MONKEY1", profile.name, "Nothing changes before ENTER.");
            yield return me.Press(Named("Key ENTER")); Assert.AreEqual("BONGO", profile.name); me.Pitch = 16f; yield return Wait(0.3f); Keep("computer"); me.Pitch = 0f;

            var was = Services.Session; var fake = new FakeSession(); Services.Session = fake; yield return me.Press(Named("Key ROOM CODE")); foreach (char c in "APES5") yield return me.Press(Named("Key " + c)); Assert.AreEqual("APES5", pc.Terminal.CodeLine); yield return me.Press(Named("Key ENTER")); Services.Session = was;
            Assert.AreEqual("APES5", fake.Asked, "ENTER joins the room with that code.");

            for (int ch = 0; ch < 3; ch++)
            {
                var s = pc.Slider(ch); Transform k = s.transform; Vector3 n = k.forward, right = -k.right; float x = (s.Value / 255f - 0.5f) * s.length * k.lossyScale.x; Vector3 from = k.position + right * x; me.Reach(1, from + n * 0.08f, -n, k.up); yield return me.Arrive(1); me.Reach(1, from + n * 0.01f, -n, k.up, 0.8f); yield return me.Arrive(1); Assert.IsTrue(s.Held);
                foreach (float to in new[] { 1f, 0f, ch == 1 ? 1f : 0f }) { me.Reach(1, k.position + right * ((to - 0.5f) * s.length * k.lossyScale.x) + n * 0.01f, -n, k.up, 0.5f); yield return me.Arrive(1); Assert.AreEqual(Mathf.RoundToInt(to * 255f), ch == 0 ? profile.furR : ch == 1 ? profile.furG : profile.furB, 1f, "slider " + "RGB"[ch]); }
                me.Reach(1, k.position + n * 0.12f, -n, k.up); yield return me.Arrive(1); Assert.IsFalse(s.Held);
            }
            yield return Wait(0.5f); Assert.AreEqual((0, 255, 0), (profile.furR, profile.furG, profile.furB)); Assert.Greater(me.Buzzes, 20, "You can feel it."); Assert.IsEmpty(errors, string.Join("\n", errors.Take(5)));
        }

        [UnityTest, Timeout(170000)]
        public IEnumerator TheCameraIsPickedUpAndFilms()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Needs a graphics device."); string folder = Path.Combine(Application.temporaryCachePath, "gallery"); if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder); Environment.SetEnvironmentVariable("LARPILLA_GALLERY", folder);
            PlayerProfile.Current.agreed = TermsPanel.Stamp; yield return Boot(); var p = LocalPlayer.Instance; var me = new Puppet(); p.Drive(me); var pad = CameraPad.Instance; Vector3 home = pad.transform.position, face = pad.transform.forward; face.y = 0f; Vector3 stand = home + face.normalized * 0.62f; stand.y = 0.6f; p.Teleport(stand, Quaternion.LookRotation(-face).eulerAngles.y); yield return Wait(0.8f);
            Keep("camera"); Assert.IsNotNull(pad.Picture, "The screen shows nothing."); Assert.Greater(Brightness(pad.Picture), 12f, "The screen is black.");

            // take it by a handle, carry it, let go: it stays where it was left
            Vector3 handle = home + pad.transform.right * 0.25f; me.Grasp(0, handle + face.normalized * 0.30f, -face.normalized, Vector3.up); yield return me.Arrive(0); me.Grasp(0, handle + face.normalized * 0.10f, -face.normalized, Vector3.up); yield return me.Arrive(0); me.Grip(0, true); yield return Wait(0.15f); Vector3 grip = p.Body.Left.Position; bool seenGrab = p.Frame.LeftGrab; me.Grasp(0, handle + face.normalized * 0.10f + new Vector3(0f, 0.12f, 0f) + face.normalized * 0.10f, -face.normalized, Vector3.up, 1f); yield return me.Arrive(0);
            Vector3 carried = pad.transform.position; Assert.Greater((carried - home).magnitude, 0.10f, $"It did not come along. The hand closed at {pad.transform.InverseTransformPoint(grip):0.00} of the pad, holding something else: {Physics.Grabber.Holding(0)}, grab seen: {seenGrab}"); me.Grip(0, false); yield return Wait(0.1f); me.Reach(0, stand + new Vector3(0f, -0.2f, 0f) + p.Body.Yaw * new Vector3(-0.3f, 0f, 0.1f), p.Body.Yaw * Vector3.forward, Vector3.up); yield return Wait(0.4f);

            foreach (CameraView v in Enum.GetValues(typeof(CameraView))) { pad.View = v; yield return Wait(0.3f); Assert.Greater(Brightness(pad.Picture), 12f, v + " is black."); } pad.View = CameraView.Selfie;
            pad.Snap(); FileAssert.Exists(pad.Saved); var t = new Texture2D(2, 2); Assert.IsTrue(t.LoadImage(File.ReadAllBytes(pad.Saved))); Assert.AreEqual((1920, 1080), (t.width, t.height)); UnityEngine.Object.Destroy(t);
            pad.ToggleFilm(); Assert.IsTrue(pad.Recording); float rolled = Time.realtimeSinceStartup; yield return new WaitForSecondsRealtime(2.2f); rolled = Time.realtimeSinceStartup - rolled; pad.ToggleFilm(); FileAssert.Exists(pad.Saved); byte[] film = File.ReadAllBytes(pad.Saved); Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(film, 0, 4)); Assert.AreEqual(film.Length - 8, BitConverter.ToInt32(film, 4)); int frames = BitConverter.ToInt32(film, 48); Assert.AreEqual(rolled * Recorder.Rate, frames, 14f, "as long as it really took");
            pad.PutAway(); yield return Wait(1.2f); Assert.Less((pad.transform.position - home).magnitude, 0.03f, "It goes back to its shelf."); Assert.IsEmpty(errors, string.Join("\n", errors.Take(5)));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheMirrorShowsYouAndNotYourMenus()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Needs a graphics device."); PlayerProfile.Current.agreed = TermsPanel.Stamp; yield return Boot(); var p = LocalPlayer.Instance; p.Drive(new Puppet()); var m = UnityEngine.Object.FindAnyObjectByType<Mirror>(); Vector3 stand = m.transform.position + m.transform.forward * 1.3f; stand.y = 0.6f;
            p.Teleport(stand, Quaternion.LookRotation(-m.transform.forward).eulerAngles.y); yield return Wait(0.8f); var block = new MaterialPropertyBlock(); m.glass.GetPropertyBlock(block); var seen = (RenderTexture)block.GetTexture("_MainTex"); Assert.IsNotNull(seen); var with = Read(seen); Assert.Greater(with.Average(c => c.r + c.g + c.b) / 3f, 12f, "The mirror is black.");
            foreach (var r in p.avatar.GetComponentsInChildren<Renderer>()) r.enabled = false; yield return null; yield return null; var without = Read(seen); int changed = 0; for (int i = 0; i < with.Length; i++) if (Mathf.Abs(with[i].r - without[i].r) + Mathf.Abs(with[i].g - without[i].g) + Mathf.Abs(with[i].b - without[i].b) > 24) changed++; Assert.Greater(changed / (float)with.Length, 0.02f, "You are not in the mirror.");
            Assert.AreEqual(0, m.layers & (1 << Layers.Private)); foreach (string own in new[] { "Toast", "Wrist Menu", "Terms", "Comfort Ring" }) Assert.AreEqual(Layers.Private, p.GetComponentsInChildren<Transform>(true).First(x => x.name == own).gameObject.layer, own); Assert.IsEmpty(errors, string.Join("\n", errors.Take(5)));
        }

        /// <summary>A picture through the player's eyes, if somebody asked for pictures.</summary>
        static void Keep(string name)
        {
            string folder = Environment.GetEnvironmentVariable("LARPILLA_SHOTS"); if (string.IsNullOrEmpty(folder) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return; var cam = LocalPlayer.Instance.eyes; var rt = UiKit.Canvas("Shot", 1280, 720); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(90)); rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(t);
        }
        static Color32[] Read(RenderTexture p) { var flat = RenderTexture.GetTemporary(p.width / 2, p.height / 2, 0, p.graphicsFormat); Graphics.Blit(p, flat); RenderTexture.active = flat; var t = new Texture2D(flat.width, flat.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, flat.width, flat.height), 0, 0); RenderTexture.active = null; RenderTexture.ReleaseTemporary(flat); var c = t.GetPixels32(); UnityEngine.Object.Destroy(t); return c; }
        static float Brightness(RenderTexture p) => (float)(Read(p).Average(c => c.r + c.g + c.b) / 3.0);

        sealed class FakeSession : ISessionService
        {
            public string Asked = ""; public bool Available => true; public bool InRoom => false; public bool IsPrivate => false; public bool IsBusy => false; public bool IsHost => false; public string Code => ""; public string Status => "ONLINE"; public int PlayerCount => 1; public int MaxPlayers => 16; public int Ping => 0; public IReadOnlyList<string> Regions => Array.Empty<string>(); public int Region { get; set; }
            public event Action Changed { add { } remove { } } public void JoinPublic() => Asked = "PUBLIC"; public void JoinPrivate(string code) => Asked = code; public void Leave() { }
        }
    }
}
