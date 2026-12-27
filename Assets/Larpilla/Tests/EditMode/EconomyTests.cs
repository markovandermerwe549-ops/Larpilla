using System;
using System.IO;
using System.Linq;
using Larpilla.Economy;
using NUnit.Framework;

namespace Larpilla.Tests
{
    /// <summary>The money, with people trying to get it twice.</summary>
    public sealed class EconomyTests
    {
        long time = 1800000000; Career New(GameSave s = null) => new Career(s ?? new GameSave(), () => time);

        [Test] public void EveryRewardIsPaidOnce()
        {
            var c = New(); Assert.AreEqual(50, c.Bank.Pay(50, Why.Quest, "A", "quest:1")); Assert.AreEqual(0, c.Bank.Pay(50, Why.Quest, "A", "quest:1")); Assert.AreEqual(0, c.Bank.Pay(-5, Why.Gift, "?")); Assert.AreEqual(0, c.Bank.Pay(int.MaxValue, Why.Owner, "?"));
            var again = New(c.Save); Assert.AreEqual(0, again.Bank.Pay(50, Why.Quest, "A", "quest:1"), "also after loading the save again"); Assert.AreEqual(c.Bank.Balance, again.Bank.Balance);
        }
        [Test] public void NobodySpendsWhatTheyDoNotHave()
        {
            var c = New(); c.Bank.Pay(100, Why.Quest, "START", "x"); long had = c.Bank.Balance; Assert.AreEqual(Bought.TooExpensive, c.BuyCosmetic(7, (int)had + 1, "HAT")); Assert.IsFalse(c.Owns(7)); Assert.AreEqual(had, c.Bank.Balance); Assert.AreEqual(Bought.Done, c.BuyCosmetic(7, 60, "HAT")); Assert.IsTrue(c.Owns(7)); long left = c.Bank.Balance; Assert.AreEqual(Bought.Already, c.BuyCosmetic(7, 10, "HAT")); Assert.AreEqual(left, c.Bank.Balance, "never charged twice"); Assert.AreEqual(Bought.NotForSale, c.Bank.Take(-10, "?"));
        }
        [Test] public void TheLedgerAlwaysAddsUp()
        {
            var c = New(); var r = new Random(4); long expect = c.Bank.Balance, seen = 0; c.Bank.Moved += (a, w, t) => seen += a; for (int i = 0; i < 3000; i++) { time += 40; if (r.Next(3) > 0) c.Bank.Pay(r.Next(1, 90), Why.Sale, "FISH", "sold:" + i); else c.Bank.Take(r.Next(1, 120), "THING"); Assert.GreaterOrEqual(c.Bank.Balance, 0); }
            Assert.AreEqual(expect + seen, c.Bank.Balance); Assert.LessOrEqual(c.Bank.History.Count, Bank.KeptLines); Assert.AreEqual(c.Bank.Balance, New(c.Save).Bank.Balance);
        }
        [Test] public void DoingTheSameThingForeverDoesNotMakeYouRich()
        {
            var c = New(); int got = 0; for (int i = 0; i < 500; i++) { time += 2; got += c.Bank.Pay(30, Why.Game, "GRID"); } Assert.LessOrEqual(got, Bank.HourlyAllowance(Why.Game)); time += 3700; Assert.AreEqual(30, c.Bank.Pay(30, Why.Game, "GRID"), "the next hour is a new one");
        }
        [Test] public void LevelsAreReachedOnceAndPaidOnce()
        {
            Assert.AreEqual(1, Levels.Of(0)); Assert.AreEqual(500, Levels.Of(long.MaxValue / 4)); for (int l = 1; l < 500; l++) { Assert.AreEqual(l, Levels.Of(Levels.At(l))); Assert.AreEqual(l, Levels.Of(Levels.At(l + 1) - 1)); Assert.AreEqual(Levels.At(l) + Levels.Need(l), Levels.At(l + 1)); }
            var c = New(); c.Learn((int)Levels.At(12)); Assert.AreEqual(12, c.Level); int levels = c.Cheers.Count(x => x.Kind == CheerKind.Level); Assert.AreEqual(11, levels); long money = c.Bank.Balance; var again = New(c.Save); again.Learn(1); Assert.AreEqual(money, again.Bank.Balance);
        }
        [Test] public void AchievementsAreManyAndEachHasItsOwnNumber()
        {
            Achievements.Build(Enumerable.Range(1, 120).Select(i => (i, "FISH " + i, i % 7))); Assert.GreaterOrEqual(Achievements.All.Count, 400); Assert.AreEqual(Achievements.All.Count, Achievements.All.Select(a => a.Id).Distinct().Count()); Assert.AreEqual(Achievements.All.Count, Achievements.All.Select(a => a.Name).Distinct().Count()); foreach (var a in Achievements.All) { Assert.Greater(a.Bux, 0, a.Name); Assert.IsFalse(a.Text.Contains("#"), a.Text); }
            var c = New(); c.Count(Stat.Casts, 30); Assert.IsTrue(c.Has(1900) && c.Has(1901) && c.Has(1902) && c.Has(1903)); Assert.IsFalse(c.Has(1904)); long money = c.Bank.Balance; c.Count(Stat.Casts); Assert.AreEqual(money, c.Bank.Balance); TestContext.Progress.WriteLine("MEASURE " + Achievements.All.Count + " achievements worth " + Achievements.All.Sum(a => (long)a.Bux) + " LarpBux together"); Achievements.Build(null);
        }
        [Test] public void QuestsChangeWithTheDayAndFinishedOnesAreNeverLost()
        {
            var c = New(); Assert.AreEqual(3, c.Daily.Length); Assert.AreEqual(3, c.Weekly.Length); var q = c.Daily[0]; Assert.IsFalse(c.Claim(q)); c.Count(q.Stat, q.Goal); Assert.IsTrue(c.IsDone(q)); long before = c.Bank.Balance; Assert.IsTrue(c.Claim(q)); Assert.GreaterOrEqual(c.Bank.Balance - before, q.Bux); Assert.IsFalse(c.Claim(q)); before = c.Bank.Balance;
            var w = c.Daily[1]; c.Count(w.Stat, w.Goal); before = c.Bank.Balance; time += 86400 * 5; c.Roll(); Assert.GreaterOrEqual(c.Bank.Balance - before, w.Bux, "done but not collected: paid when the day ends"); Assert.AreNotEqual(q.Key, c.Daily[0].Key); foreach (var d in c.Daily) Assert.AreEqual(0, c.Progress(d));
            for (int day = 20000; day < 20400; day++) foreach (var x in Quests.ForDay(day).Concat(Quests.ForWeek(day))) { Assert.Greater(x.Goal, 0); Assert.GreaterOrEqual(x.Bux, 25); Assert.LessOrEqual(x.Text.Length, 46, x.Text); }
        }
        [Test] public void AFishIsCaughtAndSoldOnce()
        {
            var c = New(); var a = c.Caught(5, 1, 1, 800, 22, true, false, true, "f1"); Assert.IsTrue(a.First); var b = c.Caught(5, 1, 1, 800, 22, true, false, true, "f1"); Assert.AreEqual(0, b.Xp); Assert.AreEqual(1, c[Stat.FishCaught]); var d = c.Caught(5, 1, 1, 1900, 22, false, false, false, "f2"); Assert.IsFalse(d.First); Assert.IsTrue(d.Record); Assert.IsTrue(c.TryRecord(5, out var r)); Assert.AreEqual((2, 800, 1900), (r.count, r.least, r.most)); Assert.AreEqual(2, c[Stat.KilosCaught]);
            Assert.AreEqual(9, c.Sell("f1", 9, "FISH")); Assert.AreEqual(0, c.Sell("f1", 9, "FISH")); Assert.IsTrue(c.Keep(new CoolFish { id = 5, grams = 1900, key = "f2" }, 2)); Assert.IsFalse(c.Keep(new CoolFish { id = 5, grams = 1900, key = "f2" }, 2)); Assert.IsTrue(c.Keep(new CoolFish { key = "f3" }, 2)); Assert.IsFalse(c.Keep(new CoolFish { key = "f4" }, 2), "full"); c.Loose(new CoolFish { id = 5, key = "f9" }); Assert.AreEqual(2, c.Save.cooler.Length); var later = New(c.Save); Assert.AreEqual(3, later.Save.cooler.Length, "a fish that was lying about when the game stopped is in the box next time"); Assert.IsTrue(later.TakeOut("f9", out _)); Assert.IsTrue(c.TakeOut("f2", out var f)); Assert.AreEqual(1900, f.grams); Assert.IsFalse(c.TakeOut("f2", out _));
        }

        // ---- the file ----------------------------------------------------------------------------------------------

        static string Pack(GameSave s) => $"{s.xp};{string.Join(",", s.money.entries.Select(e => e.amount))};{string.Join(",", s.owned)}";
        static GameSave Unpack(string t) { var p = t.Split(';'); var s = new GameSave { xp = long.Parse(p[0]) }; foreach (string a in p[1].Split(',')) if (a.Length > 0) s.money.entries.Add(new Entry { amount = int.Parse(a) }); s.owned = p[2].Split(',').Where(x => x.Length > 0).Select(ushort.Parse).ToArray(); return s; }
        [Test] public void ASaveSurvivesDamageCheatingAndACrash()
        {
            string dir = Path.Combine(Path.GetTempPath(), "larp" + Guid.NewGuid().ToString("N")), file = Path.Combine(dir, "career.sav"); Directory.CreateDirectory(dir); try
            {
                var v = new Vault(file, new byte[] { 1, 2, 3 }, Pack, Unpack); Assert.AreEqual(0, v.Load().xp); var s = new GameSave { xp = 100, owned = new ushort[] { 4 } }; v.Save(s); s.xp = 200; v.Save(s); Assert.AreEqual(200, v.Load().xp); Assert.AreEqual("", v.Trouble);
                File.WriteAllText(file, File.ReadAllText(file).Replace("200", "999999")); Assert.AreEqual(100, v.Load().xp, "an edited file is not believed, the one before it is"); StringAssert.Contains("seal", v.Trouble); v.Save(new GameSave { xp = 300 }); File.WriteAllText(file, ""); Assert.Greater(v.Load().xp, 0);
                s.xp = 400; v.Save(s); File.Move(file, file + ".new"); Assert.AreEqual(400, v.Load().xp, "it stopped just before the new file was put in place"); Assert.AreEqual(4, v.Load().owned[0]); var other = new Vault(file, new byte[] { 9 }, Pack, Unpack); Assert.AreEqual(0, other.Load().xp, "a save from another device");
            }
            finally { Directory.Delete(dir, true); }
        }
        [Test] public void AnOldSaveKeepsEverything() { var s = new GameSave { stats = new long[] { 7, 3 }, bait = new[] { 1, 2 }, dayStart = null }; s.Mend(); Assert.AreEqual((int)Stat.Count, s.stats.Length); Assert.AreEqual(7, s.stats[0]); Assert.AreEqual(6, s.bait.Length); Assert.AreEqual(2, s.bait[1]); }
    }
}
