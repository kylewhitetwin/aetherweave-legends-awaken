using System;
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
            var bg = UI.Cover(root, db.keyArt, new Color(0.42f, 0.38f, 0.5f, 1f));
            var dim = UI.Image(root, Color.white, UI.White, "Shade");
            UI.Fill(dim.rectTransform);
            var g = dim.gameObject.AddComponent<UIGradient>();
            g.top = new Color(0.05f, 0.03f, 0.09f, 0.25f); g.bottom = new Color(0.05f, 0.03f, 0.09f, 0.85f);

            BuildCompanion();
            BuildMenu();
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
            var st = UI.Button(plate.transform, unread > 0 ? "Stories (" + unread + ")" : "Stories", () => { HeroDetailScreen.StartTab = 2; GameRoot.I.Navigate(ScreenId.HeroDetail, c); }, BtnStyle.Dark, 22);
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
            MenuButton(col, "Campaign", "Story stages and bosses", Element.Solar, () => GameRoot.I.Navigate(ScreenId.Campaign));
            MenuButton(col, "Summon", "Call new heroes to your side", Element.Arcane, () => GameRoot.I.Navigate(ScreenId.Summon));
            MenuButton(col, "Heroes", unread > 0 ? unread + " new " + (unread > 1 ? "stories" : "story") + " to read" : Game.Save.heroes.Count + " of " + Game.DB.characters.Count + " recruited", Element.Verdant, () => GameRoot.I.Navigate(ScreenId.Heroes));
            MenuButton(col, "Team", "Power " + Game.TeamPower().ToString("N0"), Element.Fire, () => GameRoot.I.Navigate(ScreenId.Team));
            var ev = Game.DB.ActiveEvent;
            if (ev != null)
                MenuButton(col, "Events", ev.displayName + (ev.DaysLeft >= 0 ? " · " + ev.DaysLeft + " days left" : ""), Element.Solar, () => GameRoot.I.Navigate(ScreenId.Events));
            int hearts = Game.PetsLeftAll();
            MenuButton(col, "Interact", hearts > 0 ? hearts + " hearts waiting at the lodge" : "Everyone has been visited today", Element.Verdant, () => GameRoot.I.Navigate(ScreenId.Interact));
            MenuButton(col, "Shop", "Weapons, tickets and supplies", Element.Solar, () => GameRoot.I.Navigate(ScreenId.Shop));
            bool canDaily = Game.Save.lastDaily != Game.Today;
            var daily = MenuButton(col, "Daily supply", canDaily ? "Claim " + Game.DB.dailyGems + " Aether Gems" : "Claimed today. Come back tomorrow", Element.Tide, () =>
            {
                Game.Save.lastDaily = Game.Today;
                Game.Save.gems += Game.DB.dailyGems;
                Game.Commit();
                AudioManager.I.Sfx("coin");
                GameRoot.I.Toast("+" + Game.DB.dailyGems + " Aether Gems");
                GameRoot.I.RefreshScreen();
            });
            daily.interactable = canDaily;
            var reset = UI.Button(col, "Reset progress", () => GameRoot.I.Confirm("Reset progress?", "This erases heroes, gems and campaign progress on this device.", "Reset", () => { Game.Reset(); GameRoot.I.Navigate(ScreenId.Home); }, "Keep playing"), BtnStyle.Dark, 18);
            UI.Size(reset, -1, 44);
        }

        Button MenuButton(Transform parent, string title, string sub, Element icon, Action onClick)
        {
            var b = UI.Button(parent, null, onClick, BtnStyle.Dark);
            UI.Size(b, -1, 76);
            var ic = UI.ElementIcon(b.transform, icon, 48);
            UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(48, 48));
            var t = UI.Text(b.transform, title, 30, UI.Gold, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Fill(t.rectTransform, 84, 4, 10, 38);
            var s = UI.Text(b.transform, sub, 20, UI.Mute, TextAnchor.UpperLeft);
            UI.Fill(s.rectTransform, 84, 42, 10, 2);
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
            for (int i = 1; i <= line.Length; i++)
            {
                if (bubbleText == null) yield break;
                bubbleText.text = line.Substring(0, i);
                if (i % 3 == 0) AudioManager.I.Sfx("blip", c.voicePitch);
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
