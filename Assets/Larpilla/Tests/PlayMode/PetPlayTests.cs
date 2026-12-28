using System.Collections;
using System.Linq;
using Larpilla.Characters;
using Larpilla.Economy;
using Larpilla.Fishing;
using Larpilla.Pets;
using Larpilla.Player;
using Larpilla.Room;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>A pet in the running game: it follows, rides, is stroked, picked up, thrown, fed, dressed and named. And every one of the 56 is looked at.</summary>
    public sealed class PetPlayTests
    {
        static LocalPlayer P => LocalPlayer.Instance; static PetKeeper K => PetKeeper.One; [TearDown] public void Restore() { if (P != null && P.Body != null) P.Body.GravityScale = 1f; new FishingPlayTests().Restore(); }
        static void Shoot(string name, float back = 1.1f, float up = 0.35f, float side = 0.45f, float fov = 46f) { Vector3 at = K.Brain.At + Vector3.up * 0.14f, f = Quaternion.Euler(0f, K.Brain.Yaw, 0f) * Vector3.forward, r = Quaternion.Euler(0f, K.Brain.Yaw, 0f) * Vector3.right; FishingPlayTests.Shoot("pet_" + name, at + f * back + r * side + Vector3.up * up, at, fov); }
        static IEnumerator Until(System.Func<bool> so, float most) { float end = Time.time + most; while (!so() && Time.time < end) yield return null; }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheFrogComesAlongAndLikesUs()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); Savings.Career.TakePet(1); yield return Until(() => K != null && K.Here, 5f); Assert.IsTrue(K.Here, "everybody has a frog"); yield return Until(() => K.Brain.Mood != PetMood.Ride && K.Brain.Mood != PetMood.Leap, 6f); Assert.AreNotEqual(PetMood.Ride, K.Brain.Mood, "it hops down when we rest"); yield return new WaitForSeconds(1.5f); Vector3 head = P.Body.HeadPosition, way = K.Brain.At - head; way.y = 0f; Assert.Less(way.magnitude, 2f); Assert.Greater(Vector3.Dot(way.normalized, P.Body.Yaw * Vector3.forward), 0f, "where we can see it"); Shoot("sit");
            // stroke it
            long before = Savings.Career[Stat.PetsStroked]; int hearts = Savings.Career.PetOf(1).hearts; Quaternion flat = Quaternion.LookRotation(P.Body.Yaw * Vector3.forward); float until = Time.time + 3f; bool shot = false; while (Time.time < until) { me.Put(1, K.Body.Head.position + Vector3.up * 0.07f + P.Body.Yaw * Vector3.right * (Mathf.Sin(Time.time * 7f) * 0.05f), flat); if (!shot && until - Time.time < 1.2f) { shot = true; Assert.AreEqual(PetMood.Happy, K.Brain.Mood); Shoot("happy", 0.9f); } yield return null; } me.Rest(1); Assert.Greater(Savings.Career[Stat.PetsStroked], before); Assert.Greater(Savings.Career.PetOf(1).hearts, hearts); Assert.Greater(me.Buzzes, 3);
            // clap for a trick, and a gong makes it jump
            yield return Until(() => K.Brain.Mood != PetMood.Happy && K.Brain.Mood != PetMood.Ride && K.Brain.Mood != PetMood.Leap && K.Brain.Standing, 6f); Vector3 mid = P.Body.HeadPosition + P.Body.Yaw * new Vector3(0f, -0.15f, 0.35f), out_ = P.Body.Yaw * Vector3.right; for (float d = 0.30f; d > 0.03f; d -= Mathf.Max(0.02f, Time.deltaTime * 2f)) { me.Put(0, mid - out_ * d, flat); me.Put(1, mid + out_ * d, flat); yield return null; } me.Put(0, mid - out_ * 0.03f, flat); me.Put(1, mid + out_ * 0.03f, flat); yield return null; yield return null; yield return null; Assert.AreEqual(PetMood.Trick, K.Brain.Mood, "clap, and it shows something"); Assert.AreEqual(1, Savings.Career[Stat.PetTricks]); Shoot("trick"); me.Rest(0); me.Rest(1); yield return Until(() => K.Brain.Standing && K.Brain.Mood != PetMood.Trick, 12f); Larpilla.Audio.Sfx.Play("gong", K.Brain.At + Vector3.right * 2f, 1f); yield return null; Assert.AreEqual(PetMood.Startled, K.Brain.Mood);
            // pick it up, hold it, throw it
            yield return Until(() => K.Brain.Mood != PetMood.Ride && K.Brain.Mood != PetMood.Leap && K.Brain.Standing, 5f); Vector3 at = K.Brain.At + Vector3.up * 0.10f; me.Put(1, at, flat); yield return null; me.Grip(1, true); yield return null; yield return null; Assert.AreEqual(PetMood.Held, K.Brain.Mood); for (float k = 0f; k < 1f; k += Time.deltaTime * 2f) { me.Put(1, Vector3.Lerp(at, P.Body.HeadPosition + P.Body.Yaw * new Vector3(0.12f, -0.12f, 0.42f), k), flat); yield return null; } yield return new WaitForSeconds(0.4f); Shoot("held", 0.7f, 0.1f); Vector3 from = P.Body.Right.Target, fly = P.Body.Yaw * new Vector3(0f, 1.6f, 2.6f); float t0 = Time.time; while (Time.time - t0 < 0.12f) { me.Put(1, from + fly * (Time.time - t0), flat); yield return null; } me.Grip(1, false); yield return null; me.Put(1, from + fly * (Time.time - t0), flat); yield return null; yield return null; Assert.AreNotEqual(PetMood.Held, K.Brain.Mood); Vector3 thrown = K.Brain.At; yield return new WaitForSeconds(0.35f); Assert.Greater((K.Brain.At - thrown).magnitude, 0.20f, "it flies"); me.Rest(1); yield return Until(() => K.Brain.Standing, 4f); Assert.IsTrue(K.Brain.Standing, "and lands on its feet");
            // up in the air it holds on to our back
            P.Body.GravityScale = 0f; P.Teleport(P.Body.HeadPosition + Vector3.up * 0.9f, 0f); yield return new WaitForSeconds(0.4f); P.Body.Velocity = Vector3.up * 0.4f; yield return new WaitForSeconds(1.5f); Assert.IsTrue(K.Brain.Mood == PetMood.Ride || K.Brain.Mood == PetMood.Leap, "on our back, not " + K.Brain.Mood); Vector3 b = P.Body.HeadPosition; FishingPlayTests.Shoot("pet_ride", b + P.Body.Yaw * new Vector3(0.6f, 0.15f, -1.2f), b + Vector3.down * 0.15f, 46f); P.Body.GravityScale = 1f;
            Savings.Career.TakePet(0); yield return null; yield return null; Assert.IsFalse(K.Here, "stays at home");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ThePetBoardSellsDressesAndNames()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); yield return FishingPlayTests.To(Places.Plaza); var b = Object.FindAnyObjectByType<PetBoard>(); Assert.IsNotNull(b); P.Teleport(b.transform.TransformPoint(new Vector3(-0.63f, -0.25f, 0.55f)), Quaternion.LookRotation(-b.transform.forward).eulerAngles.y); yield return new WaitForSeconds(0.8f); var c = Savings.Career; c.TakePet(1); b.Open(2); yield return null; Assert.AreEqual("cat", b.Kind.Key);
            yield return me.Press(b.Main.Root.transform); Assert.IsFalse(c.HasPet(2), "not without money"); for (int i = 0; i < 5; i++) c.Bank.Pay(400, Why.Achievement, "TEST", "pettest" + i); yield return new WaitForSeconds(1.1f); yield return me.Press(b.Main.Root.transform); Assert.IsFalse(c.HasPet(2), "asks first"); yield return me.Press(b.Main.Root.transform); Assert.IsTrue(c.HasPet(2)); Assert.AreEqual(2, c.PetOn); yield return Until(() => K.Here && K.Brain.Kind.Id == 2, 3f); Assert.AreEqual(2, K.Brain.Kind.Id, "and here it is");
            yield return me.Press(b.Coats[1].Root.transform); Assert.AreEqual(0, c.PetOf(2).coat, "coats are for friends"); var r = c.PetOf(2); int n = System.Array.FindIndex(c.Save.pets, x => x.id == 2); c.Save.pets[n].hearts = 1300; yield return new WaitForSeconds(4.2f); yield return me.Press(b.Coats[3].Root.transform); Assert.AreEqual(3, c.PetOf(2).coat); yield return me.Press(b.HatNext.Root.transform); ushort hat = c.PetOf(2).hat; Assert.AreNotEqual(0, hat, "a free hat fits a cat"); yield return me.Press(b.Call.Root.transform); foreach (char ch in "MIEZE") yield return me.Press(b.Keys[ch].transform); yield return me.Press(b.Keys['!'].transform); Assert.AreEqual("MIEZE", c.PetOf(2).name); yield return new WaitForSeconds(0.5f); FishingPlayTests.Shoot("pet_board", b.transform.TransformPoint(new Vector3(0f, 0.05f, 1.9f)), b.transform.position, 56f); Assert.AreEqual("MIEZE", PetKeeper.Look.Name); Assert.AreEqual(hat, PetKeeper.Look.Hat);
            var pen = Object.FindAnyObjectByType<PetPen>(); Assert.AreEqual(4, pen.Awake); P.Teleport(pen.transform.position + new Vector3(0f, 0.55f, -1.9f), 0f); yield return new WaitForSeconds(3f); FishingPlayTests.Shoot("pet_pen", pen.transform.position + new Vector3(0.5f, 1.1f, -1.9f), pen.transform.position + Vector3.up * 0.12f, 56f);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator APetEatsAFishFromTheBox()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); yield return FishingPlayTests.To(Places.Lake); var c = Savings.Career; c.TakePet(1); foreach (var old in (CoolFish[])c.Save.cooler.Clone()) c.TakeOut(old.key, out _); Assert.IsTrue(c.Keep(new CoolFish { id = 1, grams = 300, key = "feed" + Time.frameCount }, 99)); var market = Object.FindAnyObjectByType<FishMarket>(); Transform m = market.transform; P.Teleport(m.TransformPoint(Larpilla.UI.UiKit.At(new Vector3(-0.72f, 0.56f, 1.0f))), Quaternion.LookRotation(-m.forward).eulerAngles.y); yield return new WaitForSeconds(1.2f);
            yield return me.Press(market.TakeButton.Root.transform); yield return Until(() => FishProp.All.Any(f => f != null && f.Ours), 5f); var fish = FishProp.All.First(f => f != null && f.Ours); Assert.AreEqual(0, c.Save.cooler.Length, "out of the box"); yield return Until(() => K.Here && K.Brain.Standing && K.Brain.Mood != PetMood.Ride && K.Brain.Mood != PetMood.Leap, 10f); Assert.IsTrue(K.Brain.Mood != PetMood.Ride, "the frog is down here with us");
            int h = 1; Quaternion turn = Quaternion.LookRotation(-m.forward); float end = Time.time + 6f; while (!fish.Thing.HeldHere && Time.time < end) { me.Grip(h, false); me.Put(h, fish.transform.position + Vector3.up * 0.02f, turn); yield return null; yield return null; me.Grip(h, true); yield return null; yield return null; yield return null; } Assert.IsTrue(fish.Thing.HeldHere, "in the hand"); long fed = c[Stat.PetsFed]; int hearts = c.PetOf(1).hearts; end = Time.time + 8f; bool shot = false;
            while (c[Stat.PetsFed] == fed && Time.time < end) { Vector3 want = K.Body.Head.position + (P.Body.Right.Target - fish.transform.position); me.Put(h, Vector3.MoveTowards(P.Body.Right.Target, want, Time.deltaTime * 1.5f), turn); if (!shot && (fish.transform.position - K.Body.Head.position).magnitude < 0.30f) { shot = true; Shoot("feed", 0.9f); } yield return null; }
            Assert.AreEqual(fed + 1, c[Stat.PetsFed], "eaten"); Assert.AreEqual(PetMood.Eat, K.Brain.Mood); Assert.Greater(c.PetOf(1).hearts, hearts + 3); me.Grip(h, false); yield return new WaitForSeconds(1f); Assert.IsFalse(FishProp.All.Any(f => f != null && f.Ours), "and gone"); Assert.AreEqual(0, c.Save.cooler.Length, "it does not come back"); Assert.AreEqual(0, c.Save.loose.Length); Assert.IsFalse(Larpilla.Physics.Grabber.Holding(1));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AllFiftySixAreWhole()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); var show = new GameObject("Row"); int whole = 0; for (int coat = 0; coat < 4; coat++) for (int i = 0; i < PetKinds.All.Length; i++) { var g = new GameObject("Pet"); g.transform.SetParent(show.transform, false); var body = g.AddComponent<PetBody>(); body.Dress(PetKinds.All[i], coat, new Color(0.9f, 0.3f, 0.5f)); body.Wear(coat == 1 ? (ushort)219 : coat == 2 ? (ushort)4 : (ushort)0); Assert.IsNotNull(body.Skin); Assert.IsNotNull(body.Skin.sharedMaterial); Assert.Greater(((SkinnedMeshRenderer)body.Skin).sharedMesh.vertexCount, 300); whole++; }
            Vector3 stage = P.Body.HeadPosition + P.Body.Yaw * new Vector3(0f, -0.45f, 2.4f); float t0 = Time.time; var all = show.GetComponentsInChildren<PetBody>(); void Place(float t) { for (int i = 0; i < all.Length; i++) all[i].Pose(Time.deltaTime, stage + P.Body.Yaw * new Vector3((i % 14 - 6.5f) * 0.42f, 0f, -(i / 14) * 0.46f + 0.7f), 180f + P.Body.Yaw.eulerAngles.y + 14f, Vector3.zero, true, i / 14 == 3 ? PetMood.Trick : PetMood.Sit, t % 2.2f, 1, P.eyes.transform.position); } while (Time.time - t0 < 1.4f) { Place(Time.time - t0); yield return null; }
            Assert.AreEqual(56, whole); foreach (var b in all) { var box = b.Skin.bounds; Assert.Greater(box.size.y, 0.1f); } FishingPlayTests.Shoot("pet_all", stage + P.Body.Yaw * new Vector3(0f, 1.5f, -3.4f), stage + Vector3.up * 0.1f, 62f); Object.Destroy(show);
        }
    }
}
