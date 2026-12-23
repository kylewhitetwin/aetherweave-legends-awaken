using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Owns the HD-2D battle stage camera. The screen feeds it a resting view every frame (SetRest) and asks
    /// for cinematic shots (Shot / Hold / Release), a follow lean (Track) and gentle shakes (Shake).
    /// Everything is blended in view-parameter space (look point, yaw, pitch, distance, fov) so camera arcs stay
    /// clean, and nothing allocates per frame.
    /// </summary>
    public class StageCam
    {
        /// Settings: 1 = Full, 0.5 = Light (offsets and shake halved, shots shorter), 0 = Off (rest only).
        public float Motion = 1f;
        /// Battle speed (1, 2, 3). The dt passed to Tick already carries it, so shots naturally play this much faster.
        public float Speed = 1f;

        struct View
        {
            public Vector3 look; public float yaw, pitch, dist, fov;
        }

        enum Phase { Idle, In, Holding, Out }

        readonly Camera cam;

        // Resting view (live).
        View rest; bool restDrift;

        // Current shot.
        Phase phase = Phase.Idle;
        View from;                 // snapshot the current blend starts from
        float fromRestW = 1f;      // rest weight (for drift) at the snapshot
        Vector3 shotLook; float shotDistMul = 1f, shotYawAdd, shotPitchAdd, shotFovMul = 1f;
        float inTime, holdTime, outTime, phaseT;

        // Last output (without track / shake / drift) and its rest weight.
        View cur; float curRestW = 1f; bool hasCur;

        // Track.
        Vector3 trackTarget, trackSmooth; float trackWeight, trackBlend, trackLastCall = -10f; bool trackHasPoint;
        float lastTime;

        // Shake.
        float shake, shakePeak, shakeDur;
        float shakeSeed;

        public StageCam(Camera cam)
        {
            this.cam = cam;
            rest.look = new Vector3(0f, 1.4f, 0.8f); rest.pitch = 19f; rest.yaw = 30f; rest.fov = 30f; rest.dist = 19.5f;
            cur = rest;
            shakeSeed = 13.7f;
        }

        public bool Busy { get { return phase != Phase.Idle; } }

        float MotionK { get { return Mathf.Clamp01(Motion); } }
        bool Off { get { return Motion <= 0.001f; } }
        float TimeK { get { return Motion < 0.999f ? 0.75f : 1f; } }

        /// The resting view; call every frame before Tick.
        public void SetRest(Vector3 target, float pitch, float yaw, float fov, float dist, bool drift)
        {
            rest.look = target; rest.pitch = pitch; rest.yaw = yaw; rest.fov = fov; rest.dist = dist;
            restDrift = drift;
            if (!hasCur) { cur = rest; hasCur = true; }
        }

        /// Real seconds a shot of `seconds` (battle seconds at 1x) takes at the current Speed / Motion.
        public float Scaled(float seconds)
        {
            if (Off) return 0f;
            return seconds * TimeK / Mathf.Max(0.01f, Speed);
        }

        public void Shot(Vector3 look, float distMul, float yawAdd, float pitchAdd, float fovMul, float inTime, float hold, float outTime)
        {
            if (Off) return;
            Begin(look, distMul, yawAdd, pitchAdd, fovMul, inTime);
            holdTime = Mathf.Max(0f, hold) * TimeK;
            this.outTime = Mathf.Max(0f, outTime) * TimeK;
        }

        public void Hold(Vector3 look, float distMul, float yawAdd, float pitchAdd, float fovMul, float inTime)
        {
            if (Off) return;
            Begin(look, distMul, yawAdd, pitchAdd, fovMul, inTime);
            holdTime = float.PositiveInfinity;
            outTime = 0.5f * TimeK;
        }

        public void Release(float outTime)
        {
            if (phase == Phase.Idle) return;
            if (Off || outTime <= 0f)
            {
                phase = Phase.Idle; cur = rest; curRestW = 1f;
                return;
            }
            from = cur; fromRestW = curRestW;
            this.outTime = outTime * TimeK;
            phase = Phase.Out; phaseT = 0f;
        }

        void Begin(Vector3 look, float distMul, float yawAdd, float pitchAdd, float fovMul, float inT)
        {
            float k = MotionK;
            shotLook = look;
            shotDistMul = 1f - (1f - distMul) * k;
            shotFovMul = 1f - (1f - fovMul) * k;
            shotYawAdd = yawAdd * k;
            shotPitchAdd = pitchAdd * k;
            from = hasCur ? cur : rest; fromRestW = curRestW;
            inTime = Mathf.Max(0f, inT) * TimeK;
            phase = Phase.In; phaseT = 0f;
        }

        /// Lean the look point toward a moving point; call every frame while it should follow.
        public void Track(Vector3 point, float weight)
        {
            if (Off) return;
            trackTarget = point;
            if (!trackHasPoint || trackBlend < 0.001f) { trackSmooth = point; trackHasPoint = true; }
            trackWeight = Mathf.Clamp01(weight) * MotionK;
            trackLastCall = lastTime;
        }

        /// Gentle shake: 0.15 a normal hit, 0.35 a crit, 0.6 an Ultimate landing.
        public void Shake(float strength)
        {
            if (Off) return;
            float s = Mathf.Clamp01(strength) * MotionK;
            if (s <= shake) return;
            shake = s; shakePeak = s;
            shakeDur = 0.18f + 0.45f * Mathf.Clamp01(strength);
            shakeSeed += 7.31f;
            if (shakeSeed > 500f) shakeSeed -= 500f;
        }

        View ShotView()
        {
            View v;
            v.look = shotLook;
            v.dist = rest.dist * shotDistMul;
            v.yaw = rest.yaw + shotYawAdd;
            v.pitch = rest.pitch + shotPitchAdd;
            v.fov = rest.fov * shotFovMul;
            return v;
        }

        static View Blend(View a, View b, float t)
        {
            View v;
            v.look = Vector3.Lerp(a.look, b.look, t);
            v.yaw = a.yaw + Mathf.DeltaAngle(a.yaw, b.yaw) * t;
            v.pitch = Mathf.LerpUnclamped(a.pitch, b.pitch, t);
            v.dist = Mathf.LerpUnclamped(a.dist, b.dist, t);
            v.fov = Mathf.LerpUnclamped(a.fov, b.fov, t);
            return v;
        }

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public void Tick(float dt, float realDt, float time)
        {
            if (dt < 0f) dt = 0f;
            if (realDt < 0f) realDt = 0f;
            lastTime = time;
            if (cam == null) return;

            if (Off)
            {
                phase = Phase.Idle; shake = 0f; trackBlend = 0f; trackHasPoint = false;
            }

            // --- Shot state machine (battle time) ---
            View v; float restW;
            switch (phase)
            {
                case Phase.In:
                {
                    phaseT += dt;
                    float s = inTime > 0f ? Ease(phaseT / inTime) : 1f;
                    v = Blend(from, ShotView(), s);
                    restW = Mathf.Lerp(fromRestW, 0f, s);
                    if (phaseT >= inTime) { phase = Phase.Holding; phaseT = 0f; }
                    break;
                }
                case Phase.Holding:
                {
                    phaseT += dt;
                    v = ShotView(); restW = 0f;
                    if (phaseT >= holdTime)
                    {
                        from = v; fromRestW = 0f;
                        phase = Phase.Out; phaseT = 0f;
                    }
                    break;
                }
                case Phase.Out:
                {
                    phaseT += dt;
                    float s = outTime > 0f ? Ease(phaseT / outTime) : 1f;
                    v = Blend(from, rest, s);
                    restW = Mathf.Lerp(fromRestW, 1f, s);
                    if (phaseT >= outTime) { phase = Phase.Idle; phaseT = 0f; }
                    break;
                }
                default:
                    v = rest; restW = 1f;
                    break;
            }
            cur = v; curRestW = restW; hasCur = true;

            // --- Track lean (real time, eases in/out) ---
            bool tracking = !Off && trackHasPoint && (time - trackLastCall) <= 0.15f;
            float follow = 1f - Mathf.Exp(-10f * realDt);
            if (trackHasPoint) trackSmooth = Vector3.Lerp(trackSmooth, trackTarget, follow);
            float blendRate = 1f - Mathf.Exp(-(tracking ? 6f : 4f) * realDt);
            trackBlend = Mathf.Lerp(trackBlend, tracking ? 1f : 0f, blendRate);
            if (!tracking && trackBlend < 0.001f) { trackBlend = 0f; trackHasPoint = false; }
            if (trackBlend > 0f)
                v.look = v.look + (trackSmooth - v.look) * (trackWeight * trackBlend);

            // --- Drift (only at rest weight) ---
            float sideDrift = 0f;
            if (restDrift && restW > 0f)
            {
                v.yaw += 0.6f * Mathf.Sin(time * 0.21f) * restW;
                sideDrift = 0.25f * Mathf.Sin(time * 0.13f + 1f) * restW;
            }

            // --- Clamp ---
            v.pitch = Mathf.Clamp(v.pitch, 2f, 60f);
            v.fov = Mathf.Clamp(v.fov, 10f, 70f);
            if (v.dist < 4f) v.dist = 4f;

            Quaternion rot = Quaternion.Euler(v.pitch, v.yaw, 0f);
            Vector3 pos = v.look - rot * Vector3.forward * v.dist;
            if (sideDrift != 0f) pos += rot * Vector3.right * sideDrift;

            // --- Shake (real time so hit-stop freezes still tremble a touch) ---
            if (shake > 0f)
            {
                float env = Ease(shakePeak > 0f ? shake / shakePeak : 0f) * shakePeak;
                float amp = 0.12f * env * (v.dist / 17f);
                float f = time * 16f;
                float nx = (Mathf.PerlinNoise(f, shakeSeed) - 0.5f) * 2f;
                float ny = (Mathf.PerlinNoise(shakeSeed + 31.7f, f) - 0.5f) * 2f;
                float nr = (Mathf.PerlinNoise(f * 0.8f + 5.3f, shakeSeed + 71.1f) - 0.5f) * 2f;
                pos += rot * Vector3.right * (nx * amp) + rot * Vector3.up * (ny * amp);
                rot = rot * Quaternion.Euler(0f, 0f, Mathf.Clamp(nr * 0.6f * env, -0.6f, 0.6f));
                shake -= realDt * (shakePeak / Mathf.Max(0.05f, shakeDur));
                if (shake < 0f) shake = 0f;
            }

            cam.transform.position = pos;
            cam.transform.rotation = rot;
            cam.fieldOfView = v.fov;
        }
    }
}
