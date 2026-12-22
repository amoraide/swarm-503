using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// Where the pause screen and its button go, in GUI pixels: the origin is the top left of the
    /// screen. The two tables are stacked or side by side, whichever allows larger text.
    /// </summary>
    public readonly struct StatsLayout
    {
        // Sizes in units, with room for every weapon and every kind of bug.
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

        private StatsLayout(Rect region)
        {
            float stacked = Mathf.Min(region.width / StackedWidth, region.height / StackedHeight);
            float wide = Mathf.Min(region.width / WideWidth, region.height / WideHeight);
            bool isWide = wide > stacked;
            Unit = Mathf.Max(stacked, wide);

            float width = (isWide ? WideWidth : StackedWidth) * Unit;
            float height = (isWide ? WideHeight : StackedHeight) * Unit;
            float left = region.center.x - (width / 2f) + (Margin * Unit);
            float top = region.center.y - (height / 2f);
            float tables = top + (TitleHeight * Unit);
            Title = new Rect(region.x, top, region.width, TitleHeight * Unit);
            Footer = new Rect(region.x, top + height - (FooterHeight * Unit), region.width, FooterHeight * Unit);
            Player = new Rect(left, tables, TableWidth * Unit, PlayerHeight * Unit);
            Bugs = isWide
                ? new Rect(left + ((TableWidth + (2f * Margin)) * Unit), tables, TableWidth * Unit, BugsHeight * Unit)
                : new Rect(left, Player.yMax + (Gap * Unit), TableWidth * Unit, BugsHeight * Unit);
        }

        /// <summary>Pixels per unit. Text sizes are multiples of it.</summary>
        public float Unit { get; }

        public Rect Title { get; }

        public Rect Player { get; }

        public Rect Bugs { get; }

        public Rect Footer { get; }

        public static StatsLayout Fit(Rect region) => new StatsLayout(region);

        /// <summary>The button that pauses, in the top right corner.</summary>
        public static Rect Button(Rect region)
        {
            float unit = Mathf.Min(region.width, region.height) / 100f;
            return new Rect(region.xMax - (13f * unit), region.y + (3f * unit), 10f * unit, 10f * unit);
        }

        /// <summary>The part of the screen that a notch does not cover.</summary>
        public static Rect SafeRegion()
        {
            Rect safe = Screen.safeArea;
            return new Rect(safe.x, Screen.height - safe.yMax, safe.width, safe.height);
        }
    }
}
