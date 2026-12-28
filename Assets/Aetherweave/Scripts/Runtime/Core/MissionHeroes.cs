using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Heroes who join as a mission's reward (Kyle, 28 Dec): StageData.joins names them, and the first clear brings them, once per
    /// save (SaveData.heroRewards keeps the stages that have paid). The battle's results (BattleOutcome) and a story stage
    /// (CampaignScreen.PlayStory) show who joined with Show (the temple mural, MuralReveal), then a tile on the rewards row. A hero the player
    /// already owns gives his Totems instead, as a duplicate summon does. The starting heroes are the player's from the first
    /// fight; 1-1 only introduces them. A save that had already cleared a stage gets its heroes on load, quietly.
    /// </summary>
    public static class MissionHeroes
    {
        public class Joined
        {
            public CharacterData hero;
            /// <summary>What a duplicate gave ("+10 Totems"), or null when he joins.</summary>
            public string dupLabel;
        }

        /// <summary>The heroes a stage's first clear brings.</summary>
        public static List<CharacterData> For(StageData s)
        {
            var l = new List<CharacterData>();
            if (s == null || s.joins == null || Game.DB == null) return l;
            foreach (var id in s.joins) { var c = Game.DB.Character(id); if (c != null && !l.Contains(c)) l.Add(c); }
            return l;
        }

        /// <summary>The mission card's line ("First clear: Tlachi and Reyn join you"), or null when there is nobody left to join.</summary>
        public static string Line(StageData s)
        {
            if (Game.Save == null || s == null || Game.Save.cleared.Contains(s.id) || Game.Save.heroRewards.Contains(s.id)) return null;
            var names = For(s).ConvertAll(c => c.ShortName);
            if (names.Count == 0) return null;
            string who = names[0];
            for (int i = 1; i < names.Count; i++) who += (i == names.Count - 1 ? " and " : ", ") + names[i];
            return "First clear: " + who + (names.Count == 1 ? " joins you" : " join you");
        }

        /// <summary>Gives a cleared stage's heroes, once. Doesn't commit.</summary>
        public static List<Joined> Grant(StageData s)
        {
            var l = new List<Joined>();
            var save = Game.Save;
            if (s == null || save == null || save.heroRewards.Contains(s.id)) return l;
            var heroes = For(s);
            if (heroes.Count == 0) return l;
            save.heroRewards.Add(s.id);
            foreach (var c in heroes)
            {
                var j = new Joined { hero = c };
                if (Game.Owned(c.id) != null)
                {
                    if (!Game.DB.startingHeroes.Contains(c)) j.dupLabel = Ascension.Duplicate(c);
                }
                else
                {
                    // he joins at level 1 (Kyle, 28 Dec) and takes an empty place in the team
                    if (Game.AddHero(c.id) == null) continue;
                    FillTeam(c);
                }
                l.Add(j);
            }
            return l;
        }

        /// <summary>Puts a new hero in the team if it has an empty place: his own row first, then the other.</summary>
        static void FillTeam(CharacterData c)
        {
            var team = Game.Save.team;
            bool back = c.Class == Role.Healer || c.attackReach == AttackReach.Ranged;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < team.Count && i < 5; i++)
                    if (string.IsNullOrEmpty(team[i]) && (pass == 1 || Game.FrontSlot(i) != back)) { team[i] = c.id; return; }
        }

        /// <summary>Shows who joined, painted into the temple mural, each with the line the stage gives him (StageData.joinLines;
        /// his quote when it has none). One the player already owned isn't shown: his Totems are on the rewards row.</summary>
        public static void Show(StageData s, List<Joined> joined, System.Action done)
        {
            var heroes = new List<CharacterData>(); var lines = new List<string>();
            foreach (var j in joined)
            {
                if (j.dupLabel != null) continue;
                int i = s != null && s.joins != null ? s.joins.IndexOf(j.hero.id) : -1;
                heroes.Add(j.hero); lines.Add(i >= 0 && s.joinLines != null && i < s.joinLines.Count ? s.joinLines[i] : null);
            }
            MuralReveal.Play(heroes, lines, done);
        }

        /// <summary>Heroes from stages cleared before they were rewards. True if anything was given.</summary>
        public static bool BackPay()
        {
            bool any = false;
            foreach (var s in Game.DB.stages) if (s != null && s.InCampaign && Game.Save.cleared.Contains(s.id) && Grant(s).Count > 0) any = true;
            return any;
        }
    }
}
