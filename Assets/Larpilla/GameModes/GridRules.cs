using System;
using System.Collections.Generic;

namespace Larpilla.GameModes
{
    /// <summary>One player, as the Grid sees them. Kept small because the host sends it to everybody.</summary>
    public struct GridEntry : IEquatable<GridEntry>
    {
        public ulong Id;
        /// <summary>In the arena, rather than in the room everybody wakes up in.</summary>
        public bool InGrid;
        public bool Down;
        /// <summary>Just arrived: nothing hurts yet. The first shot ends it.</summary>
        public bool Safe;
        /// <summary>Several in a row without going down. It shows in the fur.</summary>
        public bool OnFire;
        public bool LeftHanded;
        public int Health, Score;

        public bool Equals(GridEntry o) => Id == o.Id && InGrid == o.InGrid && Down == o.Down && Safe == o.Safe && OnFire == o.OnFire && LeftHanded == o.LeftHanded && Health == o.Health && Score == o.Score;
        public override bool Equals(object o) => o is GridEntry e && Equals(e);
        public override int GetHashCode() => Id.GetHashCode() ^ (Health << 8) ^ (Score << 16);
    }

    public enum GridEventKind : byte { Arrived, WentHome, Hurt, Down, OnFire, Won, NewGame }

    /// <summary>Something worth a sound, a tick in the hand or a line of text.</summary>
    public readonly struct GridEvent
    {
        public readonly GridEventKind Kind; public readonly ulong Actor, Subject; public readonly int Value;
        public GridEvent(GridEventKind kind, ulong actor = 0, ulong subject = 0, int value = 0) { Kind = kind; Actor = actor; Subject = subject; Value = value; }
    }

    /// <summary>
    /// The one game in LARPILLA: who may shoot, what a hit does, who is winning. Runs on the host, or right here when
    /// you are alone. It knows nothing about aim, Unity or networking: it is told who fired and who was hit.
    /// </summary>
    public sealed class GridRules
    {
        public const int FullHealth = 100, BodyDamage = 25, HeadDamage = 50, PointsToWin = 15, Magazine = 17, StreakForFire = 3;
        public const float DownSeconds = 3f, SafeSeconds = 2.5f, HealAfter = 5f, HealPerSecond = 20f, ShotGap = 0.11f, ReloadSeconds = 1.25f, VictorySeconds = 8f, Range = 70f;

        sealed class Seat { public GridEntry Entry; public float Health, SafeUntil, DownUntil, HurtAt, Ready = Burst, ReloadDone; public int Loaded, Streak; }
        const float Burst = 3f; // shots that may arrive together after a hiccup in the connection
        readonly List<Seat> seats = new List<Seat>(16); float now;

        /// <summary>Who won, while everybody hears about it. Zero during play.</summary>
        public ulong Winner { get; private set; }
        /// <summary>Seconds until the next game starts, counted from a win.</summary>
        public float NextGame { get; private set; }
        /// <summary>Grows with every change, so quiet moments cost nothing to send.</summary>
        public int Version { get; private set; }
        public readonly Queue<GridEvent> Events = new Queue<GridEvent>();
        /// <summary>Players who have to be put somewhere now. Whoever runs the rules picks the spot.</summary>
        public readonly Queue<ulong> Moves = new Queue<ulong>();

        public int Count => seats.Count;
        public GridEntry this[int i] => seats[i].Entry;
        public bool TryGet(ulong id, out GridEntry e) { var s = Find(id); e = s != null ? s.Entry : default; return s != null; }
        public int Inside { get { int n = 0; foreach (var s in seats) if (s.Entry.InGrid) n++; return n; } }

        Seat Find(ulong id) { foreach (var s in seats) if (s.Entry.Id == id) return s; return null; }
        void Raise(GridEventKind kind, ulong actor = 0, ulong subject = 0, int value = 0) => Events.Enqueue(new GridEvent(kind, actor, subject, value));

        public void Join(ulong id) { if (id == 0 || Find(id) != null) return; seats.Add(new Seat { Entry = new GridEntry { Id = id, Health = FullHealth }, Health = FullHealth }); Version++; }
        public void Leave(ulong id) { var s = Find(id); if (s == null) return; seats.Remove(s); Version++; if (Winner == id) NextGame = 0f; Emptied(); }

        /// <summary>Into the arena, or back to the room. Going home when already there is a way out of a tight spot.</summary>
        public void Go(ulong id, bool grid)
        {
            var s = Find(id); if (s == null || (grid && s.Entry.InGrid)) return;
            if (s.Entry.InGrid != grid) { s.Entry.InGrid = grid; s.Entry.Score = 0; Refresh(s); Raise(grid ? GridEventKind.Arrived : GridEventKind.WentHome, id); Emptied(); }
            Moves.Enqueue(id);
        }
        public void UseHand(ulong id, bool left) { var s = Find(id); if (s == null || s.Entry.LeftHanded == left) return; s.Entry.LeftHanded = left; Version++; }

        void Refresh(Seat s) { s.Health = FullHealth; s.Streak = 0; s.Loaded = Magazine; s.ReloadDone = 0f; s.SafeUntil = now + SafeSeconds; var e = s.Entry; e.Health = FullHealth; e.Down = e.OnFire = false; e.Safe = e.InGrid; s.Entry = e; Version++; }
        /// <summary>When the last player leaves the arena, nothing of the old game stays behind.</summary>
        void Emptied() { if (Inside > 0) return; Winner = 0; NextGame = 0f; foreach (var s in seats) s.Entry.Score = 0; Version++; }

        /// <summary>Whether this trigger pull counts. Down, empty, reloading or faster than the pistol can: it never happened.</summary>
        public bool Shoot(ulong id)
        {
            var s = Find(id); if (s == null || !s.Entry.InGrid || s.Entry.Down) return false;
            if (s.ReloadDone > 0f) { if (now < s.ReloadDone) return false; s.ReloadDone = 0f; s.Loaded = Magazine; }
            if (s.Loaded <= 0 || s.Ready < 1f) return false;
            s.Loaded--; s.Ready -= 1f; if (s.Entry.Safe) { s.Entry.Safe = false; Version++; }
            return true;
        }
        /// <summary>A little quicker than it looks, so a delay on the way never costs anyone the first shot.</summary>
        public void Reload(ulong id) { var s = Find(id); if (s != null && s.Entry.InGrid && s.ReloadDone <= 0f) s.ReloadDone = now + ReloadSeconds * 0.8f; }

        /// <summary>A bullet of one player found another. Whether it could have has been checked already.</summary>
        public bool Hit(ulong shooter, ulong victim, bool head)
        {
            var a = Find(shooter); var b = Find(victim);
            if (a == null || b == null || a == b || Winner != 0 || !a.Entry.InGrid || !b.Entry.InGrid || b.Entry.Down || b.Entry.Safe) return false;
            int damage = head ? HeadDamage : BodyDamage; b.Health -= damage; b.HurtAt = now; Raise(GridEventKind.Hurt, shooter, victim, damage); Show(b);
            if (b.Health > 0.5f) return true;
            b.Entry.Down = true; b.Entry.OnFire = false; b.Entry.Health = 0; b.Streak = 0; b.DownUntil = now + DownSeconds; a.Entry.Score++; a.Streak++; Version++; Raise(GridEventKind.Down, shooter, victim, head ? 1 : 0);
            if (a.Streak >= StreakForFire && !a.Entry.OnFire) { a.Entry.OnFire = true; Raise(GridEventKind.OnFire, shooter); }
            if (a.Entry.Score >= PointsToWin) { Winner = shooter; NextGame = VictorySeconds; Raise(GridEventKind.Won, shooter); }
            return true;
        }

        void Show(Seat s) { int h = Math.Max(0, (int)Math.Ceiling(s.Health)); if (h == s.Entry.Health) return; s.Entry.Health = h; Version++; }

        public void Tick(float dt)
        {
            now += dt;
            if (Winner != 0 && (NextGame -= dt) <= 0f)
            {
                Winner = 0; NextGame = 0f; Version++; Raise(GridEventKind.NewGame);
                foreach (var s in seats) { s.Entry.Score = 0; if (s.Entry.InGrid) { Refresh(s); Moves.Enqueue(s.Entry.Id); } }
            }
            foreach (var s in seats)
            {
                s.Ready = Math.Min(Burst, s.Ready + dt / ShotGap); if (!s.Entry.InGrid) continue;
                if (s.Entry.Down) { if (now >= s.DownUntil) { Refresh(s); Moves.Enqueue(s.Entry.Id); } continue; }
                if (s.Entry.Safe && now >= s.SafeUntil) { s.Entry.Safe = false; Version++; }
                if (s.Health < FullHealth && now - s.HurtAt > HealAfter) { s.Health = Math.Min(FullHealth, s.Health + HealPerSecond * dt); Show(s); }
            }
        }
    }
}
