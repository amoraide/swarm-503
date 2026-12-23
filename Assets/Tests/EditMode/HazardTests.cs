using System;
using NUnit.Framework;
using Swarm.Simulation;

/// <summary>Bugs that explode, drop mines or fire heavy shots.</summary>
public class HazardTests
{
    private const float Dt = 1f / 60f;

    [Test]
    public void AnExploderBlowsUpNextToAPlayerWhoStays()
    {
        World world = WorldWith(EnemyKind.Exploder, 5f);
        Run(world, 5f, (_, __) => (0f, 0f));
        Assert.That(world.Count, Is.Zero);
        Assert.That(world.Health, Is.LessThan(world.MaxHealth));
    }

    [Test]
    public void AnExploderMissesAPlayerWhoRunsOnceTheFuseIsLit()
    {
        World world = WorldWith(EnemyKind.Exploder, 5f);
        Run(world, 5f, (w, _) => w.Count > 0 && w.Powers.IsFuseLit(0) ? (-1f, 0f) : (0f, 0f));
        Assert.That(world.Count, Is.Zero, "it must still explode");
        Assert.That(world.Health, Is.EqualTo(world.MaxHealth));
    }

    [Test]
    public void AnExploderKilledInTimeDoesNotExplode()
    {
        World world = WorldWith(EnemyKind.Exploder, 1f);
        Run(world, 0.1f, (_, __) => (0f, 0f));
        Assert.That(world.Powers.IsFuseLit(0), Is.True);
        world.DamageEnemy(0, 100000f);
        Run(world, 2f, (_, __) => (0f, 0f));
        Assert.That(world.Kills, Is.EqualTo(1));
        Assert.That(world.Health, Is.EqualTo(world.MaxHealth));
    }

    [TestCase(0f)]
    [TestCase(15f)]
    public void TheExplosionReachesEquallyFarAtAnyTime(float minutes)
    {
        float edge = EnemyHazards.BlastRadius + World.PlayerRadius;
        World near = LaterWorld(minutes);
        near.Hazards.Explode(edge - 0.05f, 0f);
        Assert.That(near.Health, Is.LessThan(near.MaxHealth));

        World far = LaterWorld(minutes);
        far.Hazards.Explode(edge + 0.05f, 0f);
        Assert.That(far.Health, Is.EqualTo(far.MaxHealth));
    }

    [Test]
    public void AHeavyShotHitsAPlayerWhoStandsStill()
    {
        World world = WorldWith(null, 0f);
        world.Hazards.Fire(6f, 0f);
        Run(world, 3f, (_, __) => (0f, 0f));
        Assert.That(world.MaxHealth - world.Health, Is.GreaterThan(World.HitDamage * 1.5f));
        Assert.That(world.Hazards.ShotCount, Is.Zero);
    }

    [Test]
    public void AHeavyShotMissesAPlayerWhoStepsAside()
    {
        World world = WorldWith(null, 0f);
        world.Hazards.Fire(6f, 0f);
        Run(world, 5f, (_, seconds) => seconds < 0.5f ? (0f, 1f) : (0f, 0f));
        Assert.That(world.Health, Is.EqualTo(world.MaxHealth));
        Assert.That(world.Hazards.ShotCount, Is.Zero, "shots end by themselves");
    }

    [Test]
    public void ACannonKeepsItsDistanceAndFires()
    {
        World world = WorldWith(EnemyKind.Cannon, 7f);
        bool fired = false;
        Run(world, 5f, (w, _) =>
        {
            fired |= w.Hazards.ShotCount > 0;
            return (0f, 0f);
        });
        Assert.That(fired, Is.True);
        Assert.That(world.DistanceToPlayer(0), Is.GreaterThan(5f));
    }

    [Test]
    public void AMineIsSafeAtFirstAndThenHurts()
    {
        World world = WorldWith(null, 0f);
        world.Hazards.DropMine(0f, 0f);
        Run(world, 0.5f, (_, __) => (0f, 0f));
        Assert.That(world.Health, Is.EqualTo(world.MaxHealth));
        Run(world, 0.5f, (_, __) => (0f, 0f));
        Assert.That(world.Health, Is.LessThan(world.MaxHealth));
        Assert.That(world.Hazards.MineCount, Is.Zero);
    }

    [Test]
    public void AMinerDropsMinesThatEndByThemselves()
    {
        World world = WorldWith(EnemyKind.Miner, 5f);
        Run(world, 6f, (_, __) => (0f, 0f));
        Assert.That(world.Hazards.MineCount, Is.GreaterThan(0));
        world.DamageEnemy(0, 100000f);
        Run(world, 15f, (_, __) => (0f, 0f));
        Assert.That(world.Hazards.MineCount, Is.Zero);
    }

    [Test]
    public void TooManyMinesAndShotsAreIgnored()
    {
        World world = WorldWith(null, 0f);
        for (int i = 0; i < 100; i++)
        {
            world.Hazards.DropMine(9f, 0f);
            world.Hazards.Fire(9f, 0f);
        }

        Assert.That(world.Hazards.MineCount, Is.EqualTo(EnemyHazards.MaxMines));
        Assert.That(world.Hazards.ShotCount, Is.EqualTo(EnemyHazards.MaxShots));
    }

    private static World WorldWith(EnemyKind? kind, float distance)
    {
        var world = new World(2);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        if (kind.HasValue)
        {
            world.Spawn(kind.Value, distance, 0f);
        }

        return world;
    }

    // One long step, so that no choice changes the player.
    private static World LaterWorld(float minutes)
    {
        World world = WorldWith(null, 0f);
        if (minutes > 0f)
        {
            world.Step(minutes * 60f, 0f, 0f, spawn: false);
        }

        return world;
    }

    private static void Run(World world, float seconds, Func<World, float, (float X, float Y)> move)
    {
        int steps = (int)MathF.Round(seconds / Dt);
        for (int i = 0; i < steps; i++)
        {
            // Without weapons or extra health, whatever was picked.
            if (world.Phase == RoundPhase.Choosing)
            {
                world.Choose(0);
                for (int kind = 0; kind < Upgrades.KindCount; kind++)
                {
                    world.Upgrades.SetLevel((UpgradeKind)kind, 0);
                }
            }

            (float x, float y) = move(world, i * Dt);
            world.Step(Dt, x, y, spawn: false);
        }
    }
}
