using System;
using System.Security.Cryptography;

namespace Larpilla.Room
{
    [Flags] public enum PlayerRights : byte { None = 0, Moderator = 1, Staff = 2 }

    /// <summary>
    /// What the backend says about an account. Signed by the server's private key, so a host can trust it without asking
    /// and nobody can grant themselves staff rights, trophies or a lifted ban. It answers one random challenge from one
    /// host, so a pass that host keeps is worthless anywhere else.
    /// </summary>
    public sealed class PlayerPass
    {
        public const int Version = 1, SignatureBytes = 256, MaxBytes = 640;
        public string AccountId = "", Challenge = "";
        public PlayerRights Rights;
        public uint Unlocks = 1;
        /// <summary>Unix seconds.</summary>
        public uint Expires, BannedUntil;

        /// <summary>The bytes the server signs. The Cloud Code module links this same file.</summary>
        public byte[] Body() => new NetWriter(128).Begin().Byte(Version).Byte((byte)Rights).UInt(Unlocks).UInt(Expires).UInt(BannedUntil).Text(AccountId).Text(Challenge).Copy();

        public static bool TryRead(ReadOnlySpan<byte> bytes, RSAParameters key, string challenge, long now, out PlayerPass pass, out string problem)
        {
            pass = null; problem = "BAD PASS";
            if (bytes.Length <= SignatureBytes || bytes.Length > MaxBytes || key.Modulus == null) return false;
            var body = bytes.Slice(0, bytes.Length - SignatureBytes).ToArray(); var signature = bytes.Slice(body.Length).ToArray();
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.PersistKeyInCsp = false; rsa.ImportParameters(key);
                if (!rsa.VerifyData(body, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) return false;
            }
            var r = new NetReader(body);
            if (r.Byte() != Version) return false;
            var p = new PlayerPass { Rights = (PlayerRights)r.Byte(), Unlocks = r.UInt(), Expires = r.UInt(), BannedUntil = r.UInt(), AccountId = r.Text(64), Challenge = r.Text(96) };
            if (r.Failed) return false;
            if (p.Expires <= now) { problem = "PASS EXPIRED"; return false; }
            if (p.Challenge != challenge) { problem = "PASS IS FOR ANOTHER ROOM"; return false; }
            pass = p; problem = null; return true;
        }

        /// <summary>Public key text file: base64 modulus, newline, base64 exponent.</summary>
        public static RSAParameters ParseKey(string text)
        {
            var lines = (text ?? "").Split('\n');
            if (lines.Length < 2 || lines[0].Trim().Length < 300) return default;
            try { return new RSAParameters { Modulus = Convert.FromBase64String(lines[0].Trim()), Exponent = Convert.FromBase64String(lines[1].Trim()) }; } catch (FormatException) { return default; }
        }
    }
}
