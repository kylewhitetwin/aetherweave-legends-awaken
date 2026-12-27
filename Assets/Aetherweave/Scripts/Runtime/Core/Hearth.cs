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
    }
}
