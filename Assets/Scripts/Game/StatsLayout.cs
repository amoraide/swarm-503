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
        private const float PlayerHeight = 53f;
        private const float BugsHeight = 58f;
        private const float TitleHeight = 13f;
        private const float FooterHeight = 11f;
        private const float Gap = 5f;
        private const float Margin = 6f;
        private const float StackedWidth = TableWidth + (2f * Margin);
        private const float StackedHeight = TitleHeight + PlayerHeight + Gap + BugsHeight + FooterHeight;
        private const float WideWidth = (2f * TableWidth) + (4f * Margin);
        private const float WideHeight = TitleHeight + BugsHeight + FooterHeight;

        private StatsLayout(Rect region, float textScale)
        {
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

        /// <summary>The button that pauses, in the top right corner.</summary>
        public static Rect Button(Rect region)
        {
            float unit = Mathf.Min(region.width, region.height) / 100f;
            return new Rect(region.xMax - (13f * unit), region.y + (3f * unit), 10f * unit, 10f * unit);
        }

        /// <summary>Where a tap counts as on the button: larger, so it is at least 44 px on a small phone.</summary>
        public static Rect ButtonTarget(Rect region)
        {
            Rect button = Button(region);
            float extra = 0.2f * button.width;
            return new Rect(button.x - extra, button.y - extra, button.width + (2f * extra), button.height + (2f * extra));
        }

        /// <summary>The part of the screen that a notch does not cover.</summary>
        public static Rect SafeRegion()
        {
            Rect safe = Screen.safeArea;
            return new Rect(safe.x, Screen.height - safe.yMax, safe.width, safe.height);
        }
    }
}
