using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The Weaver's Path: a 7-day beginner checklist. A new day of missions opens each day after the path starts;
    /// progress counts from the start, so missions done early are ready to claim when their day opens. Claiming
    /// 24 of the 28 missions earns a 4-Star Selector.
    /// </summary>
    public static partial class WeaversPath
    {
        public const int Days = 7;
        public const int FinalNeeded = 24;

        public class Mission
        {
            public string id, text;
            public int day, goal;
            public Func<int> progress;
            public ShopItemKind kind;
            public int amount;
        }

        static SaveData S { get { return Game.Save; } }

        static int Cleared(string stage) { return S.cleared.Contains(stage) ? 1 : 0; }

        static int MaxLevel()
        {
            int m = 0;
            foreach (var h in S.heroes) m = Mathf.Max(m, h.level);
            return m;
        }

        static int CountAtLevel(int lv)
        {
            int n = 0;
            foreach (var h in S.heroes) if (h.level >= lv) n++;
            return n;
        }

        static int MaxAscension()
        {
            int m = 0;
            foreach (var h in S.heroes) m = Mathf.Max(m, Ascension.TotalRanks(Game.DB.Character(h.id), h));   // ranks across star tiers
            return m;
        }

        static int MaxBond()
        {
            int m = 0;
            foreach (var h in S.heroes) m = Mathf.Max(m, h.bond);
            return m;
        }

        static int Equipped()
        {
            int n = 0;
            foreach (var h in S.heroes) if (!string.IsNullOrEmpty(h.weapon)) n++;
            return n;
        }

        static int MovesLevelled()
        {
            int n = 0;
            foreach (var h in S.heroes) n += (h.atkLv - 1) + (h.skillLv - 1) + (h.ultLv - 1);
            return n;
        }

        static int TowerFloor(string id)
        {
            foreach (var t in Game.DB.towers) if (t != null && t.id == id) return TowerSys.Cleared(t);
            return 0;
        }

        static int EventClears()
        {
            int n = 0;
            foreach (var e in S.events) if (e != null) n += e.cleared.Count;
            return n;
        }

        [AutoStaticsCleanup] static List<Mission> all;

        /// <summary>Every mission, in day order. Rewards are tuned with the economy sim (Tools/sim/economy.py).</summary>
        public static List<Mission> All()
        {
            if (all != null) return all;
            all = new List<Mission>();
            // rebalanced (owner, 24 Dec): rewards match the effort, nothing arrives before it's useful, each day's stage
            // clear pays a little more, and the Path now teaches forging, the daily missions and the Dungeon
            Add(1, "clear13", "Clear stage 1-3", 1, () => Cleared("1-3"), ShopItemKind.Gems, 200);
            Add(1, "lv10", "Raise a hero to level 10", 10, MaxLevel, ShopItemKind.XpTonic, 3);
            Add(1, "summon10", "Summon 10 times", 10, () => S.summons, ShopItemKind.SummonTicket, 1);
            Add(1, "equip1", "Equip a weapon", 1, Equipped, ShopItemKind.FangCrystal, 1);
            Add(2, "clear16", "Clear stage 1-6", 1, () => Cleared("1-6"), ShopItemKind.Gems, 200);
            Add(2, "story1", "Read a hero story", 1, () => S.readStories.Count, ShopItemKind.BondTreat, 2);
            Add(2, "hearts10", "Give 10 hearts at the lodge", 10, () => S.heartsEver, ShopItemKind.SkillScroll, 2);
            Add(2, "move1", "Level up a move", 1, MovesLevelled, ShopItemKind.Gold, 5000);
            Add(3, "clear22", "Clear stage 2-2", 1, () => Cleared("2-2"), ShopItemKind.Gems, 200);
            Add(3, "asc1", "Ascend a hero once", 1, MaxAscension, ShopItemKind.Totem3, 10);
            Add(3, "forge1", "Forge a weapon in the Armory", 1, () => WeeklyQuests.Lifetime("forge"), ShopItemKind.FangCrystal, 2);
            Add(3, "daily3", "Claim 3 daily missions", 3, () => WeeklyQuests.Lifetime("dailyclaims"), ShopItemKind.SummonTicket, 1);
            Add(4, "clear24", "Clear stage 2-4", 1, () => Cleared("2-4"), ShopItemKind.Gems, 250);
            Add(4, "tower5", "Reach floor 5 of the Starlit Ascent", 5, () => TowerFloor("starlit"), ShopItemKind.StaminaDrink, 2);
            Add(4, "lv20", "Raise a hero to level 20", 20, MaxLevel, ShopItemKind.XpTonic, 4);
            Add(4, "dungeon1", "Clear a Dungeon floor", 1, () => WeeklyQuests.Lifetime("dungeon"), ShopItemKind.Gold, 5000);
            Add(5, "clear26", "Clear stage 2-6", 1, () => Cleared("2-6"), ShopItemKind.Gems, 300);
            Add(5, "login5", "Log in on 5 days", 5, () => S.loginsEver, ShopItemKind.SummonTicket, 1);
            Add(5, "power7k", "Reach 7,000 team power", 7000, Game.TeamPower, ShopItemKind.Totem3, 10);
            Add(5, "bond2", "Reach Bond 2 with any hero", 2, MaxBond, ShopItemKind.BondTreat, 2);
            Add(6, "clear33", "Clear stage 3-3", 1, () => Cleared("3-3"), ShopItemKind.Gems, 300);
            Add(6, "event3", "Clear 3 event missions", 3, EventClears, ShopItemKind.SummonTicket, 1);
            Add(6, "five25", "Raise five heroes to level 25", 5, () => CountAtLevel(25), ShopItemKind.Gold, 8000);
            Add(6, "story3", "Read 3 hero stories", 3, () => S.readStories.Count, ShopItemKind.SkillScroll, 3);
            Add(7, "clear36", "Clear stage 3-6", 1, () => Cleared("3-6"), ShopItemKind.Gems, 400);
            Add(7, "asc3", "Ascend a hero to rank 3", 3, MaxAscension, ShopItemKind.Totem4, 5);
            Add(7, "tower10", "Reach floor 10 of the Starlit Ascent", 10, () => TowerFloor("starlit"), ShopItemKind.SummonTicket, 1);
            Add(7, "power10k", "Reach 10,000 team power", 10000, Game.TeamPower, ShopItemKind.FangCrystal, 3);
            return all;
        }

        static void Add(int day, string id, string text, int goal, Func<int> progress, ShopItemKind kind, int amount)
        {
            all.Add(new Mission { day = day, id = id, text = text, goal = goal, progress = progress, kind = kind, amount = amount });
        }

        /// <summary>The path opens with Level up (after stage 1-1), and its day count starts the first time it's seen.</summary>
        public static bool Available { get { return S != null && Unlocks.Has(Feature.LevelUp) && (!S.pathFinal || ClaimedCount() < All().Count); } }

        public static void Start()
        {
            if (string.IsNullOrEmpty(S.pathStart)) { S.pathStart = Game.Today; Game.Commit(); }
        }

        /// <summary>How many days are open (1 to 7).</summary>
        public static int DaysOpen()
        {
            if (string.IsNullOrEmpty(S.pathStart)) return 1;
            DateTime start, today;
            if (!DateTime.TryParse(S.pathStart, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out start) || !DateTime.TryParse(Game.Today, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out today)) return 1;
            return Mathf.Clamp((int)(today.Date - start.Date).TotalDays + 1, 1, Days);
        }

        public static int Progress(Mission m) { return Mathf.Min(m.goal, Mathf.Max(0, m.progress())); }
        public static bool Done(Mission m) { return Progress(m) >= m.goal; }
        public static bool Claimed(Mission m) { return S.pathClaimed.Contains(m.id); }
        public static bool CanClaim(Mission m) { return m.day <= DaysOpen() && Done(m) && !Claimed(m); }
        /// <summary>Claimed missions still on the Path (claims of missions retired in the 24 Dec rebalance don't count).</summary>
        public static int ClaimedCount() { int n = 0; foreach (var m in All()) if (S.pathClaimed.Contains(m.id)) n++; return n; }

        /// <summary>Missions ready to claim right now (the Home badge).</summary>
        public static int Claimable()
        {
            if (!Available) return 0;
            int n = 0;
            foreach (var m in All()) if (CanClaim(m)) n++;
            if (FinalReady) n++;
            return n;
        }

        public static string Claim(Mission m)
        {
            if (!CanClaim(m)) return null;
            S.pathClaimed.Add(m.id);
            var got = Shop.Grant(new ShopItem { kind = m.kind, amount = m.amount, displayName = m.kind.ToString() }, Game.DB.ActiveEvent);
            Game.Commit();
            return got;
        }

        public static bool FinalReady { get { return !S.pathFinal && ClaimedCount() >= FinalNeeded; } }

        /// <summary>The path's last reward: a 4-Star Selector. The path then closes.</summary>
        public static string ClaimFinal()
        {
            if (!FinalReady) return null;
            S.pathFinal = true;
            S.selectors4++;
            Game.Commit();
            return "+1 4-Star Selector. Use it in Account > Inventory";
        }

        public static string RewardText(Mission m) { return EventSys.RewardText(null, m.kind, m.amount); }
    }
}
