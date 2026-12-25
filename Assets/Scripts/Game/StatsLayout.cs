using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// Where the pause screen and its button go, in GUI pixels: the origin is the top left of the
    /// screen. The two tables are stacked or side by side, whichever allows larger text.
    /// </summary>
    public readonly struct StatsLayout
    {
        // Sizes in units for normal text, with room for every weapon and every kind of bug.
        private const float TableWidth = 88f;
        private const float PlayerHeight = 47.7f;
        private const float BugsHeight = 64.7f;
        private const float TitleHeight = 13f;
        private const float FooterHeight = 11f;
        private const float Gap = 5f;
        private const float Margin = 6f;
        private const float StackedWidth = TableWidth + (2f * Margin);
        private const float StackedHeight = TitleHeight + PlayerHeight + Gap + BugsHeight + FooterHeight;
        private const float WideWidth = (2f * TableWidth) + (4f * Margin);
        private const float WideHeight = TitleHeight + BugsHeight + FooterHeight;

        // The longest line of the clock and best time that a round is likely to reach.
        private const string LongestClockLine = "59:59   best 59:59";

        /// <summary>The size of the clock, in hundredths of the short side of the screen.</summary>
        public const float ClockSize = 5.5f;

        private StatsLayout(Rect region, float textScale)
        {
            // Both arrangements are limited by the height, so larger text than this would only
            // narrow the columns until they run into each other.
            textScale = Mathf.Min(textScale, TextFit.LargestPageScale);
            float stacked = Mathf.Min(region.width / StackedWidth, region.height / (StackedHeight * textScale));
            float wide = Mathf.Min(region.width / WideWidth, region.height / (WideHeight * textScale));
            bool isWide = wide > stacked;
            Unit = Mathf.Max(stacked, wide);
            Line = Unit * textScale;

            float width = (isWide ? WideWidth : StackedWidth) * Unit;
            float height = (isWide ? WideHeight : StackedHeight) * Line;
            float left = region.center.x - (width / 2f) + (Margin * Unit);
            float top = region.center.y - (height / 2f);
            float tables = top + (TitleHeight * Line);
            Title = new Rect(region.x, top, region.width, TitleHeight * Line);
            Footer = new Rect(region.x, top + height - (FooterHeight * Line), region.width, FooterHeight * Line);
            Player = new Rect(left, tables, TableWidth * Unit, PlayerHeight * Line);
            Bugs = isWide
                ? new Rect(left + ((TableWidth + (2f * Margin)) * Unit), tables, TableWidth * Unit, BugsHeight * Line)
                : new Rect(left, Player.yMax + (Gap * Line), TableWidth * Unit, BugsHeight * Line);
        }

        /// <summary>Pixels per unit of width.</summary>
        public float Unit { get; }

        /// <summary>Pixels per unit of height. Text sizes are multiples of it.</summary>
        public float Line { get; }

        public Rect Title { get; }

        public Rect Player { get; }

        public Rect Bugs { get; }

        public Rect Footer { get; }

        public static StatsLayout Fit(Rect region, float textScale) => new StatsLayout(region, textScale);

        /// <summary>
        /// The button that pauses, in the top right corner. It has the size and place of the Settings
        /// button, which takes over while the game is paused, so both follow the text size.
        /// </summary>
        /// <param name="region">The part of the screen that a notch does not cover.</param>
        /// <param name="screenWidth">The width of the whole screen.</param>
        /// <param name="pixel">Canvas pixels for each pixel of the page.</param>
        /// <param name="textScale">The text size, where 1 is normal.</param>
        public static Rect Button(Rect region, float screenWidth, float pixel, float textScale)
        {
            // The same rules as --tap, --bar and --side in design-system.css.
            float grown = Mathf.Max(1f, textScale) * pixel;
            float right = Mathf.Min(region.xMax, screenWidth - (20f * textScale * pixel));
            return new Rect(right - (44f * grown), region.y + (6f * grown), 44f * grown, 44f * grown);
        }

        /// <summary>Where a tap counts as on the button: slightly larger, for a thumb in a hurry.</summary>
        public static Rect ButtonTarget(Rect button)
        {
            float extra = button.width / 8f;
            return new Rect(button.x - extra, button.y - extra, button.width + (2f * extra), button.height + (2f * extra));
        }

        /// <summary>The part of the screen that neither a notch nor the bar covers.</summary>
        public static Rect SafeRegion()
        {
            Rect safe = Screen.safeArea;
            return Below(new Rect(safe.x, Screen.height - safe.yMax, safe.width, safe.height), BrowserPage.BarHeight);
        }

        /// <summary>
        /// Whether the clock and the best time need a line each, because one line would run into
        /// the pause button. Only text larger than that of the web pages is ever split.
        /// </summary>
        /// <param name="shortSide">The short side of the whole screen.</param>
        public static bool SplitsClock(Rect region, Rect button, float shortSide, float textScale)
        {
            float unit = shortSide / 100f;
            float width = TextFit.Ems(LongestClockLine) * ClockSize * textScale * unit;
            return textScale > TextFit.LargestPageScale && region.center.x + (width / 2f) > button.xMin - unit;
        }

        /// <summary>What is left of a region under the clock and the pause button.</summary>
        /// <param name="shortSide">The short side of the whole screen.</param>
        public static Rect BelowHud(Rect region, Rect button, float shortSide, float textScale)
        {
            // Two lines of text, or three, as Hud.Draw places them, with room for their line height.
            float lines = SplitsClock(region, button, shortSide, textScale) ? 18.5f : 12f;
            float textHeight = (4f + (lines * textScale)) * shortSide / 100f;
            return Below(region, Mathf.Max(button.yMax, region.y + textHeight));
        }

        /// <summary>A part of the screen, measured from the top left, in world units around the player.</summary>
        public static Rect InWorld(Rect area, Vector2 screen, Vector2 halfView)
        {
            Vector2 scale = 2f * halfView / screen;
            return Rect.MinMaxRect(
                (area.xMin * scale.x) - halfView.x,
                halfView.y - (area.yMax * scale.y),
                (area.xMax * scale.x) - halfView.x,
                halfView.y - (area.yMin * scale.y));
        }

        /// <summary>What is left of a region under a bar at the top of the screen.</summary>
        public static Rect Below(Rect region, float bar)
        {
            region.yMin = Mathf.Max(region.yMin, bar);
            return region;
        }
    }
}
