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
        public float startEnergy = 30f;   // faster Ultimates, one or two a hero a mission (Kyle, 30 Dec): were 0, 20, 10 and Guard 30
        public float energyOnAttack = 40f;
        public float energyOnSkill = 30f;
        public float energyWhenHit = 5f;
        public float ultimateCost = 100f;

        /// <summary>The energy an ultimate needs: its own cost, else the shared one (owner, 21 Dec: 80 quick, 100 standard, 120 huge).</summary>
        public float UltimateCost(UltimateData u) { return u != null && u.cost > 0f ? u.cost : ultimateCost; }

        /// <summary>Power follows cost, so a cheap ultimate isn't simply a better one.</summary>
        public float UltimateCostPower(UltimateData u) { return ultimateCost > 0f ? UltimateCost(u) / ultimateCost : 1f; }
        public int buffTurns = 2;

        [Header("Speed (Kyle, 30 Dec 2026)")]
        [Tooltip("SPD a hero gains for each level he is above the fight's level...")]
        public int leadSpeed = 2;
        [Tooltip("...up to this much. Heroes below it lose nothing.")]
        public int leadSpeedMax = 40;
        /// <summary>SPD a hero of this level gains against enemies of that level.</summary>
        public int LeadSpeed(int level, int enemyLevel) { return level <= 0 ? 0 : Mathf.Clamp((level - enemyLevel) * leadSpeed, 0, leadSpeedMax); }

        [Header("Skill cooldowns")]
        [Tooltip("Turns a skill waits after use. Stronger skills wait longer. Every skill is ready at the start of a battle.")]
        public int strikeCooldown = 3;
        public int blastCooldown = 4;
        public int hexCooldown = 3;
        public int pounceCooldown = 3;
        public int guardCooldown = 3;
        public int healCooldown = 4;
        public int rallyCooldown = 4;
        public int venomCooldown = 3;
        public int shockCooldown = 4;
        public int hinderCooldown = 4;
        public int riposteCooldown = 3;
        public int trickCooldown = 3;
        public int inspireCooldown = 5;
        [Tooltip("No skill waits longer than this, including a hero's own cooldown override.")]
        public int maxSkillCooldown = 5;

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
        public int moveGoldPerLevel = 250;   // ÷10 with cacao beans (owner, 26 Dec)
        [Tooltip("Levels below this use Painted Codices (L+1 each); from this level on they use Old Codices (1, 1, 2, 2, 3...).")]
        public int moveTomeFromLevel = 5;

        [Header("Defend")]
        [Tooltip("Energy a hero gains when they defend.")]
        public float energyOnDefend = 45f;
        [Tooltip("Share of incoming damage blocked until the defender's next turn.")]
        [Range(0, 0.95f)] public float defendDamageReduction = 0.5f;
        [Tooltip("Shield look and sound. Edit it in Character Lab > Battle Effects.")]
        public BattleEffect defendEffect;
        [Tooltip("On auto, heroes defend when their HP falls below this share and their ultimate is not ready.")]
        [Range(0, 1)] public float autoDefendBelowHp = 0.3f;

        [Header("Skill defaults")]
        public float strikePower = 2.2f;
        public float blastPower = 1.4f;
        public float hexPower = 1.6f;
        [Range(0, 1)] public float hexDefenseDown = 0.3f;
        public float pouncePower = 1.7f;
        public float pounceTeamEnergy = 15f;
        [Range(0, 1)] public float guardShield = 0.1f;
        [Range(0, 1)] public float healPercent = 0.09f;
        public float healAtkRatio = 0.45f;
        [Tooltip("Regrowth past full HP becomes a shield too, like a Healer's other overhealing (off: it is lost).")]
        public bool regrowOverheal = false;
        [Tooltip("Auto battle: a Regrowth ultimate waits until an ally is under this share of HP.")]
        [Range(0, 1)] public float autoRegrowUltBelowHp = 0.85f;
        [Range(0, 1)] public float rallyAtkUp = 0.35f;
        public float rallyEnergy = 15f;
        [Tooltip("Turns Rally's ATK boost lasts.")]
        public int rallyTurns = 3;

        [Header("Class skills")]
        public float venomPower = 1.7f;
        public float shockPower = 1.85f;
        public float hinderPower = 2.75f;
        public float ripostePower = 2.0f;
        [Tooltip("Counterattack power while a Duelist's Riposte stance holds.")]
        public float counterPower = 0.9f;
        public float trickPower = 1.75f;
        [Range(0, 1)] public float inspireAtkUp = 0.22f;
        [Range(0, 1)] public float inspireSpdUp = 0.12f;
        [Tooltip("Turns Inspire's boosts last.")]
        public int inspireTurns = 4;
        public float inspireEnergy = 15f;

        [Header("Status effects")]
        [Tooltip("Poison damage each turn, as a share of the poisoner's ATK (reduced by DEF like a hit, never crits).")]
        public float poisonPower = 0.8f;
        public int poisonTurns = 3;
        [Tooltip("Heroes' hits on a poisoned enemy deal this much more damage (team poison, Kyle, 30 Dec).")]
        [Range(0, 1)] public float poisonOpens = 0.2f;
        public int paralyzeTurns = 2;
        [Tooltip("Turns of paralysis on an enemy judged by a Stasis ultimate (Kemmet).")]
        public int judgeParalyzeTurns = 1;
        [Header("Seal (owner, 21 Dec)")]
        [Tooltip("Turns a seal lasts, counted in the sealed unit's own turns. Re-sealing refreshes it, it doesn't stack.")]
        public int sealTurns = 2;
        [Tooltip("After a seal wears off, the unit can't be sealed again for this many of its turns.")]
        public int sealImmuneTurns = 1;
        [Tooltip("A boss's once-per-fight ultimate seal (EnemyData.ultSeal) lasts this many of the hero's turns.")]
        public int ultSealTurns = 2;
        [Header("Cleanse and Ward (owner, 21 Dec)")]
        [Tooltip("A Ward lasts until it blocks a debuff or this many of the hero's turns pass.")]
        public int wardTurns = 3;
        [Header("Burn (owner, 21 Dec)")]
        [Tooltip("Fire damage per Burn stack at the start of each of the target's turns, as a share of the burner's ATK (before DEF).")]
        public float burnPower = 0.12f;
        public int burnMaxStacks = 3;
        [Tooltip("Relic Resolve: the most chance a hero can have to shrug off an enemy's Seal, Burn or stat cut.")]
        [Range(0, 1)] public float resolveCap = 0.5f;
        [Tooltip("Extra stats at Bond 10 (bond adds 3% a level up to Bond 5, nothing for 6-9, then this at 10).")]
        public float bond10Bonus = 0.03f;
        [Tooltip("Turns a burn lasts; every new stack resets it.")]
        public int burnTurns = 3;
        [Tooltip("Fire-kissed lasts this many of each ally's own turns (Cuica's Bonfire Mitote).")]
        public int fireKissTurns = 2;
        [Tooltip("Share of healing a burning unit loses (Drain included).")]
        [Range(0, 1)] public float burnHealCut = 0.5f;
        [Tooltip("Chance a paralyzed enemy loses its turn (bosses use the boss chance).")]
        [Range(0, 1)] public float paralyzeSkip = 0.4f;
        [Range(0, 1)] public float bossParalyzeSkip = 0.25f;
        [Tooltip("SPD lost while slowed. Slowing also pushes the target to the back of this round's turn order.")]
        [Range(0, 0.9f)] public float slowAmount = 0.35f;
        [Tooltip("Slowed enemies also deal this much less damage.")]
        [Range(0, 0.9f)] public float slowDamageDown = 0.2f;
        [Tooltip("Chance a Storm ultimate paralyzes each enemy.")]
        [Range(0, 1)] public float stormParalyzeChance = 0.6f;

        [Tooltip("Chance an enemy attacks a taunting hero instead of choosing its own target.")]
        [Range(0, 1)] public float tauntChance = 0.55f;

        [Header("Class passives")]
        [Range(0, 0.6f)] public float guardianDamageTaken = 0.08f;
        public float strikerDamage = 0.1f;
        [Range(0, 1)] public float afflictorPoisonChance = 0.2f;
        public float controllerVsSlowed = 0.3f;
        public float supportStartEnergy = 15f;
        public float healerHealing = 0.3f;
        [Tooltip("Healer overheal: healing past full HP becomes a shield up to this share of the target's max HP.")]
        [Range(0, 1)] public float healerOverhealCap = 0.2f;
        [Range(0, 1)] public float duelistCrit = 0.12f;
        public float duelistCritEnergy = 8f;
        public float specialistPower = 0.12f;

        [Header("Subclasses (owner, 22 Dec 2026): a hero's personality lends a small effect")]
        [Tooltip("A pure hero (personality matches class): class passive this much stronger.")]
        public float pureBonus = 0.25f;
        [Tooltip("Cheerful: party starting energy (once per team).")]
        public float subCheerfulEnergy = 5f;
        [Tooltip("Stoic: chance per hit to slow the target.")]
        [Range(0, 1)] public float subStoicSlow = 0.1f;
        [Tooltip("Brooding: chance per hit to poison.")]
        [Range(0, 1)] public float subBroodingPoison = 0.07f;
        [Tooltip("Fierce: extra damage.")]
        public float subFierceDamage = 0.04f;
        [Tooltip("Suave: extra crit rate.")]
        public float subSuaveCrit = 0.04f;
        [Tooltip("Gracious: after his action, heals the most injured ally for this share of their max HP.")]
        public float subGraciousHeal = 0.02f;
        [Tooltip("Honorable: less damage taken.")]
        public float subHonorableGuard = 0.05f;
        [Tooltip("Roguish: extra skill and ultimate power.")]
        public float subRoguishPower = 0.05f;

        /// <summary>The hero's subclass line: his personality's small effect, or his pure bonus.</summary>
        public string DescribeSubclass(CharacterData c)
        {
            if (c == null) return "";
            if (ClassInfo.Of(c.personality) == c.Class) return "Pure " + ClassInfo.Name(c.Class) + ": his " + c.personality + " personality makes his class passive " + Mathf.RoundToInt(pureBonus * 100) + "% stronger.";
            return "Subclass " + c.personality + " (" + ClassInfo.Name(ClassInfo.Of(c.personality)) + "): " + SubclassEffect(c.personality) + ".";
        }

        /// <summary>What a personality lends a mixed hero, as a phrase (no full stop).</summary>
        public string SubclassEffect(Personality p)
        {
            switch (p)
            {
                case Personality.Cheerful: return "the party starts each battle with +" + subCheerfulEnergy + " energy (once per team)";
                case Personality.Stoic: return "his hits have a " + Mathf.RoundToInt(subStoicSlow * 100) + "% chance to slow";
                case Personality.Brooding: return "his hits have a " + Mathf.RoundToInt(subBroodingPoison * 100) + "% chance to poison";
                case Personality.Fierce: return "deals " + Mathf.RoundToInt(subFierceDamage * 100) + "% more damage";
                case Personality.Suave: return "+" + Mathf.RoundToInt(subSuaveCrit * 100) + "% crit rate";
                case Personality.Gracious: return "after his action, heals the most injured ally for " + Mathf.RoundToInt(subGraciousHeal * 100) + "% of their max HP";
                case Personality.Honorable: return "takes " + Mathf.RoundToInt(subHonorableGuard * 100) + "% less damage";
                default: return "+" + Mathf.RoundToInt(subRoguishPower * 100) + "% skill and ultimate power";
            }
        }

        [Header("Ultimate defaults")]
        public float novaPower = 2.6f;
        public float executePower = 4.8f;
        public float executeLowHpBonus = 1.5f;
        public int frenzyHits = 5;
        public float frenzyPower = 1.15f;
        public float eclipsePower = 2f;
        [Range(0, 1)] public float sanctuaryHeal = 0.16f;
        [Range(0, 1)] public float sanctuaryShield = 0.06f;
        [Range(0, 1)] public float bulwarkShield = 0.1f;
        [Tooltip("The heal in an Anthem (Festival of Lights heals twice this).")]
        [Range(0, 1)] public float anthemHeal = 0.06f;
        public float plaguePower = 1.6f;
        public float stormPower = 1.45f;
        public float stasisPower = 2.2f;
        [Range(0, 1)] public float anthemAtkUp = 0.25f;
        [Range(0, 1)] public float anthemDefUp = 0.25f;
        public float anthemEnergy = 25f;
        public float gambitPower = 1f;
        public int flourishHits = 3;
        public float flourishPower = 1.35f;

        [Header("Hero growth")]
        public List<RarityStats> rarityStats = new List<RarityStats>
        {
            new RarityStats { rarity = 3, hp = 900, atk = 112, def = 60 },
            new RarityStats { rarity = 4, hp = 1080, atk = 134, def = 70 },
            new RarityStats { rarity = 5, hp = 1300, atk = 162, def = 84 },
        };
        public List<RoleStats> roleStats = DefaultClasses();

        public static List<RoleStats> DefaultClasses()
        {
            return new List<RoleStats>
            {
                new RoleStats { role = Role.DPS, hp = 0.95f, atk = 1.28f, def = 0.9f, speed = 100 },
                new RoleStats { role = Role.Tank, hp = 1.45f, atk = 0.74f, def = 1.5f, speed = 92 },
                new RoleStats { role = Role.Support, hp = 1.05f, atk = 0.92f, def = 1f, speed = 106 },
                new RoleStats { role = Role.Healer, hp = 1.12f, atk = 0.84f, def = 1.02f, speed = 98 },
                new RoleStats { role = Role.Vanguard, hp = 0.95f, atk = 1.12f, def = 0.9f, speed = 118 },
                new RoleStats { role = Role.Afflictor, hp = 1.08f, atk = 1.18f, def = 0.92f, speed = 108 },
                new RoleStats { role = Role.Controller, hp = 1.02f, atk = 1.08f, def = 0.95f, speed = 112 },
                new RoleStats { role = Role.Specialist, hp = 1.06f, atk = 1.08f, def = 1.02f, speed = 108 },
            };
        }
        public float growthPerLevel = 0.07f;
        [Tooltip("Old flat stat bonus per ascension rank. Ascension now uses the ranks below; kept for older assets.")]
        public float awakeningBonus = 0.015f;
        [Header("Ascension (Kyle, 30 Dec 2026): 20 ranks for every hero, a big one every fifth")]
        [Tooltip("% stats a normal rank gives, for a hero born at 3, 4 and 5 stars.")]
        public float[] ascRank = { 2f, 1.75f, 1.5f };
        [Tooltip("% stats every fifth rank gives instead, for the same three. Full Ascension: +70%, +60%, +50%.")]
        public float[] ascBigRank = { 9.5f, 8f, 6.5f };
        [Tooltip("SPD a fully ascended hero has gained, evenly over his ranks. SPD only decides the order in a round.")]
        public int ascSpeed = 10;

        /// <summary>Ranks in a whole climb, whatever star a hero was born at, and how often a big one comes.</summary>
        public const int ClimbRanks = 20, BigRankEvery = 5;

        /// <summary>Ranks a hero born at this rarity has in a star tier. A born 3-star gains his stars at ranks 7 and 14 of the climb, a
        /// born 4-star at 10, and a born 5-star has all 20 in his one tier.</summary>
        public static int RanksIn(int birth, int tier)
        {
            birth = Mathf.Clamp(birth, 3, 5); tier = Mathf.Clamp(tier, birth, 5);
            return birth == 5 ? ClimbRanks : birth == 4 ? 10 : tier == 5 ? 6 : 7;
        }

        /// <summary>How far up the whole climb (0 to 20) a hero is at this rank of this star tier.</summary>
        public static int ClimbAt(int birth, int tier, int rank)
        {
            birth = Mathf.Clamp(birth, 3, 5); tier = Mathf.Clamp(tier, birth, 5);
            int n = Mathf.Clamp(rank, 0, RanksIn(birth, tier));
            for (int t = birth; t < tier; t++) n += RanksIn(birth, t);
            return n;
        }

        /// <summary>The star tier and rank a number of climbed ranks stands for.</summary>
        public static void ClimbTo(int birth, int climbed, out int tier, out int rank)
        {
            tier = Mathf.Clamp(birth, 3, 5); rank = Mathf.Clamp(climbed, 0, ClimbRanks);
            while (tier < 5 && rank >= RanksIn(birth, tier)) { rank -= RanksIn(birth, tier); tier++; }
        }

        /// <summary>Whether the rank after this one is one of the big ones.</summary>
        public static bool BigNext(int birth, int tier, int rank) { return (ClimbAt(birth, tier, rank) + 1) % BigRankEvery == 0; }

        static float Of(float[] a, int birth) { return a != null && a.Length > 0 ? a[Mathf.Clamp(birth - 3, 0, a.Length - 1)] : 0f; }

        /// <summary>% stats the next rank gives, for a hero born at this rarity, at this star tier and rank.</summary>
        public float AscStep(int birth, int tier, int rank) { return Of(BigNext(birth, tier, rank) ? ascBigRank : ascRank, birth); }

        /// <summary>Total stat bonus from ascension (0.5 = +50%): every rank climbed so far, across star tiers.</summary>
        public float AscensionBonus(int birth, int tier, int rank)
        {
            int n = ClimbAt(birth, tier, rank), big = n / BigRankEvery;
            return ((n - big) * Of(ascRank, birth) + big * Of(ascBigRank, birth)) / 100f;
        }

        /// <summary>SPD gained from ascension.</summary>
        public int AscensionSpeed(int birth, int tier, int rank) { return ascSpeed * ClimbAt(birth, tier, rank) / ClimbRanks; }
        public float bondBonus = 0.03f;
        [Tooltip("The highest hero level, once Act 2 has started (Kyle, 26 Dec 2026).")]
        public int maxLevel = 100;
        [Tooltip("The highest hero level in Act 1. Its last stage is level 55.")]
        public int actOneMaxLevel = 60;
        [Tooltip("EXP for the next level: xpBase + xpPerLevel x level. The story's first clears alone keep five heroes beside the stage level.")]
        public int xpBase = 200;
        public int xpPerLevel = 150;
        public float resonance2 = 0.08f;
        public float resonance3 = 0.15f;

        [Header("Recovery dials (for experiments: leave them at 1, because the skill descriptions don't read them)")]
        [Tooltip("Scales all healing heroes receive (heals, Regrowth, ultimates).")]
        [Range(0, 2)] public float heroHealing = 1f;
        [Tooltip("Scales all healing enemies receive (Drain, a healer boss's special).")]
        [Range(0, 2)] public float enemyHealing = 1f;
        [Tooltip("Scales every shield heroes gain (Guardians, overheal, Sanctuary).")]
        [Range(0, 2)] public float heroShields = 1f;
        [Tooltip("Scales every shield enemies gain (Harden, a guardian boss's special).")]
        [Range(0, 2)] public float enemyShields = 1f;

        [Header("Enemies")]
        [Tooltip("Enemy stats at level 1, before the enemy's own multipliers. They grow by level as fast as heroes do (growthPerLevel), plus the gear growth below, so a fight takes as long in Chapter XI as in Chapter I (Kyle's balance plan, 26 Dec 2026).")]
        public float enemyHp = 1000f;
        public float enemyAtk = 600f;
        public float enemyDef = 42f;
        [Tooltip("Extra enemy HP and ATK a level, for the gear, moves and Ascension players collect on the way.")]
        public float enemyHpGear = 0.02f;
        public float enemyAtkGear = 0.006f;
        public int bossSpecialEvery = 3;
        public float bossSpecialPower = 0.85f;
        [Tooltip("A Sanctuary hero boss's special heals itself for this share of its max HP...")]
        [Range(0, 1)] public float bossSanctuaryHeal = 0.06f;
        [Tooltip("...and shields itself for this share.")]
        [Range(0, 1)] public float bossSanctuaryShield = 0.06f;
        [Tooltip("A Bulwark hero boss's special shields itself for this share of its max HP.")]
        [Range(0, 1)] public float bossBulwarkShield = 0.08f;
        [Tooltip("Hero bosses play their ultimate cut-in when they use their special.")]
        public bool heroBossCutIn = true;
        [Range(0, 1)] public float enemyFocusWeakest = 0.6f;
        [Tooltip("Bosses grow enraged once a fight drags on: from this round of the boss's wave (0 = never)...")]
        public int bossEnrageRound = 40;
        [Tooltip("...and again every this many rounds after it...")]
        [Range(1, 20)] public int bossEnrageEvery = 5;
        [Tooltip("...gaining this much ATK each time (stacks).")]
        [Range(0, 1)] public float bossEnrageAtk = 0.10f;
        [Tooltip("Normal enemies grow enraged on the same rounds, so no battle can go on forever (owner, 22 Dec).")]
        public bool allEnemiesEnrage = true;
        [Tooltip("Most shield a unit can hold, as a share of its max HP (0 = no cap). New shields top up to the cap instead of stacking past it.")]
        [Range(0, 3)] public float shieldCap = 0.5f;

        [Header("Rows and formations")]
        [Tooltip("Chance an enemy's single-target attack picks the hero front row (else the back row), after taunt.")]
        [Range(0, 1)] public float frontRowTargetChance = 0.65f;
        [Tooltip("Shield Wall (3 front + 2 back): damage the front row takes is cut by this share.")]
        [Range(0, 0.5f)] public float shieldWallFrontReduction = 0.08f;
        [Tooltip("Arrow Line (2 front + 3 back): extra healing done by back-row heroes (owner's pick, 18 Dec: +8% healing and +6% ATK).")]
        [Range(0, 1)] public float arrowLineBackHealing = 0.08f;
        [Tooltip("Arrow Line: extra skill and ultimate power for back-row heroes.")]
        [Range(0, 1)] public float arrowLineBackSkillPower = 0f;
        [Tooltip("Arrow Line: extra starting energy for back-row heroes.")]
        public float arrowLineBackStartEnergy = 0f;
        [Tooltip("Arrow Line: energy back-row heroes gain at the start of each of their turns.")]
        public float arrowLineBackEnergyPerTurn = 0f;
        [Tooltip("Arrow Line: extra SPD for back-row heroes.")]
        public float arrowLineBackSpd = 0f;
        [Tooltip("Arrow Line: extra crit rate for back-row heroes.")]
        [Range(0, 1)] public float arrowLineBackCrit = 0f;
        [Tooltip("Arrow Line: extra ATK (share) for back-row heroes.")]
        [Range(0, 1)] public float arrowLineBackAtk = 0.06f;
        [Tooltip("Pierce: power of the extra hit on the enemy behind the target, as a share of the main hit.")]
        [Range(0, 1)] public float pierceBehindPower = 0.7f;

        /// <summary>How many slots stand in the front row for a formation.</summary>
        public static int FrontCount(Formation f) { return f == Formation.ArrowLine ? 2 : 3; }

        [Header("Rewards")]
        public int firstClearGems = 100;   // a quarter of the gem rewards became Fang Crystals (Kyle, 30 Dec)
        [Tooltip("Fang Crystals for a campaign mission's first clear.")]
        public int firstClearFangs = 1;
        [Tooltip("Aether Gems for winning a campaign battle again. 0 = none: nobody should need to grind or leave the game running (Kyle, 31 Dec).")]
        public int repeatGems = 0;   // was 15
        [Tooltip("Fang Crystals for the day's last repeat clear that pays gems. 0 = none.")]
        public int repeatFangs = 0;   // was 1
        [Tooltip("How many repeat campaign wins a day give hero EXP (about two levels, enough to help someone stuck). 0 = no limit.")]
        public int repeatXpDailyCap = 10;
        [Tooltip("Whether winning a campaign battle again pays beans. Off: the daily missions pay them instead (Kyle, 31 Dec).")]
        public bool repeatBeans = false;
        [Tooltip("Repeat clears that pay Aether Gems each day (campaign missions cost no stamina, so this keeps gem farming in check). 0 = no limit.")]
        public int repeatGemsDailyCap = 10;
        public int goldBase = 30;   // ÷10 with cacao beans
        public int goldPerLevel = 14;   // was 8 when the campaign ran to level 100; at 1-55 the playthrough pays the same
        public int xpRewardBase = 60;
        public int xpRewardPerLevel = 30;
        [Tooltip("A campaign stage's first clear gives this many times the usual hero EXP, so story progress keeps heroes near the stage level.")]
        public float firstClearXpMultiplier = 2f;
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
            foreach (var s in DefaultClasses()) if (s.role == r) return s;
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

        [Header("Stage stars")]
        [Tooltip("Not used by the campaign, which no longer grades fights (27 Dec): kept for event scores. Turns per wave for a quick win.")]
        public int starTurnsPerWave = 5;
        [Tooltip("Extra Aether Gems for the first win of a campaign fight, on top of the first-clear gems.")]
        public int threeStarGems = 20;

        [Header("Daily missions")]
        [Tooltip("Aether Gems for each daily mission.")]
        public int missionGems = 40;   // was 20 (Kyle, 31 Dec)
        [Tooltip("Cacao beans for each daily mission, in place of what repeating campaign battles used to pay.")]
        public int missionBeans = 1000;
        [Tooltip("What each pays in Chapter I. It grows evenly to missionBeans in Chapter XI, so early heroes don't outlevel the story (Kyle, 31 Dec).")]
        public int missionBeansStart = 250;
        [Tooltip("Battles to win for the daily mission.")]
        public int missionWins = 3;
        [Tooltip("Stamina to spend for the daily mission.")]
        public int missionStamina = 60;

        /// <summary>How far level growth has carried a stat by this level (1 at level 1).</summary>
        public float Growth(int level) { return 1f + (Mathf.Max(1, level) - 1) * growthPerLevel; }
        public float EnemyHp(int level) { return enemyHp * Growth(level) * (1f + enemyHpGear * (Mathf.Max(1, level) - 1)); }
        public float EnemyAtk(int level) { return enemyAtk * Growth(level) * (1f + enemyAtkGear * (Mathf.Max(1, level) - 1)); }
        public float EnemyDef(int level) { return enemyDef * Growth(level); }
        /// <summary>What DEF is measured against in a fight of this level: the same armour blocks the same share all game.</summary>
        public float DefenseK(int level) { return defenseConstant * Growth(level); }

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
                case SkillType.Venom: return venomPower;
                case SkillType.Shock: return shockPower;
                case SkillType.Hinder: return hinderPower;
                case SkillType.Riposte: return ripostePower;
                case SkillType.Trick: return trickPower;
                case SkillType.Inspire: return inspireAtkUp;
            }
            return 1f;
        }

        /// <summary>The ultimate's strength at move level 1, with its energy cost counted in.</summary>
        public float UltimatePower(UltimateData u) { return UltimateBasePower(u) * UltimateCostPower(u); }

        float UltimateBasePower(UltimateData u)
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
                case UltimateType.Plague: return plaguePower;
                case UltimateType.Storm: return stormPower;
                case UltimateType.Stasis: return stasisPower;
                case UltimateType.Anthem: return anthemAtkUp;
                case UltimateType.Gambit: return gambitPower;
                case UltimateType.Flourish: return flourishPower;
            }
            return 1f;
        }

        public int SkillCooldown(SkillData s)
        {
            int cd = s.cooldown >= 0 ? s.cooldown : TypeCooldown(s.type);
            return Mathf.Clamp(cd, 1, Mathf.Max(1, maxSkillCooldown));
        }

        public int TypeCooldown(SkillType t)
        {
            switch (t)
            {
                case SkillType.Strike: return strikeCooldown;
                case SkillType.Blast: return blastCooldown;
                case SkillType.Hex: return hexCooldown;
                case SkillType.Pounce: return pounceCooldown;
                case SkillType.Guard: return guardCooldown;
                case SkillType.Heal: return healCooldown;
                case SkillType.Rally: return rallyCooldown;
                case SkillType.Venom: return venomCooldown;
                case SkillType.Shock: return shockCooldown;
                case SkillType.Hinder: return hinderCooldown;
                case SkillType.Riposte: return riposteCooldown;
                case SkillType.Trick: return trickCooldown;
                case SkillType.Inspire: return inspireCooldown;
            }
            return 3;
        }

        public string DescribeSkill(SkillData s)
        {
            if (!string.IsNullOrEmpty(s.description)) return s.description;
            if (s.seal <= 0f && !s.cleanse && !s.ward && s.burn <= 0f && s.regrow <= 0f) return DescribeSkillBase(s);
            string seal = s.seal <= 0f ? "" : (s.seal >= 1f ? " Seals" : " " + Pct(s.seal) + " chance to seal") + " the target's Skill for " + sealTurns + " turns (bosses: its trait and special)"
                + (s.sealEnergy > 0 ? ", stealing " + s.sealEnergy + " energy" : "") + ".";
            seal += Extras(s.cleanse, s.ward) + BurnText(s.burn) + RegrowText(s.regrow, s.regrowTurns);
            if (s.sealOnly && s.type == SkillType.Shock) return "Hits one enemy for " + Pct(SkillPower(s)) + " ATK." + seal + " Cooldown: " + SkillCooldown(s) + " turns.";
            string b = DescribeSkillBase(s);
            int cdAt = b.LastIndexOf(" Cooldown:");
            return cdAt >= 0 ? b.Substring(0, cdAt) + seal + b.Substring(cdAt) : b + seal;
        }

        /// <summary>Fire-kissed (Cuica's Bonfire Mitote): the ultimate sets every ally's weapon alight.</summary>
        string FireKissText(float chance)
        {
            if (chance <= 0f) return "";
            return " Every ally is Fire-kissed for " + fireKissTurns + " turns: his attacks have a " + Pct(chance) + " chance to Burn.";
        }

        string BurnText(float chance)
        {
            if (chance <= 0f) return "";
            return (chance >= 1f ? " Every hit Burns" : " " + Pct(chance) + " chance per hit to Burn") + " (up to " + burnMaxStacks + " stacks: " + Pct(burnPower) + " ATK each per turn for " + burnTurns + " turns, and healing halved).";
        }

        public string RegrowText(float share, int turns)
        {
            if (share <= 0f || turns <= 0) return "";
            return " Every ally also regrows " + Pct(share) + " max HP at the start of his next " + (turns == 1 ? "turn." : turns + " turns.");
        }

        string Extras(bool cleanse, bool ward)
        {
            if (cleanse && ward) return " Cleanses one debuff from every ally and wards them against the next.";
            if (cleanse) return " Cleanses one debuff from every ally (a seal first).";
            if (ward) return " Wards every ally: the next debuff on them is blocked.";
            return "";
        }

        string DescribeSkillBase(SkillData s)
        {
            float p = SkillPower(s);
            string cd = " Cooldown: " + SkillCooldown(s) + " turns.";
            switch (s.type)
            {
                case SkillType.Strike: return s.winds > 0f ? "A heavy single-target blow for " + Pct(p) + " ATK that knocks the wind out of the enemy: its attack drops " + Pct(s.winds) + " through its next turn." + cd
                    : "A heavy single-target blow for " + Pct(p) + " ATK." + cd;
                case SkillType.Blast: return "Sweeps every enemy for " + Pct(p) + " ATK." + cd;
                case SkillType.Hex: return "Hits one enemy for " + Pct(p) + " ATK" + (s.rot > 0f ? ", cuts its DEF by " + Pct(hexDefenseDown) + " for " + buffTurns + " turns, and leaves a rot that never wears off: poison for " + Pct(poisonPower) + " ATK each turn, growing " + Pct(s.rot) + " stronger each turn, up to three times." : " and cuts its DEF by " + Pct(hexDefenseDown) + " for " + buffTurns + " turns.") + cd;
                case SkillType.Pounce: return "Leaping strike for " + Pct(p) + " ATK; the party gains " + pounceTeamEnergy + " energy." + cd;
                case SkillType.Guard: return "Taunts enemies for " + buffTurns + " turns and raises a shield worth " + Pct(p) + " max HP." + cd;
                case SkillType.Heal: return "Restores " + Pct(p) + " max HP plus " + Pct(healAtkRatio) + " ATK to every ally." + cd;
                case SkillType.Rally: return "Party ATK +" + Pct(p) + " for " + rallyTurns + " turns and +" + rallyEnergy + " energy." + cd;
                case SkillType.Venom: return "Hits one enemy for " + Pct(p) + " ATK and poisons it for " + poisonTurns + " turns (" + Pct(poisonPower) + " ATK each turn). Hits already-poisoned foes 30% harder." + cd;
                case SkillType.Shock: return "Hits one enemy for " + Pct(p) + " ATK and paralyzes it for " + paralyzeTurns + " turns (" + Pct(paralyzeSkip) + " chance to lose each turn" + (s.shockBosses ? ", bosses too)." : "; bosses " + Pct(bossParalyzeSkip) + ").") + (s.lostTurnEnergy > 0f ? " Every turn an enemy loses gives each ally " + Mathf.RoundToInt(s.lostTurnEnergy) + " energy." : "") + cd;
                case SkillType.Hinder: return "Hits one enemy for " + Pct(p) + " ATK, slows it by " + Pct(slowAmount) + " SPD (and " + Pct(slowDamageDown) + " damage) for " + buffTurns + " turns and pushes its turn back." + cd;
                case SkillType.Riposte: return "A fast strike for " + Pct(p) + " ATK, then SPD +20% and a counter stance: the next enemy to hit anyone on the team is answered with " + Pct(counterPower) + " ATK" + (s.counterAlly > 0f ? ", and your hardest-hitting ally strikes with him for " + Pct(s.counterAlly) + " of his own." : ".") + cd;
                case SkillType.Trick: return "Adapts to the fight: heals a badly hurt ally, executes a weakened foe, poisons a fresh one, or breaks a poisoned one's DEF. Base power " + Pct(p) + " ATK." + cd;
                case SkillType.Inspire: return "Party ATK +" + Pct(p) + " and SPD +" + Pct(inspireSpdUp) + " for " + inspireTurns + " turns, and +" + inspireEnergy + " energy." + cd;
            }
            return "";
        }

        /// <summary>Kemmet's judgment on a Stasis ultimate.</summary>
        public string JudgeText(UltimateData u)
        {
            if (u == null || u.judgeBelow <= 0f || u.type != UltimateType.Stasis) return "";
            return " Enemies under " + Pct(u.judgeBelow) + " HP are judged: " + (u.judgeBonus > 0 ? "+" + Pct(u.judgeBonus) + " damage from it, and " : "") + "paralyzed for " + judgeParalyzeTurns + (judgeParalyzeTurns == 1 ? " turn." : " turns.");
        }

        public string DescribeUltimate(UltimateData u)
        {
            if (!string.IsNullOrEmpty(u.description)) return u.description;
            string b = DescribeUltimateBase(u);
            string seal = (u.sealTurns > 0 ? " Seals every enemy hit for " + u.sealTurns + (u.sealTurns == 1 ? " turn." : " turns.") : "") + Extras(u.cleanse, u.ward) + BurnText(u.burn) + FireKissText(u.fireKiss) + JudgeText(u);
            if (seal == "") return b;
            int at = b.LastIndexOf(" Needs ");
            return at >= 0 ? b.Substring(0, at) + seal + b.Substring(at) : b + seal;
        }

        string DescribeUltimateBase(UltimateData u)
        {
            float p = UltimatePower(u);
            string cost = " Needs " + UltimateCost(u) + " energy.";
            switch (u.type)
            {
                case UltimateType.Nova: return "Cataclysm on all enemies for " + Pct(p) + " ATK." + cost;
                case UltimateType.Execute: return "One devastating blow for " + Pct(p) + " ATK, x" + executeLowHpBonus + " against targets under half HP." + cost;
                case UltimateType.Frenzy: return frenzyHits + " rapid hits on random enemies for " + Pct(p) + " ATK each." + cost;
                case UltimateType.Eclipse: return "All enemies take " + Pct(p) + " ATK and lose " + Pct(hexDefenseDown) + " DEF." + cost;
                case UltimateType.Sanctuary: if (u.regrow > 0f) return "Heals every ally for " + Pct(p) + " max HP." + RegrowText(u.regrow * UltimateCostPower(u), u.regrowTurns) + cost; return "Heals every ally for " + Pct(p) + " max HP and shields " + Pct(sanctuaryShield) + "." + cost;
                case UltimateType.Bulwark: return (u.strike > 0 ? "Strikes one enemy for " + Pct(u.strike * UltimateCostPower(u)) + " ATK, then shields" : "Shields") + " every ally for " + Pct(p) + " of this hero's max HP and taunts." + cost;
                case UltimateType.Plague: return "All enemies take " + Pct(p) + " ATK and are poisoned for " + poisonTurns + " turns." + cost;
                case UltimateType.Storm: return "All enemies take " + (u.hits > 1 ? u.hits + " hits of " + Pct(p) + " ATK each" : Pct(p) + " ATK") + ", with a " + Pct(stormParalyzeChance) + " chance each to be paralyzed for " + paralyzeTurns + " turns." + cost;
                case UltimateType.Stasis: return "All enemies take " + Pct(p) + " ATK, lose " + Pct(slowAmount) + " SPD and are pushed to the back of the turn order." + cost;
                case UltimateType.Anthem: return "Party ATK +" + Pct(p) + " and DEF +" + Pct(anthemDefUp) + " for " + (buffTurns + 1) + " turns, +" + anthemEnergy + " energy for allies, and a " + Pct(anthemHeal) + " heal." + cost;
                case UltimateType.Gambit: return "Reads the fight: a big party heal and shields when the team is hurt, a poisoning sweep against crowds, or a crushing paralyzing blow against a lone foe." + cost;
                case UltimateType.Flourish: return flourishHits + " flashing strikes on one enemy for " + Pct(p) + " ATK each. Every strike crits." + cost;
            }
            return "";
        }

        static string Pct(float v) { return Mathf.RoundToInt(v * 100) + "%"; }
    }
}
