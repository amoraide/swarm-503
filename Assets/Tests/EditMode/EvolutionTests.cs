using System;
using System.Collections.Generic;
using NUnit.Framework;
using Swarm.Game;
using Swarm.Simulation;

/// <summary>Weapon forms and tiers, and what may grow without a limit.</summary>
public class EvolutionTests
{
    private const float Dt = 1f / 60f;

    private static IEnumerable<TestCaseData> Forms()
    {
        for (int weapon = 0; weapon < Upgrades.WeaponCount; weapon++)
        {
            foreach (WeaponForm form in WeaponForms.For((UpgradeKind)weapon).ToArray())
            {
                yield return new TestCaseData((UpgradeKind)weapon, form);
            }
        }
    }

    [TestCase(UpgradeKind.Fireball, 2)]
    [TestCase(UpgradeKind.Sword, 3)]
    [TestCase(UpgradeKind.Blast, 2)]
    [TestCase(UpgradeKind.Lightning, 2)]
    [TestCase(UpgradeKind.Drones, 2)]
    public void AFinishedWeaponIsOfferedItsForms(UpgradeKind weapon, int forms)
    {
        World world = Unarmed();
        Upgrades upgrades = world.Upgrades;
        upgrades.SetLevel(weapon, WeaponForms.LastBasicLevel);
        DealNow(world);
        Assert.That(upgrades.IsEvolving, Is.True);
        Assert.That(upgrades.OfferCount, Is.EqualTo(forms));

        WeaponForm picked = upgrades.OfferedForm(1);
        world.Choose(1);
        Assert.That(upgrades.FormOf(weapon), Is.EqualTo(picked));
        Assert.That(upgrades.LevelOf(weapon), Is.EqualTo(WeaponForms.LastBasicLevel + 1));
        Assert.That(upgrades.TierOf(weapon), Is.EqualTo(2));

        DealNow(world);
        Assert.That(upgrades.IsEvolving, Is.False, "a weapon evolves once");
    }

    [Test]
    public void AWeaponDoesNotEvolveEarly()
    {
        World world = Unarmed();
        world.Upgrades.SetLevel(UpgradeKind.Sword, WeaponForms.LastBasicLevel - 1);
        DealNow(world);
        Assert.That(world.Upgrades.IsEvolving, Is.False);
    }

    [TestCase(WeaponForm.Greatsword)]
    [TestCase(WeaponForm.Polearm)]
    [TestCase(WeaponForm.Dagger)]
    public void AnEvolvedSwordStartsWithOneBladeAndGetsMore(WeaponForm form)
    {
        Assert.That(WeaponForms.Stats(UpgradeKind.Sword, WeaponForm.Basic, 5).Hits, Is.EqualTo(3));
        Assert.That(WeaponForms.Stats(UpgradeKind.Sword, form, 6).Hits, Is.EqualTo(1));
        Assert.That(WeaponForms.Stats(UpgradeKind.Sword, form, 8).Hits, Is.EqualTo(2));
        Assert.That(WeaponForms.Stats(UpgradeKind.Sword, form, 14).Hits, Is.EqualTo(5));
    }

    [Test]
    public void SwordFormsDifferAsTheirNamesSay()
    {
        WeaponStats great = WeaponForms.Stats(UpgradeKind.Sword, WeaponForm.Greatsword, 6);
        WeaponStats pole = WeaponForms.Stats(UpgradeKind.Sword, WeaponForm.Polearm, 6);
        WeaponStats dagger = WeaponForms.Stats(UpgradeKind.Sword, WeaponForm.Dagger, 6);
        Assert.That(pole.Reach, Is.GreaterThan(great.Reach));
        Assert.That(great.Reach, Is.GreaterThan(dagger.Reach));
        Assert.That(dagger.Speed, Is.GreaterThan(great.Speed));
        Assert.That(great.Speed, Is.GreaterThan(pole.Speed));

        // Damage is per second of contact, so one touch of a fast blade is weaker.
        Assert.That(dagger.Damage / dagger.Speed, Is.LessThan(great.Damage / great.Speed));
    }

    [TestCaseSource(nameof(Forms))]
    public void OnlyDamageGrowsForever(UpgradeKind weapon, WeaponForm form)
    {
        WeaponStats first = WeaponForms.Stats(weapon, form, 6);
        WeaponStats late = WeaponForms.Stats(weapon, form, 100);
        WeaponStats later = WeaponForms.Stats(weapon, form, 1000);
        Assert.That(later.Damage, Is.GreaterThan(late.Damage * 5f));
        Assert.That(later.Reach, Is.EqualTo(first.Reach));
        Assert.That(later.Size, Is.EqualTo(first.Size));
        Assert.That(later.Speed, Is.EqualTo(first.Speed));
        Assert.That(later.Seconds, Is.EqualTo(first.Seconds));
        Assert.That(later.Push, Is.EqualTo(first.Push));
        Assert.That(later.Splash, Is.EqualTo(first.Splash));
        Assert.That(later.Hits, Is.EqualTo(late.Hits));
        Assert.That(later.Hits, Is.LessThanOrEqualTo(WeaponForms.MaxHits));
    }

    [TestCaseSource(nameof(Forms))]
    public void EveryLevelIsStronger(UpgradeKind weapon, WeaponForm form)
    {
        for (int level = 7; level < 60; level++)
        {
            WeaponStats before = WeaponForms.Stats(weapon, form, level - 1);
            WeaponStats after = WeaponForms.Stats(weapon, form, level);
            Assert.That(after.Damage, Is.GreaterThan(before.Damage));
            Assert.That(after.Hits, Is.GreaterThanOrEqualTo(before.Hits));
        }
    }

    [TestCaseSource(nameof(Forms))]
    public void EveryFormKillsAloneAndHasCards(UpgradeKind weapon, WeaponForm form)
    {
        World world = Unarmed();
        world.Upgrades.SetForm(weapon, form, 6);
        world.Spawn(EnemyKind.Tough, 2.2f, 0f);
        Run(world, 4f);
        Assert.That(world.Kills, Is.EqualTo(1));
        Assert.That(UpgradeCards.Name(weapon, form), Is.Not.Empty);
        Assert.That(UpgradeCards.Description(weapon, form), Is.Not.Empty);
    }

    [TestCase(5, WeaponForm.Basic, 1)]
    [TestCase(6, WeaponForm.Dagger, 2)]
    [TestCase(9, WeaponForm.Dagger, 2)]
    [TestCase(10, WeaponForm.Dagger, 3)]
    [TestCase(14, WeaponForm.Dagger, 4)]
    [TestCase(500, WeaponForm.Dagger, 4)]
    public void TiersStopAtFour(int level, WeaponForm form, int tier) =>
        Assert.That(WeaponForms.Tier(form, level), Is.EqualTo(tier));

    [Test]
    public void AttackSpeedDoesNotLetTheBlastHoldBugsAway()
    {
        float slow = DistanceAfterWaves(0);
        float fast = DistanceAfterWaves(Upgrades.LastLevelOf(UpgradeKind.FireRate));
        Assert.That(slow, Is.LessThan(3f), "the bug must get close at all");
        Assert.That(fast, Is.LessThan(3f));
    }

    [Test]
    public void AFullSwarmAtVeryHighLevelsRuns()
    {
        for (int pick = 0; pick < 3; pick++)
        {
            var world = new World((uint)pick + 1, stressCount: 300);
            for (int weapon = 0; weapon < Upgrades.WeaponCount; weapon++)
            {
                ReadOnlySpan<WeaponForm> forms = WeaponForms.For((UpgradeKind)weapon);
                world.Upgrades.SetForm((UpgradeKind)weapon, forms[pick % forms.Length], 1000);
            }

            world.Upgrades.SetLevel(UpgradeKind.FireRate, 20);
            for (int i = 0; i < 60 * 30; i++)
            {
                world.Step(Dt, 1f, 0f);
            }

            Assert.That(world.Kills, Is.GreaterThan(100));
            Assert.That(float.IsNaN(world.PlayerX) || float.IsNaN(world.X[0]), Is.False);
        }
    }

    private static float DistanceAfterWaves(int fireRate)
    {
        World world = Unarmed();
        world.Upgrades.SetForm(UpgradeKind.Blast, WeaponForm.Nova, 6);
        world.Upgrades.SetLevel(UpgradeKind.FireRate, fireRate);
        world.Spawn(EnemyKind.Tough, 6f, 0f);
        world.EnemyHealth[0] = world.EnemyMaxHealth[0] = 1e9f;
        float closest = float.MaxValue;
        for (int i = 0; i < 60 * 8; i++)
        {
            Run(world, Dt);
            closest = Math.Min(closest, world.DistanceToPlayer(0));
        }

        return closest;
    }

    private static World Unarmed()
    {
        var world = new World(1);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        return world;
    }

    private static void DealNow(World world)
    {
        world.Upgrades.AddPoints(1000000);
        Run(world, Upgrades.LeastSecondsPerChoice + 0.1f);
        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Choosing));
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
