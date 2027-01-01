using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Tower rules: progress, team requirements, starting floors and first-clear rewards.</summary>
    public static class TowerSys
    {
        public static TowerSave Save(TowerData t)
        {
            foreach (var s in Game.Save.towers) if (s.id == t.id) return s;
            var n = new TowerSave { id = t.id };
            Game.Save.towers.Add(n);
            return n;
        }

        public static int Cleared(TowerData t) { return Mathf.Min(Save(t).cleared, t.floors.Count); }

        public static bool Unlocked(TowerData t, int floor) { return TestMode.On || floor <= Cleared(t); }

        /// <summary>Whether winning this floor pays beans and hero EXP: the first clear only, so no floor is worth farming (Kyle, 31 Dec). Ask before Win.</summary>
        public static bool Pays(TowerData t, int floor) { return floor == Cleared(t); }

        /// <summary>Checks the current team against a floor. Returns null when it is allowed, otherwise the reason.</summary>
        public static string TeamProblem(TowerData t, int floor)
        {
            if (floor < 0 || floor >= t.floors.Count) return "No such floor";
            var team = Game.Team();
            if (team.Count == 0) return "Your team is empty";
            var f = t.floors[floor];
            var bad = new List<string>();
            foreach (var c in team) if (!t.Allows(c, f)) bad.Add(c.ShortName);
            if (bad.Count > 0) return t.RuleText(f) + ". Swap out " + string.Join(", ", bad.ToArray()) + ".";
            return null;
        }

        public static void Start(TowerData t, int floor)
        {
            if (!Unlocked(t, floor)) { GameRoot.I.Toast("Clear the floor below first"); return; }
            string why = TeamProblem(t, floor);
            if (why != null) { GameRoot.I.Toast(why); return; }
            var f = t.floors[floor];
            if (f.stage == null) { GameRoot.I.Toast("This floor has no battle set up (Event Lab > Towers)"); return; }
            GameRoot.I.CloseAllModals();
            GameRoot.I.Navigate(ScreenId.Battle, new BattleRequest { stage = f.stage, tower = t, floor = floor });
        }

        public static List<string> Win(TowerData t, int floor)
        {
            var lines = new List<string>();
            var s = Save(t);
            if (floor == s.cleared)
            {
                s.cleared = floor + 1;
                WeeklyQuests.Count("tower");
                foreach (var r in t.floors[floor].rewards)
                {
                    if (r == null) continue;
                    var got = Shop.Grant(new ShopItem { kind = r.kind, amount = r.amount, displayName = r.kind.ToString() }, Game.DB.ActiveEvent);
                    if (got != null) lines.Add(got);
                }
            }
            else lines.Add("<color=#cbb99e>Already cleared: prizes, beans and EXP are for the first clear.</color>");
            Game.Commit();
            return lines;
        }

        public static string RewardsText(TowerFloor f)
        {
            var l = new List<string>();
            foreach (var r in f.rewards) if (r != null) l.Add(EventSys.RewardText(null, r.kind, r.amount));
            return string.Join("  ·  ", l.ToArray());
        }
    }
}
