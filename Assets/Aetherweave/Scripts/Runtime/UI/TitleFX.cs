using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The painted Sunweaver title's animation (Muse's spec, owner, 20 Dec), laid over the art in its own coordinates so it
    /// tracks the art as it drifts and swells:
    ///  - the sun behind the W pulses softly;
    ///  - a glint of light sweeps across the gold lettering and sun (masked by Title/title_sunweaver_gold, cut from the art);
    ///  - golden sparks rise gently from both lower corners, drift up and slightly inward and twinkle out before the title;
    ///  - a faint warm shimmer plays along the carved platform at the bottom edge.
    /// Kept sparse: dawn heat-sparks off the temple stones, not confetti.
    /// </summary>
    public class TitleFX : MonoBehaviour
    {
        // where things are in the painting (fractions of the picture, 0,0 = bottom left)
        static readonly Vector2 SunAt = new Vector2(0.499f, 0.615f);
        const float SunSize = 0.25f;          // of the picture's height
        const float SparkTop = 0.28f;         // sparks are gone before this height (the subtitle and its gem sit above ~0.3)
        const int SparksPerSide = 6;
        static readonly Color Gold = new Color(1f, 0.82f, 0.45f, 1f);
        static readonly Color GlintLight = new Color(1f, 0.96f, 0.82f, 1f);   // warm white light on the gold

        class Spark { public Image img; public Vector2 pos, vel; public float top, born, phase, size; public bool left; }

        RectTransform area;
        Image sun, goldGlow, goldBand, platform;
        RectTransform band;
        readonly List<Spark> sparks = new List<Spark>();
        readonly List<Image> glints = new List<Image>();
        readonly List<float> glintNext = new List<float>();
        System.Random rng = new System.Random(11);

        /// <summary>Adds the animation over the painted title image (art fills its own rect).</summary>
        public static TitleFX Attach(Image art)
        {
            if (art == null) return null;
            var have = art.GetComponent<TitleFX>();
            if (have != null) return have;
            var fx = art.gameObject.AddComponent<TitleFX>();
            fx.Build();
            return fx;
        }

        float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        void Build()
        {
            area = (RectTransform)transform;
            float now = Time.unscaledTime;

            // the sun's pulse: a soft warm glow behind the W
            sun = UI.Image(transform, new Color(Gold.r, Gold.g, Gold.b, 0f), UI.Soft, "SunPulse");
            sun.raycastTarget = false;
            sun.rectTransform.anchorMin = sun.rectTransform.anchorMax = SunAt;

            // the lettering: a faint breathing glow in its own shape, and a glint that sweeps across it
            var mask = Resources.Load<Sprite>("Title/title_sunweaver_gold");
            if (mask != null)
            {
                goldGlow = UI.Image(transform, new Color(GlintLight.r, GlintLight.g, GlintLight.b, 0f), mask, "GoldGlow");
                goldGlow.raycastTarget = false;
                UI.Fill(goldGlow.rectTransform, 0, 0, 0, 0);
                var holder = UI.Image(transform, Color.white, mask, "GoldMask");
                holder.raycastTarget = false;
                UI.Fill(holder.rectTransform, 0, 0, 0, 0);
                holder.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                goldBand = UI.Image(holder.transform, new Color(GlintLight.r, GlintLight.g, GlintLight.b, 0f), UI.ShineBand != null ? UI.ShineBand : UI.Soft, "GlintLight");
                goldBand.raycastTarget = false;
                band = goldBand.rectTransform;
                band.anchorMin = band.anchorMax = new Vector2(0f, 0.5f);
                band.localRotation = Quaternion.Euler(0, 0, -20f);
            }

            // the platform's warm shimmer: a low glow along the bottom edge and a few slow glints on the carved stone
            platform = UI.Image(transform, new Color(1f, 0.7f, 0.35f, 0f), UI.Soft, "PlatformGlow");
            platform.raycastTarget = false;
            platform.rectTransform.anchorMin = new Vector2(0.12f, -0.06f); platform.rectTransform.anchorMax = new Vector2(0.88f, 0.12f);
            platform.rectTransform.offsetMin = platform.rectTransform.offsetMax = Vector2.zero;
            for (int i = 0; i < 6; i++)
            {
                var g = UI.Image(transform, new Color(Gold.r, Gold.g, Gold.b, 0f), UI.Sparkle != null ? UI.Sparkle : UI.Soft, "PlatformGlint");
                g.raycastTarget = false;
                g.rectTransform.anchorMin = g.rectTransform.anchorMax = new Vector2(R(0.22f, 0.78f), R(0.02f, 0.09f));
                glints.Add(g); glintNext.Add(now + R(0f, 4f));
            }

            // the corner sparks
            for (int i = 0; i < SparksPerSide * 2; i++)
            {
                var s = new Spark { left = i % 2 == 0 };
                s.img = UI.Image(transform, new Color(Gold.r, Gold.g, Gold.b, 0f), UI.Soft, "Spark");
                s.img.raycastTarget = false;
                s.img.rectTransform.anchorMin = s.img.rectTransform.anchorMax = Vector2.zero;
                Respawn(s, now - R(0f, 6f));   // already on their way when the title opens
                sparks.Add(s);
            }
        }

        void Respawn(Spark s, float now)
        {
            s.pos = new Vector2(s.left ? R(0.01f, 0.15f) : R(0.85f, 0.99f), R(-0.02f, 0.06f));
            float up = R(0.035f, 0.065f), inward = R(0.006f, 0.018f);
            s.vel = new Vector2(s.left ? inward : -inward, up);
            s.top = R(0.2f, SparkTop);
            s.born = now; s.phase = R(0f, 6.28f); s.size = R(0.006f, 0.013f);
        }

        void Update()
        {
            if (area == null) return;
            var size = area.rect.size;
            float now = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            // sun: a slow breath, every ~4 s
            float p = 0.5f + 0.5f * Mathf.Sin(now * 1.6f);
            float sd = size.y * SunSize * (0.95f + 0.1f * p);
            sun.rectTransform.sizeDelta = new Vector2(sd, sd);
            sun.color = new Color(Gold.r, Gold.g, Gold.b, 0.16f + 0.16f * p);

            if (goldBand != null)
            {
                // the gold breathes a touch brighter and dimmer, and every 5 s a glint sweeps across it from left to right in 1.8 s
                goldGlow.color = new Color(GlintLight.r, GlintLight.g, GlintLight.b, 0.04f + 0.06f * (0.5f + 0.5f * Mathf.Sin(now * 1.1f)));
                float c = now % 5f;
                if (c < 1.8f)
                {
                    float k = c / 1.8f;
                    band.sizeDelta = new Vector2(size.x * 0.09f, size.y * 0.5f);
                    band.anchoredPosition = new Vector2(Mathf.Lerp(size.x * 0.15f, size.x * 0.85f, k), size.y * 0.08f);
                    goldBand.color = new Color(GlintLight.r, GlintLight.g, GlintLight.b, 0.7f * Mathf.Sin(k * Mathf.PI));
                }
                else if (goldBand.color.a > 0f) goldBand.color = new Color(GlintLight.r, GlintLight.g, GlintLight.b, 0f);
            }

            // platform: a faint warm glow that comes and goes, and glints that twinkle now and then
            platform.color = new Color(1f, 0.7f, 0.35f, 0.07f + 0.06f * (0.5f + 0.5f * Mathf.Sin(now * 0.7f)));
            float gs = Mathf.Max(14f, size.y * 0.022f);
            for (int i = 0; i < glints.Count; i++)
            {
                float t = now - glintNext[i];
                if (t < 0f) continue;
                if (t > 1.4f)
                {
                    glintNext[i] = now + R(1.5f, 4.5f);
                    glints[i].color = new Color(Gold.r, Gold.g, Gold.b, 0f);
                    glints[i].rectTransform.anchorMin = glints[i].rectTransform.anchorMax = new Vector2(R(0.22f, 0.78f), R(0.02f, 0.09f));
                    continue;
                }
                float s = Mathf.Sin(t / 1.4f * Mathf.PI);
                glints[i].color = new Color(Gold.r, Gold.g, Gold.b, 0.55f * s);
                glints[i].rectTransform.sizeDelta = new Vector2(gs, gs) * (0.6f + 0.4f * s);
            }

            // sparks: rise, drift inward, twinkle, and fade out before the title
            foreach (var s in sparks)
            {
                s.pos += s.vel * dt;
                s.vel.x *= 1f + 0.15f * dt;   // a little more inward as they climb
                if (s.pos.y >= s.top) { Respawn(s, now); continue; }
                float life = Mathf.Clamp01(s.pos.y / s.top);
                float fade = Mathf.Sin(Mathf.Clamp01(life) * Mathf.PI);          // in, then out before the top
                float twinkle = 0.65f + 0.35f * Mathf.Sin(now * 9f + s.phase);
                s.img.color = new Color(Gold.r, Gold.g, Gold.b, 0.75f * fade * twinkle);
                float d = size.y * s.size;
                s.img.rectTransform.sizeDelta = new Vector2(d, d);
                s.img.rectTransform.anchoredPosition = new Vector2(s.pos.x * size.x, s.pos.y * size.y);
            }
        }
    }
}
