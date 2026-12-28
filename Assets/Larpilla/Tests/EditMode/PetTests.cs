using System.Collections.Generic;
using System.Linq;
using Larpilla.Economy;
using Larpilla.Pets;
using Larpilla.Room;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>Pets on paper: who can be had, how friendship grows, and what a room lets a pet do. How they walk is tested on the real maps, outside Unity.</summary>
    public sealed class PetTests
    {
        long time = 1800000000; Career New(GameSave s = null) => new Career(s ?? new GameSave(), () => time);

        [Test] public void NumbersAreNeverUsedTwiceAndEveryPetCanBeHad()
        {
            Assert.AreEqual(14, PetKinds.All.Length); Assert.AreEqual(14, PetKinds.All.Select(k => k.Id).Distinct().Count()); Assert.AreEqual(14, PetKinds.All.Select(k => k.Key).Distinct().Count()); Assert.AreEqual(Career.FirstPet, PetKinds.First);
            foreach (var k in PetKinds.All) { Assert.AreEqual(4, k.Coats.Distinct().Count(), k.Name); Assert.IsTrue(k.Price > 0 || k.Need != Stat.Count && k.Many > 0 && k.How.Length > 0 || k.Id == PetKinds.First, k.Name + " cannot be had"); Assert.Greater(k.About.Length, 10); Assert.Less(k.About.Length, 90); }
        }
        [Test] public void EverybodyHasAFrogAndItIsAlong()
        {
            var c = New(); Assert.IsTrue(c.HasPet(1)); Assert.AreEqual(1, c.PetOn); Assert.AreEqual(1, c.PetCount); c.TakePet(0); Assert.AreEqual(0, c.PetOn); Assert.AreEqual(1, c.LastPet); c.TakePet(3); Assert.AreEqual(0, c.PetOn, "not ours"); c.TakePet(1); Assert.AreEqual(1, c.PetOn);
        }
        [Test] public void PetsAreBoughtOnceAndOnlyWithMoney()
        {
            var c = New(); Assert.AreNotEqual(Bought.Done, c.BuyPet(2, 900, "CAT")); Assert.IsFalse(c.HasPet(2)); for (int i = 0; i < 4; i++) c.Bank.Pay(400, Why.Achievement, "X", "x" + i); long had = c.Bank.Balance; Assert.AreEqual(Bought.Done, c.BuyPet(2, 900, "CAT")); long left = c.Bank.Balance; Assert.Less(left, had - 600, "paid, less what the first achievement brings"); Assert.AreEqual(Bought.Already, c.BuyPet(2, 900, "CAT")); Assert.AreEqual(left, c.Bank.Balance);
            c.TakePet(2); Assert.AreEqual(2, c.PetOn); Assert.AreEqual(2, c[Stat.PetsOwned]); c.TakePet(0); Assert.AreEqual(2, c.LastPet); var again = New(c.Save); Assert.IsTrue(again.HasPet(2)); Assert.AreEqual(0, again.PetOn, "stays at home until called");
        }
        [Test] public void EarnedPetsHaveToBeEarned() { var c = New(); var duck = PetKinds.All.First(k => k.Key == "duck"); Assert.IsFalse(PetKinds.Earned(duck, c)); c.Reach(Stat.ToyKinds, 6); Assert.IsTrue(PetKinds.Earned(duck, c)); Assert.IsFalse(PetKinds.Earned(PetKinds.Of(2), c), "cats are bought"); }

        [Test] public void FriendshipGrowsWithDaysNotWithRubbing()
        {
            var c = New(); int got = 0; for (int i = 0; i < 500; i++) got += c.Befriend(1, PetJoy.Stroke, 1); Assert.AreEqual(PetJoys.PerDay[0], got, "a day has its limit"); Assert.AreEqual(2, PetJoys.Level(c.PetOf(1).hearts)); int days = 1;
            for (; PetJoys.Level(c.PetOf(1).hearts) < PetJoys.Most && days < 100; days++) { time += 86400; for (int i = 0; i < 25; i++) c.Befriend(1, PetJoy.Stroke, 1); for (int i = 0; i < 4; i++) c.Befriend(1, PetJoy.Meal, PetJoys.Meal(1)); for (int i = 0; i < 20; i++) c.Befriend(1, PetJoy.Walk, 1); }
            TestContext.Progress.WriteLine($"MEASURE best friends after {days} days"); Assert.Greater(days, 7); Assert.Less(days, 40); Assert.AreEqual(10, c[Stat.PetFriends]); int most = c.PetOf(1).hearts; time -= 86400 * 30; c.Befriend(1, PetJoy.Meal, 5); Assert.GreaterOrEqual(c.PetOf(1).hearts, most, "never backwards"); Assert.AreEqual(1f, PetJoys.Way(9999)); Assert.AreEqual(0, c.Befriend(7, PetJoy.Meal, 5), "not our dragon");
        }
        [Test] public void CoatsAreForFriends()
        {
            var c = New(); var r = c.PetOf(1); r.coat = 3; r.name = "PIP"; r.hearts = 99999; c.DressPet(r); r = c.PetOf(1); Assert.AreEqual(0, r.coat); Assert.AreEqual("PIP", r.name); Assert.AreEqual(0, r.hearts, "friendship cannot be written in"); for (int d = 0; d < 3; d++) { time += 86400; c.Befriend(1, PetJoy.Meal, 90); } r.coat = 1; c.DressPet(r); Assert.AreEqual(1, c.PetOf(1).coat); Assert.Greater(c.PetOf(1).hearts, 200);
        }
        [Test] public void OldSavesGetAFrogToo() { var s = new GameSave { pets = null, petToday = null }; var c = New(s); Assert.AreEqual(1, c.PetOn); c.Befriend(1, PetJoy.Walk, 1); Assert.AreEqual(1, c.PetOf(1).hearts); }

        // ---- in a room -----------------------------------------------------------------------------------------------
        static RoomTests.Net Town(params string[] names)
        {
            var w = RoomTests.Net.World(); var n = new RoomTests.Net(world: w); foreach (string s in names) n.Join(s); n.Run(1f); foreach (var p in n.Peers) p.Client.Go(Places.Plaza); n.Run(2f); n.Loss = 0f; return n;
        }
        static void Bring(RoomTests.Net n, int who, byte kind, string name, byte coat = 0, ushort hat = 0) { var p = n.Peers[who]; p.Client.SendLooks(p.Client.Me.Name, 1, 2, 3, new ushort[12], 1, new PetLook { Kind = kind, Coat = coat, Hat = hat, Name = name }); n.Run(0.4f); }

        [Test] public void EverybodySeesThePetWhereItIs()
        {
            var n = Town("ANNA", "BERT", "CARL"); Bring(n, 0, 2, "PIP", 1, 219); foreach (var p in n.Peers) { var l = p.Client.Cards[n.Peers[0].Client.Slot].Pet; Assert.AreEqual(2, l.Kind); Assert.AreEqual(1, l.Coat); Assert.AreEqual(219, l.Hat); Assert.AreEqual("PIP", l.Name); }
            var seen = new List<PetState>(); int own = 0; n.Peers[1].Client.PetSeen += (c, s) => { Assert.AreEqual("ANNA", c.Name); seen.Add(s); }; n.Peers[0].Client.PetSeen += (c, s) => own++; Vector3 at = n.Peers[0].Head + new Vector3(0.73f, -0.51f, 1.12f); n.Peers[0].Client.ShowPet(new PetState { Mood = (byte)PetMood.Sit, Standing = true, At = at, Yaw = 123f, Trick = 2 }); n.Run(0.5f);
            Assert.AreEqual(1, seen.Count); Assert.AreEqual((byte)PetMood.Sit, seen[0].Mood); Assert.IsTrue(seen[0].Standing); Assert.AreEqual(2, seen[0].Trick); Assert.Less((seen[0].At - at).magnitude, 0.03f); Assert.AreEqual(123f, seen[0].Yaw, 1.5f); Assert.AreEqual(0, own, "not told about our own"); n.Peers[0].Client.ShowPet(new PetState { Mood = PetState.Gone }); n.Run(0.5f); Assert.AreEqual(PetState.Gone, seen.Last().Mood);
            var late = n.Join("DORA"); n.Run(1f); Assert.AreEqual("PIP", late.Client.Cards[n.Peers[0].Client.Slot].Pet.Name, "who comes later knows it as well");
        }
        [Test] public void PetsCannotBeSentAcrossTheMapOrFasterThanTheyCanBeSeen()
        {
            var n = Town("ANNA", "BERT"); Bring(n, 0, 2, "PIP"); int seen = 0; Vector3 last = Vector3.zero; n.Peers[1].Client.PetSeen += (c, s) => { seen++; last = s.At; }; n.Peers[0].Client.ShowPet(new PetState { Mood = 1, At = n.Peers[0].Head + Vector3.right * 60f }); n.Run(0.4f); Assert.AreEqual(0, seen, "too far from its owner"); n.Peers[0].Client.ShowPet(new PetState { Mood = 1, At = new Vector3(float.NaN, float.PositiveInfinity, 0f) }); n.Run(0.4f); Assert.IsFalse(float.IsNaN(last.x + last.y + last.z) || float.IsInfinity(last.y), "nonsense never arrives"); seen = 0;
            n.Run(1f, _ => n.Peers[0].Client.ShowPet(new PetState { Mood = 1, At = n.Peers[0].Head })); Assert.Greater(seen, 5); n.Run(0.5f); Assert.Less(seen, 18, "a flood is thinned out"); int before = seen; Bring(n, 0, 0, ""); n.Run(0.5f, _ => n.Peers[0].Client.ShowPet(new PetState { Mood = 1, At = n.Peers[0].Head })); Assert.AreEqual(before, seen, "no pet, nothing to see");
        }
        [Test] public void StrokesReachTheOwnerOnly()
        {
            var n = Town("ANNA", "BERT", "CARL"); Bring(n, 0, 2, "PIP"); string by = ""; int wrong = 0; n.Peers[0].Client.PetStroked += c => by += c.Name + " "; n.Peers[2].Client.PetStroked += c => wrong++; int anna = n.Peers[0].Client.Slot; n.Peers[1].Client.StrokePet(anna); n.Run(0.3f); Assert.AreEqual("BERT ", by); for (int i = 0; i < 50; i++) n.Peers[1].Client.StrokePet(anna); n.Run(0.3f); Assert.AreEqual("BERT ", by, "not fifty times"); n.Peers[1].Client.StrokePet(n.Peers[1].Client.Slot); n.Peers[1].Client.StrokePet(200); n.Run(1f); Assert.AreEqual(0, wrong);
        }
        [Test] public void NastyPetNamesAreLeftOut() { var n = Town("ANNA", "BERT"); Bring(n, 0, 2, "PI<P>  !x"); string got = n.Peers[1].Client.Cards[n.Peers[0].Client.Slot].Pet.Name; Assert.IsTrue(got.All(char.IsLetterOrDigit), got); Bring(n, 0, 2, "ABCDEFGHIJKLMNOP"); Assert.LessOrEqual(n.Peers[1].Client.Cards[n.Peers[0].Client.Slot].Pet.Name.Length, PetLook.Longest); }
    }
}
