using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The full-screen results layer (the stage-results mockup): a red ribbon banner with the stage on an obsidian
    /// plaque, each hero's EXP in their painted frame, the rewards in gold rings, a few notes, and three buttons
    /// (the last is the red main action). Used by campaign, event, tower, trial and dungeon results.
    /// </summary>
    public static class ResultsUI
    {
        public class Hero
        {
            public CharacterData c; public int costume, level;
            public float fill = -1f;   // EXP toward the next level; below 0 hides the bar (guests)
            public bool max, levelUp, bondUp;
        }

        public struct Reward
        {
            public Sprite icon; public Color tint; public string amount, name;
            public Reward(Sprite icon, Color tint, string amount, string name) { this.icon = icon; this.tint = tint; this.amount = amount; this.name = name; }
        }

        public struct Btn
        {
            public string label; public Action onClick;
            public Btn(string label, Action onClick) { this.label = label; this.onClick = onClick; }
            public bool Valid { get { return !string.IsNullOrEmpty(label) && onClick != null; } }
        }

        public static RectTransform Show(RectTransform parent, bool won, string headline, string stageLabel, List<Hero> party, List<Reward> rewards,
            List<string> notes, Btn left, Btn middle, Btn main, int stars = -1)
        {
            var screen = UI.Node("Results", parent);
            UI.Fill(screen);
            screen.SetAsLastSibling();
            // a solid backdrop: the battle is over, so it's hidden completely (warm for a win, cooler grey for a loss)
            var veil = CoverScreen.On(UI.Image(screen, Color.white, UI.White, "Backdrop"));
            veil.raycastTarget = true;   // what's behind can't be tapped
            var vg = veil.gameObject.AddComponent<UIGradient>();
            vg.top = won ? (Color)new Color32(46, 30, 20, 255) : (Color)new Color32(30, 28, 32, 255);
            vg.bottom = won ? (Color)new Color32(10, 8, 7, 255) : (Color)new Color32(9, 9, 11, 255);
            // everything else is laid out on a 1920x1080 frame that shrinks to fit shorter or narrower screens
            var layer = UI.Node("Frame", screen);
            UI.Place(layer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(DesignW, DesignH));
            var fit = layer.gameObject.AddComponent<FitDesign>(); fit.width = DesignW; fit.height = DesignH;
            Action close = () => { if (screen != null) UnityEngine.Object.Destroy(screen.gameObject); };

            // the banner: a sun crest over a red ribbon, the word in carved gold, the stage on an obsidian plaque
            var crest = Relic.Sun(layer, 170, 4f);
            crest.anchorMin = crest.anchorMax = new Vector2(0.5f, 1f); crest.anchoredPosition = new Vector2(0, -92);
            Color ribTop = won ? UI.BannerRed : (Color)new Color32(90, 70, 70, 255), ribBottom = won ? UI.BannerRedDeep : (Color)new Color32(46, 34, 34, 255);
            Image ribbon;
            bool painted = UI.ResultBanner != null;
            if (painted)
            {
                // the painted ribbon scroll with its sun crest (the crest is part of the art); dimmed for a defeat
                crest.gameObject.SetActive(false);
                ribbon = UI.Image(layer, won ? Color.white : new Color(0.55f, 0.48f, 0.48f, 1f), UI.ResultBanner, "Ribbon");
                ribbon.preserveAspect = true;
                UI.Place(ribbon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(880, 275));
            }
            else
            {
                ribbon = UI.Image(layer, Color.white, UI.RoundedSmall, "Ribbon");
                UI.Place(ribbon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(760, 132));
                var rg = ribbon.gameObject.AddComponent<UIGradient>(); rg.top = ribTop; rg.bottom = ribBottom;
                UI.Trim(ribbon, won ? UI.GoldBright : UI.SandstoneDark);
            }
            if (!painted) foreach (var side in new[] { -1f, 1f })
            {
                // ribbon tails
                var tail = UI.Image(layer, ribBottom, UI.Triangle, "Tail");
                tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0.5f, 1);
                tail.rectTransform.sizeDelta = new Vector2(90, 96);
                tail.rectTransform.anchoredPosition = new Vector2(side * 410, -158);
                tail.rectTransform.localEulerAngles = new Vector3(0, 0, side < 0 ? 0 : 180);
                tail.transform.SetSiblingIndex(ribbon.transform.GetSiblingIndex());
            }
            var word = UI.Text(ribbon.transform, (headline ?? (won ? "Victory" : "Defeat")).ToUpperInvariant(), 92, won ? UI.Gold : (Color)new Color32(255, 160, 150, 255), TextAnchor.MiddleCenter, true, FontStyle.Bold);
            if (painted) { word.rectTransform.anchorMin = new Vector2(0.2f, 0.15f); word.rectTransform.anchorMax = new Vector2(0.8f, 0.65f); /* the red panel of the art */ word.rectTransform.offsetMin = word.rectTransform.offsetMax = Vector2.zero; }
            else UI.Fill(word.rectTransform, 24, 4, 24, 8);
            word.resizeTextForBestFit = true; word.resizeTextMinSize = 36; word.resizeTextMaxSize = 92; word.verticalOverflow = VerticalWrapMode.Truncate;
            if (won) { var wg = word.gameObject.AddComponent<UIGradient>(); wg.top = UI.GoldBright; wg.bottom = UI.GoldDeep; }
            var wo = word.gameObject.AddComponent<Outline>(); wo.effectColor = new Color32(60, 20, 8, 255); wo.effectDistance = new Vector2(3, -3);
            var plaque = UI.Image(layer, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.96f), UI.Pill, "Stage");
            UI.Place(plaque.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, painted ? -222 : -214), new Vector2(660, 58));
            UI.Trim(plaque, UI.GoldDeep);
            var st = UI.Text(plaque.transform, stageLabel ?? "", 28, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Normal);
            UI.Fill(st.rectTransform, 16, 2, 16, 2);
            st.resizeTextForBestFit = true; st.resizeTextMinSize = 16; st.resizeTextMaxSize = 28; st.verticalOverflow = VerticalWrapMode.Truncate;

            // the frame's vertical budget (1080): banner and plaque to 280, stars to 352, party, rewards, notes, buttons from 960
            float y = -292, partyH = 300;
            if (stars >= 0)
            {
                // the stage rating: three carved stars in their own row under the plaque, lit for each one earned, popping in one by one
                var row = UI.Node("Stars", layer);
                UI.Place(row, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -284), new Vector2(300, 70));
                UI.HLayout(row, 10, 0, TextAnchor.MiddleCenter);
                for (int i = 0; i < 3; i++)
                {
                    bool on = i < stars;
                    var spr = on ? (UI.ResultStarOn != null ? UI.ResultStarOn : UI.StarFilled) : (UI.ResultStarOff != null ? UI.ResultStarOff : UI.StarEmpty);
                    var st2 = UI.Image(row, spr != null ? Color.white : (on ? UI.Gold : new Color(1, 1, 1, 0.25f)), spr != null ? spr : UI.Star, "Star");
                    st2.preserveAspect = true;
                    float sz = i == 1 ? 70 : 58;
                    UI.Size(st2, sz, sz);
                    if (on)
                    {
                        var rt = st2.rectTransform; float delay = 0.35f + i * 0.22f;
                        rt.localScale = Vector3.zero;
                        UI.Tween(delay + 0.3f, k => { if (rt != null) { float t = Mathf.Clamp01((k * (delay + 0.3f) - delay) / 0.3f); rt.localScale = Vector3.one * (t <= 0 ? 0 : 1f + 0.25f * Mathf.Sin(t * Mathf.PI)); } });
                    }
                }
                y = -360; partyH = 290;
            }
            if (party != null && party.Count > 0) { PartyPanel(layer, party, y, partyH); y -= partyH + 8; }
            if (rewards != null && rewards.Count > 0) { RewardsPanel(layer, rewards, y); y -= RewardsH + 6; }

            // a few notes (stars, first clear, unlocks; or the defeat advice) in the space left above the buttons;
            // more lines than fit shrink to fit rather than run under the buttons
            if (notes != null && notes.Count > 0)
            {
                float bottom = -(DesignH - ButtonsTop) - 4;
                var nt = UI.Text(layer, string.Join("\n", notes.ToArray()), 21, UI.Parchment, TextAnchor.MiddleCenter);
                UI.Place(nt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1400, Mathf.Max(30f, y - bottom)));
                nt.resizeTextForBestFit = true; nt.resizeTextMinSize = 14; nt.resizeTextMaxSize = 21;
                nt.verticalOverflow = VerticalWrapMode.Truncate;
                UI.Shadow(nt, 2);
            }

            // two dark tablets and the red main action
            var buttons = UI.Node("Buttons", layer);
            UI.Place(buttons, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(1300, ButtonsTop - 22));
            UI.HLayout(buttons, 40, 0, TextAnchor.MiddleCenter);
            if (left.Valid)
            {
                var a = left.onClick;
                var lb = UI.Button(buttons, left.label, () => { close(); a(); }, BtnStyle.Dark, 32);
                UI.Size(lb, 300, 86);
                if (left.label == "Home" && Game.DB.MenuIcon("home") != null) UI.IconLabel(lb, Game.DB.MenuIcon("home"), 44);
            }
            if (middle.Valid)
            {
                var a = middle.onClick;
                var mb = UI.Button(buttons, middle.label, () => { close(); a(); }, BtnStyle.Dark, 32);
                UI.Size(mb, Mathf.Max(300, middle.label.Length * 18 + 120), 86);
                if ((middle.label.StartsWith("Retry") || middle.label.StartsWith("Again") || middle.label.StartsWith("Try again")) && UI.CtlAuto != null) UI.IconLabel(mb, UI.CtlAuto, 44);
            }
            if (main.Valid)
            {
                var a = main.onClick;
                var nb = UI.Button(buttons, main.label, () => { close(); a(); }, BtnStyle.Banner, 40);
                UI.Size(nb, Mathf.Max(380, main.label.Length * 22 + 140), 98);
                var nt = nb.GetComponentInChildren<Text>(true);
                if (nt != null) { nt.resizeTextForBestFit = true; nt.resizeTextMinSize = 22; nt.resizeTextMaxSize = nt.fontSize; nt.rectTransform.offsetMax = new Vector2(-70, nt.rectTransform.offsetMax.y); }
                if (UI.CtlNext != null)
                {
                    var arrow = UI.Image(nb.transform, Color.white, UI.CtlNext, "Arrow"); arrow.preserveAspect = true; arrow.raycastTarget = false;
                    UI.Place(arrow.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(46, 46));
                }
            }

            // a short rise-in so the screen arrives rather than pops
            var cg = screen.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            UI.Tween(0.35f, k => { if (cg != null) { cg.alpha = k; layer.anchoredPosition = new Vector2(0, -30 * (1 - k)); } });
            return screen;
        }

        const float DesignW = 1920f, DesignH = 1080f;
        const float ButtonsTop = 120f;   // the buttons' row height from the bottom (22 margin + 98)
        const float RewardsH = 206f;

        static void PartyPanel(RectTransform layer, List<Hero> party, float y, float h)
        {
            var pp = UI.Panel(layer, new Color(0.07f, 0.058f, 0.049f, 0.94f));
            UI.Place(pp.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1240, h));
            float k = h / 340f;   // a shorter panel scales its cards down
            SectionTitle(pp.transform, "Party EXP");
            var row = UI.Node("Party", pp.transform);
            UI.Fill(row, 30, 56, 30, 16);
            UI.HLayout(row, 26, 0, TextAnchor.MiddleCenter);
            foreach (var pr in party)
            {
                var cell = UI.Node(pr.c.ShortName, row);
                UI.Size(cell, 196, 270 * k);
                var card = UI.Image(cell, new Color32(33, 27, 23, 255), UI.RoundedSmall, "Card");
                UI.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(166 * k, 218 * k));
                var art = Widgets.PortraitBox(card.transform, pr.c.GetPortrait(pr.costume), pr.c.GetTint(pr.costume));
                var frame = UI.CardFrameFor(pr.c);
                if (frame != null)
                {
                    var w = Widgets.FrameWindow;
                    art.rectTransform.anchorMin = new Vector2(w.x, w.y); art.rectTransform.anchorMax = new Vector2(w.z, w.w);
                    art.rectTransform.offsetMin = art.rectTransform.offsetMax = Vector2.zero;
                    var fi = UI.Image(card.transform, Color.white, frame, "Frame");
                    UI.Fill(fi.rectTransform, -2, -2, -2, -2);
                    if (frame == UI.CardFrameMax) MaxFrameFX.Attach(fi); else if (pr.c.rarity >= 5) MaxFrameFX.AttachGold(fi);
                    card.color = new Color(0, 0, 0, 0);
                }
                else UI.Fill(art.rectTransform, 6, 6, 6, 6);
                var el = UI.ElementIcon(card.transform, pr.c.element, 34);
                UI.Place(el.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -16), new Vector2(34, 34));
                var nm = UI.Text(card.transform, pr.c.ShortName, 22, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                nm.rectTransform.anchorMin = new Vector2(0.1f, 0.06f); nm.rectTransform.anchorMax = new Vector2(0.9f, 0.17f);
                nm.rectTransform.offsetMin = nm.rectTransform.offsetMax = Vector2.zero;
                nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 12; nm.resizeTextMaxSize = 22; nm.verticalOverflow = VerticalWrapMode.Truncate;
                if (pr.fill >= 0)
                {
                    var barHolder = UI.Node("Exp", cell);
                    UI.Place(barHolder, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(170, 16));
                    var bar = Widgets.Bar(barHolder, pr.fill, UI.JadeBright, 16);
                    UI.Fill((RectTransform)bar.transform.parent);
                }
                string lvl = pr.level > 0 ? "Lv " + pr.level + (pr.max ? "  ·  MAX" : "") + (pr.fill < 0 ? "  ·  guest" : "") : "";
                // a level or bond gained shows on the level line (green or pink), clear of the hero's face
                string up = pr.levelUp ? "<color=#35c48d>LEVEL UP</color>" : pr.bondUp ? "<color=#ff6a8a>BOND UP</color>" : "";
                if (up.Length > 0) lvl = lvl.Length > 0 ? lvl + "  " + up : up;
                var lv = UI.Text(cell, lvl, 20, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Place(lv.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(196, 26));
                lv.resizeTextForBestFit = true; lv.resizeTextMinSize = 12; lv.resizeTextMaxSize = 20;
                if (up.Length > 0)
                {
                    // a small pop once the screen has arrived
                    var lrt = lv.rectTransform;
                    UI.Tween(0.9f, t => { if (lrt != null) { float q = Mathf.Clamp01((t - 0.55f) / 0.45f); lrt.localScale = Vector3.one * (1f + 0.22f * Mathf.Sin(q * Mathf.PI)); } });
                }
            }
        }

        static void RewardsPanel(RectTransform layer, List<Reward> rewards, float y)
        {
            var rp = UI.Panel(layer, new Color(0.07f, 0.058f, 0.049f, 0.94f));
            UI.Place(rp.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(Mathf.Max(560, rewards.Count * 220 + 80), RewardsH));
            SectionTitle(rp.transform, "Rewards");
            var row = UI.Node("Rewards", rp.transform);
            UI.Fill(row, 30, 44, 30, 4);
            UI.HLayout(row, 30, 0, TextAnchor.MiddleCenter);
            foreach (var r in rewards)
            {
                var cell = UI.Node(r.name, row);
                UI.Size(cell, 190, 156);
                var ringSprite = UI.RewardRing != null ? UI.RewardRing : UI.GlyphRing;
                var ring = UI.Image(cell, ringSprite != null ? Color.white : UI.GoldDeep, ringSprite != null ? ringSprite : UI.Ring, "Ring");
                UI.Place(ring.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(98, 98));
                var disc = UI.Image(ring.transform, new Color(0.05f, 0.04f, 0.035f, 0.9f), UI.Circle, "Disc");
                UI.Fill(disc.rectTransform, 16, 16, 16, 16);
                disc.transform.SetAsFirstSibling();
                var ic = UI.Image(ring.transform, r.icon != null ? Color.white : r.tint, r.icon != null ? r.icon : UI.Diamond, "Icon");
                ic.preserveAspect = true;
                UI.Fill(ic.rectTransform, 24, 24, 24, 24);
                var amt = UI.Text(cell, r.amount, 28, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(amt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(190, 34));
                amt.resizeTextForBestFit = true; amt.resizeTextMinSize = 14; amt.resizeTextMaxSize = 28;
                var nm = UI.Text(cell, r.name, 19, UI.Mute, TextAnchor.MiddleCenter);
                UI.Place(nm.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(190, 26));
                nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 12; nm.resizeTextMaxSize = 19;
            }
        }

        static void SectionTitle(Transform panel, string title)
        {
            var t = UI.Text(panel, title.ToUpperInvariant(), 30, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            t.rectTransform.anchorMin = new Vector2(0, 1); t.rectTransform.anchorMax = new Vector2(1, 1); t.rectTransform.pivot = new Vector2(0.5f, 1);
            t.rectTransform.sizeDelta = new Vector2(0, 44); t.rectTransform.anchoredPosition = new Vector2(0, -8);
            foreach (var side in new[] { -1f, 1f })
            {
                var g = UI.Image(panel, UI.Gold, UI.Diamond, "Gem");
                g.rectTransform.anchorMin = g.rectTransform.anchorMax = new Vector2(0.5f, 1);
                g.rectTransform.sizeDelta = new Vector2(14, 14); g.rectTransform.anchoredPosition = new Vector2(side * (title.Length * 11 + 40), -30);
            }
        }
    }

    /// <summary>Scales a fixed-size design frame (such as the 1920x1080 results layout) down to fit its parent, never up.</summary>
    public class FitDesign : MonoBehaviour
    {
        public float width = 1920f, height = 1080f;

        void LateUpdate()
        {
            var rt = transform as RectTransform;
            var p = rt != null ? rt.parent as RectTransform : null;
            if (p == null) return;
            var r = p.rect;
            if (r.width <= 1 || r.height <= 1) return;
            float k = Mathf.Min(1f, Mathf.Min(r.width / width, r.height / height));
            rt.localScale = new Vector3(k, k, 1);
        }
    }
}
