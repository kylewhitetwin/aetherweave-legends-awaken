namespace Aetherweave
{
    /// <summary>
    /// Ari Riverdrum's Steering Oar (Kyle, 29 Dec). Ari was the gift for finishing Act 1; now he joins in the middle of the siege, after
    /// War Canoes (11-11, StageData.joins and MissionHeroes), so nobody new turns up after The Exile. His signature comes with him,
    /// equipped, once per save (SaveData.act1Gift). A save that had already cleared the mission, or had finished Act 1 without
    /// him, gets both on load, quietly (Game.AfterLoad).
    /// </summary>
    public static class Act1Gift
    {
        public const string HeroId = "ari", WeaponId = "sig_ari", StageId = "11-11";

        /// <summary>His mission is cleared and the oar hasn't been given.</summary>
        public static bool Due
        {
            get
            {
                var s = Game.Save; var db = Game.DB;
                return s != null && db != null && !s.act1Gift && s.cleared != null && db.Character(HeroId) != null
                    && (s.cleared.Contains(StageId) || (!string.IsNullOrEmpty(db.act2StartsAfter) && s.cleared.Contains(db.act2StartsAfter)));
            }
        }

        /// <summary>Gives the oar, equipped (and Ari, if he isn't here yet), if it's due. Returns true if it gave it. Doesn't commit.</summary>
        public static bool Grant()
        {
            if (!Due) return false;
            Game.Save.act1Gift = true;
            var h = Game.Owned(HeroId);
            if (h == null) { h = Game.AddHero(HeroId); h.level = 1; }
            var w = Game.DB.Weapon(WeaponId);
            if (w != null && Weapons.Copies(WeaponId).Count > 0) Weapons.Grant(w);   // a second copy, to forge into the first
            else if (w != null)
            {
                Weapons.Grant(w);
                var item = Game.Save.weapons[Game.Save.weapons.Count - 1];
                if (string.IsNullOrEmpty(h.weapon)) h.weapon = item.uid;
            }
            return true;
        }
    }
}
