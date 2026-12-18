using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    public class SummonScreen : GameScreen
    {
        static int bannerIndex;
        static bool weaponMode;
        /// <summary>Set before navigating here to open the Fangforge weapon banner.</summary>
        public static bool OpenWeapons;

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
            if (OpenWeapons) { weaponMode = true; OpenWeapons = false; beginnerMode = false; }
            if (!Tutorial.BeginnerAvailable) beginnerMode = false;
            else if (!beginnerShown) { beginnerShown = true; beginnerMode = true; weaponMode = false; } // the beginner banner comes first while it lasts
            BuildBannerList(banners);
            if (beginnerMode) { BuildBeginnerBanner(); return; }
            if (weaponMode) { BuildWeaponBanner(); return; }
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
            art.GetComponent<LayoutElement>().minHeight = 380; // the banner gives way first, so the buttons below always fit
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
            if (Trials.Has(b))
            {
                // trial battle: fight with the featured heroes before summoning
                var tb = UI.Button(art.transform, "Trial battle" + (Trials.Done(b) ? "" : "\n<size=19>+" + Trials.FirstWinGems + " gems first win</size>"), () => Trials.Start(b), BtnStyle.Gold, 24);
                UI.Place(tb.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -16), new Vector2(240, 76));
                var tle = tb.gameObject.AddComponent<LayoutElement>(); tle.ignoreLayout = true;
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
            var rb = Widgets.Row(left, 56, 16);
            var rbt = UI.Text(rb, "Moonglint rebate  <b>" + Game.Save.moonglints + "</b>   <size=19><color=#bdb0c9>Every summon earns Moonglints (more for duplicates). Trade them for tickets and Fang Crystals.</color></size>", 22, UI.Ink);
            UI.Size(rbt, 1000, 56);
            UI.Size(UI.Button(rb, "Rebate exchange", ShowRebate, BtnStyle.Dark, 22), 240, 54);
        }

        void BuildBannerList(List<BannerData> banners)
        {
            var right = UI.Node("Banners", root);
            right.anchorMin = new Vector2(1, 0); right.anchorMax = new Vector2(1, 1); right.pivot = new Vector2(1, 0.5f);
            right.sizeDelta = new Vector2(400, -60); right.anchoredPosition = new Vector2(-30, 0);
            UI.VLayout(right, 14);
            if (Tutorial.BeginnerAvailable)
            {
                var bt = UI.Button(right, null, () => { beginnerMode = true; weaponMode = false; Rebuild(); }, beginnerMode ? BtnStyle.Gold : BtnStyle.Teal);
                UI.Size(bt, -1, 120);
                var bth = Widgets.PortraitBox(bt.transform, Tutorial.Pick != null ? Tutorial.Pick.portrait : Game.DB.keyArt, Color.white, "Thumb");
                UI.Place(bth.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(170, 100));
                var btn = UI.Text(bt.transform, Tutorial.BeginnerName + "\n<size=18>Beginner · one free ten-summon</size>", 22, beginnerMode ? UI.DarkText : Color.white, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Fill(btn.rectTransform, 194, 6, 10, 6);
            }
            for (int i = 0; i < banners.Count; i++)
            {
                int idx = i;
                var bb = banners[i];
                bool sel = !weaponMode && !beginnerMode && i == bannerIndex;
                var tab = UI.Button(right, null, () => { bannerIndex = idx; weaponMode = false; beginnerMode = false; Rebuild(); }, sel ? BtnStyle.Gold : BtnStyle.Dark);
                UI.Size(tab, -1, 120);
                var th = Widgets.PortraitBox(tab.transform, bb.image, Color.white, "Thumb");
                UI.Place(th.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(170, 100));
                var tn = UI.Text(tab.transform, bb.name + "\n<size=18>" + bb.subtitle + "</size>", 22, sel ? UI.DarkText : UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Fill(tn.rectTransform, 194, 6, 10, 6);
            }
            var cfg = Game.DB.gacha;
            var wl = UI.Text(right, "Weapons", 26, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(wl, -1, 36);
            var wt = UI.Button(right, null, () => { if (!Unlocks.Gate(Feature.Weapons)) return; weaponMode = true; beginnerMode = false; Rebuild(); }, weaponMode ? BtnStyle.Gold : BtnStyle.Dark);
            UI.Size(wt, -1, 120);
            TutorialCoach.Mark("banner_forge", wt);
            Unlocks.Badge(wt, Feature.Weapons, 34);
            var wf = cfg.weaponFeatured5;
            var wth = Widgets.PortraitBox(wt.transform, cfg.weaponBannerArt != null ? cfg.weaponBannerArt : wf != null ? wf.icon : null, Color.white, "Thumb");
            UI.Place(wth.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(170, 100));
            var wn = UI.Text(wt.transform, cfg.weaponBannerName + "\n<size=18>" + (wf != null ? "Featured: " + wf.displayName : "Weapon summons") + "</size>", 22, weaponMode ? UI.DarkText : UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Fill(wn.rectTransform, 194, 6, 10, 6);
        }

        // ---------- rebate exchange ----------

        void ShowRebate()
        {
            var cfg = Game.DB.gacha;
            var m = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(m, "Moonglint rebate");
            GameRoot.ModalText(m, "Every hero summon earns Moonglints: " + cfg.rebate3 + " for a 3-star, " + cfg.rebate4 + " for a 4-star, " + cfg.rebate5 + " for a 5-star, doubled for duplicates.", 24, UI.Mute);
            GameRoot.ModalText(m, "You have <b>" + Game.Save.moonglints + "</b> Moonglints.", 28);
            var row = GameRoot.ButtonRow(m);
            var a = UI.Button(row, "1 Summon Ticket\n<size=20>" + cfg.moonglintsPerTicket + " Moonglints</size>", () =>
            {
                if (Game.Save.moonglints < cfg.moonglintsPerTicket) return;
                Game.Save.moonglints -= cfg.moonglintsPerTicket; Game.Save.tickets++; Game.Commit();
                AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+1 Summon Ticket"); GameRoot.I.CloseModal(); Rebuild();
            });
            UI.Size(a, 300, 80);
            a.interactable = Game.Save.moonglints >= cfg.moonglintsPerTicket;
            var bb = UI.Button(row, "1 Fang Crystal\n<size=20>" + cfg.moonglintsPerFang + " Moonglints</size>", () =>
            {
                if (Game.Save.moonglints < cfg.moonglintsPerFang) return;
                Game.Save.moonglints -= cfg.moonglintsPerFang; Game.Save.fangCrystals++; Game.Commit();
                AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+1 Fang Crystal"); GameRoot.I.CloseModal(); Rebuild();
            });
            UI.Size(bb, 300, 80);
            bb.interactable = Game.Save.moonglints >= cfg.moonglintsPerFang;
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 180, 80);
        }

        // ---------- the Fangforge weapon banner ----------

        void BuildWeaponBanner()
        {
            var cfg = Game.DB.gacha;
            var p = Game.Save.weaponPity;
            var left = UI.Node("Left", root);
            left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-460, -30);
            UI.VLayout(left, 14);
            Widgets.Header(left, cfg.weaponBannerName, "Weapon summons cost " + cfg.weaponCost + " Fang Crystal each (you have " + Game.Save.fangCrystals + "). Fang Crystals come from the daily login calendar, events and the rebate exchange.");
            var art = UI.Image(left, new Color32(24, 12, 10, 255), UI.Rounded, "Banner");
            UI.Size(art, -1, 640);
            art.GetComponent<LayoutElement>().minHeight = 380;
            UI.Outline(art, new Color32(255, 120, 70, 255), 3);
            art.gameObject.AddComponent<Mask>();
            if (cfg.weaponBannerArt != null) { var ba = UI.Image(art.transform, Color.white, cfg.weaponBannerArt, "Art"); UI.Fill(ba.rectTransform); var fit = ba.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f; }
            var wf = cfg.weaponFeatured5;
            if (wf != null)
            {
                if (wf.signatureOwner != null)
                {
                    var hero = UI.FadedArt(art.transform, wf.signatureOwner.portrait, Color.white);
                    UI.Place(hero.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(-40, -60), new Vector2(720, 720));
                }
                var glow = UI.Image(art.transform, new Color(1f, 0.55f, 0.25f, 0.45f), UI.Soft, "Glow");
                UI.Place(glow.rectTransform, new Vector2(0.62f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 520));
                var wi = UI.Image(art.transform, Color.white, wf.icon, "Weapon"); wi.preserveAspect = true;
                UI.Place(wi.rectTransform, new Vector2(0.62f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 380));
                wi.transform.localEulerAngles = new Vector3(0, 0, -12);
                var info = UI.Image(art.transform, new Color(0.04f, 0.02f, 0.03f, 0.82f), UI.Rounded, "Info");
                UI.Place(info.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 20), new Vector2(640, 220));
                var it = UI.Text(info.transform, "<size=20><color=#ffc54a>FEATURED 5★ SIGNATURE</color></size>\n<b>" + wf.displayName + "</b>\n<size=21>" + HeroDetailScreen.WeaponLine(wf, 0).Split('\n')[1] + "</size>\n<size=20><color=#ff9be0>" + (wf.signatureOwner != null ? "Only " + wf.signatureOwner.displayName + " can wield it." : "") + "</color> <color=#bdb0c9><i>" + wf.bestFor + "</i></color></size>", 30, UI.Ink, TextAnchor.UpperLeft);
                UI.Fill(it.rectTransform, 18, 12, 18, 12);
            }
            if (cfg.weaponFeatured4.Count > 0)
            {
                var col = UI.Image(art.transform, new Color(0.04f, 0.02f, 0.08f, 0.75f), UI.Rounded, "RateUp4");
                UI.Place(col.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(400, 60 + cfg.weaponFeatured4.Count * 74));
                UI.Outline(col, UI.RarityColor(4), 2);
                var lbl = UI.Text(col.transform, "Rate-up 4★ weapons", 20, UI.RarityColor(4), TextAnchor.UpperCenter, false, FontStyle.Bold);
                UI.Place(lbl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(380, 28));
                for (int i = 0; i < cfg.weaponFeatured4.Count; i++)
                {
                    var w = cfg.weaponFeatured4[i];
                    if (w == null) continue;
                    var ic = UI.Image(col.transform, Color.white, w.icon, "Icon"); ic.preserveAspect = true;
                    UI.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -46 - i * 74), new Vector2(62, 62));
                    var nt = UI.Text(col.transform, w.displayName + "\n<size=16><color=#bdb0c9>" + w.bestFor + "</color></size>", 19, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    UI.Place(nt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(86, -46 - i * 74), new Vector2(300, 66));
                }
            }
            var pr = Widgets.Row(left, 80, 18);
            bool free = Tutorial.FreeForge;
            var one = UI.Button(pr, "Forge ×1\n<size=20>" + (free ? "Free" : cfg.weaponCost + " Fang Crystal") + "</size>", () => { if (Tutorial.FreeForge) FreeForge(); else PullWeapons(1); }, free ? BtnStyle.Teal : BtnStyle.Gold, 28);
            UI.Size(one, 260, 80);
            one.interactable = free || Game.Save.fangCrystals >= cfg.weaponCost;
            TutorialCoach.Mark("forge_1", one);
            var ten = UI.Button(pr, "Forge ×10\n<size=20>" + cfg.weaponCost * 10 + " Fang Crystals</size>", () => PullWeapons(10), BtnStyle.Gold, 28);
            UI.Size(ten, 260, 80);
            ten.interactable = Game.Save.fangCrystals >= cfg.weaponCost * 10;
            string pityText = "5★ pity <b>" + p.pity5 + "</b>/" + cfg.weaponHardPity + "  ·  4★ pity <b>" + p.pity4 + "</b>/" + cfg.weaponPity4 + "\n" + (p.guaranteed && wf != null ? "<color=#ffc54a>Next 5★ is " + wf.displayName + "</color>" : "5★ " + (cfg.weaponRate5 * 100).ToString("0") + "% · 4★ " + (cfg.weaponRate4 * 100).ToString("0") + "%");
            var pt = UI.Text(pr, pityText, 22, UI.Mute); UI.Size(pt, 460, 80);
            var rbRow = Widgets.Row(left, 60, 16);
            var holder = UI.Node("Rebate", rbRow); UI.Size(holder, 420, 14);
            var bar = Widgets.Bar(holder, Mathf.Clamp01(Game.Save.forgeRebate / (float)cfg.forgeRebatePerTicket), new Color32(255, 140, 80, 255), 14);
            UI.Fill(bar.transform.parent.GetComponent<RectTransform>());
            var rt = UI.Text(rbRow, "Forge rebate <b>" + Game.Save.forgeRebate + " / " + cfg.forgeRebatePerTicket + "</b>  <size=19><color=#bdb0c9>Each weapon summon adds " + cfg.forgeRebatePerPull + ".</color></size>", 22, UI.Ink); UI.Size(rt, 520, 60);
            var redeem = UI.Button(rbRow, "Redeem: Summon Ticket", () => { if (Weapons.RedeemRebate()) { AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+1 Summon Ticket"); Rebuild(); } }, BtnStyle.Dark, 22);
            UI.Size(redeem, 320, 56);
            redeem.interactable = Game.Save.forgeRebate >= cfg.forgeRebatePerTicket;
        }

        /// <summary>The tutorial's free forging: the beginner 4-star's signature weapon.</summary>
        void FreeForge()
        {
            var results = Tutorial.FreeForgePull();
            if (results.Count == 0) return;
            GameRoot.I.StartCoroutine(GachaSequence.PlayWeapons(results, null, () => { OpenWeapons = true; GameRoot.I.Navigate(ScreenId.Summon); Tutorial.Signal("forge_done"); }));
        }

        // ---------- the beginner banner ----------

        static bool beginnerMode, beginnerShown;

        void BuildBeginnerBanner()
        {
            var pick = Tutorial.Pick;
            var left = UI.Node("Left", root);
            left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-460, -30);
            UI.VLayout(left, 14);
            Widgets.Header(left, "Summon", "Your first ten summons are free. There are no 5-stars on this banner: nine 3-stars, and the tenth is the 4-star you choose. It disappears once used.");
            var art = Widgets.PortraitBox(left, pick != null ? pick.portrait : Game.DB.keyArt, Color.white, "Banner");
            UI.Size(art, -1, 640);
            art.GetComponent<LayoutElement>().minHeight = 360;
            UI.Outline(art, new Color32(92, 214, 214, 255), 3);
            var capBg = UI.Image(art.transform, Color.white, UI.White, "Caption");
            capBg.rectTransform.anchorMin = new Vector2(0, 0); capBg.rectTransform.anchorMax = new Vector2(1, 0); capBg.rectTransform.pivot = new Vector2(0.5f, 0);
            capBg.rectTransform.sizeDelta = new Vector2(0, 120);
            var cg = capBg.gameObject.AddComponent<UIGradient>(); cg.top = new Color(0.04f, 0.02f, 0.08f, 0); cg.bottom = new Color(0.04f, 0.02f, 0.08f, 0.92f);
            var bn = UI.Text(capBg.transform, Tutorial.BeginnerName, 40, UI.Ink, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Fill(bn.rectTransform, 24, 0, 24, 50);
            var bs = UI.Text(capBg.transform, pick != null ? "Tenth summon: " + pick.displayName + " (4-star " + ClassInfo.Name(pick.Class) + ")" : "Choose the 4-star your tenth summon brings", 26, new Color32(150, 236, 236, 255), TextAnchor.LowerLeft, true, FontStyle.Italic);
            UI.Fill(bs.rectTransform, 24, 70, 24, 14);
            var pr = Widgets.Row(left, 80, 18);
            if (pick == null)
            {
                var choose = UI.Button(pr, "Choose your hero", () => TutorialCoach.ShowPicker(Rebuild), BtnStyle.Teal, 28);
                UI.Size(choose, 380, 80);
                TutorialCoach.Mark("beginner_choose", choose);
            }
            var pull = UI.Button(pr, "Summon ×10\n<size=20>Free · once</size>", () =>
            {
                var results = Tutorial.BeginnerPull();
                if (results.Count == 0) return;
                beginnerMode = false; bannerIndex = 0;
                GameRoot.I.StartCoroutine(GachaSequence.Play(results, null, () => { GameRoot.I.Navigate(ScreenId.Summon); Tutorial.Signal("beginner_done"); }));
            }, BtnStyle.Gold, 28);
            UI.Size(pull, 300, 80);
            pull.interactable = pick != null;
            TutorialCoach.Mark("beginner_pull", pull);
            var note = UI.Text(pr, pick != null ? "No gems or tickets needed. Pity on the other banners isn't affected." : "Pick a hero first. You can't change the choice later.", 22, UI.Mute);
            UI.Size(note, 600, 80);
        }

        void PullWeapons(int n)
        {
            var results = Weapons.Pull(n);
            if (results.Count == 0) { GameRoot.I.Toast("Not enough Fang Crystals"); return; }
            GameRoot.I.StartCoroutine(GachaSequence.PlayWeapons(results, () => PullWeapons(n), () => { OpenWeapons = true; GameRoot.I.Navigate(ScreenId.Summon); }));
        }

        void ShowRates(BannerData b)
        {
            var cfg = Game.DB.gacha;
            var m = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(m, "Rates · " + b.name);
            string s = "5-star hero: " + (cfg.baseRate5 * 100).ToString("0.0") + "% (rising after summon " + cfg.softPityStart + ", certain by " + cfg.hardPity + ")\n" +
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
        static bool tapped, backPressed;

        /// <summary>True while a summon is animating; the Back button skips ahead instead of leaving.</summary>
        public static bool Busy { get; private set; }

        public static void Back() { backPressed = true; tapped = true; }

        public static IEnumerator Play(List<PullResult> results, System.Action again, System.Action done)
        {
            int top = 3;
            foreach (var r in results) if (r.hero != null) top = Mathf.Max(top, r.hero.rarity);
            Color gc = UI.RarityColor(top);
            Busy = true;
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
            // the cinematic for the pull's best rarity loads while the circle spins
            var cine = SummonCinematic.Prepare(top);
            tapped = false;
            UI.Hit(o, () => tapped = true);
            AudioManager.I.Sfx("charge");
            float t = 0;
            System.Action<float> spin = dt =>
            {
                t += dt;
                r1.transform.localEulerAngles = new Vector3(0, 0, t * 40);
                r2.transform.localEulerAngles = new Vector3(0, 0, -t * 60);
                star.transform.localEulerAngles = new Vector3(0, 0, t * 25);
                hint.color = new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, 0.5f + 0.5f * Mathf.Sin(t * 5));
                sigil.localScale = Vector3.one * (1 + t * 0.05f);
            };
            while (!tapped && t < 2.4f) { spin(Time.unscaledDeltaTime); yield return null; }

            RectTransform whiteOut = null;
            if (cine != null)
            {
                // a slow phone may still be loading: keep the circle spinning a little longer
                hint.text = "";
                float wait = 0;
                while (!cine.Ready && !cine.Failed && wait < 2f) { wait += Time.unscaledDeltaTime; spin(Time.unscaledDeltaTime); yield return null; }
                if (cine.Ready && !cine.Failed)
                {
                    var holder = new RectTransform[1];
                    yield return Cinematic(o, sigil, core, cine, top, holder);
                    whiteOut = holder[0];
                }
                cine.Dispose();
            }

            if (whiteOut == null)
            {
                AudioManager.I.Sfx("reveal" + top); if (top >= 5) Haptics.Big(); else if (top == 4) Haptics.Ultimate();
                var flash = UI.Image(o, gc, UI.Soft, "Burst");
                UI.Place(flash.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 400));
                yield return UI.TweenRoutine(0.5f, k => { flash.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(400, 3600, k); flash.color = new Color(gc.r, gc.g, gc.b, 1 - k * 0.6f); });
            }

            bool first = true;
            foreach (var r in results)
            {
                if (r.hero == null || r.hero.rarity < 5) continue;
                UI.Clear(o);
                var splash = Splash(o, r);
                splash.MoveNext(); // builds the splash under the white
                if (first) { FadeWhite(whiteOut); whiteOut = null; first = false; }
                while (splash.MoveNext()) yield return splash.Current;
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
                if (!r.isNew && !string.IsNullOrEmpty(r.dupLabel))
                {
                    var dl = UI.Image(cardT, new Color(0, 0, 0, 0.7f), UI.Pill, "Dup");
                    UI.Place(dl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(190, 30));
                    var dt = UI.Text(dl.transform, r.dupLabel, 17, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Fill(dt.rectTransform);
                }
                cardT.localScale = new Vector3(0, 1, 1);
                cards.Add(cardT);
            }
            if (whiteOut != null)
            {
                // no 5-star: the white flash clears straight onto the cards
                AudioManager.I.Sfx(top >= 4 ? "reveal" + top : "flip");
                FadeWhite(whiteOut);
                yield return new WaitForSecondsRealtime(0.25f);
            }
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                var hero = results[i].hero;
                AudioManager.I.Sfx(hero.rarity > 3 ? "reveal" + hero.rarity : "flip");
                UI.Tween(0.3f, k => { if (c != null) c.localScale = new Vector3(UI.EaseOutBack(k), 1, 1); });
                yield return new WaitForSecondsRealtime(0.09f);
            }
            Busy = false;
            var row = UI.Node("Buttons", o);
            UI.HLayout(row, 20, 0, TextAnchor.MiddleCenter);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(800, 80));
            var cfg = Game.DB.gacha;
            if (results.Count > 1 && Game.CanAffordPulls(results.Count))
                if (again != null) UI.Size(UI.Button(row, "Summon ×" + results.Count + " again", () => { Object.Destroy(o.gameObject); again(); }), 340, 72);
            UI.Size(UI.Button(row, "Done", () => { Object.Destroy(o.gameObject); done(); }, BtnStyle.Dark), 220, 72);
        }

        /// <summary>Weapon summons: a forge flash, then the weapon cards.</summary>
        public static IEnumerator PlayWeapons(List<Weapons.Result> results, System.Action again, System.Action done)
        {
            int top = 3;
            foreach (var r in results) if (r.weapon != null) top = Mathf.Max(top, r.weapon.rarity);
            Color gc = UI.RarityColor(top);
            var o = GameRoot.I.Overlay("Forge");
            var bg = UI.Image(o, new Color32(14, 6, 4, 255), UI.White, "Bg");
            UI.Fill(bg.rectTransform);
            bg.raycastTarget = true;
            var glow = UI.Image(o, new Color(1f, 0.45f, 0.2f, 0.5f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 1600));
            var anvil = UI.Image(o, gc, UI.Diamond, "Spark");
            UI.Place(anvil.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160, 160));
            AudioManager.I.Sfx("charge");
            yield return UI.TweenRoutine(0.9f, k => { if (anvil != null) { anvil.transform.localEulerAngles = new Vector3(0, 0, k * 360); anvil.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(160, 40, k); } });
            AudioManager.I.Sfx("reveal" + top); if (top >= 5) Haptics.Big(); else if (top == 4) Haptics.Ultimate();
            var flash = UI.Image(o, gc, UI.Soft, "Burst");
            UI.Place(flash.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 300));
            yield return UI.TweenRoutine(0.45f, k => { flash.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(300, 3400, k); flash.color = new Color(gc.r, gc.g, gc.b, 1 - k * 0.6f); });
            UI.Clear(o);
            var bg2 = UI.Image(o, new Color32(16, 8, 10, 255), UI.White, "Bg");
            UI.Fill(bg2.rectTransform);
            bg2.raycastTarget = true;
            var title = UI.Text(o, "Forge results", 46, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(900, 70));
            int cols = results.Count >= 5 ? 5 : results.Count;
            var grid = UI.Node("Grid", o);
            var gl = UI.Grid(grid, new Vector2(300, 320), new Vector2(20, 20));
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = cols;
            gl.childAlignment = TextAnchor.MiddleCenter;
            UI.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(cols * 320, 680));
            foreach (var r in results)
            {
                if (r.weapon == null) continue;
                var w = r.weapon;
                var card = UI.Image(grid, new Color32(30, 18, 24, 255), UI.Rounded, "W");
                UI.Outline(card, UI.RarityColor(w.rarity), w.rarity >= 5 ? 4 : 2);
                var gw = UI.Image(card.transform, UI.RarityColor(w.rarity) * new Color(1, 1, 1, 0.35f), UI.Soft, "Glow");
                UI.Place(gw.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(260, 220));
                var ic = UI.Image(card.transform, Color.white, w.icon, "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(170, 170));
                var st = UI.Stars(card.transform, w.rarity, 22, UI.RarityColor(w.rarity));
                UI.Place(st, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -192), new Vector2(w.rarity * 23, 22));
                var nt = UI.Text(card.transform, "<b>" + w.displayName + "</b>\n<size=17><color=#bdb0c9>" + (w.signatureOwner != null ? "Signature · " + w.signatureOwner.ShortName : w.bestFor) + "</color></size>", 21, UI.Ink, TextAnchor.UpperCenter, true);
                UI.Place(nt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -222), new Vector2(286, 60));
                var tag = UI.Text(card.transform, r.label, 18, r.label == "New" ? UI.Green : UI.GoldLight, TextAnchor.LowerCenter, false, FontStyle.Bold);
                UI.Fill(tag.rectTransform, 4, 4, 4, 10);
                card.transform.localScale = new Vector3(0, 1, 1);
                var tr = card.transform;
                AudioManager.I.Sfx(w.rarity > 3 ? "reveal" + w.rarity : "flip");
                UI.Tween(0.3f, k => { if (tr != null) tr.localScale = new Vector3(UI.EaseOutBack(k), 1, 1); });
                yield return new WaitForSecondsRealtime(0.09f);
            }
            var row = UI.Node("Buttons", o);
            UI.HLayout(row, 20, 0, TextAnchor.MiddleCenter);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(800, 80));
            if (Game.Save.fangCrystals >= results.Count * Game.DB.gacha.weaponCost)
                if (again != null) UI.Size(UI.Button(row, "Forge ×" + results.Count + " again", () => { Object.Destroy(o.gameObject); again(); }), 340, 72);
            UI.Size(UI.Button(row, "Done", () => { Object.Destroy(o.gameObject); done(); }, BtnStyle.Dark), 220, 72);
        }

        /// <summary>
        /// Plays the summon cinematic full screen. The circle collapses into a dip to black, the clip
        /// fades in, and its own white flash at the end is caught by a white layer that stays up
        /// (returned in whiteOut) while the next screen is built underneath it.
        /// </summary>
        static IEnumerator Cinematic(RectTransform o, RectTransform sigil, Image core, SummonCinematic cine, int top, RectTransform[] whiteOut)
        {
            AudioManager.I.Duck(0f, 0.4f);
            Haptics.Tick();

            // the circle pulls in on itself as the screen dips to black
            var dip = CoverScreen.On(UI.Image(o, new Color(0, 0, 0, 0), UI.White, "Dip"));
            var s0 = sigil.localScale;
            yield return UI.TweenRoutine(0.35f, k =>
            {
                sigil.localScale = s0 * Mathf.Lerp(1f, 0.15f, k * k);
                if (core != null) core.rectTransform.localScale = Vector3.one * (1 + 1.5f * k);
                dip.color = new Color(0, 0, 0, UI.EaseOut(k));
            });

            UI.Clear(o);
            var black = CoverScreen.On(UI.Image(o, Color.black, UI.White, "Black"));
            black.raycastTarget = true;
            var vgo = new GameObject("Video", typeof(RectTransform));
            vgo.transform.SetParent(o, false);
            var raw = vgo.AddComponent<RawImage>();
            raw.texture = cine.texture;
            raw.raycastTarget = false;
            raw.color = new Color(1, 1, 1, 0);
            CoverScreen.On(raw, cine.Aspect);
            Image gold = null;
            if (cine.Borrowed) gold = CoverScreen.On(UI.Image(o, new Color(1f, 0.78f, 0.3f, 0), UI.White, "GoldGrade"));
            var white = CoverScreen.On(UI.Image(o, new Color(1, 1, 1, 0), UI.White, "White"));
            white.raycastTarget = false;

            bool skip = false;
            backPressed = false;
            var skipBtn = UI.Button(o, "Skip  ›", () => skip = true, BtnStyle.Dark, 24);
            var skipRt = (RectTransform)skipBtn.transform;
            UI.Place(skipRt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(170, 60));
            var skipGroup = skipBtn.gameObject.AddComponent<CanvasGroup>();
            skipGroup.alpha = 0; skipGroup.interactable = false;

            cine.player.Play();
            float wait = 0;
            while (cine.player.frame < 1 && !cine.Failed && wait < 1.5f) { wait += Time.unscaledDeltaTime; yield return null; }

            float len = cine.Length, shown = 0, safety = 0;
            float whiteFrom = len - 0.75f, whiteTo = len - 0.15f;
            bool portalBuzz = false, finalBuzz = false;
            while (!cine.Ended && !skip && !cine.Failed && safety < len + 4f)
            {
                if (backPressed) { skip = true; break; }
                float d = Time.unscaledDeltaTime;
                if (Application.isFocused) safety += d;
                shown += d;
                float vt = cine.Time;
                raw.color = new Color(1, 1, 1, Mathf.Clamp01(shown / 0.4f));
                if (shown > 0.9f && skipGroup.alpha < 1) { skipGroup.alpha = Mathf.Min(1, skipGroup.alpha + d * 3); skipGroup.interactable = true; }
                // the screen whites out with the clip's own flash, so the hand-off has no seam
                float w = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(whiteFrom, whiteTo, vt));
                white.color = new Color(1, 1, 1, w);
                if (gold != null) gold.color = new Color(1f, 0.78f, 0.3f, 0.38f * Mathf.InverseLerp(len - 4.2f, len - 1.6f, vt) * (1 - w));
                // small buzzes on the light pillar and as the portal swallows the screen
                if (!portalBuzz && vt >= len * 0.66f) { portalBuzz = true; Haptics.Tick(); }
                if (!finalBuzz && vt >= len - 1.1f) { finalBuzz = true; Haptics.Hit(true); }
                yield return null;
            }
            skipGroup.alpha = 0; skipGroup.interactable = false;

            // a skip (or a clip that stops early) flashes to white fast instead
            float from = white.color.a, vol = cine.audio != null ? cine.audio.volume : 0;
            if (from < 1)
                yield return UI.TweenRoutine(skip ? 0.2f : 0.12f, k =>
                {
                    white.color = new Color(1, 1, 1, Mathf.Lerp(from, 1, k));
                    if (cine.audio != null) cine.audio.volume = vol * (1 - k);
                });
            cine.player.Pause();
            if (top >= 5) Haptics.Big(); else if (top == 4) Haptics.Ultimate(); else Haptics.Hit(false);

            // hold the white on a layer of its own while the summon overlay is rebuilt
            var hold = GameRoot.I.Overlay("GachaWhite");
            var hw = CoverScreen.On(UI.Image(hold, Color.white, UI.White, "White"));
            hw.raycastTarget = true;
            if (top >= 5 && cine.Borrowed) hw.color = new Color(1f, 0.97f, 0.88f, 1);
            whiteOut[0] = hold;
        }

        /// <summary>Fades out and removes the white layer left by the cinematic.</summary>
        static void FadeWhite(RectTransform hold)
        {
            if (hold == null) return;
            var img = hold.GetComponentsInChildren<Image>();
            UI.Tween(0.7f, k =>
            {
                if (hold == null) return;
                foreach (var i in img) if (i != null && i.name == "White") { var c = i.color; c.a = 1 - UI.EaseOut(k); i.color = c; }
            }, () => { if (hold != null) Object.Destroy(hold.gameObject); });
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
            UI.Tag(tags, ElementInfo.Name(c.element)); UI.Tag(tags, ClassInfo.Name(c.Class)); UI.Tag(tags, c.personality.ToString());
            UI.Tag(tags, r.isNew ? "New hero" : "Duplicate · " + r.dupLabel, r.isNew ? UI.Red : UI.Gold);
            var q = UI.Text(txt, "“" + c.quote + "”", 30, UI.Ink, TextAnchor.UpperLeft, true, FontStyle.Italic); UI.Size(q, -1, 140);
            AudioManager.I.Sfx("reveal5"); Haptics.Big();
            Voice.Speak(c, c.quote, VoiceMood.Happy);
            var start = art.rectTransform.anchoredPosition;
            UI.Tween(0.7f, k => { if (art != null) { art.rectTransform.anchoredPosition = start + new Vector2(-300 * (1 - UI.EaseOut(k)), 0); art.color = new Color(1, 1, 1, k); } });
            tapped = false;
            UI.Hit(o, () => tapped = true);
            float t = 0;
            while (!tapped && t < 6f) { t += Time.unscaledDeltaTime; yield return null; }
        }
    }
}
