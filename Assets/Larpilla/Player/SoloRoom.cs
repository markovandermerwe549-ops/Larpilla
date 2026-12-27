using System;
using System.Collections.Generic;
using Larpilla.Room;
using UnityEngine;

namespace Larpilla.Player
{
    /// <summary>A room for one, with a real referee.</summary>
    [DefaultExecutionOrder(-60)]
    public sealed class SoloRoom : MonoBehaviour, IRoomLink
    {
        public static SoloRoom Instance { get; private set; }
        public LocalPlayer player;
        public RoomHost Host { get; private set; } public RoomClient Client { get; private set; }
        readonly Queue<byte[]> up = new Queue<byte[]>(), down = new Queue<byte[]>(); float poseAt; bool teleported;

        void OnEnable() { Instance = this; player.Teleported += Jumped; if (!Table.Online) TakeOver(); /* also when the game was started over and an older one is still listed */ }
        void OnDisable() { player.Teleported -= Jumped; if (Instance == this) Instance = null; }
        void Jumped() => teleported = true;

        public void TakeOver()
        {
            up.Clear(); down.Clear(); var p = PlayerProfile.Current; Host = new RoomHost(this, new RoomRules { RoomId = "solo", Private = true, TrustClaims = true, MaxPlayers = 1 }, WorldFacts.Shipped, Computer.TerminalView.Filter, Environment.TickCount);
            Client = new RoomClient((m, reliable) => up.Enqueue(m.ToArray())); Client.Placed += (to, yaw) => player.Teleport(to, yaw); Table.Take(Client, false);
            var card = Host.Approve(new JoinTicket { AccountId = "solo", Name = p.name, Outfit = Array.Empty<ushort>(), Desktop = !player.IsVR }.Pack(), true, out _); if (card != null) Host.Greet(1, card, Time.unscaledTime); Pump();
        }

        void IRoomLink.Send(ulong client, ReadOnlySpan<byte> message, bool reliable) => down.Enqueue(message.ToArray());
        void IRoomLink.Disconnect(ulong client, string reason) { if (Table.Client == Client) Debug.LogWarning("The room for one closed: " + reason); }
        float IRoomLink.RoundTrip(ulong client) => 0f;

        void Pump() { float now = Time.unscaledTime; while (up.Count > 0) Host.Receive(1, up.Dequeue(), now); while (down.Count > 0) Client.Receive(down.Dequeue(), now); }
        void Update()
        {
            if (Table.Client != Client || Host == null) return; float now = Time.unscaledTime; Pump(); Host.Tick(now, Time.unscaledDeltaTime); Pump(); if (player.Body == null || now < poseAt) return;
            poseAt = now + 0.1f; var s = player.avatar.Pose; s.Time = now; s.Teleported = teleported; teleported = false; Host.Find(1)?.Check.ExpectTeleport(); Client.SendPose(s); // nobody to cheat in here
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => Instance = null;
    }
}
