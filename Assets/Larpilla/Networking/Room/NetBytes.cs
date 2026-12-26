using System;
using System.Text;
using UnityEngine;

namespace Larpilla.Room
{
    /// <summary>A reusable byte buffer for building one message at a time.</summary>
    public sealed class NetWriter
    {
        byte[] data;
        public int Length { get; private set; }
        public NetWriter(int capacity = 512) { data = new byte[capacity]; }
        public ReadOnlySpan<byte> Span => new ReadOnlySpan<byte>(data, 0, Length);
        public byte[] Copy() => Span.ToArray();

        public NetWriter Begin(RoomMessage kind) { Length = 0; return Byte((byte)kind); }
        public NetWriter Begin() { Length = 0; return this; }
        Span<byte> Take(int n) { if (Length + n > data.Length) Array.Resize(ref data, Mathf.Max(data.Length * 2, Length + n)); var s = new Span<byte>(data, Length, n); Length += n; return s; }
        public NetWriter Byte(int v) { Take(1)[0] = (byte)v; return this; }
        public NetWriter Bool(bool v) => Byte(v ? 1 : 0);
        public NetWriter UShort(int v) { var s = Take(2); s[0] = (byte)v; s[1] = (byte)(v >> 8); return this; }
        public NetWriter UInt(uint v) { var s = Take(4); for (int i = 0; i < 4; i++) s[i] = (byte)(v >> (8 * i)); return this; }
        public NetWriter Float(float v) => UInt((uint)BitConverter.SingleToInt32Bits(v));
        public NetWriter Vector(Vector3 v) => Float(v.x).Float(v.y).Float(v.z);
        public NetWriter Bytes(ReadOnlySpan<byte> v) { v.CopyTo(Take(v.Length)); return this; }
        public NetWriter Blob(ReadOnlySpan<byte> v) { UShort(v.Length); return Bytes(v); }
        public NetWriter Text(string v) { var b = Encoding.UTF8.GetBytes(v ?? ""); int n = Mathf.Min(b.Length, 255); Byte(n); return Bytes(new ReadOnlySpan<byte>(b, 0, n)); }
        /// <summary>Raw space for something that packs itself, such as a rig snapshot.</summary>
        public Span<byte> Space(int n) { var s = Take(n); s.Clear(); return s; }
        /// <summary>Overwrites a byte written earlier, for counts that are known last.</summary>
        public void Patch(int at, byte v) => data[at] = v;
    }

    /// <summary>Reads what another machine sent. Running off the end never throws: it returns zeros and sets <see cref="Failed"/>.</summary>
    public ref struct NetReader
    {
        readonly ReadOnlySpan<byte> data; int at;
        public bool Failed { get; private set; }
        public NetReader(ReadOnlySpan<byte> data) { this.data = data; at = 0; Failed = false; }
        public int Left => data.Length - at;
        public ReadOnlySpan<byte> Bytes(int n) { if (n < 0 || n > Left) { Failed = true; at = data.Length; return default; } var s = data.Slice(at, n); at += n; return s; }
        public byte Byte() { var s = Bytes(1); return s.Length == 1 ? s[0] : (byte)0; }
        public bool Bool() => Byte() != 0;
        public ushort UShort() { var s = Bytes(2); return s.Length == 2 ? (ushort)(s[0] | s[1] << 8) : (ushort)0; }
        public uint UInt() { var s = Bytes(4); uint v = 0; for (int i = 0; i < s.Length; i++) v |= (uint)s[i] << (8 * i); return v; }
        public float Float() { float f = BitConverter.Int32BitsToSingle((int)UInt()); if (float.IsNaN(f) || float.IsInfinity(f)) { Failed = true; return 0f; } return f; }
        public Vector3 Vector() => new Vector3(Float(), Float(), Float());
        public byte[] Blob(int max) { int n = UShort(); if (n > max) { Failed = true; return Array.Empty<byte>(); } return Bytes(n).ToArray(); }
        public string Text(int max) { var s = Bytes(Byte()); string t = s.Length == 0 ? "" : Encoding.UTF8.GetString(s.ToArray()); return t.Length > max ? t.Substring(0, max) : t; }
    }
}
