using System.Collections.Generic;
using System.Linq;
using Larpilla.GameModes;
using NUnit.Framework;

namespace Larpilla.Tests
{
    /// <summary>The rules of the Grid, played out on paper.</summary>
    [Parallelizable(ParallelScope.Self | ParallelScope.Children)]
    public class GridTests
    {
        static GridRules With(int players, bool inside = true) { var g = new GridRules(); for (ulong i = 1; i <= (ulong)players; i++) { g.Join(i); if (inside) g.Go(i, true); } if (inside) Run(g, GridRules.SafeSeconds + 0.1f); g.Events.Clear(); g.Moves.Clear(); return g; }
        static void Run(GridRules g, float seconds) { for (float t = 0f; t < seconds; t += 1f / 72f) g.Tick(1f / 72f); }
        static GridEntry Of(GridRules g, ulong id) { Assert.IsTrue(g.TryGet(id, out var e)); return e; }
        static bool Saw(GridRules g, GridEventKind kind) => g.Events.Any(e => e.Kind == kind);
        static void KnockOut(GridRules g, ulong by, ulong whom) { while (Of(g, whom).Safe || Of(g, whom).Down) Run(g, 0.1f); for (int i = 0; i < 2; i++) Assert.IsTrue(g.Hit(by, whom, true)); Assert.IsTrue(Of(g, whom).Down); }

        [Test] public void FourInTheBodyOrTwoInTheHead()
        {
            var g = With(2); for (int i = 1; i <= 3; i++) { Assert.IsTrue(g.Hit(1, 2, false)); Assert.AreEqual(100 - 25 * i, Of(g, 2).Health); Assert.IsFalse(Of(g, 2).Down); } g.Hit(1, 2, false); Assert.IsTrue(Of(g, 2).Down); Assert.AreEqual(1, Of(g, 1).Score); Assert.IsTrue(Saw(g, GridEventKind.Down));
            Assert.IsFalse(g.Hit(1, 2, true), "down is down"); Run(g, GridRules.DownSeconds + 0.1f); Assert.AreEqual((ulong)2, g.Moves.Dequeue(), "back on their feet, somewhere else"); var up = Of(g, 2); Assert.IsFalse(up.Down); Assert.AreEqual(100, up.Health); Assert.IsTrue(up.Safe);
            Run(g, 3f); g.Hit(1, 2, true); Assert.IsFalse(Of(g, 2).Down); g.Hit(1, 2, true); Assert.IsTrue(Of(g, 2).Down); Assert.AreEqual(2, Of(g, 1).Score);
        }

        [Test] public void NobodyIsHurtOnArrivalUntilTheyShoot()
        {
            var g = With(1); g.Join(2); g.Go(2, true); Assert.IsTrue(Of(g, 2).Safe); Assert.IsFalse(g.Hit(1, 2, true)); Assert.IsTrue(g.Shoot(2)); Assert.IsFalse(Of(g, 2).Safe, "whoever shoots can be shot"); Assert.IsTrue(g.Hit(1, 2, true));
            g.Join(3); g.Go(3, true); Run(g, GridRules.SafeSeconds + 0.1f); Assert.IsTrue(g.Hit(1, 3, false), "and it does not last");
        }

        [Test] public void SeventeenRoundsThenItHasToBeLoaded()
        {
            var g = With(1); int fired = 0; for (int i = 0; i < 30; i++) { if (g.Shoot(1)) fired++; Run(g, 0.15f); } Assert.AreEqual(GridRules.Magazine, fired); g.Reload(1); Run(g, 0.3f); Assert.IsFalse(g.Shoot(1), "halfway through loading"); Run(g, 1f); Assert.IsTrue(g.Shoot(1));
        }

        [Test] public void NoTriggerFingerIsFasterThanThePistol() { var g = With(1); int fired = 0; for (int i = 0; i < 72; i++) { for (int k = 0; k < 5; k++) if (g.Shoot(1)) fired++; g.Tick(1f / 72f); } Assert.LessOrEqual(fired, 13); Assert.GreaterOrEqual(fired, 9); }

        [Test] public void SittingOutHeals() { var g = With(2); g.Hit(1, 2, true); Run(g, GridRules.HealAfter - 0.5f); Assert.AreEqual(50, Of(g, 2).Health); Run(g, 1.5f); Assert.Greater(Of(g, 2).Health, 60); Run(g, 3f); Assert.AreEqual(100, Of(g, 2).Health); }

        [Test] public void ThreeInARowSetsYouOnFire() { var g = With(3); KnockOut(g, 1, 2); KnockOut(g, 1, 3); Assert.IsFalse(Of(g, 1).OnFire); KnockOut(g, 1, 2); Assert.IsTrue(Of(g, 1).OnFire); Assert.AreEqual(1, g.Events.Count(e => e.Kind == GridEventKind.OnFire)); KnockOut(g, 3, 1); Assert.IsFalse(Of(g, 1).OnFire); }

        [Test] public void FirstToFifteenWinsAndANewGameStarts()
        {
            var g = With(3); for (int i = 0; i < GridRules.PointsToWin; i++) { Assert.AreEqual(0ul, g.Winner); KnockOut(g, 1, i % 2 == 0 ? 2ul : 3ul); } Assert.AreEqual(1ul, g.Winner); Assert.AreEqual(GridRules.VictorySeconds, g.NextGame, 0.01f); Assert.IsFalse(g.Hit(3, 1, true), "the shooting is over"); g.Moves.Clear();
            Run(g, GridRules.VictorySeconds + 0.1f); Assert.AreEqual(0ul, g.Winner); Assert.IsTrue(Saw(g, GridEventKind.NewGame)); for (ulong id = 1; id <= 3; id++) { Assert.AreEqual(0, Of(g, id).Score); Assert.AreEqual(100, Of(g, id).Health); Assert.IsTrue(g.Moves.Contains(id), "everybody starts from a fresh spot"); }
        }

        [Test] public void HomeIsNoBattlefield()
        {
            var g = With(2); g.Join(3); Assert.IsFalse(g.Shoot(3)); Assert.IsFalse(g.Hit(1, 3, true)); Assert.IsFalse(g.Hit(3, 1, true)); Assert.IsFalse(g.Hit(1, 1, true)); Assert.IsFalse(g.Hit(1, 99, true)); KnockOut(g, 1, 2); g.Go(1, false); Assert.IsFalse(Of(g, 1).InGrid); Assert.AreEqual(0, Of(g, 1).Score, "points stay in the arena");
            Assert.IsTrue(g.Moves.Contains(1)); g.Moves.Clear(); g.Go(1, false); Assert.IsTrue(g.Moves.Contains(1), "GO HOME also works at home"); g.Go(2, true); Assert.IsFalse(g.Moves.Contains(2), "but GRID is no way out of a fight");
        }

        [Test] public void AnEmptyArenaForgets() { var g = With(2); for (int i = 0; i < GridRules.PointsToWin; i++) KnockOut(g, 1, 2); Assert.AreEqual(1ul, g.Winner); g.Leave(1); g.Go(2, false); Assert.AreEqual(0ul, g.Winner); Assert.AreEqual(0, g.Inside); g.Join(4); g.Go(4, true); Assert.AreEqual(0, Of(g, 4).Score); }
    }
}
