using Larpilla.Arena;
using Larpilla.Characters;
using Larpilla.Maps;
using UnityEngine;

namespace Larpilla.Fishing
{

    /// <summary>
    /// A fishing rod in somebody's paw, yours or another player's. The rod bends, the reel turns, the line sags and the
    /// bobber dangles. It shows what it is told and decides nothing.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class RodView : MonoBehaviour
    {
        /// <summary>How far the rod points above where the controller points, and how the fist leans round it.</summary>
        public const float Raise = 36f, Fist = 64f; const float Dangle = 0.34f; const int Rings = 6, Sag = 15;
        static readonly Vector3 Palm = new Vector3(0f, -0.042f, -0.003f); static readonly int BendId = Shader.PropertyToID("_Bend");

        /// <summary>The hand's turn, seen from the rod.</summary>
        public static Quaternion HandTurn(bool left) => Quaternion.Euler(Fist, 0f, 0f) * Pistol.HandTurn(left);

        ApeAvatar ape; bool left; GearModel rod, reel, bob; int rodId = -1, reelId = -1, bobId = -1; LineRenderer line; readonly Vector3[] points = new Vector3[Rings + Sag]; readonly Vector4[] lamp = new Vector4[6]; float lampAt;
        Vector2 bend, swing; Vector3 tipWas, tipSpeed, dangle, dangleWas; bool fresh = true;

        // ---- what to show ------------------------------------------------------------------------------------------
        /// <summary>The bobber is out there, at this place. Otherwise it hangs from the tip.</summary>
        public bool LineOut; public Vector3 Float;
        /// <summary>0 slack, 1 about to break.</summary>
        public float Tension; /// <summary>How deep the line hangs between tip and bobber.</summary>
        public float Slack = 0.5f;
        /// <summary>Kilos on the hook while it dangles.</summary>
        public float Load; public float Crank; public bool ShowBobber = true;

        public Vector3 Tip { get; private set; } public Vector3 TipSpeed => tipSpeed; public Vector3 Bobber => bob != null ? bob.transform.position : Tip; public GearModel Reel => reel; public GearModel Rod => rod; public bool Left => left;
        /// <summary>Where a fish hangs.</summary>
        public Vector3 Hook => (LineOut ? Float : dangle) + Vector3.down * 0.11f;

        public void Equip(int rodKind, int reelKind, int bobKind)
        {
            int layer = gameObject.layer; if (rodId != rodKind) { rodId = rodKind; if (rod != null) Destroy(rod.gameObject); rod = GearModel.Make(Gear.Find(rodKind), transform, layer); reelId = -1; }
            if (reelId != reelKind) { reelId = reelKind; if (reel != null) Destroy(reel.gameObject); reel = GearModel.Make(Gear.Find(reelKind), transform, layer); Seat(); }
            if (bobId != bobKind) { bobId = bobKind; if (bob != null) Destroy(bob.gameObject); bob = GearModel.Make(Gear.Find(bobKind), transform, layer); }
            if (line == null) { var g = new GameObject("Line") { layer = layer }; g.transform.SetParent(transform, false); line = g.AddComponent<LineRenderer>(); line.sharedMaterial = Resources.Load<Material>("M_Line"); line.useWorldSpace = true; line.positionCount = points.Length; line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false; line.numCapVertices = 0; line.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; line.generateLightingData = false; }
            fresh = true;
        }
        /// <summary>The crank belongs on the side of the free hand.</summary>
        void Seat() { if (reel == null || rod == null) return; reel.transform.localPosition = rod.seat; reel.transform.localScale = new Vector3(left ? -1f : 1f, 1f, 1f); }

        /// <summary>Follows one of an ape's hands from now on.</summary>
        public void Hold(ApeAvatar by, bool leftHand) { if (ape != null) ape.Posed -= Sit; ape = by; left = leftHand; if (ape != null) ape.Posed += Sit; Seat(); fresh = true; }
        void OnDestroy() { if (ape != null) ape.Posed -= Sit; }

        void Sit(ApeAvatar a)
        {
            if (!isActiveAndEnabled) return; Quaternion hand = left ? a.Pose.LeftRotation : a.Pose.RightRotation; Vector3 wrist = a.Poser.Position[(int)(left ? ApeBone.Hand_L : ApeBone.Hand_R)];
            transform.SetPositionAndRotation(wrist - hand * a.Poser.WristOffset + hand * Palm, hand * Quaternion.Inverse(HandTurn(left))); Follow(Time.deltaTime);
        }

        /// <summary>A place on the bent rod: the same sum the shader does.</summary>
        Vector3 OnRod(float z, float below) { float L = rod.length, t = Mathf.Clamp01((z - 0.1f) / (L - 0.1f)); return new Vector3(bend.x * t * t, bend.y * t * t - below, z - bend.sqrMagnitude * t * t * t * 0.6f / L); }

        void Follow(float dt)
        {
            if (rod == null) return; dt = Mathf.Clamp(dt, 0.001f, 0.05f); Vector3 straight = transform.TransformPoint(new Vector3(0f, 0f, rod.length));
            if (fresh || (straight - tipWas).sqrMagnitude > 9f) { fresh = false; tipWas = straight; tipSpeed = Vector3.zero; bend = swing = Vector2.zero; dangle = dangleWas = straight + Vector3.down * Dangle; }
            Vector3 now = (straight - tipWas) / dt, push = (now - tipSpeed) / dt; tipSpeed = Vector3.Lerp(tipSpeed, now, 1f - Mathf.Exp(-dt * 45f)); tipWas = straight;
            Vector3 pull = LineOut ? (Float - straight).normalized * Mathf.Lerp(0.02f, 0.66f, Tension * Tension * 0.5f + Tension * 0.5f) : Vector3.down * (0.012f + Mathf.Min(0.5f, Mathf.Sqrt(Mathf.Max(0f, Load)) * 0.10f)); pull += Vector3.ClampMagnitude(-push * 0.0026f, 0.42f);
            Vector3 l = transform.InverseTransformDirection(pull); var want = Vector2.ClampMagnitude(new Vector2(l.x, l.y), rod.length * 0.46f); swing += ((want - bend) * 460f - swing * 20f) * dt; bend = Vector2.ClampMagnitude(bend + swing * dt, rod.length * 0.5f);
            Tip = transform.TransformPoint(OnRod(rod.length, 0f)); rod.lit.Block.SetVector(BendId, new Vector4(bend.x, bend.y, rod.length, 0f)); foreach (var r in rod.lit.renderers) r.SetPropertyBlock(rod.lit.Block);

            // the bobber on its short line, like any weight on a string
            Vector3 v = (dangle - dangleWas) * Mathf.Exp(-dt * 1.6f); dangleWas = dangle; dangle += Vector3.ClampMagnitude(v, 0.6f) + Vector3.down * (9.81f * dt * dt); Vector3 off = dangle - Tip; if (off.sqrMagnitude > Dangle * Dangle) dangle = Tip + off.normalized * Dangle; if (LineOut) dangle = dangleWas = Tip + Vector3.down * Dangle;
            if (bob != null) { bool on = ShowBobber; if (bob.gameObject.activeSelf != on) bob.gameObject.SetActive(on); if (on) bob.transform.SetPositionAndRotation(LineOut ? Float : dangle, LineOut ? Quaternion.Euler(Mathf.Sin(Time.time * 1.9f + Float.x) * 7f, Float.z * 40f, Mathf.Sin(Time.time * 1.4f) * 7f) : Quaternion.FromToRotation(Vector3.up, (Tip - dangle).normalized)); }
            if (reel != null && reel.crank != null) { reel.crank.localRotation = Quaternion.Euler(-Crank, 0f, 0f); if (reel.spool != null) reel.spool.localRotation = Quaternion.Euler(0f, 0f, Crank * 2.4f); }
            Draw();
        }

        void Draw()
        {
            for (int i = 0; i < Rings; i++) { float k = i / (Rings - 1f), z = Mathf.Lerp(0.16f, rod.length, k); points[i] = transform.TransformPoint(OnRod(z, Mathf.Lerp(0.026f, 0.004f, k))); }
            Vector3 a = points[Rings - 1], b = (LineOut ? Float : dangle) + Vector3.up * 0.07f; float d = (b - a).magnitude, deep = LineOut ? Mathf.Min(d * 0.32f, d * d * 0.05f) * Slack : 0f, floor = LineOut ? Mathf.Min(a.y, b.y) - 0.02f : -9999f;
            for (int i = 0; i < Sag; i++) { float t = (i + 1f) / Sag; Vector3 p = Vector3.Lerp(a, b, t); p.y = Mathf.Max(p.y - deep * 4f * t * (1f - t), Mathf.Min(p.y, floor)); points[Rings + i] = p; }
            line.SetPositions(points); var eye = Camera.main; if (eye == null) return; Vector3 e = eye.transform.position; // as thin as it can be without breaking up into dots
            line.startWidth = Mathf.Clamp((a - e).magnitude * 0.0011f, 0.0011f, 0.02f); line.endWidth = Mathf.Clamp((b - e).magnitude * 0.0011f, 0.0011f, 0.03f);
            if (Time.time < lampAt) return; lampAt = Time.time + 0.4f; LightVolume.Sample(a, lamp); Vector4 c = (lamp[2] + lamp[4] + lamp[5]) / 3f; float lum = Mathf.Clamp(Mathf.Max(c.x, Mathf.Max(c.y, c.z)) * 0.8f, 0.10f, 0.95f); var col = new Color(lum, lum, lum, 0.8f); line.startColor = line.endColor = col;
        }
    }
}
