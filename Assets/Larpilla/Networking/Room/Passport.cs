using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Larpilla.Room
{
    /// <summary>
    /// Who this device is. It makes itself a key, once, and only the public half ever leaves it. Hosts ask for proof at the
    /// door, so nobody can borrow somebody else's role. The owner's devices hold a second key, which the owner code opens.
    /// </summary>
    public static class Passport
    {
        static byte[] seed, publicKey, ownerKey, crown; static string id, lockText; static DecreeBook book; static Task work; static int saved; static float saveAt; static Decree shown; static bool open;

        public static byte[] PublicKey { get { Open(); return publicKey; } }
        public static string Id { get { Open(); return id; } }
        /// <summary>Public key of whoever owns this game. Null in a copy of the project that has no owner.</summary>
        public static byte[] OwnerKey { get { Open(); return ownerKey; } }
        /// <summary>The owner code was typed on this device.</summary>
        public static bool IsOwner { get { Open(); return crown.Length > 0; } }
        public static DecreeBook Book { get { Open(); return book; } }
        /// <summary>The owner's newest word about whoever plays here.</summary>
        public static Decree Mine => Book.Find(Id);
        /// <summary>Something about this player changed: their role, or whether they are the owner.</summary>
        public static event Action Changed;
        /// <summary>The owner decided something, here and now. The room should hear of it.</summary>
        public static event Action<Decree> Decided;

        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        static string Place(string what) => "Larpilla." + what + Services.Identity; static string File_ => Path.Combine(Application.persistentDataPath, "decrees" + Services.Identity + ".bin");
        /// <summary>Copies that only pretend to be somebody, for testing, write nothing down.</summary>
        static bool Kept => !PlayerProfile.Frozen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { open = false; seed = publicKey = ownerKey = crown = null; book = null; work = null; shown = null; saved = 0; saveAt = 0f; Changed = null; Decided = null; }
        static void Open()
        {
            if (open) return; open = true; crown = Array.Empty<byte>(); var a = Resources.Load<TextAsset>("OwnerKey"); lockText = a != null ? a.text : ""; ownerKey = Lock.TryRead(lockText, out var l) ? l.Key : null;
            seed = Stored("Key"); if (seed.Length != Ed25519.SeedBytes) { seed = new byte[Ed25519.SeedBytes]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(seed); Store("Key", seed); }
            publicKey = Ed25519.PublicKey(seed); id = Decree.IdOf(publicKey); book = new DecreeBook(ownerKey ?? new byte[Ed25519.KeyBytes]); if (ownerKey == null) return;
            var c = Stored("Crown"); if (c.Length == Ed25519.SeedBytes && Same(Ed25519.PublicKey(c), ownerKey)) crown = c;
            try { if (Kept && File.Exists(File_)) book.Load(File.ReadAllBytes(File_)); } catch (Exception e) { Debug.LogWarning("The list of roles and bans could not be read: " + e.Message); }
        }
        static byte[] Stored(string what) { try { return Kept ? Convert.FromBase64String(PlayerPrefs.GetString(Place(what), "")) : Array.Empty<byte>(); } catch (FormatException) { return Array.Empty<byte>(); } }
        static void Store(string what, byte[] value) { if (!Kept) return; PlayerPrefs.SetString(Place(what), Convert.ToBase64String(value)); PlayerPrefs.Save(); }
        static bool Same(byte[] a, byte[] b) { if (a.Length != b.Length) return false; int d = 0; for (int i = 0; i < a.Length; i++) d |= a[i] ^ b[i]; return d == 0; }

        // ---- at the door -------------------------------------------------------------------------------------------

        /// <summary>Answers a host who asks who we are. The crown is empty for everybody but the owner.</summary>
        public static (byte[] proof, byte[] crown) Prove(string challenge) { Open(); return (Ed25519.Sign(Decree.Claim("PLAYER", challenge), seed, publicKey), IsOwner ? Ed25519.Sign(Decree.Claim("OWNER", challenge), crown, ownerKey) : Array.Empty<byte>()); }
        public static byte[] Seal(byte[] order) { Open(); return Ed25519.Sign(order, seed, publicKey); }
        /// <summary>Whether the owner has banned this player, and how to say so.</summary>
        public static bool Banned(out string why) { var d = Mine; bool b = d != null && !IsOwner && d.Banned(Now); why = b ? RoomHost.Banned(d, Now) : ""; return b; }

        // ---- the owner ---------------------------------------------------------------------------------------------

        /// <summary>Tries an owner code. Takes a moment on purpose, so that guessing gets nobody anywhere.</summary>
        public static async Task<bool> Claim(string code)
        {
            Open(); if (!Lock.TryRead(lockText, out var l)) return false; byte[] found = await Task.Run(() => l.Open(code)); if (found == null) return false;
            crown = found; Store("Crown", crown); Changed?.Invoke(); return true;
        }

        /// <summary>Gives somebody a role, takes it away, or bans them. Only does something on the owner's device.</summary>
        public static async Task<Decree> Decide(string subject, string name, Rank rank, string label = "", byte r = 0, byte g = 0, byte b = 0, uint bannedUntil = 0)
        {
            if (!IsOwner || string.IsNullOrEmpty(subject) || subject == Id) return null; var old = Book.Find(subject); uint at = (uint)Now; if (old != null && old.Issued >= at) at = old.Issued + 1;
            var d = new Decree { Subject = subject, Name = name, Issued = at, Rank = rank, Label = label, R = r, G = g, B = b, BannedUntil = bannedUntil }; byte[] with = crown, key = ownerKey; await Task.Run(() => d.Sign(with, key)); if (!book.Take(d.Raw, out _)) return null; Decided?.Invoke(d); return d;
        }
        public static uint In(int hours) => hours <= 0 ? Decree.Forever : (uint)(Now + hours * 3600L);

        // ---- every frame -------------------------------------------------------------------------------------------

        /// <summary>Checks what others told us, a little at a time and out of the way, and keeps what is true.</summary>
        public static void Tick(float now)
        {
            if (!open || ownerKey == null) return; if (book.Busy && (work == null || work.IsCompleted)) work = Task.Run(() => book.Work(3));
            if (book.Version == saved) return; if (saveAt == 0f) saveAt = now + 1f; var mine = Mine; if (!ReferenceEquals(mine, shown)) { shown = mine; Changed?.Invoke(); }
            if (now < saveAt) return; saveAt = 0f; saved = book.Version; if (!Kept) return;
            try { File.WriteAllBytes(File_, book.Save()); } catch (Exception e) { Debug.LogWarning("The list of roles and bans could not be saved: " + e.Message); }
        }

        /// <summary>
        /// What the game knows about the owner: enough to recognise a code, not enough to find one. The master code is the
        /// owner's secret itself, stretched. The short codes from Tools/OwnerPanel each open a small box with that secret in it.
        /// </summary>
        public sealed class Lock
        {
            public const int ShortCode = 10, LongCode = 16; const int Tag = 4, Box = Tag + 32;
            public byte[] Salt, Key, Boxes = Array.Empty<byte>(); public int Rounds, ShortRounds;
            public static bool TryRead(string text, out Lock l)
            {
                l = null; var p = (text ?? "").Split(new[] { '\n', '\r', ' ' }, StringSplitOptions.RemoveEmptyEntries); if (p.Length != 3 && p.Length != 5 || !int.TryParse(p[1], out int rounds)) return false;
                try { l = new Lock { Salt = Convert.FromBase64String(p[0]), Rounds = rounds, Key = Convert.FromBase64String(p[2]) }; if (p.Length == 5) { l.ShortRounds = int.Parse(p[3]); l.Boxes = Convert.FromBase64String(p[4]); } } catch (FormatException) { l = null; return false; }
                return l.Key.Length == Ed25519.KeyBytes && rounds > 0 && l.Boxes.Length % Box == 0;
            }

            /// <summary>The owner's secret key, or null if this is no owner code.</summary>
            public byte[] Open(string code)
            {
                var clean = new StringBuilder(); foreach (char c in (code ?? "").ToUpperInvariant()) if (c >= 'A' && c <= 'Z' || c >= '0' && c <= '9') clean.Append(c); if (clean.Length == 0) return null; string text = clean.ToString();
                if (text.Length != ShortCode || Boxes.Length == 0) { var key = Stretch(text, Salt, Rounds); return Same(Ed25519.PublicKey(key), Key) ? key : null; }
                var k = Stretch(text, Salt, ShortRounds); byte[] tag = Digest(k, 1), pad = Digest(k, 2);
                for (int at = 0; at < Boxes.Length; at += Box) { int d = 0; for (int i = 0; i < Tag; i++) d |= Boxes[at + i] ^ tag[i]; if (d != 0) continue; var inside = new byte[32]; for (int i = 0; i < 32; i++) inside[i] = (byte)(Boxes[at + Tag + i] ^ pad[i]); if (Same(Ed25519.PublicKey(inside), Key)) return inside; }
                return null;
            }
            static byte[] Digest(byte[] key, byte what) { var b = new byte[33]; key.CopyTo(b, 0); b[32] = what; using (var h = new SHA256Managed()) return h.ComputeHash(b); }
            /// <summary>PBKDF2 with HMAC-SHA256, one block long.</summary>
            static byte[] Stretch(string code, byte[] salt, int rounds)
            {
                var key = new byte[32]; using (var h = new HMACSHA256(Encoding.ASCII.GetBytes(code))) { var first = new byte[salt.Length + 4]; salt.CopyTo(first, 0); first[first.Length - 1] = 1; var u = h.ComputeHash(first); u.CopyTo(key, 0); for (int i = 1; i < rounds; i++) { u = h.ComputeHash(u); for (int k = 0; k < 32; k++) key[k] ^= u[k]; } } return key;
            }
        }
    }
}
