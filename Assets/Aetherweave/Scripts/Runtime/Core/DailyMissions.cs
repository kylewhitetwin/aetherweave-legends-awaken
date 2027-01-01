using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Three daily missions on the Events hub (log in, win battles, spend stamina; a story mission until events open), each worth Aether Gems and cacao beans.
    /// They reset at midnight. Progress is read from the save's running totals (battles won, stamina spent),
    /// measured from where they stood when the day began, so no other code has to report to this.
    /// </summary>
    public static class DailyMissions
    {
        public class Mission
        {
            public string id, title, go;
            public int goal;
            public Func<int> count;
            public ScreenId target;
        }

        static SaveData S { get { return Game.Save; } }
        static BattleConfig Cfg { get { return Game.DB.battle; } }

        /// <summary>Starts a new day's missions when the date has changed.</summary>
        public static void Tick()
        {
            if (S == null || S.missionDate == Game.Today) return;
            S.missionDate = Game.Today;
            S.missionWinsStart = S.battlesWon;
            S.missionStaminaStart = S.staminaSpent;
            S.missionClearsStart = S.cleared.Count;
            S.missionClaimed.Clear();
            Game.Commit();
        }

        public static List<Mission> All
        {
            get
            {
                Tick();
                return new List<Mission>
                {
                    new Mission { id = "login", title = "Log in", goal = 1, count = () => 1, target = ScreenId.Home },
                    new Mission { id = "wins", title = "Win " + Cfg.missionWins + " battles", goal = Cfg.missionWins, count = () => S.battlesWon - S.missionWinsStart, target = ScreenId.Campaign },
                    // only events use stamina, so until they open it is a story mission instead (Kyle, 31 Dec). One id: it can be claimed once a day
                    Unlocks.Has(Feature.Events)
                        ? new Mission { id = "stamina", title = "Spend " + Cfg.missionStamina + " stamina", goal = Cfg.missionStamina, count = () => S.staminaSpent - S.missionStaminaStart, target = ScreenId.Events }
                        : new Mission { id = "stamina", title = "Clear 1 new story mission", goal = 1, count = () => S.cleared.Count - S.missionClearsStart, target = ScreenId.Campaign },
                };
            }
        }

        public static int Reward { get { return Cfg.missionGems; } }
        /// <summary>Beans for each mission today: they grow with the chapter the story has reached.</summary>
        public static int Beans
        {
            get
            {
                foreach (var st in Game.DB.stages) if (st != null && st.InCampaign && !S.cleared.Contains(st.id)) return BeansIn(st.chapter);
                return Cfg.missionBeans;
            }
        }

        /// <summary>Beans for a mission with the story in this chapter (0 = Chapter I): missionBeansStart, rising evenly to missionBeans in Act 1's last.</summary>
        public static int BeansIn(int chapter)
        {
            return Mathf.RoundToInt(Mathf.Lerp(Cfg.missionBeansStart, Cfg.missionBeans, chapter / (float)(BeyondShop.Chapters - 1)));
        }

        public static int Progress(Mission m) { return Mathf.Clamp(m.count(), 0, m.goal); }
        public static bool Done(Mission m) { return Progress(m) >= m.goal; }
        public static bool Claimed(Mission m) { return S.missionClaimed.Contains(m.id); }

        /// <summary>Pays a finished mission's gems and beans once.</summary>
        public static bool Claim(Mission m)
        {
            if (!Done(m) || Claimed(m)) return false;
            S.gems += Reward; S.gold += Beans;
            S.missionClaimed.Add(m.id);
            WeeklyQuests.Count("dailyclaims");   // each daily claimed adds Weekly Points
            bool all = true; foreach (var x in All) if (!S.missionClaimed.Contains(x.id)) all = false;
            if (all) WeeklyQuests.Count("dailyall");
            Game.Commit();
            return true;
        }

        /// <summary>Missions finished but not yet claimed (for the Events tab's red dot).</summary>
        public static int Claimable
        {
            get
            {
                if (S == null || Game.DB == null || Game.DB.battle == null) return 0;
                int n = 0;
                foreach (var m in All) if (Done(m) && !Claimed(m)) n++;
                return n;
            }
        }

        /// <summary>Time until the missions reset, as "7h 12m".</summary>
        public static string ResetsIn
        {
            get
            {
                var left = DateTime.Today.AddDays(1) - DateTime.Now;
                return (int)left.TotalHours + "h " + left.Minutes.ToString("00") + "m";
            }
        }
    }
}
