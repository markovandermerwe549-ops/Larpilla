using System;
using Larpilla.Audio;
using Larpilla.GameModes;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>The low-gravity chamber. In a private sandbox its strength can be dialled, for everyone.</summary>
    public sealed class GravityZone : MonoBehaviour
    {
        public Vector3 size = new Vector3(8f, 8f, 8f);
        /// <summary>Tenths of normal gravity. Shared through the room.</summary>
        public static int Tenths = 2;
        /// <summary>Asks the room to change it. The network replaces this; alone it applies at once.</summary>
        public static Action<int> Request = v => Tenths = v;
        public static bool CanDial => !Services.Session.InRoom || (Services.Session.IsPrivate && ModeView.Mode == GameModeId.Sandbox);
        bool inside;
        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return;
            Vector3 q = transform.InverseTransformPoint(p.Body.TorsoPosition); bool now = Mathf.Abs(q.x) < size.x * 0.5f && Mathf.Abs(q.y) < size.y * 0.5f && Mathf.Abs(q.z) < size.z * 0.5f;
            if (now) p.Body.GravityScale = Mathf.Clamp(Tenths, 0, 15) * 0.1f; else if (inside) p.Body.GravityScale = 1f;
            if (now != inside) Sfx.Play("gravity", p.Body.HeadPosition, 0.6f, now ? 0.8f : 1.2f); inside = now;
        }
        void OnDisable() { if (inside && LocalPlayer.Instance != null && LocalPlayer.Instance.Body != null) LocalPlayer.Instance.Body.GravityScale = 1f; inside = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Tenths = 2; Request = v => Tenths = v; }
    }
}
