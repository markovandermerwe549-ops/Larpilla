using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Fishing;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>Good news, one at a time: levels, achievements, quests.</summary>
    public sealed class Cheers : MonoBehaviour
    {
        public LocalPlayer player; Transform card; LarpText head, body, pay; MeshRenderer strip; float until, shown; Vector3 at; bool jump;
        void Build() { card = new GameObject("Cheer") { layer = Layers.Private }.transform; card.SetParent(transform, false); UiKit.AddSlab(card, new Vector3(0f, 0f, -0.010f), new Vector3(0.62f, 0.150f, 0.014f), Palette.Ink, 0.5f); strip = UiKit.AddSlab(card, new Vector3(-0.296f, 0f, 0f), new Vector3(0.022f, 0.130f, 0.008f), Palette.Hazard, 1.2f); head = LarpText.Create(card, "", new Vector3(0f, 0.034f, 0.002f), 0.042f, Palette.Hazard, Align.Centre, Face.Title, 0.55f); body = LarpText.Create(card, "", new Vector3(0f, -0.010f, 0.002f), 0.021f, Palette.Bone, Align.Centre, Face.Body, 0.55f); pay = LarpText.Create(card, "", new Vector3(0f, -0.047f, 0.002f), 0.023f, Palette.Teal, Align.Centre, Face.Title, 0.55f); }
        void LateUpdate()
        {
            if (player.Body == null) return; var q = Savings.Career.Cheers; if (Time.time > until && q.Count > 0 && shown <= 0.01f)
            {
                if (card == null) Build(); var c = q.Dequeue(); until = Time.time + (q.Count > 3 ? 1.4f : 3f); jump = true; bool level = c.Kind == CheerKind.Level; head.Text = level ? c.Text + "!" : c.Text; body.Text = c.Kind == CheerKind.Achievement ? "ACHIEVEMENT: " + c.Note : level && c.Note.Length == 0 ? Savings.Career.Title : c.Note; pay.Text = (c.Bux > 0 ? "+" + c.Bux + " LARPBUX" : "") + (c.Xp > 0 ? "   +" + c.Xp + " XP" : ""); UiKit.Paint(strip, level ? Palette.Teal : c.Kind == CheerKind.Achievement ? Palette.Hazard : Palette.Card, 1.2f); Sfx.Play2D(level ? "level_up" : "achievement", 0.6f); player.Input?.Rumble(true, 0.4f, 0.08f); player.Input?.Rumble(false, 0.4f, 0.08f);
            }
            if (card == null) return; shown = Mathf.MoveTowards(shown, Time.time < until ? 1f : 0f, Time.deltaTime * 6f); if (card.gameObject.activeSelf != shown > 0.01f) card.gameObject.SetActive(shown > 0.01f); if (shown <= 0.01f) return;
            Transform eye = player.eyes.transform; Vector3 f = eye.forward; f.y = Mathf.Clamp(f.y, -0.3f, 0.3f); Vector3 want = eye.position + f.normalized * 1.45f + Vector3.down * 0.36f; if (jump) { jump = false; at = want; } at = Vector3.Lerp(at, want, 1f - Mathf.Exp(-Time.deltaTime * 6f)); card.SetPositionAndRotation(at, Quaternion.LookRotation(eye.position - at)); float k = shown * (2f - shown); card.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, k) * (shown < 0.05f ? 0f : 1f);
        }
    }
}
