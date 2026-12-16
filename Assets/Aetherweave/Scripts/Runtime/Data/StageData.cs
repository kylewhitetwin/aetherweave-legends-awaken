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
        public int level = 1;
        public bool isBoss;
        public Sprite background;
        public List<EnemyWave> waves = new List<EnemyWave>();
        [Header("Cutscenes")]
        [Tooltip("Visual novel scene played before the battle.")]
        public StoryScene introScene;
        [Tooltip("Optional scene played after victory.")]
        public StoryScene outroScene;
        public int RecommendedPower { get { return 1400 + level * 520; } }
    }
}
