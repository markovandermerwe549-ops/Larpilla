using UnityEngine;

namespace Larpilla
{
    /// <summary>What a surface does to the hand that hits it: how hard it answers, for how long, whether it rings on, and how rough it is to slide along.</summary>
    public readonly struct SurfaceFeel
    {
        /// <summary>1 is wood. Harder things answer harder.</summary>
        public readonly float Strength;
        /// <summary>Hard things are short, soft things are long.</summary>
        public readonly float Seconds;
        /// <summary>Weaker taps after the first one: metal rings, rubber bounces.</summary>
        public readonly int Echoes; public readonly float Gap;
        /// <summary>Metres between two ticks when a hand slides over it. 0 is perfectly smooth.</summary>
        public readonly float Grain; public readonly float Tick;

        public SurfaceFeel(float strength, float seconds, float grain, float tick, int echoes = 0, float gap = 0f) { Strength = strength; Seconds = seconds; Grain = grain; Tick = tick; Echoes = echoes; Gap = gap; }

        static readonly SurfaceFeel[] Table = Build();
        public static SurfaceFeel Of(SurfaceType s) => Table[(int)s < Table.Length ? (int)s : 0];

        static SurfaceFeel[] Build()
        {
            var t = new SurfaceFeel[System.Enum.GetValues(typeof(SurfaceType)).Length]; for (int i = 0; i < t.Length; i++) t[i] = new SurfaceFeel(1.05f, 0.026f, 0.060f, 0.12f);
            void Set(SurfaceType s, float strength, float seconds, float grain, float tick, int echoes = 0, float gap = 0f) => t[(int)s] = new SurfaceFeel(strength, seconds, grain, tick, echoes, gap);
            Set(SurfaceType.Grass, 0.55f, 0.055f, 0.050f, 0.07f); Set(SurfaceType.Dirt, 0.70f, 0.050f, 0.055f, 0.10f); Set(SurfaceType.Bark, 0.95f, 0.040f, 0.035f, 0.20f); Set(SurfaceType.Wood, 1.00f, 0.032f, 0.120f, 0.13f); Set(SurfaceType.Leaves, 0.40f, 0.060f, 0.030f, 0.06f);
            Set(SurfaceType.Stone, 1.15f, 0.024f, 0.050f, 0.15f); Set(SurfaceType.Moss, 0.60f, 0.052f, 0.080f, 0.06f); Set(SurfaceType.Metal, 1.20f, 0.020f, 0.250f, 0.12f, 3, 0.036f); Set(SurfaceType.Concrete, 1.15f, 0.026f, 0.045f, 0.17f); Set(SurfaceType.Plaster, 1.00f, 0.028f, 0.070f, 0.09f); Set(SurfaceType.Tile, 1.10f, 0.018f, 0.300f, 0.20f);
            Set(SurfaceType.Carpet, 0.45f, 0.065f, 0.040f, 0.05f); Set(SurfaceType.Fabric, 0.40f, 0.070f, 0.045f, 0.05f); Set(SurfaceType.Cardboard, 0.85f, 0.045f, 0.025f, 0.09f); Set(SurfaceType.Plastic, 0.90f, 0.024f, 0f, 0f, 1, 0.045f); Set(SurfaceType.Glass, 0.80f, 0.014f, 0f, 0f, 2, 0.030f);
            Set(SurfaceType.Snow, 0.45f, 0.080f, 0.060f, 0.08f); Set(SurfaceType.Ice, 0.70f, 0.012f, 0.600f, 0.05f); Set(SurfaceType.Water, 0.30f, 0.110f, 0f, 0f); Set(SurfaceType.Crystal, 0.95f, 0.014f, 0.180f, 0.10f, 2, 0.050f); Set(SurfaceType.Rope, 0.75f, 0.050f, 0.040f, 0.16f); Set(SurfaceType.Rubber, 0.80f, 0.034f, 0.070f, 0.08f, 2, 0.075f);
            Set(SurfaceType.Lava, 1.40f, 0.120f, 0.020f, 0.25f); Set(SurfaceType.Sand, 0.50f, 0.075f, 0.022f, 0.07f); Set(SurfaceType.Mud, 0.55f, 0.095f, 0.100f, 0.10f); return t;
        }
    }

    /// <summary>One hand's memory of what it touches. It decides when the controller buzzes, and how hard.</summary>
    public sealed class HandFeel
    {
        float strength, seconds, gap, due, slid; int left;

        /// <summary>A hand has just met something, this fast.</summary>
        public (float strength, float seconds) Hit(SurfaceType on, float speed, float now)
        {
            SurfaceFeel f = SurfaceFeel.Of(on); strength = Mathf.Clamp((0.12f + speed * 0.09f) * f.Strength, 0f, 0.9f); seconds = f.Seconds; gap = f.Gap; left = speed > 0.6f ? f.Echoes : 0; due = now + seconds + gap; slid = 0f; return (strength, seconds);
        }

        /// <summary>Called every frame while a hand is down. True when there is something more to feel.</summary>
        public bool Next(SurfaceType on, bool touching, float sliding, float dt, float now, out float hard, out float time)
        {
            hard = time = 0f; if (left > 0 && now >= due) { left--; strength *= 0.55f; due = now + seconds + gap; hard = strength; time = seconds * 0.8f; return hard > 0.02f; }
            if (!touching || sliding < 0.25f) { slid = 0f; return false; } SurfaceFeel f = SurfaceFeel.Of(on); if (f.Grain <= 0f) return false; slid += sliding * dt; float every = Mathf.Max(f.Grain, sliding / 30f); if (slid < every) return false; slid %= every; hard = f.Tick * Mathf.Clamp(0.6f + sliding * 0.25f, 0.6f, 1.6f); time = 0.010f; return true; // never more than thirty a second
        }
    }
}
