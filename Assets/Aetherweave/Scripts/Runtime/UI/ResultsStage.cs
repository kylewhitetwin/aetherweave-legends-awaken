using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The results screens on the battlefield itself (Kyle, 29 Dec: "I like your idea for the victory and defeat screens").
    /// A win: the team cheers in a row with their EXP under their feet. A boss or a trial: the best hero of the fight stands
    /// large on the left with a line of his own. A loss: the tired team, and up to three cards with what would help most.
    /// Everything is laid out on the same 1920x1080 frame as the plain page (ResultsUI.Show), from its top-left corner.
    /// </summary>
    public static partial class ResultsUI
    {
        /// <summary>One thing that would help after a loss, with a button that takes you there (no button: just advice).</summary>
        public class Tip
        {
            public Sprite icon; public Element? element;
            public string title, text, action; public Action onClick;
        }

        /// <summary>What the fight was like; without one, the results use the plain page.</summary>
        public class Fight
        {
            public bool big;                 // a boss or a trial: the best hero gets the page
            public CharacterData best; public int bestCostume; public string line;
            public string reached;           // "you reached wave 2 of 3", after a loss
            public List<Tip> tips = new List<Tip>();
            public Func<bool> clearStage;    // puts the fighters away and leaves the place in view; false when there is no live place
            public Sprite place;             // the painted place to use then
        }

        /// <summary>One of the big Hearth paintings (they are kept as textures, not sprites) filling the whole screen.</summary>
        internal static void Painting(RectTransform parent, string name, Color tint)
        {
            var tex = Resources.Load<Texture2D>("Hearth/" + name);
            if (tex == null) return;
            var raw = UI.Node("Place", parent).gameObject.AddComponent<RawImage>();
            raw.texture = tex; raw.color = tint; raw.raycastTarget = false;
            var cs = raw.gameObject.AddComponent<CoverScreen>(); cs.aspect = tex.width / Mathf.Max(1f, tex.height); cs.Apply();
        }

        static RectTransform Staged(RectTransform parent, bool won, string headline, string stageLabel, List<Hero> party, List<Reward> rewards,
            List<string> notes, Btn left, Btn middle, Btn main, int stars, string[] starLabels, string stageTag, bool[] lit, Fight f)
        {
            bool live = f.clearStage != null && f.clearStage();   // before the page is made: it hides what is on the screen now
            var screen = UI.Node("Results", parent);
            UI.Fill(screen);
            screen.SetAsLastSibling();
            // nothing behind can be tapped; the live place shows through, or the painted one is drawn
            var veil = CoverScreen.On(UI.Image(screen, live ? new Color(0, 0, 0, 0) : (Color)new Color32(24, 18, 14, 255), UI.White, "Backdrop"));
            veil.raycastTarget = true;
            if (!live)
            {
                var spr = f.place;
                if (spr == null) Painting(screen, "bg_chinampas", Color.white);
                if (spr != null)
                {
                    var pic = UI.Image(screen, Color.white, spr, "Place"); pic.raycastTarget = false; pic.type = Image.Type.Simple;
                    var cs = pic.gameObject.AddComponent<CoverScreen>(); cs.aspect = spr.rect.width / Mathf.Max(1f, spr.rect.height); cs.Apply();
                }
            }
            if (!won) CoverScreen.On(UI.Image(screen, new Color(0.05f, 0.035f, 0.06f, 0.66f), UI.White, "Dusk")).raycastTarget = false;
            else CoverScreen.On(UI.Image(screen, new Color(0.05f, 0.03f, 0.015f, f.big ? 0.34f : 0.2f), UI.White, "Dusk")).raycastTarget = false;

            // under everything: rays behind the winners, and a dark foot so the words read
            var under = Frame(screen, "Under");
            if (won)
            {
                var rays = UI.Node("Rays", under);
                At(rays, f.big ? -1080 : -640, f.big ? -1080 : -1230, 3200, 3200);
                var sr = rays.gameObject.AddComponent<SunRays>(); sr.count = 16; sr.share = 0.46f; sr.color = new Color(1f, 0.86f, 0.46f, f.big ? 0.42f : 0.36f); sr.raycastTarget = false;
                rays.gameObject.AddComponent<ResultsMotion>().spin = 2.2f;
            }
            var foot = UI.Image(screen, Color.white, UI.White, "Foot"); foot.raycastTarget = false;
            foot.rectTransform.anchorMin = Vector2.zero; foot.rectTransform.anchorMax = new Vector2(1, won ? 0.40f : 0.55f);
            foot.rectTransform.offsetMin = new Vector2(-500, -200); foot.rectTransform.offsetMax = new Vector2(500, 0);
            var fg = foot.gameObject.AddComponent<UIGradient>(); fg.top = new Color(0.063f, 0.035f, 0.016f, 0f); fg.bottom = new Color(0.063f, 0.035f, 0.016f, 1f);
            if (won)
            {
                var low = UI.Image(screen, new Color(0.063f, 0.035f, 0.016f, 0.62f), UI.White, "Shelf"); low.raycastTarget = false;
                low.rectTransform.anchorMin = Vector2.zero; low.rectTransform.anchorMax = new Vector2(1, 0.225f);
                low.rectTransform.offsetMin = new Vector2(-500, -200); low.rectTransform.offsetMax = new Vector2(500, 0);
            }

            var layer = Frame(screen, "Frame");
            Action close = () => { if (screen != null) UnityEngine.Object.Destroy(screen.gameObject); };
            if (!won) Lost(layer, headline, stageLabel, party, notes, left, middle, main, f, close);
            else if (f.big && f.best != null) BestHero(layer, headline, stageLabel, party, rewards, notes, left, middle, main, stars, starLabels, stageTag, lit, f, close);
            else Cheer(layer, headline, stageLabel, party, rewards, notes, left, middle, main, stars, starLabels, stageTag, lit, close);

            var cg = screen.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            UI.Tween(0.35f, k => { if (cg != null) { cg.alpha = k; layer.anchoredPosition = new Vector2(0, -30 * (1 - k)); } });
            return screen;
        }

        // ------------------------------------------------------------------ the three pages

        static void Cheer(RectTransform layer, string headline, string stageLabel, List<Hero> party, List<Reward> rewards, List<string> notes,
            Btn left, Btn middle, Btn main, int stars, string[] starLabels, string stageTag, bool[] lit, Action close)
        {
            Ribbon(layer, headline ?? "Victory", true, 960, -6, 800);
            float wide = NamePlate(layer, stageLabel, 960, 214);
            if (!string.IsNullOrEmpty(stageTag)) Stamp(layer, stageTag, 960 + wide * 0.5f - 30, 200);
            if (stars >= 0) Stars(layer, stars, starLabels, lit, 960, 272, 260);

            // the team, the middle one a step nearer; the outer ones are drawn first so nobody's face is covered
            int n = Mathf.Min(5, party.Count);
            float step = n > 1 ? 300f : 0f, foot = 742f;
            var order = new List<int>();
            for (int i = 0; i < n; i++) order.Add(i);
            order.Sort((a, b) => Mathf.Abs(b - (n - 1) * 0.5f).CompareTo(Mathf.Abs(a - (n - 1) * 0.5f)));
            foreach (int i in order)
            {
                bool mid = n % 2 == 1 && i == n / 2;
                Figure(layer, party[i], "victory", 960 + (i - (n - 1) * 0.5f) * step, foot + (mid ? 12 : 0), mid ? 410 : 380, i, true, Color.white);
            }
            for (int i = 0; i < n; i++) Plaque(layer, party[i], 960 + (i - (n - 1) * 0.5f) * step - 130, 750, 260);
            RewardRow(layer, rewards, 24, 866, 900, 100, 846);
            Notes(layer, notes, 950, 850, 938, 86);
            Buttons(layer, 950, 944, 938, left, middle, main, close);
        }

        static void BestHero(RectTransform layer, string headline, string stageLabel, List<Hero> party, List<Reward> rewards, List<string> notes,
            Btn left, Btn middle, Btn main, int stars, string[] starLabels, string stageTag, bool[] lit, Fight f, Action close)
        {
            // the best of the fight, as on the home screen (his pleased face when he has one)
            var c = f.best;
            var hold = UI.Node("Best", layer);
            At(hold, -60, 60, 1060, 1060);
            var portrait = c.GetPortrait(f.bestCostume);
            Sprite show = null;
            if (portrait != null)
            {
                if (f.bestCostume == 0) { show = Resources.Load<Sprite>("Reactions/" + portrait.name + "_pleased"); if (show == null) show = Resources.Load<Sprite>("Reactions/" + c.id + "_pleased"); }
                if (show == null) show = Resources.Load<Sprite>("HomeCutouts/" + portrait.name);
            }
            var art = show != null ? HomeScreen.CutoutArt(hold, show, c.GetTint(f.bestCostume)) : UI.FadedArt(hold, portrait, c.GetTint(f.bestCostume));
            art.raycastTarget = false;
            UI.Fill(art.rectTransform);
            if (!Settings.ReduceMotion) UI.Tween(0.45f, k => { if (hold != null) hold.anchoredPosition = new Vector2(-60 - 90 * (1 - UI.EaseOut(k)), -60); });
            var say = UI.Image(layer, new Color32(255, 248, 234, 250), UI.ParchmentTablet, "Says"); say.raycastTarget = false;
            At(say.rectTransform, 50, 896, 800, 136);
            UI.BubblePaper(say, 136);
            UI.Trim(say, UI.Sandstone, true);
            var who = Line(say.transform, c.ShortName + ", best of the fight", 27, new Color32(138, 74, 26, 255), 36, 16, 728, 36, false, TextAnchor.MiddleLeft, 0);
            who.fontStyle = FontStyle.Bold;
            Line(say.transform, f.line, 33, new Color32(42, 26, 16, 255), 36, 54, 728, 68, false, TextAnchor.MiddleLeft, 0);

            // the carved panel: ribbon, stars, the team, the rewards
            var pan = UI.Image(layer, new Color(0.07f, 0.05f, 0.036f, 0.95f), UI.Rounded, "Panel"); pan.raycastTarget = false;
            At(pan.rectTransform, 880, 24, 1016, 1032);
            UI.Trim(pan, Color.white);
            Ribbon(layer, headline ?? "Victory", true, 1388, 14, 720);
            Line(layer, stageLabel, 32, UI.Parchment, 930, 224, 916, 42, true);
            if (!string.IsNullOrEmpty(stageTag)) Stamp(layer, stageTag, 1690, 178);
            bool st = stars >= 0;
            if (st) Stars(layer, stars, starLabels, lit, 1388, 268, 290);
            int n = Mathf.Min(5, party.Count);
            float y = st ? 396 : 336;
            for (int i = 0; i < n; i++)
            {
                var p = party[i];
                float cx = 1388 + (i - (n - 1) * 0.5f) * 186f;
                var face = Widgets.RoundFace(layer, p.c, 120);
                At(face, cx - 60, y, 120, 120);
                Line(layer, p.c.ShortName, 25, UI.Parchment, cx - 88, y + 122, 176, 34, false);
                if (p.fill >= 0) Exp(layer, p, cx - 76, y + 160, 152);
                bool up; string lv = Level(p, out up);
                Line(layer, lv, 25, up ? UI.JadeBright : UI.GoldBright, cx - 90, y + 182, 180, 34, false).fontStyle = FontStyle.Bold;
            }
            var rule = UI.Image(layer, new Color(0.66f, 0.48f, 0.14f, 0.6f), UI.White, "Rule"); rule.raycastTarget = false;
            float top = y + 232;
            At(rule.rectTransform, 930, top, 916, 2);
            bool any = rewards != null && rewards.Count > 0;
            if (any) RewardRow(layer, rewards, 910, top + 18, 956, 110, top + 6);
            float ny = any ? top + 190 : top + 14;
            Notes(layer, notes, 930, ny, 916, 906 - ny);
            Buttons(layer, 910, 920, 956, left, middle, main, close);
        }

        static void Lost(RectTransform layer, string headline, string stageLabel, List<Hero> party, List<string> notes, Btn left, Btn middle, Btn main, Fight f, Action close)
        {
            Ribbon(layer, headline ?? "Defeat", false, 960, -6, 740);
            NamePlate(layer, stageLabel + (string.IsNullOrEmpty(f.reached) ? "" : "  ·  " + f.reached), 960, 200);
            int n = Mathf.Min(5, party.Count);
            for (int i = 0; i < n; i++)
                Figure(layer, party[i], string.IsNullOrEmpty(party[i].pose) ? "idle" : party[i].pose, 960 + (i - (n - 1) * 0.5f) * 280, 590, 320, i, false, new Color(0.8f, 0.77f, 0.8f, 1f));
            int t = Mathf.Min(3, f.tips.Count);
            if (t > 0)
            {
                var h = Line(layer, "Here's what would help most", 38, UI.GoldBright, 460, 612, 1000, 52, true);
                h.fontStyle = FontStyle.Bold;
                float w = 560, gap = 24, x0 = 960 - (t * w + (t - 1) * gap) * 0.5f;
                for (int i = 0; i < t; i++) TipCard(layer, f.tips[i], x0 + i * (w + gap), 676, w, 238, close);
            }
            else Notes(layer, notes, 260, 690, 1400, 180);
            Buttons(layer, 380, 936, 1160, left, middle, main, close);
        }

        static void TipCard(RectTransform layer, Tip t, float x, float y, float w, float h, Action close)
        {
            var card = UI.Image(layer, new Color(0.1f, 0.075f, 0.055f, 0.97f), UI.RoundedSmall, "Tip"); card.raycastTarget = false;
            At(card.rectTransform, x, y, w, h);
            UI.Trim(card, UI.SandstoneDark);
            if (t.element.HasValue) At(UI.ElementIcon(card.transform, t.element.Value, 92).rectTransform, 26, 22, 92, 92);
            else if (t.icon != null) { var ic = UI.Image(card.transform, Color.white, t.icon, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false; At(ic.rectTransform, 26, 22, 92, 92); }
            bool go = !string.IsNullOrEmpty(t.action) && t.onClick != null;
            var a = Line(card.transform, t.title, 32, UI.GoldBright, 138, 16, w - 162, 42, false, TextAnchor.MiddleLeft); a.fontStyle = FontStyle.Bold;
            Line(card.transform, t.text, 27, UI.Parchment, 138, 58, w - 162, go ? 66 : 160, false, TextAnchor.UpperLeft);
            if (!go) return;
            var act = t.onClick;
            var b = UI.Button(card.transform, t.action, () => { close(); act(); }, BtnStyle.Dark, 30);
            At((RectTransform)b.transform, w - 304, h - 114, 284, 100);
        }

        // ------------------------------------------------------------------ the parts

        /// <summary>A 1920x1080 frame that shrinks to fit the screen.</summary>
        internal static RectTransform Frame(RectTransform screen, string name)
        {
            var l = UI.Node(name, screen);
            UI.Place(l, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(DesignW, DesignH));
            var fit = l.gameObject.AddComponent<FitDesign>(); fit.width = DesignW; fit.height = DesignH;
            return l;
        }

        /// <summary>Puts something at a spot of the frame, counted from its top-left corner.</summary>
        internal static void At(RectTransform rt, float x, float y, float w, float h) { UI.Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h)); }

        /// <summary>A text that shrinks to its box rather than run out of it.</summary>
        internal static Text Line(Transform parent, string s, int size, Color c, float x, float y, float w, float h, bool title, TextAnchor a = TextAnchor.MiddleCenter, float shadow = 2)
        {
            var t = UI.Text(parent, s ?? "", size, c, a, title);
            At(t.rectTransform, x, y, w, h);
            t.raycastTarget = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Min(18, size); t.resizeTextMaxSize = size;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            if (shadow > 0) UI.Shadow(t, shadow);
            return t;
        }

        static void Ribbon(RectTransform layer, string text, bool won, float cx, float y, float w)
        {
            float h = w * 320f / 1024f;
            bool painted = UI.ResultBanner != null;
            var r = UI.Image(layer, painted ? (won ? Color.white : new Color(0.5f, 0.45f, 0.47f, 1f)) : won ? UI.BannerRed : (Color)new Color32(74, 56, 56, 255), painted ? UI.ResultBanner : UI.RoundedSmall, "Ribbon");
            r.raycastTarget = false; r.preserveAspect = painted;
            if (painted) At(r.rectTransform, cx - w * 0.5f, y, w, h); else { At(r.rectTransform, cx - w * 0.42f, y + 60, w * 0.84f, 120); UI.Trim(r, won ? UI.GoldBright : UI.SandstoneDark); }
            text = (text ?? "").ToUpperInvariant();
            int size = Mathf.Clamp(Mathf.FloorToInt(w * 0.64f / (0.74f * Mathf.Max(1, text.Length))), 30, Mathf.RoundToInt(w * 0.105f));   // a longer headline stays on one line
            var t = Line(r.transform, text, size, won ? UI.Gold : (Color)new Color32(242, 214, 192, 255), painted ? w * 0.17f : 20, painted ? w * 0.112f : 10, painted ? w * 0.66f : w * 0.84f - 40, painted ? w * 0.15f : 100, true, TextAnchor.MiddleCenter, 0);
            t.fontStyle = FontStyle.Bold;
            if (won) { var g = t.gameObject.AddComponent<UIGradient>(); g.top = UI.GoldBright; g.bottom = UI.GoldDeep; }
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color32(60, 20, 8, 255); o.effectDistance = new Vector2(3, -3);
        }

        /// <summary>The stage's name on a dark tablet as wide as it needs (it was lost on a pale wall). Returns the width.</summary>
        static float NamePlate(RectTransform layer, string text, float cx, float y)
        {
            var pl = UI.Image(layer, new Color(0.08f, 0.055f, 0.038f, 0.94f), UI.Pill, "Stage"); pl.raycastTarget = false;
            var t = Line(pl.transform, text, 32, UI.Parchment, 34, 2, 1200, 50, true);
            t.resizeTextForBestFit = false;
            float w = Mathf.Clamp(t.preferredWidth + 84f, 420f, 1300f);
            t.resizeTextForBestFit = true;
            At(pl.rectTransform, cx - w * 0.5f, y, w, 54);
            At(t.rectTransform, 34, 2, w - 68, 50);
            UI.Trim(pl, UI.GoldDeep);
            return w;
        }

        static void Stamp(RectTransform layer, string text, float x, float y)
        {
            var g = UI.Image(layer, UI.Jade, UI.RoundedSmall, "Tag"); g.raycastTarget = false;
            At(g.rectTransform, Mathf.Min(x, 1700), y, 196, 48);
            UI.Trim(g, UI.Gold);
            g.rectTransform.localEulerAngles = new Vector3(0, 0, -6);
            Line(g.transform, text, 27, Color.white, 8, 2, 180, 44, true).fontStyle = FontStyle.Bold;
            Pop(g.rectTransform, 0.35f);
        }

        /// <summary>A node grows in with a small bounce after a wait.</summary>
        static void Pop(RectTransform rt, float wait)
        {
            if (Settings.ReduceMotion) return;
            float all = wait + 0.3f;
            rt.localScale = Vector3.zero;
            UI.Tween(all, k => { if (rt != null) { float q = Mathf.Clamp01((k * all - wait) / 0.3f); rt.localScale = Vector3.one * (q <= 0 ? 0 : 1f + 0.25f * Mathf.Sin(q * Mathf.PI)); } });
        }

        static void Stars(RectTransform layer, int stars, string[] labels, bool[] lit, float cx, float y, float step)
        {
            bool named = labels != null && labels.Length >= 3;
            if (!named) step = 100;
            for (int i = 0; i < 3; i++)
            {
                bool on = lit != null ? i < lit.Length && lit[i] : i < stars;   // an event's goals: each star is its own goal
                var spr = on ? (UI.ResultStarOn != null ? UI.ResultStarOn : UI.StarFilled) : (UI.ResultStarOff != null ? UI.ResultStarOff : UI.StarEmpty);
                var im = UI.Image(layer, spr != null ? Color.white : on ? UI.Gold : new Color(1, 1, 1, 0.25f), spr != null ? spr : UI.Star, "Star");
                im.preserveAspect = true; im.raycastTarget = false;
                float s = i == 1 ? 84 : 72, x = cx + (i - 1) * step;
                UI.Place(im.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x, -(y + 42)), new Vector2(s, s));
                if (named) Line(layer, labels[i], 26, on ? UI.Parchment : new Color(0.72f, 0.66f, 0.58f, 1f), x - step * 0.5f + 6, y + 84, step - 12, 36, false).fontStyle = FontStyle.Bold;
                if (on) Pop(im.rectTransform, 0.35f + i * 0.2f);
            }
        }

        /// <summary>A hero standing with his feet at a spot: his battle figure in this pose, or his standing picture when he has none.
        /// side: how big his square picture is drawn.</summary>
        internal static void Figure(RectTransform layer, Hero p, string pose, float cx, float foot, float side, int order, bool cheer, Color tint)
        {
            var sh = UI.Image(layer, new Color(0, 0, 0, 0.5f), UI.Soft, "Shadow"); sh.raycastTarget = false;
            At(sh.rectTransform, cx - side * 0.32f, foot - side * 0.07f, side * 0.64f, side * 0.14f);
            var node = UI.Node(p.c.ShortName, layer);
            UI.Place(node, new Vector2(0, 1), new Vector2(0.5f, 0f), new Vector2(cx, -foot), new Vector2(side, side));
            var set = ChibiSet.Load(p.c.id + "_chibi");
            if (set != null)
            {
                string id = set.P(pose, pose == "downed" ? "hurt" : pose, pose == "guard" ? "idle" : "idle");
                var pj = set.poses[id];
                float ax = pj.anchor != null && pj.anchor.Length > 1 ? pj.anchor[0] / set.Canvas : 0.5f, ay = pj.anchor != null && pj.anchor.Length > 1 ? pj.anchor[1] / set.Canvas : 0.96f;
                var raw = UI.Node("Art", node).gameObject.AddComponent<RawImage>();
                raw.texture = set.tex[id]; raw.color = tint; raw.raycastTarget = false;
                if (set.FacesLeft) { raw.uvRect = new Rect(1, 0, -1, 1); ax = 1f - ax; }
                UI.Place(raw.rectTransform, new Vector2(0.5f, 0), new Vector2(ax, 1f - ay), Vector2.zero, new Vector2(side, side));
            }
            else
            {
                var body = p.c.Body(p.costume); if (body == null) body = p.c.GetBattleSprite(p.costume);
                var im = UI.Image(node, p.c.GetTint(p.costume) * tint, body, "Art"); im.type = Image.Type.Simple; im.preserveAspect = true; im.raycastTarget = false;
                UI.Place(im.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(side, side * 0.9f));
            }
            var m = node.gameObject.AddComponent<ResultsMotion>(); m.hop = cheer; m.breathe = !cheer && pose != "downed"; m.seed = order;
        }

        static string Level(Hero p, out bool up)
        {
            up = p.levelUp || p.bondUp;
            if (p.levelUp) return "Level up!  " + p.level;
            if (p.bondUp) return "Bond up!";
            return p.loan ? "On loan" : p.level > 0 ? "Lv " + p.level + (p.max ? "  MAX" : "") : "";
        }

        static void Exp(Transform parent, Hero p, float x, float y, float w)
        {
            var h = UI.Node("Exp", parent);
            At(h, x, y, w, 18);
            var bar = Widgets.Bar(h, p.fill, p.levelUp ? UI.GoldBright : UI.JadeBright, 18);
            UI.Fill((RectTransform)bar.transform.parent);
            if (Settings.ReduceMotion) return;
            float to = Mathf.Clamp01(p.fill);
            bar.fillAmount = 0f;
            UI.Tween(0.9f, k => { if (bar != null) bar.fillAmount = to * UI.EaseOut(Mathf.Clamp01((k - 0.3f) / 0.7f)); });
        }

        /// <summary>His name, level and EXP on a small carved tablet; a tag on its top edge when he gained a level or a bond.</summary>
        static void Plaque(RectTransform layer, Hero p, float x, float y, float w)
        {
            var pl = UI.Image(layer, new Color(0.095f, 0.067f, 0.047f, 0.95f), UI.RoundedSmall, "Plaque"); pl.raycastTarget = false;
            At(pl.rectTransform, x, y, w, 90);
            bool up = p.levelUp || p.bondUp;
            UI.Trim(pl, p.levelUp ? Color.white : UI.SandstoneDark);
            Color c = p.levelUp ? UI.GoldBright : UI.Parchment;
            Line(pl.transform, p.c.ShortName, 27, c, 22, up ? 16 : 12, 128, 36, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            Line(pl.transform, p.level > 0 ? "Lv " + p.level + (p.max ? "  MAX" : "") : "", 27, c, 146, up ? 16 : 12, w - 168, 36, false, TextAnchor.MiddleRight).fontStyle = FontStyle.Bold;
            if (p.fill >= 0) Exp(pl.transform, p, 22, 56, w - 44);
            else if (p.loan) Line(pl.transform, "On loan", 24, UI.Mute, 22, 48, w - 44, 32, false);
            if (!up) return;
            var tag = UI.Image(pl.transform, p.levelUp ? UI.Jade : (Color)new Color32(196, 62, 98, 255), UI.RoundedSmall, "Up"); tag.raycastTarget = false;
            UI.Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(166, 40));
            UI.Trim(tag, UI.Gold);
            var tt = Line(tag.transform, p.levelUp ? "Level up!" : "Bond up!", 26, Color.white, 6, 1, 154, 38, false); tt.fontStyle = FontStyle.Bold;
            Pop(tag.rectTransform, 0.6f);
        }

        /// <summary>The rewards in gold rings along one line, closer together when there are many. A tap explains one.</summary>
        static void RewardRow(RectTransform layer, List<Reward> rewards, float x, float y, float w, float ring, float infoTop)
        {
            if (rewards == null || rewards.Count == 0) return;
            int n = rewards.Count;
            float step = Mathf.Min(200f, w / n), x0 = x + (w - step * n) * 0.5f;
            ring = Mathf.Min(ring, step - 10);
            for (int i = 0; i < n; i++)
            {
                var r = rewards[i];
                var cell = UI.Node(r.name, layer);
                At(cell, x0 + i * step, y, step, ring + 72);
                HeroInfoPopups.TapArea(cell, () => ShowInfo(layer, cell, r, -infoTop, true));
                var spr = UI.RewardRing != null ? UI.RewardRing : UI.GlyphRing;
                var disc = UI.Image(cell, new Color(0.05f, 0.035f, 0.025f, 0.95f), UI.Circle, "Disc"); disc.raycastTarget = false;
                float cx = step * 0.5f;
                At(disc.rectTransform, cx - ring * 0.4f, ring * 0.1f, ring * 0.8f, ring * 0.8f);
                if (r.hero != null)
                {
                    var face = Widgets.RoundFace(cell, r.hero, ring * 0.8f, false);
                    At(face, cx - ring * 0.4f, ring * 0.1f, ring * 0.8f, ring * 0.8f);
                }
                else
                {
                    var ic = UI.Image(cell, r.icon != null ? (r.tint.a > 0 && r.icon == UI.Diamond ? r.tint : Color.white) : r.tint, r.icon != null ? r.icon : UI.Diamond, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
                    At(ic.rectTransform, cx - ring * 0.27f, ring * 0.23f, ring * 0.54f, ring * 0.54f);
                }
                var rim = UI.Image(cell, spr != null ? Color.white : UI.GoldDeep, spr != null ? spr : UI.Ring, "Ring"); rim.raycastTarget = false;
                At(rim.rectTransform, cx - ring * 0.5f, 0, ring, ring);
                if (!string.IsNullOrEmpty(r.tag))
                {
                    var tg = UI.Image(cell, UI.Gold, UI.RoundedSmall, "Tag"); tg.raycastTarget = false;
                    At(tg.rectTransform, cx + 8, -12, 140, 36);
                    Line(tg.transform, r.tag, 22, UI.DarkText, 6, 1, 128, 34, false, TextAnchor.MiddleCenter, 0).fontStyle = FontStyle.Bold;
                }
                var am = Line(cell, r.amount, 30, Color.white, 2, ring, step - 4, 38, false); am.fontStyle = FontStyle.Bold;
                Line(cell, r.name, 24, UI.Parchment, 3, ring + 36, step - 6, 34, false);
            }
        }

        /// <summary>The small news (seeds, an event's own rewards, a new account level), run together so it fits its strip.</summary>
        static void Notes(RectTransform layer, List<string> notes, float x, float y, float w, float h)
        {
            if (notes == null || notes.Count == 0 || h < 24) return;
            var t = Line(layer, string.Join("   ·   ", notes.ToArray()), 27, UI.Parchment, x, y, w, h, false);
            t.resizeTextMinSize = 16;
        }

        /// <summary>Two dark tablets and the gold main action, filling the row.</summary>
        static void Buttons(RectTransform layer, float x, float y, float w, Btn left, Btn middle, Btn main, Action close)
        {
            const float gap = 18, H = 112;
            int small = (left.Valid ? 1 : 0) + (middle.Valid ? 1 : 0);
            float sw = Mathf.Min(260f, (w - gap * small) * 0.235f), mw = main.Valid ? Mathf.Min(660f, w - small * (sw + gap)) : 0;
            float cx = x + (w - (small * (sw + gap) + mw)) * 0.5f;
            foreach (var b in new[] { left, middle })
            {
                if (!b.Valid) continue;
                var act = b.onClick;
                var bt = UI.Button(layer, b.label, () => { close(); act(); }, BtnStyle.Dark, 34);
                At((RectTransform)bt.transform, cx, y, sw, H);
                Snug(bt, 34);
                cx += sw + gap;
            }
            if (!main.Valid) return;
            var a = main.onClick;
            var mb = UI.Button(layer, main.label, () => { close(); a(); }, BtnStyle.Gold, 42);
            At((RectTransform)mb.transform, cx, y, mw, H);
            var mt = Snug(mb, 42);
            if (mt != null) mt.rectTransform.offsetMax = new Vector2(-64, mt.rectTransform.offsetMax.y);
            if (mt != null && !string.IsNullOrEmpty(main.caption))
            {
                mt.rectTransform.offsetMin = new Vector2(mt.rectTransform.offsetMin.x, 38);
                Line(mb.transform, main.caption, 25, UI.DarkText, 20, 66, mw - 84, 36, false, TextAnchor.MiddleCenter, 0);
            }
            if (UI.CtlNext != null)
            {
                var arrow = UI.Image(mb.transform, UI.DarkText, UI.CtlNext, "Arrow"); arrow.preserveAspect = true; arrow.raycastTarget = false;
                UI.Place(arrow.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(44, 44));
            }
        }

        static Text Snug(Button b, int size)
        {
            var t = b.GetComponentInChildren<Text>(true);
            if (t != null) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 22; t.resizeTextMaxSize = size; t.verticalOverflow = VerticalWrapMode.Truncate; }
            return t;
        }
    }

    /// <summary>The small life on the results screens: winners hop, the beaten breathe, the rays turn slowly. Still with Reduce motion on.</summary>
    public class ResultsMotion : MonoBehaviour
    {
        public bool hop, breathe; public float spin; public int seed;
        RectTransform rt; Vector2 home; bool set;

        void Update()
        {
            if (Settings.ReduceMotion) return;
            if (!set) { rt = transform as RectTransform; if (rt == null) return; home = rt.anchoredPosition; set = true; }
            float t = Time.unscaledTime;
            if (spin != 0f) rt.localEulerAngles = new Vector3(0, 0, t * spin);
            if (hop)
            {
                // two quick hops, then a rest, each hero in his own time
                float q = (t * 0.55f + seed * 0.37f) % 1f, a = q < 0.4f ? Mathf.Abs(Mathf.Sin(q / 0.4f * Mathf.PI * 2f)) : 0f;
                rt.anchoredPosition = home + new Vector2(0, a * 26f);
                float s = q < 0.4f ? (a - 0.35f) * 0.05f : Mathf.Sin(t * 3f + seed) * 0.008f;
                rt.localScale = new Vector3(1f - s * 0.6f, 1f + s, 1f);
            }
            else if (breathe) { float s = Mathf.Sin(t * 2.4f + seed * 1.3f) * 0.012f; rt.localScale = new Vector3(1f - s * 0.4f, 1f + s, 1f); }
        }
    }
}
