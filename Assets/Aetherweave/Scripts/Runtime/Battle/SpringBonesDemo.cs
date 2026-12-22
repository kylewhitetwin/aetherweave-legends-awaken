using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Test driver for SpringBones (used by Aetherweave > 3D > Spring Bones Test): every 4 seconds the hero stands,
    /// dashes sideways and back, then turns, so the tail and cape trail and settle; the tail mood cycles each round (logged to the Console).
    /// </summary>
    public class SpringBonesDemo : MonoBehaviour
    {
        public float dash = 0.8f;   // in model heights
        public float cycle = 4f;
        static readonly TailMood[] Moods = { TailMood.Calm, TailMood.Alert, TailMood.Happy, TailMood.Lash, TailMood.Hurt, TailMood.Down };
        SpringBones sb;
        Vector3 home, right;
        Quaternion baseRot;
        float t, height = 1f;
        int round = -1;

        void Start()
        {
            sb = GetComponent<SpringBones>();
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
