using Swarm.Simulation;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>Layout and wording of the three cards shown at each upgrade choice.</summary>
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

        /// <summary>One card, in GUI pixels: the origin is the top left of the screen.</summary>
        public static Rect Area(int index, float screenWidth, float screenHeight)
        {
            float unit = Mathf.Min(screenWidth, screenHeight) / 100f;
            float width = 86f * unit;
            float height = 21f * unit;
            float step = height + (3f * unit);

            // A little below the middle, to leave room for the title.
            float top = ((screenHeight - (Upgrades.MaxOffers * step)) / 2f) + (8f * unit);
            return new Rect((screenWidth - width) / 2f, top + (index * step), width, height);
        }

        /// <summary>The card at a screen position, or -1.</summary>
        /// <param name="position">In input pixels: the origin is the bottom left of the screen.</param>
        public static int At(Vector2 position, int count, float screenWidth, float screenHeight)
        {
            var point = new Vector2(position.x, screenHeight - position.y);
            for (int i = 0; i < count; i++)
            {
                if (Area(i, screenWidth, screenHeight).Contains(point))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
