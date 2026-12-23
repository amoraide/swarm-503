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

        /// <summary>Shows or hides the button that opens Settings.</summary>
        public static void OfferSettings(bool offered) => SwarmOfferSettings(offered ? 1 : 0);

        // Defined in Assets/Plugins/WebGL/Page.jslib.
        [DllImport("__Internal")]
        private static extern int SwarmLook();

        [DllImport("__Internal")]
        private static extern void SwarmOfferSettings(int offered);
#else
        // Every setting is missing, so each one has its normal choice.
        private const int NothingChosen = 0x7fff;

        /// <summary>The current look as one number, for <see cref="Look.FromPage"/>.</summary>
        public static int LookCode => NothingChosen;

        /// <summary>Shows or hides the button that opens Settings.</summary>
        public static void OfferSettings(bool offered)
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
