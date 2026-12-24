using System;
using System.Diagnostics;
using NUnit.Framework;
using Swarm.Simulation;

public class WorldTests
{
    const float Dt = 1f / 60f;

    static float Distance(World w, int i) =>
        MathF.Sqrt((w.X[i] - w.PlayerX) * (w.X[i] - w.PlayerX) + (w.Y[i] - w.PlayerY) * (w.Y[i] - w.PlayerY));

    // The starting weapon would kill the bugs that these tests watch.
    static World Unarmed()
    {
        var w = new World(1);
        w.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        return w;
    }

    [Test]
    public void SameSeedGivesTheSameGame()
    {
        World a = new World(7), b = new World(7);
        for (int i = 0; i < 900; i++) { a.Step(Dt, 1, 0.3f); b.Step(Dt, 1, 0.3f); }
        Assert.That(a.Count, Is.EqualTo(b.Count).And.GreaterThan(6));
        CollectionAssert.AreEqual(a.X, b.X);
        CollectionAssert.AreEqual(a.Y, b.Y);
    }

    [TestCase(EnemyKind.Fast)]
    [TestCase(EnemyKind.Tough)]
    [TestCase(EnemyKind.Splitter)]
    public void EnemiesChaseThePlayer(EnemyKind kind)
    {
        World w = Unarmed();
        w.Spawn(kind, 10, 5);
        float before = Distance(w, 0);
        for (int i = 0; i < 60; i++) w.Step(Dt, 0, 0, spawn: false);
        Assert.That(Distance(w, 0), Is.LessThan(before - 1f));
    }

    [Test]
    public void DiagonalMovementIsNotFaster()
    {
        World w = Unarmed();
        for (int i = 0; i < 60; i++) w.Step(Dt, 1, 1, spawn: false);
        Assert.That(MathF.Sqrt(w.PlayerX * w.PlayerX + w.PlayerY * w.PlayerY), Is.EqualTo(World.PlayerSpeed).Within(0.01f));
    }

    [Test]
    public void StackedEnemiesSpreadOut()
    {
        World w = Unarmed();
        for (int i = 0; i < 10; i++) w.Spawn(EnemyKind.Fast, 12, 0);
        for (int i = 0; i < 120; i++) w.Step(Dt, 0, 0, spawn: false);
        for (int i = 0; i < 10; i++)
            for (int j = i + 1; j < 10; j++)
                Assert.That(MathF.Abs(w.X[i] - w.X[j]) + MathF.Abs(w.Y[i] - w.Y[j]), Is.GreaterThan(0.2f), $"{i} and {j}");
    }

    [Test]
    public void HitsHaveACooldownAndDeathEndsTheRound()
    {
        World w = Unarmed();
        for (int i = 0; i < 5; i++) w.Spawn(EnemyKind.Fast, 0.1f * i, 0);
        w.Step(Dt, 0, 0, spawn: false);
        Assert.That(w.Health, Is.EqualTo(World.StartingHealth - World.HitDamage).Within(0.01f));
        for (int i = 0; i < 60 * 8; i++) w.Step(Dt, 0, 0, spawn: false);
        Assert.That(w.Phase, Is.EqualTo(RoundPhase.Dead));
    }

    [Test]
    public void LeftBehindEnemiesComeBackToTheRing()
    {
        World w = Unarmed();
        w.Spawn(EnemyKind.Tough, 100, 0);
        w.Step(Dt, 0, 0, spawn: false);
        Assert.That(Distance(w, 0), Is.EqualTo(w.SpawnRadius).Within(0.01f));
    }

    [Test]
    public void SwarmNeverPassesTheLimit()
    {
        var w = new World(1, 5000);
        w.Step(Dt, 0, 0);
        Assert.That(w.Count, Is.EqualTo(World.MaxEnemies - 3 + 1), "a stress test leaves room for three bosses, and one is here");
        for (int i = 0; i < 5; i++)
        {
            w.Spawn(EnemyKind.Fast, 0, 0);
        }

        Assert.That(w.Count, Is.EqualTo(World.MaxEnemies));
    }

    [Test]
    public void EverythingGetsHarderOverTime()
    {
        World w = Unarmed();
        w.Spawn(EnemyKind.Tough, 6, 0);
        float health = w.EnemyHealth[0];
        w.DamageEnemy(0, 1000);
        for (int i = 0; i < 120 * 60; i++)
        {
            if (w.Phase == RoundPhase.Choosing)
            {
                w.Choose(0);
            }

            w.Step(Dt, 1, 0, spawn: false);
        }

        w.Spawn(EnemyKind.Tough, w.PlayerX + 6, 0);
        Assert.That(w.EnemyHealth[w.Count - 1], Is.GreaterThan(health * 1.5f));
        Assert.That(w.SpeedFactor, Is.GreaterThan(1.1f));
        Assert.That(w.DamageFactor, Is.GreaterThan(1.3f));
    }

    [Test]
    public void FiveHundredEnemiesStayCheap()
    {
        var w = new World(1, 500);
        for (int i = 0; i < 600; i++) w.Step(Dt, 0, 0);
        var clock = Stopwatch.StartNew();
        for (int i = 0; i < 600; i++) w.Step(Dt, 0, 0);
        double ms = clock.Elapsed.TotalMilliseconds / 600;
        Console.WriteLine($"[Timing] 500 enemies packed: {ms:F3} ms per step");
        Assert.That(ms, Is.LessThan(2));
    }
}
