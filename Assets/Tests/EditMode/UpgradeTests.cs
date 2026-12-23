using System;
using NUnit.Framework;
using Swarm.Game;
using Swarm.Simulation;

public class UpgradeTests
{
    private const float Dt = 1f / 60f;

    [TestCase(UpgradeKind.Fireball, 4f)]
    [TestCase(UpgradeKind.Sword, 1.8f)]
    [TestCase(UpgradeKind.Blast, 2f)]
    [TestCase(UpgradeKind.Lightning, 4f)]
    [TestCase(UpgradeKind.Drones, 4f)]
    public void EveryWeaponKillsAlone(UpgradeKind weapon, float distance)
    {
        World world = WorldWithOnly(weapon);
        world.Spawn(EnemyKind.Fast, distance, 0f);
        Run(world, 2f);
        Assert.That(world.Kills, Is.EqualTo(1));
        Assert.That(world.Upgrades.Points, Is.EqualTo(1));
    }

    [Test]
    public void NoWeaponMeansNoKills()
    {
        World world = WorldWithOnly(null);
        world.Spawn(EnemyKind.Fast, 4f, 0f);
        Run(world, 4f);
        Assert.That(world.Kills, Is.Zero);
    }

    [Test]
    public void LightningJumpsToBugsBehindTheFirst()
    {
        World world = WorldWithOnly(UpgradeKind.Lightning);
        for (int i = 0; i < 3; i++)
        {
            world.Spawn(EnemyKind.Fast, 5f + (2f * i), 0f);
        }

        Run(world, Dt);
        Assert.That(world.Kills, Is.EqualTo(3));
    }

    [Test]
    public void SplittersLeaveTwoFastBugs()
    {
        World world = WorldWithOnly(null);
        world.Spawn(EnemyKind.Splitter, 6f, 0f);
        world.DamageEnemy(0, 1000f);
        Run(world, Dt);
        Assert.That(world.Count, Is.EqualTo(2));
        Assert.That(world.Kinds[0], Is.EqualTo(EnemyKind.Fast));
        Assert.That(world.Kinds[1], Is.EqualTo(EnemyKind.Fast));
    }

    [Test]
    public void SplittingAFullSwarmStaysWithinTheLimit()
    {
        World world = WorldWithOnly(null);
        for (int i = 0; i < World.MaxEnemies; i++)
        {
            world.Spawn(EnemyKind.Splitter, 6f + (i * 0.01f), 0f);
            world.DamageEnemy(i, 1000f);
        }

        Run(world, Dt);
        Assert.That(world.Kills, Is.EqualTo(World.MaxEnemies));
        Assert.That(world.Count, Is.EqualTo(World.MaxEnemies));
    }

    [Test]
    public void AttackSpeedKillsMore()
    {
        Assert.That(KillsInTwoSeconds(fireRateLevel: 5), Is.GreaterThan(KillsInTwoSeconds(fireRateLevel: 0)));
    }

    [Test]
    public void MoveSpeedMovesFurther()
    {
        World world = WorldWithOnly(UpgradeKind.MoveSpeed);
        for (int i = 0; i < 60; i++)
        {
            world.Step(Dt, 1f, 0f, spawn: false);
        }

        Assert.That(world.PlayerX, Is.GreaterThan(World.PlayerSpeed * 1.05f));
    }

    [Test]
    public void AChoiceComesAfterTenSecondsWithoutKills()
    {
        World world = WorldWithOnly(null);
        Run(world, 9.8f);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Playing));
        Run(world, 0.4f);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Choosing));
    }

    [Test]
    public void AChoiceComesSoonerWithEnoughPointsAndThenCostsMore()
    {
        World world = WorldWithOnly(null);
        int needed = world.Upgrades.PointsNeeded;
        Assert.That(needed, Is.EqualTo(20));
        world.Upgrades.AddPoints(needed - 1);
        Run(world, Upgrades.LeastSecondsPerChoice + 0.1f);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Playing));
        world.Upgrades.AddPoints(1);
        Run(world, Dt);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Choosing));
        Assert.That(world.Upgrades.PointsNeeded, Is.GreaterThan(needed));
    }

    [Test]
    public void ChoicesNeverComeTooOften()
    {
        World world = WorldWithOnly(null);
        world.Upgrades.AddPoints(1000000);
        Run(world, Upgrades.LeastSecondsPerChoice - 0.2f);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Playing));
        Run(world, 0.4f);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Choosing));
    }

    [Test]
    public void AFullHealIsRareAndOnlyForThePlayerWhoIsHurt()
    {
        Assert.That(FullHeals(hurt: false), Is.Zero);
        Assert.That(FullHeals(hurt: true), Is.InRange(60, 140));
    }

    [Test]
    public void AHealthyPlayerIsNeverOfferedAFullHeal()
    {
        World world = WorldWithOnly(null);
        for (int choice = 0; choice < 200; choice++)
        {
            DealNow(world);
            for (int i = 0; i < world.Upgrades.OfferCount; i++)
            {
                Assert.That(world.Upgrades.Offer(i), Is.Not.EqualTo(UpgradeKind.FullHeal));
            }

            world.Choose(0);
        }
    }

    [Test]
    public void AFullHealFillsAllHealth()
    {
        World world = HurtWorld();
        for (int choice = 0; choice < 300; choice++)
        {
            DealNow(world);
            for (int i = 0; i < world.Upgrades.OfferCount; i++)
            {
                if (world.Upgrades.Offer(i) == UpgradeKind.FullHeal)
                {
                    Assert.That(world.Health, Is.LessThan(world.MaxHealth));
                    world.Choose(i);
                    Assert.That(world.Health, Is.EqualTo(world.MaxHealth));
                    return;
                }
            }

            // Not through the world, which would heal a little.
            world = HurtWorld((uint)choice + 2);
        }

        Assert.Fail("no full heal in 300 choices");
    }

    [Test]
    public void MoreHealthRaisesTheMaximumAndHealsThatMuch()
    {
        World world = WorldWithOnly(null);
        world.Upgrades.SetLevel(UpgradeKind.MaxHealth, 3);
        Assert.That(world.MaxHealth, Is.EqualTo(World.StartingHealth + 60f));
    }

    [Test]
    public void ArmourStopsAtHalfTheDamage()
    {
        World world = WorldWithOnly(null);
        world.Upgrades.SetLevel(UpgradeKind.Armour, 1000);
        Assert.That(world.DamageTaken, Is.EqualTo(0.5f).Within(0.0001f));
        world.Spawn(EnemyKind.Fast, 0.3f, 0f);
        Run(world, Dt);
        Assert.That(World.StartingHealth - world.Health, Is.EqualTo(World.HitDamage * 0.5f).Within(0.05f));
    }

    [Test]
    public void TheRoundWaitsForAValidChoice()
    {
        World world = WorldWithOnly(null);
        DealNow(world);
        Assert.That(world.IsOver, Is.False);
        Assert.That(world.Upgrades.OfferCount, Is.EqualTo(3));
        float paused = world.Elapsed;
        Run(world, 1f);
        world.Choose(3);
        world.Choose(-1);
        Assert.That(world.Elapsed, Is.EqualTo(paused));
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Choosing));

        UpgradeKind picked = world.Upgrades.Offer(1);
        int before = world.Upgrades.LevelOf(picked);
        world.Choose(1);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Playing));
        Assert.That(world.Upgrades.LevelOf(picked), Is.EqualTo(before + 1));
    }

    [Test]
    public void ChoicesNeverRunOut()
    {
        World world = WorldWithOnly(null);
        Upgrades upgrades = world.Upgrades;
        var random = new RandomSource(3);
        for (int choice = 0; choice < 500; choice++)
        {
            DealNow(world);
            Assert.That(world.Phase, Is.EqualTo(RoundPhase.Choosing), $"choice {choice}");
            Assert.That(upgrades.OfferCount, Is.InRange(2, 3));
            for (int i = 0; i < upgrades.OfferCount; i++)
            {
                UpgradeKind kind = upgrades.Offer(i);
                Assert.That(kind == UpgradeKind.FullHeal || upgrades.LevelOf(kind) < Upgrades.LastLevelOf(kind));
                for (int j = 0; j < i; j++)
                {
                    Assert.That((kind, upgrades.OfferedForm(i)), Is.Not.EqualTo((upgrades.Offer(j), upgrades.OfferedForm(j))));
                }
            }

            world.Choose((int)(random.Next() * upgrades.OfferCount));
        }

        for (int weapon = 0; weapon < Upgrades.WeaponCount; weapon++)
        {
            Assert.That(upgrades.LevelOf((UpgradeKind)weapon), Is.GreaterThan(WeaponForms.LastBasicLevel));
        }

        Assert.That(upgrades.LevelOf(UpgradeKind.FireRate), Is.EqualTo(Upgrades.LastLevelOf(UpgradeKind.FireRate)));
    }

    private static World WorldWithOnly(UpgradeKind? kind)
    {
        var world = new World(1);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        if (kind.HasValue)
        {
            world.Upgrades.SetLevel(kind.Value, 1);
        }

        return world;
    }

    private static World HurtWorld(uint seed = 1)
    {
        var world = new World(seed);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        while (world.Health > World.StartingHealth * 0.6f)
        {
            world.HurtPlayer(1f);
            Run(world, World.HitCooldown + Dt);
        }

        return world;
    }

    // Among 1000 choices.
    private static int FullHeals(bool hurt)
    {
        var upgrades = new Upgrades();
        var random = new RandomSource(9);
        int count = 0;
        for (int choice = 0; choice < 1000; choice++)
        {
            upgrades.TryDeal(Upgrades.SecondsPerChoice, hurt, ref random);
            for (int i = 0; i < upgrades.OfferCount; i++)
            {
                count += upgrades.Offer(i) == UpgradeKind.FullHeal ? 1 : 0;
            }
        }

        return count;
    }

    private static void DealNow(World world)
    {
        world.Upgrades.AddPoints(1000000);
        Run(world, Upgrades.LeastSecondsPerChoice + 0.1f);
    }

    private static int KillsInTwoSeconds(int fireRateLevel)
    {
        World world = WorldWithOnly(UpgradeKind.Fireball);
        world.Upgrades.SetLevel(UpgradeKind.FireRate, fireRateLevel);
        for (int i = 0; i < 12; i++)
        {
            world.Spawn(EnemyKind.Fast, 7f, i - 6f);
        }

        Run(world, 2f);
        return world.Kills;
    }

    private static void Run(World world, float seconds)
    {
        int steps = Math.Max(1, (int)MathF.Round(seconds / Dt));
        for (int i = 0; i < steps; i++)
        {
            world.Step(Dt, 0f, 0f, spawn: false);
        }
    }
}
