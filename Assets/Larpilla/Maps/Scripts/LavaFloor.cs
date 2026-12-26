using Larpilla.GameModes;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>One map's floor of lava. Rises on the warning, burns while it is up, and shoves you off it.</summary>
    public sealed class LavaFloor : MonoBehaviour
    {
        [Tooltip("World height when fully risen.")] public float level;
        public float hidden = -8f; public Renderer surface; public AudioSource bubbling;
        float height, want, again;
        void OnEnable() { ModeView.Raised += OnEvent; ModeView.Changed += OnChanged; height = want = hidden; surface.enabled = false; }
        void OnDisable() { ModeView.Raised -= OnEvent; ModeView.Changed -= OnChanged; }
        void OnEvent(ModeEvent e) { if (e.Kind == ModeEventKind.LavaWarning) want = level - 0.7f; else if (e.Kind == ModeEventKind.LavaOn) want = level; else if (e.Kind == ModeEventKind.LavaOff || e.Kind == ModeEventKind.RoundEnded) want = hidden; }
        void OnChanged() { if (ModeView.Mode != GameModeId.FloorIsLava || ModeView.Phase != RoundPhase.Playing) want = hidden; }
        void Update()
        {
            height = Mathf.MoveTowards(height, want, Time.deltaTime * (want < height ? 3f : height < level - 1.5f ? 6f : 0.45f)); bool up = height > hidden + 0.01f; surface.enabled = up;
            if (bubbling != null) { bubbling.volume = up ? 0.7f * PlayerProfile.Current.settings.effectsVolume / 9f : 0f; if (up && !bubbling.isPlaying) bubbling.Play(); else if (!up && bubbling.isPlaying) bubbling.Stop(); }
            if (!up) return;
            Vector3 q = surface.transform.position; q.y = height + Mathf.Sin(Time.time * 0.9f) * 0.03f; surface.transform.position = q;
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || want < level || Time.time < again || !surface.bounds.Contains(new Vector3(p.Body.HeadPosition.x, surface.bounds.center.y, p.Body.HeadPosition.z))) return;
            float low = Mathf.Min(p.Body.TorsoPosition.y - 0.17f, Mathf.Min(p.Body.Left.Position.y, p.Body.Right.Position.y)); if (low > height) return;
            again = Time.time + 1.1f; ModeView.TouchedLava(); p.Body.Velocity = new Vector3(p.Body.Velocity.x * 0.4f, 6.2f, p.Body.Velocity.z * 0.4f); // the floor wants you gone too
        }
    }
}
