using System;
using Larpilla.GameModes;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>The gates of a parkour course. Lights the next one and reports each gate as you pass it.</summary>
    public sealed class ParkourCourse : MonoBehaviour
    {
        public Transform[] gates = Array.Empty<Transform>(); public Renderer[] rings = Array.Empty<Renderer>(); public float radius = 1.35f;
        static readonly int EmissionId = Shader.PropertyToID("_Emission");
        MaterialPropertyBlock block; int next; float ready;

        void OnEnable() { ModeView.Raised += OnEvent; block = new MaterialPropertyBlock(); Paint(); }
        void OnDisable() => ModeView.Raised -= OnEvent;
        void OnEvent(ModeEvent e) { if (e.Actor == ModeView.LocalId && e.Kind == ModeEventKind.Finished) { next = 0; Paint(); } }

        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || gates.Length == 0 || Time.time < ready) return;
            Vector3 head = p.Body.HeadPosition;
            for (int i = 0; i < gates.Length; i += Mathf.Max(1, next)) // only the start line and the next gate matter
            {
                if ((gates[i].position - head).sqrMagnitude > radius * radius) continue;
                if (i == 0 && next == 1) return;
                if (i == 0 && ModeView.Mode == GameModeId.Casual && !ModePresenter.NetworkInCharge) ModeView.Choose(GameModeId.Parkour); // alone: crossing the line is asking for it
                if (ModeView.Mode != GameModeId.Parkour) return;
                ModeView.ReachedCheckpoint(i); next = i + 1 < gates.Length ? i + 1 : 0; ready = Time.time + 0.3f; Paint(); return;
            }
        }
        void Paint() { for (int i = 0; i < rings.Length; i++) { if (rings[i] == null) continue; Color c = i == next ? new Color(0.3f, 4f, 2.6f) : i < next ? new Color(0.05f, 0.4f, 0.3f) : new Color(1.6f, 1f, 0.1f); rings[i].GetPropertyBlock(block); block.SetColor(EmissionId, c); rings[i].SetPropertyBlock(block); } }
    }
}
