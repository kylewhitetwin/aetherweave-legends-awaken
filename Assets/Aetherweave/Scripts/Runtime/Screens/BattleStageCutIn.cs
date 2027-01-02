using System.Collections;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Ultimate banner of the HD-2D battle stage (Kyle, 1 Jan 2027, with the videos off: B, then "more final and polished").
    /// A slanted band of painted plaster between two strips of the game's carved gold snaps open; a carved sun-stone turns into place with
    /// the hero's emblem glowing in it, and his full-body art sweeps in and stands half out over the top edge. The Ultimate's name stamps in,
    /// a glint runs along the gold, and the whole thing bursts into his leaves (flames, drops, sparks, threads) as he shoots out to the right.
    /// The battle's buttons and bars are hidden while it is up. About 1.4 s at 1x speed; the burst is still clearing as the attack begins.
    /// Runs on unscaled time (hit-stop doesn't freeze it); durations divide by the battle speed.
    /// Everything is built under one node on the hud and destroyed when it ends (or on Clear). Its painted parts come from
    /// Tools/art/banner/bake_banner.py; Tools/art/banner/film_banner.py draws the same thing outside Unity (keep the two alike).</summary>
    public class StageCutIn
    {
        // ------------------------------------------------------------------ timeline (seconds at 1x)
        const float FlashEnd = 0.10f, HudOut = 0.10f, OpenEnd = 0.13f;
        const float ArtIn0 = 0.03f, ArtIn1 = 0.27f;
        const float RingIn0 = 0.06f, RingIn1 = 0.42f;
        const float Stamp0 = 0.26f, Stamp1 = 0.38f;      // the Ultimate's name lands
        const float WhoIn0 = 0.34f, WhoIn1 = 0.52f;
        const float Glint0 = 0.44f, Glint1 = 0.98f;
        const float Exit0 = 1.16f, Exit1 = 1.34f;        // he shoots out; the burst
        const float Close0 = 1.19f, Close1 = 1.33f;
        const float Hand = 1.36f;                        // the fight goes on from here
        const float Total = 1.66f;                       // the last of the burst is gone

        const float Tilt = -8f;            // band rotation, degrees
        const float BandFrac = 0.46f;      // band height as a share of the screen height
        const float ArtTall = 2.08f;       // his art's height, in band heights
        const float HomeX = -0.20f, Drift = 0.035f, NameX = 0.055f, NameW = 0.415f;
        const int LineCount = 12, BitCount = 15, NearCount = 5, BurstCount = 30, DustCount = 34;

        /// <summary>Who needs a nudge in the frame: across (of the width), up (of the band), size. From a sheet of all 44 (1 Jan 2027).</summary>
        [NoAutoStaticsCleanup] static readonly Dictionary<string, Vector3> Frames = new Dictionary<string, Vector3>
        {
            { "cuica", new Vector3(0f, 0.05f, 1.14f) }, { "pizo", new Vector3(-0.045f, 0.10f, 1f) }, { "kesh", new Vector3(0f, 0.02f, 1.07f) }, { "tzayul", new Vector3(0f, 0.01f, 1.06f) },
            { "ari", new Vector3(-0.01f, 0f, 1f) }, { "reyn", new Vector3(0f, 0f, 1.04f) }, { "griff", new Vector3(0f, 0f, 1.05f) },
        };

        // cells of tex_fx_elements that blow past, by element (Ember, Verdant, Tide, Solar, Arcane)
        [NoAutoStaticsCleanup] static readonly int[][] Bits = { new[] { 0, 1, 2 }, new[] { 9, 10, 21 }, new[] { 5, 5, 6 }, new[] { 22, 13, 22 }, new[] { 15, 15, 22 } };

        struct Line { public RectTransform rt; public float y, speed, phase; }
        struct Bit { public RectTransform rt; public Image img; public float phase, speed, y, rot, spin, x, vx, vy, life; public int cell; }

        readonly RectTransform hud;
        RectTransform root;
        readonly List<Material> mats = new List<Material>();
        readonly List<CanvasGroup> hidden = new List<CanvasGroup>();
        readonly Line[] lines = new Line[LineCount];
        readonly Bit[] bits = new Bit[BitCount], near = new Bit[NearCount], burst = new Bit[BurstCount], dust = new Bit[DustCount];
        int run;   // which showing this is: the tail of an old one stops when a new one starts

        public StageCutIn(RectTransform hud) { this.hud = hud; }

        /// <summary>Removes anything left on screen (closing the screen mid-cut-in) and brings the battle's buttons back. Safe to call any time.</summary>
        public void Clear()
        {
            run++;
            if (root != null) Object.Destroy(root.gameObject);
            root = null;
            foreach (var m in mats) if (m != null) Object.Destroy(m);
            mats.Clear();
            ShowHud(1f); hidden.Clear();
            System.Array.Clear(lines, 0, LineCount); System.Array.Clear(bits, 0, BitCount); System.Array.Clear(near, 0, NearCount); System.Array.Clear(burst, 0, BurstCount); System.Array.Clear(dust, 0, DustCount);
        }

        /// <summary>The battle's buttons, bars and floating words: everything else on the same page. What fades itself is left alone.</summary>
        void FindHud()
        {
            hidden.Clear();
            foreach (Transform c in hud)
            {
                if (c == root) continue;
                var g = c.GetComponent<CanvasGroup>();
                if (g != null && c.name != "StageHud") continue;
                if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
                hidden.Add(g);
            }
        }
        void ShowHud(float a) { foreach (var g in hidden) if (g != null) g.alpha = a; }

        [AutoStaticsCleanup] static readonly Dictionary<int, Sprite> cells = new Dictionary<int, Sprite>();
        [AutoStaticsCleanup] static readonly Dictionary<string, Sprite> parts = new Dictionary<string, Sprite>();
        /// <summary>One picture of the Ultimate sheet (4 x 4) or, with small, of the effects sheet (8 x 8).</summary>
        static Sprite Cell(int cell, bool small)
        {
            int key = small ? 1000 + cell : cell; Sprite s; if (cells.TryGetValue(key, out s) && s != null) return s;
            var t = CityTex.Load(small ? "fx_elements" : "fx_ultimate"); if (t == null) return null;
            float q = t.width / (small ? 8f : 4f); int col = small ? cell % 4 + cell / 32 * 4 : cell % 4, row = small ? cell % 32 / 4 : cell / 4;
            s = Sprite.Create(t, new Rect(col * q + 2, t.height - (row + 1) * q + 2, q - 4, q - 4), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect); cells[key] = s; return s;
        }
        static Sprite Part(string name)
        {
            Sprite s; if (parts.TryGetValue(name, out s) && s != null) return s;
            s = Resources.Load<Sprite>("BattleHud/" + name); parts[name] = s; return s;
        }
        /// <summary>The big soft bit that passes close to you, one to an element.</summary>
        static Sprite Near(int element)
        {
            int key = 2000 + element; Sprite s; if (cells.TryGetValue(key, out s) && s != null) return s;
            var all = Part("banner_near"); if (all == null) return null;
            float q = all.texture.width / 5f;
            s = Sprite.Create(all.texture, new Rect(element * q + 1, 1, q - 2, all.texture.height - 2), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect); cells[key] = s; return s;
        }

        static float Rnd(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        static RectTransform Centre(RectTransform rt, Vector2 at, Vector2 size) { return UI.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, size); }
        static Image Plain(Transform parent, Color c, Sprite s, string name) { var i = UI.Image(parent, c, s, name); i.type = Image.Type.Simple; i.raycastTarget = false; return i; }
        static Color Mix(Color a, Color b, float k, float alpha = 1f) { var c = Color.Lerp(a, b, k); c.a = alpha; return c; }
        static Color A(Color c, float a) { c.a = a; return c; }
        Material Mat(string shader) { var sh = Shader.Find("Aetherweave/" + shader); if (sh == null) return null; var m = new Material(sh); mats.Add(m); return m; }

        static Text Label(Transform parent, string s, float size, Color c, bool heavy)
        {
            var t = UI.Text(parent, s ?? "", 60, c, TextAnchor.LowerLeft, true, heavy ? FontStyle.Bold : FontStyle.Normal);
            var g = t.GetComponent<GrowText>(); if (g != null) Object.Destroy(g);   // the banner sizes its own words
            t.fontSize = Mathf.Max(10, Mathf.RoundToInt(size)); t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
        /// <summary>Makes a line just small enough to fit.</summary>
        static void Fit(Text t, float width) { float w = t.preferredWidth; if (w > width && w > 1f) t.fontSize = Mathf.Max(10, Mathf.FloorToInt(t.fontSize * width / w)); }

        /// <summary>Plays the banner and returns when the attack should begin (the burst clears by itself). art = the hero's full-body sprite
        /// (null: the fallback sprite is shown whole instead); tint multiplies the art; id finds his nudge in the frame; fiveStar adds gold
        /// dust in the light; speed() = battle speed; burstSound is called as it bursts.</summary>
        public IEnumerator Play(string id, Sprite art, Sprite fallback, Color tint, string heroName, string title, string ultName, Element element, Emblem emblem, bool fiveStar, System.Func<float> speed, System.Action burstSound = null)
        {
            Clear();
            if (hud == null) yield break;
            int me = run;

            // ---------------------------------------------------------- sizes (canvas units) and colours
            float W = hud.rect.width, H = hud.rect.height;
            if (W < 10f || H < 10f) { W = 1920f; H = 1080f; }
            float S = H / 1080f, bandH = H * BandFrac, bandW = W * 1.35f;   // full width plus overhang at the slanted ends
            int el = Mathf.Clamp((int)element, 0, Bits.Length - 1);
            Color col = ElementInfo.Color(element), bright = Color.Lerp(col, Color.white, 0.35f), ink = new Color(0.016f, 0.031f, 0.039f);
            Color paint = element == Element.Solar ? (Color)new Color32(226, 132, 30, 255) : col;   // a darkened yellow turns olive: amber stays warm
            var rng = new System.Random(7);
            Vector3 fr; if (id == null || !Frames.TryGetValue(id, out fr)) fr = new Vector3(0f, 0f, 1f);

            // ---------------------------------------------------------- build
            root = UI.Fill(UI.Node("StageCutIn", hud));
            root.SetAsLastSibling();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;
            FindHud();

            var gold = Mat("BannerGoldUI"); if (gold != null) { gold.SetColor("_Gem", col); gold.SetFloat("_GlintW", 70f * S); }
            var shiny = new List<Image>();   // gold inside a mask draws with its own copy of the material

            var dim = Plain(root, Mix(paint, Color.black, 0.90f, 0f), Part("banner_dim"), "Dim"); UI.Fill(dim.rectTransform, -4, -4, -4, -4);

            var band = Centre(UI.Node("Band", root), Vector2.zero, new Vector2(bandW, bandH));
            band.localEulerAngles = new Vector3(0, 0, Tilt);
            band.localScale = new Vector3(1, 0, 1);

            // its shadow on the fight, and his colour spilling past each edge
            for (int i = 0; i < 2; i++) UI.Place(Plain(band, new Color(0, 0, 0, 0.8f), UI.Soft, "Shadow").rectTransform, new Vector2(0.5f, i), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f * S), new Vector2(bandW * 1.2f, 190f * S));
            for (int i = 0; i < 2; i++) UI.Place(Plain(band, A(col, 0.55f), UI.Soft, "Glow").rectTransform, new Vector2(0.5f, i), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, 150f * S));

            // the painted body (stencil Mask, not RectMask2D: RectMask2D clips to the axis-aligned box of a rotated rect)
            var plaster = Part("banner_body");
            var bodyImg = Plain(band, plaster != null ? paint : Mix(paint, ink, 0.6f), plaster != null ? plaster : UI.White, "Body"); UI.Fill(bodyImg.rectTransform);
            bodyImg.gameObject.AddComponent<Mask>().showMaskGraphic = true; var body = bodyImg.rectTransform;
            var lightImg = Plain(body, Mix(paint, Color.white, 0.50f, 0f), Part("banner_light"), "Rays"); UI.Fill(lightImg.rectTransform);

            // the sun-stone: dark inside, his emblem glowing in it, the carved ring round it
            float big = bandH * 1.72f; var stone = Centre(UI.Node("SunStone", body), new Vector2(HomeX * W, 0f), Vector2.one * big);
            Centre(Plain(stone, A(bright, 0.55f), UI.Soft, "Halo").rectTransform, Vector2.zero, Vector2.one * big * 1.5f);
            Centre(Plain(stone, Mix(paint, ink, 0.86f, 0.98f), Part("banner_disc"), "Disc").rectTransform, Vector2.zero, Vector2.one * big * 0.83f);
            Centre(Plain(stone, A(bright, 0.34f), UI.Soft, "Ember").rectTransform, Vector2.zero, Vector2.one * big * 0.86f);
            var sign = Plain(stone, A(Mix(col, new Color(1f, 0.94f, 0.78f), 0.45f), 0.52f), Cell((int)emblem, false), "Emblem"); var signRt = Centre(sign.rectTransform, Vector2.zero, Vector2.one * big * 0.80f); bool still = emblem == Emblem.Tree;
            var ring = Plain(stone, Color.white, Part("hud_rim_ready"), "Ring"); if (gold != null) ring.material = gold; var ringRt = Centre(ring.rectTransform, Vector2.zero, Vector2.one * big); shiny.Add(ring);

            for (int i = 0; i < LineCount; i++)
            {
                float th = Rnd(rng, 5f, 16f);
                lines[i] = new Line { rt = Centre(Plain(body, Mix(col, Color.white, 0.7f, Rnd(rng, 0.20f, 0.50f)), UI.Soft, "Speed").rectTransform, Vector2.zero, new Vector2(W * Rnd(rng, 0.30f, 0.85f), th * S)), y = Rnd(rng, -0.40f, 0.40f) * bandH, speed = Rnd(rng, 2.4f, 4.6f), phase = Rnd(rng, 0f, 1f) };
            }
            Centre(Plain(body, new Color(0, 0, 0, 0.85f), UI.Soft, "NameShade").rectTransform, new Vector2(W * 0.27f, -4f * S), new Vector2(W * 0.90f, bandH * 1.05f));

            Edge(band, 1, bandW, S, gold);

            // the hero, upright in the slanted band: cut by the bottom edge only, so his head and shoulders stand out over the top
            var open = Plain(band, Color.white, UI.White, "Window"); UI.Place(open.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(bandW, bandH * 2.4f));
            open.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Sprite pic = art != null ? art : fallback; RectTransform artRt = null; float artY = 0f;
            if (pic != null)
            {
                float aspect = pic.rect.height > 1f ? pic.rect.width / pic.rect.height : 1f, artH = art != null ? bandH * ArtTall * fr.z : bandH * 1.35f;
                artY = (art != null ? bandH * (0.78f + fr.y) - artH * 0.47f : bandH * 0.16f) - bandH * 0.7f;   // from the window's middle
                artRt = Centre(UI.Node("Hero", open.rectTransform), new Vector2(-W, artY), new Vector2(artH * aspect, artH)); artRt.localEulerAngles = new Vector3(0, 0, -Tilt);
                if (art != null)
                {
                    var soft = Mat("ArtGlowUI"); var lit = Mat("ArtGlowUI");
                    if (soft != null)
                    {
                        soft.SetFloat("_Spread", 0.013f); var d = Plain(artRt, new Color(0, 0, 0, 0.72f), pic, "Shadow"); d.material = soft; UI.Fill(d.rectTransform); d.rectTransform.anchoredPosition = new Vector2(20f * S, -16f * S);
                        lit.SetFloat("_Spread", 0.006f); var g = Plain(artRt, Mix(col, Color.white, 0.45f, 0.46f), pic, "Light"); g.material = lit; UI.Fill(g.rectTransform); g.rectTransform.anchoredPosition = new Vector2(-3f * S, 3f * S);
                    }
                }
                var a = Plain(artRt, tint, pic, "Art"); UI.Fill(a.rectTransform);
                var heroMat = art != null ? Mat("BannerHeroUI") : null;
                if (heroMat != null) { heroMat.SetColor("_Rim", Mix(col, Color.white, 0.55f)); heroMat.SetColor("_Deep", Mix(paint, ink, 0.72f)); heroMat.SetFloat("_Spread", 0.008f); a.material = heroMat; }
            }
            Edge(band, 0, bandW, S, gold);   // the bottom edge runs in front of him

            // what blows past: leaves, flames, drops, sparks or threads; a few pass close to you, out of focus
            var kinds = Bits[el]; rng = new System.Random(11);
            for (int i = 0; i < BitCount; i++)
            {
                int cell = kinds[i % 3]; var im = Plain(band, new Color(1, 1, 1, 0), Cell(cell, true), "Bit");
                bits[i] = new Bit { img = im, cell = cell, rt = Centre(im.rectTransform, Vector2.zero, Vector2.one * Rnd(rng, 40f, 108f) * S), phase = Rnd(rng, 0f, 1f), speed = Rnd(rng, 0.45f, 0.95f), y = Rnd(rng, -0.62f, 0.75f), rot = Rnd(rng, 0f, 360f), spin = Rnd(rng, -220f, 220f) };
            }
            if (fiveStar)
                for (int i = 0; i < DustCount; i++)
                {
                    var im = Plain(band, new Color(1f, 0.84f, 0.45f, 0f), UI.Soft, "Dust"); float z = Rnd(rng, 10f, 34f) * (i % 7 == 0 ? 1.8f : 1f);
                    dust[i] = new Bit { img = im, rt = Centre(im.rectTransform, Vector2.zero, Vector2.one * z * S), x = (Rnd(rng, -0.62f, 0.30f) + Rnd(rng, -0.25f, 0.25f)) * W, y = Rnd(rng, -0.55f, 0.85f) * bandH, vx = Rnd(rng, -60f, -15f) * S, vy = Rnd(rng, 12f, 60f) * S, phase = Rnd(rng, 0f, 6.3f), speed = Rnd(rng, 4f, 9f) };
                }
            for (int i = 0; i < NearCount; i++)
            {
                var im = Plain(band, new Color(1, 1, 1, 0), Near(el), "Near"); float z = Rnd(rng, 190f, 300f) * (el >= 3 ? 1.9f : 1f);
                near[i] = new Bit { img = im, rt = Centre(im.rectTransform, Vector2.zero, Vector2.one * z * S), phase = i * 0.2f + Rnd(rng, 0f, 0.1f), speed = Rnd(rng, 1.0f, 1.5f), y = (i % 2 == 0 ? 0.72f : -0.64f) + Rnd(rng, -0.06f, 0.06f), rot = el == 0 ? 8f : el == 2 ? 180f : el >= 3 ? 0f : Rnd(rng, 0f, 360f), spin = el == 1 ? Rnd(rng, -120f, 120f) : 0f };
            }

            // the names on the right half
            var names = Centre(UI.Node("Names", band), new Vector2(NameX * W, 0f), Vector2.zero);
            float wide = W * NameW;
            var ult = Label(names, ultName, 92f * S, Color.white, true); ult.alignment = TextAnchor.MiddleCenter; Fit(ult, wide);
            float size = ult.fontSize, ultW = Mathf.Min(wide, ult.preferredWidth); Object.Destroy(ult.gameObject);
            var stamp = Centre(UI.Node("Ultimate", names), new Vector2(ultW * 0.5f, -12f * S), new Vector2(ultW, size * 1.4f)); stamp.localScale = Vector3.zero;
            var back = Label(stamp, ultName, size, new Color(0.227f, 0.102f, 0.031f), true); back.alignment = TextAnchor.MiddleCenter; UI.Fill(back.rectTransform); UI.Outline(back, new Color(0.16f, 0.07f, 0.02f, 1f), 4f * S); UI.Shadow(back, 9f * S);
            var face = Label(stamp, ultName, size, Color.white, true); face.alignment = TextAnchor.MiddleCenter; UI.Fill(face.rectTransform); face.gameObject.AddComponent<GoldText>(); if (gold != null) face.material = gold;
            var hot = Label(stamp, ultName, size, new Color(1, 1, 1, 0), true); hot.alignment = TextAnchor.MiddleCenter; UI.Fill(hot.rectTransform);   // white-hot as it lands
            var burn = Centre(Plain(names, A(Mix(col, Color.white, 0.6f), 0f), UI.Soft, "Land").rectTransform, new Vector2(ultW * 0.5f, -12f * S), new Vector2(ultW * 1.5f, size * 3.2f)); var burnImg = burn.GetComponent<Image>(); burn.SetAsFirstSibling();

            float top = size * 0.50f + 4f * S, under = -(size * 0.62f + 34f * S);
            var who = Label(names, heroName, 42f * S, new Color(0.965f, 0.98f, 0.965f), true); var whoRt = UI.Place(who.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f * S, top), new Vector2(10f, 50f * S)); UI.Outline(who, Mix(paint, ink, 0.75f, 0.95f), 2.5f * S); UI.Shadow(who, 5f * S);
            float whoW = who.preferredWidth + 24f * S;
            var tag = Label(names, title, 26f * S, Mix(col, Color.white, 0.55f), false); Fit(tag, wide - whoW); var tagRt = UI.Place(tag.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(whoW, top + 6f * S), new Vector2(10f, 50f * S)); UI.Outline(tag, new Color(0.04f, 0.05f, 0.05f, 0.9f), 2f * S);
            var rule = Plain(names, Color.white, Part("banner_line"), "Rule"); if (gold != null) rule.material = gold; var ruleRt = UI.Place(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f * S, under), new Vector2(0f, 8f * S));
            var gem = Plain(names, Color.white, Part("banner_gem"), "Gem"); if (gold != null) gem.material = gold; var gemRt = Centre(gem.rectTransform, new Vector2(-12f * S, under), new Vector2(44f * S, 60f * S));

            // the burst as it goes, unseen until then
            rng = new System.Random(23);
            for (int i = 0; i < BurstCount; i++)
            {
                int cell = kinds[i % 3]; var im = Plain(band, new Color(1, 1, 1, 0), Cell(cell, true), "Burst"); float x = Rnd(rng, -0.58f, 0.52f);
                burst[i] = new Bit { img = im, cell = cell, rt = Centre(im.rectTransform, Vector2.zero, Vector2.one * Rnd(rng, 54f, 170f) * S), x = x * W, y = Rnd(rng, -0.34f, 0.34f) * bandH, vx = Rnd(rng, 0.10f, 0.95f) * W, vy = Rnd(rng, -1.15f, 1.15f) * bandH, rot = Rnd(rng, 0f, 360f), spin = Rnd(rng, -420f, 420f), phase = (x + 0.58f) * 0.06f, life = Rnd(rng, 0.26f, 0.42f) };
            }
            var seam = Plain(band, Mix(col, Color.white, 0.75f, 0f), UI.Soft, "Seam"); var seamRt = Centre(seam.rectTransform, Vector2.zero, new Vector2(bandW, 130f * S));
            var flash = Plain(root, new Color(1, 1, 1, 0.4f), UI.White, "Flash"); UI.Fill(flash.rectTransform);

            // ---------------------------------------------------------- animate
            float t = 0f, span = bandW + W * 0.9f;
            System.Action<float> draw = step =>
            {
                flash.color = new Color(1, 1, 1, 0.4f * (1f - Mathf.Clamp01(t / FlashEnd)));
                float away = Mathf.Clamp01((t - Exit0) / (Hand - Exit0));
                dim.color = A(dim.color, Mathf.Clamp01(t / 0.12f) * (1f - away));
                ShowHud(t < Exit0 ? 1f - Mathf.Clamp01(t / HudOut) : Mathf.Clamp01((t - Close1) / 0.22f));

                float shut = EaseIn((t - Close0) / (Close1 - Close0)), sy = t < OpenEnd ? BackOut(t / OpenEnd) : 1f - shut;
                bool bandOn = t < Close1;
                band.localScale = Vector3.one;   // the burst keeps its shape: only the band itself closes
                foreach (Transform c in band)
                {
                    if (c == seamRt || c.name == "Burst" || c.name == "Names" || c.name == "Bit" || c.name == "Near" || c.name == "Dust") continue;
                    c.gameObject.SetActive(bandOn);
                    c.localScale = new Vector3(1f, sy, 1f);
                    if (c.name == "Edge1" || c.name == "Edge0" || c.name == "Glow" || c.name == "Shadow") { c.localScale = Vector3.one; var rt = (RectTransform)c; float up = c.name == "Edge0" || rt.anchorMin.y < 0.5f ? -0.5f : 0.5f; rt.anchoredPosition = new Vector2(0f, (sy - 1f) * up * bandH + (c.name == "Shadow" ? -12f * S : 0f)); }
                    else if (c.name == "Window") ((RectTransform)c).anchoredPosition = new Vector2(0f, (1f - sy) * 0.5f * bandH);
                }

                // the hero: fast in, slow drift so he never looks frozen, shoots out
                float x = t < ArtIn1 ? Mathf.LerpUnclamped(-0.85f, HomeX, EaseOut((t - ArtIn0) / (ArtIn1 - ArtIn0))) : t < Exit0 ? HomeX + Drift * ((t - ArtIn1) / (Exit0 - ArtIn1)) : Mathf.LerpUnclamped(HomeX + Drift, 0.95f, EaseIn((t - Exit0) / (Exit1 - Exit0)));
                if (artRt != null) { artRt.anchoredPosition = new Vector2((x + fr.x) * W, artY); artRt.localScale = Vector3.one * (1f + 0.025f * Mathf.Clamp01(t / Exit0)); }

                // the sun-stone turns into place, then goes on turning slowly, his emblem the other way
                float k = EaseOut((t - RingIn0) / (RingIn1 - RingIn0));
                stone.localScale = Vector3.one * (0.55f + 0.45f * k); stone.anchoredPosition = new Vector2((HomeX + 0.3f * Drift * Mathf.Clamp01((t - ArtIn1) / (Exit0 - ArtIn1))) * W, 0f);
                ringRt.localEulerAngles = new Vector3(0, 0, 8f + 95f * (1f - k) - 11f * t); signRt.localEulerAngles = new Vector3(0, 0, still ? 0f : 12f + 16f * t);
                lightImg.color = A(lightImg.color, k * (0.90f + 0.10f * Mathf.Sin(t * 7f)));

                // the glint: along the gold and across the name
                float gx = Mathf.LerpUnclamped(-0.62f, 0.70f, (t - Glint0) / (Glint1 - Glint0)) * W;
                if (gold != null) { gold.SetFloat("_GlintX", gx); foreach (var im in shiny) { var m = im.materialForRendering; if (m != null && m != gold) m.SetFloat("_GlintX", gx); } }

                // the Ultimate's name stamps in; who he is follows
                float land = Mathf.Clamp01((t - Stamp0) / (Stamp1 - Stamp0)), press = t < Stamp1 ? Mathf.Lerp(1.55f, 1f, land * land) : 1f - 0.035f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - Stamp1) / 0.10f)), glow = Mathf.Clamp01(1f - (t - Stamp1) / 0.26f);
                float off = t < Exit0 ? 0f : EaseIn((t - Exit0) / 0.16f);
                names.localScale = Vector3.one; names.anchoredPosition = new Vector2((NameX + off * 0.5f - 0.010f * Mathf.Clamp01((t - Stamp1) / (Exit0 - Stamp1))) * W, 0f);
                float inkA = Mathf.Clamp01((t - Stamp0) / 0.05f) * (1f - Mathf.Clamp01((t - Exit0) / 0.14f));
                stamp.localScale = t < Stamp0 ? Vector3.zero : Vector3.one * press; back.color = A(back.color, inkA); face.color = A(Color.white, inkA);
                hot.color = new Color(1f, 0.99f, 0.93f, t < Stamp1 ? inkA : glow * glow * inkA); burnImg.color = A(burnImg.color, t < Stamp1 ? 0f : 0.55f * glow * glow * inkA);
                float w1 = EaseOut((t - WhoIn0) / (WhoIn1 - WhoIn0)), leave = 1f - Mathf.Clamp01((t - Exit0) / 0.14f);
                whoRt.anchoredPosition = new Vector2(4f * S + (1f - w1) * 46f * S, top); who.color = A(who.color, w1 * leave); tagRt.anchoredPosition = new Vector2(whoW + (1f - w1) * 80f * S, top + 6f * S); tag.color = A(tag.color, w1 * leave);
                ruleRt.sizeDelta = new Vector2(W * 0.40f * EaseOut((t - WhoIn0) / 0.24f), 8f * S); rule.color = A(Color.white, leave); gemRt.localScale = Vector3.one * BackOut((t - Stamp1) / 0.16f) * (t < Stamp1 ? 0f : 1f); gem.color = A(Color.white, leave);

                for (int i = 0; i < LineCount; i++) if (lines[i].rt != null) { float p = Mathf.Repeat(lines[i].phase + t * lines[i].speed * (W / span), 1f); lines[i].rt.anchoredPosition = new Vector2(span * 0.5f - p * span, lines[i].y); }
                float show = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((Close1 - t) / 0.14f);
                for (int i = 0; i < BitCount; i++)
                {
                    var b = bits[i]; if (b.rt == null) continue;
                    float p = Mathf.Repeat(b.phase + t * b.speed, 1f), bx = (0.62f - 1.3f * p) * W, by = (b.y + 0.10f * Mathf.Sin(p * 9f + i)) * bandH;
                    bool clear = !(Mathf.Abs(bx - x * W) < W * 0.11f && by > -0.05f * bandH) && !(bx > W * 0.02f && Mathf.Abs(by) < bandH * 0.33f);   // never over his face or the name
                    b.rt.anchoredPosition = new Vector2(bx, by);
                    b.rt.localEulerAngles = new Vector3(0, 0, Lean(el, b.cell, p * 20f + i, b.rot + b.spin * t));
                    b.img.color = new Color(1, 1, 1, Mathf.MoveTowards(b.img.color.a, clear ? show * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1f, p * 1.02f)), 0.4f) : 0f, step * 9f));
                }
                for (int i = 0; i < NearCount; i++)
                {
                    var b = near[i]; if (b.rt == null) continue;
                    float p = Mathf.Repeat(b.phase + t * b.speed, 1f), nx = (0.80f - 1.6f * p) * W, far = b.y > 0f ? Mathf.Clamp01((Mathf.Abs(nx - x * W) - W * 0.12f) / (W * 0.06f)) : 1f;   // thins out over his face
                    b.rt.anchoredPosition = new Vector2(nx, (b.y + 0.05f * Mathf.Sin(p * 6f + i)) * bandH); b.rt.localEulerAngles = new Vector3(0, 0, b.rot + b.spin * t); b.img.color = new Color(1, 1, 1, 0.75f * show * far);
                }
                for (int i = 0; i < DustCount; i++) { var b = dust[i]; if (b.rt == null) continue; b.rt.anchoredPosition = new Vector2(b.x + b.vx * t, b.y + b.vy * t); b.img.color = A(b.img.color, show * (0.55f + 0.45f * Mathf.Sin(b.phase + t * b.speed))); }

                // the burst: it runs along the band with him, and out over the fight
                float e0 = t - Exit0;
                for (int i = 0; i < BurstCount; i++)
                {
                    var b = burst[i]; if (b.rt == null) continue;
                    float q = (e0 - b.phase) / b.life; if (q <= 0f || q >= 1f) { b.img.color = new Color(1, 1, 1, 0); continue; }
                    float o = 1f - (1f - q) * (1f - q);
                    b.rt.anchoredPosition = new Vector2(b.x + b.vx * b.life * 1.4f * o, b.y + b.vy * b.life * 1.6f * o); b.rt.localScale = Vector3.one * (0.7f + 0.5f * o);
                    b.rt.localEulerAngles = new Vector3(0, 0, Lean(el, b.cell, i, b.rot + b.spin * q * b.life)); b.img.color = new Color(1, 1, 1, Mathf.Clamp01(q / 0.12f) * Mathf.Clamp01((1f - q) / 0.55f));
                }
                float sm = Mathf.Clamp01((t - Close0) / 0.10f) * (1f - Mathf.Clamp01((t - Close1) / 0.16f)); seam.color = A(seam.color, 0.85f * sm); seamRt.sizeDelta = new Vector2(bandW, (40f + 110f * (1f - shut)) * S);
            };

            draw(0f); bool burstHeard = false;
            while (t < Hand)
            {
                yield return null;
                if (me != run || root == null) yield break;   // cleared mid-play
                float s = speed != null ? Mathf.Max(0.25f, speed()) : 1f, step = Time.unscaledDeltaTime * s;
                t += step; draw(step);
                if (!burstHeard && t >= Exit0 - 0.04f) { burstHeard = true; if (burstSound != null) burstSound(); }
            }
            if (GameRoot.I != null) GameRoot.I.StartCoroutine(Tail(me, () => t < Total, () => { float s = speed != null ? Mathf.Max(0.25f, speed()) : 1f, step = Time.unscaledDeltaTime * s; t += step; draw(step); }));
            else Clear();
        }

        /// <summary>The last of the burst clears while the attack begins.</summary>
        IEnumerator Tail(int me, System.Func<bool> on, System.Action step)
        {
            while (on()) { yield return null; if (me != run || root == null) yield break; step(); }
            if (me == run) Clear();
        }

        /// <summary>One strip of carved gold: 1 the top edge, 0 the bottom.</summary>
        static void Edge(RectTransform band, int side, float bandW, float S, Material gold)
        {
            var row = UI.Place(UI.Node("Edge" + side, band), new Vector2(0.5f, side), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bandW, 38f * S));
            float len = 912f * S; int n = Mathf.CeilToInt(bandW / len) + 1; var s = Part("banner_gold");
            for (int i = 0; i < n; i++)
            {
                var im = Plain(row, s != null ? Color.white : UI.GoldLight, s != null ? s : UI.White, "Strip"); if (gold != null) im.material = gold;
                Centre(im.rectTransform, new Vector2((i - (n - 1) * 0.5f) * len, 0f), new Vector2(len + 1f, 38f * S)); if (side == 0) im.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            }
        }

        /// <summary>Flames stand up, drops and sparks fly nose first, the rest tumble.</summary>
        static float Lean(int element, int cell, float sway, float tumble) { return element == 0 ? 8f + 15f * Mathf.Sin(sway) : cell == 13 || cell == 15 || cell == 5 ? 180f : tumble; }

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
