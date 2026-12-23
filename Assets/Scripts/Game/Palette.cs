using DesignSystem;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// The colours for one look. The shared ones come from the design system. The bugs' own are
    /// chosen to stay clear of every accent, because the player can pick any of them.
    /// </summary>
    public sealed class Palette
    {
        /// <param name="color">The first choice, Default, is the game's own: magenta.</param>
        /// <param name="moreContrast">Moves quiet colours one step up, as on the websites.</param>
        public Palette(bool isDark, ColorChoice color, bool moreContrast)
        {
            int[] accents = isDark ? Shared.AccentsDark : Shared.AccentsLight;
            Paper = FromHex(isDark ? Shared.PaperDark : Shared.PaperLight);
            Ink = FromHex(isDark ? Shared.InkDark : Shared.InkLight);
            Grid = FromHex(isDark ? Shared.LineDark : Shared.LineLight);
            Border = moreContrast ? FromHex(isDark ? Shared.MutedDark : Shared.MutedLight) : Grid;
            Surface = moreContrast ? Paper : Grid;
            Accent = FromHex(accents[Mathf.Max(0, (int)color - (int)ColorChoice.Magenta)]);
            Fast = FromHex(isDark ? 0xd6c02c : 0x9c7c00);
            Tough = FromHex(isDark ? 0x3a8ff0 : 0x3f7fd0);
            Splitter = FromHex(isDark ? 0xa866f5 : 0x5138b7);
            Special = FromHex(isDark ? 0x5cb544 : 0x1c882d);
        }

        public Palette(Look look)
            : this(look.IsDark, look.Color, look.MoreContrast)
        {
        }

        public Color32 Paper { get; }

        public Color32 Ink { get; }

        /// <summary>The lines on the floor. They stay quiet, because they are everywhere.</summary>
        public Color32 Grid { get; }

        /// <summary>Behind text on cards and buttons.</summary>
        public Color32 Surface { get; }

        /// <summary>Around cards and buttons. Only visible with more contrast.</summary>
        public Color32 Border { get; }

        public Color32 Accent { get; }

        public Color32 Fast { get; }

        /// <summary>Tough bugs and bosses.</summary>
        public Color32 Tough { get; }

        public Color32 Splitter { get; }

        /// <summary>Bugs with a power.</summary>
        public Color32 Special { get; }

        private static Color32 FromHex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
