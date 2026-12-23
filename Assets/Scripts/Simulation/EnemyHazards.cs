using System;

namespace Swarm.Simulation
{
    /// <summary>
    /// What bugs leave in the world: heavy shots, mines and explosions. Sizes never grow during a
    /// round, so what the player learns about safe distances stays true. Only the damage grows.
    /// </summary>
    public sealed class EnemyHazards
    {
        public const int MaxShots = 32;
        public const int MaxMines = 32;
        public const int MaxBlasts = 8;
        public const float ShotRadius = 0.32f;
        public const float MineRadius = 0.3f;
        public const float BlastRadius = 2.3f;
        public const float BlastShowSeconds = 0.25f;

        // Slower than the player, so a shot can always be outrun.
        private const float ShotSpeed = 3.8f;
        private const float ShotSeconds = 4f;

        // A mine cannot hurt at first, so it never goes off before it was seen.
        private const float MineArmSeconds = 0.8f;
        private const float MineSeconds = 14f;

        private readonly World world;
        private readonly float[] shotVelocityX = new float[MaxShots];
        private readonly float[] shotVelocityY = new float[MaxShots];
        private readonly float[] shotSecondsLeft = new float[MaxShots];
        private readonly float[] mineSecondsLeft = new float[MaxMines];
        private int nextBlast;

        internal EnemyHazards(World world)
        {
            this.world = world;
        }

        public float[] ShotX { get; } = new float[MaxShots];

        public float[] ShotY { get; } = new float[MaxShots];

        public int ShotCount { get; private set; }

        public float[] MineX { get; } = new float[MaxMines];

        public float[] MineY { get; } = new float[MaxMines];

        public int MineCount { get; private set; }

        /// <summary>Where bugs exploded. The newest replace the oldest.</summary>
        public float[] BlastX { get; } = new float[MaxBlasts];

        public float[] BlastY { get; } = new float[MaxBlasts];

        /// <summary>Seconds that each explosion stays visible. Zero or less when there is none.</summary>
        public float[] BlastSecondsLeft { get; } = new float[MaxBlasts];

        /// <summary>False for the moment after a mine was dropped, when it is still safe.</summary>
        public bool IsArmed(int mine) => mineSecondsLeft[mine] < MineSeconds - MineArmSeconds;

        /// <summary>Fires a heavy shot at where the player is now.</summary>
        internal void Fire(float x, float y)
        {
            if (ShotCount >= MaxShots)
            {
                return;
            }

            float dx = world.PlayerX - x;
            float dy = world.PlayerY - y;
            float distance = Math.Max(MathF.Sqrt((dx * dx) + (dy * dy)), 1e-4f);
            ShotX[ShotCount] = x;
            ShotY[ShotCount] = y;
            shotVelocityX[ShotCount] = dx / distance * ShotSpeed;
            shotVelocityY[ShotCount] = dy / distance * ShotSpeed;
            shotSecondsLeft[ShotCount] = ShotSeconds;
            ShotCount++;
        }

        internal void DropMine(float x, float y)
        {
            if (MineCount >= MaxMines)
            {
                return;
            }

            MineX[MineCount] = x;
            MineY[MineCount] = y;
            mineSecondsLeft[MineCount] = MineSeconds;
            MineCount++;
        }

        /// <summary>Hurts the player if close, and leaves an explosion to draw.</summary>
        internal void Explode(float x, float y)
        {
            BlastX[nextBlast] = x;
            BlastY[nextBlast] = y;
            BlastSecondsLeft[nextBlast] = BlastShowSeconds;
            nextBlast = (nextBlast + 1) % MaxBlasts;
            if (Touches(x, y, BlastRadius))
            {
                world.HurtPlayer(World.HitFactor(EnemyKind.Exploder));
            }
        }

        internal void Step(float dt)
        {
            for (int i = 0; i < MaxBlasts; i++)
            {
                BlastSecondsLeft[i] -= dt;
            }

            StepShots(dt);
            StepMines(dt);
        }

        private bool Touches(float x, float y, float radius)
        {
            float dx = world.PlayerX - x;
            float dy = world.PlayerY - y;
            float reach = radius + World.PlayerRadius;
            return (dx * dx) + (dy * dy) < reach * reach;
        }

        private void StepShots(float dt)
        {
            for (int i = ShotCount - 1; i >= 0; i--)
            {
                ShotX[i] += shotVelocityX[i] * dt;
                ShotY[i] += shotVelocityY[i] * dt;
                shotSecondsLeft[i] -= dt;
                bool hit = Touches(ShotX[i], ShotY[i], ShotRadius);
                if (hit)
                {
                    world.HurtPlayer(World.HitFactor(EnemyKind.Cannon));
                }

                if (hit || shotSecondsLeft[i] <= 0f)
                {
                    ShotCount--;
                    ShotX[i] = ShotX[ShotCount];
                    ShotY[i] = ShotY[ShotCount];
                    shotVelocityX[i] = shotVelocityX[ShotCount];
                    shotVelocityY[i] = shotVelocityY[ShotCount];
                    shotSecondsLeft[i] = shotSecondsLeft[ShotCount];
                }
            }
        }

        private void StepMines(float dt)
        {
            for (int i = MineCount - 1; i >= 0; i--)
            {
                mineSecondsLeft[i] -= dt;
                bool hit = IsArmed(i) && Touches(MineX[i], MineY[i], MineRadius);
                if (hit)
                {
                    world.HurtPlayer(World.HitFactor(EnemyKind.Miner));
                }

                if (hit || mineSecondsLeft[i] <= 0f)
                {
                    MineCount--;
                    MineX[i] = MineX[MineCount];
                    MineY[i] = MineY[MineCount];
                    mineSecondsLeft[i] = mineSecondsLeft[MineCount];
                }
            }
        }
    }
}
