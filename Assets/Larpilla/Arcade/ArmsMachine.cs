using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>TEST YOUR ARMS. One blow on the pad sends the puck up the tower. How fast the hand was is all that counts.</summary>
    public sealed class ArmsMachine : ArcadeMachine
    {
        const float Pad = 0.31f, Low = 0.56f, High = 2.95f; const int Lamps = 16; Transform pad, puck, bell; Blocks lamps; LarpText score, title; readonly bool[] up = new bool[2]; int goal; float sink, swing, bright; bool rang;
        static readonly Vector3 PadAt = new Vector3(0f, 0.24f, -0.34f);

        protected override Bounds Reach => new Bounds(new Vector3(0f, 0.62f, -0.34f), new Vector3(0.62f, 0.80f, 0.62f));
        protected override void Build()
        {
            pad = ArcadeParts.Take("arms_pad", transform, PadAt); puck = ArcadeParts.Take("arms_puck", transform, new Vector3(0f, Low, -0.725f)); bell = ArcadeParts.Take("arms_bell", transform, new Vector3(0f, High + 0.42f, -0.60f), 0.85f); lamps = new Blocks(transform, Lamps, false, 1.6f, "Lamps"); lamps.Bounds(new Vector3(0f, 1.8f, -0.76f), new Vector3(0.6f, 3f, 0.2f));
            for (int i = 0; i < Lamps; i++) for (int s = 0; s < 1; s++) lamps.Place(i, new Vector3((i & 1) == 0 ? -0.155f : 0.155f, Mathf.Lerp(Low, High, i / (Lamps - 1f)), -0.766f), new Vector3(0.075f, 0.075f, 0f)); score = Text("---", new Vector3(0.74f, 1.44f, -0.812f), 0.24f, Palette.Hazard, Align.Centre, Face.Mono); title = Text("HIT IT", new Vector3(0.74f, 1.20f, -0.812f), 0.085f, Palette.Bone, Align.Centre, Face.Title, 0.78f);
        }
        protected override void Stop() { goal = 0; if (lamps == null) return; Light(0f); puck.localPosition = UiKit.At(new Vector3(0f, Low, -0.725f)); Set(title, Best > 0 ? "YOUR BEST " + Best : "HIT IT"); }
        static float HeightOf(int s) => Mathf.Lerp(Low, High, Mathf.Clamp01(s / 700f));
        void Light(float k) { for (int i = 0; i < Lamps; i++) { float a = i / (Lamps - 1f); bool on = a <= k && k > 0f; lamps.Colour(i, on ? Color.Lerp(Palette.Teal, a < 0.6f ? Palette.Hazard : Palette.Alarm, a < 0.6f ? a / 0.6f : (a - 0.6f) / 0.4f) : new Color(0.16f, 0.17f, 0.30f), on ? 1f : 0.35f); } lamps.Flush(); }

        /// <summary>The seed is the score: whoever watches sees the same puck fly.</summary>
        protected override void Go(int seed, bool mine) { goal = Mathf.Clamp(seed, 0, 999); rang = false; sink = 1f; Sfx.Play("arms_hit", World(PadAt), Mathf.Lerp(0.5f, 1f, goal / 700f), Mathf.Lerp(1.25f, 0.9f, goal / 900f), 22f); if (goal > 120) Sfx.Play("arms_rise", World(new Vector3(0f, 1.6f, -0.7f)), 0.6f, Mathf.Lerp(0.8f, 1.2f, goal / 999f), 16f); }
        const float Flight = 0.85f;
        protected override void Play(float dt, bool mine)
        {
            float k = Mathf.Clamp01(Since / Flight), y = Mathf.Lerp(Low, HeightOf(goal), 1f - (1f - k) * (1f - k)); if (k >= 1f) y = Mathf.Max(Low, HeightOf(goal) - 4f * (Since - Flight) * (Since - Flight)); puck.localPosition = UiKit.At(new Vector3(0f, y, -0.725f)); Light(Mathf.InverseLerp(Low, High, y)); int now = Mathf.RoundToInt(goal * (1f - (1f - k) * (1f - k))); Set(score, now.ToString()); Shake(dt);
            if (k >= 1f && !rang) { rang = true; if (ArmsRules.Rings(goal)) { swing = 1f; Sfx.Play("bell", bell.position, 1f, 0.8f, 30f); Sfx.Play("arcade_best", bell.position, 0.6f, 1f, 20f); if (mine) { Savings.Career.Count(Stat.ArmBells); Buzz(0, 1f, 0.15f); Buzz(1, 1f, 0.15f); } } } if (mine && Since > Flight + 0.75f) End(goal);
        }
        protected override void Over(int s, bool mine, RunResult? how) { Set(score, s.ToString()); Set(title, how.HasValue && how.Value.Record && !how.Value.First ? "NEW BEST" : ArmsRules.Title(s)); Light(0f); puck.localPosition = UiKit.At(new Vector3(0f, Low, -0.725f)); goal = 0; }
        void Shake(float dt) { sink = Mathf.MoveTowards(sink, 0f, dt * 4f); pad.localPosition = UiKit.At(PadAt + Vector3.down * (0.05f * sink)); if (swing > 0f) { swing = Mathf.Max(0f, swing - dt * 0.4f); bell.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 14f) * 28f * swing, 0f, 0f); } }
        protected override void Idle(float dt)
        {
            Shake(dt); bright += dt; if (Far < 9f) Light(Mathf.PingPong(bright * 0.45f, 1f) * 0.999f); for (int h = 0; h < 2; h++)
            {
                var w = paws[h]; Vector3 d = w.At - PadAt; float off = new Vector2(d.x, d.z).magnitude; if (!w.Near || off > 0.42f || w.At.y > 1.7f || w.At.y < -0.1f) { up[h] = false; continue; } if (off < 0.34f && w.At.y > Pad - 0.05f) Fist(h, Pad + 0.03f); if (w.At.y > Pad + 0.16f) up[h] = true; if (!up[h] || w.At.y > Pad + 0.045f || off > 0.26f) continue; up[h] = false; Vector3 v = Steady(h); if (v.y > -0.5f) continue; int s = ArmsRules.Score(Mathf.Min(v.magnitude, 12f)); Buzz(h, 1f, 0.08f); if (s > 0) { Begin(s); return; }
            }
        }
        public Vector3 PadTop => World(PadAt + Vector3.up * 0.07f);
    }
}
