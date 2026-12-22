using System;

namespace Swarm.Simulation
{
    public enum RoundPhase : byte
    {
        Playing,

        /// <summary>Paused until <see cref="World.Choose"/> picks an upgrade.</summary>
        Choosing,
        Dead,
    }

    /// <summary>
    /// All the rules of one round. The swarm grows, speeds up and hits harder until the player
    /// dies, and the score is the time survived. It has no Unity types, so it can be tested without a scene.
    /// Enemies are stored as parallel arrays because hundreds are updated on a single browser
    /// thread, and nothing is allocated after construction.
    /// </summary>
    public sealed class World
    {
        public const int MaxEnemies = 1024;
        public const float PlayerRadius = 0.45f;
        public const float PlayerSpeed = 4.2f;
        public const float MaxHealth = 100f;
        public const float HitDamage = 10f;

        /// <summary>Seconds of safety after a hit, so a crowd cannot kill in one frame.</summary>
        public const float HitCooldown = 0.5f;

        // Difficulty. Each number starts at its base and grows every minute. More bugs than the
        // limit would hurt the frame rate, and much faster ones could not be dodged, so after
        // those limits only health and damage keep growing.
        private const int StartingEnemies = 10;
        private const float ExtraEnemiesPerMinute = 110f;
        private const int EnemyLimit = 400;
        private const float StartingSpawnRate = 3f;
        private const float ExtraSpawnRatePerMinute = 6f;
        private const float ExtraSpeedPerMinute = 0.12f;
        private const float SpeedFactorLimit = 1.7f;
        private const float ExtraDamagePerMinute = 0.35f;
        private const float ExtraHealthPerMinute = 0.8f;

        // Also grows with the square of time, to outrun a player with every upgrade.
        private const float ExtraHealthPerMinuteSquared = 0.25f;

        // When each special bug first appears, and how many there can be at once.
        private const float GlitchFromSeconds = 30f;
        private const float NestFromSeconds = 50f;
        private const float LaserFromSeconds = 70f;
        private const int MaxGlitches = 10;
        private const int MaxNests = 4;
        private const int MaxLasers = 4;
        private const float ArmouredFromSeconds = 90f;
        private const int MaxArmoured = 6;

        // An armoured bug's last share of health is what is left when the armour breaks.
        private const float UnarmouredShare = 0.35f;
        private const float BrokenArmourSpeedFactor = 2.7f;
        private const float BrokenArmourDamageFactor = 2.5f;

        private const float SecondsBetweenBosses = 60f;
        private const float BossDamageFactor = 3f;

        // Heavy hitters bounce back after touching the player, which gives a chance to escape.
        private const float HeavyBounce = 1.5f;

        private const float SpeedPerUpgrade = 0.08f;
        private const float FireRatePerUpgrade = 0.15f;
        private const float HealPerChoice = 5f;

        // Choosing takes the thumb off the joystick, so allow a moment to get moving again.
        private const float SafeSecondsAfterChoice = 0.3f;
        private const float FlashSeconds = 0.08f;

        // Half the gap between the two bugs that a splitter leaves.
        private const float SplitOffset = 0.3f;

        // Enemies left this many spawn radii behind are moved back to the ring.
        private const float LeashFactor = 1.5f;

        // Limits the work in a dense crowd. Overlaps left over are resolved in later steps.
        private const int MaxPushesPerEnemy = 12;

        // Each of a pair moves by this share of the overlap. Below one half avoids jitter.
        private const float PushShare = 0.25f;
        private const float Tiny = 1e-4f;

        private readonly SpatialGrid grid = new SpatialGrid(MaxEnemies);
        private readonly int stressCount;
        private RandomSource random;
        private float hitCooldownLeft;
        private float untilBoss = SecondsBetweenBosses;
        private bool isBossAlive;
        private float spawnCredit = StartingEnemies;

        /// <param name="seed">The same seed and input replay the same round.</param>
        /// <param name="stressCount">
        /// Above zero, starts with this many enemies, every weapon is at its maximum, and
        /// the player cannot be hurt. Used to measure frame rate on real phones.
        /// </param>
        public World(uint seed, int stressCount = 0)
        {
            random = new RandomSource(seed);
            this.stressCount = Math.Clamp(stressCount, 0, MaxEnemies);
            Arsenal = new Arsenal(this);
            Powers = new EnemyPowers(this);
            if (stressCount > 0)
            {
                untilBoss = 0f;
                for (UpgradeKind weapon = UpgradeKind.Fireball; weapon <= UpgradeKind.Drones; weapon++)
                {
                    Upgrades.SetLevel(weapon, Upgrades.MaxLevel);
                }
            }
        }

        public Arsenal Arsenal { get; }

        public EnemyPowers Powers { get; }

        public Upgrades Upgrades { get; } = new Upgrades();

        // Positions now and one step ago. Drawing blends the two. Only the first Count are used.
        public float[] X { get; } = new float[MaxEnemies];

        public float[] Y { get; } = new float[MaxEnemies];

        public float[] PreviousX { get; } = new float[MaxEnemies];

        public float[] PreviousY { get; } = new float[MaxEnemies];

        public EnemyKind[] Kinds { get; } = new EnemyKind[MaxEnemies];

        /// <summary>Health left. Zero or less until the end of the step in which a bug dies.</summary>
        public float[] EnemyHealth { get; } = new float[MaxEnemies];

        public float[] EnemyMaxHealth { get; } = new float[MaxEnemies];

        /// <summary>Seconds that a bug still shows it was hit.</summary>
        public float[] EnemyFlash { get; } = new float[MaxEnemies];

        public int Count { get; private set; }

        public int Kills { get; private set; }

        public float PlayerX { get; private set; }

        public float PlayerY { get; private set; }

        public float PreviousPlayerX { get; private set; }

        public float PreviousPlayerY { get; private set; }

        public float Health { get; private set; } = MaxHealth;

        /// <summary>True for a moment after the player is hurt.</summary>
        public bool IsHurt => hitCooldownLeft > HitCooldown - 0.15f;

        public float Elapsed { get; private set; }

        public RoundPhase Phase { get; private set; }

        public bool IsOver => Phase == RoundPhase.Dead;

        /// <summary>How many times faster than at the start bugs move now.</summary>
        public float SpeedFactor => Math.Min(SpeedFactorLimit, 1f + (ExtraSpeedPerMinute * Minutes));

        /// <summary>How many times harder than at the start bugs hit now.</summary>
        public float DamageFactor => 1f + (ExtraDamagePerMinute * Minutes);

        /// <summary>How many times the starting health new bugs have now.</summary>
        public float HealthFactor =>
            1f + (ExtraHealthPerMinute * Minutes) + (ExtraHealthPerMinuteSquared * Minutes * Minutes);

        /// <summary>Distance from the player at which enemies appear. Set it just outside the view.</summary>
        public float SpawnRadius { get; set; } = 17f;

        private float Minutes => Elapsed / 60f;

        private int TargetCount => stressCount > 0
            ? stressCount
            : (int)Math.Min(EnemyLimit, StartingEnemies + (ExtraEnemiesPerMinute * Minutes));

        /// <summary>Adds an enemy at a position. Does nothing when the swarm is full.</summary>
        public void Spawn(EnemyKind kind, float x, float y)
        {
            if (Count >= MaxEnemies)
            {
                return;
            }

            Kinds[Count] = kind;
            EnemyHealth[Count] = EnemyMaxHealth[Count] = EnemyStats.Health(kind) * HealthFactor;
            EnemyFlash[Count] = 0f;
            Powers.Reset(Count);
            Place(Count, x, y);
            Count++;
        }

        /// <summary>True while an armoured bug still has its armour.</summary>
        public bool HasArmour(int enemy) =>
            Kinds[enemy] == EnemyKind.Armoured && EnemyHealth[enemy] > EnemyMaxHealth[enemy] * UnarmouredShare;

        /// <summary>Advances the round. Call it with a fixed <paramref name="dt"/>.</summary>
        /// <param name="moveX">Horizontal input. Input longer than 1 is shortened to 1.</param>
        /// <param name="moveY">Vertical input.</param>
        /// <param name="spawn">False keeps the swarm as it is, for tests.</param>
        public void Step(float dt, float moveX, float moveY, bool spawn = true)
        {
            if (Phase != RoundPhase.Playing)
            {
                return;
            }

            Elapsed += dt;
            hitCooldownLeft -= dt;
            MovePlayer(dt, moveX, moveY);
            if (spawn)
            {
                SpawnUpToTarget(dt);
                StepBoss(dt);
            }

            Chase(dt);
            Separate();
            ResolvePlayerContact();
            Powers.Step(dt, ref random);
            Arsenal.Step(dt, 1f + (FireRatePerUpgrade * Upgrades.LevelOf(UpgradeKind.FireRate)));
            RemoveDead();
            if (Phase == RoundPhase.Playing && stressCount == 0 && Upgrades.TryDeal(dt, ref random))
            {
                Phase = RoundPhase.Choosing;
            }
        }

        /// <summary>Takes one of the offered upgrades and continues the round.</summary>
        public void Choose(int offer)
        {
            if (Phase != RoundPhase.Choosing || offer < 0 || offer >= Upgrades.OfferCount)
            {
                return;
            }

            Upgrades.Take(offer);
            Health = Math.Min(MaxHealth, Health + HealPerChoice);
            hitCooldownLeft = Math.Max(hitCooldownLeft, SafeSecondsAfterChoice);
            Phase = RoundPhase.Playing;
        }

        /// <summary>The closest living bug within range, or -1.</summary>
        /// <param name="skip">Bugs to leave out.</param>
        internal int Nearest(float x, float y, float range, ReadOnlySpan<int> skip = default)
        {
            int nearest = -1;
            float best = range * range;
            for (int i = 0; i < Count; i++)
            {
                float dx = X[i] - x;
                float dy = Y[i] - y;
                float squared = (dx * dx) + (dy * dy);
                if (squared < best && EnemyHealth[i] > 0f && skip.IndexOf(i) < 0)
                {
                    best = squared;
                    nearest = i;
                }
            }

            return nearest;
        }

        /// <summary>The first living bug that a circle overlaps, or -1.</summary>
        internal int FirstTouching(float x, float y, float radius)
        {
            for (int i = 0; i < Count; i++)
            {
                if (IsTouching(i, x, y, radius))
                {
                    return i;
                }
            }

            return -1;
        }

        internal bool IsTouching(int enemy, float x, float y, float radius)
        {
            float reach = radius + EnemyStats.Radius(Kinds[enemy]);
            float dx = X[enemy] - x;
            float dy = Y[enemy] - y;
            return (dx * dx) + (dy * dy) < reach * reach && EnemyHealth[enemy] > 0f;
        }

        internal float DistanceToPlayer(int enemy) => Length(X[enemy] - PlayerX, Y[enemy] - PlayerY);

        internal void DamageEnemy(int enemy, float amount)
        {
            // One big hit breaks the armour but does not also kill, so the fast phase always comes.
            // Just below the limit, because rounding could otherwise leave the armour on.
            float floor = HasArmour(enemy) ? EnemyMaxHealth[enemy] * UnarmouredShare * 0.99f : float.MinValue;
            EnemyHealth[enemy] = Math.Max(floor, EnemyHealth[enemy] - amount);
            EnemyFlash[enemy] = FlashSeconds;
        }

        /// <summary>Sends the next boss when it is due. The wait only runs while no boss lives.</summary>
        internal void StepBoss(float dt)
        {
            if (isBossAlive)
            {
                return;
            }

            untilBoss -= dt;
            if (untilBoss > 0f || Count >= MaxEnemies)
            {
                return;
            }

            Spawn(EnemyKind.Boss, 0f, 0f);
            PlaceOnRing(Count - 1);
            isBossAlive = true;
            untilBoss = SecondsBetweenBosses;
        }

        /// <summary>Moves a bug straight away from the player.</summary>
        internal void PushAway(int enemy, float push, float distance)
        {
            float dx = X[enemy] - PlayerX;
            float dy = Y[enemy] - PlayerY;
            Normalise(ref dx, ref dy, distance);
            X[enemy] += dx * push;
            Y[enemy] += dy * push;
        }

        /// <summary>Jumps a bug to a position, without drawing it in between.</summary>
        internal void Place(int enemy, float x, float y)
        {
            X[enemy] = PreviousX[enemy] = x;
            Y[enemy] = PreviousY[enemy] = y;
        }

        /// <param name="factor">How many times the damage of a normal bug.</param>
        internal void HurtPlayer(float factor = 1f)
        {
            if (stressCount > 0 || hitCooldownLeft > 0f)
            {
                return;
            }

            hitCooldownLeft = HitCooldown;
            Health = Math.Max(0f, Health - (HitDamage * DamageFactor * factor));
            if (Health <= 0f)
            {
                Phase = RoundPhase.Dead;
            }
        }

        private static float Length(float x, float y) => MathF.Sqrt((x * x) + (y * y));

        // Counts down, so that the bug moved into a gap has already been checked.
        private void RemoveDead()
        {
            for (int i = Count - 1; i >= 0; i--)
            {
                if (EnemyHealth[i] > 0f)
                {
                    continue;
                }

                EnemyKind kind = Kinds[i];
                float x = X[i];
                float y = Y[i];
                Remove(i);
                Kills++;
                isBossAlive &= kind != EnemyKind.Boss;
                Upgrades.AddPoints(EnemyStats.PointsFor(kind));
                if (kind == EnemyKind.Splitter)
                {
                    Spawn(EnemyKind.Fast, x - SplitOffset, y);
                    Spawn(EnemyKind.Fast, x + SplitOffset, y);
                }
            }
        }

        private void Remove(int enemy)
        {
            Count--;
            Kinds[enemy] = Kinds[Count];
            X[enemy] = X[Count];
            Y[enemy] = Y[Count];
            PreviousX[enemy] = PreviousX[Count];
            PreviousY[enemy] = PreviousY[Count];
            EnemyHealth[enemy] = EnemyHealth[Count];
            EnemyMaxHealth[enemy] = EnemyMaxHealth[Count];
            EnemyFlash[enemy] = EnemyFlash[Count];
            Powers.Move(Count, enemy);
        }

        private void MovePlayer(float dt, float moveX, float moveY)
        {
            float speed = PlayerSpeed * (1f + (SpeedPerUpgrade * Upgrades.LevelOf(UpgradeKind.MoveSpeed)));
            float scale = speed * dt / Math.Max(1f, Length(moveX, moveY));
            PreviousPlayerX = PlayerX;
            PreviousPlayerY = PlayerY;
            PlayerX += moveX * scale;
            PlayerY += moveY * scale;
        }

        private void SpawnUpToTarget(float dt)
        {
            // Credit does not build up beyond one opening wave, or clearing the screen would cause a burst.
            spawnCredit = stressCount > 0
                ? MaxEnemies
                : Math.Min(StartingEnemies, spawnCredit + ((StartingSpawnRate + (ExtraSpawnRatePerMinute * Minutes)) * dt));
            for (; spawnCredit >= 1f && Count < TargetCount; spawnCredit--)
            {
                EnemyKind kind = RandomKind();
                Spawn(kind, 0f, 0f);
                PlaceOnRing(Count - 1);
            }
        }

        // Special bugs join one by one, so that each can be learned before the next arrives.
        private EnemyKind RandomKind()
        {
            bool all = stressCount > 0;
            float special = random.Next();
            if (special < 0.08f && (all || Elapsed > GlitchFromSeconds) && CountOf(EnemyKind.Glitch) < MaxGlitches)
            {
                return EnemyKind.Glitch;
            }

            if (special > 0.96f && (all || Elapsed > NestFromSeconds) && CountOf(EnemyKind.Nest) < MaxNests)
            {
                return EnemyKind.Nest;
            }

            if (special > 0.91f && (all || Elapsed > LaserFromSeconds) && CountOf(EnemyKind.Laser) < MaxLasers)
            {
                return EnemyKind.Laser;
            }

            if (special > 0.85f && (all || Elapsed > ArmouredFromSeconds) && CountOf(EnemyKind.Armoured) < MaxArmoured)
            {
                return EnemyKind.Armoured;
            }

            float roll = random.Next();
            return roll < 0.5f ? EnemyKind.Fast
                : roll < 0.75f ? EnemyKind.Tough
                : EnemyKind.Splitter;
        }

        private int CountOf(EnemyKind kind)
        {
            int count = 0;
            for (int i = 0; i < Count; i++)
            {
                count += Kinds[i] == kind ? 1 : 0;
            }

            return count;
        }

        private void PlaceOnRing(int enemy)
        {
            float angle = random.Next() * 2f * MathF.PI;
            Place(
                enemy,
                PlayerX + (MathF.Cos(angle) * SpawnRadius),
                PlayerY + (MathF.Sin(angle) * SpawnRadius));
        }

        private void Chase(float dt)
        {
            float leash = SpawnRadius * LeashFactor;
            for (int i = 0; i < Count; i++)
            {
                PreviousX[i] = X[i];
                PreviousY[i] = Y[i];
                EnemyFlash[i] -= dt;
                float dx = PlayerX - X[i];
                float dy = PlayerY - Y[i];
                float distance = Length(dx, dy);
                if (distance > leash)
                {
                    PlaceOnRing(i);
                }
                else if (distance > Tiny && !Powers.HoldsStill(i, distance))
                {
                    float move = SpeedOf(i) * dt / distance;
                    X[i] += dx * move;
                    Y[i] += dy * move;
                }
            }
        }

        private bool IsArmourBroken(int enemy) => Kinds[enemy] == EnemyKind.Armoured && !HasArmour(enemy);

        private float SpeedOf(int enemy) =>
            EnemyStats.Speed(Kinds[enemy]) * SpeedFactor * (IsArmourBroken(enemy) ? BrokenArmourSpeedFactor : 1f);

        private float DamageFactorOf(int enemy) =>
            Kinds[enemy] == EnemyKind.Boss ? BossDamageFactor
            : IsArmourBroken(enemy) ? BrokenArmourDamageFactor
            : 1f;

        private void Separate()
        {
            grid.Rebuild(X, Y, Count, PlayerX, PlayerY);
            for (int i = 0; i < Count; i++)
            {
                PushNeighboursApart(i);
            }
        }

        private void PushNeighboursApart(int i)
        {
            int cell = grid.CellOf(i);
            int column = SpatialGrid.Column(cell);
            int row = SpatialGrid.Row(cell);
            int pushes = 0;
            for (int r = SpatialGrid.Clamp(row - 1); r <= SpatialGrid.Clamp(row + 1); r++)
            {
                for (int c = SpatialGrid.Clamp(column - 1); c <= SpatialGrid.Clamp(column + 1); c++)
                {
                    for (int j = grid.First(c, r); j != SpatialGrid.None; j = grid.Next(j))
                    {
                        // Handle each pair once, from its lower index.
                        if (j > i && PushApart(i, j) && ++pushes >= MaxPushesPerEnemy)
                        {
                            return;
                        }
                    }
                }
            }
        }

        private bool PushApart(int i, int j)
        {
            // A boss walks through the crowd. It is also too large for the cells of the grid.
            if (Kinds[i] == EnemyKind.Boss || Kinds[j] == EnemyKind.Boss)
            {
                return false;
            }

            float reach = EnemyStats.Radius(Kinds[i]) + EnemyStats.Radius(Kinds[j]);
            float dx = X[j] - X[i];
            float dy = Y[j] - Y[i];
            if ((dx * dx) + (dy * dy) >= reach * reach)
            {
                return false;
            }

            float distance = Length(dx, dy);
            float push = (reach - distance) * PushShare;
            Normalise(ref dx, ref dy, distance);
            X[i] -= dx * push;
            Y[i] -= dy * push;
            X[j] += dx * push;
            Y[j] += dy * push;
            return true;
        }

        private void ResolvePlayerContact()
        {
            float hardestHit = 0f;
            for (int i = 0; i < Count; i++)
            {
                float reach = PlayerRadius + EnemyStats.Radius(Kinds[i]);
                float dx = X[i] - PlayerX;
                float dy = Y[i] - PlayerY;
                if ((dx * dx) + (dy * dy) >= reach * reach)
                {
                    continue;
                }

                Normalise(ref dx, ref dy, Length(dx, dy));
                float damage = DamageFactorOf(i);
                float distance = damage > 1f ? reach + HeavyBounce : reach;
                X[i] = PlayerX + (dx * distance);
                Y[i] = PlayerY + (dy * distance);
                hardestHit = Math.Max(hardestHit, damage);
            }

            // Only the hardest hit counts, or a weak bug could shield the player from a boss.
            if (hardestHit > 0f)
            {
                HurtPlayer(hardestHit);
            }
        }

        // Two things on the same spot have no direction between them, so pick one.
        private static void Normalise(ref float dx, ref float dy, float length)
        {
            dx = length < Tiny ? 1f : dx / length;
            dy = length < Tiny ? 0f : dy / length;
        }
    }
}
