using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>A pad for two thumbs: dragging any finger steers, and every new touch is a tap.</summary>
    public class RowPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IBeginDragHandler
    {
        float pending; int taps;
        public void OnPointerDown(PointerEventData e) { taps++; }
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e) { pending += e.delta.x / Mathf.Max(1f, ScreenFit.Area.width); }
        /// <summary>How far the fingers slid since the last call, in screen widths.</summary>
        public float TakeSlide() { float d = pending; pending = 0f; return d; }
        public int TakeTaps() { int n = taps; taps = 0; return n; }
    }

    /// <summary>
    /// Fast Water, full screen (The Great Regatta, Ari's event, 27 Dec 2026). The rules are in RapidsGame, the water in
    /// RiverGraphic. You see the canoe from behind and the river rushes toward you, and as Ari's tale grows the light turns from
    /// an ordinary afternoon to a night with the moon sitting in the river. The people in the tavern call out while he tells it.
    /// Pictures: Resources/EventGame/rapids_* (stand-ins from Tools/art/rapids_standins.py until Muse's are in).
    /// </summary>
    public class RapidsScreen : GameScreen
    {
        /// <summary>The level to play next (0 to 2), set by the event's page.</summary>
        [AutoStaticsCleanup] public static int Level;
        RapidsGame.Level L { get { return RapidsGame.Levels[Mathf.Clamp(Level, 0, RapidsGame.Levels.Length - 1)]; } }
        readonly EventData e;
        public EventData Event { get { return e; } }
        RapidsGame game;
        RowPad pad;
        RiverGraphic river;
        RectTransform stage, trees, canoe, ari, ring, start;
        Image skyTop, ringImg, bowDot, flash, timeFill, ariImg;
        UIGradient sky;
        Text scoreText, streakText, note, says;
        RectTransform saysBox;
        readonly List<Image> hearts = new List<Image>();
        readonly Dictionary<RapidsGame.Thing, RectTransform> shown = new Dictionary<RapidsGame.Thing, RectTransform>();
        readonly RectTransform[] bankTrees = new RectTransform[22];
        float count, flashNow, noteLeft, saysLeft, thump, shake, tip, idle, lookX;
        bool finished;

        public RapidsScreen(EventData e) { this.e = e; }
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return e != null ? e.music : null; } }

        static Sprite Art(string name) { return Resources.Load<Sprite>("EventGame/rapids_" + name); }
        static void Low(RectTransform rt, Vector2 size, Vector2 pos) { FeatherCatchScreen.Low(rt, size, pos); }

        // the light of the tale's four parts: sky above, sky below, water near and far, bank near and far
        static readonly Color[][] Lights =
        {
            new[] { new Color(0.38f, 0.66f, 0.86f), new Color(0.86f, 0.93f, 0.88f), new Color(0.10f, 0.42f, 0.50f), new Color(0.50f, 0.75f, 0.76f), new Color(0.28f, 0.47f, 0.20f), new Color(0.50f, 0.64f, 0.44f) },
            new[] { new Color(0.52f, 0.50f, 0.72f), new Color(1.00f, 0.78f, 0.48f), new Color(0.14f, 0.36f, 0.46f), new Color(0.86f, 0.66f, 0.48f), new Color(0.32f, 0.38f, 0.16f), new Color(0.72f, 0.56f, 0.36f) },
            new[] { new Color(0.30f, 0.16f, 0.44f), new Color(0.92f, 0.42f, 0.48f), new Color(0.16f, 0.20f, 0.46f), new Color(0.72f, 0.36f, 0.56f), new Color(0.22f, 0.24f, 0.26f), new Color(0.52f, 0.30f, 0.44f) },
            new[] { new Color(0.05f, 0.05f, 0.20f), new Color(0.26f, 0.36f, 0.66f), new Color(0.05f, 0.12f, 0.34f), new Color(0.42f, 0.56f, 0.84f), new Color(0.08f, 0.13f, 0.22f), new Color(0.24f, 0.32f, 0.56f) },
        };

        static readonly string[][] Remarks =
        {
            new[] { "hector|That's about right.", "pip|I can nearly SEE it!" },
            new[] { "hector|There was one caiman. It was asleep.", "pip|Rocks like HOUSES!" },
            new[] { "pip|What did you DO?", "hector|It did not have a crown." },
            new[] { "hector|I give up.", "pip|You went over the MOON?" },
        };

        public override void Build()
        {
            if (e == null) { GameRoot.I.Navigate(ScreenId.Events); return; }
            game = null; finished = false; shown.Clear(); hearts.Clear(); count = noteLeft = saysLeft = thump = shake = tip = idle = lookX = 0f;
            skyTop = UI.Image(root, Color.white, UI.White, "Sky"); UI.Fill(skyTop.rectTransform); skyTop.raycastTarget = false;
            sky = skyTop.gameObject.AddComponent<UIGradient>();
            stage = UI.Fill(UI.Node("Stage", root));
            var moonFar = Art("moon");
            var rv = UI.Fill(UI.Node("River", stage));
            river = rv.gameObject.AddComponent<RiverGraphic>(); river.raycastTarget = false;
            trees = UI.Fill(UI.Node("Trees", stage));
            for (int i = 0; i < bankTrees.Length; i++)
            {
                var a = Art(i % 2 == 0 ? "tree1" : "tree2");
                var t = UI.Image(trees, Color.white, a != null ? a : UI.Circle, "Tree"); t.preserveAspect = true; t.raycastTarget = false;
                Low(t.rectTransform, new Vector2(460, 690), Vector2.zero); t.rectTransform.pivot = new Vector2(0.5f, 0.02f);
                bankTrees[i] = t.rectTransform;
            }
            canoe = UI.Node("Canoe", stage);
            Low(canoe, new Vector2(520, 416), new Vector2(0, 40)); canoe.pivot = new Vector2(0.5f, 0.08f);
            var ca = Art("canoe"); var ci = UI.Image(canoe, Color.white, ca != null ? ca : UI.Rounded, "Hull"); ci.preserveAspect = true; ci.raycastTarget = false; UI.Fill(ci.rectTransform);
            ari = UI.Node("Ari", canoe);
            UI.Place(ari, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -26), new Vector2(270, 338));
            var aa = Art("ari");
            ariImg = UI.Image(ari, Color.white, aa != null ? aa : e.featuredHero != null ? e.featuredHero.portrait : UI.Circle, "Art"); ariImg.preserveAspect = true; ariImg.raycastTarget = false; UI.Fill(ariImg.rectTransform);
            // the beat: a ring that closes on the bow
            bowDot = UI.Image(stage, UI.GoldBright, UI.Circle, "Bow"); bowDot.raycastTarget = false; Low(bowDot.rectTransform, new Vector2(34, 34), Vector2.zero);
            ringImg = UI.Image(stage, UI.GoldBright, UI.Ring, "Ring"); ringImg.raycastTarget = false; ring = ringImg.rectTransform; Low(ring, new Vector2(80, 80), Vector2.zero);

            var hit = UI.Image(root, new Color(0, 0, 0, 0.001f), UI.White, "Touch"); UI.Fill(hit.rectTransform); hit.raycastTarget = true;
            pad = hit.gameObject.AddComponent<RowPad>();
            BuildHud();
            flash = UI.Image(root, new Color(1f, 0.25f, 0.2f, 0f), UI.White, "Flash"); UI.Fill(flash.rectTransform); flash.raycastTarget = false;
            BuildStart();
            Light(0f); Draw(0f, 0f);
        }

        /// <summary>The Home page's jewel hearts, full and empty.</summary>
        static Sprite Believed(bool on)
        {
            var art = Resources.Load<Sprite>(on ? "Rail/heart_on" : "Rail/heart_off");
            return art != null ? art : UI.Heart != null ? UI.Heart : UI.Circle;
        }

        void BuildHud()
        {
            var back = UI.Button(root, "‹ Back", Leave, BtnStyle.Dark, 30);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(210, 100));
            scoreText = UI.Text(root, "", 76, UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold); scoreText.raycastTarget = false; UI.Shadow(scoreText, 4);
            UI.Place(scoreText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(500, 92));
            streakText = UI.Text(root, "", 28, UI.Parchment, TextAnchor.UpperCenter, true, FontStyle.Bold); streakText.raycastTarget = false; UI.Shadow(streakText, 3);
            UI.Place(streakText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(700, 40));
            // who still believes him: three bowls, one goes over at every bump
            for (int i = 0; i < L.bumps; i++)
            {
                var h = UI.Image(root, Color.white, Believed(true), "Believe"); h.preserveAspect = true; h.raycastTarget = false;
                UI.Place(h.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30 - i * 62, -24), new Vector2(54, 54));
                hearts.Add(h);
            }
            var line = UI.Node("Way", root);
            line.anchorMin = new Vector2(0, 1); line.anchorMax = Vector2.one; line.pivot = new Vector2(0.5f, 1); line.sizeDelta = new Vector2(0, 10); line.anchoredPosition = Vector2.zero;
            timeFill = Widgets.Bar(line, 0, UI.Gold, 10); UI.Fill(timeFill.transform.parent.GetComponent<RectTransform>());
            note = UI.Text(root, "", 54, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold); note.raycastTarget = false; UI.Shadow(note, 4);
            UI.Place(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1500, 90));
            var box = UI.Image(root, new Color(0.07f, 0.055f, 0.045f, 0.84f), UI.RoundedSmall, "Says"); box.raycastTarget = false; saysBox = box.rectTransform;
            UI.Place(saysBox, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -138), new Vector2(600, 70));
            says = UI.Text(saysBox, "", 27, UI.Parchment, TextAnchor.MiddleLeft); says.raycastTarget = false; UI.Fill(says.rectTransform, 18, 4, 14, 4);
            saysBox.gameObject.SetActive(false);
        }

        void BuildStart()
        {
            var panel = UI.Panel(root, new Color32(25, 20, 17, 235));
            start = panel.rectTransform;
            UI.Place(start, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1180, 540));
            UI.VLayout(panel, 14, 34, TextAnchor.UpperCenter);
            UI.Size(UI.Text(start, e.miniGameName + "  ·  " + L.name, 56, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold), -1, 72);
            bool again = EventSys.Save(e).miniDone && EventSys.WaitingStory(e) == null;
            UI.Size(UI.Text(start, (again ? "Ari's telling it again. He's added a bit.\n" : "") + "Slide a finger left or right to steer. The canoe takes a moment to come round.\nTap when the ring closes on the bow. Four in a row are a Full Stroke!\nHit " + (L.bumps == 4 ? "four" : "three") + " things and nobody believes him any more.", 30, UI.Parchment, TextAnchor.MiddleCenter), -1, 240);
            var row = UI.Node("Row", start); UI.Size(row, -1, 112); UI.HLayout(row, 16, 0, TextAnchor.MiddleCenter);
            UI.Size(UI.Button(row, "Start", Begin, BtnStyle.Gold, 38), 340, 112);
        }

        void Leave() { if (finished || game == null) { Go(); return; } GameRoot.I.Confirm("Stop here?", "This run's score won't count.", "Stop", Go, "Keep rowing"); }
        void Go() { EventScreen.StartTab = 0; GameRoot.I.Navigate(ScreenId.Event, e); }

        void Begin()
        {
            if (start != null) { Object.Destroy(start.gameObject); start = null; }
            game = new RapidsGame(System.Environment.TickCount, Level);
            pad.TakeSlide(); pad.TakeTaps();
            count = 1.6f; Note("All hands...", 0.8f); AudioManager.I.Sfx("page");
        }

        void Note(string text, float seconds) { note.text = text; noteLeft = seconds; }

        void Say(string line)
        {
            int bar = line.IndexOf('|'); var c = Game.DB.Character(line.Substring(0, bar));
            says.text = "<b><color=#ffd970>" + (c != null ? c.ShortName : "") + "</color></b>  " + line.Substring(bar + 1);
            saysBox.gameObject.SetActive(true); saysLeft = 3.2f;
        }

        static bool Key(KeyCode k) { try { return Input.GetKey(k); } catch (System.InvalidOperationException) { return false; } }
        static bool Down(KeyCode k) { try { return Input.GetKeyDown(k); } catch (System.InvalidOperationException) { return false; } }

        public override void Update()
        {
            if (river == null || pad == null) return;
            float dt = Mathf.Min(0.04f, Time.unscaledDeltaTime);
            if (noteLeft > 0f) { noteLeft -= dt; note.color = new Color(UI.GoldLight.r, UI.GoldLight.g, UI.GoldLight.b, Mathf.Clamp01(noteLeft * 3f)); } else if (note.text != "") note.text = "";
            if (saysLeft > 0f && (saysLeft -= dt) <= 0f) saysBox.gameObject.SetActive(false);
            if (flashNow > 0f) { flashNow -= dt * 2.5f; flash.color = new Color(1f, 0.25f, 0.2f, Mathf.Max(0f, flashNow) * 0.3f); }
            float slide = pad.TakeSlide(); int taps = pad.TakeTaps();
            if (game == null || finished) { idle += dt * 4f; river.dist = idle; Light(game != null ? game.Share : 0f); Draw(dt, 0f); return; }
            if (GameRoot.I.ModalOpen) return;   // "Stop here?" holds the run
            if (count > 0f) { float was = count; count -= dt; if (was > 0.8f && count <= 0.8f) { Note("FULL STROKE!", 0.8f); AudioManager.I.Sfx("reveal"); } if (count > 0.8f) { Draw(dt, 0f); return; } }

            float dir = (Key(KeyCode.LeftArrow) || Key(KeyCode.A) ? -1f : 0f) + (Key(KeyCode.RightArrow) || Key(KeyCode.D) ? 1f : 0f);
            if (Down(KeyCode.Space)) taps++;
            game.Step(dt, slide * 3.4f + dir * 1.8f * dt);
            var seen = new List<RapidsGame.Event>(game.events);
            for (int i = 0; i < taps; i++) { int n = game.events.Count; game.Tap(); for (int k = n; k < game.events.Count; k++) seen.Add(game.events[k]); }
            foreach (var ev in seen) React(ev);
            river.dist = game.dist + idle;
            Light(game.Share);
            Draw(dt, slide);
            if (game.Over) End();
        }

        void Light(float share)
        {
            float p = Mathf.Clamp(share * L.parts, 0f, L.parts - 0.001f); int a = (int)p, b = Mathf.Min(L.parts - 1, a + 1);
            float k = Mathf.Clamp01((p - a - 0.75f) * 4f);   // each part turns into the next near its end
            System.Func<int, Color> c = i => Color.Lerp(Lights[a][i], Lights[b][i], k);
            sky.top = c(0); sky.bottom = c(1); skyTop.SetVerticesDirty();
            river.near = c(2); river.far = c(3); river.bank = c(4); river.bankFar = c(5);
        }

        /// <summary>Everything in its place on the river.</summary>
        void Draw(float dt, float slide)
        {
            float x = game != null ? game.x : 0f, v = game != null ? game.vx : 0f;
            lookX = Mathf.Lerp(lookX, x, Mathf.Min(1f, dt * 5f));
            if (shake > 0f) shake = Mathf.Max(0f, shake - dt * 2.4f);
            // the waterfall that goes up: the whole view tips back for a few seconds
            tip = Mathf.MoveTowards(tip, game != null && game.Upfall ? 1f : 0f, dt * 0.8f);
            float look = lookX * RiverGraphic.Half * 0.45f;
            stage.anchoredPosition = new Vector2(-look + Mathf.Sin(shake * 40f) * 22f * shake, Mathf.Cos(shake * 33f) * 14f * shake);
            river.curve = game != null ? game.curve : Mathf.Sin(idle * 0.05f) * 0.5f; river.tip = tip; river.Redraw();

            // trees along both banks: they stand still, we pass them
            float gap = 10f, d = river.dist;
            for (int i = 0; i < bankTrees.Length; i++)
            {
                int side = i % 2 == 0 ? -1 : 1; float span = gap * bankTrees.Length / 2f;
                float z = Mathf.Repeat(i / 2 * gap + (side > 0 ? gap * 0.5f : 0f) - d, span) - 5f;
                float s = RiverGraphic.Scale(z); var at = river.At(side * (1.32f + 0.35f * Mathf.Abs(Mathf.Sin(i * 2.7f))), z);
                var t = bankTrees[i]; t.anchoredPosition = at; float k = s * (0.9f + 0.35f * Mathf.Abs(Mathf.Sin(i * 1.3f))); t.localScale = new Vector3(k, k, 1f);
                var im = t.GetComponent<Image>(); im.color = Color.Lerp(Color.Lerp(Color.white, river.bank * 1.9f, 0.35f), river.bankFar, Mathf.Clamp01(z / 90f)) * new Color(1f, 1f, 1f, Mathf.Clamp01((z + 5f) / 3f) * Mathf.Clamp01((span - 5f - z) / 12f));
            }
            Sort(trees, bankTrees);

            if (game != null)
            {
                foreach (var t in game.things)
                {
                    RectTransform rt; if (!shown.TryGetValue(t, out rt)) { rt = Make(t); shown[t] = rt; }
                    float s = RiverGraphic.Scale(t.z); var at = river.At(t.x, t.z);
                    float bob = t.kind == RapidsGame.Kind.Whirl || t.kind == RapidsGame.Kind.Moon ? 0f : Mathf.Sin(Time.unscaledTime * 3f + t.seed) * 6f * s;
                    if (t.kind == RapidsGame.Kind.Stone) bob += Mathf.Max(0f, t.z - 26f) * 16f * s;   // it's still coming down
                    if (t.kind == RapidsGame.Kind.Fruit) bob += (60f + Mathf.Max(0f, t.z - 14f) * 22f) * s;
                    rt.anchoredPosition = at + new Vector2(0f, bob); rt.localScale = new Vector3(s, s, 1f);
                    if (t.kind == RapidsGame.Kind.Whirl) rt.GetChild(0).localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 2f + t.seed) * 5f);
                    var g = rt.GetComponent<CanvasGroup>(); g.alpha = Mathf.Clamp01((108f - t.z) / 14f) * Mathf.Clamp01((t.z + 5f) / 3.5f);
                }
                // the far ones behind, the near ones in front
                var l = new List<KeyValuePair<RapidsGame.Thing, RectTransform>>(shown); l.Sort((p, q) => q.Key.z.CompareTo(p.Key.z));
                foreach (var kv in l) { if (kv.Key.gone || kv.Key.z < -4.5f) { Object.Destroy(kv.Value.gameObject); shown.Remove(kv.Key); } else kv.Value.SetAsLastSibling(); }
            }

            // the canoe leans into the turn and lifts on a Full Stroke
            bool full = game != null && game.Full; float wave = Mathf.Sin(Time.unscaledTime * 5f);
            canoe.anchoredPosition = new Vector2(river.At(x, 0f).x, 40f + wave * 6f + (full ? 16f : 0f));
            canoe.localEulerAngles = new Vector3(0, 0, Mathf.Clamp(-v * 11f, -16f, 16f) + wave * 0.8f);
            bool blink = game != null && game.safeLeft > 0f && Mathf.Repeat(Time.unscaledTime * 9f, 1f) < 0.4f;
            canoe.GetComponentInChildren<Image>().color = blink ? new Color(1f, 0.6f, 0.55f, 1f) : Color.white;
            canoe.SetAsLastSibling();
            thump = Mathf.Max(0f, thump - dt * 5f);
            var pose = Art(thump > 0.35f ? "ari_thump" : "ari"); if (pose != null && ariImg.sprite != pose) ariImg.sprite = pose;
            ari.localScale = new Vector3(1f + thump * 0.05f, 1f - thump * 0.06f, 1f);

            bool beat = game != null && !finished;
            ring.gameObject.SetActive(beat); bowDot.gameObject.SetActive(beat);
            if (beat)
            {
                float lean = canoe.localEulerAngles.z * Mathf.Deg2Rad; var bow = canoe.anchoredPosition + new Vector2(-Mathf.Sin(lean), Mathf.Cos(lean)) * 372f;   // it stays on the bow as the canoe leans
                float k = Mathf.Clamp01(game.beatIn / game.beatLen);
                bowDot.rectTransform.anchoredPosition = bow; ring.anchoredPosition = bow;
                float size = 40f + 190f * k; ring.sizeDelta = new Vector2(size, size);
                bool now = game.beatIn <= RapidsGame.Window; ringImg.color = now ? Color.white : new Color(UI.GoldBright.r, UI.GoldBright.g, UI.GoldBright.b, 0.35f + 0.65f * (1f - k));
                bowDot.rectTransform.SetAsLastSibling(); ring.SetAsLastSibling();
                scoreText.text = game.Score.ToString();
                streakText.text = full ? "FULL STROKE!" : game.streak > 0 ? "On the beat  " + game.streak % RapidsGame.StreakFull + " / " + RapidsGame.StreakFull : "";
                timeFill.fillAmount = game.Share;
                for (int i = 0; i < hearts.Count; i++) hearts[i].sprite = Believed(i < game.Left);
            }
        }

        static void Sort(RectTransform parent, RectTransform[] l)
        {
            var o = new List<RectTransform>(l); o.Sort((a, b) => a.localScale.x.CompareTo(b.localScale.x));   // small means far
            foreach (var t in o) t.SetAsLastSibling();
        }

        RectTransform Make(RapidsGame.Thing t)
        {
            string name; float w, h, lift = 0f;
            float full = t.half * 2f * RiverGraphic.Half;   // as wide as it counts
            switch (t.kind)
            {
                case RapidsGame.Kind.BigRock: name = "bigrock"; w = full * 1.1f; h = w; break;
                case RapidsGame.Kind.Log: name = "log"; w = full * 1.06f; h = w / 3f; break;
                case RapidsGame.Kind.Whirl: name = "whirl"; w = full * 2.6f; h = w / 2f; lift = -0.5f; break;
                case RapidsGame.Kind.Caiman: name = "caiman"; w = full * 1.25f; h = w; break;
                case RapidsGame.Kind.King: name = "king"; w = full * 1.25f; h = w; break;
                case RapidsGame.Kind.Stone: name = "stone"; w = full * 1.3f; h = w; break;
                case RapidsGame.Kind.Fruit: name = "fruit"; w = 110f; h = 110f; break;
                case RapidsGame.Kind.Moon: name = "moon"; w = full * 1.06f; h = w; break;
                default: name = "rock"; w = full * 1.3f; h = w * 0.83f; break;
            }
            var rt = UI.Node(t.kind.ToString(), stage); Low(rt, new Vector2(w, h), Vector2.zero); rt.pivot = new Vector2(0.5f, 0.1f);
            rt.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var a = Art(name); var i = UI.Image(rt, Color.white, a != null ? a : UI.Circle, "Art"); i.preserveAspect = true; i.raycastTarget = false; UI.Fill(i.rectTransform);
            if (lift != 0f) i.rectTransform.anchoredPosition += new Vector2(0f, h * lift * 0.5f);
            return rt;
        }

        void React(RapidsGame.Event ev)
        {
            switch (ev.what)
            {
                case RapidsGame.What.Beat: thump = 1f; AudioManager.I.Sfx("impact", 0.75f); break;
                case RapidsGame.What.Stroke: Pop("Pull!", UI.GoldLight, 40); AudioManager.I.Sfx("coin", 1f + game.streak % 4 * 0.12f); Pad.Rumble(0.1f, 0.15f, 0.05f); break;
                case RapidsGame.What.FullStroke: Note("FULL STROKE!", 1f); AudioManager.I.Sfx("buff"); break;
                case RapidsGame.What.Bump:
                    flashNow = 1f; shake = 1f; AudioManager.I.Sfx("hurt"); Pad.Rumble(0.4f, 0.3f, 0.18f);
                    Note(game.Left == 0 ? "" : game.bumps == 1 ? "We MISSED that one!" : game.bumps == 2 ? "That one, too!" : "That was the CAIMAN'S fault!", 1.2f);
                    break;
                case RapidsGame.What.Fruit: Pop("+2", UI.Gold, 54); AudioManager.I.Sfx("heart"); break;
                case RapidsGame.What.Close: Pop("Ha!", UI.Parchment, 38); break;
                case RapidsGame.What.Part:
                    Note(Level == 0 ? "...and there was a CAIMAN!" : ev.part == 1 ? "...and the rocks were like HOUSES!" : ev.part == 2 ? "...and the caiman had a CROWN!" : "...and it was THIS BIG!", 2f); AudioManager.I.Sfx("reveal");
                    Say(Remarks[ev.part][Level == 0 ? 0 : game.bumps % 2]); break;
                case RapidsGame.What.Upfall: Note("...and the waterfall went UP!", 2f); AudioManager.I.Sfx("reveal"); Say(Remarks[3][1]); break;
            }
            if (ev.what == RapidsGame.What.Beat && saysLeft <= 0f && game.Part == 0 && game.dist > 90f && game.dist < 110f) Say(Remarks[0][0]);
        }

        void Pop(string text, Color c, int size)
        {
            var t = UI.Text(stage, text, size, c, TextAnchor.MiddleCenter, true, FontStyle.Bold); t.raycastTarget = false; UI.Shadow(t, 3);
            var rt = t.rectTransform; var at = canoe.anchoredPosition + new Vector2(0f, 430f); Low(rt, new Vector2(300, 90), at);
            UI.Tween(0.6f, k => { if (t == null) return; rt.anchoredPosition = at + new Vector2(0f, 90f * k); t.color = new Color(c.r, c.g, c.b, 1f - k * k); }, () => { if (t != null) Object.Destroy(t.gameObject); });
        }

        void End()
        {
            finished = true;
            bool home = game.Finished; int before = EventSys.LevelBest(e, Level); bool nextShut = !GameLab.On && Level < RapidsGame.Levels.Length - 1 && EventSys.Save(e).miniLevel <= Level;
            var next = GameLab.On ? null : EventSys.WaitingStory(e);   // the scene that waits for this game
            var lines = EventSys.SubmitRun(e, Level, game.Score, home, game.Clean);
            bool opens = next != null && EventSys.Unlocked(e, next) && !EventSys.Cleared(e, next);
            AudioManager.I.Sfx(home || lines.Count > 0 ? "victory" : "defeat");
            var m = GameRoot.I.Modal(1200);
            GameRoot.ModalTitle(m, home ? "And THAT is how I got my canoe!" : "\"That isn't how it went.\"");
            GameRoot.ModalText(m, L.name + "   ·   Score  <b>" + game.Score + "</b>" + (game.Score > before ? "   New best!" : "   Best " + before) + "\nStrokes on the beat  <b>" + game.strokes + "</b>" + (home ? "   ·   Bumps  <b>" + game.bumps + "</b>" : ""), 30, UI.Ink);
            if (lines.Count > 0) GameRoot.ModalText(m, "<b>Prizes</b>\n" + string.Join("\n", lines.ToArray()), 26, UI.Green);
            if (home && nextShut) GameRoot.ModalText(m, "<b>" + RapidsGame.Levels[Level + 1].name + " is open!</b>  \"" + RapidsGame.Levels[Level + 1].line + "\"", 28, UI.GoldLight);
            if (home && !game.Clean && !EventSys.PrizeTaken(e, Level, true)) GameRoot.ModalText(m, "Next prize: reach the lake with one bump or none.", 24, UI.Parchment);
            if (opens && !home) GameRoot.ModalText(m, "Ari skips to the end. Nobody minds.", 24, UI.Parchment);
            else if (!opens && next != null && !EventSys.Unlocked(e, next)) GameRoot.ModalText(m, "Reach the lake to hear how the story ends.", 24, UI.Parchment);
            var row = GameRoot.ButtonRow(m);
            if (opens) UI.Size(UI.Button(row, "Go on", () => { GameRoot.I.CloseModal(); EventScreen.StartTab = 0; GameRoot.I.Navigate(ScreenId.Event, e); EventSys.Start(e, next); }), 240, 66);
            bool onward = home && Level < RapidsGame.Levels.Length - 1;
            if (onward) UI.Size(UI.Button(row, RapidsGame.Levels[Level + 1].name, () => { GameRoot.I.CloseModal(); Level++; Rebuild(); }, opens ? BtnStyle.Dark : BtnStyle.Gold), 240, 66);
            UI.Size(UI.Button(row, "Again!", () => { GameRoot.I.CloseModal(); Rebuild(); Begin(); }, opens || onward ? BtnStyle.Dark : BtnStyle.Gold), 220, 66);
            UI.Size(UI.Button(row, "Done", () => { GameRoot.I.CloseModal(); Go(); }, BtnStyle.Dark), 200, 66);
        }

        public override void OnClose() { finished = true; }
    }
}
