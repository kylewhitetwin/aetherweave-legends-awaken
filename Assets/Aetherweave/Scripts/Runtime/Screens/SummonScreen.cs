using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    public class SummonScreen : GameScreen
    {
        static int bannerIndex;

        List<BannerData> Banners()
        {
            var l = new List<BannerData>();
            foreach (var b in Game.DB.gacha.banners) if (b.enabled) l.Add(b);
            return l;
        }

        public override void Build()
        {
            var cfg = Game.DB.gacha;
            var banners = Banners();
            if (banners.Count == 0)
            {
                var t = UI.Text(root, "No banners are enabled. Add one in Aetherweave > Labs > Gacha Lab.", 30, UI.Mute, TextAnchor.MiddleCenter);
                UI.Fill(t.rectTransform);
                return;
            }
            bannerIndex = Mathf.Clamp(bannerIndex, 0, banners.Count - 1);
            var b = banners[bannerIndex];
            var p = Game.Pity(b.id);

            var left = UI.Node("Left", root);
            left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-460, -30);
            UI.VLayout(left, 14);
            Widgets.Header(left, "Summon", "Each summon costs " + cfg.costPerPull + " Aether Gems or one Summon Ticket (you have " + Game.Save.tickets + "). A 4-star or better every " + cfg.pity4 + " summons; a 5-star by summon " + cfg.hardPity + ".");
            var art = Widgets.PortraitBox(left, b.image, Color.white, "Banner");
            UI.Size(art, -1, 690);
            UI.Outline(art, UI.GoldDark, 3);
            var capBg = UI.Image(art.transform, Color.white, UI.White, "Caption");
            capBg.rectTransform.anchorMin = new Vector2(0, 0); capBg.rectTransform.anchorMax = new Vector2(1, 0); capBg.rectTransform.pivot = new Vector2(0.5f, 0);
            capBg.rectTransform.sizeDelta = new Vector2(0, 120);
            var cg = capBg.gameObject.AddComponent<UIGradient>(); cg.top = new Color(0.04f, 0.02f, 0.08f, 0); cg.bottom = new Color(0.04f, 0.02f, 0.08f, 0.92f);
            var bn = UI.Text(capBg.transform, b.name, 40, UI.Ink, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Fill(bn.rectTransform, 24, 0, 24, 50);
            var bs = UI.Text(capBg.transform, b.subtitle, 26, UI.Gold, TextAnchor.LowerLeft, true, FontStyle.Italic);
            UI.Fill(bs.rectTransform, 24, 70, 24, 14);

            // rate-up 4-stars as portrait icons down the banner's right edge
            var f4 = new List<CharacterData>();
            foreach (var f in b.featured4) if (f != null) f4.Add(f);
            if (f4.Count > 0)
            {
                var col = UI.Image(art.transform, new Color(0.04f, 0.02f, 0.08f, 0.72f), UI.Rounded, "RateUp");
                var crt = col.rectTransform;
                crt.anchorMin = new Vector2(1, 0.5f); crt.anchorMax = new Vector2(1, 0.5f); crt.pivot = new Vector2(1, 0.5f);
                float h = 56 + f4.Count * 152;
                crt.sizeDelta = new Vector2(150, h); crt.anchoredPosition = new Vector2(-14, 20);
                UI.Outline(col, UI.RarityColor(4), 2);
                var lbl = UI.Text(col.transform, "Rate-up", 20, UI.RarityColor(4), TextAnchor.UpperCenter, true, FontStyle.Bold);
                UI.Place(lbl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(150, 26));
                var st = UI.Stars(col.transform, 4, 16, UI.RarityColor(4));
                UI.Place(st, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(68, 16));
                for (int i = 0; i < f4.Count; i++)
                {
                    var ch = f4[i];
                    var fr = UI.Image(col.transform, UI.RarityColor(4), UI.Rounded, ch.id);
                    UI.Place(fr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -58 - i * 152), new Vector2(120, 120));
                    var pb = Widgets.PortraitBox(fr.transform, ch.portrait, Color.white);
                    UI.Fill(pb.rectTransform, 3, 3, 3, 3);
                    var ei = UI.ElementIcon(fr.transform, ch.element, 28);
                    UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -4), new Vector2(28, 28));
                    var nm = UI.Text(col.transform, ch.ShortName, 18, UI.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
                    UI.Shadow(nm, 2);
                    UI.Place(nm.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180 - i * 152), new Vector2(146, 26));
                    UI.Click(fr, () => { HeroDetailScreen.BackTo = ScreenId.Summon; GameRoot.I.Navigate(ScreenId.HeroDetail, ch); });
                }
            }
            var pr = Widgets.Row(left, 80, 18);
            var one = UI.Button(pr, "Summon ×1\n<size=20>" + PriceLabel(1) + "</size>", () => Pull(b, 1), BtnStyle.Gold, 28);
            UI.Size(one, 260, 80);
            one.interactable = Game.CanAffordPulls(1);
            var ten = UI.Button(pr, "Summon ×" + cfg.multiPullCount + "\n<size=20>" + PriceLabel(cfg.multiPullCount) + "</size>", () => Pull(b, cfg.multiPullCount), BtnStyle.Gold, 28);
            UI.Size(ten, 260, 80);
            ten.interactable = Game.CanAffordPulls(cfg.multiPullCount);
            string pityText = "5-star pity <b>" + p.pity5 + "</b>/" + cfg.hardPity + "   ·   4-star pity <b>" + p.pity4 + "</b>/" + cfg.pity4;
            if (b.featured5 != null) pityText += p.guaranteed ? "\n<color=#ffc54a>Next 5-star is " + b.featured5.displayName + "</color>" : "\n" + Mathf.RoundToInt(b.featured5Chance * 100) + "% chance the next 5-star is featured";
            var pt = UI.Text(pr, pityText, 22, UI.Mute);
            UI.Size(pt, 520, 80);
            var rates = UI.Button(pr, "Rates and history", () => ShowRates(b), BtnStyle.Dark, 22);
            UI.Size(rates, 240, 60);

            var right = UI.Node("Banners", root);
            right.anchorMin = new Vector2(1, 0); right.anchorMax = new Vector2(1, 1); right.pivot = new Vector2(1, 0.5f);
            right.sizeDelta = new Vector2(400, -60); right.anchoredPosition = new Vector2(-30, 0);
            UI.VLayout(right, 14);
            for (int i = 0; i < banners.Count; i++)
            {
                int idx = i;
                var bb = banners[i];
                var tab = UI.Button(right, null, () => { bannerIndex = idx; Rebuild(); }, i == bannerIndex ? BtnStyle.Gold : BtnStyle.Dark);
                UI.Size(tab, -1, 120);
                var th = Widgets.PortraitBox(tab.transform, bb.image, Color.white, "Thumb");
                UI.Place(th.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(170, 100));
                var tn = UI.Text(tab.transform, bb.name + "\n<size=18>" + bb.subtitle + "</size>", 22, i == bannerIndex ? UI.DarkText : UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Fill(tn.rectTransform, 194, 6, 10, 6);
            }
        }

        void ShowRates(BannerData b)
        {
            var cfg = Game.DB.gacha;
            var m = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(m, "Rates · " + b.name);
            string s = "5-star hero: " + (cfg.baseRate5 * 100).ToString("0.0") + "% (rising after summon " + cfg.softPityStart + ", certain at " + cfg.hardPity + ")\n" +
                       "4-star hero: " + (cfg.rate4 * 100).ToString("0.0") + "% (certain every " + cfg.pity4 + ")\n" +
                       "3-star hero: " + ((1 - cfg.baseRate5 - cfg.rate4) * 100).ToString("0.0") + "%";
            if (b.featured5 != null) s += "\nFeatured 5-star: " + Mathf.RoundToInt(b.featured5Chance * 100) + "%, then guaranteed";
            if (b.featured4.Count > 0) s += "\nFeatured 4-star: " + Mathf.RoundToInt(b.featured4Chance * 100) + "% of 4-star results";
            var t = UI.Text(m, s, 26, UI.Ink, TextAnchor.UpperLeft);
            UI.Size(t, -1, 200);
            var ht = UI.Text(m, "Recent summons", 28, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(ht, -1, 40);
            var names = new List<string>();
            for (int i = 0; i < Game.Save.history.Count && i < 30; i++)
            {
                var c = Game.DB.Character(Game.Save.history[i]);
                if (c != null) names.Add("<color=#" + ColorUtilityHex(UI.RarityColor(c.rarity)) + ">" + c.displayName + "</color>");
            }
            var hist = UI.Text(m, names.Count > 0 ? string.Join(", ", names.ToArray()) : "None yet", 22, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(hist, -1, 160);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        public static string ColorUtilityHex(Color c)
        {
            return ((int)(c.r * 255)).ToString("x2") + ((int)(c.g * 255)).ToString("x2") + ((int)(c.b * 255)).ToString("x2");
        }

        static string PriceLabel(int n)
        {
            if (Game.UsesTickets(n)) return n + " ticket" + (n > 1 ? "s" : "") + " (" + Game.Save.tickets + " owned)";
            return (n * Game.DB.gacha.costPerPull).ToString("N0") + " gems";
        }

        void Pull(BannerData b, int n)
        {
            if (!Game.PayPulls(n)) { GameRoot.I.Toast("Not enough Aether Gems or Summon Tickets. Visit the Shop for more."); return; }
            var rng = new System.Random();
            var results = new List<PullResult>();
            var p = Game.Pity(b.id);
            for (int i = 0; i < n; i++)
            {
                var r = Gacha.Roll(Game.DB, b, p, rng);
                Gacha.Grant(r);
                results.Add(r);
                if (r.hero != null) { Game.Save.history.Insert(0, r.hero.id); Game.Save.summons++; }
            }
            while (Game.Save.history.Count > 60) Game.Save.history.RemoveAt(Game.Save.history.Count - 1);
            Game.Commit();
            GameRoot.I.StartCoroutine(GachaSequence.Play(results, () => Pull(b, n), () => GameRoot.I.Navigate(ScreenId.Summon)));
        }
    }

    /// <summary>The summon animation: summoning circle, reveal flash, 5-star splash, then the results cards.</summary>
    public static class GachaSequence
    {
        static bool tapped;

        public static IEnumerator Play(List<PullResult> results, System.Action again, System.Action done)
        {
            int top = 3;
            foreach (var r in results) if (r.hero != null) top = Mathf.Max(top, r.hero.rarity);
            Color gc = UI.RarityColor(top);
            var o = GameRoot.I.Overlay("Gacha");
            var bg = UI.Image(o, new Color32(7, 3, 15, 255), UI.White, "Bg");
            UI.Fill(bg.rectTransform);
            var glow = UI.Image(o, new Color(0.3f, 0.15f, 0.55f, 0.8f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1800, 1800));
            var sigil = UI.Node("Sigil", o);
            UI.Place(sigil, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 700));
            var r1 = UI.Image(sigil, gc, UI.Ring, "Ring1"); UI.Fill(r1.rectTransform);
            var r2 = UI.Image(sigil, gc * new Color(1, 1, 1, 0.6f), UI.Ring, "Ring2"); UI.Fill(r2.rectTransform, 60, 60, 60, 60);
            var r3 = UI.Image(sigil, Color.white, UI.Ring, "Ring3"); UI.Fill(r3.rectTransform, 160, 160, 160, 160);
            var star = UI.Image(sigil, gc * new Color(1, 1, 1, 0.5f), UI.Star, "Star"); UI.Fill(star.rectTransform, 170, 170, 170, 170);
            var core = UI.Image(sigil, Color.white, UI.Soft, "Core"); UI.Fill(core.rectTransform, 260, 260, 260, 260);
            var hint = UI.Text(o, "Tap to reveal", 34, UI.Gold, TextAnchor.MiddleCenter, true);
            UI.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(800, 60));
            tapped = false;
            UI.Hit(o, () => tapped = true);
            AudioManager.I.Sfx("charge");
            float t = 0;
            while (!tapped && t < 2.4f)
            {
                t += Time.unscaledDeltaTime;
                r1.transform.localEulerAngles = new Vector3(0, 0, t * 40);
                r2.transform.localEulerAngles = new Vector3(0, 0, -t * 60);
                star.transform.localEulerAngles = new Vector3(0, 0, t * 25);
                hint.color = new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, 0.5f + 0.5f * Mathf.Sin(t * 5));
                sigil.localScale = Vector3.one * (1 + t * 0.05f);
                yield return null;
            }
            AudioManager.I.Sfx("reveal" + top);
            var flash = UI.Image(o, gc, UI.Soft, "Burst");
            UI.Place(flash.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 400));
            yield return UI.TweenRoutine(0.5f, k => { flash.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(400, 3600, k); flash.color = new Color(gc.r, gc.g, gc.b, 1 - k * 0.6f); });

            foreach (var r in results)
            {
                if (r.hero == null || r.hero.rarity < 5) continue;
                UI.Clear(o);
                yield return Splash(o, r);
            }

            UI.Clear(o);
            var bg2 = UI.Image(o, new Color32(10, 5, 20, 255), UI.White, "Bg");
            UI.Fill(bg2.rectTransform);
            bg2.raycastTarget = true;
            var g2 = UI.Image(o, new Color(0.25f, 0.12f, 0.45f, 0.7f), UI.Soft, "Glow");
            UI.Place(g2.rectTransform, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2200, 1600));
            var title = UI.Text(o, "Summon results", 46, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(900, 70));
            int cols = results.Count >= 5 ? 5 : results.Count;
            var grid = UI.Node("Grid", o);
            var gl = UI.Grid(grid, new Vector2(230, 300), new Vector2(22, 22));
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = cols;
            gl.childAlignment = TextAnchor.MiddleCenter;
            UI.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(cols * 252, 660));
            var cards = new List<Transform>();
            foreach (var r in results)
            {
                if (r.hero == null) continue;
                Widgets.HeroCard(grid, r.hero, null, false, false, r.isNew, false);
                var cardT = grid.GetChild(grid.childCount - 1);
                cardT.localScale = new Vector3(0, 1, 1);
                cards.Add(cardT);
            }
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                var hero = results[i].hero;
                AudioManager.I.Sfx(hero.rarity > 3 ? "reveal" + hero.rarity : "flip");
                UI.Tween(0.3f, k => { if (c != null) c.localScale = new Vector3(UI.EaseOutBack(k), 1, 1); });
                yield return new WaitForSecondsRealtime(0.09f);
            }
            var row = UI.Node("Buttons", o);
            UI.HLayout(row, 20, 0, TextAnchor.MiddleCenter);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(800, 80));
            var cfg = Game.DB.gacha;
            if (results.Count > 1 && Game.CanAffordPulls(results.Count))
                UI.Size(UI.Button(row, "Summon ×" + results.Count + " again", () => { Object.Destroy(o.gameObject); again(); }), 340, 72);
            UI.Size(UI.Button(row, "Done", () => { Object.Destroy(o.gameObject); done(); }, BtnStyle.Dark), 220, 72);
        }

        static IEnumerator Splash(RectTransform o, PullResult r)
        {
            var c = r.hero;
            Color ec = ElementInfo.Color(c.element);
            var bg = UI.Image(o, Color.white, UI.White, "Bg");
            UI.Fill(bg.rectTransform);
            bg.raycastTarget = true;
            var g = bg.gameObject.AddComponent<UIGradient>(); g.top = new Color32(11, 6, 22, 255); g.bottom = ec * new Color(0.6f, 0.6f, 0.6f, 1);
            var art = UI.FadedArt(o, c.portrait, Color.white);
            UI.Place(art.rectTransform, new Vector2(0.3f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 980));
            var txt = UI.Node("Text", o);
            UI.Place(txt, new Vector2(0.72f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 600));
            UI.VLayout(txt, 14, 0, TextAnchor.MiddleLeft);
            UI.Stars(txt, 5, 44);
            var n = UI.Text(txt, c.displayName, 76, Color.white, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(n, -1, 100);
            n.resizeTextForBestFit = true; n.resizeTextMaxSize = 76; n.resizeTextMinSize = 40;
            var ti = UI.Text(txt, c.title, 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Italic); UI.Size(ti, -1, 50);
            var tags = Widgets.Row(txt, 40, 10);
            UI.Tag(tags, ElementInfo.Name(c.element)); UI.Tag(tags, c.role.ToString()); UI.Tag(tags, c.personality.ToString());
            UI.Tag(tags, r.isNew ? "New hero" : "Awakened", r.isNew ? UI.Red : UI.Gold);
            var q = UI.Text(txt, "“" + c.quote + "”", 30, UI.Ink, TextAnchor.UpperLeft, true, FontStyle.Italic); UI.Size(q, -1, 140);
            AudioManager.I.Sfx("reveal5");
            var start = art.rectTransform.anchoredPosition;
            UI.Tween(0.7f, k => { if (art != null) { art.rectTransform.anchoredPosition = start + new Vector2(-300 * (1 - UI.EaseOut(k)), 0); art.color = new Color(1, 1, 1, k); } });
            tapped = false;
            UI.Hit(o, () => tapped = true);
            float t = 0;
            while (!tapped && t < 6f) { t += Time.unscaledDeltaTime; yield return null; }
        }
    }
}
