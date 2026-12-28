using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Economy;

namespace Larpilla.Cosmetics
{
    public enum CosmeticSlot : byte { Head, Eyes, Mask, Ears, Neck, Torso, Back, Shoulder, Hands, Wrist, Held, Aura, Legs }

    /// <summary>How an item is earned. The Prop Dept gives most things away; trophies have to be deserved.</summary>
    public enum UnlockRule : byte { Free, CrowsNest, GoldenBanana, GridWinner = 4, Staff = 6, /* bought or earned, and written down in the career */ Owned = 30 } // the numbers are bits in saved games

    [Serializable]
    public sealed class CosmeticDef
    {
        /// <summary>Network id. Never reuse or renumber: saved outfits depend on it.</summary>
        public readonly ushort Id;
        /// <summary>Prefab name under Resources/Cosmetics.</summary>
        public readonly string Key;
        public readonly string Name;
        public readonly CosmeticSlot Slot;
        public readonly UnlockRule Unlock;
        /// <summary>Slots this item also covers, so a full helmet and sunglasses never fight.</summary>
        public readonly CosmeticSlot[] Covers;
        /// <summary>From 0, common, to 6, secret. The same words and colours as for fish.</summary>
        public readonly byte Rarity;
        /// <summary>In LarpBux. Zero for things money cannot buy.</summary>
        public readonly int Price;
        /// <summary>The costume it belongs to, like PIRATE.</summary>
        public readonly string Set = "";
        /// <summary>What has to be done for it, and how many times. Zero times: it is simply for sale.</summary>
        public readonly Stat Deed; public readonly int Times;
        public bool ForSale => Unlock == UnlockRule.Owned && Times == 0;

        public CosmeticDef(ushort id, string key, string name, CosmeticSlot slot, UnlockRule unlock = UnlockRule.Free, params CosmeticSlot[] covers) { Id = id; Key = key; Name = name; Slot = slot; Unlock = unlock; Covers = covers; }
        /// <summary>Something for LarpBux, or for a deed.</summary>
        internal CosmeticDef(ushort id, string key, string name, CosmeticSlot slot, byte rarity, int price, string set, Stat deed, int times, params CosmeticSlot[] covers) : this(id, key, name, slot, UnlockRule.Owned, covers) { Rarity = rarity; Price = price; Set = set; Deed = deed; Times = times; }
    }

    /// <summary>Every item in the game: the props that were always free, then the big wardrobe from CosmeticShelf.</summary>
    public static class CosmeticCatalog
    {
        /// <summary>The ape has none of its own. These clip on, and everybody starts out wearing them.</summary>
        public const ushort Legs = 130;
        static readonly CosmeticDef[] Props =
        {
            new CosmeticDef(1, "crown_cardboard", "CARDBOARD CROWN", CosmeticSlot.Head),
            new CosmeticDef(2, "crown_gold", "THE REAL CROWN", CosmeticSlot.Head, UnlockRule.CrowsNest),
            new CosmeticDef(3, "helm_bucket", "BUCKET HELM", CosmeticSlot.Head, UnlockRule.Free, CosmeticSlot.Ears),
            new CosmeticDef(4, "hat_wizard", "BEDSHEET WIZARD", CosmeticSlot.Head),
            new CosmeticDef(5, "hat_propeller", "PROPELLER CAP", CosmeticSlot.Head),
            new CosmeticDef(6, "hat_hard", "SITE 7 HARD HAT", CosmeticSlot.Head),
            new CosmeticDef(7, "helm_horns", "CARDBOARD HORNS", CosmeticSlot.Head),
            new CosmeticDef(8, "hat_banana", "BANANA BERET", CosmeticSlot.Head, UnlockRule.GoldenBanana),

            new CosmeticDef(20, "glasses_aviator", "AVIATORS", CosmeticSlot.Eyes),
            new CosmeticDef(21, "glasses_goggles", "WELDING GOGGLES", CosmeticSlot.Eyes),
            new CosmeticDef(22, "glasses_3d", "3D GLASSES", CosmeticSlot.Eyes),

            new CosmeticDef(30, "mask_plague", "PAPER PLAGUE DOCTOR", CosmeticSlot.Mask),
            new CosmeticDef(31, "mask_bandana", "BANDIT RAG", CosmeticSlot.Mask),
            new CosmeticDef(32, "mask_dragon", "EGG-CARTON DRAGON", CosmeticSlot.Mask, UnlockRule.Free, CosmeticSlot.Eyes),

            new CosmeticDef(40, "ears_headphones", "STUDIO CANS", CosmeticSlot.Ears),

            new CosmeticDef(50, "neck_medallion", "BOTTLE-CAP MEDAL", CosmeticSlot.Neck),
            new CosmeticDef(51, "neck_scarf", "TOWEL SCARF", CosmeticSlot.Neck),

            new CosmeticDef(60, "torso_tunic", "KNIGHT'S TUNIC", CosmeticSlot.Torso),
            new CosmeticDef(61, "torso_hoodie", "DEN HOODIE", CosmeticSlot.Torso),
            new CosmeticDef(62, "torso_jacket", "PATCH JACKET", CosmeticSlot.Torso),
            new CosmeticDef(63, "torso_armor", "CARDBOARD PLATE", CosmeticSlot.Torso),

            new CosmeticDef(70, "back_pack", "CAMP PACK", CosmeticSlot.Back),
            new CosmeticDef(71, "back_wings", "COAT-HANGER WINGS", CosmeticSlot.Back),
            new CosmeticDef(72, "back_cape", "TABLECLOTH CAPE", CosmeticSlot.Back),

            new CosmeticDef(80, "shoulder_crow", "SOCK CROW", CosmeticSlot.Shoulder),
            new CosmeticDef(81, "shoulder_pauldrons", "PIZZA-BOX PAULDRONS", CosmeticSlot.Shoulder),

            new CosmeticDef(90, "hands_gauntlets", "TAPE GAUNTLETS", CosmeticSlot.Hands),
            new CosmeticDef(91, "hands_mittens", "WOOL MITTENS", CosmeticSlot.Hands),

            new CosmeticDef(100, "wrist_watch", "CRAYON WATCH", CosmeticSlot.Wrist),

            new CosmeticDef(110, "held_sword", "FOAM SWORD", CosmeticSlot.Held),
            new CosmeticDef(111, "held_shield", "BIN-LID SHIELD", CosmeticSlot.Held),
            new CosmeticDef(112, "held_lantern", "FIREFLY LANTERN", CosmeticSlot.Held),
            new CosmeticDef(113, "held_staff", "BROOM STAFF", CosmeticSlot.Held, UnlockRule.GridWinner),

            new CosmeticDef(120, "aura_fireflies", "FIREFLIES", CosmeticSlot.Aura),
            new CosmeticDef(121, "aura_sparkle", "GLITTER", CosmeticSlot.Aura),
            new CosmeticDef(122, "aura_staff", "STAFF LIGHTS", CosmeticSlot.Aura, UnlockRule.Staff),
            new CosmeticDef(Legs, "legs", "LEGS", CosmeticSlot.Legs),
        };

        public static readonly CosmeticDef[] All = Props.Concat(CosmeticShelf.All).ToArray();
        static readonly Dictionary<ushort, CosmeticDef> ById = Index();
        static Dictionary<ushort, CosmeticDef> Index() { var d = new Dictionary<ushort, CosmeticDef>(); foreach (var c in All) d.Add(c.Id, c); return d; }
        public static bool TryGet(ushort id, out CosmeticDef def) => ById.TryGetValue(id, out def);

        /// <summary>What is cheaper on a day, the same for everybody in the world: first something small, then anything, never two for the same place on the body.</summary>
        public static CosmeticDef[] Offers(long day, int many)
        {
            var dice = new Random((int)(day * 7919 % 1000003)); var list = CosmeticShelf.All.Where(d => d.ForSale).ToArray(); var r = new List<CosmeticDef>();
            for (int i = 0; i < 400 && r.Count < many; i++) { var d = list[dice.Next(list.Length)]; if (r.Any(x => x.Slot == d.Slot) || r.Count == 0 && d.Rarity > 1) continue; r.Add(d); } return r.ToArray();
        }
    }

    /// <summary>What a player has earned. One bit per rule; signed by the server in the player's pass.</summary>
    public readonly struct Unlocks
    {
        public readonly uint Bits;
        public Unlocks(uint bits) { Bits = bits | 1u; }
        public bool Has(UnlockRule rule) => (Bits & (1u << (int)rule)) != 0 || rule == UnlockRule.Free || rule == UnlockRule.Owned; // what somebody bought is written down on their own device, where a room cannot look
        public Unlocks With(UnlockRule rule) => new Unlocks(Bits | 1u << (int)rule);
    }

    /// <summary>An outfit: at most one item per slot. Everything that changes an outfit goes through here.</summary>
    public sealed class Wardrobe
    {
        public const int Slots = 13;
        readonly ushort[] worn = new ushort[Slots];

        public event Action<CosmeticSlot> Changed;
        public ushort this[CosmeticSlot slot] => worn[(int)slot];
        public bool IsWearing(ushort id) => id != 0 && CosmeticCatalog.TryGet(id, out var d) && worn[(int)d.Slot] == id;

        /// <summary>Puts an item on, taking off whatever it covers. Returns false for unknown or locked items.</summary>
        public bool Equip(ushort id, Unlocks unlocks)
        {
            if (!CosmeticCatalog.TryGet(id, out var def) || !unlocks.Has(def.Unlock)) return false;
            foreach (var covered in def.Covers) Set(covered, 0);
            for (int s = 0; s < Slots; s++) if (worn[s] != 0 && CosmeticCatalog.TryGet(worn[s], out var other) && Array.IndexOf(other.Covers, def.Slot) >= 0) Set((CosmeticSlot)s, 0);
            Set(def.Slot, id);
            return true;
        }

        public void Remove(CosmeticSlot slot) => Set(slot, 0);
        public void Clear() { for (int s = 0; s < Slots; s++) Set((CosmeticSlot)s, 0); }
        /// <summary>Shop buttons: wear it, or take it off if it is already on.</summary>
        public bool Toggle(ushort id, Unlocks unlocks) { if (IsWearing(id)) { CosmeticCatalog.TryGet(id, out var d); Remove(d.Slot); return true; } return Equip(id, unlocks); }
        void Set(CosmeticSlot slot, ushort id) { if (worn[(int)slot] == id) return; worn[(int)slot] = id; Changed?.Invoke(slot); }

        public ushort[] Export() => (ushort[])worn.Clone();

        /// <summary>
        /// Loads an outfit from a save file or another player. Anything invalid is dropped, and the number dropped is
        /// returned: zero for honest clients, which is how the host spots unauthorised items.
        /// </summary>
        public int Import(IReadOnlyList<ushort> ids, Unlocks unlocks)
        {
            var next = new ushort[Slots]; int refused = 0;
            for (int i = 0; ids != null && i < ids.Count; i++)
            {
                if (ids[i] == 0) continue;
                if (i < Slots && CosmeticCatalog.TryGet(ids[i], out var d) && (int)d.Slot == i && unlocks.Has(d.Unlock)) next[i] = ids[i]; else refused++;
            }
            for (int i = 0; i < Slots; i++) if (next[i] != 0 && CosmeticCatalog.TryGet(next[i], out var d)) foreach (var c in d.Covers) next[(int)c] = 0;
            for (int i = 0; i < Slots; i++) Set((CosmeticSlot)i, next[i]);
            return refused;
        }
    }
}
