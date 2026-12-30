using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>Trial battles: try a banner's featured heroes in a set fight before summoning for them.</summary>
    public static class Trials
    {
        /// <summary>The trial heroes' level, and the campaign stage whose waves they fight (level 28).</summary>
        public const int Level = 30;
        public const string StageId = "trial";   // a hidden stage (chapter -1) with the old 3-5 waves, kept for trials when the campaign was rebuilt (25 Dec)
        /// <summary>Gems for the first win on each banner's trial.</summary>
        public const int FirstWinGems = 100;
        /// <summary>Move levels the trial heroes fight with.</summary>
        public const int MoveLevel = 3;

        public static bool Has(BannerData b) { return b != null && b.featured5 != null && Game.DB.Stage(StageId) != null; }

        public static bool Done(BannerData b) { return b != null && Game.Save.trialsDone.Contains(b.id); }

        /// <summary>The featured 5-star, then the rate-up 4-stars, filled up to four from the player's own team.</summary>
        public static List<CharacterData> Team(BannerData b)
        {
            var list = new List<CharacterData>();
            if (b == null) return list;
            if (b.featured5 != null) list.Add(b.featured5);
            foreach (var f in b.featured4) if (f != null && list.Count < 4 && !list.Contains(f)) list.Add(f);
            foreach (var c in Game.Team()) if (list.Count < 4 && c != null && !list.Contains(c)) list.Add(c);
            return list;
        }

        public static bool IsGuest(BannerData b, CharacterData c)
        {
            if (b == null || c == null) return false;
            return c == b.featured5 || b.featured4.Contains(c);
        }

        /// <summary>Guests fight at a fixed level with their signature weapon; your own heroes fight as they are.</summary>
        public static List<HeroEntry> Entries(BannerData b)
        {
            var list = new List<HeroEntry>();
            foreach (var c in Team(b))
            {
                if (!IsGuest(b, c)) { list.Add(Game.Entry(c, Game.DB.Stage(StageId))); continue; }
                list.Add(GuestEntry(c, Level, MoveLevel));
            }
            return list;
        }

        /// <summary>A banner's guest: a set level and move level, with his signature weapon. (The campaign's trial fighters,
        /// the lent heroes, are StageRules.LoanEntry: built like an everyday hero of the chapter.)</summary>
        public static HeroEntry GuestEntry(CharacterData c, int level, int moveLv)
        {
            var e = new HeroEntry { character = c, stats = Game.BaseStats(c, Game.DB.battle, level, 0, 0), atkLv = moveLv, skillLv = moveLv, ultLv = moveLv, loan = true, level = level };
            var sig = Game.DB.Signature(c);
            if (sig != null && sig.CanEquip(c))
            {
                e.stats = sig.Arm(e.stats, 0);
                foreach (var m in sig.mods) e.mods.Add(m, sig.Scale(0));
                StageRules.Fold(e);
            }
            return e;
        }

        public static void Start(BannerData b)
        {
            if (!Has(b)) return;
            GameRoot.I.Navigate(ScreenId.Battle, new BattleRequest { stage = Game.DB.Stage(StageId), trial = b });
        }

        /// <summary>Records a trial. The first win on a banner pays gems. Returns the gems paid.</summary>
        public static int Finish(BannerData b, bool won)
        {
            if (!won || b == null || Done(b)) return 0;
            Game.Save.trialsDone.Add(b.id);
            Game.Save.gems += FirstWinGems;
            Game.Commit();
            return FirstWinGems;
        }
    }
}
