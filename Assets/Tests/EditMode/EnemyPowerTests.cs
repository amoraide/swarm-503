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
    public void EachBossRoundHasOneMoreAndWaitsForTheLastKill()
    {
        World world = WorldWith(EnemyKind.Tough, 12f);
        world.StepBoss(59f);
        Assert.That(CountBosses(world), Is.Zero);
        world.StepBoss(1.1f);
        Assert.That(CountBosses(world), Is.EqualTo(1));

        world.StepBoss(300f);
        Assert.That(CountBosses(world), Is.EqualTo(1));

        for (int round = 2; round <= 4; round++)
        {
            while (CountBosses(world) > 0)
            {
                // The wait must not run while any boss is left.
                world.StepBoss(300f);
                Assert.That(CountBosses(world), Is.LessThan(round));
                world.DamageEnemy(Array.IndexOf(world.Kinds, EnemyKind.Boss), 100000f);
                Step(world, 0f);
            }

            world.StepBoss(59f);
            Assert.That(CountBosses(world), Is.Zero);
            world.StepBoss(1.1f);
            Assert.That(CountBosses(world), Is.EqualTo(round));
        }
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
