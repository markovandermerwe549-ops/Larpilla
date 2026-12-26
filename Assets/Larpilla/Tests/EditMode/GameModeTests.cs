using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.GameModes;
using NUnit.Framework;

namespace Larpilla.Tests
{
    [Parallelizable(ParallelScope.Self | ParallelScope.Children)]
    public class GameModeTests
    {
        static T Start<T>(int players, int seed = 1) where T : GameMode
        {
            var m = (T)Activator.CreateInstance(typeof(T), seed);
            for (ulong i = 1; i <= (ulong)players; i++) m.Join(i);
            for (int i = 0; i < 200 && m.State.Phase != RoundPhase.Playing; i++) m.Tick(0.1f);
            Assert.AreEqual(RoundPhase.Playing, m.State.Phase);
            m.Tick(3.1f); // spawn protection
            return m;
        }
        static ulong[] With(GameMode m, PlayerRole r) => m.State.Players.Where(p => p.Role == r).Select(p => p.Id).ToArray();

        [Test] public void EveryModeCanBeCreatedAndSurvivesChaos([Values] GameModeId id, [NUnit.Framework.Range(1, 6)] int seed)
        {
            var m = GameMode.Create(id, seed); Assert.AreEqual(id, m.Id);
            var rng = new Random(seed); ulong next = 1; var here = new List<ulong>(); int version = -1;
            for (int i = 0; i < 6000; i++)
            {
                double r = rng.NextDouble();
                if (here.Count < 16 && r < 0.02) { here.Add(next); m.Join(next++); }
                else if (here.Count > 0 && r < 0.035) { ulong g = here[rng.Next(here.Count)]; here.Remove(g); m.Leave(g); }
                else if (here.Count > 1 && r < 0.5) m.Touched(here[rng.Next(here.Count)], here[rng.Next(here.Count)]);
                else if (here.Count > 0) { ulong g = here[rng.Next(here.Count)]; switch (rng.Next(4)) { case 0: m.TouchedLava(g); break; case 1: m.ReachedCheckpoint(g, rng.Next(12)); break; case 2: m.CompletedObjective(g, rng.Next(-1, 9)); break; default: m.CaughtByCreature(g); break; } }
                m.Tick(0.05f + (float)rng.NextDouble() * 0.2f);
                CollectionAssert.AreEquivalent(here, m.State.Players.Select(p => p.Id)); Assert.GreaterOrEqual(m.State.Version, version); version = m.State.Version;
                if (m.State.Phase == RoundPhase.Playing) Invariants(m);
                foreach (PlayerRole role in Enum.GetValues(typeof(PlayerRole))) Assert.That(m.SpeedFactor(role), Is.InRange(1f, 1.15f));
            }
        }

        static void Invariants(GameMode m)
        {
            switch (m.Id)
            {
                case GameModeId.Infection: Assert.GreaterOrEqual(m.State.CountRole(PlayerRole.Tagger), 1); break;
                case GameModeId.Tag: Assert.AreEqual(1, m.State.CountRole(PlayerRole.Tagger), "exactly one It"); break;
                case GameModeId.FreezeTag: Assert.GreaterOrEqual(m.State.CountRole(PlayerRole.Tagger), 1); Assert.GreaterOrEqual(m.State.CountRole(PlayerRole.Runner), 1); break;
                case GameModeId.HideAndSeek: Assert.GreaterOrEqual(m.State.CountRole(PlayerRole.Seeker), 1); break;
                case GameModeId.Hunt:
                    var hunters = With(m, PlayerRole.Hunter); Assert.GreaterOrEqual(hunters.Length, 2);
                    ulong at = hunters[0]; var seen = new HashSet<ulong>(); // targets must form one ring through every living hunter
                    while (seen.Add(at)) { m.State.TryGet(at, out var e); Assert.AreNotEqual(0ul, e.Target); Assert.AreNotEqual(at, e.Target); at = e.Target; }
                    CollectionAssert.AreEquivalent(hunters, seen); break;
            }
        }

        [Test] public void InfectionSpreadsUntilEveryoneIsInfectedAndTheLastSurvivorWins()
        {
            var m = Start<InfectionMode>(8); Assert.AreEqual(1, With(m, PlayerRole.Tagger).Length); ulong last = 0;
            while (m.State.Phase == RoundPhase.Playing) { var it = With(m, PlayerRole.Tagger)[0]; last = With(m, PlayerRole.Runner)[0]; m.Touched(it, last); }
            Assert.AreEqual(RoundPhase.Results, m.State.Phase); Assert.IsTrue(m.State.Events.Any(e => e.Kind == ModeEventKind.RoundEnded && e.Actor == last));
            for (int i = 0; i < 300 && m.State.Round < 2; i++) m.Tick(0.1f);
            Assert.AreEqual(last, With(m, PlayerRole.Tagger).Single(), "the survivor starts the next round");
        }

        [Test] public void RunnersCannotInfectAnyone() { var m = Start<InfectionMode>(5); var r = With(m, PlayerRole.Runner); m.Touched(r[0], r[1]); Assert.AreEqual(1, With(m, PlayerRole.Tagger).Length); }

        [Test] public void TagHasNoTagBacks()
        {
            var m = Start<TagMode>(4); ulong a = With(m, PlayerRole.Tagger).Single(), b = With(m, PlayerRole.Runner)[0];
            m.Touched(a, b); Assert.AreEqual(b, With(m, PlayerRole.Tagger).Single()); m.Touched(b, a); Assert.AreEqual(b, With(m, PlayerRole.Tagger).Single(), "too soon"); m.Tick(3f); m.Touched(b, a); Assert.AreEqual(a, With(m, PlayerRole.Tagger).Single());
        }

        [Test] public void HuntEndsWithOneHunter()
        {
            var m = Start<HuntMode>(9); m.Tick(12f); int guard = 0;
            while (m.State.Phase == RoundPhase.Playing && guard++ < 50) { var h = m.State.Players.First(p => p.Role == PlayerRole.Hunter); m.Touched(h.Id, h.Target); }
            Assert.AreEqual(RoundPhase.Results, m.State.Phase); Assert.AreEqual(8, m.State.CountRole(PlayerRole.Out));
        }

        [Test] public void OnlyYourOwnTargetCounts() { var m = Start<HuntMode>(5); m.Tick(12f); var h = m.State.Players[0]; ulong other = m.State.Players.First(p => p.Id != h.Id && p.Id != h.Target).Id; m.Touched(h.Id, other); Assert.AreEqual(5, m.State.CountRole(PlayerRole.Hunter)); }

        [Test] public void SeekersAreHeldWhileOthersHide()
        {
            var m = Start<HideAndSeekMode>(6); ulong s = With(m, PlayerRole.Seeker)[0], h = With(m, PlayerRole.Hider)[0]; Assert.IsTrue(m.IsHeld(PlayerRole.Seeker)); m.Touched(s, h); Assert.AreEqual(PlayerRole.Hider, m.State.RoleOf(h));
            for (int i = 0; i < 300; i++) m.Tick(0.1f); Assert.IsFalse(m.IsHeld(PlayerRole.Seeker)); m.Touched(s, h); Assert.AreEqual(PlayerRole.Seeker, m.State.RoleOf(h));
        }

        [Test] public void FriendsThawFrozenPlayers()
        {
            var m = Start<FreezeTagMode>(6); ulong t = With(m, PlayerRole.Tagger)[0]; var r = With(m, PlayerRole.Runner); m.Touched(t, r[0]); Assert.IsTrue(m.IsHeld(m.State.RoleOf(r[0]))); m.Touched(r[1], r[0]); Assert.AreEqual(PlayerRole.Runner, m.State.RoleOf(r[0])); m.Touched(t, r[0]); Assert.AreEqual(PlayerRole.Runner, m.State.RoleOf(r[0]), "just thawed");
        }

        [Test] public void LavaOnlyHurtsWhileItBurnsAndThreeHitsAreFatal()
        {
            var m = Start<FloorIsLavaMode>(3); m.TouchedLava(1); m.State.TryGet(1, out var e); Assert.AreEqual(3f, e.Clock); int hits = 0;
            for (int i = 0; i < 2000 && m.State.RoleOf(1) != PlayerRole.Out; i++) { m.Tick(0.1f); m.State.TryGet(1, out var b); m.TouchedLava(1); m.State.TryGet(1, out var a); if (a.Clock < b.Clock) hits++; }
            Assert.AreEqual(3, hits); Assert.Greater(FloorIsLavaMode.BurnSeconds(4), FloorIsLavaMode.BurnSeconds(1));
        }

        [Test] public void HorrorNeedsEveryFuseBeforeTheExit()
        {
            var m = Start<HorrorMode>(4); m.CompletedObjective(1, -1); Assert.AreEqual(RoundPhase.Playing, m.State.Phase); m.CompletedObjective(1, 0); m.CompletedObjective(2, 0); Assert.AreEqual(1, m.State.Progress, "a fuse counts once"); for (int i = 1; i < m.State.Goal; i++) m.CompletedObjective(2, i); Assert.IsTrue(m.ExitOpen);
            m.CaughtByCreature(3); m.CompletedObjective(3, -1); Assert.AreEqual(RoundPhase.Playing, m.State.Phase, "downed players cannot open it"); m.Touched(1, 3); Assert.AreEqual(PlayerRole.Runner, m.State.RoleOf(3)); m.CompletedObjective(1, -1); Assert.AreEqual(RoundPhase.Results, m.State.Phase);
        }

        [Test] public void HorrorIsLostWhenEveryoneIsDown() { var m = Start<HorrorMode>(3); for (ulong i = 1; i <= 3; i++) m.CaughtByCreature(i); Assert.AreEqual(RoundPhase.Results, m.State.Phase); Assert.IsTrue(m.State.Events.Any(e => e.Kind == ModeEventKind.RoundEnded && e.Actor == 0)); }

        [Test] public void ParkourChecksGatesInOrderAndKeepsTheBestTime()
        {
            var m = Start<ParkourMode>(1); m.SetCourse(3); void Go(float split) { m.ReachedCheckpoint(1, 0); for (int g = 1; g <= 3; g++) { m.Tick(split); m.ReachedCheckpoint(1, g); } }
            m.ReachedCheckpoint(1, 3); m.State.TryGet(1, out var e); Assert.AreEqual(0f, e.Clock, "no shortcut"); Go(2f); m.State.TryGet(1, out e); Assert.AreEqual(6f, e.Clock, 0.01f); Go(3f); m.State.TryGet(1, out e); Assert.AreEqual(6f, e.Clock, 0.01f); Go(1.5f); m.State.TryGet(1, out e); Assert.AreEqual(4.5f, e.Clock, 0.01f); Go(0.1f); m.State.TryGet(1, out e); Assert.AreEqual(4.5f, e.Clock, 0.01f, "impossibly fast splits are ignored");
        }

        [Test] public void SandboxLimitsObjects() { var m = Start<SandboxMode>(2); int n = 0; while (m.TrySpawn(1)) n++; Assert.AreEqual(SandboxMode.ObjectsPerPlayer, n); m.Despawned(1); Assert.IsTrue(m.TrySpawn(1)); m.Leave(1); Assert.AreEqual(0, m.State.Progress); }

        [Test] public void RoundsWaitForEnoughPlayers() { var m = new InfectionMode(1); m.Join(1); m.Join(2); for (int i = 0; i < 200; i++) m.Tick(0.1f); Assert.AreEqual(RoundPhase.Waiting, m.State.Phase); m.Join(3); for (int i = 0; i < 80; i++) m.Tick(0.1f); Assert.AreEqual(RoundPhase.Playing, m.State.Phase); m.Leave(1); Assert.AreEqual(RoundPhase.Waiting, m.State.Phase); }
    }
}
