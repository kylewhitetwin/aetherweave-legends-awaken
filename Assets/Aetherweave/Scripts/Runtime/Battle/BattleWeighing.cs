using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The enemies of The Night of the Weighing (Kyle, 27 Dec 2026).
    /// - Heart Scarab (StealHeart): its hit steals a hero's heart, and he is healed half as much until it is beaten.
    /// - Scarab Swarm (Scatter): shrugs off an attack on one target; attacks that hit everybody tear it apart.
    /// - Obsidian Owl (Gale): in turns of three: a wind that strips shields and boosts, a strike, then it has to land and
    ///   takes much more damage until it is up again.
    /// - The Hungry One (Swallow): every third turn it swallows a hero. He is out of the fight, unhurt, until it has lost
    ///   SpitShare of its health or his turn has passed.
    /// - The Unweighed (Hoard): stronger for every scarab of his that still carries a heart. At 2/3 and 1/3 health the fallen
    ///   ones get up again.
    /// </summary>
    public partial class BattleEngine
    {
        public const float HeartlessHealing = 0.5f, LandedDamage = 0.6f, SpitShare = 0.12f;

        // ---------- hearts ----------

        /// <summary>A living scarab holds this hero's heart.</summary>
        public static bool Heartless(BattleUnit h) { return h != null && h.heartTaken != null && !h.heartTaken.dead; }

        int freedBefore;
        /// <summary>Hearts freed so far: scarabs beaten while they carried one.</summary>
        public int Freed { get { return freedBefore + FreedHere(); } }
        int FreedHere()
        {
            int n = 0;
            foreach (var e in enemies) if (e.dead && e.hasHeart && e.enemy != null && e.enemy.trait == MonsterTrait.StealHeart) n++;
            return n;
        }

        void StealHeart(BattleUnit u, BattleUnit t, List<BattleEvent> ev)
        {
            if (u.hasHeart || Heartless(t)) return;
            u.hasHeart = true; u.heartOf = t; t.heartTaken = u;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = t, text = "Heart stolen!" });
        }

        /// <summary>Hearts the Unweighed is holding: his living scarabs that carry one.</summary>
        public int HeartsHeld()
        {
            int n = 0;
            foreach (var e in enemies) if (!e.dead && e.hasHeart && e.enemy != null && e.enemy.trait == MonsterTrait.StealHeart) n++;
            return n;
        }

        // ---------- damage ----------

        bool spreading;   // the hero move being resolved hits more than one enemy

        /// <summary>What these enemies' rules do to a hit's damage.</summary>
        float WeighingDamage(BattleUnit a, BattleUnit t)
        {
            if (!a.isHero && a.enemy != null && a.enemy.trait == MonsterTrait.Hoard && a.sealLeft <= 0) return 1f + HeartsHeld() * a.enemy.traitPower;
            if (!a.isHero || t.enemy == null || t.sealLeft > 0) return 1f;
            if (t.enemy.trait == MonsterTrait.Scatter) return spreading ? 1f + t.enemy.traitPower : 1f - t.enemy.traitPower;
            if (t.landed) return 1f + LandedDamage;
            return 1f;
        }

        void WeighingAfterHit(BattleUnit t, List<BattleEvent> ev)
        {
            if (t.isHero || t.enemy == null) return;
            if (t.dead && t.heartOf != null && !t.heartOf.dead) { ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t.heartOf, target = t.heartOf, text = "Heart back" }); t.heartOf = null; }
            if (t.swallowing != null && (t.dead || t.swallowHp - t.hp >= t.maxHp * SpitShare)) Spit(t, ev);
        }

        // ---------- turns ----------

        bool WeighingTurn(BattleUnit u, List<BattleUnit> hs, List<BattleEvent> ev)
        {
            var e = u.enemy;
            switch (e.trait)
            {
                case MonsterTrait.Hoard:
                    if (u.whistles >= 2 || u.HpRatio > (u.whistles == 0 ? 2f / 3f : 1f / 3f)) return false;
                    u.whistles++;
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Come back" });
                    foreach (var x in enemies)
                    {
                        if (!x.dead || x.enemy == null || x.enemy.trait != MonsterTrait.StealHeart) continue;
                        if (x.hasHeart) freedBefore++;   // that heart was freed once already
                        GetUp(u, x, ev);
                        x.hasHeart = true; x.heartOf = null;
                    }
                    return true;

                case MonsterTrait.Gale:
                {
                    u.landed = false;
                    int beat = (u.turns - 1) % 3;
                    if (beat == 1) return false;   // an ordinary strike
                    if (beat == 2)
                    {
                        u.landed = true;
                        ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Lands to rest" });
                        return true;
                    }
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Wind of Knives" });
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    foreach (var h in hs)
                    {
                        if (Away(h) && hs.Exists(x => !Away(x))) continue;
                        bool had = h.shield > 0f || h.buffs.Exists(b => b.value > 0f);
                        h.shield = 0f; h.buffs.RemoveAll(b => b.value > 0f);
                        if (had) ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = h, text = "Stripped" });
                        Hit(u, h, e.traitPower, ev, e.effect);
                    }
                    return true;
                }

                case MonsterTrait.Swallow:
                {
                    if (u.swallowing != null || u.turns % 3 != 2) return false;
                    var can = hs.FindAll(h => !Away(h));
                    if (can.Count < 2) return false;   // never the last one standing
                    var t = PickTarget(can);
                    if (t == null || Away(t)) return false;
                    u.swallowing = t; u.swallowHp = u.hp; t.swallowed = true;
                    ev.Add(new BattleEvent { type = BattleEventType.Lunge, source = u });
                    ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = t, text = "Gulp!" });
                    return true;
                }
            }
            return false;
        }

        /// <summary>Left alone by every enemy: playing dead (Lanu), or inside the Hungry One.</summary>
        public static bool Away(BattleUnit h) { return h.possum || h.swallowed; }

        void Spit(BattleUnit beast, List<BattleEvent> ev)
        {
            var t = beast.swallowing;
            beast.swallowing = null;
            if (t == null || !t.swallowed) return;
            t.swallowed = false;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = beast, target = t, text = "Spat out!" });
        }

        /// <summary>The turn of a swallowed hero: he spends it getting out.</summary>
        bool Swallowed(BattleUnit u, List<BattleEvent> ev)
        {
            if (!u.swallowed) return false;
            var beast = enemies.Find(x => x.swallowing == u);
            if (beast != null) Spit(beast, ev); else u.swallowed = false;
            return true;
        }

        /// <summary>A fallen enemy gets up again at half health, with nothing left on him.</summary>
        void GetUp(BattleUnit by, BattleUnit x, List<BattleEvent> ev)
        {
            x.dead = false; x.backRow = x.enemy.backRow; x.cameAt = round;
            x.hp = Mathf.Max(1f, Mathf.Round(x.maxHp * CalledHp));
            x.poisonTurns = x.burnTurns = x.burnStacks = x.paralyzed = x.sealLeft = x.markTurns = 0; x.buffs.Clear();
            ev.Add(new BattleEvent { type = BattleEventType.Revive, source = by, target = x, amount = Mathf.RoundToInt(x.hp) });
        }
    }
}
