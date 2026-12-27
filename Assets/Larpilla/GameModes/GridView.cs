using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.GameModes
{
    /// <summary>One bullet: where it left, which way it went, and whom the shooter saw it find. Victim zero is nobody.</summary>
    public struct Shot { public Vector3 From, Direction; public ulong Victim; public bool Head; }

    /// <summary>
    /// The Grid as this player sees it. Written by whoever is in charge (the rules right here when alone, the network
    /// when not) and read by everything on screen. Also the one place the button and the pistol report to.
    /// </summary>
    public static class GridView
    {
        public static ulong LocalId;
        public static GridEntry Local { get; private set; }
        public static readonly List<GridEntry> Players = new List<GridEntry>(16);
        public static ulong Winner { get; private set; }
        public static float NextGame;
        /// <summary>How many players are in the arena right now.</summary>
        public static int Inside { get; private set; }
        public static Func<ulong, string> NameOf = id => "APE " + id;

        public static event Action Changed;
        public static event Action<GridEvent> Raised;
        /// <summary>Somebody else pulled a trigger.</summary>
        public static event Action<ulong, Shot> Fired;

        /// <summary>Wishes, granted by whoever runs the rules. Safe to call at any time.</summary>
        public static Action<bool> Go = _ => { }, UseHand = _ => { };
        public static Action<Shot> Shoot = _ => { };
        public static Action Reload = () => { };

        public static void Apply(IReadOnlyList<GridEntry> players, ulong winner, float nextGame)
        {
            if (!ReferenceEquals(players, Players)) { Players.Clear(); for (int i = 0; i < players.Count; i++) Players.Add(players[i]); }
            Winner = winner; NextGame = nextGame; Local = default; Inside = 0;
            foreach (var p in Players) { if (p.InGrid) Inside++; if (p.Id == LocalId) Local = p; }
            Changed?.Invoke();
        }
        public static bool TryGet(ulong id, out GridEntry e) { foreach (var p in Players) if (p.Id == id) { e = p; return true; } e = default; return false; }
        public static void Raise(GridEvent e) => Raised?.Invoke(e);
        public static void Fire(ulong by, Shot s) => Fired?.Invoke(by, s);

        /// <summary>Drops every listener. Called when play starts, so nothing leaks between editor sessions.</summary>
        public static void Reset()
        {
            Players.Clear(); Local = default; LocalId = 0; Winner = 0; NextGame = 0f; Inside = 0; Changed = null; Raised = null; Fired = null;
            Go = UseHand = _ => { }; Shoot = _ => { }; Reload = () => { }; NameOf = id => "APE " + id;
        }
    }
}
