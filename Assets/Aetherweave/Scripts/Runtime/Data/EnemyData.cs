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
        [Tooltip("The portrait is a full figure on a transparent background: he stands freely in battle instead of on a card.")]
        public bool cutout;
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
        [Tooltip("A Threadbound: he fights with every move of the hero above instead of a monster's (BattleShadows.cs).")]
        public bool threadbound;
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
                case MonsterTrait.Marksman: return "Marksman: always aims at the hero with the least health, in either row. A taunt still draws its fire.";
                case MonsterTrait.Banner: return "Banner: while it stands, the other enemies deal " + p + "% more damage.";
                case MonsterTrait.Cover: return "Cover: while it stands, the other enemies take " + p + "% less damage.";
                case MonsterTrait.Mend: return "Mend: " + c + "% chance to heal a badly hurt ally instead of attacking.";
                case MonsterTrait.Snare: return "Snare: " + c + "% chance per hit to cut the target's SPD by " + p + "%.";
                case MonsterTrait.Undertow: return "Undertow: " + c + "% chance to reach past the front row, hit someone in the back and take " + p + " energy.";
                case MonsterTrait.Rockslide: return "Rockslide: " + c + "% chance to hit the whole front row for " + p + "% power each.";
                case MonsterTrait.Vengeance: return "Vengeance: when it falls, the enemies still standing deal " + p + "% more damage.";
                case MonsterTrait.Snatch: return "Snatch: its first hit steals a feather and " + p + " energy, then it hides behind its friends. After " + BattleEngine.SnatchRounds + " rounds it runs away.";
                case MonsterTrait.Plumage: return "Plumage: each of his " + BattleEngine.PlumeCount + " feathers softens hits by " + p + "%, and every hit knocks one off. When he is badly hurt, he whistles for the Snatchers.";
                case MonsterTrait.StealHeart: return "Heart Thief: its hit steals a heart. That hero is healed half as much until you beat it.";
                case MonsterTrait.Scatter: return "Scatter: attacks on one target do " + p + "% less to it. Attacks that hit several do " + p + "% more.";
                case MonsterTrait.Gale: return "Wind of Knives: strips your team's shields and boosts and cuts everyone for " + p + "% power. Every third turn it has to land, and takes " + Mathf.RoundToInt(BattleEngine.LandedDamage * 100) + "% more damage.";
                case MonsterTrait.Swallow: return "Gulp: every third turn it swallows a hero whole. He's back after his turn, or as soon as you've hurt it enough.";
                case MonsterTrait.Hoard: return "Stolen Hearts: he deals " + p + "% more damage for each scarab of his that carries a heart. When he is badly hurt, the fallen ones get up again.";
                case MonsterTrait.Lure: return "Drawn to Light: flies at the hero with the fullest Ultimate and eats " + p + "% of it. Use the Ultimate before it does.";
                case MonsterTrait.Shell: return "Shut Shell: every third turn it shuts instead of attacking, and hits do " + p + "% less. Poison and burn still get in.";
                case MonsterTrait.Quills: return "Quills: close-range heroes who hit it with an Attack or Skill are pricked. Ranged heroes are safe.";
                case MonsterTrait.Sunblast: return "Soaks Up Sun: glows for two turns, then burns your whole front row. An Arcane hit puts the light out.";
                case MonsterTrait.Scent: return "The Scent: its bite marks a hero. Every hound goes for him and hits " + p + "% harder, until he guards.";
                case MonsterTrait.BigSwing: return "Big Swing: raises his sword a turn early, then strikes for " + p + "% power. Guard, or stop it with a stun or a seal.";
                case MonsterTrait.Sneeze: return "Sneeze: " + c + "% chance per hit to stun the target for a turn.";
            }
            return "No trait.";
        }
    }
}
