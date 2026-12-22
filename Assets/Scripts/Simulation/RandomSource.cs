namespace Swarm.Simulation
{
    /// <summary>
    /// Small seeded generator (xorshift32). The same seed replays the same round on every
    /// platform, which System.Random does not promise.
    /// </summary>
    public struct RandomSource
    {
        private uint state;

        public RandomSource(uint seed)
        {
            // Xorshift never leaves zero, so zero is not a usable seed.
            state = seed == 0 ? 1u : seed;
        }

        /// <summary>Returns a value from 0 (included) to 1 (excluded).</summary>
        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFFFF) / (float)0x1000000;
        }
    }
}
