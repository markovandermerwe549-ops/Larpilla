using Larpilla.GameModes;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>A wall panel that hands out sandbox toys. In a room the host decides; the note says why when it will not.</summary>
    public sealed class ToyDispenser : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.3f, 0.8f);
        LarpText note; float next;

        void Start()
        {
            UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(size.x, size.y, 0.03f), Palette.Ink, 0.5f); LarpText.Create(transform, "TOY BOX", new Vector3(0f, size.y * 0.38f, 0.002f), size.y * 0.10f, Palette.Hazard, Align.Centre, Face.Title);
            float w = size.x * 0.30f, h = size.y * 0.19f;
            for (int i = 0; i < SandboxToys.Kinds.Length; i++) { int k = i; UiKit.AddButton(transform, SandboxToys.Kinds[i], new Vector3((i % 3 - 1) * size.x * 0.315f, size.y * (0.16f - i / 3 * 0.215f), 0f), new Vector2(w, h), Palette.Teal, () => Give(k), h * 0.32f); }
            UiKit.AddButton(transform, "CLEAR AWAY", new Vector3(0f, -size.y * 0.27f, 0f), new Vector2(w * 1.5f, h * 0.9f), Palette.Steel, () => { if (Open) SandboxToys.AskClear(); }, h * 0.30f); note = LarpText.Create(transform, "", new Vector3(0f, -size.y * 0.42f, 0.002f), size.y * 0.050f, Palette.Bone, Align.Centre);
        }
        static bool Open => !Services.Session.InRoom || ModeView.Mode == GameModeId.Sandbox;
        void Give(int kind) { if (Open) SandboxToys.Ask(kind, transform.position + transform.forward * 0.75f + Vector3.up * 0.25f); else Audio.Sfx.Play("denied", transform.position, 0.6f); }
        void Update() { if (Time.time < next) return; next = Time.time + 0.4f; note.Text = Open ? "TAKE AS MANY AS YOU LIKE" : "VOTE FOR SANDBOX TO USE THIS HERE"; }
    }
}
