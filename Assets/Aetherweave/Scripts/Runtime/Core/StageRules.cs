using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The campaign's team rules, all worked out for one fight: nothing here changes the roster, the team or the save.
    /// Trial fighters (Kyle, 27 Dec) are heroes lent for a fight, in three ways. A duel (StageData.soloHero): that hero
    /// fights alone. A required hero (StageData.requiredHero): he joins the team. An optional loan (StageData.loans): the
    /// player may borrow one on the stage card. A duel's or a required hero fights as the player's own copy or as a loan,
    /// whichever is stronger. (Banner trials, Trials.cs, are another thing: a set fight to try a banner's heroes.)
    /// Split teams (StageData.excludeTeamOf): heroes who fought the last clear of the named stage can't fight here;
    /// the battle waits until they are swapped out (as a tower floor's rules do).
    /// </summary>
    public static partial class StageRules
    {
        // ---------- how a loan is built ----------

        /// <summary>What a lent hero has in each chapter: the everyday hero the fights are fitted to (Tools/sim/path.json; a test
        /// keeps the two the same). climb: his share of the whole Ascension climb. weapon: a generic 4-star (0: none) at that
        /// rank. relic: its stars. moves: his move levels.</summary>
        public struct Path
        {
            public readonly float climb; public readonly int weapon, weaponAsc, relic, moves;
            public Path(float climb, int weapon, int weaponAsc, int relic, int moves) { this.climb = climb; this.weapon = weapon; this.weaponAsc = weaponAsc; this.relic = relic; this.moves = moves; }
        }

        [NoAutoStaticsCleanup] static readonly Path[] Paths =
        {
            new Path(0f, 0, 0, 0, 1),        // chapter 1
            new Path(0f, 2, 0, 0, 1),
            new Path(0.03f, 2, 0, 0, 2),
            new Path(0.06f, 2, 1, 3, 2),
            new Path(0.09f, 2, 1, 3, 3),
            new Path(0.12f, 2, 1, 3, 3),
            new Path(0.15f, 2, 2, 3, 4),
            new Path(0.18f, 2, 2, 4, 4),
            new Path(0.22f, 2, 2, 4, 5),
            new Path(0.26f, 2, 3, 4, 5),
            new Path(0.3f, 2, 3, 4, 6),      // chapter 11
        };
        /// <summary>The bond a loan counts as having (its stats only), as in the fit.</summary>
        public const int LoanBond = 5;

        public static int PathCount { get { return Paths.Length; } }

        /// <summary>The everyday build of a stage's chapter (StageData.chapter counts from 0).</summary>
        public static Path PathOf(StageData st)
        {
            int ch = st != null ? st.chapter : 0;
            // an event's fights all say chapter 9: theirs goes by level, as they are fitted (score_body.cs, fitevents)
            if (st != null && !string.IsNullOrEmpty(st.id) && !char.IsDigit(st.id[0]) && (!string.IsNullOrEmpty(st.soloHero) || st.loans != null && st.loans.Count > 0)) ch = (st.level + 4) / 5 - 1;
            return Paths[Mathf.Clamp(ch, 0, Paths.Length - 1)];
        }

        /// <summary>An optional loan's level: one above the stage's, as the fights are fitted.</summary>
        public static int LoanLevel(StageData st) { return Mathf.Min((st != null ? st.level : 1) + 1, Game.DB.battle.maxLevel); }

        /// <summary>A required hero's or a duellist's level on loan: the same, or the team's best if that is higher.</summary>
        public static int RequiredLevel(StageData st) { return Mathf.Max(LoanLevel(st), Game.GuestLevel()); }

        /// <summary>A hero lent for one fight at a level, built like an everyday hero of the stage's chapter.</summary>
        public static HeroEntry LoanEntry(CharacterData c, StageData st, int level)
        {
            var p = PathOf(st);
            // the climb runs through every star tier up to 5-star +15
            int steps = 0;
            for (int t = c.rarity; t <= 5; t++) steps += BattleConfig.RanksIn(t);
            int rank = Mathf.RoundToInt(steps * Mathf.Clamp01(p.climb)), tier = c.rarity;
            while (tier < 5 && rank >= BattleConfig.RanksIn(tier)) { rank -= BattleConfig.RanksIn(tier); tier++; }
            var own = Game.Owned(c.id);
            var e = new HeroEntry
            {
                character = c, costume = own != null ? own.costume : 0, stats = Game.BaseStats(c, Game.DB.battle, level, rank, LoanBond, tier),
                atkLv = p.moves, skillLv = p.moves, ultLv = p.moves, milestones = Ascension.Milestones(c.rarity, tier, rank), loan = true, level = level
            };
            if (p.weapon > 0)
                foreach (var w in Game.DB.weapons)
                {
                    if (w == null || w.signatureOwner != null || w.rarity != 4 || !w.CanEquip(c)) continue;
                    e.stats.atk += w.Atk(p.weaponAsc);
                    foreach (var m in w.mods) e.mods.Add(m, w.Scale(p.weaponAsc));
                    break;
                }
            if (p.relic > 0)
            {
                float k = p.relic >= 5 ? 2.1f : p.relic == 4 ? 1.5f : 1f;
                e.mods.Add(new StatMod(ModKind.ATKPct, 0.05f * k * 1.6f));
                e.mods.Add(new StatMod(ModKind.HPPct, 0.05f * k));
                if (p.relic >= 4) e.mods.Add(new StatMod(ModKind.CritRate, 0.04f * k));
                if (p.relic >= 5) e.mods.Add(new StatMod(ModKind.DEFPct, 0.06f * k));
            }
            Fold(e);
            return e;
        }

        /// <summary>Works a lent hero's percent modifiers and speed into his stats, as Game.Stats does for an owned hero.</summary>
        public static void Fold(HeroEntry e)
        {
            e.stats.hp = Mathf.RoundToInt(e.stats.hp * (1f + e.mods.hpPct));
            e.stats.atk = Mathf.RoundToInt(e.stats.atk * (1f + e.mods.atkPct));
            e.stats.def = Mathf.RoundToInt(e.stats.def * (1f + e.mods.defPct));
            e.stats.spd += Mathf.RoundToInt(e.mods.spd);
        }

        // ---------- the stronger of your own copy and the loan ----------

        /// <summary>A fighter's power, counted as Game.Power counts an owned hero's, so a loan and your own copy compare fairly.</summary>
        public static int EntryPower(HeroEntry e)
        {
            return e == null ? 0 : Mathf.RoundToInt(e.stats.Power * (1f + (e.atkLv + e.skillLv + e.ultLv - 3) * 0.02f));
        }

        /// <summary>The stronger of the two, whole; a tie goes to your own copy.</summary>
        public static HeroEntry Better(HeroEntry own, HeroEntry loan)
        {
            if (own == null) return loan;
            return loan == null || EntryPower(own) >= EntryPower(loan) ? own : loan;
        }

        static HeroEntry OwnOrLoan(CharacterData c, StageData st, int level)
        {
            if (c.lendOnly) return LoanEntry(c, st, level);   // nobody has a copy of his own
            return Better(Game.Owned(c.id) != null ? Game.Entry(c) : null, LoanEntry(c, st, level));
        }

        // ---------- duels ----------

        /// <summary>The duel's hero (null: not a duel, or no such hero).</summary>
        public static CharacterData SoloHero(StageData st)
        {
            if (st == null || string.IsNullOrEmpty(st.soloHero) || Game.DB == null) return null;
            return Fighter(st.soloHero);
        }

        /// <summary>A stage's own fighter: a hero, or one who is only ever lent (Balam). The one place that asks for the latter.</summary>
        static CharacterData Fighter(string id) { return Game.DB.Character(id) ?? Game.DB.Lent(id); }

        public static bool IsSolo(StageData st) { return SoloHero(st) != null; }

        /// <summary>A duel's one fighter.</summary>
        public static HeroEntry SoloEntry(StageData st)
        {
            var c = SoloHero(st);
            if (c == null) return null;
            var e = OwnOrLoan(c, st, RequiredLevel(st));
            e.slot = 0;
            return e;
        }

        /// <summary>The duel's hero fights as a loan (not owned, or his own copy is weaker).</summary>
        public static bool SoloLoaned(StageData st) { var e = SoloEntry(st); return e != null && e.loan; }

        /// <summary>The power shown on a duel's card.</summary>
        public static int SoloPower(StageData st) { return EntryPower(SoloEntry(st)); }

        /// <summary>The power a duel is made for: its own hero, built as the fight is fitted (StageData.RecommendedPower is for a team of five).</summary>
        public static int SoloRecommended(StageData st)
        {
            var c = SoloHero(st);
            return c != null ? EntryPower(LoanEntry(c, st, LoanLevel(st))) : 0;
        }

        // ---------- required heroes and optional loans ----------

        /// <summary>The hero the story puts in this fight: alone (a duel) or with the team. Null: no such rule.</summary>
        public static CharacterData Required(StageData st)
        {
            var c = SoloHero(st);
            if (c != null || st == null || string.IsNullOrEmpty(st.requiredHero) || Game.DB == null) return c;
            return Fighter(st.requiredHero);
        }

        /// <summary>The trial fighters the player may borrow here: the stage's list, without anyone resting (split teams) and anyone
        /// whose own copy is as strong. None where the story picks the fighter.</summary>
        public static List<CharacterData> Offers(StageData st)
        {
            var l = new List<CharacterData>();
            if (st == null || st.loans == null || Game.DB == null || !st.InCampaign || Required(st) != null) return l;
            var rested = new List<string>();
            foreach (var id in Rested(st)) rested.Add(Game.Card(id));
            foreach (var id in st.loans)
            {
                var c = Game.DB.Character(id);
                if (c == null || l.Contains(c) || rested.Contains(c.FormGroup)) continue;
                if (OwnOrLoan(c, st, LoanLevel(st)).loan) l.Add(c);
            }
            return l;
        }

        // the choice on the stage card: kept for this session and for one stage at a time, never saved
        [AutoStaticsCleanup] static string pickStage = "", pickHero = "", pickOut = "";

        /// <summary>The stage card opened: a choice made for another stage is forgotten.</summary>
        public static void Focus(StageData st)
        {
            string id = st != null ? st.id : "";
            if (pickStage == id) return;
            pickStage = id; pickHero = ""; pickOut = "";
        }

        /// <summary>Borrows a trial fighter for a stage (null: nobody).</summary>
        public static void Pick(StageData st, CharacterData c) { Focus(st); pickHero = c != null ? c.id : ""; pickOut = ""; }

        /// <summary>Chooses who sits out when the lent or required hero needs a place in a full team.</summary>
        public static void SitOut(StageData st, CharacterData c) { Focus(st); pickOut = c != null ? c.id : ""; }

        /// <summary>The borrowed trial fighter, if one is chosen for this stage and is still on offer.</summary>
        public static CharacterData Picked(StageData st)
        {
            if (st == null || pickStage != st.id || pickHero == "") return null;
            return Offers(st).Find(c => c.id == pickHero);
        }

        /// <summary>The fighter this stage adds to the team: the required hero (his own copy or a loan) or the borrowed one. Null: neither.</summary>
        public static HeroEntry Extra(StageData st)
        {
            if (st == null || IsSolo(st)) return null;
            var c = Required(st);
            if (c != null) return OwnOrLoan(c, st, RequiredLevel(st));
            c = Picked(st);
            return c != null ? LoanEntry(c, st, LoanLevel(st)) : null;
        }

        /// <summary>The player's team with the stage's extra fighter in it, five at most. He takes the place of his own card, else an
        /// empty slot (in his class's row if there is one), else the slot of whoever sits out: the player's choice, someone who
        /// must rest here anyway, or the weakest. Resting heroes are still in the list. The saved team is not touched.</summary>
        public static List<HeroEntry> Lineup(StageData st, out CharacterData sitsOut)
        {
            sitsOut = null;
            var list = Game.TeamEntries();
            var x = Extra(st);
            if (x == null) return list;
            int at = list.FindIndex(e => e.character.FormGroup == x.character.FormGroup);
            if (at < 0 && list.Count >= 5)
            {
                if (pickStage == st.id && pickOut != "") at = list.FindIndex(e => e.character.id == pickOut);
                if (at < 0) at = list.FindIndex(e => !Allowed(st, e.character));
                if (at < 0)
                {
                    at = 0;
                    for (int i = 1; i < list.Count; i++) if (EntryPower(list[i]) < EntryPower(list[at])) at = i;
                }
                sitsOut = list[at].character;
            }
            if (at >= 0) { x.slot = list[at].slot; list[at] = x; return list; }
            bool front = Game.RowPreference(x.character.Class) <= Game.RowPreference(Role.DPS);
            int slot = -1;
            for (int i = 0; i < 5; i++)
            {
                if (list.Exists(e => e.slot == i)) continue;
                if (slot < 0) slot = i;
                if (Game.FrontSlot(i) == front) { slot = i; break; }
            }
            x.slot = slot;
            list.Add(x);
            list.Sort((a, b) => a.slot.CompareTo(b.slot));
            return list;
        }

        /// <summary>The power of the team as it will fight here.</summary>
        public static int TeamPower(StageData st)
        {
            int p = 0;
            foreach (var e in Game.StageEntries(st)) p += EntryPower(e);
            return p;
        }

        /// <summary>What wins a fight that ends early (StageData.winAt), for the stage card. Null: an ordinary fight.</summary>
        public static string GoalLine(StageData st)
        {
            if (st == null || st.winAt <= 0f) return null;
            EnemyData boss = null;
            foreach (var w in st.waves) if (w != null) foreach (var e in w.enemies) if (e != null && e.isBoss) boss = e;
            return "Bring " + (boss != null ? boss.displayName : "the boss") + " down to " + (Mathf.Approximately(st.winAt, 0.5f) ? "half" : Mathf.RoundToInt(st.winAt * 100) + "%") + " health to win.";
        }

        /// <summary>One line for the stage card: which copy of the story's hero fights, and why. Null: no such rule.</summary>
        public static string RequiredLine(StageData st)
        {
            var c = Required(st);
            if (c == null) return null;
            bool solo = IsSolo(st);
            var e = solo ? SoloEntry(st) : Extra(st);
            string head = solo ? "A duel: " + c.ShortName + " fights alone. " : c.ShortName + " fights here. ";
            var own = Game.Owned(c.id);
            if (!e.loan) return head + "He's your own, at Lv " + own.level + ".";
            if (own == null) return head + "On loan at Lv " + e.level + ".";
            return head + (own.level < e.level ? "Yours is Lv " + own.level + ", so he's on loan at Lv " + e.level + "." : "The loan is stronger than yours, so he's on loan at Lv " + e.level + ".") + " Yours still earns the EXP.";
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
            CharacterData sitsOut;   // a hero giving his place to a trial fighter doesn't fight, so he's no problem
            foreach (var e in Lineup(st, out sitsOut)) if (!e.loan && rested.Contains(e.character.id)) bad.Add(e.character.ShortName);
            if (bad.Count == 0) return null;
            return "Fought at " + st.excludeTeamOf + ": " + string.Join(", ", bad.ToArray()) + ". Pick heroes who didn't.";
        }

        /// <summary>Whether some stage keeps this stage's team (another stage's excludeTeamOf names it).</summary>
        public static bool TeamKept(StageData st)
        {
            if (st == null || Game.DB == null) return false;
            return Game.DB.stages.Exists(x => x != null && x.excludeTeamOf == st.id);
        }

        /// <summary>The player's own heroes in a battle (lent ones left out, even when the player owns a copy).</summary>
        public static List<string> Fought(List<BattleUnit> heroes)
        {
            var l = new List<string>();
            foreach (var u in heroes) if (u != null && u.hero != null && !u.loan) l.Add(u.hero.id);
            return l;
        }

        /// <summary>After a win: keeps who fought, if another stage is split from this one. Lent heroes aren't kept (see Fought).</summary>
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
