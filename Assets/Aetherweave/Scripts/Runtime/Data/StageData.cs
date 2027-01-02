using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Stage", fileName = "Stage")]
    public class StageData : ScriptableObject
    {
        public string id = "1-1";
        public string displayName = "New Stage";
        public int chapter;
        /// <summary>A campaign stage (chapter 0 up); a hidden stage (the banner trials' waves) has chapter -1.</summary>
        public bool InCampaign { get { return chapter >= 0; } }
        public int level = 1;
        [Tooltip("Scales every enemy's HP in this stage (1 = as the level says): how long the fight takes.")]
        public float enemyPower = 1f;
        [Tooltip("Scales every enemy's ATK in this stage: how dangerous it is.")]
        public float enemyAttack = 1f;
        public bool isBoss;
        [Header("The Threadbound (Starlit Ascent)")]
        [Tooltip("Their move level, 1 to 10 (attack, Skill and Ultimate).")] public int threadMoves = 1;
        [Tooltip("How many of a hero's three Ascension boosts they have: 1 Skill, 2 also the passive, 3 also the Ultimate.")] public int threadBoosts;
        [Tooltip("The same for the leader of a boss floor, when he has more than his team.")] public int threadLeaderBoosts;
        [Tooltip("They stand in an Arrow Line (two in front) instead of a Shield Wall (three in front), with its bonus.")] public bool threadArrowLine;
        public Formation ThreadFormation { get { return threadArrowLine ? Formation.ArrowLine : Formation.ShieldWall; } }
        [Tooltip("An event fight's battle stage: place, hour, air and dressing, like City Dusk Clear+Festival (the Event Lab has menus for it). Empty: the temple courtyard by day. Campaign fights use the table in BattleStagePlaces.")]
        public string battlePlace = "";
        [Tooltip("Where the stage happens on the war room map (25 Dec): empty or \"city\" = its chapter's own city; \"road\" = on the road into its chapter; \"sea\" = on the voyage into its chapter; \"home\" = back in Tonatitlan.")]
        public string place = "";
        /// <summary>A boss stands in one of its waves.</summary>
        public bool HasBoss { get { return waves.Exists(w => w != null && w.enemies.Exists(e => e != null && e.isBoss)); } }
        public bool OnRoad { get { return place == "road"; } }
        public bool AtSea { get { return place == "sea"; } }
        public bool AtHome { get { return place == "home"; } }
        [Tooltip("A duel (Chapter XI): only this hero fights (a hero id). The team is not used; he fights as the player's own copy or a loan, whichever is stronger. Empty = the team.")]
        public string soloHero = "";
        [Tooltip("The fight is won when the boss's HP falls to this share of his full bar (0.5 = half): he doesn't die, and the story takes over from there. 0 = an ordinary fight.")]
        [Range(0, 1)] public float winAt;
        [Tooltip("This hero must fight here, with the team (a hero id): the player's own copy or a loan, whichever is stronger. Empty = no rule.")]
        public string requiredHero = "";
        [Tooltip("Trial fighters on offer here (hero ids): the player may borrow one of them for this fight.")]
        public List<string> loans = new List<string>();
        [Tooltip("Heroes who join as this stage's first-clear reward (hero ids; MissionHeroes). One the player already owns gives his Totems instead.")]
        public List<string> joins = new List<string>();
        [Tooltip("What each of them says as he joins, in the same order (about the mission just won). Empty = his own quote.")]
        public List<string> joinLines = new List<string>();
        [Tooltip("Back-to-back fights with separate teams (Chapter XI): heroes who fought the last clear of this stage (a stage id) can't fight here. Empty = no rule.")]
        public string excludeTeamOf = "";
        public Sprite background;
        public List<EnemyWave> waves = new List<EnemyWave>();
        [Header("Cutscenes")]
        [Tooltip("Visual novel scene played before the battle.")]
        public StoryScene introScene;
        [Tooltip("Optional scene played after victory.")]
        public StoryScene outroScene;
        [Header("A second fight (Chapter XI)")]
        [Tooltip("The mission goes straight on to this fight after its closing scene. Only the last fight clears the mission and pays. It isn't in the campaign's list.")]
        public StageData secondFight;
        [Tooltip("On a second fight: the mission it belongs to.")]
        public StageData firstFight;
        /// <summary>The mission a fight belongs to: itself, unless it is a mission's second fight.</summary>
        public StageData Mission { get { return firstFight != null ? firstFight : this; } }
        /// <summary>The team power that makes this a fair fight. Campaign stages are each fitted to an everyday team of their
        /// level (Tools/sim, fit mode), so their level says it all; elsewhere the enemy multipliers count too.</summary>
        public int RecommendedPower
        {
            get
            {
                float n = 1f + (Mathf.Max(1, level) - 1) * 0.088f, k = InCampaign ? 1f : Mathf.Sqrt(Mathf.Max(0.05f, enemyPower) * Mathf.Max(0.05f, enemyAttack));
                return Mathf.RoundToInt(3850f * n * Mathf.Lerp(1f, k, 0.6f) / 10f) * 10;
            }
        }
    }
}
