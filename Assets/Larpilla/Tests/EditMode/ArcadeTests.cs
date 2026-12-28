using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Arcade;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>The machines in the arcade, played by robots that are as slow as people, by perfect ones, and by ones that only make trouble.</summary>
    public sealed class ArcadeTests
    {
        // ---- hoops ---------------------------------------------------------------------------------------------------

        [Test] public void HoopsCountsWhatFallsThrough()
        {
            var h = new HoopsRules(); Assert.AreEqual(0, h.Basket(0, true)); h.Start(100); Assert.AreEqual(3, h.Basket(101, true)); Assert.AreEqual(2, h.Basket(102, false)); Assert.AreEqual(3, h.Basket(103, false), "three in a row"); h.Miss(); Assert.AreEqual(2, h.Basket(104, false)); Assert.AreEqual(10, h.Score); Assert.AreEqual(3, h.BestStreak);
            Assert.IsTrue(h.InFrenzy(136)); Assert.AreEqual(4, h.Basket(136, false)); Assert.IsFalse(h.Tick(144.9)); Assert.IsTrue(h.Tick(145.1)); Assert.IsFalse(h.Tick(146)); Assert.AreEqual(0, h.Basket(146, true)); Assert.AreEqual(14, h.Score);
        }
        [Test] public void TheRingWandersSmoothlyAndStaysInTheMachine()
        {
            var h = new HoopsRules(); h.Start(0); float last = 0f, widest = 0f; for (double t = 0; t < HoopsRules.Length; t += 1.0 / 72) { float x = h.Ring(t); Assert.Less(Mathf.Abs(x), 0.31f); Assert.Less(Mathf.Abs(x - last) * 72f, 1.3f, "metres a second"); if (t < HoopsRules.Still) Assert.AreEqual(0f, x); widest = Mathf.Max(widest, Mathf.Abs(x)); last = x; } Assert.Greater(widest, 0.25f);
        }

        // ---- bonk ----------------------------------------------------------------------------------------------------

        /// <summary>Somebody with two fists: sees a crab after a while, needs time to get there, sometimes misses.</summary>
        static int PlayBonk(int seed, float eyes, float metres, double slip, out BonkRules b)
        {
            b = new BonkRules(); b.Start(0, seed); var dice = new System.Random(seed + 1); float busy = 0f; int at = 4; for (float t = 0f; t < BonkRules.Length; t += 1f / 72)
            {
                if (t < busy) continue; int best = -1; for (int h = 0; h < 9; h++) { int i = b.Up(h, t); if (i >= 0 && b.Pops[i].What != Critter.Chick && t > b.Pops[i].At + eyes && (best < 0 || b.Pops[i].At < b.Pops[b.Up(best, t)].At)) best = h; }
                if (best < 0) continue; float far = new Vector2(best % 3 - at % 3, best / 3 - at / 3).magnitude * 0.17f; busy = t + 0.13f + far / metres; at = best; b.Hit(dice.NextDouble() < slip ? dice.Next(9) : best, busy);
            }
            Assert.IsTrue(b.Tick(BonkRules.Length + 0.01)); return b.Score;
        }
        [Test] public void BonkingIsFairAndFun()
        {
            var slow = new List<int>(); var good = new List<int>(); for (int s = 0; s < 200; s++) { slow.Add(PlayBonk(s, 0.42f, 1.1f, 0.15, out var b)); good.Add(PlayBonk(s, 0.24f, 2.6f, 0.02, out b)); Assert.LessOrEqual(b.Score, b.Perfect()); Assert.LessOrEqual(b.Perfect(), Machines.Of(MachineId.Bonk).Most); Assert.That(b.Pops.Count, Is.InRange(45, 90)); }
            TestContext.Progress.WriteLine($"MEASURE bonk: a slow one {slow.Average():0}, a good one {good.Average():0}, best {good.Max()}"); Assert.That(slow.Average(), Is.InRange(350, 750)); Assert.That(good.Average(), Is.InRange(900, 1500)); Assert.AreEqual(1, Machines.Grade(MachineId.Bonk, (int)slow.Average())); Assert.AreEqual(2, Machines.Grade(MachineId.Bonk, (int)good.Average()));
        }
        [Test] public void NoHoleIsEverTakenTwiceAndEverythingComesUp()
        {
            var seen = new HashSet<Critter>(); for (int s = 0; s < 100; s++) { var b = new BonkRules(); b.Start(5, s); foreach (var h in b.Pops.GroupBy(p => p.Hole)) { float free = 0f; foreach (var p in h) { Assert.GreaterOrEqual(p.At, free); free = p.At + p.Stay; } } foreach (var p in b.Pops) seen.Add(p.What); var twin = new BonkRules(); twin.Start(900, s); CollectionAssert.AreEqual(b.Pops, twin.Pops, "everybody sees the same"); } Assert.AreEqual(4, seen.Count);
        }
        [Test] public void HelmetsTakeTwoAndChicksHurt()
        {
            for (int s = 0; s < 50; s++) { var b = new BonkRules(); b.Start(0, s); foreach (var p in b.Pops.ToArray()) { double t = p.At + 0.05; int before = b.Score; var r = b.Hit(p.Hole, t); if (p.What == Critter.Helmet) { Assert.AreEqual(Bonk.Clang, r); Assert.AreEqual(before, b.Score); Assert.AreEqual(Bonk.Helmet, b.Hit(p.Hole, t + 0.1)); } else if (p.What == Critter.Chick) { Assert.AreEqual(Bonk.Chick, r); Assert.LessOrEqual(b.Score, before); } else Assert.Greater(b.Score, before); Assert.AreEqual(Bonk.Nothing, b.Hit(p.Hole, t + 0.15), "gone already"); } }
        }

        // ---- test your arms ------------------------------------------------------------------------------------------

        [Test] public void StrongerIsHigher()
        {
            int last = -1; for (float v = 0f; v < 14f; v += 0.05f) { int s = ArmsRules.Score(v); Assert.GreaterOrEqual(s, last); Assert.LessOrEqual(s, 999); Assert.IsNotEmpty(ArmsRules.Title(s)); last = s; } Assert.AreEqual(0, ArmsRules.Score(0.3f)); Assert.IsFalse(ArmsRules.Rings(ArmsRules.Score(5.9f))); Assert.IsTrue(ArmsRules.Rings(ArmsRules.Score(6.05f))); Assert.AreEqual(0, ArmsRules.Score(float.NaN)); Assert.AreEqual("TICKLE", ArmsRules.Title(0)); Assert.AreEqual("NOT NORMAL", ArmsRules.Title(999));
        }

        // ---- the two with a screen -------------------------------------------------------------------------------------

        /// <summary>Goes for the shrimp and avoids what is right in front of it, like most people.</summary>
        static int PlayEel(int seed, float dt, bool mad)
        {
            var e = new EelRules(); e.Start(seed); var dice = new System.Random(seed); float t = 0f; while (e.Running && t < 400f)
            {
                int hx = e.Head % LampScreen.W, hy = e.Head / LampScreen.W, sx = e.Shrimp % LampScreen.W, sy = e.Shrimp / LampScreen.W; (int x, int y)[] ways = { (Math.Sign(sx - hx), 0), (0, Math.Sign(sy - hy)), e.Way, (1, 0), (-1, 0), (0, 1), (0, -1) }; (int x, int y) go = (0, 0);
                if (mad) go = (dice.Next(3) - 1, dice.Next(3) - 1); else foreach (var w in ways) { if (w == (0, 0) || w == (-e.Way.x, -e.Way.y)) continue; int x = hx + w.x, y = hy + w.y; if (x < 0 || y < 0 || x >= LampScreen.W || y >= LampScreen.H || e.On(y * LampScreen.W + x)) continue; go = w; break; }
                e.Step(dt, go.x, go.y); t += dt; foreach (byte l in e.Lamps) Assert.Less(l, 12);
            }
            return e.Score;
        }
        [Test] public void TheEelCanBeFedForAWhile([Values(1f / 72, 1f / 120, 0.09f)] float dt)
        {
            var s = Enumerable.Range(0, 24).Select(i => PlayEel(i, dt, false)).ToArray(); TestContext.Progress.WriteLine($"MEASURE eel at {1f / dt:0} Hz: {s.Min()}..{s.Max()}, mean {s.Average():0}"); Assert.Greater(s.Average(), 15); Assert.Less(s.Max(), Machines.Of(MachineId.Eel).Most); for (int i = 0; i < 20; i++) PlayEel(i, dt, true);
        }
        [Test] public void AnEelLeftAloneSwimsIntoTheWall() { var e = new EelRules(); e.Start(1); var said = Beep.None; for (int i = 0; i < 1000; i++) said |= e.Step(1f / 72, 0f, 0f); Assert.IsFalse(e.Running); Assert.AreNotEqual(Beep.None, said & Beep.Over); }

        static BricksRules PlayBricks(int seed, float dt, float clumsy, float most)
        {
            var b = new BricksRules(); b.Start(seed); var dice = new System.Random(seed); float hand = 0f, aim = 0f, t = 0f, off = 0f; bool fell = false; while (b.Running && t < most)
            {
                if (b.Falling && !fell) off = (float)(dice.NextDouble() - 0.5) * clumsy; fell = b.Falling; if (fell) aim = b.BallX + off; hand = Mathf.MoveTowards(hand, aim / LampScreen.W * 2f - 1f, dt * 2.2f); b.Step(dt, hand, 0f); t += dt;
                Assert.That(b.BallX, Is.InRange(0f, (float)LampScreen.W)); Assert.That(b.BallY, Is.InRange(-2f, (float)LampScreen.H)); Assert.IsFalse(float.IsNaN(b.BallX + b.BallY)); Assert.GreaterOrEqual(b.BricksLeft, 0);
            }
            return b;
        }
        [Test] public void EveryWallCanBeBroken([Values(1f / 72, 1f / 120, 0.05f)] float dt)
        {
            var s = Enumerable.Range(0, 12).Select(i => PlayBricks(i, dt, 5.2f, 900f)).ToArray(); TestContext.Progress.WriteLine($"MEASURE bricks at {1f / dt:0} Hz: levels {string.Join(" ", s.Select(b => b.Level))}, points {string.Join(" ", s.Select(b => b.Score))}"); Assert.Greater(s.Max(b => b.Level), 1, "nobody ever gets past the first wall"); Assert.IsTrue(s.Any(b => !b.Running), "and somebody loses"); foreach (var b in s) Assert.Less(b.Score, Machines.Of(MachineId.Bricks).Most);
        }
        [Test] public void APerfectHandGetsThroughTheWallToo() { for (int s = 0; s < 8; s++) { var b = PlayBricks(s, 1f / 72, 0f, 240f); Assert.Greater(b.Level, 1, "straight up and down for ever, seed " + s); } }
        [Test] public void AHandThatDoesNothingLosesThreeBalls() { var b = new BricksRules(); b.Start(3); int lost = 0; for (int i = 0; i < 72 * 200 && b.Running; i++) if ((b.Step(1f / 72, 1f, 0f) & Beep.Lost) != 0) lost++; Assert.IsFalse(b.Running); Assert.AreEqual(3, lost); }

        // ---- the claw ------------------------------------------------------------------------------------------------

        /// <summary>Steers over the nearest toy, stops this far beside its middle, and drops.</summary>
        static int PlayClaw(int seed, float beside, float dt)
        {
            var c = new ClawRules(); c.Start(seed); Assert.AreEqual(ClawRules.Kinds, c.Toys.Count, "room for every toy"); var dice = new System.Random(seed); Vector2 off = Vector2.zero; int prizes = 0; float t = 0f; var step = ClawStep.Idle; while (c.Running && t < 120f)
            {
                if (c.Step == ClawStep.Steer && step != ClawStep.Steer) { float a = (float)dice.NextDouble() * 6.283f; off = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * beside; } step = c.Step; Vector2 push = Vector2.zero;
                if (step == ClawStep.Steer) { var near = c.Toys.Where(q => !q.Out).OrderBy(q => (q.At - ClawRules.Chute).sqrMagnitude).First(); Vector2 way = near.At + off - c.At; if (way.magnitude < 0.006f || c.Clock > 12f) c.Drop(); else push = way.magnitude > 0.05f ? way.normalized : way / 0.05f + way.normalized * 0.16f; }
                c.Tick(dt, push.x, push.y); t += dt; if (c.Prize >= 0) prizes++; foreach (var q in c.Toys) Assert.IsFalse(float.IsNaN(q.At.x)); Assert.LessOrEqual(Mathf.Abs(c.At.x), ClawRules.Wide + 1e-4f);
            }
            Assert.IsFalse(c.Running); Assert.AreEqual(c.Won, prizes); Assert.AreEqual(0, c.Left); return c.Won;
        }
        [Test] public void TheClawIsHonest()
        {
            for (int s = 0; s < 60; s++) Assert.AreEqual(3, PlayClaw(s, 0.012f, 1f / 72), "right over the middle always wins, seed " + s); double near = Enumerable.Range(0, 200).Average(s => PlayClaw(s, 0.050f, 1f / 72)), far = Enumerable.Range(0, 200).Average(s => PlayClaw(s, 0.095f, 1f / 72)); TestContext.Progress.WriteLine($"MEASURE claw: 5 cm beside {near:0.00} toys, 9.5 cm beside {far:0.00}"); Assert.Less(near, 2.2); Assert.Less(far, near);
            for (int s = 0; s < 20; s++) Assert.AreEqual(PlayClaw(s, 0.06f, 1f / 72), PlayClaw(s, 0.06f, 1f / 72), "no dice"); var idle = new ClawRules(); idle.Start(1); for (int i = 0; i < 72 * 90; i++) idle.Tick(1f / 72, 0f, 0f); Assert.IsFalse(idle.Running, "it does not wait for ever");
        }

        // ---- the drums -----------------------------------------------------------------------------------------------

        static Song Test_() { var n = new List<int>(); for (int i = 0; i < 100; i++) n.Add((1000 + i * 400) * 4 + i % 4); return new Song { id = "t", length = 43f, notes = n.ToArray() }; }
        static BeatRules PlayBeat(Song s, float shaky, float asleep, int seed)
        {
            var b = new BeatRules(); b.Start(s); var dice = new System.Random(seed); var hits = new List<(float t, int lane)>(); for (int i = 0; i < s.notes.Length; i++) if (dice.NextDouble() >= asleep) { double u = Math.Sqrt(-2 * Math.Log(1 - dice.NextDouble())) * Math.Cos(6.283 * dice.NextDouble()); hits.Add((s.At(i) + (float)u * shaky, s.Lane(i))); } hits.Sort(); int k = 0; for (float t = 0f; b.Running; t += 1f / 72) { while (k < hits.Count && hits[k].t <= t) { b.Strike(hits[k].lane, hits[k].t, out _); k++; } b.Advance(t); } return b;
        }
        [Test] public void DrummingOnTheBeatPays()
        {
            var s = Test_(); var best = PlayBeat(s, 0f, 0f, 1); Assert.AreEqual(BeatRules.Most(s), best.Score); Assert.AreEqual(100, best.BestRow); Assert.AreEqual(100, best.Judged[(int)Judge.Perfect]); var some = PlayBeat(s, 0.05f, 0.08f, 2); var bad = PlayBeat(s, 0.14f, 0.35f, 3); Assert.Less(some.Score, best.Score); Assert.Less(bad.Score, some.Score); Assert.Greater(bad.Score, 0); foreach (var b in new[] { best, some, bad }) Assert.AreEqual(100, b.Judged.Sum() + b.Missed, "every note counts once");
            var mash = new BeatRules(); mash.Start(s); int none = 0; for (float t = 0f; mash.Running; t += 1f / 72) { if (mash.Strike((int)(t * 72) % 4, t, out _) == Judge.None) none++; mash.Advance(t); } Assert.Greater(none, 1000); Assert.Less(mash.Score, best.Score * 0.75f, "hammering everything all the time");
        }

        // ---- money ---------------------------------------------------------------------------------------------------

        [Test] public void MachinesPayLittleAndNeverMoreForLess()
        {
            for (var m = MachineId.Hoops; m < MachineId.Count; m++) { int last = 0; for (int s = 0; s <= Machines.Of(m).Great * 2; s += Math.Max(1, Machines.Of(m).Great / 500)) { int p = Machines.Pay(m, s); Assert.GreaterOrEqual(p, last, m + " at " + s); last = p; } Assert.LessOrEqual(last, 24); Assert.AreEqual(0, Machines.Pay(m, 0)); Assert.IsNotEmpty(Machines.Of(m).Name); Assert.Less(Machines.Of(m).Decent, Machines.Of(m).Great); Assert.LessOrEqual(Machines.Of(m).Great, Machines.Of(m).Most); }
            Assert.IsFalse(Machines.Believable(MachineId.Hoops, 100, 5f), "too quick"); Assert.IsFalse(Machines.Believable(MachineId.Hoops, 5000, 45f), "too much"); Assert.IsTrue(Machines.Believable(MachineId.Hoops, 60, 45f)); Assert.IsFalse(Machines.Believable(MachineId.Count, 1, 45f));
        }

        // ---- in a room -----------------------------------------------------------------------------------------------

        static RoomTests.Net Plaza(params string[] names)
        {
            var w = RoomTests.Net.World(); w.maps = w.maps.Concat(new[] { new Larpilla.Room.WorldFacts.Map { name = "Lake", min = new Vector3(-400, -5, -60), max = new Vector3(-150, 60, 60), spawns = new[] { new Vector3(-260, 1, 0) } }, new Larpilla.Room.WorldFacts.Map { name = "Plaza", min = new Vector3(60, -5, -60), max = new Vector3(280, 60, 60), spawns = new[] { new Vector3(100, 1, 5) } } }).ToArray();
            var n = new RoomTests.Net(world: w); foreach (string s in names) n.Join(s); n.Run(1f); foreach (var p in n.Peers) p.Client.Go(Larpilla.Room.Places.Plaza); n.Run(2f); n.Loss = 0f; return n;
        }
        [Test] public void OneMachineOnePlayer()
        {
            var n = Plaza("ANNA", "BOB", "CARL"); var (a, b, c) = (n.Peers[0], n.Peers[1], n.Peers[2]); int hoop = Machines.Index(MachineId.Hoops, 1); var seen = new List<string>(); b.Client.MachineSeen += (who, m, act, with) => { if (who.Slot != b.Client.Slot) seen.Add($"{who.Name} {m} {act} {with.Length}"); };
            a.Client.Machine(hoop, MachineAct.Begin, 77); n.Run(0.3f); CollectionAssert.AreEqual(new[] { $"ANNA {hoop} Begin 4" }, seen); b.Client.Machine(hoop, MachineAct.Begin, 78); n.Run(0.3f); Assert.AreEqual($"ANNA {hoop} Busy 0", seen.Last()); b.Client.Machine(hoop, MachineAct.Score, 50); b.Client.Machine(hoop, MachineAct.End, 50); n.Run(0.3f); Assert.AreEqual(0, a.Client.ScoreOf(b.Client.Slot, MachineId.Hoops), "not theirs to finish");
            for (int i = 0; i < 46; i++) { a.Client.Machine(hoop, MachineAct.Move, new byte[] { 1, 2, 3 }); n.Run(1f); } a.Client.Machine(hoop, MachineAct.Score, 40); a.Client.Machine(hoop, MachineAct.End, 42); n.Run(0.4f); Assert.AreEqual(42, b.Client.ScoreOf(a.Client.Slot, MachineId.Hoops)); Assert.AreEqual(42, a.Client.ScoreOf(a.Client.Slot, MachineId.Hoops)); Assert.IsTrue(seen.Count(q => q.Contains("Move 3")) > 40); Assert.AreEqual($"ANNA {hoop} End 4", seen.Last());
            b.Client.Machine(hoop, MachineAct.Begin, 1); n.Run(0.3f); Assert.AreEqual($"ANNA {hoop} End 4", seen.Last(), "free again, nobody says busy"); var late = n.Join("DORA"); n.Run(1f); Assert.AreEqual(42, late.Client.ScoreOf(a.Client.Slot, MachineId.Hoops)); int slot = a.Client.Slot; n.Host.Drop(a.Id); n.Run(1f); Assert.AreEqual(0, c.Client.ScoreOf(slot, MachineId.Hoops));
        }
        [Test] public void NobodyIsBelievedWhatCannotBe()
        {
            var n = Plaza("CHEAT", "WATCHER"); var (a, b) = (n.Peers[0], n.Peers[1]); int m = Machines.Index(MachineId.Bonk, 0); a.Client.Machine(m, MachineAct.End, 900); n.Run(0.3f); Assert.AreEqual(0, b.Client.ScoreOf(a.Client.Slot, MachineId.Bonk), "never began"); a.Client.Machine(m, MachineAct.Begin, 1); n.Run(2f); a.Client.Machine(m, MachineAct.End, 900); n.Run(0.3f); Assert.AreEqual(0, b.Client.ScoreOf(a.Client.Slot, MachineId.Bonk), "two seconds");
            a.Client.Machine(m, MachineAct.Begin, 1); n.Run(41f); a.Client.Machine(m, MachineAct.End, 99999); n.Run(0.3f); Assert.AreEqual(0, b.Client.ScoreOf(a.Client.Slot, MachineId.Bonk), "more than there are crabs"); a.Client.Machine(m, MachineAct.Begin, 1); n.Run(41f); a.Client.Machine(m, MachineAct.End, -5); n.Run(0.3f); Assert.AreEqual(0, b.Client.ScoreOf(a.Client.Slot, MachineId.Bonk)); Assert.IsTrue(n.Host.Log.Any(l => l.Contains("hard to believe"))); Assert.IsNull(a.Kicked, "a wrong score is no crime");
        }
        [Test] public void AMachineIsFreeWhenItsPlayerWandersOff()
        {
            var n = Plaza("ANNA", "BOB"); var (a, b) = (n.Peers[0], n.Peers[1]); int m = Machines.Index(MachineId.Eel, 0), busy = 0; b.Client.MachineSeen += (_, _, act, _) => { if (act == MachineAct.Busy) busy++; }; a.Client.Machine(m, MachineAct.Begin, 5); n.Run(1f); b.Client.Machine(m, MachineAct.Begin, 6); n.Run(0.3f); Assert.AreEqual(1, busy); n.Run(9f); b.Client.Machine(m, MachineAct.Begin, 6); n.Run(0.3f); Assert.AreEqual(1, busy); a.Client.Machine(m, MachineAct.Begin, 7); int hers = 0; a.Client.MachineSeen += (_, _, act, _) => { if (act == MachineAct.Busy) hers++; }; n.Run(0.3f); Assert.AreEqual(1, hers); b.Client.Go(Larpilla.Room.Places.Home); n.Run(2f); a.Client.Machine(m, MachineAct.Begin, 8); n.Run(0.3f); Assert.AreEqual(1, hers, "he went home");
        }
        [Test] public void EverybodyNearHearsTheBand()
        {
            var n = Plaza("PLAYER", "NEAR", "FAR"); var (a, b, c) = (n.Peers[0], n.Peers[1], n.Peers[2]); var near = new List<(Instrument on, int key, float hard)>(); int far = 0, own = 0; b.Client.Noted += (who, on, key, hard) => { Assert.AreEqual("PLAYER", who.Name); near.Add((on, key, hard)); }; c.Client.Noted += (_, _, _, _) => far++; a.Client.Noted += (_, _, _, _) => own++;
            c.Client.Go(Larpilla.Room.Places.Home); n.Run(2f); a.Client.Note(Instrument.Piano, 24, 0.5f); a.Client.Note(Instrument.Gong, 0, 1f); a.Client.Note(Instrument.Gong, 1, 1f); a.Client.Note(Instrument.Count, 0, 1f); n.Run(0.4f); Assert.AreEqual(2, near.Count); Assert.AreEqual((Instrument.Piano, 24), (near[0].on, near[0].key)); Assert.AreEqual(0.5f, near[0].hard, 0.01f); Assert.AreEqual(0, far, "home is another map"); Assert.AreEqual(0, own);
            near.Clear(); for (int i = 0; i < 400; i++) { a.Client.Note(Instrument.Drums, i % 6, 1f); if (i % 4 == 3) n.Run(0.02f); } n.Run(0.4f); Assert.Less(near.Count, 90, "a wall of noise"); Assert.Greater(near.Count, 30); Assert.IsNull(a.Kicked);
        }
    }
}
