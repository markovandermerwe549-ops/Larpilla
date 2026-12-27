using Larpilla.Audio;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>An arch you walk through to get somewhere else. It says how far along the loading is, and lets you through when it is done.</summary>
    public sealed class Portal : MonoBehaviour
    {
        public byte place; public Vector2 size = new Vector2(2.5f, 3f); public Renderer pane; LarpText line; bool inside, armed; float next;
        void Start() => line = LarpText.Create(transform, "", new Vector3(0f, size.y * 0.42f, 0.06f), 0.16f, Palette.Bone, Align.Centre, Face.Title, size.x * 0.9f);
        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return; Vector3 q = transform.InverseTransformPoint(p.Body.HeadPosition); bool now = Mathf.Abs(q.x) < size.x * 0.5f && q.y > -0.2f && q.y < size.y && Mathf.Abs(q.z) < 0.45f; if (!now && q.sqrMagnitude > 4f) armed = true;
            if (now && !inside && armed) { armed = false; Sfx.Play2D("grid_out", 0.6f); Travel.To(place); } inside = now; if (Time.time < next) return; next = Time.time + 0.2f;
            bool going = Travel.OnTheWay && Travel.Wanted == place; string t = going && Travel.Loading < 1f ? $"LOADING {Travel.Loading * 100f:0}%" : ""; if (line.Text != t) line.Text = t;
        }
    }
}
