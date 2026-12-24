namespace Swarm.Game
{
    /// <summary>
    /// Lets Space or Enter restart a round only with a fresh press. A key that is still held when
    /// the round ends does not count until it has been released, so it cannot restart at once.
    /// Call <see cref="Step"/> once a frame, so that a release is seen even while the round is still ending.
    /// </summary>
    public sealed class RestartKeyGuard
    {
        private bool blocked;

        /// <summary>Call when the round ends. <paramref name="heldAtDeath"/> says a restart key is down.</summary>
        public void Block(bool heldAtDeath) => blocked = heldAtDeath;

        /// <summary>Returns true in the frame in which a restart key counts as pressed.</summary>
        public bool Step(bool pressedThisFrame, bool heldNow)
        {
            if (!heldNow)
            {
                blocked = false;
            }

            return pressedThisFrame && !blocked;
        }
    }
}
