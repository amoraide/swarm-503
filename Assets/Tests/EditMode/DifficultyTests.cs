using System;
using System.Collections.Generic;
using NUnit.Framework;
using Swarm.Simulation;

/// <summary>Lightning bolts, how soon bugs act, what stays on the ground, and the mix of a long round.</summary>
public class DifficultyTests
{
    private const float Dt = 1f / 60f;

    // So much health that no bug dies while it is being counted.
    private const float Unkillable = 1e9f;

    // Spawned bugs this far out cannot reach the player or use a power.
    private const float FarAway = 1000f;

    // The most bugs that spawning fills the swarm to, to keep the frame rate. The rules keep it private.
    private const int EnemyLimit = 400;

    private static readonly WeaponForm[] LightningForms = { WeaponForm.Basic, WeaponForm.Chain, WeaponForm.Thunderbolt };

    [TestCaseSource(nameof(Lightning))]
    public void LightningFiresAsManyBoltsAsItsStatsSay(WeaponForm form)
    {
        int first = 0;
        int most = 0;
        foreach (int level in LevelsOf(form, 200))
        {
            World world = WithLightning(form, level);
            SpawnCluster(world, 80);
            int expected = world.Arsenal.StatsOf(UpgradeKind.Lightning).Bolts;

            world.Step(Dt, 0f, 0f, spawn: false);

            int bolts = 0;
            for (int corner = 1; corner < world.Arsenal.LightningPoints; corner++)
            {
                // Every bolt starts at the player, which is corner 0.
                bolts += world.Arsenal.LightningFrom[corner] == 0 ? 1 : 0;
            }

            Assert.That(bolts, Is.EqualTo(expected), $"level {level}");
            Assert.That(bolts, Is.InRange(1, WeaponForms.MaxBolts), $"level {level}");
            first = first == 0 ? bolts : first;
            most = Math.Max(most, bolts);
        }

        Assert.That(most, Is.GreaterThan(first), "later levels add bolts");
    }

    [TestCaseSource(nameof(Lightning))]
    public void BoltsStrikeEveryBugInRangeBeforeAnyBugTwice(WeaponForm form)
    {
        foreach (int level in LevelsOf(form, 30))
        {
            foreach (int bugs in new[] { 2, 7, 12, 80 })
            {
                World world = WithLightning(form, level);
                SpawnCluster(world, bugs);

                world.Step(Dt, 0f, 0f, spawn: false);

                var struck = new HashSet<(float, float)>();
                for (int corner = 1; corner < world.Arsenal.LightningPoints; corner++)
                {
                    bool fresh = struck.Add((world.Arsenal.LightningX[corner], world.Arsenal.LightningY[corner]));
                    Assert.That(fresh || struck.Count == bugs, Is.True, $"level {level}, {bugs} bugs, corner {corner}");
                }

                int strikes = world.Arsenal.LightningPoints - 1;
                Assert.That(struck.Count, Is.EqualTo(Math.Min(bugs, strikes)), $"level {level}, {bugs} bugs");
            }
        }
    }

    [TestCaseSource(nameof(Lightning))]
    public void EveryBoltStrikesABugThatIsAlone(WeaponForm form)
    {
        foreach (int level in LevelsOf(form, 30))
        {
            World world = WithLightning(form, level);
            SpawnCluster(world, 1);
            int bolts = world.Arsenal.StatsOf(UpgradeKind.Lightning).Bolts;
            float damage = world.Arsenal.DamageOf(UpgradeKind.Lightning);
            // Small enough that a float still shows each strike.
            world.EnemyHealth[0] = world.EnemyMaxHealth[0] = 1e6f;

            world.Step(Dt, 0f, 0f, spawn: false);

            Assert.That(world.Arsenal.LightningPoints - 1, Is.EqualTo(bolts), $"level {level}");
            Assert.That(1e6f - world.EnemyHealth[0], Is.EqualTo(bolts * damage).Within(1f), $"level {level}");
        }
    }

    [TestCase(EnemyKind.Nest)]
    [TestCase(EnemyKind.Cannon)]
    public void ANewBugActsSoonerThanItDoesAfterwards(EnemyKind kind)
    {
        var world = new World(2);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        world.Spawn(kind, 6f, 0f);
        var actions = new List<float>();
        int before = 0;
        for (int i = 0; i < 60 * 12 && actions.Count < 2; i++)
        {
            StepUnarmed(world);

            // A nest adds drones, and a cannon adds a shot.
            int now = kind == EnemyKind.Nest ? world.Count : world.Hazards.ShotCount;
            if (now > before && i > 0)
            {
                actions.Add(i * Dt);
            }

            before = now;
        }

        Assert.That(actions.Count, Is.EqualTo(2));
        Assert.That(actions[0], Is.LessThan(0.7f * (actions[1] - actions[0])));
    }

    [Test]
    public void ANewExploderStillGivesItsWholeFuse()
    {
        var world = new World(2);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        world.Spawn(EnemyKind.Exploder, 1.5f, 0f);
        int steps = 0;
        while (world.Count > 0 && steps < 60 * 3)
        {
            StepUnarmed(world);
            steps++;
        }

        Assert.That(world.Count, Is.Zero, "it explodes");
        Assert.That(steps * Dt, Is.GreaterThan(0.7f), "seconds to get away");
    }

    [Test]
    public void MinesDisappearByThemselves()
    {
        var world = new World(2);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        world.Hazards.DropMine(9f, 0f);
        for (int i = 0; i < 60 * 5; i++)
        {
            StepUnarmed(world);
        }

        world.Hazards.DropMine(-9f, 0f);
        Assert.That(world.Hazards.MineCount, Is.EqualTo(2), "a mine stays for a while");

        for (int i = 0; i < 60 * 30; i++)
        {
            StepUnarmed(world);
        }

        Assert.That(world.Hazards.MineCount, Is.Zero);
    }

    [Test]
    public void WeaponsDoNotRemoveEnemyShotsOrMines()
    {
        // Three rounds of picks cover every form of every weapon.
        for (int pick = 0; pick < 3; pick++)
        {
            var world = new World(2);
            for (int weapon = 0; weapon < Upgrades.WeaponCount; weapon++)
            {
                ReadOnlySpan<WeaponForm> forms = WeaponForms.For((UpgradeKind)weapon);
                world.Upgrades.SetForm((UpgradeKind)weapon, forms[pick % forms.Length], 30);
            }

            for (int i = 0; i < 8; i++)
            {
                float x = MathF.Cos(i * MathF.PI / 4f);
                float y = MathF.Sin(i * MathF.PI / 4f);
                world.Hazards.DropMine(2f * x, 2f * y);
                world.Hazards.DropMine(4f * x, 4f * y);

                // Too far to reach the player within the second that follows.
                world.Hazards.Fire(6f * x, 6f * y);
                world.Spawn(EnemyKind.Tough, 3f * x, 3f * y);
                world.EnemyHealth[i] = world.EnemyMaxHealth[i] = 1e6f;
            }

            for (int i = 0; i < 60; i++)
            {
                world.Step(Dt, 0f, 0f, spawn: false);
            }

            Assert.That(world.EnemyHealth[0], Is.LessThan(1e6f), "the weapons must be working");
            Assert.That(world.Hazards.MineCount, Is.EqualTo(16), $"pick {pick}");
            Assert.That(world.Hazards.ShotCount, Is.EqualTo(8), $"pick {pick}");
        }
    }

    [Test]
    public void LaterTheSwarmHasMoreDangerousBugsAndFewerFastOnes()
    {
        for (uint seed = 1; seed <= 5; seed++)
        {
            (float earlyDanger, float earlyFast) = Shares(SwarmAt(seed, 1.5f));
            (float lateDanger, float lateFast) = Shares(SwarmAt(seed, 7f));

            Assert.That(lateDanger, Is.GreaterThan(earlyDanger + 0.05f), $"seed {seed}");
            Assert.That(lateFast, Is.LessThan(earlyFast * 0.85f), $"seed {seed}");
        }
    }

    [Test]
    public void ALongRoundStaysWithinTheLimits()
    {
        World world = FarOffWorld(3);
        var most = new int[(int)EnemyKind.Boss + 1];
        int mostSpawned = 0;
        while (world.Elapsed < 12f * 60f)
        {
            world.Choose(0);
            world.Step(0.25f, 0f, 0f);
            var now = new int[most.Length];
            int killed = 0;
            for (int i = 0; i < world.Count; i++)
            {
                EnemyKind kind = world.Kinds[i];
                now[(int)kind]++;

                // Held back, so that nothing reaches the player in all this time.
                float angle = i * 2f * MathF.PI / world.Count;
                world.Place(i, FarAway * MathF.Cos(angle), FarAway * MathF.Sin(angle));

                // Makes room all the time, so that every limit is tried again and again. A
                // splitter is turned into a fast bug first, so that it leaves nothing behind.
                if ((kind == EnemyKind.Fast || kind == EnemyKind.Tough || kind == EnemyKind.Splitter) && killed < 4)
                {
                    world.Kinds[i] = EnemyKind.Fast;
                    world.EnemyHealth[i] = 0f;
                    killed++;
                }
            }

            for (int kind = 0; kind < most.Length; kind++)
            {
                most[kind] = Math.Max(most[kind], now[kind]);
            }

            // Bosses come on top of the limit.
            mostSpawned = Math.Max(mostSpawned, world.Count - now[(int)EnemyKind.Boss]);
        }

        Assert.That(world.IsOver, Is.False);
        Assert.That(mostSpawned, Is.InRange(EnemyLimit - 5, EnemyLimit), "the swarm fills up and stops");
        Assert.That(most[(int)EnemyKind.Brute], Is.InRange(1, 14), "brutes");
        Assert.That(most[(int)EnemyKind.Laser], Is.InRange(1, 12), "lasers");
        Assert.That(most[(int)EnemyKind.Cannon], Is.InRange(1, 14), "cannons");
        Assert.That(most[(int)EnemyKind.Miner], Is.InRange(1, 5), "miners");
    }

    private static IEnumerable<TestCaseData> Lightning()
    {
        foreach (WeaponForm form in LightningForms)
        {
            yield return new TestCaseData(form);
        }
    }

    // Every level that the form can have, up to a last one.
    private static IEnumerable<int> LevelsOf(WeaponForm form, int last)
    {
        bool basic = form == WeaponForm.Basic;
        int to = basic ? WeaponForms.LastBasicLevel : last;
        for (int level = basic ? 1 : WeaponForms.LastBasicLevel + 1; level <= to; level++)
        {
            yield return level;
        }
    }

    // A world with lightning as its only weapon.
    private static World WithLightning(WeaponForm form, int level)
    {
        var world = new World(1);
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        if (form == WeaponForm.Basic)
        {
            world.Upgrades.SetLevel(UpgradeKind.Lightning, level);
        }
        else
        {
            world.Upgrades.SetForm(UpgradeKind.Lightning, form, level);
        }

        return world;
    }

    // Bugs so close together that each is within jumping range of every other.
    private static void SpawnCluster(World world, int bugs)
    {
        for (int i = 0; i < bugs; i++)
        {
            float distance = MathF.Sqrt((i + 0.5f) / bugs);
            float angle = i * 2.4f;
            world.Spawn(EnemyKind.Drone, 3f + (distance * MathF.Cos(angle)), distance * MathF.Sin(angle));
            world.EnemyHealth[i] = world.EnemyMaxHealth[i] = Unkillable;
        }
    }

    // One step without any weapon, whatever a choice gives.
    private static void StepUnarmed(World world)
    {
        world.Choose(0);
        for (int kind = 0; kind < Upgrades.KindCount; kind++)
        {
            world.Upgrades.SetLevel((UpgradeKind)kind, 0);
        }

        world.Step(Dt, 0f, 0f, spawn: false);
    }

    private static World FarOffWorld(uint seed)
    {
        var world = new World(seed) { SpawnRadius = FarAway };
        world.Upgrades.SetLevel(UpgradeKind.Fireball, 0);
        return world;
    }

    // The swarm that fills an empty world at this time of a round.
    private static World SwarmAt(uint seed, float minutes)
    {
        World world = FarOffWorld(seed);
        world.Step(minutes * 60f, 0f, 0f, spawn: false);
        int before;
        do
        {
            before = world.Count;
            world.Choose(0);
            world.Step(0.1f, 0f, 0f);
        }
        while (world.Count > before);

        return world;
    }

    private static (float Danger, float Fast) Shares(World world)
    {
        int danger = 0;
        int fast = 0;
        for (int i = 0; i < world.Count; i++)
        {
            EnemyKind kind = world.Kinds[i];
            danger += kind == EnemyKind.Laser || kind == EnemyKind.Cannon
                || kind == EnemyKind.Miner || kind == EnemyKind.Brute ? 1 : 0;
            fast += kind == EnemyKind.Fast ? 1 : 0;
        }

        return (danger / (float)world.Count, fast / (float)world.Count);
    }
}
