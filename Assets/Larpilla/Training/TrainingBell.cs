using System;
using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Characters;
using Larpilla.Economy;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Training
{
    /// <summary>
    /// A bell at the end of an exercise. Hit it with a hand and it swings and rings. The eight bells of the yard are the eight
    /// notes of a scale. Friends ring them too: every ape one can see has hands.
    /// </summary>
    public sealed class TrainingBell : MonoBehaviour
    {
        public static readonly List<TrainingBell> All = new List<TrainingBell>();
        static readonly float[] Scale = { 1f, 1.1225f, 1.2599f, 1.3348f, 1.4983f, 1.6818f, 1.8877f, 2f };
        [Tooltip("What one learns by getting here.")] public string move = ""; public int index; [Tooltip("Swings about its own top.")] public Transform bell;
        /// <summary>Which bell, and whether it was us.</summary>
        public static event Action<TrainingBell, bool> Rang;
        Vector2 swing, speed; float ready; readonly Vector3[] before = new Vector3[2]; readonly Dictionary<ApeAvatar, float> others = new Dictionary<ApeAvatar, float>();
        public Vector3 Middle => transform.position + Vector3.down * 0.20f; Vector3 Knob => transform.position + Vector3.down * 0.40f;

        void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { All.Clear(); Rang = null; }

        bool Meets(Vector3 hand, float slack = 0f) => (hand - Middle).sqrMagnitude < (0.20f + slack) * (0.20f + slack) || (hand - Knob).sqrMagnitude < (0.13f + slack) * (0.13f + slack);

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (swing != Vector2.zero || speed != Vector2.zero)
            {
                speed += (-swing * 46f - speed * 1.1f) * dt; swing += speed * dt; if (swing.sqrMagnitude < 0.02f && speed.sqrMagnitude < 0.5f) swing = speed = Vector2.zero; bell.localRotation = Quaternion.Euler(swing.y, 0f, -swing.x);
            }
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return; Vector3 to = p.Body.HeadPosition - transform.position; if (to.sqrMagnitude > 900f) return;
            for (int h = 0; h < 2; h++)
            {
                Vector3 hand = h == 0 ? p.Body.Left.Position : p.Body.Right.Position, v = (hand - before[h]) / Mathf.Max(dt, 0.001f); before[h] = hand; if (Time.time < ready || !Meets(hand) || v.sqrMagnitude < 0.12f || v.sqrMagnitude > 2500f) continue;
                Strike(v, Mathf.Clamp01(0.45f + v.magnitude * 0.10f)); p.Input.Rumble(h == 0, 0.75f, 0.05f); if (Savings.Career.Ring(index, move)) Savings.Career.Cheers.Enqueue(new Cheer { Kind = CheerKind.QuestDone, Text = move + " LEARNED", Note = Savings.Career[Stat.BellsKnown] + " OF " + All.Count + " MOVES", Bux = 30, Xp = 60 }); Rang?.Invoke(this, true);
            }
            foreach (var a in ApeAvatar.Everyone)
            {
                if (a.isLocal || (a.Pose.Head - transform.position).sqrMagnitude > 4f) continue; if (!Meets(a.Pose.Left, 0.06f) && !Meets(a.Pose.Right, 0.06f)) continue; if (others.TryGetValue(a, out float until) && Time.time < until) continue; others[a] = Time.time + 0.7f; if (others.Count > 24) others.Clear();
                Strike(a.Pose.Velocity + UnityEngine.Random.insideUnitSphere, 0.6f); Rang?.Invoke(this, false);
            }
        }
        /// <summary>Sets it swinging, away from whoever hit it.</summary>
        public void Strike(Vector3 v, float loud)
        {
            ready = Time.time + 0.22f; Vector3 l = transform.InverseTransformDirection(v); speed += Vector2.ClampMagnitude(new Vector2(l.x, l.z) * 60f, 260f); Sfx.Play("bell", Middle, loud, Scale[Mathf.Abs(index) % Scale.Length], 30f);
        }
    }
}
