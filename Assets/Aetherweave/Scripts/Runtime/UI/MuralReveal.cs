using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// A hero joins from a mission (Kyle, 28 Dec: MissionHeroes): he is painted onto the temple's wall (Kyle chose a plain wall,
    /// not the mural's chiselled panel). Carved outlines, colour sweeping up like fresh paint, a step out of the
    /// wall. Then each hero has his own turn (Kyle, 28 Dec): the others fall back into shadow, he says his line, and the player's
    /// tap presses his own print into the stone (Resources/Mural/print_<id>; a plain hand until he has one). Heroes from one
    /// mission come together. A tap before the prints hurries it. Earned, so it looks nothing like a summon.
    /// </summary>
    public static class MuralReveal
    {
        class Figure
        {
            public CharacterData hero;
            public RectTransform root;
            public Image carved, painted;
            public RawImage print;
            public CanvasGroup words;
            public float x, weight = 1f;
        }

        static readonly Color Carved = new Color(0.30f, 0.21f, 0.15f, 0.88f);
        static bool hurry, pressed;

        /// <summary>Shows these heroes together, each with his line (null: his own quote), then calls done.</summary>
        public static void Play(List<CharacterData> heroes, List<string> lines, System.Action done)
        {
            if (heroes == null || heroes.Count == 0) { if (done != null) done(); return; }
            GameRoot.I.StartCoroutine(Routine(heroes, lines, done));
        }

        /// <summary>"Tlachi and Reyn join you!"</summary>
        public static string Headline(List<CharacterData> heroes)
        {
            var who = heroes[0].ShortName;
            for (int i = 1; i < heroes.Count; i++) who += (i == heroes.Count - 1 ? " and " : ", ") + heroes[i].ShortName;
            return who + (heroes.Count == 1 ? " joins you!" : " join you!");
        }

        /// <summary>Where a figure stands, as a share of the screen's width. One hero leaves the right half for his words.</summary>
        public static float SpotX(int i, int count)
        {
            if (count == 1) return 0.31f;
            float gap = count == 2 ? 0.36f : Mathf.Min(0.29f, 0.84f / count);
            return 0.5f + (i - (count - 1) * 0.5f) * gap;
        }

        public static float FigureHeight(int count) { return count == 1 ? 900f : count == 2 ? 660f : count == 3 ? 620f : 480f; }

        static IEnumerator Routine(List<CharacterData> heroes, List<string> lines, System.Action done)
        {
            hurry = pressed = false;
            var o = GameRoot.I.Overlay("Mural");
            int n = heroes.Count;
            bool one = n == 1;
            float height = FigureHeight(n);

            // the wall: temple stone over the whole screen, two tiles wide, in firelight
            var black = CoverScreen.On(UI.Image(o, Color.black, UI.White, "Black"));
            black.raycastTarget = true;
            var tex = Resources.Load<Texture2D>("Textures/Lodge3D/tex_stone_block_wall");
            var wall = UI.Node("Wall", o).gameObject.AddComponent<RawImage>();
            wall.texture = tex; wall.raycastTarget = false; wall.color = Color.black;
            UI.Fill(wall.rectTransform);
            var fit = wall.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 2f; wall.uvRect = new Rect(0, 0, 2f, 1f);
            var glow = UI.Image(o, new Color(1f, 0.62f, 0.25f, 0f), UI.Soft, "Firelight");
            glow.raycastTarget = false;
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2200, 1500));

            var prints = Resources.Load<Texture2D>("Mural/handprint");
            var figs = new List<Figure>();
            for (int i = 0; i < n; i++) figs.Add(Build(o, heroes[i], i, n, height, prints, lines != null && i < lines.Count ? lines[i] : null));

            var head = UI.Text(o, Headline(heroes), one ? 58 : 60, UI.GoldBright, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            if (one) UI.Place(head.rectTransform, new Vector2(0.72f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(860, 80));
            else UI.Place(head.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(1500, 84));
            head.resizeTextForBestFit = true; head.resizeTextMinSize = 34; head.resizeTextMaxSize = one ? 58 : 60;
            UI.Shadow(head, 4);
            var headGroup = head.gameObject.AddComponent<CanvasGroup>(); headGroup.alpha = 0;
            var hint = UI.Text(o, "", 28, UI.Ink, TextAnchor.MiddleCenter);
            UI.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(900, 40));
            UI.Shadow(hint, 3);
            var hintGroup = hint.gameObject.AddComponent<CanvasGroup>(); hintGroup.alpha = 0;
            UI.Hit(o, () => { if (hintGroup != null && hintGroup.alpha > 0.01f) pressed = true; else hurry = true; });

            AudioManager.I.Duck(0.35f, 0.5f);
            Color dark = new Color(0.34f, 0.27f, 0.22f), lit = new Color(0.78f, 0.68f, 0.56f), back = new Color(0.40f, 0.33f, 0.28f);

            // 1. firelight finds the wall, on two drum beats
            AudioManager.I.Sfx("impact", 0.6f);
            for (float t = 0; t < 1f; t += Step(0.7f)) { wall.color = Color.Lerp(Color.black, dark, t); glow.color = new Color(1f, 0.62f, 0.25f, 0.10f * t); yield return null; if (o == null) yield break; }
            AudioManager.I.Sfx("impact", 0.6f);

            // 2. carved outlines, one after another
            for (float t = 0; t < 1f; t += Step(0.45f + 0.15f * n))
            {
                for (int i = 0; i < n; i++) Alpha(figs[i].carved, Carved.a * Part(t, i, n));
                yield return null; if (o == null) yield break;
            }

            // 3. the paint sweeps up them
            for (int i = 0; i < n; i++) { Alpha(figs[i].carved, Carved.a); Alpha(figs[i].painted, 1f); }
            AudioManager.I.Sfx("reveal");
            for (float t = 0; t < 1f; t += Step(1.1f + 0.35f * (n - 1)))
            {
                for (int i = 0; i < n; i++) figs[i].painted.fillAmount = UI.EaseOut(Part(t, i, n));
                wall.color = Color.Lerp(dark, lit, t); glow.color = new Color(1f, 0.62f, 0.25f, 0.10f + 0.14f * t);
                yield return null; if (o == null) yield break;
            }

            // 4. they step out of the wall
            foreach (var f in figs) f.painted.fillAmount = 1f;
            AudioManager.I.Sfx("reveal4"); Haptics.Hit(true);
            for (float t = 0; t < 1f; t += Step(0.4f))
            {
                float k = UI.EaseOut(t);
                foreach (var f in figs)
                {
                    f.root.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, k);
                    // the carved shape stays behind on the stone as he leaves it
                    f.carved.rectTransform.localScale = Vector3.one * (0.88f / f.root.localScale.x);
                    if (one) f.words.alpha = k;
                }
                if (one) headGroup.alpha = k;
                wall.color = Color.Lerp(lit, back, k);
                yield return null; if (o == null) yield break;
            }
            foreach (var f in figs) f.root.localScale = Vector3.one;
            if (one) { figs[0].words.alpha = 1f; headGroup.alpha = 1f; }

            // 5. each hero's own turn: he comes forward and speaks, and the player presses his print into the wall
            for (int i = 0; i < n; i++)
            {
                var f = figs[i];
                if (!one)
                {
                    AudioManager.I.Sfx("whoosh");
                    for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
                    {
                        float k = UI.EaseOut(t);
                        for (int j = 0; j < n; j++) Focus(figs[j], j == i, k);
                        yield return null; if (o == null) yield break;
                    }
                    for (int j = 0; j < n; j++) Focus(figs[j], j == i, 1f);
                }
                hint.text = "Tap to add " + f.hero.ShortName + "'s print";
                pressed = false;
                float w = 0;
                while (!pressed) { w += Time.unscaledDeltaTime; hintGroup.alpha = Mathf.Clamp01(w * 3f) * (0.75f + 0.25f * Mathf.Sin(w * 3f)); yield return null; if (o == null) yield break; }
                hintGroup.alpha = 0;

                // a heavier hero lands harder: a deeper drum, a bigger print, the wall shakes
                AudioManager.I.Sfx("impact", Mathf.Lerp(1.25f, 0.65f, Mathf.InverseLerp(0.7f, 1.5f, f.weight)));
                if (f.weight >= 1.2f) Haptics.Big(); else Haptics.Hit(true);
                float lean = f.x < 0.5f ? 1f : -1f;
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.24f)
                {
                    Alpha(f.print, t); f.print.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, UI.EaseOut(t));
                    wall.rectTransform.anchoredPosition = f.weight >= 1.2f ? new Vector2(Mathf.Sin(t * 40f), Mathf.Cos(t * 33f)) * (14f * (1f - t)) : Vector2.zero;
                    yield return null; if (o == null) yield break;
                }
                Alpha(f.print, 1f); f.print.rectTransform.localScale = Vector3.one; wall.rectTransform.anchoredPosition = Vector2.zero;
                // and he answers it: light ones hop, heavy ones nod
                var home = f.root.anchoredPosition;
                float hop = f.weight >= 1.2f ? 8f : f.weight <= 0.9f ? 38f : 22f;
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.45f)
                {
                    float up = Mathf.Sin(t * Mathf.PI);
                    f.root.anchoredPosition = home + new Vector2(0, hop * up); f.root.localRotation = Quaternion.Euler(0, 0, lean * 2.5f * Mathf.Sin(t * Mathf.PI * 2f));
                    yield return null; if (o == null) yield break;
                }
                f.root.anchoredPosition = home; f.root.localRotation = Quaternion.identity;
                for (float t = 0; t < (one ? 0.6f : 0.3f); t += Time.unscaledDeltaTime) { yield return null; if (o == null) yield break; }
            }

            // 6. together at the end, all in the light, with their prints beside them
            if (!one)
            {
                AudioManager.I.Sfx("reveal4"); Haptics.Hit(true);
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
                {
                    foreach (var f in figs) Shade(f, Mathf.Lerp(f.painted.color.r, 1f, t));
                    foreach (var f in figs) { f.words.alpha = Mathf.Max(f.words.alpha, t); f.root.localScale = Vector3.one * Mathf.Lerp(f.root.localScale.x, 1f, t); }
                    headGroup.alpha = t;
                    yield return null; if (o == null) yield break;
                }
                foreach (var f in figs) { Shade(f, 1f); f.words.alpha = 1f; f.root.localScale = Vector3.one; }
                headGroup.alpha = 1f; pressed = false; hint.text = "";
                for (float t = 0; t < 2.2f && !pressed; t += Time.unscaledDeltaTime) { hintGroup.alpha = 0.02f; yield return null; if (o == null) yield break; }
            }
            AudioManager.I.Duck(1f, 0.6f);
            Object.Destroy(o.gameObject);
            if (done != null) done();
        }

        static Figure Build(RectTransform o, CharacterData c, int i, int n, float height, Texture2D print, string line)
        {
            bool one = n == 1;
            var f = new Figure { hero = c, x = SpotX(i, n) };
            var art = c.FullBody(Emotion.Happy) ?? c.GetPortrait(0);
            float aspect = art != null && art.rect.height > 0 ? art.rect.width / art.rect.height : 0.6f;
            // a wide pose is held to its share of the screen
            float width = height * aspect, most = one ? 820f : n == 2 ? 640f : 1600f / n;
            if (width > most) { height *= most / width; width = most; }
            float foot = one ? 70f : 250f;

            // the handprint sits on the stone beside him, under his figure
            f.print = UI.Node("Handprint", o).gameObject.AddComponent<RawImage>();
            var own = Resources.Load<Texture2D>("Mural/print_" + c.id);
            f.weight = Weight(c.id);
            f.print.texture = own != null ? own : print; f.print.raycastTarget = false;
            var paint = Color.Lerp(ElementInfo.Color(c.element), Color.white, 0.15f); paint.a = 0f;
            f.print.color = paint;
            float px = one ? -430f : -Mathf.Min(width * 0.5f + 40f, n == 2 ? 300f : 235f);
            UI.Place(f.print.rectTransform, new Vector2(f.x, 0), new Vector2(0.5f, 0.5f), new Vector2(px, foot + height * 0.72f), (one ? new Vector2(230, 230) : new Vector2(150, 150)) * Mathf.Lerp(1f, f.weight, 0.7f));
            f.print.rectTransform.localRotation = Quaternion.Euler(0, 0, 12f - 9f * (i % 3));

            f.root = UI.Node("Figure " + c.id, o);
            UI.Place(f.root, new Vector2(f.x, 0), new Vector2(0.5f, 0f), new Vector2(0, foot), new Vector2(width, height));
            f.root.localScale = Vector3.one * 0.88f;
            f.carved = UI.Image(f.root, new Color(Carved.r, Carved.g, Carved.b, 0f), art, "Carved");
            f.carved.rectTransform.pivot = new Vector2(0.5f, 0f);
            UI.Fill(f.carved.rectTransform); f.carved.raycastTarget = false;
            f.painted = UI.Image(f.root, new Color(1, 1, 1, 0), art, "Painted");
            UI.Fill(f.painted.rectTransform); f.painted.raycastTarget = false;
            f.painted.type = Image.Type.Filled; f.painted.fillMethod = Image.FillMethod.Vertical; f.painted.fillOrigin = 0; f.painted.fillAmount = 0f;

            var box = UI.Image(o, new Color(0.05f, 0.04f, 0.035f, 0.78f), UI.Rounded, "Words " + c.id);
            box.raycastTarget = false;
            if (one) UI.Place(box.rectTransform, new Vector2(0.72f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(860, 460));
            else UI.Place(box.rectTransform, new Vector2(f.x, 0), new Vector2(0.5f, 0), new Vector2(0, 72), new Vector2(n == 2 ? 640f : Mathf.Min(530f, 1660f / n), 200));
            f.words = box.gameObject.AddComponent<CanvasGroup>(); f.words.alpha = 0; f.words.blocksRaycasts = false;
            var rows = UI.Node("Rows", box.transform);
            UI.Fill(rows, one ? 44 : 20, one ? 30 : 12, one ? 44 : 20, one ? 30 : 12);
            UI.VLayout(rows, one ? 12 : 4, 0, one ? TextAnchor.MiddleLeft : TextAnchor.UpperCenter);
            var side = one ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            var name = UI.Text(rows, one ? c.displayName : c.ShortName, one ? 70 : 40, Color.white, side, true, FontStyle.Bold);
            UI.Size(name, -1, one ? 88 : 48); name.resizeTextForBestFit = true; name.resizeTextMinSize = 28; name.resizeTextMaxSize = one ? 70 : 40;
            var sub = UI.Text(rows, (one ? c.title + "  ·  " : "") + ElementInfo.Name(c.element) + "  ·  " + ClassInfo.Name(c.Class), one ? 32 : 24, UI.Gold, side, true);
            UI.Size(sub, -1, one ? 44 : 32); sub.resizeTextForBestFit = true; sub.resizeTextMinSize = 18; sub.resizeTextMaxSize = one ? 32 : 24;
            var say = UI.Text(rows, "“" + (string.IsNullOrEmpty(line) ? c.quote : line) + "”", one ? 34 : 26, UI.Ink, one ? TextAnchor.UpperLeft : TextAnchor.UpperCenter, false, FontStyle.Italic);
            UI.Size(say, -1, one ? 200 : 84); say.resizeTextForBestFit = true; say.resizeTextMinSize = 20; say.resizeTextMaxSize = one ? 34 : 26;
            return f;
        }

        /// <summary>How big and heavy a hero's print is: 1 is a grown wolf's.</summary>
        static float Weight(string id)
        {
            switch (id)
            {
                case "pip": return 0.7f;
                case "rowan": return 0.8f;
                case "tezca_prince": return 0.9f;
                case "cuica": return 0.9f;
                case "tzayul": return 0.9f;
                case "breno": return 0.75f;
                case "tavi": return 0.65f;
                case "nilo": return 0.75f;
                case "pizo": return 0.85f;
                case "finn": return 1.05f;
                case "lanu": return 0.7f;
                case "jasper": return 0.8f;
                case "kusi": return 1.15f;
                case "marrek": return 0.95f;
                case "elden": return 1.2f;
                case "ollin": return 0.85f;
                case "renzo": return 1.25f;
                case "thane": return 1.35f;
                case "kael": return 1.2f;
                case "noct": return 0.9f;
                case "bram": return 1.5f;
            }
            return 1f;
        }

        /// <summary>One hero's turn: he stands in the light, a little forward, with his words; the others wait in shadow.</summary>
        static void Focus(Figure f, bool his, float k)
        {
            Shade(f, Mathf.Lerp(f.painted.color.r, his ? 1f : 0.42f, k));
            f.root.localScale = Vector3.one * Mathf.Lerp(f.root.localScale.x, his ? 1.07f : 0.96f, k);
            f.words.alpha = Mathf.Lerp(f.words.alpha, his ? 1f : 0f, k);
        }

        static void Shade(Figure f, float v) { f.painted.color = new Color(v, v, v, 1f); }

        /// <summary>This frame's share of a step that lasts so many seconds; a tap makes the rest run four times as fast.</summary>
        static float Step(float seconds) { return Time.unscaledDeltaTime * (hurry ? 4f : 1f) / seconds; }

        /// <summary>How far figure i is through a shared step: each starts a little after the one before.</summary>
        static float Part(float t, int i, int n) { float lag = n > 1 ? 0.4f / (n - 1) : 0f, len = n > 1 ? 0.6f : 1f; return Mathf.Clamp01((t - i * lag) / len); }

        static void Alpha(Graphic g, float a) { if (g == null) return; var c = g.color; c.a = Mathf.Clamp01(a); g.color = c; }
    }
}
