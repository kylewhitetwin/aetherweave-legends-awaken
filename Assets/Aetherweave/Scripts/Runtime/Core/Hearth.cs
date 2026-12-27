using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The Hearth (owner, 26 Dec 2026: "The Hearth plan", step 1). The 3D lodge city (LodgeCityScreen and its LodgeCity*
    /// files, HeroCityHours, the Lodge3D screen) is retired for 1.0. Its code stays in the repo behind this switch.
    /// While it is false nothing leads into the 3D city: the "3D Lodge (Beta)" button and its Beta menu entry are hidden,
    /// GameRoot.Navigate sends ScreenId.Lodge3D to the Hearth (the hero's room when a hero is given, else the hero list),
    /// the 3D Lodge settings and the Profile's "In the city" card are hidden. Heroes' scenes are played from the Hearth
    /// itself (Spend time in a hero's room, HearthScene). Set it to true to bring the 3D city back as it was.
    /// </summary>
    public static class Hearth
    {
        /// <summary>The 3D lodge city's switch. A readonly field rather than a const, so the code behind it stays compiled
        /// without "unreachable code" warnings.</summary>
        public static readonly bool Lodge3DEnabled = false;
        /// <summary>The 2D city prototype's switch (top-down palace courtyard, owner 24 Dec): hidden with the 3D city for 1.0
        /// (owner, 26 Dec), since the Hearth screen replaces it; its code and screen stay.</summary>
        public static readonly bool City2DEnabled = false;

        const string TestActKey = "aw.test.hearth.act2";

        /// <summary>The Hearth is in Act 2 (step 2): Act 1's last stage is cleared, so city scenes are flashbacks and the camp's
        /// places are open. Unlike Game.Act2Started, test mode doesn't force it: there a button in Spend time picks the act.</summary>
        public static bool Act2
        {
            get
            {
                if (TestMode.On && PlayerPrefs.HasKey(TestActKey)) return PlayerPrefs.GetInt(TestActKey, 0) == 1;   // TEST MODE (remove before release)
                return Game.Save != null && Game.DB != null && !string.IsNullOrEmpty(Game.DB.act2StartsAfter) && Game.Save.cleared.Contains(Game.DB.act2StartsAfter);
            }
        }

        /// <summary>TEST MODE (remove before release): shows the other act's Hearth, whatever the story says.</summary>
        public static void TestAct(bool act2) { PlayerPrefs.SetInt(TestActKey, act2 ? 1 : 0); PlayerPrefs.Save(); }
    }
}
