using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The Threadbound (Kyle, 1 Jan 2027: "battles against shadow versions of all the heroes"): Starlit Ascent's enemies. The tower weaves
    /// them from the threads that tie each hero to the Weaver; they are copies, never the heroes themselves. Each fights with the hero's
    /// real attack, Skill, Ultimate, class and personality, and fills his energy the same way; the floor says how
    /// high his moves are levelled, which of his Ascension boosts are open and which formation the team stands in (StageData.thread...).
    /// What is different on their side, so that it stays fair to the player:
    /// - poison and burns hurt a hero at the start of his turn but never finish him off; paralysis is a stun or nothing;
    /// - a Threadbound who taunts has to be hit first by moves that pick one target (a seal ends it, and moves that hit everybody don't care);
    /// - a counter is never answered by another counter; the Threadbound don't Guard.
    /// </summary>
    public partial class BattleEngine
    {
        bool countering;   // a counterattack is being struck

        BattleUnit ShadowUnit(EnemyData e, int i, float pw, float pa)
        {
            var c = e.bossHero; var st = Game.BaseStats(c, cfg, stage.level, 0, 0);
            float hp = Mathf.Round(st.hp * e.hpMultiplier * pw);
            return new BattleUnit
            {
                uid = uidCounter++, isHero = false, hero = c, enemy = e, name = e.displayName, element = c.element, level = stage.level,
                maxHp = hp, hp = hp, atk = Mathf.Round(st.atk * e.atkMultiplier * pa), def = Mathf.Round(st.def * Mathf.Max(0.1f, e.defMultiplier)), spd = st.spd,
                ultCost = cfg.UltimateCost(c.ultimate), energy = 0f, cls = c.Class, sub = c.personality, pure = ClassInfo.Of(c.personality) == c.Class,
                slot = i, isBoss = e.isBoss, backRow = i >= BattleConfig.FrontCount(stage.ThreadFormation), cameAt = round,
                atkMul = cfg.MoveMultiplier(MoveKind.Attack, stage.threadMoves), skillMul = cfg.MoveMultiplier(MoveKind.Skill, stage.threadMoves), ultMul = cfg.MoveMultiplier(MoveKind.Ultimate, stage.threadMoves),
                milestones = Mathf.Clamp(e.isBoss ? Mathf.Max(stage.threadBoosts, stage.threadLeaderBoosts) : stage.threadBoosts, 0, 3)
            };
        }

        void ShadowsArrive()
        {
            var team = enemies.FindAll(x => x.Shadow);
            if (team.Count == 0) return;
            FormationBonus(team, stage.ThreadFormation); StartWards(team); ClassPassives(team);
        }

        /// <summary>The Threadbound who hold this hero's single-target moves on themselves.</summary>
        List<BattleUnit> Taunters(BattleUnit u)
        {
            if (u.isHero) return enemies.FindAll(x => !x.dead && x.Shadow && x.taunt > 0 && x.sealLeft <= 0);
            return new List<BattleUnit>();
        }

        /// <summary>Whom a Threadbound goes for: a hero who taunts (as often as for any enemy), else within his reach someone he is strong
        /// against, the weakest, or anybody.</summary>
        BattleUnit ShadowTarget(BattleUnit u, ActionKind kind)
        {
            var all = Alive(heroes); if (all.Count == 0) return null;
            foreach (var h in all) if (h.taunt > 0 && rng.NextDouble() < cfg.tauntChance) return h;
            var f = SingleTarget(u, kind) && NeedsFront(u, kind) ? FrontRow(heroes) : all;
            if (RowOf(u, kind) == RowAttack.Snipe) { var back = BackRow(heroes); if (back.Count > 0) f = back; }
            var up = f.FindAll(h => !Away(h)); if (up.Count > 0) f = up;
            double roll = rng.NextDouble();
            if (roll < 0.35) { var weak = f.FindAll(h => ElementInfo.Beats(u.element, h.element)); if (weak.Count > 0) return weak[rng.Next(weak.Count)]; }
            if (roll < 0.35 + 0.65 * cfg.enemyFocusWeakest * 0.5) { var low = f[0]; foreach (var h in f) if (h.HpRatio < low.HpRatio) low = h; return low; }
            return f[rng.Next(f.Count)];
        }

        void ShadowAct(BattleUnit u, List<BattleEvent> ev)
        {
            if (u.sealLeft > 0) ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Sealed" });
            bool keep = keepUlts; keepUlts = false;   // the player's own Auto setting
            BattleUnit t; var k = AutoAction(u, out t);
            keepUlts = keep;
            if (k != ActionKind.Skill && k != ActionKind.Ultimate && t == null) return;
            ev.AddRange(HeroAct(u, k, t));
        }

        /// <summary>Poison and burns on a hero (only the Threadbound leave them): at the start of his turn, down to 1 HP at worst.</summary>
        void ShadowTicks(BattleUnit u, List<BattleEvent> ev)
        {
            if (u.Burning)
            {
                u.burnTurns--; Tick(u, u.burner, u.burnDmg * u.burnStacks, "Burn", Element.Ember, ev);
                if (u.burnTurns == 0) { u.burnStacks = 0; u.burnDmg = 0; }
            }
            if (u.poisonTurns > 0)
            {
                if (u.rot <= 0f) u.poisonTurns--;
                Tick(u, u.poisoner, u.poison, "Poison", u.poisoner != null ? u.poisoner.element : u.element, ev);
                if (u.poisonTurns == 0) u.poison = 0;
                else if (u.rot > 0f) u.poison = Mathf.Max(u.poison, Mathf.Min(u.rotCap, u.poison * (1f + u.rot)));
            }
        }

        void Tick(BattleUnit u, BattleUnit by, float raw, string word, Element el, List<BattleEvent> ev)
        {
            int d = Mathf.Max(1, Mathf.RoundToInt(raw * DefK / (DefK + u.Stat(StatKind.DEF))));
            d = Mathf.Min(d, Mathf.Max(0, Mathf.FloorToInt(u.hp) - 1)); if (d <= 0) return;
            u.hp -= d; if (by != null) by.damageDealt += d;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = word });
            ev.Add(new BattleEvent { type = BattleEventType.Damage, source = by, target = u, amount = d, element = el });
        }
    }
}
