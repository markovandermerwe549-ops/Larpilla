using System;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>HOT HOOPS. Pick up a ball and the clock runs. The balls are real, and so are the ring and the board.</summary>
    public sealed class HoopsMachine : ArcadeMachine
    {
        const int Many = 3; const float R = 0.085f, Rim = 0.185f; static readonly Vector3 Ring = new Vector3(0f, 1.62f, -2.10f); readonly HoopsRules rules = new HoopsRules(); Transform hoop; Rigidbody rim; LarpText time, score, note; float shake, sayUntil;
        sealed class Ball { public Rigidbody Body; public Collider Shape; public int Hand = -1; public Vector3 Was, Pace; public bool Flying, Counted; public float Lost, Ghost; } readonly Ball[] balls = new Ball[Many]; readonly bool[] closed = new bool[2]; readonly Vector3[,] path = new Vector3[2, 5]; int at;
        static readonly Vector3 Home = new Vector3(0f, 0.52f, -0.30f); static PhysicsMaterial bouncy;

        protected override Bounds Reach => new Bounds(new Vector3(0f, 1.0f, -0.55f), new Vector3(1.40f, 1.3f, 1.4f));
        protected override void Build()
        {
            hoop = ArcadeParts.Take("hoop", transform, Ring); rim = hoop.gameObject.AddComponent<Rigidbody>(); rim.isKinematic = true; var g = new GameObject("Shape") { layer = Layers.Loose }; g.transform.SetParent(hoop, false); bouncy = bouncy != null ? bouncy : new PhysicsMaterial("Hoop") { bounciness = 0.62f, dynamicFriction = 0.4f, staticFriction = 0.4f, bounceCombine = PhysicsMaterialCombine.Maximum };
            var board = g.AddComponent<BoxCollider>(); board.center = UiKit.At(new Vector3(0f, 0.205f, -0.275f)); board.size = new Vector3(0.64f, 0.44f, 0.04f); board.sharedMaterial = bouncy; for (int i = 0; i < 14; i++) { float a = i * Mathf.PI * 2f / 14f; var s = g.AddComponent<SphereCollider>(); s.center = new Vector3(Mathf.Cos(a) * Rim, 0f, Mathf.Sin(a) * Rim); s.radius = 0.016f; s.sharedMaterial = bouncy; }
            for (int i = 0; i < Many; i++) { var t = ArcadeParts.Take("hoop_ball", transform, Rest(i)); t.gameObject.layer = Layers.Loose; var c = t.gameObject.AddComponent<SphereCollider>(); c.radius = R; c.sharedMaterial = bouncy; var b = t.gameObject.AddComponent<Rigidbody>(); b.mass = 0.4f; b.linearDamping = 0.02f; b.angularDamping = 0.4f; b.interpolation = RigidbodyInterpolation.Interpolate; b.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; balls[i] = new Ball { Body = b, Shape = c, Was = Rest(i) }; }
            score = Text("0", new Vector3(0.28f, 2.33f, -2.335f), 0.20f, Palette.Hazard, Align.Centre, Face.Mono); time = Text("45", new Vector3(-0.28f, 2.33f, -2.335f), 0.20f, Palette.Teal, Align.Centre, Face.Mono); note = Text("GRAB A BALL", new Vector3(0f, 1.17f, -2.375f), 0.13f, Palette.Bone, Align.Centre, Face.Title, 1.2f);
        }
        static Vector3 Rest(int i) => Home + new Vector3((i - 1) * 0.30f, 0f, 0f);
        void Back(int i) { var b = balls[i]; b.Hand = -1; b.Flying = b.Counted = false; b.Lost = 0f; b.Body.isKinematic = false; b.Shape.enabled = true; b.Body.position = World(Rest(i)); b.Body.transform.position = b.Body.position; b.Body.linearVelocity = b.Body.angularVelocity = Vector3.zero; b.Was = Rest(i); }
        protected override void Stop() { if (hoop == null) return; hoop.localPosition = UiKit.At(Ring); Set(note, "GRAB A BALL"); }

        protected override void Go(int seed, bool mine) { rules.Start(Time.timeAsDouble); Sfx.Play("arcade_start", World(Ring), 0.7f, 1f, 14f); Set(note, mine ? "GO" : Playing); }
        protected override void Over(int s, bool mine, RunResult? how) { Set(score, s.ToString()); Sfx.Play(how.HasValue && how.Value.Record ? "arcade_best" : "arcade_end", World(Ring), 0.7f, 1f, 14f); Set(note, how.HasValue && how.Value.Record && !how.Value.First ? "NEW BEST " + s : s + " POINTS"); sayUntil = Time.time + 6f; hoop.localPosition = UiKit.At(Ring); }
        protected override void Idle(float dt) { if (sayUntil > 0f && Time.time > sayUntil) { sayUntil = 0f; Set(note, Best > 0 ? "YOUR BEST " + Best : "GRAB A BALL"); } Hands(false); Fly(false); }

        protected override void Play(float dt, bool mine)
        {
            double now = Time.timeAsDouble; float left = rules.Left(now); hoop.localPosition = UiKit.At(Ring + new Vector3(rules.Ring(now), shake > 0f ? Mathf.Sin(shake * 60f) * 0.012f * shake : 0f, 0f)); shake = Mathf.Max(0f, shake - dt * 3f); Set(time, Mathf.CeilToInt(left).ToString()); Set(score, (mine ? rules.Score : Shown).ToString()); time.Color = left <= HoopsRules.Frenzy && (int)(Time.time * 5f) % 2 == 0 ? Palette.Hazard : Palette.Teal; if (mine) { Score(rules.Score); Hands(true); } Fly(mine); if (rules.Tick(now) && mine) End(rules.Score);
        }

        /// <summary>Taking a ball starts the clock. Not in the two seconds after a game: that is when you want to read what you got.</summary>
        void Hands(bool playing)
        {
            if (Guest != null) return; at = (at + 1) % 5; for (int h = 0; h < 2; h++)
            {
                var w = paws[h]; path[h, at] = w.At; int held = Array.FindIndex(balls, b => b.Hand == h);
                if (w.Grip && !closed[h] && held < 0 && w.Near && !Larpilla.Physics.Grabber.Holding(h) && !Larpilla.Physics.Grabber.Taken[h])
                {
                    int best = -1; float near = 0.24f; for (int i = 0; i < Many; i++) { if (balls[i].Hand >= 0) continue; float d = (Local(balls[i].Body.position) - w.At).magnitude; if (d < near) { near = d; best = i; } }
                    if (best >= 0) { var b = balls[best]; b.Hand = h; b.Flying = false; b.Body.isKinematic = true; b.Shape.enabled = false; Larpilla.Physics.Grabber.Taken[h] = true; Buzz(h, 0.5f); Sfx.Play("grab", b.Body.position, 0.5f); if (!playing && !Mine && Time.time > sayUntil - 4f) Begin(); }
                }
                else if (held >= 0)
                {
                    var b = balls[held]; var p = LocalPlayer.Instance; p.KeepFree(h == 0); if (w.Grip) { b.Body.transform.position = World(w.At) + (h == 0 ? p.LeftHandRotation : p.RightHandRotation) * new Vector3(0f, -0.045f, 0.075f); }
                    else { Larpilla.Physics.Grabber.Taken[h] = false; Vector3 v = (path[h, at] - path[h, (at + 2) % 5]) / Mathf.Max(3f * Time.deltaTime, 0.003f); Throw(held, Local(b.Body.transform.position), Help(Local(b.Body.transform.position), Vector3.ClampMagnitude(v * 1.12f, 11f))); if (Mine) { var m = new byte[13]; m[0] = (byte)held; Pack(m, 1, balls[held].Was); Pack(m, 7, balls[held].Pace); Tell(m); } }
                }
                closed[h] = w.Grip;
            }
        }
        static void Pack(byte[] m, int i, Vector3 v) { for (int k = 0; k < 3; k++) { short s = (short)Mathf.Clamp(v[k] * 1000f, -32000f, 32000f); m[i + k * 2] = (byte)s; m[i + k * 2 + 1] = (byte)(s >> 8); } } static Vector3 Unpack(byte[] m, int i) { Vector3 v = default; for (int k = 0; k < 3; k++) v[k] = (short)(m[i + k * 2] | m[i + k * 2 + 1] << 8) * 0.001f; return v; }
        protected override void Heard(byte[] m) { if (m.Length == 13 && m[0] < Many) Throw(m[0], Unpack(m, 1), Unpack(m, 7)); }
        /// <summary>The hand that has just let go is still in the way, so for a blink the ball touches nothing.</summary>
        void Throw(int i, Vector3 from, Vector3 pace) { var b = balls[i]; b.Hand = -1; b.Flying = true; b.Counted = false; b.Was = from; b.Pace = pace; b.Body.isKinematic = false; b.Shape.enabled = false; b.Ghost = Time.time + 0.12f; b.Body.position = World(from); b.Body.transform.position = b.Body.position; b.Body.linearVelocity = Turn(pace); b.Body.angularVelocity = Turn(new Vector3(-9f, 0f, 0f)); }
        /// <summary>A throw that nearly fits is nudged a little. Nobody can feel the weight of a ball here, so it is only fair.</summary>
        Vector3 Help(Vector3 from, Vector3 v)
        {
            Vector3 goal = Local(hoop.position); float g = -UnityEngine.Physics.gravity.y, rise = goal.y - from.y, q = v.y * v.y - 2f * g * rise; if (v.z > -0.8f || q <= 0f) return v; float t = (v.y + Mathf.Sqrt(q)) / g; if (t < 0.15f) return v; Vector3 miss = goal - (from + v * t); miss.y = 0f; return miss.magnitude > 0.60f ? v : v + miss / t * 0.55f;
        }

        void Fly(bool mine)
        {
            Vector3 ring = Local(hoop.position); for (int i = 0; i < Many; i++)
            {
                var b = balls[i]; if (b.Hand >= 0) continue; if (!b.Shape.enabled && Time.time > b.Ghost) b.Shape.enabled = true; Vector3 p = Local(b.Body.position), v = Local(transform.position + b.Body.linearVelocity); if (Mathf.Abs((v - b.Pace).y + 9.81f * Time.deltaTime) + Mathf.Abs(v.x - b.Pace.x) + Mathf.Abs(v.z - b.Pace.z) > 1.4f && b.Flying && Far < 12f) { bool metal = (p - ring).magnitude < 0.40f; Sfx.Play(metal ? "hoop_rim" : "hit_rubber", b.Body.position, 0.35f, metal ? 1f : 1.3f, 12f); if (metal) shake = 0.6f; }
                if (b.Flying && !b.Counted && b.Was.y > ring.y && p.y <= ring.y) { Vector3 cross = Vector3.Lerp(b.Was, p, Mathf.InverseLerp(b.Was.y, p.y, ring.y)) - ring; cross.y = 0f; if (cross.magnitude < Rim - 0.02f) { b.Counted = true; shake = 1f; Sfx.Play("hoop_in", hoop.position, 0.9f, 1f, 16f); if (mine && rules.Basket(Time.timeAsDouble, cross.magnitude < 0.075f) > 0) { Savings.Career.Count(Stat.Baskets); Buzz(0, 0.3f); Buzz(1, 0.3f); Set(note, rules.Streak >= 3 ? rules.Streak + " IN A ROW" : cross.magnitude < 0.075f ? "CLEAN" : "IN"); } } }
                if (b.Flying && p.z > -0.55f && p.y < 0.75f && b.Was.z <= p.z) { if (!b.Counted && mine) rules.Miss(); b.Flying = false; } bool gone = Mathf.Abs(p.x) > 0.85f || p.z > 0.25f || p.z < -2.7f || p.y < 0.2f || p.y > 3.7f; b.Lost = gone ? b.Lost + Time.deltaTime : 0f; if (b.Lost > 1.6f) Back(i); b.Was = p; b.Pace = v;
            }
        }
        protected override void OnDisable() { for (int i = 0; i < Many; i++) if (balls[i] != null && balls[i].Hand >= 0) { Larpilla.Physics.Grabber.Taken[balls[i].Hand] = false; balls[i].Hand = -1; } base.OnDisable(); }
        /// <summary>For tests: how the balls lie.</summary>
        public Vector3 BallAt(int i) => Local(balls[i].Body.position); public Vector3 RingAt => Local(hoop.position); public HoopsRules Rules => rules;
    }
}
