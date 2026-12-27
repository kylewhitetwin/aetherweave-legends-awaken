using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The three goals of an event's fight (Kyle, 27 Dec 2026: "Win, no knockouts, and a special goal"). Each pays event
    /// currency once. The third one is EventMission.goal, a short rule the Event Lab writes:
    ///   element:ember     a hero of that element in the team          hero:tezca       that hero (any of his cards)
    ///   without:Healer    nobody of that class in the team            heroes:4         that many heroes or fewer
    ///   elements:3        that many different elements in the team
    ///   catch:2           beat that many Plume Snatchers              catch:all        none gets away
    ///   free:2            free that many stolen hearts
    ///   skills:3          use that many Skills                        ults:2           that many Ultimates in one round
    ///   rounds:10         win within that many rounds                 health:50        everyone ends above that % of health
    ///   folds:none        no Paper Soldier gets up again        lions:together   both lions fall in one round   disobey:3   disobey that many orders
    /// </summary>
    public static class EventGoals
    {
        public const int Count = 3;
        public static readonly string[] Kinds = { "element", "hero", "without", "heroes", "elements", "catch", "free", "skills", "ults", "rounds", "health", "folds", "lions", "disobey" };

        static bool Split(string goal, out string kind, out string arg, out int n)
        {
            kind = arg = ""; n = 0;
            if (string.IsNullOrEmpty(goal)) return false;
            int i = goal.IndexOf(':');
            if (i <= 0 || i == goal.Length - 1) return false;
            kind = goal.Substring(0, i); arg = goal.Substring(i + 1);
            int.TryParse(arg, out n);
            return true;
        }

        static bool Word<T>(string s, out T v) where T : struct { v = default(T); return !string.IsNullOrEmpty(s) && Enum.TryParse(s, true, out v) && Enum.IsDefined(typeof(T), v); }

        /// <summary>What's wrong with a goal rule, or null (the Event Lab and the checks).</summary>
        public static string Problem(string goal, Func<string, bool> heroExists = null)
        {
            if (string.IsNullOrEmpty(goal)) return null;
            string k, a; int n;
            if (!Split(goal, out k, out a, out n)) return "\"" + goal + "\" isn't a goal: write it like rounds:10";
            Element el; Role ro;
            switch (k)
            {
                case "element": return Word(a, out el) ? null : "\"" + a + "\" isn't an element";
                case "without": return Word(a, out ro) ? null : "\"" + a + "\" isn't a class";
                case "hero": return heroExists == null || heroExists(a) ? null : "there is no hero \"" + a + "\"";
                case "catch": return a == "all" || n > 0 ? null : "catch needs a number, or all";
                case "heroes": return n >= 1 && n <= 4 ? null : "heroes needs 1 to 4";
                case "elements": return n >= 2 && n <= 5 ? null : "elements needs 2 to 5";
                case "health": return n > 0 && n < 100 ? null : "health needs 1 to 99";
                case "skills": case "ults": case "rounds": case "free": case "disobey": return n > 0 ? null : k + " needs a number";
            }
            if (k == "folds") return a == "none" ? null : "write folds:none";
            if (k == "lions") return a == "together" ? null : "write lions:together";
            return "\"" + k + "\" isn't a kind of goal";
        }

        static readonly string[] Numbers = { "no", "one", "two", "three", "four", "five", "six" };
        static string Num(int n) { return n >= 0 && n < Numbers.Length ? Numbers[n] : n.ToString(); }

        /// <summary>The class's name as players see it, from the hero page.</summary>
        static string ClassWord(string a) { Role r; return Word(a, out r) ? ClassInfo.Name(r) : a; }

        /// <summary>The special goal in words, short enough for a star's label.</summary>
        public static string Text(string goal, Func<string, string> heroName = null)
        {
            string k, a; int n;
            if (!Split(goal, out k, out a, out n)) return "";
            switch (k)
            {
                case "element": { Element el; return "Bring " + (Word(a, out el) ? (ElementInfo.Name(el).StartsWith("A") || ElementInfo.Name(el).StartsWith("E") ? "an " : "a ") + ElementInfo.Name(el) : a) + " hero"; }
                case "hero": return "Bring " + (heroName != null ? heroName(a) : a);
                case "without": return "Win without a " + ClassWord(a);
                case "heroes": return n == 1 ? "Bring one hero" : "Bring " + Num(n) + " heroes or fewer";
                case "elements": return "Bring " + Num(n) + " different elements";
                case "catch": return a == "all" ? "Let no Snatcher get away" : n == 1 ? "Catch a Snatcher" : "Catch " + Num(n) + " Snatchers";
                case "free": return n == 1 ? "Free a heart" : "Free " + Num(n) + " hearts";
                case "skills": return n == 1 ? "Use a Skill" : "Use " + Num(n) + " Skills";
                case "ults": return Capital(Num(n)) + (n == 1 ? " Ultimate" : " Ultimates in one round");
                case "folds": return "No soldier gets up again";
                case "lions": return "Beat both lions in one round";
                case "disobey": return n == 1 ? "Disobey an order" : "Disobey " + Num(n) + " orders";
                case "rounds": return "Win within " + n + " rounds";
                case "health": return "Everyone above " + (n == 50 ? "half" : n + "%") + " health";
            }
            return "";
        }

        static string Capital(string s) { return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : s; }

        /// <summary>The words of goal i (0 win, 1 nobody knocked out, 2 the special one).</summary>
        public static string Label(EventMission m, int i)
        {
            return i == 0 ? "Win the fight" : i == 1 ? "Nobody knocked out" : Text(m.goal, id => { var c = Game.DB != null ? Game.DB.Character(id) : null; return c != null ? c.ShortName : id; });
        }

        public static bool Has(EventMission m) { return m != null && m.kind != EventMissionKind.Story && !string.IsNullOrEmpty(m.goal); }

        /// <summary>For a goal about who is in the team: whether this team has it right. Null for a goal the fight decides.</summary>
        public static bool? TeamFits(string goal, List<CharacterData> team)
        {
            string k, a; int n;
            if (!Split(goal, out k, out a, out n) || team == null) return null;
            var t = team.FindAll(c => c != null);
            switch (k)
            {
                case "element": { Element el; return Word(a, out el) && t.Exists(c => c.element == el); }
                case "hero": return t.Exists(c => c.id == a || Game.Card(c.id) == Game.Card(a));
                case "without": { Role r; return Word(a, out r) && !t.Exists(c => c.Class == r); }
                case "heroes": return t.Count > 0 && t.Count <= n;
                case "elements": { var s = new HashSet<Element>(); foreach (var c in t) s.Add(c.element); return s.Count >= n; }
            }
            return null;
        }

        /// <summary>Whether a won fight met the special goal.</summary>
        public static bool Met(string goal, BattleEngine b)
        {
            string k, a; int n;
            if (b == null || !b.won || !Split(goal, out k, out a, out n)) return false;
            var team = new List<CharacterData>();
            foreach (var h in b.heroes) team.Add(h.hero);
            var fits = TeamFits(goal, team);
            if (fits != null) return fits.Value;
            switch (k)
            {
                case "catch": return a == "all" ? b.Escaped == 0 && b.Caught > 0 : b.Caught >= n;
                case "free": return b.Freed >= n;
                case "folds": return b.Refolded == 0;
                case "lions": return b.LionsTogether;
                case "disobey": return b.Disobeyed >= n;
                case "skills": return b.SkillsUsed >= n;
                case "ults": return b.BestUltRound >= n;
                case "rounds": return b.round <= n;
                case "health": return b.heroes.TrueForAll(h => !h.dead && h.HpRatio * 100f > n);
            }
            return false;
        }

        /// <summary>The three goals of a won fight.</summary>
        public static bool[] Check(EventMission m, BattleEngine b)
        {
            return new[] { b.won, b.won && b.heroes.TrueForAll(h => !h.dead), Met(m.goal, b) };
        }

        // ---------- the save: each goal pays once ----------

        static string Key(EventMission m, int i) { return m.id + ":" + i; }
        public static bool Claimed(EventData e, EventMission m, int i) { return EventSys.Save(e).goals.Contains(Key(m, i)); }

        public static int Done(EventData e, EventMission m)
        {
            int n = 0;
            if (Has(m)) for (int i = 0; i < Count; i++) if (Claimed(e, m, i)) n++;
            return n;
        }

        /// <summary>Goals reached and goals there are, in the whole event.</summary>
        public static int Done(EventData e, out int all)
        {
            int n = 0; all = 0;
            foreach (var m in e.missions) if (Has(m)) { all += Count; n += Done(e, m); }
            return n;
        }

        /// <summary>Claims what this win reached for the first time; returns how many goals that was. The caller saves.</summary>
        public static int Claim(EventData e, EventMission m, bool[] met)
        {
            if (!Has(m) || met == null) return 0;
            var s = EventSys.Save(e);
            int n = 0;
            for (int i = 0; i < Count && i < met.Length; i++)
                if (met[i] && !s.goals.Contains(Key(m, i))) { s.goals.Add(Key(m, i)); n++; }
            s.currency += n * m.goalReward;
            return n;
        }
    }
}
