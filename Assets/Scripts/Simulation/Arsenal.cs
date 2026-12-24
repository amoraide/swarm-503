using System;

namespace Swarm.Simulation
{
    /// <summary>
    /// The five automatic weapons. A bug whose health runs out keeps its index until the world
    /// removes it at the end of the step, so indices stay valid while weapons fire.
    /// </summary>
    public sealed class Arsenal
    {
        public const int MaxShots = 64;
        public const int MaxBursts = 16;
        public const float SwordInner = 0.6f;
        public const float LightningShowSeconds = 0.15f;
        public const float BurstShowSeconds = 0.2f;

        /// <summary>The most corners of all lightning bolts: the player and every bug they hit.</summary>
        public const int MaxLightningPoints = (WeaponForms.MaxBolts * WeaponForms.MaxHits) + 1;

        private const float FireballSpread = 0.16f;
        private const float ShotSeconds = 0.9f;
        private const float DroneHomeDistance = 1.3f;
        private const float LightningJump = 3f;

        // Bosses are too heavy for waves, or frequent ones would hold them off for good.
        private const float BossPushShare = 0.25f;

        // The furthest a blade turns between two checks. Fast blades would otherwise skip bugs.
        private const float SwordSweep = 0.12f;

        private readonly World world;
        private readonly float[] shotVelocityX = new float[MaxShots];
        private readonly float[] shotVelocityY = new float[MaxShots];
        private readonly float[] shotSecondsLeft = new float[MaxShots];
        private readonly int[] lightningHits = new int[MaxLightningPoints];
        private readonly int[] droneTargets = new int[WeaponForms.MaxHits];
        private int nextBurst;
        private float fireballWait;
        private float blastWait;
        private float lightningWait;

        internal Arsenal(World world)
        {
            this.world = world;
        }

        public float[] ShotX { get; } = new float[MaxShots];

        public float[] ShotY { get; } = new float[MaxShots];

        public int ShotCount { get; private set; }

        /// <summary>Blades spread evenly around the player.</summary>
        public int SwordCount => HitsOf(UpgradeKind.Sword);

        /// <summary>Angle of the first blade, in radians.</summary>
        public float SwordAngle { get; private set; }

        /// <summary>Distance from the player to the tip of a blade.</summary>
        public float SwordReach => StatsOf(UpgradeKind.Sword).Reach;

        public float[] DroneX { get; } = new float[WeaponForms.MaxHits];

        public float[] DroneY { get; } = new float[WeaponForms.MaxHits];

        public int DroneCount { get; private set; }

        /// <summary>Current radius of the ring, or zero when there is none.</summary>
        public float BlastRadius { get; private set; }

        public float BlastReach => StatsOf(UpgradeKind.Blast).Reach;

        /// <summary>Lightning corners. The first is the player.</summary>
        public float[] LightningX { get; } = new float[MaxLightningPoints];

        public float[] LightningY { get; } = new float[MaxLightningPoints];

        /// <summary>For each corner, the one that its bolt came from.</summary>
        public int[] LightningFrom { get; } = new int[MaxLightningPoints];

        public int LightningPoints { get; private set; }

        /// <summary>Seconds that the last lightning stays visible.</summary>
        public float LightningSecondsLeft { get; private set; }

        /// <summary>Where shots exploded. The newest replace the oldest.</summary>
        public float[] BurstX { get; } = new float[MaxBursts];

        public float[] BurstY { get; } = new float[MaxBursts];

        /// <summary>Seconds that each explosion stays visible. Zero or less when there is none.</summary>
        public float[] BurstSecondsLeft { get; } = new float[MaxBursts];

        /// <summary>The numbers of a weapon now, without the growth that all weapons share.</summary>
        public WeaponStats StatsOf(UpgradeKind weapon) =>
            WeaponForms.Stats(weapon, world.Upgrades.FormOf(weapon), LevelOf(weapon));

        /// <summary>
        /// Damage of one hit. For the sword and drones, damage per second of contact at the
        /// normal fire rate.
        /// </summary>
        public float DamageOf(UpgradeKind weapon) =>
            LevelOf(weapon) == 0 ? 0f : StatsOf(weapon).Damage * world.WeaponPower;

        /// <summary>Shots, blades or drones at once, or the most bugs that all lightning bolts hit.</summary>
        public int HitsOf(UpgradeKind weapon)
        {
            WeaponStats stats = StatsOf(weapon);
            return LevelOf(weapon) == 0 ? 0 : stats.Hits * Math.Max(1, stats.Bolts);
        }

        /// <param name="dt">Step length in seconds.</param>
        /// <param name="rate">Fire rate, where 1 is normal.</param>
        internal void Step(float dt, float rate)
        {
            StepFireball(dt, rate);
            StepShots(dt);
            StepSword(dt, rate);
            StepBlast(dt, rate);
            StepLightning(dt, rate);
            StepDrones(dt, rate);
        }

        private int LevelOf(UpgradeKind weapon) => world.Upgrades.LevelOf(weapon);

        private void StepFireball(float dt, float rate)
        {
            fireballWait -= dt * rate;
            if (LevelOf(UpgradeKind.Fireball) == 0 || fireballWait > 0f)
            {
                return;
            }

            WeaponStats stats = StatsOf(UpgradeKind.Fireball);
            int target = world.Nearest(world.PlayerX, world.PlayerY, stats.Reach);
            if (target < 0)
            {
                return;
            }

            fireballWait = stats.Seconds;
            float aim = MathF.Atan2(world.Y[target] - world.PlayerY, world.X[target] - world.PlayerX);
            for (int i = 0; i < stats.Hits; i++)
            {
                FireShot(aim + ((i - ((stats.Hits - 1) / 2f)) * FireballSpread), stats.Speed);
            }
        }

        private void FireShot(float angle, float speed)
        {
            if (ShotCount >= MaxShots)
            {
                return;
            }

            ShotX[ShotCount] = world.PlayerX;
            ShotY[ShotCount] = world.PlayerY;
            shotVelocityX[ShotCount] = MathF.Cos(angle) * speed;
            shotVelocityY[ShotCount] = MathF.Sin(angle) * speed;
            shotSecondsLeft[ShotCount] = ShotSeconds;
            ShotCount++;
        }

        private void StepShots(float dt)
        {
            for (int i = 0; i < MaxBursts; i++)
            {
                BurstSecondsLeft[i] -= dt;
            }

            WeaponStats stats = StatsOf(UpgradeKind.Fireball);
            float damage = DamageOf(UpgradeKind.Fireball);
            for (int i = ShotCount - 1; i >= 0; i--)
            {
                ShotX[i] += shotVelocityX[i] * dt;
                ShotY[i] += shotVelocityY[i] * dt;
                shotSecondsLeft[i] -= dt;
                int hit = world.FirstTouching(ShotX[i], ShotY[i], stats.Size);
                if (hit >= 0 && stats.Splash > 0f)
                {
                    Explode(ShotX[i], ShotY[i], stats.Splash, damage);
                }
                else if (hit >= 0)
                {
                    world.DamageEnemy(hit, damage);
                }

                if (hit >= 0 || shotSecondsLeft[i] <= 0f)
                {
                    RemoveShot(i);
                }
            }
        }

        private void Explode(float x, float y, float radius, float damage)
        {
            for (int i = 0; i < world.Count; i++)
            {
                if (world.IsTouching(i, x, y, radius))
                {
                    world.DamageEnemy(i, damage);
                }
            }

            BurstX[nextBurst] = x;
            BurstY[nextBurst] = y;
            BurstSecondsLeft[nextBurst] = BurstShowSeconds;
            nextBurst = (nextBurst + 1) % MaxBursts;
        }

        private void RemoveShot(int index)
        {
            ShotCount--;
            ShotX[index] = ShotX[ShotCount];
            ShotY[index] = ShotY[ShotCount];
            shotVelocityX[index] = shotVelocityX[ShotCount];
            shotVelocityY[index] = shotVelocityY[ShotCount];
            shotSecondsLeft[index] = shotSecondsLeft[ShotCount];
        }

        // Damage is per second of contact, so no bug needs to remember which swing hit it.
        private void StepSword(float dt, float rate)
        {
            WeaponStats stats = StatsOf(UpgradeKind.Sword);
            float turn = stats.Speed * rate * dt;
            int checks = Math.Max(1, (int)MathF.Ceiling(turn / SwordSweep));
            float damage = DamageOf(UpgradeKind.Sword) * rate * dt / checks;
            int blades = SwordCount;
            for (int check = 0; check < checks; check++)
            {
                SwordAngle = (SwordAngle + (turn / checks)) % (2f * MathF.PI);
                for (int blade = 0; blade < blades; blade++)
                {
                    Cut(SwordAngle + (blade * 2f * MathF.PI / blades), stats.Reach, stats.Size, damage);
                }
            }
        }

        private void Cut(float angle, float reach, float halfWidth, float damage)
        {
            float alongX = MathF.Cos(angle);
            float alongY = MathF.Sin(angle);
            for (int i = 0; i < world.Count; i++)
            {
                // The closest point of the blade to the bug.
                float along = ((world.X[i] - world.PlayerX) * alongX) + ((world.Y[i] - world.PlayerY) * alongY);
                along = Math.Clamp(along, SwordInner, reach);
                if (world.IsTouching(i, world.PlayerX + (alongX * along), world.PlayerY + (alongY * along), halfWidth))
                {
                    world.DamageEnemy(i, damage);
                }
            }
        }

        // Each drone flies at a different bug near the player, and waits by the player if there is
        // none.
        private void StepDrones(float dt, float rate)
        {
            WeaponStats stats = StatsOf(UpgradeKind.Drones);
            int wanted = HitsOf(UpgradeKind.Drones);
            for (; DroneCount < wanted; DroneCount++)
            {
                DroneX[DroneCount] = world.PlayerX;
                DroneY[DroneCount] = world.PlayerY;
            }

            // Evolving can leave fewer drones.
            DroneCount = wanted;

            float damage = DamageOf(UpgradeKind.Drones) * rate * dt;
            for (int drone = 0; drone < DroneCount; drone++)
            {
                int target = world.Nearest(DroneX[drone], DroneY[drone], stats.Reach, droneTargets.AsSpan(0, drone));
                bool hunting = target >= 0 && world.DistanceToPlayer(target) < stats.Reach;
                droneTargets[drone] = hunting ? target : -1;
                if (hunting)
                {
                    FlyDrone(drone, world.X[target], world.Y[target], stats.Speed * dt);
                    if (world.IsTouching(target, DroneX[drone], DroneY[drone], stats.Size))
                    {
                        world.DamageEnemy(target, damage);
                    }
                }
                else
                {
                    float angle = drone * 2f * MathF.PI / DroneCount;
                    FlyDrone(
                        drone,
                        world.PlayerX + (MathF.Cos(angle) * DroneHomeDistance),
                        world.PlayerY + (MathF.Sin(angle) * DroneHomeDistance),
                        stats.Speed * dt);
                }
            }
        }

        private void FlyDrone(int drone, float toX, float toY, float furthest)
        {
            float dx = toX - DroneX[drone];
            float dy = toY - DroneY[drone];
            float distance = MathF.Sqrt((dx * dx) + (dy * dy));
            float share = Math.Min(1f, furthest / Math.Max(distance, 1e-4f));
            DroneX[drone] += dx * share;
            DroneY[drone] += dy * share;
        }

        private void StepBlast(float dt, float rate)
        {
            if (LevelOf(UpgradeKind.Blast) == 0)
            {
                return;
            }

            WeaponStats stats = StatsOf(UpgradeKind.Blast);
            blastWait -= dt * rate;
            float inner = BlastRadius;
            if (inner <= 0f && blastWait > 0f)
            {
                return;
            }

            if (inner <= 0f)
            {
                blastWait = stats.Seconds;
            }

            // Each bug is hit once, by the step in which the ring passes it.
            float outer = inner + (stats.Speed * dt);
            float damage = DamageOf(UpgradeKind.Blast);

            // Faster waves push less, or attack speed could hold every bug away for good.
            float push = stats.Push / rate;
            for (int i = 0; i < world.Count; i++)
            {
                float distance = world.DistanceToPlayer(i);
                if (distance >= inner && distance < outer)
                {
                    world.DamageEnemy(i, damage);
                    world.PushAway(i, push * (world.Kinds[i] == EnemyKind.Boss ? BossPushShare : 1f), distance);
                }
            }

            BlastRadius = outer < stats.Reach ? outer : 0f;
        }

        private void StepLightning(float dt, float rate)
        {
            LightningSecondsLeft = Math.Max(0f, LightningSecondsLeft - dt);
            lightningWait -= dt * rate;
            if (LevelOf(UpgradeKind.Lightning) == 0 || lightningWait > 0f)
            {
                return;
            }

            WeaponStats stats = StatsOf(UpgradeKind.Lightning);
            float damage = DamageOf(UpgradeKind.Lightning);
            bool heavy = world.Upgrades.FormOf(UpgradeKind.Lightning) == WeaponForm.Thunderbolt;
            int corner = 0;
            for (int bolt = 0; bolt < stats.Bolts; bolt++)
            {
                float x = world.PlayerX;
                float y = world.PlayerY;
                float range = stats.Reach;
                int from = 0;
                for (int hit = 0; hit < stats.Hits; hit++)
                {
                    // Bolts spread over the crowd. With no new bug to start at, they strike again.
                    ReadOnlySpan<int> struck = lightningHits.AsSpan(0, corner);
                    int target = LightningTarget(heavy && hit == 0, x, y, range, struck);
                    if (target < 0 && hit == 0)
                    {
                        target = LightningTarget(heavy, x, y, range, default);
                    }

                    if (target < 0)
                    {
                        break;
                    }

                    lightningHits[corner++] = target;
                    x = LightningX[corner] = world.X[target];
                    y = LightningY[corner] = world.Y[target];
                    LightningFrom[corner] = from;
                    from = corner;
                    world.DamageEnemy(target, damage);
                    range = LightningJump;
                }
            }

            if (corner > 0)
            {
                LightningX[0] = world.PlayerX;
                LightningY[0] = world.PlayerY;
                LightningPoints = corner + 1;
                LightningSecondsLeft = LightningShowSeconds;
                lightningWait = stats.Seconds;
            }
        }

        // Thunderbolts pick the bug with the most health, and all others the closest.
        private int LightningTarget(bool healthiest, float x, float y, float range, ReadOnlySpan<int> skip) =>
            healthiest ? world.Healthiest(range, skip) : world.Nearest(x, y, range, skip);
    }
}
