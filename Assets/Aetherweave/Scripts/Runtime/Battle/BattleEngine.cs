using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    public enum ActionKind { Attack, Skill, Ultimate }
    public enum BattleStep { HeroTurn, EnemyTurn, WaveCleared, Victory, Defeat }
    public enum BattleEventType { WaveStart, Lunge, Damage, Heal, Shield, Buff, Death, SkillCast, UltimateCast, BossSpecial, Taunt }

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
        public bool isHero;
        public CharacterData hero;
        public EnemyData enemy;
        public string name;
        public Element element;
        public float maxHp, hp, atk, def, spd;
        public float energy, shield;
        public int cooldown, taunt, tauntStamp, turns, slot, costume;
        public bool dead, isBoss;
        public readonly List<StatusEffect> buffs = new List<StatusEffect>();
        public float damageDealt;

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
    }

    public class BattleEvent
    {
        public BattleEventType type;
        public BattleUnit source, target;
        public int amount;
        public bool crit, weak, resisted;
        public string text;
        public BattleEffect effect;
        public Element element;
    }

    public class HeroEntry
    {
        public CharacterData character;
        public HeroStats stats;
        public int costume;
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
    public class BattleEngine
    {
        public readonly BattleConfig cfg;
        public readonly StageData stage;
        readonly System.Random rng;
        public readonly List<BattleUnit> heroes = new List<BattleUnit>();
        public readonly List<BattleUnit> enemies = new List<BattleUnit>();
        readonly List<BattleUnit> queue = new List<BattleUnit>();
        public int wave = -1, round, stamp, totalTurns;
        public BattleUnit current;
        public bool over, won;
        int uidCounter;

        public BattleEngine(StageData stage, List<HeroEntry> team, BattleConfig cfg, int seed)
        {
            this.cfg = cfg;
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
                    element = h.character.element, maxHp = h.stats.hp, hp = h.stats.hp, atk = h.stats.atk * (1 + bonus),
                    def = h.stats.def, spd = h.stats.spd, energy = cfg.startEnergy, slot = i, costume = h.costume
                });
            }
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

        public List<BattleEvent> NextWave()
        {
            wave++;
            enemies.Clear();
            queue.Clear();
            var w = stage.waves[wave];
            int lv = stage.level;
            for (int i = 0; i < w.enemies.Count; i++)
            {
                var e = w.enemies[i];
                if (e == null) continue;
                float hp = e.hpMultiplier * (cfg.enemyHpBase + lv * cfg.enemyHpPerLevel);
                enemies.Add(new BattleUnit
                {
                    uid = uidCounter++, isHero = false, enemy = e, name = e.displayName, element = e.element,
                    maxHp = Mathf.Round(hp), hp = Mathf.Round(hp), atk = Mathf.Round(e.atkMultiplier * (cfg.enemyAtkBase + lv * cfg.enemyAtkPerLevel)),
                    def = cfg.enemyDefBase + lv * cfg.enemyDefPerLevel, spd = e.speed, slot = i, isBoss = e.isBoss
                });
            }
            return new List<BattleEvent> { new BattleEvent { type = BattleEventType.WaveStart, amount = wave + 1 } };
        }

        public BattleStep Advance()
        {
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
            }
            current = queue[0];
            queue.RemoveAt(0);
            stamp++;
            totalTurns++;
            if (current.cooldown > 0) current.cooldown--;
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
        }

        public bool CanUse(BattleUnit u, ActionKind k)
        {
            if (u == null || u.dead || !u.isHero) return false;
            if (k == ActionKind.Skill) return u.cooldown <= 0;
            if (k == ActionKind.Ultimate) return u.energy >= cfg.ultimateCost;
            return true;
        }

        public BattleUnit DefaultTarget(BattleUnit forHero)
        {
            var f = Alive(enemies);
            if (f.Count == 0) return null;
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
            target = DefaultTarget(u);
            if (CanUse(u, ActionKind.Ultimate)) return ActionKind.Ultimate;
            if (CanUse(u, ActionKind.Skill))
            {
                if (u.hero.skill.type != SkillType.Heal) return ActionKind.Skill;
                foreach (var a in Allies(u)) if (a.HpRatio < 0.6f) return ActionKind.Skill;
            }
            return ActionKind.Attack;
        }

        // ---------- actions ----------

        public List<BattleEvent> HeroAct(BattleUnit u, ActionKind kind, BattleUnit target)
        {
            var ev = new List<BattleEvent>();
            if (target == null || target.dead) target = DefaultTarget(u);
            var c = u.hero;
            switch (kind)
            {
                case ActionKind.Attack:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    Hit(u, target, 1f, ev, null);
                    GainEnergy(u, cfg.energyOnAttack);
                    break;
                case ActionKind.Skill:
                    DoSkill(u, c.skill, target, ev);
                    break;
                case ActionKind.Ultimate:
                    DoUltimate(u, c.ultimate, target, ev);
                    break;
            }
            return ev;
        }

        void DoSkill(BattleUnit u, SkillData s, BattleUnit t, List<BattleEvent> ev)
        {
            float p = cfg.SkillPower(s);
            ev.Add(new BattleEvent { type = BattleEventType.SkillCast, source = u, text = s.name, effect = s.effect, element = u.element });
            GainEnergy(u, cfg.energyOnSkill);
            switch (s.type)
            {
                case SkillType.Strike:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    Hit(u, t, p, ev, s.effect);
                    break;
                case SkillType.Blast:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    foreach (var f in Foes(u)) Hit(u, f, p, ev, s.effect);
                    break;
                case SkillType.Hex:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    Hit(u, t, p, ev, s.effect);
                    if (t != null && !t.dead) AddBuff(t, StatKind.DEF, -cfg.hexDefenseDown, ev);
                    break;
                case SkillType.Pounce:
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    Hit(u, t, p, ev, s.effect);
                    foreach (var a in Allies(u)) GainEnergy(a, cfg.pounceTeamEnergy);
                    break;
                case SkillType.Guard:
                    u.taunt = cfg.buffTurns; u.tauntStamp = stamp;
                    ev.Add(new BattleEvent { type = BattleEventType.Taunt, source = u, target = u, effect = s.effect });
                    AddShield(u, u, u.maxHp * p, ev, s.effect);
                    break;
                case SkillType.Heal:
                    foreach (var a in Allies(u)) Heal(u, a, a.maxHp * p + u.atk * cfg.healAtkRatio, ev, s.effect);
                    break;
                case SkillType.Rally:
                    foreach (var a in Allies(u)) { AddBuff(a, StatKind.ATK, p, ev); GainEnergy(a, cfg.rallyEnergy); }
                    break;
            }
            u.cooldown = cfg.SkillCooldown(s);
        }

        void DoUltimate(BattleUnit u, UltimateData ul, BattleUnit t, List<BattleEvent> ev)
        {
            float p = cfg.UltimatePower(ul);
            u.energy = 0;
            ev.Add(new BattleEvent { type = BattleEventType.UltimateCast, source = u, text = ul.name, effect = ul.effect, element = u.element });
            switch (ul.type)
            {
                case UltimateType.Nova:
                    foreach (var f in Foes(u)) Hit(u, f, p, ev, ul.effect);
                    break;
                case UltimateType.Execute:
                    if (t == null || t.dead) t = DefaultTarget(u);
                    if (t != null) Hit(u, t, t.HpRatio < 0.5f ? p * cfg.executeLowHpBonus : p, ev, ul.effect);
                    break;
                case UltimateType.Frenzy:
                    for (int i = 0; i < cfg.frenzyHits; i++)
                    {
                        var f = Foes(u);
                        if (f.Count == 0) break;
                        Hit(u, f[rng.Next(f.Count)], p, ev, ul.effect);
                    }
                    break;
                case UltimateType.Eclipse:
                    foreach (var f in Foes(u))
                    {
                        Hit(u, f, p, ev, ul.effect);
                        if (!f.dead) AddBuff(f, StatKind.DEF, -cfg.hexDefenseDown, ev);
                    }
                    break;
                case UltimateType.Sanctuary:
                    foreach (var a in Allies(u)) { Heal(u, a, a.maxHp * p, ev, ul.effect); AddShield(u, a, a.maxHp * cfg.sanctuaryShield, ev, ul.effect); }
                    break;
                case UltimateType.Bulwark:
                    u.taunt = cfg.buffTurns; u.tauntStamp = stamp;
                    ev.Add(new BattleEvent { type = BattleEventType.Taunt, source = u, target = u });
                    foreach (var a in Allies(u)) AddShield(u, a, u.maxHp * p, ev, ul.effect);
                    break;
            }
        }

        public List<BattleEvent> EnemyAct(BattleUnit u)
        {
            var ev = new List<BattleEvent>();
            u.turns++;
            var hs = Alive(heroes);
            if (hs.Count == 0) return ev;
            if (u.isBoss && cfg.bossSpecialEvery > 0 && u.turns % cfg.bossSpecialEvery == 0)
            {
                ev.Add(new BattleEvent { type = BattleEventType.BossSpecial, source = u, text = u.enemy.bossSkillName, effect = u.enemy.effect, element = u.element });
                ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                foreach (var h in hs) Hit(u, h, cfg.bossSpecialPower, ev, u.enemy.effect);
                return ev;
            }
            BattleUnit t = null;
            foreach (var h in hs) if (h.taunt > 0) { t = h; break; }
            if (t == null)
            {
                if (rng.NextDouble() < cfg.enemyFocusWeakest)
                {
                    t = hs[0];
                    foreach (var h in hs) if (h.HpRatio < t.HpRatio) t = h;
                }
                else t = hs[rng.Next(hs.Count)];
            }
            ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
            Hit(u, t, 1f, ev, u.enemy.effect);
            if (!t.dead && u.enemy.weakenChance > 0 && rng.NextDouble() < u.enemy.weakenChance) AddBuff(t, StatKind.ATK, -0.2f, ev);
            return ev;
        }

        // ---------- primitives ----------

        void Hit(BattleUnit a, BattleUnit t, float mult, List<BattleEvent> ev, BattleEffect fx)
        {
            if (t == null || t.dead) return;
            bool weak = ElementInfo.Beats(a.element, t.element);
            bool res = !weak && ElementInfo.Resists(a.element, t.element);
            float em = weak ? cfg.advantageMultiplier : res ? cfg.disadvantageMultiplier : 1f;
            bool crit = rng.NextDouble() < cfg.critChance;
            float variance = 1f + (float)(rng.NextDouble() * 2 - 1) * cfg.damageVariance;
            float d = a.Stat(StatKind.ATK) * mult * cfg.defenseConstant / (cfg.defenseConstant + t.Stat(StatKind.DEF)) * em * (crit ? cfg.critMultiplier : 1f) * variance;
            int dmg = Mathf.Max(1, Mathf.RoundToInt(d));
            float rem = dmg;
            if (t.shield > 0) { float ab = Mathf.Min(t.shield, rem); t.shield -= ab; rem -= ab; }
            t.hp = Mathf.Max(0, t.hp - rem);
            a.damageDealt += dmg;
            if (t.isHero) t.energy = Mathf.Min(cfg.ultimateCost, t.energy + cfg.energyWhenHit);
            ev.Add(new BattleEvent { type = BattleEventType.Damage, source = a, target = t, amount = dmg, crit = crit, weak = weak, resisted = res, effect = fx, element = a.element });
            if (t.hp <= 0)
            {
                t.dead = true; t.shield = 0;
                ev.Add(new BattleEvent { type = BattleEventType.Death, target = t });
            }
        }

        void Heal(BattleUnit src, BattleUnit t, float amount, List<BattleEvent> ev, BattleEffect fx)
        {
            if (t.dead) return;
            int n = Mathf.RoundToInt(amount);
            t.hp = Mathf.Min(t.maxHp, t.hp + n);
            ev.Add(new BattleEvent { type = BattleEventType.Heal, source = src, target = t, amount = n, effect = fx, element = src.element });
        }

        void AddShield(BattleUnit src, BattleUnit t, float amount, List<BattleEvent> ev, BattleEffect fx)
        {
            int n = Mathf.RoundToInt(amount);
            t.shield += n;
            ev.Add(new BattleEvent { type = BattleEventType.Shield, source = src, target = t, amount = n, effect = fx, element = src.element });
        }

        void AddBuff(BattleUnit t, StatKind k, float v, List<BattleEvent> ev)
        {
            t.buffs.Add(new StatusEffect { stat = k, value = v, turns = cfg.buffTurns, stamp = stamp });
            ev.Add(new BattleEvent { type = BattleEventType.Buff, target = t, amount = Mathf.RoundToInt(v * 100), text = k.ToString() });
        }

        void GainEnergy(BattleUnit u, float n) { if (u.isHero) u.energy = Mathf.Min(cfg.ultimateCost, u.energy + n); }

        // ---------- simulation ----------

        public static BattleSimResult Simulate(StageData stage, List<HeroEntry> team, BattleConfig cfg, int seed, int maxTurns = 600)
        {
            var b = new BattleEngine(stage, team, cfg, seed);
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
