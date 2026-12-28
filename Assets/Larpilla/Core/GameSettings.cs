using System;

namespace Larpilla
{
    public enum TurnMode : byte { Snap, Smooth, Off }
    public enum MicMode : byte { Open, PushToTalk, Off }
    public enum QualityLevel : byte { Auto, Low, Medium, High }

    /// <summary>Everything a player can change about their own game. Plain data, saved with the profile.</summary>
    [Serializable]
    public class GameSettings
    {
        public TurnMode turnMode = TurnMode.Snap;
        /// <summary>Snap angle in 15 degree steps, or smooth speed in 30 degrees per second.</summary>
        public int turnAmount = 3;
        /// <summary>0..9. Darkens the edge of view with speed.</summary>
        public int vignette = 3;
        /// <summary>-5..5, each step one hundredth. Kept inside the range the host accepts.</summary>
        public int armLength;
        public bool leftHanded, subtitles, reduceFlashes, highContrastText;
        /// <summary>Forgiving line, bites that hook themselves, and a cast without a swing.</summary>
        public bool easyFishing;
        /// <summary>Nobody else is drawn closer than this many decimetres. 0 turns it off.</summary>
        public int personalSpace = 4;
        /// <summary>0..9</summary>
        public int haptics = 6;
        /// <summary>Whether the ghost of your best run comes along.</summary>
        public bool ghost = true;

        public MicMode micMode = MicMode.Open;
        public int voiceVolume = 7, musicVolume = 4, effectsVolume = 8;
        public bool hearOthers = true;

        public QualityLevel quality = QualityLevel.Auto;
        /// <summary>0 lets the headset decide, otherwise 72, 80, 90 or 120.</summary>
        public int refreshRate;
        /// <summary>0..3</summary>
        public int foveation = 2;

        public float TurnDegrees => 15f * Clamp(turnAmount, 1, 6);
        public float TurnSpeed => 30f * Clamp(turnAmount, 1, 6);
        public float ArmScale => 1f + 0.01f * Clamp(armLength, -5, 5);

        public void Clamp()
        {
            turnAmount = Clamp(turnAmount, 1, 6); vignette = Clamp(vignette, 0, 9); armLength = Clamp(armLength, -5, 5); personalSpace = Clamp(personalSpace, 0, 10); haptics = Clamp(haptics, 0, 9);
            voiceVolume = Clamp(voiceVolume, 0, 9); musicVolume = Clamp(musicVolume, 0, 9); effectsVolume = Clamp(effectsVolume, 0, 9); foveation = Clamp(foveation, 0, 3);
            if (refreshRate != 72 && refreshRate != 80 && refreshRate != 90 && refreshRate != 120) refreshRate = 0;
        }
        static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
    }
}
