namespace Larpilla
{
    /// <summary>Physics layers. The project builder names them and sets which ones meet.</summary>
    public static class Layers
    {
        /// <summary>Balls and small things: they bump into the world and get shoved by hands, but never hold a player up.</summary>
        public const int Loose = 8;
        /// <summary>Kinematic hands and torso. They only meet loose things.</summary>
        public const int Body = 9;
        /// <summary>Crates, ramps and other toys you can climb while nobody is holding them.</summary>
        public const int Block = 10;
        /// <summary>The opening titles. While they run, the camera draws nothing else.</summary>
        public const int Stage = 11;
        /// <summary>What hands and bodies stop against.</summary>
        public const int Solid = 1 | 1 << Block;
    }
}
