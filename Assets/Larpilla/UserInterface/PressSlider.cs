using System;
using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// A knob on a track that follows whichever finger is on it. Local +Z faces the player and the value grows to the
    /// reader's right. No button to hold: touch the track anywhere and slide.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class PressSlider : MonoBehaviour
    {
        [Tooltip("Travel of the knob and height of the lane a finger may use, in metres.")] public float length = 0.3f, lane = 0.07f;
        public int max = 255;
        public Transform knob;
        public event Action<int> Changed;
        /// <summary>The finger has left.</summary>
        public event Action Released;
        public int Value { get; private set; }
        public bool Held => hand >= 0;

        const float Near = 0.035f, Behind = -0.10f; int hand = -1, ticked, kept; float deep;

        static readonly List<PressSlider> All = new List<PressSlider>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        /// <summary>The slider a line of sight meets first, how far along, and which value lies there.</summary>
        public static PressSlider Under(Vector3 from, Vector3 way, float reach, out float distance, out int value)
        {
            PressSlider best = null; distance = reach; value = 0;
            foreach (var s in All)
            {
                Vector3 o = s.transform.InverseTransformPoint(from), d = s.transform.InverseTransformPoint(from + way) - o; float t = -o.z / d.z, x = o.x + d.x * t;
                if (o.z > 0f && d.z < -0.05f && t > 0f && t < distance && Mathf.Abs(x) <= s.length * 0.5f + 0.02f && Mathf.Abs(o.y + d.y * t) <= s.lane * 0.5f) { distance = t; best = s; value = Mathf.RoundToInt(Mathf.Clamp01(-x / s.length + 0.5f) * s.max); }
            }
            return best;
        }
        /// <summary>Moved with a mouse, by somebody at a desk.</summary>
        public void Drag(int value) { if (value == Value) return; Set(value); if (Value / 16 != ticked) { ticked = Value / 16; Sfx.Play("key", transform.position, 0.18f, 1.2f + Value / (float)max * 0.6f, 4f); } Changed?.Invoke(Value); }
        public void Drop() => Released?.Invoke();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => All.Clear();

        public void Set(int value) { Value = Mathf.Clamp(value, 0, max); Place(); }
        void Place() { if (knob != null) knob.localPosition = UiKit.At(new Vector3((Value / (float)max - 0.5f) * length, 0f, knob.localPosition.z)); }

        /// <summary>Whether a finger is close enough to some slider to mean it.</summary>
        public static bool Close(Vector3 tip) { foreach (var s in All) { Vector3 q = s.transform.InverseTransformPoint(tip); if (q.z > -0.20f && q.z < 0.13f && Mathf.Abs(q.y) < s.lane * 0.5f + 0.05f && Mathf.Abs(q.x) < s.length * 0.5f + 0.08f) return true; } return false; }

        void LateUpdate()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || p.Input is DesktopPlayerInput) return; // a mouse drags it instead
            if (hand >= 0 && !On(p, hand, 1.6f)) { hand = -1; Sfx.Play("click", transform.position, 0.35f, 1.3f, 5f); Released?.Invoke(); }
            for (int h = 0; h < 2 && hand < 0; h++) if (On(p, h, 1f)) { hand = h; ticked = Value / 16; deep = 1f; Sfx.Play("click", transform.position, 0.45f, 0.9f, 5f); }
            if (hand < 0) return;
            Vector3 q = transform.InverseTransformPoint(p.Fingertip(hand == 0)); int v = Mathf.RoundToInt(Mathf.Clamp01(-q.x / length + 0.5f) * max);
            // A finger drags sideways as it lifts off, so the knob stops following the moment one starts to pull away.
            deep = Mathf.Min(q.z, deep + Time.deltaTime * 0.06f); if (q.z <= deep) kept = v; else if (q.z > deep + 0.008f) v = kept; if (v == Value) return;
            Value = v; Place(); if (v / 16 != ticked) { ticked = v / 16; p.Input.Rumble(hand == 0, 0.18f, 0.012f); Sfx.Play("key", transform.position, 0.18f, 1.2f + v / (float)max * 0.6f, 4f); }
            Changed?.Invoke(v);
        }

        bool On(LocalPlayer p, int h, float slack)
        {
            Vector3 q = transform.InverseTransformPoint(p.Fingertip(h == 0));
            return Mathf.Abs(q.y) < lane * 0.5f * slack && q.z < Near * slack && q.z > Behind && Mathf.Abs(q.x) < length * 0.5f + 0.045f * slack;
        }
    }
}
