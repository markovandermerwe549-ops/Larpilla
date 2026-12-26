using Larpilla.GameModes;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>A dead fuse box. Pull the big switch to bring it back, if the game asks for it.</summary>
    public sealed class FuseBox : MonoBehaviour
    {
        public int index; public Transform lever; public Renderer lamp; public AudioSource hum;
        static readonly int EmissionId = Shader.PropertyToID("_Emission"); MaterialPropertyBlock block; float pulled; bool lit;
        void Start()
        {
            block = new MaterialPropertyBlock(); var b = gameObject.AddComponent<PressButton>(); b.size = new Vector3(0.30f, 0.34f, 0.05f); b.sound = "fuse"; b.repeatDelay = 1f;
            b.Pressed += () => { if (ModeView.Mode == GameModeId.Horror) ModeView.CompletedObjective(index); };
        }
        void Update()
        {
            bool now = ModeView.Mode != GameModeId.Horror || (ModeView.Flags & 1u << index) != 0; pulled = Mathf.MoveTowards(pulled, now ? 1f : 0f, Time.deltaTime * 4f); if (lever != null) lever.localRotation = Quaternion.Euler(Mathf.Lerp(42f, -42f, pulled), 0f, 0f);
            if (lamp != null) { lamp.GetPropertyBlock(block); block.SetColor(EmissionId, now ? new Color(0.2f, 4f, 0.8f) : new Color(4f, 0.25f, 0.1f) * (Mathf.Sin(Time.time * 5f + index) > 0f ? 1f : 0.15f)); lamp.SetPropertyBlock(block); }
            if (now != lit) { lit = now; if (hum != null) { if (now) hum.Play(); else hum.Stop(); } }
        }
    }
}
