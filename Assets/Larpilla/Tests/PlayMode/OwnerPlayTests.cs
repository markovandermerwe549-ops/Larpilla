using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Larpilla.Computer;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>
    /// The owner types the code, finds the board on the wall, and runs the place with it. The real code is known to nobody
    /// but the owner, so these tests put a lock of their own in its place while they run.
    /// </summary>
    public sealed class OwnerPlayTests
    {
        const string Code = "TESTCODE23456789"; readonly List<string> errors = new List<string>(); string kept; IRosterService roster; readonly Dictionary<string, object> before = new Dictionary<string, object>();
        void Hear(string text, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(text + "\n" + stack); }
        static FieldInfo Field(string name) => typeof(Passport).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);
        void Swap(string field, object to) { before[field] = Field(field).GetValue(null); Field(field).SetValue(null, to); }

        [SetUp] public void Begin()
        {
            Services.StayOffline = true; LogAssert.ignoreFailingMessages = true; errors.Clear(); Application.logMessageReceived += Hear; kept = JsonUtility.ToJson(PlayerProfile.Current); roster = Services.Roster; before.Clear(); PlayerProfile.Frozen = true; _ = Passport.Id;
            var salt = Encoding.ASCII.GetBytes("larpilla"); var trial = new Passport.Lock { Salt = salt, Rounds = 1000, Key = new byte[32] }; byte[] seed; using (var k = new System.Security.Cryptography.Rfc2898DeriveBytes(Code, salt, 1000, System.Security.Cryptography.HashAlgorithmName.SHA256)) seed = k.GetBytes(32); trial.Key = Ed25519.PublicKey(seed);
            Swap("ownerKey", trial.Key); Swap("crown", Array.Empty<byte>()); Swap("book", new DecreeBook(trial.Key)); Swap("lockText", Convert.ToBase64String(salt) + "\n1000\n" + Convert.ToBase64String(trial.Key));
        }
        [TearDown] public void End()
        {
            foreach (var f in before) Field(f.Key).SetValue(null, f.Value); Services.Roster = roster; Application.logMessageReceived -= Hear; JsonUtility.FromJsonOverwrite(kept, PlayerProfile.Current); PlayerProfile.Touch(); PlayerProfile.Frozen = false; Services.StayOffline = false;
        }

        static IEnumerator Boot() { yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup; while (UnityEngine.Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f, "The titles never ended."); yield return null; } }
        static IEnumerator Wait(float s) { float until = Time.time + s; while (Time.time < until) yield return null; }
        static PressButton Find(string name) => UnityEngine.Object.FindObjectsByType<PressButton>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == name);
        static Transform Named(string name) { var b = Find(name); Assert.IsNotNull(b, "There is no " + name); return b.transform; }
        /// <summary>The row of a list that shows this name.</summary>
        static Transform Row(OwnerWall wall, string name, bool act) { var text = wall.GetComponentsInChildren<LarpText>().First(t => t.Text == name); var row = text.GetComponentInParent<PressButton>().transform.parent; return row.GetComponentsInChildren<PressButton>().OrderBy(b => UiKit.At(b.transform.localPosition).x).ElementAt(act ? 1 : 0).transform; }
        static void Stand(Transform at, float height, float away = 0.62f) { Vector3 face = at.forward; face.y = 0f; Vector3 stand = at.position + face.normalized * away; stand.y = height; LocalPlayer.Instance.Teleport(stand, Quaternion.LookRotation(-face).eulerAngles.y); }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheOwnerRunsThePlaceFromTheWall()
        {
            var profile = PlayerProfile.Current; profile.agreed = TermsPanel.Stamp; profile.name = "MONKEY1"; profile.roles = Array.Empty<CustomRole>(); yield return Boot(); var p = LocalPlayer.Instance; var me = new Puppet(); p.Drive(me); var pc = UnityEngine.Object.FindAnyObjectByType<TerminalView>(); var wall = UnityEngine.Object.FindAnyObjectByType<OwnerWall>();
            Assert.IsNotNull(wall); yield return Wait(0.5f); Assert.AreEqual(0, wall.transform.childCount, "Nobody else may see anything there."); Assert.IsFalse(Passport.IsOwner);

            // at the computer: the owner's name asks for the code
            Stand(pc.screen, 0.6f, 0.82f); yield return Wait(0.6f); foreach (char c in "POPVR") yield return me.Press(Named("Key " + c)); yield return me.Press(Named("Key ENTER")); Assert.AreEqual(TerminalField.Owner, pc.Terminal.Field); Assert.AreEqual("MONKEY1", profile.name);
            foreach (char c in Code) yield return me.Press(Named("Key " + c)); Assert.AreEqual(new string('*', 15) + "9", pc.Terminal.NameLine); yield return me.Press(Named("Key ENTER")); for (float until = Time.realtimeSinceStartup + 20f; !Passport.IsOwner && Time.realtimeSinceStartup < until;) yield return null; yield return Wait(0.2f); Assert.IsTrue(Passport.IsOwner, pc.Terminal.HelpLine); Assert.AreEqual("POPVR", profile.name); StringAssert.Contains("BOSS", pc.Terminal.HelpLine);

            // the board has appeared, with everybody on it
            var crowd = new Crowd(); Services.Roster = crowd; Stand(wall.transform, 0.52f); yield return Wait(0.9f); Assert.AreEqual(OwnerWall.Page.Here, wall.Showing); yield return me.Press(Row(wall, "KIWI", false)); Assert.AreEqual(OwnerWall.Page.Person, wall.Showing); yield return Wait(0.3f);
            foreach (var (button, rank) in new[] { ("MOD", Rank.Moderator), ("ADMIN", Rank.Admin), ("CO-OWNER", Rank.CoOwner), ("BETA TESTER", Rank.Tester), ("NO ROLE", Rank.None) }) { yield return me.Press(Named("Button " + button)); yield return Wait(0.35f); Assert.AreEqual(rank, Passport.Book.Find("kiwi".PadRight(32, '0')).Rank, button); }
            yield return me.Press(Named("Button SILENCE")); Assert.AreEqual(5ul, crowd.Silenced);

            // a role of the owner's own: a name, a colour, and out it goes
            yield return me.Press(Named("Button NEW ROLE...")); yield return Wait(0.3f); foreach (string k in new[] { "B", "I", "G", "SPACE", "A", "P", "E", "S", "DELETE" }) yield return me.Press(wall.GetComponentsInChildren<PressButton>().First(b => b.name == "Key " + k).transform);
            var red = wall.GetComponentsInChildren<PressSlider>()[0]; Vector3 n = red.transform.forward, right = -red.transform.right; float x = (red.Value / 255f - 0.5f) * red.length * red.transform.lossyScale.x; me.Reach(1, red.transform.position + right * x + n * 0.08f, -n, Vector3.up); yield return me.Arrive(1); me.Reach(1, red.transform.position + right * x + n * 0.01f, -n, Vector3.up, 0.8f); yield return me.Arrive(1); me.Reach(1, red.transform.position - right * red.length * red.transform.lossyScale.x * 0.5f + n * 0.01f, -n, Vector3.up, 0.5f); yield return me.Arrive(1); Assert.LessOrEqual(red.Value, 2); me.Reach(1, red.transform.position + n * 0.12f, -n, Vector3.up); yield return me.Arrive(1);
            yield return me.Press(wall.GetComponentsInChildren<LarpText>().First(t => t.Text == "GIVE TO KIWI").GetComponentInParent<PressButton>().transform); yield return Wait(0.5f); Assert.AreEqual("BIG APE", profile.roles.Single().label); var d = Passport.Book.Find("kiwi".PadRight(32, '0')); Assert.AreEqual((Rank.Custom, "BIG APE"), (d.Rank, d.Label)); Assert.LessOrEqual(d.R, 2); Assert.AreEqual(OwnerWall.Page.Person, wall.Showing);

            // out, and in again
            yield return me.Press(Named("Button BAN")); yield return Wait(0.2f); Assert.AreEqual(OwnerWall.Page.Ban, wall.Showing); Assert.IsFalse(Passport.Book.Find("kiwi".PadRight(32, '0')).Banned(0), "Asking first is not banning."); yield return me.Press(Named("Button FOREVER")); yield return Wait(0.4f); Assert.AreEqual(Decree.Forever, Passport.Book.Find("kiwi".PadRight(32, '0')).BannedUntil);
            yield return me.Press(Named("Button LIST")); yield return Wait(0.5f); Assert.AreEqual("BANNED FOREVER", wall.GetComponentsInChildren<LarpText>().First(t => t.Text.StartsWith("BANNED")).Text); yield return me.Press(Row(wall, "KIWI", true)); yield return Wait(0.6f); d = Passport.Book.Find("kiwi".PadRight(32, '0')); Assert.AreEqual((Rank.None, 0u), (d.Rank, d.BannedUntil)); Assert.IsEmpty(errors, string.Join("\n", errors.Take(5)));
        }

        sealed class Crowd : IRosterService
        {
            public ulong Silenced;
            public IReadOnlyList<RosterEntry> Players => new[] { One(1, "POPVR", true), One(5, "KIWI", false), One(6, "BOBO", false) }; static RosterEntry One(ulong id, string name, bool me) => new RosterEntry { Id = id, Name = name, AccountId = name, Key = name.ToLowerInvariant().PadRight(32, '0'), Fur = Color.cyan, IsLocal = me, MayRemove = !me, MaySilence = !me };
            public event Action Changed { add { } remove { } } public void SetMuted(string a, bool m) { } public void SetBlocked(string a, bool b) { } public void Report(string a, ReportReason r) { } public void Remove(ulong id) { } public void Silence(ulong id) => Silenced = id;
        }
    }
}
