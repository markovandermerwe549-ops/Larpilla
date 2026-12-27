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
        /// <summary>Menus, messages and anything else meant only for the wearer. Mirrors and the camera never show it.</summary>
        public const int Private = 12;
        /// <summary>Cardboard to shoot at. Bullets meet it, hands do not.</summary>
        public const int Target = 13;
        /// <summary>What a mirror or the camera leaves out.</summary>
        public const int Unseen = 1 << Stage | 1 << Private;
        /// <summary>What hands and bodies stop against.</summary>
        public const int Solid = 1 | 1 << Block;
    }
}
