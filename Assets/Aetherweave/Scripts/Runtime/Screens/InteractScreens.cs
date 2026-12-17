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
                var card = grid.GetChild(grid.childCount - 1);
                int n = Game.PetsLeft(c.id), given = Game.PetsToday(c.id);
                var pill = UI.Image(card, n > 0 ? new Color(0.55f, 0.1f, 0.22f, 0.9f) : new Color(0, 0, 0, 0.6f), UI.Pill, "Hearts");
                UI.Place(pill.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-8, 62), new Vector2(86, 32));
                var hi = UI.Image(pill.transform, n > 0 ? UI.Pink : new Color(1, 1, 1, 0.3f), UI.Heart, "Heart");
                UI.Place(hi.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(22, 22));
                var ht = UI.Text(pill.transform, given + "/" + Game.DB.interactTapsPerDay, 18, Color.white, TextAnchor.MiddleRight, false, FontStyle.Bold);
                UI.Fill(ht.rectTransform, 30, 0, 12, 0);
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
        RectTransform heartsRow, todayRow, poolHolder;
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

            var bubble = UI.Image(area, new Color32(255, 248, 234, 255), UI.Rounded, "Bubble");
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

            var bl = UI.Text(panel.transform, "Bond", 24, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(bl, -1, 30);
            heartsRow = Widgets.Row(panel.transform, 40, 10);
            var barHolder = UI.Node("BondBar", panel.transform);
            UI.Size(barHolder, -1, 14);
            bondFill = Widgets.Bar(barHolder, 0, UI.Pink, 14);
            UI.Fill(bondFill.transform.parent.GetComponent<RectTransform>());
            bondText = UI.Text(panel.transform, "", 21, UI.Mute);
            UI.Size(bondText, -1, 30);

            var tl = UI.Text(panel.transform, "Hearts from " + c.ShortName + " today", 24, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(tl, -1, 30);
            todayRow = Widgets.Row(panel.transform, 52, 6);
            poolHolder = UI.Node("Pool", panel.transform);
            UI.Size(poolHolder, -1, 56);
            UI.VLayout(poolHolder, 0);
            var hint = UI.Text(panel.transform, "Tap " + c.ShortName + " for a heart (+" + Game.DB.interactBondPerTap + " bond), up to " + Game.DB.interactTapsPerDay + " a day. All heroes share " + Game.DB.interactDailyTotal + " hearts a day.", 20, UI.Mute);
            UI.Size(hint, -1, 56);

            int treats = Game.Save.treats;
            var tb = UI.Button(panel.transform, treats > 0 ? "Give Honey Treat  (" + treats + " left)" : "Buy Honey Treats in the Shop", () =>
            {
                if (Game.Save.treats <= 0) { GameRoot.I.Navigate(ScreenId.Shop); return; }
                GiveTreat();
            }, treats > 0 ? BtnStyle.Gold : BtnStyle.Dark, 24);
            UI.Size(tb, -1, 64);
            tb.interactable = h.bond < 5;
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
            UI.Clear(todayRow);
            int total = Game.DB.interactTapsPerDay, given = Game.PetsToday(c.id);
            for (int i = 0; i < total; i++)
            {
                var img = UI.Image(todayRow, i < given ? UI.Pink : new Color(1, 1, 1, 0.18f), UI.Heart, "Heart");
                float hs = total > 10 ? 28 : total > 6 ? 38 : 48;
                UI.Size(img, hs, hs);
            }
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

        void GiveTreat()
        {
            bool used;
            bool up = Shop.UseTreat(c.id, out used);
            if (!used) return;
            Rebuild();
            AudioManager.I.Sfx("heart");
            hop = 1f;
            for (int i = 0; i < 10; i++) SpawnHeart(i, 1.6f);
            Say(c.tapLines.Count > 0 ? c.tapLines[UnityEngine.Random.Range(0, c.tapLines.Count)] : "For me? Thank you!");
            heartNote.text = "+" + Game.DB.shop.treatBond + " bond";
            if (up) GameRoot.I.Toast(c.displayName + ": bond rose to " + Game.Owned(c.id).bond + "!");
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
