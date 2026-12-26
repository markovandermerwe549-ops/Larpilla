using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Things players may bring into the sandbox. In a room the host hands out ids; alone they appear at once.</summary>
    public static class SandboxToys
    {
        public static readonly string[] Kinds = { "BALL", "CRATE", "CUSHION", "RAMP", "BARREL", "DUCK" };
        static readonly Dictionary<ushort, GameObject> Out = new Dictionary<ushort, GameObject>();
        static ushort local = 40000;
        /// <summary>Set while in a room.</summary>
        public static Action<int, Vector3> Request;
        public static Action ClearRequest;

        public static void Ask(int kind, Vector3 at) { if (Request != null) Request(kind, at); else if (Out.Count < GameModes.SandboxMode.ObjectsPerRoom) Spawn(kind, local++, at, Quaternion.identity); }
        public static void AskClear() { if (ClearRequest != null) ClearRequest(); else Clear(); }

        public static void Spawn(int kind, ushort id, Vector3 at, Quaternion turn)
        {
            if (kind < 0 || kind >= Kinds.Length || Out.ContainsKey(id)) return;
            var prefab = Resources.Load<GameObject>("Toys/" + Kinds[kind]); if (prefab == null) return;
            var g = UnityEngine.Object.Instantiate(prefab, at, turn); g.GetComponent<Throwable>().SetId(id); Out[id] = g; Audio.Sfx.Play("pop", at, 0.8f);
        }
        public static void Remove(ushort id) { if (Out.TryGetValue(id, out var g)) { Out.Remove(id); if (g != null) UnityEngine.Object.Destroy(g); } }
        public static void Clear() { foreach (var g in Out.Values) if (g != null) UnityEngine.Object.Destroy(g); Out.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Out.Clear(); Request = null; ClearRequest = null; local = 40000; }
    }
}
