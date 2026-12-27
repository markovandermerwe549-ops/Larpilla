using Larpilla.Arena;
using Larpilla.Maps;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Player
{
    /// <summary>
    /// Takes you from map to map: loads the one you want, asks the room to put you there, and lets go of the one you
    /// left. The Grid keeps its own door, because entering it also means joining its game.
    /// </summary>
    public sealed class Travel : MonoBehaviour
    {
        public LocalPlayer player; public Vignette ring;
        /// <summary>Where you asked to be. Survives a lost connection.</summary>
        public static byte Wanted { get; private set; }
        /// <summary>Where you are.</summary>
        public static byte Here { get; private set; }
        public static bool OnTheWay => Wanted != Here;
        /// <summary>0..1, straight from the loader.</summary>
        public static float Loading => MapStreamer.Instance != null ? MapStreamer.Instance.Progress(Places.Maps[Wanted]) : 0f;
        public static event System.Action<byte> Arrived;
        static float askAt, dark;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Wanted = Here = 0; askAt = dark = 0f; Arrived = null; }

        /// <summary>Go. Pressing the same button twice does nothing the second time.</summary>
        public static void To(byte place)
        {
            var streamer = MapStreamer.Instance; if (streamer == null || place >= Places.Maps.Length || place == Wanted && OnTheWay) return;
            if (Here == Places.Grid && place != Places.Grid) { Wanted = place; GridPresenter.Travel(false); if (place == Places.Home) return; }
            if (place == Places.Grid) { Wanted = place; GridPresenter.Travel(true); return; }
            Wanted = place; askAt = 0f; streamer.Request(Places.Maps[place], true); if (place == Here) { askAt = -1f; } // here already: a way out of a tight spot
        }
        /// <summary>The Grid's own button and door tell us what they did.</summary>
        internal static void Follow(bool grid) { if (grid) Wanted = Places.Grid; else if (Wanted == Places.Grid) Wanted = Places.Home; }

        void OnEnable() { Wanted = Here = Places.Home; askAt = 0f; Table.Follow(OnRoom); } void OnDisable() { Table.Unfollow(OnRoom); if (room != null) room.Placed -= OnPlaced; }
        RoomClient room;
        void OnRoom(RoomClient c) { if (room != null) room.Placed -= OnPlaced; room = c; c.Placed += OnPlaced; askAt = 0f; if (Here != Places.Grid) c.Go(Here, true); }

        /// <summary>The Grid's own rules moved us while we were alone.</summary>
        internal static void Stand(byte place) { byte was = Here; if (was == place) return; Here = place; if (Wanted == was) Wanted = place; Arrived?.Invoke(place); }
        /// <summary>The room has put us somewhere: that is where we are now.</summary>
        void OnPlaced(Vector3 at, float yaw)
        {
            byte now = Here; float best = float.MaxValue; for (byte i = 0; i < Places.Maps.Length; i++) { var m = WorldFacts.Shipped.Find(Places.Maps[i]); if (m == null) continue; float d = (m.Centre - at).sqrMagnitude; if (d < best) { best = d; now = i; } }
            byte was = Here; Here = now; if (was != now) { if (was != Places.Home && was != now) MapStreamer.Instance.Release(Places.Maps[was]); Arrived?.Invoke(now); }
        }

        void Update()
        {
            if (askAt < 0f || OnTheWay && Wanted != Places.Grid && !(Here == Places.Grid && Wanted == Places.Home))
            {
                if (Time.unscaledTime < askAt || Table.Client == null || !MapStreamer.Instance.IsReady(Places.Maps[Wanted])) return; if (Arena.GridPresenter.Wanted) return; askAt = Time.unscaledTime + 1.5f; Table.Client.Go(Wanted);
            }
        }
    }
}
