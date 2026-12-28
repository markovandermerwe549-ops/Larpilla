using System;
using System.Collections;
using System.Linq;
using Larpilla.Arcade;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.Room;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Plays every machine in the arcade in the running game, with two hands that move like hands, and then goes up to the band.</summary>
    public sealed class ArcadePlayTests
    {
        static LocalPlayer P => LocalPlayer.Instance; [TearDown] public void Restore() { if (P != null && P.Body != null) P.Body.GravityScale = 1f; new FishingPlayTests().Restore(); }
        static T Find<T>(MachineId kind, int which = 0) where T : ArcadeMachine => (T)ArcadeMachine.All.First(m => m.index == Machines.Index(kind, which));
        static Vector3 In(Component m, float x, float y, float z) => m.transform.TransformPoint(Larpilla.UI.UiKit.At(new Vector3(x, y, z)));
        /// <summary>On the step in front of a machine, as heavy as anybody.</summary>
        static IEnumerator Stand(Puppet me, Component m, float back = 0.34f, float floor = 0.40f) { me.Rest(0); me.Rest(1); me.Grip(0, false); me.Grip(1, false); P.Teleport(In(m, 0f, floor + 0.56f, back), Quaternion.LookRotation(-m.transform.forward).eulerAngles.y); P.Body.Velocity = Vector3.zero; yield return new WaitForSeconds(0.5f); Vector3 at = In(m, 0f, floor + 0.51f, back); Assert.Less((P.Body.HeadPosition - at).magnitude, 0.12f, $"{m.name}: stands on its step, at {P.Body.HeadPosition - at} from where it should"); }
        static void Shoot(Component m, string name, float x = 0.9f, float y = 1.25f, float z = 1.5f, float ty = 0.9f, float tz = -0.4f, float fov = 62f) => FishingPlayTests.Shoot("arc_" + name, In(m, x, y, z), In(m, 0f, ty, tz), fov);
        static IEnumerator Enter(Puppet me) { yield return FishingPlayTests.Begin(me); yield return FishingPlayTests.To(Places.Plaza); Assert.AreEqual(12, ArcadeMachine.All.Count); Assert.AreEqual(12, ArcadeMachine.All.Select(m => m.index).Distinct().Count()); }

        [UnityTest, Timeout(300000)]
        public IEnumerator HoopsAreThrownAndCounted()
        {
            var me = new Puppet { Headset = true }; yield return Enter(me); yield return new WaitForSeconds(0.6f); P.Teleport(In(Find<HoopsMachine>(MachineId.Hoops), 5f, 0.75f, -0.25f), 0f); yield return new WaitForSeconds(0.5f); P.Teleport(In(Find<HoopsMachine>(MachineId.Hoops, 1), -5f, 0.75f, -0.25f), 0f); yield return new WaitForSeconds(0.7f); for (int w = 0; w < 2; w++) for (int i = 0; i < 3; i++) { Vector3 b = Find<HoopsMachine>(MachineId.Hoops, w).BallAt(i); Assert.IsTrue(Mathf.Abs(b.x) < 0.7f && b.z > -2.4f && b.z < 0.1f && b.y > 0.3f && b.y < 1f, $"ball {i} of machine {w} was knocked away by somebody who was only put somewhere else: {b}"); } var h = Find<HoopsMachine>(MachineId.Hoops); yield return Stand(me, h, 0.42f); int over = 0, final = 0, baskets = 0; ArcadeMachine.Finished += (m, s) => { if (m == h) { over++; final = s; baskets = h.Rules.Baskets; } }; float until = Time.time + 75f; bool shot = false; int throws = 0; long bux = Savings.Career.Bank.Balance;
            while (over == 0 && Time.time < until)
            {
                int ball = Enumerable.Range(0, 3).Where(i => h.BallAt(i).z > -0.75f && h.BallAt(i).z < 0.1f && h.BallAt(i).y < 0.9f).DefaultIfEmpty(-1).First(); if (ball < 0) { yield return null; continue; } Vector3 at = h.BallAt(ball), to = In(h, at.x, at.y + 0.03f, at.z); Quaternion q = Quaternion.LookRotation(-h.transform.forward); me.Grip(1, false); Vector3 from = P.Body.Right.Target; for (float k = 0f; k < 1f; k += Time.deltaTime / 0.18f) { me.Put(1, Vector3.Lerp(from, In(h, h.BallAt(ball).x, h.BallAt(ball).y + 0.02f, h.BallAt(ball).z), k), q); yield return null; } me.Grip(1, true); yield return null; yield return null; if (!h.Mine) { me.Grip(1, false); yield return null; continue; }
                // back to the shoulder, then up and away, letting go on the way
                Vector3 a = In(h, 0.12f, 0.75f, 0.30f), ring = h.RingAt; Vector3 start = P.Body.Right.Target; for (float k = 0f; k < 1f; k += Time.deltaTime / 0.15f) { me.Put(1, Vector3.Lerp(start, a, k), q); yield return null; } Vector3 v = new Vector3(ring.x - 0.12f, 0f, 0f) * 1.2f + new Vector3(0f, 3.75f, -2.95f); float t0 = Time.time; while (Time.time - t0 < 0.13f) { me.Put(1, a + h.transform.TransformDirection(Larpilla.UI.UiKit.At(v)) * (Time.time - t0), q); yield return null; } me.Grip(1, false); for (int i = 0; i < 2; i++) { me.Put(1, a + h.transform.TransformDirection(Larpilla.UI.UiKit.At(v)) * (Time.time - t0), q); yield return null; } throws++; if (!shot && throws == 2) { shot = true; yield return new WaitForSeconds(0.35f); Shoot(h, "hoops", 1.5f, 1.5f, 1.6f, 1.2f, -1.2f); } yield return new WaitForSeconds(0.15f);
            }
            Debug.Log($"ARC hoops: {throws} throws, {baskets} in, {final} points"); Assert.AreEqual(1, over, "the clock never ran out"); Assert.Greater(throws, 8); Assert.Greater(baskets, 1, "nothing goes in"); Assert.AreEqual(final, Savings.Career.ScoreOf("Hoops").best); Assert.AreEqual(1, Savings.Career[Stat.Games]); Assert.AreEqual(baskets, Savings.Career[Stat.Baskets]); Assert.Greater(Savings.Career.Bank.Balance, bux); Assert.AreEqual(final, Table.Client.ScoreOf(Table.Client.Slot, MachineId.Hoops)); Shoot(h, "hoops_over", 0.2f, 1.2f, 1.2f, 1.7f, -2f, 70f);
        }

        static IEnumerator Down(Puppet me, int h, Vector3 over, Vector3 on, float high, float pace) { Quaternion q = Quaternion.LookRotation(Vector3.down, Vector3.forward); Vector3 from = h == 0 ? P.Body.Left.Target : P.Body.Right.Target; float far = (over + Vector3.up * high - from).magnitude; for (float k = 0f; k < 1f; k += Time.deltaTime * 5f / Mathf.Max(far, 0.05f)) { me.Put(h, Vector3.Lerp(from, over + Vector3.up * high, k), q); yield return null; } me.Put(h, over + Vector3.up * high, q); yield return null; for (float y = high; y > -0.02f; y -= Time.deltaTime * pace) { me.Put(h, on + Vector3.up * y, q); yield return null; } me.Put(h, on, q); yield return null; for (float y = 0f; y < high; y += Time.deltaTime * pace) { me.Put(h, on + Vector3.up * y, q); yield return null; } }

        [UnityTest, Timeout(300000)]
        public IEnumerator CrabsAreBonkedAndThePadIsHit()
        {
            var me = new Puppet { Headset = true }; yield return Enter(me); var b = Find<BonkMachine>(MachineId.Bonk); yield return Stand(me, b, 0.26f); int over = 0; ArcadeMachine.Finished += (m, _) => { if (m == b) over++; }; Assert.IsTrue(b.Begin(11)); float until = Time.time + 60f; int hits = 0; while (over == 0 && Time.time < until)
            {
                float t = b.Rules.Time(Time.timeAsDouble); int hole = Enumerable.Range(0, 9).Where(i => b.Rules.Up(i, t) >= 0 && b.Rules.Pops[b.Rules.Up(i, t)].What != Critter.Chick && t < b.Rules.Pops[b.Rules.Up(i, t)].At + b.Rules.Pops[b.Rules.Up(i, t)].Stay - 0.25f).DefaultIfEmpty(-1).First(); if (hole < 0) { yield return null; continue; } Vector3 at = b.HoleAt(hole); yield return Down(me, 1, at, at + Vector3.up * 0.05f, 0.20f, 4f); if (hits++ == 6) Shoot(b, "bonk", 0.55f, 1.25f, 0.75f, 0.62f, -0.45f);
            }
            Debug.Log($"ARC bonk: {b.Rules.Bonked} bonked, {b.Rules.Score} points of {b.Rules.Perfect()}"); Assert.AreEqual(1, over); Assert.Greater(b.Rules.Bonked, 8); Assert.AreEqual(b.Rules.Score, Savings.Career.ScoreOf("Bonk").best); Assert.AreEqual(b.Rules.Bonked, Savings.Career[Stat.Bonked]);

            var a = Find<ArmsMachine>(MachineId.Arms); yield return Stand(me, a, 0.30f, 0f); int score = -1; ArcadeMachine.Finished += (m, s) => { if (m == a) score = s; }; yield return Down(me, 1, a.PadTop, a.PadTop + Vector3.down * 0.03f, 0.75f, 7f); yield return new WaitForSeconds(0.35f); Shoot(a, "arms", 1.4f, 1.4f, 1.9f, 1.7f, -0.6f, 74f); until = Time.time + 4f; while (score < 0 && Time.time < until) yield return null; Debug.Log("ARC arms: " + score); Assert.Greater(score, 620); Assert.AreEqual(score, Savings.Career.ScoreOf("Arms").best); yield return Down(me, 1, a.PadTop, a.PadTop + Vector3.down * 0.03f, 0.5f, 1.4f); int first = score; score = -1; until = Time.time + 4f; while (score < 0 && Time.time < until) yield return null; Assert.Greater(score, 20); Assert.Less(score, first, "a soft one counts less");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BricksBreakAndTheEelEats()
        {
            var me = new Puppet { Headset = true }; yield return Enter(me); var b = Find<ScreenMachine>(MachineId.Bricks); yield return Stand(me, b, 0.32f); yield return me.Press(b.StartButton.Root.transform); me.Rest(1); Assert.IsTrue(b.Mine, "START starts"); var g = (BricksRules)b.Game; Quaternion q = Quaternion.LookRotation(-b.transform.forward); int full = g.BricksLeft; float until = Time.time + 25f; bool shot = false; while (b.Mine && Time.time < until && full - g.BricksLeft < 14) { float x = (g.BallX + Mathf.Sin(Time.time * 2.3f) * 1.4f) / LampScreen.W * 2f - 1f; me.Put(1, In(b, -0.02f + Mathf.Clamp(x, -1f, 1f) * 0.20f, 0.616f, -0.125f), q); if (!shot && full - g.BricksLeft > 5) { shot = true; Shoot(b, "bricks", 0.30f, 1.10f, 0.42f, 0.86f, -0.3f, 58f); } yield return null; }
            Debug.Log($"ARC bricks: {full - g.BricksLeft} broken, {g.Score} points, {g.Lives} lives"); Assert.Greater(full - g.BricksLeft, 8, "the paddle follows the hand"); yield return me.Press(b.StartButton.Root.transform); Assert.IsFalse(b.Mine, "STOP stops"); Assert.AreEqual(g.Score, b.Shown); Assert.Greater(Savings.Career[Stat.BricksBroken], 8);

            var e = Find<ScreenMachine>(MachineId.Eel); yield return Stand(me, e, 0.32f); yield return me.Press(e.StartButton.Root.transform); Assert.IsTrue(e.Mine); var r = (EelRules)e.Game; until = Time.time + 60f; while (e.Mine && Time.time < until && r.Score < 3)
            {
                int hx = r.Head % LampScreen.W, hy = r.Head / LampScreen.W, sx = r.Shrimp % LampScreen.W, sy = r.Shrimp / LampScreen.W; (int x, int y)[] ways = { (Math.Sign(sx - hx), 0), (0, Math.Sign(sy - hy)), r.Way, (1, 0), (-1, 0), (0, 1), (0, -1) }; (int x, int y) go = (0, 0); foreach (var w in ways) { if (w == (0, 0) || w == (-r.Way.x, -r.Way.y)) continue; int x = hx + w.x, y = hy + w.y; if (x < 0 || y < 0 || x >= LampScreen.W || y >= LampScreen.H || r.On(y * LampScreen.W + x)) continue; go = w; break; }
                me.Put(0, In(e, -0.13f + go.x * 0.06f, 0.655f, -0.12f - go.y * 0.06f), q); yield return null;
            }
            Shoot(e, "eel", 0.30f, 1.10f, 0.42f, 0.86f, -0.3f, 58f); Debug.Log("ARC eel: " + r.Score); Assert.GreaterOrEqual(r.Score, 3, "the stick steers"); Assert.AreEqual(r.Score, Savings.Career[Stat.Shrimps]); P.Teleport(In(e, 0f, 1f, 7f), 0f); yield return new WaitForSeconds(0.4f); Assert.IsFalse(e.Mine, "whoever walks away has finished"); Assert.AreEqual(r.Score, Savings.Career.ScoreOf("Eel").best);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator DrumsKeepTimeAndTheClawIsHonest()
        {
            var me = new Puppet { Headset = true }; yield return Enter(me); var b = Find<BeatMachine>(MachineId.Beat); yield return Stand(me, b, 0.30f); Assert.AreEqual(2, b.Picks.Length); yield return me.Press(b.Picks[0].Root.transform); Assert.IsTrue(b.Mine, "the button with the song starts it"); var s = BeatMachine.Songs.songs[0]; Quaternion q = Quaternion.LookRotation(Vector3.down, -b.transform.forward); float until = Time.time + 34f; bool shot = false;
            while (b.Mine && Time.time < until && b.Clock < 21.0)
            {   // each hand looks after two drums: up before the note, down on it
                float t = (float)b.Clock; for (int h = 0; h < 2; h++) { int next = Enumerable.Range(0, s.notes.Length).Where(i => !b.Rules.Done(i) && s.At(i) > t - 0.06f && s.Lane(i) / 2 == h).DefaultIfEmpty(-1).First(); if (next < 0) continue; float d = s.At(next) - t; me.Put(h, b.DrumAt(s.Lane(next)) + Vector3.up * Mathf.Clamp(0.052f + d * 2.4f, -0.01f, 0.24f), q); } if (!shot && t > 12f) { shot = true; Shoot(b, "beat", 0.95f, 1.35f, 1.05f, 1.0f, -0.6f, 66f); } yield return null;
            }
            int all = b.Rules.Judged.Sum(), good = b.Rules.Judged[2] + b.Rules.Judged[3]; Debug.Log($"ARC beat: {b.Rules.Judged[3]} perfect, {b.Rules.Judged[2]} good, {b.Rules.Judged[1]} late, {b.Rules.Missed} missed, {b.Rules.Score} points at {b.Clock:0.0} s"); Assert.Greater(b.Clock, 15.0, "the song runs"); Assert.Greater(good, 10); Assert.Greater(all, b.Rules.Missed); P.Teleport(In(b, 0f, 1f, 7f), 0f); yield return new WaitForSeconds(0.3f); Assert.IsFalse(b.Mine);

            var c = Find<ClawMachine>(MachineId.Claw); yield return Stand(me, c, 0.46f); yield return me.Press(c.Knob_.Root.transform); Assert.IsTrue(c.Mine); int over = 0, won = 0; ArcadeMachine.Finished += (m, n) => { if (m == c) { over++; won = n; } }; Quaternion f = Quaternion.LookRotation(-c.transform.forward); until = Time.time + 80f; bool pushed = false; while (over == 0 && Time.time < until)
            {
                var r = c.Rules; if (r.Step != ClawStep.Steer) { pushed = false; me.Rest(0); yield return null; continue; } var goal = r.Toys.Where(x => !x.Out).OrderBy(x => (x.At - ClawRules.Chute).sqrMagnitude).First(); Vector2 way = goal.At - r.At; if (way.magnitude > 0.012f && r.Clock < 16f) { Vector2 push = way.magnitude > 0.06f ? way.normalized : way.normalized * Mathf.Max(0.22f, way.magnitude / 0.06f); me.Put(0, In(c, -0.20f + push.x * 0.06f, 0.642f, 0.07f - push.y * 0.06f), f); yield return null; }
                else if (!pushed) { pushed = true; me.Put(0, In(c, -0.20f, 0.642f, 0.07f), f); yield return me.Press(c.Knob_.Root.transform); if (r.Left == 3) { yield return new WaitForSeconds(1.2f); Shoot(c, "claw", 0.75f, 1.35f, 0.75f, 0.95f, -0.45f, 60f); } } else yield return null;
            }
            Debug.Log($"ARC claw: {won} toys"); Assert.AreEqual(1, over); Assert.AreEqual(3, won, "right over the middle always wins"); Assert.AreEqual(3, Savings.Career[Stat.ToysWon]); var shelf = UnityEngine.Object.FindAnyObjectByType<ToyShelf>(); P.Teleport(In(shelf, 0f, 0.4f, 1.6f), 0f); yield return new WaitForSeconds(1.4f); Assert.AreEqual(Savings.Career[Stat.ToyKinds], shelf.Shown); FishingPlayTests.Shoot("arc_shelf", In(shelf, 0.5f, 0.75f, 1.9f), In(shelf, 0f, 0.62f, 0f), 58f);
            var board = UnityEngine.Object.FindAnyObjectByType<ArcadeBoard>(); P.Teleport(In(board, 0f, -0.6f, 3f), 0f); yield return new WaitForSeconds(1.3f); FishingPlayTests.Shoot("arc_board", In(board, 0f, 0f, 2.3f), board.transform.position, 60f); StringAssert.Contains("3", board.Lines);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EveryKeyOfTheBandSounds()
        {
            var me = new Puppet { Headset = true }; yield return Enter(me); Assert.AreEqual(4, BandInstrument.All.Count); foreach (var band in BandInstrument.All.OrderBy(x => x.kind))
            {
                yield return Stand(me, band, 0.36f, 0.34f); Assert.AreEqual(Machines.Keys(band.kind), band.Keys); int heard = 0; Quaternion q = Quaternion.LookRotation(-band.transform.forward); Vector3 reach = q * Quaternion.Euler(-12f, 0f, 0f) * new Vector3(0f, 0f, 0.30f);
                for (int k = 0; k < band.Keys; k++)
                {
                    Vector3 at = band.KeyAt(k); if (band.kind == Instrument.Gong) { Vector3 big = q * Quaternion.Euler(-12f, 0f, 0f) * new Vector3(0f, 0f, 0.33f); for (float z = 0.25f; z > -0.03f; z -= Time.deltaTime * 2f) { me.Put(1, at + band.transform.forward * z - big, q); yield return null; } yield return null; yield return null; }
                    else if (band.kind == Instrument.Piano) { Vector3 key = at + band.transform.forward * 0.03f; me.Reach(1, key + Vector3.up * 0.05f, (Vector3.down * 0.5f - band.transform.forward).normalized, Vector3.up, 3f); yield return me.Arrive(1); me.Reach(1, key + Vector3.down * 0.012f, (Vector3.down * 0.5f - band.transform.forward).normalized, Vector3.up, 0.9f); yield return me.Arrive(1); }
                    else { for (float y = 0.10f; y > -0.03f; y -= Time.deltaTime * 1.6f) { me.Put(1, at + Vector3.up * y - reach, q); yield return null; } yield return null; yield return null; } if (band.Lit(k) > 0f) heard++; if (k == band.Keys / 2) FishingPlayTests.Shoot("arc_" + band.kind.ToString().ToLower(), In(band, 0.8f, 1.35f, 0.9f), In(band, 0f, 0.6f, -0.25f), 60f); if (band.kind == Instrument.Piano) { me.Reach(1, at + Vector3.up * 0.05f, (Vector3.down * 0.5f - band.transform.forward).normalized, Vector3.up, 3f); yield return me.Arrive(1); } else { me.Put(1, at + Vector3.up * 0.15f + band.transform.forward * 0.2f - reach, q); yield return null; yield return null; }
                }
                Debug.Log($"ARC {band.kind}: {heard} of {band.Keys}"); Assert.AreEqual(band.Keys, heard, band.kind + " has keys that cannot be played");
            }
            yield return new WaitForSeconds(1.3f); Assert.Greater(Savings.Career[Stat.NotesPlayed], 20);
        }
    }
}
