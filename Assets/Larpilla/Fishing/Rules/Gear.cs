using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Fishing
{
    public enum GearKind : byte { Rod, Reel, Bobber, Box, Bait }

    /// <summary>Something from the tackle shop. Rods decide how big a fish you can hold, reels how fast you wind, boxes how many you can carry home.</summary>
    public sealed class Gear
    {
        /// <summary>Saved. Never reuse.</summary>
        public ushort Id; public GearKind Kind; public string Key, Name, Text; public int Price, Level;
        /// <summary>Rod: the pull it can take, in kilos. Reel: metres of line a turn. Box: places. Bait: which one.</summary>
        public float Power; public float Luck, Cast = 1f;
        /// <summary>Rods earned instead of bought: this many species in the book.</summary>
        public int NeedsSpecies;

        public static readonly Gear[] All =
        {
            Rod(1, "rod_stick", "STICK AND STRING", 0, 1, 4f, 0f, 0.85f, "IT IS A STICK. IT HAS A STRING."), Rod(2, "rod_starter", "RED STARTER", 150, 2, 9f, 0.05f, 1f, "EVERYBODY HAS TO START SOMEWHERE."), Rod(3, "rod_lake", "LAKE MASTER", 600, 5, 18f, 0.10f, 1.1f, "A PROPER ROD FOR PROPER FISH."), Rod(4, "rod_river", "RIVER RUNNER", 1500, 10, 28f, 0.15f, 1.2f, "LIGHT, LONG AND FAST."),
            Rod(5, "rod_ice", "ICE QUEEN", 3000, 15, 42f, 0.20f, 1.0f, "NEVER WARMS UP TO ANYBODY."), Rod(6, "rod_night", "NIGHT OWL", 5500, 20, 60f, 0.32f, 1.2f, "GLOWS SO THAT YOU CAN FIND IT AGAIN."), Rod(7, "rod_cardboard", "CARDBOARD PRO", 8000, 25, 80f, 0.50f, 1.1f, "WHY DOES THIS WORK SO WELL?"), Rod(8, "rod_wolf", "SEA WOLF", 13000, 30, 150f, 0.25f, 1.35f, "MADE FOR THINGS WITH FINS AND BAD MOODS."),
            Rod(9, "rod_banana", "BANANA BENDER", 20000, 38, 220f, 0.70f, 1.2f, "BENDS. DOES NOT BRUISE."), Rod(10, "rod_crystal", "CRYSTAL CASTER", 32000, 48, 340f, 0.60f, 1.45f, "GROWN IN THE CAVE, NOT BUILT."), Rod(11, "rod_kraken", "THE KRAKEN", 60000, 65, 800f, 0.55f, 1.5f, "ONCE CAUGHT A BOAT. GAVE IT BACK."), new Gear { Id = 12, Kind = GearKind.Rod, Key = "rod_king", Name = "THE KING'S ROD", Price = 0, Level = 1, Power = 2500f, Luck = 1.2f, Cast = 1.6f, NeedsSpecies = 100, Text = "FOR THE APE WHO HAS SEEN A HUNDRED SPECIES." },
            Reel(30, "reel_tin", "TIN REEL", 0, 1, 0.42f, "SQUEAKS."), Reel(31, "reel_brass", "BRASS REEL", 300, 4, 0.52f, "SQUEAKS LESS."), Reel(32, "reel_smooth", "SMOOTH OPERATOR", 1200, 12, 0.64f, "WINDS LIKE BUTTER."), Reel(33, "reel_twin", "TWIN DRAG", 4500, 22, 0.78f, "TWO OF EVERYTHING."), Reel(34, "reel_turbo", "TURBO SNAIL", 12000, 35, 0.95f, "THE SNAIL IS IRONIC."), Reel(35, "reel_storm", "STORM WINDER", 28000, 50, 1.15f, "SMELLS OF LIGHTNING."),
            Bob(50, "bob_classic", "CLASSIC BOBBER", 0, 1), Bob(51, "bob_duck", "RUBBER DUCK", 120, 1), Bob(52, "bob_banana", "LITTLE BANANA", 200, 3), Bob(53, "bob_mushroom", "TOADSTOOL", 350, 6), Bob(54, "bob_star", "FALLING STAR", 600, 10), Bob(55, "bob_skull", "TINY SKULL", 900, 14), Bob(56, "bob_disco", "DISCO BALL", 1500, 20), Bob(57, "bob_planet", "SMALL PLANET", 2500, 26), Bob(58, "bob_crown", "FLOATING CROWN", 6000, 40),
            Box(70, "box_paper", "PAPER BAG", 0, 1, 10), Box(71, "box_wood", "WOODEN CRATE", 250, 3, 20), Box(72, "box_cooler", "BLUE COOLER", 900, 8, 35), Box(73, "box_deluxe", "DELUXE TACKLE BOX", 3500, 18, 60), Box(74, "box_freezer", "WALK-IN FREEZER", 15000, 35, 120),
            Bait(90, "BREAD", 0, 1, Fishing.Bait.Bread, "FREE. FISH ARE NOT PICKY. SOME FISH."), Bait(91, "WORM", 2, 1, Fishing.Bait.Worm, "A CLASSIC FOR THE LAKE AND THE RIVER."), Bait(92, "SHRIMP", 4, 3, Fishing.Bait.Shrimp, "SALTY. LIKE THE FISH THAT WANT IT."), Bait(93, "SPINNER", 6, 5, Fishing.Bait.Spinner, "HUNTERS CANNOT LOOK AWAY."), Bait(94, "GLOW GRUB", 9, 8, Fishing.Bait.GlowGrub, "FOR DARK WATER."), Bait(95, "GOLDEN BANANA", 60, 20, Fishing.Bait.GoldenBanana, "FOR FISH NOBODY BELIEVES IN.")
        };
        static Gear Rod(ushort id, string key, string name, int price, int level, float power, float luck, float cast, string text) => new Gear { Id = id, Kind = GearKind.Rod, Key = key, Name = name, Price = price, Level = level, Power = power, Luck = luck, Cast = cast, Text = text };
        static Gear Reel(ushort id, string key, string name, int price, int level, float turn, string text) => new Gear { Id = id, Kind = GearKind.Reel, Key = key, Name = name, Price = price, Level = level, Power = turn, Text = text };
        static Gear Bob(ushort id, string key, string name, int price, int level) => new Gear { Id = id, Kind = GearKind.Bobber, Key = key, Name = name, Price = price, Level = level, Text = "FLOATS." };
        static Gear Box(ushort id, string key, string name, int price, int level, int room) => new Gear { Id = id, Kind = GearKind.Box, Key = key, Name = name, Price = price, Level = level, Power = room, Text = "HOLDS " + room + " FISH." };
        static Gear Bait(ushort id, string name, int price, int level, Bait b, string text) => new Gear { Id = id, Kind = GearKind.Bait, Key = "bait_" + b.ToString().ToLowerInvariant(), Name = name, Price = price, Level = level, Power = (int)b, Text = text };

        static readonly Dictionary<ushort, Gear> ById = Index(); static Dictionary<ushort, Gear> Index() { var d = new Dictionary<ushort, Gear>(); foreach (var g in All) d.Add(g.Id, g); return d; }
        public static Gear Find(int id) => ById.TryGetValue((ushort)id, out var g) ? g : null;
        public static Gear BaitOf(Bait b) => ById[(ushort)(90 + (int)b)];
        public const ushort FirstRod = 1, FirstReel = 30, FirstBobber = 50, FirstBox = 70;
    }
}
