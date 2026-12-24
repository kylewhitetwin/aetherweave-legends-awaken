using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Weekly Quests (owner, 23 Dec): a set of quests that resets every Monday at local midnight. Each finished quest
    /// gives Weekly Points, and every daily mission claimed this week adds 2 more; chests open on a points track at
    /// 20 / 40 / 60 / 80 / 100. Rewards are a balanced mix: about 500 gems and a Summon Ticket a week, plus materials.
    ///
    /// Progress is read from lifetime counters (the save's own totals, and <see cref="Count"/> for the rest), measured
    /// from where they stood when the week began, as the daily missions do.
    /// </summary>
    public static class WeeklyQuests
    {
        public class Quest
        {
            public string id, title, stat;
            public int goal, points;
            public ScreenId target;
        }

        public class Chest
        {
            public int points;
            public ShopItem[] rewards;
        }

        static SaveData S { get { return Game.Save; } }

        public const int PointsPerDaily = 2;

        // ---------- the counters ----------

        /// <summary>Adds to a lifetime counter (hero levels, skill levels, forges, dungeon floors and so on).</summary>
        public static void Count(string key, int n = 1)
        {
            if (S == null || n <= 0) return;
            Tick();   // a new week notes its starting counts before this one is added
            if (S.stats == null) S.stats = new List<PurchaseCount>();
            foreach (var p in S.stats) if (p.id == key) { p.count += n; return; }
            S.stats.Add(new PurchaseCount { id = key, count = n });
        }

        static int Stat(string key)
        {
            if (S.stats == null) return 0;
            foreach (var p in S.stats) if (p.id == key) return p.count;
            return 0;
        }

        /// <summary>A counter's lifetime value: the save's own totals where it keeps them, else the stats list.</summary>
        public static int Lifetime(string key)
        {
            switch (key)
            {
                case "wins": return S.battlesWon;
                case "stamina": return S.staminaSpent;
                case "summons": return S.summons + Stat("wsummon");
                case "hearts": return S.heartsEver;
                case "stories": return S.readStories != null ? S.readStories.Count : 0;
                case "grow": return Stat("ascend") + Stat("forge");
                default: return Stat(key);
            }
        }

        static readonly string[] Tracked = { "wins", "stamina", "summons", "hearts", "stories", "grow", "dungeon", "tower", "herolv", "skill", "gift", "dailyall", "dailyclaims" };

        // ---------- the week ----------

        /// <summary>The Monday the current week began on, as yyyy-MM-dd.</summary>
        public static string WeekOf(DateTime d)
        {
            int back = ((int)d.DayOfWeek + 6) % 7;   // Monday 0 ... Sunday 6
            return d.Date.AddDays(-back).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Starts a new week when Monday has come round: notes every counter and clears the chests.</summary>
        public static void Tick()
        {
            if (S == null) return;
            string wk = WeekOf(Game.Clock);
            if (S.weekStart == wk) return;
            S.weekStart = wk;
            if (S.weekBase == null) S.weekBase = new List<PurchaseCount>();
            S.weekBase.Clear();
            foreach (var k in Tracked) S.weekBase.Add(new PurchaseCount { id = k, count = Lifetime(k) });
            if (S.weekClaimed == null) S.weekClaimed = new List<int>();
            S.weekClaimed.Clear();
            Game.Commit();
        }

        static int ThisWeek(string key)
        {
            int start = 0;
            if (S.weekBase != null) foreach (var p in S.weekBase) if (p.id == key) { start = p.count; break; }
            return Mathf.Max(0, Lifetime(key) - start);
        }

        public static List<Quest> All
        {
            get
            {
                Tick();
                return new List<Quest>
                {
                    new Quest { id = "wins",     stat = "wins",     goal = 30,  points = 15, title = "Win 30 battles",                         target = ScreenId.Campaign },
                    new Quest { id = "stamina",  stat = "stamina",  goal = 400, points = 10, title = "Spend 400 stamina",                      target = ScreenId.Campaign },
                    new Quest { id = "dailyall", stat = "dailyall", goal = 5,   points = 15, title = "Finish every daily mission on 5 days",   target = ScreenId.Home },
                    new Quest { id = "dungeon",  stat = "dungeon",  goal = 3,   points = 10, title = "Clear 3 Dungeon floors",                 target = ScreenId.Dungeon },
                    new Quest { id = "tower",    stat = "tower",    goal = 2,   points = 10, title = "Climb 2 Tower floors",                   target = ScreenId.Tower },
                    new Quest { id = "herolv",   stat = "herolv",   goal = 10,  points = 10, title = "Gain 10 hero levels",                    target = ScreenId.Heroes },
                    new Quest { id = "skill",    stat = "skill",    goal = 3,   points = 10, title = "Level up a move 3 times",                target = ScreenId.Heroes },
                    new Quest { id = "grow",     stat = "grow",     goal = 2,   points = 10, title = "Ascend a hero or forge a weapon twice",  target = ScreenId.Heroes },
                    new Quest { id = "summons",  stat = "summons",  goal = 10,  points = 10, title = "Summon 10 times",                        target = ScreenId.Summon },
                    new Quest { id = "hearts",   stat = "hearts",   goal = 15,  points = 10, title = "Give 15 hearts in the lodge",            target = ScreenId.Interact },
                    new Quest { id = "gift",     stat = "gift",     goal = 1,   points = 5,  title = "Give a hero a gift",                     target = ScreenId.Interact },
                    new Quest { id = "stories",  stat = "stories",  goal = 2,   points = 5,  title = "Read 2 stories",                         target = ScreenId.Heroes },
                };
            }
        }

        public static int Progress(Quest q) { return Mathf.Clamp(ThisWeek(q.stat), 0, q.goal); }
        public static bool Done(Quest q) { return Progress(q) >= q.goal; }

        /// <summary>Daily missions claimed this week (each worth <see cref="PointsPerDaily"/> points).</summary>
        public static int DailyClaims { get { Tick(); return ThisWeek("dailyclaims"); } }

        /// <summary>This week's Weekly Points: finished quests plus daily missions claimed.</summary>
        public static int Points
        {
            get
            {
                if (S == null || Game.DB == null) return 0;
                int p = DailyClaims * PointsPerDaily;
                foreach (var q in All) if (Done(q)) p += q.points;
                return p;
            }
        }

        public const int MaxPoints = 100;

        static ShopItem It(ShopItemKind k, int n) { return new ShopItem { kind = k, amount = n, displayName = k.ToString() }; }

        /// <summary>The five chests: about 500 gems and one Summon Ticket in all, with a spread of materials.</summary>
        public static readonly Chest[] Chests =
        {
            new Chest { points = 20,  rewards = new[] { It(ShopItemKind.Gems, 50),  It(ShopItemKind.Gold, 10000), It(ShopItemKind.SkillScroll, 2) } },
            new Chest { points = 40,  rewards = new[] { It(ShopItemKind.Gems, 100), It(ShopItemKind.BondTreat, 2), It(ShopItemKind.StaminaDrink, 1) } },
            new Chest { points = 60,  rewards = new[] { It(ShopItemKind.Gems, 150), It(ShopItemKind.ElderTome, 1), It(ShopItemKind.Totem3, 10) } },
            new Chest { points = 80,  rewards = new[] { It(ShopItemKind.Gems, 100), It(ShopItemKind.Gold, 15000), It(ShopItemKind.SkillScroll, 3) } },
            new Chest { points = 100, rewards = new[] { It(ShopItemKind.Gems, 100), It(ShopItemKind.SummonTicket, 1), It(ShopItemKind.Totem4, 5) } },
        };

        public static bool Claimed(int i) { Tick(); return S.weekClaimed != null && S.weekClaimed.Contains(i); }
        public static bool CanClaim(int i) { return i >= 0 && i < Chests.Length && !Claimed(i) && Points >= Chests[i].points; }

        /// <summary>Opens a chest. Returns the lines to show, or null.</summary>
        public static List<string> Claim(int i)
        {
            if (!CanClaim(i)) return null;
            var lines = new List<string>();
            foreach (var r in Chests[i].rewards) { var got = Shop.Grant(r, null); if (!string.IsNullOrEmpty(got)) lines.Add(got); }
            S.weekClaimed.Add(i);
            Game.Commit();
            return lines;
        }

        /// <summary>Chests ready to open (the Codex's red dot).</summary>
        public static int Claimable
        {
            get
            {
                if (S == null || Game.DB == null || Game.DB.battle == null) return 0;
                int n = 0;
                for (int i = 0; i < Chests.Length; i++) if (CanClaim(i)) n++;
                return n;
            }
        }

        /// <summary>Time until Monday's reset, as "3d 7h".</summary>
        public static string ResetsIn
        {
            get
            {
                var now = Game.Clock;
                var monday = DateTime.ParseExact(WeekOf(now), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).AddDays(7);
                var left = monday - now;
                return left.Days > 0 ? left.Days + "d " + left.Hours + "h" : left.Hours + "h " + left.Minutes.ToString("00") + "m";
            }
        }
    }
}
