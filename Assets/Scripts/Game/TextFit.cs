using System;
using System.Text;
using DesignSystem;

namespace Swarm.Game
{
    /// <summary>
    /// How much room text takes, worked out without drawing it, so that a layout is the same
    /// inside and outside OnGUI and can be tested. The widths are those of the built-in font,
    /// rounded to a few classes of letter.
    /// </summary>
    public static class TextFit
    {
        /// <summary>The height of a line, as a multiple of the text size.</summary>
        public const float LineHeight = 1.15f;

        // Room to spare, because the widths are rounded.
        private const float Spare = 1.04f;

        /// <summary>
        /// The largest text size of the web pages. Screens are laid out for it as they are, and
        /// only larger text is checked for room.
        /// </summary>
        public static readonly float LargestPageScale = Shared.TextScales[(int)TextSizeChoice.ExtraLarge];

        /// <summary>The width of one line, as a multiple of the text size.</summary>
        public static float Ems(string text)
        {
            float width = 0f;
            foreach (char letter in text)
            {
                width += Ems(letter);
            }

            return width;
        }

        /// <summary>
        /// How many lines text takes when it wraps between words. A word that is wider than the
        /// line would be cut in two, so it counts as never fitting.
        /// </summary>
        public static int Lines(string text, float size, float width)
        {
            float room = width / (size * Spare);
            float space = Ems(' ');
            float used = 0f;
            int lines = 1;
            foreach (string word in text.Split(' '))
            {
                float length = Ems(word);
                if (length > room)
                {
                    return int.MaxValue;
                }

                if (used > 0f && used + space + length > room)
                {
                    lines++;
                    used = length;
                }
                else
                {
                    used += (used > 0f ? space : 0f) + length;
                }
            }

            return lines;
        }

        /// <summary>
        /// Text with its lines broken between words. Unity would also break one after a hyphen.
        /// </summary>
        public static string Wrapped(string text, float size, float width)
        {
            float room = width / (size * Spare);
            var lines = new StringBuilder();
            float used = 0f;
            foreach (string word in text.Split(' '))
            {
                float length = Ems(word);
                bool fits = used + Ems(' ') + length <= room;
                if (used > 0f)
                {
                    lines.Append(fits ? ' ' : '\n');
                }

                lines.Append(word);
                used = used > 0f && fits ? used + Ems(' ') + length : length;
            }

            return lines.ToString();
        }

        /// <summary>
        /// The size asked for, or else the largest below it that fits, down to the largest of the
        /// web pages. Sizes up to that one are returned as they are.
        /// </summary>
        public static float Largest(float asked, Func<float, bool> fits)
        {
            float size = asked;
            while (size > LargestPageScale && !fits(size))
            {
                size = Math.Max(LargestPageScale, size - 0.05f);
            }

            return size;
        }

        private static float Ems(char letter)
        {
            switch (letter)
            {
                case 'i':
                case 'j':
                case 'l':
                    return 0.23f;
                case ' ':
                case '.':
                case ',':
                case ':':
                case '!':
                case 'f':
                case 't':
                case 'I':
                    return 0.28f;
                case 'r':
                case '-':
                    return 0.34f;
                case 'c':
                case 'k':
                case 's':
                case 'v':
                case 'x':
                case 'y':
                case 'z':
                    return 0.5f;
                case 'm':
                case 'M':
                    return 0.84f;
                case 'w':
                    return 0.73f;
                case 'W':
                    return 0.95f;
                case '%':
                    return 0.89f;
                default:
                    return char.IsUpper(letter) ? 0.72f : 0.56f;
            }
        }
    }
}
