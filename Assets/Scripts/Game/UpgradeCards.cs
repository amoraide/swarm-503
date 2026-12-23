using Swarm.Simulation;

namespace Swarm.Game
{
    /// <summary>Wording of the cards shown at each upgrade choice.</summary>
    public static class UpgradeCards
    {
        private static readonly string[] Names =
        {
            "Fireball", "Sword", "Blast", "Lightning", "Drones", "Attack speed", "Move speed",
        };

        private static readonly string[] Descriptions =
        {
            "Shoots the nearest bug",
            "Swings around you",
            "A wave that hits and pushes back",
            "Jumps from bug to bug",
            "Hunt bugs on their own",
            "Every weapon works 15% faster",
            "You move 8% faster",
        };

        public static string Name(UpgradeKind kind) => Names[(int)kind];

        public static string Description(UpgradeKind kind) => Descriptions[(int)kind];
    }
}
