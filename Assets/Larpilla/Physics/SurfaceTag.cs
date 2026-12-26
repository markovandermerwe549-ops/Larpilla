using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Says what a collider is made of. One per collision object; the art pipeline names them.</summary>
    public sealed class SurfaceTag : MonoBehaviour
    {
        public SurfaceType type = SurfaceType.Default;
        [Tooltip("Tick for anything that moves, so a hand holding it is carried along.")] public bool moves;
    }
}
