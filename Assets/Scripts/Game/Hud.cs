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
        private GUIStyle style;
        private string score = string.Empty;
        private string result = string.Empty;
        private string bugs = string.Empty;
        // The text of the cards, built once for each choice.
        private readonly string[] cardProgress = new string[Upgrades.MaxOffers];
        private string cardTitle = string.Empty;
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
        public void Apply(Palette newPalette, float newTextScale)
        {
            palette = newPalette;
            textScale = newTextScale;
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
                score = $"{Clock(second)}   best {Clock(bestSeconds)}";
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
            float unit = Mathf.Min(Screen.width, Screen.height) / 100f;
            float text = unit * textScale;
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

            if (!world.IsOver)
            {
                DrawPauseButton(StatsLayout.Button(region, Screen.width, BrowserPage.PixelRatio, textScale));
            }

            if (world.Phase == RoundPhase.Choosing)
            {
                // Replaces the clock, because a wide window has no room for both above the cards.
                DrawChoice(world.Upgrades, region);
                return;
            }

            float top = region.y + (3f * unit);
            top = Label(score, region.x, top, region.width, 5.5f * text);
            float bugsBottom = Label(bugs, region.x, top + unit, region.width, 3.5f * text);
            if (HintShown(world.Phase, world.Elapsed))
            {
                Label(Hint, region.x, bugsBottom + unit, region.width, 3.5f * text);
            }

            if (world.IsOver)
            {
                float margin = 4f * unit;
                float left = region.x + margin;
                float width = region.width - (2f * margin);
                top = Label(GameOver, left, Mathf.Max(top + (8f * text), Screen.height * 0.35f), width, 11f * text);
                top = Label(result, left, top + (2f * unit), width, 5f * text);
                Label(PlayAgain, left, top + (5f * unit), width, 6f * text);
            }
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

        private void DrawChoice(Upgrades upgrades, Rect region)
        {
            CardLayout layout = CardLayout.Fit(region, textScale);
            float unit = layout.Unit;
            float text = unit * layout.Scale;
            BuildCards(upgrades);
            Label(cardTitle, layout.Title.x, layout.Title.y, layout.Title.width, 7.5f * text);
            for (int i = 0; i < upgrades.OfferCount; i++)
            {
                UpgradeKind kind = upgrades.Offer(i);
                Rect card = layout.Card(i);
                Box(card, 0.4f * unit);
                Fill(new Rect(card.x, card.y, 1.2f * unit, card.height), palette.Accent);
                float left = card.x + (2f * unit);
                float width = card.width - (4f * unit);
                WeaponForm form = UpgradeCards.Form(upgrades, i);
                // The number key that picks this card, in its corner.
                Label(UpgradeCards.Key(i), left, card.y + (0.8f * text), 4f * text, 4f * text);
                Label(UpgradeCards.Name(kind, form), left, card.y + (1.5f * text), width, 6.5f * text);
                Label(UpgradeCards.Description(kind, form), left, card.y + (9.5f * text), width, 4f * text);

                // Side by side, a description may need two lines.
                float level = layout.SideBySide ? 20.5f : 15f;
                Label(cardProgress[i], left, card.y + (level * text), width, 3.6f * text);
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
            cardTitle = UpgradeCards.Title(upgrades);
            for (int i = 0; i < upgrades.OfferCount; i++)
            {
                cardProgress[i] = UpgradeCards.Progress(upgrades, i);
            }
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

        /// <returns>Where the text ends.</returns>
        private float Label(string text, float left, float top, float width, float size)
        {
            style.fontSize = Mathf.RoundToInt(size);
            content.text = text;
            float height = style.CalcHeight(content, width);
            GUI.Label(new Rect(left, top, width, height), content, style);
            return top + height;
        }
    }
}
