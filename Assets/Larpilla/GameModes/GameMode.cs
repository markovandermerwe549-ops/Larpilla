using System;
using System.Collections.Generic;

namespace Larpilla.GameModes
{
    /// <summary>
    /// Rules for one mode. Runs only on the host. Knows nothing about Unity, networking or avatars: it is told who
    /// joined, who touched whom and how much time passed, and it answers with roles, scores and events.
    /// </summary>
    public abstract class GameMode
    {
        protected const float CountdownSeconds = 5f, ResultSeconds = 8f;
        readonly Dictionary<ulong, float> safeUntil = new Dictionary<ulong, float>();

        public ModeState State { get; } = new ModeState();
        protected Random Rng { get; }
        /// <summary>Seconds this mode has been running.</summary>
        protected float Now { get; private set; }

        protected GameMode(int seed) { Rng = new Random(seed); }

        public abstract GameModeId Id { get; }
        public virtual int MinPlayers => 2;
        protected virtual float RoundSeconds => 180f;

        public static GameMode Create(GameModeId id, int seed) => id switch
        {
            GameModeId.Infection => new InfectionMode(seed),
            GameModeId.Tag => new TagMode(seed),
            GameModeId.Hunt => new HuntMode(seed),
            GameModeId.HideAndSeek => new HideAndSeekMode(seed),
            GameModeId.FloorIsLava => new FloorIsLavaMode(seed),
            GameModeId.Horror => new HorrorMode(seed),
            GameModeId.Sandbox => new SandboxMode(seed),
            GameModeId.Parkour => new ParkourMode(seed),
            GameModeId.FreezeTag => new FreezeTagMode(seed),
            _ => new CasualMode(seed)
        };

        public void Join(ulong id)
        {
            if (State.IndexOf(id) >= 0) return;
            State.Set(new PlayerEntry { Id = id, Role = State.Phase == RoundPhase.Playing ? LateJoinRole() : PlayerRole.Free });
            Protect(id, 3f);
            OnJoined(id);
        }

        public void Leave(ulong id)
        {
            if (!State.TryGet(id, out var gone) || !State.Remove(id)) return;
            safeUntil.Remove(id);
            OnLeft(gone);
            if (State.Phase == RoundPhase.Playing && State.Count < MinPlayers) { State.SetAll(PlayerRole.Free); State.Enter(RoundPhase.Waiting); }
        }

        public void Tick(float dt)
        {
            Now += dt;
            if (State.Remaining >= 0f) State.Remaining = Math.Max(0f, State.Remaining - dt);
            bool over = State.Remaining == 0f;
            switch (State.Phase)
            {
                case RoundPhase.Open: State.Enter(HasRounds ? RoundPhase.Waiting : RoundPhase.Playing); if (!HasRounds) OnRoundStart(); break;
                case RoundPhase.Waiting: if (State.Count >= MinPlayers) State.Enter(RoundPhase.Countdown, CountdownSeconds); break;
                case RoundPhase.Countdown: if (State.Count < MinPlayers) State.Enter(RoundPhase.Waiting); else if (over) Begin(); break;
                case RoundPhase.Playing: OnPlaying(dt); if (HasRounds && over && State.Phase == RoundPhase.Playing) OnTimeUp(); break;
                case RoundPhase.Results: if (over) { State.SetAll(PlayerRole.Free); State.Enter(State.Count >= MinPlayers ? RoundPhase.Countdown : RoundPhase.Waiting, State.Count >= MinPlayers ? CountdownSeconds : -1f); } break;
            }
        }

        void Begin()
        {
            State.Round++;
            State.Enter(RoundPhase.Playing, RoundSeconds);
            OnRoundStart();
            State.Raise(ModeEventKind.RoundStarted);
        }

        protected void End(ulong winner = 0)
        {
            State.Enter(RoundPhase.Results, ResultSeconds);
            State.Raise(ModeEventKind.RoundEnded, winner);
        }

        /// <summary>A hand of one player reached another player. Distance has already been checked by the host.</summary>
        public void Touched(ulong actor, ulong subject) { if (State.Phase == RoundPhase.Playing && actor != subject && State.IndexOf(actor) >= 0 && State.IndexOf(subject) >= 0) OnTouched(actor, subject); }
        public virtual void TouchedLava(ulong id) { }
        public virtual void ReachedCheckpoint(ulong id, int index) { }
        public virtual void CompletedObjective(ulong id, int index) { }
        public virtual void CaughtByCreature(ulong id) { }

        /// <summary>Multiplier on launch speed for a role. Chasers get a small edge so rounds always finish.</summary>
        public virtual float SpeedFactor(PlayerRole role) => 1f;
        /// <summary>Roles whose hands must not move them.</summary>
        public virtual bool IsHeld(PlayerRole role) => role == PlayerRole.Frozen || role == PlayerRole.Downed;

        protected virtual bool HasRounds => true;
        protected virtual PlayerRole LateJoinRole() => PlayerRole.Out;
        protected abstract void OnRoundStart();
        protected virtual void OnTouched(ulong actor, ulong subject) { }
        protected virtual void OnPlaying(float dt) { }
        protected virtual void OnTimeUp() => End();
        protected virtual void OnJoined(ulong id) { }
        protected virtual void OnLeft(PlayerEntry gone) { }

        protected void Protect(ulong id, float seconds) => safeUntil[id] = Now + seconds;
        protected bool IsProtected(ulong id) => safeUntil.TryGetValue(id, out float t) && Now < t;
        protected ulong RandomPlayer(ulong except = 0)
        {
            int n = State.Count, skip = State.IndexOf(except) >= 0 && n > 1 ? State.IndexOf(except) : -1;
            if (n == 0) return 0;
            int i = Rng.Next(skip >= 0 ? n - 1 : n);
            return State.Players[skip >= 0 && i >= skip ? i + 1 : i].Id;
        }
        protected List<ulong> Shuffled()
        {
            var ids = new List<ulong>(State.Count);
            foreach (var p in State.Players) ids.Add(p.Id);
            for (int i = ids.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); (ids[i], ids[j]) = (ids[j], ids[i]); }
            return ids;
        }
    }
}
