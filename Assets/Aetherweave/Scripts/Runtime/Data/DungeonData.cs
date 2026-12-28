using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    public enum Blessing { Ferocity, Bulwark, Swiftness, KeenEye, Savagery, Kindling, Mending, Rekindle, SkillSurge, UltSurge, Thickhide, Lifebloom }

    [Serializable]
    public class DungeonFloor
    {
        public int level = 20;
        [Tooltip("Monster tiers drawn for this floor (1-8).")]
        public int tierMin = 1, tierMax = 3;
        public int waves = 2;
        public int enemiesPerWave = 3;
        [Tooltip("Monster HP (power) and ATK (attack) multipliers, fitted by Tools/sim (fittowers).")]
        public float power = 1f, attack = 1f;
        [Tooltip("Optional boss in the last wave.")]
        public EnemyData boss;
    }

    /// <summary>The daily roguelike dungeon: ten floors back to back, a blessing after each, and one relic at the end.</summary>
    [CreateAssetMenu(menuName = "Aetherweave/Dungeon", fileName = "Dungeon")]
    public class DungeonData : ScriptableObject
    {
        public string id = "dungeon";
        public string displayName = "Dungeon";
        public string subtitle;
        [TextArea(2, 4)] public string description;
        public bool active = true;
        public Sprite background;
        public AudioClip music;
        public Color accent = new Color(0.4f, 0.9f, 0.6f, 1f);
        [Tooltip("Monsters drawn for floors, by tier.")]
        public List<EnemyData> pool = new List<EnemyData>();
        public List<DungeonFloor> floors = new List<DungeonFloor>();
        [Tooltip("Relic rarity odds by floors cleared (index 0-10): chance of 4-star and of 5-star. The rest is 3-star. 1-2 floors always give 3-star.")]
        public float[] chance4 = { 0, 0, 0, 0.30f, 0.40f, 0.50f, 0.55f, 0.55f, 0.55f, 0.50f, 0f };   // owner, 27 Dec: from 3 floors (level 31), as floors now run to level 100
        public float[] chance5 = { 0, 0, 0, 0.02f, 0.05f, 0.08f, 0.12f, 0.18f, 0.28f, 0.40f, 1f };
        [Tooltip("Blessings offered after each floor.")]
        public int choices = 3;
    }
}
