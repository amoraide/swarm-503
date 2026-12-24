using System;
using NUnit.Framework;
using Swarm.Simulation;

public class EnemyPowerTests
{
    private const float Dt = 1f / 60f;

    [Test]
    public void GlitchTeleportsButNeverOntoThePlayer()
    {
        World world = WorldWith(EnemyKind.Glitch, 6.5f);
        float biggestJump = 0f;
        for (int i = 0; i < 60 * 9; i++)
        {
            float x = world.X[0];
            float y = world.Y[0];
            Step(world, 0f);
            float jump = MathF.Sqrt(MathF.Pow(world.X[0] - x, 2f) + MathF.Pow(world.Y[0] - y, 2f));
            if (jump > 0.5f)
            {
                biggestJump = Math.Max(biggestJump, jump);
                Assert.That(world.DistanceToPlayer(0), Is.GreaterThan(2.5f));
            }
        }

        Assert.That(biggestJump, Is.GreaterThan(0.5f));
    }

    [Test]
    public void NestLaunchesDronesFromADistance()
    {
        World world = WorldWith(EnemyKind.Nest, 6f);
        for (int i = 0; i < 60 * 5; i++)
        {
            Step(world, 0f);
        }

        Assert.That(world.Count, Is.EqualTo(3));
        Assert.That(world.Kinds[1], Is.EqualTo(EnemyKind.Drone));
        Assert.That(world.Kinds[2], Is.EqualTo(EnemyKind.Drone));
        Assert.That(world.DistanceToPlayer(0), Is.GreaterThan(4.5f));
    }

    [Test]
    public void LaserHitsAPlayerWhoStandsStill()
    {
        World world = WorldWith(EnemyKind.Laser, 6f);
        RunOneShot(world, sidestep: false);
        Assert.That(world.Health, Is.LessThan(world.MaxHealth));
    }

    [Test]
    public void LaserMissesAPlayerWhoStepsAside()
    {
        World world = WorldWith(EnemyKind.Laser, 6f);
        RunOneShot(world, sidestep: true);
        Assert.That(world.Health, Is.EqualTo(world.MaxHealth));
    }

    [Test]
    public void SpecialBugsOnlyComeLater()
    {
        var world = new World(4);
        for (int i = 0; i < Upgrades.KindCount; i++)
        {
            world.Upgrades.SetLevel((UpgradeKind)i, WeaponForms.LastBasicLevel);
        }

        bool early = false;
        bool late = false;
        while (!world.IsOver && world.Elapsed < 150f)
        {
            world.Choose(0);
            world.Step(Dt, 1f, 0f);
            for (int i = 0; i < world.Count; i++)
            {
                bool special = world.Kinds[i] >= EnemyKind.Glitch;
                early |= special && world.Elapsed < 30f;
                late |= special && world.Elapsed > 30f;
            }
        }

        Assert.That(early, Is.False);
        Assert.That(late, Is.True, $"round ended after {world.Elapsed:F0} s");
    }

    [Test]
    public void BreakingArmourMakesABugFasterButNeverKillsIt()
    {
        World world = WorldWith(EnemyKind.Armoured, 12f);
        float slow = Approach(world);
        Assert.That(world.HasArmour(0), Is.True);
        world.DamageEnemy(0, 100000f);
        Assert.That(world.HasArmour(0), Is.False);
        float fast = Approach(world);
        Assert.That(world.Count, Is.EqualTo(1));
        Assert.That(fast, Is.GreaterThan(slow * 2f));
        world.DamageEnemy(0, 100000f);
        Step(world, 0f);
        Assert.That(world.Kills, Is.EqualTo(1));
    }

    [TestCase(false, 1f)]
    [TestCase(true, 2.5f)]
    public void ArmouredBugsHitHarderOnceBroken(bool broken, float factor)
    {
        World world = WorldWith(EnemyKind.Armoured, 0.5f);
        if (broken)
        {
            world.DamageEnemy(0, 100000f);
        }

        Step(world, 0f);
        Assert.That(world.MaxHealth - world.Health, Is.EqualTo(World.HitDamage * factor).Within(0.1f));
    }

    [Test]
    public void AWeakBugDoesNotShieldThePlayerFromABoss()
    {
        World world = WorldWith(EnemyKind.Fast, 0.5f);
        world.Spawn(EnemyKind.Boss, -0.5f, 0f);
        Step(world, 0f);
        Assert.That(world.MaxHealth - world.Health, Is.GreaterThan(World.HitDamage * 2.5f));
    }

    [Test]
    public void BossRoundsGrowToThreeAndWaitForTheLastKill()
    {
        World world = WorldWith(EnemyKind.Tough, 12f);
        world.StepBoss(74f);
        Assert.That(CountBosses(world), Is.Zero);
        world.StepBoss(1.1f);
        Assert.That(CountBosses(world), Is.EqualTo(1));

        foreach (int next in new[] { 2, 3, 3 })
        {
            int before = CountBosses(world);
            while (CountBosses(world) > 0)
            {
                // The wait must not run while any boss is left.
                world.StepBoss(300f);
                Assert.That(CountBosses(world), Is.LessThanOrEqualTo(before));
                world.EnemyHealth[Array.IndexOf(world.Kinds, EnemyKind.Boss, 0, world.Count)] = 0f;
                Step(world, 0f);
            }

            world.StepBoss(44f);
            Assert.That(CountBosses(world), Is.Zero);
            world.StepBoss(1.1f);
            Assert.That(CountBosses(world), Is.EqualTo(next));
        }
    }

    [Test]
    public void BossesAreAnnouncedAndArriveWhereTheWarningPoints()
    {
        var world = new World(2);
        world.StepBoss(75f - World.BossWarningSeconds - 0.1f);
        Assert.That(world.BossesComing, Is.Zero);
        world.StepBoss(0.2f);
        Assert.That(world.BossesComing, Is.EqualTo(1));
        Assert.That(CountBosses(world), Is.Zero);
        float bearing = world.BossBearing(0);

        world.StepBoss(World.BossWarningSeconds);
        Assert.That(world.BossesComing, Is.Zero);
        Assert.That(CountBosses(world), Is.EqualTo(1));
        Assert.That(world.DistanceToPlayer(0), Is.EqualTo(world.SpawnRadius).Within(0.01f));
        Assert.That(world.X[0], Is.EqualTo(MathF.Cos(bearing) * world.SpawnRadius).Within(0.01f));
        Assert.That(world.Y[0], Is.EqualTo(MathF.Sin(bearing) * world.SpawnRadius).Within(0.01f));
    }

    [Test]
    public void BossesNeverArriveAheadOfAMovingPlayer()
    {
        for (uint seed = 1; seed <= 200; seed++)
        {
            var world = new World(seed);
            for (int round = 1; round <= 3; round++)
            {
                world.Step(Dt, 0f, 1f, spawn: false);

                // A thumb lifted at the moment of the warning still counts as moving.
                world.Step(Dt, 0f, 0f, spawn: false);
                world.StepBoss(300f);
                Assert.That(CountBosses(world), Is.EqualTo(round));
                for (int i = 0; i < world.Count; i++)
                {
                    // Ahead is a quarter circle around the way the player moves.
                    float ahead = (world.Y[i] - world.PlayerY) / world.DistanceToPlayer(i);
                    Assert.That(ahead, Is.LessThan(0.7f), $"seed {seed}, round {round}");
                    world.EnemyHealth[i] = 0f;
                }

                world.Step(Dt, 0f, 1f, spawn: false);
            }
        }
    }

    [Test]
    public void AnOutrunBossStaysBehindThePlayer()
    {
        World world = WorldWith(EnemyKind.Boss, 0f);
        world.Place(0, 0f, -world.SpawnRadius * 1.6f);
        Step(world, 1f);
        Assert.That(world.DistanceToPlayer(0), Is.EqualTo(world.SpawnRadius).Within(0.01f));
        Assert.That(world.Y[0], Is.LessThan(-world.SpawnRadius * 0.9f));
    }

    [Test]
    public void ABossIsAlwaysSlowerThanThePlayer()
    {
        World world = WorldWith(EnemyKind.Tough, 12f);
        world.Step(3600f, 0f, 0f, spawn: false);
        Assert.That(world.SpeedOf(EnemyKind.Boss), Is.LessThan(World.PlayerSpeed));
    }

    [TestCase(EnemyKind.Boss, 8)]
    [TestCase(EnemyKind.Brute, 3)]
    public void HugeHitsCannotKillBigBugsAtOnce(EnemyKind kind, int leastSeconds)
    {
        // Far enough that it dies before it can end the round.
        World world = WorldWith(kind, 24f);
        int steps = 0;
        while (world.Count > 0)
        {
            world.DamageEnemy(0, 1e6f);
            Step(world, 0f);
            steps++;
            Assert.That(steps, Is.LessThan(60 * 20));
        }

        Assert.That(steps * Dt, Is.GreaterThan(leastSeconds - 1.1f));
    }

    [TestCase(EnemyKind.Boss)]
    [TestCase(EnemyKind.Brute)]
    public void ABigBugLeftAloneDoesNotSaveUpDamageToTake(EnemyKind kind)
    {
        World world = WorldWith(kind, 24f);
        for (int i = 0; i < 60 * 3; i++)
        {
            Step(world, 0f);
        }

        float before = world.EnemyHealth[0];
        world.DamageEnemy(0, 1e6f);
        float most = world.EnemyMaxHealth[0] * EnemyStats.MostLossPerSecond(kind);
        Assert.That(before - world.EnemyHealth[0], Is.EqualTo(most).Within(most * 0.001f));
    }

    [Test]
    public void AStressTestShowsEveryKindAndItsBosses()
    {
        var world = new World(1, stressCount: World.MaxEnemies);
        for (int i = 0; i < 60 * 4; i++)
        {
            world.Step(Dt, 0f, 0f);
        }

        Assert.That(CountBosses(world), Is.Positive);
        Assert.That(Array.IndexOf(world.Kinds, EnemyKind.Brute, 0, world.Count), Is.Not.Negative);
        Assert.That(Array.IndexOf(world.Kinds, EnemyKind.Cannon, 0, world.Count), Is.Not.Negative);
    }

    [Test]
    public void ALaserThatHasTakenAimFiresAndCanDieAfterwards()
    {
        World world = WorldWith(EnemyKind.Laser, 6f);
        while (!world.Powers.IsAiming(0))
        {
            Step(world, 0f);
        }

        float health = world.Health;
        bool fired = false;
        for (int i = 0; i < 60 * 3 && world.Count > 0; i++)
        {
            fired |= world.Powers.IsFiring(0);
            world.DamageEnemy(0, 1e6f);
            Step(world, 0f);
        }

        Assert.That(fired, Is.True);
        Assert.That(world.Health, Is.LessThan(health));
        Assert.That(world.Count, Is.Zero);
    }

    [Test]
    public void BossesDoNotHideBehindEachOther()
    {
        World world = WorldWith(EnemyKind.Boss, 12f);
        world.Spawn(EnemyKind.Boss, 12f, 0.1f);
        for (int i = 0; i < 60; i++)
        {
            Step(world, 0f);
        }

        float apart = MathF.Sqrt(MathF.Pow(world.X[0] - world.X[1], 2f) + MathF.Pow(world.Y[0] - world.Y[1], 2f));
        Assert.That(apart, Is.GreaterThan(EnemyStats.Radius(EnemyKind.Boss) * 1.8f));
    }

    private static int CountBosses(World world)
    {
        int count = 0;
        for (int i = 0; i < world.Count; i++)
        {
            count += world.Kinds[i] == EnemyKind.Boss ? 1 : 0;
        }

        return count;
    }

    // Distance that the first bug covers in half a second.
    private static float Approach(World world)
    {
        float before = world.DistanceToPlayer(0);
        for (int i = 0; i < 30; i++)
        {
            Step(world, 0f);
        }

        return before - world.DistanceToPlayer(0);
    }

    // One full charge, aim and beam.
    private static void RunOneShot(World world, bool sidestep)
    {
        bool fired = false;
        for (int i = 0; i < 60 * 8; i++)
        {
            bool aiming = world.Powers.IsAiming(0);
            bool firing = world.Powers.IsFiring(0);
            if (fired && !firing)
            {
                break;
            }

            fired |= firing;
            Step(world, sidestep && aiming ? 1f : 0f);
        }

        Assert.That(fired, Is.True);
    }

    private static World WorldWith(EnemyKind kind, float distance)
    {
        var world = new World(2);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        world.Spawn(kind, distance, 0f);
        return world;
    }

    private static void Step(World world, float moveY)
    {
        world.Choose(0);
        for (int kind = 0; kind < Upgrades.KindCount; kind++)
        {
            world.Upgrades.SetLevel((UpgradeKind)kind, 0);
        }

        world.Step(Dt, 0f, moveY, spawn: false);
    }
}
