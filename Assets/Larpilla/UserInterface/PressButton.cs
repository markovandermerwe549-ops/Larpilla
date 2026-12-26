using System;
using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// Something a finger can push in. Local +Z faces the player. Pressing needs a real approach from the front, so
    /// keys never fire from behind or because a hand happened to spawn inside them.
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
        readonly bool[] armed = new bool[2], inside = new bool[2];
        Vector3 capRest;
        float depth, readyAt;
        static int frame = -1;

        void Awake() { if (cap != null) capRest = cap.localPosition; }
        /// <summary>For buttons assembled in code, whose cap is placed after this component wakes.</summary>
        public void SetRest(Vector3 local) { capRest = local; if (cap != null) cap.localPosition = local; }
        void OnEnable() { All.Add(this); armed[0] = armed[1] = inside[0] = inside[1] = false; }
        void OnDisable() { All.Remove(this); IsDown = false; }

        /// <summary>For the developer panel's mouse and for tests.</summary>
        public void Press() { if (interactable) { readyAt = Time.unscaledTime + repeatDelay; Pressed?.Invoke(); } }

        void Update()
        {
            if (frame == Time.frameCount) return; // the first button each frame checks them all
            frame = Time.frameCount;
            var p = LocalPlayer.Instance;
            if (p == null || p.Body == null) return;
            Vector3 l = p.Fingertip(true), r = p.Fingertip(false);
            for (int i = All.Count - 1; i >= 0; i--) if (i < All.Count) All[i].Check(p, l, r);
        }

        void Check(LocalPlayer p, Vector3 l, Vector3 r)
        {
            Vector3 at = transform.position;
            if ((l - at).sqrMagnitude > 0.16f && (r - at).sqrMagnitude > 0.16f && depth <= 0f) { armed[0] = armed[1] = false; return; }
            float deepest = 0f;
            for (int h = 0; h < 2; h++)
            {
                Vector3 q = transform.InverseTransformPoint(h == 0 ? l : r);
                bool over = Mathf.Abs(q.x) < size.x * 0.5f + 0.004f && Mathf.Abs(q.y) < size.y * 0.5f + 0.004f;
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
