using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>Makes a crossed-card flame lick and turn, so it never reads as three flat pictures.</summary>
    public sealed class Flame : MonoBehaviour
    {
        Vector3 size; float seed;
        void Start() { size = transform.localScale; seed = Random.value * 50f; }
        void Update()
        {
            float t = Time.time * 3.1f + seed, tall = 0.82f + 0.36f * Mathf.PerlinNoise(t, 0.5f), wide = 0.90f + 0.22f * Mathf.PerlinNoise(0.5f, t * 1.3f);
            transform.localScale = new Vector3(size.x * wide, size.y * tall, size.z * wide); transform.localRotation = Quaternion.Euler(5f * Mathf.Sin(t * 0.7f), t * 11f, 5f * Mathf.Cos(t * 0.9f));
        }
    }
}
