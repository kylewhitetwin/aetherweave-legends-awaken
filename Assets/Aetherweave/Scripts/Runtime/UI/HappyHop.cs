using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// One springy hop, the home companion's tap bounce (owner, 23 Dec: the shopkeeper hops happily when you buy something).
    /// Same curve as HomeScreen: up stretched a little in one parabola, then one soft landing squash with no rebound.
    /// Put it on a picture whose pivot is at its feet; call Hop(px).
    /// </summary>
    public class HappyHop : MonoBehaviour
    {
        /// <summary>Optional: the pleased face laid over the picture, shown for a moment with each hop (the picture itself,
        /// <see cref="body"/>, hides meanwhile: a straight swap, as at home, so the two outlines never show together).</summary>
        public CanvasGroup face;
        public Graphic body;
        public float faceFor = 1.6f;
        float faceLeft;
        Color bodyTint;
        bool tintKept;
        const float Air = 0.38f, Land = 0.14f, Stretch = 0.045f, Squash = 0.03f;
        RectTransform rt;
        Vector2 basePos;
        Vector3 baseScale;
        float t = -1f, size;

        void Awake() { rt = (RectTransform)transform; basePos = rt.anchoredPosition; baseScale = rt.localScale; }

        public void Hop(float px)
        {
            if (rt == null) Awake();
            if (t >= 0f) { rt.anchoredPosition = basePos; rt.localScale = baseScale; }
            t = 0f; size = px;
            faceLeft = faceFor;
        }

        void Update()
        {
            if (face != null && body != null)
            {
                if (!tintKept) { bodyTint = body.color; tintKept = true; }
                faceLeft = Mathf.Max(0f, faceLeft - Time.unscaledDeltaTime);
                float want = faceLeft > 0f ? 1f : 0f;
                if (face.alpha != want) face.alpha = want;
                var bt = bodyTint; bt.a = want > 0f ? 0.004f : bodyTint.a;   // 0.004, not 0: a clear picture stops catching taps
                if (body.color != bt) body.color = bt;
            }
            if (t < 0f || rt == null) return;
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(size / 55f), jump = 0f, sqz = 1f;
            if (t < Air)
            {
                float u = t / Air;
                jump = 4f * u * (1f - u) * size;
                sqz = 1f + Stretch * k * Mathf.Sin(u * Mathf.PI);
            }
            else if (t < Air + Land) sqz = 1f - Squash * k * Mathf.Sin((t - Air) / Land * Mathf.PI);
            else t = -1f;
            float wide = 1f / Mathf.Sqrt(sqz);   // keeps the volume: taller is thinner
            rt.localScale = new Vector3(baseScale.x * wide, baseScale.y * sqz, baseScale.z);
            rt.anchoredPosition = basePos + new Vector2(0f, jump);
        }
    }
}
