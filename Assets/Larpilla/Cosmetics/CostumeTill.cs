using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Fishing;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>What a costume button says and does: wear it if it is yours, otherwise ask, then buy. Every shop goes through here.</summary>
    public static class CostumeTill
    {
        /// <summary>So many things are cheaper every day, by a fifth.</summary>
        public const int Offers = 6; static ushort asked; static float until; static long offersOf = -1; static CosmeticDef[] offers = Array.Empty<CosmeticDef>();
        /// <summary>Today's offers, the same for everybody in the world.</summary>
        public static IReadOnlyList<CosmeticDef> Today
        {
            get
            {
                long day = Quests.DayOf(DateTimeOffset.UtcNow.ToUnixTimeSeconds()); if (day == offersOf) return offers; offersOf = day; return offers = CosmeticCatalog.Offers(day, Offers);
            }
        }
        public static bool IsOffer(CosmeticDef d) => Array.IndexOf((CosmeticDef[])Today, d) >= 0;
        public static int Price(CosmeticDef d) => IsOffer(d) ? d.Price * 8 / 10 : d.Price;

        static bool Asking(CosmeticDef d) => asked == d.Id && Time.time < until;
        public static bool CanWear(CosmeticDef d) => Closet.Has(d);
        public static string Say(CosmeticDef d) => Closet.Has(d) ? Closet.Mine.IsWearing(d.Id) ? "TAKE OFF" : "WEAR" : !d.ForSale ? "LOCKED" : Asking(d) ? "SURE?" : Price(d).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " BUX";
        public static Color Colour(CosmeticDef d) => Closet.Has(d) ? Closet.Mine.IsWearing(d.Id) ? Palette.Steel : Palette.Teal : !d.ForSale ? Palette.Steel : Asking(d) ? Palette.Alarm : Savings.Career.Bank.Balance >= Price(d) ? Palette.Teal : Palette.Steel;
        /// <summary>One line about where it comes from.</summary>
        public static string Note(CosmeticDef d) => d.Unlock == UnlockRule.Owned ? d.Times == 0 ? IsOffer(d) && !Closet.Has(d) ? "ONLY TODAY: A FIFTH OFF" : d.Set : Closet.Has(d) ? "YOU EARNED THIS" : Wanted(d.Deed, d.Times) + $"  ({Math.Min(Savings.Career[d.Deed], d.Times)}/{d.Times})" : Closet.Has(d) ? d.Unlock == UnlockRule.Free ? "FREE" : "A TROPHY" : ShopStand.Hint(d.Unlock);
        public static string Kind(CosmeticDef d) => d.Unlock == UnlockRule.Owned ? FishBook.RarityNames[d.Rarity] : d.Unlock == UnlockRule.Free ? "FREE" : "TROPHY"; public static Color KindColour(CosmeticDef d) => d.Unlock == UnlockRule.Owned ? FishBook.RarityColours[d.Rarity] : d.Unlock == UnlockRule.Free ? Palette.Bone : Palette.Hazard;

        public static string Wanted(Stat s, int n) => s switch
        {
            Stat.SpeciesFound => $"CATCH {n} DIFFERENT KINDS OF FISH", Stat.FishCaught => $"CATCH {n} FISH", Stat.FromIce => $"CATCH {n} FISH IN THE ICY COVE", Stat.FromSea => $"CATCH {n} FISH IN THE OPEN SEA", Stat.FromDeep => $"CATCH {n} FISH IN THE DEEP LAKE",
            Stat.FromShore => $"CATCH {n} FISH NEAR THE SHORE", Stat.AtNight => $"CATCH {n} FISH AT NIGHT", Stat.Legendary => $"CATCH {n} LEGENDARY FISH", Stat.KilosCaught => $"CATCH {n} KILOS OF FISH", _ => $"{s.ToString().ToUpperInvariant()}: {n}"
        };

        /// <summary>One press. Says whether something changed.</summary>
        public static bool Press(CosmeticDef d, Vector3 at)
        {
            if (Closet.Has(d)) { asked = 0; bool ok = Closet.Toggle(d.Id); Sfx.Play(ok ? "cloth" : "no", at, 0.9f, 1f, 6f); return ok; }
            if (!d.ForSale || Savings.Career.Bank.Balance < Price(d)) { Sfx.Play("no", at, 0.6f, 1f, 6f); return false; } if (!Asking(d)) { asked = d.Id; until = Time.time + 3.5f; return false; } // "are you sure" costs one more press
            asked = 0; if (Savings.Career.BuyCosmetic(d.Id, Price(d), d.Name) != Bought.Done) { Sfx.Play("no", at, 0.6f, 1f, 6f); return false; } Sfx.Play("register", at, 0.8f, 1f, 8f); Closet.Toggle(d.Id); return true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { asked = 0; until = 0f; offersOf = -1; }
    }

    /// <summary>Puts a real costume piece on show, whatever its size, in the middle of a turning pivot.</summary>
    public static class Showcase
    {
        /// <summary>Puts a piece in the middle of the pivot, as big as fits, but never blown up more than so many times.</summary>
        public static CosmeticPiece Show(CosmeticDef d, Transform pivot, float size, float most = 2.2f)
        {
            var prefab = CosmeticMount.Load(d.Id); if (prefab == null) return null; pivot.localRotation = Quaternion.identity; var piece = UnityEngine.Object.Instantiate(prefab, pivot); piece.transform.SetLocalPositionAndRotation(Vector3.zero, piece.show); piece.transform.localScale = Vector3.one; foreach (var r in piece.renderers) if (r != null) r.gameObject.layer = pivot.gameObject.layer;
            if (d.Slot is CosmeticSlot.Hands or CosmeticSlot.Wrist) OneSide(piece);
            var b = new Bounds(); bool any = false; foreach (var r in piece.renderers) { if (r == null || r is ParticleSystemRenderer) continue; if (any) b.Encapsulate(Size(r)); else { b = Size(r); any = true; } }
            if (!any) { foreach (var p in piece.particles) { var main = p.main; main.scalingMode = ParticleSystemScalingMode.Hierarchy; main.simulationSpace = ParticleSystemSimulationSpace.Local; p.Simulate(4f, true, true); p.Play(true); } piece.transform.localScale = Vector3.one * (size * 0.9f); piece.transform.localPosition = Vector3.down * (0.42f * size * 0.9f); return piece; }
            float scale = pivot.lossyScale.x, k = Mathf.Min(most, size * scale / Mathf.Max(0.05f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)))); piece.transform.localScale = Vector3.one * k; piece.transform.localPosition = -pivot.InverseTransformPoint(b.center) * k;
            var lit = piece.gameObject.AddComponent<Maps.ProbeLit>(); lit.renderers = piece.renderers; lit.still = true; if (piece.Legs != null) lit.Block.SetColor("_FurColor", PlayerProfile.Current.Fur); return piece;
        }
        /// <summary>A pair of gloves hangs more than a metre apart, one for each hand. On show one of them is enough, and big.</summary>
        static void OneSide(CosmeticPiece piece)
        {
            var keep = new List<Renderer>(); bool leftToo = piece.parts.Any(p => p.bone.ToString().EndsWith("_L")) || piece.skins.Length > 0; foreach (var p in piece.parts) { bool drop = leftToo && p.bone.ToString().EndsWith("_R"); foreach (var r in p.root.GetComponentsInChildren<Renderer>()) if (drop) r.enabled = false; else keep.Add(r); }
            foreach (var s in piece.skins)
            {
                var both = new Mesh(); s.BakeMesh(both, true); var v = both.vertices; var t = both.triangles; float side = piece.transform.InverseTransformVector(s.transform.TransformVector(Vector3.right)).x > 0f ? -1f : 1f; // the left one, however the stand is turned
                var half = new List<int>(); for (int i = 0; i < t.Length; i += 3) if (v[t[i]].x * side > 0f) { half.Add(t[i]); half.Add(t[i + 1]); half.Add(t[i + 2]); } both.triangles = half.ToArray(); both.RecalculateBounds(); s.enabled = false;
                var used = new HashSet<int>(half); var box = new Bounds(); bool first = true; foreach (int i in used) { if (first) { box = new Bounds(v[i], Vector3.zero); first = false; } else box.Encapsulate(v[i]); } both.bounds = box; var g = new GameObject("One Of Two") { layer = s.gameObject.layer }; g.transform.SetParent(s.transform, false); g.AddComponent<MeshFilter>().sharedMesh = both; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = s.sharedMaterial; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; keep.Add(r);
            }
            piece.renderers = keep.ToArray();
        }
        /// <summary>Anything that bends carries an oversized box, so it is never culled by mistake. On show its real size counts.</summary>
        static Bounds Size(Renderer r)
        {
            if (!(r is SkinnedMeshRenderer s) || s.sharedMesh == null) return r.bounds; Bounds m = s.sharedMesh.bounds, b = new Bounds(s.transform.TransformPoint(m.center), Vector3.zero);
            for (int i = 0; i < 8; i++) b.Encapsulate(s.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))); return b;
        }
    }
}
