using System.Collections.Generic;
using Larpilla.Maps;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>
    /// The fish you can see in the water around you. They are really the kinds that live there and are awake now, they keep
    /// away from splashing hands, and they come for a look when there is a hook in the water.
    /// </summary>
    public sealed class FishSchool : MonoBehaviour
    {
        public string map; const int Many = 16; const float Near = 5f, Far = 21f;
        sealed class Swimmer { public FishView View; public Vector3 At, To, Speed; public float Size, Think, Fear; public Water Kind; public float Level, Deep; }
        readonly List<Swimmer> all = new List<Swimmer>(); Angling dice; float next; int turn; static readonly Lure Plain = new Lure { Bait = Bait.Worm };

        void Start() => dice = new Angling(FishBook.Shipped, 7) { Clock = () => SharedClock.Now };
        void OnDisable() { foreach (var s in all) if (s.View != null) s.View.gameObject.SetActive(false); }

        void Update()
        {
            var p = LocalPlayer.Instance; bool here = p != null && p.Body != null && MapAtmosphere.CurrentMap == map; if (!here) { if (all.Count > 0 && all[0].View.gameObject.activeSelf) OnDisable(); return; } Vector3 me = p.Body.HeadPosition; float dt = Time.deltaTime;
            if (Time.time > next) { next = Time.time + 0.12f; if (all.Count < Many) all.Add(new Swimmer { View = FishView.Make(transform) }); var s = all[turn = (turn + 1) % all.Count]; if (!s.View.gameObject.activeSelf || (s.At - me).sqrMagnitude > (Far + 6f) * (Far + 6f)) Place(s, me); }
            var a = Angler.One; bool lure = a != null && a.Out && a.State == Angler.Line.Floating; Vector3 hook = lure ? a.Rod.Hook : Vector3.zero; Vector3 l = p.Body.Left.Position, r = p.Body.Right.Position;
            foreach (var s in all)
            {
                if (!s.View.gameObject.activeSelf) continue; s.Think -= dt; Vector3 nearest = (l - s.At).sqrMagnitude < (r - s.At).sqrMagnitude ? l : r; if (nearest.y < s.Level + 0.05f && (nearest - s.At).sqrMagnitude < 2.2f) { s.Fear = 1.4f; s.To = s.At + (s.At - nearest).normalized * 6f; s.Think = 1.4f; }
                if (s.Think <= 0f) { s.Think = Random.Range(1.2f, 4.5f); Vector3 aim = s.At + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f)); if (lure && (hook - s.At).sqrMagnitude < 90f && Random.value < 0.6f) aim = hook + Random.insideUnitSphere * (a.Biting ? 2.5f : 0.8f); var w = WaterMap.Shipped.At(aim); if (w.Wet && Mathf.Abs(w.Level - s.Level) < 0.2f) { s.To = aim; s.Deep = Mathf.Max(0.3f, w.Depth); } else s.To = s.At - s.Speed.normalized * 2f; s.To.y = s.Level - Mathf.Clamp(Random.Range(0.25f, 1.5f), 0.18f + s.Size * 0.2f, Mathf.Max(0.20f, s.Deep - 0.15f)); }
                s.Fear = Mathf.Max(0f, s.Fear - dt); Vector3 way = s.To - s.At; float pace = Mathf.Min(way.magnitude, (0.35f + s.Size * 0.5f) * (1f + s.Fear * 3.5f)); s.Speed = Vector3.Lerp(s.Speed, way.normalized * pace, 1f - Mathf.Exp(-dt * (1.4f + s.Fear * 4f))); Vector3 to = s.At + s.Speed * dt; if ((Time.frameCount + s.GetHashCode()) % 6 == 0 && !WaterMap.Shipped.At(to).Wet) { s.Speed = -s.Speed * 0.5f; s.Think = 0f; } else s.At = to;
                Transform t = s.View.transform; t.position = s.At; if (s.Speed.sqrMagnitude > 0.0004f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(s.Speed + s.Speed.normalized * 0.2f), 1f - Mathf.Exp(-dt * 4f)); s.View.Effort = 0.35f + pace * 0.7f;
            }
        }

        void Place(Swimmer s, Vector3 me)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = Random.value * 6.283f, d = Random.Range(Near, Far); Vector3 q = me + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d); foreach (var pool in WaterMap.Shipped.Pools) { if (pool.map != map || Mathf.Abs(pool.level - me.y) > 9f) continue; q.y = pool.level; var w = WaterMap.Shipped.At(q); if (!w.Wet || w.Depth < 0.35f) continue;
                    var kind = dice.Draw(w.Kind, Plain, out int grams); if (kind.IsJunk || kind.rarity > 3) continue; float metres = kind.Metres(grams); if (metres > w.Depth * 2.2f) continue; s.Kind = w.Kind; s.Level = w.Level; s.Deep = w.Depth; s.Size = metres; s.At = s.To = q + Vector3.down * Mathf.Min(w.Depth * 0.5f, 0.8f); s.Speed = Vector3.zero; s.Think = 0f; s.View.gameObject.SetActive(true); s.View.Show(kind, false); s.View.transform.localScale = Vector3.one * kind.Scale(grams); return; }
            }
            s.View.gameObject.SetActive(false);
        }
    }
}
