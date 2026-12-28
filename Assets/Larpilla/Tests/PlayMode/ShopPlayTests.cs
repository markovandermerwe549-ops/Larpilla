using System.Collections;
using System.Linq;
using Larpilla.Economy;
using Larpilla.Fishing;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Everything in the village that has a button, pressed with a finger the way a player would.</summary>
    public sealed class ShopPlayTests
    {
        [TearDown] public void Restore() => new FishingPlayTests().Restore();
        static LocalPlayer P => LocalPlayer.Instance; /// <summary>What the ledger says was paid for something.</summary>
        static int Spent(string what) => -Savings.Career.Bank.History.Where(e => e.what == what).Sum(e => e.amount);

        internal static IEnumerator Go(Puppet me, Transform to, Vector3 reader, float height = 0.62f) { me.Rest(0); me.Rest(1); Vector3 way = to.forward; way.y = 0f; way.Normalize(); Vector3 at = to.position + way * reader.z + Vector3.Cross(way, Vector3.up) * reader.x; if (UnityEngine.Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var floor, 4f, Layers.Solid, QueryTriggerInteraction.Ignore)) at.y = floor.point.y + height; P.Teleport(at, Quaternion.LookRotation(-way).eulerAngles.y); yield return new WaitForSeconds(0.5f); me.Put(1, P.Body.Right.Position, P.Body.Yaw); yield return new WaitForSeconds(0.2f); }
        internal static IEnumerator Push(Puppet me, UiKit.Button b)
        {
            Transform t = b.Root.transform; int seen = 0; void Count() => seen++; b.Press.Pressed += Count; float far = (t.position - P.Body.HeadPosition).magnitude; Assert.Less(far, 1.15f, $"'{b.Label.Text}' is out of reach: {far:0.00} m from the head"); Vector3 up = Mathf.Abs(t.forward.y) > 0.7f ? P.Body.Yaw * Vector3.forward : t.up; me.Reach(1, t.position + t.forward * 0.20f + Vector3.up * 0.06f, -t.forward, up, 2.2f); yield return new WaitForSeconds(0.32f); me.Reach(1, t.position + t.forward * 0.07f, -t.forward, up, 2f); yield return new WaitForSeconds(0.20f); me.Reach(1, t.position - t.forward * 0.03f, -t.forward, up, 0.8f); yield return new WaitForSeconds(0.22f); if (seen == 0) { Vector3 q = t.InverseTransformPoint(P.Fingertip(false)); Debug.Log($"PUSH '{b.Label.Text}' missed: finger at {q * 1000f} mm from it, head {t.InverseTransformPoint(P.Body.HeadPosition)}, hand {t.InverseTransformPoint(P.Body.Right.Position)} touching {P.Body.Right.Touching}, button {b.Press.size}"); FishingPlayTests.Shoot("missed", P.Body.HeadPosition + P.Body.Yaw * new Vector3(-0.9f, 0.4f, 0.1f), t.position, 60f); FishingPlayTests.Shoot("missed_eyes", default, default, 85f, true); } me.Reach(1, t.position + t.forward * 0.09f, -t.forward, up, 2f); yield return new WaitForSeconds(0.20f); b.Press.Pressed -= Count; Assert.AreEqual(1, seen, $"'{b.Label.Text}' was pressed {seen} times");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator BuyingUsingReadingAndClaiming()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); yield return FishingPlayTests.To(Places.Lake); var c = Savings.Career;

            // a rod: too expensive, then bought after asking twice, then in use
            var rack = Object.FindAnyObjectByType<RodRack>(); var second = rack.Rods[1]; yield return Go(me, second.b.Root.transform.parent, new Vector3(0.10f, 0f, 0.55f), 0.80f); yield return Push(me, second.b); Assert.IsFalse(c.OwnsGear(second.g.Id), "level too low"); c.Learn(5000); c.Bank.Pay(2000, Why.Gift, "TEST"); while (c.Cheers.Count > 0) c.Cheers.Dequeue(); yield return new WaitForSeconds(0.5f);
            long had = c.Bank.Balance; FishingPlayTests.Shoot("rack", default, default, 80f, true); yield return Push(me, second.b); Assert.AreEqual(had, c.Bank.Balance, "asks first"); yield return Push(me, second.b); Assert.IsTrue(c.OwnsGear(second.g.Id)); Assert.AreEqual(second.g.Price, Spent(second.g.Name)); Assert.AreEqual(second.g, Savings.Using(GearKind.Rod)); yield return Push(me, second.b); Assert.AreEqual(second.g.Price, Spent(second.g.Name), "never pays twice"); yield return Push(me, rack.Rods[0].b); Assert.AreEqual(Gear.FirstRod, Savings.Using(GearKind.Rod).Id);

            // bait and a reel at the counter
            var counter = Object.FindAnyObjectByType<TackleCounter>(); yield return Go(me, counter.transform, new Vector3(0.2f, 0f, 0.52f), 0.90f); FishingPlayTests.Shoot("counter", default, default, 80f, true); yield return Push(me, counter.Next); Assert.AreEqual("WORM", counter.Shown.Name); yield return Push(me, counter.BuyButton); yield return Push(me, counter.BuyButton); Assert.AreEqual(10, c.Save.bait[1]); Assert.AreEqual(20, Spent("10 X WORM")); Assert.AreEqual(1, c.Save.baitOn);
            yield return Push(me, counter.Tabs[1]); Assert.AreEqual(GearKind.Reel, counter.Shown.Kind); yield return Push(me, counter.Next); yield return Push(me, counter.BuyButton); yield return Push(me, counter.BuyButton); Assert.AreEqual("BRASS REEL", Savings.Using(GearKind.Reel).Name); foreach (int i in new[] { 2, 3 }) { yield return Push(me, counter.Tabs[i]); FishingPlayTests.Shoot("counter" + i, default, default, 80f, true); }

            // the fish book
            c.Caught(1, 0, 1, 300, 12, false, false, true, "shop1"); var book = Object.FindAnyObjectByType<Larpopedia>(); yield return Go(me, book.transform, new Vector3(-0.85f, 0f, 0.62f), 0.95f); yield return Push(me, book.Rows[1]); Assert.AreEqual(2, book.Open.id); FishingPlayTests.Shoot("pedia", default, default, 92f, true); yield return Push(me, book.Rows[0]); Assert.AreEqual(1, book.Open.id); int all = book.Listed; yield return Go(me, book.transform, new Vector3(0.1f, 0f, 0.62f), 0.95f); yield return Push(me, book.Tabs[4]); Assert.Less(book.Listed, all); FishingPlayTests.Shoot("pedia2", default, default, 92f, true);

            // quests
            var q = c.Daily[1]; c.Count(q.Stat, q.Goal); var board = Object.FindAnyObjectByType<QuestBoard>(); yield return Go(me, board.transform, new Vector3(0.75f, 0f, 0.62f), 0.90f); had = c.Bank.Balance; FishingPlayTests.Shoot("quests", default, default, 88f, true); yield return Push(me, board.Claim(1)); Assert.GreaterOrEqual(c.Bank.Balance - had, q.Bux); Assert.IsTrue(c.IsClaimed(q)); had = c.Bank.Balance; yield return Push(me, board.Claim(1)); Assert.AreEqual(had, c.Bank.Balance); yield return Go(me, board.transform, new Vector3(0.45f, 0f, 0.62f), 0.90f); foreach (int i in new[] { 2, 3 }) { yield return Push(me, board.Tabs[i]); yield return new WaitForSeconds(0.5f); FishingPlayTests.Shoot("quests" + i, default, default, 88f, true); }
        }
    }
}
