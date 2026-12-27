using Larpilla.Audio;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>A switch on the mirror's frame that clips your legs on and off, so you see at once what it did.</summary>
    public sealed class LegsSwitch : MonoBehaviour
    {
        UiKit.Button button;

        void Start()
        {
            UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.012f), new Vector3(0.21f, 0.21f, 0.02f), Palette.Ink, 0.5f);
            LarpText.Create(transform, "LEGS", new Vector3(0f, 0.066f, 0.002f), 0.040f, Palette.Hazard, Align.Centre, Face.Title);
            button = UiKit.AddButton(transform, "", new Vector3(0f, -0.026f, 0f), new Vector2(0.16f, 0.105f), Palette.Teal, Press, 0.044f);
            Closet.Changed += Show; Show();
        }
        void OnDestroy() => Closet.Changed -= Show;

        void Press() { Closet.Toggle(CosmeticCatalog.Legs); Sfx.Play("cloth", transform.position, 0.9f, 1f, 6f); }
        void Show() { bool on = Closet.HasLegs; button.Set(on ? "ON" : "OFF", on ? Palette.Teal : Palette.Steel); }
    }
}
