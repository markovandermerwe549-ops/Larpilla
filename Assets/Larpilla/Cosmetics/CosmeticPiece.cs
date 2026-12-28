using System;
using Larpilla.Characters;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>One wearable, modelled around the standing ape. Says which bone each part hangs from and what moves.</summary>
    public sealed class CosmeticPiece : MonoBehaviour
    {
        [Serializable] public struct Part { public Transform root; public ApeBone bone; }
        /// <summary>Turns steadily, or sways back and forth when swing is not zero.</summary>
        [Serializable] public struct Motion { public Transform target; public Vector3 axis; public float speed, swing; }

        public Part[] parts = Array.Empty<Part>();
        [Tooltip("Garments that bend with the body. Bones are matched by name.")] public SkinnedMeshRenderer[] skins = Array.Empty<SkinnedMeshRenderer>();
        public Motion[] motions = Array.Empty<Motion>();
        public ParticleSystem[] particles = Array.Empty<ParticleSystem>();
        [Tooltip("Sits on or in front of the face, so its wearer must not see it from inside.")] public bool hideFromWearer;
        public Renderer[] renderers = Array.Empty<Renderer>();
        [Tooltip("How it is held up on a stand. What an ape carries points forwards, so there one would only see its tip.")] public Quaternion show = Quaternion.identity;
        /// <summary>Only a pair of legs has these. They are fur, not costume: lit and coloured with the body.</summary>
        public ApeLegs Legs => GetComponent<ApeLegs>();

        Quaternion[] rest;
        float phase;

        void Awake() { rest = new Quaternion[motions.Length]; for (int i = 0; i < motions.Length; i++) if (motions[i].target != null) rest[i] = motions[i].target.localRotation; phase = UnityEngine.Random.value * 10f; }

        void Update()
        {
            for (int i = 0; i < motions.Length; i++)
            {
                var m = motions[i]; if (m.target == null) continue;
                float a = m.swing != 0f ? Mathf.Sin((Time.time + phase) * m.speed) * m.swing : (Time.time + phase) * m.speed;
                m.target.localRotation = rest[i] * Quaternion.AngleAxis(a, m.axis);
            }
        }

        /// <summary>Dresses an ape: rigid parts go on bones, garments borrow its skeleton.</summary>
        public void PutOn(ApeAvatar ape)
        {
            foreach (var p in parts) if (p.root != null) ape.Attach(p.root, p.bone);
            foreach (var s in skins)
            {
                if (s == null) continue;
                var bones = s.bones;
                for (int i = 0; i < bones.Length; i++) if (bones[i] != null && Enum.TryParse(bones[i].name, out ApeBone b) && b < ApeBone.Count) bones[i] = ape.Bone(b);
                s.bones = bones; s.rootBone = ape.Bone(ApeBone.Hips);
            }
            if (TryGetComponent(out ApeLegs legs)) legs.Wear(ape);
        }

        /// <summary>Parts live on the skeleton now, so they have to be collected again.</summary>
        public void TakeOff()
        {
            foreach (var p in parts) if (p.root != null) Destroy(p.root.gameObject);
            Destroy(gameObject);
        }
    }
}
