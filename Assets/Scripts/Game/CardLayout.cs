using Swarm.Simulation;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// Where the title and the upgrade cards go, in GUI pixels: the origin is the top left of the
    /// screen. Cards are stacked, or side by side when larger text leaves no room for that. Above
    /// the largest text of the web pages, cards also grow so that their words can wrap.
    /// </summary>
    public readonly struct CardLayout
    {
        // Sizes in units, for normal text.
        private const float StackedWidth = 86f;
        private const float WidestStacked = 94f;
        private const float StackedHeight = 21f;
        private const float ColumnHeight = 27f;
        private const float NarrowestColumn = 60f;
        private const float TitleHeight = 13f;
        private const float Gap = 3f;
        private const float Gaps = (Upgrades.MaxOffers - 1) * Gap;

        // Space inside a card, left and right of its text together, and beside a name for the key.
        private const float Padding = 4f;
        private const float KeyRoom = 3.5f;

        private const float TitleSize = 7.5f;
        private const float NameSize = 6.5f;
        private const float DescriptionSize = 4f;
        private const float ProgressSize = 3.6f;

        private readonly Vector2 first;
        private readonly Vector2 size;
        private readonly Vector2 step;

        // Today's cards: one line for each name, at fixed places.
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

            float text = Unit * Scale;
            NameInset = 0f;
            NameTop = 1.5f * text;
            DescriptionTop = 9.5f * text;
            // Side by side, a description may need two lines.
            ProgressTop = (SideBySide ? 20.5f : 15f) * text;
        }

        // Taller cards, sized from the lines that their words need.
        private CardLayout(Rect region, float scale, bool sideBySide, Vector2 card, Vector3 tops, Vector2 title, float top)
        {
            Unit = Mathf.Min(region.width, region.height) / 100f;
            Scale = scale;
            SideBySide = sideBySide;
            size = card * Unit;
            step = sideBySide ? new Vector2(size.x + (Gap * Unit), 0f) : new Vector2(0f, size.y + (Gap * Unit));
            Vector2 cards = size + (step * (Upgrades.MaxOffers - 1));
            float titleHeight = title.y * Unit;
            float blockTop = top + ((region.yMax - top - titleHeight - cards.y) / 2f);
            first = new Vector2(region.center.x - (cards.x / 2f), blockTop + titleHeight);
            Title = new Rect(region.center.x - (title.x * Unit / 2f), blockTop, title.x * Unit, titleHeight);

            NameInset = KeyRoom * Unit * scale;
            NameTop = tops.x * Unit;
            DescriptionTop = tops.y * Unit;
            ProgressTop = tops.z * Unit;
        }

        /// <summary>Pixels per unit.</summary>
        public float Unit { get; }

        /// <summary>The text size used. Smaller than asked for only when nothing else fits.</summary>
        public float Scale { get; }

        public bool SideBySide { get; }

        public Rect Title { get; }

        /// <summary>Room left clear on each side of a name, for the number key in the corner.</summary>
        public float NameInset { get; }

        // Where each part of a card starts, below its top edge.
        public float NameTop { get; }

        public float DescriptionTop { get; }

        public float ProgressTop { get; }

        /// <param name="region">The part of the screen that a notch does not cover.</param>
        /// <param name="textScale">The text size asked for, where 1 is normal.</param>
        /// <param name="words">What the cards say. Without it, the longest of every card.</param>
        /// <param name="button">The pause button, which larger cards stay clear of.</param>
        public static CardLayout Fit(Rect region, float textScale, CardWords words = null, Rect button = default)
        {
            if (textScale <= TextFit.LargestPageScale)
            {
                return new CardLayout(region, textScale);
            }

            // Never smaller than the same screen would get at the largest size of the web pages.
            var smallest = new CardLayout(region, TextFit.LargestPageScale);
            words ??= CardWords.Longest;
            for (float scale = textScale; ; scale = Mathf.Max(smallest.Scale, scale - 0.05f))
            {
                // Stacked first: it gives the words the whole width.
                if (TryTall(region, scale, false, words, button, out CardLayout layout)
                    || TryTall(region, scale, true, words, button, out layout))
                {
                    return layout;
                }

                if (scale <= smallest.Scale)
                {
                    return smallest;
                }
            }
        }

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

        private static bool TryTall(
            Rect region, float scale, bool sideBySide, CardWords words, Rect button, out CardLayout layout)
        {
            layout = default;
            float unit = Mathf.Min(region.width, region.height) / 100f;
            float roomAcross = (region.width / unit) - (2f * Gap);
            float column = Mathf.Min(StackedWidth, (roomAcross - Gaps) / Upgrades.MaxOffers);
            if (sideBySide && column < NarrowestColumn)
            {
                return false;
            }

            float width = sideBySide ? column : Mathf.Min(WidestStacked, roomAcross);
            float inside = width - Padding;
            int names = Most(words.Names, NameSize * scale, inside - (2f * KeyRoom * scale));
            int descriptions = Most(words.Descriptions, DescriptionSize * scale, inside);
            int progress = Most(words.Progress, ProgressSize * scale, inside);
            int titles = TextFit.Lines(words.Title, TitleSize * scale, roomAcross);
            if (names > 2 || descriptions > 2 || progress > 2 || titles > 3)
            {
                return false;
            }

            float line = TextFit.LineHeight * scale;
            var tops = new Vector3 { x = 1.5f * scale };
            tops.y = tops.x + (names * NameSize * line) + (0.5f * scale);
            tops.z = tops.y + (descriptions * DescriptionSize * line) + scale;
            var card = new Vector2(width, tops.z + (progress * ProgressSize * line) + (1.5f * scale));
            var title = new Vector2(roomAcross, (titles * TitleSize * line) + (2f * scale));

            // Start under the pause button if the title or the cards reach across to it.
            float across = sideBySide ? (width * Upgrades.MaxOffers) + Gaps : width;
            float titleAcross = titles > 1 ? roomAcross : TextFit.Ems(words.Title) * TitleSize * scale;
            float reach = region.center.x + (Mathf.Max(across, titleAcross) * unit / 2f);
            float top = button.width > 0f && reach > button.xMin - (button.width / 8f)
                ? Mathf.Max(region.y, button.yMax + (button.width / 8f))
                : region.y;
            float height = title.y + (sideBySide ? card.y : (card.y * Upgrades.MaxOffers) + Gaps);
            if (height * unit > region.yMax - top - (Gap * unit))
            {
                return false;
            }

            layout = new CardLayout(region, scale, sideBySide, card, tops, title, top);
            return true;
        }

        private static int Most(string[] texts, float size, float width)
        {
            int most = 1;
            foreach (string text in texts)
            {
                most = Mathf.Max(most, TextFit.Lines(text, size, width));
            }

            return most;
        }
    }
}
