using Larpilla.Audio;
using UnityEngine;

namespace Larpilla.Arena
{
    /// <summary>A cardboard ape on a hinge. Shoot it and it falls flat, then thinks better of it and stands up again.</summary>
    public sealed class PracticeTarget : MonoBehaviour
    {
        [Tooltip("Turns about its feet.")] public Transform board;
        float angle, speed, downUntil; bool down;
        public bool Up => !down;

        /// <summary>True when it was standing.</summary>
        public bool Knock(Vector3 way)
        {
            if (down) return false; down = true; downUntil = Time.time + 2.6f; speed = Vector3.Dot(way, transform.forward) > 0f ? -260f : 260f; // it falls away from the shot, whichever side that came from
            Sfx.Play("target_hit", transform.position + Vector3.up * 0.3f, 0.9f, 1f, 30f); return true;
        }

        void Update()
        {
            if (!down && angle == 0f) return; float dt = Time.deltaTime;
            if (down)
            {
                speed += Mathf.Sign(speed == 0f ? angle : speed) * 500f * dt; angle += speed * dt; if (Mathf.Abs(angle) >= 86f) { angle = Mathf.Sign(angle) * 86f; speed *= -0.25f; if (Mathf.Abs(speed) < 40f) speed = 0f; }
                if (Time.time > downUntil) { down = false; speed = 0f; Sfx.Play("cloth", transform.position, 0.5f); }
            }
            else angle = Mathf.MoveTowards(angle, 0f, 320f * dt);
            board.localRotation = Quaternion.Euler(-angle, 0f, 0f);
        }
    }
}
