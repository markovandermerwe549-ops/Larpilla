using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Characters;
using Larpilla.Cosmetics;
using Larpilla.Locomotion;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Training
{
    /// <summary>
    /// Shows whoever stands at an exercise how it is done. Nothing about it is animated by hand: a robot with arms no faster
    /// than a person's did every exercise in the game's own physics, on this very yard, and this is what it did. See CoachTests.
    /// </summary>
    public sealed class Coach : MonoBehaviour
    {
        sealed class Film { public string Name; public float Rate; public Vector3[] Head, Look, Left, Right, LeftOn, RightOn; public byte[] Touch; public float Length => (Head.Length - 1) / Rate; }
        [Tooltip("How far away from a sign somebody may stand and still be shown.")] public float range = 7.5f; public ApeAvatar ape; public CosmeticMount clothes; public TextAsset films;
        readonly List<Film> all = new List<Film>(); DrillSign[] signs = Array.Empty<DrillSign>(); Renderer[] body; LarpText badge; bool shown = true; int film = -1; float at, next, owed; Quaternion turn = Quaternion.identity; readonly float[] flat = new float[2]; readonly Vector3[] against = { Vector3.up, Vector3.up };
        /// <summary>Which exercise it is showing, or -1.</summary>
        public int Showing => shown ? film : -1; public int Films => all.Count; public float Seconds => at;

        void Start()
        {
            body = ape.bodies.Cast<Renderer>().Append(ape.eyes).ToArray(); ape.SetFur(new Color(0.93f, 0.52f, 0.16f)); clothes.Wear(new ushort[] { 200, 407 }); if (films != null) Read(films.bytes); signs = FindObjectsByType<DrillSign>(FindObjectsSortMode.None); badge = LarpText.Create(transform, "COACH", Vector3.zero, 0.085f, Palette.Hazard, Align.Centre, Face.Title); Hide(true);
        }
        void Read(byte[] d)
        {
            int i = 0; int Short() { int v = (short)(d[i] | d[i + 1] << 8); i += 2; return v; } Vector3 V(float unit) => new Vector3(Short() * unit, Short() * unit, Short() * unit); Vector3 N() { var v = new Vector3((sbyte)d[i], (sbyte)d[i + 1], (sbyte)d[i + 2]) / 127f; i += 3; return v; } int many = d[i++]; Vector3 origin = new Vector3(BitConverter.ToSingle(d, i), BitConverter.ToSingle(d, i + 4), BitConverter.ToSingle(d, i + 8)); i += 12;
            for (int f = 0; f < many; f++)
            {
                int l = d[i++]; string name = System.Text.Encoding.ASCII.GetString(d, i, l); i += l; float rate = d[i++]; int n = (ushort)Short(); var x = new Film { Name = name, Rate = rate, Head = new Vector3[n], Look = new Vector3[n], Left = new Vector3[n], Right = new Vector3[n], LeftOn = new Vector3[n], RightOn = new Vector3[n], Touch = new byte[n] };
                for (int k = 0; k < n; k++) { x.Head[k] = origin + V(0.002f); x.Look[k] = N(); x.Left[k] = x.Head[k] + V(0.001f); x.Right[k] = x.Head[k] + V(0.001f); x.LeftOn[k] = N(); x.RightOn[k] = N(); x.Touch[k] = d[i++]; } all.Add(x);
            }
        }

        void Hide(bool now) { if (shown != !now) { shown = !now; foreach (var r in body) if (r != null) r.enabled = shown; clothes.SetVisible(shown); badge.gameObject.SetActive(shown); } }

        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || all.Count == 0) return; Vector3 me = p.Body.HeadPosition; if (Time.time > next)
            {   // whoever stands nearest to a sign is shown that exercise, over and over, until they walk on
                next = Time.time + 0.4f; int best = -1; float near = range; foreach (var s in signs) { if (s == null || s.index < 0 || s.index >= all.Count) continue; float d = (s.transform.position - me).magnitude - (s.index == film ? 1.5f : 0f); if (d < near) { near = d; best = s.index; } } if (best != film) { film = best; at = -0.5f; owed = 1f; flat[0] = flat[1] = 0f; }
            }
            if (film < 0) { Hide(true); return; } var f = all[film]; at += Time.deltaTime; if (at > f.Length + 2.2f) { at = -1.2f; } if (at < -0.35f) { Hide(true); return; } Hide(false); owed += Time.deltaTime; float far = (f.Head[0] - me).magnitude; if (owed < (far < 9f ? 0.013f : 0.03f)) return; Play(f, owed); owed = 0f;
        }

        void Play(Film f, float dt)
        {
            float t = Mathf.Clamp(at, 0f, f.Length) * f.Rate; int a = Mathf.Min((int)t, f.Head.Length - 1), b = Mathf.Min(a + 1, f.Head.Length - 1); float k = t - a; bool over = at > f.Length; Vector3 head = Vector3.Lerp(f.Head[a], f.Head[b], k), look = Vector3.Slerp(f.Look[a], f.Look[b], k).normalized, l = Vector3.Lerp(f.Left[a], f.Left[b], k), r = Vector3.Lerp(f.Right[a], f.Right[b], k); if (look.sqrMagnitude < 0.1f) look = Vector3.forward;
            Vector3 ahead = new Vector3(look.x, 0f, look.z); if (ahead.sqrMagnitude > 0.02f) turn = Quaternion.Slerp(turn, Quaternion.LookRotation(ahead), at <= 0f ? 1f : 1f - Mathf.Exp(-dt * 9f)); Quaternion gaze = Quaternion.LookRotation(look); if (over && LocalPlayer.Instance != null) gaze = Quaternion.LookRotation(LocalPlayer.Instance.Body.HeadPosition - head);
            Quaternion Hand(int h, Vector3 at_, bool on, Vector3 normal) { if (on) against[h] = flat[h] <= 0f ? normal : Vector3.Slerp(against[h], normal, 1f - Mathf.Exp(-dt * 20f)); flat[h] = Mathf.MoveTowards(flat[h], on ? 1f : 0f, dt * (on ? 14f : 6f)); Vector3 arm = at_ - (head + Vector3.down * 0.25f); Quaternion free = Quaternion.LookRotation(Vector3.Slerp(turn * Vector3.forward, arm.normalized, 0.55f), Vector3.up); return flat[h] > 0f ? Quaternion.Slerp(free, HandFrame.Flat(free, against[h], turn * Vector3.forward), Mathf.SmoothStep(0f, 1f, flat[h])) : free; }
            bool onL = (f.Touch[a] & 1) != 0, onR = (f.Touch[a] & 2) != 0; var s = new RigSnapshot { Time = Time.time, Head = head, HeadRotation = gaze, Left = l, Right = r, LeftRotation = Hand(0, l, onL, f.LeftOn[a]), RightRotation = Hand(1, r, onR, f.RightOn[a]), LeftTouching = onL, RightTouching = onR, Velocity = over ? Vector3.zero : (f.Head[b] - f.Head[a]) * f.Rate, Face = over ? Expression.Happy : Expression.Neutral, LeftFingers = new FingerPose { Index = 0.1f, Grip = 0.15f }, RightFingers = new FingerPose { Index = 0.1f, Grip = 0.15f } };
            ape.Show(s, dt); var eye = Camera.main; if (eye != null) badge.transform.SetPositionAndRotation(head + Vector3.up * 0.42f, Quaternion.LookRotation(eye.transform.position - head));
        }
    }
}
