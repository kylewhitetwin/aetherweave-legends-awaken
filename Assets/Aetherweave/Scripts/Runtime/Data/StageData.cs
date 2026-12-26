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
