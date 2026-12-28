using System;

namespace Larpilla.Economy
{
    /// <summary>What makes a pet like you.</summary>
    public enum PetJoy : byte { Stroke, Meal, Walk }

    /// <summary>A pet you have: its coat, its hat, what you call it, and how much it likes you.</summary>
    [Serializable] public struct PetRecord { public byte id, coat; public ushort hat; public string name; public int hearts; }

    /// <summary>How friendship grows. Slowly, because every day only counts for so much, and never backwards.</summary>
    public static class PetJoys
    {
        static readonly int[] From = { 0, 15, 45, 95, 170, 280, 430, 630, 900, 1250 }, Meals = { 5, 9, 15, 24, 36, 50, 50, 50 };
        /// <summary>The most a day can bring from strokes, meals and walks.</summary>
        public static readonly int[] PerDay = { 25, 90, 20 };
        public const int Most = 10, HatAt = 2; static readonly int[] Coats = { 1, 3, 6, 10 };
        public static int Level(int hearts) { int l = 1; while (l < Most && hearts >= From[l]) l++; return l; }
        /// <summary>How far it is to the next level, from 0 to 1.</summary>
        public static float Way(int hearts) { int l = Level(hearts); return l == Most ? 1f : (hearts - From[l - 1]) / (float)(From[l] - From[l - 1]); }
        public static int Meal(int rarity) => Meals[Math.Clamp(rarity, 0, Meals.Length - 1)];
        /// <summary>The level a coat is for.</summary>
        public static int CoatAt(int coat) => Coats[Math.Clamp(coat, 0, 3)];
    }
}
