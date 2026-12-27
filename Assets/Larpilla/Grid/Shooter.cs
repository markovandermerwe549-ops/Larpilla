using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Characters;
using Larpilla.Cosmetics;
using Larpilla.GameModes;
using Larpilla.Maps;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arena
{
    /// <summary>Another player in the arena. The network adds and removes them.</summary>
    public interface IGridApe { ulong Id { get; } ApeAvatar Avatar { get; } Pistol Gun { get; } bool Shootable { get; } Color Fur { get; } }
    public static class GridApes
    {
        public static readonly List<IGridApe> All = new List<IGridApe>();
        public static IGridApe Find(ulong id) { foreach (var a in All) if (a.Id == id) return a; return null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => All.Clear();
    }

    /// <summary>
    /// Your pistol. In the arena it is always in your hand: pull the trigger, one shot each time. It finds what the
    /// bullet hits on your screen and tells the host, who has the last word. Take it in your other hand by grabbing it.
    /// </summary>
    public sealed class Shooter : MonoBehaviour
    {
        public LocalPlayer player; public Pistol prefab; public CosmeticMount outfit;
        /// <summary>True while a pistol is out. A desk then fires with the left mouse button.</summary>
        public static bool Armed { get; private set; }
        public static bool ArmedLeft { get; private set; }
        /// <summary>Cardboard apes knocked over since you came in.</summary>
        public static int Knocked;

        Pistol gun; bool left, chosen, pulled, otherWas; int loaded = GridRules.Magazine; float readyAt, loadedAt, kick, sway; Transform dot; Renderer dotFace;
        const int Bullets = Layers.Solid | 1 << Layers.Target;

        public Pistol Gun => gun;
        public int Loaded => loaded;
        public bool LeftHanded => left;
        bool Reloading => loadedAt > 0f;

        void OnDisable() { if (Armed) Stow(); }

        void Update()
        {
            var me = GridView.Local; bool want = me.InGrid && !me.Down && player.Body != null && MapAtmosphere.CurrentMap == GridPresenter.Map;
            if (want != Armed) { if (want) Draw(); else Stow(); } if (!Armed) return;
            float now = Time.time, dt = Time.deltaTime; var f = player.Frame; ArmedLeft = left;

            // the other hand can take it
            bool other = left ? f.RightGrab : f.LeftGrab; Vector3 reach = left ? player.Body.Right.Position : player.Body.Left.Position, hand = left ? player.Body.Left.Position : player.Body.Right.Position;
            if (other && !otherWas && (reach - hand).sqrMagnitude < 0.17f * 0.17f) { Grabber.Taken[left ? 0 : 1] = false; left = !left; Grabber.Taken[left ? 0 : 1] = true; gun.Hold(player.avatar, left); GridView.UseHand(left); Sfx.Play("grab", hand, 0.6f); player.Input.Rumble(left, 0.5f, 0.05f); hand = reach; }
            otherWas = left ? f.RightGrab : f.LeftGrab;

            Quaternion aim = player.Aim(left); Vector3 at = Pistol.At(hand, aim, left); float squeeze = left ? f.LeftTrigger : f.RightTrigger; gun.Pull(squeeze);
            if (Reloading && now >= loadedAt) { loadedAt = 0f; loaded = GridRules.Magazine; }
            if (f.Reload && !Reloading && loaded < GridRules.Magazine) Reload();
            bool pull = pulled ? squeeze > 0.35f : squeeze > 0.6f, shot = pull && !pulled; pulled = pull;
            // What the sights rest on is what gets hit, whatever the distance.
            Vector3 eye = player.IsVR ? at + aim * new Vector3(0f, 0.099f, 0.05f) : player.eyes.transform.position, way = aim * Vector3.forward; var seen = Trace(eye, way, GridRules.Range);
            if (shot && now >= readyAt) { if (Reloading) { Sfx.Play("gun_empty", at, 0.7f); player.Input.Rumble(left, 0.25f, 0.02f); } else Fire(at, aim, seen.Point); }
            gun.Gauge(loaded, me.Health, Reloading);

            float far = (seen.Point - eye).magnitude; dot.gameObject.SetActive(far < GridRules.Range - 1f); dot.SetPositionAndRotation(seen.Point - way * 0.02f, Quaternion.LookRotation(-way)); dot.localScale = Vector3.one * Mathf.Clamp(far * 0.012f, 0.012f, 0.16f);
            kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-dt * 13f)); sway = Mathf.Lerp(sway, 0f, 1f - Mathf.Exp(-dt * 9f)); Quaternion shown = aim * Quaternion.Euler(-kick, sway, 0f);
            player.Hold(left, shown * Pistol.HandTurn(left), shown * Vector3.back * (kick * 0.0030f), new FingerPose { Index = 0.34f + 0.40f * squeeze, Grip = 0.80f, Thumb = 0.62f });
        }

        void Draw()
        {
            Armed = true; if (!chosen) { chosen = true; left = PlayerProfile.Current.settings.leftHanded; GridView.UseHand(left); }
            if (gun == null) { gun = Instantiate(prefab, transform); foreach (var t in gun.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = player.avatar.gameObject.layer; dot = ShotFx.One.Dot(transform); }
            gun.gameObject.SetActive(true); gun.Hold(player.avatar, left); gun.Ready(); Grabber.Taken[left ? 0 : 1] = true; loaded = GridRules.Magazine; loadedAt = 0f; readyAt = Time.time + 0.25f; pulled = true; outfit.HandsBusy = true; Sfx.Play("gun_rack", player.Body.Right.Position, 0.7f);
        }
        void Stow() { Armed = false; Grabber.Taken[left ? 0 : 1] = false; if (gun != null) gun.gameObject.SetActive(false); if (dot != null) dot.gameObject.SetActive(false); outfit.HandsBusy = false; kick = sway = 0f; }

        void Reload() { loadedAt = Time.time + GridRules.ReloadSeconds; gun.Reload(GridRules.ReloadSeconds); GridView.Reload(); Sfx.Play("gun_reload", gun.transform.position, 0.8f); player.Input.Rumble(left, 0.3f, 0.04f); }

        void Fire(Vector3 at, Quaternion aim, Vector3 target)
        {
            Vector3 from = at + aim * gun.muzzle.localPosition, grip = at + aim * new Vector3(0f, 0.07f, 0f), way = (target - from).normalized; if (Vector3.Dot(way, aim * Vector3.forward) < 0.5f) way = aim * Vector3.forward; // something right in front of the barrel
            var hit = UnityEngine.Physics.Linecast(grip, from, out var close, Bullets, QueryTriggerInteraction.Ignore) ? new Found { Point = close.point, Normal = close.normal, Solid = true, Target = close.collider.GetComponentInParent<PracticeTarget>() } : Trace(from, way, GridRules.Range); // a wall between hand and muzzle stops the bullet
            loaded--; readyAt = Time.time + GridRules.ShotGap; gun.Fire(loaded == 0); kick = Mathf.Min(kick + 7.5f, 16f); sway += Random.Range(-1.6f, 1.6f);
            player.Input.Rumble(left, 1f, 0.05f); Sfx.Play("gun_shot", from, 0.85f, 1f, 45f); ShotFx.One.Show(from, hit.Point, hit.Normal, hit.Solid); ShotFx.One.Shell(gun.port.position, aim * new Vector3(left ? -1.3f : 1.3f, 1.7f, -0.4f) + player.Body.Velocity);
            if (hit.Ape != null) ShotFx.One.Fluff(hit.Point, hit.Ape.Fur, 5);
            if (hit.Target != null && hit.Target.Knock(way)) { Knocked++; Savings.Career.Count(Economy.Stat.CardboardHit); player.Input.Rumble(left, 0.6f, 0.04f); }
            GridView.Shoot(new Shot { From = from, Direction = way, Victim = hit.Ape != null ? hit.Ape.Id : 0ul, Head = hit.Head }); if (loaded == 0) Reload();
        }

        // ---- what a bullet meets -----------------------------------------------------------------------------------

        public struct Found { public Vector3 Point, Normal; public bool Solid, Head; public IGridApe Ape; public PracticeTarget Target; }
        /// <summary>Middle of the head in the standing ape. The head bone sits below it, in the neck.</summary>
        static readonly Vector3 Skull = new Vector3(0f, 0.826f, 0.012f); const float SkullRadius = 0.175f, TrunkRadius = 0.185f;

        /// <summary>The first thing in the way. A shooter never meets their own bullet.</summary>
        public static Found Trace(Vector3 from, Vector3 way, float range, ulong shooter = 0)
        {
            var f = new Found { Point = from + way * range, Normal = -way }; float best = range;
            if (UnityEngine.Physics.Raycast(from, way, out var hit, range, Bullets, QueryTriggerInteraction.Ignore)) { best = hit.distance; f.Point = hit.point; f.Normal = hit.normal; f.Solid = true; f.Target = hit.collider.GetComponentInParent<PracticeTarget>(); }
            foreach (var a in GridApes.All) if (a.Shootable && a.Id != shooter && Meets(a.Avatar, from, way, ref best, out bool head)) f = new Found { Point = from + way * best, Normal = -way, Ape = a, Head = head };
            return f;
        }

        static bool Meets(ApeAvatar a, Vector3 from, Vector3 way, ref float best, out bool head)
        {
            var p = a.Poser; int h = (int)ApeBone.Head, c = (int)ApeBone.Chest, b = (int)ApeBone.Hips; bool met = head = Ball(from, way, p.Position[h] + p.Turn[h] * (Skull - p.Bind[h]), SkullRadius, ref best);
            for (int i = 0; i < 4; i++) if (Ball(from, way, Vector3.Lerp(p.Position[c], p.Position[b], i / 3f), TrunkRadius, ref best)) { met = true; head = false; }
            return met;
        }
        static bool Ball(Vector3 from, Vector3 way, Vector3 centre, float radius, ref float best)
        {
            Vector3 m = from - centre; float b = Vector3.Dot(m, way), c = m.sqrMagnitude - radius * radius, d = b * b - c; if (d < 0f || (c > 0f && b > 0f)) return false;
            float t = Mathf.Max(0f, -b - Mathf.Sqrt(d)); if (t >= best) return false; best = t; return true;
        }
    }
}
