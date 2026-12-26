namespace Aetherweave
{
    /// <summary>
    /// The gift for finishing Act 1 (owner, 26 Dec): the first time the last stage of Act 1 (GameDatabase.act2StartsAfter,
    /// 11-30) is cleared, Lin Yunshan joins at level 1 with his Cloudpine Jian equipped, once per save (SaveData.act1Gift).
    /// CampaignScreen.PlayStory shows the reward screen right after 11-30's story (GachaSequence.Gift); a save that already
    /// cleared it gets him on load (Game.AfterLoad). Before Act 2 he isn't in any summon pool (CharacterData.act2Pool).
    /// The reward screen (owner, 26 Dec): his summon video when it exists, then his banner art (Resources/Banners/gift_lin.jpg)
    /// with the gift's words (GachaSequence.GiftRoutine / BannerCard).
    /// </summary>
    public static class Act1Gift
    {
        public const string HeroId = "lin", WeaponId = "sig_lin";
        /// <summary>The reward screen's words (owner-approved, 26 Dec).</summary>
        public const string Text = "Lin Yunshan has joined you. A gift for finishing Act 1.";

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

        /// <summary>Gives Lin (and his signature, equipped) if it's due. Returns true if it gave him. Doesn't commit.</summary>
        public static bool Grant()
        {
            if (!Due) return false;
            Game.Save.act1Gift = true;
            var h = Game.Owned(HeroId);
            if (h == null) { h = Game.AddHero(HeroId); h.level = 1; }
            var w = Game.DB.Weapon(WeaponId);
            if (w != null && Weapons.Copies(WeaponId).Count == 0)
            {
                Weapons.Grant(w);
                var item = Game.Save.weapons[Game.Save.weapons.Count - 1];
                if (string.IsNullOrEmpty(h.weapon)) h.weapon = item.uid;
            }
            return true;
        }
    }
}
