using System;
using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// Something a finger can push in. Local +Z faces the player. Pressing needs a real approach from the front, so
    /// keys never fire from behind, or because a new page of them appeared under a finger that was still pressing the last.
    /// </summary>
    public sealed class PressButton : MonoBehaviour
    {
        [Tooltip("Width, height and travel in metres.")] public Vector3 size = new Vector3(0.04f, 0.04f, 0.012f);
        [Tooltip("The part that moves. Optional.")] public Transform cap;
        public string sound = "key";
        public float repeatDelay = 0.12f;
        public bool interactable = true;

        public event Action Pressed;
        public bool IsDown { get; private set; }
        /// <summary>How far it is pushed in right now, in metres.</summary>
        public float Depth => depth;

        static readonly List<PressButton> All = new List<PressButton>();
        readonly bool[] armed = new bool[2], inside = new bool[2], early = new bool[2];
        Vector3 capRest;
        float depth, readyAt;
        static int frame = -1;

        void Awake() { if (cap != null) capRest = cap.localPosition; }
        /// <summary>For buttons assembled in code, whose cap is placed after this component wakes.</summary>
        public void SetRest(Vector3 local) { capRest = local; if (cap != null) cap.localPosition = local; }
        void OnEnable() { All.Add(this); armed[0] = armed[1] = inside[0] = inside[1] = false; early[0] = early[1] = true; }
        void OnDisable() { All.Remove(this); IsDown = false; }

        /// <summary>For the developer panel's mouse and for tests.</summary>
        public void Press() { if (interactable) { readyAt = Time.unscaledTime + repeatDelay; Pressed?.Invoke(); } }

        /// <summary>The button a line of sight meets first, seen from the front, and how far along that is.</summary>
        public static PressButton Under(Vector3 from, Vector3 way, float reach, out float distance)
        {
            PressButton best = null; distance = reach;
            foreach (var b in All)
            {
                Vector3 o = b.transform.InverseTransformPoint(from), d = b.transform.InverseTransformPoint(from + way) - o; float t = (b.size.z - o.z) / d.z;
                if (b.interactable && o.z > 0f && d.z < -0.05f && t > 0f && t < distance && Mathf.Abs(o.x + d.x * t) <= b.size.x * 0.5f && Mathf.Abs(o.y + d.y * t) <= b.size.y * 0.5f) { distance = t; best = b; }
            }
            return best;
        }
        /// <summary>A finger sent to exactly this button by somebody at a desk. It sounds like any other press and never counts twice.</summary>
        public void Poke() { if (!interactable || IsDown || Time.unscaledTime < readyAt) return; if (sound.Length > 0) Sfx.Play(sound, transform.position, 0.7f, 1f, 6f); depth = size.z; Press(); }

        void Update()
        {
            if (frame == Time.frameCount) return; // the first button each frame checks them all
            frame = Time.frameCount;
            var p = LocalPlayer.Instance;
            if (p == null || p.Body == null) return;
            // At a desk only the click counts: a hand on its way to one key brushes a row of others.
            bool desk = p.Input is DesktopPlayerInput; Vector3 l = desk ? Vector3.one * 1e4f : p.Fingertip(true), r = desk ? l : p.Fingertip(false);
            for (int i = All.Count - 1; i >= 0; i--) if (i < All.Count) All[i].Check(p, l, r);
        }

        void Check(LocalPlayer p, Vector3 l, Vector3 r)
        {
            Vector3 at = transform.position;
            if ((l - at).sqrMagnitude > 0.16f && (r - at).sqrMagnitude > 0.16f && depth <= 0f) { armed[0] = armed[1] = early[0] = early[1] = false; return; }
            float deepest = 0f;
            for (int h = 0; h < 2; h++)
            {
                Vector3 q = transform.InverseTransformPoint(h == 0 ? l : r);
                bool over = Mathf.Abs(q.x) < size.x * 0.5f + 0.004f && Mathf.Abs(q.y) < size.y * 0.5f + 0.004f;
                if (early[h]) { early[h] = over && q.z < size.z + 0.004f && q.z > -0.06f; if (early[h]) { armed[h] = inside[h] = false; continue; } } // it was here before the button was
                if (over && q.z > 0f && q.z < 0.12f) armed[h] = true;
                else if (!over || q.z < -0.06f) armed[h] = false;
                float push = over && armed[h] ? Mathf.Clamp(size.z - q.z, 0f, size.z) : 0f;
                deepest = Mathf.Max(deepest, push);
                bool now = push >= size.z * 0.72f;
                if (now && !inside[h] && !IsDown && interactable && Time.unscaledTime >= readyAt)
                {
                    IsDown = true; readyAt = Time.unscaledTime + repeatDelay;
                    p.Input.Rumble(h == 0, 0.35f, 0.02f);
                    if (sound.Length > 0) Sfx.Play(sound, at, 0.7f, 1f, 6f);
                    Pressed?.Invoke();
                }
                inside[h] = now;
            }
            if (IsDown && !inside[0] && !inside[1]) IsDown = false;
            depth = Mathf.MoveTowards(depth, deepest, Time.deltaTime * 0.25f);
            if (cap != null) cap.localPosition = capRest + Vector3.back * depth;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { All.Clear(); frame = -1; }
    }
}
