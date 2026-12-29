using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Home: key art, a companion hero who greets and reacts to taps, and the main menu.</summary>
    public class HomeScreen : GameScreen
    {
        /// <summary>Owner, 23 Dec: "make home notifications bigger": the red gem dots on the home buttons (were 22, arrow 18).</summary>
        internal const float HomeDot = 26f;   // the flat dot (option B) reads smaller than the old ruby
        RawImage companionArt;
        RectTransform companionRt;
        Text bubbleText, bubbleName;
        Coroutine typing;
        int lastTap = -1, taps, tipIndex;
        float tipAt = -1;
        // owner, 23 Dec: the companion comes alive when tapped (the battle sprites' trick on a flat portrait)
        const float BaseY = 110f;
        float lean, leanTo, leanLeft, excite, lastTapAt = -9f, shake, hopSize = 26f, reactLeft;
        Vector2 tapAt;
        Color baseTint = Color.white;
        CanvasGroup reaction;   // Muse's pleased face (Resources/Reactions/<id>_pleased), cross-faded in on a tap
        CompanionTips.Tip tip;
        Text tipGo;

        public override void Build()
        {
            var db = Game.DB;
            var bg = UI.Cover(root, HomeBackground(), new Color(0.62f, 0.56f, 0.5f, 1f)); // warm light
            var dim = UI.Image(root, Color.white, UI.White, "Shade");
            UI.Fill(dim.rectTransform);
            var g = dim.gameObject.AddComponent<UIGradient>();
            g.top = new Color(0.064f, 0.053f, 0.045f, 0.25f); g.bottom = new Color(0.064f, 0.053f, 0.045f, 0.85f);

            BuildCompanion();
            BuildMenu();
            if (!HomeBanner.HasArt) BuildCorner();   // without Muse's banner art: the old fold-up column on the left
            int day = Unlocks.Has(Feature.Login) ? Login.Check() : 0; // once a day (from stage 1-6): claims the calendar reward and shows it
            DungeonSys.Daily();
            bool recap = CompanionTips.RecapDue() && (TutorialCoach.I == null || !TutorialCoach.I.Pending());
            CompanionTips.MarkSeen();
            if (recap) ShowRecap(day);
            else if (day > 0) ShowLogin(day, true);
        }

        public static Sprite HomeBackground()
        {
            var key = Game.Save.homeBg;
            if (!string.IsNullOrEmpty(key)) foreach (var b in Game.DB.backgrounds) if (b != null && b.key == key && b.sprite != null) return b.sprite;
            return DefaultBackdrop();
        }

        /// <summary>The default home backdrop: the Sun Temple at sunrise (shared with the title screen), else the key art.</summary>
        public static Sprite DefaultBackdrop()
        {
            var temple = Resources.Load<Sprite>("Title/title_temple");
            return temple != null ? temple : Game.DB.keyArt;
        }

        /// <summary>The farm's button in the left column (owner, 23 Dec: just the icon with "Farm" under it), a red gem
        /// when harvests are ready. Null while the farm is locked (it opens at stage 1-5; test mode shows it at once).</summary>
        Button FarmIcon(Transform parent)
        {
            if (!Unlocks.Has(Feature.Farm) && !TestMode.On) return null;
            var b = RoundIcon(parent, "farm", "Farm", () => GameRoot.I.Navigate(ScreenId.Farm), Farm.Art("ui_farm"));
            if (Farm.ReadyCount() > 0) Relic.GemDot(b.transform, HomeDot);
            return b;
        }

        /// <summary>The old wide Chinampa Fields button (bottom left); no longer placed, kept for reference.</summary>
        void FarmButton()
        {
            if (!Unlocks.Has(Feature.Farm) && !TestMode.On) return;
            int ready = Farm.ReadyCount();
            var b = UI.Button(root, ready > 0 ? "Chinampa Fields  ·  " + ready + " ready" : "Chinampa Fields", () => GameRoot.I.Navigate(ScreenId.Farm), ready > 0 ? BtnStyle.Gold : BtnStyle.Dark, 24);
            float h = UI.Phone ? 84 : 72;
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 124), new Vector2(UI.Phone ? 420 : 380, h));   // bottom left, above the companion's nameplate (owner screenshot, 22 Dec: at y 24 it covered his name)
            var t = b.GetComponentInChildren<Text>(true);
            if (t != null) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = t.fontSize; }
            var farmArt = Farm.Art("ui_farm");
            if (farmArt != null) UI.IconLabel(b, farmArt, h - 10);   // the painted raft, like the sun crest on the buttons opposite
        }

        void BuildCorner()
        {
            // a column down the left edge, clear of the companion's speech bubble; the arrow under it folds it away
            var corner = UI.Node("Corner", root);
            float bw = UI.Phone ? 132 : 110, bh = UI.Phone ? 106 : 84;
            UI.Place(corner, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(bw, 10));
            var buttons = new List<RectTransform>();
            bool anyDot = false;
            // the Codex (owner, 23 Dec): the Weaver's Path, Daily Missions and the login calendar as tabs of one window
            var codexIcon = Resources.Load<Sprite>("Rail/icon_codex");   // Muse's painted book, when it comes
            if (codexIcon == null) codexIcon = Game.DB.MenuIcon("codex");
            if (codexIcon == null) codexIcon = Game.DB.MenuIcon("nav_campaign");   // the Path's icon until Muse paints the book
            var cx = RoundIcon(corner, "codex", "Codex", CodexUI.Show, codexIcon);
            if (CodexUI.AnyDot) { Relic.GemDot(cx.transform, HomeDot); anyDot = true; }
            buttons.Add(cx.GetComponent<RectTransform>());
            var mail = RoundIcon(corner, "mail", "Mail", MailUI.Show);
            if (MailSys.Waiting > 0) { Relic.GemDot(mail.transform, HomeDot); anyDot = true; }
            buttons.Add(mail.GetComponent<RectTransform>());
            var farm = FarmIcon(corner);
            if (farm != null) { buttons.Add(farm.GetComponent<RectTransform>()); anyDot |= Farm.ReadyCount() > 0; }
            // Backdrop moved into the Change companion window (owner, 23 Dec)

            // the arrow: folds the column up into the top like a zip, and unzips it again
            var arrow = UI.Button(corner, null, null, BtnStyle.Dark);
            var art = arrow.GetComponent<RectTransform>();
            var chev = UI.Image(arrow.transform, UI.Gold, UI.CtlNext != null ? UI.CtlNext : UI.Triangle, "Chevron");
            chev.preserveAspect = true; chev.raycastTarget = false;
            UI.Place(chev.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            var arrowDot = Relic.GemDot(arrow.transform, HomeDot);
            if (HomeBanner.HasArt)
            {
                // owner, 23 Dec: the column hangs as a red banner that rolls out under a gold rod (Muse's art in Resources/Rail)
                var banner = corner.gameObject.AddComponent<HomeBanner>();
                banner.Setup(buttons, art, chev.rectTransform, arrowDot, anyDot);
                arrow.onClick.AddListener(banner.Toggle);
            }
            else
            {
                var zip = corner.gameObject.AddComponent<CornerZip>();
                zip.Setup(buttons, art, chev.rectTransform, arrowDot, anyDot, bw, bh, 14f);
                arrow.onClick.AddListener(zip.Toggle);
            }
        }

        static Button RoundIcon(Transform parent, string key, string label, Action onClick, Sprite art = null)
        {
            bool phone = UI.Phone;
            var b = UI.Button(parent, null, onClick, BtnStyle.Dark);
            UI.Size(b, phone ? 132 : 110, phone ? 106 : 84);
            float isz = phone ? 64 : 50;
            var sp = art != null ? art : Game.DB.MenuIcon(key);
            if (sp == null && key == "mail") sp = UI.MenuMail;   // the painted envelope
            if (sp == null && key == "mail") Envelope(b.transform, phone ? 1.25f : 1f);
            else
            {
                if (sp == null) sp = UI.Diamond;
                var ic = UI.Image(b.transform, Color.white, sp, "Icon");
                ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(isz, isz));
            }
            var t = UI.Text(b.transform, label, phone ? 30 : 17, UI.Ink, TextAnchor.LowerCenter, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, 2, 2, 2, 4);
            return b;
        }

        /// <summary>A drawn envelope for the Mail button, until a "mail" menu icon is added to the database.</summary>
        static void Envelope(Transform parent, float k)
        {
            // a plain square-cornered paper envelope
            var body = UI.Image(parent, new Color32(246, 236, 216, 255), UI.White, "Envelope");
            UI.Place(body.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12 * k), new Vector2(52 * k, 36 * k));
            var flap = UI.Image(body.transform, UI.GoldDark, UI.Triangle, "Flap");
            flap.rectTransform.anchorMin = flap.rectTransform.anchorMax = new Vector2(0.5f, 1);
            flap.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            // the triangle sprite points right: turn it to point down (length 24, base 52)
            flap.rectTransform.sizeDelta = new Vector2(24 * k, 52 * k);
            flap.rectTransform.anchoredPosition = new Vector2(0, -12 * k);
            flap.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
            var seal = UI.Image(body.transform, UI.Red, UI.Circle, "Seal");
            UI.Place(seal.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -1), new Vector2(12 * k, 12 * k));
        }

        void PickBackground()
        {
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Home backdrop");
            // owner, 23 Dec: the X was out of sight; it sits in the top-right corner (as in Change companion), and the
            // pictures scroll inside the window so Close stays on screen
            var x = UI.Button(m, "X", GameRoot.I.CloseModal, BtnStyle.Dark, 30);
            x.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(100, 100));
            GameRoot.ModalText(m, "Pick the scene behind your home screen.", 24, UI.Mute);
            var list = new List<NamedSprite>();
            list.Add(new NamedSprite { key = "", sprite = DefaultBackdrop() });
            foreach (var b in Game.DB.backgrounds) if (b != null && b.sprite != null) list.Add(b);
            var holder = UI.Node("Backdrops", m);
            UI.Size(holder, -1, 520);
            var scroll = UI.Scroll(holder, 10, 4);
            var grid = Widgets.GridOf(scroll, new Vector2(320, 210), list.Count, 1400);
            foreach (var b in list)
            {
                var key = b.key;
                var card = UI.Image(grid, Color.black, UI.Rounded, "Bg");
                card.gameObject.AddComponent<Mask>();
                var img = UI.Image(card.transform, Color.white, b.sprite, "Art");
                UI.Fill(img.rectTransform);
                var fit = img.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
                bool on = (Game.Save.homeBg ?? "") == key;
                var frame = UI.Image(grid.GetChild(grid.childCount - 1), new Color(0, 0, 0, 0), null, "Frame");
                UI.Fill(frame.rectTransform);
                frame.raycastTarget = false;
                UI.Outline(frame, on ? UI.Gold : UI.Line, on ? 5 : 2);
                var name = UI.Text(card.transform, key == "" ? (DefaultBackdrop() != Game.DB.keyArt ? "Sun Temple" : "Key art") : Pretty(key), 22, UI.Ink, TextAnchor.LowerCenter, false, FontStyle.Bold);
                UI.Shadow(name, 2);
                name.raycastTarget = false;
                UI.Fill(name.rectTransform, 6, 6, 6, 8);
                UI.Click(card, () => { Game.Save.homeBg = key; Game.Commit(); AudioManager.I.Sfx("click"); GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); });
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        static string Pretty(string key)
        {
            var k = key.StartsWith("bg_") ? key.Substring(3) : key;
            return k.Length > 0 ? char.ToUpper(k[0]) + k.Substring(1) : k;
        }

        /// <summary>The 7-day login calendar. Each day gives Fang Crystals for the Fangforge weapon banner.</summary>
        public static void ShowLogin(int day, bool fresh)
        {
            var db = Game.DB;
            var m = GameRoot.I.Modal(1500);
            var t = GameRoot.ModalTitle(m, fresh ? "Daily login · Day " + day : "Login calendar");
            LoginBody(m, day, fresh);
            var br = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(br, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 62);
            if (fresh) AudioManager.I.Sfx("coin");
        }

        /// <summary>The login calendar's days and counts, into any window (its own, or the Codex's Login tab).</summary>
        public static void LoginBody(RectTransform m, int day, bool fresh)
        {
            var db = Game.DB;
            GameRoot.ModalText(m, fresh ? "Today's reward is in your inventory: " + db.dailyGems + " Aether Gems (your daily supply) and Fang Crystals for the Fangforge weapon banner." : "Log in each day for " + db.dailyGems + " Aether Gems and Fang Crystals. The calendar loops after day 7.", 24, UI.Mute);
            var row = UI.Node("Days", m); UI.Size(row, -1, 290);
            UI.HLayout(row, 12);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            for (int i = 1; i <= 7; i++)
            {
                bool claimed = i <= day && Game.Save.loginDate == Game.Today || i < day;
                bool today = i == day && Game.Save.loginDate == Game.Today;
                var card = UI.Image(row, today ? new Color32(70, 46, 20, 255) : new Color32(39, 32, 27, 255), UI.Rounded, "Day" + i);
                UI.Size(card, 180, 280);
                UI.Outline(card, today ? UI.Gold : i == 7 ? UI.RarityColor(5) : UI.Line, today ? 4 : 2);
                var dt = UI.Text(card.transform, "Day " + i, 28, today ? UI.Gold : UI.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
                UI.Fill(dt.rectTransform, 4, 14, 4, 220);
                // the day's two rewards side by side: gems and Fang Crystals
                int f = db.loginFangs != null && db.loginFangs.Length >= i ? db.loginFangs[i - 1] : 2;
                int g = db.dailyGems + (i == 7 ? db.loginDay7Gems : 0);
                var gemSprite = UI.GemIcon != null ? UI.GemIcon : AccountScreen.IconFor(ShopItemKind.Gems);
                var gi = UI.Image(card.transform, gemSprite != null ? Color.white : (Color)new Color32(122, 216, 255, 255), gemSprite != null ? gemSprite : UI.Diamond, "Gems"); gi.preserveAspect = true;
                UI.Place(gi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-42, 10), new Vector2(76, 76));
                var fi = UI.Image(card.transform, Color.white, db.fangIcon != null ? db.fangIcon : UI.Diamond, "Fangs"); fi.preserveAspect = true;
                UI.Place(fi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(42, 10), new Vector2(76, 76));
                var gt = UI.Text(card.transform, g.ToString("N0"), 26, new Color32(160, 228, 255, 255), TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(gt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-42, 52), new Vector2(88, 38));
                var ft = UI.Text(card.transform, "×" + f, 28, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(ft.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(42, 52), new Vector2(88, 38));
                if (claimed)
                {
                    var ck = UI.Image(card.transform, new Color(0, 0, 0, 0.55f), UI.Rounded, "Claimed");
                    UI.Fill(ck.rectTransform);
                    if (UI.CtlCheck != null)
                    {
                        var ci = UI.Image(ck.transform, Color.white, UI.CtlCheck, "Check"); ci.preserveAspect = true;
                        UI.Place(ci.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80));
                    }
                    else
                    {
                        var ct = UI.Text(ck.transform, "✓", 70, UI.Green, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                        UI.Fill(ct.rectTransform);
                    }
                }
            }
            GameRoot.ModalText(m, "Aether Gems: <b>" + Game.Save.gems.ToString("N0") + "</b>     Fang Crystals: <b>" + Game.Save.fangCrystals + "</b>", 26);
        }

        void BuildCompanion()
        {
            reaction = null;   // a companion without a face must not keep the last one's
            var c = Game.Companion();
            if (c == null) return;
            var h = Game.Owned(c.id);
            var area = UI.Node("Companion", root);
            // everything left of the banner card (620 wide + margins), clear of the icon column on the left
            area.anchorMin = new Vector2(0, 0); area.anchorMax = new Vector2(1, 1);
            area.offsetMin = new Vector2(HomeBanner.HasArt ? 30 : 150, 0);   // the icon column on the left is only there without the banner art
            area.offsetMax = new Vector2(-690, 0);

            var glow = UI.Image(area, ElementInfo.Color(c.element) * new Color(1, 1, 1, 0.45f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(900, 900));

            // owner, 23 Dec: "the background shouldn't shake when he's poked": the portraits have painted backgrounds, so
            // the home screen shows a cut-out of the figure (Resources/HomeCutouts/<portrait name>, made from the
            // portrait with its background removed and the waist faded) and only he moves; the old faded portrait otherwise
            var portrait = c.GetPortrait(h.costume);
            var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
            companionArt = cut != null ? CutoutArt(area, cut, c.GetTint(h.costume)) : UI.FadedArt(area, portrait, c.GetTint(h.costume));
            companionRt = companionArt.rectTransform;
            baseTint = companionArt.color;
            UI.Place(companionRt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(760, 760));   // owner screenshot: 40 lower, clear of the bubble; 40 back up (owner, 23 Dec: "move up the companion a little")
            UI.Click(companionArt, Tap, false);
            // the pleased face, laid exactly over the portrait (same framing), hidden until a tap
            if (h.costume == 0)
            {
                // named after the portrait (a shift form's portrait name can differ from its id), else the hero's id
                var face = portrait != null ? Resources.Load<Sprite>("Reactions/" + portrait.name + "_pleased") : null;
                if (face == null) face = Resources.Load<Sprite>("Reactions/" + c.id + "_pleased");
                // owner, 23 Dec ("no reaction face from Breno"): on the PC the faces had imported as plain textures, so the
                // Sprite load found nothing. The cut-out view only needs the texture, so take it either way.
                Texture2D faceTex = face == null && cut != null ? Resources.Load<Texture2D>("Reactions/" + portrait.name + "_pleased") : null;
                if (faceTex == null && face == null && cut != null) faceTex = Resources.Load<Texture2D>("Reactions/" + c.id + "_pleased");
                if (face != null || faceTex != null)
                {
                    RawImage rx;
                    if (face == null) { rx = UI.Node("Art", companionRt).gameObject.AddComponent<RawImage>(); rx.texture = faceTex; rx.color = c.GetTint(h.costume); rx.raycastTarget = false; }
                    else rx = cut != null ? CutoutArt(companionRt, face, c.GetTint(h.costume)) : UI.FadedArt(companionRt, face, c.GetTint(h.costume));
                    UI.Fill(rx.rectTransform);
                    reaction = rx.gameObject.AddComponent<CanvasGroup>();
                    reaction.alpha = 0f; reaction.blocksRaycasts = false; reaction.interactable = false;
                }
            }

            var cream = new Color32(255, 248, 234, 220);   // a little see-through, so the backdrop shows faintly
            var bubble = UI.Image(area, cream, UI.ParchmentTablet, "Bubble");
            UI.Place(bubble.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(760, 136));   // owner, 23 Dec: 38 lower, the name tag and the rim clear the top of the screen
            // no drop shadow: it would show through the see-through parchment as a grey cast
            UI.Tail(bubble, cream, false);
            UI.Trim(bubble, UI.Sandstone, true);   // a thin edge (Kyle, 28 Dec: less gold)
            UI.BubblePaper(bubble, 136);
            bubbleName = UI.NameTag(bubble, c.displayName);   // owner, 23 Dec: a name tag on the edge, long enough for the whole name
            bubbleText = UI.Text(bubble.transform, "", 30, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft, true, FontStyle.Italic);
            UI.Fill(bubbleText.rectTransform, 26, 30, 26, 12);
            bubbleText.resizeTextForBestFit = true; bubbleText.resizeTextMinSize = 20; bubbleText.resizeTextMaxSize = 30;
            // a tip can take you where it points: tap the bubble
            // owner, 23 Dec: no "Tap to go" label (tapping a tip still goes where it points)
            tipGo = UI.Text(bubble.transform, "", 19, new Color32(138, 90, 32, 255), TextAnchor.UpperRight, false, FontStyle.Bold);
            tipGo.gameObject.SetActive(false);
            // owner, 23 Dec: the bubble fades away when he's been quiet a while, and back when he speaks
            bubbleGroup = bubble.gameObject.AddComponent<CanvasGroup>();
            bubbleGroup.alpha = 0f; bubbleHideAt = 0f;
            UI.Click(bubble, () => { if (tip != null && tip.go != null) { AudioManager.I.Sfx("click"); tip.go(); } }, false);

            var plate = UI.Panel(area);
            UI.Place(plate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(960, PlateH));   // with the suns it ends just short of the cards
            UI.SkinFrame(plate, "nameplate", PlateH, 0.4f);   // Muse's carved name bar (Kyle, 28 Dec: he likes it better than a plain one)
            UI.HLayout(plate, 16, 8, TextAnchor.MiddleCenter);
            var ei = UI.ElementIcon(plate.transform, c.element, 40);
            // owner, 23 Dec: a long title ("Bartholomew of the Briar") ran into the hearts: long names show the first name only
            var nm = UI.Text(plate.transform, c.displayName.Length > 16 ? c.ShortName : c.displayName, 30, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            nm.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Size(nm, 270, 50).minWidth = 200;
            int hcap = Game.BondCap(h.id);   // 5 in Act 1 and for a child, 10 in Act 2
            if (hcap > 5)
            {
                // owner, 23 Dec: ten hearts stacked as two rows of five
                int bond = Mathf.Min(h.bond, hcap);
                var two = UI.Node("Hearts2", plate.transform);
                var vl = UI.VLayout(two, 3, 0, TextAnchor.MiddleCenter);
                // the rows take their sizes from their LayoutElements (UI.Hearts sets them); without control they stay 0 x 0
                vl.childControlWidth = vl.childControlHeight = true; vl.childForceExpandWidth = vl.childForceExpandHeight = false;
                SkinHearts(UI.Hearts(two, Mathf.Min(bond, 5), 5, 22), Mathf.Min(bond, 5));
                SkinHearts(UI.Hearts(two, Mathf.Max(0, bond - 5), hcap - 5, 22), Mathf.Max(0, bond - 5));
                UI.Size(two, 5 * 25, 22 * 2 + 3);
            }
            else SkinHearts(UI.Hearts(plate.transform, Mathf.Min(h.bond, hcap), hcap, 24), Mathf.Min(h.bond, hcap));
            int unread = Game.Unread(c);
            var st = UI.Button(plate.transform, unread > 0 ? "Stories (" + unread + ")" : "Stories", () => { HeroDetailScreen.StartTab = 3; GameRoot.I.Navigate(ScreenId.HeroDetail, c); }, BtnStyle.Dark, 30);
            UI.Size(st, 222, MinTap);
            SkinPlateButton(st);
            var ch = UI.Button(plate.transform, "Change", PickCompanion, BtnStyle.Dark, 30);
            UI.Size(ch, 176, MinTap);
            SkinPlateButton(ch);
            // sun medallions capping both ends of the nameplate
            foreach (var side in new[] { 0f, 1f })
            {
                var sn = Relic.Sun(plate.transform, 64);
                sn.anchorMin = sn.anchorMax = new Vector2(side, 0.5f);
                sn.anchoredPosition = new Vector2(side < 0.5f ? -30 : 30, 0); // outside the plate, clear of the buttons
                sn.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            Say(c, db().Greeting(c, DateTime.Now.Hour));
            tipAt = Time.unscaledTime + 7f; // after the greeting, a suggestion (7 s: owner, 20 Dec, two seconds longer)
        }

        /// <summary>The companion suggests something useful (tips rotate each time).</summary>
        bool ShowTip()
        {
            var c = Game.Companion();
            var all = CompanionTips.All();
            if (c == null || all.Count == 0) return false;
            tip = all[tipIndex % all.Count];
            tipIndex++;
            AudioManager.I.Sfx("tip");
            Say(c, tip.text);
            return true;
        }

        /// <summary>"Previously, in the Sunweaver's tale": the story so far, after a few days away. The login reward follows.</summary>
        static void ShowRecap(int loginDay)
        {
            var m = GameRoot.I.Modal(1300);
            GameRoot.ModalTitle(m, "Previously, in the Sunweaver's tale");
            GameRoot.ModalText(m, CompanionTips.RecapTitle(), 26, UI.Gold);
            GameRoot.ModalText(m, CompanionTips.RecapText(), 28);
            var waiting = CompanionTips.All();
            if (waiting.Count > 0)
            {
                var lines = new List<string>();
                for (int i = 0; i < waiting.Count && i < 4; i++) lines.Add("•  " + waiting[i].text);
                GameRoot.ModalText(m, "<b>Waiting for you</b>\n" + string.Join("\n", lines.ToArray()), 23, UI.Mute);
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Continue", () => { GameRoot.I.CloseModal(); if (loginDay > 0) ShowLogin(loginDay, true); }, BtnStyle.Gold), 240, 64);
        }

        static GameDatabase db() { return Game.DB; }

        // ---- the right side of Home (Kyle, 28 Dec): Continue first, the events box under it, then the four banners.
        // Everything you tap here is at least MinTap tall, about 7 mm on a phone (Tools/sim test: they fit 1080).
        public const float MinTap = 112f, ColW = 620f, PlayTop = 140f, PlayH = 480f, PlayBtnH = 124f, ColGap = 16f, EventH = 196f, PlateH = 128f;
        /// <summary>How far down the events box reaches (the banners hang from there).</summary>
        public const float ColFoot = PlayTop + PlayH + ColGap + EventH;

        /// <summary>The thin drawn trim in place of the carved one: the big gold frame is for the Continue card alone.</summary>
        static void Thin(Component host, Color c)
        {
            var img = host.GetComponent<Image>();
            if (img == null) return;
            var old = img.transform.Find(UI.TrimName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            UI.Trim(img, c, true);
        }

        void BuildMenu()
        {
            // the whole column hangs in one box from the Continue card's top edge, so the sun can roll it all up
            column = UI.Node("Column", root);
            UI.Place(column, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -PlayTop), new Vector2(ColW + 80f, ColFoot - PlayTop + 230f));
            bool waiting = false;
            var events = Unlocks.Has(Feature.Events) || TestMode.On ? EventsScreen.Listed() : new List<EventData>();
            bool box = events.Count > 0;
            // without the events box the banners' sun sits on the Story card itself: a deeper foot keeps it off Continue
            float foot = box ? 0f : 44f;
            var low = PlayCard(foot);
            float playFoot = PlayH + foot;
            if (box) low = EventBox(events);
            CardBanners menu = HomeBanner.HasArt ? CardMenu(low, out waiting) : null;

            // the sun on the top edge: rolls everything up, the banners, then the events, then the story, and down again (Kyle, 28 Dec)
            var sun = Relic.Sun(root, SunSize, 6f);
            sun.anchorMin = sun.anchorMax = new Vector2(1, 1); sun.anchoredPosition = new Vector2(-40f - ColW * 0.5f, -PlayTop);
            var hit = UI.Image(sun, new Color(0, 0, 0, 0.004f), UI.Circle, "Tap");
            UI.Fill(hit.rectTransform, -10, -10, -10, -10);
            hit.raycastTarget = true;   // UI.Image makes images that ignore taps
            var sb = sun.gameObject.AddComponent<Button>();
            sb.targetGraphic = hit; sb.transition = Selectable.Transition.None;
            var dot = Relic.GemDot(sun, HomeDot);
            var roll = column.gameObject.AddComponent<ColumnRoll>();
            roll.Setup(root, column, sun, dot, waiting, menu, playFoot, box ? ColFoot - PlayTop : playFoot);
            sb.onClick.AddListener(roll.Toggle);
        }
        RectTransform column;
        /// <summary>The sun's size; its tap area reaches 10 past it all round.</summary>
        public const float SunSize = 92f;

        RectTransform ColumnCard(float top, float height, bool carved, string name)
        {
            var card = UI.Panel(column, null, carved, name);
            UI.Place(card.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, PlayTop - top), new Vector2(ColW, height));
            if (!carved) Thin(card, UI.Sandstone);
            return card.rectTransform;
        }

        /// <summary>The next stage with its picture and one big Continue button; both open the Story map. When every stage is
        /// won (or none is open) it is simply the way to the Story.</summary>
        RectTransform PlayCard(float foot)
        {
            const float pad = 28f, w = ColW - pad * 2f, artH = PlayH - pad * 2f - PlayBtnH - 12f;
            int at = CampaignScreen.NextIndex();
            var stage = at >= 0 ? Game.DB.stages[at] : null;
            Action go = () => GameRoot.I.Navigate(ScreenId.Campaign);
            var card = ColumnCard(PlayTop, PlayH + foot, true, "PlayCard");
            var pic = stage == null ? null : stage.background != null ? stage.background : stage.introScene != null ? stage.introScene.background : null;
            var art = Widgets.PortraitBox(card, pic != null ? pic : DefaultBackdrop(), Color.white, "Art");
            UI.Place(art.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -pad), new Vector2(w, artH));
            UI.Click(art, go);
            // the picture darkens toward its foot, where the words stand
            var shade = UI.Image(art.transform, Color.white, UI.White, "Shade");
            UI.Fill(shade.rectTransform); shade.raycastTarget = false;
            var g = shade.gameObject.AddComponent<UIGradient>();
            g.top = new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0f); g.bottom = new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.96f);
            var tag = UI.Text(art.transform, stage != null ? "STORY  ·  STAGE " + stage.id : "STORY", 28, UI.GoldBright, TextAnchor.LowerLeft, false, FontStyle.Bold);
            UI.Shadow(tag, 3);
            UI.Place(tag.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 68), new Vector2(w - 40, 36));
            var name = UI.Text(art.transform, stage != null ? stage.displayName : "Threads of Dawn", 36, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Shadow(name, 3);
            UI.Place(name.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 12), new Vector2(w - 40, 54));
            OneLine(name, 20);
            var b = UI.Button(card, stage != null ? "Continue" : "Story", go, BtnStyle.Gold, 46);
            Thin(b, UI.GoldBright);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, pad + foot), new Vector2(w, PlayBtnH));
            return card;
        }

        /// <summary>The events, one at a time (Kyle, 28 Dec, in place of the summon card): swipe left or right, or wait and they
        /// turn by themselves; a tap goes to the event, or says when a shut one opens.</summary>
        RectTransform EventBox(List<EventData> events)
        {
            const float pad = 12f;
            var card = ColumnCard(PlayTop + PlayH + ColGap, EventH, false, "EventBox");
            var view = UI.Node("View", card);
            UI.Place(view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ColW - pad * 2f, EventH - pad * 2f));
            var pages = new List<RectTransform>();
            foreach (var e in events) pages.Add(EventPage(view, e));
            // dots at the lower left, clear of the sun in the middle of the edge
            var dots = new List<Image>();
            for (int i = 0; i < events.Count && events.Count > 1; i++)
            {
                var d = UI.Image(view, UI.ParchmentDim, UI.Circle, "Dot"); d.raycastTarget = false;
                UI.Place(d.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(28 + i * 26, 24), new Vector2(14, 14));
                dots.Add(d);
            }
            // one clear sheet over it all takes the taps and the swipes
            var pad2 = UI.Image(view, new Color(0, 0, 0, 0.004f), UI.White, "Touch");
            UI.Fill(pad2.rectTransform); pad2.raycastTarget = true;
            pad2.gameObject.AddComponent<EventReel>().Setup(view, pages, dots, i =>
            {
                var e = events[i];
                if (!EventSys.Open(e)) { GameRoot.I.Toast(EventSys.Opens(e)); return; }
                EventScreen.StartTab = 0;
                GameRoot.I.Navigate(ScreenId.Event, e);
            });
            return card;
        }

        static RectTransform EventPage(RectTransform view, EventData e)
        {
            bool open = EventSys.Open(e);
            var page = UI.Node("Event_" + e.id, view);
            UI.Fill(page);
            var art = Widgets.PortraitBox(page, e.background != null ? e.background : DefaultBackdrop(), open ? Color.white : new Color(0.55f, 0.52f, 0.5f, 1f), "Art");
            UI.Fill(art.rectTransform);
            if (e.featuredHero != null)
            {
                var who = UI.FadedArt(art.transform, e.featuredHero.portrait, open ? Color.white : new Color(0.6f, 0.58f, 0.56f, 1f));
                UI.Place(who.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(4, 6), new Vector2(250, 250));   // his face; the box cuts the rest
            }
            // dark behind the words, thinning toward the picture
            var shade = UI.Image(art.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.92f), UI.Soft, "Shade"); shade.raycastTarget = false;
            UI.Place(shade.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(120, 10), new Vector2(1000, 560));
            string when = !open ? EventSys.Opens(e) : e.DaysLeft > 0 ? "Open now  ·  " + e.DaysLeft + (e.DaysLeft == 1 ? " day left" : " days left") : "Open now";
            var tag = UI.Text(art.transform, when, 28, open ? UI.GoldBright : UI.ParchmentDim, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Shadow(tag, 3);
            UI.Place(tag.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -14), new Vector2(390, 36));
            var name = UI.Text(art.transform, e.displayName, 36, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Shadow(name, 3);
            UI.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -52), new Vector2(400, 52));
            OneLine(name, 20);
            return page;
        }

        /// <summary>Keeps a name on one line: it shrinks to fit its box, no smaller than least.</summary>
        static void OneLine(Text t, int least)
        {
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = t.fontSize;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>The home menu as short red banners hanging in a row from the card above (Codex, Mail, Events, Farm), one
        /// charm each, rolled up and down together by the sun on the card's edge. waiting: one of them has something new.</summary>
        CardBanners CardMenu(RectTransform card, out bool waiting)
        {
            var host = UI.Node("CardBanners", card);
            host.anchorMin = host.anchorMax = new Vector2(0.5f, 0); host.pivot = new Vector2(0.5f, 1);
            host.anchoredPosition = new Vector2(0, 2); host.sizeDelta = new Vector2(card.sizeDelta.x, 10);
            var items = new List<RectTransform>();

            var codexIcon = Resources.Load<Sprite>("Rail/icon_codex");   // a drawn book, until Muse paints one
            if (codexIcon == null) codexIcon = Game.DB.MenuIcon("codex");
            if (codexIcon == null) codexIcon = Game.DB.MenuIcon("nav_campaign");
            var cx = RoundIcon(host, "codex", "Codex", CodexUI.Show, codexIcon);
            if (CodexUI.AnyDot) Relic.GemDot(cx.transform, HomeDot);
            items.Add(cx.GetComponent<RectTransform>());

            var mail = RoundIcon(host, "mail", "Mail", MailUI.Show);
            if (MailSys.Waiting > 0) Relic.GemDot(mail.transform, HomeDot);
            items.Add(mail.GetComponent<RectTransform>());

            var ev = RoundIcon(host, "nav_events", "Events", () => GameRoot.I.Navigate(ScreenId.Events));
            Unlocks.Badge(ev, Feature.Events, 30);
            items.Add(ev.GetComponent<RectTransform>());

            var farm = FarmIcon(host);
            if (farm != null) items.Add(farm.GetComponent<RectTransform>());

            waiting = CodexUI.AnyDot || MailSys.Waiting > 0 || (farm != null && Farm.ReadyCount() > 0);
            var knob = UI.Button(host, null, null, BtnStyle.Dark);
            var dot = Relic.GemDot(knob.transform, HomeDot);
            var bn = host.gameObject.AddComponent<CardBanners>();
            bn.Setup(root, items, knob.GetComponent<RectTransform>(), dot, waiting);
            knob.onClick.AddListener(bn.Toggle);
            return bn;
        }

        /// <summary>Choose the home companion. Owner, 21 Dec: with every hero recruited the window outgrew the screen
        /// (title and Close out of reach). Now a fixed window: title and a close X on top, element filter, the heroes
        /// scrolling 8 to a row (the current one first, then 5-stars to 3-stars, A to Z), each with its bond level.</summary>
        void PickCompanion()
        {
            var m = GameRoot.I.Modal(1560);
            GameRoot.ModalTitle(m, "Home companion");
            var x = UI.Button(m, "X", GameRoot.I.CloseModal, BtnStyle.Dark, 30);
            x.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(100, 100));
            GameRoot.ModalText(m, "Who greets you on the home screen. Tapping them raises bond a little, up to " + Game.DB.talksPerDay + " times a day.", 22, UI.Mute);

            var current = Game.Companion();
            List<CharacterData> owned = null;
            // Show shift (owner, 23 Dec; from Act 2 on, the same switch as on the Heroes list): every form you own gets
            // its own card, so a hero's other self can greet you; off, one card per hero (his current form)
            System.Action gather = () =>
            {
                if (HeroFilter.ShowShift)
                {
                    owned = new List<CharacterData>();
                    foreach (var oh in Game.Save.heroes) { var oc = Game.DB.Character(oh.id); if (oc != null && !owned.Contains(oc)) owned.Add(oc); }
                }
                else owned = Game.OwnedCharacters();
                if (current != null && !owned.Contains(current)) owned.Add(current);
                owned.Sort((p, q) =>
                {
                    if (p == current) return -1;
                    if (q == current) return 1;
                    if (p.rarity != q.rarity) return q.rarity.CompareTo(p.rarity);
                    return string.Compare(p.displayName, q.displayName, System.StringComparison.OrdinalIgnoreCase);
                });
            };
            gather();

            // the element filter: All, then one button per element
            var filters = Widgets.Row(m, 100, 12);
            var holder = UI.Node("Heroes", m);
            UI.Size(holder, -1, 460);
            var content = UI.Scroll(holder, 10, 4);
            int filter = -1;   // -1 = all
            var buttons = new List<Button>();
            System.Action fill = null;
            fill = () =>
            {
                UI.Clear(content);
                var list = owned.FindAll(c => filter < 0 || (int)c.element == filter);
                var grid = Widgets.GridOf(content, new Vector2(170, 232), list.Count, 1460);
                foreach (var c in list)
                {
                    var ch = c;
                    var card = Widgets.HeroCard(grid, c, () =>
                    {
                        Game.Save.companion = ch.id;
                        Game.Commit();
                        AudioManager.I.Sfx("heart");
                        GameRoot.I.CloseModal();
                        GameRoot.I.RefreshScreen();
                    }, false, c == current);
                    var cardRt = grid.GetChild(grid.childCount - 1);
                    var h = Game.Owned(c.id);
                    // the bond level, a small pill above the nameplate
                    var pill = UI.Image(cardRt, new Color(0.08f, 0.05f, 0.06f, 0.86f), UI.Pill, "Bond");
                    pill.raycastTarget = false;
                    pill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                    UI.Place(pill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 66), new Vector2(104, 30));
                    var bt = UI.Text(pill.transform, "Bond " + (h != null ? h.bond : 0), 18, new Color32(255, 150, 180, 255), TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Fill(bt.rectTransform); bt.raycastTarget = false;
                    if (c == current)
                    {
                        var tag = UI.Image(cardRt, UI.Gold, UI.Pill, "Current");
                        tag.raycastTarget = false;
                        tag.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                        UI.Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(110, 30));
                        var tt = UI.Text(tag.transform, "Current", 18, new Color32(40, 26, 12, 255), TextAnchor.MiddleCenter, false, FontStyle.Bold);
                        UI.Fill(tt.rectTransform); tt.raycastTarget = false;
                    }
                }
                if (list.Count == 0) { var none = UI.Text(content, "No heroes of that element yet.", 24, UI.Mute, TextAnchor.MiddleCenter); UI.Size(none, -1, 120); }
                for (int i = 0; i < buttons.Count; i++)
                {
                    var img = buttons[i].GetComponent<Image>();
                    if (img != null) img.color = (i - 1) == filter ? (Color)new Color32(255, 214, 120, 255) : Color.white;
                }
            };
            for (int i = -1; i < 5; i++)
            {
                int k = i;
                string label = k < 0 ? "All" : ElementInfo.Name((Element)k);
                var b = UI.Button(filters, label, () => { filter = k; AudioManager.I.Sfx("blip"); fill(); }, BtnStyle.Dark, 22);
                UI.Size(b, k < 0 ? 120 : 196, 100);
                if (k >= 0)
                {
                    var ic = UI.ElementIcon(b.transform, (Element)k, 30);
                    ic.raycastTarget = false;
                    ic.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                    UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(30, 30));
                }
                buttons.Add(b);
            }
            if (Game.Act2Started)   // hidden in Act 1
            {
                Button shiftChip = null;
                shiftChip = UI.IconChip(filters, null, Color.white, "Show shift", HeroFilter.ShowShift, () =>
                {
                    HeroFilter.ShowShift = !HeroFilter.ShowShift;
                    AudioManager.I.Sfx("blip");
                    UI.SetStyle(shiftChip, HeroFilter.ShowShift ? BtnStyle.ChipOn : BtnStyle.Chip);
                    gather();
                    fill();
                }, 190);
                UI.Size(shiftChip, 190, 100);
            }
            fill();
            var row = GameRoot.ButtonRow(m);
            // the home backdrop is picked from here now (owner, 23 Dec)
            UI.Size(UI.Button(row, "Backdrop", () => { GameRoot.I.CloseModal(); PickBackground(); }, BtnStyle.Dark), 220, 60);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        void Tap()
        {
            var c = Game.Companion();
            if (c == null) return;
            var lines = c.tapLines;
            taps++;
            if (taps % 2 == 0 && ShowTip()) { }
            else if (lines.Count > 0)
            {
                int k;
                do { k = UnityEngine.Random.Range(0, lines.Count); } while (lines.Count > 1 && k == lastTap);
                lastTap = k;
                tip = null; tipGo.gameObject.SetActive(false);
                Say(c, lines[k]);
            }
            // where the finger landed, in the portrait's own space (pivot at its feet)
            Vector2 sp = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(companionRt, sp, null, out local);
            var size = companionRt.rect.size;
            float nx = Mathf.Clamp(local.x / (size.x * 0.5f), -1f, 1f);
            bool head = local.y > size.y * 0.62f;
            bool low = local.y < size.y * 0.2f;   // owner, 23 Dec: a tap low down gives a little shuffle
            float now = Time.unscaledTime;
            excite = now - lastTapAt < 1.2f ? Mathf.Min(1f, excite + 0.34f) : 0f;   // quick taps build up
            lastTapAt = now;
            var s = Game.Save;
            if (s.talkDate != Game.Today) { s.talkDate = Game.Today; s.talkCount = 0; }
            bool counts = s.talkCount < Game.DB.talksPerDay;
            // owner, 23 Dec ("no reaction faces, no lean"): the daily limit (talksPerDay) only caps bond and hearts; the bounce,
            // the lean toward the finger and the pleased face happen on every tap
            {
                // head: a happy hop; body: a lean toward the finger and a small hop
                // owner, 23 Dec: he turns toward the poke. Head: a straight happy bounce, a slight tilt. Body: lean ~8 degrees
                // toward the finger and the bounce drifts ~25 px that way. Low down: a quick sideways shuffle, no tall bounce.
                float side = Mathf.Abs(nx) < 0.15f ? 0f : Mathf.Sign(nx) * Mathf.Lerp(0.5f, 1f, Mathf.Abs(nx));
                Bounce(low ? 12f : (head ? 55f : 30f) * (1f + 0.5f * excite));
                driftPx = (head ? 6f : 25f) * side;
                leanTo = -side * (head ? 2f : low ? 3f : 8f);
                leanLeft = HopAir + HopLand + 0.5f;   // through the bounce, then held half a second
                reactLeft = 1.6f;
            }

            AudioManager.I.Sfx("heart");
            tapAt = companionRt.anchoredPosition + new Vector2(local.x, local.y);
            for (int i = 0; i < (counts ? 3 : 1); i++) SpawnHeart(i);
            if (counts)
            {
                s.talkCount++;
                if (Game.AddBond(c.id, Game.DB.talkBond)) GameRoot.I.Toast(c.displayName + ": bond rose to " + Game.Owned(c.id).bond);
                Game.Commit();
            }
        }

        /// <summary>The name bar's buttons in Muse's carved plaque (pressed: the darker one), when the art is there.</summary>
        static void SkinPlateButton(Button b)
        {
            if (!UI.SkinFrame(b.GetComponent<Image>(), "nameplate_button", MinTap, 0.3f)) return;
            var down = Resources.Load<Sprite>("Rail/nameplate_button_down");
            if (down != null) { b.transition = Selectable.Transition.SpriteSwap; var ss = b.spriteState; ss.pressedSprite = down; b.spriteState = ss; }
        }

        /// <summary>Muse's gold-rimmed hearts on a row of bond hearts (the first filled ones on, the rest off), when the art is there.</summary>
        static void SkinHearts(RectTransform row, int filled)
        {
            var on = Resources.Load<Sprite>("Rail/heart_on"); var off = Resources.Load<Sprite>("Rail/heart_off");
            if (on == null || off == null || row == null) return;
            int i = 0;
            foreach (Transform ch in row)
            {
                var img = ch.GetComponent<Image>(); if (img == null) continue;
                img.sprite = i < filled ? on : off; img.color = Color.white; img.preserveAspect = true; i++;
            }
        }

        /// <summary>A cut-out sprite as a RawImage (the companion field's type), its own part of the texture.</summary>
        internal static RawImage CutoutArt(Transform parent, Sprite s, Color tint)
        {
            var rt = UI.Node("Art", parent);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = s.texture; raw.color = tint; raw.raycastTarget = false;
            // owner, 23 Dec ("a size issue between the two"): textureRect can be the sprite's trimmed rect (Kesh's cut-out came
            // out 29% too wide next to his pleased face). rect is the whole picture, so every cut-out keeps its true shape.
            var tr = s.packed ? s.textureRect : s.rect;
            raw.uvRect = new Rect(tr.x / s.texture.width, tr.y / s.texture.height, tr.width / s.texture.width, tr.height / s.texture.height);
            return raw;
        }

        void SpawnHeart(int i)
        {
            // owner, 25 Dec: a hero under 18 gets one twinkling gold sparkle per tap, not hearts
            var who = Game.Companion();
            string wid = who != null ? who.id : null;
            bool sp = UI.TapSparkle(wid);
            if (sp && i > 0) return;
            float spin = UnityEngine.Random.Range(-70f, 70f);
            var hrt = UI.Image(companionRt.parent, UI.TapFxColor(wid, 1f), UI.TapFx(wid), sp ? "Sparkle" : "Heart"); hrt.preserveAspect = true;
            var start = tapAt + new Vector2(UnityEngine.Random.Range(-50f, 50f), UnityEngine.Random.Range(-20f, 30f));   // from where you tapped
            hrt.rectTransform.anchorMin = hrt.rectTransform.anchorMax = companionRt.anchorMin;
            hrt.rectTransform.sizeDelta = UI.PopHeart != null ? new Vector2(54, 54) : new Vector2(44, 44);
            hrt.rectTransform.anchoredPosition = start;
            float delay = i * 0.12f;
            UI.Tween(1.1f + delay, t =>
            {
                if (hrt == null) return;
                float k = Mathf.Clamp01((t * (1.1f + delay) - delay) / 1.1f);
                hrt.rectTransform.anchoredPosition = start + new Vector2(0, 160 * k);
                hrt.color = UI.TapFxColor(wid, k <= 0 ? 0 : 1 - k);
                float tw = sp ? 0.8f + 0.3f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) : 1f;   // the sparkle twinkles as it rises
                hrt.transform.localScale = Vector3.one * (1 + 0.4f * k) * tw;
                if (sp) hrt.transform.localRotation = Quaternion.Euler(0, 0, spin * k);
            }, () => { if (hrt != null) UnityEngine.Object.Destroy(hrt.gameObject); });
        }

        CanvasGroup bubbleGroup;
        float bubbleHideAt;

        void Say(CharacterData c, string line)
        {
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            // typing time, then a reading pause sized to the line (about 5 s short, 9 s long)
            int n = line != null ? line.Length : 0;
            bubbleHideAt = Time.unscaledTime + n * 0.022f + Mathf.Clamp(3.5f + n * 0.05f, 5f, 9f);
            bubbleName.text = c.displayName;
            typing = GameRoot.I.StartCoroutine(Type(c, line));
        }

        IEnumerator Type(CharacterData c, string line)
        {
            bubbleText.text = "";
            bool babble = Voice.Speak(c, line);   // his recording, or the text blips
            for (int i = 1; i <= line.Length; i++)
            {
                if (bubbleText == null) yield break;
                bubbleText.text = line.Substring(0, i);
                if (Voice.SpeechSounds && !babble && i % 3 == 0) AudioManager.I.Sfx("blip", c.voicePitch);
                yield return new WaitForSecondsRealtime(0.022f);
            }
        }

        // owner, 23 Dec: a springy chibi bounce, one per tap. No crouch before it (on a 760 px picture a crouch dip read as
        // a bounce of its own): he springs up stretched a little, rounds out at the top, comes down and lands with one small
        // squash that eases back without rebounding. Heights: head 55, body 30, low taps 12 (quick taps make them bigger).
        const float HopAir = 0.38f, HopLand = 0.14f, HopStretch = 0.045f, HopSquash = 0.03f;
        float hopT = -1f, driftPx;

        void Bounce(float px) { hopT = 0f; hopSize = px; driftPx = 0f; }

        public override void Update()
        {
            if (companionRt == null) return;
            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;
            float jump = 0f, sqz = 1f, drift = 0f;
            if (hopT >= 0f)
            {
                hopT += dt;
                float size = Mathf.Clamp01(hopSize / 55f);   // small hops squash less
                if (hopT < HopAir)
                {
                    float u = hopT / HopAir;
                    jump = 4f * u * (1f - u) * hopSize;                       // one parabola
                    sqz = 1f + HopStretch * size * Mathf.Sin(u * Mathf.PI);    // taller in the air
                    drift = Mathf.Sin(u * Mathf.PI) * driftPx;                  // out toward the tap and back
                }
                else if (hopT < HopAir + HopLand)
                {
                    float r = (hopT - HopAir) / HopLand;
                    sqz = 1f - HopSquash * size * Mathf.Sin(r * Mathf.PI);      // one soft landing squash, no rebound
                }
                else hopT = -1f;
            }
            // lean toward the finger, hold, settle back
            leanLeft -= dt;
            // in quickly, back gently (about half a second)
            lean = Mathf.Lerp(lean, leanLeft > 0f ? leanTo : 0f, 1f - Mathf.Exp(-dt * (leanLeft > 0f ? 9f : 5f)));
            // squash on the tap, a stretch as he springs, settling
            // owner, 23 Dec: "he bounces twice with one click": no wobble after landing, the land squash alone settles him
            const float sq = 0f;
            // always: slow breathing and the faintest sway
            float breathe = Mathf.Sin(t * 2.1f) * 0.007f;
            // squash keeps the volume: taller is thinner, shorter is wider (as the battle sprites do)
            float wide = 1f / Mathf.Sqrt(sqz);
            companionRt.localScale = new Vector3(wide * (1f - sq - breathe * 0.5f), sqz * (1f + sq + breathe), 1f);
            companionRt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 0.7f) * 0.6f + lean);
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.5f);
            float sx = Mathf.Sin(t * 42f) * 9f * shake;
            companionRt.anchoredPosition = new Vector2(sx + drift, BaseY + Mathf.Sin(t * 1.4f) * 6f + jump);
            if (reaction != null)
            {
                // the pleased face, swapped in and out (owner, 23 Dec: "look closely there is ghosting"): the face edit's outline
                // differs from the plain picture's, so any moment with both half-visible (a cross-fade) showed a double outline.
                // A straight swap, as gacha home screens do: face on for the reaction, plain picture hidden meanwhile.
                reactLeft = Mathf.Max(0f, reactLeft - dt);
                float want = reactLeft > 0f ? 1f : 0f;
                if (reaction.alpha != want) reaction.alpha = want;
                var bt = baseTint; bt.a = want > 0f ? 0.004f : baseTint.a;   // 0.004, not 0: a fully clear picture stops catching taps
                if (companionArt.color != bt) companionArt.color = bt;
            }
            if (bubbleGroup != null)
            {
                float want = t < bubbleHideAt ? 1f : 0f;
                bubbleGroup.alpha = Mathf.MoveTowards(bubbleGroup.alpha, want, dt * (want > bubbleGroup.alpha ? 6f : 2f));
                bool on = bubbleGroup.alpha > 0.5f;
                bubbleGroup.blocksRaycasts = on; bubbleGroup.interactable = on;   // hidden, it lets taps through
            }
            if (tipAt > 0 && t > tipAt && !GameRoot.I.ModalOpen) { tipAt = -1; ShowTip(); }
        }

        public override void OnClose()
        {
            if (typing != null && GameRoot.I != null) GameRoot.I.StopCoroutine(typing);
        }
    }

    /// <summary>
    /// The home screen's left column, folding away into its top like a zip: closing, the buttons fold up one after another
    /// from the bottom; opening, they unzip from the top down. Open or closed is a device setting (aw.home.corner).
    /// Snaps without motion on Battery saver.
    /// </summary>
    public class CornerZip : MonoBehaviour
    {
        const string Key = "aw.home.corner";
        const float Dur = 0.16f, Stagger = 0.05f;
        List<RectTransform> items;
        List<CanvasGroup> groups = new List<CanvasGroup>();
        RectTransform arrow, chevron;
        Image arrowDot;
        bool anyDot, open;
        float w, h, gap, t, total;
        bool animating;

        public void Setup(List<RectTransform> buttons, RectTransform arrowRt, RectTransform chevronRt, Image dot, bool dotInside, float width, float height, float spacing)
        {
            items = buttons; arrow = arrowRt; chevron = chevronRt; arrowDot = dot; anyDot = dotInside;
            w = width; h = height; gap = spacing;
            foreach (var b in items)
            {
                b.anchorMin = b.anchorMax = new Vector2(0, 1); b.pivot = new Vector2(0, 1);
                b.sizeDelta = new Vector2(w, h);
                var cg = b.gameObject.GetComponent<CanvasGroup>(); if (cg == null) cg = b.gameObject.AddComponent<CanvasGroup>();
                groups.Add(cg);
            }
            arrow.anchorMin = arrow.anchorMax = new Vector2(0, 1); arrow.pivot = new Vector2(0.5f, 1);
            arrow.sizeDelta = new Vector2(Mathf.Min(w, 84f), 40f);
            total = Dur + Stagger * Mathf.Max(0, items.Count - 1);
            open = PlayerPrefs.GetInt(Key, 1) == 1;
            t = total;
            Apply();
        }

        public void Toggle()
        {
            if (AudioManager.I != null) AudioManager.I.Sfx("click");
            Haptics.Tick();
            open = !open;
            PlayerPrefs.SetInt(Key, open ? 1 : 0);
            t = Settings.BatterySaver ? total : 0f;
            animating = true;
            Apply();
        }

        void Update()
        {
            if (!animating) return;
            t += Time.unscaledDeltaTime;
            if (t >= total) { t = total; animating = false; }
            Apply();
        }

        /// <summary>How open button i is (0 folded, 1 open) at the current time.</summary>
        float Openness(int i)
        {
            int n = items.Count;
            // opening unzips top-down; closing folds bottom-up
            float delay = open ? i * Stagger : (n - 1 - i) * Stagger;
            float k = Mathf.Clamp01((t - delay) / Dur);
            k = k * k * (3f - 2f * k);
            return open ? k : 1f - k;
        }

        void Apply()
        {
            float y = 0f;
            for (int i = 0; i < items.Count; i++)
            {
                float p = Openness(i);
                var b = items[i];
                b.anchoredPosition = new Vector2(0, -y);
                b.localScale = new Vector3(1f, Mathf.Max(0.001f, p), 1f);
                groups[i].alpha = p;
                groups[i].blocksRaycasts = groups[i].interactable = p > 0.5f;
                y += (h + gap) * p;
            }
            arrow.anchoredPosition = new Vector2(w * 0.5f, -y);
            // the chevron points up to close, down to open
            chevron.localEulerAngles = new Vector3(0, 0, open ? 90f : -90f);
            if (arrowDot != null) arrowDot.gameObject.SetActive(anyDot && !open);
        }
    }

    /// <summary>
    /// The home screen's left column as a hanging banner (owner, 23 Dec: "have the drop down menu roll out like a flag
    /// under the buttons"; Muse's art, Resources/Rail/banner_*). A gold rod stays at the top with the arrow on its knob;
    /// tapping it unrolls the crimson cloth downward (revealed, not stretched), a rolled edge leading it, the buttons
    /// appearing as charms sewn on the cloth; tassels hang once it's open, and it sways a little when it stops. Tapping
    /// again rolls it up. Remembers open or closed (the same key as the old fold-up column).
    /// </summary>
    public class HomeBanner : MonoBehaviour
    {
        const string Key = "aw.home.corner";
        const float Dur = 0.38f;

        static Sprite Art(string n) { return Resources.Load<Sprite>("Rail/" + n); }
        public static bool HasArt { get { return Art("banner_cloth") != null; } }

        readonly List<RectTransform> items = new List<RectTransform>();
        readonly List<CanvasGroup> groups = new List<CanvasGroup>();
        RectTransform swing, clip, roll, chevron, arrow;
        RectMask2D mask;
        Image tassels, arrowDot;
        bool open, anyDot, animating;
        float t = Dur, w, fullH, rodH, topPad, step, swayT = 99f;

        public void Setup(List<RectTransform> buttons, RectTransform arrowRt, RectTransform chevronRt, Image dot, bool dotInside)
        {
            bool phone = UI.Phone;
            w = phone ? 190f : 150f;
            float charm = phone ? 96f : 76f, labelH = phone ? 28f : 22f;
            topPad = phone ? 30f : 24f;
            step = charm + labelH + (phone ? 14f : 10f);
            fullH = topPad + buttons.Count * step + 4f;
            arrow = arrowRt; chevron = chevronRt; arrowDot = dot; anyDot = dotInside;
            var root = (RectTransform)transform;

            float rodW = w + 44f;
            rodH = rodW * 110f / 440f;
            // everything that hangs swings about the rod
            swing = UI.Node("Swing", root);
            swing.anchorMin = swing.anchorMax = new Vector2(0, 1); swing.pivot = new Vector2(0.5f, 1);
            swing.anchoredPosition = new Vector2(w * 0.5f, -rodH * 0.5f); swing.sizeDelta = new Vector2(w, fullH);

            clip = UI.Node("Clip", swing);
            clip.anchorMin = clip.anchorMax = new Vector2(0.5f, 1); clip.pivot = new Vector2(0.5f, 1);
            clip.anchoredPosition = Vector2.zero;
            mask = clip.gameObject.AddComponent<RectMask2D>();
            var cloth = UI.Image(clip, Color.white, Art("banner_cloth"), "Cloth");
            cloth.raycastTarget = false;
            var crt = cloth.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 1); crt.pivot = new Vector2(0.5f, 1);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(w, fullH);

            for (int i = 0; i < buttons.Count; i++)
            {
                var b = buttons[i];
                b.SetParent(clip, false);
                b.anchorMin = b.anchorMax = new Vector2(0.5f, 1); b.pivot = new Vector2(0.5f, 1);
                b.sizeDelta = new Vector2(charm + 30f, charm + labelH);
                b.anchoredPosition = new Vector2(0, -(topPad + i * step));
                b.localScale = Vector3.one;
                Charm(b, charm, labelH);
                var cg = b.GetComponent<CanvasGroup>(); if (cg == null) cg = b.gameObject.AddComponent<CanvasGroup>();
                items.Add(b); groups.Add(cg);
            }

            var tasArt = Art("banner_tassels");
            tassels = UI.Image(swing, Color.white, tasArt, "Tassels");
            tassels.raycastTarget = false;
            var trt = tassels.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1); trt.pivot = new Vector2(0.5f, 1);
            trt.sizeDelta = new Vector2(w, tasArt != null ? w * tasArt.rect.height / tasArt.rect.width : 0f);
            // the tassel art's top 14 of its 85 rows fade out over the cloth's foot, so there's no seam (owner, 23 Dec)
            trt.anchoredPosition = new Vector2(0, -fullH + trt.sizeDelta.y * 14f / 85f);

            var rollArt = Art("banner_roll");
            var ri = UI.Image(swing, Color.white, rollArt, "Roll");
            ri.raycastTarget = false;
            roll = ri.rectTransform;
            roll.anchorMin = roll.anchorMax = new Vector2(0.5f, 1); roll.pivot = new Vector2(0.5f, 0.5f);
            roll.sizeDelta = new Vector2(w + 18f, (w + 18f) * 120f / 400f);

            // the rod over the top of the cloth, the arrow on its knob
            var rod = UI.Image(root, Color.white, Art("banner_rod"), "Rod");
            rod.raycastTarget = false;
            UI.Place(rod.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(w * 0.5f, -rodH * 0.5f), new Vector2(rodW, rodH));
            arrow.SetAsLastSibling();
            arrow.anchorMin = arrow.anchorMax = new Vector2(0, 1); arrow.pivot = new Vector2(0.5f, 0.5f);
            arrow.sizeDelta = new Vector2(phone ? 64f : 50f, phone ? 64f : 50f);
            arrow.anchoredPosition = new Vector2(w * 0.5f, -rodH * 0.5f);
            var ai = arrow.GetComponent<Image>();
            if (ai != null) { ai.color = new Color(0, 0, 0, 0.004f); var g = arrow.GetComponent<UIGradient>(); if (g != null) Destroy(g); }
            var atr = arrow.Find(UI.TrimName); if (atr != null) atr.gameObject.SetActive(false);
            chevron.sizeDelta = new Vector2(phone ? 26f : 20f, phone ? 26f : 20f);
            chevron.GetComponent<Image>().color = new Color32(70, 20, 12, 255);   // dark on the gold knob
            if (arrowDot != null)
            {
                var da = Art("banner_charm_dot"); if (da != null) arrowDot.sprite = da;
                arrowDot.rectTransform.anchoredPosition = new Vector2(-4, -4);
            }

            open = PlayerPrefs.GetInt(Key, 1) == 1;
            t = Dur;
            Apply();
        }

        /// <summary>A column button restyled as a charm sewn on the cloth: no tablet, a gold ring round its icon on a dark
        /// red disc, the word underneath, the waiting gem on the ring.</summary>
        public static void Charm(RectTransform b, float charm, float labelH)
        {
            var img = b.GetComponent<Image>();
            var g = b.GetComponent<UIGradient>(); if (g != null) Destroy(g);
            if (img != null) img.color = new Color(0, 0, 0, 0.004f);   // invisible but still drawn, so it still catches the tap (alpha 0 is culled and gets no raycasts)
            var tr = b.Find(UI.TrimName); if (tr != null) tr.gameObject.SetActive(false);
            var disc = UI.Image(b, new Color(0.22f, 0.04f, 0.03f, 0.6f), UI.Circle, "CharmDisc");
            disc.raycastTarget = false;
            UI.Place(disc.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -charm * 0.5f), new Vector2(charm * 0.84f, charm * 0.84f));
            disc.transform.SetAsFirstSibling();
            var icon = b.Find("Icon") as RectTransform;
            if (icon != null) UI.Place(icon, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -charm * 0.5f), new Vector2(charm * 0.6f, charm * 0.6f));
            var env = b.Find("Envelope") as RectTransform;
            if (env != null) env.anchoredPosition = new Vector2(0, -charm * 0.5f + env.sizeDelta.y * 0.5f);
            var ring = UI.Image(b, Color.white, Art("banner_charm"), "Charm");
            ring.raycastTarget = false;
            UI.Place(ring.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -charm * 0.5f), new Vector2(charm, charm));
            foreach (var txt in b.GetComponentsInChildren<Text>(true))
            {
                var rt = txt.rectTransform;
                rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
                rt.sizeDelta = new Vector2(20f, labelH); rt.anchoredPosition = Vector2.zero;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = UI.Parchment;
                if (txt.GetComponent<Outline>() == null) { var o = txt.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.15f, 0.02f, 0.01f, 0.95f); o.effectDistance = new Vector2(2, -2); }
            }
            var dotArt = UI.NotifDot != null ? UI.NotifDot : Art("banner_charm_dot");   // owner, 23 Dec: the flat red dot in its gold ring, as everywhere
            foreach (Transform ch in b)
            {
                if (ch.name != "GemDot") continue;
                var di = ch.GetComponent<Image>();
                if (di != null && dotArt != null) di.sprite = dotArt;
                var drt = (RectTransform)ch;
                drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 1);
                drt.anchoredPosition = new Vector2(charm * 0.38f, -charm * 0.14f);
                drt.sizeDelta = new Vector2(charm * 0.42f, charm * 0.42f);   // bigger (was 0.32)
                ch.SetAsLastSibling();
            }
        }

        public void Toggle()
        {
            if (AudioManager.I != null) AudioManager.I.Sfx("click");
            Haptics.Tick();
            open = !open;
            PlayerPrefs.SetInt(Key, open ? 1 : 0);
            t = Settings.BatterySaver ? Dur : 0f;
            animating = true;
            swayT = 99f; swing.localEulerAngles = Vector3.zero;   // no tilt while it rolls (the mask is square to the screen)
            Apply();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (animating)
            {
                t += dt;
                if (t >= Dur) { t = Dur; animating = false; if (open && !Settings.BatterySaver) swayT = 0f; }
                Apply();
            }
            if (swayT < 0.9f)
            {
                swayT += dt;
                float a = 2.4f * Mathf.Sin(swayT * 11f) * Mathf.Exp(-swayT * 4.5f);
                swing.localEulerAngles = new Vector3(0, 0, swayT >= 0.9f ? 0f : a);
            }
        }

        void Apply()
        {
            float k = Mathf.Clamp01(t / Dur);
            k = k * k * (3f - 2f * k);
            float p = open ? k : 1f - k;          // how far unrolled
            float h = fullH * p;
            clip.sizeDelta = new Vector2(w + 2f, h);   // a hair wider than the cloth so its gold edges never clip
            // owner, 23 Dec: "the right side gets cut off": a RectMask2D clips a rotated banner (the sway) square to the
            // screen, so the mask is only on while it rolls; fully open, nothing is hidden and nothing needs clipping
            mask.enabled = p < 0.999f;
            // the rolled edge rides the bottom of the cloth; once fully open it gives way to the tassels
            roll.anchoredPosition = new Vector2(0, -h);
            roll.gameObject.SetActive(p < 0.999f);
            float tk = Mathf.Clamp01((p - 0.9f) / 0.1f);
            tassels.color = new Color(1, 1, 1, tk);
            tassels.gameObject.SetActive(tk > 0f);
            for (int i = 0; i < items.Count; i++)
            {
                bool shown = topPad + i * step + step * 0.6f <= h;
                groups[i].blocksRaycasts = groups[i].interactable = shown;
            }
            chevron.localEulerAngles = new Vector3(0, 0, open ? 90f : -90f);
            if (arrowDot != null) arrowDot.gameObject.SetActive(anyDot && !open);
            if (!open && p <= 0f) swing.localEulerAngles = Vector3.zero;
        }
    }

    /// <summary>
    /// Option B's menu (owner, 23 Dec): short red banners in a row under the card above, one charm each, rolled up into
    /// little rolls under its edge and unrolled together by the sun knob on the edge. The same pieces as HomeBanner
    /// (Muse's cloth, roll, tassels, charms); shrinks to fit when the screen is short. Remembers open or closed.
    /// </summary>
    public class CardBanners : MonoBehaviour
    {
        const string Key = "aw.home.cardbanners";
        const float Dur = 0.4f, Stagger = 0.05f;

        class Strand
        {
            public RectTransform swing, clip, roll, item;
            public RectMask2D mask;
            public Image tassels;
            public CanvasGroup group;
            public float seed, kick = 9f, tasLag;   // owner, 23 Dec: idle sway phase, tap swing clock, tassels' lagging angle
        }

        /// <summary>Tells the banners which strand a finger pressed (a little extra swing).</summary>
        class Poke : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler
        {
            public CardBanners owner; public int index;
            public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { if (owner != null) owner.Kick(index); }
        }

        public void Kick(int i) { if (i >= 0 && i < strands.Count) strands[i].kick = 0f; }

        static Sprite Art(string n) { return Resources.Load<Sprite>("Rail/" + n); }

        readonly List<Strand> strands = new List<Strand>();
        RectTransform screen;
        Image arrowDot;
        bool open, anyDot, animating, fitted;
        float t = 9f, w, fullH, tasH, swayT = 99f;

        public void Setup(RectTransform screenRoot, List<RectTransform> items, RectTransform knob, Image dot, bool dotInside)
        {
            screen = screenRoot; arrowDot = dot; anyDot = dotInside;
            bool phone = UI.Phone;
            var host = (RectTransform)transform;
            float cardW = host.sizeDelta.x;
            int n = Mathf.Max(1, items.Count);
            float pitch = (cardW - 40f) / n;
            w = Mathf.Min(phone ? 140f : 120f, pitch - 8f);
            float charm = Mathf.Min(phone ? 104f : 74f, w - 34f), labelH = phone ? 38f : 22f, topPad = phone ? 18f : 14f;
            fullH = topPad + charm + labelH + 10f;
            var tasArt = Art("banner_tassels");
            tasH = tasArt != null ? w * tasArt.rect.height / tasArt.rect.width : 0f;

            for (int i = 0; i < items.Count; i++)
            {
                float x = -cardW * 0.5f + 20f + pitch * (i + 0.5f);
                var st = new Strand();
                st.swing = UI.Node("Strand" + i, host);
                st.swing.anchorMin = st.swing.anchorMax = new Vector2(0.5f, 1); st.swing.pivot = new Vector2(0.5f, 1);
                st.swing.anchoredPosition = new Vector2(x, 0); st.swing.sizeDelta = new Vector2(w, fullH);
                st.clip = UI.Node("Clip", st.swing);
                st.clip.anchorMin = st.clip.anchorMax = new Vector2(0.5f, 1); st.clip.pivot = new Vector2(0.5f, 1);
                st.clip.anchoredPosition = Vector2.zero;
                st.mask = st.clip.gameObject.AddComponent<RectMask2D>();
                var cloth = UI.Image(st.clip, Color.white, Art("banner_cloth"), "Cloth");
                cloth.raycastTarget = false;
                var crt = cloth.rectTransform;
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 1); crt.pivot = new Vector2(0.5f, 1);
                crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(w, fullH);
                // the cloth art is long: show only its foot at this length (no squashing; the foot's red is the one the
                // tassels were matched to)
                var cs = cloth.sprite;
                if (cs != null)
                {
                    float artH = w * cs.rect.height / cs.rect.width;
                    cloth.type = Image.Type.Filled; cloth.fillMethod = Image.FillMethod.Vertical; cloth.fillOrigin = 0;
                    cloth.fillAmount = Mathf.Clamp01(fullH / artH);
                    crt.pivot = new Vector2(0.5f, 0); crt.anchoredPosition = new Vector2(0, -fullH); crt.sizeDelta = new Vector2(w, artH);
                }

                var b = items[i];
                b.SetParent(st.clip, false);
                b.anchorMin = b.anchorMax = new Vector2(0.5f, 1); b.pivot = new Vector2(0.5f, 1);
                b.sizeDelta = new Vector2(w - 4f, charm + labelH);
                b.anchoredPosition = new Vector2(0, -topPad);
                b.localScale = Vector3.one;
                HomeBanner.Charm(b, charm, labelH);
                // left of the middle the waiting dot sits on the charm's left shoulder: on the right one the knob covered Mail's (Kyle, 27 Dec)
                if (x < 0f) foreach (Transform ch in b) if (ch.name == "GemDot") { var dr = (RectTransform)ch; dr.anchoredPosition = new Vector2(-dr.anchoredPosition.x, dr.anchoredPosition.y); }
                st.item = b;
                st.group = b.GetComponent<CanvasGroup>(); if (st.group == null) st.group = b.gameObject.AddComponent<CanvasGroup>();
                st.seed = i * 1.9f + UnityEngine.Random.value * 0.6f;   // each banner on its own timing
                var poke = b.gameObject.AddComponent<Poke>(); poke.owner = this; poke.index = i;

                st.tassels = UI.Image(st.swing, Color.white, tasArt, "Tassels");
                st.tassels.raycastTarget = false;
                var trt = st.tassels.rectTransform;
                trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1); trt.pivot = new Vector2(0.5f, 1);
                trt.sizeDelta = new Vector2(w, tasH);
                trt.anchoredPosition = new Vector2(0, -fullH + tasH * 14f / 85f);

                var ri = UI.Image(st.swing, Color.white, Art("banner_roll"), "Roll");
                ri.raycastTarget = false;
                st.roll = ri.rectTransform;
                st.roll.anchorMin = st.roll.anchorMax = new Vector2(0.5f, 1); st.roll.pivot = new Vector2(0.5f, 0.5f);
                st.roll.sizeDelta = new Vector2(w + 14f, (w + 14f) * 120f / 400f);
                strands.Add(st);
            }

            // the knob over the middle of the card's edge
            float ks = phone ? 84f : 56f;
            knob.SetAsLastSibling();
            knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 1); knob.pivot = new Vector2(0.5f, 0.5f);
            knob.sizeDelta = new Vector2(ks, ks); knob.anchoredPosition = new Vector2(0, 0);
            var ki = knob.GetComponent<Image>();
            if (ki != null) { ki.color = new Color(0, 0, 0, 0.004f); var g = knob.GetComponent<UIGradient>(); if (g != null) Destroy(g); }   // only the sun shows (owner: no yellow square)
            var ktr = knob.Find(UI.TrimName); if (ktr != null) ktr.gameObject.SetActive(false);
            var sun = Relic.Sun(knob, ks + 14f, 0f);
            sun.SetAsFirstSibling();
            sun.anchorMin = sun.anchorMax = new Vector2(0.5f, 0.5f); sun.anchoredPosition = Vector2.zero;
            var tap = knob.Find("TouchPad") as RectTransform;
            if (tap != null) UI.Fill(tap, -14, -14, -14, -14);   // a thumb's size round the sun
            if (arrowDot != null) { var da = Art("banner_charm_dot"); if (da != null) arrowDot.sprite = da; }

            open = PlayerPrefs.GetInt(Key, 1) == 1;
            t = 9f;
            Apply();
        }

        public void Toggle()
        {
            if (AudioManager.I != null) AudioManager.I.Sfx("click");
            Haptics.Tick();
            Set(!open, true);
        }

        /// <summary>Whether the player left the banners down (what the card restores when it unrolls).</summary>
        public bool WantOpen { get { return PlayerPrefs.GetInt(Key, 1) == 1; } }
        public bool IsOpen { get { return open; } }
        /// <summary>The time a full roll takes, every strand included.</summary>
        public float RollTime { get { return Dur + Stagger * strands.Count; } }

        /// <summary>Rolls the banners up or down; remember = false when the card's crown does it (the player's choice stays).</summary>
        public void Set(bool down, bool remember)
        {
            if (down == open) return;
            open = down;
            if (remember) PlayerPrefs.SetInt(Key, open ? 1 : 0);
            t = Settings.BatterySaver ? 9f : 0f;
            animating = true;
            swayT = 99f;
            foreach (var st in strands) st.swing.localEulerAngles = Vector3.zero;
            Apply();
        }

        /// <summary>Straight to rolled up, no animation (the card starts rolled).</summary>
        public void SnapUp() { open = false; t = 9f; animating = false; Apply(); }

        void Update()
        {
            if (!fitted) Fit();
            float dt = Time.unscaledDeltaTime;
            if (animating)
            {
                t += dt;
                if (t >= Dur + Stagger * strands.Count) { animating = false; if (open && !Settings.BatterySaver) swayT = 0f; }
                Apply();
            }
            // owner, 23 Dec: the banners hang and sway like the card's side pennants (RelicSway: 1.6 degrees, slow), each on its
            // own timing; the drop's settling swing and a tap's swing add on top; the tassels follow the cloth a beat late.
            // Still while rolling, while rolled up, and on Battery saver.
            if (swayT < 1f) swayT += dt;
            bool still = animating || !open || Settings.BatterySaver;
            float now = Time.unscaledTime;
            for (int i = 0; i < strands.Count; i++)
            {
                var st = strands[i];
                float a = 0f;
                if (!still)
                {
                    a = Mathf.Sin(now * 0.8f + st.seed) * 1.6f;
                    float s = swayT - i * 0.06f;
                    if (s > 0f && swayT < 1f) a += 2.6f * Mathf.Sin(s * 11f) * Mathf.Exp(-s * 4.5f);
                    if (st.kick < 1.5f) { st.kick += dt; a += 3f * Mathf.Sin(st.kick * 9f) * Mathf.Exp(-st.kick * 3.5f); }
                }
                st.swing.localEulerAngles = new Vector3(0, 0, a);
                // tassels: their own angle chases the cloth's, so relative to the cloth they swing the other way, then catch up
                st.tasLag = still ? a : Mathf.Lerp(st.tasLag, a, 1f - Mathf.Exp(-dt * 5f));
                st.tassels.rectTransform.localEulerAngles = new Vector3(0, 0, (st.tasLag - a) * 1.4f);
            }
        }

        /// <summary>Shrinks the row if the open banners would run off the bottom of the screen.</summary>
        void Fit()
        {
            if (screen == null || screen.rect.height < 10f) return;
            fitted = true;
            var host = (RectTransform)transform;
            float top = screen.InverseTransformPoint(host.position).y - screen.rect.yMin;
            float need = fullH + tasH * 71f / 85f + 10f;
            float k = Mathf.Clamp(top / need, 0.55f, 1f);
            foreach (var st in strands) st.swing.localScale = new Vector3(k, k, 1f);
        }

        void Apply()
        {
            for (int i = 0; i < strands.Count; i++)
            {
                var st = strands[i];
                // opening unrolls left to right; closing rolls up right to left
                float delay = (open ? i : strands.Count - 1 - i) * Stagger;
                float k = Mathf.Clamp01((t - delay) / Dur);
                k = k * k * (3f - 2f * k);
                float p = open ? k : 1f - k;
                float h = fullH * p;
                st.clip.sizeDelta = new Vector2(w + 2f, h);
                st.mask.enabled = p < 0.999f;   // no mask while it sways (RectMask2D clips rotated content square)
                st.roll.anchoredPosition = new Vector2(0, -h);
                st.roll.gameObject.SetActive(p < 0.999f);
                float tk = Mathf.Clamp01((p - 0.9f) / 0.1f);
                st.tassels.color = new Color(1, 1, 1, tk);
                st.tassels.gameObject.SetActive(tk > 0f);
                bool shown = p > 0.75f;
                st.group.blocksRaycasts = st.group.interactable = shown;
            }
            if (arrowDot != null) arrowDot.gameObject.SetActive(anyDot && !open);
        }
    }

    /// <summary>
    /// The events box's moving part: one page shows, the others wait beside it, round and round. Follows the finger, turns by
    /// itself every few seconds (not while a finger is on it, a window is open or the column is rolled up), and waits longer
    /// after a swipe. Battery saver: it changes without sliding.
    /// </summary>
    public class EventReel : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerClickHandler, UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
    {
        public const float Every = 5f, AfterSwipe = 10f;
        RectTransform view;
        RectMask2D mask;
        List<RectTransform> pages;
        List<Image> dots;
        Action<int> onTap;
        CanvasGroup group;
        float pos, next, startX, startPos;   // pos: which page is in the middle (2.5 = halfway from the third to the next)
        int target;                          // counts on past the last page; Wrap finds the real one
        bool held, dragging, dragged;

        public void Setup(RectTransform viewRt, List<RectTransform> pageList, List<Image> dotList, Action<int> tap)
        {
            view = viewRt; pages = pageList; dots = dotList; onTap = tap;
            mask = view.gameObject.AddComponent<RectMask2D>();
            next = Time.unscaledTime + Every;
            Place();
        }

        /// <summary>The page a running count stands on.</summary>
        public static int Wrap(int i, int n) { return n <= 0 ? 0 : ((i % n) + n) % n; }
        /// <summary>How many page widths page i is from the middle, the short way round.</summary>
        public static float Offset(int i, float at, int n) { return n <= 1 ? 0f : Mathf.Repeat(i - at + n * 0.5f, n) - n * 0.5f; }

        float Width { get { return Mathf.Max(1f, view.rect.width); } }

        float LocalX(UnityEngine.EventSystems.PointerEventData e)
        {
            Vector2 p;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view, e.position, e.pressEventCamera, out p);
            return p.x;
        }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { held = true; dragged = false; }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { held = false; next = Mathf.Max(next, Time.unscaledTime + Every); }
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e)
        {
            if (dragged || onTap == null) return;   // the end of a swipe is not a tap
            if (AudioManager.I != null) AudioManager.I.Sfx("click");
            onTap(Wrap(target, pages.Count));
        }

        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            dragged = true;
            if (pages.Count < 2) return;
            dragging = true; startX = LocalX(e); startPos = pos;
        }
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (!dragging) return;
            pos = startPos - Mathf.Clamp((LocalX(e) - startX) / Width, -1f, 1f);
            Place();
        }
        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (!dragging) return;
            dragging = false; held = false;
            float moved = pos - startPos;
            int was = target;
            // a fifth of the way is enough
            target = Mathf.RoundToInt(startPos) + (moved > 0.18f ? 1 : moved < -0.18f ? -1 : 0);
            if (target != was) { if (AudioManager.I != null) AudioManager.I.Sfx("blip"); Haptics.Tick(); }
            next = Time.unscaledTime + AfterSwipe;
        }

        void Update()
        {
            if (pages == null || pages.Count < 2 || dragging) return;
            float now = Time.unscaledTime;
            if (group == null) group = GetComponentInParent<CanvasGroup>();
            if (held || GameRoot.I.ModalOpen || (group != null && !group.interactable)) next = Mathf.Max(next, now + Every);
            else if (now >= next) { target++; next = now + Every; }
            if (pos == target) return;
            pos = Settings.BatterySaver ? target : Mathf.Lerp(pos, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 9f));
            if (Mathf.Abs(pos - target) < 0.002f) pos = target;
            Place();
        }

        void Place()
        {
            int n = pages.Count;
            bool still = pos == target && !dragging;
            for (int i = 0; i < n; i++)
            {
                float off = Offset(i, pos, n);
                bool near = Mathf.Abs(off) < 0.999f;
                if (pages[i].gameObject.activeSelf != near) pages[i].gameObject.SetActive(near);
                pages[i].anchoredPosition = new Vector2(off * Width, 0);
            }
            mask.enabled = !still;   // a single page fits its box; only the moving ones need cutting
            int at = Wrap(Mathf.RoundToInt(pos), n);
            for (int i = 0; i < dots.Count; i++)
            {
                dots[i].color = i == at ? UI.GoldBright : new Color(UI.ParchmentDim.r, UI.ParchmentDim.g, UI.ParchmentDim.b, 0.55f);
                dots[i].rectTransform.sizeDelta = i == at ? new Vector2(18, 18) : new Vector2(13, 13);
            }
        }
    }

    /// <summary>
    /// The top sun rolls the whole right column up into a scroll, one part after another, and down again in reverse (Kyle, 28
    /// Dec): the banners roll up first (CardBanners), then the edge climbs past the events, rests a beat, and climbs past the
    /// story. The column is clipped from the bottom, so nothing squashes; Muse's rolled cloth leads the edge and stays as the
    /// scroll. Remembers rolled or open; no motion on Battery saver.
    /// </summary>
    public class ColumnRoll : MonoBehaviour
    {
        const string Key = "aw.home.cardrolled";
        const float EventsT = 0.34f, RestT = 0.1f, StoryT = 0.42f, MinH = 34f, SunRoom = 60f;
        RectTransform column, roll;
        CanvasGroup group;
        RectMask2D mask;
        Image dot;
        CardBanners banners;
        bool rolled, animating, waiting;
        float storyFoot, foot, total, t, wait;

        /// <summary>How far down the column shows, at time at of rolling up.</summary>
        public static float Height(float at, float foot, float storyFoot)
        {
            float top = foot + SunRoom;   // the banners' little rolls and their sun still hang under the edge at the start
            if (foot > storyFoot + 1f)
            {
                if (at < EventsT) return Mathf.Lerp(top, storyFoot, Ease(at / EventsT));
                at -= EventsT + RestT;
                return at <= 0f ? storyFoot : Mathf.Lerp(storyFoot, MinH, Ease(at / StoryT));
            }
            return Mathf.Lerp(top, MinH, Ease(at / StoryT));
        }
        static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        public void Setup(RectTransform screen, RectTransform col, RectTransform sun, Image sunDot, bool anyWaiting, CardBanners menu, float storyBottom, float bottom)
        {
            column = col; dot = sunDot; waiting = anyWaiting; banners = menu; storyFoot = storyBottom; foot = bottom;
            total = foot > storyFoot + 1f ? EventsT + RestT + StoryT : StoryT;
            group = col.gameObject.AddComponent<CanvasGroup>();
            mask = col.gameObject.AddComponent<RectMask2D>();
            var ri = UI.Image(screen, Color.white, Resources.Load<Sprite>("Rail/banner_roll"), "Scroll");
            ri.raycastTarget = false;
            roll = ri.rectTransform;
            UI.Place(roll, new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(HomeScreen.ColW + 40f, 96f));
            sun.SetAsLastSibling();   // over the scroll
            rolled = PlayerPrefs.GetInt(Key, 0) == 1;
            t = rolled ? total : 0f;
            if (rolled && banners != null) banners.SnapUp();
            Apply();
        }

        public void Toggle()
        {
            if (animating) return;
            if (AudioManager.I != null) AudioManager.I.Sfx("click");
            Haptics.Tick();
            rolled = !rolled;
            PlayerPrefs.SetInt(Key, rolled ? 1 : 0);
            wait = 0f;
            if (Settings.BatterySaver)
            {
                t = rolled ? total : 0f;
                if (banners != null) { if (rolled) banners.SnapUp(); else if (banners.WantOpen) banners.Set(true, false); }
                Apply();
                return;
            }
            if (rolled && banners != null && banners.IsOpen) { banners.Set(false, false); wait = banners.RollTime * 0.85f; }
            animating = true;
            Apply();
        }

        void Update()
        {
            if (!animating) return;
            float dt = Time.unscaledDeltaTime;
            if (wait > 0f) { wait -= dt; return; }
            t = Mathf.Clamp(t + (rolled ? dt : -dt), 0f, total);
            if (t <= 0f || t >= total)
            {
                animating = false;
                if (!rolled && banners != null && banners.WantOpen) banners.Set(true, false);
            }
            Apply();
        }

        void Apply()
        {
            float h = Height(t, foot, storyFoot);
            bool moving = t > 0f;
            column.sizeDelta = new Vector2(column.sizeDelta.x, h);
            mask.enabled = moving;   // off while open: a RectMask2D would clip the swaying banners square
            group.alpha = t < total ? 1f : 0f;
            group.blocksRaycasts = group.interactable = !moving && !animating;
            roll.gameObject.SetActive(moving);
            roll.anchoredPosition = new Vector2(-40f - HomeScreen.ColW * 0.5f, -HomeScreen.PlayTop - h);
            if (dot != null) dot.gameObject.SetActive(waiting && rolled);
        }
    }
}
