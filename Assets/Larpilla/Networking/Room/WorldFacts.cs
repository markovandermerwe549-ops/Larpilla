using System;
using UnityEngine;

namespace Larpilla.Room
{
    /// <summary>
    /// What the host needs to know about every map, whether or not it is loaded: how big it is, where players arrive and
    /// where the loose toys lie. Written by the art pipeline.
    /// </summary>
    [Serializable]
    public sealed class WorldFacts
    {
        [Serializable] public sealed class PropSpot { public int id; public string kind; public Vector3 at; }
        [Serializable] public sealed class Map
        {
            public string name;
            public Vector3 min, max;
            /// <summary>Which way somebody looks who arrives here.</summary>
            public float yaw = 180f;
            public Vector3[] spawns = Array.Empty<Vector3>();
            public PropSpot[] props = Array.Empty<PropSpot>();
            public Vector3 Centre => (min + max) * 0.5f;
            public bool Contains(Vector3 p) => p.x >= min.x && p.x <= max.x && p.y >= min.y - 2f && p.y <= max.y + 2f && p.z >= min.z && p.z <= max.z;
        }

        public Map[] maps = Array.Empty<Map>();

        static WorldFacts shipped;
        /// <summary>The facts that ship with the game.</summary>
        public static WorldFacts Shipped { get { if (shipped == null) { var t = Resources.Load<TextAsset>("WorldFacts"); if (t == null) Debug.LogError("WorldFacts.json is missing. Rebuild the maps."); shipped = Parse(t != null ? t.text : null); } return shipped; } }
        public static WorldFacts Parse(string json) => string.IsNullOrEmpty(json) ? new WorldFacts() : JsonUtility.FromJson<WorldFacts>(json);
        public Map Find(string name) { foreach (var m in maps) if (m.name == name) return m; return null; }
        public bool TryProp(int id, out PropSpot spot) { foreach (var m in maps) foreach (var p in m.props) if (p.id == id) { spot = p; return true; } spot = null; return false; }
    }
}
