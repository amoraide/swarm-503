using Swarm.Simulation;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// Where the title and the upgrade cards go, in GUI pixels: the origin is the top left of the
    /// screen. Cards are stacked, or side by side when larger text leaves no room for that.
    /// </summary>
    public readonly struct CardLayout
    {
        // Sizes in units, for normal text.
        private const float StackedWidth = 86f;
        private const float StackedHeight = 21f;
        private const float ColumnHeight = 27f;
        private const float NarrowestColumn = 60f;
        private const float TitleHeight = 13f;
        private const float Gap = 3f;
        private const float Gaps = (Upgrades.MaxOffers - 1) * Gap;

        private readonly Vector2 first;
        private readonly Vector2 size;
        private readonly Vector2 step;

        private CardLayout(Rect region, float textScale)
        {
            Unit = Mathf.Min(region.width, region.height) / 100f;
            float roomAcross = (region.width / Unit) - (2f * Gap);
            float roomDown = (region.height / Unit) - (2f * Gap);
            float column = Mathf.Min(StackedWidth, (roomAcross - Gaps) / Upgrades.MaxOffers);
            float largest = (roomDown - Gaps) / (TitleHeight + (Upgrades.MaxOffers * StackedHeight));
            SideBySide = textScale > largest && column >= NarrowestColumn;
            Scale = SideBySide ? textScale : Mathf.Min(textScale, largest);

            size = (SideBySide ? new Vector2(column, ColumnHeight * Scale) : new Vector2(StackedWidth, StackedHeight * Scale)) * Unit;
            step = SideBySide ? new Vector2(size.x + (Gap * Unit), 0f) : new Vector2(0f, size.y + (Gap * Unit));
            Vector2 cards = size + (step * (Upgrades.MaxOffers - 1));
            float title = TitleHeight * Scale * Unit;
            first = new Vector2(region.center.x - (cards.x / 2f), region.center.y - ((cards.y - title) / 2f));
            Title = new Rect(region.x, first.y - title, region.width, title);
        }

        /// <summary>Pixels per unit.</summary>
        public float Unit { get; }

        /// <summary>The text size used. Smaller than asked for only when nothing else fits.</summary>
        public float Scale { get; }

        public bool SideBySide { get; }

        public Rect Title { get; }

        public static CardLayout Fit(Rect region, float textScale) => new CardLayout(region, textScale);

        public Rect Card(int index) => new Rect(first + (step * index), size);

        /// <summary>The card at a point, or -1.</summary>
        public int At(Vector2 point, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (Card(i).Contains(point))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
