using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>The daily roguelike dungeon: one run a day, ten floors, a blessing after each floor, a relic at the end.</summary>
    public static partial class DungeonSys
    {
        public static DungeonData Dungeon
        {
            get { foreach (var d in Game.DB.dungeons) if (d != null && d.active) return d; return null; }
        }

        static DungeonSave S { get { return Game.Save.dungeon; } }

        /// <summary>Starts a new day: a run left unfinished yesterday ends (and gives its relic), then everything resets.</summary>
        public static void Daily()
        {
            var s = S;
            if (s.date == Game.Today) return;
            if (s.started && !s.finished) Finish();
            Game.Save.dungeon = new DungeonSave { date = Game.Today };
            Game.Commit();
        }

        public static DungeonSave State { get { Daily(); return S; } }

        // ---------- floors (rebuilt each day from the date) ----------

        [AutoStaticsCleanup] static string builtFor = "";
        [AutoStaticsCleanup] static readonly List<StageData> stages = new List<StageData>();

        public static StageData Floor(int i)
        {
            var d = Dungeon;
            if (d == null || i < 0 || i >= d.floors.Count) return null;
            string key = d.id + Game.Today;
            if (builtFor != key)
            {
                foreach (var st in stages) if (st != null) UnityEngine.Object.Destroy(st);
                stages.Clear();
                var rng = new System.Random(key.GetHashCode());
                for (int f = 0; f < d.floors.Count; f++) stages.Add(Build(d, f, rng));
                builtFor = key;
            }
            return stages[i];
        }

        static StageData Build(DungeonData d, int f, System.Random rng)
        {
            var fl = d.floors[f];
            var st = ScriptableObject.CreateInstance<StageData>();
            st.id = d.id + "-" + (f + 1); st.displayName = d.displayName + " · Floor " + (f + 1);
            st.level = fl.level; st.chapter = 9; st.isBoss = fl.boss != null; st.background = d.background;
            st.enemyPower = fl.power > 0 ? fl.power : 1f; st.enemyAttack = fl.attack > 0 ? fl.attack : 1f;
            var pool = new List<EnemyData>();
            foreach (var e in d.pool) if (e != null && !e.isBoss && e.tier >= fl.tierMin && e.tier <= fl.tierMax) pool.Add(e);
            if (pool.Count == 0) foreach (var e in d.pool) if (e != null && !e.isBoss) pool.Add(e);
            st.waves = new List<EnemyWave>();
            for (int w = 0; w < Mathf.Max(1, fl.waves); w++)
            {
                var wave = new EnemyWave();
                for (int k = 0; k < Mathf.Clamp(fl.enemiesPerWave, 1, 4); k++) if (pool.Count > 0) wave.enemies.Add(pool[rng.Next(pool.Count)]);
                st.waves.Add(wave);
            }
            if (fl.boss != null)
            {
                var last = st.waves[st.waves.Count - 1].enemies;
                if (last.Count >= 3) last[1] = fl.boss; else last.Add(fl.boss);
            }
            return st;
        }

        // ---------- the run ----------

        public static bool CanStart { get { var s = State; return !s.started && Dungeon != null; } }

        public static bool Start()
        {
            var s = State;
            if (s.started || Dungeon == null) return false;
            var team = Game.Team();
            if (team.Count == 0) { GameRoot.I.Toast("Add heroes to your team first"); return false; }
            s.started = true; s.finished = false; s.cleared = 0;
            s.team.Clear(); s.hp.Clear(); s.energy.Clear(); s.blessings.Clear(); s.offer.Clear();
            foreach (var c in team) { s.team.Add(c.id); s.hp.Add(1f); s.energy.Add(-1f); }
            Game.Commit();
            return true;
        }

        public static int Alive
        {
            get { int n = 0; foreach (var h in S.hp) if (h > 0) n++; return n; }
        }

        public static int Count(Blessing b) { int n = 0; foreach (var x in S.blessings) if (x == (int)b) n++; return n; }

        /// <summary>The team for the next floor: living heroes with their carried HP and energy, plus every blessing.</summary>
        public static List<HeroEntry> Entries()
        {
            var s = S;
            var list = new List<HeroEntry>();
            for (int i = 0; i < s.team.Count; i++)
            {
                if (s.hp[i] <= 0) continue;
                var c = Game.DB.Character(s.team[i]);
                if (c == null || Game.Owned(c.id) == null) continue;
                var e = Game.Entry(c, Floor(s.cleared));
                e.slot = i;
                e.hpStart = s.hp[i];
                e.energyStart = s.energy[i];
                Apply(e);
                list.Add(e);
            }
            return list;
        }

        static void Apply(HeroEntry e)
        {
            int n;
            if ((n = Count(Blessing.Ferocity)) > 0) e.stats.atk = Mathf.RoundToInt(e.stats.atk * (1 + 0.15f * n));
            if ((n = Count(Blessing.Bulwark)) > 0) { e.stats.def = Mathf.RoundToInt(e.stats.def * (1 + 0.15f * n)); e.stats.hp = Mathf.RoundToInt(e.stats.hp * (1 + 0.10f * n)); }
            if ((n = Count(Blessing.Swiftness)) > 0) e.stats.spd += 8 * n;
            e.mods.critRate += 0.10f * Count(Blessing.KeenEye);
            e.mods.critDamage += 0.30f * Count(Blessing.Savagery);
            e.mods.startEnergy += 30f * Count(Blessing.Kindling);
            e.mods.skillPower += 0.20f * Count(Blessing.SkillSurge);
            e.mods.ultPower += 0.20f * Count(Blessing.UltSurge);
            e.mods.damageReduction += 0.10f * Count(Blessing.Thickhide);
            e.mods.healing += 0.25f * Count(Blessing.Lifebloom);
        }

        public static string Describe(Blessing b)
        {
            switch (b)
            {
                case Blessing.Ferocity: return "Ferocity|+15% ATK for the rest of the run.";
                case Blessing.Bulwark: return "Bulwark|+15% DEF and +10% max HP.";
                case Blessing.Swiftness: return "Swiftness|+8 SPD for every hero.";
                case Blessing.KeenEye: return "Keen Eye|+10% crit rate.";
                case Blessing.Savagery: return "Savagery|+30% crit damage.";
                case Blessing.Kindling: return "Kindling|Start every floor with +30 energy.";
                case Blessing.Mending: return "Mending|Heal every living hero for 40% now.";
                case Blessing.Rekindle: return "Rekindle|Revive fallen heroes at 50% HP (or heal 20% if none fell).";
                case Blessing.SkillSurge: return "Skill Surge|+20% skill power.";
                case Blessing.UltSurge: return "Ultimate Surge|+20% ultimate power.";
                case Blessing.Thickhide: return "Thickhide|Take 10% less damage.";
                case Blessing.Lifebloom: return "Lifebloom|+25% healing done.";
            }
            return b + "|";
        }

        /// <summary>The blessing in plain words for its card (Kyle, 29 Dec), naming the heroes it would raise.</summary>
        public static string Plain(Blessing b)
        {
            switch (b)
            {
                case Blessing.Ferocity: return "Every hero hits 15% harder.";
                case Blessing.Bulwark: return "15% more defense and 10% more health for everyone.";
                case Blessing.Swiftness: return "Everyone is faster, so their turns come sooner.";
                case Blessing.KeenEye: return "Critical hits come 10% more often.";
                case Blessing.Savagery: return "Critical hits do 30% more damage.";
                case Blessing.Kindling: return "Everyone starts each floor with 30 more energy.";
                case Blessing.Mending: return "Everyone still standing heals 40% of his health.";
                case Blessing.Rekindle:
                    var down = new List<string>();
                    for (int i = 0; i < S.team.Count; i++) if (S.hp[i] <= 0) { var c = Game.DB.Character(S.team[i]); if (c != null) down.Add(c.ShortName); }
                    return down.Count == 0 ? "Nobody has fallen, so everyone heals 20% instead."
                        : down.Count == 1 ? down[0] + " gets back up with half his health." : string.Join(", ", down.GetRange(0, down.Count - 1).ToArray()) + " and " + down[down.Count - 1] + " get back up with half their health.";
                case Blessing.SkillSurge: return "Skills are 20% stronger.";
                case Blessing.UltSurge: return "Ultimates are 20% stronger.";
                case Blessing.Thickhide: return "Everyone takes 10% less damage.";
                case Blessing.Lifebloom: return "Healing is 25% stronger.";
            }
            return "";
        }
        /// <summary>Works at once and is then gone; the others last the run and stack.</summary>
        public static bool AtOnce(Blessing b) { return b == Blessing.Mending || b == Blessing.Rekindle; }

        /// <summary>Test mode: a won floor without the fight, the team a little worse for it.</summary>
        public static void TestWin()
        {
            var s = S;
            if (!s.started || s.finished || s.offer.Count > 0) return;
            var rng = new System.Random();
            for (int i = 0; i < s.hp.Count; i++) if (s.hp[i] > 0) s.hp[i] = Mathf.Max(i == 0 ? 0.1f : 0f, s.hp[i] - (float)rng.NextDouble() * 0.45f);
            Win(new List<BattleUnit>());
        }
        /// <summary>Test mode: today's descent can be made again.</summary>
        public static void TestReset() { Game.Save.dungeon = new DungeonSave { date = Game.Today }; Game.Commit(); }

        /// <summary>Records a won floor. Returns true if the run continues (a blessing choice is waiting).</summary>
        public static bool Win(List<BattleUnit> heroes)
        {
            var s = S;
            Record(heroes);
            s.cleared++;
            WeeklyQuests.Count("dungeon");
            if (s.cleared >= Dungeon.floors.Count) { Finish(); return false; }
            var all = new List<int>();
            foreach (Blessing b in Enum.GetValues(typeof(Blessing))) all.Add((int)b);
            var rng = new System.Random(Environment.TickCount);
            s.offer.Clear();
            for (int i = 0; i < Mathf.Min(Dungeon.choices, all.Count); i++) { int k = rng.Next(all.Count); s.offer.Add(all[k]); all.RemoveAt(k); }
            Game.Commit();
            return true;
        }

        public static void Lose(List<BattleUnit> heroes)
        {
            Record(heroes);
            Finish();
        }

        static void Record(List<BattleUnit> heroes)
        {
            var s = S;
            for (int i = 0; i < s.team.Count; i++)
            {
                if (s.hp[i] <= 0) continue;
                BattleUnit u = null;
                foreach (var h in heroes) if (h.hero != null && h.hero.id == s.team[i]) u = h;
                if (u == null) continue;
                s.hp[i] = u.dead ? 0f : Mathf.Clamp01(u.hp / u.maxHp);
                s.energy[i] = u.dead ? 0f : u.energy;
            }
        }

        public static void Choose(int blessing)
        {
            var s = S;
            if (!s.offer.Contains(blessing)) return;
            var b = (Blessing)blessing;
            if (b == Blessing.Mending) { for (int i = 0; i < s.hp.Count; i++) if (s.hp[i] > 0) s.hp[i] = Mathf.Min(1f, s.hp[i] + 0.4f); }
            else if (b == Blessing.Rekindle)
            {
                bool any = false;
                for (int i = 0; i < s.hp.Count; i++) if (s.hp[i] <= 0) { s.hp[i] = 0.5f; s.energy[i] = -1f; any = true; }
                if (!any) for (int i = 0; i < s.hp.Count; i++) s.hp[i] = Mathf.Min(1f, s.hp[i] + 0.2f);
            }
            else s.blessings.Add(blessing);
            s.offer.Clear();
            Game.Commit();
        }

        public static int RelicRarity(int cleared, System.Random rng)
        {
            var d = Dungeon;
            if (cleared <= 0) return 0;
            if (cleared >= d.floors.Count) return 5;
            if (cleared <= 2) return 3;   // owner, 27 Dec: better relics from 3 floors (was 6), as floors now climb to level 100
            float c5 = cleared < d.chance5.Length ? d.chance5[cleared] : 0f;
            float c4 = cleared < d.chance4.Length ? d.chance4[cleared] : 0f;
            double r = rng.NextDouble();
            return r < c5 ? 5 : r < c5 + c4 ? 4 : 3;
        }

        /// <summary>Ends the run and gives today's relic for the floors cleared (none if no floor was cleared).</summary>
        public static RelicItem Finish()
        {
            var s = S;
            if (s.finished) return Relics.Item(s.relicUid);
            s.finished = true;
            s.offer.Clear();
            var rng = new System.Random(Environment.TickCount);
            int rarity = RelicRarity(s.cleared, rng);
            RelicItem r = null;
            if (rarity > 0)
            {
                r = Relics.Make(rarity, Relics.DropType(s.team, rng), rng);   // leans toward the team's classes
                Game.Save.relics.Add(r);
                s.relicUid = r.uid;
            }
            Game.Commit();
            return r;
        }

        public static void Fight()
        {
            var s = State;
            if (!s.started || s.finished) return;
            if (s.offer.Count > 0) { GameRoot.I.Toast("Choose a blessing first"); return; }
            if (Alive == 0) { Finish(); GameRoot.I.RefreshScreen(); return; }
            GameRoot.I.CloseAllModals();
            GameRoot.I.Navigate(ScreenId.Battle, new BattleRequest { stage = Floor(s.cleared), dungeon = Dungeon, floor = s.cleared });
        }
    }
}
