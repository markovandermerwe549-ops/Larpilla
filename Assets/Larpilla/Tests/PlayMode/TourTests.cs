using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using Larpilla.Fishing;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.Room;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>
    /// Walks through a map and takes pictures. Only when asked: LARP_TOUR holds the map and then, separated by semicolons,
    /// name|hour|rain|from x,y,z|to x,y,z|field of view. LARP_SHOTS says where the pictures go.
    /// </summary>
    public sealed class TourTests
    {
        static Vector3 V(string s) { var a = s.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); return new Vector3(a[0], a[1], a[2]); }

        /// <summary>What a headset looking this way would have to draw: everything switched on whose box is in view.</summary>
        static void Weigh(string name, Vector3 from, Vector3 to)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(Matrix4x4.Perspective(96f, 1.05f, 0.05f, 420f) * Matrix4x4.TRS(from, Quaternion.LookRotation(to - from), new Vector3(1f, 1f, -1f)).inverse); int things = 0; long corners = 0; var kinds = new System.Collections.Generic.Dictionary<string, long>(); var groups = new System.Collections.Generic.Dictionary<string, int>(); var heavy = new System.Collections.Generic.List<(long, string)>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue; var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null; things++; if (m == null) continue; long n = 0; for (int i = 0; i < m.subMeshCount; i++) n += (long)m.GetIndexCount(i); corners += n;
                string k = r.sharedMaterial != null ? r.sharedMaterial.name : "?"; kinds.TryGetValue(k, out long had); kinds[k] = had + n / 3; string w = r.name; for (var q = r.transform.parent; q != null && w.Length < 60; q = q.parent) w = q.name + "/" + w; heavy.Add((n / 3, k + " " + w)); string own = r.transform.parent != null ? r.transform.parent.name : r.name; for (var q = r.transform; q != null; q = q.parent) if (q.parent != null && (q.parent.name == "Things" || q.parent.name == "World" || q.parent.parent == null)) { own = q.name; break; } groups.TryGetValue(own, out int g0); groups[own] = g0 + 1;
            }
            Debug.Log($"LOAD {name}: {things} things, {corners / 3000} thousand triangles: " + string.Join(", ", kinds.OrderByDescending(k => k.Value).Take(6).Select(k => k.Key + " " + k.Value / 1000 + "k")));
            Debug.Log($"COUNT {name}: " + string.Join(", ", groups.OrderByDescending(g => g.Value).Take(120).Select(g => g.Value + " " + g.Key)));
            Debug.Log($"HEAVY {name}: " + string.Join(" | ", heavy.Where(h => !h.Item2.Contains("_World") && !h.Item2.Contains("_Foliage")).OrderByDescending(h => h.Item1).Take(8).Select(h => h.Item1 + " " + h.Item2)));
        }

        [UnityTest, Explicit, Timeout(300000)]
        public IEnumerator Pictures()
        {
            string plan = Environment.GetEnvironmentVariable("LARP_TOUR"); if (string.IsNullOrEmpty(plan)) Assert.Ignore("no tour planned"); var stops = plan.Split(';'); var me = new Puppet(); yield return FishingPlayTests.Begin(me); foreach (int id in new[] { 1, 2, 5, 8, 21, 33, 44 }) Savings.Career.Caught(id, 2, 1, 1500, 20, false, false, true, "tour" + id); Savings.Career.Bank.Pay(1234, Economy.Why.Gift, "TOUR");
            byte place = (byte)Array.IndexOf(Places.Maps, stops[0]); if (place > 0) yield return FishingPlayTests.To(place); foreach (string stop in stops.Skip(1))
            {
                var p = stop.Split('|'); Skies.HeldHour = float.Parse(p[1], CultureInfo.InvariantCulture); Skies.HeldRain = float.Parse(p[2], CultureInfo.InvariantCulture); Vector3 from = V(p[3]), to = V(p[4]); LocalPlayer.Instance.Held = true; LocalPlayer.Instance.Teleport(from + (from - to).normalized * 0.6f, Quaternion.LookRotation(to - from).eulerAngles.y); LocalPlayer.Instance.Body.GravityScale = 0f; yield return new WaitForSeconds(Skies.HeldRain > 0f ? 3f : 1.1f); LocalPlayer.Instance.Body.GravityScale = 0f;
                FishingPlayTests.Shoot(p[0], from, to, float.Parse(p[5], CultureInfo.InvariantCulture)); yield return null; Weigh(p[0], from, to);
            }
        }
        [TearDown] public void Restore() => new FishingPlayTests().Restore();
    }
}
