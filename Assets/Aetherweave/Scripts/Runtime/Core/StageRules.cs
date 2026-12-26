using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Chapter XI's team rules for a campaign stage (26 Dec). A duel (StageData.soloHero): one named hero fights alone,
    /// the player's own copy if owned, else a loaned copy (as the banner trials lend theirs); the team isn't used or
    /// changed. Split teams (StageData.excludeTeamOf): heroes who fought the last clear of the named stage can't fight
    /// here; the battle waits until they are swapped out (as a tower floor's rules do). Nothing here changes the roster.
    /// </summary>
    public static class StageRules
    {
        /// <summary>The duel's hero (null: not a duel, or no such hero).</summary>
        public static CharacterData SoloHero(StageData st)
        {
            if (st == null || string.IsNullOrEmpty(st.soloHero) || Game.DB == null) return null;
            return Game.DB.Character(st.soloHero);
        }

        public static bool IsSolo(StageData st) { return SoloHero(st) != null; }

        /// <summary>The duel's hero is a loaned copy (the player doesn't own him).</summary>
        public static bool SoloLoaned(StageData st) { var c = SoloHero(st); return c != null && Game.Owned(c.id) == null; }

        /// <summary>A loaned hero's level: the stage's level, or the team's best if that is higher.</summary>
        public static int LoanLevel(StageData st) { return Mathf.Max(st != null ? st.level : 1, Game.GuestLevel()); }

        /// <summary>The level a hero who isn't the player's fights at on this stage (a duel's loan, or a stage guest).</summary>
        public static int GuestLevel(StageData st) { return IsSolo(st) ? LoanLevel(st) : Game.GuestLevel(); }

        /// <summary>A hero the player doesn't own, lent for one fight: a set level and move level, with his signature weapon.
        /// Shared with the banner trials.</summary>
        public static HeroEntry LoanEntry(CharacterData c, int level, int moveLv)
        {
            var e = new HeroEntry { character = c, stats = Game.BaseStats(c, Game.DB.battle, level, 0, 0), atkLv = moveLv, skillLv = moveLv, ultLv = moveLv };
            var sig = Game.DB.Signature(c);
            if (sig != null && sig.CanEquip(c))
            {
                e.stats.atk += sig.Atk(0);
                foreach (var m in sig.mods) e.mods.Add(m, sig.Scale(0));
                e.stats.hp = Mathf.RoundToInt(e.stats.hp * (1f + e.mods.hpPct));
                e.stats.atk = Mathf.RoundToInt(e.stats.atk * (1f + e.mods.atkPct));
                e.stats.def = Mathf.RoundToInt(e.stats.def * (1f + e.mods.defPct));
                e.stats.spd += Mathf.RoundToInt(e.mods.spd);
            }
            return e;
        }

        /// <summary>A duel's one fighter: the player's own copy, or a loaned one.</summary>
        public static HeroEntry SoloEntry(StageData st)
        {
            var c = SoloHero(st);
            if (c == null) return null;
            var e = Game.Owned(c.id) != null ? Game.Entry(c) : LoanEntry(c, LoanLevel(st), Trials.MoveLevel);
            e.slot = 0;
            return e;
        }

        /// <summary>The power shown on a duel's card.</summary>
        public static int SoloPower(StageData st)
        {
            var c = SoloHero(st);
            if (c == null) return 0;
            return Game.Owned(c.id) != null ? Game.Power(c.id) : SoloEntry(st).stats.Power;
        }

        // ---------- split teams ----------

        /// <summary>The heroes who fought the last clear of a stage (empty if none is kept).</summary>
        public static List<string> LastTeam(string stageId)
        {
            var save = Game.Save;
            if (save == null || save.stageTeams == null || string.IsNullOrEmpty(stageId)) return new List<string>();
            foreach (var t in save.stageTeams) if (t != null && t.id == stageId) return t.heroes ?? new List<string>();
            return new List<string>();
        }

        /// <summary>The heroes who can't fight this stage (they fought the stage it is split from).</summary>
        public static List<string> Rested(StageData st)
        {
            if (st == null || string.IsNullOrEmpty(st.excludeTeamOf) || IsSolo(st)) return new List<string>();
            return LastTeam(st.excludeTeamOf);
        }

        /// <summary>Whether a hero may fight this stage.</summary>
        public static bool Allowed(StageData st, CharacterData c) { return c == null || !Rested(st).Contains(c.id); }

        /// <summary>Why the current team can't fight this stage (null: it can).</summary>
        public static string TeamProblem(StageData st)
        {
            if (st == null || IsSolo(st)) return null;
            var rested = Rested(st);
            if (rested.Count == 0) return null;
            var bad = new List<string>();
            foreach (var c in Game.Team()) if (rested.Contains(c.id)) bad.Add(c.ShortName);
            if (bad.Count == 0) return null;
            return "Fought at " + st.excludeTeamOf + ": " + string.Join(", ", bad.ToArray()) + ". Pick heroes who didn't.";
        }

        /// <summary>Whether some stage keeps this stage's team (another stage's excludeTeamOf names it).</summary>
        public static bool TeamKept(StageData st)
        {
            if (st == null || Game.DB == null) return false;
            return Game.DB.stages.Exists(x => x != null && x.excludeTeamOf == st.id);
        }

        /// <summary>After a win: keeps who fought, if another stage is split from this one. Loaned heroes aren't kept.</summary>
        public static void RecordWin(StageData st, IEnumerable<string> heroIds)
        {
            if (!TeamKept(st)) return;
            var save = Game.Save;
            if (save.stageTeams == null) save.stageTeams = new List<StageTeam>();
            var t = save.stageTeams.Find(x => x != null && x.id == st.id);
            if (t == null) { t = new StageTeam { id = st.id }; save.stageTeams.Add(t); }
            t.heroes = new List<string>();
            foreach (var id in heroIds) if (!string.IsNullOrEmpty(id) && Game.Owned(id) != null && !t.heroes.Contains(id)) t.heroes.Add(id);
        }
    }
}
