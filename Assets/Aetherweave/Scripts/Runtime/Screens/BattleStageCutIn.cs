using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Ultimate cut-in of the HD-2D battle stage: a slanted ink band snaps open across the screen, the hero's
    /// full-body art sweeps through it from the left (fast in, slow drift, shoots out right), and the Ultimate's name
    /// slides in on the right with the hero's name above it in his element colour. About 1.2 s at 1x speed.
    /// Runs on unscaled time (hit-stop doesn't freeze it); durations divide by the battle speed.
    /// Everything is built under one node on the hud and destroyed when it ends (or on Clear).</summary>
    public class StageCutIn
    {
        // ------------------------------------------------------------------ timeline (seconds at 1x)
        const float Total = 1.2f;
        const float FlashEnd = 0.10f;
        const float OpenEnd = 0.12f;
        const float ArtIn0 = 0.03f, ArtIn1 = 0.24f;
        const float TextIn0 = 0.12f, TextIn1 = 0.32f;
        const float Exit0 = 0.88f, Exit1 = 1.06f;
        const float Close0 = 1.00f, Close1 = 1.13f;
        const float Fade0 = 1.06f;

        const float Tilt = -8f;            // band rotation, degrees
        const float BandFrac = 0.38f;      // band height as a share of the screen height
        const int LineCount = 8;           // speed lines

        // fixed "random" layout for the speed lines (no per-play allocation)
        static readonly float[] LineY = { 0.18f, 0.31f, 0.44f, 0.57f, 0.66f, 0.79f, 0.25f, 0.88f };
        static readonly float[] LineLen = { 0.42f, 0.25f, 0.55f, 0.30f, 0.48f, 0.22f, 0.36f, 0.28f };
        static readonly float[] LineThick = { 3f, 2f, 4f, 2f, 3f, 2f, 5f, 2f };
        static readonly float[] LineSpeed = { 3.1f, 4.2f, 2.6f, 3.8f, 2.9f, 4.6f, 3.4f, 4.0f };
        static readonly float[] LinePhase = { 0.0f, 0.37f, 0.71f, 0.15f, 0.52f, 0.86f, 0.29f, 0.63f };
        static readonly float[] LineAlpha = { 0.22f, 0.16f, 0.28f, 0.14f, 0.20f, 0.12f, 0.18f, 0.15f };

        readonly RectTransform hud;
        RectTransform root;
        readonly RectTransform[] lines = new RectTransform[LineCount];

        public StageCutIn(RectTransform hud) { this.hud = hud; }

        /// <summary>Removes anything left on screen (closing the screen mid-cut-in). Safe to call any time.</summary>
        public void Clear()
        {
            if (root != null) Object.Destroy(root.gameObject);
            root = null;
            for (int i = 0; i < LineCount; i++) lines[i] = null;
        }

        /// <summary>Plays the cut-in and returns when it's done. art = the hero's full-body sprite (null: the fallback
        /// sprite is shown whole instead); tint multiplies the art; col = the element colour; speed() = battle speed.</summary>
        public IEnumerator Play(Sprite art, Sprite fallback, Color tint, string heroName, string ultName, Color col, System.Func<float> speed)
        {
            Clear();
            if (hud == null) yield break;

            // ---------------------------------------------------------- sizes (canvas units)
            float W = hud.rect.width, H = hud.rect.height;
            if (W < 10f || H < 10f) { W = 1920f; H = 1080f; }
            float bandH = H * BandFrac;
            float bandW = W * 1.35f;                       // full width plus overhang at the slanted ends
            Color bright = Color.Lerp(col, Color.white, 0.35f);

            // ---------------------------------------------------------- build
            root = UI.Fill(UI.Node("StageCutIn", hud));
            root.SetAsLastSibling();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;

            var band = UI.Place(UI.Node("Band", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, bandH));
            band.localEulerAngles = new Vector3(0, 0, Tilt);
            band.localScale = new Vector3(1, 0, 1);

            // soft colour glow spilling just past each edge (outside the mask)
            var glowTop = UI.Image(band, new Color(col.r, col.g, col.b, 0.45f), UI.Soft, "GlowTop");
            UI.Place(glowTop.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, 46f));
            var glowBot = UI.Image(band, new Color(col.r, col.g, col.b, 0.45f), UI.Soft, "GlowBottom");
            UI.Place(glowBot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, 46f));

            // the masked ink body (stencil Mask, not RectMask2D: RectMask2D clips to the axis-aligned box of a rotated rect)
            var ink = UI.Image(band, new Color(0.045f, 0.035f, 0.05f, 0.94f), UI.White, "Ink");
            UI.Fill(ink.rectTransform);
            ink.type = Image.Type.Simple;
            ink.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var body = ink.rectTransform;

            // element-colour wash behind the figure, and a darker fade toward the text side
            var wash = UI.Image(body, new Color(col.r, col.g, col.b, 0.38f), UI.Soft, "Wash");
            UI.Place(wash.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-W * 0.2f, 0), new Vector2(W * 0.7f, bandH * 1.6f));
            var wash2 = UI.Image(body, new Color(bright.r, bright.g, bright.b, 0.12f), UI.Soft, "Wash2");
            UI.Place(wash2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(W * 0.25f, 0), new Vector2(W * 0.6f, bandH * 1.2f));

            // speed lines (thin stretched whites racing right to left)
            for (int i = 0; i < LineCount; i++)
            {
                var l = UI.Image(body, new Color(1, 1, 1, LineAlpha[i]), UI.White, "Speed");
                l.type = Image.Type.Simple;
                lines[i] = UI.Place(l.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                    new Vector2(0, LineY[i] * bandH), new Vector2(W * LineLen[i], LineThick[i]));
            }

            // the hero art, kept upright inside the slanted band
            Sprite pic = art != null ? art : fallback;
            RectTransform artRt = null;
            float artY = 0f;
            if (pic != null)
            {
                var a = UI.Image(body, tint, pic, "Art");
                a.type = Image.Type.Simple;
                a.preserveAspect = true;
                float aspect = pic.rect.height > 1f ? pic.rect.width / pic.rect.height : 1f;
                float artH, artW;
                if (art != null)
                {
                    // full-body art: the band shows roughly waist-up, the head a little under the band's top edge
                    artH = bandH / 0.55f;
                    artW = artH * aspect;
                    artY = bandH * 0.5f + artH * 0.04f - artH * 0.5f;   // centre offset that puts the image top just above the band
                }
                else
                {
                    // fallback (battle sprite): shown whole, a bit taller than the band
                    artH = bandH * 1.1f;
                    artW = artH * aspect;
                    artY = -bandH * 0.04f;
                }
                artRt = UI.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-W, artY), new Vector2(artW, artH));
                artRt.localEulerAngles = new Vector3(0, 0, -Tilt);
                UI.Shadow(a, 8f);
            }

            // bright edge lines top and bottom (over the art)
            var edgeTop = UI.Image(band, bright, UI.White, "EdgeTop");
            edgeTop.type = Image.Type.Simple;
            UI.Place(edgeTop.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, 6f));
            var edgeBot = UI.Image(band, bright, UI.White, "EdgeBottom");
            edgeBot.type = Image.Type.Simple;
            UI.Place(edgeBot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, 6f));

            // names on the right half
            var textBox = UI.Place(UI.Node("Names", band), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(W * 1.2f, 0), new Vector2(W * 0.5f, bandH));
            var who = UI.Text(textBox, heroName ?? "", 30, bright, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Place(who.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(6f, 40f), new Vector2(W * 0.5f, 44f));
            who.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Outline(who, new Color(0, 0, 0, 0.9f), 2f);

            var ult = UI.Text(textBox, ultName ?? "", 64, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(ult.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, -8f), new Vector2(W * 0.5f, 92f));
            ult.horizontalOverflow = HorizontalWrapMode.Wrap;
            ult.resizeTextForBestFit = true;
            ult.resizeTextMaxSize = UI.PhoneSize(64);
            ult.resizeTextMinSize = 34;
            UI.Outline(ult, new Color(0.12f, 0.06f, 0.02f, 0.95f), 3f);
            UI.Shadow(ult, 5f);

            var bar = UI.Image(textBox, bright, UI.White, "Underline");
            bar.type = Image.Type.Simple;
            var barRt = UI.Place(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, -62f), new Vector2(0f, 4f));
            float barW = W * 0.3f;

            // white flash over everything at the start
            var flash = UI.Image(root, new Color(1, 1, 1, 0.5f), UI.White, "Flash");
            flash.type = Image.Type.Simple;
            UI.Fill(flash.rectTransform);

            // ---------------------------------------------------------- animate
            float artHoldX = -W * 0.2f, artDrift = W * 0.045f, artOutX = W * 0.95f, artInX = -W * 0.8f;
            float textHoldX = W * 0.02f, textInX = W * 0.55f;
            float t = 0f;
            while (t < Total)
            {
                if (root == null) yield break;   // cleared mid-play
                float s = speed != null ? speed() : 1f;
                if (s < 0.25f) s = 0.25f;
                t += Time.unscaledDeltaTime * s;

                // flash
                flash.color = new Color(1, 1, 1, 0.5f * (1f - Mathf.Clamp01(t / FlashEnd)));

                // band open (overshoot) / close
                float sy;
                if (t < OpenEnd) sy = BackOut(t / OpenEnd);
                else if (t < Close0) sy = 1f;
                else sy = 1f - EaseIn(Mathf.Clamp01((t - Close0) / (Close1 - Close0)));
                band.localScale = new Vector3(1, sy, 1);

                // art: fast in, slow drift, shoot out
                if (artRt != null)
                {
                    float x;
                    if (t < ArtIn0) x = artInX;
                    else if (t < ArtIn1) x = Mathf.LerpUnclamped(artInX, artHoldX, EaseOut(Mathf.Clamp01((t - ArtIn0) / (ArtIn1 - ArtIn0))));
                    else if (t < Exit0) x = artHoldX + artDrift * ((t - ArtIn1) / (Exit0 - ArtIn1));
                    else x = Mathf.LerpUnclamped(artHoldX + artDrift, artOutX, EaseIn(Mathf.Clamp01((t - Exit0) / (Exit1 - Exit0))));
                    artRt.anchoredPosition = new Vector2(x, artY);
                }

                // names: slide in from the right after the art, drift, slide out right with it
                float tx;
                if (t < TextIn0) tx = textInX;
                else if (t < TextIn1) tx = Mathf.LerpUnclamped(textInX, textHoldX, EaseOut((t - TextIn0) / (TextIn1 - TextIn0)));
                else if (t < Exit0) tx = textHoldX - W * 0.02f * ((t - TextIn1) / (Exit0 - TextIn1));
                else tx = Mathf.LerpUnclamped(textHoldX - W * 0.02f, textInX, EaseIn(Mathf.Clamp01((t - Exit0) / (Exit1 - Exit0))));
                textBox.anchoredPosition = new Vector2(tx, 0);
                float bw = barW * EaseOut(Mathf.Clamp01((t - TextIn1 + 0.08f) / 0.2f));
                barRt.sizeDelta = new Vector2(bw, 4f);

                // speed lines race right to left and wrap
                float span = bandW + W * 0.6f;
                for (int i = 0; i < LineCount; i++)
                {
                    if (lines[i] == null) continue;
                    float p = LinePhase[i] + t * LineSpeed[i] * (W / span);
                    p -= Mathf.Floor(p);
                    lines[i].anchoredPosition = new Vector2(span * 0.5f - p * span, LineY[i] * bandH);
                }

                // quick fade at the end
                group.alpha = t < Fade0 ? 1f : 1f - Mathf.Clamp01((t - Fade0) / (Total - Fade0));
                yield return null;
            }
            Clear();
        }

        static float EaseOut(float x) { x = Mathf.Clamp01(x); float u = 1f - x; return 1f - u * u * u; }
        static float EaseIn(float x) { x = Mathf.Clamp01(x); return x * x * x; }
        static float BackOut(float x)
        {
            x = Mathf.Clamp01(x);
            const float c1 = 1.9f, c3 = c1 + 1f;
            float u = x - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
