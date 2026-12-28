using System;
using Larpilla.Audio;
using Larpilla.Characters;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Pets
{
    /// <summary>Somebody else's pet. Its owner's headset says where it is; this side moves it smoothly from one place to the next, and lets us stroke it.</summary>
    public sealed class PetGuest : MonoBehaviour
    {
        /// <summary>We are stroking it: its owner should know.</summary>
        public event Action Stroked; public PetBody Body { get; private set; } public bool Here => Body != null && Body.gameObject.activeSelf;
        public static readonly System.Collections.Generic.List<PetGuest> All = new System.Collections.Generic.List<PetGuest>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => All.Clear();
        const float Late = 0.20f; PetState a, b; float ta, tb, moodAt; readonly StrokeSense sense = new StrokeSense(); PetMood mood; byte kind; LarpText label; ushort hat; Vector3 at, last; float yaw; bool told;

        public void Look(byte id, byte coat, ushort hatId, string name, Color fur)
        {
            var k = PetKinds.Of(id); if (k == null) { Hide(); kind = 0; return; } if (Body == null) { var g = new GameObject("Pet") { layer = gameObject.layer }; Body = g.AddComponent<PetBody>(); label = LarpText.Create(g.transform, "", Vector3.zero, 0.045f, Palette.Bone, Align.Centre, Face.Title); g.SetActive(false); }
            kind = id; hat = hatId; Body.Dress(k, Mathf.Min(coat, k.Coats.Length - 1), fur); Body.Wear(hatId); label.Text = name;
        }
        public void Show(in PetState s) { if (s.Mood == PetState.Gone) { told = false; Hide(); return; } if (!told) { b = s; tb = Time.unscaledTime - 1f; at = last = s.At; yaw = s.Yaw; } told = true; a = b; ta = tb; b = s; tb = Time.unscaledTime; }
        void Hide() { if (Body != null && Body.gameObject.activeSelf) Body.gameObject.SetActive(false); }

        public void Tick(ApeAvatar ape, bool shown, float dt)
        {
            if (Body == null || kind == 0) return; bool on = shown && told && Time.unscaledTime - tb < 6f; if (Body.gameObject.activeSelf != on) Body.gameObject.SetActive(on); if (!on || dt <= 0f) return; var m = (PetMood)b.Mood; if (m != mood) { mood = m; moodAt = Time.unscaledTime; }
            if (mood == PetMood.Ride) { Vector3 chest = ape.Poser.Position[(int)ApeBone.Chest]; Vector3 f = ape.Pose.HeadRotation * Vector3.forward; f.y = 0f; float to = f.sqrMagnitude > 0.01f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : yaw; yaw = Mathf.LerpAngle(yaw, to, 1f - Mathf.Exp(-9f * dt)); at = chest + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, -0.07f, -0.185f); }
            else { float k = Mathf.Clamp((Time.unscaledTime - Late - ta) / Mathf.Max(tb - ta, 0.05f), 0f, 1.25f); Vector3 want = (b.At - a.At).sqrMagnitude > 36f ? b.At : Vector3.LerpUnclamped(a.At, b.At, k); at = (at - want).sqrMagnitude > 16f ? want : Vector3.Lerp(at, want, 1f - Mathf.Exp(-16f * dt)); yaw = Mathf.LerpAngle(yaw, b.Yaw, 1f - Mathf.Exp(-9f * dt)); }
            Vector3 pace = (at - last) / dt; last = at; if (pace.sqrMagnitude > 400f) pace = Vector3.zero; var me = LocalPlayer.Instance; Vector3 look = mood == PetMood.Look && me != null && me.eyes != null ? me.eyes.transform.position : ape.Poser.Position[(int)ApeBone.Head]; Body.Pose(dt, at, yaw, pace, b.Standing, mood, Time.unscaledTime - moodAt, b.Trick, look);
            if (me == null || me.Body == null) return; Vector3 eye = me.eyes.transform.position - at; bool near = eye.sqrMagnitude < 6f && mood != PetMood.Ride; if (label.gameObject.activeSelf != near) label.gameObject.SetActive(near); if (!near) return; label.transform.position = at + Vector3.up * (Body.Kind.Tall + 0.10f + (hat != 0 ? 0.06f : 0f)); eye.y = 0f; if (eye.sqrMagnitude > 0.01f) label.transform.rotation = Quaternion.LookRotation(eye); Stroke(me);
        }
        void Stroke(LocalPlayer me) { if (!sense.Feel(me, Body, at)) return; Savings.Career.Count(Stat.PetsStroked); Stroked?.Invoke(); }
        void OnDestroy() { if (Body != null) Destroy(Body.gameObject); }
    }
}
