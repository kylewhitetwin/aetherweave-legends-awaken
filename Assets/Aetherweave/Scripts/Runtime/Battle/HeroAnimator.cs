using UnityEngine;

namespace Aetherweave
{
    /// <summary>What a 3D hero is doing; each plays an Animator state of the same name in HeroBattle.controller.</summary>
    public enum HeroAction { Idle, Attack, Hit, KO, Victory }

    /// <summary>
    /// Plays a 3D hero's battle actions and keeps the tail in character: every action sets a TailMood on SpringBones
    /// (attack lashes, a hit flicks then sags with a push from the blow, KO goes limp, victory swishes happily),
    /// and back in Idle the tail relaxes to Calm after a few seconds.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class HeroAnimator : MonoBehaviour
    {
        public float fade = 0.12f;
        Animator anim;
        SpringBones springs;
        HeroAction current = HeroAction.Idle;
        float idleTime;

        public HeroAction Current => current;

        void Awake()
        {
            anim = GetComponent<Animator>();
            anim.applyRootMotion = false;
            springs = GetComponent<SpringBones>();
        }

        /// <summary>Play an action. hitFrom: world direction the blow came from (for Hit), to push the tail and cape away from it.</summary>
        public void Play(HeroAction a, Vector3 hitFrom = default(Vector3))
        {
            current = a; idleTime = 0f;
            if (anim != null && anim.runtimeAnimatorController != null)
                anim.CrossFadeInFixedTime(a.ToString(), a == HeroAction.Hit ? 0.05f : fade);
            if (springs == null) return;
            switch (a)
            {
                case HeroAction.Attack: springs.SetTailMood(TailMood.Lash); break;
                case HeroAction.Hit:
                    springs.SetTailMood(TailMood.Hurt);
                    springs.Kick(hitFrom.sqrMagnitude > 1e-6f ? -hitFrom.normalized : -transform.forward);
                    break;
                case HeroAction.KO: springs.SetTailMood(TailMood.Down); break;
                case HeroAction.Victory: springs.SetTailMood(TailMood.Happy); break;
                default: springs.SetTailMood(TailMood.Calm); break;
            }
        }

        void Update()
        {
            if (anim == null || current == HeroAction.KO) return;
            // the Attack, Hit and Victory states hand back to Idle by themselves; follow them
            if (current != HeroAction.Idle && anim.GetCurrentAnimatorStateInfo(0).IsName("Idle") && !anim.IsInTransition(0))
            {
                current = HeroAction.Idle; idleTime = 0f;
            }
            if (current == HeroAction.Idle && springs != null)
            {
                idleTime += Time.deltaTime;
                if (idleTime > 3f && (springs.Mood == TailMood.Alert || springs.Mood == TailMood.Happy)) springs.SetTailMood(TailMood.Calm);
            }
        }
    }
}
