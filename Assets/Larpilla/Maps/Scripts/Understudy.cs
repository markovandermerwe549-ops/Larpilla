using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.GameModes;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>
    /// The Understudy: a paper ape too tall for its corridor, with a smile it copied from a poster. This only shows it;
    /// the host decides what it does. When you are alone this also runs its mind.
    /// </summary>
    public sealed class Understudy : MonoBehaviour
    {
        public Transform body, head, leftUpper, leftLower, rightUpper, rightLower; public AudioSource voice, steps; public AudioClip breathing, chasing;
        /// <summary>Latest from the room. Written by the network.</summary>
        public static (CreatureMood mood, Vector3 position, float yaw) Feed;
        CreatureBrain solo; HorrorMode soloMode; Vector3 last; float gait, lean, shown; Quaternion headRest, luRest, llRest, ruRest, rlRest; CreatureMood mood; readonly List<(ulong, Vector3, float)> prey = new List<(ulong, Vector3, float)>(1);
        ModePresenter presenter; Renderer[] skins;

        void Start() { headRest = head.localRotation; luRest = leftUpper.localRotation; llRest = leftLower.localRotation; ruRest = rightUpper.localRotation; rlRest = rightLower.localRotation; skins = GetComponentsInChildren<Renderer>(true); presenter = FindAnyObjectByType<ModePresenter>(); Show(false); }
        void Show(bool on) { foreach (var r in skins) r.enabled = on; if (!on) { if (voice != null) voice.Stop(); if (steps != null) steps.Stop(); } }

        void Think()
        {
            var mode = presenter != null ? presenter.Solo as HorrorMode : null; if (mode == null) { solo = null; return; }
            if (mode != soloMode || solo == null) { soloMode = mode; var m = WorldFacts.Shipped.With(x => x.patrol.Length > 0 && x.nav != null && x.nav.Ready); if (m == null) return; solo = new CreatureBrain(m.nav, m.patrol, System.Environment.TickCount); solo.Caught += id => ModeView.Caught(); }
            if (mode.State.Phase == RoundPhase.Playing) solo.Wake(); else solo.Sleep();
            var p = LocalPlayer.Instance; prey.Clear(); if (p != null && p.Body != null && mode.State.RoleOf(1) == PlayerRole.Runner) prey.Add((1, p.Body.HeadPosition, p.Body.Velocity.magnitude));
            solo.Anger = mode.State.Goal > 0 ? mode.State.Progress / (float)mode.State.Goal : 0f; solo.Tick(Time.deltaTime, prey); Feed = (solo.Mood, solo.Position, solo.Yaw);
        }

        void Update()
        {
            if (!ModePresenter.NetworkInCharge) Think();
            bool here = ModeView.Mode == GameModeId.Horror && ModeView.Phase == RoundPhase.Playing && Feed.mood != CreatureMood.Asleep; if (here != shown > 0f) { shown = here ? 1f : 0f; Show(here); if (here) transform.position = last = Feed.position; }
            if (!here) return;
            float dt = Mathf.Max(Time.deltaTime, 0.001f), k = 1f - Mathf.Exp(-dt * 9f); if ((Feed.position - transform.position).sqrMagnitude > 36f) transform.position = Feed.position;
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, Feed.position, k), Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, Feed.yaw, 0f), k));
            float speed = (transform.position - last).magnitude / dt; last = transform.position; gait += speed * dt * 1.7f; bool hunting = Feed.mood == CreatureMood.Chasing; lean = Mathf.Lerp(lean, hunting ? 26f : 7f, dt * 3f);
            float s = Mathf.Sin(gait), c = Mathf.Cos(gait), reach = hunting ? 58f : 0f; body.localRotation = Quaternion.Euler(lean, s * 5f, s * 3f); body.localPosition = new Vector3(0f, Mathf.Abs(c) * 0.05f, 0f);
            leftUpper.localRotation = Quaternion.Euler(s * 34f - reach, 0f, 0f) * luRest; rightUpper.localRotation = Quaternion.Euler(-s * 34f - reach, 0f, 0f) * ruRest; leftLower.localRotation = Quaternion.Euler(-18f - Mathf.Max(0f, c) * 26f, 0f, 0f) * llRest; rightLower.localRotation = Quaternion.Euler(-18f - Mathf.Max(0f, -c) * 26f, 0f, 0f) * rlRest;
            // The face always turns to you, a beat late, further than a neck should.
            Camera eye = Camera.main; if (eye != null) { Vector3 to = Quaternion.Inverse(transform.rotation) * (eye.transform.position - head.position); float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -115f, 115f), tilt = Mathf.Sin(Time.time * 0.7f) * 9f; head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-lean, yaw, tilt) * headRest, 1f - Mathf.Exp(-dt * 2.6f)); }
            float vol = PlayerProfile.Current.settings.effectsVolume / 9f;
            if (voice != null) { var want = hunting ? chasing : breathing; if (voice.clip != want || !voice.isPlaying) { voice.clip = want; voice.loop = true; voice.Play(); } voice.volume = vol; }
            if (steps != null) { steps.volume = vol * Mathf.Clamp01(speed / 2f); steps.pitch = 0.75f + speed * 0.09f; if (!steps.isPlaying) steps.Play(); }
            if (Feed.mood != mood) { if (Feed.mood == CreatureMood.Chasing && Time.time > 1f) Sfx.Play("understudy_sees", head.position, 1f, 1f, 30f); mood = Feed.mood; }
            // Lights stutter when it is close.
            LightPulse.Dread = Mathf.Clamp01(1f - (eye != null ? (eye.transform.position - transform.position).magnitude : 99f) / 11f);
        }
        void OnDisable() => LightPulse.Dread = 0f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => Feed = default;
    }
}
