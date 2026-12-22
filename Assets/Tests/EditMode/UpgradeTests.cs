using System;
using NUnit.Framework;
using Swarm.Game;
using Swarm.Simulation;
using UnityEngine;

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
        Run(world, Dt);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Playing));
        world.Upgrades.AddPoints(1);
        Run(world, Dt);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Choosing));
        Assert.That(world.Upgrades.PointsNeeded, Is.GreaterThan(needed));
    }

    [Test]
    public void TheRoundWaitsForAValidChoice()
    {
        World world = WorldWithOnly(null);
        world.Upgrades.AddPoints(100);
        Run(world, Dt);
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
    public void OffersAreDifferentAndStopAtTheMaximum()
    {
        World world = WorldWithOnly(null);
        Upgrades upgrades = world.Upgrades;
        int choices = 0;
        for (; choices < 100; choices++)
        {
            upgrades.AddPoints(100000);
            Run(world, Dt);
            if (world.Phase != RoundPhase.Choosing)
            {
                break;
            }

            for (int i = 0; i < upgrades.OfferCount; i++)
            {
                Assert.That(upgrades.LevelOf(upgrades.Offer(i)), Is.LessThan(Upgrades.MaxLevel));
                for (int j = 0; j < i; j++)
                {
                    Assert.That(upgrades.Offer(i), Is.Not.EqualTo(upgrades.Offer(j)));
                }
            }

            world.Choose(0);
        }

        Assert.That(choices, Is.EqualTo(Upgrades.KindCount * Upgrades.MaxLevel));
    }

    [TestCase(1170f, 2000f)]
    [TestCase(2560f, 1300f)]
    public void CardsFitTheScreenAndTapsFindThem(float width, float height)
    {
        for (int i = 0; i < Upgrades.MaxOffers; i++)
        {
            Rect card = UpgradeCards.Area(i, width, height);
            Assert.That(card.xMin, Is.GreaterThan(0f));
            Assert.That(card.xMax, Is.LessThan(width));
            Assert.That(card.yMin, Is.GreaterThan(0f));
            Assert.That(card.yMax, Is.LessThan(height));

            // Input counts from the bottom of the screen, and the GUI from the top.
            var tap = new Vector2(card.center.x, height - card.center.y);
            Assert.That(UpgradeCards.At(tap, Upgrades.MaxOffers, width, height), Is.EqualTo(i));
        }

        Assert.That(UpgradeCards.At(Vector2.zero, Upgrades.MaxOffers, width, height), Is.EqualTo(-1));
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
