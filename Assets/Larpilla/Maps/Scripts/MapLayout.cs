using System;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>One placed thing in a map, exactly as the art pipeline wrote it.</summary>
    [Serializable]
    public class MapMark
    {
        public string kind, map, item;
        public Vector3 position;
        /// <summary>Far end, for things that have one.</summary>
        public Vector3 target;
        public float yaw, width, height, radius, depth, length;
        public int index;
        public Quaternion Rotation => Quaternion.Euler(0f, yaw, 0f);
    }

    /// <summary>The JSON next to each map: where things go and what the air looks like. World space, metres.</summary>
    [Serializable]
    public class MapLayout
    {
        public string name, atlas, pulse;
        public Vector3 origin, boundsMin, boundsMax, sun;
        public Color fog, fogSun, skyTop, skyLow;
        public float fogDensity, skyStrength;
        public bool outdoors;
        public MapMark[] marks;
        public Bounds Bounds { get { var b = new Bounds(); b.SetMinMax(boundsMin, boundsMax); return b; } }
    }
}
