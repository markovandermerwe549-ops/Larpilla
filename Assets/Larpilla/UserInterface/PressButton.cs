using System;
using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// Something a finger can push in. Local +Z faces the player. A finger means one button at a time, the one it is most
    /// clearly over, and presses it only when it comes from the front: not when it slides over from the key next door,
    /// and not when a new page of buttons appears under a finger that was still pressing the last.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the ape has been posed, because the finger that counts is the one people see
    public sealed class PressButton : MonoBehaviour
    {
        [Tooltip("Width, height and travel in metres.")] public Vector3 size = new Vector3(0.04f, 0.04f, 0.012f);
        [Tooltip("The part that moves. Optional.")] public Transform cap;
        public string sound = "key";
        public float repeatDelay = 0.10f;
        public bool interactable = true;

        public event Action Pressed;
        public bool IsDown { get; private set; }
        /// <summary>A finger is over it and would press this one.</summary>
        public bool Hovered { get; private set; }
        /// <summary>How far it is pushed in right now, in metres.</summary>
        public float Depth => depth;

        const float Front = 0.12f, Behind = 0.07f; static readonly List<PressButton> All = new List<PressButton>(); static readonly PressButton[] meant = new PressButton[2]; static readonly bool[] armed = new bool[2], down = new bool[2]; static readonly Vector3[] was = new Vector3[2]; static int frame = -1;
        Vector3 capRest; float depth, push, readyAt; int born;

        void Awake() { if (cap != null) capRest = cap.localPosition; }
        /// <summary>For buttons assembled in code, whose cap is placed after this component wakes.</summary>
        public void SetRest(Vector3 local) { capRest = local; if (cap != null) cap.localPosition = local; }
        void OnEnable() { All.Add(this); born = Time.frameCount; }
        void OnDisable() { All.Remove(this); IsDown = Hovered = false; }

        /// <summary>For the developer panel's mouse and for tests.</summary>
        public void Press() { if (interactable) { readyAt = Time.unscaledTime + repeatDelay; Pressed?.Invoke(); } }

        /// <summary>Whether a finger is close enough to some button to mean it. Such a hand is for pointing, not for pushing off.</summary>
        public static bool Near(Vector3 tip)
        {
            foreach (var b in All) { Vector3 q = b.transform.InverseTransformPoint(tip); if (q.z > -0.22f && q.z < 0.15f && Mathf.Abs(q.x) < b.size.x * 0.5f + 0.06f && Mathf.Abs(q.y) < b.size.y * 0.5f + 0.06f) return true; } return false;
        }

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

        void LateUpdate()
        {
            if (frame == Time.frameCount) return; // the first button each frame looks after them all
            frame = Time.frameCount; var p = LocalPlayer.Instance; if (p == null || p.Body == null) return;
            for (int i = All.Count - 1; i >= 0; i--) { All[i].push = 0f; All[i].Hovered = false; }
            // At a desk only the click counts: a hand on its way to one key brushes a row of others.
            for (int h = 0; h < 2; h++)
            {
                if (p.Input is DesktopPlayerInput) { meant[h] = null; continue; }
                Vector3 tip = p.Fingertip(h == 0); var b = Meant(tip, meant[h]);
                if (b != meant[h]) { meant[h] = b; armed[h] = down[h] = false; if (b != null && b.sound == "key") p.Input.Rumble(h == 0, 0.10f, 0.008f); }
                if (b != null) b.Finger(p, h, b.transform.InverseTransformPoint(tip), b.transform.InverseTransformPoint(was[h])); was[h] = tip;
            }
            for (int i = All.Count - 1; i >= 0; i--) if (i < All.Count) All[i].Move(Time.deltaTime);
        }

        /// <summary>The button this finger is over. It stays with the one it has until it clearly leaves.</summary>
        static PressButton Meant(Vector3 tip, PressButton now)
        {
            PressButton best = null; float least = float.MaxValue;
            foreach (var b in All)
            {
                if (!b.interactable) continue; Vector3 q = b.transform.InverseTransformPoint(tip); if (q.z < -Behind || q.z > Front) continue;
                float slack = b == now ? 0.008f : 0.003f, off = Mathf.Max(Mathf.Abs(q.x) / (b.size.x * 0.5f + slack), Mathf.Abs(q.y) / (b.size.y * 0.5f + slack)); if (off > 1f) continue;
                off = off * 0.5f + Mathf.Abs(q.z - b.size.z) * 3f - (b == now ? 0.12f : 0f); if (off < least) { least = off; best = b; }
            }
            return best;
        }

        void Finger(LocalPlayer p, int h, Vector3 q, Vector3 before)
        {
            Hovered = true; bool old = Time.frameCount > born + 1; float skip = new Vector2(q.x - before.x, q.y - before.y).magnitude;
            if (q.z > size.z * 0.85f || old && before.z > size.z * 0.85f && skip < 0.12f) armed[h] = true;
            float deep = armed[h] ? Mathf.Clamp(size.z - q.z, 0f, size.z) : 0f; push = Mathf.Max(push, deep);
            if (down[h]) { if (deep < size.z * 0.20f) down[h] = false; return; }
            if (deep < size.z * 0.50f || Time.unscaledTime < readyAt) return;
            down[h] = IsDown = true; readyAt = Time.unscaledTime + repeatDelay; p.Input.Rumble(h == 0, 0.5f, 0.022f); if (sound.Length > 0) Sfx.Play(sound, transform.position, 0.7f, 1f, 6f); Pressed?.Invoke();
        }

        void Move(float dt)
        {
            IsDown = down[0] && meant[0] == this || down[1] && meant[1] == this; depth = push > depth ? push : Mathf.MoveTowards(depth, push, dt * 0.25f); if (cap == null) return;
            cap.localPosition = capRest + Vector3.back * depth; float big = Hovered ? 1.04f : 1f; if (cap.localScale.x != big) cap.localScale = new Vector3(big, big, 1f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { All.Clear(); frame = -1; meant[0] = meant[1] = null; armed[0] = armed[1] = down[0] = down[1] = false; }
    }
}
