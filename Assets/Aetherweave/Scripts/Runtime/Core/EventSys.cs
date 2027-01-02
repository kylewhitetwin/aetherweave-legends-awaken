using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Event rules: unlocking and starting missions, rewards, the event store and the mini-game.</summary>
    public static class EventSys
    {
        public static EventSave Save(EventData e)
        {
            foreach (var s in Game.Save.events) if (s.id == e.id) return s;
            var n = new EventSave { id = e.id };
            Game.Save.events.Add(n);
            return n;
        }

        public static int Currency(EventData e) { return e == null ? 0 : Save(e).currency; }

        public static bool Cleared(EventData e, EventMission m) { return m != null && Save(e).cleared.Contains(m.id); }

        /// <summary>False before the event's first day (EventData.startDate; TEST MODE opens it) and while it waits for a campaign stage (needStage).</summary>
        public static bool Open(EventData e) { return e != null && !Early(e) && (string.IsNullOrEmpty(e.needStage) || Game.Stars(e.needStage) > 0); }

        static bool Early(EventData e) { return !TestMode.On && GachaConfig.Before(e.startDate); }

        /// <summary>When a shut event opens: "Opens on 21 January" or "Opens after stage 4-3".</summary>
        public static string Opens(EventData e)
        {
            DateTime day;
            if (Early(e) && DateTime.TryParse(e.startDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out day))
                return "Opens on " + day.Day + " " + day.ToString("MMMM", System.Globalization.CultureInfo.InvariantCulture);
            return "Opens after stage " + e.needStage;
        }

        public static bool Unlocked(EventData e, EventMission m)
        {
            if (!Open(e)) return false;
            int i = e.missions.IndexOf(m);
            if (i <= 0 || TestMode.On) return true;
            return Cleared(e, e.missions[i - 1]) && (!m.afterGame || GameHeard(e));
        }

        /// <summary>Rounds of the event's game after which its next scene opens anyway.</summary>
        public const int Tries = 3;

        /// <summary>The event's game was finished once, or tried often enough.</summary>
        public static bool GameHeard(EventData e) { var s = Save(e); return s.miniDone || s.miniPlays >= Tries; }

        /// <summary>The scene that waits for the event's game and hasn't been seen yet, else null.</summary>
        public static EventMission WaitingStory(EventData e)
        {
            foreach (var m in e.missions) if (m != null && m.afterGame && !Cleared(e, m)) return m;
            return null;
        }

        public static int ClearedCount(EventData e)
        {
            int n = 0;
            foreach (var m in e.missions) if (m != null && Cleared(e, m)) n++;
            return n;
        }

        public static int Cost(EventMission m) { return m.kind == EventMissionKind.Story ? 0 : m.staminaCost; }

        /// <summary>Starts a mission. Story missions play at once; battles spend stamina first.</summary>
        public static void Start(EventData e, EventMission m)
        {
            if (!Open(e)) { GameRoot.I.Toast(Opens(e)); return; }
            if (!Unlocked(e, m)) { GameRoot.I.Toast(m.afterGame ? "Play " + e.miniGameName + " first" : "Clear the previous mission first"); return; }
            GameRoot.I.CloseAllModals();
            if (m.kind == EventMissionKind.Story)
            {
                if (m.scene == null) { MarkCleared(e, m); return; }
                GameRoot.I.Story.Play(m.scene, () => { MarkCleared(e, m); GameRoot.I.RefreshScreen(); }, -1, null, e.displayName);
                return;
            }
            if (m.stage == null) { GameRoot.I.Toast("This mission has no battle set up (Event Lab)"); return; }
            if (Game.Team().Count == 0) { GameRoot.I.Toast("Add heroes to your team first"); return; }
            if (!Account.Spend(Cost(m))) { StaminaUI.ShowRefill("You need " + Cost(m) + " stamina for this mission."); return; }
            var req = new BattleRequest { stage = m.stage, ev = e, mission = m };
            string key = "ev:" + e.id + ":" + m.id;
            if (m.stage.introScene != null && !Game.Save.seenIntros.Contains(key))
            {
                Game.Save.seenIntros.Add(key); Game.Commit();
                GameRoot.I.Story.Play(m.stage.introScene, () => GameRoot.I.Navigate(ScreenId.Battle, req), -1, null, e.displayName);
            }
            else GameRoot.I.Navigate(ScreenId.Battle, req);
        }

        static void MarkCleared(EventData e, EventMission m)
        {
            var s = Save(e);
            if (!s.cleared.Contains(m.id)) s.cleared.Add(m.id);
            // a scene's own reward, once
            if ((m.firstClearGems > 0 || m.firstClearTickets > 0) && !s.firstClaimed.Contains(m.id))
            {
                s.firstClaimed.Add(m.id);
                Game.Save.gems += m.firstClearGems; Game.Save.tickets += m.firstClearTickets;
                AudioManager.I.Sfx("coin");
                GameRoot.I.Toast((m.firstClearGems > 0 ? "+" + m.firstClearGems + " Aether Gems" : "") + (m.firstClearTickets > 0 ? "  +" + m.firstClearTickets + " Summon Tickets" : ""));
            }
            Game.Commit();
        }

        /// <summary>Event currency for every Plume Snatcher caught or heart freed, every win.</summary>
        public const int SnatcherReward = 3;

        /// <summary>An event's bosses are its trials: they drop seeds for the Chinampa Fields (Kyle, 31 Dec).</summary>
        public static bool DropsSeeds(EventMission m) { return m != null && m.kind == EventMissionKind.Trial; }

        /// <summary>Grants mission rewards after a win and returns lines describing them.</summary>
        public static List<string> Win(EventData e, EventMission m, BattleEngine fight = null)
        {
            var lines = new List<string>();
            var s = Save(e);
            if (fight != null)
            {
                int goals = EventGoals.Claim(e, m, EventGoals.Check(m, fight));
                if (goals > 0 && m.goalReward > 0) lines.Add("<color=#ffc54a>" + goals + (goals == 1 ? " new goal" : " new goals") + "</color>  " + e.currencyName + "s  <b>+" + goals * m.goalReward + "</b>");
                if (fight.Freed > 0) { int back = fight.Freed * SnatcherReward; s.currency += back; lines.Add((fight.Freed == 1 ? "A heart" : fight.Freed + " hearts") + " freed: " + e.currencyName + "s  <b>+" + back + "</b>"); }
                if (fight.Caught > 0) { int back = fight.Caught * SnatcherReward; s.currency += back; lines.Add((fight.Caught == 1 ? "A Snatcher" : fight.Caught + " Snatchers") + " caught: " + e.currencyName + "s  <b>+" + back + "</b>"); }
            }
            if (m.currencyReward > 0) { s.currency += m.currencyReward; lines.Add(e.currencyName + "s  <b>+" + m.currencyReward + "</b>"); }
            if (DropsSeeds(m)) { var seeds = Farm.EventBossSeeds(1); if (seeds != null) lines.Add("<color=#9fe08a>" + seeds + "</color>"); }
            if (!s.cleared.Contains(m.id)) s.cleared.Add(m.id);
            if (!s.firstClaimed.Contains(m.id))
            {
                s.firstClaimed.Add(m.id);
                if (m.firstClearTickets > 0) { Game.Save.tickets += m.firstClearTickets; lines.Add("Summon Tickets  <b>+" + m.firstClearTickets + "</b>  <color=#ffc54a>(first clear)</color>"); }
                if (m.firstClearGems > 0) { Game.Save.gems += m.firstClearGems; lines.Add("Aether Gems  <b>+" + m.firstClearGems + "</b>  <color=#ffc54a>(first clear)</color>"); }
            }
            Game.Commit();
            return lines;
        }

        // ---------- skip ----------

        public static bool CanSkip(EventData e, EventMission m)
        {
            return m != null && m.canSkip && m.kind != EventMissionKind.Story && m.stage != null && Cleared(e, m);
        }

        /// <summary>How many skips the current stamina pays for.</summary>
        public static int MaxSkips(EventMission m)
        {
            int cost = Mathf.Max(1, Cost(m));
            return Account.Stamina / cost;
        }

        /// <summary>Skips a cleared mission several times: spends the stamina and gives the repeatable rewards (currency, gold, hero EXP) at once.</summary>
        public static List<string> Skip(EventData e, EventMission m, int times)
        {
            var lines = new List<string>();
            if (!CanSkip(e, m) || times <= 0) return lines;
            if (!Account.Spend(Cost(m) * times)) return lines;
            var cfg = Game.DB.battle;
            int cur = m.currencyReward * times;
            int gold = (cfg.goldBase + m.stage.level * cfg.goldPerLevel) * times;
            int xp = (cfg.xpRewardBase + m.stage.level * cfg.xpRewardPerLevel) * times;
            Save(e).currency += cur;
            Game.Save.gold += gold;
            var levelled = new List<string>();
            foreach (var c in Game.Team())
            {
                var h = Game.Owned(c.id);
                if (h == null) continue;
                int before = h.level;
                Game.AddXp(h, xp);
                if (h.level > before) levelled.Add(c.ShortName + " " + h.level);
            }
            Game.Commit();
            if (cur > 0) lines.Add(e.currencyName + "s  <b>+" + cur + "</b>");
            lines.Add("Beans  <b>+" + gold.ToString("N0") + "</b>");
            lines.Add("Hero EXP  <b>+" + xp.ToString("N0") + "</b> each (team)");
            if (DropsSeeds(m)) { var seeds = Farm.EventBossSeeds(times); if (seeds != null) lines.Add("<color=#9fe08a>" + seeds + "</color>"); }
            if (levelled.Count > 0) lines.Add("<color=#35c48d>Level up: " + string.Join(", ", levelled.ToArray()) + "</color>");
            return lines;
        }

        public static EventMission Next(EventData e, EventMission m)
        {
            int i = e.missions.IndexOf(m);
            return i >= 0 && i + 1 < e.missions.Count ? e.missions[i + 1] : null;
        }

        // ---------- store ----------

        public static int Bought(EventData e, ShopItem i)
        {
            foreach (var p in Save(e).bought) if (p.id == i.id) return p.count;
            return 0;
        }

        public static int Left(EventData e, ShopItem i)
        {
            if (i.lifetimeLimit <= 0) return -1;
            return Mathf.Max(0, i.lifetimeLimit - Bought(e, i));
        }

        public static string Buy(EventData e, ShopItem i)
        {
            var s = Save(e);
            if (Left(e, i) == 0 || s.currency < i.price) return null;
            s.currency -= i.price;
            PurchaseCount pc = null;
            foreach (var p in s.bought) if (p.id == i.id) pc = p;
            if (pc == null) { pc = new PurchaseCount { id = i.id }; s.bought.Add(pc); }
            pc.count++;
            string got = Shop.Grant(i, e);
            Game.Commit();
            return got;
        }

        // ---------- mini-game ----------

        /// <summary>Records a score and claims any new milestone rewards. Returns the reward lines.</summary>
        public static List<string> SubmitScore(EventData e, int score, bool finished = false)
        {
            if (GameLab.On) return new List<string>();   // the lab keeps nothing
            var s = Save(e);
            s.miniPlays++; if (finished) s.miniDone = true;
            if (score > s.bestScore) s.bestScore = score;
            var lines = new List<string>();
            foreach (var r in e.miniGameRewards)
            {
                if (r == null || r.level > 0 || score < r.score || s.miniClaimed.Contains(r.score)) continue;
                s.miniClaimed.Add(r.score);
                lines.Add(Shop.Grant(new ShopItem { kind = r.kind, amount = r.amount, displayName = r.kind.ToString() }, e));
            }
            Game.Commit();
            return lines;
        }

        // a game with levels (Fast Water)

        public static bool LevelOpen(EventData e, int level) { return level <= 0 || TestMode.On || Save(e).miniLevel >= level; }
        public static int LevelBest(EventData e, int level) { var b = Save(e).miniBest; return b != null && level < b.Count ? b[level] : 0; }
        /// <summary>How a level's prize is remembered among the claimed scores.</summary>
        static int PrizeCode(int level, bool clean) { return 1000 + level * 10 + (clean ? 1 : 0); }
        public static bool PrizeTaken(EventData e, int level, bool clean) { return Save(e).miniClaimed.Contains(PrizeCode(level, clean)); }

        /// <summary>What a level pays, in words: for finishing it, or for finishing it cleanly.</summary>
        public static string PrizeText(EventData e, int level, bool clean)
        {
            var l = new List<string>();
            foreach (var r in e.miniGameRewards) if (r != null && r.level == level + 1 && r.clean == clean) l.Add(RewardText(e, r.kind, r.amount));
            return string.Join(" + ", l.ToArray());
        }

        /// <summary>Records a run on a level (0 to 2): its best score, the next level opened, and its prizes once each. Returns the prize lines.</summary>
        public static List<string> SubmitRun(EventData e, int level, int score, bool finished, bool clean)
        {
            if (GameLab.On) return new List<string>();
            var s = Save(e);
            if (s.miniBest == null) s.miniBest = new List<int>();
            while (s.miniBest.Count <= level) s.miniBest.Add(0);
            s.miniBest[level] = Mathf.Max(s.miniBest[level], score);
            if (finished) s.miniLevel = Mathf.Max(s.miniLevel, level + 1);
            var lines = SubmitScore(e, score, finished);
            if (finished)
                foreach (var hard in new[] { false, true })
                {
                    if ((hard && !clean) || PrizeTaken(e, level, hard)) continue;
                    s.miniClaimed.Add(PrizeCode(level, hard));
                    foreach (var r in e.miniGameRewards)
                        if (r != null && r.level == level + 1 && r.clean == hard) lines.Add(Shop.Grant(new ShopItem { kind = r.kind, amount = r.amount, displayName = r.kind.ToString() }, e));
                }
            Game.Commit();
            return lines;
        }

        public static string RewardText(EventData e, ShopItemKind kind, int amount)
        {
            switch (kind)
            {
                case ShopItemKind.EventCurrency: return amount + " " + (e != null ? e.currencyName : "event coin") + "s";
                case ShopItemKind.Gems: return amount + " Aether Gems";
                case ShopItemKind.Gold: return amount.ToString("N0") + " beans";
                case ShopItemKind.SummonTicket: return amount + " Summon Ticket" + (amount > 1 ? "s" : "");
                case ShopItemKind.XpTonic: return amount + " Atole";
                case ShopItemKind.FarmSeeds: return amount + " seeds";
                case ShopItemKind.RareSeeds: return amount + " rare seed" + (amount > 1 ? "s" : "");
                case ShopItemKind.BondTreat: return amount + " Honey Treat" + (amount > 1 ? "s" : "");
                case ShopItemKind.StaminaDrink: return amount + " Stamina Drink" + (amount > 1 ? "s" : "");
                case ShopItemKind.Selector: return amount + " 5-Star Selector";
                case ShopItemKind.Selector4: return amount + " 4-Star Selector";
                case ShopItemKind.FangCrystal: return amount + " Fang Crystal" + (amount > 1 ? "s" : "");
                case ShopItemKind.Moonglint: return amount + " Moonglints";
                case ShopItemKind.Costume: return "A costume";
                case ShopItemKind.Totem3: return amount + " Bronze Totem" + (amount > 1 ? "s" : "");
                case ShopItemKind.Totem4: return amount + " Silver Totem" + (amount > 1 ? "s" : "");
                case ShopItemKind.Totem5: return amount + " Gold Totem" + (amount > 1 ? "s" : "");
                case ShopItemKind.SkillScroll: return amount + (amount > 1 ? " Painted Codices" : " Painted Codex");
                case ShopItemKind.ElderTome: return amount + (amount > 1 ? " Old Codices" : " Old Codex");
            }
            return amount + " " + kind;
        }
    }
}
