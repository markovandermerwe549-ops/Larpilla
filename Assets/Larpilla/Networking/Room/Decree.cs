using System;
using System.Security.Cryptography;
using System.Text;

namespace Larpilla.Room
{
    /// <summary>What the owner of the game made of somebody. Higher ones can act on lower ones, never the other way round.</summary>
    public enum Rank : byte { None, Custom, Tester, Moderator, Admin, CoOwner, Owner }

    /// <summary>
    /// One thing the owner decided about one player: a role, or a ban. It is signed with the owner's key, so any room can
    /// tell it is real without asking anybody, and nobody can write one for themselves. The newest one about a player counts.
    /// </summary>
    public sealed class Decree
    {
        public const int Version = 1, MaxBytes = 220, MaxLabel = 12; public const uint Forever = uint.MaxValue;
        /// <summary>Who it is about: see <see cref="IdOf"/>. And what they were called at the time.</summary>
        public string Subject = "", Name = "";
        /// <summary>Unix seconds.</summary>
        public uint Issued, BannedUntil;
        public Rank Rank; public string Label = ""; public byte R, G, B;
        /// <summary>The bytes as they were signed, signature last.</summary>
        public byte[] Raw { get; private set; } = Array.Empty<byte>();

        public bool Banned(long now) => BannedUntil > now;
        /// <summary>Takes something away, so everybody should hear of it. A role its holder shows around themselves.</summary>
        public bool Restricts(long now) => Banned(now) || Rank == Rank.None;

        byte[] Body() => new NetWriter(160).Begin().Byte(Version).Text(Subject).Text(Name).UInt(Issued).UInt(BannedUntil).Byte((byte)Rank).Text(Label).Byte(R).Byte(G).Byte(B).Copy();

        public Decree Sign(byte[] ownerSeed, byte[] ownerKey = null) { byte[] body = Body(), signature = Ed25519.Sign(body, ownerSeed, ownerKey); Raw = new byte[body.Length + signature.Length]; body.CopyTo(Raw, 0); signature.CopyTo(Raw, body.Length); return this; }

        /// <summary>Reads one. Says nothing yet about whether it is real.</summary>
        public static bool TryRead(ReadOnlySpan<byte> raw, out Decree d)
        {
            d = null; if (raw.Length <= Ed25519.SignatureBytes || raw.Length > MaxBytes) return false; var r = new NetReader(raw.Slice(0, raw.Length - Ed25519.SignatureBytes)); if (r.Byte() != Version) return false;
            var x = new Decree { Subject = r.Text(32), Name = r.Text(16), Issued = r.UInt(), BannedUntil = r.UInt(), Rank = (Rank)r.Byte(), Label = r.Text(MaxLabel), R = r.Byte(), G = r.Byte(), B = r.Byte() };
            if (r.Failed || r.Left != 0 || x.Subject.Length != 32 || x.Rank >= Rank.Owner) return false; // nobody can be made the owner
            x.Raw = raw.ToArray(); d = x; return true;
        }
        public bool Genuine(byte[] ownerKey) { int n = Raw.Length - Ed25519.SignatureBytes; if (n <= 0) return false; byte[] body = new byte[n], signature = new byte[Ed25519.SignatureBytes]; Array.Copy(Raw, body, n); Array.Copy(Raw, n, signature, 0, signature.Length); return Ed25519.Verify(body, signature, ownerKey); }

        // ---- names and proofs --------------------------------------------------------------------------------------

        /// <summary>A player is known by a fingerprint of their public key. Only the device that has the other half can prove it.</summary>
        public static string IdOf(byte[] publicKey) { using (var h = new SHA256Managed()) return BitConverter.ToString(h.ComputeHash(publicKey), 0, 16).Replace("-", "").ToLowerInvariant(); }
        /// <summary>What has to be signed to prove something to one host, once.</summary>
        public static byte[] Claim(string what, string challenge) => Encoding.UTF8.GetBytes("LARPILLA " + what + "|" + challenge);
        /// <summary>A moderator's order. Signed as well, so a dishonest host in the middle cannot give orders in somebody else's name.</summary>
        public static byte[] Order(string challenge, ModerateAction action, int slot, int number) => Claim("ORDER " + (byte)action + " " + slot + " " + number, challenge);

        public static string Title(Rank r) => r switch { Rank.Owner => "OWNER", Rank.CoOwner => "CO-OWNER", Rank.Admin => "ADMIN", Rank.Moderator => "MOD", Rank.Tester => "BETA TESTER", _ => "" };
        public static (byte r, byte g, byte b) Colour(Rank r) => r switch { Rank.Owner => (255, 196, 46), Rank.CoOwner => (255, 122, 40), Rank.Admin => (240, 58, 47), Rank.Moderator => (46, 204, 170), Rank.Tester => (176, 110, 255), _ => (233, 221, 198) };
        public static PlayerRights RightsOf(Rank r) => r >= Rank.CoOwner ? PlayerRights.Moderator | PlayerRights.Staff : r >= Rank.Moderator ? PlayerRights.Moderator : PlayerRights.None;
    }
}
