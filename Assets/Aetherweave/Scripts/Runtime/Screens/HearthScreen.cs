using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Hearth (owner, 26 Dec 2026: "The Hearth plan", step 3): three heroes stand by the fire, big and close (HearthDay picks
    /// them: the pinned favourite in the middle, then news, then the day's draw). One greets you, then two trade a line. Tap a hero to talk, spend time or pin him; "All heroes" pulls up the roster
    /// drawer; "Places" lists the places with open scenes and who is there; "Keepsakes" opens their shelf.
    /// Kyle, 26 Dec: swipe (or the arrows) to look another way, in the plaza (Act 1) or the camp (Act 2). On the left a pair stand
    /// talking (HearthDay.PairHere; tap them for their scenes); on the right are the people with the day's favours, and a townsperson with news at the edge. "Favours"
    /// looks that way, and there it opens the whole list.
    /// </summary>
    public partial class HearthScreen : GameScreen
    {
        public override AudioClip MusicClip { get { return HearthCity.On ? HearthSounds.Music("The Plaza") : Game.DB.LodgeMusic; } }
        public override AudioClip PlaceSound { get { return HearthCity.On ? HearthSounds.Place("The Plaza") : null; } }

        class Standing { public CharacterData c; public RectTransform art; public float x, phase; }

        readonly List<Standing> standing = new List<Standing>();
        List<CharacterData> fire;
        RectTransform bubble; Image glow;
        HearthScene player;
        int chat; bool skip;
        RectTransform strip; readonly List<HearthPlaces.View> views = new List<HearthPlaces.View>(); int at; float slide = 1f, fromX;
        readonly HashSet<HearthPlaces.View> heard = new HashSet<HearthPlaces.View>();
        List<CharacterData> pair; GameObject arrowL, arrowR;
        Color tone = Color.white;   // a little of the view's light, for the people standing in it
        /// <summary>The view to come back to when the Hearth is drawn again after a scene or a favour (once).</summary>
        [AutoStaticsCleanup] static HearthPlaces.View? back;
        float W, H;

        HearthFit.Spot[] spots;   // where each by the fire stands, in fire's order (the middle, the left, the right)

        public override void Build()
        {
            standing.Clear(); bubble = null; player = null; chat++;
            W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f;
            HearthDay.Visit();
            fire = HearthDay.ByTheFire();
            pair = HearthDay.PairHere(fire);
            views.Clear(); heard.Clear();
            if (pair != null) views.Add(HearthPlaces.View.Pair);
            views.Add(HearthPlaces.View.Middle);
            if (Favours.Here().Count > 0 && !HearthCity.On) views.Add(HearthPlaces.View.Favours);
            at = views.IndexOf(back.HasValue && views.Contains(back.Value) ? back.Value : HearthPlaces.View.Middle); back = null; slide = 1f;
            // the views side by side on one strip that slides
            strip = UI.Node("Views", root);
            UI.Place(strip, Vector2.zero, Vector2.zero, new Vector2(-at * W, 0), new Vector2(views.Count * W, H));
            var swipe = strip.gameObject.AddComponent<SwipeNav>();
            swipe.onNext = () => Look(at + 1); swipe.onPrev = () => Look(at - 1);
            for (int i = 0; i < views.Count; i++)
            {
                var v = UI.Node("View_" + views[i], strip);
                UI.Place(v, Vector2.zero, Vector2.zero, new Vector2(i * W, 0), new Vector2(W, H));
                v.gameObject.AddComponent<RectMask2D>();
                Backdrop(v, views[i]);
                if (views[i] == HearthPlaces.View.Middle) Middle(v); else if (views[i] == HearthPlaces.View.Pair) PairView(v); else FavourView(v);
            }
            Bars();
            Arrows();
            GameRoot.I.StartCoroutine(Arrive(chat));
        }

        /// <summary>Three heroes, big and close, each with room for his own width (HearthFit).</summary>
        void Middle(RectTransform view)
        {
            var row = fire.Count >= 3 ? new[] { 1, 0, 2 } : fire.Count == 2 ? new[] { 1, 0 } : new[] { 0 };   // left to right
            spots = new HearthFit.Spot[fire.Count];
            if (fire.Count == 0) return;
            var names = new List<string>(); var scale = new List<float>();
            foreach (var i in row)
            {
                var h = Game.Owned(fire[i].id);
                var p = fire[i].GetPortrait(h != null ? h.costume : 0);
                names.Add(p != null ? p.name : null); scale.Add(i == 0 ? 1f : 0.94f);
            }
            var at = HearthFit.Row(names, scale, 24f, W - 24f, Mathf.Min(820f, H * 0.78f), 520f);
            for (int k = 0; k < row.Length; k++) spots[row[k]] = at[k];
            // the sides first, so the one in the middle stands in front
            for (int i = fire.Count - 1; i >= 0; i--) Stand(view, fire[i], i);
            for (int i = 0; i < fire.Count; i++) Nameplate(view, fire[i], spots[i].body);
        }

        // ---------- looking around ----------

        void Look(int to)
        {
            if (to < 0 || to >= views.Count || to == at || slide < 1f || (player != null && player.Playing)) return;
            fromX = strip.anchoredPosition.x; at = to; slide = 0f;
            Hush(chat); chat++;
            Arrows();
            AudioManager.I.Sfx("page");
            GameRoot.I.StartCoroutine(Arrive(chat));
        }

        /// <summary>The first look at each view: the greeting and the day's banter by the fire, or the pair's talk.</summary>
        IEnumerator Arrive(int id)
        {
            var v = views[at];
            if (heard.Contains(v)) yield break;
            while (Current(id) && slide < 1f) yield return null;
            if (!Current(id)) yield break;
            heard.Add(v);
            if (v == HearthPlaces.View.Middle && fire.Count > 0) yield return Opening(id);
            else if (v == HearthPlaces.View.Pair)
            {
                yield return new WaitForSecondsRealtime(0.4f);
                foreach (var s in HearthDay.Banter(pair)) yield return Say(id, s.who, s.who.ShortName, s.line, W * (s.who == pair[0] ? PairX[0] : PairX[1]));
                Hush(id);
            }
        }

        /// <summary>An arrow at each side with somewhere to look, the name of what's there, and a red badge when something waits.</summary>
        void Arrows()
        {
            if (arrowL != null) UnityEngine.Object.Destroy(arrowL);
            if (arrowR != null) UnityEngine.Object.Destroy(arrowR);
            arrowL = at > 0 ? Arrow(-1) : null;
            arrowR = at < views.Count - 1 ? Arrow(1) : null;
        }

        GameObject Arrow(int dir)
        {
            var v = views[at + dir];
            var side = new Vector2(dir < 0 ? 0f : 1f, 1f);
            var holder = UI.Node("Arrow", root);
            UI.Place(holder, side, side, new Vector2(dir < 0 ? 18 : -18, -258), new Vector2(170, 170));   // under the talk bubble, above whoever stands at the edge
            var b = UI.Button(holder, dir < 0 ? "‹" : "›", () => Look(at + dir), BtnStyle.Dark, 50);
            UI.Place((RectTransform)b.transform, new Vector2(side.x, 1), new Vector2(side.x, 1), Vector2.zero, new Vector2(112, 112));
            var name = UI.Text(holder, HearthPlaces.ViewName(Hearth.Act2, v), 24, UI.Parchment, dir < 0 ? TextAnchor.UpperLeft : TextAnchor.UpperRight, false, FontStyle.Bold);
            UI.Shadow(name, 3); name.raycastTarget = false;
            UI.Place(name.rectTransform, new Vector2(side.x, 1), new Vector2(side.x, 1), new Vector2(0, -118), new Vector2(260, 38));
            int waits = v == HearthPlaces.View.Favours ? Waiting() : v == HearthPlaces.View.Pair && HearthDay.PairNews(pair[0], pair[1]) ? 1 : 0;
            if (waits > 0) Badge(b.transform, waits);
            return holder.gameObject;
        }

        static int Waiting() { return Favours.Here().FindAll(f => !Favours.Done(f)).Count; }

        static void Badge(Transform on, int n)
        {
            var dot = UI.Image(on, UI.Red, UI.Circle, "Left"); dot.raycastTarget = false;
            UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -8), new Vector2(38, 38));
            var t = UI.Text(dot.transform, n.ToString(), 22, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(t.rectTransform);
        }

        /// <summary>Draws the Hearth again, still looking the same way (unless the player went elsewhere).</summary>
        void Redraw()
        {
            if (root == null || GameRoot.I.CurrentId != ScreenId.Interact) return;
            back = views[at];
            GameRoot.I.Navigate(ScreenId.Interact);
        }

        // ---------- the pair, and the people who need something ----------

        /// <summary>How tall the tallest may stand: his head stays below the talk bubble.</summary>
        float Room { get { return H - 396f; } }

        static readonly float[] PairX = { 0.36f, 0.68f };

        /// <summary>Two heroes face to face, at their true heights. Tapping either opens their scenes together.</summary>
        void PairView(RectTransform view)
        {
            for (int i = 0; i < 2; i++)
            {
                var c = pair[i]; var other = pair[1 - i];
                var h = Game.Owned(c.id);
                int costume = h != null ? h.costume : 0;
                Figure(view, SideArt.Get(c, false, i == 0) ?? c.FullBody(Emotion.Neutral) ?? c.GetPortrait(costume), W * PairX[i], Room * HearthScene.Beside(c, other), Color.white, () => PairMenu(c));
            }
            for (int i = 0; i < 2; i++) Nameplate(view, pair[i], W * PairX[i]);
            if (!Together()) return;
            var b = UI.Button(view, "Together" + (HearthDay.PairNews(pair[0], pair[1]) ? "  (new)" : ""), () => PairMenu(pair[0]), BtnStyle.Gold, 28);
            UI.Place((RectTransform)b.transform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(W * (PairX[0] + PairX[1]) * 0.5f, 132), new Vector2(250, 100));
        }

        bool Together() { return LodgeCityScreen.PairOptions(pair[0].id, false).Exists(o => o.partner == pair[1].id); }

        void PairMenu(CharacterData c)
        {
            if (player != null && player.Playing) return;
            if (!Together()) { HeroMenu(c); return; }
            var a = pair[0]; var b = pair[1];
            var m = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(m, a.ShortName + " and " + b.ShortName);
            foreach (var o in LodgeCityScreen.PairOptions(a.id).FindAll(x => x.partner == b.id)) HearthScene.SceneButton(m, o, null, x => GameRoot.I.StartCoroutine(PlayScene(a, x)));
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        /// <summary>The day's favours: whoever asks stands here, in the middle, with a mark over the name until it's done; a
        /// townsperson with news stands at the right edge (Kyle, 28 Dec: moved from the fire, where the heroes need the room).</summary>
        void FavourView(RectTransform view)
        {
            var list = Favours.Here();
            Citizens.Type who = null; string title = null, news = null;
            if (Hearth.Act2 ? Camp.ExileLine(HearthDay.Roll("town"), out who, out title, out news) : LodgeCityScreen.TownNews(HearthDay.Roll("town"), out who, out title, out news)) Townsperson(view, who, title, news);
            for (int i = 0; i < list.Count; i++)
            {
                var f = list[i];
                float x = W * (list.Count == 1 ? 0.5f : 0.36f + 0.26f * i / (list.Count - 1));
                bool done = Favours.Done(f);
                Sprite s = null; float tall = 1.75f;
                var hero = string.IsNullOrEmpty(f.hero) ? null : Game.DB.Character(f.hero);
                if (hero != null) { s = hero.FullBody(Emotion.Neutral) ?? SideArt.Get(hero, false, i == 0) ?? hero.GetPortrait(0); float cm = HearthScene.Tall(hero); if (cm > 0) tall = cm / 100f; }
                else { var t = Favours.Look(StoryPlayer.NpcKey(f.asker)); if (t != null) { s = Citizens.Full(t.key); tall = t.height; } }
                Action ask = () => { if (!done && (player == null || !player.Playing)) FavoursUI.Ask(f, Send, false); };
                if (s != null) Figure(view, s, x, Room * Mathf.Clamp(tall / 1.9f, 0.6f, 1f), done ? new Color(0.72f, 0.7f, 0.74f, 1f) : Color.white, ask);
                AskerPlate(view, (done ? "<color=#ffd36a>✓</color>  " : "") + Favours.AskerName(f), x, done ? null : "Needs you", ask);
            }
        }

        void Send(Favours.Favour f, List<CharacterData> who) { GameRoot.I.StartCoroutine(PlayFavour(f, who)); }

        /// <summary>Somebody standing in a view, feet behind the nameplates.</summary>
        void Figure(RectTransform view, Sprite s, float x, float h, Color tint, Action onClick)
        {
            if (s == null) return;
            var img = UI.Image(view, tint * tone, s, "Figure"); img.preserveAspect = true;
            UI.Place(img.rectTransform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(x, 136), new Vector2(h * s.rect.width / Mathf.Max(1f, s.rect.height), h));
            UI.Click(img, onClick);
            standing.Add(new Standing { art = img.rectTransform, x = x, phase = x * 0.01f });
        }

        void AskerPlate(RectTransform view, string name, float x, string tag, Action onClick)
        {
            var plate = UI.Image(view, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.Pill, "Plate");
            UI.Trim(plate, tag != null ? UI.GoldBright : UI.SandstoneDark);
            UI.Place(plate.rectTransform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(x, 128), new Vector2(340, 60));
            UI.Click(plate, onClick);
            var nm = UI.Text(plate.transform, name, 26, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(nm.rectTransform, 20, 0, 20, 2);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 16; nm.resizeTextMaxSize = 26;
            if (tag != null) Tag(plate.transform, tag);
        }

        static void Tag(Transform plate, string label)
        {
            var tag = UI.Image(plate, UI.Red, UI.Pill, "New"); tag.raycastTarget = false;
            UI.Trim(tag, UI.GoldBright);
            UI.Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(116, 34));
            var tt = UI.Text(tag.transform, label, 20, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(tt.rectTransform, 6, 0, 6, 2);
        }

        void Backdrop(RectTransform view, HearthPlaces.View v)
        {
            bool act2 = Hearth.Act2;
            var now = HearthCity.Time;
            var catcher = UI.Image(view, new Color(0, 0, 0, 0), UI.White, "Swipe"); catcher.raycastTarget = true; UI.Fill(catcher.rectTransform);
            Texture2D art = null; Color light; tone = Color.white;
            foreach (var n in HearthPlaces.ViewArt(act2, v, now, out light)) { art = Resources.Load<Texture2D>("Hearth/bg_" + n); if (art != null) break; }
            if (art != null)
            {
                var holder = UI.Fill(UI.Node("Backdrop", view));
                holder.gameObject.AddComponent<RectMask2D>();
                var raw = UI.Node("Art", holder).gameObject.AddComponent<RawImage>();
                raw.texture = art; raw.raycastTarget = false; raw.color = light; tone = Color.Lerp(Color.white, light, 0.35f);
                UI.Fill(raw.rectTransform);
                var fit = raw.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = art.width / (float)Mathf.Max(1, art.height);
            }
            else UI.Cover(view, act2 ? Game.DB.Background("camp") : InteractRoomScreen.Background(), Color.white);
            // the fire's light on everything, breathing slowly
            if (v != HearthPlaces.View.Middle || (!act2 && (now == HearthPlaces.Time.Day || now == HearthPlaces.Time.Dawn))) return;
            glow = UI.Image(view, new Color(1f, 0.6f, 0.25f, 0.28f), UI.Soft, "FireGlow");
            glow.raycastTarget = false;
            UI.Place(glow.rectTransform, new Vector2(act2 ? 0.53f : 0.38f, 0), new Vector2(0.5f, 0.35f), Vector2.zero, new Vector2(W * 0.95f, H * 0.9f));
        }

        /// <summary>A hero by the fire: his home-screen cut-out (in the costume he wears), feet below the screen's edge.</summary>
        void Stand(RectTransform view, CharacterData c, int spot)
        {
            var h = Game.Owned(c.id);
            int costume = h != null ? h.costume : 0;
            var portrait = c.GetPortrait(costume);
            var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
            float size = spots[spot].size;
            // his picture stops at its own edges (a cape, a sword): both sides fade out, so there's no straight cut beside the next hero
            var stand = UI.Node("Stand_" + c.id, view);
            stand.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(Mathf.RoundToInt(size * 0.09f), 0);
            var art = cut != null ? HomeScreen.CutoutArt(stand, cut, c.GetTint(costume)) : UI.FadedArt(stand, portrait, c.GetTint(costume));
            UI.Fill(art.rectTransform);
            UI.Place(stand, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(spots[spot].art, 0), new Vector2(size, size));
            UI.Click(art, () => HeroMenu(c));
            standing.Add(new Standing { c = c, art = stand, x = spots[spot].body, phase = spot * 1.9f });
        }

        void Nameplate(RectTransform view, CharacterData c, float x)
        {
            var h = Game.Owned(c.id);
            var news = HearthDay.For(c);
            var plate = UI.Image(view, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.Pill, "Plate_" + c.id);
            UI.Trim(plate, HearthDay.Pinned(c) ? UI.GoldBright : UI.SandstoneDark);
            UI.Place(plate.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(x, 128), new Vector2(300, 60));
            UI.Click(plate, () => HeroMenu(c));
            var nm = UI.Text(plate.transform, c.ShortName, 26, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(nm.rectTransform, 24, 0, 84, 2);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 16; nm.resizeTextMaxSize = 26;
            var heart = UI.HeartImage(plate.transform, true); heart.raycastTarget = false;
            UI.Place(heart.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-54, 0), new Vector2(28, 28));
            var bd = UI.Text(plate.transform, (h != null ? h.bond : 1).ToString(), 24, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Place(bd.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(34, 40));
            if (news == HearthDay.News.None) return;
            Tag(plate.transform, HearthDay.Label(news));
        }

        void Townsperson(RectTransform view, Citizens.Type t, string title, string line)
        {
            var s = Citizens.Full(t.key);
            if (s == null) return;
            float h = H * 0.56f * Mathf.Clamp(t.height / 1.8f, 0.6f, 1.1f), w = h * s.rect.width / Mathf.Max(1f, s.rect.height), x = W * 0.88f;
            var img = UI.Image(view, new Color(0.86f, 0.82f, 0.8f, 1f), s, "Townsperson");   // a step back from the others
            img.preserveAspect = true;
            UI.Place(img.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(x, 134), new Vector2(w, h));
            UI.Click(img, () => { int id = ++chat; GameRoot.I.StartCoroutine(Alone(id, Citizens.Voice(t), title, line, x)); });
        }

        void Bars()
        {
            var tabs = UI.Node("Tabs", root);
            UI.Place(tabs, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(760, 100));
            UI.VLayout(tabs, 0);
            Widgets.HeroTabs(tabs, 2);
            var all = UI.Button(root, "All heroes", Drawer, BtnStyle.Gold, 28);
            UI.Place((RectTransform)all.transform, new Vector2(0.535f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(300, 104));
            var keep = UI.Button(root, "Keepsakes", () => { if (player == null || !player.Playing) KeepsakesUI.Show(); }, BtnStyle.Dark, 28);
            UI.Place((RectTransform)keep.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(36, 16), new Vector2(230, 104));
            // the favour board (step 5): how many are left today on a red badge
            if (HearthCity.On)   // the city map (beta): favours are asked round the city, so the map's button stands here
            {
                var map = UI.Button(root, "‹ City", () => { if (player == null || !player.Playing) GameRoot.I.Navigate(ScreenId.HearthMap); }, BtnStyle.Gold, 28);
                UI.Place((RectTransform)map.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-282, 16), new Vector2(230, 104));
            }
            else if (Favours.Today().Count > 0)
            {
                var fav = UI.Button(root, "Favours", () => { int f = views.IndexOf(HearthPlaces.View.Favours); if (f >= 0 && at != f) Look(f); else if (player == null || !player.Playing) FavoursUI.Board(Send); }, BtnStyle.Dark, 28);
                UI.Place((RectTransform)fav.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-282, 16), new Vector2(230, 104));
                int left = Favours.Left();
                if (left > 0) Badge(fav.transform, left);
            }
            var places = UI.Button(root, "Places", ShowPlaces, BtnStyle.Dark, 28);
            UI.Place((RectTransform)places.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 16), new Vector2(230, 104));
        }

        public override void Update()
        {
            float t = Time.unscaledTime;
            if (slide < 1f && strip != null)
            {
                slide = Mathf.Min(1f, slide + Mathf.Min(Time.unscaledDeltaTime, 0.05f) / 0.38f);
                strip.anchoredPosition = new Vector2(Mathf.Lerp(fromX, -at * W, UI.EaseOut(slide)), 0);
            }
            foreach (var s in standing)
                if (s.art != null) s.art.localScale = new Vector3(1f, 1f + 0.006f * Mathf.Sin(t * 1.7f + s.phase), 1f);   // breathing
            if (glow != null) { var g = glow.color; g.a = 0.26f + 0.04f * Mathf.Sin(t * 2.3f) + 0.02f * Mathf.Sin(t * 5.1f); glow.color = g; }
        }

        // ---------- talk by the fire ----------

        /// <summary>The one in the middle greets you, then the day's banter between two of them.</summary>
        IEnumerator Opening(int id)
        {
            var first = fire[0];
            yield return Say(id, first, first.ShortName, Birthdays.Greeting(first), spots[0].body);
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
            UI.Fill(text.rectTransform, 42, 28, 42, 16);   // clear of the carved frame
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
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, c.displayName);
            int cap = Game.BondCap(h.id);
            var hearts = Widgets.Row(m, 40, 0);
            hearts.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            UI.Hearts(hearts, Mathf.Min(h.bond, cap), cap, 34);
            GameRoot.ModalText(m, Game.BondStage(Mathf.Min(h.bond, cap)), 24, UI.GoldLight);
            var news = HearthDay.For(c);
            bool city = HearthCity.On;   // on the city map his room is the one way in, and has Spend time (Kyle, 2 Jan)
            if (!city) UI.Size(UI.Button(m, "Spend time" + (news != HearthDay.News.None ? "  (new)" : ""), () => { GameRoot.I.CloseModal(); SpendTime(c); }, BtnStyle.Gold, 30), -1, 104);
            UI.Size(UI.Button(m, "Talk" + (city && HearthDay.SceneNow(c) ? "  (new)" : ""), () => { GameRoot.I.CloseModal(); GameRoot.I.Navigate(ScreenId.InteractRoom, c); }, city ? BtnStyle.Gold : BtnStyle.Dark, 30), -1, 104);
            bool pinned = HearthDay.Pinned(c);
            UI.Size(UI.Button(m, HearthCity.On ? (pinned ? "Let somebody else greet me" : "Always greet me") : pinned ? "Unpin" : "Pin by the fire", () => { HearthDay.Pin(c, !pinned); GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); }, BtnStyle.Dark, 30), -1, 104);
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
            var p = player = new HearthScene();
            var pair = o as LodgeCityScreen.PairOption;
            yield return pair != null ? p.PlayPair(c, pair) : p.Play(c, o);
            // the bond and the news change: draw the Hearth again (unless the player went elsewhere)
            if (p.Finished) Redraw();
        }

        /// <summary>A favour's scene, with the rewards given as they set off (Favours.Send) and told at the end.</summary>
        IEnumerator PlayFavour(Favours.Favour f, List<CharacterData> who)
        {
            if (player != null && player.Playing) yield break;
            var said = Favours.Send(f, who);
            if (said == null) yield break;
            Hush(chat); chat++;
            var p = player = new HearthScene();
            yield return p.PlayFavour(who[0], who.Count > 1 ? who[1] : null, f.place, f.title, Favours.Scene(f, who));
            int extra = Favours.Answer(f, p.Answer);
            AudioManager.I.Sfx("heart");
            GameRoot.I.Toast(said + (extra > 0 ? "  ·  +" + extra + " beans" : ""));
            Redraw();
        }

        // ---------- the roster drawer ----------

        /// <summary>Every hero, pulled up from the bottom to half the screen: news first, then the closest bond. Tap outside to close.</summary>
        void Drawer()
        {
            if (player != null && player.Playing) return;
            var o = GameRoot.I.Popup();
            float pw = o.rect.width > 300f ? o.rect.width : 1920f, ph = (o.rect.height > 300f ? o.rect.height : 1080f) * 0.62f;
            var panel = UI.Panel(o, new Color32(30, 22, 17, 250));
            panel.raycastTarget = true;   // a tap between the cards doesn't close it
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, ph); rt.anchoredPosition = new Vector2(0, -ph);
            UI.Tween(0.22f, t => { if (rt != null) rt.anchoredPosition = new Vector2(0, -ph * (1f - UI.EaseOut(t))); });
            var head = UI.Node("Head", panel.transform);
            head.anchorMin = new Vector2(0, 1); head.anchorMax = new Vector2(1, 1); head.pivot = new Vector2(0.5f, 1);
            head.offsetMin = new Vector2(36, -120); head.offsetMax = new Vector2(-36, -16);
            var hl = UI.HLayout(head, 16); hl.childForceExpandHeight = true;
            UI.Size(Widgets.HeartPool(head, 64), 0, 104, 1);
            UI.Size(UI.Button(head, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 230, 104);
            var body = UI.Fill(UI.Node("Body", panel.transform), 20, 128, 20, 14);
            var content = UI.Scroll(body, 0, 12);
            UI.AddScrollBar(content);
            var roster = HearthDay.Roster();
            const float cw = 164f, ch = 203f;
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
            var m = GameRoot.I.Modal(900);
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
                    HearthScene.Row(list, p.place, Names(p), () => { GameRoot.I.CloseModal(); ShowPlace(at); }, BtnStyle.Gold);
                }
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        void ShowPlace(AtPlace p)
        {
            var m = GameRoot.I.Modal(900);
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
