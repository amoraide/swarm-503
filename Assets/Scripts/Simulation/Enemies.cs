namespace Swarm.Simulation
{
    /// <summary>The bug types. Values index the tables in <see cref="EnemyStats"/>.</summary>
    public enum EnemyKind : byte
    {
        Fast,
        Tough,
        Splitter,

        /// <summary>Teleports to a new side of the player.</summary>
        Glitch,

        /// <summary>Keeps its distance and launches drones.</summary>
        Nest,

        /// <summary>Keeps its distance, aims, then fires a beam.</summary>
        Laser,

        /// <summary>Launched by a nest. Gives no points, or nests could be farmed.</summary>
        Drone,

        /// <summary>Slow until its armour breaks, then fast and dangerous.</summary>
        Armoured,

        /// <summary>Runs up to the player, stops, and explodes a moment later.</summary>
        Exploder,

        /// <summary>Circles the player and drops mines.</summary>
        Miner,

        /// <summary>Keeps far away and fires slow, heavy shots.</summary>
        Cannon,

        /// <summary>Large and slow, with so much health that no weapon kills it at once.</summary>
        Brute,

        /// <summary>Comes in rounds: one, then two, then three. See <see cref="World.StepBoss"/>.</summary>
        Boss,
    }

    /// <summary>Balance numbers for each enemy kind.</summary>
    public static class EnemyStats
    {
        private static readonly float[] Speeds = { 3.4f, 1.7f, 2.1f, 1.8f, 1.6f, 1.9f, 3.4f, 1.6f, 3.0f, 2.8f, 1.7f, 2.0f, 3.5f };
        private static readonly float[] Radii = { 0.30f, 0.55f, 0.40f, 0.36f, 0.58f, 0.42f, 0.20f, 0.52f, 0.38f, 0.40f, 0.55f, 0.60f, 1.10f };
        private static readonly float[] Healths = { 10f, 40f, 22f, 18f, 60f, 30f, 5f, 90f, 20f, 35f, 55f, 160f, 350f };
        private static readonly int[] Points = { 1, 3, 2, 3, 6, 5, 0, 8, 4, 5, 6, 12, 40 };

        /// <summary>World units per second.</summary>
        public static float Speed(EnemyKind kind) => Speeds[(int)kind];

        /// <summary>Collision radius in world units.</summary>
        public static float Radius(EnemyKind kind) => Radii[(int)kind];

        /// <summary>Health at the start of a round.</summary>
        public static float Health(EnemyKind kind) => Healths[(int)kind];

        /// <summary>
        /// The largest share of all its health that a bug can lose in a second, or 0 without a
        /// limit. It keeps big bugs a threat to the strongest builds and changes nothing for weak ones.
        /// </summary>
        public static float MostLossPerSecond(EnemyKind kind) => kind switch
        {
            EnemyKind.Brute => 0.3f,
            EnemyKind.Boss => 0.12f,
            _ => 0f,
        };

        /// <summary>Points for a kill.</summary>
        public static int PointsFor(EnemyKind kind) => Points[(int)kind];
    }
}
