using System.Collections.Generic;
using Larpilla.GameModes;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>Best times: everybody here, and your own from every visit.</summary>
    public sealed class ParkourBoard : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.8f, 1.3f);
        LarpText list, mine; readonly List<PlayerEntry> order = new List<PlayerEntry>(); float next;
        void Start()
        {
            UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(size.x, size.y, 0.03f), Palette.Ink, 0.5f);
            LarpText.Create(transform, "THE COURSE", new Vector3(0f, size.y * 0.41f, 0.002f), size.y * 0.085f, Palette.Hazard, Align.Centre, Face.Title);
            list = LarpText.Create(transform, "", new Vector3(-size.x * 0.44f, size.y * 0.30f, 0.002f), size.y * 0.060f, Palette.Bone, Align.Left, Face.Mono); list.centreVertically = false;
            mine = LarpText.Create(transform, "", new Vector3(0f, -size.y * 0.41f, 0.002f), size.y * 0.055f, Palette.Teal, Align.Centre, Face.Body, size.x * 0.92f);
        }
        void Update()
        {
            if (Time.time < next) return; next = Time.time + 0.5f;
            order.Clear(); if (ModeView.Mode == GameModeId.Parkour) foreach (var e in ModeView.Players) if (e.Clock > 0f) order.Add(e); order.Sort((a, b) => a.Clock.CompareTo(b.Clock));
            var s = new System.Text.StringBuilder(); for (int i = 0; i < order.Count && i < 7; i++) s.Append(i + 1).Append(". ").Append(ModeView.NameOf(order[i].Id).PadRight(13)).Append(ModePresenter.Clock(order[i].Clock)).Append('\n');
            list.Text = s.Length > 0 ? s.ToString() : "NOBODY HAS FINISHED YET\nSTART AT THE FIRST RING"; float best = PlayerProfile.Current.bestLap; mine.Text = best > 0f ? "YOUR BEST  " + ModePresenter.Clock(best) : "UNDER A MINUTE EARNS THE GLITTER";
        }
    }
}
