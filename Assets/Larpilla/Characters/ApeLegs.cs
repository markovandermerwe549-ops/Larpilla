using Larpilla.Maps;
using UnityEngine;

namespace Larpilla.Characters
{
    /// <summary>
    /// Legs that clip onto an ape. The ape model knows nothing about them: this follows its hips after every pose and
    /// borrows its fur colour and light, so the two look like one animal.
    /// </summary>
    public sealed class ApeLegs : MonoBehaviour, IFooting
    {
        [Tooltip("Thigh, Knee, Shin, Foot, Toes of the left leg, then of the right.")] public Transform[] bones;
        [Tooltip("The same legs in two levels of detail, finest first.")] public SkinnedMeshRenderer[] skins;

        public LegPoser Poser { get; } = new LegPoser();
        Quaternion[] bindRotation;
        ApeAvatar ape;
        float last;

        void Awake()
        {
            bindRotation = new Quaternion[bones.Length]; Quaternion back = Quaternion.Inverse(transform.rotation);
            for (int i = 0; i < bones.Length; i++) { Poser.Bind[i] = back * (bones[i].position - transform.position); bindRotation[i] = back * bones[i].rotation; }
            Poser.Prepare(); Detail(0);
        }

        public void Wear(ApeAvatar wearer) { ape = wearer; ape.Posed += Follow; ape.AddFur(skins); foreach (var s in skins) s.rootBone = ape.Bone(ApeBone.Hips); }
        void OnDestroy() { if (ape == null) return; ape.Posed -= Follow; ape.RemoveFur(skins); }

        void Detail(int level) { for (int i = 0; i < skins.Length; i++) skins[i].forceRenderingOff = i != Mathf.Min(level, skins.Length - 1); }

        void Follow(ApeAvatar a)
        {
            float dt = Time.time - last; last = Time.time; int hips = (int)ApeBone.Hips; var body = a.Poser;
            Poser.Solve(body.Position[hips], body.Turn[hips], body.Bind[hips], body.Turn[0], a.Pose.Velocity, this, dt);
            for (int i = 0; i < bones.Length; i++) bones[i].SetPositionAndRotation(Poser.Position[i], Poser.Turn[i] * bindRotation[i]);
            Detail(a.DetailLevel);
        }

        public bool Find(Vector3 from, Vector3 to, out Vector3 point, out Vector3 normal)
        {
            Vector3 way = to - from; bool found = UnityEngine.Physics.Raycast(from, way, out RaycastHit hit, way.magnitude, Layers.Solid, QueryTriggerInteraction.Ignore);
            point = hit.point; normal = hit.normal; return found;
        }
    }
}
