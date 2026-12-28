using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>BONK A CRAB. Nine holes in the sand. Hit what comes up, except the chick.</summary>
    public sealed class BonkMachine : ArcadeMachine
    {
        const float Top = 0.542f, Tall = 0.12f; static readonly string[] Names = { "crab", "crab_helmet", "crab_gold", "chick" }; readonly BonkRules rules = new BonkRules(); readonly bool[] up = new bool[2]; readonly float[] ready = new float[2]; LarpText time, score, note; UiKit.Button start; float sayUntil;
        sealed class Actor { public Transform At, Helmet; public Critter What; public int Pop = -1; public float Flat; } readonly List<Actor> cast = new List<Actor>(); readonly int[] shown = new int[BonkRules.Holes];
        static Vector3 Hole(int i) => new Vector3((i % 3 - 1) * 0.21f, Top, -(0.24f + i / 3 * 0.21f));

        protected override Bounds Reach => new Bounds(new Vector3(0f, 0.85f, -0.36f), new Vector3(1.05f, 0.80f, 0.98f));
        protected override void Build()
        {
            score = Text("0", new Vector3(0.20f, 1.27f, -0.849f), 0.15f, Palette.Hazard, Align.Centre, Face.Mono); time = Text("40", new Vector3(-0.20f, 1.27f, -0.849f), 0.15f, Palette.Teal, Align.Centre, Face.Mono); note = Text("", new Vector3(0f, 1.09f, -0.849f), 0.062f, Palette.Bone, Align.Centre, Face.Title, 0.78f); start = Knob("START", new Vector3(0f, 0.543f, -0.072f), Quaternion.Euler(-90f, 0f, 0f), new Vector2(0.36f, 0.095f), Palette.Teal, () => Begin()); for (int i = 0; i < shown.Length; i++) shown[i] = -1;
        }
        Actor Cast(Critter what) { foreach (var a in cast) if (a.Pop < 0 && a.What == what) return a; var t = ArcadeParts.Take(Names[(int)what], transform); var n = new Actor { At = t, What = what, Helmet = t.Find("helmet") }; t.gameObject.SetActive(false); cast.Add(n); return n; }
        protected override void Stop() { foreach (var a in cast) { a.Pop = -1; a.At.gameObject.SetActive(false); } for (int i = 0; i < shown.Length; i++) shown[i] = -1; if (start != null) { start.Root.SetActive(true); start.Set("START", Palette.Teal); } Set(note, Best > 0 ? "YOUR BEST " + Best : "BONK THE CRABS"); }
        protected override void Go(int seed, bool mine) { Stop(); rules.Start(Time.timeAsDouble, seed); Sfx.Play("arcade_start", World(new Vector3(0f, 1f, -0.8f)), 0.6f, 1.1f, 12f); start.Root.SetActive(false); Set(note, mine ? "GET READY" : Guest.Name); }
        protected override void Over(int s, bool mine, RunResult? how) { Stop(); Set(score, s.ToString()); Set(time, "0"); Sfx.Play(how.HasValue && how.Value.Record ? "arcade_best" : "arcade_end", World(new Vector3(0f, 1f, -0.8f)), 0.6f, 1.1f, 12f); Set(note, how.HasValue && how.Value.Record && !how.Value.First ? "NEW BEST" : "WELL BONKED"); sayUntil = Time.time + 6f; }
        protected override void Idle(float dt) { if (sayUntil > 0f && Time.time > sayUntil) { sayUntil = 0f; Set(note, "YOUR BEST " + Best); } Settle(dt, 99f); }

        protected override void Play(float dt, bool mine)
        {
            double now = Time.timeAsDouble; float t = rules.Time(now); Set(time, Mathf.CeilToInt(rules.Left(now)).ToString()); Set(score, (mine ? rules.Score : Shown).ToString());
            for (int h = 0; h < BonkRules.Holes; h++) { int i = rules.Up(h, t); if (i >= 0 && shown[h] != i) { shown[h] = i; var a = Cast(rules.Pops[i].What); a.Pop = i; a.Flat = 0f; a.At.gameObject.SetActive(true); if (a.Helmet != null) a.Helmet.gameObject.SetActive(true); Vector3 p = Hole(h); a.At.localPosition = UiKit.At(p); if (Far < 9f) Sfx.Play("crab_up", World(p), 0.35f, 1f, 7f); } }
            Settle(dt, t); if (mine) { Score(rules.Score); for (int h = 0; h < 2; h++) Hand(h); } if (rules.Tick(now) && mine) End(rules.Score);
        }
        /// <summary>Up, a look around, and down again. Whoever was hit goes flat first.</summary>
        void Settle(float dt, float t)
        {
            foreach (var a in cast)
            {
                if (a.Pop < 0) continue; var p = a.Pop < rules.Pops.Count ? rules.Pops[a.Pop] : default; float age = t - p.At, rise = p.Down ? 1f - Mathf.Clamp01((t - p.Gone - 0.10f) / 0.14f) : Mathf.Clamp01(age / 0.13f) * Mathf.Clamp01((p.Stay - age) / 0.12f + 0.0001f); a.Flat = Mathf.MoveTowards(a.Flat, p.Down ? 1f : 0f, dt * 16f); if (rise <= 0f && age > 0.2f) { a.Pop = -1; a.At.gameObject.SetActive(false); continue; }
                Vector3 at = Hole(p.Hole); at.y = Top - Tall * (1f - rise); a.At.localPosition = UiKit.At(at); a.At.localScale = new Vector3(1f + a.Flat * 0.35f, 1f - a.Flat * 0.62f, 1f + a.Flat * 0.35f); a.At.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 5f + p.Hole) * 14f, Mathf.Sin(t * 11f + p.Hole) * 4f);
            }
        }
        void Hand(int h)
        {
            var w = paws[h]; if (!w.Near || Mathf.Abs(w.At.x) > 0.60f || w.At.z > 0.12f || w.At.z < -1.0f || w.At.y > 1.35f || w.At.y < 0.15f) { up[h] = false; return; } Fist(h, Top + 0.045f); if (w.At.y > Top + 0.15f) up[h] = true; if (!up[h] || w.At.y > Top + 0.105f || w.Way.y > -0.35f || Time.time < ready[h]) return; up[h] = false; ready[h] = Time.time + 0.09f;
            int best = -1; float near = 0.135f; for (int i = 0; i < BonkRules.Holes; i++) { Vector3 d = Hole(i) - w.At; d.y = 0f; float m = d.magnitude - (rules.Up(i, rules.Time(Time.timeAsDouble)) >= 0 ? 0.03f : 0f); if (m < near) { near = m; best = i; } } float hard = Mathf.Clamp01(-w.Way.y / 4f);
            if (best < 0) { Sfx.Play("hit_rubber", World(w.At), 0.3f, 0.7f, 8f); Buzz(h, 0.2f); return; } var what = Hit(best); if (what == Bonk.Crab || what == Bonk.Gold || what == Bonk.Helmet) Savings.Career.Count(Stat.Bonked); Buzz(h, what == Bonk.Nothing ? 0.25f : 0.5f + 0.5f * hard, 0.05f); System.Span<byte> m2 = stackalloc byte[1]; m2[0] = (byte)best; Tell(m2);
        }
        Bonk Hit(int hole)
        {
            int i = rules.Up(hole, rules.Time(Time.timeAsDouble)); var r = rules.Hit(hole, Time.timeAsDouble); Vector3 at = World(Hole(hole)); switch (r)
            {
                case Bonk.Nothing: Sfx.Play("hit_rubber", at, 0.35f, 0.7f, 8f); break; case Bonk.Clang: Sfx.Play("bonk_clang", at, 0.7f, 1f, 12f); foreach (var a in cast) if (a.Pop == i && a.Helmet != null) a.Helmet.gameObject.SetActive(false); break;
                case Bonk.Gold: Sfx.Play("bonk_gold", at, 0.8f, 1f, 14f); Set(note, "GOLDEN CRAB"); break; case Bonk.Chick: Sfx.Play("bonk_chick", at, 0.8f, 1f, 14f); Set(note, "NOT THE CHICK"); break; default: Sfx.Play("bonk", at, 0.75f, 1f, 13f); Set(note, rules.Streak >= 5 ? rules.Streak + " IN A ROW" : "BONK"); break;
            }
            return r;
        }
        protected override void Heard(byte[] m) { if (m.Length == 1 && m[0] < BonkRules.Holes) Hit(m[0]); }
        public BonkRules Rules => rules; public Vector3 HoleAt(int i) => World(Hole(i));
    }
}
