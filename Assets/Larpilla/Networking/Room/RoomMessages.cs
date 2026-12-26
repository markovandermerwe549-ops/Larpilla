using System;
using Larpilla.Cosmetics;
using UnityEngine;

namespace Larpilla.Room
{
    public enum RoomMessage : byte
    {
        // player to host
        Pose = 1, Report, Vote, Looks, PropClaim, PropMove, PropSpawn, PropClear, Moderate, Ping, SetVar, Answer,
        // host to player
        Welcome = 32, Joined, Left, LooksChanged, Poses, Mode, ModeEvent, PropOwner, PropMoved, PropSpawned, PropsCleared, Pong, Votes, Creature, Pull, Var, Challenge
    }

    public enum WorldReport : byte { Touched, Lava, Checkpoint, Objective }
    /// <summary>Small numbers the whole room shares.</summary>
    public enum RoomVar : byte { GravityTenths, Count }
    public enum ModerateAction : byte { Remove, Pull }

    /// <summary>What everyone in the room knows about a player.</summary>
    public sealed class PlayerCard
    {
        public byte Slot;
        public string AccountId = "", Name = "";
        public byte FurR = 2, FurG = 6, FurB = 6;
        public readonly ushort[] Outfit = new ushort[Wardrobe.Slots];
        public PlayerRights Rights;
        public bool Desktop, Host;
        /// <summary>Known to the host only: what they have earned, and what they asked to wear.</summary>
        public uint Unlocks = 1; public ushort[] Wanted = Array.Empty<ushort>();

        /// <summary>Id used by game modes. Zero means nobody, so slots are shifted by one.</summary>
        public ulong Id => (ulong)(Slot + 1);

        public void Write(NetWriter w)
        {
            w.Byte(Slot).Text(AccountId).Text(Name).Byte(FurR).Byte(FurG).Byte(FurB).Byte((byte)Rights | (Desktop ? 64 : 0) | (Host ? 128 : 0));
            foreach (ushort o in Outfit) w.UShort(o);
        }
        public static PlayerCard Read(ref NetReader r)
        {
            var c = new PlayerCard { Slot = r.Byte(), AccountId = r.Text(64), Name = r.Text(16), FurR = Digit(r.Byte()), FurG = Digit(r.Byte()), FurB = Digit(r.Byte()) };
            int flags = r.Byte(); c.Rights = (PlayerRights)(flags & 3); c.Desktop = (flags & 64) != 0; c.Host = (flags & 128) != 0;
            for (int i = 0; i < c.Outfit.Length; i++) c.Outfit[i] = r.UShort();
            return c;
        }
        public static byte Digit(int v) => (byte)Mathf.Clamp(v, 0, 9);
    }

    /// <summary>Sent once, before a player is let in.</summary>
    public sealed class JoinTicket
    {
        public const ushort ProtocolVersion = 4;
        public ushort Version = ProtocolVersion;
        public bool Desktop;
        public string AccountId = "", Name = "";
        public byte FurR, FurG, FurB;
        public ushort[] Outfit = Array.Empty<ushort>();
        /// <summary>Only honoured in rooms that trust their players, such as a local network test.</summary>
        public uint ClaimedUnlocks = 1;

        public byte[] Pack()
        {
            var w = new NetWriter().Begin().UShort(Version).Bool(Desktop).Text(AccountId).Text(Name).Byte(FurR).Byte(FurG).Byte(FurB).UInt(ClaimedUnlocks).Byte(Outfit.Length);
            foreach (ushort o in Outfit) w.UShort(o);
            return w.Copy();
        }
        public static bool TryRead(ReadOnlySpan<byte> bytes, out JoinTicket t)
        {
            var r = new NetReader(bytes); t = new JoinTicket { Version = r.UShort() };
            if (r.Failed || t.Version != ProtocolVersion) return !r.Failed;  // an older build: readable enough to say so
            t.Desktop = r.Bool(); t.AccountId = r.Text(64); t.Name = r.Text(16); t.FurR = PlayerCard.Digit(r.Byte()); t.FurG = PlayerCard.Digit(r.Byte()); t.FurB = PlayerCard.Digit(r.Byte()); t.ClaimedUnlocks = r.UInt();
            int n = r.Byte(); if (n > 32) return false; t.Outfit = new ushort[n]; for (int i = 0; i < n; i++) t.Outfit[i] = r.UShort();
            return !r.Failed;
        }
    }

    /// <summary>Position of something loose: a ball, a crate, a sandbox toy.</summary>
    public struct PropState
    {
        public const byte Nobody = 255;
        public ushort Id;
        public byte Owner;
        public bool Held, LeftHand;
        public Vector3 Position, Velocity, Spin;
        public Quaternion Rotation;

        public void Write(NetWriter w) { w.UShort(Id).Byte(Owner).Byte((Held ? 1 : 0) | (LeftHand ? 2 : 0)).Vector(Position).Vector(Velocity).Vector(Spin).Float(Rotation.x).Float(Rotation.y).Float(Rotation.z).Float(Rotation.w); }
        public static PropState Read(ref NetReader r)
        {
            var s = new PropState { Id = r.UShort(), Owner = r.Byte() }; int f = r.Byte(); s.Held = (f & 1) != 0; s.LeftHand = (f & 2) != 0;
            s.Position = r.Vector(); s.Velocity = r.Vector(); s.Spin = r.Vector(); var q = new Quaternion(r.Float(), r.Float(), r.Float(), r.Float());
            s.Rotation = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w > 0.5f ? q.normalized : Quaternion.identity; return s;
        }
    }

    /// <summary>How the room reaches the other machines. The game uses Relay; tests use a list.</summary>
    public interface IRoomLink
    {
        void Send(ulong client, ReadOnlySpan<byte> message, bool reliable);
        void Disconnect(ulong client, string reason);
        /// <summary>Round trip in seconds.</summary>
        float RoundTrip(ulong client);
    }
}
