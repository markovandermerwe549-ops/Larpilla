using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Training
{
    /// <summary>The sign beside an exercise: what it is called, how it goes, and whether you can do it already.</summary>
    public sealed class DrillSign : MonoBehaviour
    {
        /// <summary>In the order of the bells.</summary>
        static readonly string[] How =
        {
            "HANDS ON THE GROUND AND PUSH IT BACK.\nLEFT, RIGHT, LEFT, RIGHT.",
            "BOTH HANDS DOWN, THEN PUSH HARD.\nFAST HANDS JUMP HIGH.",
            "HUG THE POST WITH BOTH HANDS AND PULL\nDOWN. LET GO, GRAB HIGHER, PULL AGAIN.",
            "HANDS ON TOP OF THE BARS. HOLD WITH ONE,\nREACH OVER THE NEXT WITH THE OTHER.",
            "JUMP AT A WALL, CATCH IT HIGH, SHOVE\nDOWN AND AWAY. THEN THE OTHER WALL.",
            "JUMP ALONG THE WALL. PUT A HAND ON IT\nAND THROW IT BACK AND DOWN.",
            "LET GO OF EVERYTHING.\nTHE ICE DOES THE REST.",
            "THE HARDER YOU COME DOWN, THE HIGHER\nYOU GO UP. BOUNCE THREE TIMES."
        };
        public string move = ""; public int index; public Vector2 size = new Vector2(1.04f, 0.74f); LarpText state; MeshRenderer strip; int known = -1; float next;
        void Start()
        {
            float w = size.x, h = size.y; UiKit.AddSlab(transform, new Vector3(0f, 0f, 0.010f), new Vector3(w, h, 0.02f), Palette.Ink, 0.5f); LarpText.Create(transform, move, new Vector3(0f, h * 0.5f - 0.125f, 0.022f), 0.135f, Palette.Hazard, Align.Centre, Face.Title, w * 0.92f);
            LarpText.Create(transform, index >= 0 && index < How.Length ? How[index] : "", new Vector3(0f, 0.015f, 0.022f), 0.044f, Palette.Bone, Align.Centre, Face.Body, w * 0.94f); strip = UiKit.AddSlab(transform, new Vector3(0f, -h * 0.5f + 0.095f, 0.018f), new Vector3(w * 0.88f, 0.125f, 0.018f), Palette.Steel, 0.5f); state = LarpText.Create(transform, "", new Vector3(0f, -h * 0.5f + 0.095f, 0.030f), 0.055f, Palette.Bone, Align.Centre, Face.Body);
        }
        void Update()
        {
            if (Time.time < next || state == null) return; next = Time.time + 0.4f; int now = Savings.Career.Knows(index) ? 1 : 0; if (now == known) return; known = now; state.Text = now == 1 ? "YOU CAN DO THIS" : "RING THE BELL"; UiKit.Paint(strip, now == 1 ? Palette.Teal : Palette.Steel, now == 1 ? 0.9f : 0.5f);
        }
    }
}
