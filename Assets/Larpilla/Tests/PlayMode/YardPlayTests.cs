using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.Training;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>The training yard in the running game: every bell, every demonstration, and a timed run with its ghost.</summary>
    public sealed class YardPlayTests
    {
        static LocalPlayer P => LocalPlayer.Instance; readonly List<(int bell, bool mine)> rang = new List<(int, bool)>(); void Hear(TrainingBell b, bool mine) => rang.Add((b.index, mine));
        [SetUp] public void Listen() { rang.Clear(); TrainingBell.Rang += Hear; }
        [TearDown] public void Restore() { TrainingBell.Rang -= Hear; if (P != null && P.Body != null) P.Body.GravityScale = 1f; new FishingPlayTests().Restore(); }

        [UnityTest, Timeout(240000)]
        public IEnumerator EveryBellRingsAndTeaches()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); yield return FishingPlayTests.To(Places.Plaza); var c = Savings.Career; var bells = TrainingBell.All.OrderBy(b => b.index).ToArray(); Assert.AreEqual(8, bells.Length); CollectionAssert.AreEqual(Enumerable.Range(0, 8), bells.Select(b => b.index)); Assert.AreEqual(8, Object.FindObjectsByType<DrillSign>(FindObjectsSortMode.None).Length); P.Body.GravityScale = 0f;
            foreach (var b in bells)
            {   // hang in the air in front of it, whichever side is free, and slap it
                Vector3 at = b.Middle; Vector3 side = new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back }.First(d => !UnityEngine.Physics.CheckCapsule(at + d * 0.62f + Vector3.down * 0.1f, at + d * 0.62f + Vector3.down * 0.5f, 0.24f, Larpilla.Layers.Solid, QueryTriggerInteraction.Ignore)); me.Rest(0); me.Rest(1); P.Teleport(at + side * 0.62f + Vector3.down * 0.12f, Quaternion.LookRotation(-side).eulerAngles.y); P.Body.Velocity = Vector3.zero; yield return new WaitForSeconds(0.25f);
                Assert.IsFalse(c.Knows(b.index)); int before = rang.Count(r => r.mine); long bux = c.Bank.Balance; me.Reach(1, at - side * 0.05f, -side, Vector3.up, 4f); float until = Time.time + 2f; while (rang.Count(r => r.mine) == before && Time.time < until) yield return null; Assert.Greater(rang.Count(r => r.mine), before, b.move + " does not ring"); Assert.AreEqual(b.index, rang.Last(r => r.mine).bell); Assert.IsTrue(c.Knows(b.index)); Assert.GreaterOrEqual(c.Bank.Balance, bux + 30); yield return null; Assert.Greater(Quaternion.Angle(b.bell.localRotation, Quaternion.identity), 0.5f, "it swings"); me.Rest(1);
            }
            Assert.AreEqual(8, c[Stat.BellsKnown]); P.Body.GravityScale = 1f; var sign = Object.FindObjectsByType<DrillSign>(FindObjectsSortMode.None).First(s => s.index == 0); FishingPlayTests.Shoot("yard_sign", sign.transform.position + sign.transform.forward * 1.7f, sign.transform.position, 52f);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheCoachDoesEveryExerciseAndRingsItsBell()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); yield return FishingPlayTests.To(Places.Plaza); var coach = Object.FindAnyObjectByType<Coach>(); Assert.IsNotNull(coach); Assert.AreEqual(8, coach.Films); P.Body.GravityScale = 0f; var signs = Object.FindObjectsByType<DrillSign>(FindObjectsSortMode.None).OrderBy(s => s.index).ToArray();
            foreach (var s in signs)
            {
                P.Teleport(s.transform.position + s.transform.forward * 1.3f + Vector3.up * 0.1f, Quaternion.LookRotation(-s.transform.forward).eulerAngles.y); P.Body.Velocity = Vector3.zero; float until = Time.time + 3f; while (coach.Showing != s.index && Time.time < until) yield return null; Assert.AreEqual(s.index, coach.Showing, s.move); Assert.IsTrue(coach.ape.eyes.enabled); rang.Clear();
                until = Time.time + 11f; bool shot = false; var bell = TrainingBell.All.First(b => b.index == s.index); while (!rang.Contains((s.index, false)) && Time.time < until) { if (!shot && coach.Seconds > 1.6f) { shot = true; Vector3 ape = coach.ape.Pose.Head; Vector3 from = Vector3.Lerp(ape, bell.Middle, 0.4f); FishingPlayTests.Shoot("coach_" + s.index, from + (s.transform.position + s.transform.forward * 1.2f - from).normalized * 3.6f + Vector3.up * 0.7f, from, 62f); } yield return null; }
                Assert.IsTrue(rang.Contains((s.index, false)), "the coach never rang the bell of " + s.move); Assert.IsFalse(Savings.Career.Knows(s.index), "watching is not doing");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ATimedRunWithMedalBoardAndGhost()
        {
            var me = new Puppet { Headset = true }; yield return FishingPlayTests.Begin(me); yield return FishingPlayTests.To(Places.Plaza); var c = Savings.Career; var yard = RunYard.Here; Assert.IsNotNull(yard); var course = CourseBook.Shipped.Find("fountain"); Assert.AreEqual(4, CourseBook.Shipped.All.Length); System.IO.File.Delete(System.IO.Path.Combine(Application.persistentDataPath, "ghost_fountain.bin")); int done = 0, ms = 0; RunResult last = default; yard.Finished += (k, t, r) => { done++; ms = t; last = r; Assert.AreEqual(course, k); };
            IEnumerator Lap(float speed, string shot)
            {
                P.Body.GravityScale = 0f; P.Teleport(course.start + Vector3.up * 0.75f, 0f); P.Body.Velocity = Vector3.zero; yield return new WaitForSeconds(0.6f); Assert.AreEqual(course, yard.Course); Assert.IsFalse(yard.Eyes.Running); Assert.AreEqual(course, yard.Eyes.Course); if (shot != null) FishingPlayTests.Shoot(shot, course.start + new Vector3(3.4f, 2.0f, 4.2f), course.start + new Vector3(0f, 0.9f, -2.5f), 70f);
                int before = done; float until = Time.time + 60f; while (done == before && Time.time < until) { int next = Mathf.Min(yard.Eyes.Next, course.rings.Length - 1); Vector3 to = course.rings[next] - P.Body.HeadPosition; P.Body.Velocity = to.normalized * speed; if (shot != null && next == 3 && to.magnitude < 5f) { FishingPlayTests.Shoot(shot + "_way", P.Body.HeadPosition - to.normalized * 2.2f + Vector3.up * 0.8f, course.rings[next], 70f); shot = null; } yield return null; } Assert.AreEqual(before + 1, done, "the run never ended"); P.Body.Velocity = Vector3.zero; P.Body.GravityScale = 1f; yield return new WaitForSeconds(0.8f);
            }
            yield return Lap(4.5f, "run"); Assert.IsTrue(last.First && last.Record); int first = ms; Assert.Greater(first, 9000); Assert.AreEqual(first, c.RunOf("fountain").best); Assert.AreEqual(course.Medal(first), c.RunOf("fountain").medal); Assert.IsFalse(yard.GhostOut); var t = Table.Client; Assert.AreEqual(first, t.BestOf(t.Slot, course.Index), 120, "the room's own clock agrees");
            var board = Object.FindAnyObjectByType<RunBoard>(); FishingPlayTests.Shoot("run_board", board.transform.position + board.transform.forward * 2.3f, board.transform.position, 60f); board.Choose(1); yield return new WaitForSeconds(0.5f); Assert.AreEqual(1, board.Chosen);

            // faster, with the ghost of the first run beside us
            bool seen = false; var watch = P.StartCoroutine(Watch()); IEnumerator Watch() { while (true) { if (yard.GhostOut && yard.Eyes.Elapsed(Time.unscaledTimeAsDouble) > 2f && !seen) { seen = true; var g = GameObject.Find("Your Best Run"); FishingPlayTests.Shoot("run_ghost", g.transform.position + new Vector3(1.8f, 0.7f, 1.8f), g.transform.position, 60f); } yield return null; } }
            yield return Lap(6.2f, null); P.StopCoroutine(watch); Assert.IsTrue(seen, "no ghost"); Assert.IsTrue(last.Record && !last.First); Assert.Less(ms, first); Assert.AreEqual(first, last.Before); Assert.AreEqual(ms, t.BestOf(t.Slot, course.Index), 120); Assert.AreEqual(2, c[Stat.Runs]); Assert.AreEqual(1, c[Stat.RunRecords]);
        }
    }
}
