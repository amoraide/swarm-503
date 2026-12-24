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

        /// <summary>Health at the start of a round, and the most without upgrades.</summary>
        public const float StartingHealth = 100f;
        public const float HitDamage = 10f;

        /// <summary>Seconds of safety after a hit, so a crowd cannot kill in one frame.</summary>
        public const float HitCooldown = 0.5f;

        // Difficulty. Each number starts at its base and grows every minute. More bugs than the
        // limit would hurt the frame rate, and much faster ones could not be dodged, so after
        // those limits only health and damage keep growing.
        private const int StartingEnemies = 10;
        private const float ExtraEnemiesPerMinute = 60f;
        private const float CrowdFromMinutes = 3.5f;
        private const float CrowdEnemiesPerMinute = 110f;
        private const int EnemyLimit = 400;
        private const float StartingSpawnRate = 3f;
        private const float ExtraSpawnRatePerMinute = 6f;
        private const float ExtraSpeedPerMinute = 0.12f;
        private const float SpeedFactorLimit = 1.7f;
        private const float ExtraDamagePerMinute = 0.35f;
        private const float ExtraHealthPerMinute = 0.8f;

        // Also grows with the square of time, to outrun a player with every upgrade.
        private const float ExtraHealthPerMinuteSquared = 0.25f;

        // After this, bugs also multiply their health and damage every minute. The player only adds
        // to theirs, so however good the upgrades are, the bugs win in the end.
        private const float LateFromMinutes = 5f;
        private const float LateHealthPerMinute = 1.25f;
        private const float LateDamagePerMinute = 1.1f;

        // When each special bug first appears, and how many there can be at once.
        private const float GlitchFromSeconds = 30f;
        private const float NestFromSeconds = 50f;
        private const float LaserFromSeconds = 70f;
        private const int MaxGlitches = 10;
        private const int MaxNests = 4;
        private const int MaxLasers = 4;
        private const int MostLasers = 12;
        private const float ArmouredFromSeconds = 90f;
        private const int MaxArmoured = 6;
        private const float ExploderFromSeconds = 100f;
        private const int MaxExploders = 6;
        private const float MinerFromSeconds = 125f;
        private const int MaxMiners = 3;

        // More could fill all places for mines.
        private const int MostMiners = 5;
        private const float CannonFromSeconds = 150f;

        private const int MostCannons = 14;
        private const float BruteFromSeconds = 170f;
        private const int MostBrutes = 14;

        // From weak bugs to dangerous ones: the mix changes evenly between these times.
        private const float ShiftFromMinutes = 2f;
        private const float ShiftMinutes = 3f;

        // An armoured bug's last share of health is what is left when the armour breaks.
        private const float UnarmouredShare = 0.35f;
        private const float BrokenArmourSpeedFactor = 2.7f;
        private const float BrokenArmourDamageFactor = 2.5f;

        private const float ExploderDamageFactor = 2.5f;
        private const float MineDamageFactor = 2f;
        private const float ShotDamageFactor = 2f;
        private const float BruteDamageFactor = 2f;
        private const float FirstBossSeconds = 75f;
        private const float SecondsBetweenBosses = 45f;
        private const float BossDamageFactor = 3f;
        private const int MostBosses = 3;
        private const float StressMinutes = 10f;

        // Bosses of one round arrive this far apart, in radians, and at most this far from straight
        // behind the player. The outer two of three stay beside or behind, so ahead is always free.
        private const float BossSpread = 0.6f;
        private const float BossSideways = 0.9f;

        // Always slower than the player, because a boss can no longer be killed before it arrives.
        private const float BossSpeedFactorLimit = 1.14f;

        // Heavy hitters bounce back after touching the player, which gives a chance to escape.
        private const float HeavyBounce = 1.5f;

        private const float SpeedPerUpgrade = 0.08f;
        private const float FireRatePerUpgrade = 0.15f;
        private const float HealthPerUpgrade = 20f;
        private const float ArmourPerUpgrade = 0.05f;

        // Share of all health that every choice restores.
        private const float HealPerChoice = 0.1f;

        // Below this share of all health, a full heal can be offered.
        private const float NeedsHealingBelow = 0.7f;

        // Every choice makes all weapons stronger, so upgrades are worth more the longer a round lasts.
        private const float PowerPerChoice = 0.1f;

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

        // High enough for the last tier.
        private const int StressLevel = 20;

        private readonly SpatialGrid grid = new SpatialGrid(MaxEnemies);
        private readonly int stressCount;
        private readonly bool[] met = new bool[(int)EnemyKind.Boss + 1];

        // Health that each bug can still lose now, for kinds that cannot lose it all at once.
        private readonly float[] lossLeft = new float[MaxEnemies];
        private RandomSource random;
        private float hitCooldownLeft;
        private float untilBoss = FirstBossSeconds;
        private int bossRounds;
        private int bossesComing;
        private float bossBearing;
        private float headingX;
        private float headingY;
        private float spawnCredit = StartingEnemies;

        /// <param name="seed">The same seed and input replay the same round.</param>
        /// <param name="stressCount">
        /// Above zero, starts with this many enemies, every weapon is evolved to its last tier, and
        /// the player cannot be hurt. Used to measure frame rate on real phones.
        /// </param>
        public World(uint seed, int stressCount = 0)
        {
            random = new RandomSource(seed);
            this.stressCount = Math.Clamp(stressCount, 0, MaxEnemies - MostBosses);
            Arsenal = new Arsenal(this);
            Powers = new EnemyPowers(this);
            Hazards = new EnemyHazards(this);
            if (stressCount > 0)
            {
                untilBoss = 0f;
                for (UpgradeKind weapon = UpgradeKind.Fireball; weapon <= UpgradeKind.Drones; weapon++)
                {
                    // The forms with the most to draw and check.
                    WeaponForm form = weapon == UpgradeKind.Sword ? WeaponForm.Dagger
                        : weapon == UpgradeKind.Fireball ? WeaponForm.Scatterfire
                        : weapon == UpgradeKind.Blast ? WeaponForm.Pulse
                        : weapon == UpgradeKind.Lightning ? WeaponForm.Chain
                        : WeaponForm.Swarmlings;
                    Upgrades.SetForm(weapon, form, StressLevel);
                }
            }
        }

        public Arsenal Arsenal { get; }

        public EnemyPowers Powers { get; }

        public EnemyHazards Hazards { get; }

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

        public float Health { get; private set; } = StartingHealth;

        /// <summary>The most health the player can have now.</summary>
        public float MaxHealth => StartingHealth + (HealthPerUpgrade * Upgrades.LevelOf(UpgradeKind.MaxHealth));

        /// <summary>Share of each hit that still hurts the player, from 1 down to 0.5.</summary>
        public float DamageTaken => 1f - (ArmourPerUpgrade * Upgrades.LevelOf(UpgradeKind.Armour));

        /// <summary>Seconds between the warning for a boss round and its arrival.</summary>
        public const float BossWarningSeconds = 3f;

        /// <summary>How many bosses are about to arrive. Zero until the warning starts.</summary>
        public int BossesComing => bossesComing;

        /// <summary>True for a moment after the player is hurt.</summary>
        public bool IsHurt => hitCooldownLeft > HitCooldown - 0.15f;

        public float Elapsed { get; private set; }

        public RoundPhase Phase { get; private set; }

        public bool IsOver => Phase == RoundPhase.Dead;

        /// <summary>How many times faster than at the start bugs move now.</summary>
        public float SpeedFactor => Math.Min(SpeedFactorLimit, 1f + (ExtraSpeedPerMinute * Minutes));

        /// <summary>How many times harder than at the start bugs hit now.</summary>
        public float DamageFactor =>
            (1f + (ExtraDamagePerMinute * Minutes)) * MathF.Pow(LateDamagePerMinute, LateMinutes);

        /// <summary>How many times the starting health new bugs have now.</summary>
        public float HealthFactor =>
            (1f + (ExtraHealthPerMinute * Minutes) + (ExtraHealthPerMinuteSquared * Minutes * Minutes))
            * MathF.Pow(LateHealthPerMinute, LateMinutes);

        /// <summary>World units per second, with upgrades.</summary>
        public float PlayerMoveSpeed => PlayerSpeed * (1f + (SpeedPerUpgrade * Upgrades.LevelOf(UpgradeKind.MoveSpeed)));

        /// <summary>How fast every weapon works, where 1 is normal.</summary>
        public float FireRate => 1f + (FireRatePerUpgrade * Upgrades.LevelOf(UpgradeKind.FireRate));

        /// <summary>How many times the normal damage every weapon does. Grows with each choice taken.</summary>
        public float WeaponPower => 1f + (PowerPerChoice * Upgrades.ChoicesTaken);

        /// <summary>Distance from the player at which enemies appear. Set it just outside the view.</summary>
        public float SpawnRadius { get; set; } = 17f;

        private float Minutes => Elapsed / 60f;

        private float LateMinutes => Math.Max(0f, Minutes - LateFromMinutes);

        private int TargetCount => stressCount > 0
            ? stressCount
            : (int)Math.Min(EnemyLimit, StartingEnemies + (ExtraEnemiesPerMinute * Minutes)
                + (CrowdEnemiesPerMinute * Math.Max(0f, Minutes - CrowdFromMinutes)));

        /// <summary>The direction from the player, in radians, in which a coming boss will arrive.</summary>
        public float BossBearing(int boss) => bossBearing + ((boss - ((bossesComing - 1) / 2f)) * BossSpread);

        /// <summary>True once a bug of this kind has appeared in this round.</summary>
        public bool HasMet(EnemyKind kind) => met[(int)kind];

        /// <summary>Health of a bug that appears now.</summary>
        /// <param name="kind">The kind of bug.</param>
        /// <param name="armourBroken">True for what is left when an armoured bug loses its armour.</param>
        public float HealthOf(EnemyKind kind, bool armourBroken = false) =>
            EnemyStats.Health(kind) * HealthFactor * (armourBroken ? UnarmouredShare : 1f);

        /// <summary>World units per second now.</summary>
        public float SpeedOf(EnemyKind kind, bool armourBroken = false) =>
            EnemyStats.Speed(kind) * (armourBroken ? BrokenArmourSpeedFactor : 1f)
            * (kind == EnemyKind.Boss ? Math.Min(BossSpeedFactorLimit, SpeedFactor) : SpeedFactor);

        /// <summary>Health that the player loses to one hit now.</summary>
        public float DamageOf(EnemyKind kind, bool armourBroken = false) =>
            HitDamage * DamageFactor * DamageTaken * HitFactor(kind, armourBroken);

        /// <summary>Adds an enemy at a position. Does nothing when the swarm is full.</summary>
        public void Spawn(EnemyKind kind, float x, float y)
        {
            if (Count >= MaxEnemies)
            {
                return;
            }

            Kinds[Count] = kind;
            EnemyHealth[Count] = EnemyMaxHealth[Count] = HealthOf(kind);
            met[(int)kind] = true;
            EnemyFlash[Count] = 0f;
            lossLeft[Count] = EnemyMaxHealth[Count] * EnemyStats.MostLossPerSecond(kind);
            Powers.Begin(Count);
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
            Hazards.Step(dt);
            Arsenal.Step(dt, FireRate);
            RemoveDead();
            if (Phase == RoundPhase.Playing && stressCount == 0 && Upgrades.TryDeal(dt, Health < MaxHealth * NeedsHealingBelow, ref random))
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

            UpgradeKind picked = Upgrades.Offer(offer);
            Upgrades.Take(offer);
            float healed = picked switch
            {
                UpgradeKind.FullHeal => MaxHealth,
                UpgradeKind.MaxHealth => HealthPerUpgrade,
                _ => 0f,
            };
            Health = Math.Min(MaxHealth, Health + healed + (HealPerChoice * MaxHealth));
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

        /// <summary>The living bug with the most health within range of the player, or -1.</summary>
        /// <param name="skip">Bugs to leave out.</param>
        internal int Healthiest(float range, ReadOnlySpan<int> skip)
        {
            int healthiest = -1;
            float most = 0f;
            for (int i = 0; i < Count; i++)
            {
                if (EnemyHealth[i] > most && DistanceToPlayer(i) < range && skip.IndexOf(i) < 0)
                {
                    most = EnemyHealth[i];
                    healthiest = i;
                }
            }

            return healthiest;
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
            if (EnemyStats.MostLossPerSecond(Kinds[enemy]) > 0f)
            {
                amount = Math.Min(amount, lossLeft[enemy]);
                lossLeft[enemy] -= amount;
            }

            // One big hit breaks the armour but does not also kill, so the fast phase always comes.
            // Just below the limit, because rounding could otherwise leave the armour on.
            // A laser that has taken aim always fires, so killing it is no way out of the beam.
            float floor = HasArmour(enemy) ? EnemyMaxHealth[enemy] * UnarmouredShare * 0.99f
                : Powers.IsAiming(enemy) ? Tiny
                : float.MinValue;
            EnemyHealth[enemy] = Math.Max(floor, EnemyHealth[enemy] - amount);
            EnemyFlash[enemy] = FlashSeconds;
        }

        /// <summary>
        /// Sends the next boss round when it is due: one boss, then two, then three every time. The
        /// wait only runs while no boss lives. The directions are fixed when the warning starts.
        /// </summary>
        internal void StepBoss(float dt)
        {
            if (CountOf(EnemyKind.Boss) > 0)
            {
                return;
            }

            untilBoss -= dt;
            if (untilBoss > BossWarningSeconds)
            {
                return;
            }

            if (bossesComing == 0)
            {
                WarnOfBosses();
            }

            if (untilBoss > 0f || Count + bossesComing > MaxEnemies)
            {
                return;
            }

            for (int i = 0; i < bossesComing; i++)
            {
                Spawn(EnemyKind.Boss, 0f, 0f);
                PlaceOnRing(Count - 1, BossBearing(i));
            }

            bossesComing = 0;
            untilBoss = SecondsBetweenBosses;
        }

        private void WarnOfBosses()
        {
            bossRounds = Math.Min(MostBosses, bossRounds + 1);
            bossesComing = bossRounds;
            bool hasMoved = Length(headingX, headingY) > Tiny;
            bossBearing = hasMoved
                ? MathF.Atan2(-headingY, -headingX) + (((random.Next() * 2f) - 1f) * BossSideways)
                : random.Next() * 2f * MathF.PI;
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
            Health = Math.Max(0f, Health - (HitDamage * DamageFactor * DamageTaken * factor));
            if (Health <= 0f)
            {
                Phase = RoundPhase.Dead;
            }
        }

        /// <summary>How many times the damage of a normal bug, also for what it fires or drops.</summary>
        internal static float HitFactor(EnemyKind kind, bool armourBroken = false) => kind switch
        {
            EnemyKind.Boss => BossDamageFactor,
            EnemyKind.Exploder => ExploderDamageFactor,
            EnemyKind.Miner => MineDamageFactor,
            EnemyKind.Cannon => ShotDamageFactor,
            EnemyKind.Brute => BruteDamageFactor,
            _ => armourBroken ? BrokenArmourDamageFactor : 1f,
        };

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
            lossLeft[enemy] = lossLeft[Count];
            Powers.Move(Count, enemy);
        }

        private void MovePlayer(float dt, float moveX, float moveY)
        {
            float scale = PlayerMoveSpeed * dt / Math.Max(1f, Length(moveX, moveY));
            PreviousPlayerX = PlayerX;
            PreviousPlayerY = PlayerY;
            if (Length(moveX, moveY) > Tiny)
            {
                // Kept while the player rests: a thumb lifted for a moment is still going the same way.
                headingX = moveX;
                headingY = moveY;
            }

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

        // Special bugs join one by one, so that each can be learned before the next arrives. Later
        // the weak bugs make way for those that shoot or survive a hit, because a strong build
        // keeps all others away.
        private EnemyKind RandomKind()
        {
            // A stress test shows the late mix at once, since that is the hardest to draw.
            float minutes = stressCount > 0 ? StressMinutes : Minutes;
            float shift = Math.Clamp((minutes - ShiftFromMinutes) / ShiftMinutes, 0f, 1f);

            // Each special bug has a slice of the roll, and later the slices are wider.
            float roll = random.Next() / (1f + shift);
            if (Takes(ref roll, 0.05f) && CanJoin(EnemyKind.Laser, LaserFromSeconds, Math.Min(MostLasers, MaxLasers + (int)(shift * 8f))))
            {
                return EnemyKind.Laser;
            }

            if (Takes(ref roll, 0.05f) && CanJoin(EnemyKind.Cannon, CannonFromSeconds, Math.Min(MostCannons, (int)(minutes * 2.2f))))
            {
                return EnemyKind.Cannon;
            }

            if (Takes(ref roll, 0.03f) && CanJoin(EnemyKind.Miner, MinerFromSeconds, MaxMiners + (int)(shift * (MostMiners - MaxMiners))))
            {
                return EnemyKind.Miner;
            }

            if (Takes(ref roll, 0.04f) && CanJoin(EnemyKind.Nest, NestFromSeconds, MaxNests))
            {
                return EnemyKind.Nest;
            }

            if (Takes(ref roll, 0.04f) && CanJoin(EnemyKind.Brute, BruteFromSeconds, Math.Min(MostBrutes, (int)(minutes * 2f) - 3)))
            {
                return EnemyKind.Brute;
            }

            if (Takes(ref roll, 0.06f) && CanJoin(EnemyKind.Armoured, ArmouredFromSeconds, MaxArmoured))
            {
                return EnemyKind.Armoured;
            }

            if (Takes(ref roll, 0.05f) && CanJoin(EnemyKind.Exploder, ExploderFromSeconds, MaxExploders))
            {
                return EnemyKind.Exploder;
            }

            if (Takes(ref roll, 0.08f) && CanJoin(EnemyKind.Glitch, GlitchFromSeconds, MaxGlitches))
            {
                return EnemyKind.Glitch;
            }

            float crowd = random.Next();
            float fast = 0.5f - (0.25f * shift);
            return crowd < fast ? EnemyKind.Fast
                : crowd < 0.75f ? EnemyKind.Tough
                : EnemyKind.Splitter;
        }

        // Moves the roll past a slice, and tells whether it fell inside.
        private static bool Takes(ref float roll, float slice)
        {
            bool inside = roll >= 0f && roll < slice;
            roll -= slice;
            return inside;
        }

        private bool CanJoin(EnemyKind kind, float fromSeconds, int most) =>
            (stressCount > 0 || Elapsed > fromSeconds) && CountOf(kind) < most;

        private int CountOf(EnemyKind kind)
        {
            int count = 0;
            for (int i = 0; i < Count; i++)
            {
                count += Kinds[i] == kind ? 1 : 0;
            }

            return count;
        }

        private void PlaceOnRing(int enemy) => PlaceOnRing(enemy, random.Next() * 2f * MathF.PI);

        private void PlaceOnRing(int enemy, float angle)
        {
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
                float mostLoss = EnemyMaxHealth[i] * EnemyStats.MostLossPerSecond(Kinds[i]);
                lossLeft[i] = Math.Min(mostLoss, lossLeft[i] + (mostLoss * dt));
                float dx = PlayerX - X[i];
                float dy = PlayerY - Y[i];
                float distance = Length(dx, dy);
                if (distance > leash && Kinds[i] == EnemyKind.Boss)
                {
                    // Outrunning a boss must not make it jump ahead of the player.
                    PlaceOnRing(i, MathF.Atan2(-dy, -dx));
                }
                else if (distance > leash)
                {
                    PlaceOnRing(i);
                }
                else if (distance > Tiny && !Powers.HoldsStill(i, distance))
                {
                    if (Powers.Circles(i, distance))
                    {
                        (dx, dy) = (-dy, dx);
                    }

                    float move = SpeedOf(Kinds[i], IsArmourBroken(i)) * dt / distance;
                    X[i] += dx * move;
                    Y[i] += dy * move;
                }
            }
        }

        private bool IsArmourBroken(int enemy) => Kinds[enemy] == EnemyKind.Armoured && !HasArmour(enemy);

        private void Separate()
        {
            grid.Rebuild(X, Y, Count, PlayerX, PlayerY);
            for (int i = 0; i < Count; i++)
            {
                if (Kinds[i] == EnemyKind.Boss)
                {
                    PushBossesApart(i);
                }
                else
                {
                    PushNeighboursApart(i);
                }
            }
        }

        // Bosses are too large for the cells of the grid, and there are few, so check every pair.
        private void PushBossesApart(int boss)
        {
            for (int j = boss + 1; j < Count; j++)
            {
                if (Kinds[j] == EnemyKind.Boss)
                {
                    PushApart(boss, j);
                }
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
            // A boss walks through the crowd, but not through another boss.
            if ((Kinds[i] == EnemyKind.Boss) != (Kinds[j] == EnemyKind.Boss))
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
                float damage = HitFactor(Kinds[i], IsArmourBroken(i));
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
