using System;
using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// A knob on a track that follows whichever finger is on it. Local +Z faces the player and the value grows to the
    /// reader's right. No button to hold: touch the track anywhere and slide.
    /// </summary>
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

        public void Set(int value) { Value = Mathf.Clamp(value, 0, max); Place(); }
        void Place() { if (knob != null) knob.localPosition = UiKit.At(new Vector3((Value / (float)max - 0.5f) * length, 0f, knob.localPosition.z)); }

        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return;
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
