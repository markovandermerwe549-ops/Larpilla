using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Room
{
    public enum CreatureMood : byte { Asleep, Wandering, Listening, Chasing, Gloating }

    /// <summary>
    /// Decides where the Understudy goes. It sees badly in the dark, hears running very well, and never gives up a trail
    /// at once. Runs on whichever machine is in charge of the round and knows nothing about how it looks.
    /// </summary>
    public sealed class CreatureBrain
    {
        const float WalkSpeed = 1.9f, ChaseSpeed = 5.0f, SightRange = 15f, HearRange = 13f, Reach = 1.15f;
        readonly NavGrid nav; readonly Vector3[] rounds; readonly System.Random rng;
        readonly List<Vector3> path = new List<Vector3>(64);
        Vector3 goal; float think, patience, speed; ulong prey;

        public Vector3 Position { get; private set; }
        public float Yaw { get; private set; }
        public CreatureMood Mood { get; private set; }
        /// <summary>Grows with the fuses: the longer you stay, the worse it gets.</summary>
        public float Anger;
        public event Action<ulong> Caught;

        public CreatureBrain(NavGrid nav, Vector3[] rounds, int seed) { this.nav = nav; this.rounds = rounds; rng = new System.Random(seed); Position = rounds.Length > 0 ? rounds[rng.Next(rounds.Length)] : Vector3.zero; }

        public void Wake() { if (Mood == CreatureMood.Asleep) { Mood = CreatureMood.Gloating; patience = 12f; } }
        public void Sleep() { Mood = CreatureMood.Asleep; path.Clear(); }

        /// <summary>players: everyone it could hunt, as (id, head position, speed of travel).</summary>
        public void Tick(float dt, IReadOnlyList<(ulong id, Vector3 head, float speed)> players)
        {
            if (Mood == CreatureMood.Asleep || !nav.Ready) return;
            think -= dt; patience -= dt;
            if (Mood == CreatureMood.Gloating) { if (patience <= 0f) Mood = CreatureMood.Wandering; else return; }
            if (think <= 0f) { think = 0.3f; Decide(players); }

            float want = Mood == CreatureMood.Chasing ? ChaseSpeed * (1f + 0.12f * Mathf.Clamp01(Anger)) : Mood == CreatureMood.Listening ? WalkSpeed * 1.5f : WalkSpeed;
            speed = Mathf.MoveTowards(speed, path.Count > 0 ? want : 0f, dt * 6f);
            float step = speed * dt;
            while (step > 0f && path.Count > 0)
            {
                Vector3 d = path[0] - Position; d.y = 0f; float m = d.magnitude;
                if (m > 0.05f) Yaw = Mathf.MoveTowardsAngle(Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 260f);
                if (m <= step) { Position = path[0]; path.RemoveAt(0); step -= m; } else { Position += d * (step / m); step = 0f; }
            }
            if (Mood == CreatureMood.Chasing) foreach (var p in players) { Vector3 d = p.head - Position; d.y = 0f; if (d.magnitude < Reach && p.head.y - Position.y < 2.3f && nav.CanSee(Position, p.head)) { Mood = CreatureMood.Gloating; patience = 6f; path.Clear(); speed = 0f; Caught?.Invoke(p.id); return; } }
        }

        void Decide(IReadOnlyList<(ulong id, Vector3 head, float speed)> players)
        {
            ulong best = 0; Vector3 where = default; float score = 0f; bool sees = false;
            Vector3 fwd = new Vector3(Mathf.Sin(Yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(Yaw * Mathf.Deg2Rad));
            foreach (var p in players)
            {
                Vector3 d = p.head - Position; d.y = 0f; float m = d.magnitude; if (m < 0.01f) m = 0.01f;
                bool inView = m < SightRange * (1f + 0.3f * Anger) && (m < 3f || Vector3.Dot(d / m, fwd) > 0.25f) && nav.CanSee(Position, p.head);
                float noise = p.speed > 2.5f ? Mathf.Clamp01((p.speed - 2.5f) / 4f) * HearRange : 0f;
                float s = inView ? 100f - m : m < noise ? 40f - m : 0f; if (p.id == prey) s *= 1.15f;
                if (s > score) { score = s; best = p.id; where = p.head; sees = inView; }
            }
            if (best != 0) { prey = best; goal = where; patience = sees ? 5f : 7f; Mood = sees || Mood == CreatureMood.Chasing ? CreatureMood.Chasing : CreatureMood.Listening; nav.FindPath(Position, goal, path); return; }
            if (patience > 0f && Mood != CreatureMood.Wandering && path.Count > 0) return;  // finish following the trail
            if (Mood != CreatureMood.Wandering) { Mood = CreatureMood.Wandering; prey = 0; path.Clear(); }
            if (path.Count == 0 && rounds.Length > 0) nav.FindPath(Position, rounds[rng.Next(rounds.Length)], path);
        }
    }
}
