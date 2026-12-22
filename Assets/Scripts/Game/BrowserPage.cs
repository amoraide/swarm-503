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
        /// <summary>True when the device prefers a dark theme.</summary>
        public static bool PrefersDark => SwarmPrefersDark() == 1;

        // Defined in Assets/Plugins/WebGL/Theme.jslib.
        [DllImport("__Internal")]
        private static extern int SwarmPrefersDark();
#else
        /// <summary>True when the device prefers a dark theme.</summary>
        public static bool PrefersDark => false;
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
