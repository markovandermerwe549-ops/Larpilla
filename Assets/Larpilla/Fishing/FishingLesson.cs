using System.Collections.Generic;
using Larpilla.Maps;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>Six lines that are all you need to know.</summary>
    public sealed class FishingLesson : MonoBehaviour
    {
        static readonly string[] Lines = { "REACH BEHIND YOUR HEAD AND SQUEEZE: YOUR ROD", "HOLD THE TRIGGER, SWING, LET GO", "WHEN IT BITES: PULL!", "TURN THE CRANK WITH YOUR OTHER HAND", "STOP TURNING WHEN THE BAR GETS RED", "SELL YOUR FISH AT THE MARKET" };
        void Start()
        {
            UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.02f), new Vector3(1.9f, 1.02f, 0.03f), Palette.Ink, 0.45f); foreach (float x in new[] { -0.75f, 0.75f }) UiKit.AddSlab(transform, new Vector3(x, -0.80f, -0.04f), new Vector3(0.07f, 0.70f, 0.05f), Palette.Card, 0.25f); LarpText.Create(transform, "HOW TO FISH", new Vector3(0f, 0.40f, 0.002f), 0.115f, Palette.Teal, Align.Centre, Face.Title);
            for (int i = 0; i < Lines.Length; i++) { float y = 0.255f - i * 0.128f; UiKit.AddSlab(transform, new Vector3(-0.86f, y, 0f), new Vector3(0.095f, 0.095f, 0.012f), Palette.Hazard, 0.9f); LarpText.Create(transform, (i + 1).ToString(), new Vector3(-0.86f, y, 0.008f), 0.060f, Palette.Ink, Align.Centre, Face.Title); LarpText.Create(transform, Lines[i], new Vector3(-0.78f, y, 0.002f), 0.052f, Palette.Bone, Align.Left, Face.Body, 1.70f); }
        }
    }
}
