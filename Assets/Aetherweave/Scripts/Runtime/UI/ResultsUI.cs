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
    public static partial class ResultsUI
    {
        public class Hero
        {
            public CharacterData c; public int costume, level;
            public float fill = -1f;   // EXP toward the next level; below 0 hides the bar (guests)
            public bool max, levelUp, bondUp;
            public string pose;        // how he looks after a loss (a chibi pose), or null
            public bool loan;          // lent for the fight (level is the level he fought at)
        }

        public struct Reward
        {
            public Sprite icon; public Color tint; public string amount, name;
            public CharacterData hero;   // a hero who joined: his portrait fills the ring
            public string tag;   // a small gold tag on the ring's corner ("+20 first 3★"), or null
            public Reward(Sprite icon, Color tint, string amount, string name) { this.icon = icon; this.tint = tint; this.amount = amount; this.name = name; this.tag = null; this.hero = null; }

            /// <summary>A hero from the mission: "Joined!", or what his duplicate gave.</summary>
            public static Reward Of(MissionHeroes.Joined j)
            {
                var r = new Reward(null, UI.Gold, j.dupLabel ?? "Joined!", j.hero.ShortName);
                r.hero = j.hero;
                return r;
            }
        }

        public struct Btn
        {
            public string label; public Action onClick;
            public string caption;   // a second, smaller line on the button ("New: Level up"), or null
            public Btn(string label, Action onClick) { this.label = label; this.onClick = onClick; this.caption = null; }
            public bool Valid { get { return !string.IsNullOrEmpty(label) && onClick != null; } }
        }

        public static RectTransform Show(RectTransform parent, bool won, string headline, string stageLabel, List<Hero> party, List<Reward> rewards,
            List<string> notes, Btn left, Btn middle, Btn main, int stars = -1, string[] starLabels = null, string stageTag = null, bool[] lit = null, Fight fight = null)
        {
            if (fight != null && party != null && party.Count > 0) return Staged(parent, won, headline, stageLabel, party, rewards, notes, left, middle, main, stars, starLabels, stageTag, lit, fight);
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
            word.resizeTextForBestFit = true; word.resizeTextMinSize = 36; word.resizeTextMaxSize = Mathf.Clamp(Mathf.FloorToInt(528f / (0.74f * Mathf.Max(1, word.text.Length))), 36, 92);   // a longer headline stays on one line of the ribbon
            word.verticalOverflow = VerticalWrapMode.Truncate;
            if (won) { var wg = word.gameObject.AddComponent<UIGradient>(); wg.top = UI.GoldBright; wg.bottom = UI.GoldDeep; }
            var wo = word.gameObject.AddComponent<Outline>(); wo.effectColor = new Color32(60, 20, 8, 255); wo.effectDistance = new Vector2(3, -3);
            var plaque = UI.Image(layer, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.96f), UI.Pill, "Stage");
            UI.Place(plaque.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, painted ? -222 : -214), new Vector2(660, 58));
            UI.Trim(plaque, UI.GoldDeep);
            var st = UI.Text(plaque.transform, stageLabel ?? "", 28, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Normal);
            UI.Fill(st.rectTransform, 16, 2, 16, 2);
            st.resizeTextForBestFit = true; st.resizeTextMinSize = 16; st.resizeTextMaxSize = 28; st.verticalOverflow = VerticalWrapMode.Truncate;
            if (!string.IsNullOrEmpty(stageTag))
            {
                // owner, 20 Dec: "First clear!" as a stamped tag on the plaque's corner, not a line of small print
                var tagImg = UI.Image(plaque.transform, UI.Jade, UI.RoundedSmall, "Tag");
                UI.Place(tagImg.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-30, 0), new Vector2(190, 44));
                UI.Trim(tagImg, UI.Gold);
                tagImg.rectTransform.localEulerAngles = new Vector3(0, 0, -7);
                var tt = UI.Text(tagImg.transform, stageTag, 26, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Fill(tt.rectTransform, 8, 2, 8, 2);
                tt.resizeTextForBestFit = true; tt.resizeTextMinSize = 18; tt.resizeTextMaxSize = 26;
                UI.Shadow(tt, 2);
                var trt = tagImg.rectTransform;
                UI.Tween(0.7f, k => { if (trt != null) { float q = Mathf.Clamp01((k - 0.5f) / 0.5f); trt.localScale = Vector3.one * (q <= 0 ? 0 : 1f + 0.3f * Mathf.Sin(q * Mathf.PI)); } });
            }

            // the frame's vertical budget (1080): banner and plaque to 280, stars to 352, party, rewards, notes, buttons from 960
            float y = -292, partyH = 300;
            if (stars >= 0)
            {
                // the stage rating: three carved stars in their own row under the plaque, lit for each one earned, popping in one by one
                // owner, 20 Dec: each star has its condition under it, at a size you can read on a phone; a missed one is dimmed
                bool labelled = starLabels != null && starLabels.Length >= 3;
                var row = UI.Node("Stars", layer);
                UI.Place(row, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -282), new Vector2(labelled ? 960 : 300, labelled ? 104 : 70));
                UI.HLayout(row, labelled ? 0 : 10, 0, TextAnchor.UpperCenter);
                for (int i = 0; i < 3; i++)
                {
                    bool on = lit != null ? i < lit.Length && lit[i] : i < stars;   // an event's goals: each star is its own goal
                    var col = UI.Node("Star" + i, row);
                    UI.Size(col, labelled ? 320 : (i == 1 ? 70 : 58), labelled ? 104 : 70);
                    var spr = on ? (UI.ResultStarOn != null ? UI.ResultStarOn : UI.StarFilled) : (UI.ResultStarOff != null ? UI.ResultStarOff : UI.StarEmpty);
                    var st2 = UI.Image(col, spr != null ? Color.white : (on ? UI.Gold : new Color(1, 1, 1, 0.25f)), spr != null ? spr : UI.Star, "Star");
                    st2.preserveAspect = true;
                    float sz = i == 1 ? 70 : 58;
                    UI.Place(st2.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -35), new Vector2(sz, sz));
                    if (labelled)
                    {
                        var lab = UI.Text(col, starLabels[i], 26, on ? UI.Parchment : new Color(0.55f, 0.48f, 0.42f, 1f), TextAnchor.MiddleCenter, true, FontStyle.Bold);
                        UI.Place(lab.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(310, 32));
                        lab.resizeTextForBestFit = true; lab.resizeTextMinSize = 20; lab.resizeTextMaxSize = 26;
                        UI.Shadow(lab, 2);
                    }
                    if (on)
                    {
                        var rt = st2.rectTransform; float delay = 0.35f + i * 0.22f;
                        rt.localScale = Vector3.zero;
                        UI.Tween(delay + 0.3f, k => { if (rt != null) { float t = Mathf.Clamp01((k * (delay + 0.3f) - delay) / 0.3f); rt.localScale = Vector3.one * (t <= 0 ? 0 : 1f + 0.25f * Mathf.Sin(t * Mathf.PI)); } });
                    }
                }
                if (labelled) { y = -392; partyH = 270; } else
                y = -360; partyH = 290;
            }
            if (party != null && party.Count > 0) { PartyPanel(layer, party, y, partyH); y -= partyH + 8; }
            if (rewards != null && rewards.Count > 0) { RewardsPanel(layer, rewards, y); y -= RewardsH + 6; }

            // a few notes (stars, first clear, unlocks; or the defeat advice) in the space left above the buttons;
            // more lines than fit shrink to fit rather than run under the buttons
            if (notes != null && notes.Count > 0)
            {
                float bottom = -(DesignH - ButtonsTop) - 4;
                var nt = UI.Text(layer, string.Join("\n", notes.ToArray()), 26, UI.Parchment, TextAnchor.MiddleCenter);   // 26 (was 21): readable on a phone
                UI.Place(nt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1400, Mathf.Max(30f, y - bottom)));
                nt.resizeTextForBestFit = true; nt.resizeTextMinSize = 18; nt.resizeTextMaxSize = 26;
                nt.verticalOverflow = VerticalWrapMode.Truncate;
                UI.Shadow(nt, 2);
            }

            // two dark tablets and the red main action
            var buttons = UI.Node("Buttons", layer);
            UI.Place(buttons, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(1300, ButtonsTop - 20));
            UI.HLayout(buttons, 40, 0, TextAnchor.MiddleCenter);
            if (left.Valid)
            {
                var a = left.onClick;
                var lb = UI.Button(buttons, left.label, () => { close(); a(); }, BtnStyle.Dark, 32);
                UI.Size(lb, 300, 100);
                if (left.label == "Home" && Game.DB.MenuIcon("home") != null) UI.IconLabel(lb, Game.DB.MenuIcon("home"), 44);
            }
            if (middle.Valid)
            {
                var a = middle.onClick;
                var mb = UI.Button(buttons, middle.label, () => { close(); a(); }, BtnStyle.Dark, 32);
                UI.Size(mb, Mathf.Max(300, middle.label.Length * 18 + 120), 100);
                if ((middle.label.StartsWith("Retry") || middle.label.StartsWith("Again") || middle.label.StartsWith("Try again")) && UI.CtlAuto != null) UI.IconLabel(mb, UI.CtlAuto, 44);
            }
            if (main.Valid)
            {
                var a = main.onClick;
                var nb = UI.Button(buttons, main.label, () => { close(); a(); }, BtnStyle.Banner, 40);
                UI.Size(nb, Mathf.Max(380, main.label.Length * 22 + 140), 100);
                var nt = nb.GetComponentInChildren<Text>(true);
                if (nt != null) { nt.resizeTextForBestFit = true; nt.resizeTextMinSize = 22; nt.resizeTextMaxSize = nt.fontSize; nt.rectTransform.offsetMax = new Vector2(-70, nt.rectTransform.offsetMax.y); }
                if (nt != null && !string.IsNullOrEmpty(main.caption))
                {
                    // a second line under the label (what's new), the label nudged up to make room
                    nt.rectTransform.offsetMin = new Vector2(nt.rectTransform.offsetMin.x, 30);
                    var cap = UI.Text(nb.transform, main.caption, 24, UI.Parchment, TextAnchor.MiddleCenter);
                    UI.Place(cap.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 8), new Vector2(0, 30));
                    cap.rectTransform.anchorMax = new Vector2(1, 0); cap.rectTransform.offsetMin = new Vector2(20, 6); cap.rectTransform.offsetMax = new Vector2(-70, 36);
                    cap.resizeTextForBestFit = true; cap.resizeTextMinSize = 18; cap.resizeTextMaxSize = 24; cap.raycastTarget = false;
                }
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
        const float ButtonsTop = 120f;   // the buttons' row height from the bottom (20 margin + 100)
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
                string lvl = pr.level > 0 ? "Lv " + pr.level + (pr.max ? "  ·  MAX" : "") + (pr.loan ? "  ·  On loan" : "") : "";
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
            UI.Place(rp.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(Mathf.Clamp(rewards.Count * 220 + 80, 560, 1860), RewardsH));
            SectionTitle(rp.transform, "Rewards");
            var row = UI.Node("Rewards", rp.transform);
            UI.Fill(row, 30, 44, 30, 4);
            UI.HLayout(row, rewards.Count > 8 ? 10 : 30, 0, TextAnchor.MiddleCenter);
            foreach (var r in rewards)
            {
                var cell = UI.Node(r.name, row);
                UI.Size(cell, 190, 156);
                var item = r;
                HeroInfoPopups.TapArea(cell, () => ShowInfo(layer, cell, item, y - RewardsH));   // what it is, on a tap (Kyle, 28 Dec)
                var ringSprite = UI.RewardRing != null ? UI.RewardRing : UI.GlyphRing;
                var ring = UI.Image(cell, ringSprite != null ? Color.white : UI.GoldDeep, ringSprite != null ? ringSprite : UI.Ring, "Ring");
                UI.Place(ring.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(98, 98));
                var disc = UI.Image(ring.transform, new Color(0.05f, 0.04f, 0.035f, 0.9f), UI.Circle, "Disc");
                UI.Fill(disc.rectTransform, 16, 16, 16, 16);
                disc.transform.SetAsFirstSibling();
                if (r.hero != null)
                {
                    var pb = Widgets.PortraitBox(ring.transform, r.hero.GetPortrait(0), r.hero.GetTint(0));
                    UI.Fill(pb.rectTransform, 12, 12, 12, 12);
                }
                else
                {
                    var ic = UI.Image(ring.transform, r.icon != null ? Color.white : r.tint, r.icon != null ? r.icon : UI.Diamond, "Icon");
                    ic.preserveAspect = true;
                    UI.Fill(ic.rectTransform, 24, 24, 24, 24);
                }
                if (!string.IsNullOrEmpty(r.tag))
                {
                    // a small gold tag on the ring's corner (the first-3-stars bonus is part of the gems shown)
                    var tg = UI.Image(cell, UI.Gold, UI.RoundedSmall, "Tag");
                    UI.Place(tg.rectTransform, new Vector2(0.5f, 1), new Vector2(0f, 0.5f), new Vector2(18, -6), new Vector2(170, 36));
                    var tgt = UI.Text(tg.transform, r.tag, 22, new Color32(42, 26, 8, 255), TextAnchor.MiddleCenter, true, FontStyle.Bold);
                    UI.Fill(tgt.rectTransform, 6, 1, 6, 1);
                    tgt.resizeTextForBestFit = true; tgt.resizeTextMinSize = 16; tgt.resizeTextMaxSize = 22;
                }
                var amt = UI.Text(cell, r.amount, 28, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(amt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(190, 34));
                amt.resizeTextForBestFit = true; amt.resizeTextMinSize = 14; amt.resizeTextMaxSize = 28;
                var nm = UI.Text(cell, r.name, 22, UI.Mute, TextAnchor.MiddleCenter);
                UI.Place(nm.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(190, 26));
                nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 16; nm.resizeTextMaxSize = 22;
            }
        }

        /// <summary>What a reward is, in a sentence or two: its title and text for the drop bar. Null text: nothing to say.</summary>
        public static string Info(Reward r, out string title)
        {
            title = r.name;
            if (r.hero != null)
            {
                title = r.hero.displayName;
                if (r.amount != "Joined!") return "You already had " + r.hero.ShortName + ", so you got his Totems instead. Spend them on his Ascend tab to raise his rank.";
                return ElementInfo.Name(r.hero.element) + " " + ClassInfo.Name(r.hero.Class) + ". He's joined you for good. Open Heroes to train him and add him to your team.";
            }
            switch (r.name)
            {
                case "Aether Gems": return "Spend these on summons. The first clear of a stage gives the most.";
                case "Beans": title = "Cacao Beans"; return "The city's money. Use them to train heroes and level up their moves.";
                case "Hero EXP each": title = "Hero EXP"; return "Every hero of yours who fought earns this much. Enough EXP raises a hero's level and makes him stronger.";
                case "Bond each": title = "Bond"; return "Every hero of yours who fought grows closer to you. Higher bonds open his stories and raise his stats a little.";
                case "Account EXP": return "Raises your own level. Each new level gives you more stamina and refills it.";
                case "Beyond Threads": return "You get these for finishing a chapter. Trade them in the Bound from Beyond shop.";
                case "Kept": title = r.amount; return "A relic from the Depths, yours to keep. Equip it on a hero's Stats tab to make him stronger.";
            }
            return null;
        }

        /// <summary>The drop bar under a tapped reward: its name and what it's for. Nothing in it can be pressed; a tap anywhere
        /// outside it puts it away.</summary>
        static void ShowInfo(RectTransform layer, RectTransform cell, Reward r, float top, bool above = false)
        {
            string title, text = Info(r, out title);
            if (text == null || layer == null || cell == null) return;
            var old = layer.Find("RewardInfo");
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            const float W = 720f, H = 156f;
            float x = layer.InverseTransformPoint(cell.TransformPoint(cell.rect.center)).x;
            float bx = Mathf.Clamp(x, -(DesignW - W) * 0.5f + 20f, (DesignW - W) * 0.5f - 20f);
            var root = UI.Node("RewardInfo", layer);
            UI.Fill(root);
            root.SetAsLastSibling();
            AudioManager.I.Sfx("open");
            // everywhere outside the bar: far wider than the frame, which is narrower than a phone's screen
            var outside = UI.Hit(root, () => { if (root != null) UnityEngine.Object.Destroy(root.gameObject); });
            UI.Place(outside.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(DesignW * 3f, DesignH * 3f));
            var bar = UI.Node("Bar", root);
            UI.Place(bar, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(bx, top + 4f), new Vector2(W, H + 16f));
            if (above) UI.Place(bar, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(bx, top), new Vector2(W, H + 16f));   // the rings sit low on the screen
            var tip = UI.Image(bar, UI.Gold, UI.Diamond, "Pointer"); tip.raycastTarget = false;
            UI.Place(tip.rectTransform, new Vector2(0.5f, above ? 0 : 1), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Clamp(x - bx, -W * 0.5f + 40f, W * 0.5f - 40f), above ? 16f : -16f), new Vector2(34, 34));
            var box = UI.Image(bar, new Color(0.07f, 0.058f, 0.049f, 0.99f), UI.RoundedSmall, "Box");
            UI.Fill(box.rectTransform, 0, above ? 0 : 16, 0, above ? 16 : 0);
            box.raycastTarget = true;   // a tap on the bar itself does nothing
            UI.Trim(box, UI.Gold, true);
            var tt = UI.Text(box.transform, title, 32, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Fill(tt.rectTransform, 28, 12, 28, 106); tt.raycastTarget = false;
            tt.resizeTextForBestFit = true; tt.resizeTextMinSize = 22; tt.resizeTextMaxSize = 32;
            var bt = UI.Text(box.transform, text, 26, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(bt.rectTransform, 28, 54, 28, 10); bt.raycastTarget = false;
            bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 20; bt.resizeTextMaxSize = 26;
            var g = bar.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0f;
            bar.localScale = new Vector3(1f, 0.2f, 1f);
            UI.Tween(0.16f, k => { if (bar == null) return; g.alpha = k; bar.localScale = new Vector3(1f, Mathf.Lerp(0.2f, 1f, UI.EaseOut(k)), 1f); });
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
