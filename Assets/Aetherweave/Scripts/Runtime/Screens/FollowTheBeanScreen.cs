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
    /// Follow the Bean (Kyle, 1 Jan 2027): the ladder of who shuffles, and the table. The rules are CupsGame's (Core/FollowTheBean); this moves
    /// the cups through its list of moves: one of a pair passes before the other. The cup, bean and table are Liar's Beans'.
    /// </summary>
    public class FollowTheBeanScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return HearthSounds.Music("The Tavern"); } }
        public override AudioClip PlaceSound { get { return HearthSounds.Place("The Tavern"); } }

        const float PanelH = 176f, TableH = 540f, CupY = 345f, CupW = 176f, CupH = 206f;
        class Cup { public RectTransform rt, shadow; public float x, y, scale = 1f, tilt, lift, lean, was, scrape; public Image contact; }

        BeanTable lamp; Fx air; float seenAt = -9f, mote, nod; int run, answer; float W, H, show = 1f, faceLeft; Color tone = Color.white; FollowTheBean.Dealer dealer; CharacterData hero; CupsGame game;
        RectTransform stage, field, acts, bubble, bean, beanShadow, panel, hero_; Image face; Text msg, sub, says, title; readonly List<Cup> cups = new List<Cup>(); readonly List<Image> pips = new List<Image>(), strikes = new List<Image>(); Emotion look;

        static Texture2D Art(string n) { return Resources.Load<Texture2D>("Hearth/Beans/" + n); }
        static RawImage Pic(Transform p, string art, string name) { var i = UI.Node(name, p).gameObject.AddComponent<RawImage>(); i.texture = Art(art); i.raycastTarget = false; return i; }
        static RectTransform Put(RectTransform r, float x, float y, float w, float h) { return UI.Place(r, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, h)); }
        static void Fit(Text t, int least, int most) { t.raycastTarget = false; t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = most; }

        public override void OnClose() { run++; game = null; }

        public override void Build()
        {
            run++; W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f; show = GameLab.By("cups.show"); game = null; dealer = null; stage = null; cups.Clear();
            Ladder();
        }

        void Clean() { run++; game = null; cups.Clear(); pips.Clear(); strikes.Clear(); panel = null; lamp = null; air = null; nod = 0f; if (stage != null) Object.Destroy(stage.gameObject); stage = UI.Fill(UI.Node("Stage", root)); }

        void Backdrop(string place)
        {
            Color light; Rect uv; var art = HearthScene.Backdrop(place, "", HearthCity.Time, out light, out uv); tone = Color.Lerp(Color.white, light, 0.3f);
            if (art != null)
            {
                float k = Mathf.Max(W / 1920f, H / 1080f); var raw = UI.Node("Painting", stage).gameObject.AddComponent<RawImage>(); raw.texture = art; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false; UI.Place(raw.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 40), new Vector2(1920f * k * 1.05f, 1080f * k * 1.05f));
            }
            var dark = UI.Image(stage, Color.white, UI.White, "Shade"); UI.Fill(dark.rectTransform); var g = dark.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.05f, 0.03f, 0.02f, 0.25f); g.bottom = new Color(0.05f, 0.03f, 0.02f, 0.6f);
        }

        Button Back(string label, Action go) { var b = UI.Button(stage, label, go, BtnStyle.Dark, 30); UI.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100)); return b; }
        Image Plate(Vector2 corner, Vector2 at, Vector2 size) { var i = UI.Image(stage, new Color(0.07f, 0.045f, 0.03f, 0.88f), UI.Pill, "Plate"); i.raycastTarget = false; UI.Place(i.rectTransform, corner, corner, at, size); return i; }

        // ---------- the ladder ----------

        void Ladder()
        {
            Clean(); Backdrop("The Tavern"); Back(GameLab.On ? "‹ Lab" : "‹ City", () => GameRoot.I.Navigate(ScreenId.HearthMap));
            var plate = Plate(new Vector2(0, 1), new Vector2(262, -16), new Vector2(560, 100)); var t = UI.Text(plate.transform, "Follow the Bean", 38, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); t.raycastTarget = false; UI.Fill(t.rectTransform, 20, 6, 20, 42);
            var s = UI.Text(plate.transform, "Who shuffles?", 25, UI.Mute, TextAnchor.MiddleCenter); s.raycastTarget = false; UI.Fill(s.rectTransform, 16, 56, 16, 8);
            LadderCards.Draw(stage, W, H, FollowTheBean.Ladder().ConvertAll(d => new LadderCards.Rung { hero = FollowTheBean.Hero(d), about = d.trick, open = FollowTheBean.Open(d), tag = FollowTheBean.Clean(d.id) ? "Beaten, no misses" : FollowTheBean.Beaten(d.id) ? "Beaten" : "", play = () => Sit(d) }));
        }

        // ---------- the table ----------

        void Sit(FollowTheBean.Dealer d)
        {
            Clean(); dealer = d; hero = FollowTheBean.Hero(d); Backdrop(d.id == "hildergrant" ? "Hildergrant's Parlour" : "The Tavern"); game = new CupsGame(d, Random.Range(1, 1000000));
            float fh = Mathf.Min(H - TableH + 6f, 620f); hero_ = UI.Node("Hero", stage); UI.Place(hero_, Vector2.zero, new Vector2(0.5f, 0), new Vector2(W * 0.5f, TableH - 26f), new Vector2(fh, fh)); face = UI.Image(hero_, tone, null, "Face"); face.preserveAspect = true; face.raycastTarget = false; Look(Emotion.Neutral);
            var pic = face.sprite; float fw = pic != null ? fh * pic.rect.width / Mathf.Max(1f, pic.rect.height) : fh; bool cut = d.id == "breno"; hero_.sizeDelta = new Vector2(cut ? fw * 0.84f : fw, fh); hero_.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(cut ? 72 : 30, 0);   // his busts are cut straight, a little inside the picture
            UI.Place(face.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(fw * 1.06f, fh));
            var table = UI.Node("Table", stage); UI.Place(table, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(W, TableH)); var shade = UI.Image(table, new Color(0f, 0f, 0f, 0.5f), UI.Soft, "Shadow"); UI.Place(shade.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W * 1.3f, 90));
            var wood = Pic(table, "table", "Wood"); UI.Fill(wood.rectTransform); var edge = UI.Image(table, new Color(0.84f, 0.58f, 0.33f, 1f), UI.White, "Edge"); UI.Place(edge.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(W, 7));
            if (W >= 1700f) lamp = new BeanTable(stage, W - 130f, CupY + 62f, 212f); field = UI.Fill(UI.Node("Cups", stage)); air = new Fx(UI.Fill(UI.Node("Air", stage)), Color.white, 110);
            // the strip: words and choices
            var strip = UI.Image(stage, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.94f), UI.White, "Strip"); strip.raycastTarget = true; UI.Place(strip.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(W, PanelH)); var rim = UI.Image(strip.transform, UI.SandstoneDark, UI.White, "Rim"); UI.Place(rim.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(W, 3));
            float w = Mathf.Min(W - 72f, 1560f); var mine = UI.Node("Yours", strip.transform); UI.Place(mine, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, PanelH));
            msg = UI.Text(mine, "", 38, UI.Ink, TextAnchor.LowerLeft, false, FontStyle.Bold); UI.Place(msg.rectTransform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(10, 2), new Vector2(w - 480f, 58)); Fit(msg, 24, 38); sub = UI.Text(mine, "", 28, UI.Mute, TextAnchor.UpperLeft); UI.Place(sub.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(10, -2), new Vector2(w - 480f, 66)); Fit(sub, 20, 28);
            acts = UI.Node("Choices", mine); UI.Place(acts, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(440, 112));
            // the top
            Back("‹ Back", Ladder); var plate = Plate(new Vector2(0, 1), new Vector2(262, -16), new Vector2(330, 100)); title = UI.Text(plate.transform, hero.ShortName, 38, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Fill(title.rectTransform, 20, 4, 20, 6); Fit(title, 24, 38);
            var score = Plate(Vector2.one, new Vector2(-36, -16), new Vector2(430, 100)); Dots(score.transform, "Points", CupsGame.Goal, 22f, pips); Dots(score.transform, "Misses", CupsGame.Misses, -22f, strikes);
            var b = UI.Image(stage, UI.Parchment, UI.ParchmentTablet, "Bubble"); b.raycastTarget = false; UI.BubblePaper(b, 84); UI.Trim(b, UI.Sandstone, true); bubble = b.rectTransform; says = UI.Text(b.transform, "", 30, UI.DarkText, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(says.rectTransform, 24, 4, 24, 6); Fit(says, 22, 30); bubble.gameObject.SetActive(false);
            GameRoot.I.StartCoroutine(Play(run));
        }

        static void Dots(Transform p, string name, int n, float y, List<Image> into)
        {
            var t = UI.Text(p, name, 27, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); t.raycastTarget = false; UI.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, y), new Vector2(130, 40)); into.Clear();
            for (int i = 0; i < n; i++) { var ring = UI.Image(p, UI.Sandstone, UI.Circle, "Dot"); ring.raycastTarget = false; UI.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(190 + i * 44, y), new Vector2(30, 30)); var d = UI.Image(ring.transform, UI.Obsidian, UI.Circle, "In"); UI.Fill(d.rectTransform, 3, 3, 3, 3); into.Add(d); }
        }
        void Score() { for (int i = 0; i < pips.Count; i++) pips[i].color = i < game.points ? UI.GoldBright : UI.Obsidian; for (int i = 0; i < strikes.Count; i++) strikes[i].color = i < game.misses ? UI.Red : UI.Obsidian; }

        void Look(Emotion e) { look = e; face.sprite = hero.Expression(e) ?? hero.GetPortrait(0); }
        void Words(string s, string help) { msg.text = s; sub.text = help; }
        void Speak(string s) { if (string.IsNullOrEmpty(s)) { bubble.gameObject.SetActive(false); return; } says.text = s; float w = Mathf.Clamp(s.Length * 15f + 80f, 200f, 560f); UI.Place(bubble, Vector2.zero, new Vector2(0, 0.5f), new Vector2(Mathf.Min(W * 0.5f + hero_.sizeDelta.y * 0.34f, W - w - 24f), TableH + hero_.sizeDelta.y * 0.5f), new Vector2(w, 84)); bubble.gameObject.SetActive(true); }

        float SlotX(float i, int n) { float step = Mathf.Min(n > 3 ? 310f : 370f, (W - 260f) / n); return W * 0.5f + (i - (n - 1) * 0.5f) * step; }

        void Lay()
        {
            foreach (var c in cups) { Object.Destroy(c.rt.gameObject); Object.Destroy(c.shadow.gameObject); } cups.Clear(); if (bean != null) { Object.Destroy(bean.gameObject); Object.Destroy(beanShadow.gameObject); }
            var bs = UI.Image(field, new Color(0.04f, 0.015f, 0f, 0.8f), UI.Soft, "BeanShadow"); bs.raycastTarget = false; beanShadow = bs.rectTransform; for (int i = 0; i < game.cups; i++) { var s = UI.Image(field, new Color(0.04f, 0.015f, 0f, 0.9f), UI.Soft, "Shadow"); s.raycastTarget = false; cups.Add(new Cup { shadow = s.rectTransform, x = SlotX(i, game.cups), y = CupY, was = SlotX(i, game.cups), contact = BeanTable.Contact(s.rectTransform, 34f, -6f, 214f, 50f) }); }
            bean = Pic(field, "bean", "Bean").rectTransform; for (int i = 0; i < cups.Count; i++) { var pot = Pic(field, "cup", "Cup"); pot.texture = BeanTable.CupOf(dealer.id); cups[i].rt = pot.rectTransform; } Draw();
        }

        // ---------- the game ----------

        bool Busy { get { return GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen; } }
        float Step { get { return Busy ? 0f : Mathf.Min(0.05f, Time.unscaledDeltaTime); } }
        IEnumerator Wait(float s, int id) { for (float t = 0f; t < s && id == run;) { t += Step; yield return null; } }

        /// <summary>Lifts or lowers a cup (both: all of them).</summary>
        IEnumerator Lift(int cup, bool up, float secs, int id)
        {
            float from = cup >= 0 ? cups[cup].lift : cups[0].lift; if (up) { seenAt = Time.unscaledTime; for (int i = 0; i < cups.Count; i++) if ((cup < 0 || i == cup) && cups[i].lift < 0.1f) Dust(cups[i]); }
            for (float t = 0f; t < 1f && id == run;) { t = Mathf.Min(1f, t + Step / secs); float k = UI.EaseOut(t); for (int i = 0; i < cups.Count; i++) if (cup < 0 || i == cup) cups[i].lift = Mathf.Lerp(cup < 0 ? cups[i].lift : from, up ? 1f : 0f, k); yield return null; }
            if (!up && id == run) for (int i = 0; i < cups.Count; i++) if (cup < 0 || i == cup) Dust(cups[i]);
        }

        void Dust(Cup c) { air.Puff(new Vector2(c.x - 74f, c.y - 88f), 72f, -1f); air.Puff(new Vector2(c.x + 74f, c.y - 88f), 72f, 1f); }

        IEnumerator Play(int id)
        {
            Score(); Speak(dealer.hello); bool first = true;
            while (id == run && !game.Over)
            {
                game.Deal(); Lay(); Look(Emotion.Neutral); UI.Clear(acts); Words("Watch the bean.", first ? "Five points win. Three misses and you lose." : game.cups > 3 && dealer.cups == 3 && game.points == 2 ? "Now there are four cups." : "");
                beanAt = -2; yield return Lift(game.bean, true, 0.35f, id); yield return Wait(first ? 1.5f : 0.75f, id); AudioManager.I.PlayClip(CourtSounds.Thud, 0.35f, 1.1f); yield return Lift(game.bean, false, 0.25f, id); beanAt = -1; yield return Wait(0.25f, id); if (id != run) yield break;
                Speak(null); Words("Follow the cup...", dealer.Cheats ? "Watch his paws, too." : "");
                foreach (var m in game.moves) { yield return Shuffle(m, id); if (id != run) yield break; }
                yield return Wait(0.2f, id); if (id != run) yield break;
                Words("Where is the bean?", dealer.Cheats ? "Tap a cup. If you saw him take it, say so: that's two points." : "Tap a cup."); answer = -1; Choices(); while (id == run && answer < 0) yield return null; if (id != run) yield break;
                int pick = answer; UI.Clear(acts); foreach (var h in pads) if (h != null) Object.Destroy(h); pads.Clear(); bool right; beanAt = -2;
                if (pick >= 100)
                {
                    bool had = game.bean < 0; right = game.Accuse(); Words("\u201cYou cheated!\u201d", ""); AudioManager.I.PlayClip(CourtSounds.Thud, 0.7f, 0.8f); yield return Wait(0.6f, id); yield return Lift(-1, true, 0.35f, id); if (id != run) yield break;
                    Words(had ? "He did! The bean is in his sleeve." : "He didn't. The bean was there all along.", had ? "Two points." : "That's a miss."); Look(had ? Emotion.Surprised : Emotion.Sad); Speak(had ? dealer.caught : dealer.rude);
                }
                else
                {
                    bool gone = game.bean < 0; int cup = game.at[pick]; right = game.Pick(pick); yield return Lift(cup, true, 0.35f, id); if (id != run) yield break; if (!right) { yield return Wait(0.45f, id); yield return Lift(-1, true, 0.35f, id); if (id != run) yield break; }
                    Words(right ? "There it is!" : gone ? "No bean under any of them!" : "Not that one.", right ? "One point." : gone ? "He took it while he shuffled. That's a miss." : "That's a miss."); Look(right ? Emotion.Surprised : Emotion.Happy); Speak(right ? dealer.right : dealer.wrong);
                }
                AudioManager.I.PlayClip(right ? CourtSounds.Chime : CourtSounds.Thud, 0.5f); nod = 1f; if (lamp != null) lamp.Flare(); if (right) { Haptics.Hit(true); var spot = game.bean >= 0 ? new Vector2(cups[game.bean].x, CupY - 60f) : new Vector2(W * 0.5f, TableH + 60f); air.Ring(spot, 260f, 0.5f, Fx.Gold, 0.7f); air.Burst("spark", spot, 24, 620f, 1f, new Vector2(24, 24), Fx.Gold, Color.white, new Color(1f, 0.5f, 0.3f)); air.Add("glint", spot + new Vector2(0, 20f), Vector2.zero, 0.8f, new Vector2(300, 300), Fx.Gold, 0f, 0f, 50f, 0.4f); } else if (pick < 100) { var spot = new Vector2(SlotX(pick, game.cups), CupY - 70f); for (int i = 0; i < 4; i++) air.Puff(spot + new Vector2(Random.Range(-40f, 40f), 0f), 120f, Random.Range(-1f, 1f)); } Score(); first = false; yield return Wait(1.9f, id);
            }
            if (id != run) yield break; bool won = game.Won; string bond = FollowTheBean.Finish(dealer, won, game.misses); AudioManager.I.PlayClip(won ? CourtSounds.Ring : CourtSounds.Groan, 0.5f); Look(won ? Emotion.Sad : Emotion.Happy); if (won) for (int i = 0; i < 6; i++) air.Burst("petal", new Vector2(W * (0.1f + 0.16f * i), TableH - 40f), 8, 680f, 2.4f, new Vector2(34, 21), new Color(1f, 0.62f, 0.2f), new Color(1f, 0.84f, 0.35f), new Color(0.9f, 0.34f, 0.28f)); Speak(won ? dealer.beaten : dealer.wins);
            var l = FollowTheBean.Ladder(); int at = l.FindIndex(x => x.id == dealer.id); var next = won && at + 1 < l.Count ? l[at + 1] : null;
            Words(won ? "You beat " + hero.ShortName + "!" : hero.ShortName + " wins.", bond != "" ? bond : won && next == null ? "There's nobody left to beat. You're the best in the city." : won ? FollowTheBean.Hero(next).ShortName + " wants a word with you." : "So close. Try him again.");
            if (won && next != null) Two("Play " + FollowTheBean.Hero(next).ShortName, () => Sit(next), "Leave", Ladder); else Two("Again", () => Sit(dealer), "Leave", Ladder);
        }

        void Two(string a, Action ga, string b, Action gb)
        {
            UI.Clear(acts); var x = UI.Button(acts, a, ga, BtnStyle.Gold, 28); UI.Place((RectTransform)x.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-40, 0), new Vector2(300, 110)); var y = UI.Button(acts, b, gb, BtnStyle.Dark, 28); UI.Place((RectTransform)y.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(170, 110));
        }

        readonly List<GameObject> pads = new List<GameObject>();
        void Choices()
        {
            for (int i = 0; i < game.cups; i++) { int k = i; var hit = UI.Image(field, new Color(0, 0, 0, 0.001f), UI.White, "Pad"); Put(hit.rectTransform, SlotX(i, game.cups), CupY, 280, 300); UI.Click(hit, () => { if (answer < 0) answer = k; }, false); pads.Add(hit.gameObject); }
            if (!dealer.Cheats) return; var b = UI.Button(acts, "You cheated!", () => { if (answer < 0) answer = 100; }, BtnStyle.Banner, 32); UI.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(400, 110));
        }

        /// <summary>-2: on the table under its cup, to be seen when that is lifted; -1: hidden; else as placed by a trick.</summary>
        int beanAt = -1; Vector2 beanPos; float beanSize;

        IEnumerator Shuffle(CupsGame.Move m, int id)
        {
            int a = game.at[m.a], b = game.at[m.b], c = m.c >= 0 ? game.at[m.c] : -1, d = m.d >= 0 ? game.at[m.d] : -1, n = game.cups; bool trick = m.steals || m.passes; float secs = trick ? Mathf.Max(m.secs, 0.46f * show) : m.feint ? m.secs * 0.9f : m.secs;
            cups[a].rt.SetAsLastSibling(); cups[b].rt.SetSiblingIndex(game.cups + 2); AudioManager.I.PlayClip(CourtSounds.Thud, 0.16f, Random.Range(1.5f, 1.8f)); if (m.steals) { Look(dealer.guilty); faceLeft = secs + 0.35f * show; }
            for (float t = 0f; t < 1f && id == run;)
            {
                t = Mathf.Min(1f, t + Step / secs); float k = m.feint ? Mathf.Sin(t * Mathf.PI) * 0.34f : t * t * (3f - 2f * t); Cross(cups[a], cups[b], SlotX(m.a, n), SlotX(m.b, n), k); if (c >= 0) Cross(cups[c], cups[d], SlotX(m.c, n), SlotX(m.d, n), k);
                if (trick)
                {
                    float q = Mathf.Clamp01((t - 0.2f) / 0.6f), flick = Mathf.Sin(q * Mathf.PI); cups[a].tilt = -20f * flick; beanAt = q > 0f && q < 1f ? 1 : -1;
                    if (m.steals) { beanPos = Vector2.Lerp(new Vector2(cups[a].x + 30f, cups[a].y - 80f), new Vector2(W * 0.5f, TableH + 6f), q * q); beanSize = Mathf.Lerp(1f, 0.55f, q); }   // off towards him
                    else { cups[b].tilt = 20f * flick; beanPos = Vector2.Lerp(new Vector2(cups[a].x, cups[a].y - 76f), new Vector2(cups[b].x, cups[b].y - 76f), q) + new Vector2(0f, flick * 24f); beanSize = 0.9f; }
                }
                yield return null;
            }
            if (id != run) yield break; cups[a].tilt = cups[b].tilt = 0f; beanAt = -1; game.Do(m); for (int i = 0; i < n; i++) { var u = cups[game.at[i]]; u.x = SlotX(i, n); u.y = CupY; u.scale = 1f; } yield return Wait(Mathf.Min(0.07f, secs * 0.14f), id);
        }

        /// <summary>One goes before the other.</summary>
        static void Cross(Cup a, Cup b, float xa, float xb, float k) { float s = Mathf.Sin(k * Mathf.PI); a.x = Mathf.Lerp(xa, xb, k); b.x = Mathf.Lerp(xb, xa, k); a.y = CupY - 62f * s; b.y = CupY + 44f * s; a.scale = 1f + 0.1f * s; b.scale = 1f - 0.1f * s; }

        // ---------- every frame ----------

        public override void Update()
        {
            if (game == null || cups.Count == 0) return; float dt = Step; bool still = Settings.ReduceMotion; if (lamp != null) lamp.Tick(dt); if (air != null) air.Tick(dt); nod = Mathf.MoveTowards(nod, 0f, dt * 2.2f); if (hero_ != null && !still) hero_.localScale = new Vector3(1f, 1f + 0.006f * Mathf.Sin(Time.unscaledTime * 1.8f) + 0.035f * Mathf.Sin(nod * Mathf.PI * 2f) * nod, 1f);
            mote -= dt; if (mote <= 0f && air != null) { mote = Random.Range(0.4f, 0.9f); air.Add("spark", new Vector2(Random.Range(0f, W), Random.Range(TableH, H * 0.85f)), new Vector2(Random.Range(-14f, 14f), Random.Range(-8f, 18f)), Random.Range(3f, 5f), Vector2.one * Random.Range(7f, 15f), new Color(1f, 0.82f, 0.5f, 0.5f), 0f, 0f, 0f, 0f, 14f); }
            // a cup leans back against its way, and scuffs the cloth when it is fast
            foreach (var c in cups) { float way = dt > 0f ? (c.x - c.was) / dt : 0f; c.was = c.x; c.lean = Mathf.Lerp(c.lean, still ? 0f : Mathf.Clamp(way * 0.0042f, -6f, 6f), 1f - Mathf.Exp(-16f * dt)); c.scrape -= dt; if (Mathf.Abs(way) > 420f && c.scrape <= 0f) { c.scrape = 0.07f; air.Add("puff", new Vector2(c.x - Mathf.Sign(way) * 70f, c.y - 90f), new Vector2(-Mathf.Sign(way) * 40f, 16f), 0.4f, Vector2.one * 46f * c.scale, new Color(1f, 0.9f, 0.74f, 0.4f), 0f, 2f, 30f, 0.9f); } }
            if (faceLeft > 0f) { faceLeft -= Step; if (faceLeft <= 0f && look == dealer.guilty) Look(Emotion.Neutral); } Draw();
        }

        void Draw()
        {
            if (game == null || bean == null) return;
            foreach (var c in cups)
            {
                Put(c.rt, c.x, c.y + c.lift * 128f, CupW * c.scale, CupH * c.scale); c.rt.localEulerAngles = new Vector3(0, 0, c.tilt - c.lift * 12f + c.lean); c.contact.color = new Color(0.02f, 0.008f, 0f, 0.85f * (1f - Mathf.Clamp01(c.lift * 1.6f))); Put(c.shadow, c.x - 34f - c.lift * 20f, c.y - 84f, 300f * c.scale, 88f * c.scale); c.shadow.localScale = Vector3.one * (1f - 0.25f * c.lift);
            }
            bool under = beanAt == -2 && game.bean >= 0 && game.bean < cups.Count && cups[game.bean].lift > 0.02f, seen = under || beanAt == 1; bean.gameObject.SetActive(seen); beanShadow.gameObject.SetActive(seen); if (!seen) return;
            if (under) { var c = cups[game.bean]; float q = Time.unscaledTime - seenAt - 0.06f; beanPos = new Vector2(c.x, c.y - 72f + (Settings.ReduceMotion || q < 0f ? 0f : 34f * Mathf.Abs(Mathf.Sin(q * 8f)) * Mathf.Exp(-q * 4f))); beanSize = 1f; }
            Put(bean, beanPos.x, beanPos.y, 74f * beanSize, 54f * beanSize); Put(beanShadow, beanPos.x - 8f, beanPos.y - 20f, 120f * beanSize, 40f * beanSize); if (beanAt == 1) bean.SetAsLastSibling();
        }
    }
}
