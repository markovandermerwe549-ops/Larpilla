using System;
using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Something loose you can pick up and throw. Whoever touched it last simulates it; everyone else watches.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Throwable : MonoBehaviour
    {
        public ushort id;
        public string sound = "hit_rubber";
        [Tooltip("Solid to hands and bodies once it has been put down.")] public bool climbable;
        [Tooltip("Offset from the hand while held.")] public Vector3 hold = new Vector3(0f, -0.02f, 0.10f);

        static readonly Dictionary<ushort, Throwable> All = new Dictionary<ushort, Throwable>();
        public static Throwable Find(ushort id) => All.TryGetValue(id, out var t) ? t : null;
        public static IEnumerable<Throwable> Everything => All.Values;
        /// <summary>Raised on the machine that grabbed or let go.</summary>
        public static event Action<Throwable> Taken, Dropped;

        public Rigidbody Body { get; private set; }
        public bool HeldHere { get; private set; }
        public bool HeldLeft { get; private set; }
        /// <summary>Another machine is simulating this one.</summary>
        public bool Remote { get; private set; }
        Vector3 home, seenPosition, seenVelocity; Quaternion homeTurn, seenTurn = Quaternion.identity; float seenAt, quiet;

        Collider[] shape; bool firm;
        void Awake() { Body = GetComponent<Rigidbody>(); shape = GetComponentsInChildren<Collider>(); home = transform.position; homeTurn = transform.rotation; }

        /// <summary>A crate becomes something to stand on only when it is at rest and you are not inside it.</summary>
        void Settle()
        {
            float speed = Remote ? seenVelocity.magnitude : Body.linearVelocity.magnitude; bool want = !HeldHere && speed < (firm ? 2.5f : 0.6f);
            if (want && !firm && LocalPlayer.Instance is LocalPlayer p && p.Body != null) foreach (var c in shape) { var b = c.bounds; if (b.SqrDistance(p.Body.HeadPosition) < 0.05f || b.SqrDistance(p.Body.TorsoPosition) < 0.05f || b.SqrDistance(p.Body.Left.Position) < 0.01f || b.SqrDistance(p.Body.Right.Position) < 0.01f) { want = false; break; } }
            if (want == firm) return; firm = want; foreach (var c in shape) c.gameObject.layer = firm ? Layers.Block : Layers.Loose;
        }
        void OnEnable() { All[id] = this; }
        void OnDisable() { if (All.TryGetValue(id, out var t) && t == this) All.Remove(id); }
        public void SetId(ushort value) { OnDisable(); id = value; All[id] = this; }

        Func<(Vector3 at, Quaternion turn)> carrier;
        /// <summary>Held by something in the hand instead of the hand itself, such as a hook. Whoever holds it says when it <see cref="Ride"/>s along.</summary>
        public void Carry(bool left, Func<(Vector3 at, Quaternion turn)> by) { Take(left); carrier = by; Ride(); }
        public void Ride() { if (carrier == null) return; var (at, turn) = carrier(); transform.SetPositionAndRotation(at, turn); }

        public void Take(bool left) { carrier = null; HeldHere = true; HeldLeft = left; Remote = false; Body.isKinematic = true; quiet = 0f; Taken?.Invoke(this); }
        public void Drop(Vector3 velocity, Vector3 spin)
        {
            if (!HeldHere) return; carrier = null;
            HeldHere = false; Body.isKinematic = false; Body.linearVelocity = Vector3.ClampMagnitude(velocity, 22f); Body.angularVelocity = Vector3.ClampMagnitude(spin, 30f); Dropped?.Invoke(this);
        }
        /// <summary>The room says somebody else has it.</summary>
        public void LoseTo() { carrier = null; HeldHere = false; Remote = true; Body.isKinematic = true; }
        /// <summary>Nobody has it: let physics have it back.</summary>
        public void Free() { carrier = null; HeldHere = false; Remote = false; Body.isKinematic = false; }
        public void Show(Vector3 position, Quaternion turn, Vector3 velocity) { if (!Remote) { LoseTo(); transform.SetPositionAndRotation(position, turn); } seenPosition = position; seenTurn = turn; seenVelocity = velocity; seenAt = Time.time; }

        void Update()
        {
            if (climbable) Settle();
            if (HeldHere)
            {
                if (carrier != null) return;
                var p = LocalPlayer.Instance; if (p == null) { Drop(Vector3.zero, Vector3.zero); return; }
                Quaternion q = HeldLeft ? p.LeftHandRotation : p.RightHandRotation; Vector3 at = (HeldLeft ? p.Body.Left.Position : p.Body.Right.Position) + q * hold; transform.SetPositionAndRotation(at, q);
            }
            else if (Remote)
            {
                float age = Mathf.Min(Time.time - seenAt, 0.25f), k = 1f - Mathf.Exp(-Time.deltaTime * 18f); Vector3 want = seenPosition + seenVelocity * age; if ((want - transform.position).sqrMagnitude > 25f) transform.position = want;
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, want, k), Quaternion.Slerp(transform.rotation, seenTurn, k));
            }
            else if (transform.position.y < home.y - 25f || ((quiet += Body.IsSleeping() ? Time.deltaTime : -quiet) > 90f && (transform.position - home).sqrMagnitude > 4f)) { Body.linearVelocity = Body.angularVelocity = Vector3.zero; transform.SetPositionAndRotation(home, homeTurn); quiet = 0f; }
        }

        void OnCollisionEnter(Collision c) { float v = c.relativeVelocity.magnitude; if (v > 0.8f) Sfx.Play(sound, transform.position, Mathf.Clamp01(v / 9f), 0.9f + 0.2f * Mathf.Clamp01(v / 12f)); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { All.Clear(); Taken = null; Dropped = null; }
    }
}
