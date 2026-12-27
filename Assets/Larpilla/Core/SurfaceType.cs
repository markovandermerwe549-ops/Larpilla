namespace Larpilla
{
    /// <summary>What a collider is made of. Drives grip, sound, haptics and impact dust.</summary>
    public enum SurfaceType : byte
    {
        Default, Grass, Dirt, Bark, Wood, Leaves, Stone, Moss, Metal, Concrete, Plaster, Tile,
        Carpet, Fabric, Cardboard, Plastic, Glass, Snow, Ice, Water, Crystal, Rope, Rubber, Lava, Sand, Mud
    }

    /// <summary>How a surface behaves under a hand or a sliding body.</summary>
    public readonly struct SurfaceGrip
    {
        /// <summary>0 = the hand is anchored, 1 = the hand slides with no traction.</summary>
        public readonly float Slip;
        /// <summary>Deceleration coefficient while the body rests on the surface.</summary>
        public readonly float BodyFriction;
        /// <summary>How much of an incoming body impact is returned (trampolines, rubber).</summary>
        public readonly float Bounce;

        public SurfaceGrip(float slip, float bodyFriction, float bounce = 0f)
        {
            Slip = slip; BodyFriction = bodyFriction; Bounce = bounce;
        }

        static readonly SurfaceGrip[] Table = BuildTable();

        public static SurfaceGrip Of(SurfaceType type)
        {
            int i = (int)type;
            return i < Table.Length ? Table[i] : Table[0];
        }

        static SurfaceGrip[] BuildTable()
        {
            var t = new SurfaceGrip[System.Enum.GetValues(typeof(SurfaceType)).Length];
            for (int i = 0; i < t.Length; i++) t[i] = new SurfaceGrip(0.03f, 0.9f);
            void Set(SurfaceType s, float slip, float friction, float bounce = 0f) => t[(int)s] = new SurfaceGrip(slip, friction, bounce);
            Set(SurfaceType.Bark, 0.00f, 1.0f);
            Set(SurfaceType.Rope, 0.00f, 1.1f);
            Set(SurfaceType.Moss, 0.02f, 0.9f);
            Set(SurfaceType.Wood, 0.02f, 0.8f);
            Set(SurfaceType.Metal, 0.10f, 0.45f);
            Set(SurfaceType.Glass, 0.35f, 0.30f);
            Set(SurfaceType.Plastic, 0.12f, 0.45f);
            Set(SurfaceType.Snow, 0.12f, 0.30f);
            Set(SurfaceType.Ice, 0.92f, 0.015f);
            Set(SurfaceType.Water, 0.60f, 1.4f);
            Set(SurfaceType.Crystal, 0.08f, 0.4f);
            Set(SurfaceType.Rubber, 0.00f, 0.9f, 0.55f);
            Set(SurfaceType.Leaves, 0.15f, 0.7f);
            Set(SurfaceType.Sand, 0.08f, 1.25f);
            Set(SurfaceType.Mud, 0.24f, 1.7f);
            return t;
        }
    }
}
