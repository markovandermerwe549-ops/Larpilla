using System;
using System.Collections.Generic;

namespace Larpilla.GameModes
{
    /// <summary>No rounds, no roles.</summary>
    public sealed class CasualMode : GameMode
    {
        public CasualMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.Casual;
        public override int MinPlayers => 0;
        protected override bool HasRounds => false;
        protected override PlayerRole LateJoinRole() => PlayerRole.Free;
        protected override void OnRoundStart() { }
    }

    /// <summary>Free play with object spawning. The host enforces how much each player may have out.</summary>
    public sealed class SandboxMode : GameMode
    {
        public const int ObjectsPerPlayer = 6, ObjectsPerRoom = 48;
        readonly Dictionary<ulong, int> owned = new Dictionary<ulong, int>();
        int total;
        public SandboxMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.Sandbox;
        public override int MinPlayers => 0;
        protected override bool HasRounds => false;
        protected override PlayerRole LateJoinRole() => PlayerRole.Free;
        protected override void OnRoundStart() { State.Goal = ObjectsPerRoom; State.Touch(); }

        public bool TrySpawn(ulong id)
        {
            owned.TryGetValue(id, out int n);
            if (State.IndexOf(id) < 0 || n >= ObjectsPerPlayer || total >= ObjectsPerRoom) return false;
            owned[id] = n + 1; total++; State.Progress = total; State.Touch();
            return true;
        }
        public void Despawned(ulong owner) { if (owned.TryGetValue(owner, out int n) && n > 0) { owned[owner] = n - 1; total--; State.Progress = total; State.Touch(); } }
        protected override void OnLeft(PlayerEntry gone) { if (owned.TryGetValue(gone.Id, out int n)) { total -= n; owned.Remove(gone.Id); State.Progress = total; State.Touch(); } }
    }

    /// <summary>The ground turns to lava in waves that last longer each time. Three lives, last ape standing.</summary>
    public sealed class FloorIsLavaMode : GameMode
    {
        public const float WarnSeconds = 5f, RestSeconds = 9f;
        const int Lives = 3;
        const float HitCooldown = 1.5f;
        readonly Dictionary<ulong, float> lastHit = new Dictionary<ulong, float>();
        float clock;
        public enum Wave { Rest, Warning, Burning }
        public Wave Stage { get; private set; }

        public FloorIsLavaMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.FloorIsLava;
        public override int MinPlayers => 1;
        protected override float RoundSeconds => 300f;
        public static float BurnSeconds(int wave) => Math.Min(14f + wave * 4f, 45f);

        protected override void OnRoundStart()
        {
            foreach (var p in State.Players.ToArraySafe()) { var e = p; e.Role = PlayerRole.Runner; e.Clock = Lives; State.Set(e); }
            lastHit.Clear(); State.Progress = 0; Stage = Wave.Rest; clock = RestSeconds; State.Touch();
        }

        protected override void OnPlaying(float dt)
        {
            clock -= dt;
            if (clock > 0f) return;
            switch (Stage)
            {
                case Wave.Rest: Stage = Wave.Warning; clock = WarnSeconds; State.Raise(ModeEventKind.LavaWarning, 0, 0, WarnSeconds); break;
                case Wave.Warning: Stage = Wave.Burning; State.Progress++; clock = BurnSeconds(State.Progress); State.Raise(ModeEventKind.LavaOn, 0, 0, clock); break;
                default: Stage = Wave.Rest; clock = RestSeconds; foreach (var p in State.Players.ToArraySafe()) if (p.Role == PlayerRole.Runner) State.AddScore(p.Id, 1); State.Raise(ModeEventKind.LavaOff); break;
            }
            State.Touch();
        }

        public override void TouchedLava(ulong id)
        {
            if (State.Phase != RoundPhase.Playing || Stage != Wave.Burning || !State.TryGet(id, out var e) || e.Role != PlayerRole.Runner) return;
            if (lastHit.TryGetValue(id, out float t) && Now - t < HitCooldown) return;
            lastHit[id] = Now;
            e.Clock -= 1f;
            if (e.Clock <= 0f) e.Role = PlayerRole.Out;
            State.Set(e);
            State.Raise(e.Role == PlayerRole.Out ? ModeEventKind.Eliminated : ModeEventKind.Tagged, 0, id, e.Clock);
            Settle();
        }

        void Settle() { int left = State.CountRole(PlayerRole.Runner); if (left == 0 || (left == 1 && State.Count > 1)) { ulong w = State.Any(PlayerRole.Runner); if (w != 0) State.AddScore(w, 3); End(w); } }
        protected override void OnLeft(PlayerEntry gone) { if (State.Phase == RoundPhase.Playing) Settle(); }
        protected override void OnTimeUp() => End(State.Any(PlayerRole.Runner));
    }

    /// <summary>Co-operative: restore the fuses and get out. Caught players can be helped up; if everyone is down, it wins.</summary>
    public sealed class HorrorMode : GameMode
    {
        public const float BleedOutSeconds = 40f;
        readonly HashSet<int> done = new HashSet<int>();
        readonly Dictionary<ulong, float> downAt = new Dictionary<ulong, float>();
        public HorrorMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.Horror;
        public override int MinPlayers => 1;
        protected override float RoundSeconds => 900f;
        protected override PlayerRole LateJoinRole() => PlayerRole.Runner;
        public static int FusesFor(int players) => Math.Clamp(3 + players / 2, 3, 8);
        public bool ExitOpen => State.Progress >= State.Goal;
        public bool IsDone(int objective) => done.Contains(objective);

        protected override void OnRoundStart() { State.SetAll(PlayerRole.Runner); done.Clear(); downAt.Clear(); State.Progress = 0; State.Flags = 0; State.Goal = FusesFor(State.Count); State.Touch(); }

        public override void CompletedObjective(ulong id, int index)
        {
            if (State.Phase != RoundPhase.Playing || State.RoleOf(id) != PlayerRole.Runner) return;
            if (index < 0) { if (ExitOpen) { State.AddScore(id, 3); End(id); } return; } // the exit lever
            if (ExitOpen || !done.Add(index)) return;
            State.Progress++; State.Flags |= 1u << (index & 31); State.AddScore(id, 1); State.Touch();
            State.Raise(ModeEventKind.Objective, id, 0, State.Progress);
        }

        public override void CaughtByCreature(ulong id)
        {
            if (State.Phase != RoundPhase.Playing || State.RoleOf(id) != PlayerRole.Runner || IsProtected(id)) return;
            State.SetRole(id, PlayerRole.Downed); downAt[id] = Now;
            State.Raise(ModeEventKind.Caught, 0, id);
            CheckLost();
        }

        protected override void OnTouched(ulong actor, ulong subject)
        {
            if (State.RoleOf(actor) != PlayerRole.Runner || State.RoleOf(subject) != PlayerRole.Downed) return;
            State.SetRole(subject, PlayerRole.Runner); downAt.Remove(subject); Protect(subject, 5f); State.AddScore(actor, 1);
            State.Raise(ModeEventKind.Freed, actor, subject);
        }

        protected override void OnPlaying(float dt)
        {
            foreach (var p in State.Players.ToArraySafe())
                if (p.Role == PlayerRole.Downed && downAt.TryGetValue(p.Id, out float t) && Now - t > BleedOutSeconds) { State.SetRole(p.Id, PlayerRole.Out); downAt.Remove(p.Id); State.Raise(ModeEventKind.Eliminated, 0, p.Id); }
            CheckLost();
        }

        void CheckLost() { if (State.Phase == RoundPhase.Playing && State.CountRole(PlayerRole.Runner) == 0) End(); }
        protected override void OnLeft(PlayerEntry gone) { downAt.Remove(gone.Id); if (State.Count > 0) CheckLost(); }
    }

    /// <summary>Time trials. Everyone runs whenever they like; the board keeps the best time each player has set.</summary>
    public sealed class ParkourMode : GameMode
    {
        readonly Dictionary<ulong, (int next, float started, float last)> runs = new Dictionary<ulong, (int, float, float)>();
        /// <summary>Quickest anyone could honestly travel between two gates, in seconds.</summary>
        public float MinSplit = 0.35f;
        public ParkourMode(int seed) : base(seed) { }
        public override GameModeId Id => GameModeId.Parkour;
        public override int MinPlayers => 0;
        protected override bool HasRounds => false;
        protected override PlayerRole LateJoinRole() => PlayerRole.Free;
        int gates = 10;
        protected override void OnRoundStart() { State.Goal = gates; State.Touch(); }
        /// <summary>Number of gates after the start line.</summary>
        public void SetCourse(int count) { State.Goal = gates = Math.Max(1, count); runs.Clear(); State.Touch(); }

        public override void ReachedCheckpoint(ulong id, int index)
        {
            if (State.IndexOf(id) < 0) return;
            if (index == 0) { runs[id] = (1, Now, Now); State.Raise(ModeEventKind.Checkpoint, id, 0, 0f); return; }
            if (!runs.TryGetValue(id, out var r) || index != r.next || Now - r.last < MinSplit) return;
            float time = Now - r.started;
            if (index < State.Goal) { runs[id] = (index + 1, r.started, Now); State.Raise(ModeEventKind.Checkpoint, id, 0, time); return; }
            runs.Remove(id);
            State.TryGet(id, out var e);
            bool best = e.Clock <= 0f || time < e.Clock;
            if (best) { e.Clock = time; e.Score++; State.Set(e); }
            State.Raise(ModeEventKind.Finished, id, best ? id : 0, time);
        }
        protected override void OnLeft(PlayerEntry gone) => runs.Remove(gone.Id);
    }
}
