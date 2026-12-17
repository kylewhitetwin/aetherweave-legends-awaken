using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Battle Config", fileName = "BattleConfig")]
    public class BattleConfig : ScriptableObject
    {
        [Header("Damage")]
        public float advantageMultiplier = 1.5f;
        public float disadvantageMultiplier = 0.75f;
        [Range(0, 1)] public float critChance = 0.15f;
        public float critMultiplier = 1.6f;
        [Range(0, 0.5f)] public float damageVariance = 0.08f;
        [Tooltip("Damage = ATK x power x K / (K + DEF)")]
        public float defenseConstant = 100f;

        [Header("Energy and cooldowns")]
        public float startEnergy = 0f;
        public float energyOnAttack = 20f;
        public float energyOnSkill = 10f;
        public float energyWhenHit = 5f;
        public float ultimateCost = 100f;
        public int skillCooldown = 3;
        public int buffTurns = 2;

        [Header("Move levels")]
        [Tooltip("Highest level for Attack, Skill and Ultimate.")]
        public int moveMaxLevel = 10;
        [Tooltip("Extra basic-attack power per level above 1.")]
        public float attackPerLevel = 0.05f;
        [Tooltip("Extra skill power per level above 1 (damage, heals, shields and buffs).")]
        public float skillPerLevel = 0.06f;
        [Tooltip("Extra ultimate power per level above 1.")]
        public float ultimatePerLevel = 0.08f;
        [Tooltip("Gold to go from level L to L+1 is this times L.")]
        public int moveGoldPerLevel = 2500;
        [Tooltip("Levels below this use Wildlore Scrolls (L+1 each); from this level on they use Elder Tomes (1, 1, 2, 2, 3...).")]
        public int moveTomeFromLevel = 5;

        [Header("Defend")]
        [Tooltip("Energy a hero gains when they defend.")]
        public float energyOnDefend = 30f;
        [Tooltip("Share of incoming damage blocked until the defender's next turn.")]
        [Range(0, 0.95f)] public float defendDamageReduction = 0.5f;
        [Tooltip("Shield look and sound. Edit it in Character Lab > Battle Effects.")]
        public BattleEffect defendEffect;
        [Tooltip("On auto, heroes defend when their HP falls below this share and their ultimate is not ready.")]
        [Range(0, 1)] public float autoDefendBelowHp = 0.3f;

        [Header("Skill defaults")]
        public float strikePower = 2.2f;
        public float blastPower = 1.1f;
        public float hexPower = 1.6f;
        [Range(0, 1)] public float hexDefenseDown = 0.3f;
        public float pouncePower = 1.7f;
        public float pounceTeamEnergy = 15f;
        [Range(0, 1)] public float guardShield = 0.15f;
        [Range(0, 1)] public float healPercent = 0.12f;
        public float healAtkRatio = 0.6f;
        [Range(0, 1)] public float rallyAtkUp = 0.3f;
        public float rallyEnergy = 10f;

        [Header("Ultimate defaults")]
        public float novaPower = 2.6f;
        public float executePower = 4.8f;
        public float executeLowHpBonus = 1.5f;
        public int frenzyHits = 5;
        public float frenzyPower = 1.15f;
        public float eclipsePower = 2f;
        [Range(0, 1)] public float sanctuaryHeal = 0.25f;
        [Range(0, 1)] public float sanctuaryShield = 0.1f;
        [Range(0, 1)] public float bulwarkShield = 0.15f;

        [Header("Hero growth")]
        public List<RarityStats> rarityStats = new List<RarityStats>
        {
            new RarityStats { rarity = 3, hp = 900, atk = 112, def = 60 },
            new RarityStats { rarity = 4, hp = 1080, atk = 134, def = 70 },
            new RarityStats { rarity = 5, hp = 1300, atk = 162, def = 84 },
        };
        public List<RoleStats> roleStats = new List<RoleStats>
        {
            new RoleStats { role = Role.DPS, hp = 0.9f, atk = 1.22f, def = 0.9f, speed = 104 },
            new RoleStats { role = Role.Tank, hp = 1.4f, atk = 0.75f, def = 1.45f, speed = 92 },
            new RoleStats { role = Role.Support, hp = 1.05f, atk = 0.92f, def = 1f, speed = 102 },
            new RoleStats { role = Role.Healer, hp = 1.1f, atk = 0.84f, def = 1f, speed = 98 },
            new RoleStats { role = Role.Vanguard, hp = 1f, atk = 1.06f, def = 0.95f, speed = 116 },
        };
        public float growthPerLevel = 0.07f;
        [Tooltip("Stat bonus per ascension rank (+1 to +15).")]
        public float awakeningBonus = 0.015f;
        public float bondBonus = 0.03f;
        public int maxLevel = 40;
        public int xpBase = 80;
        public int xpPerLevel = 40;
        public float resonance2 = 0.08f;
        public float resonance3 = 0.15f;

        [Header("Enemies")]
        public float enemyHpBase = 340f;
        public float enemyHpPerLevel = 110f;
        public float enemyAtkBase = 80f;
        public float enemyAtkPerLevel = 26f;
        public float enemyDefBase = 36f;
        public float enemyDefPerLevel = 6f;
        public int bossSpecialEvery = 3;
        public float bossSpecialPower = 0.85f;
        [Tooltip("Hero bosses play their ultimate cut-in when they use their special.")]
        public bool heroBossCutIn = true;
        [Range(0, 1)] public float enemyFocusWeakest = 0.6f;

        [Header("Rewards")]
        public int firstClearGems = 300;
        public int repeatGems = 40;
        public int goldBase = 300;
        public int goldPerLevel = 80;
        public int xpRewardBase = 60;
        public int xpRewardPerLevel = 30;
        public int bondPerBattle = 25;
        [Range(0, 1)] public float gearDropChance = 0.7f;

        [Header("Presentation")]
        public float turnDelay = 0.45f;
        [Tooltip("How far the acting unit and the targeted enemy bob, in pixels.")]
        public float activeBobHeight = 10f;
        [Tooltip("Bobs per second for the acting unit.")]
        public float activeBobSpeed = 0.55f;
        [Tooltip("Gentle breathing for everyone else, in pixels. 0 holds them still.")]
        public float idleBobHeight = 2f;
        public Color ultimateReadyGlow = new Color(1f, 0.82f, 0.35f, 1f);
        [Tooltip("Glow pulses per second when a hero's ultimate is ready.")]
        public float ultimateGlowPulse = 1.4f;
        public float ultimateCutInSeconds = 1.5f;
        public float fastSpeed = 2f;

        public RarityStats Rarity(int r)
        {
            foreach (var s in rarityStats) if (s.rarity == r) return s;
            return rarityStats.Count > 0 ? rarityStats[0] : new RarityStats { rarity = r, hp = 1000, atk = 120, def = 70 };
        }

        public RoleStats RoleOf(Role r)
        {
            foreach (var s in roleStats) if (s.role == r) return s;
            return new RoleStats { role = r };
        }

        public float MoveMultiplier(MoveKind k, int level)
        {
            int l = Mathf.Clamp(level, 1, Mathf.Max(1, moveMaxLevel)) - 1;
            float per = k == MoveKind.Attack ? attackPerLevel : k == MoveKind.Skill ? skillPerLevel : ultimatePerLevel;
            return 1f + per * l;
        }

        /// <summary>Cost of raising a move from level L to L+1.</summary>
        public void MoveCost(int level, out int gold, out int scrolls, out int tomes)
        {
            gold = moveGoldPerLevel * level;
            scrolls = level < moveTomeFromLevel ? level + 1 : 0;
            tomes = level >= moveTomeFromLevel ? (level - moveTomeFromLevel) / 2 + 1 : 0;
        }

        public int XpNeed(int level) { return xpBase + level * xpPerLevel; }

        public float SkillPower(SkillData s)
        {
            if (s.power >= 0) return s.power;
            switch (s.type)
            {
                case SkillType.Strike: return strikePower;
                case SkillType.Blast: return blastPower;
                case SkillType.Hex: return hexPower;
                case SkillType.Pounce: return pouncePower;
                case SkillType.Guard: return guardShield;
                case SkillType.Heal: return healPercent;
                case SkillType.Rally: return rallyAtkUp;
            }
            return 1f;
        }

        public float UltimatePower(UltimateData u)
        {
            if (u.power >= 0) return u.power;
            switch (u.type)
            {
                case UltimateType.Nova: return novaPower;
                case UltimateType.Execute: return executePower;
                case UltimateType.Frenzy: return frenzyPower;
                case UltimateType.Eclipse: return eclipsePower;
                case UltimateType.Sanctuary: return sanctuaryHeal;
                case UltimateType.Bulwark: return bulwarkShield;
            }
            return 1f;
        }

        public int SkillCooldown(SkillData s) { return s.cooldown >= 0 ? s.cooldown : skillCooldown; }

        public string DescribeSkill(SkillData s)
        {
            if (!string.IsNullOrEmpty(s.description)) return s.description;
            float p = SkillPower(s);
            string cd = " Cooldown: " + SkillCooldown(s) + " turns.";
            switch (s.type)
            {
                case SkillType.Strike: return "A heavy single-target blow for " + Pct(p) + " ATK." + cd;
                case SkillType.Blast: return "Sweeps every enemy for " + Pct(p) + " ATK." + cd;
                case SkillType.Hex: return "Hits one enemy for " + Pct(p) + " ATK and cuts its DEF by " + Pct(hexDefenseDown) + " for " + buffTurns + " turns." + cd;
                case SkillType.Pounce: return "Leaping strike for " + Pct(p) + " ATK; the party gains " + pounceTeamEnergy + " energy." + cd;
                case SkillType.Guard: return "Taunts enemies for " + buffTurns + " turns and raises a shield worth " + Pct(p) + " max HP." + cd;
                case SkillType.Heal: return "Restores " + Pct(p) + " max HP plus " + Pct(healAtkRatio) + " ATK to every ally." + cd;
                case SkillType.Rally: return "Party ATK +" + Pct(p) + " for " + buffTurns + " turns and +" + rallyEnergy + " energy." + cd;
            }
            return "";
        }

        public string DescribeUltimate(UltimateData u)
        {
            if (!string.IsNullOrEmpty(u.description)) return u.description;
            float p = UltimatePower(u);
            string cost = " Needs " + ultimateCost + " energy.";
            switch (u.type)
            {
                case UltimateType.Nova: return "Cataclysm on all enemies for " + Pct(p) + " ATK." + cost;
                case UltimateType.Execute: return "One devastating blow for " + Pct(p) + " ATK, x" + executeLowHpBonus + " against targets under half HP." + cost;
                case UltimateType.Frenzy: return frenzyHits + " rapid hits on random enemies for " + Pct(p) + " ATK each." + cost;
                case UltimateType.Eclipse: return "All enemies take " + Pct(p) + " ATK and lose " + Pct(hexDefenseDown) + " DEF." + cost;
                case UltimateType.Sanctuary: return "Heals every ally for " + Pct(p) + " max HP and shields " + Pct(sanctuaryShield) + "." + cost;
                case UltimateType.Bulwark: return "Shields every ally for " + Pct(p) + " of this hero's max HP and taunts." + cost;
            }
            return "";
        }

        static string Pct(float v) { return Mathf.RoundToInt(v * 100) + "%"; }
    }
}
