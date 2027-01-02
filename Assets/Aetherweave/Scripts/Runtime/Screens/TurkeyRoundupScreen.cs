using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// Turkey Roundup (Kyle, 1 Jan 2027): the Palace Courtyard's painting with its floor as the field. Your finger is what the turkeys run
    /// from. The rules are RoundupGame's (Core/TurkeyRoundup), in metres; At() puts them on the floor. Tochin is his battle chibi, grown up in Act 2 (GameFigure). The birds,
    /// their legs, the feather and the fence post (Resources/Hearth/Turkeys) are stand-ins: pictures of the same names replace them.
    /// </summary>
    public class TurkeyRoundupScreen : GameScreen
    {
        const string Yard = "Palace Courtyard";
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return HearthSounds.Music(Yard); } }
        public override AudioClip PlaceSound { get { return HearthSounds.Place(Yard); } }

        /// <summary>Something that stands on the floor; the nearer ones are drawn over the others.</summary>
        class Actor { public RectTransform rt; public float y; public int id; }
        class Fowl { public RoundupGame.Bird bird; public Actor actor; public RectTransform turn, body, shadow; public RawImage pic; public readonly RectTransform[] legs = new RectTransform[2]; public float way, stride, scared; public Text mark; }

        float W, H, k; Color tone = Color.white; int round; RoundupGame game;
        RectTransform shadows, field, air, hud, panel; readonly List<Actor> actors = new List<Actor>(); readonly List<Fowl> flock = new List<Fowl>(); readonly List<Actor> door = new List<Actor>(); Fx floor, sky; RectTransform ground; float shake, mateStride, handRing, drift, punch;
        Actor mate; RawImage mateArt; RectTransform mateShadow, bubble, tag; Text bubbleText, clock, tally, title; float bubbleLeft, doorH; Image reach, reachSoft; string pose;

        static Texture2D Art(string n) { return Resources.Load<Texture2D>("Hearth/Turkeys/" + n); }
        string who = "pip"; Texture2D Pose(string n) { return GameFigure.Pose(who, n); }

        public override void OnClose() { game = null; }

        public override void Build()
        {
            W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f; k = Mathf.Max(W / 1920f, H / 1080f) * 1.25f;
            actors.Clear(); flock.Clear(); door.Clear(); shake = punch = 0f; game = null; panel = null; mate = null; pose = null; round = Mathf.Clamp(TurkeyRoundup.Furthest, 0, TurkeyRoundup.Rounds - 1);
            Color light; Rect uv; var art = HearthScene.Backdrop(Yard, "", HearthCity.Time, out light, out uv); tone = Color.Lerp(Color.white, light, 0.45f);
            if (art != null)
            {
                var raw = UI.Node("Painting", root).gameObject.AddComponent<RawImage>(); raw.texture = art; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false;
                UI.Place(raw.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(1920f * k, 1080f * k));   // closer than elsewhere: more floor, less sky
            }
            shadows = UI.Fill(UI.Node("Shadows", root)); reachSoft = Dot(shadows, UI.Soft, Color.clear); reach = Dot(shadows, UI.Ring, Color.clear);
            Straw(); ground = UI.Fill(UI.Node("Ground", root)); floor = new Fx(ground, tone); field = UI.Fill(UI.Node("Field", root)); Fence(); air = UI.Fill(UI.Node("Air", root)); sky = new Fx(UI.Fill(UI.Node("Bits", air)), tone, 110);
            tag = Label(air, "Captain", 24, UI.GoldBright, 150); tag.gameObject.SetActive(false);
            var b = UI.Image(air, UI.Parchment, UI.ParchmentTablet, "Bubble"); b.raycastTarget = false; UI.BubblePaper(b, 72); UI.Trim(b, UI.Sandstone, true); UI.Tail(b, new Color(0.91f, 0.85f, 0.74f, 1f), false); bubble = b.rectTransform;
            bubbleText = UI.Text(b.transform, "", 28, UI.DarkText, TextAnchor.MiddleCenter, false, FontStyle.Bold); bubbleText.raycastTarget = false; UI.Fill(bubbleText.rectTransform, 20, 2, 20, 4); bubble.gameObject.SetActive(false);
            var pad = UI.Image(root, new Color(0, 0, 0, 0.001f), UI.White, "Pad"); pad.raycastTarget = true; UI.Fill(pad.rectTransform); var p = pad.gameObject.AddComponent<WaterPad>();
            p.down = at => { if (Playing) { game.hand = Floor(at); game.shoo = true; } }; p.drag = at => { if (Playing && game.shoo) game.hand = Floor(at); }; p.up = at => { if (game != null) game.shoo = false; };
            hud = UI.Fill(UI.Node("Hud", root)); Hud(); Fresh(); Begin();
        }

        bool Busy { get { return GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen; } }
        bool Playing { get { return game != null && !game.over && panel == null && !Busy; } }
        static Image Dot(Transform p, Sprite s, Color c) { var i = UI.Image(p, c, s, "Dot"); i.raycastTarget = false; return i; }

        static RectTransform Label(Transform p, string s, int size, Color c, float w)
        {
            var i = UI.Image(p, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.82f), UI.White, "Label"); i.raycastTarget = false; UI.Place(i.rectTransform, Vector2.zero, new Vector2(0.5f, 0), Vector2.zero, new Vector2(w, 36));
            var t = UI.Text(i.transform, s, size, c, TextAnchor.MiddleCenter, false, FontStyle.Bold); t.raycastTarget = false; UI.Fill(t.rectTransform, 4, 0, 4, 2); return i.rectTransform;
        }

        // ---------- the floor ----------

        float FarY { get { return 0.37f * 1080f * k; } }
        const float NearY = 54f;
        float HalfAt(float z) { return Mathf.LerpUnclamped(0.255f * 1920f * k, W * 0.5f - 46f, z); }
        /// <summary>A place on the floor, in metres, on the screen from its bottom left.</summary>
        Vector2 At(Vector2 m) { float z = m.y / RoundupGame.Deep; return new Vector2(W * 0.5f + 0.025f * 1920f * k * (1f - z) + m.x / RoundupGame.Wide * HalfAt(z), Mathf.LerpUnclamped(FarY, NearY, z)); }
        static float Size(float y) { return Mathf.Lerp(0.66f, 1.1f, y / RoundupGame.Deep); }
        /// <summary>The floor under a finger (from the top left, as the pad gives it).</summary>
        Vector2 Floor(Vector2 p) { float z = Mathf.Clamp((FarY - (H - p.y)) / (FarY - NearY), -0.25f, 1.15f); return new Vector2((p.x - W * 0.5f - 0.025f * 1920f * k * (1f - z)) / HalfAt(z) * RoundupGame.Wide, z * RoundupGame.Deep); }

        Actor Add(string name, float y) { var a = new Actor { rt = UI.Node(name, field), y = y, id = actors.Count }; UI.Place(a.rt, Vector2.zero, new Vector2(0.5f, 0), Vector2.zero, new Vector2(10, 10)); actors.Add(a); return a; }

        void Fence()
        {
            const float gap = 0.31f; float l = RoundupGame.PenL, r = RoundupGame.PenR, t = RoundupGame.PenT, b = RoundupGame.PenB;
            for (float x = l; x <= r + 0.01f; x += gap) { Post(new Vector2(x, t)); Post(new Vector2(x, b)); }
            for (float y = t + gap; y < b - 0.1f; y += gap) { Post(new Vector2(r, y)); var g = Post(new Vector2(l, y)); if (y > RoundupGame.GateT - 0.1f && y < RoundupGame.GateB + 0.1f) door.Add(g); }
            // rails tie the stakes together; the gate has its own, which fall with it
            Rails(new Vector2(l, t), new Vector2(r, t), 4); Rails(new Vector2(l, b), new Vector2(r, b), 4); Rails(new Vector2(r, t), new Vector2(r, b), 4); Rails(new Vector2(l, t), new Vector2(l, RoundupGame.GateT), 1); Rails(new Vector2(l, RoundupGame.GateB), new Vector2(l, b), 1); Rails(new Vector2(l, RoundupGame.GateT), new Vector2(l, RoundupGame.GateB), 1, true);
        }
        void Rails(Vector2 from, Vector2 to, int parts, bool gate = false)
        {
            for (int i = 0; i < parts; i++)
            {
                Vector2 a = Vector2.Lerp(from, to, i / (float)parts), b = Vector2.Lerp(from, to, (i + 1f) / parts), p = At(a), q = At(b), d = q - p; var n = Add("Rail", Mathf.Max(a.y, b.y) + 0.02f); n.rt.anchoredPosition = p; if (gate) door.Add(n); float size = (Size(a.y) + Size(b.y)) * 0.5f;
                foreach (float up in new[] { 26f, 58f }) { var w = Raw(n.rt, Art("rail"), "Wood"); w.color = tone; UI.Place(w.rectTransform, new Vector2(0.5f, 0), new Vector2(0f, 0.5f), new Vector2(0, up * size), new Vector2(d.magnitude + 6f, 21f * size)); w.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }
            }
        }

        /// <summary>Straw on the floor of the pen.</summary>
        void Straw()
        {
            Vector2 a = At(new Vector2(RoundupGame.PenL, RoundupGame.PenT)), b = At(new Vector2(RoundupGame.PenR, RoundupGame.PenB)), c = At(new Vector2(RoundupGame.PenL, RoundupGame.PenB)); var s = Raw(shadows, Art("litter"), "Straw"); s.color = tone; s.transform.SetAsFirstSibling(); float x0 = (a.x + c.x) * 0.5f, x1 = (b.x + At(new Vector2(RoundupGame.PenR, RoundupGame.PenT)).x) * 0.5f; UI.Place(s.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2((x0 + x1) * 0.5f, (a.y + b.y) * 0.5f), new Vector2(x1 - x0, (a.y - b.y) * 0.98f));
        }

        Actor Post(Vector2 m)
        {
            var a = Add("Post", m.y); float z = m.y / RoundupGame.Deep, wide = HalfAt(z) / RoundupGame.Wide * 0.36f; a.rt.anchoredPosition = At(m);
            var i = UI.Node("Wood", a.rt).gameObject.AddComponent<RawImage>(); i.texture = Art("post"); i.color = tone; i.raycastTarget = false; UI.Place(i.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -4), new Vector2(wide, 92f * Size(m.y))); return a;
        }

        static RawImage Raw(Transform p, Texture t, string name) { var i = UI.Node(name, p).gameObject.AddComponent<RawImage>(); i.texture = t; i.raycastTarget = false; return i; }

        Fowl Bird(RoundupGame.Bird b)
        {
            var f = new Fowl { bird = b, actor = Add(b.captain ? "Captain" : "Turkey", b.at.y), way = b.way }; var shade = Dot(shadows, UI.Soft, new Color(0f, 0f, 0.04f, 0.75f)); f.shadow = shade.rectTransform;
            f.turn = UI.Node("Turn", f.actor.rt); UI.Place(f.turn, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(10, 10));
            for (int i = 0; i < 2; i++) { var leg = Raw(f.turn, Art("leg"), "Leg"); leg.color = tone * (i == 0 ? new Color(0.72f, 0.72f, 0.72f, 1f) : Color.white); f.legs[i] = leg.rectTransform; UI.Place(f.legs[i], new Vector2(0.5f, 0), new Vector2(50f / 120f, 1f - 6f / 130f), new Vector2(i == 0 ? 34 : -30, 118), new Vector2(120, 130)); }
            f.pic = Raw(f.turn, Art(b.captain ? "captain" : "turkey"), "Body"); f.body = f.pic.rectTransform; UI.Place(f.body, new Vector2(0.5f, 0), new Vector2(0.5f, 0.2f), new Vector2(-16, 126), new Vector2(440, 360));
            f.pic.color = tone * (b.captain || b.look == 0 ? Color.white : b.look == 1 ? new Color(1f, 0.84f, 0.72f, 1f) : new Color(0.8f, 0.93f, 1f, 1f));
            f.mark = UI.Text(f.actor.rt, "!", 54, UI.GoldBright, TextAnchor.MiddleCenter, true, FontStyle.Bold); f.mark.raycastTarget = false; UI.Place(f.mark.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(60, 70)); f.mark.gameObject.SetActive(false); flock.Add(f); return f;
        }

        // ---------- the words ----------

        void Hud()
        {
            var back = UI.Button(hud, GameLab.On ? "‹ Lab" : "‹ City", () => GameRoot.I.Navigate(ScreenId.HearthMap), BtnStyle.Dark, 30); UI.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100));
            var plate = UI.Image(hud, new Color(0.07f, 0.045f, 0.03f, 0.88f), UI.Pill, "Plate"); plate.raycastTarget = false; UI.Place(plate.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(262, -16), new Vector2(440, 100));
            var t = UI.Text(plate.transform, "Turkey Roundup", 36, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); t.raycastTarget = false; UI.Fill(t.rectTransform, 20, 6, 20, 42);
            title = UI.Text(plate.transform, "", 24, UI.Mute, TextAnchor.MiddleCenter); title.raycastTarget = false; UI.Fill(title.rectTransform, 16, 56, 16, 8);
            var box = UI.Image(hud, new Color(0.07f, 0.045f, 0.03f, 0.88f), UI.Pill, "Clock"); box.raycastTarget = false; UI.Place(box.rectTransform, Vector2.one, Vector2.one, new Vector2(-36, -16), new Vector2(400, 100));
            clock = UI.Text(box.transform, "", 60, UI.GoldBright, TextAnchor.MiddleCenter, true, FontStyle.Bold); clock.raycastTarget = false; UI.Fill(clock.rectTransform, 16, 2, 230, 4);
            tally = UI.Text(box.transform, "", 32, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold); tally.raycastTarget = false; UI.Fill(tally.rectTransform, 170, 2, 20, 4);
        }

        static string Secs(float s) { return Mathf.CeilToInt(s) + " s"; }

        /// <summary>A new round on the field, standing still until it starts.</summary>
        void Fresh()
        {
            foreach (var f in flock) { actors.Remove(f.actor); Object.Destroy(f.actor.rt.gameObject); Object.Destroy(f.shadow.gameObject); } flock.Clear();
            game = new RoundupGame(TurkeyRoundup.Birds(round), TurkeyRoundup.Limit(round), Random.Range(1, 1000000)); game.Happened = Happened; foreach (var b in game.birds) Bird(b);
            if (mate == null)
            {
                who = GameFigure.Of("pip"); float tall = 250f * GameFigure.Size(who, "pip"); mate = Add("Tochin", game.mate.y); mateArt = Raw(mate.rt, null, "Art"); UI.Place(mateArt.rectTransform, new Vector2(0.5f, 0), new Vector2(473f / 1024f, 46f / 1024f), Vector2.zero, new Vector2(tall, tall)); mateArt.color = tone; mateShadow = Dot(shadows, UI.Soft, new Color(0f, 0f, 0.04f, 0.75f)).rectTransform;
            }
            float best = TurkeyRoundup.Best(round); title.text = "Round " + (round + 1) + (best > 0f ? "  ·  Best " + Secs(best) : ""); tag.gameObject.SetActive(true); bubble.gameObject.SetActive(false); Draw(0f);
        }

        RectTransform Box(string head, string text, float h)
        {
            if (panel != null) Object.Destroy(panel.gameObject);
            var box = UI.Panel(root); box.raycastTarget = true; panel = box.rectTransform; UI.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(980, h));
            var t = UI.Text(panel, head, 46, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(880, 62));
            var d = UI.Text(panel, text, 30, UI.Ink, TextAnchor.MiddleCenter); UI.Place(d.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -102), new Vector2(860, 126)); d.resizeTextForBestFit = true; d.resizeTextMinSize = 22; d.resizeTextMaxSize = 30; return panel;
        }
        void Choice(string s, float x, float w, BtnStyle style, Action go) { var b = UI.Button(panel, s, go, style, 34); UI.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 36), new Vector2(w, 112)); }

        void Begin()
        {
            Box("Round " + (round + 1), "Hold and drag your finger. The turkeys run away from it. Drive them all through the gate before the time runs out. Captain goes in last.", 520);
            for (int i = 0; i < TurkeyRoundup.Rounds; i++)
            {
                int r = i; var b = UI.Button(panel, (i + 1).ToString(), () => { if (r == round) return; round = r; Fresh(); Begin(); }, i == round ? BtnStyle.Gold : BtnStyle.Dark, 34);
                UI.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2((i - (TurkeyRoundup.Rounds - 1) * 0.5f) * 126f, 168), new Vector2(114, 104)); b.interactable = TurkeyRoundup.Open(i);
            }
            Choice("Start", 0, 420, BtnStyle.Gold, Go);
        }

        void Go() { if (panel != null) Object.Destroy(panel.gameObject); panel = null; Speak("They got out! All of them!", 2.6f); AudioManager.I.PlayClip(TurkeySounds.Gobble, 0.6f); }

        void Over()
        {
            if (game.won)
            {
                float secs = game.time; bool had = TurkeyRoundup.Best(round) > 0f, best = TurkeyRoundup.Record(round, secs), more = round + 1 < TurkeyRoundup.Rounds; string bond = TurkeyRoundup.Reward();
                Box("All in!", "Every turkey is home, and Captain too, in " + Secs(secs) + "." + (best && had ? " That's your best yet." : !best ? " Your best is " + Secs(TurkeyRoundup.Best(round)) + "." : "") + (bond != "" ? "\n" + bond : ""), 400);
                if (more) Choice("Next round", -215, 400, BtnStyle.Gold, () => { round++; Fresh(); Begin(); });
                Choice("Again", more ? 215 : 0, 400, more ? BtnStyle.Dark : BtnStyle.Gold, () => { Fresh(); Begin(); }); return;
            }
            Box("Time's up!", game.In + " of " + game.birds.Count + " are in the pen. Captain looks very pleased with himself.", 400);
            Choice("Try again", 0, 420, BtnStyle.Gold, () => { Fresh(); Begin(); });
        }

        void Speak(string s, float secs) { bubbleText.text = s; bubble.sizeDelta = new Vector2(Mathf.Clamp(s.Length * 14.5f + 70f, 160f, 560f), 72); bubbleLeft = secs; bubble.gameObject.SetActive(true); }

        void Happened(string what, Vector2 m)
        {
            var at = At(m);
            if (what == "flap") { AudioManager.I.PlayClip(TurkeySounds.Flap, 0.35f, Random.Range(0.9f, 1.2f)); Feathers(at, 2); floor.Puff(at, 54f); }
            else if (what == "in") { AudioManager.I.PlayClip(CourtSounds.Chime, 0.3f, 0.9f + 0.06f * game.In); Haptics.Tick(); Feathers(at, 4); punch = 1f; sky.Burst("straw", at, 9, 330f, 0.9f, new Vector2(30, 6), Fx.Straw); sky.Add("glint", at + new Vector2(0, 90f), new Vector2(0, 60f), 0.6f, new Vector2(110, 110), Fx.Gold, 0f, 0f, 60f, 0.5f); }
            else if (what == "gobble") { AudioManager.I.PlayClip(TurkeySounds.Gobble, 0.9f, 0.85f); Haptics.Hit(true); Speak("Captain! No!", 1.8f); shake = 1f; for (int i = 0; i < 3; i++) sky.Ring(at + new Vector2(0, 90f), 120f + 90f * i, 0.8f, new Color(1f, 0.55f, 0.35f, 0.7f - 0.15f * i), 0.5f + 0.12f * i); }
            else if (what == "out") { AudioManager.I.PlayClip(TurkeySounds.Flap, 0.6f); Feathers(at, 6); sky.Burst("straw", at, 8, 300f, 0.9f, new Vector2(30, 6), Fx.Straw); floor.Puff(at, 90f); }
            else if (what == "trip") { AudioManager.I.PlayClip(CourtSounds.Thud, 0.6f); AudioManager.I.PlayClip(TurkeySounds.Gobble, 0.4f, 1.25f); Feathers(at, 7); for (int i = 0; i < 6; i++) floor.Puff(at + new Vector2(Random.Range(-60f, 60f), 0f), 100f, Random.Range(-1f, 1f)); Speak(Random.value < 0.5f ? "Ow! Sorry! Sorry!" : "I meant to do that!", 1.8f); }
            else if (what == "won") { AudioManager.I.PlayClip(CourtSounds.Ring, 0.6f); Haptics.Big(); for (int i = 0; i < 5; i++) { var p = new Vector2(W * (0.14f + 0.18f * i), FarY + 40f); sky.Burst("petal", p, 9, 620f, 2.1f, new Vector2(34, 21), new Color(1f, 0.62f, 0.2f), new Color(1f, 0.82f, 0.3f), new Color(0.95f, 0.38f, 0.3f)); } Speak("All of them! I counted twice!", 9f); }
            else if (what == "lost") { AudioManager.I.PlayClip(TurkeySounds.Gobble, 0.8f, 0.8f); Speak("I only opened the gate a little!", 9f); }
        }

        void Feathers(Vector2 at, int n) { for (int i = 0; i < n; i++) sky.Add("Turkeys/feather", at + new Vector2(Random.Range(-20f, 20f), Random.Range(30f, 80f)), new Vector2(Random.Range(-190f, 190f), Random.Range(120f, 330f)), Random.Range(1.1f, 2f), new Vector2(44, 19) * Random.Range(0.8f, 1.2f), Color.white, 300f, 2.1f, Random.Range(-200f, 200f), 0f, 22f, Random.Range(0f, 360f)); }

        // ---------- every frame ----------

        float ending;
        public override void Update()
        {
            if (game == null || mate == null) return; float dt = Mathf.Min(0.04f, Time.unscaledDeltaTime);
            if (Playing) { game.Tick(dt); ending = 0f; } else if (game.over && panel == null && !Busy) { ending += dt; if (ending > 1.2f) { Over(); ending = 0f; } }
            Draw(dt);
        }

        void Draw(float dt)
        {
            float now = Time.unscaledTime; bool still = Settings.ReduceMotion;
            foreach (var f in flock)
            {
                var b = f.bird; var at = At(b.at); float size = Size(b.at.y), s = (b.captain ? 196f : 156f) / 440f * size, run = Mathf.Clamp01(b.vel.magnitude / 2.6f), step = b.beat;
                f.actor.y = b.at.y; f.actor.rt.anchoredPosition = at; f.way = Mathf.MoveTowards(f.way, b.way, dt * 9f); f.turn.localScale = new Vector3((Mathf.Abs(f.way) < 0.15f ? 0.15f * b.way : f.way) * s, s, 1f);
                for (int i = 0; i < 2; i++) f.legs[i].localEulerAngles = new Vector3(0, 0, Mathf.Sin(step + i * Mathf.PI) * Mathf.Lerp(6f, 42f, run));
                float peck = run < 0.1f && !still ? Mathf.Max(0f, Mathf.Sin(now * 1.1f + b.look * 2f + b.goal.x) - 0.72f) * 90f : 0f, flap = b.panic > 0.5f ? Mathf.Sin(now * 45f + b.look) * 4f : 0f;
                f.body.anchoredPosition = new Vector2(-16, 126f + Mathf.Abs(Mathf.Sin(step)) * 16f * run); f.body.localEulerAngles = new Vector3(0, 0, -peck - 9f * run + Mathf.Sin(step) * 4f * run + flap);
                UI.Place(f.shadow, Vector2.zero, new Vector2(0.5f, 0.5f), at + new Vector2(0, 3), new Vector2(150f, 40f) * size * (b.captain ? 1.25f : 1f));
                if (dt > 0f && run > 0.35f) { f.stride += dt * (1f + 2.4f * run); if (f.stride > 0.42f) { f.stride = 0f; floor.Puff(at + new Vector2(-b.way * 26f * size, 0f), (b.captain ? 66f : 50f) * size, -b.way); } }   // dust from its feet
                if (b.penned && run > 0.1f && dt > 0f && Random.value < dt * 0.8f) sky.Burst("straw", at, 1, 120f, 0.5f, new Vector2(24, 5), Fx.Straw);
                bool start = b.panic > 0.6f && f.scared <= 0f && !b.penned; if (start) f.scared = 1.6f; f.scared = Mathf.Max(0f, f.scared - dt); float up = Mathf.Clamp01((1.6f - f.scared) * 7f); bool show = f.scared > 1f; if (f.mark.gameObject.activeSelf != show) f.mark.gameObject.SetActive(show); if (show) { f.mark.rectTransform.anchoredPosition = new Vector2(b.way * 44f * size, (b.captain ? 168f : 134f) * size + 14f * up); f.mark.transform.localScale = Vector3.one * size * (0.5f + 0.6f * Mathf.Sin(up * Mathf.PI * 0.72f)); }
                if (b.captain) tag.anchoredPosition = at + new Vector2(0, 176f * size + (game.tamper > 0f ? Mathf.Abs(Mathf.Sin(now * 12f)) * 14f : 0f));
            }
            // the gate falls open
            doorH = Mathf.Lerp(1f, 0f, game.gate); float rattle = game.tamper > 0f && !still ? Mathf.Sin(now * 40f) * 5f * game.tamper : 0f;
            foreach (var d in door) { d.rt.localScale = new Vector3(1f, doorH, 1f); d.rt.localEulerAngles = new Vector3(0, 0, rattle); }
            // Tochin: he hops
            {
                var at = At(game.mate); float size = Size(game.mate.y), fast = Mathf.Clamp01(game.mateVel.magnitude / 2.5f); bool runs = game.mood == RoundupGame.Mate.Runs && Playing && fast > 0.15f;
                string want = game.mood == RoundupGame.Mate.Trips ? (game.moodLeft > 1f ? "hurt" : "downed") : game.mood == RoundupGame.Mate.Cheers ? "victory" : runs ? "entrance" : "idle"; if (want != pose) { pose = want; mateArt.texture = Pose(want); }
                float hop = game.mood == RoundupGame.Mate.Trips ? 0f : runs || game.mood == RoundupGame.Mate.Cheers ? Mathf.Abs(Mathf.Sin(now * 9f)) : 0f; if (still) hop = 0f;
                mate.y = game.mate.y; mate.rt.anchoredPosition = at + new Vector2(0, hop * 30f * size); mate.rt.localScale = new Vector3(size * game.mateWay, size, 1f); UI.Place(mateShadow, Vector2.zero, new Vector2(0.5f, 0.5f), at + new Vector2(0, 3), new Vector2(150f, 42f) * size * (1f - hop * 0.25f));
                if (runs && dt > 0f) { mateStride += dt; if (mateStride > 0.34f) { mateStride = 0f; floor.Puff(at, 62f * size, -game.mateWay); } }
                if (bubbleLeft > 0f) { bubbleLeft -= dt; if (bubbleLeft <= 0f) bubble.gameObject.SetActive(false); }
                float half = bubble.sizeDelta.x * 0.5f + 20f; UI.Place(bubble, Vector2.zero, new Vector2(0.5f, 0), new Vector2(Mathf.Clamp(at.x, half, W - half), at.y + 250f * size), bubble.sizeDelta);
            }
            actors.Sort((a, b) => { int c = a.y.CompareTo(b.y); return c != 0 ? c : a.id.CompareTo(b.id); });
            for (int i = 0; i < actors.Count; i++) if (actors[i].rt.GetSiblingIndex() != i) actors[i].rt.SetSiblingIndex(i);
            // your hand on the floor
            bool on = Playing && game.shoo; var c0 = UI.GoldBright; reach.color = new Color(c0.r, c0.g, c0.b, on ? 0.7f : 0f); reachSoft.color = new Color(1f, 0.9f, 0.6f, on ? 0.35f : 0f);
            if (on)
            {
                var at = At(game.hand); float z = game.hand.y / RoundupGame.Deep, r = RoundupGame.Reach * 0.72f * GameLab.By("turkey.fright") * (1f + (still ? 0f : 0.05f * Mathf.Sin(now * 9f))); var box = new Vector2(2f * r * HalfAt(z) / RoundupGame.Wide, 2f * r * (FarY - NearY) / RoundupGame.Deep);
                UI.Place(reach.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), at, box); UI.Place(reachSoft.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), at, box * 1.25f);
            }
            if (on && dt > 0f) { handRing -= dt; if (handRing <= 0f) { handRing = 0.3f; floor.Ring(At(game.hand), 150f, 0.36f, new Color(1f, 0.9f, 0.6f, 0.6f)); } }
            // the air of the yard: a mote of light, a leaf now and then
            drift -= dt; if (drift <= 0f && dt > 0f) { drift = Random.Range(0.35f, 0.8f); if (Random.value < 0.22f) sky.Add("leaf", new Vector2(Random.Range(0f, W), H * 0.9f), new Vector2(Random.Range(-60f, 60f), -90f), 6f, new Vector2(30, 19), new Color(0.62f, 0.74f, 0.3f, 0.95f), 0f, 0f, Random.Range(-70f, 70f), 0f, 44f); else sky.Add("spark", new Vector2(Random.Range(0f, W), Random.Range(H * 0.15f, H * 0.7f)), new Vector2(Random.Range(-14f, 14f), Random.Range(6f, 22f)), Random.Range(3f, 5.5f), Vector2.one * Random.Range(10f, 22f), new Color(1f, 0.92f, 0.66f, 0.6f), 0f, 0f, 0f, 0f, 12f); }
            floor.Tick(dt); sky.Tick(dt); shake = Mathf.MoveTowards(shake, 0f, dt * 2.6f); var off = still ? Vector2.zero : new Vector2(Mathf.Sin(now * 71f), Mathf.Sin(now * 57f)) * 9f * shake; foreach (var layer in new[] { shadows, ground, field, air }) layer.anchoredPosition = off;
            punch = Mathf.MoveTowards(punch, 0f, dt * 3.5f); tally.rectTransform.localScale = Vector3.one * (1f + 0.22f * punch); tally.color = Color.Lerp(UI.Ink, UI.GoldBright, punch);
            string left = Mathf.CeilToInt(game.Left).ToString(), sum = game.In + " of " + game.birds.Count + " in"; if (clock.text != left) clock.text = left; if (tally.text != sum) tally.text = sum; bool hurry = game.Left < 10f && !game.won; clock.color = hurry ? UI.Red : UI.GoldBright;
            clock.rectTransform.localScale = Vector3.one * (hurry && Playing && !still ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(now * Mathf.PI)) : 1f);
        }
    }
}
