using System;
using System.Collections.Generic;
using Larpilla.Characters;
using Larpilla.Maps;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>What this player owns and wears. Saved with the profile; shown to others through the room.</summary>
    public static class Closet
    {
        static Wardrobe mine;
        public static event Action Changed;
        public static Unlocks Unlocks => new Unlocks(Services.Account.Unlocks);

        public static Wardrobe Mine
        {
            get
            {
                if (mine != null) return mine;
                mine = new Wardrobe(); Restore();
                Services.Account.Changed += Refresh; return mine;
            }
        }

        /// <summary>Whether it is in the closet: given away, earned or bought.</summary>
        public static bool Has(CosmeticDef d) => d.Unlock == UnlockRule.Owned ? Player.Savings.Career.Owns(d.Id) : Unlocks.Has(d.Unlock);
        public static bool Toggle(ushort id) { bool ok = CosmeticCatalog.TryGet(id, out var d) && (Has(d) || Mine.IsWearing(id)) && Mine.Toggle(id, Unlocks); if (ok) Store(); return ok; }
        /// <summary>Puts on an outfit that was kept. What is no longer owned stays on the shelf.</summary>
        public static void Wear(ushort[] worn) { Mine.Import(worn, Unlocks); Strip(); Store(); }
        static void Strip() { for (int s = 0; s < Wardrobe.Slots; s++) if (CosmeticCatalog.TryGet(mine[(CosmeticSlot)s], out var d) && !Has(d)) mine.Remove((CosmeticSlot)s); }
        /// <summary>Hands over whatever has been earned since the last look.</summary>
        public static void Deserve() { var c = Player.Savings.Career; foreach (var d in CosmeticCatalog.All) if (d.Times > 0 && c[d.Deed] >= d.Times && c.Give(d.Id)) c.Cheers.Enqueue(new Economy.Cheer { Kind = Economy.CheerKind.Costume, Text = d.Name, Note = "IT IS YOURS NOW. PUT IT ON AT THE COSTUMES" }); }
        /// <summary>Clothes, that is. Legs have a switch of their own.</summary>
        public static void TakeEverythingOff() { bool legs = HasLegs; Mine.Clear(); if (legs) Mine.Equip(CosmeticCatalog.Legs, Unlocks); Store(); }
        public static bool HasLegs => Mine.IsWearing(CosmeticCatalog.Legs);
        /// <summary>Loads the saved outfit. One saved before there were legs has no place for them yet, and gets a pair.</summary>
        static int Restore() { var saved = PlayerProfile.Current.outfit; int refused = mine.Import(saved, Unlocks); Strip(); if (saved == null || saved.Length <= (int)CosmeticSlot.Legs) mine.Equip(CosmeticCatalog.Legs, Unlocks); return refused; }
        static void Store() { PlayerProfile.Current.outfit = Mine.Export(); PlayerProfile.Touch(); Changed?.Invoke(); }
        /// <summary>Trophies may arrive after the outfit was loaded.</summary>
        static void Refresh() { if (mine != null && Restore() == 0) Changed?.Invoke(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { mine = null; Changed = null; }
    }

    /// <summary>Puts cosmetics on one ape, local or remote.</summary>
    public sealed class CosmeticMount : MonoBehaviour
    {
        public ApeAvatar avatar;
        [Tooltip("Follow this player's own closet.")] public bool isLocal;

        static readonly int HideId = Shader.PropertyToID("_HideHead");
        readonly CosmeticPiece[] worn = new CosmeticPiece[Wardrobe.Slots];
        readonly ushort[] shown = new ushort[Wardrobe.Slots];
        ushort trying; float tryUntil;
        ProbeLit lit;
        bool plain;

        void OnEnable() { if (isLocal) { Closet.Changed += WearMine; WearMine(); } }
        void OnDisable() { if (isLocal) Closet.Changed -= WearMine; }
        void WearMine() => Wear(Closet.Mine.Export());

        public static CosmeticPiece Load(ushort id) => CosmeticCatalog.TryGet(id, out var def) ? Resources.Load<CosmeticPiece>("Cosmetics/" + def.Key) : null;

        IReadOnlyList<ushort> outfit = Array.Empty<ushort>();
        public void Wear(IReadOnlyList<ushort> ids) { outfit = ids; Apply(); }
        /// <summary>Shows an item for a while without owning or saving it.</summary>
        public void TryOn(ushort id, float seconds = 20f) { trying = id; tryUntil = Time.time + seconds; Apply(); }
        public bool IsTrying(ushort id) => trying == id && id != 0;
        /// <summary>Blocked players are drawn without anything they chose.</summary>
        public void SetPlain(bool value) { if (plain != value) { plain = value; Apply(); } }

        int far; float lookAt;
        /// <summary>From far away nobody can tell a wristwatch from a wrist, so small things are not drawn there.</summary>
        static readonly int[] Seen = { 2, 1, 1, 1, 1, 2, 2, 1, 1, 1, 2, 1, 2 };
        void Update()
        {
            if (trying != 0 && Time.time > tryUntil) { trying = 0; Apply(); }
            if (Time.time < lookAt || avatar == null || avatar.isLocal) return; lookAt = Time.time + 0.4f + UnityEngine.Random.value * 0.2f; var eye = Camera.main; if (eye == null) return;
            float d = (eye.transform.position - avatar.Bone(ApeBone.Chest).position).magnitude; int now = d < (far > 0 ? 20f : 22f) ? 0 : d < (far > 1 ? 48f : 52f) ? 1 : 2; if (now == far) return; far = now; ShowHeld();
        }

        void Apply()
        {
            var want = new Wardrobe(); var all = new Unlocks(uint.MaxValue);
            if (!plain) want.Import(outfit, all); // the host already refused what was not earned
            if (trying != 0) want.Equip(trying, all);
            bool changed = false;
            for (int s = 0; s < Wardrobe.Slots; s++)
            {
                ushort id = want[(CosmeticSlot)s]; if (shown[s] == id) continue;
                shown[s] = id; changed = true;
                if (worn[s] != null) { worn[s].TakeOff(); worn[s] = null; }
                var prefab = Load(id); if (prefab == null) continue;
                var piece = worn[s] = Instantiate(prefab, avatar.transform); piece.PutOn(avatar);
                foreach (var r in piece.renderers) if (r != null) r.gameObject.layer = avatar.gameObject.layer;
                if (piece.hideFromWearer && avatar.isLocal) foreach (var r in piece.renderers) if (r != null) { var m = r.material; m.SetFloat(HideId, 1f); }
            }
            if (changed) { Relight(); ShowHeld(); }
        }

        void Relight()
        {
            if (lit == null) { lit = gameObject.AddComponent<ProbeLit>(); lit.point = avatar.Bone(ApeBone.Chest); }
            var list = new List<Renderer>(); foreach (var p in worn) if (p != null && p.Legs == null) foreach (var r in p.renderers) if (r != null) list.Add(r); // legs are lit with the body
            lit.renderers = list.ToArray(); lit.enabled = list.Count > 0;
        }

        bool busy;
        /// <summary>A pistol is in the way of a foam sword, so held costumes wait until it is put away.</summary>
        public bool HandsBusy { set { if (busy == value) return; busy = value; ShowHeld(); } }
        void ShowHeld() { for (int s = 0; s < worn.Length; s++) if (worn[s] != null) { bool off = busy && s == (int)CosmeticSlot.Held || far > Seen[s]; foreach (var r in worn[s].renderers) if (r != null) r.forceRenderingOff = off; } }

        public void SetVisible(bool visible) { foreach (var p in worn) if (p != null) foreach (var r in p.renderers) if (r != null) r.enabled = visible; }
    }
}
