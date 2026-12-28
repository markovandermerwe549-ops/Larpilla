using System;
using Larpilla.Maps;
using Larpilla.Protocol;
using UnityEngine;

namespace Larpilla.Characters
{
    /// <summary>
    /// The visible ape. Local and remote players use the same component and the same poser, so what you see in the
    /// mirror is exactly what others see.
    /// </summary>
    public sealed class ApeAvatar : MonoBehaviour
    {
        [Tooltip("Imported Larpilla_Ape instance.")] public Transform model;
        [Tooltip("The same ape in three levels of detail, finest first.")] public SkinnedMeshRenderer[] bodies;
        public SkinnedMeshRenderer eyes;
        [Tooltip("Lists the body, the eyes and any clip-on fur. Cosmetics light themselves.")] public ProbeLit probes;
        [Tooltip("This is the wearer's own body: hide the head from their eyes.")] public bool isLocal;

        /// <summary>Every ape there is to see right now: ourselves, friends, the coach, the ones in shop windows.</summary>
        public static readonly System.Collections.Generic.List<ApeAvatar> Everyone = new System.Collections.Generic.List<ApeAvatar>();
        public ApePoser Poser { get; } = new ApePoser();
        public RigSnapshot Pose { get; private set; }
        /// <summary>Anything the eyes should rest on. Cleared when it goes out of view.</summary>
        public Transform Interest;
        public event Action<ApeAvatar> Posed;

        static readonly int FurId = Shader.PropertyToID("_FurColor"), HideId = Shader.PropertyToID("_HideHead"), StateId = Shader.PropertyToID("_State"), AmountId = Shader.PropertyToID("_StateAmount"), NeckId = Shader.PropertyToID("_LarpNeck"), NeckRightId = Shader.PropertyToID("_LarpNeckRight"), NeckFrontId = Shader.PropertyToID("_LarpNeckFront");
        static readonly string[] Shapes = { "MouthOpen", "Smile", "Frown", "Oh", "Angry", "Surprised" };
        readonly Transform[] bones = new Transform[(int)ApeBone.Count];
        readonly Quaternion[] bindRotation = new Quaternion[(int)ApeBone.Count];
        readonly float[] weight = new float[6];
        int[][] shapeIndex;
        Vector3 lookPoint;
        float nextLook, nextBlink, blinkClock = 1f, mouth, stateAmount, groundTimer, ground = -999f;
        int state;
        bool built;

        public Transform Bone(ApeBone b) { Build(); return bones[(int)b]; }
        /// <summary>Hangs something modelled around the standing ape on one of its bones.</summary>
        public void Attach(Transform piece, ApeBone b)
        {
            Build(); Quaternion back = Quaternion.Inverse(bindRotation[(int)b]);
            piece.SetParent(bones[(int)b], false); piece.localRotation = back; piece.localPosition = back * -Poser.Bind[(int)b]; piece.localScale = Vector3.one;
        }

        void Awake() => Build(); void OnEnable() => Everyone.Add(this); void OnDisable() => Everyone.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => Everyone.Clear();

        void Build()
        {
            if (built || model == null) return;
            built = true;
            // Measure the bind pose with the model at the origin, whatever the scene has done to it.
            Transform parent = model.parent; Vector3 p = model.localPosition; Quaternion r = model.localRotation;
            model.SetParent(null, false); model.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var all = model.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < bones.Length; i++)
            {
                string name = ((ApeBone)i).ToString();
                bones[i] = Array.Find(all, t => t.name == name);
                if (bones[i] == null) { Debug.LogError($"The ape model has no bone called '{name}'.", this); enabled = false; return; }
                Poser.Bind[i] = bones[i].position; bindRotation[i] = bones[i].rotation;
            }
            model.SetParent(parent, false); model.localPosition = p; model.localRotation = r;
            Poser.Prepare();
            shapeIndex = new int[bodies.Length][];
            for (int b = 0; b < bodies.Length; b++)
            {
                shapeIndex[b] = new int[Shapes.Length];
                for (int s = 0; s < Shapes.Length; s++) shapeIndex[b][s] = FindShape(bodies[b].sharedMesh, Shapes[s]);
                bodies[b].updateWhenOffscreen = isLocal;
            }
            SetFur(PlayerProfile.Current.Fur);
            probes.Block.SetFloat(HideId, isLocal ? 1f : 0f);
            Push();
        }

        /// <summary>Importers may prefix blend shapes with the mesh name.</summary>
        static int FindShape(Mesh m, string name)
        {
            for (int i = 0; m != null && i < m.blendShapeCount; i++) { string n = m.GetBlendShapeName(i); if (n == name || n.EndsWith("." + name, StringComparison.Ordinal)) return i; }
            return -1;
        }

        public void SetFur(Color fur) { probes.Block.SetColor(FurId, fur); Push(); }

        /// <summary>0 none, 1 infected, 2 frozen, 3 downed.</summary>
        public void SetState(int value) { if (state == value) return; if (value != 0) { state = value; stateAmount = Mathf.Min(stateAmount, 0.2f); } else state = 0; }

        void Push() { foreach (var r in probes.renderers) if (r != null) r.SetPropertyBlock(probes.Block); }
        /// <summary>Clip-on parts made of the same fur: coloured and lit together with the body from now on.</summary>
        public void AddFur(Renderer[] more) { Build(); int n = probes.renderers.Length; var all = new Renderer[n + more.Length]; probes.renderers.CopyTo(all, 0); more.CopyTo(all, n); probes.renderers = all; Push(); }
        public void RemoveFur(Renderer[] worn) => probes.renderers = Array.FindAll(probes.renderers, r => Array.IndexOf(worn, r) < 0);

        /// <summary>Draws one moment. Called every frame with a live or interpolated snapshot.</summary>
        public void Show(in RigSnapshot s, float dt)
        {
            if (!built) return;
            Pose = s;
            groundTimer -= dt;
            if (groundTimer <= 0f)
            {
                groundTimer = 0.05f;
                ground = Ground(s.Head);
            }
            Poser.Solve(new ApeTargets
            {
                Head = s.Head, HeadRotation = s.HeadRotation, Left = s.Left, Right = s.Right, LeftRotation = s.LeftRotation, RightRotation = s.RightRotation, Velocity = s.Velocity,
                LeftIndex = s.LeftFingers.Index, LeftGrip = s.LeftFingers.Grip, LeftThumb = s.LeftFingers.Thumb, RightIndex = s.RightFingers.Index, RightGrip = s.RightFingers.Grip, RightThumb = s.RightFingers.Thumb,
                Ground = ground, LookAt = Look(s), Blink = Blink(dt)
            }, dt);
            // Parents come before children in ApeBone, so one pass is enough.
            for (int i = 0; i < bones.Length; i++) bones[i].SetPositionAndRotation(Poser.Position[i], Poser.Turn[i] * bindRotation[i]);
            if (isLocal)
            {   // the wearer's own eyes get a furry collar where their head would be
                Quaternion chest = Poser.Turn[(int)ApeBone.Chest]; Shader.SetGlobalVector(NeckId, Poser.Position[(int)ApeBone.Neck] + chest * new Vector3(0f, -0.012f, -0.01f)); Shader.SetGlobalVector(NeckRightId, chest * Vector3.right); Shader.SetGlobalVector(NeckFrontId, chest * Vector3.forward);
            }
            Detail(s.Head); Express(s, dt);
            Posed?.Invoke(this);
        }

        static readonly float[] Reach = { 7f, 18f };
        int detail = -1;
        /// <summary>0 up close, 2 far away.</summary>
        public int DetailLevel => Mathf.Max(0, detail);
        /// <summary>Picks a level of detail by distance. A LODGroup cannot: the bones move, not this object.</summary>
        void Detail(Vector3 at)
        {
            Camera eye = Camera.main; float d = isLocal || eye == null ? 0f : (eye.transform.position - at).magnitude; int want = Mathf.Max(0, detail);
            while (want < bodies.Length - 1 && want < Reach.Length && d > Reach[want] * 1.08f) want++; while (want > 0 && d < Reach[want - 1] * 0.92f) want--;
            if (want == detail) return; detail = want; for (int i = 0; i < bodies.Length; i++) bodies[i].forceRenderingOff = i != want; if (eyes != null) eyes.forceRenderingOff = want == 2;
        }

        static float Ground(Vector3 head) => UnityEngine.Physics.Raycast(head, Vector3.down, out RaycastHit hit, 1.1f, Layers.Solid, QueryTriggerInteraction.Ignore) ? hit.point.y : -999f;

        Vector3 Look(in RigSnapshot s)
        {
            Vector3 fwd = s.HeadRotation * Vector3.forward;
            if (Interest != null && Vector3.Dot((Interest.position - s.Head).normalized, fwd) > 0.75f) return Interest.position;
            if (Time.time > nextLook) { nextLook = Time.time + UnityEngine.Random.Range(0.6f, 2.8f); lookPoint = new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(-0.18f, 0.16f), 1f); }
            return s.Head + s.HeadRotation * lookPoint * 4f;
        }

        float Blink(float dt)
        {
            if (Time.time > nextBlink) { nextBlink = Time.time + UnityEngine.Random.Range(1.8f, 5.5f); blinkClock = 0f; }
            blinkClock += dt / 0.17f;
            float lid = blinkClock < 1f ? Mathf.Sin(blinkClock * Mathf.PI) : 0f;
            return state == 3 ? 1f : Mathf.Max(lid, state == 2 ? 0.15f : 0f);
        }

        /// <summary>Where the index finger ends, as it is drawn right now. People press things with the finger they see.</summary>
        public Vector3 IndexTip(bool left) { int b = (int)(left ? ApeBone.Index3_L : ApeBone.Index3_R); return Poser.Position[b] + Poser.Turn[b] * ((Poser.Bind[b] - Poser.Bind[b - 1]) * FingerEnd); }
        /// <summary>How far the end of the finger lies beyond its last joint, in steps from the joint before. Measured on the model: 4.8 centimetres.</summary>
        const float FingerEnd = 1.37f;

        /// <summary>The mouth was modelled half open. Twice that is as wide as a face can go, and that is how apes talk.</summary>
        const float Wide = 2f;
        void Express(in RigSnapshot s, float dt)
        {
            // Mouths snap open and fall shut slowly, which reads as speech even at low update rates.
            mouth = s.Voice > mouth ? Mathf.Lerp(mouth, s.Voice, 1f - Mathf.Exp(-dt * 30f)) : Mathf.Lerp(mouth, s.Voice, 1f - Mathf.Exp(-dt * 11f));
            float round = 0.5f + 0.5f * Mathf.Sin(Time.time * 9.7f + s.Head.x);
            float smile = s.Face == Expression.Happy ? 0.9f : s.Face == Expression.Neutral ? 0.18f : 0f;
            Set(0, mouth * Mathf.Lerp(Wide, 1.55f, round), dt); Set(1, smile, dt); Set(2, s.Face == Expression.Sad ? 1f : s.Face == Expression.Angry ? 0.6f : 0f, dt);
            Set(3, mouth * 0.55f * round, dt); Set(4, s.Face == Expression.Angry ? 1f : 0f, dt); Set(5, s.Face == Expression.Surprised ? 0.9f : mouth * 0.12f, dt);
            for (int b = 0; b < bodies.Length; b++) if (bodies[b] != null && bodies[b].isVisible) for (int k = 0; k < weight.Length; k++) if (shapeIndex[b][k] >= 0) bodies[b].SetBlendShapeWeight(shapeIndex[b][k], weight[k] * 100f);
            float want = state != 0 ? 1f : 0f;
            if (stateAmount != want) { stateAmount = Mathf.MoveTowards(stateAmount, want, dt * 2.5f); probes.Block.SetFloat(AmountId, stateAmount); if (state != 0) probes.Block.SetFloat(StateId, state); Push(); }
        }
        void Set(int i, float to, float dt) => weight[i] = Mathf.Lerp(weight[i], to, 1f - Mathf.Exp(-dt * (i == 0 || i == 3 ? 40f : 9f)));
    }
}
