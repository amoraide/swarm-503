using System;
using System.Threading.Tasks;
using NUnit.Framework;
using Swarm.Simulation;

/// <summary>
/// Plays whole rounds with simple bots. They show that the difficulty is sane, not that the game
/// is fun: people move and choose differently.
/// </summary>
public class BalanceTests
{
    private const int Rounds = 20;
    private const float LimitSeconds = 1800f;
    private const float Dt = 1f / 60f;

    [Test]
    public void StandingStillLoses()
    {
        Result result = Play("still", (World world) => (0f, 0f));
        Assert.That(result.AverageSeconds, Is.InRange(5f, 30f));
    }

    [Test]
    public void DodgingLastsMinutesButNobodyLastsForever()
    {
        Result result = Play("dodge", Dodge);
        Assert.That(result.AverageSeconds, Is.InRange(75f, 400f));
        Assert.That(result.LongestSeconds, Is.LessThan(LimitSeconds));
        Assert.That(result.SecondsPerChoice, Is.InRange(Upgrades.LeastSecondsPerChoice, 10.1f));
    }

    private static Result Play(string name, Func<World, (float X, float Y)> move)
    {
        var result = new Result();
        float shortest = float.MaxValue;
        float kills = 0f;
        float choices = 0f;
        var worlds = new World[Rounds];

        // Rounds do not share anything, so play them side by side.
        Parallel.For(0, Rounds, round =>
        {
            uint seed = (uint)round + 1;
            var world = new World(seed * 7919);
            var choice = new RandomSource(seed);
            while (!world.IsOver && world.Elapsed < LimitSeconds)
            {
                if (world.Phase == RoundPhase.Choosing)
                {
                    world.Choose((int)(choice.Next() * world.Upgrades.OfferCount));
                }

                (float x, float y) = move(world);
                world.Step(Dt, x, y);
            }

            worlds[round] = world;
        });

        foreach (World world in worlds)
        {
            result.AverageSeconds += world.Elapsed / Rounds;
            result.LongestSeconds = Math.Max(result.LongestSeconds, world.Elapsed);
            shortest = Math.Min(shortest, world.Elapsed);
            kills += world.Kills / (float)Rounds;
            choices += world.Upgrades.ChoicesDealt / (float)Rounds;
        }

        result.SecondsPerChoice = result.AverageSeconds / choices;
        Console.WriteLine(
            $"[Timing] bot {name}: {result.AverageSeconds:F0} s ({shortest:F0} to {result.LongestSeconds:F0}), " +
            $"{choices:F1} choices, one per {result.SecondsPerChoice:F1} s, {kills:F0} kills");
        return result;
    }

    // Moves away from close bugs.
    private static (float X, float Y) Dodge(World world)
    {
        float x = 0f;
        float y = 0f;
        for (int i = 0; i < world.Count; i++)
        {
            float dx = world.PlayerX - world.X[i];
            float dy = world.PlayerY - world.Y[i];
            float squared = (dx * dx) + (dy * dy) + 0.01f;
            if (squared < 25f)
            {
                x += dx / (squared * squared);
                y += dy / (squared * squared);
            }
        }

        float length = MathF.Sqrt((x * x) + (y * y));
        return length < 1e-5f ? (0f, 0f) : (x / length, y / length);
    }

    private struct Result
    {
        public float AverageSeconds;
        public float LongestSeconds;
        public float SecondsPerChoice;
    }
}
