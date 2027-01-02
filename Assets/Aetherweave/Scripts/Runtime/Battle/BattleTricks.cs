using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Six everyday enemies with a trick of their own, each with a way to beat it (Kyle, 1 Jan 2027: "all 6").
    /// - Gloomwing Moth (Lure): flies at whoever has the fullest Ultimate and eats some of it (one meal a hero, a round).
    /// - Reefjaw Crab (Shell): every third turn it shuts instead of attacking. Hits hardly hurt it; poison and burn get in.
    /// - Thornback Boar (Quills): a close-range hero who hits it with an Attack or Skill is pricked, once a move, never to death.
    /// - Sunforged Golem (Sunblast): glows for two turns, then burns the whole front row. An Arcane hit puts the light out.
    /// - Ironshod War-Hound (Scent): its bite marks a hero and every hound goes for him, harder, until he guards or it fades.
    /// - Ironshod Soldier (BigSwing): raises his sword a turn early, then strikes very hard. A stun or a seal stops it.
    /// </summary>
    public partial class BattleEngine
    {
        public const int ScentTurns = 2;

        // ---------- what hurt, for the advice after a loss (Kyle, 1 Jan) ----------

        /// <summary>How much each trick cost the team in this battle, as shares of a hero's full health.</summary>
        readonly Dictionary<MonsterTrait, float> trickCost = new Dictionary<MonsterTrait, float>();
        void Cost(MonsterTrait t, float share) { float was; trickCost.TryGetValue(t, out was); trickCost[t] = was + share; }

        /// <summary>The trick that cost the team most, or None when none of them mattered (less than half a hero's health).</summary>
        public MonsterTrait WorstTrick()
        {
            var worst = MonsterTrait.None; float most = 0.5f;
            foreach (var kv in trickCost) if (kv.Value > most) { worst = kv.Key; most = kv.Value; }
            return worst;
        }

        /// <summary>Whom a tricky enemy goes for, or null for the usual choice. A taunt still comes first.</summary>
        BattleUnit TrickTarget(BattleUnit u, List<BattleUnit> hs)
        {
            var tr = u.enemy.trait;
            if (tr != MonsterTrait.Lure && tr != MonsterTrait.Scent) return null;
            foreach (var h in hs) if (h.taunt > 0 && rng.NextDouble() < cfg.tauntChance) return h;
            BattleUnit best = null;
            foreach (var h in hs)
            {
                if (Away(h)) continue;
                if (tr == MonsterTrait.Scent) { if (h.scentTurns > 0) return h; }
                else if (h.energy >= 1f && (best == null || h.energy / h.ultCost > best.energy / best.ultCost)) best = h;
            }
            return best;
        }

        /// <summary>The turn of a tricky enemy; true when it did something other than an ordinary attack.</summary>
        bool TrickTurn(BattleUnit u, List<BattleUnit> hs, List<BattleEvent> ev)
        {
            var e = u.enemy;
            switch (e.trait)
            {
                case MonsterTrait.Shell:
                    if (u.turns % 3 != 2) return false;
                    u.shelled = true; Cost(e.trait, 0.1f);
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Shell shut" });
                    return true;

                case MonsterTrait.Sunblast:
                {
                    if (u.sunGlow < 2)
                    {
                        u.sunGlow++;
                        ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = u.sunGlow == 1 ? "Glowing" : "Glowing bright" });
                        return false;   // and it still strikes
                    }
                    u.sunGlow = 0;
                    var row = FrontRow(heroes).FindAll(h => !Away(h));
                    if (row.Count == 0) row = hs;
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Sunburst" });
                    foreach (var h in row) Cost(e.trait, Hit(u, h, e.traitPower, ev, e.effect) / h.maxHp);
                    return true;
                }

                case MonsterTrait.BigSwing:
                    if (u.raised)
                    {
                        u.raised = false;
                        ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Big swing" });
                        ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                        var at = PickTarget(hs); if (at != null) Cost(e.trait, Hit(u, at, e.traitPower, ev, e.effect) / at.maxHp);
                        return true;
                    }
                    if ((u.turns + u.uid) % 3 != 2) return false;   // a line of soldiers takes it in turns
                    u.raised = true;
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Sword raised" });
                    return true;
            }
            return false;
        }

        /// <summary>A stun or a seal undoes what he was getting ready.</summary>
        void BreakTrick(BattleUnit u, List<BattleEvent> ev)
        {
            if (u == null || u.isHero || u.dead) return;
            bool sword = u.raised, light = u.sunGlow > 0; u.raised = false; u.sunGlow = 0; u.shelled = false;
            if (sword || light) ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = sword ? "Swing stopped" : "Light put out" });
        }

        /// <summary>What a tricky enemy's bite leaves behind.</summary>
        void TrickAfterHit(BattleUnit u, BattleUnit t, int dealt, List<BattleEvent> ev)
        {
            var e = u.enemy;
            if (e.trait == MonsterTrait.Lure && t.energy >= 1f && t.sippedRound != round)
            {
                t.sippedRound = round; Cost(e.trait, 0.12f);
                t.energy = Mathf.Max(0f, t.energy - e.traitPower * t.ultCost);
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = t, text = "Light eaten" });
            }
            if (e.trait == MonsterTrait.Scent && t.scentTurns > 0) Cost(e.trait, dealt / t.maxHp);
            if (e.trait == MonsterTrait.Scent && t.scentTurns <= 0 && !heroes.Exists(h => !h.dead && h.scentTurns > 0))
            {
                if (Resisted(u, t, ev) || Warded(u, t, ev)) return;
                t.scentTurns = ScentTurns; t.scentStamp = stamp;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = t, text = "Scented" });
            }
        }

        void LoseScent(BattleUnit h, List<BattleEvent> ev)
        {
            if (h.scentTurns <= 0) return;
            h.scentTurns = 0;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = h, target = h, text = "Scent lost" });
        }

        /// <summary>What the tricks do to a hit's damage (the hit foretold on the bar uses it too).</summary>
        static float TrickDamage(BattleUnit a, BattleUnit t)
        {
            if (!a.isHero) return a.enemy != null && a.enemy.trait == MonsterTrait.Scent && a.sealLeft <= 0 && t.scentTurns > 0 ? 1f + a.enemy.traitPower : 1f;
            return t.shelled && t.sealLeft <= 0 && t.enemy != null ? 1f - t.enemy.traitPower : 1f;
        }

        ActionKind moving = ActionKind.Defend;   // the hero move being resolved
        BattleUnit pricked;                      // the boar it hit up close

        void TrickWhenHit(BattleUnit a, BattleUnit t, List<BattleEvent> ev)
        {
            if (!a.isHero || t.isHero || t.enemy == null) return;
            if (t.sunGlow > 0 && a.element == Element.Arcane)
            {
                t.sunGlow = 0;
                if (!t.dead) ev.Add(new BattleEvent { type = BattleEventType.Trait, source = a, target = t, text = "Light put out" });
            }
            if (t.enemy.trait == MonsterTrait.Quills && t.sealLeft <= 0 && a == current && (moving == ActionKind.Attack || moving == ActionKind.Skill)
                && a.hero != null && a.hero.attackReach == AttackReach.Melee && RowOf(a, moving) != RowAttack.Snipe) pricked = t;
        }

        /// <summary>After a hero's move: the quills he ran into.</summary>
        void Prick(BattleUnit u, List<BattleEvent> ev)
        {
            var b = pricked; pricked = null;
            if (b == null || u.dead) return;
            float d = b.Stat(StatKind.ATK) * b.enemy.traitPower * DefK / (DefK + u.Stat(StatKind.DEF)) * (1f - u.damageReduction);
            int dmg = Mathf.Max(1, Mathf.RoundToInt(d)); float rem = dmg;
            if (u.shield > 0) { float ab = Mathf.Min(u.shield, rem); u.shield -= ab; rem -= ab; }
            u.hp = Mathf.Max(1f, u.hp - rem); b.damageDealt += dmg; Cost(MonsterTrait.Quills, dmg / u.maxHp);
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = b, target = u, text = "Quills" });
            ev.Add(new BattleEvent { type = BattleEventType.Damage, source = b, target = u, amount = dmg, element = b.element });
        }
    }
}
