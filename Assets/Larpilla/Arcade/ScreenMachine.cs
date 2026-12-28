using System;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>BRICK BONK and HUNGRY EEL: a screen of little lamps, and a handle or a stick to play with.</summary>
    public sealed class ScreenMachine : ArcadeMachine
    {
        const float Cell = 0.0248f, Lean = -16.5f; const int W = LampScreen.W, H = LampScreen.H; IScreenGame game; Blocks lamps; readonly byte[] shown = new byte[W * H], sent = new byte[W * H]; Transform stick, slider; LarpText score, note; UiKit.Button start; float sendAt, sayUntil, wave, handle; Vector2 push; bool demo; int broken;
        static readonly Color[] Inks = { new Color(0.05f, 0.06f, 0.11f), new Color(0.10f, 0.72f, 0.45f), new Color(0.35f, 0.95f, 0.55f), new Color(0.98f, 0.98f, 0.75f), new Color(1f, 0.25f, 0.2f), new Color(1f, 0.85f, 0.3f), new Color(0.55f, 0.35f, 1f), new Color(0.2f, 0.6f, 1f), new Color(0.2f, 0.95f, 0.85f), new Color(0.5f, 0.95f, 0.3f), new Color(1f, 0.75f, 0.15f), new Color(1f, 0.35f, 0.55f) };
        static readonly Vector3 Middle = new Vector3(0f, 0.880f, -0.312f), StickAt = new Vector3(-0.13f, 0.553f, -0.120f), Rail = new Vector3(-0.02f, 0.556f, -0.125f); const float Travel = 0.20f; bool Eel => Kind == MachineId.Eel;

        protected override Bounds Reach => new Bounds(new Vector3(0f, 0.80f, -0.06f), new Vector3(0.72f, 0.72f, 0.60f));
        protected override void Build()
        {
            game = Eel ? (IScreenGame)new EelRules() : new BricksRules(); var s = new GameObject("Screen") { layer = gameObject.layer }.transform; s.SetParent(transform, false); s.localPosition = UiKit.At(Middle); s.localRotation = Quaternion.Euler(Lean, 0f, 0f); lamps = new Blocks(s, W * H, false, 1.5f, "Lamps"); for (int i = 0; i < W * H; i++) { lamps.Place(i, new Vector3((i % W - (W - 1) * 0.5f) * Cell, (i / W - (H - 1) * 0.5f) * Cell, 0.006f), new Vector3(Cell * 0.86f, Cell * 0.86f, 0f)); shown[i] = 255; } lamps.Bounds(Vector3.zero, new Vector3(0.7f, 0.6f, 0.1f));
            score = LarpText.Create(s, "0", new Vector3(0.29f, 0.252f, 0.006f), 0.036f, Palette.Hazard, Align.Right, Face.Mono); note = LarpText.Create(s, "PRESS START", new Vector3(-0.29f, 0.252f, 0.006f), 0.030f, Palette.Bone, Align.Left, Face.Mono); start = Knob("START", new Vector3(0.245f, 0.558f, -0.130f), Quaternion.Euler(-67f, 0f, 0f), new Vector2(0.135f, 0.075f), Palette.Teal, () => { if (Mine) End(game.Score); else Begin(); });
            if (Eel) stick = ArcadeParts.Take("arcade_stick", transform, StickAt); else slider = ArcadeParts.Take("arcade_slider", transform, Rail); Draw(null);
        }
        void Draw(byte[] from) { for (int i = 0; i < W * H; i++) { byte k = from != null ? from[i] : (byte)0; if (shown[i] == k) continue; shown[i] = k; lamps.Colour(i, Inks[Mathf.Min(k, Inks.Length - 1)], k == 0 ? 0.25f : 1f); } lamps.Flush(); }
        protected override void Stop() { if (lamps == null) return; demo = false; start.Set("START", Palette.Teal); Set(note, "PRESS START"); }

        protected override void Go(int seed, bool mine) { demo = false; broken = 0; Array.Clear(sent, 0, sent.Length); if (mine) game.Start(seed); else Draw(null); start.Set(mine ? "STOP" : "BUSY", mine ? Palette.Steel : Palette.Steel); Sfx.Play("arcade_start", World(Middle), 0.45f, Eel ? 0.9f : 1.15f, 8f); Set(note, mine ? "" : Guest.Name); Set(score, "0"); }
        protected override void Over(int s, bool mine, RunResult? how) { Set(score, s.ToString()); Set(note, how.HasValue && how.Value.Record && !how.Value.First ? "NEW BEST" : "GAME OVER"); sayUntil = Time.time + 4.5f; start.Set("START", Palette.Teal); if (mine) Sfx.Play(how.HasValue && how.Value.Record ? "arcade_best" : "chip_over", World(Middle), 0.5f, 1f, 9f); }

        protected override void Play(float dt, bool mine)
        {
            if (!mine) { Set(score, Shown.ToString()); return; } Steer(dt); var said = game.Step(dt, Eel ? push.x : handle, Eel ? push.y : 0f); Draw(game.Lamps); Say(said); Score(game.Score); Set(score, game.Score.ToString()); if (!Eel) Set(note, game.Lives + (game.Lives == 1 ? " BALL" : " BALLS") + "  WALL " + game.Level); else Set(note, "LENGTH " + (4 + game.Score));
            if (Time.time > sendAt) { sendAt = Time.time + 0.12f; Share(); } if (!game.Running) { Share(); End(game.Score); }
        }
        void Say(Beep b)
        {
            Vector3 at = World(Middle); if ((b & Beep.Over) != 0) return; if ((b & Beep.Level) != 0) Sfx.Play("chip_level", at, 0.5f, 1f, 9f); else if ((b & Beep.Lost) != 0) { Sfx.Play("chip_lost", at, 0.5f, 1f, 9f); Buzz(0, 0.5f, 0.1f); Buzz(1, 0.5f, 0.1f); } else if ((b & Beep.Break) != 0) Sfx.Play("chip_break", at, 0.4f, 1f, 8f); else if ((b & Beep.Eat) != 0) { Sfx.Play("chip_eat", at, 0.5f, 1f, 8f); Savings.Career.Count(Stat.Shrimps); Buzz(0, 0.25f); Buzz(1, 0.25f); } else if ((b & Beep.Bounce) != 0) Sfx.Play("chip_bounce", at, 0.3f, 1f, 7f); if ((b & Beep.Break) != 0) { Savings.Career.Count(Stat.BricksBroken); broken++; }
        }
        /// <summary>The handle follows a hand that is at it. Holding on is nice, but not needed.</summary>
        void Steer(float dt)
        {
            Vector2 want = Vector2.zero; for (int h = 0; h < 2; h++)
            {
                var w = paws[h]; if (!w.Near) continue; if (Eel) { Vector3 d = w.At - (StickAt + Vector3.up * 0.10f); if (d.magnitude > (w.Grip ? 0.26f : 0.16f)) continue; Hold(h); want = Vector2.ClampMagnitude(new Vector2(d.x, -d.z) / 0.055f, 1f); }
                else { Vector3 d = w.At - (Rail + Vector3.up * 0.06f); if (Mathf.Abs(d.x) > Travel + 0.12f || Mathf.Abs(d.y) > (w.Grip ? 0.24f : 0.15f) || Mathf.Abs(d.z) > (w.Grip ? 0.24f : 0.15f)) continue; Hold(h); handle = Mathf.MoveTowards(handle, Mathf.Clamp(d.x / Travel, -1f, 1f), dt * 9f); }
            }
            if (Eel) { push = want; stick.localRotation = Quaternion.Slerp(stick.localRotation, Quaternion.Euler(-push.y * 22f, 0f, push.x * 22f), 1f - Mathf.Exp(-dt * 25f)); } else slider.localPosition = UiKit.At(Rail + Vector3.right * (handle * Travel));
        }
        void Hold(int h) { var p = LocalPlayer.Instance; p.KeepFree(h == 0); p.Hold(h == 0, h == 0 ? p.LeftHandRotation : p.RightHandRotation, Vector3.zero, new FingerPose { Index = 1f, Grip = 1f, Thumb = 0.7f }); }

        /// <summary>Sends the lamps that have changed: where, and what colour, two bytes each.</summary>
        void Share()
        {
            Span<byte> b = stackalloc byte[92]; int n = 0; for (int i = 0; i < W * H && n < b.Length; i++) if (game.Lamps[i] != sent[i]) { sent[i] = game.Lamps[i]; int q = i | sent[i] << 9; b[n++] = (byte)q; b[n++] = (byte)(q >> 8); } if (n > 0) Tell(b.Slice(0, n));
        }
        protected override void Heard(byte[] m) { for (int i = 0; i + 1 < m.Length; i += 2) { int q = m[i] | m[i + 1] << 8, at = q & 511, k = q >> 9; if (at < W * H && k < Inks.Length) { shown[at] = (byte)k; lamps.Colour(at, Inks[k], k == 0 ? 0.25f : 1f); } } lamps.Flush(); }

        /// <summary>A slow wave of colour, so that it looks like something is on.</summary>
        protected override void Idle(float dt)
        {
            Steer(dt); if (sayUntil > Time.time || Far > 11f) return; if (!demo) { demo = true; Set(note, Best > 0 ? "YOUR BEST " + Best : "PRESS START"); } wave += dt; if (wave < 0.12f) return; wave = 0f; float t = Time.time * 0.9f; for (int i = 0; i < W * H; i++) { int x = i % W, y = i / W; float a = Mathf.Sin(x * 0.35f + t) + Mathf.Sin(y * 0.45f - t * 1.3f) + Mathf.Sin((x + y) * 0.22f + t * 0.7f); byte k = (byte)(a > 1.5f ? Eel ? 2 : 11 : a > 0.9f ? Eel ? 1 : 10 : 0); if (shown[i] != k) { shown[i] = k; lamps.Colour(i, Inks[k], k == 0 ? 0.25f : 0.8f); } } lamps.Flush();
        }
        public IScreenGame Game => game; public Vector3 HandleAt => Eel ? World(StickAt + Vector3.up * 0.10f) : World(Rail + new Vector3(0f, 0.06f, 0f)); public UiKit.Button StartButton => start; public Vector3 ToWorld(Vector3 local) => World(local);
        void OnDestroy() => lamps?.Drop();
    }
}
