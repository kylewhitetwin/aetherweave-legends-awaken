using System.Collections;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Ultimate banner of the HD-2D battle stage (Kyle, 1 Jan 2027, with the videos off: he chose B). A slanted band in the
    /// hero's element colour snaps open across the screen, his emblem opens on it, and his full-body art sweeps in from the left, half out
    /// over the top edge with a light round him, while leaves (or flames, drops, sparks, threads) blow past. The Ultimate's name slides in on
    /// the right. Fast in, slow drift, shoots out right. About 1.45 s at 1x speed.
    /// Runs on unscaled time (hit-stop doesn't freeze it); durations divide by the battle speed.
    /// Everything is built under one node on the hud and destroyed when it ends (or on Clear).</summary>
    public class StageCutIn
    {
        // ------------------------------------------------------------------ timeline (seconds at 1x)
        const float Total = 1.46f;
        const float FlashEnd = 0.10f;
        const float OpenEnd = 0.13f;
        const float ArtIn0 = 0.03f, ArtIn1 = 0.27f;
        const float EmblemIn0 = 0.10f, EmblemIn1 = 0.40f;
        const float TextIn0 = 0.14f, TextIn1 = 0.36f;
        const float Exit0 = 1.14f, Exit1 = 1.34f;
        const float Close0 = 1.28f, Close1 = 1.42f;
        const float Fade0 = 1.32f;

        const float Tilt = -8f;            // band rotation, degrees
        const float BandFrac = 0.46f;      // band height as a share of the screen height
        const float ArtTall = 2.05f;       // his art's height, in band heights
        const int LineCount = 14, BitCount = 16;

        /// <summary>Who needs a nudge in the frame: across (of the width), up (of the band), size. From a sheet of all 44 (1 Jan 2027).</summary>
        [NoAutoStaticsCleanup] static readonly Dictionary<string, Vector3> Frames = new Dictionary<string, Vector3>
        {
            { "cuica", new Vector3(0f, 0.05f, 1.14f) }, { "pizo", new Vector3(0.01f, 0.10f, 1.04f) }, { "kesh", new Vector3(0f, 0.02f, 1.07f) }, { "tzayul", new Vector3(0f, 0.01f, 1.06f) },
            { "ari", new Vector3(-0.01f, 0f, 1f) }, { "reyn", new Vector3(0f, 0f, 1.04f) }, { "griff", new Vector3(0f, 0f, 1.05f) },
        };

        // cells of tex_fx_elements that blow past, by element (Ember, Verdant, Tide, Solar, Arcane)
        [NoAutoStaticsCleanup] static readonly int[][] Bits = { new[] { 0, 1, 2 }, new[] { 9, 10, 21 }, new[] { 5, 5, 6 }, new[] { 22, 13, 22 }, new[] { 15, 15, 22 } };

        struct Line { public RectTransform rt; public float y, speed, phase; }
        struct Bit { public RectTransform rt; public Image img; public float phase, speed, y, rot, spin; public int cell; }

        readonly RectTransform hud;
        RectTransform root;
        Material glowMat;
        readonly Line[] lines = new Line[LineCount];
        readonly Bit[] bits = new Bit[BitCount];

        public StageCutIn(RectTransform hud) { this.hud = hud; }

        /// <summary>Removes anything left on screen (closing the screen mid-cut-in). Safe to call any time.</summary>
        public void Clear()
        {
            if (root != null) Object.Destroy(root.gameObject);
            if (glowMat != null) Object.Destroy(glowMat);
            root = null; glowMat = null;
            System.Array.Clear(lines, 0, LineCount); System.Array.Clear(bits, 0, BitCount);
        }

        [AutoStaticsCleanup] static readonly Dictionary<int, Sprite> cells = new Dictionary<int, Sprite>();
        /// <summary>One picture of the Ultimate sheet (4 x 4) or, with small, of the effects sheet (8 x 8).</summary>
        static Sprite Cell(int cell, bool small)
        {
            int key = small ? 1000 + cell : cell; Sprite s; if (cells.TryGetValue(key, out s) && s != null) return s;
            var t = CityTex.Load(small ? "fx_elements" : "fx_ultimate"); if (t == null) return null;
            float q = t.width / (small ? 8f : 4f); int col = small ? cell % 4 + cell / 32 * 4 : cell % 4, row = small ? cell % 32 / 4 : cell / 4;
            s = Sprite.Create(t, new Rect(col * q + 2, t.height - (row + 1) * q + 2, q - 4, q - 4), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect); cells[key] = s; return s;
        }

        static float Rnd(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        static RectTransform Centre(RectTransform rt, Vector2 at, Vector2 size) { return UI.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, size); }
        static Image Plain(Transform parent, Color c, Sprite s, string name) { var i = UI.Image(parent, c, s, name); i.type = Image.Type.Simple; i.raycastTarget = false; return i; }

        /// <summary>Plays the banner and returns when it's done. art = the hero's full-body sprite (null: the fallback sprite is shown whole
        /// instead); tint multiplies the art; id finds his nudge in the frame; speed() = battle speed.</summary>
        public IEnumerator Play(string id, Sprite art, Sprite fallback, Color tint, string heroName, string ultName, Element element, Emblem emblem, System.Func<float> speed)
        {
            Clear();
            if (hud == null) yield break;

            // ---------------------------------------------------------- sizes (canvas units)
            float W = hud.rect.width, H = hud.rect.height;
            if (W < 10f || H < 10f) { W = 1920f; H = 1080f; }
            float S = H / 1080f, bandH = H * BandFrac, bandW = W * 1.35f;   // full width plus overhang at the slanted ends
            Color col = ElementInfo.Color(element), bright = Color.Lerp(col, Color.white, 0.35f);
            Color paint = element == Element.Solar ? (Color)new Color32(226, 132, 30, 255) : col;   // a darkened yellow turns olive: amber stays warm
            Color deep = Color.Lerp(paint, new Color(0.024f, 0.031f, 0.047f), 0.78f), mid = Color.Lerp(paint, new Color(0.04f, 0.047f, 0.063f), 0.34f);
            var rng = new System.Random(7);
            Vector3 fr; if (id == null || !Frames.TryGetValue(id, out fr)) fr = new Vector3(0f, 0f, 1f);

            // ---------------------------------------------------------- build
            root = UI.Fill(UI.Node("StageCutIn", hud));
            root.SetAsLastSibling();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;

            var band = Centre(UI.Node("Band", root), Vector2.zero, new Vector2(bandW, bandH));
            band.localEulerAngles = new Vector3(0, 0, Tilt);
            band.localScale = new Vector3(1, 0, 1);

            // soft colour spilling past each edge
            for (int i = 0; i < 2; i++) UI.Place(Plain(band, new Color(col.r, col.g, col.b, 0.6f), UI.Soft, "Glow").rectTransform, new Vector2(0.5f, i), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, 90f * S));

            // the painted body (stencil Mask, not RectMask2D: RectMask2D clips to the axis-aligned box of a rotated rect)
            deep.a = 0.97f; var ink = Plain(band, deep, UI.White, "Body"); UI.Fill(ink.rectTransform);
            ink.gameObject.AddComponent<Mask>().showMaskGraphic = true; var body = ink.rectTransform;
            Centre(Plain(body, mid, UI.Soft, "Wash").rectTransform, new Vector2(-W * 0.2f, 0), new Vector2(W * 1.5f, bandH * 3.4f));
            var halo = Centre(Plain(body, new Color(bright.r, bright.g, bright.b, 0.28f), UI.Soft, "Halo").rectTransform, Vector2.zero, new Vector2(W * 0.55f, bandH * 1.5f));
            var sign = Plain(body, new Color(1, 1, 1, 0), Cell((int)emblem, false), "Emblem"); var signRt = Centre(sign.rectTransform, Vector2.zero, Vector2.one * bandH * 1.82f); bool still = emblem == Emblem.Tree;
            for (int i = 0; i < LineCount; i++)
            {
                float th = rng.Next(4) == 0 ? 6f : Rnd(rng, 2f, 4f);
                lines[i] = new Line { rt = Centre(Plain(body, new Color(bright.r, bright.g, bright.b, Rnd(rng, 0.12f, 0.34f)), UI.White, "Speed").rectTransform, Vector2.zero, new Vector2(W * Rnd(rng, 0.12f, 0.5f), th * S)), y = Rnd(rng, -0.46f, 0.46f) * bandH, speed = Rnd(rng, 2.4f, 4.6f), phase = Rnd(rng, 0f, 1f) };
            }
            for (int i = 0; i < 2; i++)
            {
                UI.Place(Plain(band, bright, UI.White, "Edge").rectTransform, new Vector2(0.5f, i), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, 8f * S));
                UI.Place(Plain(band, new Color(1f, 0.886f, 0.55f, 0.6f), UI.White, "Gold").rectTransform, new Vector2(0.5f, i), new Vector2(0.5f, 0.5f), new Vector2(0, (i == 0 ? 17f : -17f) * S), new Vector2(bandW, 2.5f * S));
            }

            // the hero, upright in the slanted band: cut by the bottom edge only, so his head and shoulders stand out over the top
            var open = Plain(band, Color.white, UI.White, "Window"); UI.Place(open.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(bandW, bandH * 2.4f));
            open.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Sprite pic = art != null ? art : fallback; RectTransform artRt = null; float artY = 0f;
            if (pic != null)
            {
                float aspect = pic.rect.height > 1f ? pic.rect.width / pic.rect.height : 1f, artH = art != null ? bandH * ArtTall * fr.z : bandH * 1.35f;
                artY = (art != null ? bandH * (0.78f + fr.y) - artH * 0.47f : bandH * 0.16f) - bandH * 0.7f;   // from the window's middle
                artRt = Centre(UI.Node("Hero", open.rectTransform), new Vector2(-W, artY), new Vector2(artH * aspect, artH)); artRt.localEulerAngles = new Vector3(0, 0, -Tilt);
                var sh = Shader.Find("Aetherweave/ArtGlowUI");
                if (sh != null && art != null)
                {
                    glowMat = new Material(sh); glowMat.SetFloat("_Spread", 0.010f);
                    var g = Plain(artRt, new Color(bright.r, bright.g, bright.b, 0.9f), pic, "Light"); g.material = glowMat; UI.Fill(g.rectTransform);
                }
                var a = Plain(artRt, tint, pic, "Art"); UI.Fill(a.rectTransform);
            }
            UI.Place(Plain(band, bright, UI.White, "EdgeFront").rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, 8f * S));   // the bottom edge runs in front of him

            // what blows past: leaves, flames, drops, sparks or threads
            var kinds = Bits[Mathf.Clamp((int)element, 0, Bits.Length - 1)]; rng = new System.Random(11);
            for (int i = 0; i < BitCount; i++)
            {
                int cell = kinds[i % 3]; var im = Plain(band, new Color(1, 1, 1, 0), Cell(cell, true), "Bit");
                bits[i] = new Bit { img = im, cell = cell, rt = Centre(im.rectTransform, Vector2.zero, Vector2.one * Rnd(rng, 44f, 118f) * S), phase = Rnd(rng, 0f, 1f), speed = Rnd(rng, 0.55f, 1.1f), y = Rnd(rng, -0.62f, 0.75f), rot = Rnd(rng, 0f, 360f), spin = Rnd(rng, -220f, 220f) };
            }

            // names on the right half
            var textBox = UI.Place(UI.Node("Names", band), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(W * 1.2f, 0), new Vector2(W * 0.43f, bandH));
            var ult = UI.Text(textBox, ultName ?? "", 86, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(ult.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, -8f * S), new Vector2(W * 0.43f, 116f * S));
            ult.horizontalOverflow = HorizontalWrapMode.Wrap; ult.resizeTextForBestFit = true; ult.resizeTextMaxSize = Mathf.RoundToInt(86f * S); ult.resizeTextMinSize = 30;
            UI.Outline(ult, new Color(0.12f, 0.06f, 0.02f, 0.95f), 4f); UI.Shadow(ult, 5f);
            var who = UI.Text(textBox, heroName ?? "", Mathf.RoundToInt(40f * S), bright, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Place(who.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(6f * S, 56f * S), new Vector2(W * 0.43f, 54f * S));
            who.horizontalOverflow = HorizontalWrapMode.Overflow; who.verticalOverflow = VerticalWrapMode.Overflow; UI.Outline(who, new Color(0, 0, 0, 0.9f), 3f);
            var barRt = UI.Place(Plain(textBox, bright, UI.White, "Underline").rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f * S, -72f * S), new Vector2(0f, 5f * S));

            var flash = Plain(root, new Color(1, 1, 1, 0.5f), UI.White, "Flash"); UI.Fill(flash.rectTransform);

            // ---------------------------------------------------------- animate
            const float HoldX = -0.20f, Drift = 0.04f;
            float t = 0f, span = bandW + W * 0.6f;
            while (t < Total)
            {
                if (root == null) yield break;   // cleared mid-play
                float s = speed != null ? speed() : 1f;
                if (s < 0.25f) s = 0.25f;
                t += Time.unscaledDeltaTime * s;
                flash.color = new Color(1, 1, 1, 0.5f * (1f - Mathf.Clamp01(t / FlashEnd)));
                band.localScale = new Vector3(1, t < OpenEnd ? BackOut(t / OpenEnd) : t < Close0 ? 1f : 1f - EaseIn((t - Close0) / (Close1 - Close0)), 1);

                // the hero: fast in, slow drift, shoots out
                float x = t < ArtIn1 ? Mathf.LerpUnclamped(-0.85f, HoldX, EaseOut((t - ArtIn0) / (ArtIn1 - ArtIn0))) : t < Exit0 ? HoldX + Drift * ((t - ArtIn1) / (Exit0 - ArtIn1)) : Mathf.LerpUnclamped(HoldX + Drift, 0.95f, EaseIn((t - Exit0) / (Exit1 - Exit0)));
                if (artRt != null) artRt.anchoredPosition = new Vector2((x + fr.x) * W, artY);
                halo.anchoredPosition = new Vector2(x * W, 0f);

                // his emblem opens behind him and turns
                float k = EaseOut((t - EmblemIn0) / (EmblemIn1 - EmblemIn0)); float z = (0.5f + 1.32f * k) / 1.82f;
                signRt.localScale = new Vector3(z, z, 1f); signRt.anchoredPosition = new Vector2((x * 0.35f - 0.13f) * W, -bandH * 0.02f); signRt.localEulerAngles = new Vector3(0, 0, still ? 0f : 25f - 28f * t); sign.color = new Color(1, 1, 1, 0.62f * k);

                float tx = t < TextIn1 ? Mathf.LerpUnclamped(0.55f, 0.045f, EaseOut((t - TextIn0) / (TextIn1 - TextIn0))) : t < Exit0 ? 0.045f - 0.02f * ((t - TextIn1) / (Exit0 - TextIn1)) : Mathf.LerpUnclamped(0.025f, 0.625f, EaseIn((t - Exit0) / (Exit1 - Exit0)));
                textBox.anchoredPosition = new Vector2(tx * W, 0);
                barRt.sizeDelta = new Vector2(W * 0.38f * EaseOut((t - TextIn1 + 0.08f) / 0.2f), 5f * S);

                for (int i = 0; i < LineCount; i++) if (lines[i].rt != null) { float p = Mathf.Repeat(lines[i].phase + t * lines[i].speed * (W / span), 1f); lines[i].rt.anchoredPosition = new Vector2(span * 0.5f - p * span, lines[i].y); }
                float show = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((Total - 0.16f - t) / 0.15f);
                for (int i = 0; i < BitCount; i++)
                {
                    var b = bits[i]; if (b.rt == null) continue;
                    float p = Mathf.Repeat(b.phase + t * b.speed, 1f), bx = (0.62f - 1.3f * p) * W, by = (b.y + 0.10f * Mathf.Sin(p * 9f + i)) * bandH;
                    bool clear = !(Mathf.Abs(bx - x * W) < W * 0.085f && by > -0.05f * bandH) && !(bx > W * 0.02f && Mathf.Abs(by) < bandH * 0.27f);   // never over his face or the name
                    b.rt.anchoredPosition = new Vector2(bx, by);
                    b.rt.localEulerAngles = new Vector3(0, 0, element == Element.Ember ? 8f + 15f * Mathf.Sin(p * 20f + i) : b.cell == 13 || b.cell == 15 || b.cell == 5 ? 180f : b.rot + b.spin * t);
                    b.img.color = new Color(1, 1, 1, Mathf.MoveTowards(b.img.color.a, clear ? show * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1f, p * 1.02f)), 0.4f) : 0f, Time.unscaledDeltaTime * s * 9f));
                }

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
