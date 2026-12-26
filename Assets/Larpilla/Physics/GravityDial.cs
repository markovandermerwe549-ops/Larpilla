using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>The panel beside the chamber. Works alone and in private sandboxes; elsewhere it says why not.</summary>
    public sealed class GravityDial : MonoBehaviour
    {
        LarpText value, note; float next;
        void Start()
        {
            UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(0.52f, 0.40f, 0.03f), Palette.Ink, 0.5f); LarpText.Create(transform, "GRAVITY", new Vector3(0f, 0.145f, 0.002f), 0.042f, Palette.Bone, Align.Centre, Face.Title);
            value = LarpText.Create(transform, "", new Vector3(0f, 0.025f, 0.002f), 0.085f, Palette.Phosphor, Align.Centre, Face.Mono); note = LarpText.Create(transform, "", new Vector3(0f, -0.155f, 0.002f), 0.022f, Palette.Hazard, Align.Centre, Face.Body, 0.48f);
            UiKit.AddButton(transform, "-", new Vector3(-0.18f, 0.02f, 0f), new Vector2(0.10f, 0.13f), Palette.Steel, () => Turn(-1), 0.07f); UiKit.AddButton(transform, "+", new Vector3(0.18f, 0.02f, 0f), new Vector2(0.10f, 0.13f), Palette.Steel, () => Turn(1), 0.07f);
        }
        static void Turn(int by) { if (GravityZone.CanDial) GravityZone.Request(Mathf.Clamp(GravityZone.Tenths + by, 0, 15)); else Audio.Sfx.Play2D("denied", 0.5f); }
        void Update() { if (Time.time < next) return; next = Time.time + 0.2f; value.Text = (GravityZone.Tenths * 0.1f).ToString("0.0"); note.Text = GravityZone.CanDial ? "TIMES NORMAL, INSIDE THE BOX" : "PRIVATE SANDBOX ROOMS ONLY"; }
    }
}
