using System;
using System.Collections.Generic;

namespace Larpilla.GameModes
{
    public enum GameModeId : byte { Casual, Infection, Tag, Hunt, HideAndSeek, FloorIsLava, Horror, Sandbox, Parkour, FreezeTag }

    public enum RoundPhase : byte { Open, Waiting, Countdown, Playing, Results }

    /// <summary>What a player currently is. Colours, speed and what a touch means all follow from this.</summary>
    public enum PlayerRole : byte { Free, Runner, Tagger, Frozen, Hider, Seeker, Hunter, Downed, Out }

    /// <summary>One player inside the round. Kept small because the host replicates it.</summary>
    public struct PlayerEntry : IEquatable<PlayerEntry>
    {
        public ulong Id;
        public PlayerRole Role;
        /// <summary>Hunt target, or 0.</summary>
        public ulong Target;
        public int Score;
        /// <summary>Mode-specific clock: seconds as It, best parkour time, time of the last tag.</summary>
        public float Clock;

        public bool Equals(PlayerEntry o) => Id == o.Id && Role == o.Role && Target == o.Target && Score == o.Score && Clock == o.Clock;
        public override bool Equals(object o) => o is PlayerEntry e && Equals(e);
        public override int GetHashCode() => Id.GetHashCode() ^ ((int)Role << 8) ^ Score;
    }

    public enum ModeEventKind : byte { RoundStarted, RoundEnded, Tagged, Freed, Found, Eliminated, NewTarget, Objective, Caught, Checkpoint, Finished, LavaWarning, LavaOn, LavaOff, SeekersReleased }

    /// <summary>Something worth a sound, a haptic tick or a line on the board.</summary>
    public readonly struct ModeEvent
    {
        public readonly ModeEventKind Kind; public readonly ulong Actor, Subject; public readonly float Value;
        public ModeEvent(ModeEventKind kind, ulong actor = 0, ulong subject = 0, float value = 0f) { Kind = kind; Actor = actor; Subject = subject; Value = value; }
    }

    /// <summary>Host-side truth for the running mode. Clients only ever see copies.</summary>
    public sealed class ModeState
    {
        readonly List<PlayerEntry> players = new List<PlayerEntry>(16);

        public RoundPhase Phase { get; private set; }
        /// <summary>Seconds left in the phase, or a negative number for phases without a clock.</summary>
        public float Remaining;
        public int Round;
        /// <summary>Mode-specific progress: objectives done, lava wave, checkpoints in the course.</summary>
        public int Progress, Goal;
        /// <summary>Which objectives are done, one bit each.</summary>
        public uint Flags;
        /// <summary>Grows with every change, so replication can skip quiet frames.</summary>
        public int Version { get; private set; }
        public readonly Queue<ModeEvent> Events = new Queue<ModeEvent>();

        public IReadOnlyList<PlayerEntry> Players => players;
        public int Count => players.Count;

        public void Touch() => Version++;
        public void Enter(RoundPhase phase, float seconds = -1f) { Phase = phase; Remaining = seconds; Version++; }
        public void Raise(ModeEventKind kind, ulong actor = 0, ulong subject = 0, float value = 0f) => Events.Enqueue(new ModeEvent(kind, actor, subject, value));

        public int IndexOf(ulong id) { for (int i = 0; i < players.Count; i++) if (players[i].Id == id) return i; return -1; }
        public bool TryGet(ulong id, out PlayerEntry e) { int i = IndexOf(id); e = i >= 0 ? players[i] : default; return i >= 0; }
        public PlayerRole RoleOf(ulong id) => TryGet(id, out var e) ? e.Role : PlayerRole.Free;
        public void Set(PlayerEntry e) { int i = IndexOf(e.Id); if (i < 0) players.Add(e); else if (players[i].Equals(e)) return; else players[i] = e; Version++; }
        public void SetRole(ulong id, PlayerRole role) { if (TryGet(id, out var e)) { e.Role = role; Set(e); } }
        public void AddScore(ulong id, int points) { if (TryGet(id, out var e)) { e.Score += points; Set(e); } }
        public bool Remove(ulong id) { int i = IndexOf(id); if (i < 0) return false; players.RemoveAt(i); Version++; return true; }
        public int CountRole(PlayerRole role) { int n = 0; for (int i = 0; i < players.Count; i++) if (players[i].Role == role) n++; return n; }
        public void SetAll(PlayerRole role) { for (int i = 0; i < players.Count; i++) { var e = players[i]; e.Role = role; e.Target = 0; players[i] = e; } Version++; }
        public ulong Any(PlayerRole role) { for (int i = 0; i < players.Count; i++) if (players[i].Role == role) return players[i].Id; return 0; }
    }
}
