using System;

namespace Aetherweave
{
    /// <summary>
    /// Which heroes are under 18 (owner's rules): Pip 12, Linden (id rowan) 14, Tezca and his prince form 15, young Hector 16
    /// and young Tzayul 17. Young Ollin is 18. A form of a younger card counts as younger unless content flags it adult, and
    /// any hero flagged child counts. Used for the bathhouse and "your room" rule (never offered) and for the tap effect
    /// (a sparkle instead of a heart, owner 25 Dec).
    /// </summary>
    public static class HeroAge
    {
        static readonly string[] Younger = { "tezca", "rowan", "pip", "hector", "tzayul" };

        public static bool IsMinor(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (Array.IndexOf(Younger, id) >= 0) return true;
            var c = Game.DB != null ? Game.DB.Character(id) : null;
            if (c != null && c.child) return true;
            return Array.IndexOf(Younger, Game.Card(id)) >= 0 && !(c != null && c.adult);
        }
    }
}
