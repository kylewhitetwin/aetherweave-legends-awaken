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
        [Tooltip("Scales every enemy's HP and ATK in this stage (1 = as the level says). Tunes a stage without changing its level.")]
        public float enemyPower = 1f;
        public bool isBoss;
        [Tooltip("Where the stage happens on the war room map (25 Dec): empty or \"city\" = its chapter's own city; \"road\" = on the road into its chapter; \"sea\" = on the voyage into its chapter; \"home\" = back in Tonatitlan.")]
        public string place = "";
        public bool OnRoad { get { return place == "road"; } }
        public bool AtSea { get { return place == "sea"; } }
        public bool AtHome { get { return place == "home"; } }
        [Tooltip("A duel (Chapter XI): only this hero fights (a hero id). The team is not used; a loaned copy fights if the player doesn't own him. Empty = the team.")]
        public string soloHero = "";
        [Tooltip("Back-to-back fights with separate teams (Chapter XI): heroes who fought the last clear of this stage (a stage id) can't fight here. Empty = no rule.")]
        public string excludeTeamOf = "";
        public Sprite background;
        public List<EnemyWave> waves = new List<EnemyWave>();
        [Header("Cutscenes")]
        [Tooltip("Visual novel scene played before the battle.")]
        public StoryScene introScene;
        [Tooltip("Optional scene played after victory.")]
        public StoryScene outroScene;
        public int RecommendedPower { get { return Mathf.RoundToInt((1400 + level * 520) * Mathf.Lerp(1f, Mathf.Max(0.1f, enemyPower), 0.6f)); } }
    }
}
