using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The max-ascension card frame's shine and sparkle (owner, 20 Dec): a soft warm white-gold band sweeps across the
    /// frame every few seconds, and small four-point glints twinkle at fixed spots on the border, two or three at a time.
    /// Neither touches the portrait or the dark nameplate: the shine is masked by card_frame_max_fx (the frame with the
    /// nameplate cut out) and the glint spots all sit on the border. Not used in battle (the frame shows there plain).
    /// The 5-star gold frame gets a softer shine of its own and no glints (owner, 20 Dec): AttachGold.
    /// </summary>
    public class MaxFrameFX : MonoBehaviour
    {
        static readonly Color Warm = new Color(1f, 0.95f, 0.78f, 1f);
        // glint spots on the border, as fractions of the card (0,0 = bottom left); the bottom-left one sits in the corner
        static readonly Vector2[] Spots =
        {
            new Vector2(0.06f, 0.95f), new Vector2(0.28f, 0.965f), new Vector2(0.60f, 0.972f), new Vector2(0.94f, 0.95f),
            new Vector2(0.05f, 0.72f), new Vector2(0.955f, 0.50f), new Vector2(0.045f, 0.38f), new Vector2(0.955f, 0.27f),
            new Vector2(0.05f, 0.05f), new Vector2(0.93f, 0.06f)
        };
        const float ShineEvery = 4.2f, ShineTime = 0.9f, GlintLife = 1.1f;

        RectTransform band;
        Image bandImg;
        Image[] glints;
        float[] next;
        float offset, shineAlpha = 0.55f;
        bool withGlints = true;
        Sprite maskSprite;

        /// <summary>Adds the effect over a painted max frame image (the frame fills the card).</summary>
        public static void Attach(Image frame)
        {
            if (frame == null || UI.CardFrameMaxFx == null || frame.GetComponent<MaxFrameFX>() != null) return;
            var fx = frame.gameObject.AddComponent<MaxFrameFX>();
            fx.maskSprite = UI.CardFrameMaxFx;
            fx.Build();
        }

        /// <summary>The 5-star gold frame: a softer shine, no glints.</summary>
        public static void AttachGold(Image frame)
        {
            if (frame == null || UI.CardFrame5Fx == null || frame.GetComponent<MaxFrameFX>() != null) return;
            var fx = frame.gameObject.AddComponent<MaxFrameFX>();
            fx.maskSprite = UI.CardFrame5Fx; fx.shineAlpha = 0.28f; fx.withGlints = false;
            fx.Build();
        }

        void Build()
        {
            offset = Random.Range(0f, ShineEvery);
            // the shine: a rotated soft band inside a mask shaped like the frame (nameplate cut out)
            var mask = UI.Image(transform, Color.white, maskSprite, "ShineMask");
            mask.raycastTarget = false;
            UI.Fill(mask.rectTransform, 0, 0, 0, 0);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            bandImg = UI.Image(mask.transform, new Color(Warm.r, Warm.g, Warm.b, 0f), UI.ShineBand != null ? UI.ShineBand : UI.CardFrameMaxFx, "Shine");
            bandImg.raycastTarget = false;
            band = bandImg.rectTransform;
            band.anchorMin = band.anchorMax = new Vector2(0.5f, 0.5f);
            band.localRotation = Quaternion.Euler(0, 0, -28f);
            // the glints, over the frame (not masked: they may sparkle a touch past its edge)
            glints = new Image[withGlints ? Spots.Length : 0];
            next = new float[glints.Length];
            for (int i = 0; i < glints.Length; i++)
            {
                var g = UI.Image(transform, new Color(Warm.r, Warm.g, Warm.b, 0f), UI.Sparkle, "Glint");
                g.raycastTarget = false;
                g.rectTransform.anchorMin = g.rectTransform.anchorMax = Spots[i];
                glints[i] = g;
                next[i] = Time.unscaledTime + Random.Range(0f, 3.5f);
            }
        }

        void Update()
        {
            if (band == null) return;
            var size = ((RectTransform)transform).rect.size;
            float now = Time.unscaledTime;

            // shine: one sweep every ShineEvery seconds, bottom left to top right
            float c = (now + offset) % ShineEvery;
            if (c < ShineTime)
            {
                float k = c / ShineTime;
                band.sizeDelta = new Vector2(size.x * 0.24f, (size.x + size.y) * 1.2f);
                band.anchoredPosition = Vector2.Lerp(new Vector2(-size.x * 0.85f, -size.y * 0.35f), new Vector2(size.x * 0.85f, size.y * 0.35f), k);
                bandImg.color = new Color(Warm.r, Warm.g, Warm.b, shineAlpha * Mathf.Sin(k * Mathf.PI));
            }
            else if (bandImg.color.a > 0f) bandImg.color = new Color(Warm.r, Warm.g, Warm.b, 0f);

            // glints: each twinkles for GlintLife seconds, then rests 2-4.5 s (about two or three lit at once)
            float gs = Mathf.Max(18f, size.x * 0.12f);
            for (int i = 0; i < glints.Length; i++)
            {
                float t = now - next[i];
                if (t < 0f) { if (glints[i].color.a > 0f) glints[i].color = new Color(Warm.r, Warm.g, Warm.b, 0f); continue; }
                if (t > GlintLife) { next[i] = now + Random.Range(2f, 4.5f); continue; }
                float s = Mathf.Sin(t / GlintLife * Mathf.PI);
                glints[i].color = new Color(Warm.r, Warm.g, Warm.b, s);
                glints[i].rectTransform.sizeDelta = new Vector2(gs, gs) * (0.55f + 0.45f * s);
                glints[i].rectTransform.localRotation = Quaternion.Euler(0, 0, t * 40f);
            }
        }
    }
}
