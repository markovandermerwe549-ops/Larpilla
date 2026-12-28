using UnityEngine;

namespace Larpilla.Room
{
    /// <summary>What somebody's pet looks like. Part of what everybody knows about a player.</summary>
    public struct PetLook
    {
        public const int Longest = 10; public byte Kind, Coat; public ushort Hat; string name; public string Name { get => name ?? ""; set => name = value; }
        public void Write(NetWriter w) => w.Byte(Kind).Byte(Coat).UShort(Hat).Text(Name);
        public static PetLook Read(ref NetReader r) { var p = new PetLook { Kind = r.Byte(), Coat = r.Byte(), Hat = r.UShort(), Name = r.Text(16) }; if (p.Coat > 3) p.Coat = 0; return p; }
        public bool Same(in PetLook o) => Kind == o.Kind && Coat == o.Coat && Hat == o.Hat && Name == o.Name;
    }

    /// <summary>Where somebody's pet is and what it is up to. Eight bytes, a few times a second.</summary>
    public struct PetState
    {
        /// <summary>Not a mood: the pet has been left at home.</summary>
        public const byte Gone = 15; const float Fine = 50f;
        public byte Mood, Trick; public bool Standing; public Vector3 At; public float Yaw;
        public void Write(NetWriter w) { w.Byte(Mood & 15 | (Trick & 3) << 4 | (Standing ? 64 : 0)); if (Mood == Gone) return; w.Byte((int)(Mathf.Repeat(Yaw, 360f) / 360f * 256f) & 255).UShort(Pack(At.x)).UShort(Pack(At.y)).UShort(Pack(At.z)); }
        static ushort Pack(float v) => (ushort)Mathf.Clamp(Mathf.RoundToInt(v * Fine) + 32768, 0, 65535); static float Unpack(ushort v) => (v - 32768) / Fine;
        public static PetState Read(ref NetReader r) { int b = r.Byte(); var s = new PetState { Mood = (byte)(b & 15), Trick = (byte)(b >> 4 & 3), Standing = (b & 64) != 0 }; if (s.Mood == Gone) return s; s.Yaw = r.Byte() / 256f * 360f; s.At = new Vector3(Unpack(r.UShort()), Unpack(r.UShort()), Unpack(r.UShort())); return s; }
    }
}
