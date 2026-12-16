using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Enemy", fileName = "Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string id = "enemy";
        public string displayName = "Enemy";
        public Element element;
        public Sprite portrait;
        public float hpMultiplier = 1f;
        public float atkMultiplier = 1f;
        public int speed = 100;
        public bool isBoss;
        public string bossSkillName = "Crushing Blow";
        [Tooltip("Chance on each attack to lower the target's ATK.")]
        [Range(0, 1)] public float weakenChance;
        public BattleEffect effect;
    }
}
