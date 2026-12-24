using System;

namespace Swarm.Simulation
{
    /// <summary>
    /// The special powers of later bugs. Each bug with a power has one countdown, and what it does
    /// depends on how much of it is left.
    /// </summary>
    public sealed class EnemyPowers
    {
        public const float LaserLength = 11f;
        public const float LaserHalfWidth = 0.15f;

        // A laser aims for this long without moving, so the player can step aside.
        private const float LaserAimSeconds = 1f;
        private const float LaserFireSeconds = 0.25f;
        private const float LaserCycleSeconds = 4.5f;
        private const float NestCycleSeconds = 4f;
        private const float GlitchCycleSeconds = 3.5f;

        private const float MinerCycleSeconds = 2.5f;
        private const float CannonCycleSeconds = 3.2f;

        // An exploder stops this close and gives the player this long to leave.
        private const float FuseDistance = 1.9f;
        private const float FuseSeconds = 0.75f;

        // Bugs arrive partly charged, or strong weapons would kill them before they ever did anything.
        private const float FirstCycleShare = 0.4f;

        // Powers only charge this close to the player, so nothing happens out of sight.
        private const float ChargeDistance = 7f;

        // Lasers and nests stop here instead of touching the player.
        private const float StandOffDistance = 5f;

        // Cannons stay out of reach of every blade.
        private const float CannonDistance = 6.2f;
        private const float MinerDistance = 5f;

        // Far enough that a bug never appears on top of the player.
        private const float GlitchDistance = 3f;
        private const int DronesPerLaunch = 2;

        private readonly World world;
        private readonly float[] secondsLeft = new float[World.MaxEnemies];
        private readonly float[] aimX = new float[World.MaxEnemies];
        private readonly float[] aimY = new float[World.MaxEnemies];

        internal EnemyPowers(World world)
        {
            this.world = world;
        }

        /// <summary>True while a laser shows where it is about to fire.</summary>
        public bool IsAiming(int enemy) =>
            world.Kinds[enemy] == EnemyKind.Laser && secondsLeft[enemy] < LaserAimSeconds + LaserFireSeconds;

        /// <summary>True while a laser beam hurts.</summary>
        public bool IsFiring(int enemy) =>
            world.Kinds[enemy] == EnemyKind.Laser && secondsLeft[enemy] < LaserFireSeconds;

        /// <summary>True while an exploder is about to go off.</summary>
        public bool IsFuseLit(int enemy) =>
            world.Kinds[enemy] == EnemyKind.Exploder && secondsLeft[enemy] < FuseSeconds;

        /// <summary>Direction of a laser that is aiming or firing. Its length is 1.</summary>
        public void Aim(int enemy, out float x, out float y)
        {
            x = aimX[enemy];
            y = aimY[enemy];
        }

        /// <summary>True when a bug should not walk closer.</summary>
        internal bool HoldsStill(int enemy, float distance)
        {
            EnemyKind kind = world.Kinds[enemy];
            return IsAiming(enemy)
                || IsFuseLit(enemy)
                || (kind == EnemyKind.Cannon && distance < CannonDistance)
                || ((kind == EnemyKind.Laser || kind == EnemyKind.Nest) && distance < StandOffDistance);
        }

        /// <summary>True when a bug should walk around the player instead of closer.</summary>
        internal bool Circles(int enemy, float distance) =>
            world.Kinds[enemy] == EnemyKind.Miner && distance < MinerDistance;

        /// <summary>Starts the first countdown of a new bug.</summary>
        internal void Begin(int enemy)
        {
            EnemyKind kind = world.Kinds[enemy];
            secondsLeft[enemy] = CycleSeconds(kind) * (kind == EnemyKind.Exploder ? 1f : FirstCycleShare);
        }

        /// <summary>Moves the state of one bug to another index.</summary>
        internal void Move(int from, int to)
        {
            secondsLeft[to] = secondsLeft[from];
            aimX[to] = aimX[from];
            aimY[to] = aimY[from];
        }

        internal void Step(float dt, ref RandomSource random)
        {
            // Drones launched in this step are added after the last index and wait for the next.
            int count = world.Count;
            for (int i = 0; i < count; i++)
            {
                EnemyKind kind = world.Kinds[i];
                if (kind == EnemyKind.Exploder)
                {
                    StepExploder(i, dt);
                    continue;
                }

                if (CycleSeconds(kind) <= 0f || (world.DistanceToPlayer(i) > ChargeDistance && !IsAiming(i)))
                {
                    continue;
                }

                bool wasAiming = IsAiming(i);
                secondsLeft[i] -= dt;
                if (kind == EnemyKind.Laser)
                {
                    StepLaser(i, wasAiming);
                }

                if (secondsLeft[i] > 0f)
                {
                    continue;
                }

                secondsLeft[i] = CycleSeconds(kind);
                if (kind == EnemyKind.Nest)
                {
                    Launch(i);
                }
                else if (kind == EnemyKind.Glitch)
                {
                    Teleport(i, ref random);
                }
                else if (kind == EnemyKind.Miner)
                {
                    world.Hazards.DropMine(world.X[i], world.Y[i]);
                }
                else if (kind == EnemyKind.Cannon)
                {
                    world.Hazards.Fire(world.X[i], world.Y[i]);
                }
            }
        }

        // Zero for bugs without a power.
        private static float CycleSeconds(EnemyKind kind) => kind switch
        {
            EnemyKind.Laser => LaserCycleSeconds,
            EnemyKind.Nest => NestCycleSeconds,
            EnemyKind.Glitch => GlitchCycleSeconds,
            EnemyKind.Miner => MinerCycleSeconds,
            EnemyKind.Cannon => CannonCycleSeconds,
            EnemyKind.Exploder => FuseSeconds,
            _ => 0f,
        };

        // Once lit, the fuse burns even if the player leaves. Killing the bug first stops it.
        private void StepExploder(int enemy, float dt)
        {
            if (!IsFuseLit(enemy) && world.DistanceToPlayer(enemy) > FuseDistance)
            {
                return;
            }

            secondsLeft[enemy] -= dt;
            if (secondsLeft[enemy] <= 0f)
            {
                world.Hazards.Explode(world.X[enemy], world.Y[enemy]);
                world.EnemyHealth[enemy] = 0f;
            }
        }

        private void StepLaser(int enemy, bool wasAiming)
        {
            float dx = world.PlayerX - world.X[enemy];
            float dy = world.PlayerY - world.Y[enemy];
            if (IsAiming(enemy) && !wasAiming)
            {
                float distance = Math.Max(world.DistanceToPlayer(enemy), 1e-4f);
                aimX[enemy] = dx / distance;
                aimY[enemy] = dy / distance;
            }

            if (!IsFiring(enemy))
            {
                return;
            }

            float along = (dx * aimX[enemy]) + (dy * aimY[enemy]);
            float across = Math.Abs((dx * aimY[enemy]) - (dy * aimX[enemy]));
            if (along > 0f && along < LaserLength && across < LaserHalfWidth + World.PlayerRadius)
            {
                world.HurtPlayer();
            }
        }

        private void Launch(int nest)
        {
            // On the side facing the player. From behind, they would push the nest forwards.
            float distance = Math.Max(world.DistanceToPlayer(nest), 1e-4f);
            float towardsX = (world.PlayerX - world.X[nest]) / distance;
            float towardsY = (world.PlayerY - world.Y[nest]) / distance;
            float gap = EnemyStats.Radius(EnemyKind.Nest) + EnemyStats.Radius(EnemyKind.Drone);
            for (int i = 0; i < DronesPerLaunch; i++)
            {
                float side = (i - ((DronesPerLaunch - 1) / 2f)) * gap;
                world.Spawn(
                    EnemyKind.Drone,
                    world.X[nest] + (towardsX * gap) - (towardsY * side),
                    world.Y[nest] + (towardsY * gap) + (towardsX * side));
            }
        }

        private void Teleport(int enemy, ref RandomSource random)
        {
            float angle = random.Next() * 2f * MathF.PI;
            world.Place(
                enemy,
                world.PlayerX + (MathF.Cos(angle) * GlitchDistance),
                world.PlayerY + (MathF.Sin(angle) * GlitchDistance));
            world.EnemyFlash[enemy] = 0.2f;
        }
    }
}
