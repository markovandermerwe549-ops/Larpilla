using System;
using System.Linq;
using Larpilla.Cosmetics;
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
    }
}
