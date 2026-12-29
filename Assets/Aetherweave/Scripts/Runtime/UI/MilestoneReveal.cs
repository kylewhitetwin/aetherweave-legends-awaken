using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// An Ascension milestone opens (Kyle, 28 Dec, from the preview film he approved): the page dims, light runs along the chain
    /// into the gem, the gem bursts, and the hero rises before a turning sun with his new power's name and what it does. Each
    /// of the three is bigger than the last: the second adds his pleased face, petals and his line, the third a second burst,
    /// the biggest sun and the max frame. No Ultimate video: not every hero has one, and all of them get the same finale.
    /// It follows the milestone, not the rank: a 4-star's open at +6, on turning 5-star and at the last rank.
    /// A tap before the words are up finishes the motion; the next tap closes. Reduce motion fades straight to the words.
    /// </summary>
    public class MilestoneReveal : MonoBehaviour
    {
        const float DimBy = 0.22f, RunFrom = 0.12f, Out = 0.45f;

        [AutoStaticsCleanup] static MilestoneReveal open;
        /// <summary>True while the scene is up (Back finishes or closes it).</summary>
        public static bool Busy { get { return open != null; } }
        public static void Back() { if (open != null) open.Tap(); }

        int level;                       // 1 to 3
        float t, burst, heroAt, ready, closing = -1f;
        bool calm, saver, finale, struck, rose;
        System.Action behind;            // redraws the page while the scene hides it
        Vector2 from, gem;
        RectTransform root, stage, sun, sun2, hero, medal, streakRt, headRt, burstGem, flare;
        Image dim, back, flash, streak, head, headGlow, medalGlow, sunGlow, tapDot;
        Image[] rings, sparks;
        SunRays burstRays, rays, raysBack, medalRays;
        LeafFall bits;
        CanvasGroup stageGroup, heroGroup;
        Text tapText;
        readonly List<CanvasGroup> words = new List<CanvasGroup>();
        readonly List<Vector2> homes = new List<Vector2>();

        /// <summary>The line under the rank.</summary>
        public static string Subtitle(int level) { return level >= 3 ? "Fully ascended" : level == 2 ? "Second awakening" : "First awakening"; }

        /// <summary>The name of the power milestone i (0 to 2) opens or changes.</summary>
        public static string PowerName(CharacterData c, int i)
        {
            var e = MilestoneBook.Of(c.id);
            if (i == 0) return c.skill != null ? c.skill.name : "Skill";
            if (i == 1) return e != null ? e.passive : "Passive";
            return c.ultimate != null ? c.ultimate.name : "Ultimate";
        }

        /// <summary>Plays milestone <paramref name="index"/> (0 to 2). chainStart and gemAt are world positions on the page;
        /// behind is called once, when the page is covered or about to show again.</summary>
        public static bool Play(CharacterData c, int index, int rank, int newStar, Vector3 chainStart, Vector3 gemAt, System.Action behind)
        {
            var book = c != null ? MilestoneBook.Of(c.id) : null;
            if (book == null || index < 0 || index > 2 || open != null) return false;
            var o = GameRoot.I.Overlay("Milestone");
            var m = o.gameObject.AddComponent<MilestoneReveal>();
            open = m; m.root = o; m.level = index + 1; m.behind = behind;
            m.calm = Settings.ReduceMotion; m.saver = Settings.BatterySaver;
            m.from = o.InverseTransformPoint(chainStart); m.gem = o.InverseTransformPoint(gemAt);
            m.Build(c, book, index, rank, newStar);
            return true;
        }

        void OnDestroy() { if (open == this) open = null; }

        static RectTransform Mid(RectTransform rt, Vector2 pos, Vector2 size)
        {
            return UI.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        }

        static Image Pic(Transform p, Color c, Sprite s, string name, Vector2 pos, float size)
        {
            var im = UI.Image(p, c, s, name); im.raycastTarget = false; im.preserveAspect = true;
            Mid(im.rectTransform, pos, new Vector2(size, size));
            return im;
        }

        static SunRays Fan(Transform p, string name, Vector2 pos, float size, int n, float share, Color c)
        {
            var rt = UI.Node(name, p);
            Mid(rt, pos, new Vector2(size, size));
            var r = rt.gameObject.AddComponent<SunRays>();
            r.count = n; r.share = share; r.color = c; r.raycastTarget = false;
            return r;
        }

        void Build(CharacterData c, MilestoneBook.Entry book, int i, int rank, int newStar)
        {
            finale = level == 3;
            burst = calm ? 0f : 0.95f;
            heroAt = calm ? 0f : burst + (finale ? 0.75f : 0.35f);
            ready = heroAt + (calm ? 0.3f : 1.35f);

            var block = CoverScreen.On(UI.Image(root, new Color(0.03f, 0.02f, 0.012f, 0f), UI.White, "Dim"));
            block.raycastTarget = true; dim = block;
            UI.Click(block, Tap, false);

            // ---- light along the chain, and the burst at the gem
            var gold = UI.GoldBright;
            streak = UI.Image(root, new Color(1f, 0.85f, 0.5f, 0f), UI.Soft, "Streak"); streak.raycastTarget = false;
            streakRt = Mid(streak.rectTransform, from, new Vector2(10, 46)); streakRt.pivot = new Vector2(0, 0.5f); streakRt.anchoredPosition = from;
            headGlow = Pic(root, new Color(1f, 0.85f, 0.5f, 0f), UI.Soft, "HeadGlow", from, 230);
            head = Pic(root, new Color(1f, 0.96f, 0.8f, 0f), UI.Sparkle != null ? UI.Sparkle : UI.Diamond, "Head", from, 100); headRt = head.rectTransform;
            burstRays = Fan(root, "BurstRays", gem, 1100 + 700 * level, 10 + 4 * level, 0.42f, new Color(1f, 0.84f, 0.45f, 0f));
            rings = new Image[level];
            for (int k = 0; k < level; k++) rings[k] = Pic(root, new Color(1f, 0.88f, 0.55f, 0f), UI.Ring, "Ring", gem, 60);
            Sprite full = Resources.Load<Sprite>(finale ? "Rail/asc_star_gem_full" : "Rail/asc_gem_full");
            var bg = Pic(root, new Color(1, 1, 1, 0f), full != null ? full : UI.Diamond, "BurstGem", gem, 90); burstGem = bg.rectTransform;

            // ---- the hero's scene
            stage = UI.Fill(UI.Node("Stage", root));
            stageGroup = stage.gameObject.AddComponent<CanvasGroup>(); stageGroup.alpha = 0f; stageGroup.blocksRaycasts = false; stageGroup.interactable = false;
            back = CoverScreen.On(UI.Image(stage, new Color(0.075f, 0.045f, 0.022f, 0.97f), UI.White, "Back")); back.raycastTarget = false;
            var at = new Vector2(-400f, 20f);
            sunGlow = Pic(stage, new Color(1f, 0.66f, 0.2f, 0.30f + 0.10f * level), UI.Soft, "Glow", at, 1500 + 200 * level);
            rays = Fan(stage, "Rays", at, 3300, level == 1 ? 12 : level == 2 ? 18 : 24, 0.44f, new Color(1f, 0.76f, 0.32f, 0.26f + 0.08f * level));
            if (level >= 2) raysBack = Fan(stage, "RaysBack", at, 2700, 10, 0.3f, new Color(1f, 0.86f, 0.5f, 0.18f));
            sun = Relic.Sun(stage, level == 1 ? 760 : level == 2 ? 860 : 960); sun.anchoredPosition = at;

            var own = Game.Owned(c.id);
            int costume = own != null ? own.costume : 0;
            var portrait = c.GetPortrait(costume);
            var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
            float size = level == 1 ? 930 : level == 2 ? 980 : 1030;
            var hold = UI.Node("Hero", stage);
            UI.Place(hold, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(at.x, 0), new Vector2(size, size));
            hero = hold; heroGroup = hold.gameObject.AddComponent<CanvasGroup>(); heroGroup.alpha = 0f;
            Sprite face = null;
            if (level >= 2 && costume == 0 && cut != null)
            {
                face = Resources.Load<Sprite>("Reactions/" + portrait.name + "_pleased");
                if (face == null) face = Resources.Load<Sprite>("Reactions/" + c.id + "_pleased");
            }
            var show = face != null ? face : cut;
            var art = show != null ? HomeScreen.CutoutArt(hold, show, c.GetTint(costume)) : UI.FadedArt(hold, portrait, c.GetTint(costume));
            UI.Fill(art.rectTransform);

            // the foot fades into the dark, as the cut-outs end there
            var foot = UI.Image(stage, Color.white, UI.White, "Foot"); foot.raycastTarget = false;
            foot.rectTransform.anchorMin = new Vector2(0, 0); foot.rectTransform.anchorMax = new Vector2(1, 0); foot.rectTransform.pivot = new Vector2(0.5f, 0);
            foot.rectTransform.offsetMin = new Vector2(-400, -4); foot.rectTransform.offsetMax = new Vector2(400, 190);
            var fg = foot.gameObject.AddComponent<UIGradient>(); fg.top = new Color(0.04f, 0.025f, 0.015f, 0f); fg.bottom = new Color(0.04f, 0.025f, 0.015f, 0.95f);

            sparks = new Image[calm ? 0 : (saver ? 5 : 9) * level];
            for (int k = 0; k < sparks.Length; k++) sparks[k] = Pic(stage, new Color(1f, 0.92f, 0.66f, 0f), UI.Sparkle != null ? UI.Sparkle : UI.Soft, "Spark", Vector2.zero, 20 + 30 * Hash(k));

            // ---- the words
            const float L = 190f, W = 720f;
            var mid = new Vector2(L + 80f, 268f);
            medalGlow = Pic(stage, new Color(1f, 0.78f, 0.35f, 0f), UI.Soft, "MedalGlow", mid, 420);
            if (finale) medalRays = Fan(stage, "MedalRays", mid, 470, 14, 0.4f, new Color(1f, 0.86f, 0.5f, 0f));
            var md = Pic(stage, Color.white, full != null ? full : UI.Diamond, "Medal", mid, finale ? 172 : 150); medal = md.rectTransform; medal.localScale = Vector3.zero;

            var top = Words("Rank", new Vector2(L + 176f, 352f), new Vector2(W - 176f, 170f));
            var num = Line(top, newStar > 0 ? newStar + "-star" : "+" + rank, newStar > 0 ? 82 : 104, gold, true, FontStyle.Bold); UI.Fill(num.rectTransform, 0, 0, 0, 38); num.alignment = TextAnchor.LowerLeft;
            var sub = Line(top, Subtitle(level), 36, UI.Gold, true, FontStyle.Italic);
            sub.rectTransform.anchorMin = Vector2.zero; sub.rectTransform.anchorMax = new Vector2(1, 0); sub.rectTransform.pivot = new Vector2(0, 0); sub.rectTransform.offsetMin = new Vector2(4, -14); sub.rectTransform.offsetMax = new Vector2(0, 38);

            var nameBox = Words("Name", new Vector2(L, 166f), new Vector2(W, 128f));
            var tag = Line(nameBox, i == 1 ? "New power unlocked" : i == 0 ? "Skill upgraded" : "Ultimate upgraded", 32, UI.JadeBright, false, FontStyle.Bold); tag.alignment = TextAnchor.UpperLeft; UI.Fill(tag.rectTransform, 0, 0, 0, 84);
            var nm = Line(nameBox, PowerName(c, i), 60, gold, true, FontStyle.Bold); nm.alignment = TextAnchor.LowerLeft; UI.Fill(nm.rectTransform, 0, 44, 0, 8);
            var rule = UI.Image(nameBox, UI.Gold, UI.White, "Rule"); rule.raycastTarget = false;
            UI.Place(rule.rectTransform, new Vector2(0, 0), new Vector2(0, 0.5f), Vector2.zero, new Vector2(640, 4));

            var what = Words("What", new Vector2(L, 16f), new Vector2(W, 142f));
            var wt = Line(what, book.text[i], 35, UI.Ink, false, FontStyle.Normal); wt.alignment = TextAnchor.UpperLeft; UI.Fill(wt.rectTransform);

            float y = -140f;
            if (level >= 2 && !string.IsNullOrEmpty(c.quote))
            {
                var say = Words("Quote", new Vector2(L, y), new Vector2(W, 132f));
                var q = Line(say, "\u201C" + c.quote + "\u201D", 34, UI.GoldBright, true, FontStyle.Italic); q.alignment = TextAnchor.UpperLeft; UI.Fill(q.rectTransform);
                y -= 146f;
            }
            string extra = newStar > 0 ? "Ascension starts again at +0, with " + Ascension.GeneralName(newStar) + "s." : finale && UI.CardFrameMax != null ? "New card frame earned" : null;
            if (extra != null)
            {
                var ex = Words("Extra", new Vector2(L, y), new Vector2(W, 60f));
                var et = Line(ex, extra, 32, UI.GoldBright, false, FontStyle.Bold); UI.Fill(et.rectTransform);
            }
            tapText = UI.Text(stage, "Tap to continue", 30, UI.Mute, TextAnchor.LowerRight);
            UI.Place(tapText.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-48, 36), new Vector2(420, 44));
            SetA(tapText, 0f);

            // shards of the gem, then petals in his element's colour, over everything
            if (!calm)
            {
                var b = UI.Fill(UI.Node("Bits", root));
                bits = b.gameObject.AddComponent<LeafFall>(); bits.raycastTarget = false; bits.color = Color.white;
                bits.at = gem; bits.shards = (saver ? 10 : 18) + (saver ? 6 : 14) * level; bits.petals = level < 2 ? 0 : (level == 2 ? 20 : 40) / (saver ? 2 : 1);
                bits.power = 340f + 170f * level; bits.petal = ElementInfo.Color(c.element);
            }
            flash = CoverScreen.On(UI.Image(root, new Color(1f, 0.965f, 0.84f, 0f), UI.White, "Flash")); flash.raycastTarget = false;
            if (!calm) AudioManager.I.Sfx("charge");
            Pose();
        }

        /// <summary>One group of words, placed from its top left; the groups slide in one after another.</summary>
        RectTransform Words(string name, Vector2 topLeft, Vector2 size)
        {
            var n = UI.Node(name, stage);
            UI.Place(n, new Vector2(0.5f, 0.5f), new Vector2(0, 1), topLeft, size);
            var g = n.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0f;
            words.Add(g); homes.Add(topLeft);
            return n;
        }

        static Text Line(Transform p, string s, int size, Color c, bool title, FontStyle style)
        {
            var t = UI.Text(p, s, size, c, TextAnchor.MiddleLeft, title, style);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 22; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate;
            UI.Shadow(t, 3);
            return t;
        }

        /// <summary>A tap: finishes the motion first, then closes.</summary>
        void Tap()
        {
            if (closing >= 0f) return;
            if (t < ready) { t = ready; Strike(); Rise(); Pose(); return; }
            AudioManager.I.Sfx("click");
            Redraw();
            closing = 0f;
        }

        void Redraw() { var b = behind; behind = null; if (b != null) b(); }

        void Strike()
        {
            if (struck) return;
            struck = true;
            AudioManager.I.Sfx(level == 1 ? "reveal4" : "reveal5");
            if (!calm) AudioManager.I.Sfx("impact");
            if (level == 1) Haptics.Hit(true); else if (level == 2) Haptics.Ultimate(); else Haptics.Big();
        }

        void Rise()
        {
            if (rose) return;
            rose = true;
            if (finale) AudioManager.I.Sfx("victory"); else if (!calm) AudioManager.I.Sfx("whoosh");
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // a hitch while the art loads doesn't eat the burst
            t += dt;
            if (closing >= 0f)
            {
                closing += dt;
                if (closing >= Out) { open = null; Destroy(gameObject); return; }
            }
            if (t >= burst) Strike();
            if (t >= heroAt) Rise();
            Pose();
        }

        static float S(float x, float a, float b) { x = Mathf.Clamp01((x - a) / Mathf.Max(0.0001f, b - a)); return x * x * (3f - 2f * x); }
        static float EaseO(float x, float a, float b) { x = 1f - Mathf.Clamp01((x - a) / Mathf.Max(0.0001f, b - a)); return 1f - x * x * x; }
        static float BackOut(float x, float a, float b) { x = Mathf.Clamp01((x - a) / Mathf.Max(0.0001f, b - a)) - 1f; return 1f + 2.7f * x * x * x + 1.7f * x * x; }
        internal static float Hash(float n) { float v = Mathf.Sin(n * 127.1f + 3.3f) * 43758.547f; return v - Mathf.Floor(v); }
        static void SetA(Graphic g, float a) { if (g == null) return; var c = g.color; if (Mathf.Abs(c.a - a) < 0.0005f) return; c.a = a; g.color = c; }

        void Pose()
        {
            float leave = closing >= 0f ? 1f - S(closing, 0f, Out) : 1f;
            float d = t - burst, h = t - heroAt;
            SetA(dim, S(t, 0f, DimBy) * (calm ? 0.9f : 0.68f) * leave);

            if (!calm)
            {
                // light runs along the chain into the gem
                float p = S(t, RunFrom, burst), f = S(t, RunFrom, RunFrom + 0.1f) * (1f - S(t, burst, burst + 0.35f));
                var here = Vector2.Lerp(from, gem, p);
                streakRt.sizeDelta = new Vector2(Mathf.Max(10f, Vector2.Distance(from, here)), 46f);
                streakRt.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(gem.y - from.y, gem.x - from.x) * Mathf.Rad2Deg);
                SetA(streak, f * 0.9f); SetA(head, f); SetA(headGlow, f);
                headRt.anchoredPosition = here; headGlow.rectTransform.anchoredPosition = here; headRt.localEulerAngles = new Vector3(0, 0, t * 340f);

                // the gem swells, then bursts
                float swell = 0.8f + 0.9f * S(t, burst - 0.3f, burst) + 0.8f * EaseO(t, burst, burst + 0.4f);
                burstGem.localScale = Vector3.one * swell;
                SetA(burstGem.GetComponent<Image>(), S(t, burst - 0.3f, burst - 0.15f) * (1f - S(t, burst + 0.3f, burst + 0.7f)));
                float open01 = EaseO(t, burst, burst + 0.6f);
                burstRays.transform.localScale = Vector3.one * Mathf.Max(0.01f, open01); burstRays.transform.localEulerAngles = new Vector3(0, 0, -t * 34f);
                SetA(burstRays, d > 0f ? 0.9f * (1f - S(t, burst + 0.3f, burst + 1.05f)) : 0f);
                for (int k = 0; k < rings.Length; k++)
                {
                    float e = (d - k * 0.13f) / 0.7f; bool on = e > 0f && e < 1f;
                    SetA(rings[k], on ? 1f - e : 0f);
                    if (on) { float sz = 60f + EaseO(e, 0f, 1f) * (620f + 300f * level); rings[k].rectTransform.sizeDelta = new Vector2(sz, sz); }
                }
                float fl = d >= 0f ? (0.34f + 0.12f * level) * (1f - S(d, 0f, 0.35f)) : 0f;
                if (finale && h >= 0f) fl = Mathf.Max(fl, 0.75f * (1f - S(h, 0f, 0.4f)));
                SetA(flash, fl * leave);
                bits.Step(d, leave, h);
            }

            stageGroup.alpha = S(h, 0f, calm ? 0.35f : 0.28f) * leave;
            if (h < 0f) return;
            float turn = calm || saver ? 0f : 1f;
            float grow = calm ? 1f : EaseO(h, 0f, 0.7f);
            rays.transform.localScale = Vector3.one * Mathf.Max(0.05f, grow); rays.transform.localEulerAngles = new Vector3(0, 0, -t * 9f * turn);
            if (raysBack != null) { raysBack.transform.localScale = rays.transform.localScale; raysBack.transform.localEulerAngles = new Vector3(0, 0, t * 12f * turn); }
            sun.localScale = Vector3.one * (calm ? 1f : BackOut(h, 0f, 0.6f)); sun.localEulerAngles = new Vector3(0, 0, -t * 14f * turn);
            hero.anchoredPosition = new Vector2(hero.anchoredPosition.x, calm ? -40f : -40f - 280f * (1f - EaseO(h, 0.08f, 0.65f)));
            heroGroup.alpha = calm ? 1f : S(h, 0.05f, 0.3f);

            float mk = calm ? 1f : BackOut(h, 0.3f, 0.75f);
            medal.localScale = Vector3.one * (h > 0.3f || calm ? mk : 0f);
            SetA(medalGlow, S(h, 0.35f, 0.7f) * (0.6f + 0.15f * Mathf.Sin(t * 3f) * turn));
            if (medalRays != null) { SetA(medalRays, 0.55f * S(h, 0.4f, 0.8f)); medalRays.transform.localEulerAngles = new Vector3(0, 0, -t * 24f * turn); }
            for (int k = 0; k < words.Count; k++)
            {
                float a = 0.35f + k * 0.14f;
                words[k].alpha = calm ? 1f : S(h, a, a + 0.3f);
                ((RectTransform)words[k].transform).anchoredPosition = homes[k] + new Vector2(calm ? 0f : 90f * (1f - EaseO(h, a, a + 0.45f)), 0f);
            }
            for (int k = 0; k < sparks.Length; k++)
            {
                float q = (Hash(k + 7) + t * (0.08f + Hash(k) * 0.14f)) % 1f;
                sparks[k].rectTransform.anchoredPosition = new Vector2((Hash(k + 31) - 0.5f) * 1960f + Mathf.Sin(t * 1.3f + k) * 40f, -600f + 1200f * q);
                sparks[k].rectTransform.localEulerAngles = new Vector3(0, 0, t * 50f + k * 40f);
                SetA(sparks[k], Mathf.Sin(q * Mathf.PI) * (0.55f + 0.45f * Mathf.Sin(t * 5f + k)));
            }
            SetA(tapText, t >= ready ? S(t, ready, ready + 0.3f) * (0.75f + 0.25f * Mathf.Sin(t * 4f) * turn) : 0f);
        }
    }

    /// <summary>A fan of light rays that fade toward their tips, drawn as one mesh (no picture needed).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SunRays : MaskableGraphic
    {
        public int count = 12;
        /// <summary>How much of the circle the rays cover (0 to 1); every other ray is narrower.</summary>
        public float share = 0.45f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect; float rad = Mathf.Min(r.width, r.height) * 0.5f;
            Vector3 mid = r.center; Color full = color, none = color; none.a = 0f;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count, w = Mathf.PI * 2f / count * share * (i % 2 == 0 ? 1f : 0.55f);
                int v = vh.currentVertCount;
                vh.AddVert(mid, full, Vector4.zero);
                vh.AddVert(mid + new Vector3(Mathf.Cos(a - w * 0.5f), Mathf.Sin(a - w * 0.5f)) * rad, none, Vector4.zero);
                vh.AddVert(mid + new Vector3(Mathf.Cos(a + w * 0.5f), Mathf.Sin(a + w * 0.5f)) * rad, none, Vector4.zero);
                vh.AddTriangle(v, v + 1, v + 2);
            }
        }
    }

    /// <summary>The gem's shards flying out, then petals drifting down: one mesh, moved by the reveal.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class LeafFall : MaskableGraphic
    {
        public Vector2 at; public int shards, petals; public float power; public Color petal = Color.white;
        float d = -1f, alpha = 1f, fall = -1f;
        static readonly Color32[] Golds = { new Color32(255, 233, 168, 255), new Color32(255, 201, 74, 255), new Color32(201, 138, 36, 255), new Color32(255, 248, 220, 255) };

        /// <summary>since: seconds after the burst; falling: seconds the petals have been coming down.</summary>
        public void Step(float since, float a, float falling)
        {
            bool idle = (since < 0f || since > 1.6f) && (petals == 0 || falling < 0f), was = (d < 0f || d > 1.6f) && (petals == 0 || fall < 0f);
            d = since; alpha = a; fall = falling;
            if (!idle || !was) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (d >= 0f && d <= 1.6f)
                for (int i = 0; i < shards; i++)
                {
                    float a = MilestoneReveal.Hash(i + 1) * Mathf.PI * 2f, v = power * (0.35f + MilestoneReveal.Hash(i + 99)), k = 1f - Mathf.Exp(-3f * d);
                    var p = at + new Vector2(Mathf.Cos(a) * v * k, Mathf.Sin(a) * v * k - 260f * d * d);
                    float z = (8f + MilestoneReveal.Hash(i + 50) * 16f) * (1f - d / 1.6f);
                    Leaf(vh, p, z * 0.5f, z, a + d * 9f * (MilestoneReveal.Hash(i) - 0.5f), Golds[i % 4], 1f);
                }
            if (fall >= 0f)
            {
                var r = rectTransform.rect;
                for (int i = 0; i < petals; i++)
                {
                    float run = MilestoneReveal.Hash(i + 400) + fall * (0.12f + MilestoneReveal.Hash(i) * 0.12f), q = run % 1f;
                    if (run < 1f && q < 0.9f && fall < 0.8f) q *= fall / 0.8f;   // the first ones come in from the top
                    var p = new Vector2(r.xMin + MilestoneReveal.Hash(i + 500) * r.width + Mathf.Sin(fall * 1.5f + i) * 70f, r.yMax + 50f - q * (r.height + 100f));
                    float z = 11f + MilestoneReveal.Hash(i + 3) * 12f;
                    var c = Color.Lerp(petal, i % 3 == 0 ? Color.white : Color.black, i % 3 == 1 ? 0f : 0.22f);
                    Leaf(vh, p, z * (0.3f + 0.35f * Mathf.Abs(Mathf.Sin(fall * 2f + i))), z, fall * 1.4f + i, c, Mathf.Clamp01(fall / 0.4f));
                }
            }
        }

        void Leaf(VertexHelper vh, Vector2 p, float w, float h, float turn, Color c, float a)
        {
            c.a = a * alpha;
            float s = Mathf.Sin(turn), k = Mathf.Cos(turn); int v = vh.currentVertCount;
            Vector3 x = new Vector3(k, s) * w, y = new Vector3(-s, k) * h, o = p;
            vh.AddVert(o + y, c, Vector4.zero); vh.AddVert(o + x, c, Vector4.zero); vh.AddVert(o - y, c, Vector4.zero); vh.AddVert(o - x, c, Vector4.zero);
            vh.AddTriangle(v, v + 1, v + 2); vh.AddTriangle(v, v + 2, v + 3);
        }
    }

    /// <summary>An opened gem on the Ascend chain stays alive: it glows, the second has sparks circling it, the third shines.</summary>
    public class LivingGem : MonoBehaviour
    {
        Image glow; Image[] motes; SunRays shine; float phase;

        /// <summary>level 1 to 3 says which milestone it is.</summary>
        public static void Attach(Image gem, int level)
        {
            if (gem == null || level < 1) return;
            var g = gem.gameObject.AddComponent<LivingGem>(); g.phase = level;
            var par = gem.transform.parent; int below = gem.transform.GetSiblingIndex();
            var rt = gem.rectTransform; float s = rt.sizeDelta.x;
            g.glow = UI.Image(par, new Color(1f, 0.8f, 0.35f, 0.6f), UI.Soft, "GemGlow"); g.glow.raycastTarget = false;
            UI.Place(g.glow.rectTransform, rt.anchorMin, new Vector2(0.5f, 0.5f), rt.anchoredPosition, Vector2.one * s * (level == 1 ? 2.1f : level == 2 ? 2.5f : 3.2f));
            g.glow.transform.SetSiblingIndex(below);
            if (level >= 3)
            {
                var n = UI.Node("GemRays", par);
                UI.Place(n, rt.anchorMin, new Vector2(0.5f, 0.5f), rt.anchoredPosition, Vector2.one * s * 3.2f);
                g.shine = n.gameObject.AddComponent<SunRays>(); g.shine.count = 12; g.shine.color = new Color(1f, 0.85f, 0.45f, 0.6f); g.shine.raycastTarget = false;
                n.SetSiblingIndex(below);
            }
            g.motes = new Image[level == 1 || UI.Sparkle == null ? 0 : level == 2 ? 3 : 5];
            for (int i = 0; i < g.motes.Length; i++)
            {
                g.motes[i] = UI.Image(gem.transform, new Color(1f, 0.95f, 0.75f, 0.95f), UI.Sparkle, "Mote"); g.motes[i].raycastTarget = false;
                UI.Place(g.motes[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22));
            }
            g.Pose(0f);
            if (Settings.BatterySaver || Settings.ReduceMotion) g.enabled = false;   // lit, but still
        }

        void Update() { Pose(Time.unscaledTime); }

        void Pose(float t)
        {
            if (glow == null) return;
            var c = glow.color; c.a = 0.5f + 0.28f * Mathf.Sin(t * 3f + phase); glow.color = c;
            if (shine != null) shine.transform.localEulerAngles = new Vector3(0, 0, -t * 28f);
            for (int i = 0; i < motes.Length; i++)
            {
                float a = t * 1.8f + i * Mathf.PI * 2f / motes.Length;
                motes[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 36f;
                motes[i].rectTransform.localEulerAngles = new Vector3(0, 0, t * 110f);
            }
        }
    }
}
