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
            if (st != null && !string.IsNullOrEmpty(st.id) && !char.IsDigit(st.id[0]) && st.loans != null && st.loans.Count > 0) ch = (st.level + 4) / 5 - 1;
            return Paths[Mathf.Clamp(ch, 0, Paths.Length - 1)];
        }

        /// <summary>An optional loan's level: one above the stage's, as the fights are fitted.</summary>
        public static int LoanLevel(StageData st) { return Mathf.Min((st != null ? st.level : 1) + 1, Game.DB.battle.maxLevel); }

        /// <summary>A required hero's or a duellist's level on loan: the same, or the team's best if that is higher.</summary>
        public static int RequiredLevel(StageData st) { return TestMode.MatchLevel ? LoanLevel(st) : Mathf.Max(LoanLevel(st), Game.GuestLevel()); }

        /// <summary>A hero lent for one fight at a level, built like an everyday hero of the stage's chapter.</summary>
        public static HeroEntry LoanEntry(CharacterData c, StageData st, int level)
        {
            var p = PathOf(st);
            // the climb runs through every star tier up to full Ascension
            int rank, tier;
            BattleConfig.ClimbTo(c.rarity, Mathf.RoundToInt(BattleConfig.ClimbRanks * Mathf.Clamp01(p.climb)), out tier, out rank);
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
                    e.stats = w.Arm(e.stats, p.weaponAsc);
                    foreach (var m in w.mods) e.mods.Add(m, w.Scale(p.weaponAsc));
                    break;
                }
            AddRelic(e.mods, p.relic);
            Fold(e);
            return e;
        }

        /// <summary>A typical relic of that many stars (0: none), as the fights are fitted.</summary>
        public static void AddRelic(ModTotals mods, int stars)
        {
            if (stars <= 0) return;
            float k = stars >= 5 ? 2.1f : stars == 4 ? 1.5f : 1f;
            mods.Add(new StatMod(ModKind.ATKPct, 0.05f * k * 1.6f));
            mods.Add(new StatMod(ModKind.HPPct, 0.05f * k));
            if (stars >= 4) mods.Add(new StatMod(ModKind.CritRate, 0.04f * k));
            if (stars >= 5) mods.Add(new StatMod(ModKind.DEFPct, 0.06f * k));
        }

        /// <summary>The everyday build at a hero level; past Act 1's levels it keeps growing at the same pace (PathAt in score_body.cs).</summary>
        public static Path PathAt(int level)
        {
            int ch = Mathf.Max(1, (level + 4) / 5), n = Paths.Length;
            if (ch <= n) return Paths[ch - 1];
            var q = Paths[n - 1]; int x = ch - n;
            return new Path(Mathf.Min(1f, q.climb + 0.04f * x), q.weapon, Mathf.Min(5, q.weaponAsc + x / 4), x >= 4 ? 5 : q.relic, Mathf.Min(10, q.moves + x / 2));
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
            return Better(Game.Owned(c.id) != null ? Game.Entry(c, st) : null, LoanEntry(c, st, level));
        }

        // ---------- duels ----------

        /// <summary>The duel's hero (null: not a duel, or no such hero).</summary>
        public static CharacterData SoloHero(StageData st)
        {
            if (st == null || string.IsNullOrEmpty(st.soloHero) || Game.DB == null) return null;
            return Fighter(st.soloHero);
        }

        /// <summary>A stage's own fighter: a hero, or one who is only ever lent (Huemac). The one place that asks for the latter.</summary>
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

        // the choice on the stage card: kept for this session and for one stage at a time, never saved. Several may be borrowed
        // at once (Kyle, 28 Dec). at: the slot he was dropped on, or -1 (tapped: the rules below find him a place).
        class Loan { public string id; public int at; }
        [AutoStaticsCleanup] static string pickStage = "", pickOut = "";
        [AutoStaticsCleanup] static readonly List<Loan> picks = new List<Loan>();

        /// <summary>The stage card opened: a choice made for another stage is forgotten.</summary>
        public static void Focus(StageData st)
        {
            string id = st != null ? st.id : "";
            if (pickStage == id) return;
            pickStage = id; picks.Clear(); pickOut = "";
        }

        /// <summary>Borrows a trial fighter too (he finds his own place), or sends every one of them back (null).</summary>
        public static void Pick(StageData st, CharacterData c)
        {
            Focus(st);
            if (c == null) { picks.Clear(); return; }
            if (!picks.Exists(p => p.id == c.id)) picks.Add(new Loan { id = c.id, at = -1 });
        }

        /// <summary>Sends one trial fighter back.</summary>
        public static void Unpick(StageData st, CharacterData c) { Focus(st); if (c != null) picks.RemoveAll(p => p.id == c.id); }

        /// <summary>A trial fighter dropped on a slot. Two borrowed heroes trade places; one dropped from the list on another borrowed
        /// hero takes his place and that one goes back.</summary>
        public static void PlaceLoan(StageData st, CharacterData c, int slot)
        {
            if (st == null || c == null || slot < 0 || slot > 4 || !Offers(st).Contains(c)) return;
            Focus(st);
            CharacterData sitsOut;
            var now = Lineup(st, out sitsOut);
            var here = now.Find(e => e.slot == slot && e.loan && e.character != c);
            var from = now.Find(e => e.loan && e.character == c);
            if (here != null)
            {
                var other = picks.Find(p => p.id == here.character.id);
                if (from != null && other != null) other.at = from.slot; else picks.Remove(other);
            }
            Pick(st, c);
            picks.Find(p => p.id == c.id).at = slot;
        }

        /// <summary>One of the player's own heroes dropped on another slot of the team shown: he trades places with whoever stands
        /// there. This does change the saved team's order, as on the Team screen. False: nothing moved.</summary>
        public static bool MoveOwn(StageData st, string heroId, int slot)
        {
            var team = Game.Save.team;
            int home = team.IndexOf(heroId);
            if (home < 0 || slot < 0 || slot > 4 || slot >= team.Count) return false;
            CharacterData sitsOut;
            var now = Lineup(st, out sitsOut);
            var me = now.Find(e => !e.loan && e.character.id == heroId);
            if (me == null || me.slot == slot) return false;
            var there = now.Find(e => e.slot == slot);
            int to = slot;
            if (there != null)
            {
                var loan = there.loan && st != null && pickStage == st.id ? picks.Find(p => p.id == there.character.id) : null;
                if (loan != null) loan.at = me.slot;
                int his = team.IndexOf(there.character.id);
                if (!there.loan && his >= 0) to = his;
            }
            var t = team[to]; team[to] = team[home]; team[home] = t;
            return true;
        }

        /// <summary>Chooses who sits out when the story's required hero needs a place in a full team.</summary>
        public static void SitOut(StageData st, CharacterData c) { Focus(st); pickOut = c != null ? c.id : ""; }

        /// <summary>The borrowed trial fighters for this stage that are still on offer, in the order they were chosen.</summary>
        public static List<CharacterData> AllPicked(StageData st)
        {
            var l = new List<CharacterData>();
            if (st == null || pickStage != st.id || picks.Count == 0) return l;
            var offers = Offers(st);
            foreach (var p in picks) { var c = offers.Find(o => o.id == p.id); if (c != null) l.Add(c); }
            return l;
        }

        /// <summary>The first borrowed trial fighter, or null.</summary>
        public static CharacterData Picked(StageData st) { var l = AllPicked(st); return l.Count > 0 ? l[0] : null; }

        /// <summary>The story's required hero as he fights here: the player's own copy or a loan. Null: no such rule.</summary>
        public static HeroEntry Extra(StageData st)
        {
            var c = st == null || IsSolo(st) ? null : Required(st);
            return c != null ? OwnOrLoan(c, st, RequiredLevel(st)) : null;
        }

        /// <summary>The team as it fights here, and the first hero who sits out (null: nobody).</summary>
        public static List<HeroEntry> Lineup(StageData st, out CharacterData sitsOut)
        {
            var outs = new List<CharacterData>();
            var l = Lineup(st, outs);
            sitsOut = outs.Count > 0 ? outs[0] : null;
            return l;
        }

        /// <summary>The player's team with the stage's required hero or the borrowed ones in it, five at most. Each takes the slot he was
        /// dropped on, else his own card's place, else an empty slot (in his class's row if there is one), else the slot of whoever
        /// sits out: the player's choice, someone who must rest here anyway, or the weakest. Nobody sits out while there is an empty
        /// slot to move to. Resting heroes are still in the list. The saved team is not touched. outs: who sits out.</summary>
        public static List<HeroEntry> Lineup(StageData st, List<CharacterData> outs)
        {
            var list = Game.TeamEntries(st);
            var extras = new List<HeroEntry>(); var at = new List<int>();
            var story = Extra(st);
            if (story != null) { extras.Add(story); at.Add(-1); }
            else foreach (var c in AllPicked(st)) { extras.Add(LoanEntry(c, st, LoanLevel(st))); at.Add(picks.Find(p => p.id == c.id).at); }
            if (extras.Count == 0) return list;
            // their own cards step aside first; a tapped fighter then stands where his own copy stood
            var homes = new List<int>();
            foreach (var x in extras)
            {
                var own = list.Find(e => e.character.FormGroup == x.character.FormGroup);
                homes.Add(own != null ? own.slot : -1);
                if (own != null) list.Remove(own);
            }
            // the dropped ones, each on his slot; whoever stood there moves to an empty slot, once everyone dropped is in
            var moved = new List<HeroEntry>();
            for (int i = 0; i < extras.Count; i++)
            {
                if (at[i] < 0) continue;
                var here = list.Find(e => e.slot == at[i]);
                if (here != null) { list.Remove(here); if (extras.Contains(here)) at[extras.IndexOf(here)] = -2; else moved.Add(here); }
                extras[i].slot = at[i]; list.Add(extras[i]);
            }
            foreach (var h in moved)
            {
                int free = Allowed(st, h.character) ? FreeSlot(list, h.character) : -1;
                if (free < 0) { outs.Add(h.character); continue; }
                h.slot = free; list.Add(h);
            }
            // the tapped ones
            for (int i = 0; i < extras.Count; i++)
            {
                if (at[i] >= 0) continue;
                var x = extras[i];
                int slot = homes[i] >= 0 && !list.Exists(e => e.slot == homes[i]) ? homes[i] : FreeSlot(list, x.character);
                if (slot < 0)
                {
                    HeroEntry o = null;
                    if (pickStage == st.id && pickOut != "") o = list.Find(e => !extras.Contains(e) && e.character.id == pickOut);
                    if (o == null) o = list.Find(e => !extras.Contains(e) && !Allowed(st, e.character));
                    if (o == null) foreach (var e in list) if (!extras.Contains(e) && (o == null || EntryPower(e) < EntryPower(o))) o = e;
                    if (o == null) continue;   // five borrowed heroes: no room
                    outs.Add(o.character); list.Remove(o); slot = o.slot;
                }
                x.slot = slot; list.Add(x);
            }
            list.Sort((a, b) => a.slot.CompareTo(b.slot));
            return list;
        }

        /// <summary>An empty slot for a hero, in his class's row if there is one; -1: the team is full.</summary>
        static int FreeSlot(List<HeroEntry> list, CharacterData c)
        {
            bool front = Game.RowPreference(c.Class) <= Game.RowPreference(Role.DPS);
            int slot = -1;
            for (int i = 0; i < 5; i++)
            {
                if (list.Exists(e => e.slot == i)) continue;
                if (slot < 0) slot = i;
                if (Game.FrontSlot(i) == front) return i;
            }
            return slot;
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
