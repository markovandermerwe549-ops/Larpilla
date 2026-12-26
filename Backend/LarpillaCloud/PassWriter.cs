using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LarpillaCloud
{
    /// <summary>Writes and signs the pass that hosts verify. The layout must match PlayerPass.cs in the game; a test holds them together.</summary>
    public static class PassWriter
    {
        const byte Version = 1;
        public static byte[] Sign(string privateKeyPem, string accountId, string challenge, byte rights, uint unlocks, uint expires, uint bannedUntil)
        {
            using var stream = new MemoryStream(); using var w = new BinaryWriter(stream);
            w.Write(Version); w.Write(rights); w.Write(unlocks); w.Write(expires); w.Write(bannedUntil); Text(w, accountId); Text(w, challenge); w.Flush();
            var body = stream.ToArray(); using var rsa = RSA.Create(); rsa.ImportFromPem(privateKeyPem);
            var signature = rsa.SignData(body, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); var pass = new byte[body.Length + signature.Length]; body.CopyTo(pass, 0); signature.CopyTo(pass, body.Length); return pass;
        }
        static void Text(BinaryWriter w, string s) { var b = Encoding.UTF8.GetBytes(s); if (b.Length > 255) throw new ArgumentException("too long"); w.Write((byte)b.Length); w.Write(b); }
    }
}
