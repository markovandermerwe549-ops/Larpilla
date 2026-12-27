using System;
using System.Security.Cryptography;

namespace Larpilla.Room
{
    /// <summary>
    /// Ed25519 signatures (RFC 8032), small and without any library, because Unity has no elliptic curves on Quest. The
    /// layout follows TweetNaCl, which is in the public domain: numbers are sixteen limbs of sixteen bits.
    /// </summary>
    public static class Ed25519
    {
        public const int SeedBytes = 32, KeyBytes = 32, SignatureBytes = 64;
        static readonly long[] Zero = new long[16], One = Small(1), D = { 0x78a3, 0x1359, 0x4dca, 0x75eb, 0xd8ab, 0x4141, 0x0a4d, 0x0070, 0xe898, 0x7779, 0x4079, 0x8cc7, 0xfe73, 0x2b6f, 0x6cee, 0x5203 }, D2 = { 0xf159, 0x26b2, 0x9b94, 0xebd6, 0xb156, 0x8283, 0x149a, 0x00e0, 0xd130, 0xeef3, 0x80f2, 0x198e, 0xfce7, 0x56df, 0xd9dc, 0x2406 },
            X = { 0xd51a, 0x8f25, 0x2d60, 0xc956, 0xa7b2, 0x9525, 0xc760, 0x692c, 0xdc5c, 0xfdd6, 0xe231, 0xc0a4, 0x53fe, 0xcd6e, 0x36d3, 0x2169 }, Y = { 0x6658, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666 }, I = { 0xa0b0, 0x4a0e, 0x1b27, 0xc4ee, 0xe478, 0xad2f, 0x1806, 0x2f43, 0xd7a7, 0x3dfb, 0x0099, 0x2b4d, 0xdf0b, 0x4fc1, 0x2480, 0x2b83 };
        static readonly long[] L = { 0xed, 0xd3, 0xf5, 0x5c, 0x1a, 0x63, 0x12, 0x58, 0xd6, 0x9c, 0xf7, 0xa2, 0xde, 0xf9, 0xde, 0x14, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x10 };

        static long[] Small(long v) { var r = new long[16]; r[0] = v; return r; }
        static void Set(long[] r, long[] a) => Array.Copy(a, r, 16);
        static void Carry(long[] o) { for (int i = 0; i < 16; i++) { o[i] += 1L << 16; long c = o[i] >> 16; o[(i + 1) % 16] += (c - 1) * (i == 15 ? 38 : 1); o[i] -= c << 16; } }
        static void Swap(long[] p, long[] q, int b) { long c = ~(b - 1L); for (int i = 0; i < 16; i++) { long t = c & (p[i] ^ q[i]); p[i] ^= t; q[i] ^= t; } }
        static byte[] Pack(long[] n)
        {
            var o = new byte[32]; var m = new long[16]; var t = (long[])n.Clone(); Carry(t); Carry(t); Carry(t);
            for (int j = 0; j < 2; j++)
            {
                m[0] = t[0] - 0xffed; for (int i = 1; i < 15; i++) { m[i] = t[i] - 0xffff - ((m[i - 1] >> 16) & 1); m[i - 1] &= 0xffff; }
                m[15] = t[15] - 0x7fff - ((m[14] >> 16) & 1); int b = (int)((m[15] >> 16) & 1); m[14] &= 0xffff; Swap(t, m, 1 - b);
            }
            for (int i = 0; i < 16; i++) { o[2 * i] = (byte)t[i]; o[2 * i + 1] = (byte)(t[i] >> 8); }
            return o;
        }
        static long[] Unpack(byte[] n) { var o = new long[16]; for (int i = 0; i < 16; i++) o[i] = n[2 * i] + ((long)n[2 * i + 1] << 8); o[15] &= 0x7fff; return o; }
        static bool Same(byte[] a, byte[] b, int at = 0) { int d = 0; for (int i = 0; i < 32; i++) d |= a[i] ^ b[at + i]; return d == 0; }
        static void Add(long[] o, long[] a, long[] b) { for (int i = 0; i < 16; i++) o[i] = a[i] + b[i]; }
        static void Sub(long[] o, long[] a, long[] b) { for (int i = 0; i < 16; i++) o[i] = a[i] - b[i]; }
        [ThreadStatic] static long[] wide;
        static void Mul(long[] o, long[] a, long[] b)
        {
            var t = wide ??= new long[31]; Array.Clear(t, 0, 31); for (int i = 0; i < 16; i++) { long v = a[i]; for (int j = 0; j < 16; j++) t[i + j] += v * b[j]; }
            for (int i = 0; i < 15; i++) t[i] += 38 * t[i + 16];
            Array.Copy(t, o, 16); Carry(o); Carry(o);
        }
        static long[] Power(long[] i, int top, int skipA, int skipB) { var c = (long[])i.Clone(); for (int a = top; a >= 0; a--) { Mul(c, c, c); if (a != skipA && a != skipB) Mul(c, c, i); } return c; }
        static long[] Invert(long[] i) => Power(i, 253, 2, 4);

        /// <summary>p += q, both as (X, Y, Z, T).</summary>
        static void Plus(long[][] p, long[][] q)
        {
            long[] a = new long[16], b = new long[16], c = new long[16], d = new long[16], t = new long[16], e = new long[16], f = new long[16], g = new long[16], h = new long[16];
            Sub(a, p[1], p[0]); Sub(t, q[1], q[0]); Mul(a, a, t); Add(b, p[0], p[1]); Add(t, q[0], q[1]); Mul(b, b, t); Mul(c, p[3], q[3]); Mul(c, c, D2); Mul(d, p[2], q[2]); Add(d, d, d);
            Sub(e, b, a); Sub(f, d, c); Add(g, d, c); Add(h, b, a); Mul(p[0], e, f); Mul(p[1], h, g); Mul(p[2], g, f); Mul(p[3], e, h);
        }
        static long[][] Point(long[] x, long[] y) { var t = new long[16]; Mul(t, x, y); return new[] { (long[])x.Clone(), (long[])y.Clone(), (long[])One.Clone(), t }; }
        static long[][] Times(long[][] q, byte[] s, int at = 0)
        {
            var p = new[] { new long[16], (long[])One.Clone(), (long[])One.Clone(), new long[16] };
            for (int i = 255; i >= 0; i--) { int b = (s[at + i / 8] >> (i & 7)) & 1; for (int k = 0; k < 4; k++) Swap(p[k], q[k], b); Plus(q, p); Plus(p, p); for (int k = 0; k < 4; k++) Swap(p[k], q[k], b); }
            return p;
        }
        /// <summary>a·P + b·Q in one go, at less than half the price. Takes no care to hide the numbers, so only for checking.</summary>
        static long[][] Both(long[][] P, byte[] a, int at, long[][] Q, byte[] b)
        {
            var both = Copy(P); Plus(both, Q); var p = new[] { new long[16], (long[])One.Clone(), (long[])One.Clone(), new long[16] };
            for (int i = 255; i >= 0; i--) { Plus(p, p); int x = (a[at + i / 8] >> (i & 7)) & 1, y = (b[i / 8] >> (i & 7)) & 1; if ((x | y) != 0) Plus(p, x == 0 ? Q : y == 0 ? P : both); }
            return p;
        }
        static long[][] Copy(long[][] p) => new[] { (long[])p[0].Clone(), (long[])p[1].Clone(), (long[])p[2].Clone(), (long[])p[3].Clone() };
        static byte[] Pack(long[][] p) { long[] zi = Invert(p[2]), tx = new long[16], ty = new long[16]; Mul(tx, p[0], zi); Mul(ty, p[1], zi); var r = Pack(ty); r[31] ^= (byte)((Pack(tx)[0] & 1) << 7); return r; }

        static byte[] ModL(long[] x)
        {
            for (int i = 63; i >= 32; i--)
            {
                long carry = 0; int j; for (j = i - 32; j < i - 12; j++) { x[j] += carry - 16 * x[i] * L[j - (i - 32)]; carry = (x[j] + 128) >> 8; x[j] -= carry << 8; }
                x[j] += carry; x[i] = 0;
            }
            long c = 0; for (int j = 0; j < 32; j++) { x[j] += c - (x[31] >> 4) * L[j]; c = x[j] >> 8; x[j] &= 255; }
            for (int j = 0; j < 32; j++) x[j] -= c * L[j];
            var r = new byte[32]; for (int i = 0; i < 32; i++) { x[i + 1] += x[i] >> 8; r[i] = (byte)(x[i] & 255); }
            return r;
        }
        static byte[] Hash(params byte[][] parts) { using (var h = new SHA512Managed()) { foreach (var p in parts) h.TransformBlock(p, 0, p.Length, null, 0); h.TransformFinalBlock(Array.Empty<byte>(), 0, 0); return h.Hash; } }
        static byte[] Reduce(byte[] h) { var x = new long[65]; for (int i = 0; i < 64; i++) x[i] = h[i]; return ModL(x); }
        static byte[] Clamp(byte[] seed) { var h = Hash(seed); h[0] &= 248; h[31] &= 127; h[31] |= 64; return h; }

        public static byte[] PublicKey(byte[] seed) => Pack(Times(Point(X, Y), Clamp(seed)));

        /// <summary>The public key can be handed in to save the time of working it out again. It must be the right one.</summary>
        public static byte[] Sign(byte[] message, byte[] seed, byte[] publicKey = null)
        {
            var d = Clamp(seed); byte[] pk = publicKey ?? Pack(Times(Point(X, Y), d)), prefix = new byte[32]; Array.Copy(d, 32, prefix, 0, 32);
            var r = Reduce(Hash(prefix, message)); var R = Pack(Times(Point(X, Y), r)); var h = Reduce(Hash(R, pk, message)); var x = new long[65];
            for (int i = 0; i < 32; i++) x[i] = r[i]; for (int i = 0; i < 32; i++) for (int j = 0; j < 32; j++) x[i + j] += (long)h[i] * d[j];
            var s = ModL(x); var o = new byte[64]; R.CopyTo(o, 0); s.CopyTo(o, 32); return o;
        }

        public static bool Verify(byte[] message, byte[] signature, byte[] key)
        {
            if (message == null || signature == null || key == null || signature.Length != 64 || key.Length != 32 || !Below(signature) || !Negated(key, out var q)) return false;
            var R = new byte[32]; Array.Copy(signature, R, 32); return Same(Pack(Both(Point(X, Y), signature, 32, q, Reduce(Hash(R, key, message)))), signature);
        }
        /// <summary>The second half must be smaller than the group's order, or one signature could be written in several ways.</summary>
        static bool Below(byte[] s) { for (int i = 31; i >= 0; i--) { if (s[32 + i] < L[i]) return true; if (s[32 + i] > L[i]) return false; } return false; }
        static bool Negated(byte[] key, out long[][] r)
        {
            long[] y = Unpack(key), num = new long[16], den = new long[16], den2 = new long[16], den4 = new long[16], den6 = new long[16], t = new long[16], chk = new long[16], x; r = null;
            Mul(num, y, y); Mul(den, num, D); Sub(num, num, One); Add(den, One, den); Mul(den2, den, den); Mul(den4, den2, den2); Mul(den6, den4, den2); Mul(t, den6, num); Mul(t, t, den);
            x = Power(t, 250, 1, -1); Mul(x, x, num); Mul(x, x, den); Mul(x, x, den); Mul(x, x, den); Mul(chk, x, x); Mul(chk, chk, den); if (!Same(Pack(chk), Pack(num))) Mul(x, x, I);
            Mul(chk, x, x); Mul(chk, chk, den); if (!Same(Pack(chk), Pack(num))) return false;
            if ((Pack(x)[0] & 1) == key[31] >> 7) Sub(x, Zero, x);
            r = Point(x, y); return true;
        }
    }
}
