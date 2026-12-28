using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Arcade
{
    public enum ClawStep : byte { Idle, Steer, Down, Close, Up, Carry, Open, Home }

    /// <summary>
    /// A claw that is honest. Whoever drops it right over the middle of a toy gets the toy, always. A bit beside it, and the toy slips out
    /// on the way, the sooner the worse it was held. No dice anywhere: the same drop always ends the same.
    /// </summary>
    public sealed class ClawRules
    {
        public const float Wide = 0.40f, Deep = 0.30f, Firm = 0.032f, Reach = 0.078f, Pace = 0.34f, Patience = 20f; public const int Tries = 3, Kinds = 12; public static readonly Vector2 Chute = new Vector2(-0.33f, -0.23f);
        public struct Toy { public Vector2 At; public int Kind; public bool Out; }
        public readonly List<Toy> Toys = new List<Toy>(); public ClawStep Step { get; private set; } = ClawStep.Idle; public Vector2 At { get; private set; } = Chute; public float Clock { get; private set; } public int Held { get; private set; } = -1; public int Won { get; private set; } public int Left { get; private set; } public bool Running => Step != ClawStep.Idle; public int Seed { get; private set; }
        float slips; Vector2 from; /// <summary>The kind that has just come down the chute, or -1.</summary>
        public int Prize { get; private set; } = -1;
        static float Lasts(ClawStep s) => s switch { ClawStep.Steer => Patience, ClawStep.Down => 0.95f, ClawStep.Close => 0.45f, ClawStep.Up => 0.95f, ClawStep.Carry => 1.5f, ClawStep.Open => 0.45f, ClawStep.Home => 0.5f, _ => 0f };
        /// <summary>0 at the top, 1 down among the toys.</summary>
        public float Depth => Step == ClawStep.Down ? Mathf.SmoothStep(0f, 1f, Clock / Lasts(Step)) : Step == ClawStep.Close ? 1f : Step == ClawStep.Up ? 1f - Mathf.SmoothStep(0f, 1f, Clock / Lasts(Step)) : 0f;
        /// <summary>0 open, 1 shut.</summary>
        public float Grip => Step == ClawStep.Close ? Mathf.Clamp01(Clock / Lasts(Step)) : Step == ClawStep.Up || Step == ClawStep.Carry ? 1f : Step == ClawStep.Open ? 1f - Mathf.Clamp01(Clock / Lasts(Step)) : 0f;

        public void Start(int seed)
        {
            Seed = seed; var dice = new System.Random(seed); Toys.Clear(); for (int tries = 0; tries < 4000 && Toys.Count < Kinds; tries++) { var p = new Vector2(((float)dice.NextDouble() * 2f - 1f) * (Wide - 0.06f), ((float)dice.NextDouble() * 2f - 1f) * (Deep - 0.05f)); if ((p - Chute).magnitude < 0.17f) continue; bool free = true; foreach (var t in Toys) if ((t.At - p).magnitude < 0.135f) { free = false; break; } if (free) Toys.Add(new Toy { At = p, Kind = Toys.Count }); }
            for (int i = Toys.Count - 1; i > 0; i--) { int j = dice.Next(i + 1); var a = Toys[i]; var b = Toys[j]; (a.Kind, b.Kind) = (b.Kind, a.Kind); Toys[i] = a; Toys[j] = b; } At = Chute; Won = 0; Left = Tries; Held = Prize = -1; Go(ClawStep.Steer);
        }
        void Go(ClawStep s) { Step = s; Clock = 0f; from = At; }
        public void Drop() { if (Step == ClawStep.Steer && Clock > 0.3f) Go(ClawStep.Down); }
        public void Stop() { Step = ClawStep.Idle; Held = -1; }
        /// <summary>For whoever only watches: the claw is here now, and perhaps it has just been dropped.</summary>
        public void Follow(Vector2 at, bool drop) { if (Step == ClawStep.Home || Step == ClawStep.Open || Step == ClawStep.Carry) return; if (Step == ClawStep.Steer) { At = new Vector2(Mathf.Clamp(at.x, -Wide, Wide), Mathf.Clamp(at.y, -Deep, Deep)); if (drop) Go(ClawStep.Down); } }

        /// <summary>x and y: which way the stick is pushed, -1 to 1. True when a step has just begun, for the sounds.</summary>
        public bool Tick(float dt, float x, float y)
        {
            if (Step == ClawStep.Idle) return false; Clock += dt; Prize = -1; if (Step == ClawStep.Steer) { var way = Vector2.ClampMagnitude(new Vector2(x, y), 1f); if (way.magnitude < 0.15f) way = Vector2.zero; At = new Vector2(Mathf.Clamp(At.x + way.x * Pace * dt, -Wide, Wide), Mathf.Clamp(At.y + way.y * Pace * dt, -Deep, Deep)); }
            if (Step == ClawStep.Carry) { float k = Mathf.Clamp01(Clock / Lasts(Step)); At = Vector2.Lerp(from, Chute, Mathf.SmoothStep(0f, 1f, k)); if (Held >= 0 && k >= slips) LetGo(At); } if (Clock < Lasts(Step)) return false;
            switch (Step)
            {
                case ClawStep.Steer: Go(ClawStep.Down); break; case ClawStep.Down: Go(ClawStep.Close); break; case ClawStep.Close: Grab(); Go(ClawStep.Up); break; case ClawStep.Up: Go(ClawStep.Carry); break; case ClawStep.Carry: At = Chute; Go(ClawStep.Open); break;
                case ClawStep.Open: if (Held >= 0) { var t = Toys[Held]; t.Out = true; Toys[Held] = t; Prize = t.Kind; Won++; Held = -1; } Go(ClawStep.Home); break; case ClawStep.Home: if (--Left > 0) Go(ClawStep.Steer); else Step = ClawStep.Idle; break;
            }
            return true;
        }
        void Grab()
        {
            Held = -1; float near = Reach; for (int i = 0; i < Toys.Count; i++) { if (Toys[i].Out) continue; float d = (Toys[i].At - At).magnitude; if (d < near) { near = d; Held = i; } } slips = near <= Firm ? 2f : 0.92f - 0.85f * Mathf.InverseLerp(Firm, Reach, near);
        }
        void LetGo(Vector2 at) { var t = Toys[Held]; t.At = new Vector2(Mathf.Clamp(at.x, -Wide + 0.05f, Wide - 0.05f), Mathf.Clamp(at.y, -Deep + 0.05f, Deep - 0.05f)); if ((t.At - Chute).magnitude < 0.09f) { t.Out = true; Prize = t.Kind; Won++; } Toys[Held] = t; Held = -1; }
    }
}
