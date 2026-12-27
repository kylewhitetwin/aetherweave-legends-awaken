namespace Aetherweave
{
    /// <summary>
    /// The gift for finishing Act 1 (owner, 26 Dec): the first time the last stage of Act 1 (GameDatabase.act2StartsAfter,
    /// 11-30) is cleared, Ari Riverdrum joins at level 1 with his Riverdrum Steering Oar equipped (it was Lin Yunshan until 27 Dec, when Kyle made him a banner hero), once per save (SaveData.act1Gift).
    /// CampaignScreen.PlayStory shows the reward screen right after 11-30's story (GachaSequence.Gift); a save that already
    /// cleared it gets him on load (Game.AfterLoad). A player who already has Ari from his banner gets a duplicate, as from a summon.
    /// The reward screen (owner, 26 Dec): his summon video when it exists, then his banner art (Resources/Banners/gift_ari.jpg)
    /// with the gift's words (GachaSequence.GiftRoutine / BannerCard).
    /// </summary>
    public static class Act1Gift
    {
        public const string HeroId = "ari", WeaponId = "sig_ari";
        /// <summary>The reward screen's words (owner-approved, 26 Dec).</summary>
        public const string Text = "Ari Riverdrum has joined you. A gift for finishing Act 1.";

        /// <summary>Act 1's last stage is cleared and the gift hasn't been given.</summary>
        public static bool Due
        {
            get
            {
                var s = Game.Save; var db = Game.DB;
                return s != null && db != null && !s.act1Gift && s.cleared != null && !string.IsNullOrEmpty(db.act2StartsAfter)
                    && s.cleared.Contains(db.act2StartsAfter) && db.Character(HeroId) != null;
            }
        }

        /// <summary>Gives Ari (and his signature, equipped) if it's due. Returns true if it gave him. Doesn't commit.</summary>
        public static bool Grant()
        {
            if (!Due) return false;
            Game.Save.act1Gift = true;
            var h = Game.Owned(HeroId);
            if (h == null) { h = Game.AddHero(HeroId); h.level = 1; }
            else Ascension.Duplicate(Game.DB.Character(HeroId));   // his banner ran before: the same as pulling him again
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
