using Larpilla.Audio;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>Something hidden or high up. Touching it earns its trophy, once; everybody hears about it, always.</summary>
    public sealed class TreasureSpot : MonoBehaviour
    {
        [Tooltip("Unlock rule number, or 0 for glory alone.")] public int rule; public string line = "YOU FOUND IT", secret = ""; public float radius = 0.55f; public Transform spin; public ParticleSystem sparkle;
        float ready;
        void Update()
        {
            if (spin != null) spin.localRotation = Quaternion.Euler(0f, Time.time * 40f, 0f);
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || Time.time < ready) return;
            float r = radius * radius; Vector3 at = transform.position; if ((p.Body.Left.Position - at).sqrMagnitude > r && (p.Body.Right.Position - at).sqrMagnitude > r && (p.Body.HeadPosition - at).sqrMagnitude > r) return;
            ready = Time.time + 20f; if (rule > 0) Services.Account.Earn(rule); if (secret.Length > 0 && Savings.Career.Found(secret, 150)) Fishing.CoinBurst.Play(at, 150); if (sparkle != null) sparkle.Play(); Sfx.Play("treasure", at, 1f, 1f, 30f); var toast = FindAnyObjectByType<Toast>(); if (toast != null) toast.Show(line, Palette.Hazard, 4f); p.Input.Rumble(true, 0.8f, 0.3f); p.Input.Rumble(false, 0.8f, 0.3f);
        }
    }
}
