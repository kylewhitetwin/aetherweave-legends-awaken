using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// TEST MODE (development only; remove before release). While ticked in Settings:
    /// Aether Gems, Gold, Summon Tickets, Fang Crystals, Forge Embers, Skill Scrolls, Skill Tomes and Atole (plus 99 of every seed, crop and dish)
    /// stay topped up at 999,999 (spending works as usual, then refills), and lodge hearts have no daily limit.
    /// Turning it on remembers your real amounts (in PlayerPrefs, so they survive a restart); turning it off puts them back.
    /// A red TEST MODE badge shows in the top bar while it is on.
    /// </summary>
    public static class TestMode
    {
        public const int Full = 999999;
        const string Key = "aw.test.on", BackupKey = "aw.test.backup", HeroesKey = "aw.test.heroes";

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
            if (Farm.Count(Farm.SeedId("maize")) < 99) { Farm.FillForTest(); changed = true; }
            if (!changed) return;
            Write(s, v);
            Game.Commit();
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
