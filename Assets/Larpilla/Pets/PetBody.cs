using System;
using Larpilla.Audio;
using Larpilla.Cosmetics;
using UnityEngine;

namespace Larpilla.Pets
{
    /// <summary>
    /// What a pet looks like and how it moves its body. It is told where the pet is and what it feels, and does the rest: legs in step with
    /// the ground, ears and tail that lag behind, eyes that blink and look at people, tricks. Nothing is recorded, everything is worked out.
    /// </summary>
    public sealed class PetBody : MonoBehaviour
    {
        public PetKind Kind { get; private set; } public int Coat { get; private set; } = -1; public Transform Head => head != null ? head : body; public Renderer Skin { get; private set; }
        Transform model, body, head, jaw, lids, tail, tail2; readonly Transform[] front = new Transform[2], back = new Transform[2], wing = new Transform[2], ear = new Transform[2], claw = new Transform[2];
        Vector3 bodyRest, headRest; float phase, squash, squashPace, blink, nextBlink = 1f, lookYaw, lookPitch, talk, nextWord = 3f, lag, lagPace, wasUp, clock, lean, roll; bool wasStanding = true; PetMood was; GameObject hat; ushort hatId; Mesh own; float grown;

        public void Dress(PetKind kind, int coat, Color fur)
        {
            if (Kind == kind && Coat == coat && model != null) { Tint(fur); return; } if (model != null) Destroy(model.gameObject); if (own != null) { Destroy(own); own = null; } Kind = kind; Coat = coat; hat = null; hatId = 0; grown = 0f;
            model = Instantiate(Resources.Load<GameObject>("Pets/pet_" + kind.Key + "_" + coat), transform).transform; model.name = "Model"; model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; Skin = model.GetComponentInChildren<SkinnedMeshRenderer>(); foreach (var t in model.GetComponentsInChildren<Transform>()) t.gameObject.layer = gameObject.layer;
            Transform F(string n) { foreach (var t in model.GetComponentsInChildren<Transform>()) if (t.name == n) return t; return null; } void Two(Transform[] a, string n) { a[0] = F(n + "_l"); a[1] = F(n + "_r"); }
            body = F("body"); head = F("head"); jaw = F("jaw"); lids = F("lids"); tail = F("tail"); tail2 = F("tail2"); Two(front, "front"); Two(back, "back"); Two(wing, "wing"); Two(ear, "ear"); Two(claw, "claw"); bodyRest = body.localPosition; headRest = head != null ? head.localPosition : Vector3.zero; Tint(fur); if (kind.Key == "bubble") { bubble = Instantiate(Resources.Load<GameObject>("Pets/bit_bubble"), model).transform; bubble.localPosition = new Vector3(0f, 0.130f, 0f); bubble.gameObject.layer = gameObject.layer; } else bubble = null;
        }
        /// <summary>MINI ME wears the colour of its owner, or the opposite of it.</summary>
        void Tint(Color fur)
        {
            if (Kind.Key != "mini" || Coat > 1) return; if (Coat == 1) { Color.RGBToHSV(fur, out float h, out float s, out float v); fur = Color.HSVToRGB((h + 0.5f) % 1f, s, Mathf.Lerp(1f, v, 0.6f)); } var skin = (SkinnedMeshRenderer)Skin; if (own == null) { source = skin.sharedMesh; own = Instantiate(source); own.hideFlags = HideFlags.DontSave; skin.sharedMesh = own; }
            Color l = fur.linear; var k = new Color(Mathf.Sqrt(l.r), Mathf.Sqrt(l.g), Mathf.Sqrt(l.b), 1f); var c = source.colors; for (int i = 0; i < c.Length; i++) if (c[i].r > 0.25f && c[i].b > c[i].r * 0.98f) { float a = c[i].a; c[i] *= k; c[i].a = a; } own.colors = c;
        }
        Mesh source; Transform bubble;

        static float Ease(float now, float want, float pace, float dt) => Mathf.Lerp(now, want, 1f - Mathf.Exp(-pace * dt)); static void Turn(Transform t, float x, float y, float z) { if (t != null) t.localRotation = Quaternion.Euler(x, y, z); }
        static float Wave(float t, float a, float b) => Mathf.Sin(Mathf.Clamp01((t - a) / (b - a)) * Mathf.PI);
        /// <summary>Opens its mouth and says something.</summary>
        public void Say(float loud = 1f) { talk = Mathf.Max(talk, 1f); if (Kind != null) Sfx.Play(Kind.Voice, Head.position, 0.45f * loud, 1f, 12f); }
        /// <summary>One of our hats, small enough for it.</summary>
        public void Wear(ushort id)
        {
            if (hatId == id && (id == 0 || hat != null)) return; hatId = id; if (hat != null) Destroy(hat); hat = null; if (id == 0 || head == null && body == null || !CosmeticCatalog.TryGet(id, out var def)) return; var piece = Resources.Load<CosmeticPiece>("Cosmetics/" + def.Key); if (piece == null) return; hat = PetHats.Make(piece, Head, Kind); foreach (var t in hat.GetComponentsInChildren<Transform>()) t.gameObject.layer = gameObject.layer;
        }

        public void Pose(float dt, Vector3 at, float yaw, Vector3 pace, bool standing, PetMood mood, float since, int trick, Vector3 lookAt)
        {
            if (model == null) return; clock += dt; grown = Mathf.MoveTowards(grown, 1f, dt * 4f); transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); var flat = new Vector3(pace.x, 0f, pace.z); float speed = flat.magnitude, go = Mathf.Clamp01(speed / 1.1f), run = Mathf.Clamp01((speed - 1.8f) / 2.2f); var gait = Kind.Gait;
            bool asleep = mood == PetMood.Sleep, happy = mood == PetMood.Happy, ride = mood == PetMood.Ride, held = mood == PetMood.Held, air = !standing && !ride && !held && mood != PetMood.Swim && gait != Gait.Hover; phase += speed * dt * (gait == Gait.Gallop ? 9f : gait == Gait.Scuttle ? 26f : Mathf.Lerp(24f, 13f, run));

            // squash and stretch, like a ball on a spring
            if (standing && !wasStanding) { squashPace -= Mathf.Clamp(-wasUp * 1.5f, 0.6f, 7f); if (gait != Gait.Hover) Sfx.Play("pet_hop", at, Mathf.Clamp01(-wasUp * 0.10f), 1f, 7f); } if (!standing && wasStanding && pace.y > 0.5f) squashPace += pace.y * 1.1f; wasStanding = standing; wasUp = pace.y; squashPace += (-squash * 260f - squashPace * 15f) * dt; squash = Mathf.Clamp(squash + squashPace * dt, -0.34f, 0.34f); float stretch = squash + (air ? Mathf.Clamp(Mathf.Abs(pace.y) * 0.035f, 0f, 0.12f) : 0f), breath = asleep ? 0.030f * Mathf.Sin(clock * 1.7f) : 0.010f * Mathf.Sin(clock * 2.9f);
            float sy = 1f + stretch * (Kind.Key == "slime" ? 1.6f : 1f) + breath, sx = 1f - stretch * 0.55f - breath * 0.4f; model.localScale = new Vector3(sx, sy, sx) * grown;

            // the trunk
            float bob = 0f, pitch = 0f, side = 0f, spin = 0f, tumble = 0f, lift = 0f; lag += lagPace * dt; lagPace += (-(lag - Mathf.Clamp(pace.y * 9f, -45f, 45f)) * 140f - lagPace * 13f) * dt; lag = Mathf.Clamp(lag, -60f, 60f); bool two = back[0] == null && gait == Gait.Walk;
            if (gait == Gait.Walk) { bob = Mathf.Abs(Mathf.Sin(phase)) * 0.012f * go; side = two ? Mathf.Sin(phase) * 9f * go : 0f; pitch = run * Mathf.Sin(phase + 0.7f) * 9f; } else if (gait == Gait.Gallop) { bob = Mathf.Max(0f, Mathf.Sin(phase)) * 0.05f * go; pitch = Mathf.Cos(phase) * 12f * go + 8f * go; } else if (gait == Gait.Scuttle) { bob = Mathf.Abs(Mathf.Sin(phase)) * 0.008f * go; side = Mathf.Sin(phase) * 3f * go; }
            else if (gait == Gait.Hover) { bob = Mathf.Sin(clock * 2.1f) * 0.022f; pitch = Mathf.Clamp(speed * 7f, 0f, 24f); side = Mathf.Sin(clock * 1.3f) * 4f; } if (air && gait != Gait.Hop) pitch -= Mathf.Clamp(pace.y * 6f, -22f, 22f); if (mood == PetMood.Swim) { bob = Mathf.Sin(clock * 3f) * 0.012f; pitch = -8f; }
            if (happy) { side += Mathf.Sin(clock * 16f) * 5f; bob += Mathf.Abs(Mathf.Sin(clock * 8f)) * 0.012f; } if (mood == PetMood.Sit && back[0] != null && gait == Gait.Walk) { pitch = -16f; bob -= 0.018f; } if (asleep) { bob -= 0.035f; pitch = 0f; side = 6f; } if (ride) { pitch = -58f; bob = 0f; side = Mathf.Sin(clock * 2.2f) * 3f; } if (held) { pitch = -20f; side = Mathf.Sin(clock * 5f) * 4f; }
            // whoever rolls over does it with legs and all
            float t = since; if (mood == PetMood.Trick) Perform(trick, t, ref spin, ref tumble, ref side, ref bob, ref lift, ref pitch); if (Kind.Key == "hedgehog" && speed > 2.4f && !ride) { roll += speed * dt * 480f; tumble = roll; } else roll = 0f; bool ball = Kind.Key == "hedgehog" && Mathf.Abs(tumble) > 1f;
            var over = tumble == 0f ? Quaternion.identity : Side(trick) ? Quaternion.Euler(0f, 0f, tumble) : Quaternion.Euler(tumble, 0f, 0f); Vector3 hub = Vector3.up * (bodyRest.y + 0.01f); model.localPosition = Vector3.up * (lift + (ride ? 0.02f : 0f)) + hub - over * hub; model.localRotation = Quaternion.Euler(0f, spin, 0f) * over; body.localPosition = bodyRest + Vector3.up * (bob / Mathf.Max(sy, 0.5f)); body.localRotation = Quaternion.Euler(pitch, 0f, side);

            if (bubble != null) { bubble.localPosition = new Vector3(0f, 0.130f + bob, 0f); var cam = Camera.main; if (cam != null) bubble.rotation = Quaternion.LookRotation(cam.transform.position - bubble.position) * Quaternion.Euler(0f, 0f, Mathf.Sin(clock * 0.9f) * 6f); }
            // legs
            Legs(go, run, air, ride, held, asleep, mood, two, trick, t, pace); for (int s = 0; s < 2; s++) { float q = s == 0 ? 1f : -1f; if (ball) foreach (var l in new[] { front[s], back[s] }) if (l != null) l.localScale = Vector3.zero; if (!ball && front[s] != null) front[s].localScale = Vector3.one; if (!ball && back[s] != null) back[s].localScale = Vector3.one; Turn(ear[s], -lag * 0.8f + (mood == PetMood.Startled ? -14f : asleep ? 18f : 0f), 0f, q * (Mathf.Max(0f, Mathf.Sin(clock * 1.7f + s * 2f) - 0.93f) * 200f + (held ? 14f : 0f))); }
            float wag = Kind.Key == "dog" ? happy || mood == PetMood.Look ? 38f : 20f : happy ? 24f : 12f, beat = Kind.Key == "dog" ? happy ? 24f : 13f : Kind.Key == "bubble" ? 7f + speed * 5f : happy ? 9f : 1.9f; Turn(tail, lag * 0.5f, asleep ? 60f : Mathf.Sin(clock * beat) * wag, 0f); Turn(tail2, lag * 0.5f, asleep ? 50f : Mathf.Sin(clock * beat - 0.9f) * wag * 1.2f, 0f);

            // the face
            if (mood != was) { was = mood; if (mood == PetMood.Happy || mood == PetMood.Startled || mood == PetMood.Trick) Word(); } nextWord -= dt * (mood == PetMood.Sit || mood == PetMood.Look || mood == PetMood.Wander ? 1f : 0.35f); if (nextWord < 0f && !asleep) { nextWord = 6f + 11f * Mathf.Abs(Mathf.Sin(clock * 7.7f)); Word(); }
            talk = Mathf.MoveTowards(talk, 0f, dt * 2.6f); if (head != null)
            {
                Vector3 to = transform.InverseTransformPoint(lookAt) - new Vector3(0f, Kind.Tall * 0.8f, 0f); float y = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -62f, 62f), x = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -38f, 26f); if (to.z < -0.2f && Mathf.Abs(to.x) < 0.3f || go > 0.6f && mood == PetMood.Follow) { y *= 0.25f; x *= 0.4f; } if (asleep) { y = 0f; x = 34f; } if (mood == PetMood.Eat) { y = 0f; x = 30f + Mathf.Sin(t * 15f) * 9f; talk = Mathf.Max(talk, 0.5f + 0.5f * Mathf.Sin(t * 18f)); } if (happy) x = -16f; if (ride) { x = Mathf.Clamp(x + 48f, 30f, 62f); y *= 0.6f; }
                lookYaw = Ease(lookYaw, y, 7f, dt); lookPitch = Ease(lookPitch, x, 7f, dt); float tilt = mood == PetMood.Look ? 13f * Mathf.Sin(t * 1.4f) : happy ? 10f * Mathf.Sin(clock * 5f) : 0f; head.localRotation = Quaternion.Euler(lookPitch - pitch * 0.7f, lookYaw + (Kind.Key == "robot" && mood == PetMood.Trick && trick == 2 ? 360f * Mathf.SmoothStep(0f, 1f, t / 1.6f) : 0f), tilt - side * 0.6f); head.localPosition = headRest + Vector3.up * (0.004f * Mathf.Sin(clock * 2.9f - 0.6f)); head.localScale = ball ? Vector3.zero : Vector3.one;
            }
            if (jaw != null) { if (Kind.Key == "frog") jaw.localScale = Vector3.one * (1f + 0.45f * talk); else jaw.localRotation = Quaternion.Euler(24f * talk, 0f, 0f); } nextBlink -= dt; if (nextBlink < 0f) { nextBlink = 1.4f + 3.6f * Mathf.Abs(Mathf.Sin(clock * 3.1f)); blink = 1f; } blink = Mathf.MoveTowards(blink, 0f, dt * 6f); float shut = asleep || happy ? 1f : mood == PetMood.Startled ? 0f : Mathf.Sin(blink * Mathf.PI); if (lids != null) lids.localScale = shut < 0.08f || ball ? Vector3.zero : new Vector3(1f, shut, 1f);
        }
        void Word() => Say(0.8f); bool Side(int trick) => Kind.Key == "dog" && trick == 2;

        void Legs(float go, float run, bool air, bool ride, bool held, bool asleep, PetMood mood, bool two, int trick, float t, Vector3 pace)
        {
            for (int s = 0; s < 2; s++)
            {
                float q = s == 0 ? 1f : -1f, f, b, w = 0f, wz = 0f, c = 0f; if (Kind.Gait == Gait.Hop) { float up = air ? Mathf.Clamp(pace.y * 16f, -30f, 58f) : 0f; f = air ? -up * 0.9f : 0f; b = air ? up : 0f; }
                else if (Kind.Gait == Gait.Gallop) { f = (Mathf.Sin(phase) * 46f) * go + (air ? -40f : 0f); b = 0f; } else if (Kind.Gait == Gait.Scuttle) { f = Mathf.Sin(phase + s * Mathf.PI) * 12f * go; b = -f; c = Mathf.Sin(clock * 2f + s) * 6f; } else if (Kind.Gait == Gait.Hover) { f = b = 0f; wz = Mathf.Sin(clock * 3f + s * 0.5f) * 16f; w = Mathf.Sin(clock * 2.3f + s) * 14f; }
                else { float apart = Mathf.Lerp(Mathf.PI, 0.5f, two ? 0f : run), a = Mathf.Lerp(30f, 44f, run) * go; f = Mathf.Sin(phase + s * apart) * a; b = Mathf.Sin(phase + (two ? 0f : Mathf.Lerp(Mathf.PI, 2.6f, run)) + s * apart) * a; if (air) { f = -34f; b = 36f; } w = 6f * Mathf.Sin(clock * 2f); }
                if (mood == PetMood.Swim) { f = Mathf.Sin(clock * 9f + s * Mathf.PI) * 34f; b = -f; } if (mood == PetMood.Sit && !two && Kind.Gait == Gait.Walk) { f = 16f; b = -52f; } if (asleep) { f = -62f; b = 58f; } if (ride) { f = -46f; b = -10f; } if (held) { f = 24f + Mathf.Sin(clock * 6f + s) * 9f; b = 20f - Mathf.Sin(clock * 6f + s) * 9f; }
                if (Kind.Key == "dragon") { float flap = air || mood == PetMood.Happy || mood == PetMood.Leap ? 1f : 0.16f; wz = Mathf.Sin(clock * (flap > 0.5f ? 22f : 2.4f)) * 46f * flap; } else if ((Kind.Key == "penguin" || Kind.Key == "duck") && (air || mood == PetMood.Happy)) wz = 30f + Mathf.Sin(clock * 30f) * 28f; else if (Kind.Key == "penguin" && go > 0.2f) wz = 26f;
                if (mood == PetMood.Trick && trick == 2) { if (Kind.Key == "cat" && s == 0) f = -112f + 14f * Mathf.Sin(t * 14f); if (Kind.Key == "mini") f = -74f + (Mathf.Sin(t * 20f + s * Mathf.PI) > 0f ? 22f : 0f); if (Kind.Key == "crab") c = -48f * Mathf.Abs(Mathf.Sin(t * 7f + s * 1.5f)); if (Kind.Key == "dragon") wz = 60f * Mathf.Sin(t * 9f); if (Kind.Key == "dog") { f = -30f; b = 30f; } if (Kind.Key == "penguin" || Kind.Key == "duck") wz = 40f + 34f * Mathf.Sin(t * 26f); if (Kind.Key == "robot") w = -70f * Wave(t, 0.1f, 1.8f); if (Kind.Key == "ghost") wz = 50f; } if (mood == PetMood.Trick && trick == 1) { w = -40f * Mathf.Max(0f, Mathf.Sin(t * 9f + s * Mathf.PI)); if (Kind.Key == "crab") c = -30f * Mathf.Max(0f, Mathf.Sin(t * 9f + s * Mathf.PI)); }
                Turn(front[s], f, 0f, 0f); Turn(back[s], b, 0f, 0f); Turn(wing[s], w, 0f, -q * wz); Turn(claw[s], c, 0f, 0f);
            }
        }

        /// <summary>0 is a jump with a turn, 1 a little dance, 2 what only this kind does. Each takes about two seconds.</summary>
        void Perform(int trick, float t, ref float spin, ref float tumble, ref float side, ref float bob, ref float lift, ref float pitch)
        {
            if (trick == 0) { lift = 0.16f * Wave(t, 0.25f, 0.85f) + 0.10f * Wave(t, 1.05f, 1.5f); spin = 360f * Mathf.SmoothStep(0f, 1f, (t - 0.2f) / 0.7f); return; } if (trick == 1) { side += Mathf.Sin(t * 9f) * 13f; bob += Mathf.Abs(Mathf.Sin(t * 9f)) * 0.02f; spin = Mathf.Sin(t * 4.5f) * 24f; return; }
            switch (Kind.Key)
            {
                case "dog": tumble = 360f * Mathf.SmoothStep(0f, 1f, (t - 0.2f) / 1.3f); lift = 0.05f * Wave(t, 0.2f, 1.5f); break; case "hedgehog": tumble = 720f * Mathf.SmoothStep(0f, 1f, (t - 0.1f) / 1.7f); break; case "cat": pitch = -16f; bob -= 0.014f; break; case "ghost": lift = 0.10f * Wave(t, 0f, 1.6f); model.localScale *= 1f + 0.5f * Wave(t, 0.2f, 1.2f); break;
                case "slime": model.localScale = Vector3.Scale(model.localScale, new Vector3(1f - 0.3f * Mathf.Sin(t * 8f) * Wave(t, 0f, 2f), 1f + 0.55f * Mathf.Sin(t * 8f) * Wave(t, 0f, 2f), 1f - 0.3f * Mathf.Sin(t * 8f) * Wave(t, 0f, 2f))); break; case "bubble": spin = 720f * Mathf.SmoothStep(0f, 1f, t / 2f); break; case "mini": pitch = -14f; break; case "frog": talk = Mathf.Max(talk, Mathf.Abs(Mathf.Sin(t * 5f))); break; case "mushroom": lift = 0.10f * Mathf.Abs(Mathf.Sin(t * 5f)) * Wave(t, 0f, 2f); break; case "dragon": pitch = -18f * Wave(t, 0.1f, 1.7f); talk = Mathf.Max(talk, Wave(t, 0.6f, 1.6f)); break; case "crab": bob += 0.02f * Mathf.Abs(Mathf.Sin(t * 7f)); break; default: lift = 0.06f * Mathf.Abs(Mathf.Sin(t * 8f)) * Wave(t, 0f, 2f); break;
            }
        }
        void OnDestroy() { if (own != null) Destroy(own); }
    }
}
