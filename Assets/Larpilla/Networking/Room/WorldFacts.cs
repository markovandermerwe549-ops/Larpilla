using System;
using System.Collections.Generic;
using Larpilla.GameModes;
using UnityEngine;

namespace Larpilla.Room
{
    /// <summary>
    /// What the rules need to know about every map, whether or not it is loaded: where the gates, fuses and loose toys
    /// are, how high the lava rises, where the thing in the Backrooms can walk. Written by the art pipeline.
    /// </summary>
    [Serializable]
    public sealed class WorldFacts
    {
        [Serializable] public sealed class PropSpot { public int id; public string kind; public Vector3 at; }
        [Serializable] public sealed class Map
        {
            public string name;
            public Vector3 min, max;
            /// <summary>Height the lava reaches in Floor Is Lava.</summary>
            public float lava;
            public Vector3[] spawns = Array.Empty<Vector3>(), checkpoints = Array.Empty<Vector3>(), fuses = Array.Empty<Vector3>(), patrol = Array.Empty<Vector3>(), exits = Array.Empty<Vector3>();
            public PropSpot[] props = Array.Empty<PropSpot>();
            public NavGrid nav;
            public bool Contains(Vector3 p) => p.x >= min.x && p.x <= max.x && p.y >= min.y - 2f && p.y <= max.y + 2f && p.z >= min.z && p.z <= max.z;
        }

        public Map[] maps = Array.Empty<Map>();

        static WorldFacts shipped;
        /// <summary>The facts that ship with the game.</summary>
        public static WorldFacts Shipped { get { if (shipped == null) { var t = Resources.Load<TextAsset>("WorldFacts"); if (t == null) Debug.LogError("WorldFacts.json is missing. Rebuild the maps."); shipped = Parse(t != null ? t.text : null); } return shipped; } }
        public static WorldFacts Parse(string json) => string.IsNullOrEmpty(json) ? new WorldFacts() : JsonUtility.FromJson<WorldFacts>(json);
        public Map Find(string name) { foreach (var m in maps) if (m.name == name) return m; return null; }
        /// <summary>The Den's box covers the first steps into its neighbours, so it only counts where no other map does.</summary>
        public Map At(Vector3 p) { Map hub = null; foreach (var m in maps) if (m.Contains(p)) { if (m.name == "Den") hub = m; else return m; } return hub; }
        public Map With(Func<Map, bool> test) { foreach (var m in maps) if (test(m)) return m; return null; }

        /// <summary>Whether a mode can be played here at all. Parkour needs a course; Horror needs fuses, a way out and something to run from.</summary>
        public bool Holds(GameModeId mode) => mode switch { GameModeId.Parkour => With(m => m.checkpoints.Length > 1) != null, GameModeId.Horror => With(m => m.fuses.Length > 0 && m.exits.Length > 0 && m.patrol.Length > 0) != null, _ => mode <= GameModeId.FreezeTag };

        public bool InLava(Vector3 head, Vector3 left, Vector3 right) { var m = At(head); return m != null && Mathf.Min(head.y - 0.5f, Mathf.Min(left.y, right.y)) < m.lava; }
        public bool NearCheckpoint(int index, Vector3 p) => Near(m => m.checkpoints, index, p, 2.6f);
        /// <summary>Objective -1 is the way out.</summary>
        public bool NearObjective(int index, Vector3 p) => index < 0 ? Near(m => m.exits, 0, p, 3.5f) : Near(m => m.fuses, index, p, 2.6f);
        bool Near(Func<Map, Vector3[]> list, int index, Vector3 p, float range) { foreach (var m in maps) { var l = list(m); if (index >= 0 && index < l.Length && (l[index] - p).magnitude <= range) return true; } return false; }
        public bool TryProp(int id, out PropSpot spot) { foreach (var m in maps) foreach (var p in m.props) if (p.id == id) { spot = p; return true; } spot = null; return false; }
    }

    /// <summary>Walkable floor as a grid. One row of characters per line of cells, '1' where something can stand.</summary>
    [Serializable]
    public sealed class NavGrid
    {
        public Vector3 origin;
        public float cell = 1f;
        public int width, height;
        public string open = "";

        [NonSerialized] int[] from; [NonSerialized] float[] cost; [NonSerialized] int[] seen; [NonSerialized] int stamp; [NonSerialized] List<(float f, int i)> heap;

        public bool Ready => width > 0 && open != null && open.Length >= width * height;
        public bool IsOpen(int x, int y) => x >= 0 && y >= 0 && x < width && y < height && open[y * width + x] == '1';
        public (int x, int y) Cell(Vector3 p) => (Mathf.FloorToInt((p.x - origin.x) / cell), Mathf.FloorToInt((p.z - origin.z) / cell));
        public Vector3 Centre(int x, int y) => new Vector3(origin.x + (x + 0.5f) * cell, origin.y, origin.z + (y + 0.5f) * cell);

        /// <summary>Nearest open cell, so a player on a table is still somewhere.</summary>
        public bool Snap(Vector3 p, out int x, out int y)
        {
            (x, y) = Cell(p);
            for (int r = 0; r <= 3; r++) for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) == r && IsOpen(x + dx, y + dy)) { x += dx; y += dy; return true; }
            return false;
        }

        public bool CanSee(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; d.y = 0f; int n = Mathf.CeilToInt(d.magnitude / (cell * 0.5f));
            for (int i = 1; i < n; i++) { var c = Cell(a + d * (i / (float)n)); if (!IsOpen(c.x, c.y)) return false; }
            return true;
        }

        /// <summary>A* over eight neighbours, without cutting corners. The path is filled from next step to goal.</summary>
        public bool FindPath(Vector3 a, Vector3 b, List<Vector3> path)
        {
            path.Clear();
            if (!Ready || !Snap(a, out int sx, out int sy) || !Snap(b, out int gx, out int gy)) return false;
            int n = width * height; if (from == null || from.Length != n) { from = new int[n]; cost = new float[n]; seen = new int[n]; heap = new List<(float, int)>(256); }
            stamp++; heap.Clear(); int start = sy * width + sx, goal = gy * width + gx; cost[start] = 0f; from[start] = -1; seen[start] = stamp; Push(0f, start);
            while (heap.Count > 0)
            {
                int i = Pop(); if (i == goal) break; int x = i % width, y = i / width;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx | dy) == 0 || !IsOpen(x + dx, y + dy) || (dx != 0 && dy != 0 && (!IsOpen(x + dx, y) || !IsOpen(x, y + dy)))) continue;
                    int j = (y + dy) * width + x + dx; float c = cost[i] + (dx != 0 && dy != 0 ? 1.4142f : 1f);
                    if (seen[j] == stamp && c >= cost[j]) continue;
                    seen[j] = stamp; cost[j] = c; from[j] = i; Push(c + Mathf.Sqrt((x + dx - gx) * (x + dx - gx) + (y + dy - gy) * (y + dy - gy)), j);
                }
            }
            if (seen[goal] != stamp) return false;
            for (int i = goal; i != start && i >= 0; i = from[i]) path.Add(Centre(i % width, i / width));
            path.Reverse(); return true;
        }
        void Push(float f, int i) { heap.Add((f, i)); int c = heap.Count - 1; while (c > 0) { int p = (c - 1) / 2; if (heap[p].f <= heap[c].f) break; (heap[p], heap[c]) = (heap[c], heap[p]); c = p; } }
        int Pop() { int top = heap[0].i, last = heap.Count - 1; heap[0] = heap[last]; heap.RemoveAt(last); int p = 0; while (true) { int l = p * 2 + 1, m = p; if (l < last && heap[l].f < heap[m].f) m = l; if (l + 1 < last && heap[l + 1].f < heap[m].f) m = l + 1; if (m == p) break; (heap[p], heap[m]) = (heap[m], heap[p]); p = m; } return top; }
    }
}
