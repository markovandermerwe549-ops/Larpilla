using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>Every machine in the arcade. The numbers are saved and sent, so new ones go at the end.</summary>
    public enum MachineId : byte { Hoops, Bonk, Arms, Bricks, Eel, Beat, Claw, Count }

    /// <summary>What happens at a machine. Everybody near it hears about it.</summary>
    public enum MachineAct : byte { Begin, Busy, Move, Score, End }

    /// <summary>What can be played on the roof, and how many keys each has.</summary>
    public enum Instrument : byte { Drums, Xylophone, Piano, Gong, Count }

    /// <summary>What all machines have in common: names, how good a score is, and what it pays.</summary>
    public static class Machines
    {
        public readonly struct Facts
        {
            public readonly string Name, How, Unit;
            /// <summary>A decent score, a very good one, and more than anybody can reach.</summary>
            public readonly int Decent, Great, Most;
            /// <summary>One game takes at least this many seconds.</summary>
            public readonly float Shortest;
            public Facts(string name, string how, string unit, int decent, int great, int most, float shortest) { Name = name; How = how; Unit = unit; Decent = decent; Great = great; Most = most; Shortest = shortest; }
        }
        static readonly Facts[] all =
        {
            new Facts("HOT HOOPS", "GRAB A BALL AND THROW. A CLEAN SHOT IS WORTH MORE. THE LAST TEN SECONDS COUNT TWICE.", "POINTS", 30, 80, 400, 40f),
            new Facts("BONK A CRAB", "BONK THE CRABS WITH YOUR HANDS. HELMETS NEED TWO. NEVER BONK THE CHICK.", "POINTS", 350, 900, 1700, 35f),
            new Facts("TEST YOUR ARMS", "HIT THE PAD AS HARD AS YOU CAN. THE BELL IS AT 700.", "POINTS", 400, 700, 1000, 0.5f),
            new Facts("BRICK BONK", "SLIDE THE HANDLE. KEEP THE BALL UP. BREAK EVERY BRICK.", "POINTS", 300, 1000, 60000, 5f),
            new Facts("HUNGRY EEL", "PUSH THE STICK. EAT THE SHRIMPS. DO NOT BITE YOURSELF.", "SHRIMPS", 10, 30, 340, 3f),
            new Facts("APE BEAT", "HIT THE DRUMS WHEN THE NOTES LAND ON THEM.", "POINTS", 8000, 24000, 70000, 40f),
            new Facts("THE CLAW", "STEER, LOOK DOWN, AND DROP IT RIGHT IN THE MIDDLE. NO LUCK IN THERE.", "TOYS", 1, 3, 3, 8f),
        };
        public static Facts Of(MachineId m) => all[(int)m];
        public static int Count => (int)MachineId.Count;
        /// <summary>Eight of each kind at the most. The number of a machine says what it is, so nobody has to be told.</summary>
        public const int Each = 8; public static int Index(MachineId kind, int which) => (int)kind * Each + which; public static MachineId KindOf(int index) => (MachineId)(index / Each); public static bool Exists(int index) => index >= 0 && index < Count * Each;
        public static int Keys(Instrument i) => i switch { Instrument.Drums => 6, Instrument.Xylophone => 15, Instrument.Piano => 25, Instrument.Gong => 1, _ => 0 };

        /// <summary>LarpBux for one game. Playing at all pays a little, playing well pays more, and it levels off: nobody gets rich on one machine.</summary>
        public static int Pay(MachineId m, int score)
        {
            if (score <= 0) return 0; var f = Of(m); float k = score <= f.Decent ? 0.5f * score / f.Decent : 0.5f + 0.5f * Mathf.Clamp01((score - f.Decent) / (float)(f.Great - f.Decent)); return Mathf.Max(1, Mathf.RoundToInt(k * (m == MachineId.Arms ? 6f : 24f)));
        }
        /// <summary>0 nothing special, 1 decent, 2 great.</summary>
        public static int Grade(MachineId m, int score) { var f = Of(m); return score >= f.Great ? 2 : score >= f.Decent ? 1 : 0; }
        /// <summary>Whether a score somebody reports can be true at all, given how long they played.</summary>
        public static bool Believable(MachineId m, int score, float seconds) => m < MachineId.Count && score >= 0 && score <= Of(m).Most && seconds >= Of(m).Shortest * 0.8f;
    }
}
