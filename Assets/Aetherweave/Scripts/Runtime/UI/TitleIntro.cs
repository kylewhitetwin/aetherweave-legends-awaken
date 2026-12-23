using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// "The Sunwheel Turns" (owner-approved, 20 Dec): the title's opening, once per launch, about 4 s; a tap skips it.
    ///  0.0-1.0  dark; close on the carved sun-stone at the foot of the painting; its rings light from the outside in,
    ///           a spark racing round each groove, over a low stone rumble
    ///  1.0-2.0  the stone's centre flares and a beam of gold shoots up; the dark starts to lift from the sky down
    ///  2.0-3.2  the camera pulls back from the stone to the whole vista (the sun settles behind the W)
    ///  2.8-3.7  SUNWEAVER waits in dark bronze until a glint runs across it and the letters catch gold
    ///  3.7-4.0  the title's own animation (TitleFX) starts and "Tap to begin" appears
    /// Built from the painting with masks, light and the art's own scale and pivot: no extra art.
    /// </summary>
    public partial class TitleIntro : MonoBehaviour
    {
        [AutoStaticsCleanup] public static bool Shown;   // once per launch
        public const float Length = 4f;

        // the sun-stone in the painting (fractions of the picture, 0,0 = bottom left) and its ring sizes (fraction of width);
        // the stone is seen in perspective, so each ring is an ellipse about a third as tall as it is wide
        static readonly Vector2 Stone = new Vector2(0.5f, 0.087f);
        static readonly float[] Rings = { 0.15f, 0.104f, 0.068f, 0.034f };
        const float Flat = 0.32f;
        const float Zoom = 3.4f;
        static readonly Color Gold = new Color(1f, 0.8f, 0.42f, 1f);

        RectTransform art, holder;
        RectMask2D clip;
        TitleFX fx;
        float start;
        bool done;
        Image dark, flare, beam, letterShade, glint;
        UIGradient darkGrad;
        readonly List<Image> rings = new List<Image>();
        readonly List<Image> spots = new List<Image>();
        int soundStep;
        [AutoStaticsCleanup] static Sprite ringSprite;

        public bool Done { get { return done; } }
        /// <summary>0 while the intro plays, rising to 1 over its last half second (for "Tap to begin").</summary>
        public float Finish { get { return Mathf.Clamp01((Time.unscaledTime - start - (Length - 0.5f)) / 0.5f); } }

        public static TitleIntro Play(Image artImage, TitleFX fxToHold)
        {
            var ti = artImage.gameObject.AddComponent<TitleIntro>();
            ti.Build(artImage, fxToHold);
            return ti;
        }

        void Build(Image artImage, TitleFX fxToHold)
        {
            Shown = true;
            art = artImage.rectTransform;
            holder = art.parent as RectTransform;   // UI.Cover's holder (stretched to the screen)
            // its clip would follow it as it's moved for the zoom and cut off the foot of the screen: off while the intro plays
            clip = holder != null ? holder.GetComponent<RectMask2D>() : null;
            if (clip != null) clip.enabled = false;
            fx = fxToHold;
            if (fx != null) fx.enabled = false;
            start = Time.unscaledTime;

            // the dark over the painting (lifts from the sky down)
            dark = UI.Image(art, Color.white, UI.White, "IntroDark");
            dark.raycastTarget = false;
            UI.Fill(dark.rectTransform, -2, -2, -2, -2);
            darkGrad = dark.gameObject.AddComponent<UIGradient>();

            // the stone's rings, each with a spark that races round it as it lights
            if (ringSprite == null) ringSprite = MakeRing();
            foreach (var r in Rings)
            {
                var ri = UI.Image(art, new Color(Gold.r, Gold.g, Gold.b, 0f), ringSprite, "StoneRing");
                ri.raycastTarget = false;
                ri.rectTransform.anchorMin = ri.rectTransform.anchorMax = Stone;
                rings.Add(ri);
                var sp = UI.Image(art, new Color(1f, 0.95f, 0.8f, 0f), UI.Soft, "RingSpark");
                sp.raycastTarget = false;
                sp.rectTransform.anchorMin = sp.rectTransform.anchorMax = Stone;
                spots.Add(sp);
            }
            flare = UI.Image(art, new Color(Gold.r, Gold.g, Gold.b, 0f), UI.Soft, "StoneFlare");
            flare.raycastTarget = false;
            flare.rectTransform.anchorMin = flare.rectTransform.anchorMax = Stone;
            beam = UI.Image(art, new Color(1f, 0.9f, 0.65f, 0f), UI.ShineBand != null ? UI.ShineBand : UI.Soft, "Beam");
            beam.raycastTarget = false;
            beam.rectTransform.anchorMin = beam.rectTransform.anchorMax = Stone;
            beam.rectTransform.pivot = new Vector2(0.5f, 0f);

            // the name in dark bronze, uncovered left to right as the glint passes
            var gold = Resources.Load<Sprite>("Title/title_sunweaver_gold");
            if (gold != null)
            {
                letterShade = UI.Image(art, new Color(0.17f, 0.09f, 0.04f, 0.82f), gold, "LetterShade");
                letterShade.raycastTarget = false;
                UI.Fill(letterShade.rectTransform, 0, 0, 0, 0);
                letterShade.type = Image.Type.Filled; letterShade.fillMethod = Image.FillMethod.Horizontal;
                letterShade.fillOrigin = (int)Image.OriginHorizontal.Right; letterShade.fillAmount = 1f;
                var holder = UI.Image(art, Color.white, gold, "GlintMask");
                holder.raycastTarget = false;
                UI.Fill(holder.rectTransform, 0, 0, 0, 0);
                holder.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                glint = UI.Image(holder.transform, new Color(1f, 0.97f, 0.85f, 0f), UI.ShineBand != null ? UI.ShineBand : UI.Soft, "IgniteGlint");
                glint.raycastTarget = false;
                glint.rectTransform.anchorMin = glint.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                glint.rectTransform.localRotation = Quaternion.Euler(0, 0, -20f);
            }
            Step(0f);
        }

        /// <summary>A soft white ring (a circle outline), drawn once; sized into an ellipse per ring.</summary>
        static Sprite MakeRing()
        {
            const int N = 512;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color[N * N];
            float c = (N - 1) * 0.5f, r = N * 0.44f, w = N * 0.011f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Exp(-((d - r) * (d - r)) / (2f * w * w));
                    px[y * N + x] = new Color(1, 1, 1, a);
                }
            tex.SetPixels(px); tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Jumps to the finished title (a tap during the intro).</summary>
        public void Skip() { if (!done) start = Time.unscaledTime - Length; }

        void Update()
        {
            if (done) return;
            Step(Time.unscaledTime - start);
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f; }
        static float Seg(float t, float a, float b) { return Mathf.Clamp01((t - a) / (b - a)); }

        void Sound(int step, float t, float at, string key, float pitch)
        {
            if (soundStep == step && t >= at) { soundStep++; if (AudioManager.I != null && t < at + 0.4f) AudioManager.I.Sfx(key, pitch); }
        }

        void Step(float t)
        {
            var size = art.rect.size;

            // camera: the art's holder is scaled and moved so the stone sits at screen centre, pushes in a little, then
            // pulls back to the whole vista (the art itself keeps its own gentle drift)
            float pull = Ease(Seg(t, 2.0f, 3.2f));
            float scale = Mathf.Lerp(Zoom + 0.1f * Seg(t, 0f, 2f), 1f, pull);
            if (holder != null)
            {
                var stoneAt = new Vector2((Stone.x - 0.5f) * size.x, (Stone.y - 0.5f) * size.y) * art.localScale.x;
                holder.localScale = new Vector3(scale, scale, 1f);
                var pos = -stoneAt * scale * (1f - pull);
                // never past the picture's edges (the stone sits near its foot, so it rests low on screen, not at the centre)
                var screen = holder.rect.size;
                float sx = size.x * art.localScale.x * scale, sy = size.y * art.localScale.y * scale;
                float mx = Mathf.Max(0f, (sx - screen.x) * 0.5f), my = Mathf.Max(0f, (sy - screen.y) * 0.5f);
                holder.anchoredPosition = new Vector2(Mathf.Clamp(pos.x, -mx, mx), Mathf.Clamp(pos.y, -my, my));
            }

            // the dark: black, easing to a dim night over the stone, then lifting from the sky down as the beam rises
            float night = Mathf.Lerp(1f, 0.72f, Seg(t, 0f, 0.5f));
            float lift = Seg(t, 1.2f, 2.7f), liftLow = Seg(t, 1.6f, 3.0f);
            darkGrad.top = new Color(0.02f, 0.02f, 0.05f, night * (1f - Ease(lift)));
            darkGrad.bottom = new Color(0.02f, 0.02f, 0.05f, night * (1f - Ease(liftLow)));
            dark.SetVerticesDirty();

            // the rings light from the outside in (0.4-1.1 s), each with a spark racing once round its groove
            float px = size.x;
            for (int i = 0; i < rings.Count; i++)
            {
                float a0 = 0.35f + i * 0.17f, k = Seg(t, a0, a0 + 0.3f);
                float rx = Rings[i] * px, ry = rx * Flat;
                rings[i].rectTransform.sizeDelta = new Vector2(rx * 2f, ry * 2f);
                float glow = k <= 0f ? 0f : (k < 1f ? k : Mathf.Lerp(1f, 0.35f, Seg(t, a0 + 0.3f, 2.6f)));
                glow *= 1f - Seg(t, 2.6f, 3.4f);
                rings[i].color = new Color(Gold.r, Gold.g, Gold.b, 0.85f * glow);
                float ang = k * Mathf.PI * 2f + i;
                spots[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(ang) * rx, Mathf.Sin(ang) * ry);
                float sd = Mathf.Max(10f, rx * 0.25f);
                spots[i].rectTransform.sizeDelta = new Vector2(sd, sd);
                spots[i].color = new Color(1f, 0.95f, 0.8f, k > 0f && k < 1f ? Mathf.Sin(k * Mathf.PI) : 0f);
            }

            // the centre flares and the beam shoots up (1.0-2.0 s), fading as the camera pulls back
            float fl = Seg(t, 1.0f, 1.25f) * (1f - Seg(t, 1.3f, 2.4f));
            float fs = Rings[0] * px * (0.6f + 0.8f * Seg(t, 1.0f, 1.6f));
            flare.rectTransform.sizeDelta = new Vector2(fs, fs * 0.7f);
            flare.color = new Color(Gold.r, Gold.g, Gold.b, 0.9f * fl);
            float up = Ease(Seg(t, 1.0f, 1.5f));
            beam.rectTransform.sizeDelta = new Vector2(Rings[3] * px * 1.6f, size.y * 1.1f * up);
            beam.color = new Color(1f, 0.9f, 0.65f, 0.85f * Seg(t, 1.0f, 1.1f) * (1f - Seg(t, 1.7f, 2.6f)));

            // the name ignites as the glint passes (2.8-3.7 s)
            if (letterShade != null)
            {
                float g = Seg(t, 2.8f, 3.7f);
                float gx = Mathf.Lerp(0.15f, 0.88f, g);   // across the picture
                letterShade.fillAmount = 1f - gx;
                glint.rectTransform.sizeDelta = new Vector2(size.x * 0.07f, size.y * 0.5f);
                glint.rectTransform.anchoredPosition = new Vector2(gx * size.x, size.y * 0.08f);
                glint.color = new Color(1f, 0.97f, 0.85f, g > 0f && g < 1f ? 0.9f * Mathf.Sin(g * Mathf.PI) : 0f);
            }

            // sound: a click per ring, the beam's rush, a chime as the name lights (the long low rumble was removed, owner 21 Dec)
            if (soundStep == 0) soundStep = 1;
            Sound(1, t, 0.4f, "click", 0.55f);
            Sound(2, t, 0.57f, "click", 0.6f);
            Sound(3, t, 0.74f, "click", 0.66f);
            Sound(4, t, 0.91f, "click", 0.72f);
            Sound(5, t, 1.0f, "whoosh", 0.8f);
            Sound(6, t, 2.85f, "reveal4", 1f);

            if (t >= Length) Finish_();
        }

        void Finish_()
        {
            done = true;
            if (holder != null) { holder.localScale = Vector3.one; holder.anchoredPosition = Vector2.zero; }
            if (clip != null) clip.enabled = true;
            foreach (var g in new Graphic[] { dark, flare, beam, letterShade, glint })
                if (g != null) Destroy(g.gameObject);
            if (glint != null && glint.transform.parent != null) Destroy(glint.transform.parent.gameObject);
            foreach (var r in rings) Destroy(r.gameObject);
            foreach (var s in spots) Destroy(s.gameObject);
            if (fx != null) fx.enabled = true;
        }
    }
}
