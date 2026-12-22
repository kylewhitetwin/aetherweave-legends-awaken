using UnityEngine;

namespace Aetherweave
{
    /// <summary>Owner, 21 Dec: "Auto quality". While Settings.AutoQuality is on (the default), the 3D screens use the level
    /// this picks from the phone (memory, cores, graphics memory): 0 Low, 1 Medium, 2 High. If a 3D battle then runs
    /// slowly (under 24 fps for 5 seconds) it steps down one level and remembers it. Picking a level by hand turns Auto off.</summary>
    public static class DeviceTier
    {
        const string Key = "aw.autoTier";

        /// <summary>The level for this device (the measured guess, lowered if a battle ran slow).</summary>
        public static int Level
        {
            get
            {
                int saved = PlayerPrefs.GetInt(Key, -1);
                if (saved < 0) { saved = Guess(); PlayerPrefs.SetInt(Key, saved); }
                return Mathf.Clamp(saved, 0, 2);
            }
        }

        /// <summary>Memory, cores and graphics memory. Desktops and the editor get High.</summary>
        public static int Guess()
        {
            if (!Application.isMobilePlatform) return 2;
            int ram = SystemInfo.systemMemorySize, gpu = SystemInfo.graphicsMemorySize, cores = SystemInfo.processorCount;
            if (ram >= 7000 && cores >= 8 && gpu >= 2048) return 2;
            if (ram >= 3500 && cores >= 6) return 1;
            return 0;
        }

        /// <summary>One step down after a slow battle (Auto only). True if it changed.</summary>
        public static bool StepDown()
        {
            int l = Level;
            if (l <= 0) return false;
            PlayerPrefs.SetInt(Key, l - 1); PlayerPrefs.Save();
            return true;
        }

        public static string Name(int l) { return l <= 0 ? "Low" : l == 1 ? "Medium" : "High"; }
    }
}
