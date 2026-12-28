using System;
using System.Linq;
using Larpilla.Economy;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.Training;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>Timed runs: the clock, the rings, the medals, what they pay, and a room that keeps the time itself.</summary>
    public class RunTests
    {
        static CourseBook Book() => new CourseBook(new[] {
            new Course { id = "short", name = "SHORT", map = "Plaza", start = new Vector3(100, 0, 0), rings = new[] { new Vector3(110, 1, 0), new Vector3(120, 1, 0) }, gold = 4f, silver = 6f, bronze = 9f, pay = 40 },
            new Course { id = "round", name = "ROUND", map = "Plaza", start = new Vector3(100, 0, 10), rings = new[] { new Vector3(110, 1, 10), new Vector3(110, 1, 20), new Vector3(100, 1, 20) }, gold = 5f, silver = 7f, bronze = 10f, pay = 80 } });

        /// <summary>Walks straight from point to point at a steady speed and reports what the referee says.</summary>
        static (RunNews last, int millis, int rings) Walk(Referee r, float speed, float hz, ref double t, params Vector3[] way)
        {
            Vector3 p = way[0]; RunNews last = r.Watch(p, t); int rings = 0; for (int i = 1; i < way.Length; i++) while ((way[i] - p).magnitude > 1e-4f) { p = Vector3.MoveTowards(p, way[i], speed / hz); t += 1.0 / hz; var n = r.Watch(p, t); if (n == RunNews.Ring) rings++; if (n != RunNews.None) last = n; if (n == RunNews.Finish) return (last, r.Millis, rings + 1); } return (last, 0, rings);
        }

        [Test] public void TheClockIsTheSameAtEveryFrameRate()
        {
            int first = 0; foreach (float hz in new[] { 20f, 36f, 72f, 90f, 120f }) { var r = new Referee(Book()); double t = 50; var (last, ms, rings) = Walk(r, 5f, hz, ref t, new Vector3(100, 0.6f, 0), new Vector3(121, 1, 0)); Assert.AreEqual(RunNews.Finish, last); Assert.AreEqual(2, rings); if (first == 0) first = ms; Assert.AreEqual(first, ms, 4, $"at {hz} frames a second"); }
            Assert.AreEqual((20f - Referee.PadRadius - Referee.RingRadius) / 5f * 1000f, first, 60, "from the edge of the pad to the edge of the last ring");
        }

        [Test] public void RingsCountOnlyInTheirOrder()
        {
            var r = new Referee(Book()); double t = 0; var (last, ms, rings) = Walk(r, 5f, 72f, ref t, new Vector3(100, 0.6f, 10), new Vector3(100, 1, 20), new Vector3(110, 1, 20), new Vector3(106, 1, 14)); Assert.AreEqual(0, rings); Assert.AreEqual(0, ms); Assert.IsTrue(r.Running); Assert.AreEqual(0, r.Next);
            (last, ms, rings) = Walk(r, 5f, 72f, ref t, new Vector3(106, 1, 14), new Vector3(110, 1, 10), new Vector3(110, 1, 20), new Vector3(100, 1, 20)); Assert.AreEqual(RunNews.Finish, last); Assert.AreEqual(3, rings); Assert.AreEqual("round", r.Done.id);
        }

        [Test] public void StandingOnAPadStartsNothingAndGoingBackStartsAgain()
        {
            var r = new Referee(Book()); double t = 0; Assert.AreEqual(RunNews.Ready, r.Watch(new Vector3(100, 0.6f, 0), t)); for (int i = 0; i < 700; i++) { t += 1 / 72.0; Assert.AreEqual(RunNews.None, r.Watch(new Vector3(100.1f, 0.6f, 0), t)); } Assert.IsFalse(r.Running); Walk(r, 4f, 72f, ref t, new Vector3(100.1f, 0.6f, 0), new Vector3(111, 1, 0)); Assert.IsTrue(r.Running); Assert.AreEqual(1, r.Next); float ran = r.Elapsed(t); Assert.Greater(ran, 2f);
            var (last, _, _) = Walk(r, 4f, 72f, ref t, new Vector3(111, 1, 0), new Vector3(100, 0.6f, 0)); Assert.AreEqual(RunNews.Ready, last); Assert.IsFalse(r.Running); var second = Walk(r, 5f, 72f, ref t, new Vector3(100, 0.6f, 0), new Vector3(121, 1, 0)); Assert.AreEqual(RunNews.Finish, second.last); Assert.Less(second.millis, 5000, "the clock began anew");
        }

        [Test] public void BeingPutSomewhereElseEndsARun()
        {
            var r = new Referee(Book()); double t = 0; Walk(r, 5f, 72f, ref t, new Vector3(100, 0.6f, 0), new Vector3(105, 1, 0)); Assert.IsTrue(r.Running); t += 1 / 72.0; Assert.AreEqual(RunNews.Off, r.Watch(new Vector3(119, 1, 0), t)); Assert.IsFalse(r.Running); t += 1 / 72.0; Assert.AreEqual(RunNews.None, r.Watch(new Vector3(120, 1, 0), t));
        }

        [Test] public void WhoeverWandersOffIsLetGo()
        {
            var r = new Referee(Book()); double t = 0; Walk(r, 5f, 72f, ref t, new Vector3(100, 0.6f, 0), new Vector3(105, 1, 4)); Assert.IsTrue(r.Running); var news = RunNews.None; float waited = 0f; while (news == RunNews.None && waited < 120f) { t += 0.05; waited += 0.05f; news = r.Watch(new Vector3(105, 1, 4), t); } Assert.AreEqual(RunNews.Off, news); Assert.AreEqual(Referee.LongestGap, waited, 3f); Assert.IsFalse(r.Running);
        }

        [Test] public void MedalsGoByTheClock()
        {
            var c = Book().All[0]; Assert.AreEqual(3, c.Medal(3999)); Assert.AreEqual(2, c.Medal(4001)); Assert.AreEqual(1, c.Medal(8999)); Assert.AreEqual(0, c.Medal(9001)); Assert.AreEqual(0, c.Medal(0)); Assert.AreEqual("28.41", CourseBook.Clock(28410)); Assert.AreEqual("1:04.20", CourseBook.Clock(64200)); Assert.AreEqual("--.--", CourseBook.Clock(0)); Assert.Less(c.Impossible, 4000);
        }

        [Test] public void ARunPaysOnceForEveryFirstAndALittleEveryTime()
        {
            long now = 1_800_000_000; var c = new Career(new GameSave(), () => now); var a = c.Ran("short", "SHORT", 8000, 1, 40); Assert.IsTrue(a.First && a.Record && a.NewMedal); Assert.AreEqual(4 + 40 + 20, a.Bux); var b = c.Ran("short", "SHORT", 8500, 1, 40); Assert.IsFalse(b.First || b.Record || b.NewMedal); Assert.AreEqual(4, b.Bux); Assert.AreEqual(8000, c.RunOf("short").best);
            var d = c.Ran("short", "SHORT", 3500, 3, 40); Assert.IsTrue(d.Record && d.NewMedal); Assert.AreEqual(8000, d.Before); Assert.AreEqual(4 + 40 + 80, d.Bux, "silver on the way to gold"); Assert.AreEqual(3, c.RunOf("short").medal); Assert.AreEqual(3, c.RunOf("short").times); Assert.AreEqual(3, c[Stat.Medals]); Assert.AreEqual(1, c[Stat.GoldMedals]); Assert.AreEqual(1, c[Stat.RunRecords]); Assert.AreEqual(3, c[Stat.Runs]);
            long had = c.Bank.Balance; for (int i = 0; i < 1000; i++) c.Ran("short", "SHORT", 9000, 0, 40); long farmed = 0; foreach (var e in c.Bank.History) if (e.what == "SHORT") farmed += e.amount; Assert.LessOrEqual(farmed, Bank.HourlyAllowance(Why.Game), "running in circles has its limits"); Assert.Greater(c.Bank.Balance, had);
        }

        [Test] public void AMoveIsLearnedOnce()
        {
            long now = 1_800_000_000; var c = new Career(new GameSave(), () => now); for (int i = 0; i < 8; i++) { Assert.IsFalse(c.Knows(i)); Assert.IsTrue(c.Ring(i, "MOVE " + i)); Assert.IsFalse(c.Ring(i, "MOVE " + i)); Assert.IsTrue(c.Knows(i)); } Assert.AreEqual(8, c[Stat.BellsKnown]); Assert.AreEqual(16, c[Stat.Bells]); Assert.AreEqual(8, c.Bank.History.Count(e => e.what.StartsWith("LEARNED"))); Assert.IsFalse(c.Ring(-1, "")); Assert.IsFalse(c.Ring(77, ""));
        }

        [Test] public void AnOldSaveKeepsEverythingAndGetsTheNewCounters()
        {
            var old = new GameSave { stats = new long[(int)Stat.Bells], runs = null, xp = 5000 }; old.stats[(int)Stat.HighFives] = 12; old.dayStart = new long[(int)Stat.Bells]; old.Mend(); Assert.AreEqual((int)Stat.Count, old.stats.Length); Assert.AreEqual(12, old.stats[(int)Stat.HighFives]); Assert.AreEqual(0, old.stats[(int)Stat.GoldMedals]); Assert.IsNotNull(old.runs); Assert.AreEqual(5000, old.xp); Assert.AreEqual(0, new Career(old, () => 1_800_000_000).RunOf("yard").best);
        }

        // ---- in a room ---------------------------------------------------------------------------------------------

        static RoomTests.Net Room() { var w = RoomTests.Net.World(); w.maps = w.maps.Concat(new[] { new WorldFacts.Map { name = "Lake", min = new Vector3(-400, -5, -60), max = new Vector3(-150, 60, 60), spawns = new[] { new Vector3(-260, 1, 0) } }, new WorldFacts.Map { name = "Plaza", min = new Vector3(60, -5, -60), max = new Vector3(280, 60, 60), spawns = new[] { new Vector3(100, 1, 5) } } }).ToArray(); var n = new RoomTests.Net(world: w); n.Host.Courses = Book(); return n; }
        static void Travel(RoomTests.Net n, RoomTests.Net.Peer p) { p.Client.Go(Places.Plaza); n.Run(2f); Assert.AreEqual(Places.Plaza, p.Client.Me.Place); }
        static void Run(RoomTests.Net n, RoomTests.Net.Peer p, float speed, params Vector3[] way) { foreach (var to in way) { int guard = 0; while ((to - p.Head).magnitude > 0.05f && guard++ < 4000) { p.Velocity = (to - p.Head).normalized * Mathf.Min(speed, (to - p.Head).magnitude * 18f); n.Run(3.5f / 72f); } } p.Velocity = Vector3.zero; n.Run(0.4f); }

        [Test] public void TheRoomTakesTheTimeAndTellsEverybody()
        {
            var n = Room(); var a = n.Join("RUNNER"); var b = n.Join("WATCHER"); n.Run(1f); Travel(n, a); Travel(n, b); int heard = 0, ms = 0; b.Client.Ran += (who, course, t) => { heard++; ms = t; Assert.AreEqual("RUNNER", who.Name); Assert.AreEqual(0, course); };
            Run(n, a, 4f, new Vector3(100, 0.8f, 0)); n.Run(1f); Run(n, a, 5f, new Vector3(122, 1, 0)); Assert.AreEqual(1, heard, string.Join(" / ", n.Host.Log)); Assert.AreEqual((20f - Referee.PadRadius - Referee.RingRadius) / 5f * 1000f, ms, 250); Assert.AreEqual(ms, a.Client.BestOf(a.Client.Slot, 0)); Assert.AreEqual(ms, b.Client.BestOf(a.Client.Slot, 0)); Assert.AreEqual(0, b.Client.BestOf(b.Client.Slot, 0));
            var late = n.Join("LATE"); n.Run(1f); Assert.AreEqual(ms, late.Client.BestOf(a.Client.Slot, 0), "newcomers can read the board"); int slot = a.Client.Slot; n.Host.Drop(a.Id); n.Run(1f); Assert.AreEqual(0, b.Client.BestOf(slot, 0), "an empty chair holds no record");
        }

        [Test] public void NobodyRunsFasterThanAnApeCan()
        {
            var n = Room(); n.Host.Courses = new CourseBook(new[] { new Course { id = "x", name = "X", map = "Plaza", start = new Vector3(100, 0, 0), rings = new[] { new Vector3(110, 1, 0), new Vector3(120, 1, 0), new Vector3(130, 1, 0) }, gold = 9f, silver = 9f, bronze = 9f, pay = 40 } }); var a = n.Join("CHEAT"); n.Run(1f); Travel(n, a); int heard = 0; a.Client.Ran += (_, _, _) => heard++; Run(n, a, 4f, new Vector3(100, 0.8f, 0)); n.Run(0.5f); Run(n, a, 22f, new Vector3(133, 1, 0)); Assert.AreEqual(0, heard);
        }
    }
}
