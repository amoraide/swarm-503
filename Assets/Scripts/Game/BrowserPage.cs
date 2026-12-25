using System;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Swarm.Game
{
    /// <summary>What the game asks the web page around it. Safe defaults apply in the editor.</summary>
    public static class BrowserPage
    {
        private const string StressKey = "stress=";

#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>The current look as one number, for <see cref="Look.FromPage"/>.</summary>
        public static int LookCode => SwarmLook();

        /// <summary>Canvas pixels for each pixel of the page.</summary>
        public static float PixelRatio => SwarmPixelRatio();

        /// <summary>The height of the bar in canvas pixels. Zero while it is hidden.</summary>
        public static float BarHeight => SwarmBarHeight() * SwarmPixelRatio();

        /// <summary>Shows or hides the bar with the links and the Settings button.</summary>
        /// <param name="inRound">Whether leaving would lose a round, so that the page asks first.</param>
        public static void ShowBar(bool shown, bool inRound) => SwarmShowBar(shown ? 1 : 0, inRound ? 1 : 0);

        /// <summary>Tells the page that a round ended in death, so that it can save it for a signed-in player.</summary>
        public static void RoundOver(double seconds, int kills) => SwarmRoundOver(seconds, kills);

        /// <summary>Has a screen reader read this out. Empty text clears what was said.</summary>
        public static void Announce(string text) => SwarmAnnounce(text);

        // Defined in Assets/Plugins/WebGL/Page.jslib.
        [DllImport("__Internal")]
        private static extern int SwarmLook();

        [DllImport("__Internal")]
        private static extern void SwarmShowBar(int shown, int inRound);

        [DllImport("__Internal")]
        private static extern void SwarmAnnounce(string text);

        [DllImport("__Internal")]
        private static extern void SwarmRoundOver(double seconds, int kills);

        [DllImport("__Internal")]
        private static extern float SwarmPixelRatio();

        [DllImport("__Internal")]
        private static extern float SwarmBarHeight();
#else
        // Every setting is missing, so each one has its normal choice.
        private const int NothingChosen = 0x7fff;

        /// <summary>The current look as one number, for <see cref="Look.FromPage"/>.</summary>
        public static int LookCode => NothingChosen;

        /// <summary>Canvas pixels for each pixel of the page.</summary>
        public static float PixelRatio => 1f;

        /// <summary>The height of the bar in canvas pixels. Zero while it is hidden.</summary>
        public static float BarHeight => 0f;

        /// <summary>Shows or hides the bar with the links and the Settings button.</summary>
        /// <param name="inRound">Whether leaving would lose a round, so that the page asks first.</param>
        public static void ShowBar(bool shown, bool inRound)
        {
            // There is no page in the editor.
        }

        /// <summary>Tells the page that a round ended in death, so that it can save it for a signed-in player.</summary>
        public static void RoundOver(double seconds, int kills)
        {
            // There is no page in the editor.
        }

        /// <summary>Has a screen reader read this out. Empty text clears what was said.</summary>
        public static void Announce(string text)
        {
            // There is no page in the editor.
        }
#endif

        /// <summary>Reads the test setting ?stress=500 from the address. Zero when missing or invalid.</summary>
        public static int StressCount()
        {
            string url = Application.absoluteURL ?? string.Empty;
            int start = url.IndexOf(StressKey, StringComparison.Ordinal);
            if (start < 0)
            {
                return 0;
            }

            string value = url.Substring(start + StressKey.Length).Split('&', '#')[0];
            return int.TryParse(value, out int count) ? count : 0;
        }
    }
}
