using Larpilla.Economy;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Pets
{
    /// <summary>A few pets that wait in the shop for somebody to take them along. They wander about, do tricks, and like to be stroked.</summary>
    public sealed class PetPen : MonoBehaviour
    {
        public string[] who = { "cat", "dog", "duck" }; public float radius = 0.8f; sealed class One { public PetBrain Brain; public PetBody Body; public Vector3 Home; public float Turn; public readonly StrokeSense Sense = new StrokeSense(); } One[] pets = System.Array.Empty<One>(); bool awake; public int Awake => awake ? pets.Length : 0;
        void Wake(bool on)
        {
            if (awake == on) return; awake = on; if (!on) { foreach (var p in pets) Destroy(p.Body.gameObject); pets = System.Array.Empty<One>(); return; } pets = new One[who.Length]; for (int i = 0; i < who.Length; i++)
            {
                var kind = System.Array.Find(PetKinds.All, k => k.Key == who[i]); var g = new GameObject("Pet " + kind.Name); g.transform.SetParent(transform, false); var p = pets[i] = new One { Brain = new PetBrain(kind, LocalPlayer.Instance.World, i * 7 + 3), Body = g.AddComponent<PetBody>(), Turn = i * 360f / who.Length, Home = transform.position + Quaternion.Euler(0f, i * 360f / who.Length, 0f) * Vector3.forward * radius * 0.5f }; p.Body.Dress(kind, 0, Color.white); p.Brain.Jump(Host(p));
            }
        }
        static PetOwner Host(One p) => new PetOwner { Head = p.Home + Vector3.up * 0.5f, Pace = Vector3.zero, Yaw = p.Turn, Back = p.Home + Vector3.up * 0.4f };
        void LateUpdate()
        {
            var me = LocalPlayer.Instance; if (me == null || me.Body == null) return; float far = (me.Body.HeadPosition - transform.position).magnitude; Wake(far < (awake ? 15f : 13f)); if (!awake) return; float dt = Mathf.Min(Time.deltaTime, 0.05f);
            foreach (var p in pets) { p.Turn += dt * 5f; p.Brain.Step(dt, Host(p)); p.Body.Pose(dt, p.Brain.At, p.Brain.Yaw, p.Brain.Pace, p.Brain.Standing, p.Brain.Mood, p.Brain.Since, p.Brain.Trick, me.eyes.transform.position); if (far < 4f && p.Sense.Feel(me, p.Body, p.Brain.At)) { p.Brain.Stroke(); Savings.Career.Count(Stat.PetsStroked); } }
        }
        void OnDisable() => Wake(false);
    }
}
