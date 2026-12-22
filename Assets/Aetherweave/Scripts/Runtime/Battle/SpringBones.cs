using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>How a hero's tail is carrying itself. Blended smoothly; set it from battle events.</summary>
    public enum TailMood { Calm, Alert, Happy, Hurt, Down, Lash }

    /// <summary>
    /// Secondary motion for extra bone chains that animations don't drive: tails, capes, hair.
    /// Finds chains by name (tail_01.., cape_L_01.., cape_M_01.., cape_R_01..; any "<prefix>_01" with "_02".. children and an "_end"),
    /// then each frame, after the Animator: (1) the tail gets a living base motion shaped by its TailMood,
    /// (2) every chain is simulated as springs that trail, overshoot and settle, pushed out of the body by sphere colliders.
    /// Cheap enough for a full battle on a phone: a few dozen points per hero, no Unity physics.
    /// </summary>
    public class SpringBones : MonoBehaviour
    {
        class Chain
        {
            public string name;
            public bool tail;
            public List<Transform> bones = new List<Transform>(); // last one is the _end tip
            public Quaternion[] rest;   // rest localRotation of each bone
            public Vector3[] pos, prev; // simulated world positions of each joint
            public float[] len;
            public float stiffness, drag, gravity;
        }

        struct Sphere { public Transform t, to; public float u, r; public Vector3 Pos { get { return to != null ? Vector3.Lerp(t.position, to.position, u) : t.position; } } }

        [Tooltip("Pull back toward the animated pose per step (0 = loose, 1 = rigid).")]
        public float tailStiffness = 0.20f, capeStiffness = 0.12f; // tuned 21 Dec: a quick dash swings the tail ~40 deg, the cape ~27 deg; both settle in about a second
        [Tooltip("Velocity lost per step.")]
        public float tailDrag = 0.15f, capeDrag = 0.18f;
        [Tooltip("Gravity in model heights per second squared.")]
        public float tailGravity = 0.15f, capeGravity = 1.2f;

        readonly List<Chain> chains = new List<Chain>();
        readonly List<Sphere> colliders = new List<Sphere>();
        float scale = 1f, acc, t, seed;
        const float Step = 1f / 60f;
        Vector3 lastRoot;

        // tail mood: current blended shape and the target mood
        TailMood mood = TailMood.Calm;
        float moodTime;
        float swayAmp, swayHz, lift, curl, flick;

        public TailMood Mood => mood;

        /// <summary>Change how the tail carries itself. Hurt and Lash play once and fall back to Alert.</summary>
        public void SetTailMood(TailMood m) { mood = m; moodTime = 0f; if (m == TailMood.Hurt || m == TailMood.Lash) flick = 1f; }

        /// <summary>Push every chain, e.g. away from a hit or into a dash. World direction, in model heights.</summary>
        public void Kick(Vector3 dir)
        {
            foreach (var c in chains)
                for (int i = 1; i < c.pos.Length; i++)
                    c.prev[i] -= dir * scale * (0.02f * i / (c.pos.Length - 1f) * (c.tail ? 1.4f : 1f));
        }

        void Awake()
        {
            seed = Random.value * 100f;
            // model height: hips sit at about half of it
            var hips = Find(transform, "Hips");
            scale = hips != null ? Mathf.Max(0.05f, (hips.position.y - transform.position.y) * 2f) : 1f;
            Collect(transform);
            AddCollider("Hips", 0.12f); AddCollider("Spine1", 0.10f); AddCollider("Spine2", 0.10f);
            // the legs as chains of balls (hip, mid-thigh, knee, mid-shin, ankle), so a raised knee or a stride pushes
            // the cape aside instead of poking through it (owner, 21 Dec: a tidier hem)
            foreach (var side in new[] { "Left", "Right" })
            {
                AddCollider(side + "UpLeg", 0.075f);
                AddCollider(side + "UpLeg", 0.07f, side + "Leg", 0.5f);
                AddCollider(side + "Leg", 0.06f);
                AddCollider(side + "Leg", 0.055f, side + "Foot", 0.5f);
                AddCollider(side + "Foot", 0.05f);
            }
            ApplyMood(1f);
            ResetChains();
        }

        void OnEnable() { if (chains.Count > 0) ResetChains(); }

        /// <summary>Snap every chain to the current animated pose (after a teleport or a pose change).</summary>
        public void ResetChains()
        {
            foreach (var c in chains)
            {
                for (int i = 0; i < c.bones.Count; i++) c.bones[i].localRotation = c.rest[i];
                for (int i = 0; i < c.bones.Count; i++) c.pos[i] = c.prev[i] = c.bones[i].position;
            }
            lastRoot = transform.position;
        }

        void Collect(Transform root)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            foreach (var b in all)
            {
                if (!b.name.EndsWith("_01")) continue;
                var prefix = b.name.Substring(0, b.name.Length - 3);
                var c = new Chain { name = prefix, tail = prefix.ToLowerInvariant().Contains("tail") };
                var cur = b;
                while (cur != null)
                {
                    c.bones.Add(cur);
                    Transform next = null;
                    for (int k = 0; k < cur.childCount; k++)
                    {
                        var ch = cur.GetChild(k);
                        if (ch.name.StartsWith(prefix + "_")) { next = ch; break; }
                    }
                    cur = next;
                }
                if (c.bones.Count < 2) continue;
                int n = c.bones.Count;
                c.rest = new Quaternion[n]; c.pos = new Vector3[n]; c.prev = new Vector3[n]; c.len = new float[n];
                for (int i = 0; i < n; i++)
                {
                    c.rest[i] = c.bones[i].localRotation;
                    c.len[i] = i == 0 ? 0f : Vector3.Distance(c.bones[i].position, c.bones[i - 1].position);
                }
                c.stiffness = c.tail ? tailStiffness : capeStiffness;
                c.drag = c.tail ? tailDrag : capeDrag;
                c.gravity = c.tail ? tailGravity : capeGravity;
                chains.Add(c);
            }
        }

        void AddCollider(string bone, float r, string toward = null, float u = 0f)
        {
            var b = Find(transform, bone);
            if (b == null) return;
            var to = toward != null ? Find(transform, toward) : null;
            colliders.Add(new Sphere { t = b, to = to, u = u, r = r * scale });
        }

        static Transform Find(Transform root, string suffix)
        {
            foreach (var b in root.GetComponentsInChildren<Transform>(true))
                if (b.name == suffix || b.name.EndsWith(":" + suffix)) return b;
            return null;
        }

        // ---------- tail mood ----------
        void ApplyMood(float k)
        {
            float a, hz, l, cu;
            switch (mood)
            {
                case TailMood.Alert: a = 7f; hz = 0.45f; l = 10f; cu = 4f; break;   // held higher, small quick sway
                case TailMood.Happy: a = 16f; hz = 0.9f; l = 14f; cu = 12f; break;  // big swish, tip curled up
                case TailMood.Hurt: a = 4f; hz = 0.3f; l = -12f; cu = -6f; break;   // flick then sag
                case TailMood.Down: a = 1.5f; hz = 0.15f; l = -30f; cu = -10f; break; // KO: limp, near the ground
                case TailMood.Lash: a = 10f; hz = 1.4f; l = 6f; cu = 0f; break;     // attack: whip
                default: a = 10f; hz = 0.3f; l = 0f; cu = 2f; break;                // calm: lazy sway
            }
            swayAmp += (a - swayAmp) * k; swayHz += (hz - swayHz) * k; lift += (l - lift) * k; curl += (cu - curl) * k;
        }

        void PoseTail(Chain c)
        {
            int n = c.bones.Count - 1; // bones that bend (the tip is only a target)
            Vector3 side = transform.up;
            // a wave travelling from base to tip, with a slow random drift so it never visibly loops
            float drift = (Mathf.PerlinNoise(seed, t * 0.2f) - 0.5f) * 0.6f;
            for (int i = 0; i < n; i++)
            {
                float u = n > 1 ? i / (n - 1f) : 0f;           // 0 at the base, 1 near the tip
                float wave = Mathf.Sin((t * swayHz + drift) * Mathf.PI * 2f - u * 2.2f);
                float yaw = wave * swayAmp * (0.35f + 0.65f * u) / n * 2f;
                float pit = (lift * (1f - u) + curl * u) / n * 2f;
                pit += flick * 35f * Mathf.Sin(u * Mathf.PI) / n * 2f;  // the hurt/lash snap, strongest mid-tail
                var b = c.bones[i];
                // lifting axis: turning a bone about (its direction x up) by a positive angle raises it, whichever way the model faces
                Vector3 dir = c.bones[i + 1].position - b.position;
                Vector3 pitch = Vector3.Cross(dir, side);
                if (pitch.sqrMagnitude < 1e-10f) pitch = transform.right;
                b.rotation = Quaternion.AngleAxis(yaw, side) * Quaternion.AngleAxis(pit, pitch.normalized) * b.rotation;
            }
        }

        // ---------- simulation ----------
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || chains.Count == 0) return;
            if ((transform.position - lastRoot).sqrMagnitude > scale * scale) ResetChains(); // teleported
            lastRoot = transform.position;

            t += dt; moodTime += dt;
            if ((mood == TailMood.Hurt || mood == TailMood.Lash) && moodTime > 0.9f) { mood = TailMood.Alert; moodTime = 0f; }
            ApplyMood(1f - Mathf.Exp(-dt * 4f));
            flick = Mathf.Max(0f, flick - dt * 3f);

            // the animated (target) pose: rest rotations, then the tail's own motion
            foreach (var c in chains)
            {
                for (int i = 0; i < c.bones.Count; i++) c.bones[i].localRotation = c.rest[i];
                if (c.tail) PoseTail(c);
            }

            acc = Mathf.Min(acc + dt, Step * 3f);
            while (acc >= Step) { acc -= Step; foreach (var c in chains) Simulate(c); }
            foreach (var c in chains) Write(c);
        }

        void Simulate(Chain c)
        {
            int n = c.bones.Count;
            c.pos[0] = c.bones[0].position; c.prev[0] = c.pos[0];
            Vector3 g = Vector3.down * c.gravity * scale * Step * Step;
            for (int i = 1; i < n; i++)
            {
                // target joint position = parent sim position + the animated bone direction
                Vector3 animDir = c.bones[i].position - c.bones[i - 1].position;
                Vector3 target = c.pos[i - 1] + animDir;
                Vector3 vel = (c.pos[i] - c.prev[i]) * (1f - c.drag);
                c.prev[i] = c.pos[i];
                Vector3 p = c.pos[i] + vel + g;
                p += (target - p) * c.stiffness;
                // keep the bone length
                Vector3 d = p - c.pos[i - 1];
                float m = d.magnitude;
                p = m > 1e-6f ? c.pos[i - 1] + d * (c.len[i] / m) : target;
                // stay outside the body
                foreach (var s in colliders)
                {
                    Vector3 sp = s.Pos;
                    Vector3 o = p - sp;
                    float om = o.magnitude, rr = s.r + 0.01f * scale;
                    if (om < rr && om > 1e-6f)
                    {
                        p = sp + o * (rr / om);
                        d = p - c.pos[i - 1]; m = d.magnitude;
                        if (m > 1e-6f) p = c.pos[i - 1] + d * (c.len[i] / m);
                    }
                }
                c.pos[i] = p;
            }
        }

        void Write(Chain c)
        {
            for (int i = 0; i < c.bones.Count - 1; i++)
            {
                var b = c.bones[i];
                Vector3 from = c.bones[i + 1].position - b.position;
                Vector3 to = c.pos[i + 1] - b.position;
                if (from.sqrMagnitude < 1e-10f || to.sqrMagnitude < 1e-10f) continue;
                b.rotation = Quaternion.FromToRotation(from, to) * b.rotation;
            }
        }
    }
}
