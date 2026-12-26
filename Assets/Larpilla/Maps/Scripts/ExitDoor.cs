using Larpilla.Audio;
using Larpilla.GameModes;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>The way out of the Backrooms. Opens when enough fuses are back.</summary>
    public sealed class ExitDoor : MonoBehaviour
    {
        LarpText sign;
        void Start() { var b = gameObject.AddComponent<PressButton>(); b.size = new Vector3(0.9f, 0.5f, 0.06f); b.sound = "metal_bar"; b.repeatDelay = 1f; b.Pressed += () => { if (ModeView.Mode == GameModeId.Horror && ModeView.Progress >= ModeView.Goal) ModeView.CompletedObjective(-1); else Sfx.Play("denied", transform.position); }; sign = LarpText.Create(transform, "", new Vector3(0f, 0.75f, 0.03f), 0.09f, Palette.Alarm, Align.Centre, Face.Title); }
        void Update() { bool on = ModeView.Mode == GameModeId.Horror && ModeView.Phase == RoundPhase.Playing, open = on && ModeView.Progress >= ModeView.Goal; sign.Text = open ? "PUSH!" : on ? $"{ModeView.Progress}/{ModeView.Goal} FUSES" : "NO WAY OUT"; sign.Color = open ? Palette.Phosphor : Palette.Alarm; }
    }
}
