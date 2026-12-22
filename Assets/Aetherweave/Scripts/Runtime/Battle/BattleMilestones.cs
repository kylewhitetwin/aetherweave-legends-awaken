using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Ascension milestones in battle (owner-approved doc, 22 Dec 2026; the words are in Core/MilestoneBook.cs).
    /// A hero's open count is BattleUnit.milestones (0-3, from Ascension.Milestones): 1 = his Skill upgrade,
    /// 2 = his passive, 3 = his Ultimate upgrade. The hooks are small calls from BattleEngine.cs; the rules live here.
    /// Batch 1: the nine 5-stars (Tezca, Hildergrant, Bartholomew, Elden, Durgan, Caelum, Aurelian, Vesper, Kemmet).
    /// </summary>
    public partial class BattleEngine
    {
        /// <summary>Events from triggers outside an action (battle start); shown with the next action.</summary>
        readonly List<BattleEvent> pending = new List<BattleEvent>();

        /// <summary>True when hero u is this hero and has milestone n (1-3) open.</summary>
        static bool M(BattleUnit u, string id, int n) { return u != null && u.isHero && u.hero != null && u.milestones >= n && u.hero.id == id; }

        void Pop(BattleUnit u, string text, List<BattleEvent> ev) { ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = text }); }

        BattleUnit MostHurt(BattleUnit u)
        {
            BattleUnit w = null;
            foreach (var a in Allies(u)) if (w == null || a.HpRatio < w.HpRatio) w = a;
            return w;
        }

        // ---------- the round order ----------

        /// <summary>The round's turn order is set: Tezca's First to Leap (first round), and turns pushed back by Kemmet.</summary>
        void MsRoundStart()
        {
            // pushed-back units go last this round
            var late = queue.FindAll(x => x.delayNext);
            foreach (var x in late) { queue.Remove(x); queue.Add(x); x.delayNext = false; }
            if (round != 1) return;
            foreach (var t in heroes)
            {
                if (t.dead || !M(t, "tezca", 2)) continue;
                queue.Remove(t); queue.Insert(0, t);
                Pop(t, MilestoneBook.Of("tezca").passive, pending);
                foreach (var a in heroes) if (!a.dead && a.backRow == t.backRow) AddBuff(a, StatKind.SPD, 0.1f, pending, 2);
                break;
            }
        }

        // ---------- a hero's turn ----------

        /// <summary>Start of a hero's action: events waiting from battle start, healing over time, per-turn passives.</summary>
        void MsTurnStart(BattleUnit u, List<BattleEvent> ev)
        {
            ev.AddRange(pending); pending.Clear();
            if (u.shade) u.shade = false;   // Vesper's Shade Step lasts until his next turn
            if (u.hotTurns > 0)
            {
                u.hotTurns--;
                Heal(u.hotSource, u, u.maxHp * u.hotShare, ev, null);
            }
            if (M(u, "hildergrant", 2) && rng.NextDouble() < 0.25)
            {
                GainEnergy(u, 20f);
                Pop(u, MilestoneBook.Of("hildergrant").passive, ev);
            }
            u.healFocus = M(u, "elden", 2) ? MostHurt(u) : null;   // Second Reading: chosen before anyone is healed
        }

        /// <summary>After a hero's Skill: the Skill milestones.</summary>
        void MsAfterSkill(BattleUnit u, BattleUnit target, List<BattleEvent> ev)
        {
            if (M(u, "tezca", 1))
            {
                var w = MostHurt(u);
                if (w != null) { w.wardTurns = cfg.wardTurns; w.wardStamp = stamp; ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = w, text = "Ward" }); }
            }
            if (M(u, "hildergrant", 1) && hitLog.Count > 0 && !hitLog[0].dead)
            {
                var t = hitLog[0];
                t.markTurns = 2; t.markStamp = stamp;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = t, text = "Marked" });
            }
            if (M(u, "bartholomew", 1)) { u.thornsTurns = cfg.buffTurns; u.thornsStamp = stamp; Pop(u, "Thorns", ev); }
            if (M(u, "elden", 1)) CleanseWard(u, true, false, ev);
            if (M(u, "aurelian", 1))
            {
                var w = u.healFocus ?? MostHurt(u);
                if (w != null) AddBuff(w, StatKind.DEF, 0.2f, ev, 2);
            }
            if (M(u, "vesper", 1)) { u.shade = true; Pop(u, "Shade Step", ev); }
            if (M(u, "kemmet", 1) && target != null && !target.dead && !queue.Contains(target)) target.delayNext = true;   // still to act this round: the Slow already sent it last
        }

        /// <summary>After a hero's Ultimate: the Ultimate milestones that add to it.</summary>
        void MsAfterUltimate(BattleUnit u, List<BattleEvent> ev)
        {
            if (M(u, "tezca", 3)) foreach (var a in Allies(u)) AddShield(u, a, u.maxHp * 0.1f, ev, u.hero.ultimate.effect);
            if (M(u, "bartholomew", 3)) { CleanseWard(u, true, false, ev); u.taunt = cfg.buffTurns + 1; u.tauntStamp = stamp; }
            if (M(u, "elden", 3))
                foreach (var a in Allies(u)) { a.hotShare = 0.08f; a.hotTurns = 2; a.hotSource = u; }
            if (M(u, "aurelian", 3) && !u.reviveUsed)
            {
                BattleUnit fallen = null;
                foreach (var a in heroes) if (a.dead && a != u) { fallen = a; break; }
                if (fallen != null)
                {
                    u.reviveUsed = true;
                    fallen.dead = false; fallen.hp = Mathf.Max(1f, Mathf.Round(fallen.maxHp * 0.3f)); fallen.shield = 0;
                    fallen.buffs.Clear(); fallen.poisonTurns = 0; fallen.burnStacks = 0; fallen.burnTurns = 0;
                    ev.Add(new BattleEvent { type = BattleEventType.Revive, source = u, target = fallen, amount = Mathf.RoundToInt(fallen.hp) });
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = fallen, text = "Revived" });
                }
            }
            if (M(u, "vesper", 3))
                foreach (var f in Foes(u)) if (f.poisonTurns > 0) AddBuff(f, StatKind.DEF, -0.2f, ev, 2);
            if (M(u, "durgan", 3) && u.ultDamage > 0) Heal(u, u, u.ultDamage * 0.1f, ev, null);
        }

        // ---------- numbers the moves read ----------

        /// <summary>Extra Frenzy, Flourish hits; longer Anthem boosts; Kemmet's wider judgment.</summary>
        int MsExtraHits(BattleUnit u) { return M(u, "durgan", 3) ? 2 : M(u, "caelum", 3) ? 1 : 0; }
        int MsAnthemTurns(BattleUnit u) { return M(u, "tezca", 3) ? 1 : 0; }
        float MsJudgeBelow(BattleUnit u, float baseBelow) { return M(u, "kemmet", 3) ? Mathf.Max(baseBelow, 0.65f) : baseBelow; }
        float MsSkillPower(BattleUnit u, SkillData s) { return M(u, "durgan", 1) && s.type == SkillType.Blast && u.HpRatio < 0.5f ? 1.3f : 1f; }
        bool MsGambitTwice(BattleUnit u) { return M(u, "hildergrant", 3); }
        int MsPoisonTurns(BattleUnit src) { return M(src, "vesper", 2) ? 1 : 0; }
        float MsOverhealCap(BattleUnit src) { return M(src, "aurelian", 2) ? 0.35f : cfg.healerOverhealCap; }

        /// <summary>Damage multiplier from milestones, for a hit from a on t (Hit and PreviewHit).</summary>
        float MsDamage(BattleUnit a, BattleUnit t)
        {
            float m = 1f;
            if (t.markTurns > 0) m *= 1.15f;                                    // Hildergrant's mark: everyone hits harder
            if (M(a, "durgan", 2) && a.gritStacks > 0) m *= 1f + 0.05f * a.gritStacks;   // Worse the Odds
            if (t.shade) m *= 0.5f;                                            // Vesper's Shade Step
            return m;
        }

        // ---------- during a hit ----------

        /// <summary>Caelum's first attack of the battle always crits (A Smile First).</summary>
        bool MsForceCrit(BattleUnit a, List<BattleEvent> ev)
        {
            if (!M(a, "caelum", 2) || a.firstStrikeDone) return false;
            a.firstStrikeDone = true;
            GainEnergy(a, 20f);
            Pop(a, MilestoneBook.Of("caelum").passive, ev);
            return true;
        }

        /// <summary>A blow that would fell t: Bartholomew's Unbroken Oath keeps him at 1 HP once a battle. True if saved.</summary>
        bool MsCheatDeath(BattleUnit t, List<BattleEvent> ev)
        {
            if (!M(t, "bartholomew", 2) || t.oathUsed) return false;
            t.oathUsed = true;
            t.hp = 1f;
            Pop(t, MilestoneBook.Of("bartholomew").passive, ev);
            AddShield(t, t, t.maxHp * 0.2f, ev, null);
            return true;
        }

        /// <summary>After a hit lands on t (alive): thorns, Worse the Odds, Keeper of the Last Hour.</summary>
        void MsAfterHit(BattleUnit a, BattleUnit t, float hpBefore, List<BattleEvent> ev)
        {
            if (t.isHero && !a.isHero && !a.dead && t.thornsTurns > 0 && M(t, "bartholomew", 1))
            {
                int back = Mathf.Max(1, Mathf.RoundToInt(t.Stat(StatKind.ATK) * 0.3f * cfg.defenseConstant / (cfg.defenseConstant + a.Stat(StatKind.DEF))));
                a.hp = Mathf.Max(0, a.hp - back);
                t.damageDealt += back;
                ev.Add(new BattleEvent { type = BattleEventType.Damage, source = t, target = a, amount = back, element = t.element });
                if (a.hp <= 0) { a.dead = true; a.shield = 0; ev.Add(new BattleEvent { type = BattleEventType.Death, target = a }); }
            }
            if (t.isHero && !a.isHero && M(t, "durgan", 2) && t.gritStacks < 6)
            {
                t.gritStacks++;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = MilestoneBook.Of("durgan").passive + " +" + (5 * t.gritStacks) + "%" });
            }
            if (!t.isHero && !t.halfMarked && hpBefore >= t.maxHp * 0.5f && t.hp < t.maxHp * 0.5f)
            {
                t.halfMarked = true;
                foreach (var k in heroes)
                    if (!k.dead && M(k, "kemmet", 2)) { GainEnergy(k, 15f); Pop(k, MilestoneBook.Of("kemmet").passive, ev); }
            }
        }

        /// <summary>Caelum's countered enemy deals 20% less damage for 2 turns.</summary>
        void MsAfterCounter(BattleUnit hero, BattleUnit foe, List<BattleEvent> ev)
        {
            if (M(hero, "caelum", 1) && !foe.dead) AddBuff(foe, StatKind.ATK, -0.2f, ev, 2);
        }

        /// <summary>Milestone timers that run on the unit's own turns.</summary>
        void MsEndTurn(BattleUnit u)
        {
            if (u.markTurns > 0 && u.markStamp != stamp) u.markTurns--;
            if (u.thornsTurns > 0 && u.thornsStamp != stamp) u.thornsTurns--;
        }
    }
}
