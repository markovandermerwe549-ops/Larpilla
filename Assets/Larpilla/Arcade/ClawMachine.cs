using System;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>THE CLAW. Three drops a game. Right over the middle always wins: there is no luck in this box.</summary>
    public sealed class ClawMachine : ArcadeMachine
    {
        const float Floor = 0.567f, Up = 1.43f, Down = 0.715f, Rest = -0.48f; readonly ClawRules rules = new ClawRules(); Transform hub, stick, cable, bar, prize; readonly Transform[] fingers = new Transform[3], toys = new Transform[ClawRules.Kinds]; readonly Quaternion[] open = new Quaternion[3]; readonly Vector3[] hinge = new Vector3[3]; LarpText note; UiKit.Button knob; Vector2 push; float sendAt, sayUntil, fell; int kind = -1;
        static readonly Vector3 StickAt = new Vector3(-0.20f, 0.542f, 0.070f); static Vector3 Spot(Vector2 p, float y) => new Vector3(p.x, y, Rest - p.y);

        protected override Bounds Reach => new Bounds(new Vector3(0f, 0.72f, 0.10f), new Vector3(1.10f, 0.56f, 0.42f));
        protected override void Build()
        {
            hub = ArcadeParts.Take("claw", transform, Spot(ClawRules.Chute, Up)); for (int i = 0; i < 3; i++) { fingers[i] = hub.Find("finger" + i); if (fingers[i] == null) continue; hinge[i] = Vector3.Cross(Vector3.up, new Vector3(fingers[i].localPosition.x, 0f, fingers[i].localPosition.z).normalized); open[i] = fingers[i].localRotation; }
            cable = UiKit.AddSlab(transform, new Vector3(0f, 1.5f, Rest), new Vector3(0.012f, 1f, 0.012f), Palette.Steel, 0.3f).transform; bar = UiKit.AddSlab(transform, new Vector3(0f, 1.585f, Rest), new Vector3(1.00f, 0.030f, 0.040f), Palette.Steel, 0.4f).transform; stick = ArcadeParts.Take("arcade_stick", transform, StickAt);
            for (int i = 0; i < toys.Length; i++) toys[i] = ArcadeParts.Take("toy" + i, transform, new Vector3(0f, Floor, Rest)); knob = Knob("START", new Vector3(0.24f, 0.548f, 0.070f), Quaternion.Euler(-90f, 0f, 0f), new Vector2(0.24f, 0.10f), Palette.Teal, Press); note = Text("NO LUCK. JUST AIM.", new Vector3(0f, 1.30f, -0.902f), 0.075f, Palette.Ink, Align.Centre, Face.Title, 0.95f); rules.Start(index * 7 + 3); rules.Stop(); Show();
        }
        void Press() { if (Mine) { if (rules.Step == ClawStep.Steer) { rules.Drop(); Share(true); Sound(); } } else Begin(); }
        protected override void Stop() { if (hub == null) return; rules.Stop(); knob.Root.SetActive(true); knob.Set("START", Palette.Teal); Set(note, "NO LUCK. JUST AIM."); }
        protected override void Go(int seed, bool mine) { rules.Start(seed); Sfx.Play("arcade_start", World(new Vector3(0f, 1f, Rest)), 0.5f, 1.05f, 10f); if (mine) knob.Set("DROP", Palette.Alarm); else knob.Root.SetActive(false); Set(note, mine ? "3 DROPS" : Guest.Name); Show(); }
        protected override void Over(int s, bool mine, RunResult? how) { rules.Stop(); knob.Root.SetActive(true); knob.Set("START", Palette.Teal); Set(note, s == 0 ? "SO CLOSE" : s == 1 ? "ONE TOY" : s + " TOYS"); sayUntil = Time.time + 5f; if (mine) Sfx.Play(how.HasValue && how.Value.Record ? "arcade_best" : "arcade_end", World(new Vector3(0f, 1f, Rest)), 0.5f, 1f, 10f); }
        protected override void Idle(float dt) { Steer(dt, false); if (sayUntil > 0f && Time.time > sayUntil) { sayUntil = 0f; Set(note, "NO LUCK. JUST AIM."); } Present(dt); }

        protected override void Play(float dt, bool mine)
        {
            if (mine) Steer(dt, true); if (rules.Tick(dt, mine ? push.x : 0f, mine ? push.y : 0f)) Sound(); if (rules.Prize >= 0) Won(rules.Prize, mine); Show(); Present(dt); if (mine) { if (rules.Step == ClawStep.Steer) Set(note, rules.Left + (rules.Left == 1 ? " DROP   " : " DROPS   ") + Mathf.CeilToInt(ClawRules.Patience - rules.Clock)); if (Time.time > sendAt && rules.Step == ClawStep.Steer) { sendAt = Time.time + 0.12f; Share(false); } Score(rules.Won); if (!rules.Running) End(rules.Won); }
        }
        void Sound() { Vector3 at = hub.position; switch (rules.Step) { case ClawStep.Down: case ClawStep.Up: Sfx.Play("claw_down", at, 0.6f, rules.Step == ClawStep.Up ? 1.1f : 0.9f, 9f); break; case ClawStep.Close: case ClawStep.Open: Sfx.Play("claw_shut", at, 0.6f, 1f, 9f); break; } }
        void Won(int which, bool mine)
        {
            kind = which; fell = 0f; if (prize != null) Destroy(prize.gameObject); prize = ArcadeParts.Take("toy" + which, transform, new Vector3(-0.44f, 0.556f, 0.07f), 1.1f); Sfx.Play("claw_win", World(new Vector3(-0.44f, 0.6f, 0.07f)), 0.8f, 1f, 12f); string name = ArcadeParts.Toys[which]; Set(note, "A " + name); if (!mine) return;
            Buzz(0, 0.8f, 0.12f); Buzz(1, 0.8f, 0.12f); if (Savings.Career.Toy(which, name)) Savings.Career.Cheers.Enqueue(new Cheer { Kind = CheerKind.QuestDone, Text = "A NEW TOY: " + name, Note = Savings.Career[Stat.ToyKinds] + " OF " + ClawRules.Kinds, Bux = 15, Xp = 30 });
        }
        void Steer(float dt, bool playing)
        {
            push = Vector2.zero; for (int h = 0; h < 2; h++) { var w = paws[h]; if (!w.Near) continue; Vector3 d = w.At - (StickAt + Vector3.up * 0.10f); if (d.magnitude > (w.Grip ? 0.26f : 0.16f)) continue; var p = LocalPlayer.Instance; p.KeepFree(h == 0); p.Hold(h == 0, h == 0 ? p.LeftHandRotation : p.RightHandRotation, Vector3.zero, new FingerPose { Index = 1f, Grip = 1f, Thumb = 0.7f }); push = Vector2.ClampMagnitude(new Vector2(d.x, -d.z) / 0.06f, 1f); }
            stick.localRotation = Quaternion.Slerp(stick.localRotation, Quaternion.Euler(-push.y * 22f, 0f, push.x * 22f), 1f - Mathf.Exp(-dt * 25f));
        }
        void Show()
        {
            Vector3 at = Spot(rules.At, Mathf.Lerp(Up, Down, rules.Depth)); if (rules.Step == ClawStep.Steer) at += new Vector3(Mathf.Sin(Time.time * 3f) * 0.004f, 0f, 0f); hub.localPosition = UiKit.At(at); float grip = rules.Grip * (rules.Held >= 0 || rules.Step == ClawStep.Close ? 0.72f : 1f); for (int i = 0; i < 3; i++) if (fingers[i] != null) fingers[i].localRotation = Quaternion.AngleAxis(Mathf.Lerp(-34f, 12f, grip), hinge[i]) * open[i];
            float top = 1.60f, length = top - at.y - 0.05f; cable.localPosition = UiKit.At(new Vector3(at.x, at.y + 0.05f + length * 0.5f, at.z)); cable.localScale = new Vector3(1f, length, 1f); bar.localPosition = UiKit.At(new Vector3(0f, 1.585f, at.z));
            for (int i = 0; i < rules.Toys.Count; i++) { var t = rules.Toys[i]; var o = toys[t.Kind]; bool held = rules.Held == i; if (o.gameObject.activeSelf == t.Out) o.gameObject.SetActive(!t.Out); if (t.Out) continue; Vector3 p = held ? new Vector3(at.x, at.y - 0.135f, at.z) : Spot(t.At, Floor); o.localPosition = held ? UiKit.At(p) : Vector3.MoveTowards(o.localPosition, UiKit.At(p), (o.localPosition - UiKit.At(p)).magnitude > 0.5f ? 9f : Time.deltaTime * 2.4f); if (rules.Step == ClawStep.Steer && rules.Clock < 0.05f) o.localPosition = UiKit.At(p); o.localRotation = Quaternion.Euler(0f, (rules.Seed * 37 + t.Kind * 71) % 120 - 60f, held ? Mathf.Sin(Time.time * 7f) * 5f : 0f); }
        }
        /// <summary>The toy that has just been won sits in the door for a while, then it is on your shelf.</summary>
        void Present(float dt) { if (prize == null) return; fell += dt; float k = Mathf.Clamp01(fell / 0.5f); prize.localPosition = UiKit.At(new Vector3(-0.44f, 0.556f + (1f - k) * 0.25f + (fell > 0.5f ? Mathf.Abs(Mathf.Sin((fell - 0.5f) * 5f)) * 0.03f : 0f), 0.07f)); prize.localRotation = Quaternion.Euler(0f, fell * 90f, 0f); if (fell > 5f) { Destroy(prize.gameObject); prize = null; } }

        void Share(bool drop) { Span<byte> m = stackalloc byte[5]; short x = (short)Mathf.RoundToInt(rules.At.x * 20000f), y = (short)Mathf.RoundToInt(rules.At.y * 20000f); m[0] = (byte)x; m[1] = (byte)(x >> 8); m[2] = (byte)y; m[3] = (byte)(y >> 8); m[4] = (byte)(drop ? 1 : 0); Tell(m); }
        protected override void Heard(byte[] m) { if (m.Length != 5) return; rules.Follow(new Vector2((short)(m[0] | m[1] << 8) / 20000f, (short)(m[2] | m[3] << 8) / 20000f), m[4] == 1); if (m[4] == 1) Sound(); }
        public ClawRules Rules => rules; public Vector3 StickTop => World(StickAt + Vector3.up * 0.10f); public UiKit.Button Knob_ => knob; public Vector3 ToWorld(Vector3 local) => World(local);
    }
}
