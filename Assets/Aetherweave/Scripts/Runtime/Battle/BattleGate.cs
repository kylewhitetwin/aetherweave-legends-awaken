using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The enemies of The Gate That Knocks, Lin's event (Kyle, 27 Dec 2026).
    /// - Mist Bat (Veil): the first single-target hit on it each round misses; attacks that hit several always find it.
    /// - Paper Soldier (Refold): folds itself back up once after it falls, unless it was burning or an Ember hero beat it.
    /// - Stone Lion (Pair): while another one stands, each takes half damage; the last one left takes more.
    /// - The Lord's Voice (Orders): forbids attacks, Skills or guarding until its next turn. A hero who does it anyway is hit
    ///   back, and the drum cracks: the Voice loses CrackShare of its health. An Ultimate ignores every order.
    /// - The Gatekeeper (Straight): strikes back at whoever hits him twice running. At AskAt of his health he can't be hurt
    ///   any more; once every hero standing has guarded since then, the swords are lowered and the fight is won.
    /// </summary>
    public partial class BattleEngine
    {
        public const float LionShare = 0.5f, LionAlone = 0.3f, FoldHp = 0.4f, CrackShare = 0.07f, AskAt = 1f / 3f;

        static bool Is(BattleUnit u, MonsterTrait t) { return u != null && !u.isHero && u.enemy != null && u.enemy.trait == t; }
        BattleUnit Standing(MonsterTrait t) { return enemies.Find(e => !e.dead && Is(e, t)); }

        /// <summary>Paper Soldiers that folded back up, in the whole fight.</summary>
        public int Refolded { get; private set; }
        /// <summary>Orders of the Lord's Voice that a hero disobeyed.</summary>
        public int Disobeyed { get; private set; }

        // ---------- hits ----------

        /// <summary>A hit that finds only mist.</summary>
        bool Misses(BattleUnit a, BattleUnit t, List<BattleEvent> ev)
        {
            if (!a.isHero || !Is(t, MonsterTrait.Veil) || t.sealLeft > 0 || t.paralyzed > 0 || t.veilRound == round) return false;
            t.veilRound = round;   // one a round: after it, or after a wide attack, everybody can see it
            if (spreading) return false;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = "Missed" });
            return true;
        }

        float GateDamage(BattleUnit a, BattleUnit t)
        {
            if (!a.isHero || !Is(t, MonsterTrait.Pair) || t.sealLeft > 0) return 1f;
            if (enemies.Exists(e => e != t && !e.dead && Is(e, MonsterTrait.Pair))) return 1f - LionShare;
            return enemies.Exists(e => e != t && Is(e, MonsterTrait.Pair)) ? 1f + LionAlone : 1f;
        }

        /// <summary>A Paper Soldier about to fall: true when it folds back up instead.</summary>
        bool Folds(BattleUnit a, BattleUnit t, List<BattleEvent> ev)
        {
            if (!Is(t, MonsterTrait.Refold) || t.folded || t.sealLeft > 0 || t.Burning || (a != null && a.element == Element.Ember)) return false;
            t.folded = true; Refolded++;
            t.hp = Mathf.Max(1f, Mathf.Round(t.maxHp * FoldHp));
            t.poisonTurns = 0; t.paralyzed = 0; t.buffs.RemoveAll(b => b.value < 0f);
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = "Folds back up" });
            return true;
        }

        /// <summary>The Gatekeeper has come to the point where he can't be hurt: his health stops there.</summary>
        bool Holds(BattleUnit t, List<BattleEvent> ev)
        {
            if (!Is(t, MonsterTrait.Straight) || stage == null || stage.winAt > 0f || t.hp > t.maxHp * AskAt) return false;   // the duels end sooner (winAt)
            t.hp = Mathf.Max(1f, Mathf.Round(t.maxHp * AskAt));
            if (!t.holding)
            {
                t.holding = true;
                foreach (var h in heroes) h.asked = false;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = "I have my orders" });
            }
            return true;
        }

        /// <summary>The Gatekeeper can't be hurt any more: everyone guards, and asks.</summary>
        public bool AskNow { get { return enemies.Exists(e => !e.dead && e.holding); } }

        void GateAfterHit(BattleUnit a, BattleUnit t, List<BattleEvent> ev)
        {
            if (t.dead || !a.isHero || !Is(t, MonsterTrait.Straight) || t.sealLeft > 0 || t.paralyzed > 0 || t.riposteStamp == stamp) return;
            t.riposteStamp = stamp;   // one answer a move, however many hits it has
            bool twice = t.lastHitter == a; t.lastHitter = a;
            if (!twice || a.dead) return;
            t.lastHitter = null;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = "Strikes back" });
            ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = t });
            Hit(t, a, t.enemy.traitPower * t.atkMul, ev, t.enemy.effect);
        }

        /// <summary>Notes the round each enemy fell in (the lions' goal).</summary>
        void NoteFallen() { foreach (var e in enemies) if (e.dead && e.fellRound == 0) e.fellRound = Mathf.Max(1, round); }

        /// <summary>Every Stone Lion of this wave fell in the same round.</summary>
        public bool LionsTogether
        {
            get
            {
                var l = enemies.FindAll(e => Is(e, MonsterTrait.Pair));
                return l.Count > 1 && l.TrueForAll(e => e.dead && e.fellRound == l[0].fellRound);
            }
        }

        // ---------- orders ----------

        static readonly ActionKind[] OrderKinds = { ActionKind.Skill, ActionKind.Attack, ActionKind.Defend };

        /// <summary>What the Lord's Voice forbids right now, or null.</summary>
        public ActionKind? Order
        {
            get { var v = Standing(MonsterTrait.Orders); return v != null && v.orders > 0 && v.sealLeft <= 0 ? OrderKinds[(v.orders - 1) % OrderKinds.Length] : (ActionKind?)null; }
        }

        public static string OrderText(ActionKind k) { return k == ActionKind.Attack ? "No attacks!" : k == ActionKind.Skill ? "No Skills!" : "No guarding!"; }

        void GiveOrder(BattleUnit v, List<BattleEvent> ev)
        {
            v.orders++;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = v, target = v, text = OrderText(OrderKinds[(v.orders - 1) % OrderKinds.Length]) });
        }

        /// <summary>The Lord's Voice speaks as its wave begins, so there is an order from the first turn on.</summary>
        void GateWave() { foreach (var e in enemies) if (Is(e, MonsterTrait.Orders)) GiveOrder(e, pending); }

        void GateTurn(BattleUnit u, List<BattleEvent> ev) { if (Is(u, MonsterTrait.Orders) && u.sealLeft <= 0) GiveOrder(u, ev); }   // the order, and then its ordinary turn

        /// <summary>After a hero's move: disobeying the Voice, and asking the Gatekeeper.</summary>
        void GateAfterHero(BattleUnit u, ActionKind kind, ActionKind? forbidden, List<BattleEvent> ev)
        {
            var v = Standing(MonsterTrait.Orders);
            if (v != null && forbidden == kind && !u.dead && !Yielded)
            {
                Disobeyed++;
                spreading = false;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = v, target = u, text = "Disobeyed!" });
                Hit(v, u, v.enemy.traitPower * v.atkMul, ev, v.enemy.effect);
                int crack = Mathf.Max(1, Mathf.RoundToInt(v.maxHp * CrackShare));
                v.hp = Mathf.Max(1f, v.hp - crack);   // it never falls to the crack itself
                u.damageDealt += crack;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = v, text = "The drum cracks" });
                ev.Add(new BattleEvent { type = BattleEventType.Damage, source = u, target = v, amount = crack, element = u.element });
            }
            if (!AskNow) return;
            u.asked = kind == ActionKind.Defend;
            foreach (var h in heroes) if (!h.dead && !h.asked) return;
            var g = Standing(MonsterTrait.Straight);
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = g, text = "What is it for?" });
            Yielded = true;
        }
    }
}
