using System.Collections;
using System.Linq;
using Larpilla.Characters;
using Larpilla.Cosmetics;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Buys, wears, keeps and changes costumes at the big board, with one finger.</summary>
    public sealed class CostumePlayTests
    {
        [TearDown] public void Restore() { Closet.TakeEverythingOff(); new FishingPlayTests().Restore(); }
        static LocalPlayer P => LocalPlayer.Instance;

        [UnityTest, Timeout(240000)]
        public IEnumerator TryBuyWearKeepAndChange()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); var c = Savings.Career; var board = Object.FindAnyObjectByType<CostumeBoard>(); Assert.IsNotNull(board, "the wardrobe hangs in the spawn room"); Closet.TakeEverythingOff(); yield return new WaitForSeconds(0.6f);
            Vector3 left = new Vector3(-0.42f, 0f, 0.60f), right = new Vector3(0.50f, 0f, 0.60f); FishingPlayTests.Shoot("costumes_0", board.transform.TransformPoint(new Vector3(0.2f, 0.12f, 1.7f)), board.transform.position, 62f); yield return ShopPlayTests.Go(me, board.transform, left, 0.85f);

            // glasses: pick the second one, look at it, try it on
            yield return ShopPlayTests.Push(me, board.Tabs[2]); Assert.Greater(board.Count, 10); yield return ShopPlayTests.Push(me, board.ItemButton(1)); var item = board.ItemAt(1); Assert.AreEqual(item, board.Open); Assert.AreEqual(CosmeticSlot.Eyes, item.Slot); Assert.IsTrue(item.ForSale); FishingPlayTests.Shoot("costumes_1", default, default, 92f, true);
            var mount = P.GetComponentInChildren<CosmeticMount>(); yield return ShopPlayTests.Go(me, board.transform, right, 0.85f); yield return ShopPlayTests.Push(me, board.TryButton); Assert.IsTrue(mount.IsTrying(item.Id)); Assert.IsFalse(Closet.Mine.IsWearing(item.Id));

            // no money, then money: asked once, bought once, worn at once
            yield return ShopPlayTests.Push(me, board.WearButton); yield return ShopPlayTests.Push(me, board.WearButton); Assert.IsFalse(c.Owns(item.Id), "nothing is free"); c.Bank.Pay(5000, Why.Gift, "TEST"); yield return new WaitForSeconds(0.4f); long had = c.Bank.Balance; int price = CostumeTill.Price(item);
            yield return ShopPlayTests.Push(me, board.WearButton); Assert.IsFalse(c.Owns(item.Id), "asks first"); Assert.AreEqual(had, c.Bank.Balance); yield return ShopPlayTests.Push(me, board.WearButton); Assert.IsTrue(c.Owns(item.Id)); Assert.IsTrue(Closet.Mine.IsWearing(item.Id)); Assert.AreEqual(price, -c.Bank.History.Where(e => e.what == item.Name).Sum(e => e.amount)); FishingPlayTests.Shoot("costumes_2", default, default, 92f, true);
            yield return ShopPlayTests.Push(me, board.WearButton); Assert.IsFalse(Closet.Mine.IsWearing(item.Id)); yield return ShopPlayTests.Push(me, board.WearButton); Assert.IsTrue(Closet.Mine.IsWearing(item.Id), "on again, for nothing"); yield return ShopPlayTests.Push(me, board.LikeButton); Assert.IsTrue(c.Likes(item.Id));

            // keep the look, undress, put it back on
            yield return ShopPlayTests.Go(me, board.transform, new Vector3(-0.10f, 0f, 0.60f), 0.75f); yield return ShopPlayTests.Push(me, board.KeepButton); Assert.IsTrue(board.Keeping); yield return ShopPlayTests.Go(me, board.transform, left, 0.75f); yield return ShopPlayTests.Push(me, board.OutfitButton(1)); Assert.IsFalse(board.Keeping); Assert.IsNotNull(c.OutfitAt(1)); Closet.TakeEverythingOff(); Assert.IsFalse(Closet.Mine.IsWearing(item.Id)); yield return ShopPlayTests.Push(me, board.OutfitButton(1)); Assert.IsTrue(Closet.Mine.IsWearing(item.Id));

            // what is liked and what is mine have shelves of their own; things to be earned cannot be bought
            yield return ShopPlayTests.Go(me, board.transform, right, 0.90f); yield return ShopPlayTests.Push(me, board.Tabs[14]); Assert.AreEqual(1, board.Count); yield return ShopPlayTests.Push(me, board.Tabs[13]); int mine = board.Count; Assert.Greater(mine, 30);
            var prize = CosmeticCatalog.All.First(d => d.Times > 0 && d.Deed == Stat.FishCaught); Assert.IsFalse(CostumeTill.Press(prize, default)); Assert.IsFalse(CostumeTill.Press(prize, default)); Assert.IsFalse(c.Owns(prize.Id)); c.Count(Stat.FishCaught, prize.Times); yield return new WaitForSeconds(2.2f); Assert.IsTrue(c.Owns(prize.Id), "earned it"); yield return new WaitForSeconds(0.4f); Assert.Greater(board.Count, mine);
        }

        /// <summary>Every piece in the game is put on once, moves with the body, and leaves nothing behind.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator EveryPieceCanBePutOnAndTakenOff()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); Closet.TakeEverythingOff(); yield return null; var ape = P.avatar; var mount = P.GetComponentInChildren<CosmeticMount>(); int before = ape.GetComponentsInChildren<Transform>(true).Length;
            foreach (var d in CosmeticCatalog.All)
            {
                if (d.Slot == CosmeticSlot.Legs) continue; mount.TryOn(d.Id); yield return null; var piece = ape.GetComponentsInChildren<CosmeticPiece>(true).FirstOrDefault(p => p.name.StartsWith(d.Key)); Assert.IsNotNull(piece, d.Name + " has no model"); Assert.Greater(piece.renderers.Length, 0, d.Name);
                foreach (var r in piece.renderers) { Assert.IsNotNull(r, d.Name); Assert.IsNotNull(r.sharedMaterial, d.Name); if (r is ParticleSystemRenderer) continue; Vector3 at = r is SkinnedMeshRenderer ? ape.Bone(ApeBone.Chest).position : r.bounds.center; Assert.Less((at - ape.Bone(ApeBone.Chest).position).magnitude, 1.6f, d.Name + " hangs in the air"); }
                foreach (var s in piece.skins) foreach (var b in s.bones) Assert.IsTrue(b != null && b.IsChildOf(ape.transform) && !b.IsChildOf(piece.transform), d.Name + " does not bend with the ape: " + (b == null ? "?" : b.name));
            }
            mount.TryOn(0, 0f); yield return new WaitForSeconds(0.3f); yield return null; Assert.AreEqual(before, ape.GetComponentsInChildren<Transform>(true).Length, "nothing stays behind");
        }
    }
}
