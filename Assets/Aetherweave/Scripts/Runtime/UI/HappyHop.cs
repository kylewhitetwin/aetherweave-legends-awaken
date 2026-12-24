using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// One springy hop, the home companion's tap bounce (owner, 23 Dec: the shopkeeper hops happily when you buy something).
    /// Same curve as HomeScreen: up stretched a little in one parabola, then one soft landing squash with no rebound.
    /// Put it on a picture whose pivot is at its feet; call Hop(px).
    /// </summary>
    public class HappyHop : MonoBehaviour
    {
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
        }

        void Update()
        {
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
