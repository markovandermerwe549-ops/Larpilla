using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>
    /// Baked light for things that move. A grid of six-sided probes per map, read on the CPU and handed to shaders as
    /// an ambient cube: an ape walking past the alarm lamp turns red on that side and no other.
    /// </summary>
    public sealed class LightVolume : MonoBehaviour
    {
        const float Range = 6f;
        [Tooltip("<Map>_LightVolume.bytes, written by the art pipeline.")] public TextAsset data;
        [Tooltip("Drives the animated light group. Optional.")] public LightPulse pulse;
        /// <summary>What is left of the daylight. White unless the map has nights.</summary>
        [NonSerialized] public Vector3 day = Vector3.one;

        static readonly List<LightVolume> Active = new List<LightVolume>();
        static readonly float[] Square = BuildSquare();
        byte[] cells;
        int nx, ny, nz;
        Vector3 origin, step;

        static float[] BuildSquare() { var t = new float[256]; for (int i = 0; i < 256; i++) { float v = i / 255f; t[i] = v * v * Range; } return t; }

        void Awake()
        {
            if (data == null) { enabled = false; return; }
            byte[] b = data.bytes;
            if (b.Length < 40 || b[0] != 'L' || b[1] != 'V') { Debug.LogError($"{name}: light volume data is not valid", this); enabled = false; return; }
            nx = BitConverter.ToInt32(b, 4); ny = BitConverter.ToInt32(b, 8); nz = BitConverter.ToInt32(b, 12);
            origin = new Vector3(BitConverter.ToSingle(b, 16), BitConverter.ToSingle(b, 20), BitConverter.ToSingle(b, 24));
            step = new Vector3(BitConverter.ToSingle(b, 28), BitConverter.ToSingle(b, 32), BitConverter.ToSingle(b, 36));
            cells = b;
        }
        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        bool Contains(Vector3 p)
        {
            Vector3 q = p - origin;
            return q.x > -step.x && q.y > -step.y * 2f && q.z > -step.z && q.x < step.x * nx && q.y < step.y * (ny + 1) && q.z < step.z * nz;
        }

        /// <summary>Light at a point as six colours: +x, -x, +y, -y, +z, -z. Falls back to a dim neutral outside every map.</summary>
        public static void Sample(Vector3 position, Vector4[] cube)
        {
            LightVolume best = null;
            for (int i = 0; i < Active.Count; i++) if (Active[i].cells != null && Active[i].Contains(position) && (best == null || Active[i].nx * Active[i].nz < best.nx * best.nz)) best = Active[i];
            if (best == null) { for (int f = 0; f < 6; f++) cube[f] = new Vector4(0.28f, 0.29f, 0.32f, 1f) * (f == 2 ? 1.4f : f == 3 ? 0.6f : 1f); return; }
            best.Read(position, cube);
        }

        void Read(Vector3 p, Vector4[] cube)
        {
            float gx = Mathf.Clamp((p.x - origin.x) / step.x, 0f, nx - 1.001f), gy = Mathf.Clamp((p.y - origin.y) / step.y, 0f, ny - 1.001f), gz = Mathf.Clamp((p.z - origin.z) / step.z, 0f, nz - 1.001f);
            int x = (int)gx, y = (int)gy, z = (int)gz;
            float fx = gx - x, fy = gy - y, fz = gz - z, b = pulse != null ? pulse.Value : 1f;
            for (int f = 0; f < 6; f++) cube[f] = Vector4.zero;
            for (int c = 0; c < 8; c++)
            {
                int cx = x + (c & 1), cy = y + (c >> 1 & 1), cz = z + (c >> 2);
                float w = ((c & 1) == 0 ? 1f - fx : fx) * ((c & 2) == 0 ? 1f - fy : fy) * ((c & 4) == 0 ? 1f - fz : fz);
                if (w < 0.001f) continue;
                int at = 40 + ((cx * ny + cy) * nz + cz) * 36; // six faces of (static rgb, animated rgb)
                for (int f = 0; f < 6; f++, at += 6)
                {
                    cube[f].x += w * (day.x * Square[cells[at]] + b * Square[cells[at + 3]]);
                    cube[f].y += w * (day.y * Square[cells[at + 1]] + b * Square[cells[at + 4]]);
                    cube[f].z += w * (day.z * Square[cells[at + 2]] + b * Square[cells[at + 5]]);
                }
            }
        }
    }
}
