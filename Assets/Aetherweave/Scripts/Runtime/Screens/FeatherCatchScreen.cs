using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Feather Catch, full screen (Kyle, 27 Dec 2026: "very basic and could use some styleizing"). The rules are in
    /// FeatherGame. The temple steps in the storm; as the round goes on the clouds thin and the sun comes up. The featured hero
    /// runs along the bottom with a basket. Pictures for the wasp, the basket, Ehe and the Snatcher are taken from
    /// Resources/EventGame (wasp, basket, ehe, snatcher, feather_golden, feather_long, terrace_storm, terrace_dawn) once they are there; until then they're drawn from simple shapes.
    /// </summary>
    public class FeatherCatchScreen : GameScreen
    {
        readonly EventData e;
        public EventData Event { get { return e; } }
        FeatherGame game;
        RectTransform field, hero, snatcher, ehe;
        ChibiGraphic chibi;
        DragPad pad;
        Image storm, dawnSky, flash, timeFill;
        Text scoreText, timeText, streakText, note;
        readonly Dictionary<FeatherGame.Drop, RectTransform> shown = new Dictionary<FeatherGame.Drop, RectTransform>();
        readonly List<RectTransform> rain = new List<RectTransform>(), tail = new List<RectTransform>();
        RectTransform start;
        float count, flashNow, noteLeft, lean, heroScale = 1f, half, drumBeat;
        bool finished, painted;

        public FeatherCatchScreen(EventData e) { this.e = e; }
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return e != null ? e.music : null; } }

        static Sprite Art(string name) { return Resources.Load<Sprite>("EventGame/" + name); }

        public override void Build()
        {
            if (e == null) { GameRoot.I.Navigate(ScreenId.Events); return; }
            game = null; finished = false; shown.Clear(); rain.Clear(); tail.Clear(); count = 0f; noteLeft = 0f;
            var db = Game.DB;
            var wet = Art("terrace_storm"); var steps = db.Background("steps");
            UI.Cover(root, wet != null ? wet : steps != null ? steps : e.background, wet != null ? Color.white : new Color(0.62f, 0.66f, 0.8f, 1f));
            painted = wet != null;
            var dawn = Art("terrace_dawn"); if (dawn == null) dawn = db.Background("dawn");
            dawnSky = UI.Cover(root, dawn != null ? dawn : e.background, new Color(1f, 1f, 1f, 0f));
            storm = UI.Image(root, new Color(0.07f, 0.09f, 0.17f, 0.55f), UI.White, "Storm");
            UI.Fill(storm.rectTransform);

            field = UI.Fill(UI.Node("Field", root));
            var hit = UI.Image(field, new Color(0, 0, 0, 0.001f), UI.White, "Touch");
            UI.Fill(hit.rectTransform);
            hit.raycastTarget = true;
            pad = hit.gameObject.AddComponent<DragPad>();
            for (int i = 0; i < 26; i++)
            {
                var r = UI.Image(field, new Color(0.75f, 0.85f, 1f, 0.3f), UI.White, "Rain");
                r.raycastTarget = false;
                Low(r.rectTransform, new Vector2(3, Random.Range(50f, 90f)), new Vector2(Random.Range(-1200f, 1200f), Random.Range(0f, 1200f)));
                r.rectTransform.localEulerAngles = new Vector3(0, 0, -12f);
                rain.Add(r.rectTransform);
            }
            BuildEhe();
            BuildSnatcher();
            BuildHero();
            BuildHud();
            flash = UI.Image(root, new Color(1f, 0.25f, 0.2f, 0f), UI.White, "Flash");
            UI.Fill(flash.rectTransform); flash.raycastTarget = false;
            BuildStart();
        }

        /// <summary>Something standing on the ground line: anchored at the bottom middle, like the rules' own x and y.</summary>
        internal static void Low(RectTransform rt, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
        }

        internal static Image Blob(Transform parent, Color c, float w, float h, float x, float y)
        {
            var i = UI.Image(parent, c, UI.Circle, "Blob"); i.raycastTarget = false;
            UI.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, h));
            return i;
        }

        void BuildHero()
        {
            hero = UI.Node("Hero", field);
            Low(hero, new Vector2(200, 240), new Vector2(0, 40)); hero.pivot = new Vector2(0.5f, 0f);
            var shadow = Blob(hero, new Color(0, 0, 0, 0.35f), 170, 34, 0, -112);
            shadow.transform.SetAsFirstSibling();
            var set = e.featuredHero != null ? ChibiSet.Load(e.featuredHero.id + "_chibi") : null;
            if (set != null)
            {
                chibi = ChibiGraphic.Make(hero, new ChibiActor(set), 210f);
                UI.Place(chibi.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(200, 210));
            }
            else if (e.featuredHero != null)
            {
                chibi = null;
                var face = UI.Image(hero, Color.white, e.featuredHero.portrait, "Face"); face.preserveAspect = true; face.raycastTarget = false;
                UI.Fill(face.rectTransform);
            }
            var art = Art("basket");
            var basket = UI.Node("Basket", hero);
            UI.Place(basket, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(150, 80));
            if (art != null) { basket.sizeDelta = new Vector2(136, 136); basket.anchoredPosition = new Vector2(0, 58); var b = UI.Image(basket, Color.white, art, "Art"); b.preserveAspect = true; b.raycastTarget = false; UI.Fill(b.rectTransform); }
            else
            {
                var bowl = Blob(basket, new Color32(150, 98, 48, 255), 146, 70, 0, -4);
                Blob(bowl.transform, new Color32(196, 142, 78, 255), 140, 26, 0, 18);
                Blob(bowl.transform, new Color32(92, 56, 28, 255), 122, 18, 0, 19);
            }
        }

        void BuildSnatcher()
        {
            snatcher = UI.Node("Snatcher", field);
            Low(snatcher, new Vector2(150, 150), new Vector2(-3000, 40)); snatcher.pivot = new Vector2(0.5f, 0f);
            var art = Art("snatcher"); var set = art == null ? ChibiSet.Load("raider_badger_chibi") : null;
            if (art != null) { var i = UI.Image(snatcher, Color.white, art, "Art"); i.preserveAspect = true; i.raycastTarget = false; UI.Fill(i.rectTransform); }
            else if (set != null)
            {
                var g = ChibiGraphic.Make(snatcher, new ChibiActor(set), 140f); g.color = new Color(1f, 0.8f, 0.55f);
                UI.Place(g.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(140, 140));
            }
        }

        /// <summary>Ehe: a little chain of sky-blue rounds that swims round the hero, until his picture is in.</summary>
        void BuildEhe()
        {
            ehe = UI.Node("Ehe", field);
            Low(ehe, new Vector2(120, 120), new Vector2(0, 300));
            var art = Art("ehe");
            if (art != null) { var i = UI.Image(ehe, Color.white, art, "Art"); i.preserveAspect = true; i.raycastTarget = false; UI.Fill(i.rectTransform); }
            else
            {
                for (int k = 6; k >= 0; k--)
                {
                    float s = k == 0 ? 54f : 44f - k * 5f;
                    var b = Blob(ehe, Color.Lerp(new Color32(110, 220, 230, 255), new Color32(255, 214, 110, 255), k / 7f), s, s, 0, 0);
                    if (k == 0) { Blob(b.transform, Color.white, 16, 18, -10, 6); Blob(b.transform, Color.white, 16, 18, 10, 6); Blob(b.transform, new Color32(30, 24, 40, 255), 9, 11, -9, 5); Blob(b.transform, new Color32(30, 24, 40, 255), 9, 11, 11, 5); }
                    tail.Insert(0, b.rectTransform);
                }
            }
            ehe.gameObject.SetActive(false);
        }

        void BuildHud()
        {
            var back = UI.Button(root, "‹ Back", Leave, BtnStyle.Dark, 32);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(220, 104));
            scoreText = UI.Text(root, "", 76, UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold); scoreText.raycastTarget = false;
            UI.Shadow(scoreText, 4);
            UI.Place(scoreText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(500, 92));
            streakText = UI.Text(root, "", 28, UI.Parchment, TextAnchor.UpperCenter, true, FontStyle.Bold); streakText.raycastTarget = false;
            UI.Shadow(streakText, 3);
            UI.Place(streakText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(700, 40));
            timeText = UI.Text(root, "", 40, UI.Ink, TextAnchor.UpperRight, true, FontStyle.Bold); timeText.raycastTarget = false;
            UI.Shadow(timeText, 3);
            UI.Place(timeText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -24), new Vector2(260, 52));
            // the round as the sun coming up: a thin gold bar along the top
            var line = UI.Node("Time", root);
            line.anchorMin = new Vector2(0, 1); line.anchorMax = Vector2.one; line.pivot = new Vector2(0.5f, 1); line.sizeDelta = new Vector2(0, 10); line.anchoredPosition = Vector2.zero;
            timeFill = Widgets.Bar(line, 0, UI.Gold, 10);
            UI.Fill(timeFill.transform.parent.GetComponent<RectTransform>());
            note = UI.Text(root, "", 54, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold); note.raycastTarget = false;
            UI.Shadow(note, 4);
            UI.Place(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1300, 90));
        }

        void BuildStart()
        {
            string who = e.featuredHero != null ? e.featuredHero.ShortName : "you";
            hero.gameObject.SetActive(false);   // his feet stuck out under the card
            start = EventScreen.HowTo(root, e.miniGameName, "Slide your finger to run.", new[]
            {
                new EventScreen.Sign("+1", "Feather", false, e.currencyIcon),
                new EventScreen.Sign("+3", "Long feather", false, Art("feather_long")),
                new EventScreen.Sign("+10", "Golden, at the end", false, Art("feather_golden")),
                new EventScreen.Sign("+5", "Bump the Snatcher", false, SnatcherSign),
                new EventScreen.Sign("−3", "Wasp", true, Art("wasp")),
            }, "Catch many in a row, and somebody small comes to help " + who + ".", Begin);
        }

        static void SnatcherSign(RectTransform rt)
        {
            var art = Art("snatcher"); var set = art == null ? ChibiSet.Load("raider_badger_chibi") : null;
            if (set == null) { var i = UI.Image(rt, Color.white, art, "Art"); i.preserveAspect = true; i.raycastTarget = false; UI.Fill(i.rectTransform, 24, 24, 24, 24); return; }
            var g = ChibiGraphic.Make(rt, new ChibiActor(set), 160f); g.color = new Color(1f, 0.8f, 0.55f); g.raycastTarget = false;
            UI.Place(g.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(160, 160));
        }

        void Leave() { if (finished || game == null) { Go(); return; } GameRoot.I.Confirm("Stop here?", "This round's score won't count.", "Stop", Go, "Keep playing"); }
        void Go() { EventScreen.StartTab = 2; GameRoot.I.Navigate(ScreenId.Event, e); }

        void Begin()
        {
            if (start != null) { Object.Destroy(start.gameObject); start = null; }
            hero.gameObject.SetActive(true);
            half = Mathf.Max(400f, field.rect.width / 2f - 110f);
            game = new FeatherGame(e.miniGameSeconds, half, Mathf.Max(600f, field.rect.height), e.spawnRate, e.fallSpeed, e.thornChance, e.rainbowChance, System.Environment.TickCount);
            count = 1.6f;   // "Ready... Catch!"
            Note("Ready...", 0.8f);
            AudioManager.I.Sfx("page");
        }

        void Note(string text, float seconds) { note.text = text; noteLeft = seconds; }

        static bool Key(KeyCode k) { try { return Input.GetKey(k); } catch (System.InvalidOperationException) { return false; } }

        public override void Update()
        {
            if (field == null || hero == null) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float moved = pad != null ? pad.TakeDelta() : 0f;
            Sky(dt);
            if (chibi != null) chibi.speed = 1f;
            if (noteLeft > 0f) { noteLeft -= dt; note.color = new Color(UI.GoldLight.r, UI.GoldLight.g, UI.GoldLight.b, Mathf.Clamp01(noteLeft * 3f)); } else if (note.text != "") note.text = "";
            if (flashNow > 0f) { flashNow -= dt * 2.5f; flash.color = new Color(1f, 0.25f, 0.2f, Mathf.Max(0f, flashNow) * 0.3f); }
            if (game == null || finished) return;
            if (GameRoot.I.ModalOpen) return;   // "Stop here?" holds the round
            if (count > 0f) { float was = count; count -= dt; if (was > 0.8f && count <= 0.8f) { Note("Catch!", 0.8f); AudioManager.I.Sfx("reveal"); } if (count > 0.8f) return; }

            float dir = (Key(KeyCode.LeftArrow) || Key(KeyCode.A) ? -1f : 0f) + (Key(KeyCode.RightArrow) || Key(KeyCode.D) ? 1f : 0f);
            moved += dir * 1000f * dt;
            game.Step(dt, moved);
            foreach (var ev in game.events) React(ev);
            Show(dt, moved);
            if (game.Over) End();
        }

        /// <summary>The storm clears as the round goes on: the dark thins, the rain stops, the dawn fades in.</summary>
        void Sky(float dt)
        {
            float k = game != null ? game.Share : 0f;
            storm.color = new Color(0.07f, 0.09f, 0.17f, Mathf.Lerp(painted ? 0.12f : 0.55f, 0f, k));
            dawnSky.color = new Color(1f, 1f, 1f, Mathf.Clamp01((k - 0.25f) / 0.7f));
            float wind = game != null ? game.wind : 0f, wet = Mathf.Clamp01(1f - k * 1.6f);
            float w = field.rect.width / 2f + 60f, h = field.rect.height + 80f;
            foreach (var r in rain)
            {
                var p = r.anchoredPosition;
                p.y -= 1500f * dt; p.x += (wind * 1.5f - 260f) * dt;
                if (p.y < -60f) { p.y = h; p.x = Random.Range(-w, w); }
                if (p.x < -w) p.x = w; else if (p.x > w) p.x = -w;
                r.anchoredPosition = p;
                r.GetComponent<Image>().color = new Color(0.75f, 0.85f, 1f, 0.3f * wet);
            }
        }

        void Show(float dt, float moved)
        {
            // he leans into the run and hops along
            float v = Mathf.Clamp(moved / Mathf.Max(dt, 0.001f) / 1400f, -1f, 1f);
            lean = Mathf.Lerp(lean, v, dt * 12f);
            float hop = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 16f)) * 14f * Mathf.Min(1f, Mathf.Abs(lean) * 2f);
            hero.anchoredPosition = new Vector2(game.x, 40f + hop);
            hero.localEulerAngles = new Vector3(0, 0, -lean * 9f);
            heroScale = Mathf.MoveTowards(heroScale, 1f, dt * 1.2f);
            hero.localScale = new Vector3(heroScale, 2f - heroScale, 1f);
            if (chibi != null && Mathf.Abs(lean) > 0.15f) chibi.rectTransform.localScale = new Vector3((lean > 0f) == chibi.actor.set.FacesLeft ? -1f : 1f, 1f, 1f);

            foreach (var d in game.drops)
            {
                RectTransform rt;
                if (!shown.TryGetValue(d, out rt)) { rt = Make(d); shown[d] = rt; }
                rt.anchoredPosition = new Vector2(d.x, d.y);
                rt.localEulerAngles = new Vector3(0, 0, d.kind == FeatherGame.Kind.Wasp ? Mathf.Sin(d.phase * 6f) * 8f : Mathf.Cos(d.phase) * 28f + d.spin * 25f);
            }
            snatcher.anchoredPosition = game.snatchDir == 0 ? new Vector2(-3000f, 40f) : new Vector2(game.snatchX, 40f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 18f)) * 20f);
            snatcher.localScale = new Vector3(game.snatchDir >= 0 ? 1f : -1f, 1f, 1f);

            bool help = game.eheLeft > 0f;
            if (ehe.gameObject.activeSelf != help) ehe.gameObject.SetActive(help);
            if (help)
            {
                float t = Time.unscaledTime * 3.2f;
                ehe.anchoredPosition = new Vector2(game.x + Mathf.Sin(t) * 170f, 300f + Mathf.Sin(t * 2f) * 50f);
                for (int i = 0; i < tail.Count; i++) { float u = t - i * 0.14f; tail[i].anchoredPosition = new Vector2(Mathf.Sin(u) * 170f - Mathf.Sin(t) * 170f, Mathf.Sin(u * 2f) * 50f - Mathf.Sin(t * 2f) * 50f); }
            }
            if (game.Drums) { drumBeat += dt; if (drumBeat > 0.5f) { drumBeat = 0f; AudioManager.I.Sfx("impact", 0.7f); } } else drumBeat = 0.4f;
            scoreText.text = game.score.ToString();
            streakText.text = game.streak >= FeatherGame.StreakDrums ? "Drums!  " + game.streak + " in a row" : game.streak >= 3 ? game.streak + " in a row" : "";
            timeText.text = Mathf.CeilToInt(game.timeLeft).ToString();
            timeText.color = game.timeLeft < 5f ? UI.Gold : UI.Ink;
            timeFill.fillAmount = game.Share;
        }

        RectTransform Make(FeatherGame.Drop d)
        {
            RectTransform rt;
            if (d.kind == FeatherGame.Kind.Wasp)
            {
                var art = Art("wasp");
                rt = UI.Node("Wasp", field);
                Low(rt, new Vector2(84, 84), Vector2.zero);
                if (art != null) { var i = UI.Image(rt, Color.white, art, "Art"); i.preserveAspect = true; i.raycastTarget = false; UI.Fill(i.rectTransform); }
                else
                {
                    Blob(rt, new Color(0.9f, 0.95f, 1f, 0.7f), 30, 46, -16, 24); Blob(rt, new Color(0.9f, 0.95f, 1f, 0.7f), 30, 46, 16, 24);
                    var body = Blob(rt, new Color32(236, 176, 40, 255), 74, 48, 0, -4);
                    for (int k = -1; k <= 1; k++) Blob(body.transform, new Color32(54, 32, 20, 255), 9, 42, k * 18, 0);
                }
            }
            else
            {
                float s = d.kind == FeatherGame.Kind.Golden ? 150f : d.kind == FeatherGame.Kind.Long ? 104f : 76f;
                rt = UI.Node(d.kind.ToString(), field);
                Low(rt, new Vector2(s, s), Vector2.zero);
                if (d.kind != FeatherGame.Kind.Feather)
                {
                    var glow = UI.Image(rt, d.kind == FeatherGame.Kind.Golden ? new Color(1f, 0.85f, 0.35f, 0.7f) : new Color(0.45f, 0.95f, 0.85f, 0.5f), UI.Soft, "Glow");
                    glow.raycastTarget = false; UI.Fill(glow.rectTransform, -34, -34, -34, -34);
                }
                var own = d.kind == FeatherGame.Kind.Golden ? Art("feather_golden") : d.kind == FeatherGame.Kind.Long ? Art("feather_long") : null;
                var img = UI.Image(rt, own == null && d.kind == FeatherGame.Kind.Long ? new Color(0.6f, 1f, 0.92f) : Color.white, own != null ? own : e.currencyIcon, "Art");
                img.preserveAspect = true; img.raycastTarget = false; UI.Fill(img.rectTransform);
            }
            hero.SetAsLastSibling();
            return rt;
        }

        void Drop(FeatherGame.Drop d) { RectTransform rt; if (d != null && shown.TryGetValue(d, out rt)) { shown.Remove(d); if (rt != null) Object.Destroy(rt.gameObject); } }

        void React(FeatherGame.Event ev)
        {
            switch (ev.what)
            {
                case FeatherGame.What.Caught:
                    Drop(ev.drop); heroScale = 1.12f;
                    Pop("+" + ev.points, ev.points >= 10 ? UI.GoldBright : ev.points > 1 ? (Color)new Color32(140, 240, 220, 255) : UI.Gold, ev.x, ev.points >= 10 ? 80 : 40);
                    if (ev.points >= 10) AudioManager.I.PlayClip(Resources.Load<AudioClip>("Audio/UI/small_win"), 0.9f);   // a point in play: the big fanfare is for the end
                    else AudioManager.I.Sfx(ev.points > 1 ? "heart" : "coin", 1f + Mathf.Min(0.5f, game.streak * 0.02f));
                    if (ev.points >= 10 && chibi != null) chibi.actor.Play("cheer");
                    break;
                case FeatherGame.What.Stung:
                    Drop(ev.drop); flashNow = 1f; if (chibi != null) chibi.actor.Play("hurt");
                    Pop("-3", UI.Red, ev.x, 46); AudioManager.I.Sfx("hurt"); Pad.Rumble(0.3f, 0.2f, 0.12f);
                    break;
                case FeatherGame.What.Missed: Drop(ev.drop); break;
                case FeatherGame.What.SnatcherStole: Drop(ev.drop); Pop("Hey!", UI.Parchment, ev.x, 34); break;
                case FeatherGame.What.Drums: Note("The drums join in!", 1.2f); break;
                case FeatherGame.What.EheCame: Note("Eh-eh!", 1.2f); AudioManager.I.Sfx("buff"); break;
                case FeatherGame.What.SnatcherCame: Note("A Snatcher!", 1f); AudioManager.I.Sfx("click", 0.8f); break;
                case FeatherGame.What.SnatcherCaught: Pop("+5", UI.Gold, ev.x, 60); AudioManager.I.Sfx("impact"); heroScale = 1.18f; break;
                case FeatherGame.What.Golden: Note("The golden feather!", 1.6f); AudioManager.I.Sfx("reveal"); break;
            }
        }

        void Pop(string text, Color c, float x, int size)
        {
            var t = UI.Text(field, text, size, c, TextAnchor.MiddleCenter, true, FontStyle.Bold); t.raycastTarget = false;
            UI.Shadow(t, 3);
            var rt = t.rectTransform; Low(rt, new Vector2(260, 100), new Vector2(x, 280));
            UI.Tween(0.7f, k => { if (t == null) return; rt.anchoredPosition = new Vector2(x, 280f + 90f * k); t.color = new Color(c.r, c.g, c.b, 1f - k * k); }, () => { if (t != null) Object.Destroy(t.gameObject); });
        }

        void End()
        {
            finished = true;
            foreach (var kv in shown) if (kv.Value != null) Object.Destroy(kv.Value.gameObject);
            shown.Clear(); ehe.gameObject.SetActive(false);
            int before = EventSys.Save(e).bestScore;
            var lines = EventSys.SubmitScore(e, game.score);
            if (chibi != null) chibi.actor.Play("cheer");
            AudioManager.I.Sfx(lines.Count > 0 ? "victory" : "coin");
            var m = GameRoot.I.Modal(820);
            GameRoot.ModalTitle(m, "Good morning, sun!");
            UI.Size(GameRoot.ModalText(m, "Score  <b>" + game.score + "</b>" + (game.score > before ? "   New best!" : "   Best " + EventSys.Save(e).bestScore) + "\nMost in a row  <b>" + game.bestStreak + "</b>", 32, UI.Ink), -1, 96);
            if (lines.Count > 0) UI.Size(GameRoot.ModalText(m, "<b>Prizes</b>\n" + string.Join("\n", lines.ToArray()), 28, UI.Green), -1, 38 * (lines.Count + 1) + 8);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Play again", () => { GameRoot.I.CloseModal(); Rebuild(); Begin(); }, BtnStyle.Gold, 32), 300, 104);
            UI.Size(UI.Button(row, "Done", () => { GameRoot.I.CloseModal(); Go(); }, BtnStyle.Dark, 32), 240, 104);
        }

        /// <summary>The storm and the Snatcher wait while the app is away.</summary>
        public override void OnClose() { finished = true; }
    }
}
