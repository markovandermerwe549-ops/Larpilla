using System;
using System.Collections.Generic;
using Larpilla.Locomotion;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>
    /// Triangle-mesh collision with exact swept spheres, so locomotion can be tested without a physics engine.
    /// Follows PhysX conventions: faces are one-sided and geometry overlapped at the start of a sweep is ignored.
    /// </summary>
    public sealed class MeshWorld : ILocomotionWorld
    {
        struct Node { public Vector3 Min, Max; public int Left, Right, First, Count; }

        readonly List<Vector3> va = new List<Vector3>(), vb = new List<Vector3>(), vc = new List<Vector3>(), vn = new List<Vector3>();
        readonly List<SurfaceType> surf = new List<SurfaceType>();
        readonly List<int> body = new List<int>();
        int[] order;
        Node[] nodes;
        int nodeCount;
        [ThreadStatic] static int[] stack;

        /// <summary>Offsets of moving bodies (id 1..n). Their triangles are swept in body space.</summary>
        public readonly List<Vector3> BodyOffsets = new List<Vector3> { Vector3.zero };
        readonly List<MeshWorld> bodies = new List<MeshWorld> { null };

        public int TriangleCount => va.Count;
        public Vector3 Min => nodes[0].Min;
        public Vector3 Max => nodes[0].Max;

        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, SurfaceType s)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-14f) return;
            va.Add(a); vb.Add(b); vc.Add(c); vn.Add(n.normalized); surf.Add(s); body.Add(0);
            order = null;
        }

        void AddFacing(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, SurfaceType s)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) AddTriangle(a, c, b, s); else AddTriangle(a, b, c, s);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, SurfaceType s) { AddFacing(a, b, c, outward, s); AddFacing(a, c, d, outward, s); }

        /// <summary>A solid box, or a hollow room when inward is set.</summary>
        public void AddBox(Vector3 center, Vector3 size, SurfaceType s, bool inward = false)
        {
            Vector3 h = size * 0.5f;
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                    n[axis] = sign; u[(axis + 1) % 3] = h[(axis + 1) % 3]; v[(axis + 2) % 3] = h[(axis + 2) % 3];
                    Vector3 c = center + n * h[axis];
                    Quad(c - u - v, c + u - v, c + u + v, c - u + v, inward ? n * -1f : n, s);
                }
        }

        public void AddCylinder(Vector3 bottom, float radius, float height, SurfaceType s, int sides = 24)
        {
            Vector3 top = bottom + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius, q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * radius;
                Quad(bottom + p, bottom + q, top + q, top + p, p + q, s);
                AddFacing(top, top + p, top + q, Vector3.up, s);
            }
        }

        public int AddMovingBox(Vector3 center, Vector3 size, SurfaceType s)
        {
            var w = new MeshWorld();
            w.AddBox(Vector3.zero, size, s);
            bodies.Add(w); BodyOffsets.Add(center);
            return bodies.Count - 1;
        }

        // ---- queries -------------------------------------------------------------------------------------------

        public bool Sweep(Vector3 origin, float radius, Vector3 dir, float distance, out SweepHit hit)
        {
            hit = default;
            float best = distance;
            bool any = SweepStatic(origin, radius, dir, ref best, ref hit);
            for (int b = 1; b < bodies.Count; b++)
                if (bodies[b].SweepStatic(origin - BodyOffsets[b], radius, dir, ref best, ref hit)) { any = true; hit.BodyId = b; hit.Point += BodyOffsets[b]; }
            hit.Distance = best;
            return any;
        }

        bool SweepStatic(Vector3 o, float r, Vector3 d, ref float best, ref SweepHit hit)
        {
            if (va.Count == 0) return false;
            if (order == null) Build();
            stack ??= new int[128];
            int sp = 0, found = -1;
            stack[sp++] = 0;
            Vector3 point = default, normal = default;
            while (sp > 0)
            {
                ref Node n = ref nodes[stack[--sp]];
                if (!SlabHit(o, d, best, n.Min, n.Max, r)) continue;
                if (n.Count == 0) { stack[sp++] = n.Left; stack[sp++] = n.Right; continue; }
                for (int k = n.First; k < n.First + n.Count; k++)
                {
                    int t = order[k];
                    if (SweepTriangle(o, r, d, best, va[t], vb[t], vc[t], vn[t], out float at, out Vector3 q, out Vector3 m)) { best = at; found = t; point = q; normal = m; }
                }
            }
            if (found < 0) return false;
            hit = new SweepHit { Distance = best, Point = point, Normal = normal, Surface = surf[found], BodyId = 0 };
            return true;
        }

        public bool Depenetrate(ref Vector3 center, float radius)
        {
            bool moved = DepenetrateStatic(ref center, radius);
            for (int b = 1; b < bodies.Count; b++)
            {
                Vector3 local = center - BodyOffsets[b];
                if (bodies[b].DepenetrateStatic(ref local, radius)) { center = local + BodyOffsets[b]; moved = true; }
            }
            return moved;
        }

        bool DepenetrateStatic(ref Vector3 p, float r)
        {
            if (va.Count == 0) return false;
            if (order == null) Build();
            stack ??= new int[128];
            bool any = false;
            for (int pass = 0; pass < 4; pass++)
            {
                float worst = 1e-5f; Vector3 fix = Vector3.zero;
                int sp = 0; stack[sp++] = 0;
                while (sp > 0)
                {
                    ref Node n = ref nodes[stack[--sp]];
                    if (p.x + r < n.Min.x || p.x - r > n.Max.x || p.y + r < n.Min.y || p.y - r > n.Max.y || p.z + r < n.Min.z || p.z - r > n.Max.z) continue;
                    if (n.Count == 0) { stack[sp++] = n.Left; stack[sp++] = n.Right; continue; }
                    for (int k = n.First; k < n.First + n.Count; k++)
                    {
                        int t = order[k];
                        if (Vector3.Dot(p - va[t], vn[t]) < 0f) continue;
                        Vector3 q = p - Closest(p, va[t], vb[t], vc[t]);
                        float dist = q.magnitude, depth = r - dist;
                        if (depth > worst) { worst = depth; fix = (dist > 1e-6f ? q / dist : vn[t]) * depth; }
                    }
                }
                if (fix == Vector3.zero) break;
                p += fix; any = true;
            }
            return any;
        }

        /// <summary>True if the point is on the solid side of the nearest face.</summary>
        public float Clearance(Vector3 p)
        {
            if (order == null) Build();
            float best = float.MaxValue, sign = 1f;
            for (int t = 0; t < va.Count; t++)
            {
                Vector3 q = p - Closest(p, va[t], vb[t], vc[t]);
                float d = q.magnitude;
                if (d < best - 1e-5f) { best = d; sign = Vector3.Dot(p - va[t], vn[t]) < 0f ? -1f : 1f; }
                else if (d < best + 1e-5f && Vector3.Dot(p - va[t], vn[t]) >= 0f) sign = 1f;
            }
            return best * sign;
        }

        public bool TryGetBodyPoint(int id, Vector3 local, out Vector3 world) { world = local; if (id <= 0 || id >= bodies.Count) return false; world = local + BodyOffsets[id]; return true; }
        public Vector3 ToBodyLocal(int id, Vector3 world) => id > 0 && id < bodies.Count ? world - BodyOffsets[id] : world;

        // ---- geometry ------------------------------------------------------------------------------------------

        static bool SlabHit(Vector3 o, Vector3 d, float len, Vector3 mn, Vector3 mx, float r)
        {
            float t0 = 0f, t1 = len;
            for (int i = 0; i < 3; i++)
            {
                float lo = mn[i] - r - 1e-4f, hi = mx[i] + r + 1e-4f;
                if (Mathf.Abs(d[i]) < 1e-9f) { if (o[i] < lo || o[i] > hi) return false; continue; }
                float inv = 1f / d[i], a = (lo - o[i]) * inv, b = (hi - o[i]) * inv;
                if (a > b) { float s = a; a = b; b = s; }
                if (a > t0) t0 = a;
                if (b < t1) t1 = b;
                if (t0 > t1) return false;
            }
            return true;
        }

        static bool SweepTriangle(Vector3 o, float r, Vector3 d, float max, Vector3 a, Vector3 b, Vector3 c, Vector3 n, out float at, out Vector3 point, out Vector3 normal)
        {
            at = 0f; point = normal = default;
            float facing = Vector3.Dot(d, n);
            if (facing >= -1e-7f) return false;
            float h = Vector3.Dot(o - a, n);
            if (h < -r) return false;
            if (h < r && (o - Closest(o, a, b, c)).sqrMagnitude < (r - 1e-5f) * (r - 1e-5f)) return false;
            if (h >= r)
            {
                float t = (h - r) / -facing;
                if (t > max) return false;
                Vector3 q = o + d * t - n * r;
                if (Inside(q, a, b, c, n)) { at = t; point = q; normal = n; return true; }
            }
            bool any = false; at = max;
            any |= SweepEdge(o, r, d, a, b, ref at, ref point);
            any |= SweepEdge(o, r, d, b, c, ref at, ref point);
            any |= SweepEdge(o, r, d, c, a, ref at, ref point);
            if (any) normal = (o + d * at - point).normalized;
            return any;
        }

        static bool SweepEdge(Vector3 o, float r, Vector3 d, Vector3 e0, Vector3 e1, ref float best, ref Vector3 point)
        {
            Vector3 e = e1 - e0, m = o - e0;
            float ee = Vector3.Dot(e, e), md = Vector3.Dot(m, d), me = Vector3.Dot(m, e), de = Vector3.Dot(d, e), mm = Vector3.Dot(m, m);
            float A = ee - de * de, B = ee * md - me * de, C = ee * (mm - r * r) - me * me;
            bool any = false;
            if (A > 1e-9f)
            {
                float disc = B * B - A * C;
                if (disc >= 0f)
                {
                    float t = (-B - Mathf.Sqrt(disc)) / A, s = (me + t * de) / ee;
                    if (t >= 0f && t < best && s >= 0f && s <= 1f) { best = t; point = e0 + e * s; any = true; }
                }
            }
            any |= SweepPoint(m, r, d, e0, ref best, ref point);
            any |= SweepPoint(o - e1, r, d, e1, ref best, ref point);
            return any;
        }

        static bool SweepPoint(Vector3 m, float r, Vector3 d, Vector3 p, ref float best, ref Vector3 point)
        {
            float b = Vector3.Dot(m, d), c = Vector3.Dot(m, m) - r * r;
            if (b > 0f || c < 0f) return false;
            float disc = b * b - c;
            if (disc < 0f) return false;
            float t = -b - Mathf.Sqrt(disc);
            if (t < 0f || t >= best) return false;
            best = t; point = p; return true;
        }

        static bool Inside(Vector3 q, Vector3 a, Vector3 b, Vector3 c, Vector3 n) =>
            Vector3.Dot(Vector3.Cross(b - a, q - a), n) >= -1e-9f && Vector3.Dot(Vector3.Cross(c - b, q - b), n) >= -1e-9f && Vector3.Dot(Vector3.Cross(a - c, q - c), n) >= -1e-9f;

        static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)));
            float k = 1f / (va + vb + vc);
            return a + ab * (vb * k) + ac * (vc * k);
        }

        // ---- hierarchy -----------------------------------------------------------------------------------------

        public void Build()
        {
            int n = va.Count;
            order = new int[n];
            var mid = new Vector3[n];
            for (int i = 0; i < n; i++) { order[i] = i; mid[i] = (va[i] + vb[i] + vc[i]) / 3f; }
            nodes = new Node[Mathf.Max(1, 2 * n)];
            nodeCount = 1;
            Split(0, 0, n, mid);
        }

        void Split(int id, int first, int count, Vector3[] mid)
        {
            Vector3 mn = Vector3.one * 1e9f, mx = Vector3.one * -1e9f, cmn = mn, cmx = mx;
            for (int i = first; i < first + count; i++)
            {
                int t = order[i];
                mn = Vector3.Min(mn, Vector3.Min(va[t], Vector3.Min(vb[t], vc[t]))); mx = Vector3.Max(mx, Vector3.Max(va[t], Vector3.Max(vb[t], vc[t])));
                cmn = Vector3.Min(cmn, mid[t]); cmx = Vector3.Max(cmx, mid[t]);
            }
            nodes[id].Min = mn; nodes[id].Max = mx; nodes[id].First = first; nodes[id].Count = count;
            Vector3 e = cmx - cmn;
            int axis = e.x > e.y && e.x > e.z ? 0 : e.y > e.z ? 1 : 2;
            if (count <= 6 || e[axis] < 1e-6f) return;
            var keys = new float[count];
            for (int i = 0; i < count; i++) keys[i] = mid[order[first + i]][axis];
            var slice = new int[count];
            Array.Copy(order, first, slice, 0, count);
            Array.Sort(keys, slice);
            Array.Copy(slice, 0, order, first, count);
            int half = count / 2, l = nodeCount++, r = nodeCount++;
            nodes[id].Left = l; nodes[id].Right = r; nodes[id].Count = 0;
            Split(l, first, half, mid);
            Split(r, first + half, count - half, mid);
        }
    }
}
