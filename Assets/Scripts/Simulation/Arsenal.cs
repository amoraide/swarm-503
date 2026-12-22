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
        public const float ShotRadius = 0.14f;
        public const float SwordInner = 0.6f;
        public const float SwordHalfWidth = 0.12f;
        public const float DroneRadius = 0.22f;
        public const float LightningShowSeconds = 0.15f;

        /// <summary>Corners in the longest lightning path: the player and every bug it hits.</summary>
        public const int MaxLightningPoints = Upgrades.MaxLevel + 3;

        private const float FireballSeconds = 0.55f;
        private const float FireballRange = 9f;
        private const float FireballSpread = 0.16f;
        private const float ShotSpeed = 12f;
        private const float ShotSeconds = 0.9f;
        private const float SwordTurn = 4.5f;
        private const float DroneSpeed = 6.5f;
        private const float DroneRange = 7f;
        private const float DroneHomeDistance = 1.3f;
        private const float BlastSeconds = 3f;
        private const float BlastSpeed = 9f;
        private const float BlastPush = 0.7f;
        private const float LightningSeconds = 1.4f;
        private const float LightningRange = 6f;
        private const float LightningJump = 3f;

        private readonly World world;
        private readonly float[] shotVelocityX = new float[MaxShots];
        private readonly float[] shotVelocityY = new float[MaxShots];
        private readonly float[] shotSecondsLeft = new float[MaxShots];
        private readonly int[] lightningHits = new int[MaxLightningPoints];
        private readonly int[] droneTargets = new int[Upgrades.MaxLevel];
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
        public float SwordReach => 1.9f + (0.15f * LevelOf(UpgradeKind.Sword));

        public float[] DroneX { get; } = new float[Upgrades.MaxLevel];

        public float[] DroneY { get; } = new float[Upgrades.MaxLevel];

        public int DroneCount { get; private set; }

        /// <summary>Current radius of the ring, or zero when there is none.</summary>
        public float BlastRadius { get; private set; }

        public float BlastReach => 2.8f + (0.4f * LevelOf(UpgradeKind.Blast));

        /// <summary>Lightning corners, starting at the player.</summary>
        public float[] LightningX { get; } = new float[MaxLightningPoints];

        public float[] LightningY { get; } = new float[MaxLightningPoints];

        public int LightningPoints { get; private set; }

        /// <summary>Seconds that the last lightning stays visible.</summary>
        public float LightningSecondsLeft { get; private set; }

        /// <summary>
        /// Damage of one hit. For the sword and drones, damage per second of contact at the
        /// normal fire rate.
        /// </summary>
        public float DamageOf(UpgradeKind weapon)
        {
            int level = LevelOf(weapon);
            float damage = weapon switch
            {
                UpgradeKind.Fireball => 8f + (2f * level),
                UpgradeKind.Sword => 90f + (25f * level),
                UpgradeKind.Blast => 8f + (4f * level),
                UpgradeKind.Lightning => 10f + (3f * level),
                UpgradeKind.Drones => 30f + (8f * level),
                _ => 0f,
            };
            return damage * world.WeaponPower;
        }

        /// <summary>Shots, blades or drones at once, or the most bugs that one lightning hits.</summary>
        public int HitsOf(UpgradeKind weapon)
        {
            int level = LevelOf(weapon);
            return weapon switch
            {
                UpgradeKind.Fireball => 1 + (level / 2),
                UpgradeKind.Sword => (level + 1) / 2,
                UpgradeKind.Lightning => level + 2,
                UpgradeKind.Drones => level,
                _ => 1,
            };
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
            int level = LevelOf(UpgradeKind.Fireball);
            fireballWait -= dt * rate;
            if (level == 0 || fireballWait > 0f)
            {
                return;
            }

            int target = world.Nearest(world.PlayerX, world.PlayerY, FireballRange);
            if (target < 0)
            {
                return;
            }

            fireballWait = FireballSeconds;
            float aim = MathF.Atan2(world.Y[target] - world.PlayerY, world.X[target] - world.PlayerX);
            int shots = HitsOf(UpgradeKind.Fireball);
            for (int i = 0; i < shots; i++)
            {
                FireShot(aim + ((i - ((shots - 1) / 2f)) * FireballSpread));
            }
        }

        private void FireShot(float angle)
        {
            if (ShotCount >= MaxShots)
            {
                return;
            }

            ShotX[ShotCount] = world.PlayerX;
            ShotY[ShotCount] = world.PlayerY;
            shotVelocityX[ShotCount] = MathF.Cos(angle) * ShotSpeed;
            shotVelocityY[ShotCount] = MathF.Sin(angle) * ShotSpeed;
            shotSecondsLeft[ShotCount] = ShotSeconds;
            ShotCount++;
        }

        private void StepShots(float dt)
        {
            float damage = DamageOf(UpgradeKind.Fireball);
            for (int i = ShotCount - 1; i >= 0; i--)
            {
                ShotX[i] += shotVelocityX[i] * dt;
                ShotY[i] += shotVelocityY[i] * dt;
                shotSecondsLeft[i] -= dt;
                int hit = world.FirstTouching(ShotX[i], ShotY[i], ShotRadius);
                if (hit >= 0)
                {
                    world.DamageEnemy(hit, damage);
                }

                if (hit >= 0 || shotSecondsLeft[i] <= 0f)
                {
                    RemoveShot(i);
                }
            }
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
            SwordAngle = (SwordAngle + (SwordTurn * rate * dt)) % (2f * MathF.PI);
            float damage = DamageOf(UpgradeKind.Sword) * rate * dt;
            for (int blade = 0; blade < SwordCount; blade++)
            {
                float angle = SwordAngle + (blade * 2f * MathF.PI / SwordCount);
                float alongX = MathF.Cos(angle);
                float alongY = MathF.Sin(angle);
                for (int i = 0; i < world.Count; i++)
                {
                    // The closest point of the blade to the bug.
                    float along = ((world.X[i] - world.PlayerX) * alongX) + ((world.Y[i] - world.PlayerY) * alongY);
                    along = Math.Clamp(along, SwordInner, SwordReach);
                    float x = world.PlayerX + (alongX * along);
                    float y = world.PlayerY + (alongY * along);
                    if (world.IsTouching(i, x, y, SwordHalfWidth))
                    {
                        world.DamageEnemy(i, damage);
                    }
                }
            }
        }

        // Each drone flies at a different bug near the player, and waits by the player if there is
        // none.
        private void StepDrones(float dt, float rate)
        {
            int level = LevelOf(UpgradeKind.Drones);
            for (; DroneCount < level; DroneCount++)
            {
                DroneX[DroneCount] = world.PlayerX;
                DroneY[DroneCount] = world.PlayerY;
            }

            float damage = DamageOf(UpgradeKind.Drones) * rate * dt;
            for (int drone = 0; drone < DroneCount; drone++)
            {
                int target = world.Nearest(DroneX[drone], DroneY[drone], DroneRange, droneTargets.AsSpan(0, drone));
                bool hunting = target >= 0 && world.DistanceToPlayer(target) < DroneRange;
                droneTargets[drone] = hunting ? target : -1;
                if (hunting)
                {
                    FlyDrone(drone, world.X[target], world.Y[target], dt);
                    if (world.IsTouching(target, DroneX[drone], DroneY[drone], DroneRadius))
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
                        dt);
                }
            }
        }

        private void FlyDrone(int drone, float toX, float toY, float dt)
        {
            float dx = toX - DroneX[drone];
            float dy = toY - DroneY[drone];
            float distance = MathF.Sqrt((dx * dx) + (dy * dy));
            float share = Math.Min(1f, DroneSpeed * dt / Math.Max(distance, 1e-4f));
            DroneX[drone] += dx * share;
            DroneY[drone] += dy * share;
        }

        private void StepBlast(float dt, float rate)
        {
            int level = LevelOf(UpgradeKind.Blast);
            if (level == 0)
            {
                return;
            }

            blastWait -= dt * rate;
            float inner = BlastRadius;
            if (inner <= 0f && blastWait > 0f)
            {
                return;
            }

            if (inner <= 0f)
            {
                blastWait = BlastSeconds;
            }

            // Each bug is hit once, by the step in which the ring passes it.
            float outer = inner + (BlastSpeed * dt);
            float damage = DamageOf(UpgradeKind.Blast);
            for (int i = 0; i < world.Count; i++)
            {
                float distance = world.DistanceToPlayer(i);
                if (distance >= inner && distance < outer)
                {
                    world.DamageEnemy(i, damage);
                    world.PushAway(i, BlastPush, distance);
                }
            }

            BlastRadius = outer < BlastReach ? outer : 0f;
        }

        private void StepLightning(float dt, float rate)
        {
            int level = LevelOf(UpgradeKind.Lightning);
            LightningSecondsLeft = Math.Max(0f, LightningSecondsLeft - dt);
            lightningWait -= dt * rate;
            if (level == 0 || lightningWait > 0f)
            {
                return;
            }

            float x = world.PlayerX;
            float y = world.PlayerY;
            float range = LightningRange;
            int hits = 0;
            while (hits < HitsOf(UpgradeKind.Lightning))
            {
                int target = world.Nearest(x, y, range, lightningHits.AsSpan(0, hits));
                if (target < 0)
                {
                    break;
                }

                lightningHits[hits++] = target;
                x = world.X[target];
                y = world.Y[target];
                LightningX[hits] = x;
                LightningY[hits] = y;
                world.DamageEnemy(target, DamageOf(UpgradeKind.Lightning));
                range = LightningJump;
            }

            if (hits > 0)
            {
                LightningX[0] = world.PlayerX;
                LightningY[0] = world.PlayerY;
                LightningPoints = hits + 1;
                LightningSecondsLeft = LightningShowSeconds;
                lightningWait = LightningSeconds;
            }
        }
    }
}
