using System;

namespace Larpilla.GameModes
{
    /// <summary>One infected; whoever they tag joins them. The last one standing wins and starts the next hunt.</summary>
    public sealed class InfectionMode : GameMode
    {
        ulong firstNext;
        public InfectionMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.Infection;
        public override int MinPlayers => 3;
        protected override float RoundSeconds => 300f;
        protected override PlayerRole LateJoinRole() => PlayerRole.Tagger;

        protected override void OnRoundStart()
        {
            State.SetAll(PlayerRole.Runner);
            ulong first = State.IndexOf(firstNext) >= 0 ? firstNext : RandomPlayer();
            State.SetRole(first, PlayerRole.Tagger);
            Recount();
        }

        protected override void OnTouched(ulong actor, ulong subject)
        {
            if (State.RoleOf(actor) != PlayerRole.Tagger || State.RoleOf(subject) != PlayerRole.Runner || IsProtected(subject)) return;
            State.SetRole(subject, PlayerRole.Tagger);
            State.AddScore(actor, 1);
            State.Raise(ModeEventKind.Tagged, actor, subject);
            Recount();
            if (State.CountRole(PlayerRole.Runner) > 0) return;
            firstNext = subject;
            State.AddScore(subject, 3);
            End(subject);
        }

        protected override void OnTimeUp()
        {
            ulong survivor = State.Any(PlayerRole.Runner);
            foreach (var p in State.Players.ToArraySafe()) if (p.Role == PlayerRole.Runner) State.AddScore(p.Id, 3);
            firstNext = 0;
            End(survivor);
        }

        protected override void OnLeft(PlayerEntry gone)
        {
            if (State.Phase != RoundPhase.Playing) return;
            if (State.CountRole(PlayerRole.Tagger) == 0 && State.Count > 0) State.SetRole(RandomPlayer(), PlayerRole.Tagger);
            Recount();
            if (State.CountRole(PlayerRole.Runner) == 0) End();
        }

        void Recount() { State.Progress = State.CountRole(PlayerRole.Tagger); State.Goal = State.Count; State.Touch(); }

        /// <summary>The first infected is alone and gets the biggest edge; it fades as the pack grows.</summary>
        public override float SpeedFactor(PlayerRole role)
        {
            if (role != PlayerRole.Tagger) return 1f;
            float pack = State.Count > 1 ? Math.Max(0f, State.CountRole(PlayerRole.Tagger) - 1f) / (State.Count - 1f) : 1f;
            return 1.14f - 0.08f * Math.Min(1f, pack * 1.5f);
        }
    }

    /// <summary>Exactly one player is It. Least time as It wins.</summary>
    public sealed class TagMode : GameMode
    {
        const float NoTagBack = 2.5f;
        public TagMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.Tag;
        protected override float RoundSeconds => 240f;
        protected override PlayerRole LateJoinRole() => PlayerRole.Runner;
        public override float SpeedFactor(PlayerRole role) => role == PlayerRole.Tagger ? 1.10f : 1f;

        protected override void OnRoundStart()
        {
            State.SetAll(PlayerRole.Runner);
            foreach (var p in State.Players.ToArraySafe()) { var e = p; e.Clock = 0f; State.Set(e); }
            State.SetRole(RandomPlayer(), PlayerRole.Tagger);
        }

        protected override void OnTouched(ulong actor, ulong subject)
        {
            if (State.RoleOf(actor) != PlayerRole.Tagger || IsProtected(subject)) return;
            State.SetRole(actor, PlayerRole.Runner);
            State.SetRole(subject, PlayerRole.Tagger);
            Protect(actor, NoTagBack);
            State.Raise(ModeEventKind.Tagged, actor, subject);
        }

        protected override void OnPlaying(float dt)
        {
            // Accumulate without bumping the version every frame; the total is published once a second.
            pending += dt;
            if (pending < 1f) return;
            ulong it = State.Any(PlayerRole.Tagger);
            if (State.TryGet(it, out var e)) { e.Clock += pending; State.Set(e); }
            pending = 0f;
        }
        float pending;

        protected override void OnTimeUp()
        {
            ulong best = 0; float least = float.MaxValue;
            foreach (var p in State.Players) if (p.Clock < least && p.Role != PlayerRole.Tagger) { least = p.Clock; best = p.Id; }
            if (best != 0) State.AddScore(best, 3);
            End(best);
        }

        protected override void OnLeft(PlayerEntry gone) { if (State.Phase == RoundPhase.Playing && gone.Role == PlayerRole.Tagger && State.Count > 0) State.SetRole(RandomPlayer(), PlayerRole.Tagger); }
    }

    /// <summary>Taggers freeze, friends thaw. Freeze everyone to win, or survive the clock.</summary>
    public sealed class FreezeTagMode : GameMode
    {
        public FreezeTagMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.FreezeTag;
        public override int MinPlayers => 3;
        protected override float RoundSeconds => 210f;
        protected override PlayerRole LateJoinRole() => PlayerRole.Runner;
        public override float SpeedFactor(PlayerRole role) => role == PlayerRole.Tagger ? 1.08f : 1f;

        protected override void OnRoundStart()
        {
            State.SetAll(PlayerRole.Runner);
            var order = Shuffled();
            int taggers = Math.Max(1, State.Count / 4);
            for (int i = 0; i < taggers; i++) State.SetRole(order[i], PlayerRole.Tagger);
            Recount();
        }

        protected override void OnTouched(ulong actor, ulong subject)
        {
            PlayerRole a = State.RoleOf(actor), s = State.RoleOf(subject);
            if (a == PlayerRole.Tagger && s == PlayerRole.Runner && !IsProtected(subject)) { State.SetRole(subject, PlayerRole.Frozen); State.AddScore(actor, 1); State.Raise(ModeEventKind.Tagged, actor, subject); }
            else if (a == PlayerRole.Runner && s == PlayerRole.Frozen) { State.SetRole(subject, PlayerRole.Runner); Protect(subject, 2f); State.AddScore(actor, 1); State.Raise(ModeEventKind.Freed, actor, subject); }
            else return;
            Recount();
            if (State.CountRole(PlayerRole.Runner) == 0) End(State.Any(PlayerRole.Tagger));
        }

        protected override void OnTimeUp() { ulong w = State.Any(PlayerRole.Runner); foreach (var p in State.Players.ToArraySafe()) if (p.Role == PlayerRole.Runner) State.AddScore(p.Id, 2); End(w); }
        protected override void OnLeft(PlayerEntry gone)
        {
            if (State.Phase != RoundPhase.Playing) return;
            if (State.CountRole(PlayerRole.Tagger) == 0 && State.Count > 0) State.SetRole(RandomPlayer(), PlayerRole.Tagger);
            Recount();
            if (State.CountRole(PlayerRole.Runner) == 0) End(State.Any(PlayerRole.Tagger));
        }
        void Recount() { State.Progress = State.CountRole(PlayerRole.Frozen); State.Goal = State.Count - State.CountRole(PlayerRole.Tagger); State.Touch(); }
    }

    /// <summary>Everyone hunts exactly one player and is hunted by exactly one. Targets form a single ring at all times.</summary>
    public sealed class HuntMode : GameMode
    {
        const float HeadStart = 12f;
        public HuntMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.Hunt;
        public override int MinPlayers => 3;
        protected override float RoundSeconds => 420f;

        protected override void OnRoundStart()
        {
            var ring = Shuffled();
            for (int i = 0; i < ring.Count; i++) if (State.TryGet(ring[i], out var e)) { e.Role = PlayerRole.Hunter; e.Target = ring[(i + 1) % ring.Count]; State.Set(e); Protect(ring[i], HeadStart); }
            Count();
        }

        protected override void OnTouched(ulong actor, ulong subject)
        {
            if (!State.TryGet(actor, out var a) || a.Role != PlayerRole.Hunter || a.Target != subject || IsProtected(subject)) return;
            State.TryGet(subject, out var s);
            a.Target = s.Target; a.Score++;
            s.Role = PlayerRole.Out; s.Target = 0;
            State.Set(s); State.Set(a);
            State.Raise(ModeEventKind.Eliminated, actor, subject);
            Close(a);
        }

        protected override void OnLeft(PlayerEntry gone)
        {
            if (State.Phase != RoundPhase.Playing || gone.Role != PlayerRole.Hunter) return;
            foreach (var p in State.Players.ToArraySafe()) if (p.Target == gone.Id) { var e = p; e.Target = gone.Target; State.Set(e); Close(e); return; }
        }

        void Close(PlayerEntry hunter)
        {
            Count();
            if (State.CountRole(PlayerRole.Hunter) <= 1 || hunter.Target == hunter.Id) { State.AddScore(hunter.Id, 3); End(hunter.Id); }
            else State.Raise(ModeEventKind.NewTarget, hunter.Id, hunter.Target);
        }

        protected override void OnTimeUp() { PlayerEntry best = default; foreach (var p in State.Players) if (p.Role == PlayerRole.Hunter && (best.Id == 0 || p.Score > best.Score)) best = p; End(best.Id); }
        void Count() { State.Progress = State.CountRole(PlayerRole.Hunter); State.Goal = State.Count; State.Touch(); }
    }

    /// <summary>Hiders get a head start while seekers are held. Anyone found joins the search.</summary>
    public sealed class HideAndSeekMode : GameMode
    {
        public const float HideSeconds = 30f;
        bool released;
        public HideAndSeekMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.HideAndSeek;
        protected override float RoundSeconds => HideSeconds + 180f;
        protected override PlayerRole LateJoinRole() => PlayerRole.Seeker;
        public bool SeekersReleased => released;
        public override bool IsHeld(PlayerRole role) => base.IsHeld(role) || (role == PlayerRole.Seeker && !released && State.Phase == RoundPhase.Playing);

        protected override void OnRoundStart()
        {
            released = false;
            State.SetAll(PlayerRole.Hider);
            var order = Shuffled();
            int seekers = Math.Max(1, State.Count / 5);
            for (int i = 0; i < seekers; i++) State.SetRole(order[i], PlayerRole.Seeker);
            Recount();
        }

        protected override void OnPlaying(float dt)
        {
            if (released || State.Remaining > RoundSeconds - HideSeconds) return;
            released = true;
            State.Touch();
            State.Raise(ModeEventKind.SeekersReleased);
        }

        protected override void OnTouched(ulong actor, ulong subject)
        {
            if (!released || State.RoleOf(actor) != PlayerRole.Seeker || State.RoleOf(subject) != PlayerRole.Hider) return;
            State.SetRole(subject, PlayerRole.Seeker);
            State.AddScore(actor, 1);
            State.Raise(ModeEventKind.Found, actor, subject);
            Recount();
            if (State.CountRole(PlayerRole.Hider) == 0) End(subject);
        }

        protected override void OnTimeUp() { ulong w = State.Any(PlayerRole.Hider); foreach (var p in State.Players.ToArraySafe()) if (p.Role == PlayerRole.Hider) State.AddScore(p.Id, 3); End(w); }
        protected override void OnLeft(PlayerEntry gone)
        {
            if (State.Phase != RoundPhase.Playing) return;
            if (State.CountRole(PlayerRole.Seeker) == 0 && State.Count > 0) State.SetRole(RandomPlayer(), PlayerRole.Seeker);
            Recount();
            if (State.CountRole(PlayerRole.Hider) == 0) End();
        }
        void Recount() { State.Progress = State.CountRole(PlayerRole.Seeker); State.Goal = State.Count; State.Touch(); }
    }

    static class ListCopy
    {
        /// <summary>A snapshot that is safe to iterate while entries change.</summary>
        public static PlayerEntry[] ToArraySafe(this System.Collections.Generic.IReadOnlyList<PlayerEntry> list) { var a = new PlayerEntry[list.Count]; for (int i = 0; i < a.Length; i++) a[i] = list[i]; return a; }
    }
}
