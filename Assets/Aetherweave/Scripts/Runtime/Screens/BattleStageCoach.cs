using UnityEngine;

namespace Aetherweave
{
    /// <summary>The coached first fight (stage 1-1) on the HD-2D stage: the same lesson as in the 2D battle.</summary>
    public partial class BattleStageScreen
    {
        int coachStep = -1, required = -1;

        /// <summary>Auto, except during the lesson, which needs your own hands.</summary>
        bool AutoNow { get { return Auto && coachStep < 0; } }

        /// <summary>One lesson per hero turn: Attack, Skill, Ultimate, Guard, then tips on elements and Auto.</summary>
        void CoachTurn(BattleUnit u)
        {
            required = -1;
            var coach = TutorialCoach.I;
            if (coach == null || coachStep < 0) return;
            switch (coachStep)
            {
                case 0: required = 0; coach.Hint("battle_attack", "Attack hits the targeted enemy and builds energy for the ultimate. Tap Attack.", true); break;
                case 1:
                    if (!eng.CanUse(u, ActionKind.Skill)) { coachStep++; CoachTurn(u); return; }
                    required = 1; coach.Hint("battle_skill", "Skills hit harder, then need a few turns to recharge: 3 to 5, by how strong they are. Tap Skill.", true); break;
                case 2:
                    u.energy = u.ultCost;   // Tezca lends his strength for the lesson
                    required = 2; coach.Hint("battle_ult", "I've lent " + u.hero.ShortName + " my strength: energy is full! An Ultimate is each hero's strongest move. Tap Ultimate.", true); break;
                case 3: required = 3; coach.Hint("battle_defend", "Guard halves the damage this hero takes until his next turn, and builds energy. Tap Guard.", true); break;
                case 4: coach.Hint(null, "Elements matter: a hit marked WEAK does 150% damage. Tap an enemy to target it, then pick any move. Hold a button for details.", false); break;
                case 5: coach.Hint("battle_auto", "Auto lets your heroes fight on their own. Turn it on whenever you like.", false); break;
                default: coach.ClearHint(); coachStep = -1; Tutorial.Finish("battle"); break;
            }
        }

        void CoachDone(bool all)
        {
            required = -1;
            if (TutorialCoach.I != null) TutorialCoach.I.ClearHint();
            if (coachStep < 0) { if (all && Real && outcome.NeedsCoach) Tutorial.Finish("battle"); return; }
            coachStep++;
            if (all || coachStep > 5) { coachStep = -1; if (Real && outcome.NeedsCoach) Tutorial.Finish("battle"); }
        }
    }
}
