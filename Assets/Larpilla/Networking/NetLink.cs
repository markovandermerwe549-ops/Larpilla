using System;
using System.Collections.Generic;
using Larpilla.Room;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Larpilla.Networking
{
    /// <summary>
    /// Carries room messages over Netcode for GameObjects, whatever transport is underneath. The host's own player goes
    /// through the same door as everyone else, one frame later, so there is no special case to get wrong.
    /// </summary>
    public sealed class NetLink : IRoomLink
    {
        const string Channel = "larp";
        const int MaxMessage = 6000;
        readonly NetworkManager net;
        readonly Queue<byte[]> toMe = new Queue<byte[]>(), fromMe = new Queue<byte[]>();
        byte[] scratch = new byte[MaxMessage];
        public RoomHost Host; public RoomClient Client;
        public int Dropped { get; private set; }

        public NetLink(NetworkManager net) { this.net = net; }
        public void Open() => net.CustomMessagingManager.RegisterNamedMessageHandler(Channel, OnMessage);
        public void Close() { net.CustomMessagingManager?.UnregisterNamedMessageHandler(Channel); toMe.Clear(); fromMe.Clear(); Host = null; }

        void OnMessage(ulong sender, FastBufferReader reader)
        {
            int n = reader.Length - reader.Position; if (n <= 0 || n > MaxMessage) { Dropped++; return; }
            reader.ReadBytesSafe(ref scratch, n);
            if (net.IsServer) Host?.Receive(sender, new ReadOnlySpan<byte>(scratch, 0, n), Time.unscaledTime); else Client?.Receive(new ReadOnlySpan<byte>(scratch, 0, n), Time.unscaledTime);
        }

        /// <summary>Client to host.</summary>
        public void SendUp(ReadOnlySpan<byte> message, bool reliable) { if (net.IsServer) fromMe.Enqueue(message.ToArray()); else Post(NetworkManager.ServerClientId, message, reliable); }
        /// <summary>Host to client.</summary>
        public void Send(ulong client, ReadOnlySpan<byte> message, bool reliable) { if (client == net.LocalClientId) toMe.Enqueue(message.ToArray()); else Post(client, message, reliable); }

        void Post(ulong to, ReadOnlySpan<byte> message, bool reliable)
        {
            if (!net.IsListening || net.ShutdownInProgress || message.Length > MaxMessage) { Dropped++; return; }
            message.CopyTo(scratch);
            using var w = new FastBufferWriter(message.Length, Allocator.Temp); w.WriteBytesSafe(scratch, message.Length);
            // One reliable pipeline for everything, or a large welcome could be overtaken by what happened after it.
            net.CustomMessagingManager.SendNamedMessage(Channel, to, w, reliable ? NetworkDelivery.ReliableFragmentedSequenced : NetworkDelivery.Unreliable);
        }

        public void Pump(float now)
        {
            for (int n = fromMe.Count; n > 0; n--) Host?.Receive(net.LocalClientId, fromMe.Dequeue(), now);
            for (int n = toMe.Count; n > 0; n--) Client?.Receive(toMe.Dequeue(), now);
        }

        public void Disconnect(ulong client, string reason) { if (net.IsServer && client != net.LocalClientId) net.DisconnectClient(client, reason); }
        public float RoundTrip(ulong client) => client == net.LocalClientId || !net.IsListening ? 0f : net.NetworkConfig.NetworkTransport.GetCurrentRtt(client) * 0.001f;
    }
}
