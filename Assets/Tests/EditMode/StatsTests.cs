using NUnit.Framework;
using Swarm.Game;
using Swarm.Simulation;
using UnityEngine;

/// <summary>The numbers on the pause screen must be what the rules really do.</summary>
public class StatsTests
{
    private const float Dt = 1f / 60f;

    [TestCase(0)]
    [TestCase(3)]
    public void MoveSpeedShownIsTheDistanceMoved(int level)
    {
        var world = new World(1);
        world.Upgrades.SetLevel(UpgradeKind.MoveSpeed, level);
        float shown = world.PlayerMoveSpeed;
        world.Step(Dt, 1f, 0f, spawn: false);
        Assert.That(world.PlayerX / Dt, Is.EqualTo(shown).Within(0.01f));
    }

    [TestCase(EnemyKind.Fast)]
    [TestCase(EnemyKind.Boss)]
    public void BugNumbersShownAreWhatTheyDo(EnemyKind kind)
    {
        World world = LateWorld();
        world.Spawn(kind, 8f, 0f);
        Assert.That(world.EnemyMaxHealth[0], Is.EqualTo(world.HealthOf(kind)));
        world.Step(Dt, 0f, 0f, spawn: false);
        Assert.That((8f - world.X[0]) / Dt, Is.EqualTo(world.SpeedOf(kind)).Within(0.01f));

        world.Place(0, 0.5f, 0f);
        world.Step(Dt, 0f, 0f, spawn: false);
        Assert.That(World.MaxHealth - world.Health, Is.EqualTo(world.DamageOf(kind)).Within(0.01f));
    }

    [Test]
    public void ArmourNumbersShownMatchABugWithBrokenArmour()
    {
        World world = LateWorld();
        world.Spawn(EnemyKind.Armoured, 8f, 0f);
        world.DamageEnemy(0, 1e6f);
        Assert.That(world.EnemyHealth[0], Is.EqualTo(world.HealthOf(EnemyKind.Armoured, true)).Within(2).Percent);
        world.Step(Dt, 0f, 0f, spawn: false);
        Assert.That((8f - world.X[0]) / Dt, Is.EqualTo(world.SpeedOf(EnemyKind.Armoured, true)).Within(0.01f));
    }

    [TestCase(UpgradeKind.Blast)]
    [TestCase(UpgradeKind.Lightning)]
    public void WeaponDamageShownIsTheHealthLost(UpgradeKind weapon)
    {
        var world = new World(1);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        world.Upgrades.SetLevel(weapon, 2);
        world.Spawn(EnemyKind.Boss, 2f, 0f);
        for (int i = 0; i < 60 && world.EnemyHealth[0] >= world.EnemyMaxHealth[0]; i++)
        {
            world.Step(Dt, 0f, 0f, spawn: false);
        }

        float lost = world.EnemyMaxHealth[0] - world.EnemyHealth[0];
        Assert.That(lost, Is.EqualTo(world.Arsenal.DamageOf(weapon)).Within(0.01f));
    }

    [Test]
    public void EveryChoiceTakenMakesWeaponsStronger()
    {
        var world = new World(1);
        world.Step(Upgrades.SecondsPerChoice, 0f, 0f, spawn: false);
        Assert.That(world.WeaponPower, Is.EqualTo(1f), "an offer that is not taken yet");
        world.Choose(0);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 1);
        Assert.That(world.WeaponPower, Is.EqualTo(1.05f).Within(0.0001f));
        Assert.That(world.Arsenal.DamageOf(UpgradeKind.Fireball), Is.EqualTo(10.5f).Within(0.001f));
    }

    [Test]
    public void OnlyBugsThatAppearedAreMet()
    {
        var world = new World(1);
        world.Spawn(EnemyKind.Nest, 6f, 0f);
        Assert.That(world.HasMet(EnemyKind.Nest), Is.True);
        Assert.That(world.HasMet(EnemyKind.Boss), Is.False);
    }

    [TestCase(1170f, 2000f)]
    [TestCase(2560f, 1300f)]
    [TestCase(1300f, 600f)]
    [TestCase(900f, 700f)]
    public void PauseScreenFitsAndItsPartsDoNotOverlap(float width, float height)
    {
        var region = new Rect(0f, 40f, width, height - 40f);
        StatsLayout layout = StatsLayout.Fit(region);
        Rect button = StatsLayout.Button(region);
        Rect[] parts = { layout.Title, layout.Player, layout.Bugs, layout.Footer };
        for (int i = 0; i < parts.Length; i++)
        {
            Assert.That(parts[i].xMin, Is.GreaterThanOrEqualTo(region.xMin - 0.01f));
            Assert.That(parts[i].xMax, Is.LessThanOrEqualTo(region.xMax + 0.01f));
            Assert.That(parts[i].yMin, Is.GreaterThanOrEqualTo(region.yMin - 0.01f));
            Assert.That(parts[i].yMax, Is.LessThanOrEqualTo(region.yMax + 0.01f));
            for (int j = 0; j < i; j++)
            {
                // Touching edges are fine, so shrink one of them slightly.
                Rect smaller = parts[i];
                smaller.yMin += 0.1f;
                smaller.yMax -= 0.1f;
                Assert.That(smaller.Overlaps(parts[j]), Is.False, $"parts {i} and {j}");
            }
        }

        for (int i = 0; i < Upgrades.MaxOffers; i++)
        {
            Assert.That(button.Overlaps(UpgradeCards.Area(i, width, height)), Is.False, $"card {i}");
        }
    }

    // Two minutes in, so that every number has grown. Ends between choices, because the player
    // cannot be hurt just after one.
    private static World LateWorld()
    {
        var world = new World(1);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        for (int i = 0; i < 125; i++)
        {
            world.Step(1f, 0f, 0f, spawn: false);
            while (world.Phase == RoundPhase.Choosing)
            {
                world.Choose(0);
                for (int kind = 0; kind < Upgrades.KindCount; kind++)
                {
                    world.Upgrades.SetLevel((UpgradeKind)kind, 0);
                }
            }
        }

        return world;
    }
}
