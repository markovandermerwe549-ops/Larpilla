using System;
using UnityEngine;

namespace Larpilla.Protocol
{
    public enum Expression : byte { Neutral, Happy, Sad, Angry, Surprised }

    /// <summary>Finger curl for one hand, 0 open to 1 closed.</summary>
    public struct FingerPose
    {
        public float Index, Grip, Thumb;
        public static FingerPose Lerp(FingerPose a, FingerPose b, float t) => new FingerPose { Index = Mathf.Lerp(a.Index, b.Index, t), Grip = Mathf.Lerp(a.Grip, b.Grip, t), Thumb = Mathf.Lerp(a.Thumb, b.Thumb, t) };
    }

    /// <summary>
    /// Everything needed to draw someone else's ape for one moment. Packs into 40 bytes: a full 16-player room costs
    /// each client about 12 kB/s at 20 updates a second.
    /// </summary>
    public struct RigSnapshot
    {
        public const int Size = 40;
        const float WorldRange = 512f, HandRange = 1.45f, SpeedRange = 26f;

        /// <summary>Sender's clock, in seconds.</summary>
        public float Time;
        public Vector3 Head, Velocity;
        public Quaternion HeadRotation, LeftRotation, RightRotation;
        /// <summary>Hand positions in world space.</summary>
        public Vector3 Left, Right;
        public FingerPose LeftFingers, RightFingers;
        /// <summary>Voice loudness, 0..1, for the mouth.</summary>
        public float Voice;
        public Expression Face;
        public bool LeftTouching, RightTouching;
        /// <summary>Set for one snapshot after a teleport or respawn, so nobody interpolates across the map.</summary>
        public bool Teleported;

        public void Write(Span<byte> to)
        {
            var w = new BitWriter(to);
            w.Bits((uint)BitConverter.SingleToInt32Bits(Time), 32);
            w.Vector(Head, WorldRange, 20);
            w.Rotation(HeadRotation, 10);
            w.Vector(Left - Head, HandRange, 11);
            w.Vector(Right - Head, HandRange, 11);
            w.Rotation(LeftRotation, 9);
            w.Rotation(RightRotation, 9);
            w.Fingers(LeftFingers);
            w.Fingers(RightFingers);
            w.Vector(Velocity, SpeedRange, 10);
            w.Unit(Voice, 4);
            w.Bits((uint)Face, 3);
            w.Bits(LeftTouching ? 1u : 0u, 1);
            w.Bits(RightTouching ? 1u : 0u, 1);
            w.Bits(Teleported ? 1u : 0u, 1);
            w.Flush();
        }

        /// <summary>Reads a snapshot. Returns false if the data could not have come from an honest client.</summary>
        public static bool TryRead(ReadOnlySpan<byte> from, out RigSnapshot s)
        {
            s = default;
            if (from.Length < Size) return false;
            var r = new BitReader(from);
            s.Time = BitConverter.Int32BitsToSingle((int)r.Bits(32));
            s.Head = r.Vector(WorldRange, 20);
            s.HeadRotation = r.Rotation(10);
            s.Left = s.Head + r.Vector(HandRange, 11);
            s.Right = s.Head + r.Vector(HandRange, 11);
            s.LeftRotation = r.Rotation(9);
            s.RightRotation = r.Rotation(9);
            s.LeftFingers = r.Fingers();
            s.RightFingers = r.Fingers();
            s.Velocity = r.Vector(SpeedRange, 10);
            s.Voice = r.Unit(4);
            s.Face = (Expression)Math.Min(r.Bits(3), (uint)Expression.Surprised);
            s.LeftTouching = r.Bits(1) != 0;
            s.RightTouching = r.Bits(1) != 0;
            s.Teleported = r.Bits(1) != 0;
            return !float.IsNaN(s.Time) && !float.IsInfinity(s.Time) && s.Time >= 0f;
        }
    }

    public ref struct BitWriter
    {
        readonly Span<byte> data; ulong pending; int count, at;
        public BitWriter(Span<byte> data) { this.data = data; pending = 0; count = at = 0; }
        public void Bits(uint value, int bits)
        {
            pending |= (ulong)(bits == 32 ? value : value & ((1u << bits) - 1)) << count;
            count += bits;
            while (count >= 8) { data[at++] = (byte)pending; pending >>= 8; count -= 8; }
        }
        public void Flush() { if (count > 0) { data[at++] = (byte)pending; count = 0; pending = 0; } }
        public void Unit(float v, int bits) => Bits((uint)Mathf.RoundToInt(Mathf.Clamp01(v) * ((1 << bits) - 1)), bits);
        public void Vector(Vector3 v, float range, int bits) { for (int i = 0; i < 3; i++) Unit(v[i] / (2f * range) + 0.5f, bits); }
        public void Fingers(FingerPose f) { Unit(f.Index, 4); Unit(f.Grip, 4); Unit(f.Thumb, 4); }
        /// <summary>Sends the three smallest components; the largest is recovered from unit length.</summary>
        public void Rotation(Quaternion q, int bits)
        {
            int big = 0;
            for (int i = 1; i < 4; i++) if (Mathf.Abs(q[i]) > Mathf.Abs(q[big])) big = i;
            float sign = q[big] < 0f ? -1f : 1f;
            Bits((uint)big, 2);
            for (int i = 0; i < 4; i++) if (i != big) Unit(q[i] * sign * 0.70710678f + 0.5f, bits);
        }
    }

    public ref struct BitReader
    {
        readonly ReadOnlySpan<byte> data; ulong pending; int count, at;
        public BitReader(ReadOnlySpan<byte> data) { this.data = data; pending = 0; count = at = 0; }
        public uint Bits(int bits)
        {
            while (count < bits) { pending |= (ulong)(at < data.Length ? data[at] : 0) << count; at++; count += 8; }
            uint v = (uint)(bits == 32 ? pending & 0xffffffff : pending & ((1ul << bits) - 1));
            pending >>= bits; count -= bits;
            return v;
        }
        public float Unit(int bits) => Bits(bits) / (float)((1 << bits) - 1);
        public Vector3 Vector(float range, int bits) { float x = Unit(bits), y = Unit(bits), z = Unit(bits); return new Vector3((x - 0.5f) * 2f * range, (y - 0.5f) * 2f * range, (z - 0.5f) * 2f * range); }
        public FingerPose Fingers() => new FingerPose { Index = Unit(4), Grip = Unit(4), Thumb = Unit(4) };
        public Quaternion Rotation(int bits)
        {
            int big = (int)Bits(2);
            var q = new Quaternion();
            float sum = 0f;
            for (int i = 0; i < 4; i++) if (i != big) { float c = (Unit(bits) - 0.5f) * 1.41421356f; q[i] = c; sum += c * c; }
            q[big] = Mathf.Sqrt(Mathf.Max(0f, 1f - sum));
            return q.normalized;
        }
    }
}
