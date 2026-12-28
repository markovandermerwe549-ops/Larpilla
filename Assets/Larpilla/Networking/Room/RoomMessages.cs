using System;
using Larpilla.Cosmetics;
using UnityEngine;

namespace Larpilla.Room
{
    public enum RoomMessage : byte
    {
        // player to host
        Pose = 1, Go, Hand, Shoot, Reload, Looks, PropClaim, PropMove, PropSpawn, PropClear, Moderate, Ping, Answer, Voice, Decrees, Cast, Strike, Land, Unhook, Rod, FishOut, FishGone, Note, Machine, Pet, PetStroke,
        // host to player
        Welcome = 32, Joined, Left, LooksChanged, Poses, Grid, GridEvent, Shot, PropOwner, PropMoved, PropSpawned, PropsCleared, Pong, Place, Challenge, Said, Decreed, Bite, Hooked, Caught, RodSeen, Moved, Ran, Noted, MachineSeen, PetSeen, PetStroked
    }

    public enum ModerateAction : byte { Remove, Pull, Silence }

    /// <summary>What everyone in the room knows about a player.</summary>
    public sealed class PlayerCard
    {
        public byte Slot;
        public string AccountId = "", Name = "";
        public byte FurR = 47, FurG = 134, FurB = 232;
        /// <summary>The pet they brought: which kind, its coat, its hat and what they call it. Kind 0 is none.</summary>
        public PetLook Pet;
        public readonly ushort[] Outfit = new ushort[Wardrobe.Slots];
        public PlayerRights Rights;
        /// <summary>Silenced: the host passes on nothing they say.</summary>
        public bool Desktop, Host, Silenced;
        /// <summary>Fingerprint of the key they proved to have. Empty where nobody checks.</summary>
        public string Key = "";
        /// <summary>What the owner made of them, and what it says above their head.</summary>
        public Rank Rank; public string Label = ""; public byte TagR, TagG, TagB;
        /// <summary>Known to the host only: the name they asked for, the key they claim, and the question they were asked.</summary>
        public string AskedName = "", Challenge = ""; public byte[] PublicKey = Array.Empty<byte>(), Told = Array.Empty<byte>();
        /// <summary>Known to the host only: what they have earned, and what they asked to wear.</summary>
        /// <summary>Which map they are in, by its number in <see cref="Places"/>, and the level they say they have reached.</summary>
        public byte Place; public ushort Level = 1;
        public uint Unlocks = 1; public ushort[] Wanted = Array.Empty<ushort>();

        /// <summary>Id used by the rules. Zero means nobody, so slots are shifted by one.</summary>
        public ulong Id => (ulong)(Slot + 1);

        public void Write(NetWriter w)
        {
            w.Byte(Slot).Text(AccountId).Text(Name).Byte(FurR).Byte(FurG).Byte(FurB).Byte((byte)Rights | (Silenced ? 32 : 0) | (Desktop ? 64 : 0) | (Host ? 128 : 0));
            foreach (ushort o in Outfit) w.UShort(o);
            w.Text(Key).Byte((byte)Rank).Text(Label).Byte(TagR).Byte(TagG).Byte(TagB).Byte(Place).UShort(Level); Pet.Write(w);
        }
        public static PlayerCard Read(ref NetReader r)
        {
            var c = new PlayerCard { Slot = r.Byte(), AccountId = r.Text(64), Name = r.Text(16), FurR = r.Byte(), FurG = r.Byte(), FurB = r.Byte() };
            int flags = r.Byte(); c.Rights = (PlayerRights)(flags & 3); c.Silenced = (flags & 32) != 0; c.Desktop = (flags & 64) != 0; c.Host = (flags & 128) != 0;
            for (int i = 0; i < c.Outfit.Length; i++) c.Outfit[i] = r.UShort();
            c.Key = r.Text(32); c.Rank = (Rank)r.Byte(); c.Label = r.Text(Decree.MaxLabel); c.TagR = r.Byte(); c.TagG = r.Byte(); c.TagB = r.Byte(); c.Place = r.Byte(); c.Level = r.UShort(); c.Pet = PetLook.Read(ref r); return c;
        }

        /// <summary>Gives them a role, or takes it away. Custom roles bring their own words and colour.</summary>
        public void Wear(Rank rank, string label = "", byte r = 0, byte g = 0, byte b = 0)
        {
            Rights = Rights & ~Decree.RightsOf(Rank) | Decree.RightsOf(rank); Rank = rank;
            if (rank == Rank.Custom) { Label = label; TagR = r; TagG = g; TagB = b; } else { Label = Decree.Title(rank); (TagR, TagG, TagB) = Decree.Colour(rank); }
        }
    }

    /// <summary>Sent once, before a player is let in.</summary>
    public sealed class JoinTicket
    {
        public const ushort ProtocolVersion = 12;
        public ushort Version = ProtocolVersion;
        public bool Desktop;
        public string AccountId = "", Name = "";
        public byte FurR, FurG, FurB;
        public ushort[] Outfit = Array.Empty<ushort>();
        /// <summary>Only honoured in rooms that trust their players, such as a local network test.</summary>
        public uint ClaimedUnlocks = 1;
        public ushort Level = 1;
        /// <summary>The public half of this player's key, and the owner's newest word about them.</summary>
        public byte[] Key = Array.Empty<byte>(), Decree = Array.Empty<byte>();

        public byte[] Pack()
        {
            var w = new NetWriter().Begin().UShort(Version).Bool(Desktop).Text(AccountId).Text(Name).Byte(FurR).Byte(FurG).Byte(FurB).UInt(ClaimedUnlocks).Byte(Outfit.Length);
            foreach (ushort o in Outfit) w.UShort(o);
            return w.Blob(Key).Blob(Decree).UShort(Level).Copy();
        }
        public static bool TryRead(ReadOnlySpan<byte> bytes, out JoinTicket t)
        {
            var r = new NetReader(bytes); t = new JoinTicket { Version = r.UShort() };
            if (r.Failed || t.Version != ProtocolVersion) return !r.Failed;  // an older build: readable enough to say so
            t.Desktop = r.Bool(); t.AccountId = r.Text(64); t.Name = r.Text(16); t.FurR = r.Byte(); t.FurG = r.Byte(); t.FurB = r.Byte(); t.ClaimedUnlocks = r.UInt();
            int n = r.Byte(); if (n > 32) return false; t.Outfit = new ushort[n]; for (int i = 0; i < n; i++) t.Outfit[i] = r.UShort();
            t.Key = r.Blob(Ed25519.KeyBytes); t.Decree = r.Blob(Room.Decree.MaxBytes); t.Level = r.UShort(); return !r.Failed;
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

    /// <summary>The maps, by the number players send when they want to go there. Saved nowhere, but both ends must agree.</summary>
    public static class Places
    {
        public const byte Home = 0, Grid = 1, Lake = 2, Plaza = 3;
        public static readonly string[] Maps = { "Den", "Grid", "Lake", "Plaza" };
        public static readonly string[] Names = { "SPAWN ROOM", "THE GRID", "LARPILLA LAKE", "LARPILLA PLAZA" };
    }

    /// <summary>What somebody's fishing rod looks like from outside. Sent several times a second while it is out, and lost without harm.</summary>
    public struct RodState
    {
        public bool Out, Left, LineOut, Hooked; public byte Rod, Reel, Bobber; public Vector3 Float; /// <summary>0..1</summary>
        public float Tension; public ushort Fish; public int Grams;
        public void Write(NetWriter w) { w.Byte((Out ? 1 : 0) | (Left ? 2 : 0) | (LineOut ? 4 : 0) | (Hooked ? 8 : 0)).Byte(Rod).Byte(Reel).Byte(Bobber).Vector(Float).Byte((int)(Mathf.Clamp01(Tension) * 255f)).UShort(Fish).UInt((uint)Grams); }
        public static RodState Read(ref NetReader r) { int f = r.Byte(); return new RodState { Out = (f & 1) != 0, Left = (f & 2) != 0, LineOut = (f & 4) != 0, Hooked = (f & 8) != 0, Rod = r.Byte(), Reel = r.Byte(), Bobber = r.Byte(), Float = r.Vector(), Tension = r.Byte() / 255f, Fish = r.UShort(), Grams = (int)Math.Min(r.UInt(), 100000000u) }; }
    }

    /// <summary>A caught fish lying about: what it is and the name it was given when it left the water.</summary>
    public struct FishTag { public ushort Species; public int Grams; public string Key; public void Write(NetWriter w) => w.UShort(Species).UInt((uint)Grams).Text(Key); public static FishTag Read(ref NetReader r) => new FishTag { Species = r.UShort(), Grams = (int)Math.Min(r.UInt(), 100000000u), Key = r.Text(32) }; }

    /// <summary>How the room reaches the other machines. The game uses Relay; tests use a list.</summary>
    public interface IRoomLink
    {
        void Send(ulong client, ReadOnlySpan<byte> message, bool reliable);
        void Disconnect(ulong client, string reason);
        /// <summary>Round trip in seconds.</summary>
        float RoundTrip(ulong client);
    }
}
