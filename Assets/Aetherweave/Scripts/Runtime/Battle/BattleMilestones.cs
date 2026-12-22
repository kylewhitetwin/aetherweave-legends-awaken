using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Ascension milestones in battle (owner-approved doc, 22 Dec 2026; the words are in Core/MilestoneBook.cs).
    /// A hero's open count is BattleUnit.milestones (0-3, from Ascension.Milestones): 1 = his Skill upgrade,
    /// 2 = his passive, 3 = his Ultimate upgrade. The hooks are small calls from BattleEngine.cs; the rules live here.
    /// Batch 1: the nine 5-stars (Tezca, Hildergrant, Bartholomew, Elden, Durgan, Caelum, Aurelian, Vesper, Kemmet).
    /// Batch 2: the eleven 4-stars (Kael, Brannoc, Linden, Marrek, Lucien, Noct, Ishan, Griff, Thane, Lumen, Garrick).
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
            PxRoundStart();
            if (round != 1) return;
            foreach (var t in heroes)
            {
                if (t.dead) continue;
                if (M(t, "marrek", 2)) { GainEnergy(t, 30f); Pop(t, MilestoneBook.Of("marrek").passive, pending); }   // Hidden Cargo
                if (M(t, "ishan", 2)) { foreach (var a in heroes) if (!a.dead) a.spd += 5f; Pop(t, MilestoneBook.Of("ishan").passive, pending); }   // Never Lost
                if (M(t, "garrick", 2))
                {
                    // Builds the Walls: the front row starts with a shield worth 10% of their max HP
                    foreach (var a in heroes) if (!a.dead && !a.backRow) AddShield(t, a, a.maxHp * 0.1f, pending, null);
                    Pop(t, MilestoneBook.Of("garrick").passive, pending);
                }
            }
            // the prince's Before Breakfast: the team starts with 10 energy
            foreach (var t in heroes)
            {
                if (t.dead || !M(t, "tezca_prince", 2)) continue;
                foreach (var a in heroes) if (!a.dead) GainEnergy(a, 10f);
                Pop(t, MilestoneBook.Of("tezca_prince").passive, pending);
                break;
            }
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
            if (u.isHero)
            {
                // Linden, The Flowers Talk Back: allies in his row heal 4% max HP each turn
                var ln = heroes.Find(h => !h.dead && h.backRow == u.backRow && M(h, "rowan", 2));
                if (ln != null) Heal(ln, u, u.maxHp * 0.04f, ev, null);
                // Thane: Rootbound Stance heals him 10% max HP each turn while he taunts
                if (M(u, "thane", 1) && u.taunt > 0) Heal(u, u, u.maxHp * 0.1f, ev, null);
                // Lucien, A Bow Before the Charge: on his first turn he taunts and gains +20% DEF for 2 turns
                if (M(u, "lucien", 2) && Once(u, "bow"))
                {
                    u.taunt = cfg.buffTurns; u.tauntStamp = stamp;
                    ev.Add(new BattleEvent { type = BattleEventType.Taunt, source = u, target = u });
                    AddBuff(u, StatKind.DEF, 0.2f, ev, 2);
                    Pop(u, MilestoneBook.Of("lucien").passive, ev);
                }
                // Garrick: Tempered Stand's +20% DEF ends when his shield breaks
                if (u.shield <= 0) u.buffs.RemoveAll(b => b.stat == StatKind.DEF && b.turns >= 90);
            }
            PxTurnStart(u, ev);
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
            var hit0 = target != null && !target.dead && !target.isHero ? target : hitLog.Count > 0 ? hitLog[0] : null;
            if (M(u, "brannoc", 1)) AddShield(u, u, u.maxHp * 0.1f, ev, u.hero.skill.effect);
            if (M(u, "rowan", 1)) foreach (var a in Allies(u)) if (a.backRow) GainEnergy(a, 10f);
            if (M(u, "marrek", 1) && hit0 != null && !hit0.dead)
            {
                // Harpoon Hook steals the target's shield, or one buff if it has no shield
                if (hit0.shield > 0) { float sh = hit0.shield; hit0.shield = 0; AddShield(u, u, sh, ev, null); Pop(u, "Stolen shield", ev); }
                else
                {
                    StatusEffect best = null;
                    foreach (var b in hit0.buffs) if (b.value > 0 && (best == null || b.value > best.value)) best = b;
                    if (best != null) { hit0.buffs.Remove(best); u.buffs.Add(new StatusEffect { stat = best.stat, value = best.value, turns = Mathf.Min(best.turns, 3), stamp = stamp }); Pop(u, "Stolen " + best.stat, ev); }
                }
            }
            if (M(u, "lucien", 1)) foreach (var a in Allies(u)) if (a.backRow) AddBuff(a, StatKind.ATK, 0.15f, ev, 2);
            if (M(u, "ishan", 1)) { var nx = queue.Find(x => x.isHero && !x.dead && x != u); if (nx != null) GainEnergy(nx, 20f); }
            if (M(u, "griff", 1) && hit0 != null)
            {
                // Chain Rush bounces to a second enemy for half damage
                BattleUnit other = null;
                foreach (var f in Foes(u)) if (f != hit0 && (other == null || f.hp < other.hp)) other = f;
                if (other != null) { ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = other, text = "Chain" }); Hit(u, other, cfg.SkillPower(u.hero.skill) * u.skillMul * 0.5f, ev, u.hero.skill.effect); }
            }
            if (M(u, "lumen", 1)) foreach (var a in Allies(u)) AddBuff(a, StatKind.DEF, 0.1f, ev, cfg.rallyTurns);
            if (M(u, "garrick", 1)) AddBuff(u, StatKind.DEF, 0.2f, ev, 99);   // lasts while the shield holds (removed when it breaks)
            if (M(u, "tezca_prince", 1))
            {
                // Sunrise Pounce: the next ally to act gets +10% SPD for 2 turns
                var next = queue.Find(x => x.isHero && !x.dead && x != u);
                if (next != null) AddBuff(next, StatKind.SPD, 0.1f, ev, 2);
            }
            PxAfterSkill(u, target, ev);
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
            if (M(u, "tezca_prince", 3)) foreach (var a in Allies(u)) AddBuff(a, StatKind.SPD, 0.1f, ev, 2);   // Morning Rally: +10% SPD
            var first = hitLog.Count > 0 ? hitLog[0] : null;
            if (M(u, "kael", 3) && first != null && !first.dead) while (first.burnStacks < 3) { int b0 = first.burnStacks; Burn(u, first, ev); if (first.burnStacks == b0) break; }
            if (M(u, "brannoc", 3) && first != null && !first.dead) Paralyze(u, first, ev, 1);
            if (M(u, "rowan", 3)) CleanseWard(u, true, false, ev);
            if (M(u, "marrek", 3))
                foreach (var f in Foes(u)) { if (queue.Remove(f)) queue.Add(f); else f.delayNext = true; }   // every enemy's turn pushed back
            if (M(u, "lucien", 3) && first != null && !first.dead) { if (queue.Remove(first)) queue.Add(first); else first.delayNext = true; }
            if (M(u, "noct", 3)) foreach (var f in hitLog) if (!f.dead && f.paralyzed <= 0) Seal(u, f, 1, ev);
            if (M(u, "ishan", 3)) foreach (var a in Allies(u)) AddBuff(a, StatKind.SPD, 0.1f, ev, 2);
            if (M(u, "thane", 3)) foreach (var a in Allies(u)) { a.hotShare = 0.1f; a.hotTurns = 2; a.hotSource = u; }
            if (M(u, "lumen", 3)) foreach (var a in Allies(u)) if (a != u) GainEnergy(a, 10f);
            foreach (var l in heroes) if (l != u && !l.dead && u.isHero && M(l, "lumen", 2)) { GainEnergy(l, 15f); Pop(l, MilestoneBook.Of("lumen").passive, ev); }
            if (M(u, "garrick", 3))
            {
                float gp = cfg.UltimatePower(u.hero.ultimate) * u.ultMul;
                foreach (var a in Allies(u)) AddShield(u, a, u.maxHp * gp * 0.2f, ev, u.hero.ultimate.effect);
                foreach (var a in Allies(u)) if (!a.backRow) AddBuff(a, StatKind.DEF, 0.15f, ev, 2);
            }
            PxAfterUltimate(u, ev);
        }

        // ---------- numbers the moves read ----------

        /// <summary>Extra Frenzy, Flourish hits; longer Anthem boosts; Kemmet's wider judgment.</summary>
        int MsExtraHits(BattleUnit u) { int n = M(u, "durgan", 3) ? 2 : M(u, "caelum", 3) ? 1 : 0; PxExtraHits(u, ref n); return n; }
        int MsAnthemTurns(BattleUnit u) { return M(u, "tezca", 3) || M(u, "lumen", 3) ? 1 : 0; }
        float MsStrikeBonus(BattleUnit u) { return M(u, "lucien", 3) ? 1f : 0f; }      // Charge of the Dawn Lance: +100% ATK
        bool MsCounterCrit(BattleUnit u) { return M(u, "kael", 1); }                   // Ember Draw's counter always crits

        /// <summary>Who is casting an Ultimate right now (Griff's Cackling Carnage).</summary>
        BattleUnit ultCaster;
        /// <summary>Once-a-battle triggers: Lucien's first turn, Brannoc's Honey Bread.</summary>
        readonly HashSet<string> onceDone = new HashSet<string>();
        bool Once(BattleUnit u, string tag) { return onceDone.Add(tag + "#" + heroes.IndexOf(u)); }

        /// <summary>Thane's Roots Go Deep: no seals and no stat cuts.</summary>
        bool MsImmune(BattleUnit t, List<BattleEvent> ev)
        {
            if (!M(t, "thane", 2)) return false;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = MilestoneBook.Of("thane").passive });
            return true;
        }

        /// <summary>An enemy falls: Griff's Paid in Coin.</summary>
        void MsOnKill(BattleUnit a, BattleUnit t, List<BattleEvent> ev)
        {
            if (t.isHero) return;
            foreach (var g in heroes) if (!g.dead && M(g, "griff", 2)) { GainEnergy(g, 25f); Pop(g, MilestoneBook.Of("griff").passive, ev); }
        }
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
            if (M(a, "kael", 2) && (t.isBoss || Foes(a).Count == 1)) m *= 1.2f;  // One Cut
            if (!t.isHero && (t.sealLeft > 0 || t.paralyzed > 0) && heroes.Exists(k => !k.dead && M(k, "noct", 1))) m *= 1.15f;   // Noct's Dirge: sealed or paralyzed enemies
            if (M(a, "noct", 2) && t.HpRatio < 0.3f) m *= 1.25f;               // Requiem in Advance
            if (M(a, "griff", 3) && ultCaster == a && t.paralyzed > 0) m *= 1.2f;   // Cackling Carnage on the paralyzed
            PxDamage(a, t, ref m);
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
            if (t.isHero && t.HpRatio < 0.3f)
            {
                // Brannoc's Honey Bread: once a battle, the first ally to drop below 30% HP is healed 20%
                var br = heroes.Find(h => !h.dead && M(h, "brannoc", 2));
                if (br != null && onceDone.Add("honey")) { Heal(br, t, t.maxHp * 0.2f, ev, null); Pop(br, MilestoneBook.Of("brannoc").passive, ev); }
            }
            if (t.isHero && t.shield <= 0 && M(t, "garrick", 1)) t.buffs.RemoveAll(b => b.stat == StatKind.DEF && b.turns >= 90);   // the shield broke
            PxAfterHit(a, t, hpBefore, ev);
        }

        /// <summary>Caelum's countered enemy deals 20% less damage for 2 turns.</summary>
        void MsAfterCounter(BattleUnit hero, BattleUnit foe, List<BattleEvent> ev)
        {
            if (M(hero, "caelum", 1) && !foe.dead) AddBuff(foe, StatKind.ATK, -0.2f, ev, 2);
            PxAfterCounter(hero, foe, ev);
        }

        /// <summary>Milestone timers that run on the unit's own turns.</summary>
        void MsEndTurn(BattleUnit u)
        {
            if (u.markTurns > 0 && u.markStamp != stamp) u.markTurns--;
            if (u.thornsTurns > 0 && u.thornsStamp != stamp) u.thornsTurns--;
            PxEndTurn(u);
        }

        // ---------- extension points ----------
        // Optional hooks for milestones kept outside this file (a second part of this class elsewhere in the project
        // may fill them in; when none does, the calls do nothing and are compiled away).
        partial void PxRoundStart();
        partial void PxTurnStart(BattleUnit u, List<BattleEvent> ev);
        partial void PxAfterSkill(BattleUnit u, BattleUnit target, List<BattleEvent> ev);
        partial void PxBeforeUltimate(BattleUnit u, List<BattleEvent> ev);
        partial void PxAfterUltimate(BattleUnit u, List<BattleEvent> ev);
        partial void PxExtraHits(BattleUnit u, ref int n);
        partial void PxDamage(BattleUnit a, BattleUnit t, ref float m);
        partial void PxAfterHit(BattleUnit a, BattleUnit t, float hpBefore, List<BattleEvent> ev);
        partial void PxAfterCounter(BattleUnit hero, BattleUnit foe, List<BattleEvent> ev);
        partial void PxEndTurn(BattleUnit u);
        static partial void PxRowOf(BattleUnit u, ActionKind k, ref RowAttack row);
    }
}
