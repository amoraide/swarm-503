using DesignSystem;

namespace Swarm.Game
{
    /// <summary>
    /// How the game should look now: what was chosen in Settings, or else what the device asks for.
    /// Settings itself is part of the web page, and is shared with the websites.
    /// </summary>
    public readonly struct Look
    {
        // One octal digit for each setting, in the order of tokens.json, then one bit for each flag.
        private const int BitsPerSetting = 3;
        private const int Missing = 7;
        private const int DarkDevice = 1 << 15;
        private const int ContrastDevice = 1 << 16;
        private const int MotionDevice = 1 << 17;
        private const int Open = 1 << 18;
        private const float LargestTextScale = 2f;

        private Look(bool isDark, ColorChoice color, float textScale, float pageScale, bool moreContrast, bool lessMotion, bool isOpen)
        {
            IsDark = isDark;
            Color = color;
            TextScale = textScale;
            PageScale = pageScale;
            MoreContrast = moreContrast;
            LessMotion = lessMotion;
            SettingsOpen = isOpen;
        }

        public bool IsDark { get; }

        public ColorChoice Color { get; }

        /// <summary>Multiplies every text size that the game draws.</summary>
        public float TextScale { get; }

        /// <summary>The text size of the web page around the game. The pause button follows it.</summary>
        public float PageScale { get; }

        public bool MoreContrast { get; }

        public bool LessMotion { get; }

        /// <summary>True while the Settings panel covers the game.</summary>
        public bool SettingsOpen { get; }

        /// <summary>A look with normal choices for everything else.</summary>
        public static Look With(ThemeChoice theme, ColorChoice color) =>
            new Look(theme == ThemeChoice.Dark, color, 1f, 1f, false, false, false);

        /// <summary>Unpacks the number made by SwarmLook in Assets/Plugins/WebGL/Page.jslib.</summary>
        public static Look FromPage(int code)
        {
            var theme = (ThemeChoice)Choice(code, 0, (int)ThemeChoice.Device);
            var size = (TextSizeChoice)Choice(code, 2, (int)TextSizeChoice.Normal);
            float pageScale = Shared.TextScales[(int)size];
            return new Look(
                theme == ThemeChoice.Dark || (theme == ThemeChoice.Device && (code & DarkDevice) != 0),
                (ColorChoice)Choice(code, 1, (int)ColorChoice.Default),
                // A browser's zoom enlarges the text of a website, but not text drawn in the canvas,
                // so the game itself has to offer twice the size.
                size == TextSizeChoice.ExtraLarge ? LargestTextScale : pageScale,
                pageScale,
                Choice(code, 3, (int)ContrastChoice.Device) == (int)ContrastChoice.More || (code & ContrastDevice) != 0,
                Choice(code, 4, (int)MotionChoice.Device) == (int)MotionChoice.Less || (code & MotionDevice) != 0,
                (code & Open) != 0);
        }

        private static int Choice(int code, int setting, int normal)
        {
            int choice = (code >> (setting * BitsPerSetting)) & Missing;
            return choice == Missing ? normal : choice;
        }
    }
}
