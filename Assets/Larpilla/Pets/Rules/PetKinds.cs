using System;
using Larpilla.Economy;

namespace Larpilla.Pets
{
    /// <summary>How a pet gets about.</summary>
    public enum Gait : byte { Hop, Walk, Scuttle, Hover, Gallop }

    /// <summary>What a pet is like when nothing much happens. Each number is how often, compared with the others.</summary>
    public readonly struct Nature
    {
        public readonly float Sit, Look, Wander, Trick, Sleep; public Nature(float sit, float look, float wander, float trick, float sleep) { Sit = sit; Look = look; Wander = wander; Trick = trick; Sleep = sleep; }
    }

    /// <summary>One kind of pet. It is a friend, not a weapon: nothing about it helps anybody win anything.</summary>
    public sealed class PetKind
    {
        public byte Id; public string Key, Name, About; public Gait Gait; public Nature Nature;
        /// <summary>How big around, how high its head is, and how fast it can go, in metres.</summary>
        public float Radius = 0.10f, Tall = 0.26f, Speed = 4.6f;
        /// <summary>What it costs. Nothing means it has to be earned, or everybody has it.</summary>
        public int Price; public Stat Need = Stat.Count; public int Many; public string How = "";
        /// <summary>Its coats: the first is what it comes with, the others are for friends.</summary>
        public string[] Coats = Array.Empty<string>();
        /// <summary>The sound it makes.</summary>
        public string Voice => "pet_" + Key;
    }

    /// <summary>All the pets there are. Numbers are never used twice, they are in people's saves.</summary>
    public static class PetKinds
    {
        static readonly Nature Lazy = new Nature(5f, 2f, 1f, 1f, 3f), Lively = new Nature(1f, 2f, 4f, 3f, 0.5f), Curious = new Nature(2f, 4f, 3f, 1.5f, 1f);
        public static readonly PetKind[] All =
        {
            new PetKind { Id = 1, Key = "frog", Name = "FROG", About = "EVERYBODY GETS ONE. LIKES RAIN, HATES STAIRS, TAKES THEM ANYWAY.", Gait = Gait.Hop, Nature = Curious, Tall = 0.22f, Coats = new[] { "POND", "SUNSET", "MIDNIGHT", "GOLD" } },
            new PetKind { Id = 2, Key = "cat", Name = "CAT", About = "FOLLOWS YOU BECAUSE IT WAS GOING THERE ANYWAY.", Gait = Gait.Walk, Nature = Lazy, Tall = 0.33f, Price = 900, Coats = new[] { "GINGER", "SMOKE", "SNOW", "GALAXY" } },
            new PetKind { Id = 3, Key = "dog", Name = "PUPPY", About = "THINKS YOU ARE THE BEST THING THAT EVER HAPPENED.", Gait = Gait.Walk, Nature = Lively, Tall = 0.34f, Speed = 5.0f, Price = 900, Coats = new[] { "BISCUIT", "SPOTS", "COCOA", "CLOUD" } },
            new PetKind { Id = 4, Key = "crab", Name = "CRAB", About = "WALKS SIDEWAYS. ALWAYS LOOKS READY FOR A FIGHT, NEVER HAS ONE.", Gait = Gait.Scuttle, Nature = Curious, Radius = 0.12f, Tall = 0.19f, Need = Stat.FromShore, Many = 100, How = "CATCH 100 FISH FROM THE SHORE", Coats = new[] { "RED", "BLUE", "SAND", "LAVA" } },
            new PetKind { Id = 5, Key = "penguin", Name = "PENGUIN", About = "CANNOT FLY. HAS NOT BEEN TOLD.", Gait = Gait.Walk, Nature = Lively, Tall = 0.31f, Speed = 4.0f, Price = 1500, Coats = new[] { "CLASSIC", "CHICK", "PLUM", "ICE" } },
            new PetKind { Id = 6, Key = "robot", Name = "BOLT", About = "FOUND IN A BOX MARKED DO NOT OPEN. RUNS ON KINDNESS AND TWO AA BATTERIES.", Gait = Gait.Walk, Nature = Curious, Tall = 0.30f, Price = 2500, Coats = new[] { "MINT", "RUST", "MIDNIGHT", "CHROME" } },
            new PetKind { Id = 7, Key = "dragon", Name = "DRAGON", About = "BREATHES SMOKE. ON GOOD DAYS A SPARK.", Gait = Gait.Walk, Nature = Lively, Tall = 0.37f, Speed = 5.0f, Price = 6000, Coats = new[] { "LEAF", "EMBER", "FROST", "SHADOW" } },
            new PetKind { Id = 8, Key = "mini", Name = "MINI ME", About = "YOU, BUT SMALL. HAS YOUR COLOR AND ALL YOUR BAD HABITS.", Gait = Gait.Gallop, Nature = Lively, Tall = 0.27f, Speed = 5.4f, Price = 4000, Coats = new[] { "LIKE YOU", "THE OPPOSITE", "GHOSTLY", "GOLD" } },
            new PetKind { Id = 9, Key = "slime", Name = "SLIME", About = "NOBODY KNOWS WHAT IT EATS. IT KNOWS WHAT YOU ATE.", Gait = Gait.Hop, Nature = Curious, Tall = 0.20f, Price = 600, Coats = new[] { "LIME", "BUBBLEGUM", "COLA", "GALAXY" } },
            new PetKind { Id = 10, Key = "ghost", Name = "BOO", About = "WANTS TO SCARE YOU. SAYS SORRY AFTERWARDS.", Gait = Gait.Hover, Nature = Curious, Tall = 0.42f, Need = Stat.AtNight, Many = 100, How = "CATCH 100 FISH AT NIGHT", Coats = new[] { "SHEET", "PEACH", "MINT", "STARS" } },
            new PetKind { Id = 11, Key = "bubble", Name = "GOLDIE", About = "A FISH WHO WANTED TO SEE THE WORLD, AND BROUGHT ITS WATER.", Gait = Gait.Hover, Nature = Lazy, Tall = 0.42f, Need = Stat.SpeciesFound, Many = 60, How = "FIND 60 KINDS OF FISH", Coats = new[] { "GOLD", "KOI", "NEON", "DEEP" } },
            new PetKind { Id = 12, Key = "hedgehog", Name = "HEDGEHOG", About = "ROLLS WHEN IT IS IN A HURRY. PLEASE PET FROM THE FRONT.", Gait = Gait.Walk, Nature = Curious, Tall = 0.20f, Price = 1200, Coats = new[] { "ACORN", "BERRY", "SNOW", "EMBER" } },
            new PetKind { Id = 13, Key = "mushroom", Name = "TOADSTOOL", About = "CAME UP ONE NIGHT AND STARTED WALKING.", Gait = Gait.Hop, Nature = Lazy, Tall = 0.27f, Need = Stat.BellsKnown, Many = 8, How = "RING ALL EIGHT BELLS IN THE TRAINING YARD", Coats = new[] { "RED", "TEAL", "PURPLE", "GLOW" } },
            new PetKind { Id = 14, Key = "duck", Name = "DUCKLING", About = "SAW YOU FIRST. NOW YOU ARE ITS MOTHER.", Gait = Gait.Walk, Nature = Lively, Tall = 0.26f, Speed = 4.2f, Need = Stat.ToyKinds, Many = 6, How = "WIN SIX KINDS OF TOYS FROM THE CLAW", Coats = new[] { "YELLOW", "BROWN", "WHITE", "RUBBER" } },
        };
        /// <summary>Whether somebody has done what it takes. Only for those that cannot be bought.</summary>
        public static bool Earned(PetKind k, Career c) => k.Price == 0 && (k.Need == Stat.Count || c[k.Need] >= k.Many);
        public static PetKind Of(int id) { foreach (var k in All) if (k.Id == id) return k; return null; }
        /// <summary>The pet everybody starts with.</summary>
        public const byte First = 1;
    }
}
