using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>Forty-five seconds of throwing balls through a ring that will not keep still.</summary>
    public sealed class HoopsRules
    {
        public const float Length = 45f, Still = 14f, Frenzy = 10f; double began;
        public bool Running { get; private set; } public int Score { get; private set; } public int Baskets { get; private set; } public int Streak { get; private set; } public int BestStreak { get; private set; }

        public void Start(double now) { began = now; Running = true; Score = Baskets = Streak = BestStreak = 0; }
        public float Left(double now) => Running ? Mathf.Max(0f, Length - (float)(now - began)) : 0f;
        public bool InFrenzy(double now) => Running && Left(now) <= Frenzy;
        /// <summary>True when time has just run out.</summary>
        public bool Tick(double now) { if (!Running || Left(now) > 0f) return false; Running = false; return true; }

        /// <summary>How far the ring is from the middle, to the side, in metres. It begins to wander after a while, and hurries at the end.</summary>
        public float Ring(double now)
        {
            if (!Running) return 0f; float t = (float)(now - began) - Still; if (t <= 0f) return 0f; float wild = Mathf.Clamp01(t / 4f), late = Mathf.Max(0f, t - (Length - Still - Frenzy)); return Mathf.Sin(t * 1.35f + late * late * 0.035f) * 0.30f * wild;
        }

        /// <summary>A ball fell through the ring from above. Returns what it was worth.</summary>
        public int Basket(double now, bool clean)
        {
            if (!Running || Left(now) <= 0f) return 0; Baskets++; Streak++; BestStreak = Mathf.Max(BestStreak, Streak); int p = (clean ? 3 : 2) + (Streak >= 3 ? 1 : 0); if (InFrenzy(now)) p *= 2; Score += p; return p;
        }
        /// <summary>A ball came down beside it.</summary>
        public void Miss() { if (Running) Streak = 0; }
    }
}
