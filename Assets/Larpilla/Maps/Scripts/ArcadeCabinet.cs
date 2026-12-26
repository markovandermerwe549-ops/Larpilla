using Larpilla.Audio;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>Twelve old cabinets, one note each. Nobody remembers the games, but somebody always plays the tune.</summary>
    public sealed class ArcadeCabinet : MonoBehaviour
    {
        public int note; public Renderer screen; static readonly int EmissionId = Shader.PropertyToID("_Emission"); MaterialPropertyBlock block; float glow;
        void Start() { block = new MaterialPropertyBlock(); var b = gameObject.AddComponent<PressButton>(); b.size = new Vector3(0.62f, 0.34f, 0.03f); b.sound = ""; b.Pressed += () => { glow = 1f; Sfx.Play("arcade_note", transform.position, 0.9f, Mathf.Pow(2f, note / 12f), 24f); }; }
        void Update() { if (screen == null || glow <= 0f) return; glow = Mathf.MoveTowards(glow, 0f, Time.deltaTime * 2.5f); screen.GetPropertyBlock(block); block.SetColor(EmissionId, Color.HSVToRGB(note / 12f, 0.75f, 1f) * (glow * 5f)); screen.SetPropertyBlock(block); }
    }
}
