using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Test driver (Aetherweave > 3D > Spring Bones Test). With a HeroAnimator it plays the battle actions in turn
    /// (idle, attack, hit, victory, KO) so the tail and cape can be judged on real animation; without one, every
    /// 4 seconds the hero stands, dashes sideways and back, then turns, and the tail mood cycles. Changes are logged to the Console.
    /// </summary>
    public class SpringBonesDemo : MonoBehaviour
    {
        public float dash = 0.8f;   // in model heights
        public float cycle = 4f;
        static readonly TailMood[] Moods = { TailMood.Calm, TailMood.Alert, TailMood.Happy, TailMood.Lash, TailMood.Hurt, TailMood.Down };
        SpringBones sb;
        HeroAnimator hero;
        int step = -1;
        // battle demo: (start second, action), repeating every 18 s
        static readonly float[] StepAt = { 0f, 2.5f, 6f, 9.5f, 14f };
        static readonly HeroAction[] StepDo = { HeroAction.Idle, HeroAction.Attack, HeroAction.Hit, HeroAction.Victory, HeroAction.KO };
        Vector3 home, right;
        Quaternion baseRot;
        float t, height = 1f;
        int round = -1;

        void Start()
        {
            sb = GetComponent<SpringBones>();
            hero = GetComponent<HeroAnimator>();
            home = transform.position; baseRot = transform.rotation; right = transform.right;
            height = ModelHeight(gameObject);
        }

        /// <summary>Height of everything the object draws (all its renderers together).</summary>
        public static float ModelHeight(GameObject go)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { lo = Mathf.Min(lo, r.bounds.min.y); hi = Mathf.Max(hi, r.bounds.max.y); }
            return hi > lo ? Mathf.Max(0.1f, hi - lo) : 1f;
        }

        static float S(float a, float b, float u) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - a) / (b - a))); }

        void Update()
        {
            t += Time.deltaTime;
            if (hero != null)
            {
                float u18 = t % 18f; int s = 0;
                for (int i = 0; i < StepAt.Length; i++) if (u18 >= StepAt[i]) s = i;
                if (s != step) { step = s; hero.Play(StepDo[s], transform.forward); Debug.Log("[SpringBones] " + StepDo[s] + " (tail " + (sb != null ? sb.Mood.ToString() : "-") + ")"); }
                return;
            }
            int r = Mathf.FloorToInt(t / cycle);
            if (r != round)
            {
                round = r;
                var m = Moods[r % Moods.Length];
                if (sb != null) { sb.SetTailMood(m); if (m == TailMood.Hurt) sb.Kick(-right); }
                Debug.Log("[SpringBones] tail mood: " + m);
            }
            float u = t % cycle;
            float x = S(1.0f, 1.35f, u) - S(2.2f, 2.55f, u);           // dash out and back
            float yaw = 60f * (S(3.0f, 3.25f, u) - S(3.5f, 3.8f, u)); // quick turn and back
            transform.position = home + right * (x * dash * height);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f) * baseRot;
        }
    }
}
