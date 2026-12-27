using System.Collections.Generic;
using System.Linq;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>What pressing a piece of tackle does: use it if it is yours, otherwise ask, then buy.</summary>
    public static class Till
    {
        static Gear asked; static float until;
        public static bool Asking(Gear g) => asked == g && Time.time < until;
        public static bool Mine(Gear g) => g.Kind == GearKind.Bait ? g.Power == 0f || Savings.Career.Save.bait[(int)g.Power] > 0 : Savings.Career.OwnsGear(g.Id);
        /// <summary>Why it cannot be bought, or null.</summary>
        public static string Locked(Gear g) => g.NeedsSpecies > Savings.Career[Stat.SpeciesFound] ? g.NeedsSpecies + " SPECIES" : Savings.Career.Level < g.Level ? "LEVEL " + g.Level : null;
        public static string Say(Gear g, int many = 1)
        {
            if (g.Kind != GearKind.Bait && Mine(g)) return Savings.Using(g.Kind) == g ? "IN USE" : "USE"; if (Locked(g) is string s) return s; if (g.Price == 0) return g.Kind == GearKind.Bait ? "FREE" : "TAKE IT"; return Asking(g) ? "SURE?" : g.Price * many + " BUX" + (many > 1 ? " FOR " + many : "");
        }
        public static Color Colour(Gear g) => g.Kind != GearKind.Bait && Mine(g) ? Savings.Using(g.Kind) == g ? Palette.Steel : Palette.Teal : Locked(g) != null ? Palette.Steel : Asking(g) ? Palette.Alarm : Savings.Career.Bank.Balance >= g.Price ? Palette.Teal : Palette.Steel;

        public static void Press(Gear g, Vector3 at, int many = 1)
        {
            if (g.Kind != GearKind.Bait && Mine(g)) { if (Savings.Using(g.Kind) != g) { Savings.Use(g); Sfx.Play("equip", at, 0.7f); } return; }
            if (Locked(g) != null) { Sfx.Play("no", at, 0.6f); return; } if (g.Price > 0 && !Asking(g)) { asked = g; until = Time.time + 3.5f; return; } asked = null; // "are you sure" costs one more press
            var r = g.Kind == GearKind.Bait ? g.Price == 0 ? Bought.Done : Savings.Career.BuyBait((int)g.Power, g.Price, many, g.Name) : g.Price == 0 ? Give(g) : Savings.Career.BuyGear(g.Id, g.Price, g.Name);
            if (r == Bought.Done) { Savings.Use(g); Sfx.Play(g.Price > 0 ? "register" : "equip", at, 0.8f); } else Sfx.Play("no", at, 0.6f);
        }
        static Bought Give(Gear g) { var s = Savings.Career.Save; System.Array.Resize(ref s.gear, s.gear.Length + 1); s.gear[s.gear.Length - 1] = g.Id; Savings.Career.Count(Stat.GearOwned); return Bought.Done; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { asked = null; until = 0f; }
    }
}
