using NUnit.Framework;
using Swarm.Game;
using Swarm.Simulation;

/// <summary>What is read out to someone who cannot see the game, and the keys it names.</summary>
public class AnnouncerTests
{
    private const float Step = 1f / 60f;

    [Test]
    public void NothingIsSaidWhilePlaying()
    {
        var announcer = new Announcer();
        var world = new World(1);
        Assert.That(announcer.Next(world), Is.Null);
        world.Step(Step, 0f, 0f);
        Assert.That(announcer.Next(world), Is.Null);
    }

    [Test]
    public void AChoiceIsSaidOnceWithItsKeysAndClearedAfterwards()
    {
        var announcer = new Announcer();
        World world = ToChoice();
        string said = announcer.Next(world);
        StringAssert.StartsWith("Pick a power-up.", said);
        for (int i = 0; i < world.Upgrades.OfferCount; i++)
        {
            UpgradeKind kind = world.Upgrades.Offer(i);
            WeaponForm form = UpgradeCards.Form(world.Upgrades, i);
            StringAssert.Contains(
                $"Press {i + 1} for {UpgradeCards.Name(kind, form)}: {UpgradeCards.Description(kind, form)}. {UpgradeCards.Progress(world.Upgrades, i)}.",
                said);
        }

        Assert.That(announcer.Next(world), Is.Null, "not every frame");
        world.Choose(0);
        Assert.That(announcer.Next(world), Is.Empty, "so that the same words are read again next time");
        Assert.That(announcer.Next(world), Is.Null);
    }

    [Test]
    public void GameOverIsSaidOnceAsTheScreenShowsIt()
    {
        var announcer = new Announcer();
        var world = new World(1);
        while (!world.IsOver)
        {
            world.Step(Step, 0f, 0f);
            world.Choose(0);
        }

        Assert.That(
            announcer.Next(world),
            Is.EqualTo($"{Hud.GameOver}. {Hud.ResultLine((int)world.Elapsed, world.Kills)}. {Hud.PlayAgain}."));
        Assert.That(announcer.Next(world), Is.Null);
        Assert.That(announcer.Next(new World(2)), Is.Empty, "a new round clears it");
    }

    [Test]
    public void TheResultLineHasTheTimeAsAClock() =>
        Assert.That(Hud.ResultLine(65, 230), Is.EqualTo("You lasted 1:05 and squashed 230 bugs"));

    [Test]
    public void TheKeysAreNamed()
    {
        StringAssert.Contains("P pauses", Hud.Hint);
        Assert.That(StatsPanel.Footer, Is.EqualTo("Press P or tap to keep playing"));
        Assert.That(UpgradeCards.Key(0), Is.EqualTo("1"));
        Assert.That(UpgradeCards.Key(2), Is.EqualTo("3"));
    }

    private static World ToChoice()
    {
        var world = new World(1);
        // Enough points for a choice at once, before standing still gets the player killed.
        world.Upgrades.AddPoints(world.Upgrades.PointsNeeded);
        while (world.Phase == RoundPhase.Playing)
        {
            world.Step(Step, 0f, 0f);
        }

        Assert.That(world.Phase, Is.EqualTo(RoundPhase.Choosing));
        return world;
    }
}
