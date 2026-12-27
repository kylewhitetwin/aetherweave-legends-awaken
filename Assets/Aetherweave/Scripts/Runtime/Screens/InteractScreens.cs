using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Hearth (was the lodge): pick a hero to visit.</summary>
    public class InteractScreen : GameScreen
    {
        public override AudioClip MusicClip { get { return Game.DB.LodgeMusic; } }
        public override void Build()
        {
            var bg = UI.Cover(root, InteractRoomScreen.Background(), new Color(0.35f, 0.3f, 0.32f, 1f));
            var content = UI.Scroll(root, 16, 36);
            int left = Game.PetsLeftAll();
            Widgets.HeroTabs(content, 2);
            Widgets.HeartPool(content);
            // the heart pool above already shows today's hearts
            var note = UI.Text(content, left > 0 ? "Pick a hero to visit. Tap them for hearts (bond), or give them a gift." : "Every heart is given for today. Gifts still work. Come back tomorrow for more hearts!", 22, UI.Ink);
            UI.Size(note, -1, 40);
            var owned = Game.OwnedCharacters();
            owned.Sort((a, b) =>
            {
                int pa = Game.PetsLeft(a.id), pb = Game.PetsLeft(b.id);
                if ((pa > 0) != (pb > 0)) return pa > 0 ? -1 : 1;
                return string.Compare(a.displayName, b.displayName, StringComparison.Ordinal);   // List.Sort isn't stable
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
    public partial class InteractRoomScreen : GameScreen
    {
        public override AudioClip MusicClip { get { return Game.DB.LodgeMusic; } }
        readonly CharacterData c;
        RawImage art;
        RectTransform artRt;
        Text bubbleText, heartNote;
        RectTransform heartsRow, poolHolder;
        Image bondFill;
        Text bondText;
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
            UI.Cover(root, Background(), Color.white);
            var warm = UI.Image(root, Color.white, UI.White, "Warm");
            UI.Fill(warm.rectTransform);
            var g = warm.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.1f, 0.05f, 0.02f, 0.05f); g.bottom = new Color(0.1f, 0.04f, 0.02f, 0.55f);

            var area = UI.Node("Hero", root);
            area.anchorMin = new Vector2(0, 0); area.anchorMax = new Vector2(0.66f, 1);
            area.offsetMin = Vector2.zero; area.offsetMax = Vector2.zero;
            var glow = UI.Image(area, new Color(1f, 0.75f, 0.45f, 0.35f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(980, 900));
            // the home screen's cut-out (only he moves) when there is one, else the faded portrait
            var portrait = c.GetPortrait(h.costume);
            var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
            art = cut != null ? HomeScreen.CutoutArt(area, cut, c.GetTint(h.costume)) : UI.FadedArt(area, portrait, c.GetTint(h.costume));
            artRt = art.rectTransform;
            baseTint = art.color;
            UI.Place(artRt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(840, 840));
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
            Say(Game.DB.Greeting(c, DateTime.Now.Hour));
            RefreshHearts();
        }

        void BuildPanel(HeroSave h)
        {
            var panel = UI.Panel(root, new Color32(30, 18, 14, 225));
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 0.5f);
            // owner, 23 Dec: the panel starts under the currency pill (Layout Beta), so the Lodge and arrow buttons aren't covered
            rt.offsetMin = new Vector2(-630, 30); rt.offsetMax = new Vector2(-30, -30 - GameRoot.PillClear);
            UI.VLayout(panel, 9, 26);   // a touch tighter (25 Dec) to make room for Scenes watched

            var top = Widgets.Row(panel.transform, 56, 10);
            UI.Size(UI.Button(top, "‹ Hearth", () => GameRoot.I.Navigate(ScreenId.Interact), BtnStyle.Dark, 22), 160, 52);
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
            var hint = UI.Text(panel.transform, "Tap " + c.ShortName + " for a heart: +" + Game.DB.interactBondPerTap + " bond, up to " + Game.DB.interactTapsPerDay + " a day.", 20, UI.Mute);
            UI.Size(hint, -1, 30);

            ScenesWatched(panel.transform);
            GiftsPanel(panel.transform, h);
            int unread = Game.Unread(c);
            var sb = UI.Button(panel.transform, unread > 0 ? "Read stories  (" + unread + " new)" : "Stories", () => { HeroDetailScreen.StartTab = 3; GameRoot.I.Navigate(ScreenId.HeroDetail, c); }, BtnStyle.Dark, 24);
            UI.Size(sb, -1, 60);
            // the Hearth (owner, 26 Dec): Spend time plays one of his outing scenes here (HearthScene), once a day
            var opts = LodgeCityScreen.InviteOptions(c.id);
            bool open = !LodgeCityScreen.InviteSpentToday && opts.Exists(o => string.IsNullOrEmpty(o.why));
            bool fresh = open && opts.Exists(o => string.IsNullOrEmpty(o.why) && !o.seen);
            var spend = UI.Button(panel.transform, "Spend time" + (fresh ? "  <color=#ffd36a>(new)</color>" : ""), SpendTime, open ? BtnStyle.Gold : BtnStyle.Dark, 24);
            UI.Size(spend, -1, 60);
            // the 3D Lodge (beta), behind the switch (Hearth.Lodge3DEnabled; retired for 1.0): walk the palace of Tonatitlan
            if (Hearth.Lodge3DEnabled)
            {
                var city = UI.Button(panel.transform, "3D Lodge (Beta)", () => GameRoot.I.Navigate(ScreenId.Lodge3D, c), BtnStyle.Dark, 22);
                UI.Size(city, -1, 52);
            }
            // the 2D city prototype (owner, 24 Dec): the palace courtyard, top-down; hidden for 1.0 (Hearth.City2DEnabled, owner 26 Dec)
            if (Hearth.City2DEnabled)
            {
                var city2 = UI.Button(panel.transform, "2D City (prototype)", () => GameRoot.I.Navigate(ScreenId.Lodge2D), BtnStyle.Dark, 22);
                UI.Size(city2, -1, 52);
            }
        }

        HearthScene player;

        /// <summary>Spend time: pick a place he has scenes for (story locks and bond as ever; hours and routines are dropped), then the scene plays here.</summary>
        void SpendTime()
        {
            if (player != null && player.Playing) return;
            HearthScene.ShowInvites(c, () => LodgeCityScreen.InviteOptions(c.id), o => GameRoot.I.StartCoroutine(PlayScene(o)));
        }

        IEnumerator PlayScene(LodgeCityScreen.InviteOption o)
        {
            if (player == null) player = new HearthScene(root);
            yield return player.Play(c, o);
            // the bond, Scenes watched and the button change: draw the room again (unless the player went elsewhere)
            if (player.Finished && GameRoot.I.CurrentId == ScreenId.InteractRoom && root != null) GameRoot.I.Navigate(ScreenId.InteractRoom, c);
        }

        public override void OnKey(KeyCode k)
        {
            if (player != null && player.Playing && (k == KeyCode.Space || k == KeyCode.Return || k == KeyCode.E)) player.Advance();
        }

        void RefreshHearts()
        {
            var h = Game.Owned(c.id);
            if (h == null || heartsRow == null) return;
            UI.Clear(heartsRow);
            int cap = Game.BondCap(h.id);
            UI.Hearts(heartsRow, Mathf.Min(h.bond, cap), cap, 36);
            bondFill.fillAmount = h.bond >= cap ? 1 : h.bondPoints / (float)Game.BondNeed(h.bond);
            string why = Game.BondCapReason(h.id);
            bondText.text = h.bond >= Game.MaxBond ? "Bond 10. " + c.ShortName + " trusts you completely."
                : h.bond >= cap ? "Bond " + h.bond + ". " + (why != "" ? why : c.ShortName + " trusts you.")
                : h.bondPoints + " / " + Game.BondNeed(h.bond) + " to Bond " + (h.bond + 1);
            // take the old bar out at once (Destroy waits for the end of the frame)
            for (int i = poolHolder.childCount - 1; i >= 0; i--) { var old = poolHolder.GetChild(i).gameObject; old.SetActive(false); old.transform.SetParent(null, false); UnityEngine.Object.Destroy(old); }
            Widgets.HeartPool(poolHolder, 56);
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
                heartNote.text = "+" + Game.DB.interactBondPerTap + " bond";
                if (bondUp) { AudioManager.I.Sfx("buff"); GameRoot.I.Toast(c.displayName + ": bond rose to " + Game.Owned(c.id).bond + "! New stories may be open."); }
                RefreshHearts();
            }
            else
            {
                AudioManager.I.Sfx("click");
                SpawnHeart(0, 0.8f);
                heartNote.text = Game.HeartsLeftToday() <= 0 ? "All " + Game.DB.interactDailyTotal + " of today's hearts are given. Come back tomorrow!" : c.ShortName + " has had all " + Game.DB.interactTapsPerDay + " hearts today. Visit someone else!";
            }
        }

        // ---------- gifts ----------

        enum Gift { Treat, Gold }   // Wild Tonics are EXP only
        [AutoStaticsCleanup] static Gift pick = Gift.Treat;   // the picked gift, kept between heroes

        static int Have(Gift g) { return g == Gift.Treat ? Game.Save.treats : Game.Save.gold; }
        static bool CanGive(Gift g) { return g == Gift.Gold ? Game.Save.gold >= Game.DB.giftCost : Have(g) > 0; }
        int Bond(Gift g) { return Shop.GiftBond(c.id, g == Gift.Treat); }

        /// <summary>The Gifts panel: Honey Treat and a gold gift (count or cost, bond it gives), then Give Gift.</summary>
        /// <summary>
        /// Owner, 25 Dec: how much of this hero's story you've seen: his bond stories (and bonus story) read, plus his Lodge
        /// outing scenes watched to the end. Every scene he has counts, even ones still locked, so 100% means all of it; the
        /// bathhouse and your room never count for a hero under 18. Tap for the list.
        /// </summary>
        void ScenesWatched(Transform parent)
        {
            int storyRead, storyAll, sceneSeen, sceneAll;
            CountScenes(out storyRead, out storyAll, out sceneSeen, out sceneAll);
            int all = storyAll + sceneAll, seen = storyRead + sceneSeen;
            if (all == 0) return;
            float pct = (float)seen / all;
            bool done = seen >= all;
            var box = UI.Panel(parent, new Color32(22, 14, 10, 235), false);
            UI.Trim(box, done ? UI.GoldBright : UI.Sandstone, true);
            UI.Size(box, -1, 62);
            var lab = UI.Text(box.transform, (done ? "<color=#ffd36a>✓</color>  " : "") + "Scenes watched", 23, done ? UI.GoldBright : UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            lab.rectTransform.anchorMin = new Vector2(0, 0.42f); lab.rectTransform.anchorMax = new Vector2(0.6f, 1f);
            lab.rectTransform.offsetMin = new Vector2(18, 0); lab.rectTransform.offsetMax = new Vector2(0, -4);
            var num = UI.Text(box.transform, seen + " / " + all + "  ·  <b>" + Mathf.RoundToInt(pct * 100) + "%</b>", 23, done ? UI.GoldBright : UI.GoldLight, TextAnchor.MiddleRight);
            num.rectTransform.anchorMin = new Vector2(0.5f, 0.42f); num.rectTransform.anchorMax = new Vector2(1f, 1f);
            num.rectTransform.offsetMin = Vector2.zero; num.rectTransform.offsetMax = new Vector2(-18, -4);
            var track = UI.Image(box.transform, new Color(0.2f, 0.15f, 0.12f, 1f), UI.Pill, "Track");
            track.rectTransform.anchorMin = new Vector2(0, 0); track.rectTransform.anchorMax = new Vector2(1, 0);
            track.rectTransform.pivot = new Vector2(0.5f, 0);
            track.rectTransform.offsetMin = new Vector2(18, 10); track.rectTransform.offsetMax = new Vector2(-18, 19);
            var fill = UI.Image(track.transform, UI.GoldBright, UI.Pill, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.02f, pct), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            fill.enabled = seen > 0;
            box.raycastTarget = true;
            UI.Click(box, ShowScenesWatched);
        }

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
            GameRoot.ModalText(m, sb.ToString().TrimEnd(), 22, UI.Ink);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        void GiftsPanel(Transform parent, HeroSave h)
        {
            var gt = UI.Text(parent, "Gifts", 28, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(gt, -1, 36);
            var row = Widgets.Row(parent, 130, 14);
            GiftTile(row, Gift.Treat);
            GiftTile(row, Gift.Gold);
            bool maxed = h.bond >= Game.BondCap(h.id), can = CanGive(pick);
            string label = maxed ? "Max bond" : can ? "Give Gift" : pick == Gift.Gold ? "Not enough beans" : "Get Honey Treats in the Shop";
            var give = UI.Button(parent, label, () =>
            {
                if (!CanGive(pick)) { if (pick != Gift.Gold) GameRoot.I.Navigate(ScreenId.Shop); return; }
                GiveGift();
            }, can && !maxed ? BtnStyle.Teal : BtnStyle.Dark, 26);
            UI.Size(give, -1, 62);
            give.interactable = !maxed && (can || pick != Gift.Gold);
        }

        void GiftTile(Transform row, Gift g)
        {
            bool picked = pick == g;
            var tile = UI.Image(row, picked ? new Color32(30, 60, 56, 255) : new Color32(26, 21, 18, 255), UI.RoundedSmall, g.ToString());
            UI.Size(tile, 265, 130);
            UI.Trim(tile, picked ? (Color)new Color32(46, 211, 198, 255) : UI.SandstoneDark);   // the picked gift glows aether
            var icon = g == Gift.Treat ? AccountScreen.IconFor(ShopItemKind.BondTreat) : UI.GoldIcon;
            var ic = UI.Image(tile.transform, Color.white, icon != null ? icon : UI.Diamond, "Icon"); ic.preserveAspect = true;
            UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(64, 64));
            string name = g == Gift.Treat ? "Honey Treat" : "Cacao gift";
            string amount = g == Gift.Gold ? Game.DB.giftCost.ToString("N0") + " beans" : "×" + Have(g);
            var t = UI.Text(tile.transform, name + "\n<size=18><color=#cbb99e>" + amount + "  ·  +" + Bond(g) + "</color></size>", 20, UI.Ink, TextAnchor.LowerCenter, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, 4, 74, 4, 8);
            UI.Click(tile, () => { pick = g; Rebuild(); });
        }

        void GiveGift()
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
