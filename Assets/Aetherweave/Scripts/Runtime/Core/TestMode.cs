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
        const string Key = "aw.test.on", BackupKey = "aw.test.backup";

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
                PlayerPrefs.SetInt(Key, 0);
                PlayerPrefs.DeleteKey(BackupKey);
                PlayerPrefs.Save();
                Game.FixCostumes();   // costumes test mode opened lock again
                Game.Commit();
            }
        }

        /// <summary>Called every frame by GameRoot: refills anything that was spent.</summary>
        public static void TopUp()
        {
            var s = Game.Save;
            if (s == null || !On) return;
            var v = Read(s);
            bool changed = false;
            for (int i = 0; i < v.Length; i++) if (v[i] < Full) { v[i] = Full; changed = true; }
            if (Farm.Count(Farm.SeedId("maize")) < 99) { Farm.FillForTest(); changed = true; }
            if (!changed) return;
            Write(s, v);
            Game.Commit();
        }
    }
}
