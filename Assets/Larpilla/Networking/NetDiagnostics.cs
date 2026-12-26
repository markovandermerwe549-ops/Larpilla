using System;
using System.Collections.Generic;
using Larpilla.Room;
using UnityEngine;

namespace Larpilla.Networking
{
    /// <summary>Numbers and levers for the developer panel.</summary>
    public sealed class NetDiagnostics : IDiagnosticsService
    {
        readonly NetRoom room; long lastIn, lastOut; float at, inRate, outRate;
        public NetDiagnostics(NetRoom room) { this.room = room; }
        public string Summary
        {
            get
            {
                if (!room.IsOpen) return "NOT CONNECTED";
                var c = room.Client; var h = room.Host; long got = h != null ? h.BytesIn : c.BytesIn, sent = h != null ? h.BytesOut : c.BytesOut; float dt = Time.unscaledTime - at;
                if (dt > 0.9f) { inRate = Mathf.Max(0f, (got - lastIn) / dt); outRate = Mathf.Max(0f, (sent - lastOut) / dt); lastIn = got; lastOut = sent; at = Time.unscaledTime; }
                float worst = 0f, delay = 0f; foreach (var o in room.Others.Values) { worst = Mathf.Max(worst, o.Silence); delay = Mathf.Max(delay, c.MotionOf(o.Card.Slot).Delay); }
                return $"{(h != null ? "HOST" : "CLIENT")}  ROOM {c.Code}  SLOT {c.Slot}  PING {c.Ping * 1000f:0} MS\nIN {inRate / 1024f:0.0}  OUT {outRate / 1024f:0.0} KB/S   DROPPED {room.Link.Dropped}\nSMOOTHING {delay * 1000f:0} MS   QUIETEST PLAYER {worst:0.0} S";
            }
        }
        public IEnumerable<string> HostLog => room.Host != null ? room.Host.Log : (IEnumerable<string>)Array.Empty<string>();
        public void HostLocal() => room.StartLocal(true);
        public void JoinLocal(string address) => room.StartLocal(false, address);
        public void PullEveryone(Vector3 to) { if (room.IsOpen) foreach (int slot in room.Others.Keys) room.Client.Pull(slot, to); }
    }
}
