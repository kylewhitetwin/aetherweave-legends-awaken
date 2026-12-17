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
        RawImage companionArt;
        RectTransform companionRt;
        Text bubbleText, bubbleName;
        Coroutine typing;
        int lastTap = -1;
        float hop;

        public override void Build()
        {
            var db = Game.DB;
            var bg = UI.Cover(root, HomeBackground(), new Color(0.42f, 0.38f, 0.5f, 1f));
            var dim = UI.Image(root, Color.white, UI.White, "Shade");
            UI.Fill(dim.rectTransform);
            var g = dim.gameObject.AddComponent<UIGradient>();
            g.top = new Color(0.05f, 0.03f, 0.09f, 0.25f); g.bottom = new Color(0.05f, 0.03f, 0.09f, 0.85f);

            BuildCompanion();
            BuildMenu();
            BuildCorner();
            int day = Login.Check(); // once a day: claims the calendar reward and shows it
            DungeonSys.Daily();
            if (day > 0) ShowLogin(day, true);
        }

        public static Sprite HomeBackground()
        {
            var key = Game.Save.homeBg;
            if (!string.IsNullOrEmpty(key)) foreach (var b in Game.DB.backgrounds) if (b != null && b.key == key && b.sprite != null) return b.sprite;
            return Game.DB.keyArt;
        }

        void BuildCorner()
        {
            var bar = UI.Node("Corner", root);
            // a column down the left edge, clear of the companion's speech bubble
            UI.Place(bar, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(110, 3 * 84 + 2 * 14));
            UI.VLayout(bar, 14);
            RoundIcon(bar, "background", "Backdrop", PickBackground);
            RoundIcon(bar, "login", "Login", () => ShowLogin(Game.Save.loginDay, false));
            var mail = RoundIcon(bar, "mail", "Mail", MailUI.Show);
            int waiting = MailSys.Waiting;
            if (waiting > 0)
            {
                var dot = UI.Image(mail.transform, UI.Red, UI.Circle, "Dot");
                UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-10, -8), new Vector2(30, 30));
                var n = UI.Text(dot.transform, waiting > 9 ? "9+" : waiting.ToString(), 18, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(n.rectTransform);
            }
        }

        static Button RoundIcon(Transform parent, string key, string label, Action onClick)
        {
            var b = UI.Button(parent, null, onClick, BtnStyle.Dark);
            UI.Size(b, 110, 84);
            var sp = Game.DB.MenuIcon(key);
            if (sp == null && key == "mail") Envelope(b.transform);
            else
            {
                if (sp == null) sp = UI.Diamond;
                var ic = UI.Image(b.transform, Color.white, sp, "Icon");
                ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(50, 50));
            }
            var t = UI.Text(b.transform, label, 17, UI.Ink, TextAnchor.LowerCenter, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, 2, 2, 2, 4);
            return b;
        }

        /// <summary>A drawn envelope for the Mail button, until a "mail" menu icon is added to the database.</summary>
        static void Envelope(Transform parent)
        {
            var body = UI.Image(parent, new Color32(246, 236, 216, 255), UI.RoundedSmall, "Envelope");
            UI.Place(body.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(50, 36));
            var flap = UI.Image(body.transform, UI.GoldDark, UI.Triangle, "Flap");
            flap.rectTransform.anchorMin = flap.rectTransform.anchorMax = new Vector2(0.5f, 1);
            flap.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            // the triangle sprite points right: turn it to point down (length 24, base 46)
            flap.rectTransform.sizeDelta = new Vector2(24, 46);
            flap.rectTransform.anchoredPosition = new Vector2(0, -12);
            flap.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
            var seal = UI.Image(body.transform, UI.Red, UI.Circle, "Seal");
            UI.Place(seal.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -1), new Vector2(12, 12));
        }

        void PickBackground()
        {
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Home backdrop");
            GameRoot.ModalText(m, "Pick the scene behind your home screen.", 24, UI.Mute);
            var list = new List<NamedSprite>();
            list.Add(new NamedSprite { key = "", sprite = Game.DB.keyArt });
            foreach (var b in Game.DB.backgrounds) if (b != null && b.sprite != null) list.Add(b);
            var grid = Widgets.GridOf(m, new Vector2(320, 210), list.Count, 1400);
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
                var name = UI.Text(card.transform, key == "" ? "Key art" : Pretty(key), 22, UI.Ink, TextAnchor.LowerCenter, false, FontStyle.Bold);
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
            var m = GameRoot.I.Modal(1400);
            var t = GameRoot.ModalTitle(m, fresh ? "Daily login · Day " + day : "Login calendar");
            GameRoot.ModalText(m, fresh ? "Today's reward is in your inventory. Fang Crystals pay for the Fangforge weapon banner." : "Log in each day for Fang Crystals. The calendar loops after day 7.", 24, UI.Mute);
            var row = UI.Node("Days", m); UI.Size(row, -1, 230);
            UI.HLayout(row, 12);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            for (int i = 1; i <= 7; i++)
            {
                bool claimed = i <= day && Game.Save.loginDate == Game.Today || i < day;
                bool today = i == day && Game.Save.loginDate == Game.Today;
                var card = UI.Image(row, today ? new Color32(70, 46, 20, 255) : new Color32(30, 20, 44, 255), UI.Rounded, "Day" + i);
                UI.Size(card, 170, 220);
                UI.Outline(card, today ? UI.Gold : i == 7 ? UI.RarityColor(5) : UI.Line, today ? 4 : 2);
                var dt = UI.Text(card.transform, "Day " + i, 22, today ? UI.Gold : UI.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
                UI.Fill(dt.rectTransform, 4, 8, 4, 180);
                var ic = UI.Image(card.transform, Color.white, db.fangIcon != null ? db.fangIcon : UI.Diamond, "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(90, 90));
                int f = db.loginFangs != null && db.loginFangs.Length >= i ? db.loginFangs[i - 1] : 2;
                var at = UI.Text(card.transform, "×" + f + (i == 7 ? "\n<size=17>+" + db.loginDay7Gems + " gems</size>" : ""), 24, UI.GoldLight, TextAnchor.LowerCenter, true, FontStyle.Bold);
                UI.Fill(at.rectTransform, 4, 4, 4, 10);
                if (claimed)
                {
                    var ck = UI.Image(card.transform, new Color(0, 0, 0, 0.55f), UI.Rounded, "Claimed");
                    UI.Fill(ck.rectTransform);
                    var ct = UI.Text(ck.transform, "✓", 70, UI.Green, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Fill(ct.rectTransform);
                }
            }
            GameRoot.ModalText(m, "Fang Crystals: <b>" + Game.Save.fangCrystals + "</b>", 26);
            var br = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(br, "Weapon banner", () => { SummonScreen.OpenWeapons = true; GameRoot.I.Navigate(ScreenId.Summon); }), 280, 62);
            UI.Size(UI.Button(br, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 62);
            if (fresh) AudioManager.I.Sfx("coin");
        }

        void BuildCompanion()
        {
            var c = Game.Companion();
            if (c == null) return;
            var h = Game.Owned(c.id);
            var area = UI.Node("Companion", root);
            area.anchorMin = new Vector2(0, 0); area.anchorMax = new Vector2(0.72f, 1);
            area.offsetMin = Vector2.zero; area.offsetMax = Vector2.zero;

            var glow = UI.Image(area, ElementInfo.Color(c.element) * new Color(1, 1, 1, 0.45f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(900, 900));

            companionArt = UI.FadedArt(area, c.GetPortrait(h.costume), c.GetTint(h.costume));
            companionRt = companionArt.rectTransform;
            UI.Place(companionRt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(760, 760));
            UI.Click(companionArt, Tap, false);

            var bubble = UI.Image(area, new Color32(255, 248, 234, 255), UI.Rounded, "Bubble");
            UI.Place(bubble.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(760, 150));
            UI.Shadow(bubble, 6);
            var tail = UI.Image(bubble.transform, new Color32(255, 248, 234, 255), UI.Diamond, "Tail");
            UI.Place(tail.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));
            bubbleName = UI.Text(bubble.transform, c.ShortName, 20, new Color32(138, 90, 32, 255), TextAnchor.UpperLeft, false, FontStyle.Bold);
            UI.Fill(bubbleName.rectTransform, 26, 14, 26, 100);
            bubbleText = UI.Text(bubble.transform, "", 30, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft, true, FontStyle.Italic);
            UI.Fill(bubbleText.rectTransform, 26, 44, 26, 12);

            var plate = UI.Panel(area);
            UI.Place(plate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(860, 84));
            UI.HLayout(plate, 18, 14, TextAnchor.MiddleCenter);
            var ei = UI.ElementIcon(plate.transform, c.element, 40);
            var nm = UI.Text(plate.transform, c.displayName, 30, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            nm.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Size(nm, 300, 50);
            UI.Hearts(plate.transform, h.bond, 5, 24);
            int unread = Game.Unread(c);
            var st = UI.Button(plate.transform, unread > 0 ? "Stories (" + unread + ")" : "Stories", () => { HeroDetailScreen.StartTab = 3; GameRoot.I.Navigate(ScreenId.HeroDetail, c); }, BtnStyle.Dark, 22);
            UI.Size(st, 170, 54);
            var ch = UI.Button(plate.transform, "Change", PickCompanion, BtnStyle.Dark, 22);
            UI.Size(ch, 140, 54);

            Say(c, db().Greeting(c.personality, DateTime.Now.Hour));
        }

        static GameDatabase db() { return Game.DB; }

        void BuildMenu()
        {
            var col = UI.Node("Menu", root);
            col.anchorMin = new Vector2(1, 0); col.anchorMax = new Vector2(1, 1); col.pivot = new Vector2(1, 0.5f);
            col.sizeDelta = new Vector2(520, -40); col.anchoredPosition = new Vector2(-30, 0);
            UI.VLayout(col, 10, 0, TextAnchor.MiddleCenter);

            var news = UI.Panel(col);
            UI.Size(news, -1, 150);
            UI.HLayout(news, 16, 14);
            Sprite bannerArt = null;
            BannerData featured = null;
            foreach (var b in Game.DB.gacha.banners) if (b.enabled && b.limited) { featured = b; break; }
            if (featured == null && Game.DB.gacha.banners.Count > 0) featured = Game.DB.gacha.banners[0];
            if (featured != null) bannerArt = featured.image;
            var thumb = Widgets.PortraitBox(news.transform, bannerArt, Color.white, "Thumb");
            UI.Size(thumb, 200, 112);
            var info = UI.Node("Info", news.transform);
            UI.VLayout(info, 6);
            UI.Size(info, -1, -1, 1);
            var tag = UI.Text(info, featured != null && featured.limited ? "LIMITED BANNER" : "SUMMON", 18, UI.Gold, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(tag, -1, 24);
            var bt = UI.Text(info, featured != null ? featured.name : "Summon", 28, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(bt, -1, 36);
            var go = UI.Button(info, "Summon", () => GameRoot.I.Navigate(ScreenId.Summon), BtnStyle.Gold, 22);
            UI.Size(go, 180, 52);

            int unread = Game.UnreadAll();
            MenuButton(col, "Campaign", "Story stages and bosses", "campaign", Element.Solar, () => GameRoot.I.Navigate(ScreenId.Campaign));
            MenuButton(col, "Summon", "Heroes and the Fangforge weapon banner", "summon", Element.Arcane, () => GameRoot.I.Navigate(ScreenId.Summon));
            MenuButton(col, "Heroes", unread > 0 ? unread + " new " + (unread > 1 ? "stories" : "story") + " to read" : Game.Save.heroes.Count + " of " + Game.DB.characters.Count + " recruited", "heroes", Element.Verdant, () => GameRoot.I.Navigate(ScreenId.Heroes));
            MenuButton(col, "Team", "Power " + Game.TeamPower().ToString("N0"), "team", Element.Ember, () => GameRoot.I.Navigate(ScreenId.Team));
            var ev = Game.DB.ActiveEvent;
            var dg = DungeonSys.Dungeon;
            string evSub = ev != null ? ev.displayName + (ev.DaysLeft >= 0 ? " · " + ev.DaysLeft + " days left" : "") : "Towers and the daily dungeon";
            if (dg != null && !DungeonSys.State.started) evSub += " · dungeon ready";
            MenuButton(col, "Events", evSub, "events", Element.Solar, () => GameRoot.I.Navigate(ScreenId.Events));
            MenuButton(col, "Shop", "Totem Hall, tickets and supplies", "shop", Element.Solar, () => GameRoot.I.Navigate(ScreenId.Shop));
            bool canDaily = Game.Save.lastDaily != Game.Today;
            var daily = MenuButton(col, "Daily supply", canDaily ? "Claim " + Game.DB.dailyGems + " Aether Gems" : "Claimed today. Come back tomorrow", "daily", Element.Tide, () =>
            {
                Game.Save.lastDaily = Game.Today;
                Game.Save.gems += Game.DB.dailyGems;
                Game.Commit();
                AudioManager.I.Sfx("coin");
                GameRoot.I.Toast("+" + Game.DB.dailyGems + " Aether Gems");
                GameRoot.I.RefreshScreen();
            });
            daily.interactable = canDaily;
        }

        Button MenuButton(Transform parent, string title, string sub, string iconKey, Element fallback, Action onClick)
        {
            var b = UI.Button(parent, null, onClick, BtnStyle.Dark);
            UI.Size(b, -1, 76);
            var sprite = Game.DB.MenuIcon(iconKey);
            Image ic;
            if (sprite != null) { ic = UI.Image(b.transform, Color.white, sprite, "Icon"); ic.preserveAspect = true; }
            else ic = UI.ElementIcon(b.transform, fallback, 48);
            UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(60, 60));
            var t = UI.Text(b.transform, title, 30, UI.Gold, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Fill(t.rectTransform, 84, 4, 10, 38);
            var s = UI.Text(b.transform, sub, 20, UI.Mute, TextAnchor.UpperLeft);
            UI.Fill(s.rectTransform, 84, 42, 10, 2);
            // long lines (the event name, "dungeon ready") shrink to one line instead of spilling out of the button
            s.verticalOverflow = VerticalWrapMode.Truncate;
            s.resizeTextForBestFit = true;
            s.resizeTextMaxSize = s.fontSize;
            s.resizeTextMinSize = 14;
            return b;
        }

        void PickCompanion()
        {
            var m = GameRoot.I.Modal(1300);
            GameRoot.ModalTitle(m, "Home companion");
            GameRoot.ModalText(m, "Choose who greets you on the home screen. Tapping them raises bond a little, up to " + Game.DB.talksPerDay + " times a day.", 24, UI.Mute);
            var owned = Game.OwnedCharacters();
            var grid = Widgets.GridOf(m, new Vector2(170, 232), owned.Count, 1220);
            var current = Game.Companion();
            foreach (var c in owned)
            {
                var ch = c;
                Widgets.HeroCard(grid, c, () =>
                {
                    Game.Save.companion = ch.id;
                    Game.Commit();
                    AudioManager.I.Sfx("heart");
                    GameRoot.I.CloseModal();
                    GameRoot.I.RefreshScreen();
                }, false, c == current);
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        void Tap()
        {
            var c = Game.Companion();
            if (c == null) return;
            var lines = c.tapLines;
            if (lines.Count > 0)
            {
                int k;
                do { k = UnityEngine.Random.Range(0, lines.Count); } while (lines.Count > 1 && k == lastTap);
                lastTap = k;
                Say(c, lines[k]);
            }
            hop = 1f;
            AudioManager.I.Sfx("heart");
            for (int i = 0; i < 3; i++) SpawnHeart(i);
            var s = Game.Save;
            if (s.talkDate != Game.Today) { s.talkDate = Game.Today; s.talkCount = 0; }
            if (s.talkCount < Game.DB.talksPerDay)
            {
                s.talkCount++;
                if (Game.AddBond(c.id, Game.DB.talkBond)) GameRoot.I.Toast(c.displayName + ": bond rose to " + Game.Owned(c.id).bond);
                Game.Commit();
            }
        }

        void SpawnHeart(int i)
        {
            var hrt = UI.Image(companionRt.parent, UI.Pink, UI.Heart, "Heart");
            var start = companionRt.anchoredPosition + new Vector2(UnityEngine.Random.Range(-160f, 160f), 420 + UnityEngine.Random.Range(-60f, 60f));
            hrt.rectTransform.anchorMin = hrt.rectTransform.anchorMax = companionRt.anchorMin;
            hrt.rectTransform.sizeDelta = new Vector2(44, 44);
            hrt.rectTransform.anchoredPosition = start;
            float delay = i * 0.12f;
            UI.Tween(1.1f + delay, t =>
            {
                if (hrt == null) return;
                float k = Mathf.Clamp01((t * (1.1f + delay) - delay) / 1.1f);
                hrt.rectTransform.anchoredPosition = start + new Vector2(0, 160 * k);
                hrt.color = new Color(UI.Pink.r, UI.Pink.g, UI.Pink.b, k <= 0 ? 0 : 1 - k);
                hrt.transform.localScale = Vector3.one * (1 + 0.4f * k);
            }, () => { if (hrt != null) UnityEngine.Object.Destroy(hrt.gameObject); });
        }

        void Say(CharacterData c, string line)
        {
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            bubbleName.text = c.ShortName;
            typing = GameRoot.I.StartCoroutine(Type(c, line));
        }

        IEnumerator Type(CharacterData c, string line)
        {
            bubbleText.text = "";
            bool babble = AudioManager.I.VoicesOn;
            if (babble) Voice.Speak(c, line);
            for (int i = 1; i <= line.Length; i++)
            {
                if (bubbleText == null) yield break;
                bubbleText.text = line.Substring(0, i);
                if (!babble && i % 3 == 0) AudioManager.I.Sfx("blip", c.voicePitch);
                yield return new WaitForSecondsRealtime(0.022f);
            }
        }

        public override void Update()
        {
            if (companionRt == null) return;
            float t = Time.unscaledTime;
            hop = Mathf.MoveTowards(hop, 0, Time.unscaledDeltaTime * 2.4f);
            float jump = Mathf.Sin(hop * Mathf.PI) * 26f;
            companionRt.anchoredPosition = new Vector2(0, 110 + Mathf.Sin(t * 1.4f) * 6f + jump);
        }

        public override void OnClose()
        {
            if (typing != null && GameRoot.I != null) GameRoot.I.StopCoroutine(typing);
        }
    }
}
