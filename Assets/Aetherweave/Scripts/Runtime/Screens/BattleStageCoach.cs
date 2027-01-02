using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The battle lesson on the HD-2D stage (rebuilt with Kyle, 27 Dec; every line is his). It runs in the first fight (1-1),
    /// again in any fight from the Pause card's "Battle lesson", and as a practice fight without rewards from the Weaver's
    /// Codex. One step per hero turn: Attack, aim, Skill, Ultimate, Guard, Auto; and WEAK, the first time a weak hit lands.
    /// </summary>
    public partial class BattleStageScreen
    {
        enum Teach { Attack, Aim, Skill, Ultimate, Guard, Auto }

        /// <summary>Set by the Codex: the next stage opened without a real fight is the practice fight.</summary>
        public static bool PracticeNext;
        readonly bool practice;

        readonly List<Teach> toTeach = new List<Teach>();
        bool teaching;          // the lesson is running
        bool review;            // asked for from the Pause card: nothing is lent and nothing is held up
        Teach step; bool stepOn; // the step on screen, if any
        bool aimed;             // the aim step: he has tapped an enemy
        bool weakSeen, weakTold; BattleUnit weakUnit;
        int required = -1;      // the only command the step takes (-1 any, 99 none yet)

        /// <summary>Auto, except during the lesson, which needs your own hands.</summary>
        bool AutoNow { get { return Auto && !teaching; } }

        /// <summary>A command is refused only while its hint is really on screen, so a hint that can't show never locks a fight.</summary>
        bool Refused(ActionKind k)
        {
            return teaching && required >= 0 && (int)k != required && TutorialCoach.I != null && TutorialCoach.I.HintShowing;
        }

        void StartLesson(bool asReview)
        {
            teaching = true; review = asReview; stepOn = false; aimed = false; weakSeen = weakTold = false; weakUnit = null; required = -1;
            toTeach.Clear();
            toTeach.AddRange(new[] { Teach.Attack, Teach.Aim, Teach.Skill, Teach.Ultimate, Teach.Guard, Teach.Auto });
            if (TutorialCoach.I != null) TutorialCoach.I.BattleBegins();
            HoldLastFoe();
        }

        /// <summary>In the first fight and in practice the last beast stays up until the moves are taught.</summary>
        void HoldLastFoe()
        {
            if (eng != null) eng.lastFoeHolds = teaching && !review && (toTeach.Count > 1 || (toTeach.Count == 1 && toTeach[0] != Teach.Auto));
        }

        void EndLesson()
        {
            bool first = teaching && !review && Real && outcome.NeedsCoach;
            teaching = false; stepOn = false; required = -1; toTeach.Clear();
            HoldLastFoe();
            if (TutorialCoach.I != null) TutorialCoach.I.ClearHint();
            if (first) Tutorial.Finish("battle");
        }

        /// <summary>The hero's turn begins: the next step he can take now.</summary>
        void TeachTurn(BattleUnit u)
        {
            required = -1; stepOn = false; aimed = false;
            var coach = TutorialCoach.I;
            if (!teaching || coach == null) return;
            if (!review && Real && !Tutorial.Active) { EndLesson(); return; }   // he skipped the tutorial
            if (hud != null) coach.BattleTop = hud.TopInset;
            foreach (var t in toTeach)
            {
                if (t == Teach.Skill && !eng.CanUse(u, ActionKind.Skill)) continue;
                if (t == Teach.Ultimate)
                {
                    if (!review) u.energy = u.ultCost;   // Tezca lends his strength for the lesson
                    if (!eng.CanUse(u, ActionKind.Ultimate)) continue;
                }
                if (t == Teach.Auto && toTeach.Count > 1) continue;   // the last word
                step = t; stepOn = true; break;
            }
            if (!stepOn) { coach.ClearHint(); return; }
            switch (step)
            {
                case Teach.Attack: required = (int)ActionKind.Attack; coach.BattleHint("battle_attack", "Tap Attack. It hits the glowing enemy and builds your energy.", true); break;
                case Teach.Aim: required = 99; coach.BattleHint(AimSpot, "Tap an enemy to aim at him. Then tap Attack."); break;
                case Teach.Skill: required = (int)ActionKind.Skill; coach.BattleHint("battle_skill", "Now a Skill. It hits harder, then needs a few turns to recharge.", true); break;
                case Teach.Ultimate:
                    required = (int)ActionKind.Ultimate;
                    coach.BattleHint("battle_ult", (review ? "" : "I've lent " + u.hero.ShortName + " my strength. ") + "His energy is full! Tap Ultimate, his strongest move.", true); break;
                case Teach.Guard: required = (int)ActionKind.Defend; coach.BattleHint("battle_defend", "Here they come. Tap Guard. He takes half damage until his next turn, and gains energy.", true); break;
                default: coach.BattleHint("battle_auto", "Auto fights for you. Turn it on here whenever you like.", false); break;
            }
        }

        /// <summary>He tapped an enemy: in the aim step, Attack comes next.</summary>
        void TeachAimed()
        {
            if (!teaching || !stepOn || step != Teach.Aim || aimed) return;
            aimed = true; required = (int)ActionKind.Attack;
            if (TutorialCoach.I != null) TutorialCoach.I.BattleHint("battle_attack", "Tap an enemy to aim at him. Then tap Attack.", true);
        }

        /// <summary>The hero has his command: the step is done.</summary>
        void TeachDone()
        {
            required = -1;
            if (!teaching) return;
            if (TutorialCoach.I != null) TutorialCoach.I.ClearHint();
            if (stepOn) toTeach.Remove(step);
            stepOn = false;
            HoldLastFoe();
            if (toTeach.Count == 0) EndLesson();
        }

        /// <summary>Where the aim step points, in screen pixels: an enemy other than the lit one, if there is one.</summary>
        Rect? AimSpot()
        {
            Fig at = null;
            foreach (var f in figs) if (!f.u.isHero && !f.u.dead && legal.Contains(f.u) && (at == null || at.u == selected)) at = f;
            if (at == null || cam == null) return null;
            Vector3 mid = cam.WorldToScreenPoint(Chest(at)), up = cam.WorldToScreenPoint(Chest(at) + Vector3.up * (ChibiH * at.scale * 0.62f));
            if (mid.z <= 0f) return null;
            float r = Mathf.Abs(up.y - mid.y);
            return new Rect(mid.x - r, mid.y - r, r * 2f, r * 2f);
        }

        /// <summary>A hero's weak hit landed (called as WEAK pops up).</summary>
        void TeachWeak(BattleUnit by, BattleUnit on)
        {
            if (teaching && !weakTold && by != null && by.isHero) { weakSeen = true; weakUnit = on; }
        }

        /// <summary>After the turn that showed the first WEAK: the word comes up once more and Tezca explains it.</summary>
        IEnumerator TellWeak()
        {
            if (!teaching || !weakSeen || weakTold || TutorialCoach.I == null) yield break;
            if (!review && Real && !Tutorial.Active) { EndLesson(); yield break; }
            if (hud != null) TutorialCoach.I.BattleTop = hud.TopInset;
            weakTold = true;
            var f = FigOf(weakUnit);
            if (f != null && fx != null) fx.Number(Head(f) + Vector3.up * 0.8f, "WEAK", UI.GoldLight, true);
            TutorialCoach.I.BattleHint((string)null, "See WEAK? That hit does half again as much damage. Look for it.", false);
            float t = 0f;
            while (t < 5f && !ended && teaching)
            {
                if (!paused) t += Time.unscaledDeltaTime;
                if (t > 0.8f && !paused && Input.GetMouseButtonUp(0)) break;   // a tap moves on
                yield return null;
            }
            if (TutorialCoach.I != null) TutorialCoach.I.ClearHint();
        }

        /// <summary>Pause card: the lesson again, in this fight.</summary>
        void ReplayLesson()
        {
            if (finished || ended) return;
            StartLesson(true);
            if (hud != null) hud.SetAuto(AutoNow ? AutoMode : 0);
            if (acting != null && !committed) TeachTurn(acting);
        }
    }
}
