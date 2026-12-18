using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Pick a hero to visit at the lodge.</summary>
    public class InteractScreen : GameScreen
    {
        public override void Build()
        {
            var bg = UI.Cover(root, InteractRoomScreen.Background(), new Color(0.35f, 0.3f, 0.32f, 1f));
            var content = UI.Scroll(root, 16, 36);
            int left = Game.PetsLeftAll();
            Widgets.HeroTabs(content, 2);
            Widgets.HeartPool(content);
            var note = UI.Text(content, "Visit a hero at the lodge and tap him for hearts (bond). You have " + Game.DB.interactDailyTotal + " hearts a day to share, and each hero can take up to " + Game.DB.interactTapsPerDay + ". " +
                (left > 0 ? "" : "Every heart is given for today. Come back tomorrow!"), 22, UI.Ink);
            UI.Size(note, -1, 40);
            var owned = Game.OwnedCharacters();
            owned.Sort((a, b) =>
            {
                int pa = Game.PetsLeft(a.id), pb = Game.PetsLeft(b.id);
                if ((pa > 0) != (pb > 0)) return pa > 0 ? -1 : 1;
                return 0;
            });
            var grid = Widgets.GridOf(content, new Vector2(200, 268), owned.Count, 1800);
            foreach (var c in owned)
            {
                var ch = c;
                Widgets.HeroCard(grid, c, () => GameRoot.I.Navigate(ScreenId.InteractRoom, ch));
            }
        }
    }

    /// <summary>A cosy room with one hero. Tap them for daily hearts, give treats, read their stories.</summary>
    public class InteractRoomScreen : GameScreen
    {
        readonly CharacterData c;
        RawImage art;
        RectTransform artRt;
        Text bubbleText, heartNote;
        RectTransform heartsRow, poolHolder;
        Image bondFill;
        Text bondText;
        Coroutine typing;
        float hop;
        int lastTap = -1;

        public InteractRoomScreen(CharacterData c) { this.c = c; }

        public static Sprite Background()
        {
            var db = Game.DB;
            return db.interactBackground != null ? db.interactBackground : db.Background("home");
        }

        public override void Build()
        {
            var h = Game.Owned(c.id);
            if (h == null) { GameRoot.I.Navigate(ScreenId.Interact); return; }
            UI.Cover(root, Background(), Color.white);
            var warm = UI.Image(root, Color.white, UI.White, "Warm");
            UI.Fill(warm.rectTransform);
            var g = warm.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.1f, 0.05f, 0.02f, 0.05f); g.bottom = new Color(0.1f, 0.04f, 0.02f, 0.55f);

            var area = UI.Node("Hero", root);
            area.anchorMin = new Vector2(0, 0); area.anchorMax = new Vector2(0.66f, 1);
            area.offsetMin = Vector2.zero; area.offsetMax = Vector2.zero;
            var glow = UI.Image(area, new Color(1f, 0.75f, 0.45f, 0.35f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(980, 900));
            art = UI.FadedArt(area, c.GetPortrait(h.costume), c.GetTint(h.costume));
            artRt = art.rectTransform;
            UI.Place(artRt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(840, 840));
            UI.Click(art, Tap, false);

            var bubble = UI.Image(area, new Color32(255, 248, 234, 255), UI.ParchmentTablet, "Bubble");
            UI.Place(bubble.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(820, 140));
            UI.Shadow(bubble, 6);
            var tail = UI.Image(bubble.transform, new Color32(255, 248, 234, 255), UI.Diamond, "Tail");
            UI.Place(tail.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));
            var bn = UI.Text(bubble.transform, c.ShortName, 20, new Color32(138, 90, 32, 255), TextAnchor.UpperLeft, false, FontStyle.Bold);
            UI.Fill(bn.rectTransform, 26, 12, 26, 96);
            bubbleText = UI.Text(bubble.transform, "", 30, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft, true, FontStyle.Italic);
            UI.Fill(bubbleText.rectTransform, 26, 42, 26, 10);

            heartNote = UI.Text(area, "", 24, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Shadow(heartNote, 2);
            UI.Place(heartNote.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(800, 36));

            BuildPanel(h);
            Say(Game.DB.Greeting(c.personality, DateTime.Now.Hour));
            RefreshHearts();
        }

        void BuildPanel(HeroSave h)
        {
            var panel = UI.Panel(root, new Color32(30, 18, 14, 225));
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 0.5f);
            rt.sizeDelta = new Vector2(600, -60); rt.anchoredPosition = new Vector2(-30, 0);
            UI.VLayout(panel, 12, 28);

            var top = Widgets.Row(panel.transform, 56, 10);
            UI.Size(UI.Button(top, "‹ Lodge", () => GameRoot.I.Navigate(ScreenId.Interact), BtnStyle.Dark, 22), 160, 52);
            var sp = UI.Node("Spacer", top); UI.Size(sp, -1, -1, 1);
            UI.Size(UI.Button(top, "‹", () => Step(-1), BtnStyle.Dark, 30), 64, 52);
            UI.Size(UI.Button(top, "›", () => Step(1), BtnStyle.Dark, 30), 64, 52);

            var nameRow = Widgets.Row(panel.transform, 60, 12);
            UI.ElementIcon(nameRow, c.element, 48);
            var nm = UI.Text(nameRow, c.displayName, 40, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 24; nm.resizeTextMaxSize = 40;
            UI.Size(nm, 470, 60);
            var title = UI.Text(panel.transform, c.title, 26, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UI.Size(title, -1, 36);

            heartsRow = Widgets.Row(panel.transform, 40, 10);
            var barHolder = UI.Node("BondBar", panel.transform);
            UI.Size(barHolder, -1, 14);
            bondFill = Widgets.Bar(barHolder, 0, UI.Pink, 14);
            UI.Fill(bondFill.transform.parent.GetComponent<RectTransform>());
            bondText = UI.Text(panel.transform, "", 21, UI.Mute);
            UI.Size(bondText, -1, 30);

            poolHolder = UI.Node("Pool", panel.transform);
            UI.Size(poolHolder, -1, 56);
            UI.VLayout(poolHolder, 0);
            var hint = UI.Text(panel.transform, "Tap " + c.ShortName + " for a heart (+" + Game.DB.interactBondPerTap + " bond), up to " + Game.DB.interactTapsPerDay + " a day. All heroes share " + Game.DB.interactDailyTotal + " hearts a day.", 20, UI.Mute);
            UI.Size(hint, -1, 46);

            GiftsPanel(panel.transform, h);
            int unread = Game.Unread(c);
            var sb = UI.Button(panel.transform, unread > 0 ? "Read stories  (" + unread + " new)" : "Stories", () => { HeroDetailScreen.StartTab = 3; GameRoot.I.Navigate(ScreenId.HeroDetail, c); }, BtnStyle.Dark, 24);
            UI.Size(sb, -1, 60);
            if (Game.Companion() != c)
            {
                var cb = UI.Button(panel.transform, "Set as home companion", () => { Game.Save.companion = c.id; Game.Commit(); GameRoot.I.Toast(c.displayName + " will greet you at home"); Rebuild(); }, BtnStyle.Dark, 22);
                UI.Size(cb, -1, 56);
            }
            else
            {
                var t = UI.Text(panel.transform, "Your home companion", 22, UI.Gold, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Size(t, -1, 56);
            }
        }

        void RefreshHearts()
        {
            var h = Game.Owned(c.id);
            if (h == null || heartsRow == null) return;
            UI.Clear(heartsRow);
            UI.Hearts(heartsRow, h.bond, 5, 36);
            bondFill.fillAmount = h.bond >= 5 ? 1 : h.bondPoints / 100f;
            bondText.text = h.bond >= 5 ? "Max bond. " + c.ShortName + " trusts you completely." : h.bondPoints + " / 100 to Bond " + (h.bond + 1);
            // take the old bar out at once (Destroy waits for the end of the frame)
            for (int i = poolHolder.childCount - 1; i >= 0; i--) { var old = poolHolder.GetChild(i).gameObject; old.SetActive(false); old.transform.SetParent(null, false); UnityEngine.Object.Destroy(old); }
            Widgets.HeartPool(poolHolder, 56);
        }

        void Step(int dir)
        {
            var owned = Game.OwnedCharacters();
            int i = owned.IndexOf(c);
            if (owned.Count == 0) return;
            var next = owned[(i + dir + owned.Count) % owned.Count];
            GameRoot.I.Navigate(ScreenId.InteractRoom, next);
        }

        void Tap()
        {
            var lines = c.tapLines;
            if (lines.Count > 0)
            {
                int k;
                do { k = UnityEngine.Random.Range(0, lines.Count); } while (lines.Count > 1 && k == lastTap);
                lastTap = k;
                Say(lines[k]);
            }
            hop = 1f;
            bool bondUp;
            if (Game.Pet(c.id, out bondUp))
            {
                AudioManager.I.Sfx("heart");
                for (int i = 0; i < 6; i++) SpawnHeart(i, 1.3f);
                heartNote.text = "+" + Game.DB.interactBondPerTap + " bond";
                if (bondUp) { AudioManager.I.Sfx("buff"); GameRoot.I.Toast(c.displayName + ": bond rose to " + Game.Owned(c.id).bond + "! New stories may be open."); }
                RefreshHearts();
            }
            else
            {
                AudioManager.I.Sfx("click");
                SpawnHeart(0, 0.8f);
                heartNote.text = Game.HeartsLeftToday() <= 0 ? "All " + Game.DB.interactDailyTotal + " of today's hearts are given. Come back tomorrow!" : c.ShortName + " has given all " + Game.DB.interactTapsPerDay + " of his hearts today. Visit someone else!";
            }
        }

        // ---------- gifts ----------

        static bool giftTreat = true;   // the picked gift (Honey Treat or Wild Tonic), kept between heroes

        /// <summary>The Gifts panel: a tile for each gift (count, bond it gives, the hero's favourite marked), then Give Gift.</summary>
        void GiftsPanel(Transform parent, HeroSave h)
        {
            var gt = UI.Text(parent, "Gifts", 28, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(gt, -1, 36);
            var row = Widgets.Row(parent, 130, 14);
            bool favTreat = Shop.FavouriteIsTreat(c.id);
            GiftTile(row, true, Game.Save.treats, favTreat);
            GiftTile(row, false, Game.Save.tonics, !favTreat);
            int have = giftTreat ? Game.Save.treats : Game.Save.tonics;
            string what = giftTreat ? "Honey Treat" : "Wild Tonic";
            var give = UI.Button(parent, have > 0 ? "Give Gift" : "Get " + what + "s in the Shop", () =>
            {
                if ((giftTreat ? Game.Save.treats : Game.Save.tonics) <= 0) { GameRoot.I.Navigate(ScreenId.Shop); return; }
                GiveGift();
            }, have > 0 ? BtnStyle.Teal : BtnStyle.Dark, 26);
            UI.Size(give, -1, 62);
            give.interactable = h.bond < 5;
        }

        void GiftTile(Transform row, bool treat, int count, bool favourite)
        {
            bool picked = giftTreat == treat;
            var tile = UI.Image(row, picked ? new Color32(30, 60, 56, 255) : new Color32(26, 21, 18, 255), UI.RoundedSmall, treat ? "Treat" : "Tonic");
            UI.Size(tile, 190, 130);
            UI.Trim(tile, picked ? (Color)new Color32(46, 211, 198, 255) : UI.SandstoneDark);   // the picked gift glows aether
            var icon = treat ? AccountScreen.IconFor(ShopItemKind.BondTreat) : AccountScreen.IconFor(ShopItemKind.XpTonic);
            var ic = UI.Image(tile.transform, Color.white, icon != null ? icon : UI.Diamond, "Icon"); ic.preserveAspect = true;
            UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(64, 64));
            var t = UI.Text(tile.transform, (treat ? "Honey Treat" : "Wild Tonic") + "\n<size=18><color=#cbb99e>×" + count + "  ·  +" + Shop.GiftBond(c.id, treat) + " bond</color></size>", 20, UI.Ink, TextAnchor.LowerCenter, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, 6, 74, 6, 8);
            if (favourite)
            {
                var fav = UI.HeartImage(tile.transform, true); fav.name = "Favourite";
                UI.Place(fav.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(22, -22), new Vector2(30, 30));
                var ft = UI.Tag(tile.transform, "Favourite", UI.Pink);
                var frt = (RectTransform)ft.transform.parent;
                frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0); frt.anchoredPosition = new Vector2(0, -4);
                frt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            UI.Click(tile, () => { giftTreat = treat; Rebuild(); });
        }

        void GiveGift()
        {
            if (giftTreat) { GiveTreat(); return; }
            bool used;
            bool up = Shop.UseTonicGift(c.id, out used);
            if (!used) return;
            GiftThanks(Shop.GiftBond(c.id, false), up);
        }

        void GiftThanks(int bond, bool up)
        {
            Rebuild();
            AudioManager.I.Sfx("heart");
            hop = 1f;
            for (int i = 0; i < 10; i++) SpawnHeart(i, 1.6f);
            Say(c.tapLines.Count > 0 ? c.tapLines[UnityEngine.Random.Range(0, c.tapLines.Count)] : "For me? Thank you!");
            heartNote.text = "+" + bond + " bond";
            if (up) GameRoot.I.Toast(c.displayName + ": bond rose to " + Game.Owned(c.id).bond + "!");
        }

        void GiveTreat()
        {
            bool used;
            bool up = Shop.UseTreat(c.id, out used);
            if (!used) return;
            GiftThanks(Shop.GiftBond(c.id, true), up);
        }

        void SpawnHeart(int i, float size)
        {
            var hrt = UI.Image(artRt.parent, UI.Pink, UI.Heart, "Heart");
            var start = new Vector2(UnityEngine.Random.Range(-220f, 220f), 460 + UnityEngine.Random.Range(-80f, 80f));
            hrt.rectTransform.anchorMin = hrt.rectTransform.anchorMax = new Vector2(0.5f, 0);
            hrt.rectTransform.sizeDelta = new Vector2(48, 48) * size;
            hrt.rectTransform.anchoredPosition = start;
            float delay = i * 0.08f;
            UI.Tween(1.2f + delay, t =>
            {
                if (hrt == null) return;
                float k = Mathf.Clamp01((t * (1.2f + delay) - delay) / 1.2f);
                hrt.rectTransform.anchoredPosition = start + new Vector2(Mathf.Sin(k * 6 + i) * 20, 200 * k);
                hrt.color = new Color(UI.Pink.r, UI.Pink.g, UI.Pink.b, k <= 0 ? 0 : 1 - k);
                hrt.transform.localScale = Vector3.one * (0.6f + 0.7f * UI.EaseOut(k));
            }, () => { if (hrt != null) UnityEngine.Object.Destroy(hrt.gameObject); });
        }

        void Say(string line)
        {
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            typing = GameRoot.I.StartCoroutine(Type(line));
        }

        IEnumerator Type(string line)
        {
            bubbleText.text = "";
            bool babble = AudioManager.I.VoicesOn;
            if (babble) Voice.Speak(c, line, VoiceMood.Happy);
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
            if (artRt == null) return;
            float t = Time.unscaledTime;
            hop = Mathf.MoveTowards(hop, 0, Time.unscaledDeltaTime * 2.4f);
            float jump = Mathf.Sin(hop * Mathf.PI) * 30f;
            artRt.anchoredPosition = new Vector2(0, Mathf.Sin(t * 1.3f) * 6f + jump);
            artRt.localScale = new Vector3(1f + hop * 0.03f, 1f - hop * 0.02f + Mathf.Sin(t * 1.3f) * 0.004f, 1);
        }

        public override void OnClose()
        {
            if (typing != null && GameRoot.I != null) GameRoot.I.StopCoroutine(typing);
        }
    }
}
