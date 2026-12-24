using NUnit.Framework;
using Swarm.Game;
using Swarm.Simulation;
using UnityEngine;

/// <summary>Text of every size must fit on every screen.</summary>
public class LayoutTests
{
    private static readonly Rect[] Regions =
    {
        new Rect(0f, 40f, 1170f, 1960f),
        new Rect(0f, 0f, 640f, 1000f),
        new Rect(94f, 0f, 1500f, 700f),
        new Rect(0f, 0f, 2560f, 1300f),
        new Rect(0f, 0f, 900f, 700f),
    };

    [Test]
    public void PauseScreenFitsAndItsPartsDoNotOverlap(
        [ValueSource(nameof(Regions))] Rect region,
        [Values(0.75f, 0.875f, 1f, 1.15f, 1.3f)] float textScale)
    {
        StatsLayout layout = StatsLayout.Fit(region, textScale);
        AssertApart(region, layout.Title, layout.Player, layout.Bugs, layout.Footer);
    }

    [Test]
    public void CardsFitAndATapPicksTheOneUnderIt(
        [ValueSource(nameof(Regions))] Rect region,
        [Values(0.75f, 0.875f, 1f, 1.15f, 1.3f)] float textScale)
    {
        CardLayout layout = CardLayout.Fit(region, textScale);
        AssertApart(region, layout.Title, layout.Card(0), layout.Card(1), layout.Card(2));
        for (int i = 0; i < Upgrades.MaxOffers; i++)
        {
            Assert.That(layout.At(layout.Card(i).center, Upgrades.MaxOffers), Is.EqualTo(i));
            Assert.That(StatsLayout.ButtonTarget(PauseButton(region, textScale)).Overlaps(layout.Card(i)), Is.False, $"card {i} and the pause button");
        }

        Assert.That(layout.At(layout.Card(2).center, 2), Is.EqualTo(-1), "a card that is not offered");
        Assert.That(layout.At(region.min, Upgrades.MaxOffers), Is.EqualTo(-1));
    }

    [Test]
    public void LargerTextIsLargerOnPhones([Values(0, 1, 2)] int region)
    {
        float Text(float scale) => StatsLayout.Fit(Regions[region], scale).Line;
        Assert.That(Text(1.3f), Is.GreaterThan(1.05f * Text(1f)));
        Assert.That(Text(0.75f), Is.LessThan(0.95f * Text(1f)));
        Assert.That(CardLayout.Fit(Regions[region], 1.3f).Scale, Is.EqualTo(1.3f));
    }

    [Test]
    public void PauseButtonIsWholeAndLargeEnough(
        [ValueSource(nameof(Regions))] Rect region,
        [Values(0.75f, 0.875f, 1f, 1.15f, 1.3f)] float textScale)
    {
        Rect button = PauseButton(region, textScale);
        Assert.That(button.height, Is.GreaterThanOrEqualTo(44f * PixelRatio(region)));
        AssertApart(region, button);
    }

    [Test]
    public void BossMarkersStayClearOfTheClockAndPauseButton(
        [ValueSource(nameof(Regions))] Rect region,
        [Values(0.75f, 1f, 1.3f)] float textScale)
    {
        Rect button = PauseButton(region, textScale);
        float shortSide = Mathf.Min(region.xMax, region.yMax);
        Rect clear = StatsLayout.BelowHud(region, button, shortSide, textScale);
        Assert.That(clear.yMin, Is.GreaterThanOrEqualTo(button.yMax));
        Assert.That(clear.yMin, Is.GreaterThan(region.y + (0.09f * shortSide * textScale)));

        // The player is in the middle of the screen, and markers need room around it.
        var screen = new Vector2(region.xMax, region.yMax);
        Assert.That(clear.yMin, Is.LessThan(screen.y * 0.35f));
        var halfView = new Vector2(7f, 7f * screen.y / screen.x);
        Rect world = StatsLayout.InWorld(clear, screen, halfView);
        Assert.That(world.yMax, Is.LessThan(halfView.y), "the top of the screen is the top of the world");
        Assert.That(world.yMin, Is.EqualTo(-halfView.y).Within(0.001f));
        Assert.That(world.Contains(Vector2.zero), Is.True);
    }

    [Test]
    public void NothingIsPlacedUnderTheBar()
    {
        var region = new Rect(10f, 40f, 640f, 1000f);
        Assert.That(StatsLayout.Below(region, 0f), Is.EqualTo(region));
        Assert.That(StatsLayout.Below(region, 114f), Is.EqualTo(new Rect(10f, 114f, 640f, 926f)));
    }

    private static Rect PauseButton(Rect region, float textScale) =>
        StatsLayout.Button(region, region.xMax, PixelRatio(region), textScale);

    // What each screen in the list would have: the game never draws more than two pixels for one.
    private static float PixelRatio(Rect region) => region.width == 900f ? 1f : 2f;

    private static void AssertApart(Rect region, params Rect[] parts)
    {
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
    }
}
