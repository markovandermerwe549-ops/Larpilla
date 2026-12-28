using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Arena;
using Larpilla.Cosmetics;
using Larpilla.Economy;
using Larpilla.GameModes;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Goes to the plaza by the board, uses what is there, and leaves through its gates.</summary>
    public sealed class PlazaPlayTests
    {
        [TearDown] public void Restore() { Closet.TakeEverythingOff(); new FishingPlayTests().Restore(); }
        static LocalPlayer P => LocalPlayer.Instance;

        static IEnumerator Arrive(byte place, string how) { float start = Time.realtimeSinceStartup; while (Travel.Here != place) { Assert.Less(Time.realtimeSinceStartup - start, 60f, how + " did not lead to " + Places.Maps[place] + " but to " + Places.Maps[Travel.Here]); yield return null; } yield return new WaitForSeconds(0.6f); }
        /// <summary>Two buttons in the same spot: whoever wants one gets the other.</summary>
        static void Apart(Transform root, string what)
        {
            var all = root.GetComponentsInChildren<PressButton>().Select(b => (b.name, at: root.InverseTransformPoint(b.transform.position), b.size)).ToArray(); Assert.Greater(all.Length, 1, what);
            for (int i = 0; i < all.Length; i++) for (int j = 0; j < i; j++) { var (a, b) = (all[i], all[j]); bool over = Mathf.Abs(a.at.x - b.at.x) < (a.size.x + b.size.x) * 0.5f - 0.001f && Mathf.Abs(a.at.y - b.at.y) < (a.size.y + b.size.y) * 0.5f - 0.001f && Mathf.Abs(a.at.z - b.at.z) < 0.05f; Assert.IsFalse(over, $"{what}: {a.name} lies on {b.name}"); }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator EveryWayInAndOutWorks()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); var home = Object.FindObjectsByType<GridBoard>(FindObjectsSortMode.None).First(b => !b.leave); Apart(home.transform, "the board at home"); yield return ShopPlayTests.Go(me, home.transform, new Vector3(0f, 0f, 0.62f), 0.85f); FishingPlayTests.Shoot("where_to", home.transform.TransformPoint(new Vector3(0.2f, 0.05f, 1.9f)), home.transform.position, 60f); yield return ShopPlayTests.Push(me, home.PlazaButton); me.Rest(0); me.Rest(1); yield return Arrive(Places.Plaza, "PLAZA on the board"); Assert.AreEqual("Plaza", MapAtmosphere.CurrentMap);

            // a door gives way
            var door = Object.FindObjectsByType<SwingDoor>(FindObjectsSortMode.None).First(); Transform leaf = door.transform.GetChild(0); yield return new WaitForSeconds(0.3f); Assert.Less(Quaternion.Angle(leaf.localRotation, Quaternion.identity), 12f, "shut"); Vector3 step = door.transform.position + door.transform.forward * 0.35f + (door.right ? 1f : -1f) * 0.6f * door.transform.right; P.Teleport(step + Vector3.up * 0.75f, 0f); yield return new WaitForSeconds(1.2f); Assert.Greater(Quaternion.Angle(leaf.localRotation, Quaternion.identity), 35f, "it gives way");

            // both gates in the Hall
            foreach (byte place in new[] { Places.Lake, Places.Grid })
            {
                var gate = Object.FindObjectsByType<ModeGate>(FindObjectsSortMode.None).First(g => g.place == place); Vector3 front = gate.transform.position + gate.transform.forward * 2.8f + Vector3.up * 0.75f; float yaw = Quaternion.LookRotation(-gate.transform.forward).eulerAngles.y; P.Teleport(front, yaw); yield return new WaitForSeconds(0.8f); FishingPlayTests.Shoot("gate_" + place, front + gate.transform.forward * 2.2f + Vector3.up * 0.8f, gate.transform.position + Vector3.up * 1.7f, 70f); Assert.AreEqual(Places.Plaza, Travel.Here);
                P.Teleport(gate.transform.position + gate.transform.forward * 0.1f + Vector3.up * 0.75f, yaw); yield return null; yield return Arrive(place, "the gate"); if (place == Places.Grid) { float start = Time.realtimeSinceStartup; while (!GridView.Local.InGrid) { Assert.Less(Time.realtimeSinceStartup - start, 20f); yield return null; } } Travel.To(Places.Plaza); yield return Arrive(Places.Plaza, "asking for the plaza");
            }
            var portal = Object.FindObjectsByType<Portal>(FindObjectsSortMode.None).First(p => p.gameObject.scene.name == "Plaza"); P.Teleport(portal.transform.position + portal.transform.forward * 3f + Vector3.up * 0.75f, 0f); yield return new WaitForSeconds(0.5f); P.Teleport(portal.transform.position + Vector3.up * 0.75f, 0f); yield return null; yield return Arrive(Places.Home, "the south gate");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ShopsNewsAndMenu()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); var c = Savings.Career; for (int i = 0; i < 12; i++) c.Bank.Pay(2500, Why.Level, "TEST", "test:" + i); Assert.Greater(c.Bank.Balance, 25000); yield return FishingPlayTests.To(Places.Plaza);
            var news = Object.FindAnyObjectByType<NewsBoard>(); yield return ShopPlayTests.Go(me, news.transform, new Vector3(0.32f, 0f, 0.62f), 0.80f); yield return ShopPlayTests.Push(me, news.Next); Assert.AreEqual(1, news.Page); yield return ShopPlayTests.Push(me, news.Next); Assert.AreEqual(2, news.Page);

            // every shop sells its own things, from a stand and from the wall
            var stands = Object.FindObjectsByType<ShopStand>(FindObjectsSortMode.None).Where(s => s.gameObject.scene.name == "Plaza").ToArray(); Assert.AreEqual(28, stands.Length); Assert.IsTrue(stands.All(s => s.shelf.Contains(s.Item.Slot.ToString().ToUpperInvariant()))); Assert.GreaterOrEqual(stands.Select(s => s.Item.Slot).Distinct().Count(), 11);
            var stand = stands.First(s => s.Item.ForSale && !c.Owns(s.Item.Id)); var item = stand.Item; Transform card = stand.TryButton.Root.transform.parent; yield return ShopPlayTests.Go(me, card, new Vector3(0f, 0f, 0.42f), 0.75f); FishingPlayTests.Shoot("stand", stand.transform.position + stand.transform.forward * 1.5f + Vector3.up * 0.75f, stand.transform.position + Vector3.up * 0.25f, 55f); yield return ShopPlayTests.Push(me, stand.WearButton); Assert.IsFalse(c.Owns(item.Id), "asks first"); yield return ShopPlayTests.Push(me, stand.WearButton); Assert.IsTrue(c.Owns(item.Id)); Assert.IsTrue(Closet.Mine.IsWearing(item.Id));
            foreach (var b in Object.FindObjectsByType<CostumeBoard>(FindObjectsSortMode.None)) Apart(b.transform, "the costume wall"); foreach (var s in stands.Take(4)) Apart(s.transform, "a stand");

            // the menu on the wrist: nothing on top of anything else, and it leads here too
            Travel.To(Places.Home); yield return Arrive(Places.Home, "GO HOME"); var menu = Object.FindAnyObjectByType<WristMenu>(); menu.Toggle(); yield return new WaitForSeconds(0.6f); Apart(menu.transform, "the wrist menu"); FishingPlayTests.Shoot("wrist", default, default, 80f, true); menu.GetComponentsInChildren<PressButton>().First(b => b.name == "Button PLAZA").Press(); yield return Arrive(Places.Plaza, "PLAZA in the menu");
        }

        /// <summary>Everybody in a shop window is dressed, stands on the podium, and has gone to sleep when nobody is near.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator TheWindowsAreDressed()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); yield return FishingPlayTests.To(Places.Plaza); var all = Object.FindObjectsByType<Mannequin>(FindObjectsSortMode.None); Assert.AreEqual(8, all.Length); Assert.AreEqual(8, all.Select(m => m.costume).Distinct().Count());
            foreach (var m in all) { int worn = Mannequin.Outfit(m.costume).Count(id => id != 0); Assert.GreaterOrEqual(worn, 3, m.costume); }
            var one = all[0]; P.Teleport(one.transform.position + one.transform.forward * 2.4f + Vector3.up * 0.4f, 0f); yield return new WaitForSeconds(1f); Assert.IsTrue(one.ape.bodies.Any(b => b.enabled)); Vector3 head = one.ape.Bone(Characters.ApeBone.Head).position; Assert.Less(new Vector2(head.x - one.transform.position.x, head.z - one.transform.position.z).magnitude, 0.2f); Assert.AreEqual(0.5f, head.y - one.transform.position.y, 0.2f); int i = 0; foreach (var m in all) { Vector3 f = m.transform.position + Vector3.up * 0.55f; P.Teleport(f + m.transform.forward * 2.2f, 0f); yield return new WaitForSeconds(0.5f); FishingPlayTests.Shoot("window_" + i++, f + m.transform.forward * 2.1f + Vector3.up * 0.25f, f, 52f); }
            P.Teleport(one.transform.position + one.transform.forward * 40f + Vector3.up, 0f); P.Body.GravityScale = 0f; yield return new WaitForSeconds(1f); P.Body.GravityScale = 1f; Assert.IsFalse(one.ape.bodies.Any(b => b.enabled), "not drawn from afar");
        }

        /// <summary>What you have caught swims in the Hall: lake fish in one tank, sea fish in the other, and a new one moves in at once.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator CaughtFishMoveIntoTheTanks()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); var c = Savings.Career; yield return FishingPlayTests.To(Places.Plaza); var tanks = Object.FindObjectsByType<Fishing.Aquarium>(FindObjectsSortMode.None); Assert.AreEqual(2, tanks.Length); var lake = tanks.First(t => !t.sea); var sea = tanks.First(t => t.sea);
            var book = Fishing.FishBook.Shipped.All.Where(s => !s.IsJunk).ToArray(); int lakes = book.Count(s => !Fishing.Aquarium.FromSea(s)), seas = book.Length - lakes; Assert.Greater(lakes, 40); Assert.Greater(seas, 15); Debug.Log($"FISH {lakes} kinds belong in the lake tank and {seas} in the sea tank");
            P.Teleport(lake.transform.position + lake.transform.forward * 1.9f, Quaternion.LookRotation(-lake.transform.forward).eulerAngles.y); yield return new WaitForSeconds(1.2f); Assert.AreEqual(0, lake.Shown, "nothing caught yet"); int n = 0; foreach (var s in book) c.Caught(s.id, s.rarity, 1, s.LeastGrams + 1, 0, false, false, s.IsJunk, "tank" + n++); c.Cheers.Clear();
            yield return new WaitForSeconds(1.5f); Assert.AreEqual(lakes, lake.Residents); Assert.AreEqual(34, lake.Shown); yield return new WaitForSeconds(2.5f); FishingPlayTests.Shoot("tank_lake", lake.transform.position + lake.transform.forward * 2.9f, lake.transform.position, 74f); Transform w = lake.transform.Find("Water"); foreach (Transform f in w) if (f.gameObject.activeSelf) { Vector3 q = f.localPosition; Assert.Less(Mathf.Abs(q.x), lake.size.x * 0.5f); Assert.Less(Mathf.Abs(q.y), lake.size.y * 0.5f); Assert.That(q.z, Is.InRange(0f, lake.size.z)); }
            P.Teleport(sea.transform.position + sea.transform.forward * 1.9f, Quaternion.LookRotation(-sea.transform.forward).eulerAngles.y); yield return new WaitForSeconds(2f); Assert.AreEqual(seas, sea.Residents); FishingPlayTests.Shoot("tank_sea", sea.transform.position + sea.transform.forward * 2.9f, sea.transform.position, 74f); Assert.IsFalse(w.gameObject.activeSelf && (P.Body.HeadPosition - lake.transform.position).magnitude > 20f, "the other tank sleeps");
        }
    }
}
