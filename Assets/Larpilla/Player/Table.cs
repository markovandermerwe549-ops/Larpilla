using System;
using System.Collections.Generic;
using Larpilla.Room;
using UnityEngine;

namespace Larpilla.Player
{
    /// <summary>
    /// The room that counts right now. Online it is the one you are in; otherwise a small private one that runs inside
    /// your own game with the very same referee. Fishing and travelling only ever talk to this, so there is one set of
    /// rules, whoever is around.
    /// </summary>
    public static class Table
    {
        public static RoomClient Client { get; private set; }
        /// <summary>Raised when another room takes over. Listen to the new client from here on.</summary>
        public static event Action<RoomClient> Changed;
        public static bool Online { get; private set; }
        internal static void Take(RoomClient c, bool online) { if (Client == c) return; Client = c; Online = online; Changed?.Invoke(c); }
        /// <summary>Called by the network when a room opens (its client) or is gone (null).</summary>
        public static void Sit(RoomClient online) { if (online != null) Take(online, true); else if (SoloRoom.Instance != null) SoloRoom.Instance.TakeOver(); }
        /// <summary>Calls the listener now and again for every later room.</summary>
        public static void Follow(Action<RoomClient> listener) { Changed += listener; if (Client != null) listener(Client); }
        public static void Unfollow(Action<RoomClient> listener) => Changed -= listener;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Client = null; Changed = null; Online = false; }
    }
}
