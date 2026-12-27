using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The Dawnfeather Festival's enemies (Kyle, 27 Dec 2026), and what an event's goals count.
    /// - Plume Snatcher (Snatch): its first hit steals a feather and some energy, and it hides in the back row. After
    ///   SnatchRounds rounds it runs. One that runs leaves the fight without being beaten; the fight can still be won.
    /// - Plume King (Plumage): his feathers soften hits; every hit knocks one off. At 2/3 and 1/3 health he whistles: the fallen
    ///   Snatchers of his wave get up again and he sticks two feathers back on.
    /// - Ehe, grown (Sneeze): his hits can stun a hero for one turn.
    /// The Plumed Storm needs no rule of her own: Twin Strike, and a boss special with her own name (thunder on everybody).
    /// </summary>
    public partial class BattleEngine
    {
        public const int SnatchRounds = 4, PlumeCount = 5, PlumesBack = 2;
        const float CalledHp = 0.5f;

        // ---------- what the goals count ----------

        /// <summary>Skills the team has used, and the most Ultimates it has used in one round.</summary>
        public int SkillsUsed { get; private set; }
        public int BestUltRound { get; private set; }
        /// <summary>Snatchers that got away.</summary>
        public int Escaped { get; private set; }
        int caughtBefore, ultRound = -1, ultsNow;

        /// <summary>Snatchers beaten so far, every wave counted (one that was whistled up again counts each time).</summary>
        public int Caught { get { return caughtBefore + CaughtHere(); } }

        int CaughtHere()
        {
            int n = 0;
            foreach (var e in enemies) if (e.dead && !e.fled && e.enemy != null && e.enemy.trait == MonsterTrait.Snatch) n++;
            return n;
        }

        void Tally(ActionKind k)
        {
            if (k == ActionKind.Skill) { SkillsUsed++; return; }
            if (ultRound != round) { ultRound = round; ultsNow = 0; }
            BestUltRound = Mathf.Max(BestUltRound, ++ultsNow);
        }

        // ---------- the Snatcher ----------

        void Snatch(BattleUnit u, BattleUnit t, List<BattleEvent> ev)
        {
            if (u.hasFeather) return;
            u.hasFeather = true;
            t.energy = Mathf.Max(0f, t.energy - u.enemy.traitPower * 100f);
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = t, text = "Snatched!" });
            if (!u.backRow && enemies.Exists(x => x != u && !x.dead && !x.backRow))
            {
                u.backRow = true;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Hides" });
            }
        }

        /// <summary>A festival enemy's own turn: running away, or whistling. True when it used the turn.</summary>
        bool FestivalTurn(BattleUnit u, List<BattleEvent> ev)
        {
            if (u.enemy.trait == MonsterTrait.Snatch && round - u.cameAt > SnatchRounds)
            {
                u.dead = u.fled = true; u.shield = 0;
                Escaped++;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Got away!" });
                ev.Add(new BattleEvent { type = BattleEventType.Death, target = u });
                return true;
            }
            if (u.enemy.trait == MonsterTrait.Plumage && u.whistles < 2 && u.HpRatio <= (u.whistles == 0 ? 2f / 3f : 1f / 3f))
            {
                u.whistles++;
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Whistle!" });
                foreach (var x in enemies)
                {
                    if (!x.dead || x.fled || x.enemy == null || x.enemy.trait != MonsterTrait.Snatch) continue;
                    caughtBefore++;   // it was caught once already
                    x.dead = false; x.hasFeather = false; x.cameAt = round; x.backRow = x.enemy.backRow;
                    x.hp = Mathf.Max(1f, Mathf.Round(x.maxHp * CalledHp));
                    x.poisonTurns = x.burnTurns = x.burnStacks = x.paralyzed = x.sealLeft = x.markTurns = 0; x.buffs.Clear();
                    ev.Add(new BattleEvent { type = BattleEventType.Revive, source = u, target = x, amount = Mathf.RoundToInt(x.hp) });
                }
                u.feathers = Mathf.Min(PlumeCount, u.feathers + PlumesBack);
                ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = u.feathers + " feathers" });
                return true;
            }
            return false;
        }

        // ---------- the Plume King's feathers ----------

        void LoseFeather(BattleUnit t, List<BattleEvent> ev)
        {
            t.feathers--;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = t, target = t, text = t.feathers > 0 ? t.feathers + (t.feathers == 1 ? " feather" : " feathers") : "Plucked!" });
        }

        // ---------- a stunned hero ----------

        /// <summary>Stuns a hero: he loses his next turn. Never twice without a turn between, and Ward or Resolve can stop it.</summary>
        void Stun(BattleUnit src, BattleUnit t, List<BattleEvent> ev)
        {
            if (t == null || t.dead || !t.isHero || t.paralyzed > 0 || t.stunRest) return;
            if (Resisted(src, t, ev) || Warded(src, t, ev)) return;
            t.paralyzed = 1;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = src, target = t, text = "Stunned" });
        }

        /// <summary>At the start of his turn: true when he loses it.</summary>
        bool Stunned(BattleUnit u, List<BattleEvent> ev)
        {
            if (!u.isHero) return false;
            if (u.paralyzed <= 0) { u.stunRest = false; return false; }
            u.paralyzed = 0; u.stunRest = true;
            ev.Add(new BattleEvent { type = BattleEventType.Trait, source = u, target = u, text = "Stunned!" });
            return true;
        }
    }
}
