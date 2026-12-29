using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>A cosy room with one hero. Tap them for daily hearts, give treats, read their stories.</summary>
    public partial class InteractRoomScreen : GameScreen
    {
        public override AudioClip MusicClip { get { return Game.DB.LodgeMusic; } }
        readonly CharacterData c;
        RawImage art;
        RectTransform artRt;
        Text bubbleText, heartNote;
        RectTransform heartsRow;
        Image bondFill;
        Text bondText, stage;
        Coroutine typing;
        int lastTap = -1;
        // the tap motion, as on the home screen (owner, 23 Dec): one hop with a stretch and a soft landing squash, a lean
        // toward the finger, quick taps building up, a shuffle when poked low down, and the pleased face for a moment
        const float HopAir = 0.38f, HopLand = 0.14f, HopStretch = 0.045f, HopSquash = 0.03f;
        float hopT = -1f, hopSize, driftPx, lean, leanTo, leanLeft, excite, lastTapAt = -10f, reactLeft;
        CanvasGroup reaction;
        Color baseTint;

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
            // his own place, in the light of the hour (Kyle, 29 Dec); the storeroom when he has none
            Color light; Rect uv; var home = HearthPlaces.HomeOf(c);
            var place = home != null ? HearthScene.Backdrop(home, "", HearthPlaces.Time.Any, out light, out uv) : null;
            if (place == null) UI.Cover(root, Background(), Color.white);
            else
            {
                HearthScene.Backdrop(home, "", HearthPlaces.Time.Any, out light, out uv);
                var holder = UI.Fill(UI.Node("Place", root)); holder.gameObject.AddComponent<RectMask2D>();
                var pic = UI.Node("Art", holder).gameObject.AddComponent<RawImage>();
                pic.texture = place; pic.uvRect = uv; pic.color = light; pic.raycastTarget = false;
                var fit = pic.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = place.width * uv.width / Mathf.Max(1f, place.height * uv.height);
            }
            var warm = UI.Image(root, Color.white, UI.White, "Warm");
            UI.Fill(warm.rectTransform);
            var g = warm.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.06f, 0.035f, 0.02f, 0.1f); g.bottom = new Color(0.06f, 0.03f, 0.02f, 0.4f);

            var area = UI.Node("Hero", root);
            area.anchorMin = new Vector2(0, 0); area.anchorMax = Vector2.one;
            area.offsetMin = Vector2.zero; area.offsetMax = new Vector2(-PanelW - 34, 0);
            var glow = UI.Image(area, new Color(1f, 0.8f, 0.55f, 0.22f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(980, 900));
            // the home screen's cut-out (only he moves) when there is one, else the faded portrait
            var portrait = c.GetPortrait(h.costume);
            var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
            art = cut != null ? HomeScreen.CutoutArt(area, cut, c.GetTint(h.costume)) : UI.FadedArt(area, portrait, c.GetTint(h.costume));
            artRt = art.rectTransform;
            baseTint = art.color;
            UI.Place(artRt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(870, 870));
            UI.Click(art, Tap, false);
            // the pleased face over the picture, hidden until a tap (as on the home screen)
            if (h.costume == 0)
            {
                var face = portrait != null ? Resources.Load<Sprite>("Reactions/" + portrait.name + "_pleased") : null;
                if (face == null) face = Resources.Load<Sprite>("Reactions/" + c.id + "_pleased");
                Texture2D faceTex = face == null && cut != null && portrait != null ? Resources.Load<Texture2D>("Reactions/" + portrait.name + "_pleased") : null;
                if (faceTex == null && face == null && cut != null) faceTex = Resources.Load<Texture2D>("Reactions/" + c.id + "_pleased");
                if (face != null || faceTex != null)
                {
                    RawImage rx;
                    if (face == null) { rx = UI.Node("Art", artRt).gameObject.AddComponent<RawImage>(); rx.texture = faceTex; rx.color = c.GetTint(h.costume); rx.raycastTarget = false; }
                    else rx = cut != null ? HomeScreen.CutoutArt(artRt, face, c.GetTint(h.costume)) : UI.FadedArt(artRt, face, c.GetTint(h.costume));
                    UI.Fill(rx.rectTransform);
                    reaction = rx.gameObject.AddComponent<CanvasGroup>();
                    reaction.alpha = 0f; reaction.blocksRaycasts = false; reaction.interactable = false;
                }
            }

            var back = UI.Button(root, "‹ Hearth", () => GameRoot.I.Navigate(ScreenId.Interact), BtnStyle.Dark, 32);
            UI.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(234, 108));
            var bubble = UI.Image(root, new Color32(255, 248, 234, 250), UI.ParchmentTablet, "Bubble");
            UI.Place(bubble.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(284, -24), new Vector2(Mathf.Min(900f, GameRoot.Room(PanelW + 34 + 284 + 10)), 156));
            UI.BubblePaper(bubble, 156); UI.Trim(bubble, UI.Sandstone, true);
            var bn = UI.Text(bubble.transform, c.ShortName, 27, new Color32(138, 74, 26, 255), TextAnchor.UpperLeft, false, FontStyle.Bold);
            UI.Fill(bn.rectTransform, 30, 14, 26, 104);
            bubbleText = UI.Text(bubble.transform, "", 32, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft, false, FontStyle.Italic);
            UI.Fill(bubbleText.rectTransform, 30, 50, 26, 12);
            bubbleText.resizeTextForBestFit = true; bubbleText.resizeTextMinSize = 20; bubbleText.resizeTextMaxSize = 32; bubbleText.verticalOverflow = VerticalWrapMode.Truncate;

            var prev = UI.Button(area, "‹", () => Step(-1), BtnStyle.Dark, 60);
            UI.Place((RectTransform)prev.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, -30), new Vector2(108, 156));
            var next = UI.Button(area, "›", () => Step(1), BtnStyle.Dark, 60);
            UI.Place((RectTransform)next.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, -30), new Vector2(108, 156));

            var chip = UI.Image(area, new Color(0.07f, 0.045f, 0.03f, 0.9f), UI.Pill, "Hearts today"); chip.raycastTarget = false;
            UI.Trim(chip, UI.GoldDeep);
            UI.Place(chip.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(560, 84));
            var hi = UI.HeartImage(chip.transform, true); hi.raycastTarget = false; ResultsUI.At(hi.rectTransform, 26, 17, 50, 50);
            heartNote = ResultsUI.Line(chip.transform, "", 30, UI.Parchment, 88, 16, 446, 52, false);
            heartNote.fontStyle = FontStyle.Bold;

            BuildPanel(h);
            Say(Game.DB.Greeting(c, DateTime.Now.Hour));
            heartNote.text = HeartsLine();
            RefreshHearts();
        }

        const float PanelW = 590f, PanelH = 916f;

        /// <summary>The line on the heart chip: how many taps still count.</summary>
        string HeartsLine()
        {
            var h = Game.Owned(c.id);
            if (h != null && h.bond >= Game.BondCap(h.id)) return "Tap " + c.ShortName;
            int all = Game.HeartsLeftToday(), his = Game.PetsLeft(c.id);
            return all <= 0 ? "Today's hearts are all given" : his <= 0 ? c.ShortName + " has his for today" : "Tap " + c.ShortName + ".  " + all + " left today";
        }

        RectTransform panel;

        /// <summary>Beside him: his name, the bond, two gifts that are given with one tap, time together and his stories.</summary>
        void BuildPanel(HeroSave h)
        {
            var bg = UI.Image(root, new Color(0.098f, 0.074f, 0.058f, 0.95f), UI.Rounded, "Panel");
            panel = bg.rectTransform;
            // owner, 23 Dec: the panel starts under the currency pill, so the Lodge and arrow buttons aren't covered
            UI.Place(panel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30 - GameRoot.PillClear), new Vector2(PanelW, PanelH));
            UI.Trim(bg, Color.white);
            var nm = ResultsUI.Line(panel, c.displayName, 44, UI.GoldBright, 34, 28, PanelW - 68, 58, true); nm.fontStyle = FontStyle.Bold;
            ResultsUI.Line(panel, c.title, 28, UI.Parchment, 34, 86, PanelW - 68, 38, false).fontStyle = FontStyle.Italic;
            heartsRow = UI.Node("Hearts", panel); ResultsUI.At(heartsRow, 34, 180, PanelW - 68, 50);
            var barHolder = UI.Node("BondBar", panel); ResultsUI.At(barHolder, 38, 246, PanelW - 76, 26);
            bondFill = Widgets.Bar(barHolder, 0, UI.Pink, 26);
            UI.Fill((RectTransform)bondFill.transform.parent);
            stage = ResultsUI.Line(panel, "", 34, UI.Ink, 34, 130, PanelW - 68, 46, false); stage.fontStyle = FontStyle.Bold;
            bondText = ResultsUI.Line(panel, "", 28, UI.Parchment, 30, 278, PanelW - 60, 42, false);

            float gw = (PanelW - 60 - 12) * 0.5f;
            GiftTile(Gift.Treat, 30, gw, h); GiftTile(Gift.Gold, 30 + gw + 12, gw, h);

            // the Hearth (owner, 26 Dec): Spend time plays one of his outing scenes here (HearthScene), once a day
            var opts = LodgeCityScreen.InviteOptions(c.id);
            bool open = !LodgeCityScreen.InviteSpentToday && opts.Exists(o => string.IsNullOrEmpty(o.why));
            var pairs = LodgeCityScreen.PairOptions(c.id, false);   // they don't use the day's invitation (step 6)
            bool pairOpen = pairs.Exists(o => string.IsNullOrEmpty(o.why)), pairFresh = pairs.Exists(o => string.IsNullOrEmpty(o.why) && !o.seen);
            bool fresh = pairFresh || open && opts.Exists(o => string.IsNullOrEmpty(o.why) && !o.seen);
            var spend = UI.Button(panel, "Spend time", SpendTime, open || pairOpen ? BtnStyle.Gold : BtnStyle.Dark, 44);
            ResultsUI.At((RectTransform)spend.transform, 30, 612, PanelW - 60, 136);
            if (fresh) Tag(spend.transform, "New", PanelW - 60 - 104);

            StoriesTile();

            // the 3D Lodge (beta), behind the switch (Hearth.Lodge3DEnabled; retired for 1.0): walk the palace of Tonatitlan
            if (Hearth.Lodge3DEnabled)
            {
                var city = UI.Button(root, "3D Lodge", () => GameRoot.I.Navigate(ScreenId.Lodge3D, c), BtnStyle.Dark, 26);
                UI.Place((RectTransform)city.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -148), new Vector2(234, 100));
            }
            // the 2D city prototype (owner, 24 Dec): the palace courtyard, top-down; hidden for 1.0 (Hearth.City2DEnabled, owner 26 Dec)
            if (Hearth.City2DEnabled)
            {
                var city2 = UI.Button(root, "2D City", () => GameRoot.I.Navigate(ScreenId.Lodge2D), BtnStyle.Dark, 26);
                UI.Place((RectTransform)city2.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -260), new Vector2(234, 100));
            }
        }

        static void Tag(Transform on, string text, float x)
        {
            var g = UI.Image(on, UI.Jade, UI.RoundedSmall, "Tag"); g.raycastTarget = false;
            ResultsUI.At(g.rectTransform, x, -12, 116, 44);
            UI.Trim(g, UI.Gold);
            ResultsUI.Line(g.transform, text, 26, Color.white, 6, 2, 104, 40, false).fontStyle = FontStyle.Bold;
        }

        /// <summary>His stories: how much of him you've seen (owner, 25 Dec: every bond story, bonus story and Hearth scene counts,
        /// even locked ones; the bathhouse and your room never count for a hero under 18). A tap opens them, holding lists them all.</summary>
        void StoriesTile()
        {
            int storyRead, storyAll, sceneSeen, sceneAll;
            CountScenes(out storyRead, out storyAll, out sceneSeen, out sceneAll);
            int all = storyAll + sceneAll, seen = storyRead + sceneSeen, unread = Game.Unread(c);
            bool done = all > 0 && seen >= all;
            float w = PanelW - 60;
            var tile = UI.Image(panel, new Color(0.075f, 0.055f, 0.04f, 0.97f), UI.RoundedSmall, "Stories"); ResultsUI.At(tile.rectTransform, 30, 764, w, 122);
            UI.Trim(tile, done ? Color.white : UI.SandstoneDark);
            UI.Click(tile, () => { HeroDetailScreen.StartTab = 3; GameRoot.I.Navigate(ScreenId.HeroDetail, c); });
            UI.Hold(tile, ShowScenesWatched);
            ResultsUI.Line(tile.transform, "Stories", 38, UI.Ink, 34, 16, 210, 54, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            ResultsUI.Line(tile.transform, done ? "All seen" : seen + " of " + all + " seen", 28, UI.GoldBright, w - 264, 20, 230, 46, false, TextAnchor.MiddleRight).fontStyle = FontStyle.Bold;
            var bar = UI.Node("Bar", tile.transform); ResultsUI.At(bar, 34, 78, w - 68, 20);
            UI.Fill((RectTransform)Widgets.Bar(bar, all > 0 ? seen / (float)all : 0f, UI.Gold, 20).transform.parent);
            if (unread > 0) Tag(tile.transform, unread + " new", w - 104);
        }

        HearthScene player;

        /// <summary>Spend time: pick a place he has scenes for (story locks and bond as ever; hours and routines are dropped), then the scene plays here.</summary>
        void SpendTime()
        {
            if (player != null && player.Playing) return;
            HearthDay.Looked(c);
            HearthScene.ShowInvites(c, () => LodgeCityScreen.InviteOptions(c.id), o => GameRoot.I.StartCoroutine(PlayScene(o)), p => GameRoot.I.StartCoroutine(PlayScene(p)));
        }

        IEnumerator PlayScene(LodgeCityScreen.InviteOption o)
        {
            if (player == null) player = new HearthScene();
            var pair = o as LodgeCityScreen.PairOption;
            yield return pair != null ? player.PlayPair(c, pair) : player.Play(c, o);
            // the bond, Scenes watched and the button change: draw the room again (unless the player went elsewhere)
            if (player.Finished && GameRoot.I.CurrentId == ScreenId.InteractRoom && root != null) GameRoot.I.Navigate(ScreenId.InteractRoom, c);
        }

        void RefreshHearts()
        {
            var h = Game.Owned(c.id);
            if (h == null || heartsRow == null) return;
            UI.Clear(heartsRow);
            int cap = Game.BondCap(h.id);
            for (int i = 0; i < Game.MaxBond; i++)
            {
                var ht = UI.HeartImage(heartsRow, i < h.bond); ht.raycastTarget = false;
                if (i >= cap) ht.color = new Color(ht.color.r, ht.color.g, ht.color.b, 0.35f);   // these open later
                float step = (PanelW - 68) / Game.MaxBond;
                ResultsUI.At(ht.rectTransform, i * step + (step - 46) * 0.5f, 2, 46, 46);
            }
            bondFill.fillAmount = h.bond >= cap ? 1 : h.bondPoints / (float)Game.BondNeed(h.bond);
            string why = Game.BondCapReason(h.id);
            stage.text = Game.BondStage(h.bond);
            bondText.text = h.bond >= Game.MaxBond ? c.ShortName + " trusts you completely." : h.bond >= cap ? (why != "" ? why : c.ShortName + " trusts you.")
                : (Game.BondNeed(h.bond) - h.bondPoints) + " more to Bond " + (h.bond + 1);
        }

        void Step(int dir)
        {
            var owned = Game.OwnedCharacters();
            if (owned.Count == 0) return;
            int i = Mathf.Max(0, owned.IndexOf(c));
            var next = owned[(i + dir + owned.Count) % owned.Count];
            GameRoot.I.Navigate(ScreenId.InteractRoom, next);
        }

        void Tap()
        {
            var lines = c.tapLines;
            if (lines != null && lines.Count > 0)
            {
                int k;
                do { k = UnityEngine.Random.Range(0, lines.Count); } while (lines.Count > 1 && k == lastTap);
                lastTap = k;
                Say(lines[k]);
            }
            // where the finger landed, in the picture's own space (pivot at his feet)
            Vector2 sp = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(artRt, sp, null, out local);
            var size = artRt.rect.size;
            float nx = Mathf.Clamp(local.x / (size.x * 0.5f), -1f, 1f);
            bool head = local.y > size.y * 0.62f, low = local.y < size.y * 0.2f;
            float now = Time.unscaledTime;
            excite = now - lastTapAt < 1.2f ? Mathf.Min(1f, excite + 0.34f) : 0f;   // quick taps build up
            lastTapAt = now;
            float side = Mathf.Abs(nx) < 0.15f ? 0f : Mathf.Sign(nx) * Mathf.Lerp(0.5f, 1f, Mathf.Abs(nx));
            hopT = 0f; hopSize = low ? 12f : (head ? 55f : 30f) * (1f + 0.5f * excite);
            driftPx = (head ? 6f : 25f) * side;
            leanTo = -side * (head ? 2f : low ? 3f : 8f);
            leanLeft = HopAir + HopLand + 0.5f;   // through the hop, then held half a second
            reactLeft = 1.6f;
            bool bondUp;
            if (Game.Pet(c.id, out bondUp))
            {
                AudioManager.I.Sfx("heart");
                for (int i = 0; i < 6; i++) SpawnHeart(i, 1.3f);
                heartNote.text = "+" + Game.DB.interactBondPerTap + " bond  ·  " + Game.HeartsLeftToday() + " left today";
                if (bondUp) { AudioManager.I.Sfx("buff"); GameRoot.I.Toast(c.displayName + ": bond rose to " + Game.Owned(c.id).bond + "! New stories may be open."); }
                RefreshHearts();
            }
            else
            {
                AudioManager.I.Sfx("click");
                SpawnHeart(0, 0.8f);
                heartNote.text = HeartsLine();
            }
        }

        // ---------- gifts ----------

        enum Gift { Treat, Gold }   // Wild Tonics are EXP only

        static bool CanGive(Gift g) { return g == Gift.Gold ? Game.Save.gold >= Game.DB.giftCost : Game.Save.treats > 0; }
        int Bond(Gift g) { return Shop.GiftBond(c.id, g == Gift.Treat); }

        void CountScenes(out int storyRead, out int storyAll, out int sceneSeen, out int sceneAll)
        {
            storyRead = storyAll = sceneSeen = sceneAll = 0;
            for (int i = 0; i < c.episodes.Count; i++)
            {
                if (c.episodes[i] == null) continue;
                storyAll++;
                if (Game.Save.readStories.Contains(Game.EpisodeKey(c, i))) storyRead++;
            }
            var b = Game.DB.Bonus(c);
            if (b != null && b.story != null) { storyAll++; if (Game.BonusRead(c)) storyRead++; }
            foreach (var e in LodgeCityScreen.AllScenes(c.id)) { sceneAll++; if (e.seen) sceneSeen++; }
        }

        /// <summary>The list behind Scenes watched: each bond story and Lodge scene, ticked once seen.</summary>
        void ShowScenesWatched()
        {
            int storyRead, storyAll, sceneSeen, sceneAll;
            CountScenes(out storyRead, out storyAll, out sceneSeen, out sceneAll);
            string gold = "ffd36a", mute = ColorUtility.ToHtmlStringRGB(UI.Mute);
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>Bond stories</b>   <color=#").Append(gold).Append(">").Append(storyRead).Append(" / ").Append(storyAll).Append("</color>\n");
            var bonus = Game.DB.Bonus(c);
            if (bonus != null && bonus.story != null)
                sb.Append(Game.BonusRead(c) ? "<color=#" + gold + ">✓</color>  " : "<color=#" + mute + ">○</color>  ").Append("Bonus story · ").Append(bonus.story.title).Append("\n");
            for (int i = 0; i < c.episodes.Count; i++)
            {
                var ep = c.episodes[i];
                if (ep == null) continue;
                bool read = Game.Save.readStories.Contains(Game.EpisodeKey(c, i));
                sb.Append(read ? "<color=#" + gold + ">✓</color>  " : "<color=#" + mute + ">○</color>  ").Append(ep.title);
                if (!read && !Game.EpisodeUnlocked(c, i)) sb.Append("  <color=#").Append(mute).Append(">(bond ").Append(Game.EpisodeRequirement(i)).Append(")</color>");
                sb.Append("\n");
            }
            var scenes = LodgeCityScreen.AllScenes(c.id);
            if (scenes.Count > 0)
            {
                sb.Append("\n<b>Hearth scenes</b>   <color=#").Append(gold).Append(">").Append(sceneSeen).Append(" / ").Append(sceneAll).Append("</color>\n");
                foreach (var e in scenes)
                    sb.Append(e.seen ? "<color=#" + gold + ">✓</color>  " : "<color=#" + mute + ">○</color>  ").Append(e.name).Append("  <color=#").Append(mute).Append(">").Append(e.place).Append("</color>\n");
            }
            var m = GameRoot.I.Modal(820);
            GameRoot.ModalTitle(m, c.ShortName + ": scenes watched");
            GameRoot.ModalText(m, sb.ToString().TrimEnd(), 26, UI.Ink);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        /// <summary>A gift, given with one tap (Kyle, 29 Dec). Without a treat it leads to the shop.</summary>
        void GiftTile(Gift g, float x, float w, HeroSave h)
        {
            bool treat = g == Gift.Treat, maxed = h.bond >= Game.BondCap(h.id), can = CanGive(g);
            var tile = UI.Image(panel, new Color(0.075f, 0.055f, 0.04f, 0.97f), UI.RoundedSmall, g.ToString()); ResultsUI.At(tile.rectTransform, x, 332, w, 264);
            UI.Trim(tile, can && !maxed ? UI.Gold : UI.SandstoneDark);
            var pic = treat ? AccountScreen.IconFor(ShopItemKind.BondTreat) : UI.GoldIcon;
            var ic = UI.Image(tile.transform, can && !maxed ? Color.white : new Color(0.6f, 0.58f, 0.56f, 1f), pic != null ? pic : UI.Diamond, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
            ResultsUI.At(ic.rectTransform, w * 0.5f - 56, 14, 112, 112);
            ResultsUI.Line(tile.transform, treat ? "Honey Treat" : "Cacao gift", 30, UI.Ink, 10, 128, w - 20, 40, false).fontStyle = FontStyle.Bold;
            ResultsUI.Line(tile.transform, treat ? (Game.Save.treats > 0 ? "You have " + Game.Save.treats : "You have none") : Game.DB.giftCost.ToString("N0") + " beans", 26, UI.Parchment, 10, 166, w - 20, 36, false);
            var tag = UI.Image(tile.transform, maxed ? new Color(0.25f, 0.2f, 0.18f, 1f) : can ? (Color)new Color32(150, 40, 74, 255) : new Color(0.34f, 0.27f, 0.17f, 1f), UI.Pill, "Bond"); tag.raycastTarget = false;
            ResultsUI.At(tag.rectTransform, w * 0.5f - 86, 206, 172, 44);
            ResultsUI.Line(tag.transform, maxed ? "Bond full" : can ? "+" + Bond(g) + " bond" : treat ? "Get some" : "Too few", 26, Color.white, 8, 2, 156, 40, false).fontStyle = FontStyle.Bold;
            UI.Click(tile, () =>
            {
                if (maxed) { GameRoot.I.Toast(c.ShortName + "'s bond is full for now"); return; }
                if (!CanGive(g)) { if (treat) GameRoot.I.Navigate(ScreenId.Shop); else GameRoot.I.Toast("Not enough cacao beans"); return; }
                GiveGift(g);
            });
        }

        void GiveGift(Gift pick)
        {
            bool used, up;
            if (pick == Gift.Treat) up = Shop.UseTreat(c.id, out used);
            else
            {
                var h = Game.Owned(c.id);
                used = h != null && h.bond < Game.BondCap(h.id) && Game.Save.gold >= Game.DB.giftCost;
                up = false;
                if (used) { Game.Save.gold -= Game.DB.giftCost; up = Game.AddBond(c.id, Shop.GiftBond(c.id, false)); Game.Commit(); }
            }
            if (!used) return;
            WeeklyQuests.Count("gift");
            GiftThanks(Bond(pick), up);
            GameRoot.I.RefreshTopBar();
        }

        void GiftThanks(int bond, bool up)
        {
            Rebuild();
            AudioManager.I.Sfx("heart");
            hopT = 0f; hopSize = 55f; driftPx = 0f; reactLeft = 1.8f;   // a big happy hop and the pleased face for a gift
            for (int i = 0; i < 10; i++) SpawnHeart(i, 1.6f);
            Say(c.tapLines != null && c.tapLines.Count > 0 ? c.tapLines[UnityEngine.Random.Range(0, c.tapLines.Count)] : "For me? Thank you!");
            heartNote.text = "+" + bond + " bond";
            if (up) GameRoot.I.Toast(c.displayName + ": bond rose to " + Game.Owned(c.id).bond + "! New stories may be open.");
        }

        void SpawnHeart(int i, float size)
        {
            // owner, 25 Dec: a hero under 18 gets one twinkling gold sparkle per tap or gift, not hearts
            bool sp = UI.TapSparkle(c.id);
            if (sp && i > 0) return;
            float spin = UnityEngine.Random.Range(-70f, 70f);
            var hrt = UI.Image(artRt.parent, UI.TapFxColor(c.id, 1f), UI.TapFx(c.id), sp ? "Sparkle" : "Heart"); hrt.preserveAspect = true;
            var start = new Vector2(UnityEngine.Random.Range(-220f, 220f), 460 + UnityEngine.Random.Range(-80f, 80f));
            hrt.rectTransform.anchorMin = hrt.rectTransform.anchorMax = new Vector2(0.5f, 0);
            hrt.rectTransform.sizeDelta = new Vector2(48, 48) * size * (UI.PopHeart != null ? 1.15f : 1f);
            hrt.rectTransform.anchoredPosition = start;
            float delay = i * 0.08f;
            UI.Tween(1.2f + delay, t =>
            {
                if (hrt == null) return;
                float k = Mathf.Clamp01((t * (1.2f + delay) - delay) / 1.2f);
                hrt.rectTransform.anchoredPosition = start + new Vector2(Mathf.Sin(k * 6 + i) * 20, 200 * k);
                hrt.color = UI.TapFxColor(c.id, k <= 0 ? 0 : 1 - k);
                float tw = sp ? 0.8f + 0.3f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) : 1f;
                hrt.transform.localScale = Vector3.one * (0.6f + 0.7f * UI.EaseOut(k)) * tw;
                if (sp) hrt.transform.localRotation = Quaternion.Euler(0, 0, spin * k);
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
            bool babble = Voice.Speak(c, line, VoiceMood.Happy);   // his recording, or the text blips
            for (int i = 1; i <= line.Length; i++)
            {
                if (bubbleText == null) yield break;
                bubbleText.text = line.Substring(0, i);
                if (Voice.SpeechSounds && !babble && i % 3 == 0) AudioManager.I.Sfx("blip", c.voicePitch);
                yield return new WaitForSecondsRealtime(0.022f);
            }
        }

        public override void Update()
        {
            if (artRt == null) return;
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            float jump = 0f, sqz = 1f, drift = 0f;
            if (hopT >= 0f)
            {
                hopT += dt;
                float k = Mathf.Clamp01(hopSize / 55f);   // small hops squash less
                if (hopT < HopAir)
                {
                    float u = hopT / HopAir;
                    jump = 4f * u * (1f - u) * hopSize;                    // one parabola
                    sqz = 1f + HopStretch * k * Mathf.Sin(u * Mathf.PI);    // taller in the air
                    drift = Mathf.Sin(u * Mathf.PI) * driftPx;              // out toward the tap and back
                }
                else if (hopT < HopAir + HopLand)
                {
                    float r = (hopT - HopAir) / HopLand;
                    sqz = 1f - HopSquash * k * Mathf.Sin(r * Mathf.PI);     // one soft landing squash, no rebound
                }
                else hopT = -1f;
            }
            leanLeft -= dt;
            lean = Mathf.Lerp(lean, leanLeft > 0f ? leanTo : 0f, 1f - Mathf.Exp(-dt * (leanLeft > 0f ? 9f : 5f)));
            float breathe = Mathf.Sin(t * 2.1f) * 0.007f;
            float wide = 1f / Mathf.Sqrt(sqz);   // taller is thinner, shorter is wider
            artRt.localScale = new Vector3(wide * (1f - breathe * 0.5f), sqz * (1f + breathe), 1f);
            artRt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 0.7f) * 0.6f + lean);
            artRt.anchoredPosition = new Vector2(drift, Mathf.Sin(t * 1.3f) * 6f + jump);
            if (reaction != null)
            {
                // a straight swap, no cross-fade (a half-and-half moment shows a double outline)
                reactLeft = Mathf.Max(0f, reactLeft - dt);
                float want = reactLeft > 0f ? 1f : 0f;
                if (reaction.alpha != want) reaction.alpha = want;
                var bt = baseTint; bt.a = want > 0f ? 0.004f : baseTint.a;   // not 0: a fully clear picture stops catching taps
                if (art.color != bt) art.color = bt;
            }
        }

        public override void OnClose()
        {
            if (typing != null && GameRoot.I != null) GameRoot.I.StopCoroutine(typing);
        }
    }
}
