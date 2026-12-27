using Larpilla.Characters;
using Larpilla.Locomotion;
using Larpilla.Player;
using Larpilla.Protocol;
using UnityEngine;

namespace Larpilla.Audio
{
    /// <summary>
    /// Hands and bodies meeting the world. What you hit decides the sound, how hard decides loudness and pitch, and
    /// other players' hands sound too, because hearing someone climb up behind you is half the game.
    /// </summary>
    public sealed class SurfaceAudio : MonoBehaviour
    {
        [Tooltip("Set on the local rig. Left empty on remote apes, which are heard from their snapshots.")] public LocalPlayer player;
        public ApeAvatar avatar;
        public AudioSource slide, wind;

        bool leftWas, rightWas;

        static readonly string[] Names = BuildNames();
        static string[] BuildNames()
        {
            var n = new string[System.Enum.GetValues(typeof(SurfaceType)).Length];
            for (int i = 0; i < n.Length; i++)
                n[i] = "hit_" + ((SurfaceType)i) switch
                {
                    SurfaceType.Grass => "grass", SurfaceType.Moss => "grass", SurfaceType.Leaves => "leaves", SurfaceType.Dirt => "dirt", SurfaceType.Bark => "wood", SurfaceType.Wood => "plank",
                    SurfaceType.Metal => "metal", SurfaceType.Tile => "tile", SurfaceType.Glass => "glass", SurfaceType.Crystal => "glass", SurfaceType.Carpet => "carpet", SurfaceType.Fabric => "carpet", SurfaceType.Cardboard => "cardboard",
                    SurfaceType.Plastic => "plastic", SurfaceType.Rubber => "rubber", SurfaceType.Snow => "snow", SurfaceType.Ice => "ice", SurfaceType.Water => "water", SurfaceType.Rope => "rope", SurfaceType.Lava => "lava", SurfaceType.Sand => "sand", SurfaceType.Mud => "mud", _ => "stone"
                };
            return n;
        }

        void OnEnable() { if (player != null) { player.HandLanded += OnHand; player.BodyLanded += OnBody; } if (avatar != null && player == null) avatar.Posed += OnPosed; }
        void OnDisable() { if (player != null) { player.HandLanded -= OnHand; player.BodyLanded -= OnBody; } if (avatar != null) avatar.Posed -= OnPosed; }

        void OnHand(bool left, HandContact c)
        {
            float k = Mathf.Clamp01(c.ImpactSpeed / 6f);
            Sfx.Play(Names[(int)c.Surface], c.Position, 0.16f + 0.84f * k, 0.9f + 0.25f * k);
        }

        void OnBody(SurfaceType surface, float speed)
        {
            float k = Mathf.Clamp01((speed - 2f) / 9f);
            Sfx.Play(Names[(int)surface], player.Body.TorsoPosition, 0.4f + 0.6f * k, 0.62f);
            Sfx.Play("body_thud", player.Body.TorsoPosition, 0.25f + 0.7f * k);
            player.Input.Rumble(true, 0.2f + k, 0.06f); player.Input.Rumble(false, 0.2f + k, 0.06f);
        }

        /// <summary>Other players: work out the surface where their hand landed.</summary>
        void OnPosed(ApeAvatar a)
        {
            RigSnapshot s = a.Pose;
            if (s.LeftTouching && !leftWas) Remote(s.Left, s); if (s.RightTouching && !rightWas) Remote(s.Right, s);
            leftWas = s.LeftTouching; rightWas = s.RightTouching;
        }
        static void Remote(Vector3 hand, in RigSnapshot s)
        {
            Camera eye = Camera.main;
            if (eye == null || (eye.transform.position - hand).sqrMagnitude > 400f) return;
            var type = SurfaceType.Default;
            Vector3 d = hand - s.Head;
            if (UnityEngine.Physics.SphereCast(s.Head, 0.04f, d.normalized, out RaycastHit hit, d.magnitude + 0.15f, Layers.Solid, QueryTriggerInteraction.Ignore)) { var tag = hit.collider.GetComponentInParent<Physics.SurfaceTag>(); if (tag != null) type = tag.type; }
            Sfx.Play(Names[(int)type], hand, 0.35f + Mathf.Clamp01(s.Velocity.magnitude / 7f) * 0.5f);
        }

        void Update()
        {
            if (player == null || player.Body == null) return;
            float dt = Time.deltaTime, fx = PlayerProfile.Current.settings.effectsVolume / 9f;
            float sliding = Mathf.Max(player.Body.Left.Touching ? player.Body.Left.SlideSpeed : 0f, player.Body.Right.Touching ? player.Body.Right.SlideSpeed : 0f);
            if (player.Body.BodyGrounded && SurfaceGrip.Of(player.Body.BodySurface).BodyFriction < 0.1f) sliding = Mathf.Max(sliding, player.Body.Velocity.magnitude);
            Level(slide, Mathf.Clamp01((sliding - 0.4f) / 5f) * fx * 0.8f, 0.8f + Mathf.Clamp01(sliding / 9f) * 0.5f, dt * 8f);
            float speed = player.Body.Velocity.magnitude;
            Level(wind, Mathf.Clamp01((speed - 5f) / 10f) * fx * 0.55f, 0.85f + Mathf.Clamp01(speed / 18f) * 0.4f, dt * 3f);
        }

        static void Level(AudioSource a, float volume, float pitch, float k)
        {
            if (a == null) return;
            a.volume = Mathf.Lerp(a.volume, volume, k); a.pitch = pitch;
            if (a.volume > 0.01f && !a.isPlaying) a.Play(); else if (a.volume <= 0.01f && a.isPlaying) a.Pause();
        }
    }
}
