using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Larpilla.Training
{
    /// <summary>The way somebody's head went during a run, ten times a second. Small enough to keep one for every course.</summary>
    public sealed class GhostTrack
    {
        public const float Rate = 10f; const uint Mark = 0x4C525031; readonly List<Vector3> way = new List<Vector3>(256); public int Count => way.Count; public int Millis;
        public void Clear() { way.Clear(); Millis = 0; }
        /// <summary>Call every frame while running.</summary>
        public void Note(Vector3 head, float elapsed) { while (way.Count <= elapsed * Rate && way.Count < 3000) way.Add(head); }
        public Vector3 At(float elapsed, out Vector3 ahead) { if (way.Count == 0) { ahead = Vector3.forward; return Vector3.zero; } float t = Mathf.Clamp(elapsed * Rate, 0f, way.Count - 1); int i = Mathf.Min((int)t, way.Count - 1), j = Mathf.Min(i + 1, way.Count - 1), k = Mathf.Min(i + 4, way.Count - 1); ahead = way[k] - way[i]; return Vector3.Lerp(way[i], way[j], t - i); }
        public GhostTrack Copy() { var g = new GhostTrack { Millis = Millis }; g.way.AddRange(way); return g; }

        public byte[] Pack() { using var m = new MemoryStream(); using var w = new BinaryWriter(m); w.Write(Mark); w.Write(Millis); w.Write((ushort)way.Count); foreach (var p in way) { w.Write(p.x); w.Write(p.y); w.Write(p.z); } return m.ToArray(); }
        /// <summary>Null if this is not a track, or not a whole one.</summary>
        public static GhostTrack Unpack(byte[] d)
        {
            if (d == null || d.Length < 10 || BitConverter.ToUInt32(d, 0) != Mark) return null; var g = new GhostTrack { Millis = BitConverter.ToInt32(d, 4) }; int n = BitConverter.ToUInt16(d, 8); if (d.Length != 10 + n * 12 || n == 0) return null; for (int i = 0; i < n; i++) { int o = 10 + i * 12; var p = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); if (!(p.sqrMagnitude < 1e7f)) return null; g.way.Add(p); } return g;
        }

        static string Place(string course) => Path.Combine(Application.persistentDataPath, "ghost_" + course + ".bin");
        public static GhostTrack Load(string course) { try { return File.Exists(Place(course)) ? Unpack(File.ReadAllBytes(Place(course))) : null; } catch (IOException) { return null; } }
        public void Save(string course) { try { File.WriteAllBytes(Place(course), Pack()); } catch (IOException e) { Debug.LogWarning("The ghost could not be kept: " + e.Message); } }
    }
}
