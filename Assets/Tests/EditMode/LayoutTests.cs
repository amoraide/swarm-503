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

    // A phone of 390 by 844 page pixels, held upright and on its side.
    private static readonly Rect Portrait = new Rect(0f, 0f, 780f, 1688f);
    private static readonly Rect Landscape = new Rect(0f, 0f, 1688f, 780f);

    private static readonly CardWords Usual = new CardWords(
        "Pick a power-up",
        new[] { "Fireball", "Lightning", "Attack speed" },
        new[] { "Shoots the nearest bug", "Bolts that jump from bug to bug", "Every weapon works 15% faster" },
        new[] { "Level 4 to 5, then it evolves", "New", "Level 1 to 2" });

    [Test]
    public void PauseScreenFitsAndItsPartsDoNotOverlap(
        [ValueSource(nameof(Regions))] Rect region,
        [Values(0.75f, 0.875f, 1f, 1.15f, 1.3f, 2f)] float textScale)
    {
        StatsLayout layout = StatsLayout.Fit(region, textScale);
        AssertApart(region, layout.Title, layout.Player, layout.Bugs, layout.Footer);
    }

    [Test]
    public void CardsFitAndATapPicksTheOneUnderIt(
        [ValueSource(nameof(Regions))] Rect region,
        [Values(0.75f, 0.875f, 1f, 1.15f, 1.3f, 2f)] float textScale)
    {
        CardLayout layout = CardLayout.Fit(region, textScale, null, PauseButton(region, textScale));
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
    public void CardTextAtTwiceTheSizeIsLargerThanBeforeOnAPhone()
    {
        foreach (Rect region in new[] { Portrait, Landscape })
        {
            Rect button = PauseButton(region, 2f);
            CardLayout largest = CardLayout.Fit(region, 2f, Usual, button);
            Assert.That(largest.Scale, Is.GreaterThan(1.2f * CardLayout.Fit(region, 1.3f).Scale), $"{region}");
            AssertApart(region, largest.Title, largest.Card(0), largest.Card(1), largest.Card(2));
        }
    }

    [Test]
    public void CardTextIsNeverSmallerThanBefore([ValueSource(nameof(Regions))] Rect region) =>
        Assert.That(CardLayout.Fit(region, 2f).Scale, Is.GreaterThanOrEqualTo(CardLayout.Fit(region, 1.3f).Scale));

    [Test]
    public void EveryWordOfALargerCardHasRoom(
        [ValueSource(nameof(Regions))] Rect region, [Values(true, false)] bool usual)
    {
        CardWords words = usual ? Usual : CardWords.Longest;
        CardLayout layout = CardLayout.Fit(region, 2f, words, PauseButton(region, 2f));
        if (layout.Scale <= CardLayout.Fit(region, 1.3f).Scale)
        {
            Assert.Ignore("this screen has no room for larger cards");
        }

        float text = layout.Unit * layout.Scale;
        float inside = layout.Card(0).width - (4f * layout.Unit);
        AssertRoom(words.Names, 6.5f * text, inside - (2f * layout.NameInset), layout.DescriptionTop - layout.NameTop);
        AssertRoom(words.Descriptions, 4f * text, inside, layout.ProgressTop - layout.DescriptionTop);
        AssertRoom(words.Progress, 3.6f * text, inside, layout.Card(0).height - layout.ProgressTop);
    }

    [Test]
    public void HudTextIsLargerAtTwiceTheSize()
    {
        // The HUD draws at exactly the size asked for, so only the screens that fit it can shrink it.
        Assert.That(TextFit.Largest(2f, scale => true), Is.EqualTo(2f));
        Assert.That(TextFit.Largest(2f, scale => scale < 1.6f), Is.EqualTo(1.55f).Within(0.01f));
        Assert.That(TextFit.Largest(2f, scale => false), Is.EqualTo(1.3f));
        Assert.That(TextFit.Largest(1.3f, scale => false), Is.EqualTo(1.3f));
        Assert.That(TextFit.Largest(1f, scale => false), Is.EqualTo(1f));
    }

    [Test]
    public void WordsWrapAndALongWordNeverFits()
    {
        Assert.That(TextFit.Lines("bug bug", 10f, 100f), Is.EqualTo(1));
        Assert.That(TextFit.Lines("bug bug bug bug", 10f, 30f), Is.EqualTo(4));
        Assert.That(TextFit.Lines("lightning", 10f, 30f), Is.EqualTo(int.MaxValue));
    }

    [Test]
    public void TheClockSplitsOnAPhoneButNotOnAWideScreen()
    {
        Assert.That(Splits(Portrait, 2f), Is.True);
        Assert.That(Splits(Landscape, 2f), Is.False);
    }

    [Test]
    public void TheClockNeverSplitsAtTheSizesOfTheWebsites(
        [ValueSource(nameof(Regions))] Rect region,
        [Values(0.75f, 0.875f, 1f, 1.15f, 1.3f)] float textScale) =>
        Assert.That(Splits(region, textScale), Is.False);

    [Test]
    public void ASplitClockTakesMoreRoomAboveTheBossMarkers()
    {
        Rect button = PauseButton(Portrait, 2f);
        float split = StatsLayout.BelowHud(Portrait, button, Portrait.width, 2f).yMin;

        // Three lines, as drawn: the clock, the best time and the bugs.
        float unit = Portrait.width / 100f;
        float drawn = (3f + 1f + (((2f * 5.5f) + 3.5f) * TextFit.LineHeight * 2f)) * unit;
        Assert.That(split, Is.GreaterThanOrEqualTo(drawn));
    }

    [Test]
    public void TheLargestTextNeverSqueezesThePauseScreen([ValueSource(nameof(Regions))] Rect region)
    {
        StatsLayout largest = StatsLayout.Fit(region, 2f);
        StatsLayout before = StatsLayout.Fit(region, 1.3f);
        Assert.That(largest.Unit, Is.GreaterThanOrEqualTo(before.Unit - 0.001f), "the columns are narrower");
        Assert.That(largest.Line, Is.GreaterThanOrEqualTo(before.Line - 0.001f), "the text is smaller");
    }

    [Test]
    public void PauseButtonIsWholeAndLargeEnough(
        [ValueSource(nameof(Regions))] Rect region,
        [Values(0.75f, 0.875f, 1f, 1.15f, 1.3f, 2f)] float textScale)
    {
        Rect button = PauseButton(region, textScale);
        Assert.That(button.height, Is.GreaterThanOrEqualTo(44f * PixelRatio(region)));
        AssertApart(region, button);
    }

    [Test]
    public void BossMarkersStayClearOfTheClockAndPauseButton(
        [ValueSource(nameof(Regions))] Rect region,
        [Values(0.75f, 1f, 1.3f, 2f)] float textScale)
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

    private static bool Splits(Rect region, float textScale) =>
        StatsLayout.SplitsClock(region, PauseButton(region, textScale), Mathf.Min(region.width, region.height), textScale);

    private static void AssertRoom(string[] texts, float size, float width, float height)
    {
        foreach (string text in texts)
        {
            float needed = TextFit.Lines(text, size, width) * size * TextFit.LineHeight;
            Assert.That(needed, Is.LessThanOrEqualTo(height + 0.01f), text);
        }
    }

    private static Rect PauseButton(Rect region, float textScale) =>
        StatsLayout.Button(region, region.xMax, PixelRatio(region), Mathf.Min(textScale, 1.3f));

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

    [Test]
    public void ATitleOnlyBreaksBetweenWords()
    {
        Assert.That(TextFit.Wrapped("Pick a power-up", 117f, 780f), Is.EqualTo("Pick a\npower-up"));
        Assert.That(TextFit.Wrapped("Pick a power-up", 50f, 780f), Is.EqualTo("Pick a power-up"));
    }
}
