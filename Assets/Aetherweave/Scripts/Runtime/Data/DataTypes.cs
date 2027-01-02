using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    public enum Element { Ember, Verdant, Tide, Solar, Arcane }
    /// <summary>Hero classes. Each archetype (Personality) is one class; see ClassInfo. DPS shows as Striker, Tank as Guardian, Vanguard as Duelist.</summary>
    public enum Role { DPS, Tank, Support, Healer, Vanguard, Afflictor, Controller, Specialist }
    public enum Personality { Cheerful, Stoic, Brooding, Fierce, Suave, Gracious, Honorable, Roguish }
    public enum SkillType { Strike, Blast, Hex, Pounce, Guard, Heal, Rally, Venom, Shock, Hinder, Riposte, Trick, Inspire }
    public enum UltimateType { Nova, Execute, Frenzy, Eclipse, Sanctuary, Bulwark, Plague, Storm, Stasis, Anthem, Gambit, Flourish }
    /// <summary>Append only. Picture: a full-screen story picture (label = its file name in Resources/Story/Pictures; empty puts it away).</summary>
    public enum StoryLineKind { Say, Narrate, Choice, Background, Sfx, Label, Jump, End, Name, Stage, Picture }
    /// <summary>A hero's face in a story line (expression sheets, one sprite each). Append only.</summary>
    public enum Emotion { Neutral, Happy, Serious, Surprised, Angry, Sad, Embarrassed, Confused,
        // Tezca's campaign poses (27 Dec). Append only: assets keep the number. A hero without one uses Emotions.Near.
        Teary, Yelling, Determined, Grieving, Awe, Frightened }

    public static class Emotions
    {
        /// <summary>The closest of the first eight feelings, for a hero (or townsperson) with no picture of this one.</summary>
        public static Emotion Near(Emotion e)
        {
            switch (e)
            {
                case Emotion.Teary: case Emotion.Grieving: return Emotion.Sad;
                case Emotion.Yelling: return Emotion.Angry;
                case Emotion.Determined: return Emotion.Serious;
                case Emotion.Awe: case Emotion.Frightened: return Emotion.Surprised;
            }
            return e;
        }
    }

    public enum MusicTrack { None, Home, Battle, Story, Custom }
    public enum StatKind { HP, ATK, DEF, SPD }
    public enum MonsterTrait { None, Drain, Harden, Sunder, Weaken, TwinStrike, Enrage, Seal,
        // the campaign's eight new enemies (balance plan, step 4). Append only.
        Marksman, Banner, Cover, Mend, Snare, Undertow, Rockslide, Vengeance,
        // the festival's (27 Dec): see BattleFestival.cs. Append only.
        Snatch, Plumage, Sneeze,
        // The Night of the Weighing's (27 Dec): see BattleWeighing.cs. Append only.
        StealHeart, Scatter, Gale, Swallow, Hoard,
        // six everyday enemies' own tricks (Kyle, 1 Jan 2027): see BattleTricks.cs. Append only.
        Lure, Shell, Quills, Sunblast, Scent, BigSwing }
    /// <summary>Battle rows. Melee single-target moves can only reach the enemy front row while it stands; ranged and magic reach anyone.</summary>
    public enum AttackReach { Melee, Ranged }
    /// <summary>How a move uses the enemy rows. Sweep: every enemy it picks comes from the front row. Pierce: the hit also
    /// strikes the enemy behind its target. Snipe: may aim at the back row, and auto prefers it.</summary>
    public enum RowAttack { None, Sweep, Pierce, Snipe }
    /// <summary>Team formations: Shield Wall is 3 front + 2 back (front row takes less damage); Arrow Line is 2 front + 3 back
    /// (back row heals more). Stored as numbers: only append.</summary>
    public enum Formation { ShieldWall, ArrowLine }
    public enum AuraShape { Bubble, Ring, Hexagon }
    // Armory, Gear and AwakeningShard are retired and unused. They stay as placeholders because assets store these enums as numbers:
    // removing them would renumber every value after them.
    public enum ShopSection { Deals, Armory, Summoning, Supplies, Exchange, TotemHall, Tianguis, Beyond }   // Tianguis: sell crops, buy seeds; Beyond: the Bound from Beyond reward shop (append-only)
    public enum ShopItemKind { Gems, Gold, SummonTicket, Gear, XpTonic, BondTreat, AwakeningShard, Selector, StaminaDrink, EventCurrency, SkillScroll, ElderTome, FangCrystal, Totem3, Totem4, Totem5, Moonglint, Selector4, Costume, FarmSeeds, RareSeeds }   // XpTonic now gives Atole (Chinampa Fields, 22 Dec)
    public enum TowerRule { None, MaxRarity, SingleElement }
    public enum MoveKind { Attack, Skill, Ultimate }
    public enum EventMissionKind { Battle, Story, Trial }
    public enum Currency { Gold, Gems }

    /// <summary>A relic's type fixes what its main effect can be (relics overhaul, 22 Dec 2026).</summary>
    public enum RelicType { Charm, Talisman, Idol, Locket }

    public enum ModKind { HPPct, ATKPct, DEFPct, SPD, CritRate, CritDamage, StartEnergy, SkillPower, UltPower, Healing, DamageReduction, StatusChance, Resolve }   // Resolve added 22 Dec 2026 (appended: saved relics keep their numbers)

    /// <summary>A stat change from a weapon, relic or dungeon blessing. Percentages are fractions (0.1 = 10%).</summary>
    [Serializable]
    public class StatMod
    {
        public ModKind kind;
        public float value;

        public StatMod() { }
        public StatMod(ModKind k, float v) { kind = k; value = v; }

        public string Text { get { return ModInfo.Text(kind, value); } }
    }

    /// <summary>Archetypes are classes: each personality fights in one role.</summary>
    public static class ClassInfo
    {
        public static Role Of(Personality p)
        {
            switch (p)
            {
                case Personality.Honorable: return Role.Tank;
                case Personality.Fierce: return Role.DPS;
                case Personality.Brooding: return Role.Afflictor;
                case Personality.Stoic: return Role.Controller;
                case Personality.Cheerful: return Role.Support;
                case Personality.Gracious: return Role.Healer;
                case Personality.Suave: return Role.Vanguard;
                case Personality.Roguish: return Role.Specialist;
            }
            return Role.DPS;
        }

        public static Personality Archetype(Role r)
        {
            foreach (Personality p in Enum.GetValues(typeof(Personality))) if (Of(p) == r) return p;
            return Personality.Fierce;
        }

        public static string Name(Role r)
        {
            switch (r)
            {
                case Role.DPS: return "Striker";
                case Role.Tank: return "Guardian";
                case Role.Vanguard: return "Duelist";
            }
            return r.ToString();
        }

        public static string Passive(Role r)
        {
            switch (r)
            {
                case Role.Tank: return "Guardian: takes 8% less damage. Taunts and shields the party.";
                case Role.DPS: return "Striker: deals 10% more damage. Big single hits and cleaves.";
                case Role.Afflictor: return "Afflictor: basic attacks and skills may poison (20%). Poison and paralysis.";
                case Role.Controller: return "Controller: deals 30% more damage to slowed foes. Slowed foes act later and hit 20% softer.";
                case Role.Support: return "Support: the party starts every battle with +15 energy (once per team). Buffs ATK, SPD and DEF.";
                case Role.Healer: return "Healer: +30% healing, heals cleanse debuffs, and overhealing becomes a shield (up to 20% max HP). Heals and shields the party.";
                case Role.Vanguard: return "Duelist: +12% crit rate, and crits restore 8 energy. Fast strikes and counterattacks.";
                case Role.Specialist: return "Specialist: +12% skill and ultimate power, and can equip any class's weapons. Skills adapt to the fight: heal, poison, execute or break.";
            }
            return "";
        }
    }

    public static class ModInfo
    {
        public static string Name(ModKind k)
        {
            switch (k)
            {
                case ModKind.HPPct: return "HP";
                case ModKind.ATKPct: return "ATK";
                case ModKind.DEFPct: return "DEF";
                case ModKind.SPD: return "SPD";
                case ModKind.CritRate: return "Crit rate";
                case ModKind.CritDamage: return "Crit damage";
                case ModKind.StartEnergy: return "Starting energy";
                case ModKind.SkillPower: return "Skill power";
                case ModKind.UltPower: return "Ultimate power";
                case ModKind.Healing: return "Healing done";
                case ModKind.DamageReduction: return "Damage taken";
                case ModKind.StatusChance: return "Status chance";
                case ModKind.Resolve: return "Resolve";
            }
            return k.ToString();
        }

        public static bool Flat(ModKind k) { return k == ModKind.SPD || k == ModKind.StartEnergy; }

        public static string Text(ModKind k, float v)
        {
            if (k == ModKind.DamageReduction) return "Damage taken −" + Mathf.RoundToInt(v * 100) + "%";
            return Name(k) + " +" + (Flat(k) ? Mathf.RoundToInt(v).ToString() : (v * 100).ToString(v * 100 < 10 ? "0.#" : "0") + "%");
        }

        public static string Summary(ModTotals t)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (t.hpPct > 0) parts.Add(Text(ModKind.HPPct, t.hpPct));
            if (t.atkPct > 0) parts.Add(Text(ModKind.ATKPct, t.atkPct));
            if (t.defPct > 0) parts.Add(Text(ModKind.DEFPct, t.defPct));
            if (t.spd > 0) parts.Add(Text(ModKind.SPD, t.spd));
            if (t.critRate > 0) parts.Add(Text(ModKind.CritRate, t.critRate));
            if (t.critDamage > 0) parts.Add(Text(ModKind.CritDamage, t.critDamage));
            if (t.startEnergy > 0) parts.Add(Text(ModKind.StartEnergy, t.startEnergy));
            if (t.skillPower > 0) parts.Add(Text(ModKind.SkillPower, t.skillPower));
            if (t.ultPower > 0) parts.Add(Text(ModKind.UltPower, t.ultPower));
            if (t.healing > 0) parts.Add(Text(ModKind.Healing, t.healing));
            if (t.damageReduction > 0) parts.Add(Text(ModKind.DamageReduction, t.damageReduction));
            if (t.statusChance > 0) parts.Add(Text(ModKind.StatusChance, t.statusChance));
            if (t.resolve > 0) parts.Add(Text(ModKind.Resolve, t.resolve));
            return string.Join(" · ", parts.ToArray());
        }
    }

    /// <summary>All modifiers on a hero, summed.</summary>
    public class ModTotals
    {
        public float hpPct, atkPct, defPct, spd, critRate, critDamage, startEnergy, skillPower, ultPower, healing, damageReduction, statusChance, resolve;

        public void Add(StatMod m, float scale = 1f)
        {
            if (m == null) return;
            float v = m.value * scale;
            switch (m.kind)
            {
                case ModKind.HPPct: hpPct += v; break;
                case ModKind.ATKPct: atkPct += v; break;
                case ModKind.DEFPct: defPct += v; break;
                case ModKind.SPD: spd += v; break;
                case ModKind.CritRate: critRate += v; break;
                case ModKind.CritDamage: critDamage += v; break;
                case ModKind.StartEnergy: startEnergy += v; break;
                case ModKind.SkillPower: skillPower += v; break;
                case ModKind.UltPower: ultPower += v; break;
                case ModKind.Healing: healing += v; break;
                case ModKind.DamageReduction: damageReduction += v; break;
                case ModKind.StatusChance: statusChance += v; break;
                case ModKind.Resolve: resolve += v; break;
            }
        }
    }

    [Serializable]
    public class RewardItem
    {
        public ShopItemKind kind = ShopItemKind.Gold;
        public int amount = 1000;
    }

    public static class PersonalityInfo
    {
        public static string Describe(Personality p)
        {
            switch (p)
            {
                case Personality.Cheerful: return "Bright and earnest";
                case Personality.Stoic: return "Calm and collected";
                case Personality.Brooding: return "Dark and defiant";
                case Personality.Fierce: return "Strong and proud";
                case Personality.Suave: return "Charming and smooth";
                case Personality.Gracious: return "Noble and kind";
                case Personality.Honorable: return "Loyal and steadfast";
                case Personality.Roguish: return "Sly and daring";
            }
            return "";
        }
    }

    public static class ElementInfo
    {
        static readonly Color[] colors =
        {
            new Color32(255, 106, 61, 255), new Color32(56, 211, 159, 255), new Color32(61, 155, 255, 255),
            new Color32(255, 201, 61, 255), new Color32(176, 107, 255, 255)
        };
        public static Color Color(Element e) { return colors[(int)e]; }
        public static string Name(Element e) { return e.ToString(); }

        /// <summary>Ember beats Verdant, Verdant beats Tide, Tide beats Ember; Solar and Arcane beat each other.</summary>
        public static bool Beats(Element attacker, Element defender)
        {
            switch (attacker)
            {
                case Element.Ember: return defender == Element.Verdant;
                case Element.Verdant: return defender == Element.Tide;
                case Element.Tide: return defender == Element.Ember;
                case Element.Solar: return defender == Element.Arcane;
                case Element.Arcane: return defender == Element.Solar;
            }
            return false;
        }

        public static bool Resists(Element attacker, Element defender)
        {
            if (attacker == Element.Solar || attacker == Element.Arcane) return false;
            return Beats(defender, attacker);
        }
    }

    [Serializable]
    public class SkillData
    {
        public string name = "New Skill";
        public SkillType type = SkillType.Strike;
        [Tooltip("Damage or effect multiplier. Leave at -1 to use the default from the Battle Config.")]
        public float power = -1f;
        [Tooltip("Turns between uses. -1 uses the Battle Config default.")]
        public int cooldown = -1;
        public BattleEffect effect;
        [TextArea(2, 4)] public string description;
        [Header("Seal")]
        [Tooltip("Chance (0-1) to seal each enemy the skill hits: a sealed hero can't use his Skill, a sealed enemy loses its trait and boss special, for BattleConfig.sealTurns of its own turns. The hero's status chance adds to it.")]
        [Range(0f, 1f)] public float seal;
        [Tooltip("The seal replaces the skill's own ailment (a Shock skill seals instead of paralyzing).")]
        public bool sealOnly;
        [Tooltip("Energy the hero gains for each seal he lands (Jasper's Pickpocket steals a little).")]
        public float sealEnergy;
        [Header("Cleanse and Ward")]
        [Tooltip("Removes one debuff from every ally: an ultimate seal first, then a seal, then the strongest stat cut.")]
        public bool cleanse;
        [Tooltip("Gives every ally a Ward: it blocks the next debuff (seal, ultimate seal or stat cut), lasting up to BattleConfig.wardTurns of his turns.")]
        public bool ward;
        [Tooltip("Riposte only: the counter stance answers every enemy hit until his next turn, not just the first.")]
        public bool counterAll;
        [Tooltip("Riposte only: when he counters, the ally with the highest attack strikes too, for this share of that ally's ATK (Xico's Obsidian Answer).")]
        [Range(0f, 2f)] public float counterAlly;
        [Tooltip("Strike only: cuts the target's ATK by this share through its next turn (Bram's Tail Slam).")]
        [Range(0f, 1f)] public float winds;
        [Tooltip("Shock only: his paralysis costs a boss its turn as often as anyone else (Nsaku's Chain Rush).")]
        public bool shockBosses;
        [Tooltip("Shock only: energy every ally gains each time an enemy loses a turn to his paralysis.")]
        public float lostTurnEnergy;
        [Tooltip("His poison never wears off and grows by this share each turn, up to three times as strong; a Hex skill with it also poisons (Lanu's Thorn-Rot).")]
        [Range(0f, 1f)] public float rot;
        [Tooltip("Chance (0-1) per hit to add a Burn stack (up to BattleConfig.burnMaxStacks): fire damage each turn and halved healing.")]
        [Range(0f, 1f)] public float burn;
        [Header("Regrowth")]
        [Tooltip("Heals every ally this share of max HP at the start of each of his next regrowTurns turns (0 = none).")]
        [Range(0f, 1f)] public float regrow;
        public int regrowTurns;
    }

    /// <summary>What a hero's three Ascension milestones add to his moves (see Ascension.Milestones for when each opens).
    /// Leave a field at 0/false when the hero doesn't use it.</summary>
    [Serializable]
    public class MilestoneData
    {
        [Tooltip("Milestone 1: the Skill also gives every ally Regrowth, this share of max HP a turn.")]
        [Range(0f, 1f)] public float skillRegrow;
        public int skillRegrowTurns;
        [Tooltip("Milestone 2 (passive): every ally starts the battle with a Ward.")]
        public bool startWard;
        [Tooltip("Milestone 3: once a battle, an ally who would fall while Regrowth is on him survives at 1 HP.")]
        public bool regrowSave;
    }

    [Serializable]
    public class UltimateData
    {
        public string name = "New Ultimate";
        public UltimateType type = UltimateType.Nova;
        [Tooltip("Damage or effect multiplier. Leave at -1 to use the default from the Battle Config.")]
        public float power = -1f;
        [Tooltip("Energy this ultimate needs. 0 uses the Battle Config's (100). Power follows cost: at 80 it does 80% of its usual, at 120 it does 120%. Keep to 80, 100 or 120; a Support never goes below 100 (their ultimates feed the team energy).")]
        public float cost;
        [Tooltip("Bulwark only: also charges one enemy for this share of ATK, reaching and piercing like the hero's attack (0 = no hit).")]
        public float strike;
        [Tooltip("Seals every enemy the ultimate hits for this many of their turns (0 = no seal; bosses take half, at least 1).")]
        public int sealTurns;
        [Tooltip("Removes one debuff from every ally (ultimate seal, then seal, then the strongest stat cut).")]
        public bool cleanse;
        [Tooltip("Gives every ally a Ward that blocks the next debuff.")]
        public bool ward;
        [Tooltip("After the ultimate, every ally heals this share of his max HP (0.08 = 8%).")]
        [Range(0f, 1f)] public float allyHeal;
        [Tooltip("Gambit only: its healing mode also removes one debuff from every ally.")]
        public bool healModeCleanse;
        [Tooltip("Chance (0-1) per hit to add a Burn stack.")]
        [Range(0f, 1f)] public float burn;
        [Tooltip("Fire-kissed: every ally's basic attacks get this chance (0-1) to Burn for BattleConfig.fireKissTurns of his turns; the caster's status chance adds to it (0 = none; Cuica 0.25).")]
        [Range(0f, 1f)] public float fireKiss;
        [Tooltip("Stasis only: enemies under this share of max HP are judged: they take judgeBonus more damage from it and are paralyzed (0 = no judgment; Kemmet 0.5).")]
        [Range(0f, 1f)] public float judgeBelow;
        [Tooltip("Extra damage on judged enemies (0.5 = +50%).")]
        public float judgeBonus;
        [Tooltip("Sanctuary only: heals every ally this share of max HP at the start of each of his next regrowTurns turns, in place of the Sanctuary shield (0 = none; Ollin 0.06).")]
        [Range(0f, 1f)] public float regrow;
        public int regrowTurns;
        [Tooltip("Storm only: how many times every enemy is hit (0 or 1 = once; power is per hit). Lin's Thousand-Leaf Storm: 3.")]
        public int hits;
        public BattleEffect effect;
        public bool playCutIn = true;
        [TextArea(2, 4)] public string description;
    }

    /// <summary>An alternate outfit. Costumes are owned through event rewards (SaveData.costumesOwned, "hero id/costume id");
    /// test mode opens them all. Looks only: no stat changes.</summary>
    [Serializable]
    public class CostumeData
    {
        [Tooltip("The art key: Resources/Costumes/Portraits, Full and Sheets hold <hero id>_<this id>. Also the owned-costume key. Empty for a hand-made costume (its name is the key).")]
        public string id;
        public string name = "New Costume";
        [Tooltip("Hand-made replacement portrait. Leave empty to use the art from the id, or (with no id art) to recolour the default portrait with the tint.")]
        public Sprite portrait;
        public Color tint = Color.white;
        [Tooltip("Set by content updates: the costume has a reference sheet in Resources/Costumes/Sheets.")]
        public bool hasSheet;
        [NonSerialized] public bool artLoaded;
        [NonSerialized] public Sprite idPortrait, idFull;
    }

    [Serializable]
    public class StatModifiers
    {
        public float hp = 1f, atk = 1f, def = 1f;
        public int speedBonus;
    }

    [Serializable]
    public class StoryChoice
    {
        public string text = "Choice";
        [TextArea(2, 4)] public string reply;
        [Tooltip("Optional label to jump to after this choice.")]
        public string jumpLabel;
    }

    [Serializable]
    public class StoryLine
    {
        public StoryLineKind kind = StoryLineKind.Say;
        public CharacterData speaker;
        public EnemyData enemySpeaker;
        public string speakerNameOverride;
        [TextArea(2, 6)] public string text;
        public Sprite background;
        public AudioClip sfx;
        public string label;
        public int costume = -1;
        [Tooltip("The speaker's expression (heroes with expression art).")]
        public Emotion emotion = Emotion.Neutral;
        public List<StoryChoice> choices = new List<StoryChoice>();
        [Header("Staging")]
        [Tooltip("How the speaker comes on stage if they are not there yet: walk, run, leap, stride, fade, drop, rise. Empty walks in. On a Stage line, pass runs them right across the stage and away.")]
        public string enter;
        [Tooltip("After this line the speaker leaves: walk, run, flee, leap, stride, fade, sink. \"stay\" keeps them on stage to the end of the scene.")]
        public string exit;
        [Tooltip("The side they come from or leave by: left or right. Empty picks the nearer side.")]
        public string side;
        [Tooltip("Where they stand: left, centerleft, center, centerright, right. Empty finds a place.")]
        public string at;
        [Tooltip("A movement on this line: hop, bounce, shake, lunge, recoil, slump, nod, turn. On a Stage line with no one named, quake shakes the scene.")]
        public string react;
    }

    [Serializable]
    public class EnemyWave
    {
        public List<EnemyData> enemies = new List<EnemyData>();
    }

    [Serializable]
    public class BannerData
    {
        public string id = "banner";
        public string name = "New Banner";
        public string subtitle;
        public Sprite image;
        public bool limited;
        [Tooltip("Limited banners only: the last day it runs (yyyy-MM-dd). The day after, it closes and its featured hero joins the standard banner (and his signature weapon the standard weapon pool).")]
        public string endDate = "";
        [Tooltip("Optional: the first day it opens (yyyy-MM-dd). Before then it's hidden.")]
        public string startDate = "";
        public CharacterData featured5;
        public List<CharacterData> featured4 = new List<CharacterData>();
        [Range(0, 1)] public float featured5Chance = 0.5f;
        [Range(0, 1)] public float featured4Chance = 0.5f;
        public bool enabled = true;
        [Tooltip("Test (owner, 21 Dec): 3- and 4-star results are half heroes, half weapons; a 4-star weapon makes the next 4-star a hero. 5-stars stay heroes.")]
        public bool mixWeapons;
        [Tooltip("Opens once this campaign stage is cleared (empty: always open). Test mode opens it at once.")]
        public string opensAfter = "";
        [Tooltip("Shown in test mode only.")]
        public bool testOnly;
        [Tooltip("The banner's own heroes: summons of a rarity it lists come from here (other rarities from the standard pool). Empty: the standard pool.")]
        public List<CharacterData> pool = new List<CharacterData>();
    }

    [Serializable]
    public class RarityStats
    {
        public int rarity;
        public float hp, atk, def;
    }

    [Serializable]
    public class RoleStats
    {
        public Role role;
        public float hp = 1, atk = 1, def = 1;
        public int speed = 100;
    }

    [Serializable]
    public class PersonalityGreeting
    {
        public Personality personality;
        public string morning, afternoon, evening, night;
    }

    [Serializable]
    public class SoundEntry
    {
        public string key;
        public AudioClip clip;
        [Range(0, 1.5f)] public float volume = 1f;
    }

    [Serializable]
    public class NamedSprite
    {
        public string key;
        public Sprite sprite;
    }
}

namespace Aetherweave
{
    /// <summary>A free extra story for a hero, opened by clearing the campaign stage where he was a boss.</summary>
    [System.Serializable]
    public class BonusStory
    {
        public CharacterData hero;
        public string stage;
        public StoryScene story;
    }
}
