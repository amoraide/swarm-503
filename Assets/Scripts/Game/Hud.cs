using Swarm.Simulation;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// Text on top of the game. Uses IMGUI because a few labels do not justify downloading a UI
    /// package. Strings are rebuilt once a second, since building them every frame feeds the
    /// garbage collector.
    /// </summary>
    public sealed class Hud
    {
        private readonly StatsPanel stats = new StatsPanel();
        private readonly GUIContent content = new GUIContent();
        private Palette palette;
        private float textScale = 1f;
        private float pageScale = 1f;
        private GUIStyle style;
        private string score = string.Empty;
        private string time = string.Empty;
        private string best = string.Empty;
        private string result = string.Empty;
        private string bugs = string.Empty;
        // The text of the cards, built once for each choice.
        private CardWords cards;
        private Upgrades shownUpgrades;
        private int shownChoice;
        private int shownSecond = -1;
        private int shownBest = -1;

        /// <summary>Seconds at the start of a round in which the controls hint is shown.</summary>
        public const float HintSeconds = 5f;

        /// <summary>One line for players who have not played before. It is not repeated mid-round.</summary>
        public const string Hint = "Drag or use arrow keys. P pauses.\nWeapons fire on their own.";

        /// <summary>The heading when a round ends.</summary>
        public const string GameOver = "Game over";

        /// <summary>How to start the next round.</summary>
        public const string PlayAgain = "Tap, Space or Enter to play again";

        /// <summary>How long a round lasted and what it squashed.</summary>
        public static string ResultLine(int seconds, int kills) => $"You lasted {Clock(seconds)} and squashed {kills} bugs";

        /// <summary>True while the controls hint should be drawn.</summary>
        public static bool HintShown(RoundPhase phase, float elapsed) =>
            phase == RoundPhase.Playing && elapsed < HintSeconds;

        /// <summary>The line under the clock: the number of bugs left on screen.</summary>
        public static string BugsLine(int count) => $"{count} bugs";

        /// <summary>Changes the colours and text size. Call it before drawing.</summary>
        public void Apply(Palette newPalette, float newTextScale, float newPageScale)
        {
            palette = newPalette;
            textScale = newTextScale;
            pageScale = newPageScale;
            style = null;
            stats.Apply(newPalette, newTextScale);
        }

        /// <summary>Call once a frame.</summary>
        public void Update(World world, int bestSeconds)
        {
            int second = (int)world.Elapsed;
            if (second != shownSecond || bestSeconds != shownBest)
            {
                shownBest = bestSeconds;
                shownSecond = second;
                time = Clock(second);
                best = $"best {Clock(bestSeconds)}";
                score = $"{time}   {best}";
                bugs = BugsLine(world.Count);
                result = ResultLine(second, world.Kills);
            }
        }

        /// <summary>Call when the game is paused, before drawing it.</summary>
        public void OpenStats(World world) => stats.Open(world);

        /// <summary>Call from OnGUI.</summary>
        public void Draw(World world, bool isPaused)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            style ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperCenter,
                wordWrap = true,
                padding = new RectOffset(0, 0, 0, 0),
                normal = { textColor = palette.Ink },
            };
            float shortSide = Mathf.Min(Screen.width, Screen.height);
            float unit = shortSide / 100f;
            Fill(new Rect(0f, 0f, Screen.width * world.Upgrades.Progress, unit), palette.Accent);
            if (isPaused || world.Phase != RoundPhase.Playing)
            {
                Color32 veil = palette.Paper;
                veil.a = 215;
                Fill(new Rect(0f, 0f, Screen.width, Screen.height), veil);
            }

            Rect region = StatsLayout.SafeRegion();
            if (isPaused)
            {
                stats.Draw(region);
                return;
            }

            Rect button = StatsLayout.Button(region, Screen.width, BrowserPage.PixelRatio, pageScale);
            if (!world.IsOver)
            {
                DrawPauseButton(button);
            }

            if (world.Phase == RoundPhase.Choosing)
            {
                // Replaces the clock, because a wide window has no room for both above the cards.
                DrawChoice(world.Upgrades, region, button);
                return;
            }

            if (world.IsOver)
            {
                DrawGameOver(region, unit);
                return;
            }

            float text = unit * textScale;
            float top = region.y + (3f * unit);
            if (StatsLayout.SplitsClock(region, button, shortSide, textScale))
            {
                top = Label(time, region.x, top, region.width, StatsLayout.ClockSize * text);
                top = Label(best, region.x, top, region.width, StatsLayout.ClockSize * text);
            }
            else
            {
                top = Label(score, region.x, top, region.width, StatsLayout.ClockSize * text);
            }

            float bugsBottom = Label(bugs, region.x, top + unit, region.width, 3.5f * text);
            if (HintShown(world.Phase, world.Elapsed))
            {
                // Larger text wraps, and must not touch the edges of the screen.
                float margin = textScale > TextFit.LargestPageScale ? 2f * unit : 0f;
                Label(Hint, region.x + margin, bugsBottom + unit, region.width - (2f * margin), 3.5f * text);
            }
        }

        private void DrawGameOver(Rect region, float unit)
        {
            float margin = 4f * unit;
            float left = region.x + margin;
            float width = region.width - (2f * margin);
            bool larger = textScale > TextFit.LargestPageScale;

            // The heading is one short line, so it stops growing when it fills the width.
            float Heading(float scale) => scale > TextFit.LargestPageScale
                ? Mathf.Max(11f * unit * TextFit.LargestPageScale, Mathf.Min(11f * unit * scale, width / (1.04f * TextFit.Ems(GameOver))))
                : 11f * unit * scale;

            // From the heading to the last line.
            float Ending(float scale) =>
                Height(GameOver, width, Heading(scale)) + Height(result, width, 5f * unit * scale)
                + Height(PlayAgain, width, 6f * unit * scale) + (7f * unit);

            float EarliestHeading(float scale) =>
                region.y + (3f * unit) + Height(score, region.width, StatsLayout.ClockSize * unit * scale) + (8f * unit * scale);

            float fitted = TextFit.Largest(
                textScale, scale => EarliestHeading(scale) + Ending(scale) <= region.yMax - (2f * unit));
            float text = unit * fitted;
            float top = Label(score, region.x, region.y + (3f * unit), region.width, StatsLayout.ClockSize * text);
            Label(bugs, region.x, top + unit, region.width, 3.5f * text);

            float middle = Screen.height * 0.35f;
            if (larger)
            {
                // A short screen moves the ending up to keep all of it in view.
                middle = Mathf.Min(middle, region.yMax - Ending(fitted) - (2f * unit));
            }

            top = Label(GameOver, left, Mathf.Max(top + (8f * text), middle), width, Heading(fitted));
            top = Label(result, left, top + (2f * unit), width, 5f * text);
            Label(PlayAgain, left, top + (5f * unit), width, 6f * text);
        }

        // Looks like the Settings button of the page. The two bars are drawn as rectangles, so that
        // no icon has to be downloaded.
        private void DrawPauseButton(Rect button)
        {
            float pixel = button.width / 44f;
            Box(button, pixel, 6.4f * pixel);
            Fill(new Rect(button.x + (16f * pixel), button.y + (15f * pixel), 4f * pixel, 14f * pixel), palette.Ink, pixel);
            Fill(new Rect(button.x + (24f * pixel), button.y + (15f * pixel), 4f * pixel, 14f * pixel), palette.Ink, pixel);
        }

        private void DrawChoice(Upgrades upgrades, Rect region, Rect button)
        {
            BuildCards(upgrades);
            CardLayout layout = CardLayout.Fit(region, textScale, cards, button);
            float unit = layout.Unit;
            float text = unit * layout.Scale;
            // The web pages' sizes are drawn as they always were.
            string title = layout.Scale > TextFit.LargestPageScale
                ? TextFit.Wrapped(cards.Title, 7.5f * text, layout.Title.width)
                : cards.Title;
            Label(title, layout.Title.x, layout.Title.y, layout.Title.width, 7.5f * text);
            for (int i = 0; i < upgrades.OfferCount; i++)
            {
                Rect card = layout.Card(i);
                Box(card, 0.4f * unit);
                Fill(new Rect(card.x, card.y, 1.2f * unit, card.height), palette.Accent);
                float left = card.x + (2f * unit);
                float width = card.width - (4f * unit);
                // The number key that picks this card, in its corner.
                Label(UpgradeCards.Key(i), left, card.y + (0.8f * text), 4f * text, 4f * text);
                Label(cards.Names[i], left + layout.NameInset, card.y + layout.NameTop, width - (2f * layout.NameInset), 6.5f * text);
                Label(cards.Descriptions[i], left, card.y + layout.DescriptionTop, width, 4f * text);
                Label(cards.Progress[i], left, card.y + layout.ProgressTop, width, 3.6f * text);
            }
        }

        // A new round starts counting choices again, so check the round too.
        private void BuildCards(Upgrades upgrades)
        {
            if (upgrades == shownUpgrades && upgrades.ChoicesDealt == shownChoice)
            {
                return;
            }

            shownUpgrades = upgrades;
            shownChoice = upgrades.ChoicesDealt;
            cards = CardWords.Of(upgrades);
        }

        private void Box(Rect area, float border, float radius = 0f)
        {
            Fill(area, palette.Border, radius);
            var inside = new Rect(area.x + border, area.y + border, area.width - (2f * border), area.height - (2f * border));
            Fill(inside, palette.Surface, Mathf.Max(0f, radius - border));
        }

        private static void Fill(Rect area, Color color, float radius = 0f) =>
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);

        private static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        // Leaves the style and content ready to draw the text.
        private float Height(string text, float width, float size)
        {
            style.fontSize = Mathf.RoundToInt(size);
            content.text = text;
            return style.CalcHeight(content, width);
        }

        /// <returns>Where the text ends.</returns>
        private float Label(string text, float left, float top, float width, float size)
        {
            float height = Height(text, width, size);
            GUI.Label(new Rect(left, top, width, height), content, style);
            return top + height;
        }
    }
}
