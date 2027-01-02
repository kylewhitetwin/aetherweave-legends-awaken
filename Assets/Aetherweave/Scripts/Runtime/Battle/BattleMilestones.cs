using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Ascension milestones in battle (owner-approved doc, 22 Dec 2026; the words are in Core/MilestoneBook.cs).
    /// A hero's open count is BattleUnit.milestones (0-3, from Ascension.Milestones): 1 = his Skill upgrade,
    /// 2 = his passive, 3 = his Ultimate upgrade. The hooks are small calls from BattleEngine.cs; the rules live here.
    /// Since 1 Jan 2027 they work for both sides: the Threadbound (shadows of heroes, BattleShadows.cs) have them too, from the higher
    /// floors of Starlit Ascent. Each rule reads "heroes" as the side of the one it belongs to (a local of that name).
    /// Batch 1: the nine 5-stars (Tezca, Hildergrant, Bartholomew, Elden, Durgan, Caelum, Aurelian, Vesper, Kemmet).
    /// Batch 2: written for the 4-stars (Mateo, Brannoc, Linden, Kanek, Lucien, Noct, Ishan, Nsaku, Thane, Lumen, Garrick).
    /// Batch 3: written for the 3-stars (Pip, Toma, Bram, Tlachi, Reyn, Xook, Jasper, Ozric, Corin, Kesh).
    /// Rarity changes (23 Dec): Linden, Brannoc and Nsaku are now 3-star, Kesh and Corin 4-star; each keeps his milestones, which open at his new rarity's ranks.
    /// </summary>
    public partial class BattleEngine
    {
        /// <summary>Events from triggers outside an action (battle start); shown with the next action.</summary>
        readonly List<BattleEvent> pending = new List<BattleEvent>();
        /// <summary>Young Ollin's Counted Twice: the ally who last dropped below 30% HP (his next Mind the Step! goes to him).</summary>
        readonly BattleUnit[] ollinMarks = new BattleUnit[2];
        /// <summary>The side a unit fights on, the fallen included.</summary>
        List<BattleUnit> Side(BattleUnit u) { return u.isHero ? heroes : enemies; }

        /// <summary>Who young Ollin's Mind the Step! shields: the ally Counted Twice marked, else the one with the lowest HP.</summary>
        /// <summary>Suamo, The Golden Vow (milestone 1): the ally Gilded Vow shields also gets +10% DEF for 2 turns.</summary>
        void MsGildedVow(BattleUnit u, BattleUnit on, List<BattleEvent> ev) { if (M(u, "brannoc", 1) && on != null && !on.dead) AddBuff(on, StatKind.DEF, 0.1f, ev, 2); }

        BattleUnit OllinGuardTarget(BattleUnit u)
        {
            if (M(u, "ollin", 2)) { int k = u.isHero ? 0 : 1; var m = ollinMarks[k]; if (m != null && !m.dead) { ollinMarks[k] = null; return m; } }
            return MostHurt(u) ?? u;
        }

        /// <summary>True when hero u is this hero and has milestone n (1-3) open.</summary>
        static bool M(BattleUnit u, string id, int n) { return u != null && u.hero != null && u.milestones >= n && u.hero.id == id; }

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
            bool shadows = enemies.Exists(x => x.Shadow);
            if (shadows) MsSideStarts(enemies);
            MsSideStarts(heroes);
            // the round-1 speed passives (Nilo, Ishan, Tezca's row) count for round 1's order too, then Tezca goes first
            queue.Sort((a, b) => b.Stat(StatKind.SPD).CompareTo(a.Stat(StatKind.SPD)));
            if (shadows) MsLeapFirst(enemies);
            MsLeapFirst(heroes);   // the player's own Tezca before a shadow of him
        }

        /// <summary>What a side's passives give it as the battle starts.</summary>
        void MsSideStarts(List<BattleUnit> heroes)
        {
            foreach (var t in heroes)
            {
                if (t.dead) continue;
                if (M(t, "marrek", 2)) { GainEnergy(t, 30f); Pop(t, MilestoneBook.Of("marrek").passive, pending); }   // Hidden Cargo
                if (M(t, "brannoc", 2)) { AddShield(t, t, t.maxHp * 0.1f, pending, null); Pop(t, MilestoneBook.Of("brannoc").passive, pending); }   // Suamo, The Golden Vow: a gold shield from the start
                if (M(t, "kusi", 2)) { GainEnergy(t, 20f); Pop(t, MilestoneBook.Of("kusi").passive, pending); }      // Every Knot a Message
                if (M(t, "tavi", 2)) { GainEnergy(t, 30f); Pop(t, MilestoneBook.Of("tavi").passive, pending); }       // First to the Gate
                if (M(t, "breno", 2)) { GainEnergy(t, 20f); Pop(t, MilestoneBook.Of("breno").passive, pending); }   // Born in the Mask
                if (M(t, "ari", 2)) { foreach (var a in heroes) if (!a.dead) GainEnergy(a, 15f); Pop(t, MilestoneBook.Of("ari").passive, pending); }   // Ari, Captain's Rhythm: the crew starts with a burst of energy
                if (M(t, "xico", 2)) { t.counter = true; pending.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = "Counter stance" }); Pop(t, MilestoneBook.Of("xico").passive, pending); }   // Xico, Never Kneel: he starts the battle in his counter stance
                if (M(t, "nilo", 2)) { AddBuff(t, StatKind.SPD, 0.15f, pending, 2); Pop(t, MilestoneBook.Of("nilo").passive, pending); }   // Fresh Coat: up the wall first
                if (M(t, "ishan", 2)) { foreach (var a in heroes) if (!a.dead) a.spd += 5f; Pop(t, MilestoneBook.Of("ishan").passive, pending); }   // Never Lost
                if (M(t, "garrick", 2))
                {
                    // Builds the Walls: the front row starts with a shield worth 10% of their max HP
                    foreach (var a in heroes) if (!a.dead && !a.backRow) AddShield(t, a, a.maxHp * 0.1f, pending, null);
                    Pop(t, MilestoneBook.Of("garrick").passive, pending);
                }
            }
            // young Ollin's Spare Blanket: the ally with the least HP starts with a small shield (10% of his max HP)
            foreach (var t in heroes)
            {
                if (t.dead || !M(t, "ollin", 1)) continue;
                BattleUnit low = null;
                foreach (var a in heroes) if (!a.dead && (low == null || a.hp < low.hp)) low = a;
                if (low != null) { AddShield(t, low, low.maxHp * 0.1f, pending, null); Pop(t, MilestoneBook.Of("ollin").passive, pending); }
                break;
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
                Pop(t, MilestoneBook.Of("tezca").passive, pending);
                foreach (var a in heroes) if (!a.dead && a.backRow == t.backRow) AddBuff(a, StatKind.SPD, 0.1f, pending, 2);
                break;
            }
        }

        void MsLeapFirst(List<BattleUnit> heroes)
        {
            foreach (var t in heroes)
            {
                if (t.dead || !M(t, "tezca", 2)) continue;
                queue.Remove(t); queue.Insert(0, t);
                break;
            }
        }

        // ---------- a hero's turn ----------

        /// <summary>Start of a hero's action: events waiting from battle start, healing over time, per-turn passives.</summary>
        void MsTurnStart(BattleUnit u, List<BattleEvent> ev)
        {
            ev.AddRange(pending); pending.Clear();
            if (u.shade) u.shade = false;   // Vesper's Shade Step lasts until his next turn
            if (u.possum) { u.possum = false; u.hp = Mathf.Max(u.hp, u.maxHp * 0.2f); Pop(u, "Hiss!", ev); }   // Lanu gets back up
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
            if (M(u, "renzo", 1)) renzoFocus = MostHurt(u);
            if (M(u, "kusi", 1)) kusiFocus = MostHurt(u);   // Kusi's Mending Knot: the ally it mends most, chosen before anyone is healed   // Renzo's Second Helping: the most hurt ally, chosen before anyone is healed
            if (u.Kit)
            {
                var heroes = Side(u);
                // Linden, The Flowers Talk Back: allies in his row heal 3% max HP each turn (was 4% as a 4-star)
                var ln = heroes.Find(h => !h.dead && h.backRow == u.backRow && M(h, "rowan", 2));
                if (ln != null) Heal(ln, u, u.maxHp * 0.03f, ev, null);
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
                if (u.shield <= 0) u.buffs.RemoveAll(b => b.stat == StatKind.DEF && b.turns >= 900);
            }
            PxTurnStart(u, ev);
        }

        /// <summary>After a hero's Skill: the Skill milestones.</summary>
        void MsAfterSkill(BattleUnit u, BattleUnit target, List<BattleEvent> ev)
        {
            var heroes = Side(u);
            // Kusi, Every Knot a Message: Mending Knot sends the ally it mends most off at a run (+10% SPD for 2 turns)
            if (M(u, "kusi", 1) && kusiFocus != null && !kusiFocus.dead) AddBuff(kusiFocus, StatKind.SPD, 0.1f, ev, 2);
            // Renzo, Nobody Leaves Hungry: after Second Helping, every ally +10% DEF for 2 turns
            if (M(u, "renzo", 2)) foreach (var a in heroes) if (!a.dead) AddBuff(a, StatKind.DEF, 0.1f, ev, 2);
            // Tzayul, The Herald's Voice: Hear Ye! gives the ally with the least energy 10 more
            if (M(u, "tzayul", 1)) { BattleUnit low = null; foreach (var a in heroes) if (!a.dead && (low == null || a.energy < low.energy)) low = a; if (low != null) GainEnergy(low, 10f); }
            // Lanu, Playing Possum: Thorn-Rot also spreads to one more enemy (it poisons its target by itself since 30 Dec)
            if (M(u, "lanu", 1)) { var near = Foes(u).FindAll(f => !hitLog.Contains(f)); if (near.Count > 0) Poison(u, near.Find(f => f.poisonTurns <= 0) ?? near[0], ev); }   // the rot spreads anyway
            // Breno, Born in the Mask: the bolas wrap the legs of each enemy Tangle Toss hits (-15% SPD for 2 turns)
            if (M(u, "breno", 1)) foreach (var f in hitLog) if (!f.dead && f.isHero != u.isHero) AddBuff(f, StatKind.SPD, -0.15f, ev, 2);
            // Ari, Captain's Rhythm: Riverdrum Cadence also heals each ally 5% of his max HP
            if (M(u, "ari", 1)) foreach (var a in heroes) if (!a.dead) Heal(u, a, a.maxHp * 0.05f, ev, null);
            // Xico, Never Kneel: Obsidian Answer also cuts its target's DEF by 10% for 2 turns
            if (M(u, "xico", 1) && target != null && !target.dead && target.isHero != u.isHero) AddBuff(target, StatKind.DEF, -0.1f, ev, 2);
            // Nilo, Fresh Coat: Wet Paint in the eyes cuts the ATK of each enemy it hit by 10% for 2 turns
            if (M(u, "nilo", 1)) foreach (var f in hitLog) if (!f.dead && f.isHero != u.isHero) AddBuff(f, StatKind.ATK, -0.1f, ev, 2);
            // Tavi, First to the Gate: Sound the Alarm gets the whole party moving
            if (M(u, "tavi", 1)) foreach (var a in heroes) if (!a.dead) AddBuff(a, StatKind.SPD, 0.1f, ev, 2);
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
            var hit0 = target != null && !target.dead && target.isHero != u.isHero ? target : hitLog.Count > 0 ? hitLog[0] : null;
            if (M(u, "rowan", 1)) foreach (var a in Allies(u)) if (a.backRow) GainEnergy(a, 6f);   // 3-star level (23 Dec; was 10)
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
            if (M(u, "ishan", 1)) { var nx = queue.Find(x => x.isHero == u.isHero && !x.dead && x != u); if (nx != null) GainEnergy(nx, 20f); }
            if (M(u, "griff", 1) && hit0 != null)
            {
                // Chain Rush bounces to a second enemy for a third of the damage (3-star level, 23 Dec; was half)
                BattleUnit other = null;
                foreach (var f in Foes(u)) if (f != hit0 && (other == null || f.hp < other.hp)) other = f;
                if (other != null) { ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = other, text = "Chain" }); Hit(u, other, cfg.SkillPower(u.hero.skill) * u.skillMul / 3f, ev, u.hero.skill.effect); }
            }
            if (M(u, "lumen", 1)) foreach (var a in Allies(u)) AddBuff(a, StatKind.DEF, 0.1f, ev, cfg.rallyTurns);
            if (M(u, "garrick", 1)) AddBuff(u, StatKind.DEF, 0.2f, ev, 99);
            // batch 3
            if (M(u, "pip", 1)) { foreach (var a in Allies(u)) GainEnergy(a, 5f); AddShield(u, u, u.maxHp * 0.1f, ev, u.hero.skill.effect); }
            if (M(u, "bram", 1) && hit0 != null && !hit0.dead) PushBack(hit0);
            if (M(u, "reyn", 1) && hit0 != null && !hit0.dead) AddBuff(hit0, StatKind.DEF, -0.15f, ev);
            if (M(u, "finn", 1) && hit0 != null && !hit0.dead && hit0.poisonTurns <= 0) { Poison(u, hit0, ev); hit0.poisonTurns = 2; }
            if (M(u, "jasper", 1)) foreach (var a in Allies(u)) GainEnergy(a, 10f);
            if (M(u, "jasper", 2)) u.cooldown = Mathf.Max(1, u.cooldown - 1);   // Special Delivery
            if (M(u, "ozric", 1) && hit0 != null && !hit0.dead) { Poison(u, hit0, ev); hit0.poisonTurns = 2; }
            if (M(u, "ozric", 2)) Linger(u);
            if (M(u, "corin", 2)) Tally(u);
            if (M(u, "kesh", 1) && hit0 != null && !hit0.dead) AddBuff(hit0, StatKind.SPD, -0.15f, ev);   // 4-star level (23 Dec; was 10%)   // lasts while the shield holds (removed when it breaks)
            if (M(u, "tezca_prince", 1))
            {
                // Sunrise Pounce: the next ally to act gets +10% SPD for 2 turns
                var next = queue.Find(x => x.isHero == u.isHero && !x.dead && x != u);
                if (next != null) AddBuff(next, StatKind.SPD, 0.1f, ev, 2);
            }
            PxAfterSkill(u, target, ev);
        }

        /// <summary>After a hero's Ultimate: the Ultimate milestones that add to it.</summary>
        void MsAfterUltimate(BattleUnit u, List<BattleEvent> ev)
        {
            var heroes = Side(u);
            if (M(u, "tezca", 3)) foreach (var a in Allies(u)) AddShield(u, a, u.maxHp * 0.1f, ev, u.hero.ultimate.effect);
            if (M(u, "lanu", 3)) foreach (var f in hitLog) if (!f.dead && f.isHero != u.isHero) Poison(u, f, ev);   // Nightbloom Burst: the spores take root
            if (M(u, "pizo", 3)) AddBuff(u, StatKind.SPD, 0.2f, ev, 2);   // Turn Every Stone: off to the next one
            if (M(u, "breno", 3) && hitLog.Exists(f => f.dead && f.isHero != u.isHero)) { GainEnergy(u, 25f); Pop(u, "+25 energy", ev); }   // Heads or Tails: a win pays out
            if (M(u, "nilo", 3)) foreach (var a in heroes) if (!a.dead) AddBuff(a, StatKind.ATK, 0.1f, ev, 2);   // The Noon Mural: everyone looks up
            if (M(u, "renzo", 3)) foreach (var a in heroes) if (!a.dead) GainEnergy(a, 10f);
            if (M(u, "brannoc", 3)) CleanseWard(u, true, false, ev);   // Suamo, The Lake's Offering: the lake washes the team clean
            if (M(u, "kusi", 3)) foreach (var a in heroes) if (!a.dead) AddBuff(a, StatKind.SPD, 0.1f, ev, 2);   // The Thousand-Knot Road: the whole party runs it   // Harvest Table: everyone eats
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
            if (M(u, "lin", 2)) { Count("linCrit", u, 2, true); Count("linCritAt", u, stamp, true); Pop(u, MilestoneBook.Of("lin").passive, ev); }   // Lin, One Vow: +15% crit rate for his next 2 turns
            var first = hitLog.Count > 0 ? hitLog[0] : null;
            if (M(u, "kael", 3) && first != null && !first.dead) while (first.burnStacks < 3) { int b0 = first.burnStacks; Burn(u, first, ev); if (first.burnStacks == b0) break; }
            if (M(u, "rowan", 3) || M(u, "corin", 3)) LiftSeals(u, ev);   // Linden's Bloom, Corin's Kindled Mercy
            if (M(u, "marrek", 3))
                foreach (var f in Foes(u)) { if (queue.Remove(f)) queue.Add(f); else f.delayNext = true; }   // every enemy's turn pushed back
            if (M(u, "lucien", 3) && first != null && !first.dead) { if (queue.Remove(first)) queue.Add(first); else first.delayNext = true; }
            if (M(u, "noct", 3)) foreach (var f in hitLog) if (!f.dead && f.paralyzed <= 0) Seal(u, f, 1, ev);
            if (M(u, "ishan", 3)) foreach (var a in Allies(u)) AddBuff(a, StatKind.SPD, 0.1f, ev, 2);
            if (M(u, "thane", 3)) foreach (var a in Allies(u)) { a.hotShare = 0.1f; a.hotTurns = 2; a.hotSource = u; }
            if (M(u, "lumen", 3)) foreach (var a in Allies(u)) if (a != u) GainEnergy(a, 10f);
            foreach (var l in heroes) if (l != u && !l.dead && M(l, "lumen", 2)) { GainEnergy(l, 15f); Pop(l, MilestoneBook.Of("lumen").passive, ev); }
            if (M(u, "hector", 3)) u.taunt += 1;                                   // Shield-bearer's Oath: 1 turn longer
            if (M(u, "ollin", 3))
                foreach (var a in Allies(u))
                {
                    // young Ollin's Room for One More: Everyone Inside! lifts one stat cut from each ally
                    StatusEffect worst = null;
                    foreach (var b in a.buffs) if (b.value < 0 && (worst == null || b.value < worst.value)) worst = b;
                    if (worst != null) { a.buffs.Remove(worst); ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = a, text = "Cleansed" }); }
                }
            if (M(u, "reyn", 3)) foreach (var f in Foes(u)) AddBuff(f, StatKind.ATK, -0.15f, ev, 2);
            if (M(u, "jasper", 3)) foreach (var a in Allies(u)) { Count("guard", a, 1, true); Count("guardAt", a, stamp, true); }   // the party takes 15% less damage for 1 turn
            if (M(u, "ozric", 3)) { foreach (var f in Foes(u)) AddBuff(f, StatKind.DEF, -0.2f, ev, 2); }
            if (M(u, "ozric", 2)) Linger(u);
            if (M(u, "corin", 2)) Tally(u);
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
        int MsExtraHits(BattleUnit u) { int n = M(u, "durgan", 3) ? 2 : M(u, "caelum", 3) || M(u, "finn", 3) || M(u, "xico", 3) ? 1 : 0; PxExtraHits(u, ref n); return n; }
        // Cuica, Every Eye on Me: Fire-kissed Burns 40% of the time instead of 25% (r1) and lasts 1 turn longer (r2)
        float MsFireKissChance(BattleUnit u, float chance) { return M(u, "cuica", 1) ? Mathf.Max(chance, 0.4f) : chance; }
        int MsFireKissTurns(BattleUnit u) { return M(u, "cuica", 2) ? 1 : 0; }
        // Cuica, Every Eye on Me: each Burn from a Fire-kissed attack gives him 5 energy (r3)
        void MsFireKissBurn(BattleUnit u, List<BattleEvent> ev) { if (u != null && !u.dead && M(u, "cuica", 3)) GainEnergy(u, 5f); }

        // Lin Yunshan (owner-approved 26 Dec): Canopy Strike +30% on an enemy above 70% HP (r1); +15% crit rate for 2 turns
        // after Thousand-Leaf Storm (r2, the passive); the Storm hits every enemy once more (r3)
        float MsPounceBonus(BattleUnit u, BattleUnit t) { return M(u, "lin", 1) && t != null && !t.dead && t.HpRatio > 0.7f ? 1.3f : 1f; }
        float MsCritBonus(BattleUnit a) { return M(a, "lin", 2) && Get("linCrit", a) > 0 ? 0.15f : 0f; }
        /// <summary>How many times a Storm ultimate hits each enemy: once, or UltimateData.hits (Lin 3), plus Lin's milestone 3.</summary>
        int StormHits(BattleUnit u, UltimateData ul) { int n = Mathf.Max(1, ul != null ? ul.hits : 0); if (M(u, "lin", 3)) n++; return n; }

        int MsAnthemTurns(BattleUnit u) { return M(u, "tezca", 3) || M(u, "lumen", 3) || M(u, "tzayul", 3) || M(u, "ari", 3) ? 1 : 0; }   // Pip's is a heavy blow now (23 Dec)
        float MsAnthemHeal(BattleUnit u) { return cfg.anthemHeal * (M(u, "toma", 3) ? 2f : 1f); }    // Festival of Lights heals twice as much
        bool MsSameTarget(BattleUnit u) { return M(u, "bram", 3); }                   // Death Roll Fists
        float MsPoisonPower(BattleUnit src) { return M(src, "kesh", 3) && ultCaster == src ? 1.4f : 1f; }   // Sandsea Blight

        /// <summary>Healing multipliers: Corin's Hearthglow on the hurt, Corin's tally.</summary>
        float MsHealMul(BattleUnit src, BattleUnit t)
        {
            if (src == null) return 1f;
            float m = 1f;
            if (M(src, "renzo", 1) && skillCaster == src && t == renzoFocus) m *= 1.15f;   // Nobody Leaves Hungry: the most hurt ally
            if (M(src, "corin", 1) && skillCaster == src && t.HpRatio < 0.5f) m *= 1.15f;   // 4-star level (23 Dec; was 10%)
            if (M(src, "corin", 2)) m *= 1f + 0.03f * Get("tally", src);
            return m;
        }

        /// <summary>A critical hit: Xook's All Teeth.</summary>
        void MsCrit(BattleUnit a, List<BattleEvent> ev) { if (M(a, "finn", 2)) GainEnergy(a, 5f); }

        /// <summary>Who is using a Skill right now (Corin's Hearthglow, Toma's Lantern Glow).</summary>
        BattleUnit skillCaster;

        // small per-battle counters: Bram's defeats, Corin's tally, the party guard from Jasper's ultimate
        readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        int Get(string tag, BattleUnit u) { int n; return counts.TryGetValue(tag + "#" + (u.isHero ? "h" : "e") + (u.isHero ? heroes : enemies).IndexOf(u), out n) ? n : 0; }
        void Count(string tag, BattleUnit u, int n, bool set = false) { string k = tag + "#" + (u.isHero ? "h" : "e") + (u.isHero ? heroes : enemies).IndexOf(u); counts[k] = set ? n : Get(tag, u) + n; }

        void Tally(BattleUnit u) { if (Get("tally", u) < 10) Count("tally", u, 1); }   // +3% healing per heal, up to 30% (4-star level, 23 Dec; was 2% / 20%)

        /// <summary>Acoatl's Gourd-Cup Hexes: the debuffs he just put on enemies last 1 turn longer.</summary>
        void Linger(BattleUnit u)
        {
            foreach (var f in hitLog)
            {
                if (f.dead) continue;
                foreach (var b in f.buffs) if (b.value < 0 && b.stamp == stamp) b.turns++;
                if (f.sealLeft > 0) f.sealLeft++;
                if (f.poisoner == u && f.poisonTurns > 0) f.poisonTurns++;
            }
        }

        /// <summary>A unit's next turn goes to the end of the round.</summary>
        void PushBack(BattleUnit f) { if (queue.Remove(f)) queue.Add(f); else f.delayNext = true; }

        void LiftSeals(BattleUnit u, List<BattleEvent> ev)
        {
            foreach (var a in Allies(u))
                if (a.sealLeft > 0 || a.ultSealed > 0) { a.sealLeft = 0; a.ultSealed = 0; ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = a, text = "Seal lifted" }); }
        }
        float MsStrikeBonus(BattleUnit u) { return M(u, "lucien", 3) ? 1f : 0f; }      // Charge of the Dawn Lance: +100% ATK
        bool MsCounterCrit(BattleUnit u) { return M(u, "kael", 1); }                   // Ember Draw's counter always crits

        /// <summary>Who is casting an Ultimate right now (Nsaku's Cackling Carnage).</summary>
        BattleUnit ultCaster;
        BattleUnit kusiFocus;    // the ally Kusi's Mending Knot speeds up (milestone 1)
        BattleUnit renzoFocus;   // the ally Renzo's Second Helping heals 15% more (milestone 1)
        /// <summary>Once-a-battle triggers: Lucien's first turn, Brannoc's Honey Bread.</summary>
        readonly HashSet<string> onceDone = new HashSet<string>();
        bool Once(BattleUnit u, string tag) { return onceDone.Add(tag + (u.isHero ? "#" : "#e") + Side(u).IndexOf(u)); }

        /// <summary>Thane's Roots Go Deep: no seals and no stat cuts.</summary>
        bool MsImmune(BattleUnit t, List<BattleEvent> ev)
        {
            if (!M(t, "thane", 2)) return false;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = MilestoneBook.Of("thane").passive });
            return true;
        }

        /// <summary>An enemy falls: Nsaku's Paid in Coin.</summary>
        void MsOnKill(BattleUnit a, BattleUnit t, List<BattleEvent> ev)
        {
            if (a != null && a.isHero == t.isHero) return;
            var mates = Side(t);
            if (mates.Exists(z => !z.dead && z != t && M(z, "tzayul", 2)) && onceDone.Add(t.isHero ? "tzayul_fall" : "tzayul_fall#e"))
            {
                // Tzayul, The Herald's Voice: the first time an ally falls, every other ally gains 15 energy
                var tz = mates.Find(z => !z.dead && z != t && M(z, "tzayul", 2));
                foreach (var o in mates) if (!o.dead && o != t) GainEnergy(o, 15f);
                Pop(tz, MilestoneBook.Of("tzayul").passive, ev);
            }
            // Pip's Just in Case: when an ally falls, +20% ATK and 20 energy
            foreach (var p in mates) if (!p.dead && p != t && M(p, "pip", 2)) { AddBuff(p, StatKind.ATK, 0.2f, ev, 99); GainEnergy(p, 20f); Pop(p, MilestoneBook.Of("pip").passive, ev); }
            if (a != null && !a.dead && M(a, "pizo", 1)) { GainEnergy(a, 15f); Pop(a, MilestoneBook.Of("pizo").passive, ev); }   // Nose First: a catch
            if (a != null && !a.dead && M(a, "bram", 2) && Get("undefeated", a) < 3) { Count("undefeated", a, 1); Pop(a, MilestoneBook.Of("bram").passive + " +" + (10 * Get("undefeated", a)) + "%", ev); }
            foreach (var g in Against(t)) if (!g.dead && M(g, "griff", 2)) { GainEnergy(g, 15f); Pop(g, MilestoneBook.Of("griff").passive, ev); }
        }
        float MsJudgeBelow(BattleUnit u, float baseBelow) { return M(u, "kemmet", 3) ? Mathf.Max(baseBelow, 0.65f) : baseBelow; }
        float MsSkillPower(BattleUnit u, SkillData s) { return M(u, "durgan", 1) && s.type == SkillType.Blast && u.HpRatio < 0.5f ? 1.3f : 1f; }
        bool MsGambitTwice(BattleUnit u) { return M(u, "hildergrant", 3); }
        int MsPoisonTurns(BattleUnit src) { return M(src, "vesper", 2) ? 1 : 0; }
        float MsOverhealCap(BattleUnit src) { return M(src, "aurelian", 2) ? 0.35f : cfg.healerOverhealCap; }

        /// <summary>Damage multiplier from milestones, for a hit from a on t (Hit and PreviewHit).</summary>
        float MsDamage(BattleUnit a, BattleUnit t)
        {
            float m = EnemyAura(a, t);
            if (t.markTurns > 0) m *= 1.15f;                                    // Hildergrant's mark: everyone hits harder
            if (M(a, "durgan", 2) && a.gritStacks > 0) m *= 1f + 0.05f * a.gritStacks;   // Worse the Odds
            if (t.shade) m *= 0.5f;                                            // Vesper's Shade Step
            if (M(a, "pizo", 2) && t.HpRatio > 0.5f) m *= 1.15f;              // Pizo, Nose First: first to the fresh catch
            if (M(a, "kael", 2) && (t.isBoss || Foes(a).Count == 1)) m *= 1.2f;  // One Cut
            if ((t.sealLeft > 0 || t.paralyzed > 0) && Against(t).Exists(k => !k.dead && M(k, "noct", 1))) m *= 1.15f;   // Noct's Dirge: sealed or paralyzed enemies
            if (M(a, "noct", 2) && t.HpRatio < 0.3f) m *= 1.25f;               // Requiem in Advance
            if (M(a, "griff", 3) && ultCaster == a && t.paralyzed > 0) m *= 1.15f;   // Cackling Carnage on the paralyzed
            if (t.Kit && t.HpRatio < 0.3f && Side(t).Exists(k => !k.dead && M(k, "toma", 2))) m *= 0.85f;   // Lights the Way Home
            if (t.Kit && t.backRow && Side(t).Exists(k => !k.dead && k.taunt > 0 && M(k, "hector", 1))) m *= 0.85f;   // Tlachi holds the gate
            if (M(a, "reyn", 2) && t.Slowed) m *= 1.2f;                         // Tracker
            if (M(a, "kesh", 2) && t.backRow) m *= 1.2f;                        // Never as Far Away
            if (t.Kit && Get("guard", t) > 0) m *= 0.85f;                    // Smoke and Mirrors
            if (a.Kit) m *= 1f + 0.1f * Get("undefeated", a);                // Bram's Undefeated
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
            if (M(t, "lanu", 2) && !t.possumUsed)
            {
                // Lanu, Playing Possum: he drops at 1 HP, and nobody picks on a corpse until his next turn
                t.possumUsed = true; t.possum = true; t.hp = 1f;
                Pop(t, MilestoneBook.Of("lanu").passive, ev);
                return true;
            }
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
            // Tavi's Dawnconch Blast: every enemy it hits is pushed back in the turn order
            if (a.isHero != t.isHero && !t.dead && ultCaster == a && M(a, "tavi", 3)) PushBack(t);
            if (t.isHero != a.isHero && !a.dead && t.thornsTurns > 0 && M(t, "bartholomew", 1))
            {
                int back = Mathf.Max(1, Mathf.RoundToInt(t.Stat(StatKind.ATK) * 0.3f * DefK / (DefK + a.Stat(StatKind.DEF))));
                a.hp = Mathf.Max(a.isHero ? 1f : 0f, a.hp - back);   // a shadow's thorns never finish a hero off, like his poison
                t.damageDealt += back;
                ev.Add(new BattleEvent { type = BattleEventType.Damage, source = t, target = a, amount = back, element = t.element });
                if (!Yields(a) && a.hp <= 0) { a.dead = true; a.shield = 0; ev.Add(new BattleEvent { type = BattleEventType.Death, target = a }); MsOnKill(t, a, ev); }
            }
            // young Ollin's Counted Twice: an ally dropping below 30% HP is the next one he shields
            if (t.Kit && !t.dead && hpBefore >= t.maxHp * 0.3f && t.hp < t.maxHp * 0.3f && Side(t).Exists(o => !o.dead && M(o, "ollin", 2))) ollinMarks[t.isHero ? 0 : 1] = t;
            if (t.isHero != a.isHero && M(t, "durgan", 2) && t.gritStacks < 6)
            {
                t.gritStacks++;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = MilestoneBook.Of("durgan").passive + " +" + (5 * t.gritStacks) + "%" });
            }
            if (!t.halfMarked && hpBefore >= t.maxHp * 0.5f && t.hp < t.maxHp * 0.5f)
            {
                t.halfMarked = true;
                foreach (var k in Against(t))
                    if (!k.dead && M(k, "kemmet", 2)) { GainEnergy(k, 15f); Pop(k, MilestoneBook.Of("kemmet").passive, ev); }
            }
            if (t.isHero != a.isHero && !a.dead && M(t, "hector", 2) && Once(t, "hector"))
            {
                // A Name and a Reason: the first enemy to hit him each battle is slowed for 2 turns
                AddBuff(a, StatKind.SPD, -cfg.slowAmount, ev, 2);
                PushBack(a);
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = a, text = "Slowed" });
                Pop(t, MilestoneBook.Of("hector").passive, ev);
            }
            if (t.shield <= 0 && M(t, "garrick", 1)) t.buffs.RemoveAll(b => b.stat == StatKind.DEF && b.turns >= 900);   // the shield broke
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
            if (u.Kit && Get("guard", u) > 0 && Get("guardAt", u) != stamp) Count("guard", u, -1);   // not on the turn it was given
            if (u.Kit && Get("linCrit", u) > 0 && Get("linCritAt", u) != stamp) Count("linCrit", u, -1);   // Lin's crit lasts 2 of his turns after the Storm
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
