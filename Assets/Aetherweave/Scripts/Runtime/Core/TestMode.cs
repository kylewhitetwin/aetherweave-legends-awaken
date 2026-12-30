using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// TEST MODE (development only; remove before release). While ticked in Settings:
    /// Aether Gems, Gold, Summon Tickets, Fang Crystals, Forge Embers, Skill Scrolls, Skill Tomes and Atole (plus 99 of every seed, crop and dish)
    /// stay topped up at 999,999 (spending works as usual, then refills), and lodge hearts have no daily limit.
    /// So are the Bronze, Silver and Gold Totems, which ascend any hero (Kyle, 28 Dec); the ranks climbed with them go back when it ends.
    /// Turning it on remembers your real amounts (in PlayerPrefs, so they survive a restart); turning it off puts them back.
    /// A red TEST MODE badge shows in the top bar while it is on.
    /// </summary>
    public static class TestMode
    {
        public const int Full = 999999;
        const string Key = "aw.test.on", BackupKey = "aw.test.backup", HeroesKey = "aw.test.heroes", TotemsKey = "aw.test.totems";

        public static bool On { get { return PlayerPrefs.GetInt(Key, 0) == 1; } }

        /// <summary>The amounts that test mode fills, in a fixed order (for the backup).</summary>
        static int[] Read(SaveData s) { return new[] { s.gems, s.gold, s.tickets, s.fangCrystals, s.forgeEmbers, s.scrolls, s.tomes, AtoleOf(s) }; }

        /// <summary>The 8th amount was Wild Tonics; it is Atole now (dishes replaced tonics).</summary>
        static int AtoleOf(SaveData s) { var r = s.farmItems != null ? s.farmItems.Find(x => x.id == "dish:atole") : null; return r != null ? r.count : 0; }

        static void Write(SaveData s, int[] v)
        {
            if (v == null || v.Length < 8) return;
            s.gems = v[0]; s.gold = v[1]; s.tickets = v[2]; s.fangCrystals = v[3]; s.forgeEmbers = v[4]; s.scrolls = v[5]; s.tomes = v[6];
            if (s.farmItems == null) return;
            var r = s.farmItems.Find(x => x.id == "dish:atole");
            if (r == null) s.farmItems.Add(new PurchaseCount { id = "dish:atole", count = v[7] }); else r.count = v[7];
        }

        public static void Set(bool on)
        {
            var s = Game.Save;
            if (s == null || on == On) return;
            if (on)
            {
                PlayerPrefs.SetString(BackupKey, string.Join(",", System.Array.ConvertAll(Read(s), x => x.ToString())));
                PlayerPrefs.SetInt(Key, 1);
                PlayerPrefs.Save();
                TopUp();
            }
            else
            {
                var parts = PlayerPrefs.GetString(BackupKey, "").Split(',');
                if (parts.Length >= 8)
                {
                    var v = new int[8];
                    for (int i = 0; i < 8; i++) int.TryParse(parts[i], out v[i]);
                    Write(s, v);
                }
                RestoreWeapons(s);
                RestoreLevels(s);
                RestoreBuild(s);    // before the Totems: these are the ranks climbed with test Totems, those the real ones
                RestoreTotems(s);
                RemoveLentHeroes(s);
                PlayerPrefs.SetInt(Key, 0);
                PlayerPrefs.DeleteKey(BackupKey);
                PlayerPrefs.Save();
                Game.FixCostumes();   // costumes test mode opened lock again
                Game.Commit();
            }
        }

        // ---------- Kyle's experiment (27 Dec): normal fights at 99% or 90% wins ----------

        const string RiskKey = "aw.test.risky";
        /// <summary>How much harder normal enemies hit in the risky version (about 90% wins at the right level instead of 99%).</summary>
        public const float RiskyAttack = 1.25f;

        /// <summary>Beta menu switch, test mode only: normal campaign fights are the risky version.</summary>
        public static bool Risky { get { return On && PlayerPrefs.GetInt(RiskKey, 0) == 1; } set { PlayerPrefs.SetInt(RiskKey, value ? 1 : 0); PlayerPrefs.Save(); } }

        /// <summary>The ATK multiplier the experiment gives a fight: only normal campaign fights, never bosses.</summary>
        public static float FightRisk(StageData st)
        {
            if (st == null || !st.InCampaign || !Risky || st.HasBoss || Game.DB == null || !Game.DB.stages.Contains(st)) return 1f;   // event and Depths fights aren't in the stage list
            return RiskyAttack;
        }

        /// <summary>Called every frame by GameRoot: refills anything that was spent.</summary>
        public static void TopUp()
        {
            var s = Game.Save;
            if (s == null || !On) return;
            bool changed = LendHeroes(s);
            var v = Read(s);
            for (int i = 0; i < v.Length; i++) if (v[i] < Full) { v[i] = Full; changed = true; }
            if (FillTotems(s)) changed = true;
            if (MaxLevels && FillLevels(s)) changed = true;
            if (Build > 0 && FillBuild(s)) changed = true;
            if ((MaxWeapons || Build > 0) && LendWeapons(s)) changed = true;
            if (Farm.Count(Farm.SeedId("maize")) < 99) { Farm.FillForTest(); changed = true; }
            if (!changed) return;
            Write(s, v);
            Game.Commit();
        }

        // ---------- every hero at the top level (Kyle, 29 Dec) ----------

        const string MaxKey = "aw.test.maxlevel", LevelsKey = "aw.test.levels";

        /// <summary>Settings switch under Test mode: every hero stands at the level cap while both are on. Each hero's real level and EXP
        /// are remembered and come back when either is turned off (EXP earned meanwhile doesn't count).</summary>
        public static bool MaxLevels
        {
            get { return PlayerPrefs.GetInt(MaxKey, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(MaxKey, value ? 1 : 0); PlayerPrefs.Save();
                if (Game.Save == null || !On) return;
                if (value) TopUp(); else { RestoreLevels(Game.Save); Game.Commit(); }
            }
        }

        static bool FillLevels(SaveData s)
        {
            int cap = Game.LevelCap; bool changed = false; string kept = null;
            foreach (var h in s.heroes)
            {
                if (h == null || h.level >= cap) continue;
                if (kept == null) kept = PlayerPrefs.GetString(LevelsKey, "");
                if (!("," + kept).Contains("," + h.id + ":")) kept += (kept.Length > 0 ? "," : "") + h.id + ":" + h.level + ":" + h.xp;   // his real level, the first time only
                h.level = cap; h.xp = 0; changed = true;
            }
            if (changed) { PlayerPrefs.SetString(LevelsKey, kept); PlayerPrefs.Save(); }
            return changed;
        }

        static void RestoreLevels(SaveData s)
        {
            foreach (var part in PlayerPrefs.GetString(LevelsKey, "").Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var p = part.Split(':'); int level, xp;
                if (p.Length != 3 || !int.TryParse(p[1], out level) || !int.TryParse(p[2], out xp)) continue;
                var h = s.heroes.Find(x => x != null && x.id == p[0]);
                if (h != null) { h.level = level; h.xp = xp; }
            }
            PlayerPrefs.DeleteKey(LevelsKey); PlayerPrefs.Save();
        }

        // ---------- a team's build, and the fight's own level (Kyle, 30 Dec) ----------

        const string BuildKey = "aw.test.build", RanksKey = "aw.test.ranks", MatchKey = "aw.test.match";
        /// <summary>The builds in the setting's order: off, no duplicates, half-built, maxed. Ranks climbed of 20, and the lent weapon's rank.</summary>
        static readonly int[] BuildClimb = { 0, 0, BattleConfig.ClimbRanks / 2, BattleConfig.ClimbRanks }, BuildArms = { 0, 0, WeaponData.MaxAscension / 2, WeaponData.MaxAscension };

        /// <summary>Setting under Test mode: every hero stands at this build's rank and wears a lent weapon of its rank. In a fight he also has
        /// the bond, relic and move levels the fights are tuned for (Fit), which never touch the save. Off puts his ranks and weapon back.</summary>
        public static int Build
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(BuildKey, 0), 0, BuildClimb.Length - 1); }
            set
            {
                int v = Mathf.Clamp(value, 0, BuildClimb.Length - 1), was = Build;
                if (v == was) return;
                PlayerPrefs.SetInt(BuildKey, v); PlayerPrefs.Save();
                var s = Game.Save;
                if (s == null || !On) return;
                RestoreBuild(s);
                if (v > 0) TopUp();
                if (v > 0 || MaxWeapons) SetLentRank(s); else RestoreWeapons(s);
                Game.Commit();
            }
        }

        /// <summary>Switch under Test mode: your heroes fight one level above each stage, as the fights are tuned. Their own levels stay.</summary>
        public static bool MatchLevel { get { return On && PlayerPrefs.GetInt(MatchKey, 0) == 1; } set { PlayerPrefs.SetInt(MatchKey, value ? 1 : 0); PlayerPrefs.Save(); } }

        static int LentRank { get { return Build > 0 ? BuildArms[Build] : WeaponData.MaxAscension; } }
        static void SetLentRank(SaveData s) { foreach (var w in s.weapons) if (w != null && w.uid != null && w.uid.StartsWith(LentUid)) w.asc = LentRank; }

        /// <summary>Each hero once, so you can still ascend one by hand afterwards. His rank before it is remembered.</summary>
        static bool FillBuild(SaveData s)
        {
            string kept = null; bool changed = false;
            foreach (var h in s.heroes)
            {
                if (h == null) continue;
                if (kept == null) kept = PlayerPrefs.GetString(RanksKey, "");
                if (("," + kept).Contains("," + h.id + ":")) continue;
                var c = Game.DB.Character(h.id);
                if (c == null) continue;
                kept += (kept.Length > 0 ? "," : "") + h.id + ":" + h.stars + ":" + h.awakening;
                BattleConfig.ClimbTo(c.rarity, BuildClimb[Build], out h.stars, out h.awakening);
                changed = true;
            }
            if (changed) { PlayerPrefs.SetString(RanksKey, kept); PlayerPrefs.Save(); }
            return changed;
        }

        static void RestoreBuild(SaveData s)
        {
            foreach (var part in PlayerPrefs.GetString(RanksKey, "").Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var p = part.Split(':'); int stars, rank;
                if (p.Length != 3 || !int.TryParse(p[1], out stars) || !int.TryParse(p[2], out rank)) continue;
                var h = s.heroes.Find(x => x != null && x.id == p[0]);
                if (h != null) { h.stars = stars; h.awakening = rank; }
            }
            PlayerPrefs.DeleteKey(RanksKey); PlayerPrefs.Save();
        }

        /// <summary>An own hero as he fights under the two settings: at the stage's level, and with the build's bond, relic and moves.</summary>
        public static void Fit(HeroEntry e, HeroSave h, StageData st)
        {
            if (!On || e == null || h == null) return;
            bool match = MatchLevel && st != null, built = Build > 0;
            if (!match && !built) return;
            var c = e.character; var cfg = Game.DB.battle;
            int lv = match ? Mathf.Min(st.level + 1, cfg.maxLevel) : h.level;
            var p = StageRules.PathAt(lv);
            var stats = Game.BaseStats(c, cfg, lv, h.awakening, built ? StageRules.LoanBond : h.bond, h.stars);
            var mods = new ModTotals();
            var w = Weapons.Item(h.weapon); var wd = Weapons.Data(w);
            if (wd != null && wd.CanEquip(c)) { stats = wd.Arm(stats, w.asc); foreach (var m in wd.mods) mods.Add(m, wd.Scale(w.asc)); }
            e.stats = stats; e.mods = mods; e.level = lv;
            if (built) { StageRules.AddRelic(mods, p.relic); e.atkLv = e.skillLv = e.ultLv = p.moves; }
            else { var r = Relics.Item(h.relic); if (r != null) foreach (var m in Relics.Effective(r)) mods.Add(m); }
            StageRules.Fold(e);
        }

        // ---------- every hero with his signature weapon at full rank (Kyle, 29 Dec) ----------

        const string ArmsKey = "aw.test.maxweapons", WornKey = "aw.test.worn", LentUid = "test-";

        /// <summary>Settings switch under Test mode: every hero is lent his signature weapon (or, without one, the best weapon of his
        /// class) at the highest rank, and wears it. What he wore is remembered; off takes the lent ones away and puts it back.</summary>
        public static bool MaxWeapons
        {
            get { return PlayerPrefs.GetInt(ArmsKey, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(ArmsKey, value ? 1 : 0); PlayerPrefs.Save();
                if (Game.Save == null || !On) return;
                if (value) { TopUp(); SetLentRank(Game.Save); }
                else if (Build > 0) SetLentRank(Game.Save);   // the team build still lends them
                else RestoreWeapons(Game.Save);
                Game.Commit();
            }
        }

        /// <summary>True while lent weapons are out: "meld all extras" rests, or it would melt the real copies beneath them.</summary>
        public static bool Lending { get { return PlayerPrefs.GetString(WornKey, "") != ""; } }

        /// <summary>A weapon that can't be melded or fed to another: a lent one, or the real one a hero gets back afterwards.</summary>
        public static bool Untouchable(WeaponItem w)
        {
            if (w == null || string.IsNullOrEmpty(w.uid)) return false;
            return w.uid.StartsWith(LentUid) || ("," + PlayerPrefs.GetString(WornKey, "") + ",").Contains(":" + w.uid + ",");
        }

        /// <summary>The weapon lent to a hero: his own signature, else the rarest his class can wear.</summary>
        public static WeaponData BestFor(CharacterData c)
        {
            WeaponData best = null;
            if (c == null || Game.DB == null) return null;
            foreach (var w in Game.DB.weapons)
            {
                if (w == null || !w.CanEquip(c)) continue;
                if (w.IsSignature) return w;
                if (best == null || w.rarity > best.rarity) best = w;
            }
            return best;
        }

        /// <summary>Each hero once: afterwards you can still give him something else to wear.</summary>
        static bool LendWeapons(SaveData s)
        {
            string worn = null; bool changed = false;
            foreach (var h in s.heroes)
            {
                if (h == null) continue;
                if (worn == null) worn = "," + PlayerPrefs.GetString(WornKey, "");
                if (worn.Contains("," + h.id + ":")) continue;
                var w = BestFor(Game.DB.Character(h.id));
                worn += (worn.Length > 1 ? "," : "") + h.id + ":" + h.weapon;
                changed = true;
                if (w == null) continue;
                s.weapons.Add(new WeaponItem { uid = LentUid + h.id, id = w.id, asc = LentRank });
                h.weapon = LentUid + h.id;
            }
            if (changed) { PlayerPrefs.SetString(WornKey, worn.Substring(1)); PlayerPrefs.Save(); }
            return changed;
        }

        static void RestoreWeapons(SaveData s)
        {
            s.weapons.RemoveAll(w => w != null && w.uid != null && w.uid.StartsWith(LentUid));
            foreach (var part in PlayerPrefs.GetString(WornKey, "").Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                int at = part.IndexOf(':'); if (at < 0) continue;
                string id = part.Substring(0, at), had = part.Substring(at + 1);
                var h = s.heroes.Find(x => x != null && x.id == id);
                if (h == null || !string.IsNullOrEmpty(h.weapon) && !h.weapon.StartsWith(LentUid)) continue;   // he was given a real one since
                bool free = had != "" && s.weapons.Exists(w => w != null && w.uid == had) && !s.heroes.Exists(x => x != null && x != h && x.weapon == had);
                h.weapon = free ? had : "";
            }
            foreach (var h in s.heroes) if (h != null && h.weapon != null && h.weapon.StartsWith(LentUid)) h.weapon = "";
            PlayerPrefs.DeleteKey(WornKey); PlayerPrefs.Save();
        }

        /// <summary>Tops up the three general Totems. The first time, it remembers your real ones, each hero's own ones and his stars and rank
        /// (kept apart from the other amounts, so a test mode that was already on when this came in is remembered too).</summary>
        static bool FillTotems(SaveData s)
        {
            if (!PlayerPrefs.HasKey(TotemsKey))
            {
                var keep = new List<string>();
                for (int r = 3; r <= 5; r++) keep.Add(Ascension.General(r).ToString());
                foreach (var h in s.heroes) if (h != null) keep.Add(h.id + ":" + h.stars + ":" + h.awakening);
                foreach (var t in s.totems) if (t != null) keep.Add(t.id + ":" + t.count);   // a hero's own Totems are spent first
                PlayerPrefs.SetString(TotemsKey, string.Join(",", keep.ToArray()));
                PlayerPrefs.Save();
            }
            bool changed = false;
            for (int r = 3; r <= 5; r++) if (Ascension.General(r) < Full) { Ascension.AddGeneral(r, Full - Ascension.General(r)); changed = true; }
            return changed;
        }

        /// <summary>The real ranks kept while test mode is on, moved to the 20-rank climb with the save's own (Game.AfterLoad).</summary>
        public static void ConvertKeptRanks()
        {
            if (!PlayerPrefs.HasKey(TotemsKey)) return;
            var parts = PlayerPrefs.GetString(TotemsKey, "").Split(',');
            for (int i = 3; i < parts.Length; i++)
            {
                var p = parts[i].Split(':'); int stars, rank;
                var c = p.Length == 3 ? Game.DB.Character(p[0]) : null;
                if (c == null || !int.TryParse(p[1], out stars) || !int.TryParse(p[2], out rank)) continue;
                Ascension.ConvertRank(c.rarity, ref stars, ref rank);
                parts[i] = p[0] + ":" + stars + ":" + rank;
            }
            PlayerPrefs.SetString(TotemsKey, string.Join(",", parts)); PlayerPrefs.Save();
        }

        /// <summary>Puts the real Totems back, and each hero to the stars and rank he had: those ranks were bought with test Totems.</summary>
        static void RestoreTotems(SaveData s)
        {
            if (!PlayerPrefs.HasKey(TotemsKey)) return;
            var parts = PlayerPrefs.GetString(TotemsKey, "").Split(',');
            s.totems.Clear();
            for (int i = 0; i < parts.Length; i++)
            {
                int n;
                if (i < 3) { if (int.TryParse(parts[i], out n)) Ascension.AddGeneral(3 + i, n - Ascension.General(3 + i)); continue; }
                var p = parts[i].Split(':');
                int stars, rank;
                if (p.Length == 2 && int.TryParse(p[1], out n)) { s.totems.Add(new PurchaseCount { id = p[0], count = n }); continue; }
                if (p.Length != 3 || !int.TryParse(p[1], out stars) || !int.TryParse(p[2], out rank)) continue;
                var h = s.heroes.Find(x => x != null && x.id == p[0]);
                if (h != null) { h.stars = stars; h.awakening = rank; }
            }
            PlayerPrefs.DeleteKey(TotemsKey);
        }

        /// <summary>Test mode recruits every hero you don't have (owner, 21 Dec). The ones it adds are remembered, so
        /// unticking takes back only those (and drops them from the team and presets). True if any were added.</summary>
        static bool LendHeroes(SaveData s)
        {
            if (Game.DB == null || s.heroes.Count >= Game.DB.characters.Count) return false;
            var lent = new List<string>(PlayerPrefs.GetString(HeroesKey, "").Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries));
            bool added = false;
            foreach (var c in Game.DB.characters)
            {
                if (c == null || Game.Owned(c.id) != null) continue;
                s.heroes.Add(new HeroSave { id = c.id });
                if (!lent.Contains(c.id)) lent.Add(c.id);
                added = true;
            }
            if (added) { PlayerPrefs.SetString(HeroesKey, string.Join(",", lent.ToArray())); PlayerPrefs.Save(); }
            return added;
        }

        static void RemoveLentHeroes(SaveData s)
        {
            var lent = PlayerPrefs.GetString(HeroesKey, "").Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (var id in lent)
            {
                s.heroes.RemoveAll(h => h != null && h.id == id);
                // empty the slot in place: teams and presets are fixed 5-slot lists (front and back rows)
                for (int i = 0; i < s.team.Count; i++) if (s.team[i] == id) s.team[i] = "";
                foreach (var p in s.presets) if (p != null) for (int i = 0; i < p.members.Count; i++) if (p.members[i] == id) p.members[i] = "";
            }
            PlayerPrefs.DeleteKey(HeroesKey);
        }
    }
}
