using System;
using System.Collections.Generic;

namespace Larpilla.GameModes
{
    /// <summary>
    /// The round as this player sees it. Written by whoever is in charge (the local runner when alone, the network when
    /// not) and read by everything on screen. Also the one place gameplay objects report to.
    /// </summary>
    public static class ModeView
    {
        public static GameModeId Mode { get; private set; }
        public static RoundPhase Phase { get; private set; }
        public static float Remaining;
        public static int Round, Progress, Goal;
        public static uint Flags;
        public static ulong LocalId;
        public static readonly List<PlayerEntry> Players = new List<PlayerEntry>(16);
        public static PlayerEntry Local { get; private set; }
        public static bool LocalHeld;
        public static float LocalSpeed = 1f;
        public static Func<ulong, string> NameOf = id => "APE " + id;

        public static event Action Changed;
        public static event Action<ModeEvent> Raised;

        /// <summary>Reports from the world. Set by the runner; safe to call at any time.</summary>
        public static Action<ulong> TouchedPlayer = _ => { };
        public static Action TouchedLava = () => { }, Caught = () => { };
        public static Action<int> ReachedCheckpoint = _ => { }, CompletedObjective = _ => { };
        public static Func<GameModeId, bool> Choose = _ => false;

        public static void Apply(GameModeId mode, RoundPhase phase, float remaining, int round, int progress, int goal, uint flags, IReadOnlyList<PlayerEntry> players, bool held, float speed)
        {
            Mode = mode; Phase = phase; Remaining = remaining; Round = round; Progress = progress; Goal = goal; Flags = flags; LocalHeld = held; LocalSpeed = speed;
            if (!ReferenceEquals(players, Players)) { Players.Clear(); for (int i = 0; i < players.Count; i++) Players.Add(players[i]); }
            Local = default;
            for (int i = 0; i < Players.Count; i++) if (Players[i].Id == LocalId) Local = Players[i];
            Changed?.Invoke();
        }
        public static string Title(GameModeId m) => m switch { GameModeId.HideAndSeek => "HIDE AND SEEK", GameModeId.FloorIsLava => "FLOOR IS LAVA", GameModeId.FreezeTag => "FREEZE TAG", _ => m.ToString().ToUpperInvariant() };
        public static void Raise(ModeEvent e) => Raised?.Invoke(e);
        public static PlayerRole RoleOf(ulong id) { for (int i = 0; i < Players.Count; i++) if (Players[i].Id == id) return Players[i].Role; return PlayerRole.Free; }

        /// <summary>Drops every listener. Called when play starts, so nothing leaks between editor sessions.</summary>
        public static void Reset()
        {
            Mode = GameModeId.Casual; Phase = RoundPhase.Open; Players.Clear(); Local = default; Changed = null; Raised = null; LocalHeld = false; LocalSpeed = 1f; LocalId = 0; Remaining = -1f; Flags = 0;
            TouchedPlayer = _ => { }; TouchedLava = Caught = () => { }; ReachedCheckpoint = CompletedObjective = _ => { }; Choose = _ => false; NameOf = id => "APE " + id;
        }
    }
}
