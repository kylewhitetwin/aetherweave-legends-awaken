using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    public enum ActionKind { Attack, Skill, Ultimate, Defend }
    public enum BattleStep { HeroTurn, EnemyTurn, WaveCleared, Victory, Defeat }
    public enum BattleEventType { WaveStart, Lunge, Damage, Heal, Shield, Buff, Death, SkillCast, UltimateCast, BossSpecial, Taunt, Defend, Trait, Revive }

    public class StatusEffect
    {
        public StatKind stat;
        public float value;
        public int turns;
        public int stamp;
    }

    public class BattleUnit
    {
        public int uid;
        /// <summary>Which side he is on: the player's (true) or the enemy's.</summary>
        public bool isHero;
        /// <summary>The hero whose moves he fights with. Set on the player's own side, and on the Threadbound: shadows of heroes on the
        /// enemy's side (EnemyData.threadbound; BattleShadows.cs).</summary>
        public CharacterData hero;
        /// <summary>He fights with a hero's own attack, Skill, Ultimate and energy.</summary>
        public bool Kit { get { return hero != null; } }
        /// <summary>A Threadbound: a hero's moves on the enemy's side.</summary>
        public bool Shadow { get { return hero != null && !isHero; } }
        public EnemyData enemy;
        public string name;
        public Element element;
        public float maxHp, hp, atk, def, spd;
        public float energy, shield;
        /// <summary>The energy his ultimate needs, which is also the most he can hold.</summary>
        public float ultCost = 100f;
        public int milestones;
        /// <summary>A lent hero (HeroEntry.loan) and the level he fights at.</summary>
        public bool loan;
        public int level;
        public int cooldown, taunt, tauntStamp, turns, slot, costume;
        public bool dead, isBoss, defending, enraged;
        /// <summary>A fallen Vengeance enemy whose comrades have already roared.</summary>
        public bool avenged;
        /// <summary>The festival's enemies (BattleFestival.cs): feathers left on the Plume King, how often he has whistled;
        /// a Snatcher with a feather in its paws, and one that got away (it counts as dead, but nobody beat it).</summary>
        public int feathers, whistles;
        /// <summary>The round it joined the fight (a Snatcher runs away some rounds later).</summary>
        public int cameAt;
        public bool hasFeather, fled;
        /// <summary>The Weighing's enemies (BattleWeighing.cs): a scarab carrying a heart and whose it is; the scarab that has
        /// this hero's; the owl on the ground; whom the Hungry One has in its cheeks, and its health when it swallowed him.</summary>
        public bool hasHeart, landed, swallowed;
        public BattleUnit heartOf, heartTaken, swallowing;
        public float swallowHp;
        /// <summary>He lost his last turn to a stun, so he can't be stunned again until he has had one.</summary>
        public bool stunRest;
        /// <summary>Round-based enrage stacks gained so far (BattleConfig.bossEnrageRound).</summary>
        public int furyStacks;
        /// <summary>Stands in the back row (heroes: by formation slot; enemies: EnemyData.backRow). See BattleEngine.FrontRow.</summary>
        public bool backRow;
        public float atkMul = 1f, skillMul = 1f, ultMul = 1f, critRate, critDamage, healing, damageReduction, statusChance;
        /// <summary>Relic Resolve: the chance to shrug off an enemy's Seal, Ultimate seal, Burn or stat cut (capped by BattleConfig.resolveCap).</summary>
        public float resolve;
        /// <summary>Hero class (heroes only).</summary>
        public Role cls;
        /// <summary>His personality, which is his subclass (owner, 22 Dec 2026); pure = it matches his class.</summary>
        public Personality sub;
        public bool pure;
        // status effects (heroes inflict these on enemies)
        public float poison;
        public int poisonTurns, paralyzed;
        /// <summary>Seal (owner, 21 Dec): turns left with the Skill locked (heroes) or the trait and boss special off (enemies);
        /// ultSealed locks a hero's Ultimate (a boss's once-per-fight seal). Counted in the unit's own turns (EndTurn).</summary>
        public int sealLeft, ultSealed, sealImmune, sealStamp;
        /// <summary>A boss has used its once-per-fight ultimate seal.</summary>
        public bool ultSealUsed;
        /// <summary>Ward: blocks the next debuff on this unit; wardTurns is how long it lasts (own turns).</summary>
        public int wardTurns, wardStamp;
        /// <summary>Regrowth: healing at the start of this unit's next turns. One entry per move: casting the same move again
        /// refreshes its entry; a Skill's and an Ultimate's run side by side.</summary>
        public readonly List<Regrowth> regrowth = new List<Regrowth>();
        public int RegrowTurns { get { int n = 0; foreach (var r in regrowth) n = Mathf.Max(n, r.turns); return n; } }
        /// <summary>Fire-kissed (Cuica's Bonfire Mitote): for this many of his own turns, each basic attack may Burn its target.
        /// fireKissFrom is the dancer who lit it (his milestones count); fireKissStamp marks the turn it was given, which doesn't use one up.</summary>
        public int fireKissTurns; public float fireKissChance; public BattleUnit fireKissFrom; public int fireKissStamp = -1;
        /// <summary>Burn: stacks (up to BattleConfig.burnMaxStacks) of fire damage each turn; a burning unit heals less.</summary>
        public int burnStacks, burnTurns;
        public float burnDmg;
        public BattleUnit burner;
        public bool Burning { get { return burnStacks > 0 && burnTurns > 0; } }
        public BattleUnit poisoner, paralyzer;
        /// <summary>Lanu's rot: this poison never wears off and grows by this share each turn, up to three times its first strength.</summary>
        public float rot, rotCap;
        /// <summary>Duelist counter stance: answers the next enemy hit before their next turn.</summary>
        public bool counter;
        /// <summary>The counter stance answers every hit until his next turn (SkillData.counterAll).</summary>
        public bool counterAll;
        // Ascension milestones (BattleMilestones.cs)
        public int markTurns, markStamp, thornsTurns, thornsStamp, hotTurns, gritStacks;
        public float hotShare, ultDamage;
        public BattleUnit hotSource, healFocus;
        public bool oathUsed, firstStrikeDone, shade, halfMarked, delayNext, reviveUsed;
        /// <summary>Lanu playing dead (once a battle): enemies leave him alone until his next turn.</summary>
        public bool possum, possumUsed;
        /// <summary>The everyday tricks (BattleTricks.cs): a crab shut in its shell; a soldier with his sword up; how brightly a golem glows (2: it blasts next);
        /// the hounds' mark on a hero; the round a moth last ate his light.</summary>
        public bool shelled, raised; public int sunGlow, scentTurns, scentStamp, sippedRound = -1;
        public bool Slowed { get { foreach (var b in buffs) if (b.stat == StatKind.SPD && b.value < 0) return true; return false; } }
        public readonly List<StatusEffect> buffs = new List<StatusEffect>();
        public float damageDealt;
        /// <summary>Health and shields he gave his allies (with damageDealt: who was the best of the fight).</summary>
        public float helped;

        public float HpRatio { get { return maxHp > 0 ? hp / maxHp : 0; } }

        public float Stat(StatKind k)
        {
            float b = k == StatKind.ATK ? atk : k == StatKind.DEF ? def : k == StatKind.SPD ? spd : maxHp;
            float m = 1f;
            foreach (var s in buffs) if (s.stat == k) m += s.value;
            return b * Mathf.Max(0.3f, m);
        }

        public Sprite Art
        {
            get
            {
                if (isHero && hero != null) return hero.GetBattleSprite(costume);
                return enemy != null ? enemy.portrait : null;
            }
        }

        public Color Tint
        {
            get
            {
                if (isHero && hero != null) return hero.GetTint(costume);
                return enemy != null ? enemy.tint : Color.white;
            }
        }
    }

    /// <summary>One move's Regrowth on a unit.</summary>
    public class Regrowth
    {
        public BattleUnit source;
        public ActionKind move;
        public float share;
        public int turns;
        public BattleEffect effect;
    }

    /// <summary>What a unit is under, as it shows on him in the battle (StageFx.Wear). Noted on every event, so a status appears when
    /// its event is played and not when the turn was worked out.</summary>
    public struct Signs
    {
        public bool shield, ward, seal, stun, poison, up, down, regrow, taunt, counter, kiss, mark, thorns, rage, shelled, raised, scent; public int burn, glow;
        public static Signs Of(BattleUnit u)
        {
            var s = new Signs(); if (u == null || u.dead) return s;
            s.shield = u.shield >= 1f; s.ward = u.wardTurns > 0; s.seal = u.sealLeft > 0 || u.ultSealed > 0; s.stun = u.paralyzed > 0; s.poison = u.poisonTurns > 0; s.burn = u.Burning ? u.burnStacks : 0; s.regrow = u.regrowth.Count > 0;
            s.taunt = u.taunt > 0; s.counter = u.counter; s.kiss = u.fireKissTurns > 0; s.mark = u.markTurns > 0; s.thorns = u.thornsTurns > 0; s.rage = u.enraged || u.furyStacks > 0;
            s.shelled = u.shelled && u.sealLeft <= 0; s.raised = u.raised; s.glow = u.sunGlow; s.scent = u.scentTurns > 0;
            foreach (var b in u.buffs) { if (b.turns > 999) continue; if (b.value >= 0f) s.up = true; else s.down = true; }
            return s;
        }
    }

    public class BattleEvent
    {
        public BattleEventType type;
        public BattleUnit source;
        BattleUnit to;
        /// <summary>Whom it happened to. Setting it also notes his health, shield and whether he had fallen right then, so the bars
        /// can follow the hits as they are played instead of jumping to the turn's end (Kyle, 29 Dec).</summary>
        public BattleUnit target { get { return to; } set { to = value; if (value != null) { hpNow = value.hp; shieldNow = value.shield; deadNow = value.dead; signs = Signs.Of(value); } } }
        public Signs signs;
        public float hpNow, shieldNow;
        public bool deadNow;
        public int amount;
        public bool crit, weak, resisted, guarded;
        public string text;
        public BattleEffect effect;
        public Element element;
    }

    /// <summary>The result of BattleEngine.Preview.</summary>
    public class ActionPreview
    {
        public readonly List<BattleUnit> targets = new List<BattleUnit>();
        /// <summary>Expected damage of one hit on each target (no critical hit, no random spread).</summary>
        public readonly Dictionary<BattleUnit, int> damage = new Dictionary<BattleUnit, int>();
        public readonly HashSet<BattleUnit> weak = new HashSet<BattleUnit>(), resisted = new HashSet<BattleUnit>();
        /// <summary>True when the action helps allies (heal, shield, buff) instead of hitting foes.</summary>
        public bool allies;
        public int hits = 1;
        public bool spreads;
        /// <summary>Frenzy: the hits land on random foes.</summary>
        public bool randomTargets;
    }

    public class HeroEntry
    {
        public CharacterData character;
        public HeroStats stats;
        public int costume;
        public int atkLv = 1, skillLv = 1, ultLv = 1;
        /// <summary>Weapon, relic and blessing modifiers not already folded into stats.</summary>
        public ModTotals mods = new ModTotals();
        /// <summary>Starting HP as a share of max (dungeon runs carry damage between floors).</summary>
        public float hpStart = 1f;
        /// <summary>Starting energy; below 0 uses the normal start.</summary>
        public float energyStart = -1f;
        /// <summary>Ascension milestones open (0-3), see Ascension.Milestones.</summary>
        public int milestones;
        /// <summary>The hero's slot in the team (0-4), which sets the row; -1 uses the order in the list.</summary>
        public int slot = -1;
        /// <summary>Lent for this fight: not the player's own copy (who may still be owned). level is the level he fights at (own heroes too: it gives SPD against lower enemies).</summary>
        public bool loan;
        public int level;
    }

    public class BattleSimResult
    {
        public bool won;
        public int rounds, turns, heroDeaths;
        public Dictionary<string, float> damage = new Dictionary<string, float>();
    }

    /// <summary>
    /// Turn-based battle rules with no Unity scene dependency. The BattleScreen drives it and animates its events;
    /// the Battle Lab runs it headless to simulate many fights.
    /// </summary>
    public partial class BattleEngine
    {
        public readonly BattleConfig cfg;
        public readonly StageData stage;
        readonly System.Random rng;
        public readonly List<BattleUnit> heroes = new List<BattleUnit>();
        public readonly List<BattleUnit> enemies = new List<BattleUnit>();
        readonly List<BattleUnit> queue = new List<BattleUnit>();
        public int wave = -1, round, stamp, totalTurns;
        /// <summary>The round the current wave began on (boss enrage counts rounds from here).</summary>
        public int waveStartRound;
        /// <summary>Rounds fought in the current wave so far.</summary>
        public int WaveRound { get { return round - waveStartRound; } }
        public BattleUnit current;
        public bool over, won;
        /// <summary>The boss was brought down to the stage's mark (StageData.winAt): the fight is won there and then, with him still
        /// standing, and the story takes over. The screens skip the victory cheer.</summary>
        public bool Yielded { get; private set; }
        int uidCounter;

        /// <summary>Whether damage just taken by t brings him to the stage's mark. From then on nobody can be hurt and the next
        /// Advance ends the fight; he keeps at least 1 HP, however hard the last blow was.</summary>
        bool Yields(BattleUnit t)
        {
            if (stage == null || stage.winAt <= 0f || t == null || t.isHero || !t.isBoss || HasNextWave || t.hp > t.maxHp * stage.winAt) return false;
            t.hp = Mathf.Max(1f, t.hp);
            return Yielded = true;
        }

        /// <summary>The words over the end of a fight.</summary>
        public string EndText(bool victory)
        {
            if (!victory) return "Defeat";
            if (!Yielded) return "Victory";
            var b = enemies.Find(e => e.isBoss);
            return (b != null ? b.name : "The enemy") + " gives ground";
        }

        /// <summary>The team's formation: which slots stand in front, and its row bonus.</summary>
        public readonly Formation formation;

        /// <summary>The first fight of a new game (1-1 with the tutorial on; owner, 27 Dec): no hero falls below 1 HP.</summary>
        public bool heroesHold;
        /// <summary>While the battle lesson runs, the last enemy standing doesn't fall below 1 HP, so every step gets its turn.</summary>
        public bool lastFoeHolds;
        bool LastFoe(BattleUnit t) { if (t.isHero || wave < WaveCount - 1) return false; foreach (var e in enemies) if (e != t && !e.dead) return false; return true; }

        public BattleEngine(StageData stage, List<HeroEntry> team, BattleConfig cfg, int seed) : this(stage, team, cfg, seed, Formation.ShieldWall) { }

        public BattleEngine(StageData stage, List<HeroEntry> team, BattleConfig cfg, int seed, Formation formation)
        {
            this.cfg = cfg;
            this.formation = formation;
            this.stage = stage;
            rng = new System.Random(seed);
            var res = new Dictionary<Element, int>();
            foreach (var h in team)
            {
                int n;
                res.TryGetValue(h.character.element, out n);
                res[h.character.element] = n + 1;
            }
            for (int i = 0; i < team.Count && i < 5; i++)
            {
                var h = team[i];
                int same = res[h.character.element];
                float bonus = same >= 3 ? cfg.resonance3 : same == 2 ? cfg.resonance2 : 0f;
                heroes.Add(new BattleUnit
                {
                    uid = uidCounter++, isHero = true, hero = h.character, name = h.character.ShortName,
                    element = h.character.element, maxHp = h.stats.hp, hp = Mathf.Max(1f, Mathf.Round(h.stats.hp * Mathf.Clamp01(h.hpStart))), atk = h.stats.atk * (1 + bonus),
                    def = h.stats.def, spd = h.stats.spd + (stage != null ? cfg.LeadSpeed(h.level, stage.level) : 0), ultCost = cfg.UltimateCost(h.character.ultimate), energy = Mathf.Min(cfg.UltimateCost(h.character.ultimate), (h.energyStart >= 0 ? h.energyStart : cfg.startEnergy) + h.mods.startEnergy), slot = i, costume = h.costume,
                    atkMul = cfg.MoveMultiplier(MoveKind.Attack, h.atkLv), skillMul = cfg.MoveMultiplier(MoveKind.Skill, h.skillLv) * (1 + h.mods.skillPower), ultMul = cfg.MoveMultiplier(MoveKind.Ultimate, h.ultLv) * (1 + h.mods.ultPower),
                    critRate = h.mods.critRate, critDamage = h.mods.critDamage, healing = h.mods.healing, damageReduction = Mathf.Min(0.6f, h.mods.damageReduction),
                    statusChance = h.mods.statusChance, resolve = Mathf.Min(cfg.resolveCap, h.mods.resolve), cls = h.character.Class, sub = h.character.personality, pure = ClassInfo.Of(h.character.personality) == h.character.Class, milestones = h.milestones, loan = h.loan, level = h.level,
                    backRow = (h.slot >= 0 ? h.slot : i) >= BattleConfig.FrontCount(formation)
                });
            }
            FormationBonus(heroes, formation);
            // Ascension passives: every ally starts with a Ward
            StartWards(heroes);
            ClassPassives(heroes);
        }

        void StartWards(List<BattleUnit> side)
        {
            if (side.Exists(u => { var m = Milestone(u, 2); return m != null && m.startWard; }))
                foreach (var a in side) a.wardTurns = cfg.wardTurns;
        }

        /// <summary>Shield Wall's front row takes less damage; Arrow Line's back row hits and heals harder. For both sides (the Threadbound).</summary>
        void FormationBonus(List<BattleUnit> side, Formation formation)
        {
            foreach (var u in side)
            {
                if (formation == Formation.ShieldWall && !u.backRow) u.damageReduction = Mathf.Min(0.6f, u.damageReduction + cfg.shieldWallFrontReduction);
                if (formation == Formation.ArrowLine && u.backRow)
                {
                    u.healing += cfg.arrowLineBackHealing;
                    u.skillMul *= 1f + cfg.arrowLineBackSkillPower; u.ultMul *= 1f + cfg.arrowLineBackSkillPower;
                    u.energy = Mathf.Min(u.ultCost, u.energy + cfg.arrowLineBackStartEnergy);
                    u.spd += cfg.arrowLineBackSpd;
                    u.critRate += cfg.arrowLineBackCrit;
                    u.atk *= 1f + cfg.arrowLineBackAtk;
                }
            }
        }

        /// <summary>What a team's classes and personalities give it from the start: the player's own, and the Threadbound's.</summary>
        void ClassPassives(List<BattleUnit> heroes)
        {
            // class passives (a pure hero's are stronger: his personality matches his class)
            bool supported = false, cheered = false;
            foreach (var u in heroes)
            {
                float pu = Pure(u);
                switch (u.cls)
                {
                    case Role.Tank: u.damageReduction = Mathf.Min(0.6f, u.damageReduction + cfg.guardianDamageTaken * pu); break;
                    case Role.Healer: u.healing += cfg.healerHealing * pu; break;
                    case Role.Vanguard: u.critRate += cfg.duelistCrit * pu; break;
                    case Role.Specialist: u.skillMul *= 1 + cfg.specialistPower * pu; u.ultMul *= 1 + cfg.specialistPower * pu; break;
                    case Role.Support: if (!supported) { supported = true; foreach (var a in heroes) a.energy = Mathf.Min(a.ultCost, a.energy + cfg.supportStartEnergy * pu); } break;
                }
                // subclass: a mixed hero's personality lends him a small taste of its class
                if (u.pure) continue;
                switch (u.sub)
                {
                    case Personality.Honorable: u.damageReduction = Mathf.Min(0.6f, u.damageReduction + cfg.subHonorableGuard); break;
                    case Personality.Suave: u.critRate += cfg.subSuaveCrit; break;
                    case Personality.Roguish: u.skillMul *= 1 + cfg.subRoguishPower; u.ultMul *= 1 + cfg.subRoguishPower; break;
                    case Personality.Cheerful: if (!cheered) { cheered = true; foreach (var a in heroes) a.energy = Mathf.Min(a.ultCost, a.energy + cfg.subCheerfulEnergy); } break;
                }
            }
        }

        /// <summary>What happened at the start of the current turn (Regrowth). Filled by Advance; play it before the unit acts.</summary>
        public readonly List<BattleEvent> turnStart = new List<BattleEvent>();
        /// <summary>The once-per-battle save (Ollin's third milestone) has been used.</summary>
        public bool regrowSaveUsed;
        bool shadowSaveUsed;

        static MilestoneData Milestone(BattleUnit u, int n) { return u != null && u.hero != null && u.milestones >= n ? u.hero.milestones : null; }

        void GiveRegrowth(BattleUnit src, ActionKind move, float share, int turns, BattleEffect fx, List<BattleEvent> ev)
        {
            if (share <= 0f || turns <= 0) return;
            foreach (var a in Allies(src))
            {
                a.regrowth.RemoveAll(r => r.source == src && r.move == move);
                a.regrowth.Add(new Regrowth { source = src, move = move, share = share, turns = turns, effect = fx });
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = a, text = "Regrowth" });
            }
        }

        /// <summary>Heals from each Regrowth on the unit. Unlike a Healer's cast heal it clears no stat cuts, and past full HP it is
        /// lost unless BattleConfig.regrowOverheal is on. The healer's healing bonus counts even after he falls; Burn halves it.</summary>
        void TickRegrowth(BattleUnit u, List<BattleEvent> ev)
        {
            for (int i = 0; i < u.regrowth.Count; i++)
            {
                var r = u.regrowth[i];
                r.turns--;
                float amount = u.maxHp * r.share * (1f + (r.source != null ? r.source.healing : 0f)) * (u.isHero ? cfg.heroHealing : cfg.enemyHealing);
                if (u.Burning) amount *= 1f - cfg.burnHealCut;
                int n = Mathf.RoundToInt(amount);
                float over = u.hp + n - u.maxHp;
                if (over < n)   // not already at full HP
                {
                    u.hp = Mathf.Min(u.maxHp, u.hp + n);
                    if (r.source != null) r.source.helped += n - Mathf.Max(0f, over);
                    ev.Add(new BattleEvent { type = BattleEventType.Heal, source = r.source, target = u, amount = Mathf.RoundToInt(n - Mathf.Max(0f, over)), effect = r.effect, element = r.source != null ? r.source.element : u.element });
                }
                if (cfg.regrowOverheal && over > 0)
                {
                    float s = Mathf.Min(over, u.maxHp * cfg.healerOverhealCap - u.shield);
                    if (s >= 1) AddShield(r.source, u, s, ev, r.effect);
                }
            }
            u.regrowth.RemoveAll(r => r.turns <= 0);
        }

        /// <summary>Ollin's third milestone: once a battle, a hero under his Regrowth who would fall holds on at 1 HP.</summary>
        bool RegrowSave(BattleUnit t, List<BattleEvent> ev)
        {
            if (!t.Kit || (t.isHero ? regrowSaveUsed : shadowSaveUsed)) return false;
            var r = t.regrowth.Find(x => { var m = Milestone(x.source, 3); return m != null && m.regrowSave; });
            if (r == null) return false;
            if (t.isHero) regrowSaveUsed = true; else shadowSaveUsed = true;
            t.hp = 1;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = r.source, target = t, text = "Held on!" });
            return true;
        }

        public IEnumerable<BattleUnit> All { get { foreach (var u in heroes) yield return u; foreach (var u in enemies) yield return u; } }
        public int WaveCount { get { return stage.waves.Count; } }
        public bool HasNextWave { get { return wave < WaveCount - 1; } }

        public static List<BattleUnit> Alive(List<BattleUnit> l)
        {
            var r = new List<BattleUnit>();
            foreach (var u in l) if (!u.dead) r.Add(u);
            return r;
        }

        public List<BattleUnit> Foes(BattleUnit u) { return Alive(u.isHero ? enemies : heroes); }
        public List<BattleUnit> Allies(BattleUnit u) { return Alive(u.isHero ? heroes : enemies); }

        // ---------- rows ----------

        /// <summary>The living units of a side that stand in front. When the whole front row has fallen, the back row becomes the front.</summary>
        public static List<BattleUnit> FrontRow(List<BattleUnit> side)
        {
            var alive = Alive(side);
            var f = alive.FindAll(x => !x.backRow);
            return f.Count > 0 ? f : alive;
        }

        /// <summary>The living units still behind a standing front row (empty once the front row has fallen).</summary>
        public static List<BattleUnit> BackRow(List<BattleUnit> side)
        {
            var alive = Alive(side);
            if (!alive.Exists(x => !x.backRow)) return new List<BattleUnit>();
            return alive.FindAll(x => x.backRow);
        }

        /// <summary>The side this unit fights against, the fallen included.</summary>
        List<BattleUnit> Against(BattleUnit u) { return u != null && !u.isHero ? heroes : enemies; }

        /// <summary>Whether a living unit counts as standing in front right now.</summary>
        public bool InFront(BattleUnit u) { return u != null && FrontRow(u.isHero ? heroes : enemies).Contains(u); }

        /// <summary>How a hero's move uses the enemy rows.</summary>
        public static RowAttack RowOf(BattleUnit u, ActionKind k)
        {
            if (u == null || u.hero == null) return RowAttack.None;
            var row = k == ActionKind.Attack ? u.hero.attackRow : k == ActionKind.Skill ? u.hero.skillRow : k == ActionKind.Ultimate ? u.hero.ultRow : RowAttack.None;
            if (k == ActionKind.Ultimate && M(u, "pip", 3)) row = RowAttack.Pierce;   // Pip's Bloom Charge also strikes the enemy behind its target
            PxRowOf(u, k, ref row);
            return row;
        }

        /// <summary>Whether a hero's move aims at one chosen enemy (and so has to respect reach).</summary>
        public static bool SingleTarget(BattleUnit u, ActionKind k)
        {
            if (u == null || u.hero == null) return false;
            switch (k)
            {
                case ActionKind.Attack: return true;
                case ActionKind.Skill:
                    var st = u.hero.skill.type;
                    return st != SkillType.Blast && st != SkillType.Guard && st != SkillType.Heal && st != SkillType.Rally && st != SkillType.Inspire;
                case ActionKind.Ultimate:
                    var ut = u.hero.ultimate.type;
                    return ut == UltimateType.Execute || ut == UltimateType.Flourish || ut == UltimateType.Gambit;
            }
            return false;
        }

        /// <summary>True when the move can only reach the enemy front row: melee moves, and every Sweep or Pierce move (Snipe never).</summary>
        public static bool NeedsFront(BattleUnit u, ActionKind k)
        {
            var r = RowOf(u, k);
            if (r == RowAttack.Snipe) return false;
            if (r == RowAttack.Sweep || r == RowAttack.Pierce) return true;
            return u != null && u.hero != null && u.hero.attackReach == AttackReach.Melee;
        }

        /// <summary>The enemies a hero's move may be aimed at.</summary>
        public List<BattleUnit> LegalTargets(BattleUnit u, ActionKind k)
        {
            if (u != null && u.Kit && SingleTarget(u, k))
            {
                var held = Taunters(u);
                if (held.Count > 0) return held;   // a Threadbound who taunts has to be dealt with first
                if (u.isHero && enemies.Exists(x => x.Shadow && x.possum))
                {
                    // a shadow playing possum is left alone while anyone else stands, as the heroes' own is
                    var up = (NeedsFront(u, k) ? FrontRow(enemies) : Alive(enemies)).FindAll(x => !Away(x)); if (up.Count == 0) up = Alive(enemies).FindAll(x => !Away(x)); if (up.Count > 0) return up;
                }
                if (NeedsFront(u, k)) { var f = FrontRow(Against(u)); if (u.Shadow) foreach (var h in heroes) if (!h.dead && h.taunt > 0 && !f.Contains(h)) f.Add(h); return f; }
            }
            return Alive(Against(u));
        }

        /// <summary>Whether a hero may aim this move at that enemy (a melee move can't reach the back row while the front row stands).</summary>
        public bool CanTarget(BattleUnit u, ActionKind k, BattleUnit t)
        {
            if (t == null || t.dead || u == null || t.isHero == u.isHero) return false;
            return LegalTargets(u, k).Contains(t);
        }

        /// <summary>The enemy standing behind a front-row target (same place in its row), for Pierce. Null when nobody is behind.</summary>
        public BattleUnit Behind(BattleUnit t)
        {
            if (t == null) return null;
            var side = t.isHero ? heroes : enemies;
            var front = FrontRow(side);
            var back = BackRow(side);
            int i = front.IndexOf(t);
            if (i < 0 || back.Count == 0) return null;
            return back[Mathf.Clamp(i, 0, back.Count - 1)];
        }

        /// <summary>The foes a hero's spread move hits: only the front row for a Sweep, else everyone.</summary>
        List<BattleUnit> Spread(BattleUnit u, ActionKind k) { return RowOf(u, k) == RowAttack.Sweep ? FrontRow(Against(u)) : Foes(u); }

        RowAttack acting;   // the row behaviour of the hero move being resolved (for Pierce in HitT)

        /// <summary>A single-target hit from the move being resolved: Pierce also strikes the enemy behind.</summary>
        int HitT(BattleUnit a, BattleUnit t, float mult, List<BattleEvent> ev, BattleEffect fx, bool forceCrit = false)
        {
            var behind = acting == RowAttack.Pierce ? Behind(t) : null;
            int d = Hit(a, t, mult, ev, fx, forceCrit);
            if (behind != null && !behind.dead) Hit(a, behind, mult * cfg.pierceBehindPower, ev, fx, forceCrit);
            return d;
        }

        /// <summary>Enemies enrage when a fight drags on (bosses always, the rest with BattleConfig.allEnemiesEnrage): +bossEnrageAtk ATK at round bossEnrageRound of their wave and every bossEnrageEvery rounds after.</summary>
        void BossFury(BattleUnit u, List<BattleEvent> ev)
        {
            if ((!u.isBoss && !cfg.allEnemiesEnrage) || u.dead || cfg.bossEnrageRound <= 0 || cfg.bossEnrageAtk <= 0) return;
            int r = WaveRound;
            int want = r < cfg.bossEnrageRound ? 0 : 1 + (r - cfg.bossEnrageRound) / Mathf.Max(1, cfg.bossEnrageEvery);
            if (want <= u.furyStacks) return;
            int add = want - u.furyStacks;
            u.furyStacks = want;
            for (int i = 0; i < add; i++) u.buffs.Add(new StatusEffect { stat = StatKind.ATK, value = cfg.bossEnrageAtk, turns = 9999, stamp = stamp });
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Fury" });
            ev.Add(new BattleEvent { type = BattleEventType.Buff, target = u, amount = Mathf.RoundToInt(cfg.bossEnrageAtk * add * 100), text = "ATK" });
        }

        public List<BattleEvent> NextWave()
        {
            caughtBefore += CaughtHere(); freedBefore += FreedHere();
            foreach (var h in heroes) { h.swallowed = false; h.heartTaken = null; h.scentTurns = 0; }
            wave++;
            waveStartRound = round;
            enemies.Clear();
            queue.Clear();
            var w = stage.waves[wave];
            int lv = stage.level;
            float pw = stage.enemyPower > 0 ? stage.enemyPower : 1f, pa = (stage.enemyAttack > 0 ? stage.enemyAttack : 1f) * TestMode.FightRisk(stage);
            for (int i = 0; i < w.enemies.Count; i++)
            {
                var e = w.enemies[i];
                if (e == null) continue;
                if (e.threadbound && e.bossHero != null) { enemies.Add(ShadowUnit(e, i, pw, pa)); continue; }
                float hp = e.hpMultiplier * cfg.EnemyHp(lv) * pw;
                enemies.Add(new BattleUnit
                {
                    uid = uidCounter++, isHero = false, enemy = e, name = e.displayName, element = e.element,
                    maxHp = Mathf.Round(hp), hp = Mathf.Round(hp), atk = Mathf.Round(e.atkMultiplier * cfg.EnemyAtk(lv) * pa),
                    def = cfg.EnemyDef(lv) * Mathf.Max(0.1f, e.defMultiplier), spd = e.speed, slot = i, isBoss = e.isBoss, backRow = e.backRow,
                    cameAt = round, feathers = e.trait == MonsterTrait.Plumage ? PlumeCount : 0
                });
            }
            ShadowsArrive();
            // the Unweighed's own scarabs come carrying hearts
            if (enemies.Exists(x => x.enemy.trait == MonsterTrait.Hoard)) foreach (var x in enemies) if (x.enemy.trait == MonsterTrait.StealHeart) x.hasHeart = true;
            return new List<BattleEvent> { new BattleEvent { type = BattleEventType.WaveStart, amount = wave + 1 } };
        }

        public BattleStep Advance()
        {
            turnStart.Clear();
            return Next();
        }

        BattleStep Next()
        {
            if (Yielded) { over = true; won = true; return BattleStep.Victory; }
            if (Alive(heroes).Count == 0) { over = true; won = false; return BattleStep.Defeat; }
            if (Alive(enemies).Count == 0)
            {
                if (HasNextWave) return BattleStep.WaveCleared;
                over = true; won = true; return BattleStep.Victory;
            }
            queue.RemoveAll(u => u.dead);
            if (queue.Count == 0)
            {
                round++;
                foreach (var u in All) if (!u.dead) queue.Add(u);
                queue.Sort((a, b) => b.Stat(StatKind.SPD).CompareTo(a.Stat(StatKind.SPD)));
                MsRoundStart();
            }
            current = queue[0];
            queue.RemoveAt(0);
            stamp++;
            totalTurns++;
            if (current.cooldown > 0) current.cooldown--;
            if (current.Kit && current.backRow && (current.isHero ? formation : stage.ThreadFormation) == Formation.ArrowLine && cfg.arrowLineBackEnergyPerTurn > 0) GainEnergy(current, cfg.arrowLineBackEnergyPerTurn);
            current.defending = false; // a guard lasts until the defender's next turn
            current.counter = false; current.counterAll = false;
            if (current.regrowth.Count > 0) TickRegrowth(current, turnStart);
            if (current.isHero) ShadowTicks(current, turnStart);
            if (Swallowed(current, turnStart) || Stunned(current, turnStart)) { EndTurn(current); return Next(); }   // a sneeze cost him the turn
            return current.isHero ? BattleStep.HeroTurn : BattleStep.EnemyTurn;
        }

        /// <summary>The units that will act next, current first.</summary>
        public List<BattleUnit> TurnOrder(int max)
        {
            var l = new List<BattleUnit>();
            if (current != null && !current.dead) l.Add(current);
            foreach (var u in queue) if (!u.dead && l.Count < max) l.Add(u);
            return l;
        }

        public void EndTurn(BattleUnit u)
        {
            foreach (var b in u.buffs) if (b.stamp != stamp) b.turns--;
            u.buffs.RemoveAll(b => b.turns <= 0);
            if (u.taunt > 0 && u.tauntStamp != stamp) u.taunt--;
            // seals count down on the sealed unit's own turns (not the turn they landed on); then a short immunity
            if (u.sealStamp != stamp)
            {
                if (u.sealImmune > 0) u.sealImmune--;
                if (u.sealLeft > 0 && --u.sealLeft == 0) u.sealImmune = cfg.sealImmuneTurns;
                if (u.ultSealed > 0) u.ultSealed--;
            }
            if (u.wardTurns > 0 && u.wardStamp != stamp) u.wardTurns--;
            if (u.scentTurns > 0 && u.scentStamp != stamp) u.scentTurns--;
            MsEndTurn(u);
        }

        public bool CanUse(BattleUnit u, ActionKind k)
        {
            if (u == null || u.dead || !u.Kit) return false;
            if (k == ActionKind.Skill) return u.cooldown <= 0 && u.sealLeft <= 0;
            if (k == ActionKind.Ultimate) return u.energy >= u.ultCost && u.ultSealed <= 0;
            return true;
        }

        public BattleUnit DefaultTarget(BattleUnit forHero) { return DefaultTarget(forHero, ActionKind.Attack); }

        /// <summary>The enemy a hero's move goes for by default: within reach, a Snipe prefers the back row, then an
        /// element advantage (lowest HP), then a boss, then the first.</summary>
        public BattleUnit DefaultTarget(BattleUnit forHero, ActionKind kind)
        {
            if (forHero != null && forHero.Shadow) return ShadowTarget(forHero, kind);
            var f = forHero != null && forHero.isHero ? LegalTargets(forHero, kind) : Alive(enemies);
            if (f.Count == 0) return null;
            if (forHero != null && RowOf(forHero, kind) == RowAttack.Snipe)
            {
                var back = BackRow(enemies);
                if (back.Count > 0) f = back;
            }
            if (f.Exists(e => e.shelled) && f.Exists(e => !e.shelled)) f = f.FindAll(e => !e.shelled);   // a shut crab can wait
            if (forHero != null)
            {
                BattleUnit best = null;
                foreach (var e in f) if (ElementInfo.Beats(forHero.element, e.element) && (best == null || e.hp < best.hp)) best = e;
                if (best != null) return best;
            }
            foreach (var e in f) if (e.isBoss) return e;
            return f[0];
        }

        public ActionKind AutoAction(BattleUnit u, out BattleUnit target)
        {
            var k = AutoKind(u, out target);
            if (target == null || !CanTarget(u, k, target)) target = DefaultTarget(u, k);
            return k;
        }

        /// <summary>Auto leaves ready Ultimates alone (the player saves them).</summary>
        public bool keepUlts;

        ActionKind AutoKind(BattleUnit u, out BattleUnit target)
        {
            target = DefaultTarget(u, ActionKind.Attack);
            // a Regrowth ultimate has no shield to give a healthy team: wait for someone to be hurt
            var ult = u.hero.ultimate;
            if (!keepUlts && CanUse(u, ActionKind.Ultimate) && (ult.regrow <= 0f || Allies(u).Exists(a => a.HpRatio < cfg.autoRegrowUltBelowHp))) { target = DefaultTarget(u, ActionKind.Ultimate); return ActionKind.Ultimate; }
            bool healReady = CanUse(u, ActionKind.Skill) && u.hero.skill.type == SkillType.Heal;
            if (CanUse(u, ActionKind.Skill) && (u.hero.skill.type == SkillType.Venom || u.hero.skill.type == SkillType.Shock || u.hero.skill.type == SkillType.Hinder))
            {
                // status skills go on the foe that doesn't have that status yet, if any (within the skill's reach)
                target = DefaultTarget(u, ActionKind.Skill);
                foreach (var f in LegalTargets(u, ActionKind.Skill))
                {
                    bool has = u.hero.skill.type == SkillType.Venom ? f.poisonTurns > 0 : u.hero.skill.type == SkillType.Shock ? f.paralyzed > 0 : f.Slowed;
                    if (!has) { target = f; break; }
                }
            }
            if (CanUse(u, ActionKind.Skill))
            {
                if (u.hero.skill.type != SkillType.Heal)
                {
                    if (!(u.hero.skill.type == SkillType.Venom || u.hero.skill.type == SkillType.Shock || u.hero.skill.type == SkillType.Hinder)) target = DefaultTarget(u, ActionKind.Skill);
                    return ActionKind.Skill;
                }
                foreach (var a in Allies(u)) if (a.HpRatio < 0.6f || (u.hero.skill.cleanse && (a.sealLeft > 0 || a.ultSealed > 0))) return ActionKind.Skill;
            }
            if (!healReady && u.isHero && u.HpRatio < cfg.autoDefendBelowHp && Alive(enemies).Count > 0) return ActionKind.Defend;
            return ActionKind.Attack;
        }

        // ---------- actions ----------

        public List<BattleEvent> HeroAct(BattleUnit u, ActionKind kind, BattleUnit target)
        {
            spreading = u != null && (!SingleTarget(u, kind) || RowOf(u, kind) == RowAttack.Sweep);
            var ev = new List<BattleEvent>();
            if (target == null || target.dead || (SingleTarget(u, kind) && !CanTarget(u, kind, target))) target = DefaultTarget(u, kind);
            var c = u.hero;
            MsTurnStart(u, ev);
            acting = RowOf(u, kind); moving = kind; pricked = null;
            switch (kind)
            {
                case ActionKind.Attack:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    HitT(u, target, u.atkMul, ev, null);
                    GainEnergy(u, cfg.energyOnAttack);
                    if (u.fireKissTurns > 0 && target != null && !target.dead && rng.NextDouble() < u.fireKissChance) { Burn(u, target, ev); MsFireKissBurn(u.fireKissFrom, ev); }
                    break;
                case ActionKind.Skill:
                    hitLog.Clear(); hitAll.Clear(); logging = true;
                    skillCaster = u;
                    Tally(kind);
                    DoSkill(u, c.skill, target, ev);
                    logging = false;
                    if (c.skill.seal > 0f)
                        foreach (var t in hitLog)
                            if (!t.dead && rng.NextDouble() < c.skill.seal + u.statusChance && Seal(u, t, cfg.sealTurns, ev) && c.skill.sealEnergy > 0)
                                GainEnergy(u, c.skill.sealEnergy);
                    CleanseWard(u, c.skill.cleanse, c.skill.ward, ev);
                    GiveRegrowth(u, ActionKind.Skill, c.skill.regrow * u.skillMul, c.skill.regrowTurns, c.skill.effect, ev);
                    { var m = Milestone(u, 1); if (m != null) GiveRegrowth(u, ActionKind.Skill, m.skillRegrow * u.skillMul, m.skillRegrowTurns, c.skill.effect, ev); }
                    if (c.skill.burn > 0f) foreach (var t in hitAll) if (!t.dead && rng.NextDouble() < c.skill.burn + u.statusChance) Burn(u, t, ev);
                    MsAfterSkill(u, target, ev);
                    skillCaster = null;
                    break;
                case ActionKind.Ultimate:
                    hitLog.Clear(); hitAll.Clear(); logging = true;
                    float dealtBefore = u.damageDealt;
                    PxBeforeUltimate(u, ev);
                    ultCaster = u;
                    Tally(kind);
                    DoUltimate(u, c.ultimate, target, ev);
                    ultCaster = null;
                    u.ultDamage = u.damageDealt - dealtBefore;
                    logging = false;
                    if (c.ultimate.sealTurns > 0) foreach (var t in hitLog) if (!t.dead) Seal(u, t, c.ultimate.sealTurns, ev);
                    CleanseWard(u, c.ultimate.cleanse, c.ultimate.ward, ev);
                    GiveRegrowth(u, ActionKind.Ultimate, c.ultimate.regrow * u.ultMul * cfg.UltimateCostPower(c.ultimate), c.ultimate.regrowTurns, c.ultimate.effect, ev);
                    if (c.ultimate.allyHeal > 0f) foreach (var a in Allies(u)) Heal(u, a, a.maxHp * c.ultimate.allyHeal, ev, c.ultimate.effect);
                    if (c.ultimate.burn > 0f) foreach (var t in hitAll) if (!t.dead && rng.NextDouble() < c.ultimate.burn + u.statusChance) Burn(u, t, ev);
                    if (c.ultimate.fireKiss > 0f) FireKiss(u, c.ultimate.fireKiss, ev);
                    MsAfterUltimate(u, ev);
                    break;
                case ActionKind.Defend:
                    u.defending = true; LoseScent(u, ev);
                    GainEnergy(u, cfg.energyOnDefend);
                    ev.Add(new BattleEvent { type = BattleEventType.Defend, source = u, target = u, amount = Mathf.RoundToInt(cfg.energyOnDefend), effect = cfg.defendEffect, element = u.element });
                    break;
            }
            // Fire-kissed counts down after each of his own actions, but not the one that lit it
            if (u.fireKissTurns > 0 && u.fireKissStamp != stamp && --u.fireKissTurns == 0) u.fireKissFrom = null;
            // Gracious subclass: after his action he tends the most injured ally
            if (Sub(u, Personality.Gracious) && !u.dead)
            {
                BattleUnit low = null;
                foreach (var a in Allies(u)) if (!a.dead && a.hp < a.maxHp && (low == null || a.HpRatio < low.HpRatio)) low = a;
                if (low != null) Heal(u, low, low.maxHp * cfg.subGraciousHeal, ev, null);
            }
            acting = RowAttack.None; moving = ActionKind.Defend;
            Prick(u, ev);
            return ev;
        }

        /// <summary>A pure hero's class passive multiplier (his personality matches his class).</summary>
        float Pure(BattleUnit u) { return u != null && u.Kit && u.pure ? 1f + cfg.pureBonus : 1f; }

        /// <summary>A mixed hero whose personality (subclass) is p.</summary>
        static bool Sub(BattleUnit u, Personality p) { return u != null && u.Kit && !u.pure && u.sub == p; }

        void DoSkill(BattleUnit u, SkillData s, BattleUnit t, List<BattleEvent> ev)
        {
            float p = cfg.SkillPower(s) * u.skillMul * MsSkillPower(u, s);
            ev.Add(new BattleEvent { type = BattleEventType.SkillCast, source = u, text = s.name, effect = s.effect, element = u.element });
            GainEnergy(u, cfg.energyOnSkill);
            switch (s.type)
            {
                case SkillType.Strike:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    HitT(u, t, p, ev, s.effect);
                    if (s.winds > 0f && t != null && !t.dead) AddBuff(t, StatKind.ATK, -s.winds, ev, 1);   // through the target's next turn
                    break;
                case SkillType.Blast:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    foreach (var f in Spread(u, ActionKind.Skill)) Hit(u, f, p, ev, s.effect);
                    break;
                case SkillType.Hex:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    HitT(u, t, p, ev, s.effect);
                    if (s.rot > 0f && t != null && !t.dead) Poison(u, t, ev);
                    if (t != null && !t.dead) AddBuff(t, StatKind.DEF, -cfg.hexDefenseDown, ev);
                    break;
                case SkillType.Pounce:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    HitT(u, t, p * MsPounceBonus(u, t), ev, s.effect);
                    foreach (var a in Allies(u)) GainEnergy(a, cfg.pounceTeamEnergy);
                    break;
                case SkillType.Guard:
                    u.taunt = cfg.buffTurns; u.tauntStamp = stamp;
                    ev.Add(new BattleEvent { type = BattleEventType.Taunt, source = u, target = u, effect = s.effect });
                    {
                        // young Ollin's Mind the Step! (owner-approved, 23 Dec): the shield goes to the ally with the least HP
                        // Suamo's Gilded Vow (owner-approved kit, 25 Dec): he brushes gold dust over the most hurt ally and it shields them
                        var shieldOn = u.hero != null && u.hero.id == "ollin" ? OllinGuardTarget(u) : u.hero != null && u.hero.id == "brannoc" ? (MostHurt(u) ?? u) : u;
                        AddShield(u, shieldOn, (shieldOn == u ? u.maxHp : shieldOn.maxHp) * p, ev, s.effect);
                        MsGildedVow(u, shieldOn, ev);
                    }
                    break;
                case SkillType.Heal:
                    foreach (var a in Allies(u)) Heal(u, a, a.maxHp * p + u.atk * cfg.healAtkRatio, ev, s.effect);
                    break;
                case SkillType.Rally:
                    foreach (var a in Allies(u)) { AddBuff(a, StatKind.ATK, p, ev, cfg.rallyTurns); GainEnergy(a, cfg.rallyEnergy); }
                    break;
                case SkillType.Venom:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    if (t != null && t.poisonTurns > 0) p *= 1.3f;
                    HitT(u, t, p, ev, s.effect);
                    if (t != null && !t.dead) Poison(u, t, ev);
                    break;
                case SkillType.Shock:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    HitT(u, t, p, ev, s.effect);
                    if (t != null && !t.dead && !s.sealOnly) Paralyze(u, t, ev);
                    break;
                case SkillType.Hinder:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    HitT(u, t, p, ev, s.effect);
                    if (t != null && !t.dead) Slow(t, ev);
                    break;
                case SkillType.Riposte:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    HitT(u, t, p, ev, s.effect);
                    AddBuff(u, StatKind.SPD, 0.2f, ev);
                    u.counter = true; u.counterAll = s.counterAll;
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Counter stance" });
                    break;
                case SkillType.Trick:
                    Trick(u, t, p, s.effect, ev);
                    break;
                case SkillType.Inspire:
                    foreach (var a in Allies(u))
                    {
                        AddBuff(a, StatKind.ATK, p, ev, cfg.inspireTurns);
                        AddBuff(a, StatKind.SPD, cfg.inspireSpdUp, ev, cfg.inspireTurns);
                        GainEnergy(a, cfg.inspireEnergy);
                    }
                    break;
            }
            u.cooldown = cfg.SkillCooldown(s);
        }

        /// <summary>The Specialist's adaptive skill: the most useful of four moves for the moment.</summary>
        void Trick(BattleUnit u, BattleUnit t, float p, BattleEffect fx, List<BattleEvent> ev)
        {
            BattleUnit hurt = null;
            foreach (var a in Allies(u)) if (a.HpRatio < 0.5f && (hurt == null || a.HpRatio < hurt.HpRatio)) hurt = a;
            if (hurt != null)
            {
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Trick: Patch Up" });
                Heal(u, hurt, hurt.maxHp * 0.17f * p / cfg.trickPower + u.atk * 0.5f, ev, fx);
                foreach (var a in Allies(u)) if (a != hurt) Heal(u, a, a.maxHp * 0.04f, ev, fx);
                return;
            }
            BattleUnit low = null;
            foreach (var f in LegalTargets(u, ActionKind.Skill)) if (f.HpRatio < 0.4f && (low == null || f.hp < low.hp)) low = f;
            ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
            if (low != null)
            {
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = low, text = "Trick: Finisher" });
                HitT(u, low, p * 1.4f, ev, fx);
                return;
            }
            if (t == null || t.dead) t = DefaultTarget(u, ActionKind.Skill);
            if (t == null) return;
            if (t.poisonTurns <= 0)
            {
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = t, text = "Trick: Dirty Blade" });
                HitT(u, t, p * 0.8f, ev, fx);
                if (!t.dead) Poison(u, t, ev);
            }
            else
            {
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = t, text = "Trick: Sunder" });
                HitT(u, t, p, ev, fx);
                if (!t.dead) AddBuff(t, StatKind.DEF, -cfg.hexDefenseDown, ev);
            }
        }

        void DoUltimate(BattleUnit u, UltimateData ul, BattleUnit t, List<BattleEvent> ev)
        {
            float p = cfg.UltimatePower(ul) * u.ultMul;
            u.energy = 0;
            ev.Add(new BattleEvent { type = BattleEventType.UltimateCast, source = u, text = ul.name, effect = ul.effect, element = u.element });
            switch (ul.type)
            {
                case UltimateType.Nova:
                    foreach (var f in Spread(u, ActionKind.Ultimate)) Hit(u, f, p, ev, ul.effect);
                    break;
                case UltimateType.Execute:
                    if (t == null || t.dead) t = DefaultTarget(u, ActionKind.Ultimate);
                    if (t != null) HitT(u, t, t.HpRatio < 0.5f ? p * cfg.executeLowHpBonus : p, ev, ul.effect);
                    break;
                case UltimateType.Frenzy:
                    BattleUnit lastF = null;
                    for (int i = 0; i < cfg.frenzyHits + MsExtraHits(u); i++)
                    {
                        var f = Spread(u, ActionKind.Ultimate);
                        if (f.Count == 0) break;
                        // Bram's Death Roll: the first two hits land on the same target
                        var pick = i == 1 && MsSameTarget(u) && lastF != null && f.Contains(lastF) ? lastF : f[rng.Next(f.Count)];
                        lastF = pick;
                        Hit(u, pick, p, ev, ul.effect);
                    }
                    break;
                case UltimateType.Eclipse:
                    foreach (var f in Spread(u, ActionKind.Ultimate))
                    {
                        Hit(u, f, p, ev, ul.effect);
                        if (!f.dead) AddBuff(f, StatKind.DEF, -cfg.hexDefenseDown, ev);
                    }
                    break;
                case UltimateType.Sanctuary:
                    foreach (var a in Allies(u)) { Heal(u, a, a.maxHp * p, ev, ul.effect); if (ul.regrow <= 0f) AddShield(u, a, a.maxHp * cfg.sanctuaryShield, ev, ul.effect); }
                    break;
                case UltimateType.Bulwark:
                    if (ul.strike > 0)
                    {
                        // a lance charge: reaches and pierces like the hero's attack
                        var keep = acting; acting = RowOf(u, ActionKind.Attack);
                        var foe = t != null && !t.dead && CanTarget(u, ActionKind.Attack, t) ? t : DefaultTarget(u, ActionKind.Attack);
                        if (foe != null) { ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u, target = foe }); HitT(u, foe, (ul.strike + MsStrikeBonus(u)) * cfg.UltimateCostPower(ul), ev, ul.effect); }
                        acting = keep;
                    }
                    u.taunt = cfg.buffTurns; u.tauntStamp = stamp;
                    ev.Add(new BattleEvent { type = BattleEventType.Taunt, source = u, target = u });
                    foreach (var a in Allies(u)) AddShield(u, a, u.maxHp * p, ev, ul.effect);
                    break;
                case UltimateType.Plague:
                    foreach (var f in Spread(u, ActionKind.Ultimate)) { Hit(u, f, p, ev, ul.effect); if (!f.dead) Poison(u, f, ev); }
                    break;
                case UltimateType.Storm:
                {
                    // Lin's Thousand-Leaf Storm hits every enemy several times (UltimateData.hits); the paralysis roll comes once, after the last hit
                    int sh = StormHits(u, ul);
                    foreach (var f in Spread(u, ActionKind.Ultimate))
                    {
                        for (int i = 0; i < sh && !f.dead; i++) Hit(u, f, p, ev, ul.effect);
                        if (!f.dead && rng.NextDouble() < cfg.stormParalyzeChance + u.statusChance) Paralyze(u, f, ev);
                    }
                    break;
                }
                case UltimateType.Stasis:
                    foreach (var f in Spread(u, ActionKind.Ultimate))
                    {
                        // Kemmet's judgment: a heart heavier than the feather (under half HP) takes more and is paralyzed
                        float below = MsJudgeBelow(u, ul.judgeBelow);
                        bool judged = below > 0f && f.HpRatio < below;
                        if (judged) ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = f, text = "Judged" });
                        Hit(u, f, judged ? p * (1f + ul.judgeBonus) : p, ev, ul.effect);
                        if (!f.dead) { Slow(f, ev); if (judged) Paralyze(u, f, ev, cfg.judgeParalyzeTurns); }
                    }
                    break;
                case UltimateType.Anthem:
                    foreach (var a in Allies(u))
                    {
                        AddBuff(a, StatKind.ATK, p, ev, cfg.buffTurns + 1 + MsAnthemTurns(u));
                        AddBuff(a, StatKind.DEF, cfg.anthemDefUp, ev, cfg.buffTurns + 1 + MsAnthemTurns(u));
                        if (a != u) GainEnergy(a, cfg.anthemEnergy);
                        Heal(u, a, a.maxHp * MsAnthemHeal(u), ev, ul.effect);
                    }
                    break;
                case UltimateType.Flourish:
                    for (int i = 0; i < cfg.flourishHits + MsExtraHits(u); i++)
                    {
                        if (acting == RowAttack.Sweep)
                        {
                            // a sweeping flourish cuts across the front row, starting at the chosen foe
                            var row = FrontRow(Against(u));
                            if (row.Count == 0) break;
                            int at = t != null && row.Contains(t) ? row.IndexOf(t) : 0;
                            var st = row[(at + i) % row.Count];
                            ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                            Hit(u, st, p, ev, ul.effect, true);
                            continue;
                        }
                        if (t == null || t.dead) t = DefaultTarget(u, ActionKind.Ultimate);
                        if (t == null) break;
                        ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                        HitT(u, t, p, ev, ul.effect, true);
                    }
                    break;
                case UltimateType.Gambit:
                {
                    float avg = 0; var al = Allies(u);
                    foreach (var a in al) avg += a.HpRatio;
                    avg /= Mathf.Max(1, al.Count);
                    int foeCount = Spread(u, ActionKind.Ultimate).Count;
                    int best = avg < 0.6f ? 0 : foeCount >= 3 ? 1 : 2;
                    GambitMode(u, best, p, t, ul, ev);
                    if (MsGambitTwice(u))
                    {
                        // Hildergrant at full Ascension: a second mode at half strength
                        int second = best == 0 ? (foeCount >= 3 ? 1 : 2) : best == 1 ? 2 : 1;
                        ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Rolls again!" });
                        GambitMode(u, second, p * 0.5f, t, ul, ev);
                    }
                    break;
                }
            }
        }

        /// <summary>One of the Gambit's three modes: 0 Second Wind (heal + shield), 1 Wildfire (hit + poison all), 2 All In (big hit + paralyze).</summary>
        void GambitMode(BattleUnit u, int mode, float p, BattleUnit t, UltimateData ul, List<BattleEvent> ev)
        {
            var al = Allies(u);
            var foes = Spread(u, ActionKind.Ultimate);
            if (mode == 0)
            {
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Gambit: Second Wind" });
                foreach (var a in al) { Heal(u, a, a.maxHp * 0.17f * p, ev, ul.effect); AddShield(u, a, a.maxHp * 0.06f * p, ev, ul.effect); }
                if (ul.healModeCleanse) CleanseWard(u, true, false, ev);
            }
            else if (mode == 1)
            {
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Gambit: Wildfire" });
                foreach (var f in foes) { Hit(u, f, 1.5f * p, ev, ul.effect); if (!f.dead) Poison(u, f, ev); }
            }
            else
            {
                if (t == null || t.dead) t = DefaultTarget(u, ActionKind.Ultimate);
                if (t == null) return;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = t, text = "Gambit: All In" });
                ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                HitT(u, t, 3.6f * p, ev, ul.effect);
                if (!t.dead) Paralyze(u, t, ev);
            }
        }

        // ---------- preview (read-only) ----------

        /// <summary>What a hero's action would do, for the 3D prototype's previews: who it touches, and the expected
        /// damage of each hit (no critical hit, no random spread). Changes nothing. Keep in step with HeroAct,
        /// DoSkill, DoUltimate and Hit.</summary>
        public ActionPreview Preview(BattleUnit u, ActionKind kind, BattleUnit target)
        {
            var pv = new ActionPreview();
            if (u == null || !u.isHero || u.hero == null) return pv;
            pv.spreads = !SingleTarget(u, kind) || RowOf(u, kind) == RowAttack.Sweep;   // as HeroAct
            if (target == null || target.dead || (SingleTarget(u, kind) && !CanTarget(u, kind, target))) target = DefaultTarget(u, kind);
            var c = u.hero;
            var row = RowOf(u, kind);
            BattleUnit behind = row == RowAttack.Pierce ? Behind(target) : null;
            switch (kind)
            {
                case ActionKind.Attack:
                    PreviewHit(pv, u, target, u.atkMul, false);
                    PreviewHit(pv, u, behind, u.atkMul * cfg.pierceBehindPower, false);
                    break;
                case ActionKind.Skill:
                {
                    var s = c.skill;
                    float p = cfg.SkillPower(s) * u.skillMul;
                    switch (s.type)
                    {
                        case SkillType.Blast:
                            foreach (var f in Spread(u, ActionKind.Skill)) PreviewHit(pv, u, f, p * MsSkillPower(u, s), false);
                            break;
                        case SkillType.Venom:
                        {
                            float vp = target != null && target.poisonTurns > 0 ? p * 1.3f : p;
                            PreviewHit(pv, u, target, vp, false);
                            PreviewHit(pv, u, behind, vp * cfg.pierceBehindPower, false);
                            break;
                        }
                        case SkillType.Guard:
                            pv.allies = true; pv.targets.Add(u);
                            break;
                        case SkillType.Heal: case SkillType.Rally: case SkillType.Inspire:
                            pv.allies = true; pv.targets.AddRange(Allies(u));
                            break;
                        default:   // Strike, Hex, Pounce, Shock, Hinder, Riposte, Trick
                        {
                            float sp = s.type == SkillType.Pounce ? p * MsPounceBonus(u, target) : p;   // Lin's Canopy Strike on a healthy foe
                            PreviewHit(pv, u, target, sp, false);
                            PreviewHit(pv, u, behind, sp * cfg.pierceBehindPower, false);
                            break;
                        }
                    }
                    break;
                }
                case ActionKind.Ultimate:
                {
                    var ul = c.ultimate;
                    float p = cfg.UltimatePower(ul) * u.ultMul;
                    switch (ul.type)
                    {
                        case UltimateType.Nova: case UltimateType.Eclipse: case UltimateType.Plague:
                        case UltimateType.Storm: case UltimateType.Stasis:
                            foreach (var f in Spread(u, ActionKind.Ultimate)) PreviewHit(pv, u, f, p, false);
                            if (ul.type == UltimateType.Storm && StormHits(u, ul) > 1) pv.hits = StormHits(u, ul);   // each enemy, this many times
                            break;
                        case UltimateType.Execute:
                            if (target != null)
                            {
                                float ep = target.HpRatio < 0.5f ? p * cfg.executeLowHpBonus : p;
                                PreviewHit(pv, u, target, ep, false);
                                PreviewHit(pv, u, behind, ep * cfg.pierceBehindPower, false);
                            }
                            break;
                        case UltimateType.Frenzy:
                            foreach (var f in Spread(u, ActionKind.Ultimate)) PreviewHit(pv, u, f, p, false);
                            pv.hits = cfg.frenzyHits + MsExtraHits(u); pv.randomTargets = true;
                            break;
                        case UltimateType.Flourish:
                            if (row == RowAttack.Sweep)
                            {
                                // the hits cut across the front row
                                foreach (var f in FrontRow(enemies)) PreviewHit(pv, u, f, p, true);
                                pv.hits = cfg.flourishHits + MsExtraHits(u); pv.randomTargets = true;
                                break;
                            }
                            PreviewHit(pv, u, target, p, true);
                            PreviewHit(pv, u, behind, p * cfg.pierceBehindPower, true);
                            pv.hits = cfg.flourishHits + MsExtraHits(u);
                            break;
                        case UltimateType.Gambit:
                        {
                            float avg = 0; var al = Allies(u);
                            foreach (var a in al) avg += a.HpRatio;
                            avg /= Mathf.Max(1, al.Count);
                            var foes = Spread(u, ActionKind.Ultimate);
                            if (avg < 0.6f) { pv.allies = true; pv.targets.AddRange(al); }
                            else if (foes.Count >= 3) foreach (var f in foes) PreviewHit(pv, u, f, 1.5f * p, false);
                            else { PreviewHit(pv, u, target, 3.6f * p, false); PreviewHit(pv, u, behind, 3.6f * p * cfg.pierceBehindPower, false); }
                            break;
                        }
                        default:   // Sanctuary, Bulwark, Anthem
                            pv.allies = true; pv.targets.AddRange(Allies(u));
                            break;
                    }
                    break;
                }
                case ActionKind.Defend:
                    pv.allies = true; pv.targets.Add(u);
                    break;
            }
            return pv;
        }

        void PreviewHit(ActionPreview pv, BattleUnit a, BattleUnit t, float mult, bool crit)
        {
            if (t == null || t.dead) return;
            if (a.Kit && a.cls == Role.DPS) mult *= 1 + cfg.strikerDamage * Pure(a);
            if (a.Kit && a.cls == Role.Controller && t.Slowed) mult *= 1 + cfg.controllerVsSlowed * Pure(a);
            if (Sub(a, Personality.Fierce)) mult *= 1 + cfg.subFierceDamage;
            mult *= MsDamage(a, t);
            bool weak = ElementInfo.Beats(a.element, t.element);
            bool res = !weak && ElementInfo.Resists(a.element, t.element);
            float em = weak ? cfg.advantageMultiplier : res ? cfg.disadvantageMultiplier : 1f;
            float d = a.Stat(StatKind.ATK) * mult * DefK / (DefK + t.Stat(StatKind.DEF)) * em * (crit ? cfg.critMultiplier + a.critDamage : 1f);
            d *= 1f - t.damageReduction;
            if (!t.isHero && t.poisonTurns > 0) d *= 1f + cfg.poisonOpens;
            if (t.feathers > 0 && t.sealLeft <= 0) d *= Mathf.Max(0.2f, 1f - t.feathers * t.enemy.traitPower);
            bool was = spreading; spreading = pv.spreads; d *= WeighingDamage(a, t) * TrickDamage(a, t); spreading = was;
            if (t.defending) d *= 1f - cfg.defendDamageReduction;
            pv.targets.Add(t);
            pv.damage[t] = Mathf.Max(1, Mathf.RoundToInt(d));
            if (weak) pv.weak.Add(t);
            if (res) pv.resisted.Add(t);
        }

        public List<BattleEvent> EnemyAct(BattleUnit u)
        {
            spreading = false;
            var ev = new List<BattleEvent>();
            ev.AddRange(pending); pending.Clear();
            u.shelled = false;
            BossFury(u, ev);
            if (u.Burning)
            {
                u.burnTurns--;
                int bd = Mathf.Max(1, Mathf.RoundToInt(u.burnDmg * u.burnStacks * DefK / (DefK + u.Stat(StatKind.DEF))));
                u.hp = Mathf.Max(0, u.hp - bd);
                if (u.burner != null) u.burner.damageDealt += bd;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Burn" });
                ev.Add(new BattleEvent { type = BattleEventType.Damage, source = u.burner, target = u, amount = bd, element = Element.Ember });
                if (u.burnTurns == 0) { u.burnStacks = 0; u.burnDmg = 0; }
                if (Yields(u)) return ev;
                if (u.hp <= 0)
                {
                    u.dead = true; u.shield = 0;
                    ev.Add(new BattleEvent { type = BattleEventType.Death, target = u });
                    MsOnKill(u.burner, u, ev);
                    return ev;
                }
            }
            if (u.poisonTurns > 0)
            {
                if (u.rot <= 0f) u.poisonTurns--;
                int dmg = Mathf.Max(1, Mathf.RoundToInt(u.poison * DefK / (DefK + u.Stat(StatKind.DEF))));
                u.hp = Mathf.Max(0, u.hp - dmg);
                if (u.poisoner != null) u.poisoner.damageDealt += dmg;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Poison" });
                ev.Add(new BattleEvent { type = BattleEventType.Damage, source = u.poisoner, target = u, amount = dmg, element = u.poisoner != null ? u.poisoner.element : u.element });
                if (u.poisonTurns == 0) u.poison = 0;
                else if (u.rot > 0f) u.poison = Mathf.Max(u.poison, Mathf.Min(u.rotCap, u.poison * (1f + u.rot)));
                if (Yields(u)) return ev;
                if (u.hp <= 0)
                {
                    u.dead = true; u.shield = 0;
                    ev.Add(new BattleEvent { type = BattleEventType.Death, target = u });
                    MsOnKill(u.poisoner, u, ev);
                    return ev;
                }
            }
            if (u.paralyzed > 0)
            {
                u.paralyzed--;
                var ps = u.paralyzer != null && u.paralyzer.hero != null ? u.paralyzer.hero.skill : null;
                if (rng.NextDouble() < (u.isBoss && (ps == null || !ps.shockBosses) ? cfg.bossParalyzeSkip : cfg.paralyzeSkip))
                {
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Paralyzed!" });
                    BreakTrick(u, ev);
                    if (ps != null && ps.lostTurnEnergy > 0f) foreach (var h in Alive(heroes)) GainEnergy(h, ps.lostTurnEnergy);   // Nsaku collects, then gives it all away
                    return ev;
                }
            }
            foreach (var x in enemies)
                if (x.dead && !x.avenged && x.enemy != null && x.enemy.trait == MonsterTrait.Vengeance && x.sealLeft <= 0)
                { x.avenged = true; ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Vengeance" }); }
            u.turns++;
            var hs = Alive(heroes);
            if (hs.Count == 0) return ev;
            if (u.Shadow) { ShadowAct(u, ev); return ev; }
            var e = u.enemy;
            bool quiet = u.sealLeft > 0;   // sealed: no trait, no boss special this turn
            if (quiet) ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Sealed" });
            // a boss's once-per-fight ultimate seal, at half HP: the hero closest to his Ultimate loses it for a while
            if (u.isBoss && e.ultSeal && !u.ultSealUsed && !quiet && u.HpRatio <= 0.5f)
            {
                BattleUnit most = null;
                foreach (var h in hs) if (!Away(h) && (most == null || h.energy > most.energy)) most = h;   // a possum Lanu is left alone
                if (most != null && (Resisted(u, most, ev) || Warded(u, most, ev))) u.ultSealUsed = true;
                else if (most != null)
                {
                    u.ultSealUsed = true;
                    most.ultSealed = Mathf.Max(most.ultSealed, cfg.ultSealTurns);
                    most.sealStamp = stamp;
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = most, text = "Ultimate Sealed" });
                }
            }
            if (!quiet && e.trait == MonsterTrait.Harden && rng.NextDouble() < e.traitChance)
            {
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Harden" });
                AddShield(u, u, u.maxHp * e.traitPower, ev, null);
            }
            if (!quiet && (FestivalTurn(u, ev) || WeighingTurn(u, hs, ev) || TrickTurn(u, hs, ev))) return ev;
            if (e.trait == MonsterTrait.Swallow && u.swallowing != null) { Hit(u, PickTarget(hs), 0.6f, ev, e.effect); return ev; }   // hard to bite with a full mouth
            if (!quiet && u.isBoss && cfg.bossSpecialEvery > 0 && u.turns % cfg.bossSpecialEvery == 0)
            {
                BossSpecial(u, hs, ev);
                return ev;
            }
            if (!quiet && e.trait == MonsterTrait.Mend && rng.NextDouble() < e.traitChance)
            {
                BattleUnit hurt = null;
                foreach (var x in Alive(enemies)) if (x.HpRatio < MendBelow && (hurt == null || x.HpRatio < hurt.HpRatio)) hurt = x;
                if (hurt != null)
                {
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Mend" });
                    Heal(u, hurt, Mathf.Min(hurt.maxHp, u.maxHp) * e.traitPower, ev, null);   // by the healer's own size, so a boss gets little from it
                    return ev;
                }
            }
            if (!quiet && e.trait == MonsterTrait.Rockslide && rng.NextDouble() < e.traitChance)
            {
                var row = FrontRow(heroes).FindAll(h => !Away(h));
                if (row.Count > 1)
                {
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Rockslide" });
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    foreach (var h in row) Hit(u, h, e.traitPower, ev, e.effect);
                    return ev;
                }
            }
            BattleUnit t = (quiet ? null : TrickTarget(u, hs)) ?? PickTarget(hs, !quiet && e.trait == MonsterTrait.Marksman);
            bool pull = false;
            if (!quiet && e.trait == MonsterTrait.Undertow && t != null && t.taunt <= 0 && rng.NextDouble() < e.traitChance)
            {
                var back = BackRow(heroes).FindAll(h => !Away(h));
                if (back.Count > 0) { t = back[rng.Next(back.Count)]; pull = true; ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Undertow" }); }
            }
            ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
            int dealt = Hit(u, t, 1f, ev, e.effect);
            if (pull && !t.dead) t.energy = Mathf.Max(0f, t.energy - e.traitPower * 100f);
            AfterEnemyHit(u, t, dealt, ev);
            if (!quiet && !u.dead && e.trait == MonsterTrait.TwinStrike && rng.NextDouble() < e.traitChance)
            {
                var hs2 = Alive(heroes);
                if (hs2.Count > 0)
                {
                    var t2 = (t.dead || Away(t)) ? PickTarget(hs2) : t;   // a possum Lanu is left alone
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Twin Strike" });
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    dealt = Hit(u, t2, e.traitPower, ev, e.effect);
                    AfterEnemyHit(u, t2, dealt, ev);
                }
            }
            return ev;
        }

        /// <summary>A Mend enemy heals allies under this share of HP.</summary>
        const float MendBelow = 0.65f;

        /// <summary>What an enemy's living (and fallen) comrades do for a hit: Banner and Vengeance raise the damage of the others,
        /// Cover lowers the damage they take. Two banners (or two shields) don't add up; two fallen masks do. A sealed one gives nothing.</summary>
        float EnemyAura(BattleUnit a, BattleUnit t)
        {
            if (a.isHero == t.isHero) return 1f;
            var one = a.isHero ? t : a; float banner = 0f, cover = 0f, venge = 0f;
            foreach (var x in enemies)
            {
                if (x == one || x.enemy == null || x.sealLeft > 0) continue;
                if (x.dead) { if (x.enemy.trait == MonsterTrait.Vengeance) venge += x.enemy.traitPower; }
                else if (x.enemy.trait == MonsterTrait.Banner) banner = Mathf.Max(banner, x.enemy.traitPower);
                else if (x.enemy.trait == MonsterTrait.Cover) cover = Mathf.Max(cover, x.enemy.traitPower);
            }
            return a.isHero ? 1f - cover : 1f + banner + venge;
        }

        BattleUnit PickTarget(List<BattleUnit> hs, bool marksman = false)
        {
            foreach (var h in hs) if (h.taunt > 0 && rng.NextDouble() < cfg.tauntChance) return h;
            if (marksman)
            {
                BattleUnit m = null;
                foreach (var h in hs) if (!Away(h) && (m == null || h.HpRatio < m.HpRatio || (h.HpRatio == m.HpRatio && h.hp < m.hp))) m = h;
                if (m != null) return m;
            }
            // rows: the front row is picked most of the time, the back row the rest (all of it once one row has fallen)
            var front = FrontRow(heroes).FindAll(h => !Away(h));
            var back = BackRow(heroes).FindAll(h => !Away(h));
            if (front.Count + back.Count == 0) { front = FrontRow(heroes); back = BackRow(heroes); }   // only the one playing dead is left
            if (back.Count > 0 && front.Count > 0) hs = rng.NextDouble() < cfg.frontRowTargetChance ? front : back;
            else hs = front.Count > 0 ? front : back;
            if (hs.Count == 0) return null;
            if (rng.NextDouble() < cfg.enemyFocusWeakest)
            {
                var t = hs[0];
                foreach (var h in hs) if (h.HpRatio < t.HpRatio) t = h;
                return t;
            }
            return hs[rng.Next(hs.Count)];
        }

        void AfterEnemyHit(BattleUnit u, BattleUnit t, int dealt, List<BattleEvent> ev)
        {
            var e = u.enemy;
            if (u.dead || u.sealLeft > 0) return;   // killed by a counterattack, or a sealed enemy's trait is off
            if (e.trait == MonsterTrait.Drain && dealt > 0 && !u.dead) Heal(u, u, dealt * e.traitPower, ev, null);
            if (t == null || t.dead) return;
            TrickAfterHit(u, t, dealt, ev);
            if (e.trait == MonsterTrait.Sunder && rng.NextDouble() < e.traitChance) AddBuff(t, StatKind.DEF, -e.traitPower, ev);
            if (e.trait == MonsterTrait.Snatch) Snatch(u, t, ev);
            if (e.trait == MonsterTrait.StealHeart && t.isHero) StealHeart(u, t, ev);
            if (e.trait == MonsterTrait.Sneeze && rng.NextDouble() < e.traitChance) Stun(u, t, ev);
            if (e.trait == MonsterTrait.Snare && rng.NextDouble() < e.traitChance) AddBuff(t, StatKind.SPD, -e.traitPower, ev);
            if (e.trait == MonsterTrait.Weaken && rng.NextDouble() < e.traitChance) AddBuff(t, StatKind.ATK, -e.traitPower, ev);
            if (e.trait == MonsterTrait.Seal && rng.NextDouble() < e.traitChance) Seal(u, t, cfg.sealTurns, ev);
            else if (e.weakenChance > 0 && rng.NextDouble() < e.weakenChance) AddBuff(t, StatKind.ATK, -0.2f, ev);
        }

        /// <summary>Boss special. A hero boss uses a version of their own ultimate.</summary>
        void BossSpecial(BattleUnit u, List<BattleUnit> hs, List<BattleEvent> ev)
        {
            var e = u.enemy;
            var fx = e.SpecialEffect;
            float p = cfg.bossSpecialPower;
            // a hero boss's special keeps its ultimate's row habit: a Sweep only reaches the front row, a Snipe the back row
            var bossRow = e.bossHero != null ? e.bossHero.ultRow : RowAttack.None;
            // a hero playing possum is left alone while anyone else stands, by single and area attacks alike (owner, 23 Dec)
            System.Func<List<BattleUnit>, List<BattleUnit>> up = l => { var np = l.FindAll(h => !Away(h)); return np.Count > 0 ? np : l; };
            hs = up(hs);
            if (bossRow == RowAttack.Sweep) hs = up(FrontRow(heroes));
            else if (bossRow == RowAttack.Snipe && BackRow(heroes).Count > 0) hs = up(BackRow(heroes));
            ev.Add(new BattleEvent { type = BattleEventType.BossSpecial, source = u, text = e.SpecialName, effect = fx, element = u.element });
            if (e.bossHero == null)
            {
                ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                foreach (var h in hs) { Hit(u, h, p, ev, fx); if (e.trait == MonsterTrait.Sneeze) AfterEnemyHit(u, h, 0, ev); }
                return;
            }
            switch (e.bossHero.ultimate.type)
            {
                case UltimateType.Flourish:
                {
                    var t = hs[0];
                    foreach (var h in hs) if (h.HpRatio < t.HpRatio) t = h;
                    for (int i = 0; i < 3 && !t.dead && !u.dead; i++) { ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u }); Hit(u, t, p * 0.75f, ev, fx); }
                    break;
                }
                case UltimateType.Execute:
                {
                    var t = hs[0];
                    foreach (var h in hs) if (h.HpRatio < t.HpRatio) t = h;
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    Hit(u, t, p * 2.4f, ev, fx);
                    break;
                }
                case UltimateType.Frenzy:
                    for (int i = 0; i < 4; i++)
                    {
                        var a = up(bossRow == RowAttack.Sweep ? FrontRow(heroes) : Alive(heroes));
                        if (a.Count == 0 || u.dead) break;
                        ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                        Hit(u, a[rng.Next(a.Count)], p * 0.6f, ev, fx);
                    }
                    break;
                case UltimateType.Eclipse:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    foreach (var h in hs) { Hit(u, h, p * 0.8f, ev, fx); if (!h.dead) AddBuff(h, StatKind.DEF, -cfg.hexDefenseDown, ev); }
                    break;
                case UltimateType.Sanctuary:
                    Heal(u, u, u.maxHp * cfg.bossSanctuaryHeal, ev, fx);
                    AddShield(u, u, u.maxHp * cfg.bossSanctuaryShield, ev, fx);
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    foreach (var h in hs) Hit(u, h, p * 0.5f, ev, fx);
                    break;
                case UltimateType.Bulwark:
                    AddShield(u, u, u.maxHp * cfg.bossBulwarkShield, ev, fx);
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    foreach (var h in hs) Hit(u, h, p * 0.6f, ev, fx);
                    break;
                default:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    foreach (var h in hs) Hit(u, h, p, ev, fx);
                    break;
            }
        }

        // ---------- primitives ----------

        // the enemies a hero's skill or ultimate hits, for its seal
        readonly List<BattleUnit> hitLog = new List<BattleUnit>();
        readonly List<BattleUnit> hitAll = new List<BattleUnit>();   // every hit, repeats included (a stack of Burn per hit)
        bool logging;

        /// <summary>Seals a unit for some of its own turns: a hero can't use his Skill; an enemy loses its trait and boss special.
        /// Refreshes rather than stacks; bosses take half (at least 1); a unit just out of a seal is briefly immune.</summary>
        /// <summary>A Ward blocks the debuff about to land on t (and is used up).</summary>
        /// <summary>A hero's relic Resolve: a roll to shrug off an enemy's debuff (Seal, Ultimate seal, Burn, stat cut). Rolled before Ward, so a resisted debuff keeps the Ward.</summary>
        bool Resisted(BattleUnit src, BattleUnit t, List<BattleEvent> ev)
        {
            if (t == null || !t.isHero || t.resolve <= 0f || rng.NextDouble() >= t.resolve) return false;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = t, text = "Resisted" });
            return true;
        }

        bool Warded(BattleUnit src, BattleUnit t, List<BattleEvent> ev)
        {
            if (t == null || t.wardTurns <= 0) return false;
            t.wardTurns = 0;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = t, text = "Warded" });
            return true;
        }

        /// <summary>Cleanse removes one debuff from each ally (ultimate seal, then seal, then the strongest stat cut); Ward guards each against the next.</summary>
        void CleanseWard(BattleUnit u, bool cleanse, bool ward, List<BattleEvent> ev)
        {
            if (!cleanse && !ward) return;
            foreach (var a in Allies(u))
            {
                if (cleanse)
                {
                    bool did = true;
                    if (a.ultSealed > 0) a.ultSealed = 0;
                    else if (a.sealLeft > 0) a.sealLeft = 0;
                    else if (a.Kit && a.poisonTurns > 0) { a.poisonTurns = 0; a.poison = a.rot = 0f; }
                    else
                    {
                        StatusEffect worst = null;
                        foreach (var b in a.buffs) if (b.value < 0 && (worst == null || b.value < worst.value)) worst = b;
                        if (worst != null) a.buffs.Remove(worst); else did = false;
                    }
                    if (did) ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = a, text = "Cleansed" });
                    if (did && M(u, "toma", 1) && skillCaster == u) Heal(u, a, a.maxHp * 0.08f, ev, null);   // Toma's Lantern Glow
                }
                if (ward)
                {
                    a.wardTurns = cfg.wardTurns; a.wardStamp = stamp;
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = a, text = "Ward" });
                }
            }
        }

        /// <summary>Adds a Burn stack (to BattleConfig.burnMaxStacks) and resets its turns; the strongest burner's ATK sets the damage.</summary>
        /// <summary>Fire-kissed (Cuica's Bonfire Mitote): every living ally's weapon catches fire. The dancer's status chance adds to the
        /// Burn chance; his milestones raise it (r1) and make it last longer (r2).</summary>
        void FireKiss(BattleUnit src, float chance, List<BattleEvent> ev)
        {
            float p = Mathf.Clamp01(MsFireKissChance(src, chance) + src.statusChance);
            int turns = cfg.fireKissTurns + MsFireKissTurns(src);
            foreach (var a in Allies(src))
            {
                if (a.dead) continue;
                a.fireKissTurns = turns; a.fireKissChance = p; a.fireKissFrom = src; a.fireKissStamp = stamp;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = a, text = "Fire-kissed" });
            }
        }

        void Burn(BattleUnit src, BattleUnit t, List<BattleEvent> ev)
        {
            if (t == null || t.dead) return;
            if (t.isHero && (Resisted(src, t, ev) || Warded(src, t, ev))) return;
            t.burnStacks = Mathf.Min(cfg.burnMaxStacks, t.burnStacks + 1);
            t.burnTurns = cfg.burnTurns;
            float d = src.atk * cfg.burnPower;
            if (d >= t.burnDmg) { t.burnDmg = d; t.burner = src; }
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = t, text = "Burning" });
        }

        bool Seal(BattleUnit src, BattleUnit t, int turns, List<BattleEvent> ev)
        {
            if (t == null || t.dead || turns <= 0) return false;
            if (MsImmune(t, ev)) return false;
            if (Resisted(src, t, ev)) return false;
            if (Warded(src, t, ev)) return false;
            if (t.sealImmune > 0 && t.sealLeft <= 0)
            {
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = t, text = "Seal resisted" });
                return false;
            }
            if (t.isBoss) turns = Mathf.Max(1, turns / 2);
            t.sealLeft = Mathf.Max(t.sealLeft, turns);
            t.sealStamp = stamp;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = t, text = "Sealed" });
            BreakTrick(t, ev);
            return true;
        }

        int Hit(BattleUnit a, BattleUnit t, float mult, List<BattleEvent> ev, BattleEffect fx, bool forceCrit = false)
        {
            if (t == null || t.dead || a.dead || Yielded) return 0;   // a counterattack can kill an attacker partway through its move
            if (logging && a.Kit && a.isHero != t.isHero) { if (!hitLog.Contains(t)) hitLog.Add(t); hitAll.Add(t); }
            if (a.Kit && a.cls == Role.DPS) mult *= 1 + cfg.strikerDamage * Pure(a);
            if (a.Kit && a.cls == Role.Controller && t.Slowed) mult *= 1 + cfg.controllerVsSlowed * Pure(a);
            if (Sub(a, Personality.Fierce)) mult *= 1 + cfg.subFierceDamage;
            if (!a.isHero && a.Slowed) mult *= 1 - cfg.slowDamageDown;
            mult *= MsDamage(a, t);
            bool weak = ElementInfo.Beats(a.element, t.element);
            bool res = !weak && ElementInfo.Resists(a.element, t.element);
            float em = weak ? cfg.advantageMultiplier : res ? cfg.disadvantageMultiplier : 1f;
            bool crit = MsForceCrit(a, ev) || forceCrit || rng.NextDouble() < cfg.critChance + a.critRate + MsCritBonus(a);
            float variance = 1f + (float)(rng.NextDouble() * 2 - 1) * cfg.damageVariance;
            float d = a.Stat(StatKind.ATK) * mult * DefK / (DefK + t.Stat(StatKind.DEF)) * em * (crit ? cfg.critMultiplier + a.critDamage : 1f) * variance;
            d *= 1f - t.damageReduction;
            if (a.isHero != t.isHero && t.poisonTurns > 0) d *= 1f + cfg.poisonOpens;   // team poison: everybody hits a poisoned enemy harder
            if (t.feathers > 0 && a.isHero && t.sealLeft <= 0) d *= Mathf.Max(0.2f, 1f - t.feathers * t.enemy.traitPower);
            d *= WeighingDamage(a, t) * TrickDamage(a, t);
            bool guarded = t.defending;
            if (guarded) d *= 1f - cfg.defendDamageReduction;
            int dmg = Mathf.Max(1, Mathf.RoundToInt(d));
            float rem = dmg;
            float hpBefore = t.hp;
            if (t.shield > 0) { float ab = Mathf.Min(t.shield, rem); t.shield -= ab; rem -= ab; }
            t.hp = Mathf.Max((heroesHold && t.isHero) || (lastFoeHolds && LastFoe(t)) ? 1 : 0, t.hp - rem);
            a.damageDealt += dmg;
            if (t.Kit) t.energy = Mathf.Min(t.ultCost, t.energy + cfg.energyWhenHit);
            if (crit && a.Kit && a.cls == Role.Vanguard) GainEnergy(a, cfg.duelistCritEnergy);
            if (crit && a.Kit) MsCrit(a, ev);
            ev.Add(new BattleEvent { type = BattleEventType.Damage, source = a, target = t, amount = dmg, crit = crit, weak = weak, resisted = res, guarded = guarded, effect = fx, element = a.element });
            if (Yields(t)) return dmg;
            if (t.feathers > 0 && a.isHero && t.hp > 0) LoseFeather(t, ev);
            if (t.hp <= 0 && !RegrowSave(t, ev) && !MsCheatDeath(t, ev))
            {
                t.dead = true; t.shield = 0; t.defending = false; t.regrowth.Clear();
                ev.Add(new BattleEvent { type = BattleEventType.Death, target = t });
                MsOnKill(a, t, ev);
            }
            else if (!t.isHero && t.enemy != null && t.enemy.trait == MonsterTrait.Enrage && t.sealLeft <= 0 && !t.enraged && t.HpRatio < 0.5f)
            {
                t.enraged = true;
                t.buffs.Add(new StatusEffect { stat = StatKind.ATK, value = t.enemy.traitPower, turns = 9999, stamp = stamp });
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = "Enraged" });
                ev.Add(new BattleEvent { type = BattleEventType.Buff, target = t, amount = Mathf.RoundToInt(t.enemy.traitPower * 100), text = "ATK" });
            }
            WeighingAfterHit(t, ev);
            TrickWhenHit(a, t, ev);
            if (!t.dead) MsAfterHit(a, t, hpBefore, ev);
            if (!t.dead && a.Kit && a.cls == Role.Afflictor && t.poisonTurns <= 0 && rng.NextDouble() < cfg.afflictorPoisonChance * Pure(a) + a.statusChance) Poison(a, t, ev);
            if (!t.dead && Sub(a, Personality.Brooding) && t.poisonTurns <= 0 && rng.NextDouble() < cfg.subBroodingPoison + a.statusChance) Poison(a, t, ev);
            if (!t.dead && Sub(a, Personality.Stoic) && rng.NextDouble() < cfg.subStoicSlow) Slow(t, ev);
            if (!countering && a.isHero != t.isHero && !a.dead && (t.isHero || t.Kit))   // nobody answers an answer
            {
                // his own stance first; else a Duelist's, which answers for the whole team (Kyle, 30 Dec: they were hardly ever hit themselves)
                var g = !t.dead && t.counter ? t : Allies(t).Find(x => x.counter && !x.counterAll && !x.swallowed && x.hero != null && x.hero.skill != null && x.hero.skill.type == SkillType.Riposte);
                if (g != null)
                {
                    if (!g.counterAll) g.counter = false;   // a counterAll stance keeps answering until his next turn
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = g, target = g, text = "Counter!" });
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = g });
                    countering = true;
                    Hit(g, a, cfg.counterPower * g.atkMul, ev, null, MsCounterCrit(g));
                    MsAfterCounter(g, a, ev);
                    CounterAlly(g, a, ev);
                    countering = false;
                }
            }
            return dmg;
        }

        /// <summary>Xico's Obsidian Answer (Kyle, 30 Dec): the living ally with the highest attack strikes the same enemy with him.</summary>
        void CounterAlly(BattleUnit h, BattleUnit foe, List<BattleEvent> ev)
        {
            var s = h.hero != null ? h.hero.skill : null;
            if (s == null || s.counterAlly <= 0f || h.dead || foe.dead || Yielded) return;
            BattleUnit best = null;
            foreach (var x in Allies(h)) if (x != h && !x.dead && !x.swallowed && (best == null || x.Stat(StatKind.ATK) > best.Stat(StatKind.ATK))) best = x;
            if (best == null) return;
            ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = best });
            Hit(best, foe, s.counterAlly * best.atkMul, ev, null);
        }

        void Poison(BattleUnit src, BattleUnit t, List<BattleEvent> ev)
        {
            if (t == null || t.dead) return;
            if (t.isHero && (!src.Shadow || Resisted(src, t, ev) || Warded(src, t, ev))) return;   // only the Threadbound poison heroes
            t.poison = Mathf.Max(t.poison, src.Stat(StatKind.ATK) * cfg.poisonPower * (1 + src.statusChance) * MsPoisonPower(src));
            float rot = src.hero != null && src.hero.skill != null ? src.hero.skill.rot : 0f;
            bool rotting = t.rot > 0f && t.poisonTurns > 0;
            t.poisonTurns = Mathf.Max(rotting ? t.poisonTurns : 0, cfg.poisonTurns + MsPoisonTurns(src));
            if (rot > 0f) { t.rot = rot; t.rotCap = src.Stat(StatKind.ATK) * cfg.poisonPower * 3f; }
            else if (!rotting) t.rot = t.rotCap = 0f;
            if (rot > 0f || !rotting) t.poisoner = src;   // somebody else's poison doesn't stop Lanu's rot
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = t, text = "Poisoned" });
        }

        void Paralyze(BattleUnit src, BattleUnit t, List<BattleEvent> ev) { Paralyze(src, t, ev, cfg.paralyzeTurns); }

        /// <summary>Paralyzes an enemy for some turns; a longer paralysis already on it is kept.</summary>
        void Paralyze(BattleUnit src, BattleUnit t, List<BattleEvent> ev, int turns)
        {
            if (t == null || t.dead) return;
            if (t.isHero) { if (src.Shadow && rng.NextDouble() < cfg.paralyzeSkip) Stun(src, t, ev); return; }   // on a hero it is a stun, or nothing
            t.paralyzer = src; t.paralyzed = Mathf.Max(t.paralyzed, turns + (src.statusChance >= 0.15f ? 1 : 0));
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = t, text = "Paralyzed" }); if (t.raised) BreakTrick(t, ev);
        }

        void Slow(BattleUnit t, List<BattleEvent> ev)
        {
            if (t == null || t.dead) return;
            int had = t.buffs.Count; AddBuff(t, StatKind.SPD, -cfg.slowAmount, ev);
            if (t.isHero && t.buffs.Count == had) return;   // his Ward or Resolve stopped it
            if (queue.Remove(t)) queue.Add(t); // pushed to the back of this round
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = "Slowed" });
        }

        void Heal(BattleUnit src, BattleUnit t, float amount, List<BattleEvent> ev, BattleEffect fx)
        {
            if (t.dead) return;
            if (Heartless(t)) amount *= HeartlessHealing;
            if (t.Burning) amount *= 1f - cfg.burnHealCut;   // burning: healing (Drain too) is cut
            if (src != null && src.healFocus == t) amount *= 1.5f;   // Elden's Second Reading
            amount *= MsHealMul(src, t) * (t.isHero ? cfg.heroHealing : cfg.enemyHealing);
            int n = Mathf.RoundToInt(amount * (1f + (src != null ? src.healing : 0f)));
            if (n <= 0) return;
            float over = t.hp + n - t.maxHp;
            t.hp = Mathf.Min(t.maxHp, t.hp + n);
            if (src != null) src.helped += n - Mathf.Max(0f, over);
            bool healer = src != null && src.Kit && src.cls == Role.Healer && t.isHero == src.isHero;
            if (healer) t.buffs.RemoveAll(b => b.value < 0); // healers cleanse
            ev.Add(new BattleEvent { type = BattleEventType.Heal, source = src, target = t, amount = n, effect = fx, element = src.element });
            if (healer && over > 0)
            {
                // overheal: healing past full HP becomes a shield, up to a share of max HP
                float room = t.maxHp * MsOverhealCap(src) - t.shield;
                float s = Mathf.Min(over, room);
                if (s >= 1) AddShield(src, t, s, ev, fx);
            }
        }

        void AddShield(BattleUnit src, BattleUnit t, float amount, List<BattleEvent> ev, BattleEffect fx)
        {
            int n = Mathf.RoundToInt(amount * (t.isHero ? cfg.heroShields : cfg.enemyShields));
            if (cfg.shieldCap > 0) n = Mathf.Max(0, Mathf.Min(n, Mathf.RoundToInt(t.maxHp * cfg.shieldCap - t.shield)));
            t.shield += n;
            if (src != null) src.helped += n;
            ev.Add(new BattleEvent { type = BattleEventType.Shield, source = src, target = t, amount = n, effect = fx, element = src.element });
        }

        void AddBuff(BattleUnit t, StatKind k, float v, List<BattleEvent> ev, int turns = -1)
        {
            if (v < 0 && (MsImmune(t, ev) || Resisted(null, t, ev) || Warded(t, t, ev))) return;
            t.buffs.Add(new StatusEffect { stat = k, value = v, turns = turns > 0 ? turns : cfg.buffTurns, stamp = stamp });
            ev.Add(new BattleEvent { type = BattleEventType.Buff, target = t, amount = Mathf.RoundToInt(v * 100), text = k.ToString() });
        }

        /// <summary>What DEF is measured against in this fight.</summary>
        float DefK { get { return cfg.DefenseK(stage != null ? stage.level : 1); } }

        void GainEnergy(BattleUnit u, float n) { if (u.Kit) u.energy = Mathf.Min(u.ultCost, u.energy + n); }

        // ---------- simulation ----------

        public static BattleSimResult Simulate(StageData stage, List<HeroEntry> team, BattleConfig cfg, int seed, int maxTurns = 600)
        {
            BattleEngine b;
            return Simulate(stage, team, cfg, seed, out b, maxTurns);
        }

        /// <summary>Auto-plays a battle and also hands back the finished engine (the dungeon sim reads the heroes' HP from it).</summary>
        /// <summary>The formation simulated battles use (the balance sims set it from AW_FORM).</summary>
        [AutoStaticsCleanup] public static Formation SimFormation = Formation.ShieldWall;

        public static BattleSimResult Simulate(StageData stage, List<HeroEntry> team, BattleConfig cfg, int seed, out BattleEngine b, int maxTurns = 600)
        {
            // a team given without slots is placed like Auto does: front-line classes in the front slots (list order unchanged)
            if (team.TrueForAll(h => h.slot < 0))
            {
                var order = new List<int>();
                for (int i = 0; i < team.Count; i++) order.Add(i);
                order.Sort((x, y) => { int d = Game.RowPreference(team[x].character.Class).CompareTo(Game.RowPreference(team[y].character.Class)); return d != 0 ? d : x.CompareTo(y); });
                for (int k = 0; k < order.Count; k++) team[order[k]].slot = k;
            }
            b = new BattleEngine(stage, team, cfg, seed, SimFormation);
            var r = new BattleSimResult();
            b.NextWave();
            while (!b.over && b.totalTurns < maxTurns)
            {
                var step = b.Advance();
                if (step == BattleStep.WaveCleared) { b.NextWave(); continue; }
                if (step == BattleStep.Victory || step == BattleStep.Defeat) break;
                var u = b.current;
                if (step == BattleStep.HeroTurn)
                {
                    BattleUnit t;
                    var k = b.AutoAction(u, out t);
                    b.HeroAct(u, k, t);
                }
                else b.EnemyAct(u);
                b.EndTurn(u);
            }
            r.won = b.won;
            r.rounds = b.round;
            r.turns = b.totalTurns;
            foreach (var h in b.heroes)
            {
                if (h.dead) r.heroDeaths++;
                r.damage[h.hero.id] = h.damageDealt;
            }
            return r;
        }
    }
}
