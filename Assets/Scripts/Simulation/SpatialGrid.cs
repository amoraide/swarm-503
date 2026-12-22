using System;

namespace Swarm.Simulation
{
    /// <summary>
    /// Buckets enemies into square cells around the player, so each enemy is compared with its
    /// neighbours only and not with the whole swarm. Each cell is a linked list held in arrays.
    /// </summary>
    internal sealed class SpatialGrid
    {
        public const int None = -1;

        // Cells must be at least as wide as the largest enemy that is pushed apart (so not a
        // boss), or overlaps would be missed.
        private const float CellSize = 1.2f;
        private const int Size = 64;

        private readonly int[] first = new int[Size * Size];
        private readonly int[] next;
        private readonly int[] cellOf;

        public SpatialGrid(int capacity)
        {
            next = new int[capacity];
            cellOf = new int[capacity];
        }

        public static int Column(int cell) => cell % Size;

        public static int Row(int cell) => cell / Size;

        /// <summary>Clamps a column or row number to the grid.</summary>
        public static int Clamp(int index) => Math.Clamp(index, 0, Size - 1);

        /// <summary>Rebuilds the grid. Enemies beyond the edge go in the nearest edge cell.</summary>
        public void Rebuild(float[] x, float[] y, int count, float centreX, float centreY)
        {
            Array.Fill(first, None);
            float left = centreX - (Size * CellSize / 2f);
            float bottom = centreY - (Size * CellSize / 2f);
            for (int i = 0; i < count; i++)
            {
                int column = Clamp((int)((x[i] - left) / CellSize));
                int row = Clamp((int)((y[i] - bottom) / CellSize));
                int cell = (row * Size) + column;
                cellOf[i] = cell;
                next[i] = first[cell];
                first[cell] = i;
            }
        }

        public int CellOf(int enemy) => cellOf[enemy];

        /// <summary>First enemy in a cell, or <see cref="None"/>.</summary>
        public int First(int column, int row) => first[(row * Size) + column];

        /// <summary>The enemy after this one in the same cell, or <see cref="None"/>.</summary>
        public int Next(int enemy) => next[enemy];
    }
}
