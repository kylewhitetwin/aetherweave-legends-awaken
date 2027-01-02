using Unity.Scripting.LifecycleManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    public partial class SummonScreen : GameScreen
    {
        public override AudioClip MusicClip { get { return Game.DB.SummonMusic; } }
        [AutoStaticsCleanup] static int bannerIndex;
        [AutoStaticsCleanup] static bool weaponMode;
        [AutoStaticsCleanup] static int weaponIndex;

        /// <summary>The weapon banner on show: one of the open ones (standard Fangforge or a hero's signature banner).</summary>
        static WeaponBannerData CurrentForge()
        {
            var l = Game.DB.gacha.OpenWeaponBanners();
            if (l.Count == 0) return null;
            weaponIndex = Mathf.Clamp(weaponIndex, 0, l.Count - 1);
            return l[weaponIndex];
        }
        /// <summary>Set before navigating here to open the Fangforge weapon banner.</summary>
        [AutoStaticsCleanup] public static bool OpenWeapons;

        [AutoStaticsCleanup] static BannerData testMix, testMixFrom;

        List<BannerData> Banners()
        {
            var l = new List<BannerData>();
            l.AddRange(Game.DB.gacha.OpenBanners());
            // TEST (owner, 21 Dec): in test mode, a copy of the featured banner with 3- and 4-star weapons mixed in
            if (TestMode.On && l.Count > 0)
            {
                BannerData src = l[0];
                foreach (var b in l) if (b.limited) { src = b; break; }
                if (testMix == null || testMixFrom != src)
                {
                    testMixFrom = src;
                    testMix = new BannerData
                    {
                        id = "test_weaponmix", name = src.name + " + weapons", subtitle = "Test banner: 3- and 4-star weapons mixed in",
                        image = src.image, limited = true, featured5 = src.featured5, featured4 = src.featured4,
                        featured5Chance = src.featured5Chance, featured4Chance = src.featured4Chance, mixWeapons = true,
                    };
                }
                l.Add(testMix);
            }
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
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-(ListW + 60f), -24);   // beside the currencies, up to the top (27 Dec)
            UI.VLayout(left, 14);
            var art = Widgets.PortraitBox(left, b.image, Color.white, "Banner");
            UI.Size(art, -1, 800); // 16:9 at the usual width; the banner takes the height the buttons leave
            KeepTop(art);
            // Kyle, 28 Dec: the picture whole, nothing over it; its name, the boosted 4-stars and the trial stand in a strip below
            var whole = art.gameObject.AddComponent<HeightFromWidth>(); whole.aspect = 16f / 9f; whole.most = 690f;
            UI.Outline(art, UI.Gold, 3);
            BannerStrip(left, b, p, cfg);
            GachaSequence.Shrine(art);
            var pr = Widgets.Row(left, PullH, 14);   // one line under the banner: the two summons and the pity (27 Dec)
            var one = UI.Button(pr, "Summon ×1", () => Pull(b, 1), BtnStyle.Dark, 34);
            UI.Size(one, 250, PullH); PriceTag(one, 1);
            one.interactable = Game.CanAffordPulls(1);
            var ten = UI.Button(pr, "Summon ×" + cfg.multiPullCount, () => Pull(b, cfg.multiPullCount), BtnStyle.Teal, 34); // aether: the summon
            UI.Size(ten, 310, PullH); PriceTag(ten, cfg.multiPullCount);
            ten.interactable = Game.CanAffordPulls(cfg.multiPullCount);
            var wishNow = b.featured5 == null && !b.limited ? Gacha.WishHero(Game.DB, p) : null;
            string note = wishNow != null ? (p.guaranteed ? "<color=#ffc54a>Next 5-star is " + wishNow.displayName + "</color>" : "50% chance the next 5-star is " + wishNow.ShortName)
                        : b.featured5 == null ? (!b.limited && cfg.WishlistOpen ? "Tap Wishlist to choose a 5-star" : "") : p.guaranteed ? "<color=#ffc54a>Next 5-star is " + b.featured5.displayName + "</color>" : Mathf.RoundToInt(b.featured5Chance * 100) + "% chance the next 5-star is featured";
            GachaSequence.PityTablet(pr, "5-star pity", p.pity5, cfg.hardPity, "4-star pity", p.pity4, cfg.pity4, note, PityW);
            if (Game.Save.tickets > 0) OwnLine(left, AccountScreen.IconFor(ShopItemKind.SummonTicket), "You have " + GameRoot.Short(Game.Save.tickets) + (Game.Save.tickets == 1 ? " ticket" : " tickets"));
            // under the list of banners (27 Dec); the lines of small print that stood here are in the Rates window
            Foot("Rates", () => ShowRates(b), "Rebate\n<size=20>" + GameRoot.Short(Game.Save.moonglints) + " Moonglints</size>", ShowRebate, true);
        }

        /// <summary>Under the picture: the banner's name and line, then its boosted 4-stars (or the wishlist), then the trial battle.</summary>
        void BannerStrip(RectTransform left, BannerData b, PitySave p, GachaConfig cfg)
        {
            var strip = UI.Image(left, UI.PanelColor, UI.RoundedSmall, "Strip");
            UI.Trim(strip, UI.SandstoneDark);
            UI.Size(strip, -1, 170);
            float right = 24f;
            if (Trials.Has(b))
            {
                // trial battle: fight with the featured heroes before summoning
                var tb = UI.Button(strip.transform, "Trial battle" + (Trials.Done(b) ? "" : "\n<size=22>+" + Trials.FirstWinGems + " gems first win</size>"), () => Trials.Start(b), BtnStyle.Gold, 29);
                UI.Place(tb.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-right, 0), new Vector2(270, 124));
                Fit(tb);
                right += 286f;
            }
            var f4 = new List<CharacterData>();
            foreach (var f in b.featured4) if (f != null) f4.Add(f);
            string hint = "";
            if (f4.Count > 0)
            {
                hint = "More likely 4-stars: tap one to see him.";
                float pw = f4.Count <= 3 ? 104f : 84f;
                for (int i = f4.Count - 1; i >= 0; i--)
                {
                    var ch = f4[i];
                    var fr = UI.Image(strip.transform, UI.RarityColor(4), UI.White, ch.id);
                    UI.Place(fr.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-right, -16), new Vector2(pw, 104));
                    Widgets.CarvedFrame(fr, Widgets.PortraitBox(fr.transform, ch.portrait, Color.white), 4);
                    var ei = UI.ElementIcon(fr.transform, ch.element, 30);
                    UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -8), new Vector2(30, 30));
                    HeroInfoPopups.TapArea(fr, () => HeroInfoPopups.ShowHero(ch)); // tap: class, personality and moves
                    LongPress.Add(fr, () => HeroDetailScreen.OpenIfRecruited(ch, ScreenId.Summon));   // hold: his page
                    var nm = UI.Text(strip.transform, ch.ShortName, 23, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Place(nm.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-right + 6, 14), new Vector2(pw + 12, 32));
                    nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 14; nm.resizeTextMaxSize = 24; nm.verticalOverflow = VerticalWrapMode.Truncate;
                    right += pw + 16f;
                }
            }
            else if (!b.limited && b.featured5 == null && cfg.WishlistOpen)
            {
                // the standard banner's wishlist: pick one 5-star; each 5-star is 50% that hero, and if not, the next one is
                var wish = Gacha.WishHero(Game.DB, p);
                hint = wish != null ? "Wishlist: half of the 5-stars here are " + wish.ShortName + "." : "Tap + to choose the 5-star you wish for.";
                var fr = UI.Image(strip.transform, wish != null ? UI.RarityColor(5) : (Color)UI.Panel2, wish != null ? UI.White : UI.RoundedSmall, "Pick");
                UI.Place(fr.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-right, 0), new Vector2(124, 124));
                if (wish != null) Widgets.CarvedFrame(fr, Widgets.PortraitBox(fr.transform, wish.portrait, Color.white), 5);
                else
                {
                    UI.Trim(fr, UI.GoldBright);
                    var plus = UI.Text(fr.transform, "+", 72, UI.GoldBright, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Fill(plus.rectTransform);
                }
                UI.Click(fr, () => ShowWishlist(b));
                right += 140f;
            }
            var bn = UI.Text(strip.transform, b.name, 36, UI.GoldBright, TextAnchor.LowerLeft, true, FontStyle.Bold);
            bn.rectTransform.anchorMin = new Vector2(0, 0.5f); bn.rectTransform.anchorMax = Vector2.one; bn.rectTransform.offsetMin = new Vector2(30, 2); bn.rectTransform.offsetMax = new Vector2(-right, -22);
            bn.resizeTextForBestFit = true; bn.resizeTextMinSize = 20; bn.resizeTextMaxSize = 36; bn.verticalOverflow = VerticalWrapMode.Truncate;
            var bs = UI.Text(strip.transform, b.subtitle + (hint.Length > 0 ? "\n" + hint : ""), 24, UI.Mute, TextAnchor.UpperLeft);
            bs.rectTransform.anchorMin = Vector2.zero; bs.rectTransform.anchorMax = new Vector2(1, 0.5f); bs.rectTransform.offsetMin = new Vector2(30, 14); bs.rectTransform.offsetMax = new Vector2(-right, -2);
            bs.resizeTextForBestFit = true; bs.resizeTextMinSize = 15; bs.resizeTextMaxSize = 25; bs.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>A banner's name and one short line in the list (Kyle, 28 Dec: they were squeezed).</summary>
        static void ListText(Button tab, string name, string line, bool on)
        {
            var n = UI.Text(tab.transform, name, 28, on ? (Color)new Color32(22, 13, 2, 255) : UI.GoldBright, TextAnchor.LowerLeft, true, FontStyle.Bold);
            n.rectTransform.anchorMin = new Vector2(0, 0.5f); n.rectTransform.anchorMax = Vector2.one; n.rectTransform.offsetMin = new Vector2(202, 0); n.rectTransform.offsetMax = new Vector2(-18, -16);
            n.resizeTextForBestFit = true; n.resizeTextMinSize = 17; n.resizeTextMaxSize = 28; n.verticalOverflow = VerticalWrapMode.Truncate;
            var l = UI.Text(tab.transform, line, 25, on ? (Color)new Color32(42, 26, 4, 255) : UI.Ink, TextAnchor.UpperLeft);
            l.rectTransform.anchorMin = Vector2.zero; l.rectTransform.anchorMax = new Vector2(1, 0.5f); l.rectTransform.offsetMin = new Vector2(202, 14); l.rectTransform.offsetMax = new Vector2(-18, -2);
            l.resizeTextForBestFit = true; l.resizeTextMinSize = 17; l.resizeTextMaxSize = 26; l.verticalOverflow = VerticalWrapMode.Truncate;
        }

        const float PullH = 146f, FootH = 100f, ListW = 530f;   // the list is as wide as the currencies above it
        /// <summary>The pity tablet takes what the two summon buttons leave.</summary>
        static float PityW { get { return Mathf.Min(760f, GameRoot.Room(40 + ListW + 60 + 250 + 310 + 28)); } }

        /// <summary>The two buttons under the list of banners.</summary>
        void Foot(string a, System.Action onA, string b, System.Action onB, bool bOn)
        {
            var row = UI.Node("Foot", root);
            row.anchorMin = row.anchorMax = new Vector2(1, 0); row.pivot = new Vector2(1, 0);
            row.sizeDelta = new Vector2(ListW, FootH); row.anchoredPosition = new Vector2(-30, 30);
            UI.HLayout(row, 10);
            var ab = UI.Button(row, a, onA, BtnStyle.Dark, 28); UI.Size(ab, 230, FootH); Fit(ab);
            var bb = UI.Button(row, b, onB, BtnStyle.Dark, 28); UI.Size(bb, 290, FootH); Fit(bb);
            bb.interactable = bOn;
        }

        /// <summary>When the banner box is wider than its picture, trim the bottom (rubble and feet), never the heads at the top.</summary>
        static void KeepTop(Image box)
        {
            var a = box.transform.Find("Art") as RectTransform;
            if (a != null) a.pivot = new Vector2(0.5f, 1f);
        }

        /// <summary>The small cost line at the foot of the summon screen (it used to sit under a title above the banner).</summary>
        static void Footnote(RectTransform left, string text)
        {
            var t = UI.Text(left, text, 20, UI.Mute);
            UI.Size(t, -1, 28); FitText(t);
        }

        /// <summary>Keeps a button's label inside its carved border: wider margins, and the text shrinks to fit.</summary>
        internal static void Fit(Button b)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t == null) return;
            UI.Fill(t.rectTransform, 18, 6, 18, 6);
            FitText(t);
        }

        internal static void FitText(Text t)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 12;
            t.resizeTextMaxSize = t.fontSize;
        }

        void BuildBannerList(List<BannerData> banners)
        {
            var right = UI.Node("Banners", root);
            right.anchorMin = new Vector2(1, 0); right.anchorMax = new Vector2(1, 1); right.pivot = new Vector2(1, 0.5f);
            right.offsetMin = new Vector2(-(ListW + 30f), 30); right.offsetMax = new Vector2(-30, -20 - GameRoot.PillClear);   // under the currencies
            // the list scrolls when there are more banners than fit, over the two buttons at its foot (27 Dec)
            var holder = UI.Fill(UI.Node("List", right), 0, 0, 0, beginnerMode ? 0f : FootH + 14f);
            right = UI.Scroll(holder, 12, 0);
            GameRoot.I.StartCoroutine(ShowPicked(right.GetComponentInParent<ScrollRect>(), weaponMode || Tutorial.FreeForge));
            if (Tutorial.BeginnerAvailable)
            {
                var bt = UI.Button(right, null, () => { beginnerMode = true; weaponMode = false; Rebuild(); }, beginnerMode ? BtnStyle.Gold : BtnStyle.Dark);
                UI.Size(bt, -1, 120);
                var bth = Widgets.PortraitBox(bt.transform, Resources.Load<Sprite>("Banners/first_light") ?? Game.DB.keyArt, Color.white, "Thumb");
                UI.Place(bth.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(172, 92));
                ListText(bt, Tutorial.BeginnerName, "Free ten-summon", beginnerMode);
            }
            for (int i = 0; i < banners.Count; i++)
            {
                int idx = i;
                var bb = banners[i];
                bool sel = !weaponMode && !beginnerMode && i == bannerIndex;
                var tab = UI.Button(right, null, () => { bannerIndex = idx; weaponMode = false; beginnerMode = false; Rebuild(); }, sel ? BtnStyle.Gold : BtnStyle.Dark);
                UI.Size(tab, -1, 120);
                var th = Widgets.PortraitBox(tab.transform, bb.image, Color.white, "Thumb");
                UI.Place(th.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(172, 92));
                ListText(tab, bb.name, bb.mixWeapons ? "Test: weapons mixed in" : bb.featured5 != null ? bb.featured5.ShortName + (bb.limited ? " · limited" : "") : bb.limited ? "Limited" : "Always open", sel);
            }
            var cfg = Game.DB.gacha;
            var wl = UI.Text(right, "Weapons", 26, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(wl, -1, 36);
            var forges = cfg.OpenWeaponBanners();
            for (int i = 0; i < forges.Count; i++)
            {
                int fi = i;
                var fb = forges[i];
                bool fsel = weaponMode && !beginnerMode && i == Mathf.Clamp(weaponIndex, 0, forges.Count - 1);
                var wt = UI.Button(right, null, () => { if (!Unlocks.Gate(Feature.Weapons)) return; weaponIndex = fi; weaponMode = true; beginnerMode = false; Rebuild(); }, fsel ? BtnStyle.Gold : BtnStyle.Dark);
                UI.Size(wt, -1, 120);
                if (i == 0) TutorialCoach.Mark("banner_forge", wt);
                Unlocks.Badge(wt, Feature.Weapons, 34);
                var wf = cfg.Featured5(fb);
                // a limited forge shows the weapon it features, whole, on a glow (Kyle, 27 Dec); the standard one its art or the crystal
                var wth = UI.Image(wt.transform, new Color32(24, 12, 10, 255), UI.RoundedSmall, "Thumb"); wth.raycastTarget = false;
                UI.Place(wth.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(172, 92));
                if (wf == null && fb.art != null) UI.Fill(Widgets.PortraitBox(wth.transform, fb.art, Color.white, "Art").rectTransform);
                else
                {
                    var wg = UI.Image(wth.transform, new Color(1f, 0.55f, 0.25f, 0.5f), UI.Soft, "Glow"); wg.raycastTarget = false; UI.Fill(wg.rectTransform, 24, 0, 24, 0);
                    var wic = UI.Image(wth.transform, Color.white, wf != null ? wf.icon : Game.DB.fangIcon, "Weapon"); wic.preserveAspect = true; wic.raycastTarget = false;
                    if (wic.sprite == null) wic.color = Color.clear;
                    UI.Fill(wic.rectTransform, 2, 2, 2, 2);
                }
                ListText(wt, fb.name, wf != null ? (wf.signatureOwner != null ? wf.signatureOwner.ShortName + "'s weapon" : wf.displayName) : "Weapons · always open", fsel);
            }
        }

        /// <summary>The list opens at its top, or at its foot when the weapon banners there are what's shown (or taught).</summary>
        static IEnumerator ShowPicked(ScrollRect sr, bool foot)
        {
            for (int i = 0; i < 3; i++) { yield return null; if (sr == null) yield break; sr.verticalNormalizedPosition = foot ? 0f : 1f; }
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
            var wb = CurrentForge();
            if (wb == null) { var none = UI.Text(root, "No weapon banner is open. Add one in Aetherweave > Labs > Gacha Lab.", 30, UI.Mute, TextAnchor.MiddleCenter); UI.Fill(none.rectTransform); return; }
            var left = UI.Node("Left", root);
            left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-(ListW + 60f), -24);   // beside the currencies, up to the top (27 Dec)
            UI.VLayout(left, 14);
            var art = UI.Image(left, new Color32(24, 12, 10, 255), UI.Rounded, "Banner");
            UI.Size(art, -1, 800);
            art.GetComponent<LayoutElement>().minHeight = 380;
            UI.Outline(art, new Color32(255, 120, 70, 255), 3);
            art.gameObject.AddComponent<Mask>();
            if (wb.art != null) { var ba = UI.Image(art.transform, Color.white, wb.art, "Art"); UI.Fill(ba.rectTransform); var fit = ba.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f; }
            var wcap = UI.Image(art.transform, Color.white, UI.White, "Caption");
            wcap.rectTransform.anchorMin = new Vector2(0, 0); wcap.rectTransform.anchorMax = new Vector2(1, 0); wcap.rectTransform.pivot = new Vector2(0.5f, 0);
            wcap.rectTransform.sizeDelta = new Vector2(0, 120);
            var wcg = wcap.gameObject.AddComponent<UIGradient>(); wcg.top = new Color(0.049f, 0.041f, 0.034f, 0f); wcg.bottom = new Color(0.049f, 0.041f, 0.034f, 0.92f);
            var wf = cfg.Featured5(wb);
            if (wf != null)
            {
                if (wf.signatureOwner != null)
                {
                    var hero = UI.FadedArt(art.transform, wf.signatureOwner.portrait, Color.white);
                    UI.Place(hero.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(-40, -60), new Vector2(720, 720));
                }
                // the featured weapon sits in its own space between the hero and the right-hand panels
                var glow = UI.Image(art.transform, new Color(1f, 0.55f, 0.25f, 0.4f), UI.Soft, "Glow");
                UI.Place(glow.rectTransform, new Vector2(0.48f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440, 440));
                var wi = UI.Image(art.transform, Color.white, wf.icon, "Weapon"); wi.preserveAspect = true;
                UI.Place(wi.rectTransform, new Vector2(0.48f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330, 330));
                RelicFloat.On(wi, glow); // it floats, its glow breathes, and a gleam runs across it
                var info = UI.Image(art.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.Rounded, "Info");
                UI.Trim(info, UI.GoldDeep);
                UI.Place(info.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 20), new Vector2(580, 286));
                var it = UI.Text(info.transform, "<size=20><color=#ffc54a>FEATURED 5★ SIGNATURE</color></size>\n<b>" + wf.displayName + "</b>\n<size=21>" + HeroDetailScreen.WeaponLine(wf, 0).Split('\n')[1] + "</size>\n<size=20><color=#ff9be0>" + (wf.signatureOwner != null ? "Only " + wf.signatureOwner.displayName + " can wield it." : "") + "</color> <color=#cbb99e><i>" + wf.bestFor + "</i></color></size>", 30, UI.Ink, TextAnchor.UpperLeft);
                UI.Fill(it.rectTransform, 32, 26, 30, 22); FitText(it);
            }
            if (wb.featured4.Count > 0)
            {
                var col = UI.Image(art.transform, new Color(0.049f, 0.041f, 0.034f, 0.75f), UI.Rounded, "RateUp4");
                UI.Place(col.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(380, 54 + wb.featured4.Count * 58));
                UI.Trim(col, UI.RarityColor(4), true);   // owner, 23 Dec: the thin trim; the carved border ran over the labels
                var lbl = UI.Text(col.transform, "Rate-up 4★ weapons", 20, UI.RarityColor(4), TextAnchor.UpperCenter, false, FontStyle.Bold);
                UI.Place(lbl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(360, 28));
                for (int i = 0; i < wb.featured4.Count; i++)
                {
                    var w = wb.featured4[i];
                    if (w == null) continue;
                    var ic = UI.Image(col.transform, Color.white, w.icon, "Icon"); ic.preserveAspect = true;
                    UI.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -44 - i * 58), new Vector2(52, 52));
                    // who can wield it, as a picture at the row's right end (hero portrait or class icon)
                    var rowNode = UI.Node("Row", col.transform);
                    UI.Place(rowNode, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -44 - i * 58), new Vector2(370, 54));
                    float right = HeroDetailScreen.WielderMark(rowNode, w, 54f, 6f, false);
                    var nt = UI.Text(col.transform, w.displayName, 19, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    UI.Place(nt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -44 - i * 58), new Vector2(370 - 84 - right, 54));
                    FitText(nt);
                }
            }
            UI.TrimToFront(art);
            wcap.transform.SetAsLastSibling();
            var wbn = UI.Text(wcap.transform, wb.name, 40, UI.Ink, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Fill(wbn.rectTransform, 24, 0, wf != null ? 600 : 24, 50);
            var wbs = UI.Text(wcap.transform, string.IsNullOrEmpty(wb.subtitle) ? "Weapon banner" : wb.subtitle, 26, UI.Gold, TextAnchor.LowerLeft, true, FontStyle.Italic);
            UI.Fill(wbs.rectTransform, 24, 70, wf != null ? 600 : 24, 14);
            if (wf != null) { var inf = art.transform.Find("Info"); if (inf != null) inf.SetAsLastSibling(); }
            var pr = Widgets.Row(left, PullH, 14);   // one line under the banner: the two summons and the pity (27 Dec)
            bool free = Tutorial.FreeForge;
            var one = UI.Button(pr, free ? "Forge ×1\n<size=24>Free</size>" : "Forge ×1", () => { if (Tutorial.FreeForge) FreeForge(); else PullWeapons(1); }, free ? BtnStyle.Free : BtnStyle.Dark, 34);
            UI.Size(one, 250, PullH); if (free) Fit(one); else CostTag(one, Game.DB.fangIcon, cfg.weaponCost.ToString());
            one.interactable = free || Game.Save.fangCrystals >= cfg.weaponCost;
            TutorialCoach.Mark("forge_1", one);
            var ten = UI.Button(pr, "Forge ×10", () => PullWeapons(10), BtnStyle.Forge, 34); // ember, never aether
            UI.Size(ten, 310, PullH); CostTag(ten, Game.DB.fangIcon, (cfg.weaponCost * 10).ToString());
            ten.interactable = Game.Save.fangCrystals >= cfg.weaponCost * 10;
            string wnote = p.guaranteed && wf != null ? "<color=#ffc54a>Next 5-star is " + wf.displayName + "</color>" : "5-star " + (cfg.weaponRate5 * 100).ToString("0") + "% · 4-star " + (cfg.weaponRate4 * 100).ToString("0") + "%";
            GachaSequence.PityTablet(pr, "5-star pity", p.pity5, cfg.weaponHardPity, "4-star pity", p.pity4, cfg.weaponPity4, wnote, PityW);
            OwnLine(left, Game.DB.fangIcon, "You have " + GameRoot.Short(Game.Save.fangCrystals) + " Fang Crystal" + (Game.Save.fangCrystals == 1 ? "" : "s"));
            Foot("Rates", ShowWeaponRates, "Redeem\n<size=20>" + Game.Save.forgeRebate + " / " + cfg.forgeRebatePerTicket + "</size>",
                () => { if (Weapons.RedeemRebate()) { AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+1 Summon Ticket"); Rebuild(); } }, Game.Save.forgeRebate >= cfg.forgeRebatePerTicket);
        }

        /// <summary>The tutorial's free forging: the beginner 4-star's signature weapon.</summary>
        void FreeForge()
        {
            var results = Tutorial.FreeForgePull();
            if (results.Count == 0) return;
            GameRoot.I.StartCoroutine(GachaSequence.PlayWeapons(results, null, () => { OpenWeapons = true; GameRoot.I.Navigate(ScreenId.Summon); Tutorial.Signal("forge_done"); }));
        }

        // ---------- the beginner banner ----------

        [AutoStaticsCleanup] static bool beginnerMode, beginnerShown;

        void BuildBeginnerBanner()
        {
            var pick = Tutorial.Pick;
            var left = UI.Node("Left", root);
            left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-(ListW + 60f), -24);   // beside the currencies, up to the top (27 Dec)
            UI.VLayout(left, 14);
            // owner, 23 Dec: the First Light's own key art (Resources/Banners/first_light), else the picked hero / the game's key art
            var bannerArt = Resources.Load<Sprite>("Banners/first_light");
            var art = Widgets.PortraitBox(left, bannerArt != null ? bannerArt : pick != null ? pick.portrait : Game.DB.keyArt, Color.white, "Banner");
            UI.Size(art, -1, 800);
            KeepTop(art);
            art.GetComponent<LayoutElement>().minHeight = 360;
            // owner, 23 Dec: the wide First Light art shows whole; the box takes the picture's shape (shorter than 800)
            if (bannerArt != null) { var hw = art.gameObject.AddComponent<HeightFromWidth>(); hw.aspect = bannerArt.rect.width / Mathf.Max(1f, bannerArt.rect.height); hw.most = 370f; }
            UI.Outline(art, new Color32(92, 214, 214, 255), 3);
            var capBg = UI.Image(art.transform, Color.white, UI.White, "Caption");
            capBg.rectTransform.anchorMin = new Vector2(0, 0); capBg.rectTransform.anchorMax = new Vector2(1, 0); capBg.rectTransform.pivot = new Vector2(0.5f, 0);
            capBg.rectTransform.sizeDelta = new Vector2(0, 136);
            var cg = capBg.gameObject.AddComponent<UIGradient>(); cg.top = new Color(0.049f, 0.041f, 0.034f, 0f); cg.bottom = new Color(0.049f, 0.041f, 0.034f, 0.92f);
            var bn = UI.Text(capBg.transform, Tutorial.BeginnerName, 40, UI.Ink, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Fill(bn.rectTransform, 38, 0, 38, 64);   // clear of the carved border (owner, 23 Dec)
            var bs = UI.Text(capBg.transform, "Ten free summons. You choose the 4-star hero the tenth one brings.", 26, new Color32(150, 236, 236, 255), TextAnchor.LowerLeft, true, FontStyle.Italic);
            UI.Fill(bs.rectTransform, 38, 84, 38, 30);
            PickRow(left, pick);
            var pr = Widgets.Row(left, 146, 24);
            var pull = UI.Button(pr, "Summon ×10\n<size=25>Free · once</size>", () =>
            {
                var results = Tutorial.BeginnerPull();
                if (results.Count == 0) return;
                beginnerMode = false; bannerIndex = 0;
                GameRoot.I.StartCoroutine(GachaSequence.Play(results, null, () => { GameRoot.I.Navigate(ScreenId.Summon); Tutorial.Signal("beginner_done"); }));
            }, pick != null ? BtnStyle.Teal : BtnStyle.Dark, 40); // aether once the hero is chosen
            UI.Size(pull, 480, 146);
            pull.interactable = pick != null;
            TutorialCoach.Mark("beginner_pull", pull);
            string say = pick == null ? "<b>Tap a hero above.</b> Your ten summons bring nine 3-star heroes and the 4-star you choose."
                : "<color=#" + ColorUtility.ToHtmlStringRGB(UI.GoldBright) + "><b>" + pick.ShortName + "</b></color>, " + Tutorial.RoleLine(pick.Class) + "\n<color=#cbb99e>You can change your choice until you summon. Tap here to see his moves.</color>";
            var note = UI.Text(pr, say, 25, UI.Ink, TextAnchor.MiddleLeft);
            UI.Size(note, 0, 146, 1);
            note.resizeTextForBestFit = true; note.resizeTextMinSize = 16; note.resizeTextMaxSize = 26; note.verticalOverflow = VerticalWrapMode.Truncate;
            if (pick != null) HeroInfoPopups.TapArea(note, () => HeroInfoPopups.ShowHero(pick));
        }

        [AutoStaticsCleanup] static float pickScroll;   // where the row of heroes was swiped to

        /// <summary>The 4-stars to choose from, right on the page (Kyle, 28 Dec): swipe the row, tap one. The choice can change until the
        /// ten summons are made.</summary>
        void PickRow(RectTransform left, CharacterData pick)
        {
            var opts = Tutorial.PickOptions();
            if (pick != null && !opts.Contains(pick)) opts.Insert(0, pick);
            var head = Widgets.Row(left, 44, 12);
            UI.Size(UI.Text(head, "Choose your 4-star", 33, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), 0, 44, 1);
            const float CardW = 210f, Gap = 14f;
            bool more = opts.Count * (CardW + Gap) - Gap > GameRoot.Room(40 + ListW + 60);
            if (more) UI.Size(UI.Text(head, "Swipe to see all " + opts.Count + " ›", 25, UI.Mute, TextAnchor.MiddleRight), 380, 44);
            var view = UI.Node("Heroes", left);
            UI.Size(view, -1, 380, -1, 1);
            var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            var row = UI.Node("Row", view);
            row.anchorMin = new Vector2(0, 0); row.anchorMax = new Vector2(0, 1); row.pivot = new Vector2(0, 0.5f);
            row.sizeDelta = new Vector2(Mathf.Max(0f, opts.Count * (CardW + Gap) - Gap), 0); row.anchoredPosition = Vector2.zero;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.viewport = view; sr.content = row; sr.horizontal = true; sr.vertical = false; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40;
            for (int i = 0; i < opts.Count; i++)
            {
                var c = opts[i]; bool on = c == pick;
                var card = UI.Button(row, null, () =>
                {
                    pickScroll = sr != null ? row.anchoredPosition.x : 0f;
                    bool first = Tutorial.Pick == null;
                    Game.Save.beginnerPick = c.id; Game.Commit();
                    Rebuild();
                    if (first) Tutorial.Signal("beginner_picked");
                }, BtnStyle.Dark);
                var rt = card.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
                rt.sizeDelta = new Vector2(CardW, 0); rt.anchoredPosition = new Vector2(i * (CardW + Gap), 0);
                var pb = Widgets.PortraitBox(card.transform, c.portrait, on || pick == null ? Color.white : new Color(0.74f, 0.72f, 0.7f, 1f)); pb.raycastTarget = false;
                UI.Fill(pb.rectTransform, 9, 9, 9, 9);
                var plate = UI.Image(card.transform, new Color(0.045f, 0.03f, 0.02f, 0.9f), UI.White, "Plate"); plate.raycastTarget = false;
                plate.rectTransform.anchorMin = Vector2.zero; plate.rectTransform.anchorMax = new Vector2(1, 0); plate.rectTransform.offsetMin = new Vector2(10, 10); plate.rectTransform.offsetMax = new Vector2(-10, 104);
                var nm = UI.Text(plate.transform, c.ShortName, 30, on ? UI.GoldBright : UI.Ink, TextAnchor.LowerCenter, true, FontStyle.Bold); UI.Fill(nm.rectTransform, 8, 6, 8, 42);
                nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 18; nm.resizeTextMaxSize = 30; nm.verticalOverflow = VerticalWrapMode.Truncate;
                var st = UI.Text(plate.transform, on ? "✓ Chosen" : ClassInfo.Name(c.Class), 24, on ? UI.JadeBright : UI.Mute, TextAnchor.UpperCenter, false, FontStyle.Bold); UI.Fill(st.rectTransform, 6, 54, 6, 4);
                st.resizeTextForBestFit = true; st.resizeTextMinSize = 16; st.resizeTextMaxSize = 25; st.verticalOverflow = VerticalWrapMode.Truncate;
                var ei = UI.ElementIcon(card.transform, c.element, 44);
                UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -16), new Vector2(44, 44));
                var old = card.transform.Find(UI.TrimName); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                UI.Trim(card.GetComponent<Image>(), on ? Color.white : UI.SandstoneDark);
                UI.TrimToFront(card.GetComponent<Image>());
            }
            row.anchoredPosition = new Vector2(more ? pickScroll : 0f, 0f);
            TutorialCoach.Mark("beginner_choose", view);
        }

        void PullWeapons(int n)
        {
            var results = Weapons.Pull(CurrentForge(), n);
            if (results.Count == 0) { GameRoot.I.Toast("Not enough Fang Crystals"); return; }
            GameRoot.I.StartCoroutine(GachaSequence.PlayWeapons(results, () => PullWeapons(n), () => { OpenWeapons = true; GameRoot.I.Navigate(ScreenId.Summon); }));
        }

        /// <summary>Choose the standard banner's wishlist 5-star (any hero in the standard 5-star pool).</summary>
        void ShowWishlist(BannerData b)
        {
            var p = Game.Pity(b.id);
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Wishlist · " + b.name);
            var info = UI.Text(m, "Pick one 5-star. Every 5-star from this banner has a 50% chance to be him; if it isn't, the next 5-star is. Changing your pick keeps that guarantee.", 24, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(info, -1, 70);
            var pool = Gacha.Pool(Game.DB, 5);
            pool.Sort((x, y) => string.CompareOrdinal(x.displayName, y.displayName));
            var grid = UI.Node("Grid", m);
            var gl = UI.Grid(grid, new Vector2(170, 222), new Vector2(14, 14));
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 7;
            gl.childAlignment = TextAnchor.UpperCenter;
            UI.Size(grid, -1, ((pool.Count + 6) / 7) * 236);
            foreach (var c in pool)
            {
                var hero = c;
                Widgets.HeroCard(grid, c, () => { p.wish = hero.id; Game.Commit(); GameRoot.I.CloseModal(); Rebuild(); }, false, p.wish == c.id, false, false);
            }
            var row = GameRoot.ButtonRow(m);
            if (!string.IsNullOrEmpty(p.wish))
                UI.Size(UI.Button(row, "Clear wishlist", () => { p.wish = null; Game.Commit(); GameRoot.I.CloseModal(); Rebuild(); }, BtnStyle.Dark), 260, 60);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        void ShowRates(BannerData b)
        {
            var cfg = Game.DB.gacha;
            var m = GameRoot.I.Modal(1300);
            GameRoot.ModalTitle(m, "Rates · " + b.name);
            bool mix = cfg.MixesWeapons(b);
            float r3 = 1 - cfg.baseRate5 - cfg.rate4, w4 = mix ? cfg.weaponShare4 : 0f, w3 = mix ? cfg.weaponShare3 : 0f;
            string s = "5-star hero: " + (cfg.baseRate5 * 100).ToString("0.0") + "% (rising after summon " + cfg.softPityStart + ", certain by " + cfg.hardPity + ")\n" +
                       "4-star hero: " + (cfg.rate4 * (1 - w4) * 100).ToString("0.0") + "% (a 4-star hero is certain every " + cfg.pity4 + ")\n" +
                       (mix ? "4-star weapon: " + (cfg.rate4 * w4 * 100).ToString("0.0") + "%\n" : "") +
                       "3-star hero: " + (r3 * (1 - w3) * 100).ToString("0.0") + "%" +
                       (mix ? "\n3-star weapon: " + (r3 * w3 * 100).ToString("0.0") + "%" : "");
            if (b.featured5 != null) s += "\nFeatured 5-star: " + Mathf.RoundToInt(b.featured5Chance * 100) + "%, then guaranteed";
            else if (!b.limited && cfg.WishlistOpen) s += "\nWishlist 5-star: 50% of 5-star results, then guaranteed (choose one on the banner)";
            if (!b.limited && cfg.choiceLetterEvery > 0) s += "\nEvery " + cfg.choiceLetterEvery + " summons here: a 5-Star Choice Letter in Mail (choose any standard 5-star)";
            if (b.featured4.Count > 0) s += "\nFeatured 4-star: " + Mathf.RoundToInt(b.featured4Chance * 100) + "% of 4-star results";
            if (mix) s += "\n5-stars are always heroes. Featured 4-stars count among the 4-star heroes. Duplicate weapons ascend the copy you own.";
            s += "\nEach summon costs " + cfg.costPerPull + " Aether Gems or one Summon Ticket (you have " + Game.Save.tickets + ").";
            if (!b.limited && cfg.choiceLetterEvery > 0) s += "\nYour next Choice Letter: " + (Game.Pity(b.id).pulls % cfg.choiceLetterEvery) + " / " + cfg.choiceLetterEvery;
            var t = UI.Text(m, s, 26, UI.Ink, TextAnchor.UpperLeft);
            UI.Size(t, -1, mix ? 400 : 300);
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

        /// <summary>The Fangforge banner's odds and the last 30 weapons forged.</summary>
        void ShowWeaponRates()
        {
            var cfg = Game.DB.gacha;
            var wb = CurrentForge();
            var up5 = cfg.Featured5(wb);
            var m = GameRoot.I.Modal(1300);
            GameRoot.ModalTitle(m, "Rates · " + (wb != null ? wb.name : "Weapons"));
            string s = "5-star weapon: " + (cfg.weaponRate5 * 100).ToString("0.0") + "% (rising after forge " + cfg.weaponSoftPityStart + ", certain by " + cfg.weaponHardPity + ")\n" +
                       "4-star weapon: " + (cfg.weaponRate4 * 100).ToString("0.0") + "% (certain every " + cfg.weaponPity4 + ")\n" +
                       "3-star weapon: " + ((1 - cfg.weaponRate5 - cfg.weaponRate4) * 100).ToString("0.0") + "%";
            if (up5 != null) s += "\nFeatured 5-star (" + up5.displayName + "): " + Mathf.RoundToInt(cfg.weaponFeatured5Chance * 100) + "% of 5-star results, then guaranteed";
            if (wb != null && wb.featured4.Count > 0) s += "\nFeatured 4-stars: 50% of 4-star results";
            s += "\nAll weapon banners share one pity. A lost 50/50 on a signature banner makes the next 5-star on a signature banner its featured weapon.";
            if (wb != null && wb.limited && !string.IsNullOrEmpty(wb.endDate)) s += "\nOpen until " + wb.endDate + ".";
            s += "\nEach forge costs " + cfg.weaponCost + " Fang Crystal (you have " + Game.Save.fangCrystals + "). They come from the daily " + LoginUI.Title.ToLowerInvariant() + ", events and the Moonglint rebate.";
            s += "\nEach one also fills the forge rebate by " + cfg.forgeRebatePerPull + "; at " + cfg.forgeRebatePerTicket + " it trades for a Summon Ticket.";
            var t = UI.Text(m, s, 26, UI.Ink, TextAnchor.UpperLeft);
            UI.Size(t, -1, 380);
            var ht = UI.Text(m, "Recent forges", 28, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(ht, -1, 40);
            var names = new List<string>();
            var hist = Game.Save.weaponHistory;
            for (int i = 0; hist != null && i < hist.Count && i < 30; i++)
            {
                WeaponData w = null;
                foreach (var d in Game.DB.weapons) if (d != null && d.id == hist[i]) { w = d; break; }
                if (w != null) names.Add("<color=#" + ColorUtilityHex(UI.RarityColor(w.rarity)) + ">" + w.displayName + "</color>");
            }
            var ht2 = UI.Text(m, names.Count > 0 ? string.Join(", ", names.ToArray()) : "None yet. Forges from before this update aren't listed.", 22, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(ht2, -1, 160);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        public static string ColorUtilityHex(Color c)
        {
            return ((int)(c.r * 255)).ToString("x2") + ((int)(c.g * 255)).ToString("x2") + ((int)(c.b * 255)).ToString("x2");
        }

        /// <summary>What a summon costs, as a picture and a number under its name: tickets when there are enough, else gems (Kyle, 29 Dec).</summary>
        static void PriceTag(Button b, int n)
        {
            if (Game.UsesTickets(n)) CostTag(b, AccountScreen.IconFor(ShopItemKind.SummonTicket), n.ToString());
            else CostTag(b, UI.GemIcon, (n * Game.DB.gacha.costPerPull).ToString("N0"));
        }

        static void CostTag(Button b, Sprite icon, string cost)
        {
            var name = b.GetComponentInChildren<Text>(true);
            UI.Fill(name.rectTransform, 20, 18, 20, 70); FitText(name);
            name.horizontalOverflow = HorizontalWrapMode.Wrap; name.verticalOverflow = VerticalWrapMode.Truncate;
            const float Pic = 54f;
            var t = UI.Text(b.transform, cost, 34, name.color, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = t.preferredWidth, all = (icon != null ? Pic + 10f : 0f) + w;
            UI.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(all * 0.5f - w, 22), new Vector2(w + 4f, 54));
            if (icon == null) return;
            var ic = UI.Image(b.transform, Color.white, icon, "Cost"); ic.preserveAspect = true; ic.raycastTarget = false;
            UI.Place(ic.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-all * 0.5f, 22), new Vector2(Pic, 54));
        }

        /// <summary>Under the summon buttons: how many of what they cost you have.</summary>
        static void OwnLine(RectTransform left, Sprite icon, string words)
        {
            var row = Widgets.Row(left, 36, 12);
            if (icon != null) { var ic = UI.Image(row, Color.white, icon, "Icon"); ic.preserveAspect = true; UI.Size(ic, 44, 36); }
            UI.Size(UI.Text(row, words, 26, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold), 640, 36);
        }

        void Pull(BannerData b, int n)
        {
            if (!Game.PayPulls(n)) { GameRoot.I.Toast("Not enough Aether Gems or Summon Tickets. Visit the Shop for more."); return; }
            var rng = new System.Random();
            var results = new List<PullResult>();
            var p = Game.Pity(b.id);
            int letters = 0;
            for (int i = 0; i < n; i++)
            {
                var r = Gacha.Roll(Game.DB, b, p, rng);
                Gacha.Grant(r);
                results.Add(r);
                if (r.hero != null) { Game.Save.history.Insert(0, r.hero.id); Game.Save.summons++; }
                if (Game.CountPull(b, p)) letters++;
            }
            if (letters > 0) GameRoot.I.Toast("A 5-Star Choice Letter arrived in your Mail!");
            while (Game.Save.history.Count > 60) Game.Save.history.RemoveAt(Game.Save.history.Count - 1);
            Game.Commit();
            GameRoot.I.StartCoroutine(GachaSequence.Play(results, () => Pull(b, n), () => GameRoot.I.Navigate(ScreenId.Summon)));
        }
    }

    /// <summary>The summon animation: the cinematic for the best rarity (the drawn circle if it can't play), 5-star splash, then the results cards.</summary>
    public static partial class GachaSequence
    {
        [AutoStaticsCleanup] static bool tapped, backPressed;

        /// <summary>How visible the Skip button is over the summon video (kept faint so it doesn't distract).</summary>
        const float SkipAlpha = 0.4f;

        /// <summary>True while a summon is animating; the Back button skips ahead instead of leaving.</summary>
        [AutoStaticsCleanup] public static bool Busy { get; private set; }

        public static void Back() { backPressed = true; tapped = true; }

        /// <summary>The results chamber: a warm glow, a great sun disc turning behind the cards, the title with a small sun,
        /// and (for character summons) the aether thread running behind the cards. The forge burns ember instead.</summary>
        /// <summary>A hero you didn't have yet, or any 5-star: a warm glow breathes around his card and a gleam runs across it.</summary>
        /// <summary>
        /// Turns one result card over (owner, 21 Dec: slower). A 4-star gets a shorter, silver version. A 5-star holds a beat first, its spot glowing, then lands
        /// with a punch: a gold flash, a ring and a glyph wheel bursting out from it, the cards shaking, and a heavy buzz.
        /// </summary>
        // tap to speed up (owner, 21 Dec): the first tap turns the rest of the cards 3x faster (a 5-star keeps a
        // shorter pause and impact), a second tap turns over every card left at once
        [AutoStaticsCleanup] static float revealSpeed = 1f;
        [AutoStaticsCleanup] static bool revealAll;
        [AutoStaticsCleanup] static Text revealHint;
        static float D(float seconds) { return seconds / revealSpeed; }

        /// <summary>An invisible layer over the results while the cards turn: tap once to speed up, again to show all.</summary>
        static Image TapToSpeed(RectTransform o)
        {
            revealSpeed = 1f; revealAll = false;
            var t = UI.Image(o, Color.clear, UI.White, "TapToSpeed");
            UI.Fill(t.rectTransform);
            t.raycastTarget = true;
            revealHint = UI.Text(t.transform, "Tap to speed up", 22, UI.Mute, TextAnchor.LowerCenter, true, FontStyle.Italic);
            UI.Place(revealHint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(600, 34));
            revealHint.raycastTarget = false;
            UI.Click(t, () =>
            {
                if (revealSpeed < 2f) { revealSpeed = 3f; if (revealHint != null) revealHint.text = "Tap again to show all"; }
                else { revealAll = true; if (revealHint != null) revealHint.text = ""; }
            });
            return t;
        }

        /// <summary>Show all: the cards still face down turn at once, with one flip and, if a 5-star is among them, its impact.</summary>
        static void RevealRest(List<Transform> cards, List<int> rarities, int from)
        {
            int top = 0;
            for (int i = from; i < cards.Count; i++)
            {
                if (cards[i] == null) continue;
                cards[i].localScale = Vector3.one;
                top = Mathf.Max(top, rarities[i]);
            }
            if (top <= 0) return;
            AudioManager.I.Sfx("flip");
            if (top >= 5) { AudioManager.I.Sfx("impact"); AudioManager.I.Sfx("reveal5"); Haptics.Big(); }
            else if (top == 4) { AudioManager.I.Sfx("reveal4"); Haptics.Ultimate(); }
        }

        static IEnumerator RevealCard(RectTransform o, RectTransform grid, Transform c, int rarity)
        {
            if (c == null) yield break;
            if (rarity < 4)
            {
                AudioManager.I.Sfx("flip");
                UI.Tween(D(0.42f), k => { if (c != null) c.localScale = new Vector3(UI.EaseOutBack(k), 1, 1); });
                yield return new WaitForSecondsRealtime(D(0.22f));
                yield break;
            }
            if (rarity == 4)
            {
                // in between (owner, 21 Dec): a short silver glow, a slower turn with a small swell, a light ring, a light buzz
                var sc = UI.Silver4;
                float w4 = ((RectTransform)c).rect.width * grid.localScale.x;
                var g4 = UI.Image(o, new Color(sc.r, sc.g, sc.b, 0f), UI.Soft, "Gather4");
                g4.raycastTarget = false;
                g4.rectTransform.position = c.position;
                yield return UI.TweenRoutine(D(0.3f), k =>
                {
                    if (g4 == null) return;
                    g4.color = new Color(sc.r, sc.g, sc.b, 0.55f * k);
                    g4.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(w4 * 0.6f, w4 * 1.4f, k);
                });
                AudioManager.I.Sfx("reveal4");
                Haptics.Ultimate();
                UI.Tween(D(0.55f), k => { if (c != null) c.localScale = new Vector3(UI.EaseOutBack(k), 1, 1) * Mathf.Lerp(1.1f, 1f, k); });
                var r4 = UI.Image(o, new Color(sc.r, sc.g, sc.b, 0.8f), UI.Ring, "Ring4");
                r4.raycastTarget = false;
                r4.rectTransform.position = c.position;
                yield return UI.TweenRoutine(D(0.5f), k =>
                {
                    if (r4 != null) { r4.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(w4, w4 * 2.2f, Mathf.Sqrt(k)); r4.color = new Color(sc.r, sc.g, sc.b, 0.8f * (1 - k)); }
                    if (g4 != null) g4.color = new Color(sc.r, sc.g, sc.b, 0.55f * (1 - k));
                });
                if (r4 != null) Object.Destroy(r4.gameObject);
                if (g4 != null) Object.Destroy(g4.gameObject);
                yield return new WaitForSecondsRealtime(D(0.08f));
                yield break;
            }
            // the pause: a gold glow gathers where the card will turn
            var gather = UI.Image(o, new Color(1f, 0.8f, 0.35f, 0f), UI.Soft, "Gather");
            gather.raycastTarget = false;
            gather.rectTransform.position = c.position;
            float cardW = ((RectTransform)c).rect.width * grid.localScale.x;
            yield return UI.TweenRoutine(D(0.7f), k =>
            {
                if (gather == null) return;
                gather.color = new Color(1f, 0.8f, 0.35f, 0.75f * k);
                gather.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(cardW * 0.6f, cardW * 1.8f, k);
            });
            // the turn: quick, overshooting past full size and settling
            AudioManager.I.Sfx("impact");
            AudioManager.I.Sfx("reveal5");
            Haptics.Big();
            UI.Tween(D(0.28f), k => { if (c != null) c.localScale = new Vector3(UI.EaseOutBack(k), 1, 1) * Mathf.Lerp(1.25f, 1f, k); });
            // flash
            var flash = UI.Image(o, new Color(1f, 0.93f, 0.72f, 0.6f), UI.White, "Flash");
            flash.raycastTarget = false;
            UI.Fill(flash.rectTransform);
            // ring and glyph wheel bursting out from the card
            var ring = UI.Image(o, new Color(1f, 0.82f, 0.4f, 0.95f), UI.Ring, "Burst");
            ring.raycastTarget = false;
            ring.rectTransform.position = c.position;
            Image wheel = null;
            if (UI.GlyphRing != null)
            {
                wheel = UI.Image(o, new Color(1f, 0.86f, 0.5f, 0.8f), UI.GlyphRing, "Wheel");
                wheel.raycastTarget = false; wheel.preserveAspect = true;
                wheel.rectTransform.position = c.position;
            }
            var basePos = grid.anchoredPosition;
            var cardPos = c.localPosition;
            yield return UI.TweenRoutine(D(0.7f), k =>
            {
                // the card itself rattles and rocks a little as it lands, settling by the end (owner, 21 Dec)
                if (c != null)
                {
                    float ca = 7f * (1 - k);
                    c.localPosition = cardPos + new Vector3(Random.Range(-ca, ca), Random.Range(-ca, ca), 0);
                    c.localEulerAngles = new Vector3(0, 0, Mathf.Sin(k * 46f) * 4f * (1 - k));
                }
                if (flash != null) flash.color = new Color(1f, 0.93f, 0.72f, 0.6f * (1 - k) * (1 - k));
                if (ring != null)
                {
                    ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(cardW, cardW * 4f, Mathf.Sqrt(k));
                    ring.color = new Color(1f, 0.82f, 0.4f, 0.95f * (1 - k));
                }
                if (wheel != null)
                {
                    wheel.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(cardW * 0.8f, cardW * 2.6f, Mathf.Sqrt(k));
                    wheel.rectTransform.localEulerAngles = new Vector3(0, 0, -90f * k);
                    wheel.color = new Color(1f, 0.86f, 0.5f, 0.8f * (1 - k));
                }
                if (gather != null) gather.color = new Color(1f, 0.8f, 0.35f, 0.75f * (1 - k));
                // the shake fades out over the first half
                float amp = 16f * Mathf.Max(0f, 1f - k * 2f);
                if (grid != null) grid.anchoredPosition = basePos + new Vector2(Random.Range(-amp, amp), Random.Range(-amp, amp));
            });
            if (grid != null) grid.anchoredPosition = basePos;
            if (c != null) { c.localPosition = cardPos; c.localEulerAngles = Vector3.zero; }
            if (flash != null) Object.Destroy(flash.gameObject);
            if (ring != null) Object.Destroy(ring.gameObject);
            if (wheel != null) Object.Destroy(wheel.gameObject);
            if (gather != null) Object.Destroy(gather.gameObject);
            yield return new WaitForSecondsRealtime(D(0.25f));
        }

        static void NewGlow(RectTransform card, bool sparkle)
        {
            var glow = UI.Image(card, new Color(1f, 0.84f, 0.42f, 0.85f), UI.Soft, "NewGlow");
            glow.raycastTarget = false;
            UI.Fill(glow.rectTransform, -70, -70, -70, -70);
            glow.transform.SetAsFirstSibling();
            var le = glow.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
            glow.gameObject.AddComponent<RelicPulse>();
            Relic.Shimmer(card, 0.35f, 0.6f);
            var sh = card.GetComponentInChildren<RelicShimmer>();
            if (sh != null) { sh.period = 2.8f; sh.sweep = 1.2f; sh.phase = Random.value * 2.8f; } // a gleam every few seconds, cards out of step
            if (sparkle)
            {
                var sp = UI.Node("Sparkles", card);
                UI.Fill(sp);
                sp.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var tw = sp.gameObject.AddComponent<RelicSparkles>();
                tw.count = 9; tw.radius = 150f;
            }
        }

        static void Chamber(RectTransform o, string heading, bool forge = false)
        {
            var glow = UI.Image(o, forge ? new Color(1f, 0.45f, 0.15f, 0.32f) : new Color(1f, 0.72f, 0.3f, 0.22f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2200, 1500));
            var disc = Relic.Sun(o, 1000, 2f);
            disc.anchoredPosition = new Vector2(0, 20);
            foreach (var im in disc.GetComponentsInChildren<Image>()) im.color = new Color(im.color.r, im.color.g, im.color.b, im.color.a * 0.14f);
            if (!forge)
            {
                var thread = Relic.AetherThread(o, 1700, 70, 8);
                thread.anchoredPosition = new Vector2(0, 10);
            }
            var title = UI.Text(o, heading, 46, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(900, 70));
            var sun = Relic.Sun(o, 44);
            sun.anchorMin = sun.anchorMax = new Vector2(0.5f, 1); sun.anchoredPosition = new Vector2(0, -112);
            foreach (var x in new[] { -1f, 1f })
            {
                var rule = UI.Image(o, UI.GoldDeep, UI.White, "Rule");
                UI.Place(rule.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(x * 150, -112), new Vector2(220, 2));
            }
        }

        /// <summary>The pity tablet: two gold progress bars with counts, and a note below.</summary>
        internal static void PityTablet(Transform parent, string l5, int v5, int max5, string l4, int v4, int max4, string note, float width)
        {
            var tab = UI.Panel(parent, UI.PanelColor);
            tab.raycastTarget = false;
            // owner, 23 Dec: taller, so the three lines sit inside the carved border instead of under it
            UI.Size(tab, width, 146);
            UI.VLayout(tab, 4, 0, TextAnchor.MiddleLeft);
            var vl = tab.GetComponent<VerticalLayoutGroup>(); vl.padding = new RectOffset(34, 32, 26, 22);
            foreach (var row in new[] { new object[] { l5, v5, max5 }, new object[] { l4, v4, max4 } })
            {
                var r = Widgets.Row(tab.transform, 29, 10);
                var lt = UI.Text(r, (string)row[0], 22, UI.Ink); UI.Size(lt, 140, 29);
                var holder = UI.Node("Bar", r); UI.Size(holder, -1, 10, 1);
                var bar = Widgets.Bar(holder, (int)row[2] > 0 ? (int)row[1] / (float)(int)row[2] : 0f, UI.Gold, 10);
                UI.Fill(bar.transform.parent.GetComponent<RectTransform>());
                var vt = UI.Text(r, "<b>" + row[1] + "</b>/" + row[2], 22, UI.Ink, TextAnchor.MiddleRight); UI.Size(vt, 84, 29);
            }
            var nt = UI.Text(tab.transform, note, 20, UI.Mute, TextAnchor.MiddleLeft);
            UI.Size(nt, -1, 27);
            nt.resizeTextForBestFit = true; nt.resizeTextMinSize = 12; nt.resizeTextMaxSize = 24;
        }

        /// <summary>The character banner's stepped gold shrine frame: the gold trim with a deep-gold band inside it
        /// (inside the art, which is masked; the trial button and rate-up column leave no room for side banners).</summary>
        internal static void Shrine(Image art)
        {
            var band = UI.Image(art.transform, UI.GoldDeep, UI.TrimRounded, "ShrineBand");
            UI.Fill(band.rectTransform, 6, 6, 6, 6);
            band.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.TrimToFront(art);
        }

        public static IEnumerator Play(List<PullResult> results, System.Action again, System.Action done)
        {
            int top = 3;
            foreach (var r in results) top = Mathf.Max(top, r.hero != null ? r.hero.rarity : r.weapon != null ? r.weapon.rarity : 3);
            Color gc = UI.RarityColor(top);
            Busy = true;
            var o = GameRoot.I.Overlay("Gacha");
            AudioManager.I.SingWhile(o.gameObject);   // the choir rises out of the menu's music until this overlay is gone

            // the heroes who get their own summon intro (by the Summon intros setting), in pull order; duplicates
            // replay theirs only for 5-stars (owner, 20 Dec: no videos for 4- and 3-star dupes); the first one
            // starts loading now, behind the summon video, so it follows the white flash without a wait
            var intros = new List<PullResult>();
            int introMode = Settings.SummonIntros;
            if (introMode != 2)
                foreach (var r in results)
                    if (r.hero != null && (r.isNew || (introMode == 0 && r.hero.rarity >= 5)) && !intros.Contains(r) && UltimateCinematic.IntroClip(r.hero.id) != null) intros.Add(r);
            UltimateCinematic nextIntro = intros.Count > 0 ? UltimateCinematic.PrepareIntro(intros[0].hero.id) : null;
            skipAllIntros = false;

            // straight into the video for the pull's best rarity: the screen dips to black while it loads
            RectTransform whiteOut = null;
            var cine = SummonCinematic.Prepare(top);
            if (cine != null)
            {
                var dip = CoverScreen.On(UI.Image(o, new Color(0, 0, 0, 0), UI.White, "Dip"));
                dip.raycastTarget = true;
                if (!SummonCinematic.MusicPlaysOn) AudioManager.I.Duck(0f, 0.4f);
                float wait = 0;
                while (wait < 0.25f || (!cine.Ready && !cine.Failed && wait < 2.5f))
                {
                    wait += Time.unscaledDeltaTime;
                    dip.color = new Color(0, 0, 0, UI.EaseOut(Mathf.Clamp01(wait / 0.25f)));
                    yield return null;
                }
                if (cine.Ready && !cine.Failed)
                {
                    var holder = new RectTransform[1];
                    yield return Cinematic(o, cine, top, holder);
                    whiteOut = holder[0];
                }
                cine.Dispose();
                if (whiteOut == null) UI.Clear(o);
            }

            // backup when a video is missing or won't load: the drawn summoning circle and flash
            if (whiteOut == null)
            {
                var bg = UI.Image(o, new Color32(7, 3, 15, 255), UI.White, "Bg");
                UI.Fill(bg.rectTransform);
                bg.raycastTarget = true;
                var glow = UI.Image(o, new Color(0.3f, 0.15f, 0.55f, 0.8f), UI.Soft, "Glow");
                UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1800, 1800));
                var sigil = UI.Node("Sigil", o);
                UI.Place(sigil, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 700));
                var r1 = UI.Image(sigil, gc, UI.Ring, "Ring1"); UI.Fill(r1.rectTransform);
                var r2 = UI.Image(sigil, gc * new Color(1, 1, 1, 0.6f), UI.Ring, "Ring2"); UI.Fill(r2.rectTransform, 60, 60, 60, 60);
                var r3 = UI.Image(sigil, Color.white, UI.Ring, "Ring3"); UI.Fill(r3.rectTransform, 160, 160, 160, 160);
                var star = UI.Image(sigil, gc * new Color(1, 1, 1, 0.5f), UI.Star, "Star"); UI.Fill(star.rectTransform, 170, 170, 170, 170);
                var core = UI.Image(sigil, Color.white, UI.Soft, "Core"); UI.Fill(core.rectTransform, 260, 260, 260, 260);
                AudioManager.I.Sfx("charge");
                float t = 0;
                while (t < 1.2f)
                {
                    t += Time.unscaledDeltaTime;
                    r1.transform.localEulerAngles = new Vector3(0, 0, t * 40);
                    r2.transform.localEulerAngles = new Vector3(0, 0, -t * 60);
                    star.transform.localEulerAngles = new Vector3(0, 0, t * 25);
                    sigil.localScale = Vector3.one * (1 + t * 0.05f);
                    yield return null;
                }
                AudioManager.I.Sfx("reveal" + top); if (top >= 5) Haptics.Big(); else if (top == 4) Haptics.Ultimate();
                var flash = UI.Image(o, gc, UI.Soft, "Burst");
                UI.Place(flash.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 400));
                yield return UI.TweenRoutine(0.5f, k => { flash.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(400, 3600, k); flash.color = new Color(gc.r, gc.g, gc.b, 1 - k * 0.6f); });
            }

            // each hero's own intro, one after another (a 5-star with no intro gets the still splash); Back skips the rest
            bool first = true;
            spoken.Clear();
            foreach (var r in results)
            {
                if (r.hero == null || skipAllIntros) continue;
                int idx = intros.IndexOf(r);
                if (idx >= 0)
                {
                    var cur = nextIntro;
                    nextIntro = idx + 1 < intros.Count ? UltimateCinematic.PrepareIntro(intros[idx + 1].hero.id) : null;
                    var played = new bool[1];
                    if (cur != null) { yield return Intro(o, r, cur, first ? whiteOut : null, played); cur.Dispose(); }
                    if (played[0]) { spoken.Add(r.hero.id); if (first) { whiteOut = null; first = false; } continue; }
                }
                if (r.hero.rarity < 5) continue;
                UI.Clear(o);
                var splash = Splash(o, r);
                splash.MoveNext(); // builds the splash under the white
                if (first) { FadeWhite(whiteOut); whiteOut = null; first = false; }
                while (splash.MoveNext()) yield return splash.Current;
            }
            if (nextIntro != null) nextIntro.Dispose();
            if (intros.Count > 0) AudioManager.I.Duck(1f, 1f);

            UI.Clear(o);
            var bg2 = UI.Image(o, new Color32(12, 10, 9, 255), UI.White, "Bg");
            UI.Fill(bg2.rectTransform);
            bg2.raycastTarget = true;
            Chamber(o, "Summon results");
            int cols = results.Count >= 5 ? 5 : results.Count;
            var grid = UI.Node("Grid", o);
            var gl = UI.Grid(grid, new Vector2(230, 300), new Vector2(22, 22));
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = cols;
            gl.childAlignment = TextAnchor.MiddleCenter;
            UI.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(cols * 252, 660));
            {
                // the cards fill the room between the title and the buttons (up to 1.35×), on any screen shape
                int rows = (results.Count + cols - 1) / cols;
                var room = o.rect;
                float s = Mathf.Min(1.35f, Mathf.Min((room.height - 330f) / (rows * 322f), (room.width - 120f) / (cols * 252f)));
                if (s > 0.5f) grid.localScale = Vector3.one * s;
                grid.anchoredPosition = new Vector2(0, 0);
                grid.sizeDelta = new Vector2(cols * 252, rows * 322);
            }
            var cards = new List<Transform>();
            var cardRarity = new List<int>();
            foreach (var r in results)
            {
                if (r.weapon != null)
                {
                    // a weapon from a banner that mixes them in: built like a hero card (painted frame, tag, big stars, plaque)
                    var w = r.weapon;
                    Widgets.WeaponResultCard(grid, w, r.weaponLabel);
                    var wt = grid.GetChild(grid.childCount - 1);
                    if (r.weaponLabel == "New") NewGlow((RectTransform)wt, true);
                    wt.localScale = new Vector3(0, 1, 1);
                    cards.Add(wt); cardRarity.Add(w.rarity);
                    continue;
                }
                if (r.hero == null) continue;
                cardRarity.Add(r.hero.rarity);
                Widgets.HeroCard(grid, r.hero, null, false, false, r.isNew, false, true);
                var cardT = grid.GetChild(grid.childCount - 1);
                if (r.isNew || r.hero.rarity >= 5) NewGlow((RectTransform)cardT, r.isNew); // new heroes, and every 5-star; new ones sparkle
                if (!r.isNew && !string.IsNullOrEmpty(r.dupLabel))
                {
                    // totem plaque: a small stepped obsidian plaque, clear of the element glyph
                    var dl = UI.Image(cardT, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.Pill, "Dup");
                    UI.Trim(dl, UI.GoldDeep);
                    UI.Place(dl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(18, -10), new Vector2(160, 32));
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
            var speedTap = TapToSpeed(o);
            for (int i = 0; i < cards.Count; i++)
            {
                if (revealAll) { RevealRest(cards, cardRarity, i); break; }
                yield return RevealCard(o, grid, cards[i], cardRarity[i]);
            }
            if (speedTap != null) Object.Destroy(speedTap.gameObject);
            ResultsVoice(results);
            Busy = false;
            var row = UI.Node("Buttons", o);
            UI.HLayout(row, 20, 0, TextAnchor.MiddleCenter);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(900, 104));
            var cfg = Game.DB.gacha;
            if (results.Count > 1 && Game.CanAffordPulls(results.Count))
                if (again != null) UI.Size(UI.Button(row, "Summon ×" + results.Count + " again", () => { AudioManager.I.FadeVoice(); Object.Destroy(o.gameObject); again(); }, BtnStyle.Teal), 340, 104);
            UI.Size(UI.Button(row, "Done", () => { AudioManager.I.FadeVoice(); Object.Destroy(o.gameObject); done(); }, BtnStyle.Dark), 240, 104);
        }

        /// <summary>Weapon summons: a forge flash, then the weapon cards.</summary>
        public static IEnumerator PlayWeapons(List<Weapons.Result> results, System.Action again, System.Action done)
        {
            int top = 3;
            foreach (var r in results) if (r.weapon != null) top = Mathf.Max(top, r.weapon.rarity);
            Color gc = UI.RarityColor(top);
            var o = GameRoot.I.Overlay("Forge");
            AudioManager.I.SingWhile(o.gameObject);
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
            Chamber(o, "Forge results", true);
            int cols = results.Count >= 5 ? 5 : results.Count;
            var grid = UI.Node("Grid", o);
            // same card shape as hero results: the painted 3:4 frames (owner, 21 Dec)
            var gl = UI.Grid(grid, new Vector2(230, 300), new Vector2(22, 22));
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = cols;
            gl.childAlignment = TextAnchor.MiddleCenter;
            UI.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(cols * 252, 660));
            {
                int rows = (results.Count + cols - 1) / cols;
                var room = o.rect;
                float s = Mathf.Min(1.35f, Mathf.Min((room.height - 330f) / (rows * 322f), (room.width - 120f) / (cols * 252f)));
                if (s > 0.5f) grid.localScale = Vector3.one * s;
                grid.sizeDelta = new Vector2(cols * 252, rows * 322);
            }
            var speedTap = TapToSpeed(o);
            var rest = new List<Transform>(); var restRar = new List<int>();
            foreach (var r in results)
            {
                if (r.weapon == null) continue;
                var w = r.weapon;
                var card = Widgets.WeaponResultCard(grid, w, r.label);
                if (r.label == "New") NewGlow(card.rectTransform, true);
                card.transform.localScale = new Vector3(0, 1, 1);
                Canvas.ForceUpdateCanvases();
                if (revealAll) { rest.Add(card.transform); restRar.Add(w.rarity); continue; }
                yield return RevealCard(o, grid, card.transform, w.rarity);
            }
            RevealRest(rest, restRar, 0);
            if (speedTap != null) Object.Destroy(speedTap.gameObject);
            var row = UI.Node("Buttons", o);
            UI.HLayout(row, 20, 0, TextAnchor.MiddleCenter);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(900, 104));
            if (Game.Save.fangCrystals >= results.Count * Game.DB.gacha.weaponCost)
                if (again != null) UI.Size(UI.Button(row, "Forge ×" + results.Count + " again", () => { Object.Destroy(o.gameObject); again(); }, BtnStyle.Forge), 340, 104);
            UI.Size(UI.Button(row, "Done", () => { Object.Destroy(o.gameObject); done(); }, BtnStyle.Dark), 240, 104);
        }

        /// <summary>
        /// Plays the summon cinematic full screen from black. The clip fades in, and its own white flash at the end is caught by a white layer that stays up
        /// (returned in whiteOut) while the next screen is built underneath it.
        /// </summary>
        static IEnumerator Cinematic(RectTransform o, SummonCinematic cine, int top, RectTransform[] whiteOut)
        {
            if (!SummonCinematic.MusicPlaysOn) AudioManager.I.Duck(0f, 0.4f);
            Haptics.Tick();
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
            var skipBtn = UI.Button(o, "Skip  ›", () => skip = true, BtnStyle.Dark, 30);
            var skipRt = (RectTransform)skipBtn.transform;
            UI.Place(skipRt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -24), new Vector2(210, 100));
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
                if (shown > 0.9f && skipGroup.alpha < SkipAlpha) { skipGroup.alpha = Mathf.Min(SkipAlpha, skipGroup.alpha + d * 1.5f); skipGroup.interactable = true; }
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

        [AutoStaticsCleanup] static bool skipAllIntros;
        /// <summary>Heroes whose summon line was heard in this pull (in his intro video or on his splash).</summary>
        [AutoStaticsCleanup] static readonly HashSet<string> spoken = new HashSet<string>();

        /// <summary>On the results, the best hero not yet heard says his summon line (new heroes first, then rarity).</summary>
        static void ResultsVoice(List<PullResult> results)
        {
            PullResult best = null;
            foreach (var r in results)
            {
                if (r == null || r.hero == null || spoken.Contains(r.hero.id) || !VoiceLines.Has(r.hero, "summon")) continue;
                if (best == null || (r.isNew && !best.isNew) || (r.isNew == best.isNew && r.hero.rarity > best.hero.rarity)) best = r;
            }
            if (best != null) VoiceLines.Play(best.hero, "summon");
        }

        /// <summary>
        /// A hero's summon intro, full screen: his own 8 s cinematic (voice line in the clip), and over its last pose his
        /// name card, drawn here because the clip has no text: stars, name, title, element, class, personality, and New
        /// or the Totems a duplicate gives. The last frame holds until a tap. Skip jumps to the pose and the card; Back
        /// skips every intro left. played[0] is false if the clip never started (the caller shows the still splash).
        /// </summary>
        static IEnumerator Intro(RectTransform o, PullResult r, UltimateCinematic v, RectTransform whiteOut, bool[] played)
        {
            var c = r.hero;
            float wait = 0;
            while (!v.Ready && !v.Failed && wait < 2.5f) { wait += Time.unscaledDeltaTime; yield return null; }
            if (!v.Ready || v.Failed) yield break;

            UI.Clear(o);
            AudioManager.I.Duck(0f, 0.3f);
            var black = CoverScreen.On(UI.Image(o, Color.black, UI.White, "Black"));
            black.raycastTarget = true;
            var vgo = new GameObject("Video", typeof(RectTransform));
            vgo.transform.SetParent(o, false);
            var raw = vgo.AddComponent<RawImage>();
            raw.texture = v.texture;
            raw.raycastTarget = false;
            raw.color = new Color(1, 1, 1, 0);
            CoverScreen.On(raw, v.Aspect);

            // the name card, bottom left over a soft dark band, hidden until the pose
            var cardLayer = UI.Fill(UI.Node("NameCardLayer", o));
            var cardGroup = cardLayer.gameObject.AddComponent<CanvasGroup>();
            cardGroup.alpha = 0; cardGroup.blocksRaycasts = false;
            var shade = UI.Image(cardLayer, Color.white, UI.White, "Shade");
            shade.raycastTarget = false;
            UI.Place(shade.rectTransform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(0, 460));
            shade.rectTransform.anchorMax = new Vector2(1, 0);
            var g = shade.gameObject.AddComponent<UIGradient>(); g.top = new Color(0, 0, 0, 0); g.bottom = new Color(0, 0, 0, 0.78f);
            var card = UI.Node("NameCard", cardLayer);
            UI.Place(card, new Vector2(0, 0), new Vector2(0, 0), new Vector2(90, 60), new Vector2(1150, 330));
            UI.VLayout(card, 4, 0, TextAnchor.LowerLeft);
            UI.Stars(card, c.rarity, 40);
            var name = UI.Text(card, c.displayName, 84, Color.white, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Size(name, -1, 104);
            name.resizeTextForBestFit = true; name.resizeTextMaxSize = 84; name.resizeTextMinSize = 44;
            UI.Shadow(name, 4);
            var title = UI.Text(card, c.title, 36, UI.Gold, TextAnchor.LowerLeft, true, FontStyle.Italic);
            UI.Size(title, -1, 48);
            UI.Shadow(title, 3);
            var tags = Widgets.Row(card, 44, 10);
            UI.Tag(tags, ElementInfo.Name(c.element)); UI.Tag(tags, ClassInfo.Name(c.Class)); UI.Tag(tags, c.personality.ToString());
            UI.Tag(tags, r.isNew ? "New hero" : "Duplicate · " + r.dupLabel, r.isNew ? UI.Red : UI.Gold);
            var cardStart = card.anchoredPosition;

            bool skip = false;
            backPressed = false;
            var skipBtn = UI.Button(o, "Skip  ›", () => skip = true, BtnStyle.Dark, 30);
            UI.Place((RectTransform)skipBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -24), new Vector2(210, 100));
            var skipGroup = skipBtn.gameObject.AddComponent<CanvasGroup>();
            skipGroup.alpha = 0; skipGroup.interactable = false;

            v.Play();
            wait = 0;
            while (v.player != null && v.player.frame < 1 && !v.Failed && wait < 1.5f) { wait += Time.unscaledDeltaTime; yield return null; }
            played[0] = true;
            if (whiteOut != null) FadeWhite(whiteOut);

            float len = v.Length, hold = len - 1.6f, shown = 0, safety = 0;
            bool cardShown = false, jumped = false;
            System.Action showCard = () =>
            {
                if (cardShown) return;
                cardShown = true;
                skipGroup.alpha = 0; skipGroup.interactable = false;
                if (c.rarity >= 5) Haptics.Big(); else if (c.rarity == 4) Haptics.Ultimate(); else Haptics.Tick();
                UI.Tween(0.5f, k =>
                {
                    if (cardGroup == null) return;
                    cardGroup.alpha = k;
                    card.anchoredPosition = cardStart + new Vector2(-80f * (1 - UI.EaseOut(k)), 0);
                });
            };
            while (!v.Failed && safety < len + 4f)
            {
                if (backPressed) { skipAllIntros = true; break; }
                float d = Time.unscaledDeltaTime;
                if (Application.isFocused) safety += d;
                shown += d;
                float vt = v.Time;
                raw.color = new Color(1, 1, 1, Mathf.Clamp01(shown / 0.3f));
                if (!cardShown && shown > 0.9f && skipGroup.alpha < SkipAlpha) { skipGroup.alpha = Mathf.Min(SkipAlpha, skipGroup.alpha + d * 1.5f); skipGroup.interactable = true; }
                if (skip && !jumped) { jumped = true; if (v.player != null && vt < hold) v.player.time = hold; }
                if (vt >= hold || jumped) showCard();
                // stop a hair before the end so the last pose stays on screen
                if (v.Ended || vt >= len - 0.06f) { if (v.player != null) v.player.Pause(); break; }
                yield return null;
            }
            if (!skipAllIntros)
            {
                showCard();
                // the pose and the card hold until a tap (or a few seconds)
                tapped = false;
                UI.Hit(o, () => tapped = true);
                float t = 0;
                while (!tapped && !backPressed && t < 8f) { t += Time.unscaledDeltaTime; yield return null; }
                if (backPressed) skipAllIntros = true;
            }
            float vol = v.audio != null ? v.audio.volume : 0;
            yield return UI.TweenRoutine(0.2f, k => { if (v.audio != null) v.audio.volume = vol * (1 - k); if (raw != null) raw.color = new Color(1 - k, 1 - k, 1 - k, 1); });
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

        /// <summary>A hero given as a gift (Ari, the Act 1 gift): the 5-star splash with the gift's words in place of
        /// his quote, held until tapped. Plays over everything, then calls done.</summary>
        public static void Gift(CharacterData c, string note, System.Action done)
        {
            if (c == null) { if (done != null) done(); return; }
            GameRoot.I.StartCoroutine(GiftRoutine(c, note, done));
        }

        static IEnumerator GiftRoutine(CharacterData c, string note, System.Action done)
        {
            var o = GameRoot.I.Overlay("Gift");
            spoken.Clear();
            skipAllIntros = false;
            var r = new PullResult { hero = c, isNew = true };
            // owner, 26 Dec: a gift hero arrives with his summon video (Resources/Cinematics/Summon/summon_<id>.mp4, when it
            // exists), then his banner art (Resources/Banners/gift_<id>.jpg) with the gift's words; the still splash is the fallback
            var intro = UltimateCinematic.PrepareIntro(c.id);
            if (intro != null)
            {
                var played = new bool[1];
                yield return Intro(o, r, intro, null, played);
                intro.Dispose();
                if (played[0]) spoken.Add(c.id);
                AudioManager.I.Duck(1f, 1f);
                UI.Clear(o);
            }
            var bannerArt = Resources.Load<Sprite>("Banners/gift_" + c.id);
            var shown = bannerArt != null ? BannerCard(o, c, bannerArt, note) : Splash(o, r, note);
            while (shown.MoveNext()) yield return shown.Current;
            AudioManager.I.FadeVoice();
            if (o != null) Object.Destroy(o.gameObject);
            if (done != null) done();
        }

        /// <summary>A gift hero's banner art across the whole screen, his name card and the gift's words over a dark band at the
        /// bottom, held until tapped.</summary>
        static IEnumerator BannerCard(RectTransform o, CharacterData c, Sprite art, string note)
        {
            var black = CoverScreen.On(UI.Image(o, Color.black, UI.White, "Black"));
            black.raycastTarget = true;
            var img = UI.Image(o, new Color(1, 1, 1, 0), art, "Banner");
            img.raycastTarget = false;
            CoverScreen.On(img, art.rect.height > 0 ? art.rect.width / art.rect.height : 16f / 9f);
            var shade = UI.Image(o, Color.white, UI.White, "Shade");
            shade.raycastTarget = false;
            UI.Place(shade.rectTransform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(0, 460));
            shade.rectTransform.anchorMax = new Vector2(1, 0);
            var g = shade.gameObject.AddComponent<UIGradient>(); g.top = new Color(0, 0, 0, 0); g.bottom = new Color(0, 0, 0, 0.8f);
            var card = UI.Node("NameCard", o);
            UI.Place(card, new Vector2(0, 0), new Vector2(0, 0), new Vector2(90, 60), new Vector2(1300, 380));
            UI.VLayout(card, 4, 0, TextAnchor.LowerLeft);
            var group = card.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0;
            UI.Stars(card, c.rarity, 40);
            var name = UI.Text(card, c.displayName, 84, Color.white, TextAnchor.LowerLeft, true, FontStyle.Bold); UI.Size(name, -1, 104);
            name.resizeTextForBestFit = true; name.resizeTextMaxSize = 84; name.resizeTextMinSize = 44; UI.Shadow(name, 4);
            var title = UI.Text(card, c.title, 36, UI.Gold, TextAnchor.LowerLeft, true, FontStyle.Italic); UI.Size(title, -1, 48); UI.Shadow(title, 3);
            if (!string.IsNullOrEmpty(note)) { var n = UI.Text(card, note, 34, Color.white, TextAnchor.LowerLeft, true, FontStyle.Bold); UI.Size(n, -1, 90); UI.Shadow(n, 3); }
            AudioManager.I.Sfx("reveal5"); Haptics.Big();
            var start = card.anchoredPosition;
            UI.Tween(0.6f, k => { if (img != null) img.color = new Color(1, 1, 1, k); });
            UI.Tween(0.5f, k => { if (group == null) return; group.alpha = k; card.anchoredPosition = start + new Vector2(-80f * (1 - UI.EaseOut(k)), 0); });
            tapped = false;
            UI.Hit(o, () => tapped = true);
            while (!tapped) yield return null;   // a gift waits for the tap
        }

        static IEnumerator Splash(RectTransform o, PullResult r, string note = null)
        {
            var c = r.hero;
            Color ec = ElementInfo.Color(c.element);
            var bg = UI.Image(o, Color.white, UI.White, "Bg");
            UI.Fill(bg.rectTransform);
            bg.raycastTarget = true;
            var g = bg.gameObject.AddComponent<UIGradient>(); g.top = new Color32(14, 12, 10, 255); g.bottom = ec * new Color(0.6f, 0.6f, 0.6f, 1);
            var art = UI.FadedArt(o, c.GetPortrait(0), Color.white);
            UI.Place(art.rectTransform, new Vector2(0.3f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 980));
            var txt = UI.Node("Text", o);
            UI.Place(txt, new Vector2(0.72f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 600));
            UI.VLayout(txt, 14, 0, TextAnchor.MiddleLeft);
            UI.Stars(txt, c.rarity, 44);
            var n = UI.Text(txt, c.displayName, 76, Color.white, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(n, -1, 100);
            n.resizeTextForBestFit = true; n.resizeTextMaxSize = 76; n.resizeTextMinSize = 40;
            var ti = UI.Text(txt, c.title, 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Italic); UI.Size(ti, -1, 50);
            var tags = Widgets.Row(txt, 40, 10);
            UI.Tag(tags, ElementInfo.Name(c.element)); UI.Tag(tags, ClassInfo.Name(c.Class)); UI.Tag(tags, c.personality.ToString());
            UI.Tag(tags, r.isNew ? "New hero" : "Duplicate · " + r.dupLabel, r.isNew ? UI.Red : UI.Gold);
            var q = note != null ? UI.Text(txt, note, 34, UI.Ink, TextAnchor.UpperLeft, true, FontStyle.Bold) : UI.Text(txt, "“" + c.quote + "”", 30, UI.Ink, TextAnchor.UpperLeft, true, FontStyle.Italic); UI.Size(q, -1, 140);
            AudioManager.I.Sfx("reveal5"); Haptics.Big();
            if (VoiceLines.Play(c, "summon")) spoken.Add(c.id);   // his recorded summon line (an intro video has it built in)
            var start = art.rectTransform.anchoredPosition;
            UI.Tween(0.7f, k => { if (art != null) { art.rectTransform.anchoredPosition = start + new Vector2(-300 * (1 - UI.EaseOut(k)), 0); art.color = new Color(1, 1, 1, k); } });
            tapped = false;
            UI.Hit(o, () => tapped = true);
            float t = 0;
            while (!tapped && (note != null || t < 6f)) { t += Time.unscaledDeltaTime; yield return null; }   // a gift waits for the tap
        }
    }

    /// <summary>Keeps a layout box's height at its width / aspect, so a picture inside shows whole (the First Light banner).</summary>
    public class HeightFromWidth : UnityEngine.EventSystems.UIBehaviour
    {
        public float aspect = 3f;
        /// <summary>No taller than this (0: as tall as the shape asks): a long phone crops the picture instead.</summary>
        public float most;
        LayoutElement le;
        protected override void OnEnable() { base.OnEnable(); Apply(); }
        protected override void OnRectTransformDimensionsChange() { Apply(); }
        void Apply()
        {
            if (le == null) le = GetComponent<LayoutElement>();
            var rt = transform as RectTransform;
            if (le == null || rt == null || aspect <= 0f || rt.rect.width <= 0f) return;
            float h = Mathf.Round(rt.rect.width / aspect);
            if (most > 0f) h = Mathf.Min(h, most);
            if (Mathf.Abs(le.preferredHeight - h) < 1f) return;
            le.preferredHeight = h; le.minHeight = h; le.flexibleHeight = 0f;
        }
    }
}
