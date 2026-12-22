using UnityEngine;

namespace Aetherweave
{
    /// <summary>A monster, or a hero fought as a boss. Edit in Aetherweave > Labs > Monster Lab.</summary>
    [CreateAssetMenu(menuName = "Aetherweave/Enemy", fileName = "Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string id = "enemy";
        public string displayName = "Enemy";
        public Element element;
        public Sprite portrait;
        [Tooltip("Colour multiplied over the portrait. Hero bosses use a violet tint to look Threadbound.")]
        public Color tint = Color.white;
        [TextArea(2, 4)] public string description;

        [Header("Strength")]
        [Tooltip("Difficulty tier, 1 (weakest) to 8. Shown in the Monster Lab; the multipliers below set the real strength.")]
        [Range(1, 10)] public int tier = 1;
        public float hpMultiplier = 1f;
        public float atkMultiplier = 1f;
        public float defMultiplier = 1f;
        public int speed = 100;

        [Header("Trait")]
        public MonsterTrait trait;
        [Tooltip("Chance each turn (or each hit) that the trait triggers.")]
        [Range(0, 1)] public float traitChance = 0.3f;
        [Tooltip("Strength of the trait: share of damage drained, shield as share of max HP, size of a stat change, or power of the second strike.")]
        [Range(0, 2)] public float traitPower = 0.2f;
        [Tooltip("Boss only: once per fight, when it falls to half HP, it seals the Ultimate of the hero with the most energy for BattleConfig.ultSealTurns turns (energy keeps building).")]
        public bool ultSeal;
        [Tooltip("Old setting: chance on each attack to lower the target's ATK. Kept for older assets; use the Weaken trait instead.")]
        [Range(0, 1)] public float weakenChance;

        [Tooltip("Stands in the back row (bats, moths, casters). Melee heroes can't reach it while the front row stands.")]
        public bool backRow;

        [Header("Boss")]
        public bool isBoss;
        [Tooltip("A hero fought as a boss. Their ultimate becomes the boss special.")]
        public CharacterData bossHero;
        public string bossSkillName = "Crushing Blow";
        public BattleEffect effect;

        public bool IsHeroBoss { get { return bossHero != null; } }

        public string SpecialName
        {
            get { return bossHero != null && !string.IsNullOrEmpty(bossHero.ultimate.name) ? bossHero.ultimate.name : bossSkillName; }
        }

        public BattleEffect SpecialEffect
        {
            get { return bossHero != null && bossHero.ultimate.effect != null ? bossHero.ultimate.effect : effect; }
        }

        public static string TraitText(MonsterTrait t, float chance, float power)
        {
            int c = Mathf.RoundToInt(chance * 100), p = Mathf.RoundToInt(power * 100);
            switch (t)
            {
                case MonsterTrait.Drain: return "Drain: heals for " + p + "% of the damage it deals.";
                case MonsterTrait.Harden: return "Harden: " + c + "% chance each turn to gain a shield of " + p + "% max HP.";
                case MonsterTrait.Sunder: return "Sunder: " + c + "% chance per hit to cut the target's DEF by " + p + "%.";
                case MonsterTrait.Weaken: return "Weaken: " + c + "% chance per hit to cut the target's ATK by " + p + "%.";
                case MonsterTrait.TwinStrike: return "Twin Strike: " + c + "% chance to bite again for " + p + "% power.";
                case MonsterTrait.Enrage: return "Enrage: below half HP, ATK rises by " + p + "% for the rest of the fight.";
                case MonsterTrait.Seal: return "Seal: " + c + "% chance per hit to seal the target's Skill for 2 turns.";
            }
            return "No trait.";
        }
    }
}
