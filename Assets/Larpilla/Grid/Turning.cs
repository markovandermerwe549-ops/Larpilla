using UnityEngine;

namespace Larpilla.Arena
{
    /// <summary>Turns, slowly, for ever.</summary>
    public sealed class Turning : MonoBehaviour
    {
        [Tooltip("Degrees per second about each axis.")] public Vector3 speed = new Vector3(11f, 24f, 0f);
        void Update() => transform.Rotate(speed * Time.deltaTime, Space.Self);
    }
}
