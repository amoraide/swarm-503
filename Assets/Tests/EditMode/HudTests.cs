using NUnit.Framework;
using Swarm.Game;
using Swarm.Simulation;

/// <summary>What the HUD shows: the controls hint for new players, and the bug count with no fps.</summary>
public class HudTests
{
    [Test]
    public void HintShowsAtTheStartOfAPlayingRound()
    {
        Assert.That(Hud.HintShown(RoundPhase.Playing, 0f), Is.True);
        Assert.That(Hud.HintShown(RoundPhase.Playing, Hud.HintSeconds - 0.01f), Is.True);
    }

    [Test]
    public void HintIsGoneAfterItsSecondsSoItDoesNotReturnMidRound()
    {
        Assert.That(Hud.HintShown(RoundPhase.Playing, Hud.HintSeconds), Is.False);
        Assert.That(Hud.HintShown(RoundPhase.Playing, 120f), Is.False);
    }

    [Test]
    public void HintIsNotShownOnGameOverOrCards()
    {
        Assert.That(Hud.HintShown(RoundPhase.Dead, 1f), Is.False);
        Assert.That(Hud.HintShown(RoundPhase.Choosing, 1f), Is.False);
    }

    [Test]
    public void HintTextNamesTheControls()
    {
        StringAssert.Contains("arrow keys", Hud.Hint);
        StringAssert.Contains("fire on their own", Hud.Hint);
    }

    [Test]
    public void BugsLineHasNoFrameRate()
    {
        Assert.That(Hud.BugsLine(11), Is.EqualTo("11 bugs"));
        StringAssert.DoesNotContain("fps", Hud.BugsLine(11));
    }
}
