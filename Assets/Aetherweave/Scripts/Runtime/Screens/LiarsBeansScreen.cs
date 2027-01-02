using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// Liar's Beans at the Tavern (Kyle, 1 Jan 2027): three heroes across the table, a clay cup before each, and a tray in the middle with a
    /// place for every bean there could be: the guess to beat is ringed in gold, and the cups are counted into it. A hero keeps one calm face;
    /// his habit is another face and a movement. The rules are BeanGame's (Core/LiarsBeans). The cup, bean and table (Resources/Hearth/Beans)
    /// are stand-ins: pictures of the same names replace them.
    /// </summary>
    public class LiarsBeansScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return HearthSounds.Music("The Tavern"); } }
        public override AudioClip PlaceSound { get { return HearthSounds.Place("The Tavern"); } }

        // heights from the bottom of the screen
        const float PanelH = 176f, TrayY = 250f, TrayH = 108f, CupY = 388f, TableH = 486f, PlateY = 480f;

        /// <summary>A reaction to come: when, which, and to which side he leans (-1, 0, 1).</summary>
        struct Turn { public float at, way; public LiarsBeans.Mood mood; }

        class Seat
        {
            public CharacterData hero; public LiarsBeans.Table habits; public int i; public float x, shade = 1f;
            public RectTransform body, bubble, cup, shadow, thumb; public Image face, eye; public Text says, had; public readonly Image[] pips = new Image[BeanGame.Goal];
            public Emotion look; public bool shows; public float since; public float cupUp, cupTo; public RawImage pot; public Image contact, veil; public bool down = true; public readonly List<RawImage> under = new List<RawImage>(); public float bare, moodAt, moodWay; public LiarsBeans.Mood mood; public readonly List<Turn> turns = new List<Turn>();
        }

        int run; BeanGame game; readonly List<Seat> seats = new List<Seat>(); readonly Image[] myPips = new Image[BeanGame.Goal];
        float W, H, faceH, speed = 1f, hold = 1f; Color tone = Color.white;
        RectTransform table, tray, panel, acts, mine, sheet, flying; Text msg, sub, by, big, count;
        readonly List<Image> spots = new List<Image>(), rings = new List<Image>(); readonly List<RawImage> beans = new List<RawImage>();
        int answer; float pop, jolt, mote; bool teach; BeanTable lamp; Fx air; readonly List<float> drop = new List<float>();

        static Texture2D Art(string n) { return Resources.Load<Texture2D>("Hearth/Beans/" + n); }

        public override void OnClose() { run++; game = null; }

        public override void Build()
        {
            run++; seats.Clear(); spots.Clear(); rings.Clear(); beans.Clear(); drop.Clear(); sheet = null; lamp = null; air = null; jolt = 0f;
            W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f;
            speed = GameLab.By("beans.speed"); hold = GameLab.By("beans.look");
            Backdrop();
            var who = LiarsBeans.Players(); faceH = Mathf.Min(H - TableH - 196f, 620f);
            float step = Mathf.Min(W / Mathf.Max(1, who.Count), 560f);
            for (int i = 0; i < who.Count; i++) seats.Add(new Seat { hero = who[i], i = i + 1, habits = LiarsBeans.Of(Game.Card(who[i].id)), x = W * 0.5f + (i - (who.Count - 1) * 0.5f) * step });
            foreach (var s in seats) Body(s);
            TableTop(); float free = W - (seats.Count > 0 ? seats[seats.Count - 1].x : 0f); if (free > 380f) lamp = new BeanTable(root, W - 106f, CupY + 2f, 176f);   // only where there is room beside the last name
            foreach (var s in seats) Place(s);
            Tray(); flying = UI.Fill(UI.Node("Flying", root)); Panel(); air = new Fx(UI.Fill(UI.Node("Air", root)), Color.white, 110); Bar();
            foreach (var s in seats) Bubble(s);
            if (seats.Count < 2) { Words("It takes two more to play.", "Come back with more friends."); return; }
            GameRoot.I.StartCoroutine(Games(run));
        }

        // ---------- the room ----------

        void Backdrop()
        {
            Color light; Rect uv; var art = HearthScene.Backdrop("The Tavern", "", HearthCity.Time, out light, out uv); tone = Color.Lerp(Color.white, light, 0.3f);
            if (art != null)
            {
                float k = Mathf.Max(W / 1920f, H / 1080f); var raw = UI.Node("Painting", root).gameObject.AddComponent<RawImage>(); raw.texture = art; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false;
                UI.Place(raw.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 60), new Vector2(1920f * k, 1080f * k));
            }
            var dark = UI.Image(root, Color.white, UI.White, "Shade"); UI.Fill(dark.rectTransform); var g = dark.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.05f, 0.03f, 0.02f, 0.25f); g.bottom = new Color(0.05f, 0.03f, 0.02f, 0.6f);
        }

        void TableTop()
        {
            table = UI.Node("Table", root); UI.Place(table, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(W, TableH));
            var shade = UI.Image(table, new Color(0f, 0f, 0f, 0.5f), UI.Soft, "Shadow"); UI.Place(shade.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W * 1.3f, 90));
            var wood = UI.Node("Wood", table).gameObject.AddComponent<RawImage>(); wood.texture = Art("table"); wood.raycastTarget = false; UI.Fill(wood.rectTransform);
            var edge = UI.Image(table, new Color(0.84f, 0.58f, 0.33f, 1f), UI.White, "Edge"); UI.Place(edge.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(W, 7));
        }

        static RectTransform Put(RectTransform r, float x, float y, float w, float h) { return UI.Place(r, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, h)); }
        static RawImage Pic(Transform p, string art, string name) { var i = UI.Node(name, p).gameObject.AddComponent<RawImage>(); i.texture = Art(art); i.raycastTarget = false; return i; }

        void Body(Seat s)
        {
            s.body = UI.Node("Hero_" + s.hero.id, root); UI.Place(s.body, Vector2.zero, new Vector2(0.5f, 0), new Vector2(s.x, TableH - 26f), new Vector2(faceH * 0.78f, faceH));
            s.face = UI.Image(s.body, tone, null, "Face"); s.face.preserveAspect = true; UI.Fill(s.face.rectTransform); UI.Click(s.face, () => Notes(s), false);
            Look(s, Emotion.Neutral);
        }

        void Look(Seat s, Emotion e)
        {
            s.look = e; s.face.sprite = s.hero.Expression(e) ?? s.hero.GetPortrait(0);
        }

        /// <summary>He will react in so many seconds, leaning to that friend (null: nobody).</summary>
        void React(Seat s, LiarsBeans.Mood mood, float after, Seat to) { s.turns.Add(new Turn { at = Time.unscaledTime + after, mood = mood, way = to == null ? 0f : Mathf.Sign(to.x - s.x) }); }
        static Emotion Face(LiarsBeans.Mood m) { return m == LiarsBeans.Mood.Droop || m == LiarsBeans.Mood.Wince ? Emotion.Sad : m == LiarsBeans.Mood.Gasp ? Emotion.Surprised : Emotion.Happy; }

        /// <summary>How a reaction moves him, t seconds in.</summary>
        static void Motion(LiarsBeans.Mood m, float t, float way, ref float x, ref float y, ref float turn, ref float size)
        {
            float into = Mathf.Clamp01(t * 4f), fade = Mathf.Clamp01(1.9f - t); x = 26f * way * into; turn = -3f * way * into;
            if (m == LiarsBeans.Mood.Cheer) y = Mathf.Abs(Mathf.Sin(t * 8f)) * 34f * fade;
            else if (m == LiarsBeans.Mood.Laugh) { y = Mathf.Abs(Mathf.Sin(t * 13f)) * 18f * fade; turn += Mathf.Sin(t * 13f) * 2.4f * fade; }
            else if (m == LiarsBeans.Mood.Nod) y = -14f * Mathf.Abs(Mathf.Sin(t * 5f)) * Mathf.Clamp01(1.3f - t);
            else if (m == LiarsBeans.Mood.Smirk) { size = 1f + 0.02f * into; turn *= 1.7f; }
            else if (m == LiarsBeans.Mood.Droop) { y = -18f * into; size = 1f - 0.02f * into; }
            else if (m == LiarsBeans.Mood.Wince) { x = -16f * way * into; turn = 4f * way * into; y = -8f * into; }
            else if (m == LiarsBeans.Mood.Gasp) { y = 30f * Mathf.Sin(Mathf.Clamp01(t * 3f) * Mathf.PI); size = 1f - 0.04f * into; }
        }

        void Place(Seat s)
        {
            var dark = UI.Image(root, new Color(0.04f, 0.015f, 0f, 0.9f), UI.Soft, "CupShadow"); s.shadow = dark.rectTransform; Put(s.shadow, s.x - 26f, CupY - 54f, 210, 64); s.contact = BeanTable.Contact(s.shadow, 26f, -2f, 142f, 34f);   // the hearth is on the right
            var c = s.pot = Pic(root, "cup", "Cup"); c.texture = BeanTable.CupOf(Game.Card(s.hero.id)); s.cup = c.rectTransform; Put(s.cup, s.x, CupY, 112, 131);
            s.veil = UI.Image(root, Color.clear, UI.Soft, "Veil"); s.veil.raycastTarget = false; Put(s.veil.rectTransform, s.x, CupY - 4f, 300, 190);   // a shade on the cloth's pattern, so that the number can be read
            s.had = UI.Text(root, "", 62, UI.GoldBright, TextAnchor.MiddleCenter, true, FontStyle.Bold); s.had.raycastTarget = false; UI.Shadow(s.had); Put(s.had.rectTransform, s.x, CupY, 150, 90); s.had.gameObject.SetActive(false);
            var plate = UI.Image(root, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.95f), UI.Pill, "Plate"); UI.Trim(plate, UI.SandstoneDark, true); Put(plate.rectTransform, s.x, PlateY, 330, 58); UI.Click(plate, () => Notes(s), false);
            var n = UI.Text(plate.transform, s.hero.ShortName, 28, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold); n.raycastTarget = false; UI.Fill(n.rectTransform, 32, 0, 130, 2);
            Pips(plate.transform, s.pips, -84f);
            s.eye = UI.Image(plate.transform, UI.Aether, UI.Circle, "Noticed"); Ornament(s.eye);
            s.eye.gameObject.SetActive(LiarsBeans.Noticed(Game.Card(s.hero.id)));
        }

        /// <summary>The mark that says you know something about him.</summary>
        static void Ornament(Image i)
        {
            i.color = UI.Gold; i.raycastTarget = false; UI.Place(i.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(4, 0), new Vector2(50, 50));
            var t = UI.Text(i.transform, "!", 34, UI.DarkText, TextAnchor.MiddleCenter, true, FontStyle.Bold); t.raycastTarget = false; UI.Fill(t.rectTransform, 0, 0, 0, 2);
        }

        static void Pips(Transform p, Image[] into, float x)
        {
            for (int k = 0; k < into.Length; k++)
            {
                var ring = UI.Image(p, UI.Sandstone, UI.Circle, "Point"); UI.Place(ring.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x + k * 28f - 28f, 0), new Vector2(23, 23));
                into[k] = UI.Image(ring.transform, UI.Obsidian, UI.Circle, "In"); UI.Fill(into[k].rectTransform, 3, 3, 3, 3);
            }
        }

        void Score()
        {
            for (int k = 0; k < BeanGame.Goal; k++) { myPips[k].color = game.points[0] > k ? UI.GoldBright : UI.Obsidian; foreach (var s in seats) s.pips[k].color = game.points[s.i] > k ? UI.GoldBright : UI.Obsidian; }
        }

        void Bubble(Seat s)
        {
            var b = UI.Image(root, UI.Parchment, UI.ParchmentTablet, "Bubble"); b.raycastTarget = false; UI.BubblePaper(b, 72); UI.Trim(b, UI.Sandstone, true); s.bubble = b.rectTransform; UI.Place(s.bubble, Vector2.zero, new Vector2(0.5f, 0), new Vector2(s.x, TableH + faceH - 8f), new Vector2(380, 72));
            UI.Tail(b, new Color(0.91f, 0.85f, 0.74f, 1f), false); s.says = UI.Text(b.transform, "", 29, UI.DarkText, TextAnchor.MiddleCenter, false, FontStyle.Bold); s.says.raycastTarget = false; UI.Fill(s.says.rectTransform, 20, 2, 20, 4);
            s.says.resizeTextForBestFit = true; s.says.resizeTextMinSize = 22; s.says.resizeTextMaxSize = 29; b.gameObject.SetActive(false);
        }

        void Speak(Seat s, string line) { s.says.text = line; s.bubble.sizeDelta = new Vector2(Mathf.Clamp(line.Length * 15f + 70f, 160f, 430f), 72); s.bubble.gameObject.SetActive(true); }

        // ---------- the tray ----------

        void Tray()
        {
            int n = BeanGame.Most * (seats.Count + 1); float gap = 64f, left = 300f, right = 190f, w = left + n * gap + right;
            var box = UI.Image(root, new Color(0.075f, 0.05f, 0.035f, 0.93f), UI.Rounded, "Tray"); UI.Trim(box, UI.Sandstone, true); tray = box.rectTransform; Put(tray, W * 0.5f, TrayY, w, TrayH);
            tray.localScale = Vector3.one * Mathf.Min(1f, (W - 40f) / w);
            by = UI.Text(tray, "", 25, UI.Mute, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Place(by.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -10), new Vector2(left - 26, 32));
            big = UI.Text(tray, "", 46, UI.GoldBright, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Place(big.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -38), new Vector2(left - 26, 60));
            for (int i = 0; i < n; i++)
            {
                var ring = UI.Image(tray, UI.SandstoneDark, UI.Circle, "Ring"); UI.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(left + (i + 0.5f) * gap, 0), new Vector2(56, 56)); rings.Add(ring);
                var hole = UI.Image(ring.transform, UI.Obsidian, UI.Circle, "Spot"); UI.Fill(hole.rectTransform, 4, 4, 4, 4); spots.Add(hole);
                var bean = Pic(ring.transform, "bean", "Bean"); UI.Place(bean.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42, 31)); bean.gameObject.SetActive(false); beans.Add(bean); drop.Add(0f);
            }
            count = UI.Text(tray, "", 27, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Place(count.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(right - 22, 84));
        }

        /// <summary>Where a place of the tray is, from the bottom left of the screen.</summary>
        Vector2 Spot(int i) { float k = tray.localScale.x; return new Vector2(W * 0.5f + (rings[i].rectTransform.anchoredPosition.x - tray.sizeDelta.x * 0.5f) * k, TrayY); }

        /// <summary>The guess on the tray: who said it, and as many gold rings.</summary>
        void Guess()
        {
            var g = game.Last; pop = 1f; by.text = g == null ? "No guess yet" : g.seat == 0 ? "You say" : seats[g.seat - 1].hero.ShortName + " says"; big.text = g == null ? "" : "At least " + g.n;
            for (int i = 0; i < rings.Count; i++) rings[i].color = g != null && i < g.n ? UI.GoldBright : new Color(UI.SandstoneDark.r, UI.SandstoneDark.g, UI.SandstoneDark.b, 0.55f);
        }

        void Fill(int n) { for (int i = 0; i < beans.Count; i++) { if (i < n && !beans[i].gameObject.activeSelf) drop[i] = 1f; beans[i].gameObject.SetActive(i < n); } }

        // ---------- your side ----------

        void Panel()
        {
            // a plain strip: the buttons are what stands out (style sheet: no carved frame inside another)
            var strip = UI.Image(root, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.94f), UI.White, "Strip"); strip.raycastTarget = true; UI.Place(strip.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(W, PanelH));
            var rim = UI.Image(strip.transform, UI.SandstoneDark, UI.White, "Rim"); UI.Place(rim.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(W, 3));
            float w = Mathf.Min(W - 72f, 1720f); panel = UI.Node("Yours", strip.transform); UI.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, PanelH));
            var you = UI.Text(panel, "You", 30, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold); UI.Place(you.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -26), new Vector2(80, 40));
            var at = UI.Node("Points", panel); UI.Place(at, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -26), new Vector2(110, 40)); Pips(at, myPips, -52f);
            mine = UI.Node("Mine", panel); UI.Place(mine, Vector2.zero, Vector2.zero, new Vector2(40, 30), new Vector2(190, 76));
            float aw = Mathf.Clamp(w * 0.44f, 560f, 760f);
            msg = UI.Text(panel, "", 35, UI.Ink, TextAnchor.LowerLeft, false, FontStyle.Bold); UI.Place(msg.rectTransform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(250, 2), new Vector2(w - 250 - aw - 60, 56)); Fit(msg, 24, 35);
            sub = UI.Text(panel, "", 27, UI.Mute, TextAnchor.UpperLeft); UI.Place(sub.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(250, -2), new Vector2(w - 250 - aw - 60, 66)); Fit(sub, 20, 27);
            acts = UI.Node("Choices", panel); UI.Place(acts, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-34, 0), new Vector2(aw, 112));
        }
        static void Fit(Text t, int least, int most) { t.raycastTarget = false; t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = most; }

        void Bar()
        {
            var back = UI.Button(root, GameLab.On ? "‹ Lab" : "‹ City", () => GameRoot.I.Navigate(ScreenId.HearthMap), BtnStyle.Dark, 30); UI.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100));
            var how = UI.Button(root, "How to play", Rules, BtnStyle.Dark, 28); UI.Place((RectTransform)how.transform, Vector2.one, Vector2.one, new Vector2(-36, -16), new Vector2(260, 100));
        }

        /// <summary>What is going on, and under it a line of help; in the first round the line explains the step, in gold.</summary>
        void Words(string s, string help, string first = null) { msg.text = s; bool t = teach && first != null; sub.text = t ? first : help; sub.color = t ? UI.GoldBright : UI.Mute; }

        void Mine(int n)
        {
            UI.Clear(mine); if (n < 0) return;
            if (n == 0) { var t = UI.Text(mine, "No beans", 28, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold); UI.Fill(t.rectTransform, 4, 0, 0, 0); }
            for (int i = 0; i < n; i++) { var b = Pic(mine, "bean", "Bean"); UI.Place(b.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * 62f, 0), new Vector2(58, 43)); }
        }

        void Hide()
        {
            UI.Clear(acts); float w = (acts.sizeDelta.x - 36f) / 4f;
            for (int i = 0; i <= BeanGame.Most; i++)
            {
                int n = i; var b = UI.Button(acts, n == 0 ? "None" : "", () => answer = n, BtnStyle.Dark, 28); UI.Place((RectTransform)b.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * (w + 12f), 0), new Vector2(w, 110));
                for (int k = 0; k < n; k++) { var p = Pic(b.transform, "bean", "Bean"); UI.Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((k - (n - 1) * 0.5f) * 43f, 0), new Vector2(44, 33)); }
            }
        }

        /// <summary>Your turn: a number, or Liar. The answer is the number, or 0.</summary>
        void Choose(int n)
        {
            UI.Clear(acts); var last = game.Last; int least = last == null ? 1 : last.n + 1; float w = acts.sizeDelta.x, liar = last != null ? 200f : 0f, x = 0f;
            if (least <= game.Top)
            {
                float mid = w - 2f * 112f - liar - (last != null ? 12f : 0f);
                var less = UI.Button(acts, "–", () => Choose(n - 1), BtnStyle.Dark, 46); UI.Place((RectTransform)less.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(104, 110)); less.interactable = n > least;
                var say = UI.Button(acts, "At least " + n, () => answer = n, BtnStyle.Gold, 31); UI.Place((RectTransform)say.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(112, 0), new Vector2(mid - 8f, 110));
                var more = UI.Button(acts, "+", () => Choose(n + 1), BtnStyle.Dark, 46); UI.Place((RectTransform)more.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(112 + mid, 0), new Vector2(104, 110)); more.interactable = n < game.Top;
                x = 112f + mid + 104f + 16f;
            }
            if (last == null) return;
            var call = UI.Button(acts, "Liar!", () => answer = 0, BtnStyle.Banner, 34); UI.Place((RectTransform)call.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(w - x, 110));
        }

        // ---------- the game ----------

        bool Busy { get { return sheet != null || GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen; } }
        IEnumerator Wait(float s, int id) { for (float t = 0f; t < s && id == run;) { if (!Busy) t += Mathf.Min(0.05f, Time.unscaledDeltaTime) * speed; yield return null; } }
        IEnumerator Ask(int id) { answer = -1; while (id == run && answer < 0) yield return null; if (id == run) UI.Clear(acts); }
        static string Count(int n) { return n + (n == 1 ? " bean" : " beans"); }

        IEnumerator Games(int id)
        {
            while (id == run)
            {
                var who = new List<string>(); foreach (var s in seats) who.Add(Game.Card(s.hero.id));
                game = new BeanGame(who, Random.Range(1, 1000000)); Score();
                while (id == run && !game.Over) yield return Round(id);
                if (id != run) yield break;
                int w = game.Winner; var won = w > 0 ? seats[w - 1] : null; Fresh(); foreach (var s in seats) if (s == won) React(s, LiarsBeans.Mood.Cheer, 0f, null); else if (won != null) React(s, s.habits.friendWins, 0.3f + 0.2f * s.i, won); else { React(s, LiarsBeans.Mood.Gasp, 0.1f * s.i, null); React(s, s.habits.friendWins, 1.5f + 0.2f * s.i, null); }
                AudioManager.I.PlayClip(CourtSounds.Ring, 0.4f); if (won == null) for (int i = 0; i < 5; i++) air.Burst("petal", new Vector2(W * (0.14f + 0.18f * i), TableH), 8, 640f, 2.3f, new Vector2(32, 20), new Color(1f, 0.62f, 0.2f), new Color(1f, 0.84f, 0.35f), new Color(0.9f, 0.34f, 0.28f)); else air.Burst("spark", new Vector2(won.x, CupY + 60f), 22, 560f, 1.1f, new Vector2(24, 24), Fx.Gold, Color.white); string bond = LiarsBeans.Finish(seats.ConvertAll(s => s.hero));
                Words(won != null ? won.hero.ShortName + " wins the game." : "You win the game!", bond != "" ? bond : won != null ? "Tap a face to see what you know about him." : "The table owes you a drink.");
                UI.Clear(acts); float half = (acts.sizeDelta.x - 16f) * 0.5f;
                var again = UI.Button(acts, "Play again", () => answer = 1, BtnStyle.Gold, 32); UI.Place((RectTransform)again.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(half, 110));
                var leave = UI.Button(acts, "Leave", () => GameRoot.I.Navigate(ScreenId.HearthMap), BtnStyle.Dark, 32); UI.Place((RectTransform)leave.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(half, 110));
                yield return Ask(id);
            }
        }

        /// <summary>The table as a round begins.</summary>
        void Fresh()
        {
            foreach (var s in seats)
            {
                foreach (var b in s.under) if (b != null) Object.Destroy(b.gameObject); s.under.Clear(); s.turns.Clear(); s.mood = LiarsBeans.Mood.None; s.shows = false; s.shade = 1f; s.cupTo = 0f; Look(s, Emotion.Neutral); s.bubble.gameObject.SetActive(false); s.had.gameObject.SetActive(false); s.cup.gameObject.SetActive(true);
                if (s.thumb != null) Object.Destroy(s.thumb.gameObject); s.thumb = null;
            }
            UI.Clear(flying); count.text = ""; Fill(0);
        }

        void Light(Seat on) { foreach (var s in seats) s.shade = on == null || s == on ? 1f : 0.5f; }

        IEnumerator Round(int id)
        {
            teach = !LiarsBeans.Taught; game.said.Clear(); Fresh(); Guess(); Mine(-1);
            Words("How many beans do you hide?", "Everybody hides none to three.", "Everybody hides up to three beans under a cup. Yours go in the tray, where only you see them.");
            Hide(); yield return Ask(id); if (id != run) yield break;
            game.Deal(answer); Mine(game.hand[0]); Fill(game.hand[0]); AudioManager.I.PlayClip(CourtSounds.Thud, 0.35f, 1.2f);
            while (id == run)
            {
                var last = game.Last; int n; bool shows = false; Seat s = game.turn > 0 ? seats[game.turn - 1] : null;
                if (s == null)
                {
                    Light(null); int least = last == null ? 1 : last.n + 1, more = last == null ? 0 : last.n - game.hand[0];
                    if (last == null) Words("Your turn: you go first", "You hold " + game.hand[0] + ". Say how many are on the whole table.", "Say how many beans are on the whole table. You can\u2019t see the others\u2019, so guess.");
                    else Words("Your turn", more > 0 ? "It\u2019s true if the others hold " + more + " or more between them." : "Your own beans make it true.",
                        "Go higher, or call Liar if you don\u2019t believe there are " + last.n + ".");
                    Choose(Mathf.Min(game.Top, last == null ? Mathf.Max(1, game.hand[0] + 2) : least));
                    yield return Ask(id); if (id != run) yield break; n = answer;
                }
                else
                {
                    Light(s); s.bubble.gameObject.SetActive(false); s.shows = false; Look(s, Emotion.Neutral);
                    Words(s.hero.ShortName + "\u2019s turn", "Watch his face.", "Watch his face. Everyone has a habit when there is little under his own cup.");
                    yield return Wait(0.7f, id); if (id != run) yield break;
                    n = game.Think();
                    if (n > 0) { shows = game.Shows(); if (shows) { s.shows = true; s.since = Time.unscaledTime; Look(s, s.habits.habit); } yield return Wait(1.1f * hold, id); if (id != run) yield break; }   // the same wait either way, or the wait would give him away
                }
                if (n <= 0) { yield return Reveal(id, s); yield break; }
                game.Say(n, shows); Guess(); AudioManager.I.PlayClip(CourtSounds.Thud, 0.25f, 1.5f);
                if (s != null) { Speak(s, string.Format(shows ? Any(s.habits.slip) : Any(s.habits.guess), n)); if (teach) Words(msg.text, "", "That many places on the tray turn gold."); yield return Wait(1.1f, id); }
                else { Words("", ""); yield return Wait(0.6f, id); }
            }
        }
        static string Any(string[] a) { return a[Random.Range(0, a.Length)]; }

        IEnumerator Reveal(int id, Seat caller)
        {
            var e = game.Call(); Light(null); Haptics.Hit(true); AudioManager.I.PlayClip(CourtSounds.Thud, 0.8f, 0.8f); jolt = 1f; if (lamp != null) lamp.Flare(); foreach (var s in seats) { air.Puff(new Vector2(s.x - 44f, CupY - 58f), 52f, -1f); air.Puff(new Vector2(s.x + 44f, CupY - 58f), 52f, 1f); }
            foreach (var s in seats) if (s != caller) s.bubble.gameObject.SetActive(false);
            if (caller != null) Speak(caller, caller.habits.call);
            string liar = e.guesser == 0 ? "you" : seats[e.guesser - 1].hero.ShortName, goal = "It takes " + e.guess + ".";
            Words((caller != null ? caller.hero.ShortName + " calls " : "You call ") + liar + " a liar!", "Now the cups go up.", "The cups go up, and the beans are counted into the tray.");
            yield return Wait(1.5f, id); int sum = game.hand[0]; count.text = sum + " so far";
            foreach (var s in seats)
            {
                if (id != run) yield break;
                Thumb(s); s.cupTo = 1f; int has = game.hand[s.i]; Bare(s, has); AudioManager.I.PlayClip(CourtSounds.Thud, 0.3f, 1.1f);
                Words(s.hero.ShortName + " had " + (has == 0 ? "none." : Count(has) + "."), goal, game.said.Exists(g => g.seat == s.i) ? "Beside the cup is the face he made when he guessed." : null);
                yield return Wait(0.45f, id); if (id != run) yield break;
                s.had.text = has == 0 ? "None" : has.ToString(); s.had.fontSize = has == 0 ? 38 : 62; s.had.rectTransform.anchoredPosition = new Vector2(s.x, CupY + (has == 0 ? 0f : 16f)); s.had.gameObject.SetActive(true); if (has == 0) air.Puff(new Vector2(s.x, CupY - 40f), 90f);
                for (int k = 0; k < has; k++) { var from = s.under[k].rectTransform.anchoredPosition; Object.Destroy(s.under[k].gameObject); s.under[k] = null; yield return Fly(from, sum, id); if (id != run) yield break; sum++; Fill(sum); var spot = Spot(Mathf.Min(sum, rings.Count) - 1); if (sum == e.guess) { air.Ring(spot, 130f, 1f, Fx.Gold, 0.6f); air.Burst("spark", spot, 16, 460f, 0.8f, new Vector2(20, 20), Fx.Gold, Color.white); air.Add("glint", spot, Vector2.zero, 0.7f, new Vector2(190, 190), Fx.Gold, 0f, 0f, 60f, 0.4f); } else air.Burst("spark", spot, 4, 240f, 0.45f, new Vector2(13, 13), new Color(1f, 0.6f, 0.4f), Fx.Gold); count.text = sum + " so far"; AudioManager.I.PlayClip(CourtSounds.Thud, 0.4f, sum >= e.guess ? 2.4f : 1.9f); }
                yield return Wait(teach ? 1.3f : 0.7f, id);
            }
            if (id != run) yield break;
            string noticed = null;
            foreach (var g in game.said) if (g.seat > 0 && LiarsBeans.Note(game.who[g.seat], g.habit, game.hand[g.seat])) { var s = seats[g.seat - 1]; s.eye.gameObject.SetActive(true); noticed = "You noticed something about " + s.hero.ShortName + ". Tap his face."; }
            LiarsBeans.Taught = true; LiarsBeans.Keep();
            count.text = Count(e.total); Score(); AudioManager.I.PlayClip(e.winner == 0 ? CourtSounds.Chime : CourtSounds.Thud, 0.5f); foreach (var s in seats) s.bubble.gameObject.SetActive(false);
            if (e.winner > 0) { var s = seats[e.winner - 1]; s.shows = false; React(s, LiarsBeans.Mood.Cheer, 0f, null); Speak(s, s.habits.win); }
            if (e.loser > 0) { var s = seats[e.loser - 1]; s.shows = false; React(s, LiarsBeans.Mood.Gasp, 0f, null); Speak(s, s.habits.lose); }
            // the others turn to their friends: first to the one who lost, then to the one who won
            foreach (var s in seats) if (s.i != e.winner && s.i != e.loser) { s.shows = false; float when = 0.35f + 0.15f * s.i; if (e.loser > 0) { React(s, s.habits.friendLoses, when, seats[e.loser - 1]); when += 1.9f; } if (e.winner > 0) React(s, s.habits.friendWins, when, seats[e.winner - 1]); }
            Words(Count(e.total) + (e.real ? ". The guess was true!" : ". It was a lie!"), noticed ?? (e.winner == 0 ? "You get a point." : seats[e.winner - 1].hero.ShortName + " gets a point."), noticed);
            var mark = e.winner > 0 ? new Vector2(seats[e.winner - 1].x + 80f, PlateY) : new Vector2((W - panel.sizeDelta.x) * 0.5f + 150f, PanelH - 46f); air.Ring(mark, 110f, 1f, Fx.Gold, 0.7f); air.Burst("spark", mark, 12, 380f, 0.8f, new Vector2(18, 18), Fx.Gold, Color.white); if (e.loser > 0) air.Puff(new Vector2(seats[e.loser - 1].x, CupY - 30f), 110f);
            UI.Clear(acts); var next = UI.Button(acts, game.Over ? "See who won" : "Next round", () => answer = 1, BtnStyle.Gold, 32); UI.Place((RectTransform)next.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(420, 110));
            yield return Ask(id);
        }

        /// <summary>What lay under his cup, still on the cloth behind it, to be seen as it goes up.</summary>
        void Bare(Seat s, int has)
        {
            s.bare = Time.unscaledTime; for (int k = 0; k < has; k++) { var b = Pic(root, "bean", "Under"); b.transform.SetSiblingIndex(s.cup.GetSiblingIndex()); Put(b.rectTransform, s.x + (k - (has - 1) * 0.5f) * 40f, CupY - 48f - (k % 2) * 7f, 46, 30); b.rectTransform.localEulerAngles = new Vector3(0, 0, k * 47f - 30f); s.under.Add(b); }
        }

        IEnumerator Fly(Vector2 from, int spot, int id)
        {
            var b = Pic(flying, "bean", "Bean"); var to = Spot(Mathf.Min(spot, rings.Count - 1)); float t = 0f;
            while (t < 1f && id == run) { if (!Busy) t += Mathf.Min(0.05f, Time.unscaledDeltaTime) * speed / 0.28f; var at = Vector2.Lerp(from, to, UI.EaseOut(Mathf.Clamp01(t))); at.y += Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 74f; b.rectTransform.localEulerAngles = new Vector3(0, 0, Settings.ReduceMotion ? 0f : -360f * t); Put(b.rectTransform, at.x, at.y, 46, 34); yield return null; }
            if (b != null) Object.Destroy(b.gameObject);
        }

        /// <summary>Beside his cup: how he looked with his last guess, and what it was.</summary>
        void Thumb(Seat s)
        {
            var g = game.said.FindLast(x => x.seat == s.i); if (g == null) return;
            s.thumb = UI.Node("Then", root); s.thumb.SetSiblingIndex(tray.GetSiblingIndex()); Put(s.thumb, s.x + 138f, CupY, 120, 130);
            Head(s.thumb, s, g.habit ? s.habits.habit : Emotion.Neutral, new Vector2(0, 14), 98f, g.habit);
            var t = UI.Text(s.thumb, "Said " + g.n, 25, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); t.raycastTarget = false; UI.Shadow(t); UI.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -4), new Vector2(150, 34));
        }

        void Head(Transform p, Seat s, Emotion e, Vector2 at, float size, bool gold)
        {
            var ring = UI.Image(p, gold ? UI.GoldBright : UI.Sandstone, UI.Circle, "Head"); UI.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            var window = UI.Image(ring.transform, UI.Panel2, UI.Circle, "Window"); UI.Fill(window.rectTransform, 4, 4, 4, 4); window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = UI.Image(window.transform, Color.white, s.hero.Expression(e) ?? s.hero.GetPortrait(0), "Art"); art.raycastTarget = false; art.preserveAspect = true;
            UI.Place(art.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 2), new Vector2(size * 1.16f, size * 1.57f));
        }

        // ---------- what you know, and the rules ----------

        /// <summary>Closes a sheet. False when none was open.</summary>
        public bool CloseSheet() { if (sheet == null) return false; Object.Destroy(sheet.gameObject); sheet = null; return true; }

        RectTransform Sheet(string head, float h)
        {
            CloseSheet(); sheet = UI.Fill(UI.Node("Sheet", root)); var dark = UI.Image(sheet, new Color(0.04f, 0.027f, 0.02f, 0.7f), UI.White, "Dark"); UI.Fill(dark.rectTransform); UI.Click(dark, () => CloseSheet(), false);
            var box = UI.Panel(sheet); box.raycastTarget = true; UI.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Mathf.Min(1120f, W - 60f), h));
            var t = UI.Text(box.transform, head, 42, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Fill(t.rectTransform, 48, 24, 270, h - 112);
            var close = UI.Button(box.transform, "Close", () => CloseSheet(), BtnStyle.Dark, 28); UI.Place((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-30, -22), new Vector2(200, 100));
            return box.rectTransform;
        }

        static string Times(int n) { return n == 1 ? "once" : n == 2 ? "twice" : n + " times"; }

        void Notes(Seat s)
        {
            if (Busy) return; var n = LiarsBeans.Look(Game.Card(s.hero.id)); bool known = LiarsBeans.Noticed(Game.Card(s.hero.id));
            var box = Sheet("What you know about " + s.hero.ShortName, known ? 540 : 330);
            if (!known) { var t = UI.Text(box, "Nothing sure yet. Watch his face when he guesses, then see what was under his cup.", 30, UI.Ink, TextAnchor.UpperLeft); UI.Fill(t.rectTransform, 48, 150, 48, 30); return; }
            for (int k = 0; k < 2; k++)
            {
                bool habit = k == 0; int low = habit ? n.habitLow : n.calmLow, high = habit ? n.habitHigh : n.calmHigh;
                var row = UI.Image(box, new Color(0.12f, 0.085f, 0.06f, 1f), UI.Rounded, "Row"); UI.Trim(row, habit ? UI.GoldBright : UI.SandstoneDark, true); UI.Place(row.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -144 - k * 184), new Vector2(box.sizeDelta.x - 84, 170));
                Head(row.transform, s, habit ? s.habits.habit : Emotion.Neutral, new Vector2(-box.sizeDelta.x * 0.5f + 138, 0), 136, habit);
                var t = UI.Text(row.transform, habit ? s.habits.when : "When he looks calm", 32, UI.Gold, TextAnchor.LowerLeft, false, FontStyle.Bold); t.raycastTarget = false; UI.Fill(t.rectTransform, 190, 16, 24, 88);
                var d = UI.Text(row.transform, "None or one bean: " + (low == 0 ? "never" : Times(low)) + ".  Two or three: " + (high == 0 ? "never" : Times(high)) + ".", 29, UI.Ink, TextAnchor.UpperLeft); d.raycastTarget = false; UI.Fill(d.rectTransform, 190, 90, 24, 16);
            }
        }

        void Rules()
        {
            var box = Sheet("How to play", 620);
            var t = UI.Text(box, "Everybody hides none to three beans under a cup.\n\nTake turns saying how many beans are on the whole table, at least. Each guess must be higher than the last.\n\nDon\u2019t believe it? Call Liar, and the cups go up. If there are enough beans, whoever guessed gets a point. If not, whoever called gets it. First to three points wins.\n\nEveryone has a habit when there is little under his own cup. Tap a face to see what you know.", 30, UI.Ink, TextAnchor.UpperLeft);
            t.raycastTarget = false; UI.Fill(t.rectTransform, 48, 140, 48, 34); Fit(t, 22, 30);
        }

        // ---------- every frame ----------

        public override void Update()
        {
            if (seats.Count == 0 || tray == null) return; float now = Time.unscaledTime, dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); bool still = Settings.ReduceMotion;
            jolt = Mathf.MoveTowards(jolt, 0f, dt * 2.4f); float jump = still ? 0f : Mathf.Abs(Mathf.Sin(jolt * Mathf.PI * 2f)) * 20f * jolt, glow = lamp == null ? 1f : lamp.Light; if (lamp != null) lamp.Tick(dt); if (air != null) air.Tick(dt); tray.anchoredPosition = new Vector2(W * 0.5f, TrayY + jump * 0.3f);
            mote -= dt; if (mote <= 0f && air != null) { mote = Random.Range(0.4f, 0.9f); air.Add("spark", new Vector2(Random.Range(0f, W), Random.Range(TableH, H * 0.85f)), new Vector2(Random.Range(-14f, 14f), Random.Range(-8f, 18f)), Random.Range(3f, 5f), Vector2.one * Random.Range(7f, 15f), new Color(1f, 0.82f, 0.5f, 0.5f), 0f, 0f, 0f, 0f, 14f); }
            for (int i = 0; i < beans.Count; i++) { drop[i] = Mathf.MoveTowards(drop[i], 0f, dt * 3.4f); beans[i].rectTransform.anchoredPosition = new Vector2(0, still ? 0f : Mathf.Abs(Mathf.Sin(drop[i] * Mathf.PI * 1.5f)) * 15f * drop[i]); beans[i].rectTransform.localScale = Vector3.one * (1f + 0.28f * drop[i]); }
            foreach (var s in seats)
            {
                var c = s.face.color; float k = Mathf.MoveTowards(c.r / Mathf.Max(0.01f, tone.r), s.shade, dt * 3f); s.face.color = new Color(tone.r * k, tone.g * k, tone.b * k, 1f);
                float t = now - s.since, x = 0f, y = 0f, turn = 0f, size = 1f, breath = still ? 0f : 0.006f * Mathf.Sin(now * 1.7f + s.i);
                if (s.turns.Count > 0 && now >= s.turns[0].at) { var r = s.turns[0]; s.turns.RemoveAt(0); s.mood = r.mood; s.moodAt = now; s.moodWay = r.way; Look(s, Face(r.mood)); }
                if (s.mood != LiarsBeans.Mood.None && !still) Motion(s.mood, now - s.moodAt, s.moodWay, ref x, ref y, ref turn, ref size);
                else if (s.shows && !still)
                {
                    float into = Mathf.Clamp01(t * 3.5f);
                    if (s.habits.habit == Emotion.Happy) { float shake = Mathf.Clamp01(2.2f - t); y = Mathf.Abs(Mathf.Sin(t * 13f)) * 20f * shake; turn = Mathf.Sin(t * 13f) * 2.4f * shake; }   // he laughs
                    else if (s.habits.habit == Emotion.Serious) { size = 1f - 0.06f * into; y = -8f * into; breath = 0f; }   // he leans back and goes quite still
                    else { x = 34f * into; turn = -7f * into; }   // he turns away
                }
                s.body.anchoredPosition = new Vector2(s.x + x, TableH - 26f + y); s.body.localEulerAngles = new Vector3(0, 0, turn); s.body.localScale = new Vector3(size, size * (1f + breath), 1f);
                s.cupUp = Mathf.MoveTowards(s.cupUp, s.cupTo, dt * 3.4f); float up = UI.EaseOut(s.cupUp);
                s.cup.anchoredPosition = new Vector2(s.x - 128f * up, CupY + Mathf.Sin(up * Mathf.PI) * 62f + jump * (s.i % 2 == 0 ? 0.7f : 1f) * (1f - up)); s.veil.color = new Color(0.03f, 0.015f, 0.01f, 0.8f * up); float li = (0.55f + 0.45f * k) * Mathf.Clamp01(0.9f * glow); s.pot.color = new Color(tone.r * li, tone.g * li, tone.b * li, 1f); s.contact.color = new Color(0.02f, 0.008f, 0f, 0.85f * (1f - Mathf.Clamp01(Mathf.Sin(up * Mathf.PI) * 1.5f + jump * 0.05f))); bool down = s.cupUp >= 1f || s.cupUp <= 0f; if (down && !s.down && air != null) air.Puff(new Vector2(s.x - 128f * up, CupY - 58f), 74f); s.down = down; for (int i = 0; i < s.under.Count; i++) if (s.under[i] != null) { float q = now - s.bare - 0.1f - 0.05f * i; s.under[i].rectTransform.anchoredPosition = new Vector2(s.under[i].rectTransform.anchoredPosition.x, CupY - 48f - (i % 2) * 7f + (still || q < 0f ? 0f : 26f * Mathf.Abs(Mathf.Sin(q * 9f)) * Mathf.Exp(-q * 4.5f))); } s.cup.localEulerAngles = new Vector3(0, 0, Mathf.Sin(up * Mathf.PI) * 24f); s.shadow.anchoredPosition = new Vector2(s.x - 26f - 128f * up, CupY - 54f);
                if (s.eye.gameObject.activeSelf && !still) s.eye.rectTransform.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(now * 4f));
            }
            pop = Mathf.MoveTowards(pop, 0f, dt * 3f); big.rectTransform.localScale = Vector3.one * (1f + 0.07f * pop * (still ? 0f : 1f));
        }
    }
}
