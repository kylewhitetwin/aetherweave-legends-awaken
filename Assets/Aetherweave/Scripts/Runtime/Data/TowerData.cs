using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [Serializable]
    public class TowerFloor
    {
        [Tooltip("What this floor's team is called (Starlit Ascent). Empty: just its number.")]
        public string title;
        [Tooltip("The battle: waves, level and background.")]
        public StageData stage;
        [Tooltip("Single-element towers: the only element allowed on this floor.")]
        public Element requiredElement;
        [Tooltip("Given once, on the first clear.")]
        public List<RewardItem> rewards = new List<RewardItem>();
    }

    /// <summary>A battle tower: floors climbed in order, each with a team rule and first-clear rewards. Edit in Aetherweave > Labs > Event Lab > Towers.</summary>
    [CreateAssetMenu(menuName = "Aetherweave/Tower", fileName = "Tower")]
    public class TowerData : ScriptableObject
    {
        public string id = "tower";
        public string displayName = "Tower";
        public string subtitle;
        [TextArea(2, 4)] public string description;
        public bool active = true;
        public Sprite background;
        public AudioClip music;
        public Color accent = new Color(0.7f, 0.55f, 1f, 1f);

        [Header("Team rule")]
        public TowerRule rule = TowerRule.None;
        [Tooltip("MaxRarity towers: the highest hero rarity allowed.")]
        [Range(3, 5)] public int maxRarity = 4;

        public List<TowerFloor> floors = new List<TowerFloor>();

        public string RuleText(TowerFloor f)
        {
            switch (rule)
            {
                case TowerRule.MaxRarity: return "Only " + (maxRarity <= 3 ? "3-star" : "3- and " + maxRarity + "-star") + " heroes";
                case TowerRule.SingleElement: return "Only " + ElementInfo.Name(f.requiredElement) + " heroes";
            }
            return "Any team";
        }

        public bool Allows(CharacterData c, TowerFloor f)
        {
            if (c == null) return false;
            switch (rule)
            {
                case TowerRule.MaxRarity: return c.rarity <= maxRarity;
                case TowerRule.SingleElement: return c.element == f.requiredElement;
            }
            return true;
        }
    }
}
