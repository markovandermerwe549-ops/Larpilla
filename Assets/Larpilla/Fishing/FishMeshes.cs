using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>All fish models, packed into one file by the art pipeline and unpacked one at a time, the first time each is needed.</summary>
    public static class FishMeshes
    {
        static byte[] data; static readonly Dictionary<int, (int near, int far)> where = new Dictionary<int, (int, int)>(); static readonly Dictionary<int, Mesh> made = new Dictionary<int, Mesh>(); static Material skin;
        const int PerVertex = 12 + 4 + 4 + 4;

        public static Material Skin => skin != null ? skin : skin = Resources.Load<Material>("M_Fish");
        public static int Count { get { Open(); return where.Count; } }

        static int Skip(int at) => at + 4 + BitConverter.ToUInt16(data, at) * PerVertex + BitConverter.ToUInt16(data, at + 2) * 6;
        static void Open()
        {
            if (data != null) return; var file = Resources.Load<TextAsset>("FishMeshes"); if (file == null) { data = Array.Empty<byte>(); Debug.LogError("FishMeshes.bytes is missing."); return; }
            data = file.bytes; Resources.UnloadAsset(file); int at = 0; while (at + 6 < data.Length) { int id = BitConverter.ToUInt16(data, at), near = at + 2, far = Skip(near); where[id] = (near, far); at = Skip(far); }
        }

        public static Mesh Get(int species, bool near = true)
        {
            int key = species * 2 + (near ? 1 : 0); if (made.TryGetValue(key, out var m) && m != null) return m; Open(); if (!where.TryGetValue(species, out var w)) return null;
            int at = near ? w.near : w.far, n = BitConverter.ToUInt16(data, at), t = BitConverter.ToUInt16(data, at + 2); at += 4; var p = new Vector3[n]; var normal = new Vector3[n]; var uv = new Vector2[n]; var c = new Color32[n]; var f = new int[t * 3];
            for (int i = 0; i < n; i++, at += 12) p[i] = new Vector3(BitConverter.ToSingle(data, at), BitConverter.ToSingle(data, at + 4), BitConverter.ToSingle(data, at + 8));
            for (int i = 0; i < n; i++, at += 4) normal[i] = new Vector3((sbyte)data[at], (sbyte)data[at + 1], (sbyte)data[at + 2]).normalized;
            for (int i = 0; i < n; i++, at += 4) uv[i] = new Vector2(BitConverter.ToUInt16(data, at) / 65535f, BitConverter.ToUInt16(data, at + 2) / 65535f);
            for (int i = 0; i < n; i++, at += 4) c[i] = new Color32(data[at], data[at + 1], data[at + 2], data[at + 3]);
            for (int i = 0; i < f.Length; i++, at += 2) f[i] = BitConverter.ToUInt16(data, at);
            m = new Mesh { name = "Fish " + species, hideFlags = HideFlags.DontSave }; m.SetVertices(p); m.SetNormals(normal); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(f, 0); m.RecalculateBounds(); var b = m.bounds; b.Expand(0.35f); m.bounds = b; m.UploadMeshData(true); return made[key] = m;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { data = null; where.Clear(); made.Clear(); skin = null; }
    }
}
