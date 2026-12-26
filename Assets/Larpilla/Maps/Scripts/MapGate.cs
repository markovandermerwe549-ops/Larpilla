using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>Shutter at the end of a tunnel. Starts loading as you approach and rolls up when there is something behind it.</summary>
    public sealed class MapGate : MonoBehaviour
    {
        public string map;
        public Transform shutter;
        public float height = 3f;
        public Renderer lamp;
        public AudioSource motor;
        [Tooltip("Metres from the shutter at which loading starts.")] public float approach = 14f;

        static readonly int EmissionId = Shader.PropertyToID("_Emission");
        MaterialPropertyBlock block;
        Vector3 closed;
        float open;
        bool near;

        void Start() { block = new MaterialPropertyBlock(); if (shutter != null) closed = shutter.localPosition; }

        void Update()
        {
            var streamer = MapStreamer.Instance; Camera eye = Camera.main;
            if (streamer == null || eye == null) return;
            bool isNear = (eye.transform.position - transform.position).sqrMagnitude < approach * approach;
            if (isNear) streamer.Request(map, true); else if (near) streamer.Release(map);
            near = isNear;

            bool ready = streamer.IsReady(map);
            float want = ready && isNear ? 1f : ready && open > 0f ? 1f : 0f;
            float before = open;
            open = Mathf.MoveTowards(open, want, Time.deltaTime / 1.4f);
            if (shutter != null && open != before) shutter.localPosition = closed + Vector3.up * (height * 0.97f * Mathf.SmoothStep(0f, 1f, open));
            if (motor != null) { bool moving = open != before; if (moving && !motor.isPlaying) motor.Play(); else if (!moving && motor.isPlaying) motor.Stop(); }
            if (lamp != null) { lamp.GetPropertyBlock(block); block.SetColor(EmissionId, ready ? new Color(0.2f, 3f, 0.7f) : new Color(3f, 1.4f * Mathf.PingPong(Time.time * 2f, 1f), 0.1f)); lamp.SetPropertyBlock(block); }
        }
    }
}
