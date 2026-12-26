using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Layout Beta (owner, 23 Dec 2026: "the side rail is really speaking to me"; mockups in the "Sunweaver top bar
    /// options" canvas): the menu tabs stand in a rail down the left edge instead of the top bar, and the currencies move
    /// to a pill in the top-right corner, so every menu screen gets the full height. Kept apart from today's top bar
    /// (BuildTopBar is untouched): switched on and off from Home's Beta Features menu, remembered on this device. The rail
    /// fills the same fields the bar does (tabs, badges, avatar, currencies), so RefreshTopBar, the tutorial's marks and
    /// the unlock locks work unchanged. Hidden on the same screens the bar is (battles, 3D scenes, the title).
    /// </summary>
    public partial class GameRoot
    {
        const string LayoutBetaKey = "aw.layout.rail";

        /// <summary>The side rail is on (Layout Beta).</summary>
        public static bool LayoutBeta { get { return PlayerPrefs.GetInt(LayoutBetaKey, 0) == 1; } }

        /// <summary>The rail's width: phones get thumb-sized tiles.</summary>
        public static float RailW { get { return UI.Phone ? 170 : 124; } }

        /// <summary>The menu frame's room on each side: the top bar's height, or the rail's width (Layout Beta).</summary>
        public static float FrameTop { get { return LayoutBeta ? 0f : BarH; } }
        public static float FrameLeft { get { return LayoutBeta ? RailW : 0f; } }

        RectTransform railPill;   // the currencies, top right, while the rail is on

        /// <summary>How far down the currency pill reaches at the top-right corner (0 with the top bar): screens whose
        /// right column starts at the very top move it down this much (owner screenshots, 23 Dec: Armory, Market).</summary>
        public static float PillClear { get { return LayoutBeta ? (UI.Phone ? 100f : 68f) : 0f; } }

        /// <summary>Where a currency's tip sits and stays inside.</summary>
        RectTransform TipHost { get { return railPill != null ? canvasRoot : topBar; } }

        void BuildChrome()
        {
            if (LayoutBeta) BuildSideRail(); else BuildTopBar();
        }

        /// <summary>The screen area beside or under the menu frame (or the whole screen when the frame is hidden).</summary>
        void PlaceScreens(bool frame)
        {
            if (topBar != null) topBar.gameObject.SetActive(frame);
            if (railPill != null) railPill.gameObject.SetActive(frame);
            if (LayoutBeta) UI.Fill(screenLayer, frame ? RailW : 0f, 0f, 0f, 0f);
            else UI.Fill(screenLayer, 0f, frame ? BarH : 0f, 0f, 0f);
        }

        /// <summary>Layout Beta on or off: rebuilds the menu frame and the screen you're on.</summary>
        public void SetLayoutBeta(bool on)
        {
            if (on == LayoutBeta) return;
            PlayerPrefs.SetInt(LayoutBetaKey, on ? 1 : 0);
            PlayerPrefs.Save();
            if (currencyTip != null) { Destroy(currencyTip.gameObject); currencyTip = null; }
            if (topBar != null) Destroy(topBar.gameObject);
            if (railPill != null) Destroy(railPill.gameObject);
            topBar = null; railPill = null; testBadge = null;
            navButtons.Clear(); navFitted = false;
            heroesDot = null; interactDot = null;
            BuildChrome();
            // back in its place in the layer order: over the screens, under overlays and modals
            topBar.SetSiblingIndex(screenLayer.GetSiblingIndex() + 1);
            if (railPill != null) railPill.SetSiblingIndex(topBar.GetSiblingIndex() + 1);
            Navigate(CurrentId);
            Toast(on ? "Layout Beta on: the side rail" : "Layout Beta off: the top bar");
        }

        // ---- Muse's rail art (owner, 23 Dec: "this menu needs more style"), Resources/Rail/rail_*.png; any file not there
        // yet keeps the drawn look
        static Sprite RailArt(string name) { return Resources.Load<Sprite>("Rail/" + name); }

        /// <summary>Gives a rail tile Muse's carved frame (off and picked), in place of the drawn gradient and trim.</summary>
        static void SkinTab(Button b, string off, string on)
        {
            var offArt = RailArt(off);
            if (offArt == null) return;
            var img = b.GetComponent<Image>();
            var g = b.GetComponent<UIGradient>();
            if (g != null) Object.DestroyImmediate(g);
            var tr = b.transform.Find(UI.TrimName);
            if (tr != null) tr.gameObject.SetActive(false);
            img.sprite = offArt; img.color = Color.white;
            // 9-sliced (80 px borders in the meta): only the middle stretches, so the corner studs stay round on any tile;
            // the borders drawn at about 30% of the tile's height
            if (offArt.border.w > 0f)
            {
                img.type = Image.Type.Sliced;
                float h = b.GetComponent<LayoutElement>() != null && b.GetComponent<LayoutElement>().preferredHeight > 0 ? b.GetComponent<LayoutElement>().preferredHeight : 90f;
                img.pixelsPerUnitMultiplier = offArt.border.w / (h * 0.3f) * (100f / offArt.pixelsPerUnit);
            }
            else img.type = Image.Type.Simple;
            var ra = b.gameObject.AddComponent<RailTabArt>();
            ra.img = img; ra.off = offArt; ra.on = RailArt(on) ?? RailArt("rail_tab_on") ?? offArt;
        }

        void BuildSideRail()
        {
            bool phone = UI.Phone;
            float w = RailW, tile = w - (phone ? 22 : 18), tileH = phone ? 104 : 72;
            topBar = UI.Node("SideRail", canvasRoot);
            topBar.anchorMin = new Vector2(0, 0); topBar.anchorMax = new Vector2(0, 1); topBar.pivot = new Vector2(0, 0.5f);
            topBar.sizeDelta = new Vector2(w, 0); topBar.anchoredPosition = Vector2.zero;
            // the frieze stood up: carved stone, darker toward its foot, a gold edge toward the screen
            var bg = UI.Image(topBar, Color.white, UI.StoneTile != null ? UI.StoneTile : UI.TopBar != null ? UI.TopBar : UI.White, "Rail");
            UI.Fill(bg.rectTransform);
            var railBg = RailArt("rail_bg");
            if (railBg != null) bg.sprite = railBg;   // Muse's carved column (its gold edge drawn in)
            else
            {
                var gr = bg.gameObject.AddComponent<UIGradient>();
                gr.top = new Color(0.86f, 0.82f, 0.78f, 1f); gr.bottom = new Color(0.58f, 0.54f, 0.5f, 1f);
            }
            var edge = UI.Image(topBar, UI.Gold, UI.White, "Edge"); edge.raycastTarget = false;
            if (railBg != null) edge.enabled = false;
            UI.Place(edge.rectTransform, new Vector2(1, 0), new Vector2(1, 0.5f), Vector2.zero, new Vector2(phone ? 5 : 4, 0));
            edge.rectTransform.anchorMax = new Vector2(1, 1); edge.rectTransform.sizeDelta = new Vector2(phone ? 5 : 4, 0);

            var col = UI.Node("Column", topBar);
            // centred on the column (owner, 23 Dec: "a color change on the right side of the menu buttons"): Muse's pillar has a
            // carved border down each side, and the tiles sat left of centre, hiding the left one and showing the right one
            UI.Fill(col, phone ? 11 : 9, phone ? 14 : 10, phone ? 11 : 9, phone ? 14 : 10);
            var vl = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = phone ? 8 : 6; vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;

            // the player: his companion's face in a gold ring (name and level are in the Account screen)
            var chip = UI.Button(col, null, () => NavTap(ScreenId.Account), BtnStyle.Dark);
            UI.Size(chip, tile, tileH);
            SkinTab(chip, "rail_tab", "rail_tab_on");
            float rs = tileH - 12;
            var ring = UI.Image(chip.transform, UI.Gold, UI.Circle, "Ring");
            var ringArt = RailArt("rail_avatar_ring");
            if (ringArt != null)
            {
                // the carved ring sits over the face
                var over = UI.Image(chip.transform, Color.white, ringArt, "RingArt");
                over.raycastTarget = false; over.preserveAspect = true;
                UI.Place(over.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(rs + 14, rs + 14));
            }
            UI.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(rs, rs));
            var avMask = UI.Image(ring.transform, Color.white, UI.Circle, "Mask");
            UI.Fill(avMask.rectTransform, 3, 3, 3, 3);
            avMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            avatar = UI.Image(avMask.transform, Color.white, null, "Avatar");
            avatar.preserveAspect = true;
            UI.Fill(avatar.rectTransform, -4, -10, -4, 2);
            playerText = UI.Text(chip.transform, "", 14, UI.Ink, TextAnchor.MiddleCenter);   // kept for RefreshTopBar; not shown in the rail
            playerText.gameObject.SetActive(false);
            navButtons[ScreenId.Account] = chip;
            chip.gameObject.AddComponent<PressedLook>();

            // owner, 23 Dec: the tabs sit centred between the portrait and Settings (a flexible gap above them, as below)
            var gapTop = UI.Node("GapTop", col);
            var gte = gapTop.gameObject.AddComponent<LayoutElement>(); gte.flexibleHeight = 1; gte.minHeight = 0;
            // Home, then the six tabs, as in the bar
            var home = UI.Button(col, "Home", () => NavTap(ScreenId.Home), BtnStyle.Ghost, NavLabelSize);
            UI.Size(home, tile, tileH);
            SkinTab(home, "rail_tab", "rail_tab_on");
            StackLabel(home, Game.DB != null ? Game.DB.MenuIcon("home") : null, phone);
            home.gameObject.AddComponent<PressedLook>();
            navButtons[ScreenId.Home] = home;
            // Events moved into the Story screen, a button at its top (owner, 23 Dec)
            var navs = new[] { ScreenId.Campaign, ScreenId.Heroes, ScreenId.Armory, ScreenId.Summon, ScreenId.Shop };   // owner, 23 Dec: play, your team, then spending
            var icons = new[] { "nav_campaign", "nav_heroes", "shop_armory", "nav_summon", "nav_shop" };
            for (int n = 0; n < navs.Length; n++)
            {
                var sid = navs[n];
                var style = sid == ScreenId.Events ? BtnStyle.Banner : sid == ScreenId.Summon ? BtnStyle.Teal : BtnStyle.Ghost;
                var b = UI.Button(col, sid == ScreenId.Shop ? "Market" : sid == ScreenId.Campaign ? "Story" : sid.ToString(), () => NavTap(sid), style, NavLabelSize);
                UI.Size(b, tile, tileH);
                if (sid == ScreenId.Summon) SkinTab(b, "rail_tab_summon", "rail_tab_summon_on"); else SkinTab(b, "rail_tab", "rail_tab_on");
                StackLabel(b, Game.DB != null ? Game.DB.MenuIcon(icons[n]) : null, phone);
                b.gameObject.AddComponent<PressedLook>();
                navButtons[sid] = b;
                TutorialCoach.Mark("nav_" + sid, b);
                if (sid == ScreenId.Heroes)
                {
                    heroesDot = UI.Image(b.transform, UI.Red, UI.Circle, "Dot");
                    UI.Place(heroesDot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-16, -14), new Vector2(34, 34));   // owner, 23 Dec: the flat dot reads at this size (the ruby needed 64)
                    UI.Badge(heroesDot, false);
                    interactDot = UI.Image(b.transform, UI.Pink, UI.Heart, "Heart");
                    UI.Place(interactDot.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(16, -14), new Vector2(40, 40));   // owner, 24 Dec: looks as big as the red dot (the heart art fills less of its square), top-left corner
                    UI.Badge(interactDot, true);
                }
            }
            var spacer = UI.Node("Spacer", col);
            var sle = spacer.gameObject.AddComponent<LayoutElement>(); sle.flexibleHeight = 1; sle.minHeight = 0;
            // settings at the foot
            var gear = UI.Button(col, null, ShowSettings, BtnStyle.Dark);
            UI.Size(gear, tile, phone ? 90 : 62);
            SkinTab(gear, "rail_tab", "rail_tab");
            if (UI.SettingsIcon != null)
            {
                var gi = UI.Image(gear.transform, Color.white, UI.SettingsIcon, "Gear"); gi.preserveAspect = true;
                UI.Place(gi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(phone ? 70 : 48, phone ? 70 : 48));
            }
            else UI.Gear(gear.transform, phone ? 60 : 40, UI.Gold);

            BuildRailPill();
        }

        /// <summary>The currencies in a pill at the top-right corner (stamina | gems | gold), with the bar's taps and holds.</summary>
        void BuildRailPill()
        {
            bool phone = UI.Phone;
            var strip = UI.Image(canvasRoot, UI.Panel1, UI.Pill, "CurrencyPill");
            UI.Trim(strip, UI.Sandstone);
            railPill = strip.rectTransform;
            railPill.anchorMin = railPill.anchorMax = new Vector2(1, 1); railPill.pivot = new Vector2(1, 1);
            railPill.anchoredPosition = new Vector2(phone ? -16 : -12, phone ? -12 : -8);
            var fit = strip.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            railPill.sizeDelta = new Vector2(0, phone ? 76 : 50);
            bool carved = UI.SkinFrame(strip, "currency_bar", phone ? 76 : 50, 0.5f);   // Muse's carved bar, when it comes
            var shl = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            shl.padding = carved ? new RectOffset(phone ? 46 : 32, phone ? 48 : 34, 0, 0) : new RectOffset(phone ? 14 : 10, phone ? 18 : 12, 0, 0);   // clear of the carved ends
            shl.spacing = phone ? 10 : 8;
            shl.childAlignment = TextAnchor.MiddleCenter;
            shl.childControlWidth = true; shl.childControlHeight = true;
            shl.childForceExpandWidth = false; shl.childForceExpandHeight = false;
            RectTransform stSeg;
            staminaText = Segment(strip.transform, UI.StaminaIcon, UI.JadeBright, out stSeg);
            var stBtn = stSeg.gameObject.AddComponent<Button>();
            stBtn.transition = Selectable.Transition.None;
            stBtn.onClick.AddListener(() => { AudioManager.I.Sfx("click"); StaminaUI.ShowDropdown(stSeg); });
            if (phone) UI.TouchPad(stSeg, 6);
            LongPress.Add(stSeg, () => ItemInfo.ShowCurrency("Stamina", UI.StaminaIcon, Account.Stamina + " / " + Account.MaxStamina));
            staminaText.verticalOverflow = VerticalWrapMode.Overflow;
            staminaText.lineSpacing = 0.8f;
            staminaText.fontSize = phone ? 27 : 20;
            Divider(strip.transform);
            RectTransform gemSeg;
            gemsText = Segment(strip.transform, UI.GemIcon, UI.Aether, out gemSeg);
            var gBtn = gemSeg.gameObject.AddComponent<Button>();
            gBtn.transition = Selectable.Transition.None;
            gBtn.onClick.AddListener(() => { AudioManager.I.Sfx("click"); if (Game.Save.gems > 99999) Toast("Aether Gems  " + Game.Save.gems.ToString("N0")); if (CurrentId != ScreenId.Shop) Navigate(ScreenId.Shop); });
            LongPress.Add(gemSeg, () => ItemInfo.ShowCurrency("Aether Gems", UI.GemIcon, Game.Save.gems.ToString("N0")));
            Divider(strip.transform);
            RectTransform goldSeg;
            goldText = Segment(strip.transform, UI.GoldIcon, UI.Gold, out goldSeg);
            var gdBtn = goldSeg.gameObject.AddComponent<Button>();
            gdBtn.transition = Selectable.Transition.None;
            gdBtn.onClick.AddListener(() => { AudioManager.I.Sfx("click"); if (Game.Save.gold > 99999) Toast("Cacao Beans  " + Game.Save.gold.ToString("N0")); if (CurrentId != ScreenId.Shop) Navigate(ScreenId.Shop); });
            LongPress.Add(goldSeg, () => ItemInfo.ShowCurrency("Cacao Beans", UI.GoldIcon, Game.Save.gold.ToString("N0")));
        }
    }

    /// <summary>A rail tile's two painted frames (Muse): swapped when its tab is the one you're on.</summary>
    public class RailTabArt : MonoBehaviour
    {
        public Image img;
        public Sprite off, on;
        public void Set(bool picked) { if (img != null) img.sprite = picked && on != null ? on : off; }
    }
}
