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
    /// Drum Circle (Kyle, 1 Jan 2027): the Festival Steps at dusk, whoever leads in the middle as his battle chibi, and your three instruments
    /// before you. He plays a beat, you answer; then the circle plays it with you, one more dancer and a little more torchlight each time. The
    /// rules are DrumGame's, the sounds DrumSounds'. The instruments (Resources/Hearth/Drums) are stand-ins: the same names replace them.
    /// </summary>
    public class DrumCircleScreen : GameScreen
    {
        const string Steps = "The Festival Steps";
        public override bool ShowTopBar { get { return false; } }
        /// <summary>No music of its own: the drums are the music.</summary>
        public override MusicTrack Music { get { return MusicTrack.None; } }
        public override AudioClip PlaceSound { get { return HearthSounds.Place("The Temple Steps"); } }

        class Dancer { public string id; public RectTransform rt; public RawImage art; public float x, y, size, shown; public int side; public string pose; }
        class Drum { public RectTransform rt; public Image glow; public RawImage pic; public float hit, lit = 1f; public Vector2 at, size; }

        static readonly Color LowC = new Color32(226, 86, 60, 255), HighC = new Color32(255, 205, 92, 255), RattleC = new Color32(70, 205, 150, 255);

        int run; float W, H, k; DrumCircle.Leader leader; CharacterData hero; DrumGame game; RectTransform stage, tokensAt, panel, bubble; Text msg, sub, says; Image dark; Color tone = Color.white;
        readonly List<Dancer> circle = new List<Dancer>(); Dancer lead; readonly Drum[] drums = new Drum[3]; readonly List<Image> torches = new List<Image>(), tokens = new List<Image>(), tokensIn = new List<Image>(); List<Image> pips, strikes;
        bool answering, dancing, listening; float poseLeft, danceFrom, second = 0.6f, lightNow; DrumGame.Tap result; string hitPose;

        static Texture2D Art(string n) { return Resources.Load<Texture2D>("Hearth/Drums/" + n); }
        static Texture2D Pose(string id, string pose) { return Resources.Load<Texture2D>("BattleSprites/" + id + "_chibi/" + pose); }

        public override void OnClose() { run++; game = null; answering = false; }
        public override void Build() { run++; W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f; k = Mathf.Max(W / 1920f, H / 1080f) * 1.1f; stage = null; Ladder(); }

        void Clean() { run++; game = null; answering = dancing = listening = false; circle.Clear(); lead = null; torches.Clear(); tokens.Clear(); tokensIn.Clear(); panel = null; if (stage != null) Object.Destroy(stage.gameObject); stage = UI.Fill(UI.Node("Stage", root)); }

        void Backdrop(float shade)
        {
            Color light; Rect uv; var art = HearthScene.Backdrop(Steps, "", HearthPlaces.Time.Dusk, out light, out uv); tone = Color.Lerp(Color.white, light, 0.25f);
            if (art != null) { var raw = UI.Node("Painting", stage).gameObject.AddComponent<RawImage>(); raw.texture = art; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false; UI.Place(raw.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(1920f * k, 1080f * k)); }
            dark = UI.Image(stage, new Color(0.05f, 0.02f, 0.09f, shade), UI.White, "Evening"); dark.raycastTarget = false; UI.Fill(dark.rectTransform);
            foreach (var f in new[] { new Vector2(0.146f, 0.615f), new Vector2(0.885f, 0.575f), new Vector2(0.309f, 0.71f), new Vector2(0.716f, 0.675f) }) for (int i = 0; i < 2; i++)
            {
                var g = UI.Image(stage, Color.clear, UI.Soft, "Torch"); g.raycastTarget = false; float s = (i == 0 ? 620f : 170f) * (f.y < 0.65f ? 1f : 0.7f); UI.Place(g.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(W * 0.5f + (f.x - 0.5f) * 1920f * k, (1f - f.y) * 1080f * k), new Vector2(s, s)); torches.Add(g);
            }
        }

        void Back(string label, Action go) { var b = UI.Button(stage, label, go, BtnStyle.Dark, 30); UI.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100)); }
        Image Plate(Vector2 corner, Vector2 at, Vector2 size) { var i = UI.Image(stage, new Color(0.07f, 0.045f, 0.03f, 0.88f), UI.Pill, "Plate"); i.raycastTarget = false; UI.Place(i.rectTransform, corner, corner, at, size); return i; }
        static Text Words(Transform p, int size, Color c, bool title, float l, float t, float r, float b) { var x = UI.Text(p, "", size, c, TextAnchor.MiddleCenter, title, FontStyle.Bold); x.raycastTarget = false; UI.Fill(x.rectTransform, l, t, r, b); x.resizeTextForBestFit = true; x.resizeTextMinSize = 20; x.resizeTextMaxSize = size; return x; }

        void Ladder()
        {
            Clean(); Backdrop(0.3f); Back(GameLab.On ? "‹ Lab" : "‹ City", () => GameRoot.I.Navigate(ScreenId.HearthMap)); var plate = Plate(new Vector2(0, 1), new Vector2(262, -16), new Vector2(560, 100));
            Words(plate.transform, 38, UI.Gold, true, 20, 6, 20, 42).text = "Drum Circle"; Words(plate.transform, 25, UI.Mute, false, 16, 56, 16, 8).text = "Who leads tonight?";
            LadderCards.Draw(stage, W, H, DrumCircle.Ladder().ConvertAll(d => new LadderCards.Rung { hero = DrumCircle.Hero(d), about = d.trick, open = DrumCircle.Open(d), tag = DrumCircle.Clean(d.id) ? "Played, no misses" : DrumCircle.Played(d.id) ? "Played" : "", shut = "First finish a song with {0}.", play = () => Sit(d) }));
        }

        // ---------- the steps ----------

        Dancer Stand(string id, float x, float y, float size, int side)
        {
            var d = new Dancer { id = id, x = x, y = y, size = size, side = side, rt = UI.Node("Dancer_" + id, stage) }; UI.Place(d.rt, Vector2.zero, new Vector2(0.5f, 0), new Vector2(x, y), new Vector2(10, 10)); var s = UI.Image(d.rt, new Color(0f, 0f, 0.03f, 0.7f), UI.Soft, "Shadow"); s.raycastTarget = false; UI.Place(s.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(size * 0.62f, size * 0.17f));
            d.art = UI.Node("Art", d.rt).gameObject.AddComponent<RawImage>(); d.art.raycastTarget = false; UI.Place(d.art.rectTransform, new Vector2(0.5f, 0), new Vector2(0.47f, 0.045f), Vector2.zero, new Vector2(size, size)); Show(d, "idle"); return d;
        }
        void Show(Dancer d, string pose) { if (d.pose == pose) return; d.pose = pose; d.art.texture = Pose(d.id, pose) ?? Pose(d.id, "idle"); }

        void Sit(DrumCircle.Leader l)
        {
            Clean(); leader = l; hero = DrumCircle.Hero(l); game = new DrumGame(l, Random.Range(1, 1000000)); second = game.Second; lightNow = 0f; Backdrop(0.55f);
            // who joins: other friends of yours, never the same crowd twice
            var pool = Game.OwnedCharacters().FindAll(c => c.id != hero.id && Game.Card(c.id) != l.id && Pose(c.id, "victory") != null); for (int i = pool.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var t = pool[i]; pool[i] = pool[j]; pool[j] = t; }
            for (int i = Mathf.Min(DrumGame.Goal, pool.Count) - 1; i >= 0; i--) { int side = i % 2 == 0 ? -1 : 1, far = i / 2; circle.Insert(0, Stand(pool[i].id, W * 0.5f + side * (262f + far * Mathf.Min(178f, (W * 0.5f - 350f) / 3f)), 322f + (far % 2) * 36f, 300f, side)); }
            lead = Stand(hero.id, W * 0.5f, 300f, 470f, 1); lead.shown = 1f;
            string[] names = { "low", "high", "rattle" }; Vector2[] at = { new Vector2(W * 0.17f, 186f), new Vector2(W * 0.83f, 166f), new Vector2(W * 0.5f, 136f) }, size = { new Vector2(360f, 399f), new Vector2(440f, 330f), new Vector2(202f, 270f) }; var tint = new[] { LowC, HighC, RattleC };
            for (int i = 0; i < 3; i++)
            {
                if (i == DrumGame.Rattle && l.rattle == 0) { drums[i] = null; continue; }
                var d = drums[i] = new Drum { at = at[i], size = size[i] }; d.glow = UI.Image(stage, Color.clear, UI.Soft, "Glow"); d.glow.raycastTarget = false; d.glow.color = new Color(tint[i].r, tint[i].g, tint[i].b, 0f); UI.Place(d.glow.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), at[i] + new Vector2(0, size[i].y * 0.12f), size[i] * 2.5f);
                var pic = UI.Node("Drum_" + names[i], stage).gameObject.AddComponent<RawImage>(); pic.texture = Art(names[i]); pic.raycastTarget = false; d.pic = pic; d.rt = pic.rectTransform; UI.Place(d.rt, Vector2.zero, new Vector2(0.5f, 0.5f), at[i], size[i]);
            }
            // the whole lower part of the screen is the drums
            float mid = l.rattle > 0 ? W * 0.15f : 0f; Pad(0f, W * 0.5f - mid, DrumGame.Low); Pad(W * 0.5f + mid, W, DrumGame.High); if (l.rattle > 0) Pad(W * 0.5f - mid, W * 0.5f + mid, DrumGame.Rattle);
            Back("‹ Back", Ladder); Words(Plate(new Vector2(0, 1), new Vector2(262, -16), new Vector2(330, 100)).transform, 38, UI.Gold, true, 20, 4, 20, 6).text = hero.ShortName; var score = Plate(Vector2.one, new Vector2(-36, -16), new Vector2(510, 100)); pips = LadderCards.Dots(score.transform, "Beats", DrumGame.Goal, 22f, 39f); strikes = LadderCards.Dots(score.transform, "Misses", DrumGame.Misses, -22f, 39f);
            bool roomy = W >= 1780f; var say = Plate(new Vector2(0.5f, 1), new Vector2(0, roomy ? -16 : -126), new Vector2(560, 100)); say.rectTransform.anchoredPosition = new Vector2(roomy ? -5 : 0, roomy ? -16 : -126); msg = Words(say.transform, 38, UI.Ink, false, 20, 8, 20, 42); sub = Words(say.transform, 25, UI.Mute, false, 16, 54, 16, 8);
            tokensAt = UI.Node("Beat", stage); UI.Place(tokensAt, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, roomy ? -172 : -282), new Vector2(10, 70));
            var b = UI.Image(stage, UI.Parchment, UI.ParchmentTablet, "Bubble"); b.raycastTarget = false; UI.BubblePaper(b, 80); UI.Trim(b, UI.Sandstone, true); bubble = b.rectTransform; says = Words(b.transform, 30, UI.DarkText, false, 22, 4, 22, 6); bubble.gameObject.SetActive(false);
            GameRoot.I.StartCoroutine(Song(run));
        }

        void Pad(float from, float to, int hit)
        {
            var i = UI.Image(stage, new Color(0, 0, 0, 0.001f), UI.White, "Pad"); i.raycastTarget = true; UI.Place(i.rectTransform, Vector2.zero, Vector2.zero, new Vector2(from, 0), new Vector2(to - from, H * 0.62f)); i.gameObject.AddComponent<CourtPad>().onTap = () => Tap(hit);
        }

        // ---------- a hit ----------

        void Tap(int hit)
        {
            if (game == null || panel != null || Busy) return; if (hit == DrumGame.Both) { Strike(DrumGame.Low); Strike(DrumGame.High); } else Strike(hit); if (!answering) return;   // between turns you may play along
            int at = game.heard; var r = game.Hit(hit, Time.unscaledTime); if (r == DrumGame.Tap.Waiting) return; if (r == DrumGame.Tap.Good || r == DrumGame.Tap.Done) Fill(at); if (r != DrumGame.Tap.Good) { result = r; answering = false; }
        }

        void Strike(int hit) { if (drums[hit] == null) return; drums[hit].hit = 1f; AudioManager.I.PlayClip(DrumSounds.Hit(hit), 0.9f); Haptics.Tick(); }

        void Tokens(bool shown)
        {
            UI.Clear(tokensAt); tokens.Clear(); tokensIn.Clear(); var beat = game.beat; if (beat.Count == 0) return; float last = Mathf.Max(1f, beat[beat.Count - 1].at), gap = Mathf.Min(104f, Mathf.Min(1180f, W - 260f) / last);   // spaced as they are in time
            for (int i = 0; i < beat.Count; i++)
            {
                var ring = UI.Image(tokensAt, new Color(0.07f, 0.045f, 0.03f, 0.9f), UI.Circle, "Token"); ring.raycastTarget = false; float s = Mathf.Min(58f, gap * 0.92f); UI.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((beat[i].at - last * 0.5f) * gap, 0), new Vector2(s, s)); var rim = UI.Image(ring.transform, UI.Sandstone, UI.Ring, "Rim"); rim.raycastTarget = false; UI.Fill(rim.rectTransform);
                var dot = UI.Image(ring.transform, Of(beat[i].hit), UI.Circle, "In"); dot.raycastTarget = false; UI.Fill(dot.rectTransform, 7, 7, 7, 7); if (beat[i].hit == DrumGame.Both) { var two = UI.Image(dot.transform, HighC, UI.Circle, "Two"); two.raycastTarget = false; UI.Fill(two.rectTransform, 9, 9, 9, 9); }
                dot.gameObject.SetActive(shown); tokens.Add(ring); tokensIn.Add(dot);
            }
        }
        static Color Of(int hit) { return hit == DrumGame.High ? HighC : hit == DrumGame.Rattle ? RattleC : LowC; }
        void Fill(int i) { if (i >= 0 && i < tokensIn.Count) { tokensIn[i].gameObject.SetActive(true); tokens[i].rectTransform.localScale = Vector3.one * 1.3f; } }

        // ---------- the song ----------

        bool Busy { get { return GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen; } }
        IEnumerator Wait(float s, int id) { for (float t = 0f; t < s && id == run;) { if (!Busy) t += Mathf.Min(0.05f, Time.unscaledDeltaTime); yield return null; } }
        void Say(string s, string help) { msg.text = s; sub.text = help; }
        void Speak(string s) { if (string.IsNullOrEmpty(s)) { bubble.gameObject.SetActive(false); return; } says.text = s; float w = Mathf.Clamp(s.Length * 15f + 80f, 200f, 540f); UI.Place(bubble, Vector2.zero, new Vector2(0, 0.5f), new Vector2(Mathf.Min(W * 0.5f + 120f, W - w - 20f), 738f), new Vector2(w, 80)); bubble.gameObject.SetActive(true); }
        void Score() { for (int i = 0; i < pips.Count; i++) pips[i].color = i < game.done ? UI.GoldBright : UI.Obsidian; for (int i = 0; i < strikes.Count; i++) strikes[i].color = i < game.misses ? UI.Red : UI.Obsidian; }

        IEnumerator Song(int id)
        {
            Score(); Speak(leader.hello); Say("Listen.", "He plays a beat. Then you play it back."); yield return Wait(2.2f, id);
            while (id == run && !game.Over)
            {
                // his turn
                game.Next(); second = game.Second; Tokens(false); Say("Listen.", game.done == 0 && game.misses == 0 ? "Watch which drum lights up." : game.beat.Count + " hits."); yield return Wait(0.35f, id); if (id != run) yield break; Speak(null);
                var clip = DrumSounds.Play(game.beat, second, 1, 0, 1); AudioManager.I.PlayClip(clip, 0.95f); listening = true; float from = Time.unscaledTime, last = game.beat[game.beat.Count - 1].at * second;
                for (int i = 0; i < game.beat.Count && id == run;)
                {
                    if (Time.unscaledTime - from >= game.beat[i].at * second) { int h = game.beat[i].hit; Fill(i); if (h != DrumGame.High && h != DrumGame.Rattle) drums[0].hit = 1f; if (h == DrumGame.High || h == DrumGame.Both) drums[1].hit = 1f; if (h == DrumGame.Rattle && drums[2] != null) drums[2].hit = 1f; hitPose = h == DrumGame.Low ? "strike" : h == DrumGame.High ? "skill" : h == DrumGame.Rattle ? "windup" : "victory"; poseLeft = Mathf.Min(0.3f, second * 0.42f); i++; continue; }
                    yield return null;
                }
                if (id != run) { Object.Destroy(clip); yield break; } yield return Wait(Mathf.Max(0.45f, second * 0.9f), id); if (id != run) yield break;
                // yours
                listening = false; Tokens(false); Say("Your turn!", game.beat.Exists(n => n.hit == DrumGame.Both) ? UI.ByDevice("Two colours: both drums at once.", "Two colours: both drums at once (the up arrow).") : UI.ByDevice("Start when you like.", "Start when you like. The arrow keys work too.")); result = DrumGame.Tap.Good; answering = true;
                while (id == run && answering) { if (!Busy) { var w = game.Wait(Time.unscaledTime); if (w != DrumGame.Tap.Good) { result = w; answering = false; } } yield return null; }
                if (id != run) yield break; Object.Destroy(clip); Score();
                if (result != DrumGame.Tap.Done)
                {
                    Haptics.Hit(true); AudioManager.I.PlayClip(CourtSounds.Groan, 0.3f); Say(result == DrumGame.Tap.Wrong ? "The wrong drum." : result == DrumGame.Tap.Early ? "Too quick." : "Too slow.", game.Over ? "" : "He plays it again."); Speak(leader.wrong); yield return Wait(1.9f, id); continue;
                }
                // the circle plays it with you
                yield return Wait(0.45f, id); if (id != run) yield break; Say(game.Won ? "Everybody now!" : "Yes!", game.Won ? "The whole city is here." : game.Circle <= 0 ? "" : game.Circle == 1 ? "Somebody joins in." : "The circle grows."); Speak(leader.right);
                int times = game.Won ? 3 : 2; float length = DrumSounds.Bar(game.beat) * times * second; var all = DrumSounds.Play(game.beat, second, times, Mathf.Max(1, game.Circle), Random.Range(1, 9999)); AudioManager.I.PlayClip(all, Mathf.Clamp01(0.8f * GameLab.By("drum.band"))); dancing = true; danceFrom = Time.unscaledTime;
                float until = danceFrom + length; int beatNow = -1; while (id == run && Time.unscaledTime < until) { int n = Mathf.FloorToInt((Time.unscaledTime - danceFrom) / second); if (n != beatNow) { beatNow = n; if (n % 2 == 0) Haptics.Tick(); } if (Time.unscaledTime - danceFrom > 1.8f && bubble.gameObject.activeSelf && !game.Won) Speak(null); yield return null; }
                dancing = false; yield return Wait(0.3f, id); Object.Destroy(all); if (id != run) yield break;
            }
            if (id != run) yield break; bool won = game.Won; string bond = DrumCircle.Finish(leader, won, game.misses); dancing = won; danceFrom = Time.unscaledTime; AudioManager.I.PlayClip(won ? CourtSounds.Cheer : CourtSounds.Groan, 0.5f); Speak(won ? leader.done : leader.over); msg.transform.parent.gameObject.SetActive(false); UI.Clear(tokensAt); yield return Wait(1.6f, id); if (id != run) yield break;
            var l = DrumCircle.Ladder(); int at = l.FindIndex(x => x.id == leader.id); var next = won && at + 1 < l.Count ? l[at + 1] : null;
            var box = UI.Panel(stage); box.raycastTarget = true; panel = box.rectTransform; UI.Place(panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(980, 330));
            var t = UI.Text(panel, won ? "What a song!" : "The circle breaks up.", 46, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(880, 60));
            var s = UI.Text(panel, (won ? (game.misses == 0 ? "Not one miss. " : "") + "You were " + Mathf.RoundToInt(game.InTime * 100f) + "% in time." : "You got " + game.done + " of " + DrumGame.Goal + " beats.") + (bond != "" ? "\n" + bond : ""), 30, UI.Ink, TextAnchor.MiddleCenter); UI.Place(s.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -94), new Vector2(880, 84));
            if (next != null) Choice("Play with " + DrumCircle.Hero(next).ShortName, -215, 440, BtnStyle.Gold, () => Sit(next)); else Choice("Again", -215, 400, BtnStyle.Gold, () => Sit(leader)); Choice("Leave", 235, 360, BtnStyle.Dark, Ladder);
        }
        void Choice(string s, float x, float w, BtnStyle style, Action go) { var b = UI.Button(panel, s, go, style, 30); UI.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 32), new Vector2(w, 110)); }

        // ---------- every frame ----------

        static bool Key(KeyCode a, KeyCode b) { return Input.GetKeyDown(a) || Input.GetKeyDown(b); }

        public override void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime), now = Time.unscaledTime; bool still = Settings.ReduceMotion; if (stage == null) return;
            if (game != null && !Busy) { if (Key(KeyCode.LeftArrow, KeyCode.A)) Tap(DrumGame.Low); if (Key(KeyCode.RightArrow, KeyCode.D)) Tap(DrumGame.High); if (Key(KeyCode.DownArrow, KeyCode.Space)) Tap(DrumGame.Rattle); if (Key(KeyCode.UpArrow, KeyCode.W)) Tap(DrumGame.Both); }
            float want = game == null ? 0.55f : game.Circle / (float)DrumGame.Goal; lightNow = Mathf.MoveTowards(lightNow, want, dt * 0.35f); if (game != null && dark != null) dark.color = new Color(0.05f, 0.02f, 0.09f, Mathf.Lerp(0.55f, 0.14f, lightNow));
            for (int i = 0; i < torches.Count; i++) { float f = still ? 1f : 0.86f + 0.14f * Mathf.Sin(now * (7f + i) + i * 2f) * Mathf.Sin(now * 3.1f + i); torches[i].color = i % 2 == 0 ? new Color(1f, 0.55f, 0.2f, (0.18f + 0.42f * lightNow) * f) : new Color(1f, 0.85f, 0.5f, (0.35f + 0.5f * lightNow) * f); }
            if (game == null || lead == null) return; if (poseLeft > 0f) poseLeft -= dt; float beat = (now - danceFrom) / Mathf.Max(0.2f, second); int step = Mathf.FloorToInt(beat);
            Move(lead, dancing ? (step % 4 == 3 ? "skill" : step % 2 == 0 ? "victory" : "idle") : poseLeft > 0f ? hitPose : "idle", dancing, beat, still, now, 0);
            for (int i = 0; i < circle.Count; i++) { var d = circle[i]; d.shown = Mathf.MoveTowards(d.shown, i < game.Circle ? 1f : 0f, dt * 2.6f); Move(d, dancing ? ((step + i) % 4 == 3 ? "skill" : (step + i) % 2 == 0 ? "victory" : "idle") : "idle", dancing, beat, still, now, i + 1); }
            foreach (var d in drums) if (d != null) { d.hit = Mathf.MoveTowards(d.hit, 0f, dt * 3f); d.lit = Mathf.MoveTowards(d.lit, listening ? 0.42f : 1f, dt * 3f); float li = Mathf.Max(d.lit, Mathf.Clamp01(d.hit * 1.8f)); d.pic.color = new Color(li, li, li, 1f); d.rt.localScale = new Vector3(1f + 0.05f * d.hit, 1f - 0.09f * d.hit, 1f); var c = d.glow.color; c.a = Mathf.Clamp01(d.hit * 1.6f); d.glow.color = c; if (d == drums[2] && !still) d.rt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 60f) * 13f * d.hit); }
            foreach (var t in tokens) if (t != null) t.rectTransform.localScale = Vector3.one * Mathf.MoveTowards(t.rectTransform.localScale.x, 1f, dt * 2f);
        }

        void Move(Dancer d, string pose, bool dance, float beat, bool still, float now, int i)
        {
            Show(d, pose); float hop = dance && !still ? Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) : 0f, k = UI.EaseOutBack(Mathf.Clamp01(d.shown)), breath = still ? 0f : 0.008f * Mathf.Sin(now * 2f + i); d.rt.gameObject.SetActive(d.shown > 0.01f);
            int face = dance && !still && Mathf.FloorToInt(beat / 4f) % 2 == 1 ? -1 : 1; if (d.side > 0 && d != lead) face = -face; d.rt.localScale = new Vector3(k, k, 1f); d.art.color = tone; d.art.rectTransform.localScale = new Vector3(face * (1f - 0.04f * hop), 1f + breath + 0.05f * hop, 1f); d.art.rectTransform.anchoredPosition = new Vector2(0, hop * 34f);
        }
    }
}
