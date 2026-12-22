using UnityEngine;

namespace Swarm.Game
{
    /// <summary>Colours for one theme. Paper, ink, line and accent match the personal site.</summary>
    public sealed class Palette
    {
        public static readonly Palette Light = new Palette(
            0xfafbfb, 0x171b1e, 0xdbe0e2, 0x0b5c69, 0xc4620f, 0xa8324a, 0x6a4bb0, 0x2f7d3b);

        public static readonly Palette Dark = new Palette(
            0x121618, 0xe6e9ea, 0x2b3236, 0x82cbd6, 0xf0a35e, 0xe07a86, 0xb9a2ea, 0x8fd08a);

        private Palette(int paper, int ink, int line, int accent, int fast, int tough, int splitter, int special)
        {
            Paper = FromHex(paper);
            Ink = FromHex(ink);
            Line = FromHex(line);
            Accent = FromHex(accent);
            Fast = FromHex(fast);
            Tough = FromHex(tough);
            Splitter = FromHex(splitter);
            Special = FromHex(special);
        }

        public Color32 Paper { get; }

        public Color32 Ink { get; }

        public Color32 Line { get; }

        public Color32 Accent { get; }

        public Color32 Fast { get; }

        public Color32 Tough { get; }

        public Color32 Splitter { get; }

        /// <summary>Bugs with a power.</summary>
        public Color32 Special { get; }

        private static Color32 FromHex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
