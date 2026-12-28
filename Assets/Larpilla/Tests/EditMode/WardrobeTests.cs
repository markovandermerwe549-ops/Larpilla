using System.Collections.Generic;
using System;
using System.Linq;
using Larpilla.Cosmetics;
using Larpilla.Economy;
using NUnit.Framework;

namespace Larpilla.Tests
{
    public class WardrobeTests
    {
        static readonly Unlocks None = new Unlocks(0);
        [Test] public void CatalogIsSound() { Assert.AreEqual(CosmeticCatalog.All.Length, CosmeticCatalog.All.Select(c => c.Id).Distinct().Count()); Assert.AreEqual(CosmeticCatalog.All.Length, CosmeticCatalog.All.Select(c => c.Key).Distinct().Count()); foreach (CosmeticSlot s in Enum.GetValues(typeof(CosmeticSlot))) Assert.IsTrue(CosmeticCatalog.All.Any(c => c.Slot == s && c.Unlock == UnlockRule.Free), s + " has something free"); Assert.AreEqual(Wardrobe.Slots, Enum.GetValues(typeof(CosmeticSlot)).Length); Assert.IsTrue(CosmeticCatalog.All.All(c => c.Name.Length <= 20)); }
        [Test] public void OneItemPerSlotAndButtonsToggle() { var w = new Wardrobe(); int n = 0; w.Changed += _ => n++; Assert.IsTrue(w.Equip(1, None)); Assert.IsTrue(w.Equip(4, None)); Assert.AreEqual(4, w[CosmeticSlot.Head]); Assert.IsTrue(w.Toggle(4, None)); Assert.AreEqual(0, w[CosmeticSlot.Head]); Assert.AreEqual(3, n); }
        [Test] public void LegsFitUnderEverythingElse() { var w = new Wardrobe(); w.Equip(CosmeticCatalog.Legs, None); foreach (var c in CosmeticCatalog.All) if (c.Slot != CosmeticSlot.Legs) { w.Equip(c.Id, new Unlocks(uint.MaxValue)); Assert.IsTrue(w.IsWearing(CosmeticCatalog.Legs), c.Key + " took the legs off"); } w.Toggle(CosmeticCatalog.Legs, None); Assert.AreEqual(0, w[CosmeticSlot.Legs]); }
        [Test] public void LockedItemsStayLocked() { var w = new Wardrobe(); Assert.IsFalse(w.Equip(2, None)); Assert.IsTrue(w.Equip(2, None.With(UnlockRule.CrowsNest))); Assert.IsFalse(w.Equip(999, None)); }
        [Test] public void CoveringItemsNeverOverlap() { var w = new Wardrobe(); w.Equip(40, None); w.Equip(3, None); Assert.AreEqual(0, w[CosmeticSlot.Ears]); w.Equip(40, None); Assert.AreEqual(0, w[CosmeticSlot.Head], "putting headphones on takes the bucket off"); }
        [Test] public void OutfitsSurviveSavingAndCheatsAreCounted() { var a = new Wardrobe(); a.Equip(1, None); a.Equip(61, None); a.Equip(110, None); var b = new Wardrobe(); Assert.AreEqual(0, b.Import(a.Export(), None)); CollectionAssert.AreEqual(a.Export(), b.Export()); var hacked = a.Export(); hacked[0] = 2; hacked[11] = 122; hacked[3] = 61; Assert.AreEqual(3, b.Import(hacked, None)); Assert.AreEqual(0, b[CosmeticSlot.Head]); Assert.AreEqual(61, b[CosmeticSlot.Torso]); b.Import(null, None); Assert.IsTrue(b.Export().All(i => i == 0)); }

        [Test] public void TheBigWardrobeIsSound()
        {
            var shelf = CosmeticCatalog.All.Where(d => d.Unlock == UnlockRule.Owned).ToArray(); Assert.Greater(shelf.Length, 200); Assert.AreEqual(CosmeticCatalog.All.Length, CosmeticCatalog.All.Select(d => d.Key).Distinct().Count());
            foreach (var d in shelf) { Assert.AreEqual(d.ForSale, d.Price > 0, d.Name); Assert.LessOrEqual(d.Rarity, 5, d.Name); Assert.LessOrEqual(d.Name.Length, 20, d.Name); Assert.IsFalse(d.Covers.Contains(d.Slot), d.Name); }
            for (int r = 1; r < 6; r++) Assert.Greater(shelf.Where(d => d.ForSale && d.Rarity == r).Min(d => d.Price), shelf.Where(d => d.ForSale && d.Rarity == r - 1).Max(d => d.Price), "rarer things cost more: " + r);
            foreach (var g in shelf.GroupBy(d => d.Set)) Assert.GreaterOrEqual(g.Count(), 2, g.Key + " is a costume of one piece"); foreach (CosmeticSlot s in Enum.GetValues(typeof(CosmeticSlot))) if (s != CosmeticSlot.Legs) Assert.GreaterOrEqual(shelf.Count(d => d.Slot == s), 5, "something for " + s);
        }
        [Test] public void WhatWasBoughtCanBeWornInAnyRoom() { foreach (var d in CosmeticCatalog.All.Where(d => d.Unlock == UnlockRule.Owned)) { var w = new Wardrobe(); Assert.IsTrue(w.Equip(d.Id, None), d.Name); var o = new Wardrobe(); Assert.AreEqual(0, o.Import(w.Export(), None), d.Name); Assert.IsTrue(o.IsWearing(d.Id)); } }
        [Test] public void OffersAreTheSameForEverybodyAndChangeEveryDay()
        {
            var seen = new HashSet<ushort>(); for (long day = 20800; day < 20900; day++) { var a = CosmeticCatalog.Offers(day, 6); CollectionAssert.AreEqual(a, CosmeticCatalog.Offers(day, 6)); Assert.AreEqual(6, a.Length); Assert.AreEqual(6, a.Select(d => d.Slot).Distinct().Count()); Assert.IsTrue(a.All(d => d.ForSale)); Assert.LessOrEqual(a[0].Rarity, 1); CollectionAssert.AreNotEqual(a, CosmeticCatalog.Offers(day + 1, 6)); foreach (var d in a) seen.Add(d.Id); }
            Assert.Greater(seen.Count, 150, "in a hundred days nearly everything has been on offer");
        }
        [Test] public void OutfitsAndLikesAreKept()
        {
            var save = new GameSave(); var c = new Career(save, () => 1_800_000_000); Assert.IsNull(c.OutfitAt(3)); var worn = new ushort[Wardrobe.Slots]; worn[0] = 200; c.KeepOutfit(3, worn, 10, 20, 30); worn[0] = 1; Assert.AreEqual(200, c.OutfitAt(3).worn[0], "a copy, not the same list"); Assert.IsNull(c.OutfitAt(2)); Assert.IsNull(c.OutfitAt(9)); c.KeepOutfit(99, worn, 0, 0, 0); Assert.AreEqual(4, save.outfits.Length);
            c.Like(210); c.Like(211); c.Like(210); Assert.IsFalse(c.Likes(210)); Assert.IsTrue(c.Likes(211)); var again = new Career(save, () => 1_800_000_000); Assert.IsTrue(again.Likes(211)); Assert.AreEqual(20, again.OutfitAt(3).g);
        }
    }
}
