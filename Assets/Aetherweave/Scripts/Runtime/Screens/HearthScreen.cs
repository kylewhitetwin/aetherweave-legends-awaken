using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Hearth (owner, 26 Dec 2026: "The Hearth plan", step 3): three heroes stand by the fire, big and close (HearthDay picks
    /// them: the pinned favourite in the middle, then news, then the day's draw). One greets you, then two trade a line. A
    /// townsperson with news stands at the edge. Tap a hero to talk, spend time or pin him; "All heroes" pulls up the roster
    /// drawer; "Places" lists the places with open scenes and who is there; "Keepsakes" opens their shelf. "Favours" opens the day's three (FavoursUI).
    /// </summary>
    public class HearthScreen : GameScreen
    {
        public override AudioClip MusicClip { get { return Game.DB.LodgeMusic; } }

        class Standing { public CharacterData c; public RectTransform art; public float x, phase; }

        readonly List<Standing> standing = new List<Standing>();
        List<CharacterData> fire;
        RectTransform bubble; Image glow;
        HearthScene player;
        int chat; bool skip;
        float W, H;

        // where each stands, by importance: the middle, the left, the right (share of the screen's width)
        static readonly float[] SpotX = { 0.535f, 0.29f, 0.79f };

        public override void Build()
        {
            standing.Clear(); bubble = null; player = null; chat++;
            W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f;
            HearthDay.Visit();
            fire = HearthDay.ByTheFire();
            Backdrop();
            Citizens.Type who = null; string title = null, news = null;
            if (Hearth.Act2 ? Camp.ExileLine(HearthDay.Roll("town"), out who, out title, out news) : LodgeCityScreen.TownNews(HearthDay.Roll("town"), out who, out title, out news)) Townsperson(who, title, news);
            // the sides first, so the one in the middle stands in front
            for (int i = fire.Count - 1; i >= 0; i--) Stand(fire[i], i);
            for (int i = 0; i < fire.Count; i++) Nameplate(fire[i], SpotX[i] * W);
            Bars();
            if (fire.Count > 0) GameRoot.I.StartCoroutine(Opening(chat));
        }

        void Backdrop()
        {
            int hr = DateTime.Now.Hour;
            bool night = HearthPlaces.At(hr) == HearthPlaces.Time.Night, act2 = Hearth.Act2, lit = false;
            Texture2D art = null;
            foreach (var n in HearthPlaces.HearthArt(act2, night)) { art = Resources.Load<Texture2D>("Hearth/bg_" + n); if (art != null) { lit = n.EndsWith("_night"); break; } }
            if (art != null)
            {
                var holder = UI.Fill(UI.Node("Backdrop", root));
                holder.gameObject.AddComponent<RectMask2D>();
                var raw = UI.Node("Art", holder).gameObject.AddComponent<RawImage>();
                raw.texture = art; raw.raycastTarget = false; raw.color = night && !lit ? new Color(0.6f, 0.62f, 0.8f, 1f) : Color.white;
                UI.Fill(raw.rectTransform);
                var fit = raw.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = art.width / (float)Mathf.Max(1, art.height);
            }
            else UI.Cover(root, act2 ? Game.DB.Background("camp") : InteractRoomScreen.Background(), Color.white);
            // the fire's light on everything, breathing slowly
            glow = UI.Image(root, new Color(1f, 0.6f, 0.25f, 0.28f), UI.Soft, "FireGlow");
            glow.raycastTarget = false;
            UI.Place(glow.rectTransform, new Vector2(0.53f, 0), new Vector2(0.5f, 0.35f), Vector2.zero, new Vector2(W * 0.95f, H * 0.9f));
        }

        /// <summary>A hero by the fire: his home-screen cut-out (in the costume he wears), feet below the screen's edge.</summary>
        void Stand(CharacterData c, int spot)
        {
            var h = Game.Owned(c.id);
            int costume = h != null ? h.costume : 0;
            var portrait = c.GetPortrait(costume);
            var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
            var art = cut != null ? HomeScreen.CutoutArt(root, cut, c.GetTint(costume)) : UI.FadedArt(root, portrait, c.GetTint(costume));
            float size = Mathf.Min(820f, H * 0.78f) * (spot == 0 ? 1f : 0.9f);
            UI.Place(art.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(SpotX[spot] * W, 0), new Vector2(size, size));
            UI.Click(art, () => HeroMenu(c));
            standing.Add(new Standing { c = c, art = art.rectTransform, x = SpotX[spot] * W, phase = spot * 1.9f });
        }

        void Nameplate(CharacterData c, float x)
        {
            var h = Game.Owned(c.id);
            var news = HearthDay.For(c);
            var plate = UI.Image(root, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.Pill, "Plate_" + c.id);
            UI.Trim(plate, HearthDay.Pinned(c) ? UI.GoldBright : UI.SandstoneDark);
            UI.Place(plate.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(x, 104), new Vector2(300, 52));
            UI.Click(plate, () => HeroMenu(c));
            var nm = UI.Text(plate.transform, c.ShortName, 26, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(nm.rectTransform, 24, 0, 84, 2);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 16; nm.resizeTextMaxSize = 26;
            var heart = UI.HeartImage(plate.transform, true); heart.raycastTarget = false;
            UI.Place(heart.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-54, 0), new Vector2(28, 28));
            var bd = UI.Text(plate.transform, (h != null ? h.bond : 1).ToString(), 24, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Place(bd.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(34, 40));
            if (news == HearthDay.News.None) return;
            var tag = UI.Image(plate.transform, UI.Red, UI.Pill, "New"); tag.raycastTarget = false;
            UI.Trim(tag, UI.GoldBright);
            UI.Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(116, 34));
            var tt = UI.Text(tag.transform, HearthDay.Label(news), 20, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(tt.rectTransform, 6, 0, 6, 2);
        }

        void Townsperson(Citizens.Type t, string title, string line)
        {
            var s = Citizens.Full(t.key);
            if (s == null) return;
            float h = H * 0.56f * Mathf.Clamp(t.height / 1.8f, 0.6f, 1.1f), w = h * s.rect.width / Mathf.Max(1f, s.rect.height), x = W * 0.075f;
            var img = UI.Image(root, new Color(0.86f, 0.82f, 0.8f, 1f), s, "Townsperson");   // a step back from the fire
            img.preserveAspect = true;
            UI.Place(img.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(x, 110), new Vector2(w, h));
            UI.Click(img, () => { int id = ++chat; GameRoot.I.StartCoroutine(Alone(id, Citizens.Voice(t), title, line, x)); });
        }

        void Bars()
        {
            var tabs = UI.Node("Tabs", root);
            UI.Place(tabs, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -20), new Vector2(740, 74));
            UI.VLayout(tabs, 0);
            Widgets.HeroTabs(tabs, 2);
            var all = UI.Button(root, "All heroes", Drawer, BtnStyle.Gold, 28);
            UI.Place((RectTransform)all.transform, new Vector2(0.535f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(300, 68));
            var keep = UI.Button(root, "Keepsakes", () => { if (player == null || !player.Playing) KeepsakesUI.Show(); }, BtnStyle.Dark, 28);
            UI.Place((RectTransform)keep.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(36, 20), new Vector2(230, 68));
            // the camp (step 7): its stage, what it needs to grow and the day's basket
            if (Camp.Open)
            {
                var camp = UI.Button(root, "Camp", () => { if (player == null || !player.Playing) CampUI.Show(() => GameRoot.I.RefreshScreen()); }, BtnStyle.Dark, 28);
                UI.Place((RectTransform)camp.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(282, 20), new Vector2(200, 68));
                if (Camp.CanGrow || Camp.BasketWaiting)
                {
                    var cd = UI.Image(camp.transform, UI.Red, UI.Circle, "Waiting"); cd.raycastTarget = false;
                    UI.Place(cd.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -8), new Vector2(26, 26));
                }
            }
            // the favour board (step 5): how many are left today on a red badge
            if (Favours.Today().Count > 0)
            {
                var fav = UI.Button(root, "Favours", () => { if (player == null || !player.Playing) FavoursUI.Board((f, who) => GameRoot.I.StartCoroutine(PlayFavour(f, who))); }, BtnStyle.Dark, 28);
                UI.Place((RectTransform)fav.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-282, 20), new Vector2(230, 68));
                int left = Favours.Left();
                if (left > 0)
                {
                    var dot = UI.Image(fav.transform, UI.Red, UI.Circle, "Left"); dot.raycastTarget = false;
                    UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -8), new Vector2(38, 38));
                    var n = UI.Text(dot.transform, left.ToString(), 22, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(n.rectTransform);
                }
            }
            var places = UI.Button(root, "Places", ShowPlaces, BtnStyle.Dark, 28);
            UI.Place((RectTransform)places.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 20), new Vector2(230, 68));
        }

        public override void Update()
        {
            float t = Time.unscaledTime;
            foreach (var s in standing)
                if (s.art != null) s.art.localScale = new Vector3(1f, 1f + 0.006f * Mathf.Sin(t * 1.7f + s.phase), 1f);   // breathing
            if (glow != null) { var g = glow.color; g.a = 0.26f + 0.04f * Mathf.Sin(t * 2.3f) + 0.02f * Mathf.Sin(t * 5.1f); glow.color = g; }
        }

        // ---------- talk by the fire ----------

        /// <summary>The one in the middle greets you, then the day's banter between two of them.</summary>
        IEnumerator Opening(int id)
        {
            var first = fire[0];
            yield return Say(id, first, first.ShortName, Game.DB.Greeting(first, DateTime.Now.Hour), SpotX[0] * W);
            foreach (var s in HearthDay.Banter(fire))
            {
                var at = standing.Find(x => x.c == s.who);
                yield return Say(id, s.who, s.who.ShortName, s.line, at != null ? at.x : W * 0.5f);
            }
            Hush(id);
        }

        IEnumerator Alone(int id, CharacterData voice, string name, string line, float x) { yield return Say(id, voice, name, line, x); Hush(id); }

        bool Current(int id) { return id == chat && root != null; }

        void Hush(int id) { if (Current(id) && bubble != null) { UnityEngine.Object.Destroy(bubble.gameObject); bubble = null; } }

        /// <summary>One line in a bubble over whoever says it. A tap shows the whole line, then moves on.</summary>
        IEnumerator Say(int id, CharacterData voice, string name, string line, float x)
        {
            // wait while a window covers the fire
            while (Current(id) && (GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen)) yield return null;
            if (!Current(id) || string.IsNullOrEmpty(line)) yield break;
            if (bubble != null) UnityEngine.Object.Destroy(bubble.gameObject);
            const float bw = 640f;
            var img = UI.Image(root, new Color32(255, 248, 234, 240), UI.ParchmentTablet, "Bubble");
            bubble = img.rectTransform;
            UI.Place(bubble, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(Mathf.Clamp(x, bw * 0.5f + 24f, W - bw * 0.5f - 24f), -122f), new Vector2(bw, 124));
            UI.Trim(img, UI.Sandstone);
            UI.BubblePaper(img, 124);
            UI.NameTag(img, name);
            var text = UI.Text(bubble, "", 27, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft, true, FontStyle.Italic);
            UI.Fill(text.rectTransform, 24, 26, 24, 10);
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 18; text.resizeTextMaxSize = 27;
            UI.Click(img, () => skip = true, false);
            skip = false;
            bool spoken = voice != null && Voice.Speak(voice, line, VoiceMood.Happy);   // his recording, or the text blips
            for (int i = 1; i <= line.Length && !skip; i++)
            {
                if (!Current(id) || text == null) yield break;
                text.text = line.Substring(0, i);
                if (Voice.SpeechSounds && !spoken && voice != null && i % 3 == 0) AudioManager.I.Sfx("blip", voice.voicePitch);
                yield return new WaitForSecondsRealtime(0.022f);
            }
            if (!Current(id) || text == null) yield break;
            text.text = line; skip = false;
            for (float t = 0; t < 2.4f + line.Length * 0.025f && !skip; t += Time.unscaledDeltaTime) { if (!Current(id)) yield break; yield return null; }
        }

        // ---------- a hero ----------

        /// <summary>Tap a hero: talk to him (his room: hearts, gifts, stories), spend time, or pin him by the fire.</summary>
        void HeroMenu(CharacterData c)
        {
            if (player != null && player.Playing) return;
            var h = Game.Owned(c.id);
            if (h == null) return;
            var m = GameRoot.I.Modal(620);
            GameRoot.ModalTitle(m, c.displayName);
            int cap = Game.BondCap(h.id);
            var hearts = Widgets.Row(m, 40, 0);
            hearts.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            UI.Hearts(hearts, Mathf.Min(h.bond, cap), cap, 34);
            GameRoot.ModalText(m, Game.BondStage(Mathf.Min(h.bond, cap)), 24, UI.GoldLight);
            var news = HearthDay.For(c);
            UI.Size(UI.Button(m, "Spend time" + (news != HearthDay.News.None ? "  <color=#ffd36a>(new)</color>" : ""), () => { GameRoot.I.CloseModal(); SpendTime(c); }, BtnStyle.Gold, 28), -1, 72);
            UI.Size(UI.Button(m, "Talk", () => { GameRoot.I.CloseModal(); GameRoot.I.Navigate(ScreenId.InteractRoom, c); }, BtnStyle.Dark, 28), -1, 72);
            bool pinned = HearthDay.Pinned(c);
            UI.Size(UI.Button(m, pinned ? "Unpin" : "Pin by the fire", () => { HearthDay.Pin(c, !pinned); GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); }, BtnStyle.Dark, 28), -1, 72);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        void SpendTime(CharacterData c)
        {
            HearthDay.Looked(c);
            HearthScene.ShowInvites(c, () => LodgeCityScreen.InviteOptions(c.id), o => GameRoot.I.StartCoroutine(PlayScene(c, o)), p => GameRoot.I.StartCoroutine(PlayScene(c, p)));
        }

        IEnumerator PlayScene(CharacterData c, LodgeCityScreen.InviteOption o)
        {
            if (player != null && player.Playing) yield break;
            Hush(chat); chat++;   // the talk by the fire stops for the scene
            var p = player = new HearthScene(root);
            var pair = o as LodgeCityScreen.PairOption;
            yield return pair != null ? p.PlayPair(c, pair) : p.Play(c, o);
            // the bond and the news change: draw the Hearth again (unless the player went elsewhere)
            if (p.Finished && root != null && GameRoot.I.CurrentId == ScreenId.Interact) GameRoot.I.Navigate(ScreenId.Interact);
        }

        /// <summary>A favour's scene, with the rewards given as they set off (Favours.Send) and told at the end.</summary>
        IEnumerator PlayFavour(Favours.Favour f, List<CharacterData> who)
        {
            if (player != null && player.Playing) yield break;
            var said = Favours.Send(f, who);
            if (said == null) yield break;
            Hush(chat); chat++;
            var p = player = new HearthScene(root);
            yield return p.PlayFavour(who[0], who.Count > 1 ? who[1] : null, f.place, f.title, Favours.Scene(f, who));
            int extra = Favours.Answer(f, p.Answer);
            AudioManager.I.Sfx("heart");
            GameRoot.I.Toast(said + (extra > 0 ? "  ·  +" + extra + " beans" : ""));
            if (root != null && GameRoot.I.CurrentId == ScreenId.Interact) GameRoot.I.Navigate(ScreenId.Interact);
        }

        public override void OnKey(KeyCode k)
        {
            if (player != null && player.Playing && (k == KeyCode.Space || k == KeyCode.Return || k == KeyCode.E)) player.Advance();
        }

        // ---------- the roster drawer ----------

        /// <summary>Every hero, pulled up from the bottom to half the screen: news first, then the closest bond. Tap outside to close.</summary>
        void Drawer()
        {
            if (player != null && player.Playing) return;
            var o = GameRoot.I.Popup();
            float pw = o.rect.width > 300f ? o.rect.width : 1920f, ph = (o.rect.height > 300f ? o.rect.height : 1080f) * 0.5f;
            var panel = UI.Panel(o, new Color32(30, 22, 17, 250));
            panel.raycastTarget = true;   // a tap between the cards doesn't close it
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, ph); rt.anchoredPosition = new Vector2(0, -ph);
            UI.Tween(0.22f, t => { if (rt != null) rt.anchoredPosition = new Vector2(0, -ph * (1f - UI.EaseOut(t))); });
            var head = UI.Node("Head", panel.transform);
            head.anchorMin = new Vector2(0, 1); head.anchorMax = new Vector2(1, 1); head.pivot = new Vector2(0.5f, 1);
            head.offsetMin = new Vector2(36, -82); head.offsetMax = new Vector2(-36, -18);
            var hl = UI.HLayout(head, 16); hl.childForceExpandHeight = true;
            UI.Size(Widgets.HeartPool(head, 60), 0, 60, 1);
            UI.Size(UI.Button(head, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 24), 190, 60);
            var body = UI.Fill(UI.Node("Body", panel.transform), 20, 90, 20, 14);
            var content = UI.Scroll(body, 0, 12);
            UI.AddScrollBar(content);
            var roster = HearthDay.Roster();
            const float cw = 150f, ch = 186f;
            var grid = Widgets.GridOf(content, new Vector2(cw, ch), roster.Count, pw - 130f);
            foreach (var c in roster)
            {
                var hero = c;
                var card = MiniCards.Make(grid, c, cw, ch, false, true, HearthDay.Label(HearthDay.For(c)));
                UI.Click(card, () => { GameRoot.I.CloseModal(); HeroMenu(hero); });
            }
        }

        // ---------- places ----------

        class AtPlace { public string place; public List<KeyValuePair<CharacterData, LodgeCityScreen.InviteOption>> scenes = new List<KeyValuePair<CharacterData, LodgeCityScreen.InviteOption>>(); }

        /// <summary>Every place where one of your heroes has a scene open, in the order they come up.</summary>
        static List<AtPlace> OpenPlaces()
        {
            var list = new List<AtPlace>();
            foreach (var c in HearthDay.Roster())
                foreach (var o in LodgeCityScreen.InviteOptions(c.id, false))
                {
                    if (!string.IsNullOrEmpty(o.why)) continue;
                    var p = list.Find(x => x.place == o.place);
                    if (p == null) list.Add(p = new AtPlace { place = o.place });
                    p.scenes.Add(new KeyValuePair<CharacterData, LodgeCityScreen.InviteOption>(c, o));
                }
            list.Sort((a, b) => a.scenes.Count != b.scenes.Count ? b.scenes.Count - a.scenes.Count : string.CompareOrdinal(a.place, b.place));
            return list;
        }

        /// <summary>Who is at a place, in a few names.</summary>
        static string Names(AtPlace p)
        {
            var names = new List<string>();
            foreach (var s in p.scenes) if (!names.Contains(s.Key.ShortName)) names.Add(s.Key.ShortName);
            if (names.Count <= 4) return string.Join(", ", names.ToArray());
            return string.Join(", ", names.GetRange(0, 3).ToArray()) + " and " + (names.Count - 3) + " more";
        }

        void ShowPlaces()
        {
            if (player != null && player.Playing) return;
            var m = GameRoot.I.Modal(780);
            GameRoot.ModalTitle(m, "Places");
            var places = LodgeCityScreen.InviteSpentToday ? null : OpenPlaces();
            if (places == null) GameRoot.ModalText(m, "You've already spent time with someone today. Come back tomorrow.", 22, UI.Mute);
            else if (places.Count == 0) GameRoot.ModalText(m, "No scenes are open yet.", 22, UI.Mute);
            else
            {
                var list = HearthScene.ListIn(m, places.Count);
                foreach (var p in places)
                {
                    var at = p;
                    UI.Size(UI.Button(list, p.place + HearthScene.Small(Names(p)), () => { GameRoot.I.CloseModal(); ShowPlace(at); }, BtnStyle.Gold, 24), -1, 78);
                }
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        void ShowPlace(AtPlace p)
        {
            var m = GameRoot.I.Modal(780);
            GameRoot.ModalTitle(m, p.place);
            var list = HearthScene.ListIn(m, p.scenes.Count);
            foreach (var s in p.scenes)
            {
                var c = s.Key;
                HearthScene.SceneButton(list, s.Value, c.ShortName, o =>
                {
                    // the list was made without the scenes' text: fetch it now
                    var full = LodgeCityScreen.InviteOptions(c.id).Find(x => x.outing == o.outing);
                    if (full != null) GameRoot.I.StartCoroutine(PlayScene(c, full));
                });
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Back", () => { GameRoot.I.CloseModal(); ShowPlaces(); }, BtnStyle.Dark), 200, 60);
        }
    }
}
