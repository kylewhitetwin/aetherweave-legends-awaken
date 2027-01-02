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

        class Dancer { public string id; public RectTransform rt; public RawImage art; public float x, y, size, shown; public int side; public string pose; public Image shade; public bool here; }
        class Drum { public RectTransform rt; public Image glow; public RawImage pic; public float hit, lit = 1f; public Vector2 at, size, skin; public RawImage stick; public float swing; }

        static readonly Color LowC = new Color32(226, 86, 60, 255), HighC = new Color32(255, 205, 92, 255), RattleC = new Color32(70, 205, 150, 255);

        int run; float W, H, k; DrumCircle.Leader leader; CharacterData hero; DrumGame game; RectTransform stage, tokensAt, panel, bubble; Text msg, sub, says; Image dark; Color tone = Color.white;
        readonly List<Dancer> circle = new List<Dancer>(); Dancer lead; readonly Drum[] drums = new Drum[3]; readonly List<Image> torches = new List<Image>(); readonly List<RawImage> tokens = new List<RawImage>(), tokensIn = new List<RawImage>(); List<Image> pips, strikes;
        bool answering, dancing, listening; Fx fire, floor, air, high; Image floorLight; float nextEmber, flare, gust; readonly float[] nextFlame = new float[4]; int lastStep = -1; float beatRow, beatGap, beatLast; float poseLeft, danceFrom, second = 0.6f, lightNow; DrumGame.Tap result; string hitPose;

        static Texture2D Art(string n) { return Resources.Load<Texture2D>("Hearth/Drums/" + n); }
        /// <summary>The feet of the painting's four fires, and how tall they burn.</summary>
        static readonly Vector3[] Fires = { new Vector3(0.1475f, 0.662f, 1f), new Vector3(0.8775f, 0.617f, 1f), new Vector3(0.3077f, 0.733f, 0.62f), new Vector3(0.7163f, 0.694f, 0.62f) };
        Vector2 FireAt(int i) { return new Vector2(W * 0.5f + (Fires[i].x - 0.5f) * 1920f * k, (1f - Fires[i].y) * 1080f * k); }
        static Texture2D Pose(string id, string pose) { return Resources.Load<Texture2D>("BattleSprites/" + id + "_chibi/" + pose); }

        public override void OnClose() { run++; game = null; answering = false; }
        public override void Build() { run++; W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f; k = Mathf.Max(W / 1920f, H / 1080f) * 1.1f; stage = null; Ladder(); }

        void Clean() { run++; fire = floor = air = high = null; floorLight = null; flare = gust = 0f; lastStep = -1; game = null; answering = dancing = listening = false; circle.Clear(); lead = null; torches.Clear(); tokens.Clear(); tokensIn.Clear(); panel = null; if (stage != null) Object.Destroy(stage.gameObject); stage = UI.Fill(UI.Node("Stage", root)); }

        void Backdrop(float shade)
        {
            Color light; Rect uv; var art = HearthScene.Backdrop(Steps, "", HearthPlaces.Time.Dusk, out light, out uv); tone = Color.Lerp(Color.white, light, 0.25f);
            if (art != null) { var raw = UI.Node("Painting", stage).gameObject.AddComponent<RawImage>(); raw.texture = art; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false; UI.Place(raw.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(1920f * k, 1080f * k)); }
            dark = UI.Image(stage, new Color(0.05f, 0.02f, 0.09f, shade), UI.White, "Evening"); dark.raycastTarget = false; UI.Fill(dark.rectTransform);
            foreach (var f in new[] { new Vector2(0.146f, 0.615f), new Vector2(0.885f, 0.575f), new Vector2(0.309f, 0.71f), new Vector2(0.716f, 0.675f) }) for (int i = 0; i < 2; i++)
            {
                var g = UI.Image(stage, Color.clear, UI.Soft, "Torch"); g.raycastTarget = false; float s = (i == 0 ? 620f : 170f) * (f.y < 0.65f ? 1f : 0.7f); UI.Place(g.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(W * 0.5f + (f.x - 0.5f) * 1920f * k, (1f - f.y) * 1080f * k), new Vector2(s, s)); torches.Add(g);
            }
            fire = new Fx(UI.Fill(UI.Node("Fire", stage)), Color.white, 130);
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
            var d = new Dancer { id = id, x = x, y = y, size = size, side = side, rt = UI.Node("Dancer_" + id, stage) }; UI.Place(d.rt, Vector2.zero, new Vector2(0.5f, 0), new Vector2(x, y), new Vector2(10, 10)); var s = d.shade = UI.Image(d.rt, new Color(0f, 0f, 0.03f, 0.7f), UI.Soft, "Shadow"); s.raycastTarget = false; UI.Place(s.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(size * 0.62f, size * 0.17f));
            d.art = UI.Node("Art", d.rt).gameObject.AddComponent<RawImage>(); d.art.raycastTarget = false; UI.Place(d.art.rectTransform, new Vector2(0.5f, 0), new Vector2(0.47f, 0.045f), Vector2.zero, new Vector2(size, size)); Show(d, "idle"); return d;
        }
        void Show(Dancer d, string pose) { if (d.pose == pose) return; d.pose = pose; d.art.texture = Pose(d.id, pose) ?? Pose(d.id, "idle"); }

        void Sit(DrumCircle.Leader l)
        {
            Clean(); leader = l; hero = DrumCircle.Hero(l); game = new DrumGame(l, Random.Range(1, 1000000)); second = game.Second; lightNow = 0f; Backdrop(0.55f);
            floorLight = UI.Image(stage, Color.clear, UI.Soft, "FloorLight"); floorLight.raycastTarget = false; UI.Place(floorLight.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(W * 0.5f, 312f), new Vector2(W * 0.92f, 430f)); floor = new Fx(UI.Fill(UI.Node("Floor", stage)), tone, 110);
            // who joins: other friends of yours, never the same crowd twice
            var pool = DrumCircle.Dancers(l).FindAll(c => Pose(c.id, "victory") != null); for (int i = pool.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var t = pool[i]; pool[i] = pool[j]; pool[j] = t; }
            for (int i = Mathf.Min(DrumGame.Goal, pool.Count) - 1; i >= 0; i--) { int side = i % 2 == 0 ? -1 : 1, far = i / 2; circle.Insert(0, Stand(pool[i].id, W * 0.5f + side * (262f + far * Mathf.Min(178f, (W * 0.5f - 350f) / 3f)), 322f + (far % 2) * 36f, 300f, side)); }
            lead = Stand(hero.id, W * 0.5f, 300f, 470f, 1); lead.shown = 1f; lead.here = true;
            string[] names = { "low", "high", "rattle" }; Vector2[] at = { new Vector2(W * 0.17f, 186f), new Vector2(W * 0.83f, 166f), new Vector2(W * 0.5f, 136f) }, size = { new Vector2(360f, 399f), new Vector2(440f, 330f), new Vector2(202f, 270f) }; var tint = new[] { LowC, HighC, RattleC };
            for (int i = 0; i < 3; i++)
            {
                if (i == DrumGame.Rattle && l.rattle == 0) { drums[i] = null; continue; }
                var d = drums[i] = new Drum { at = at[i], size = size[i] }; d.skin = at[i] + new Vector2(0, size[i].y * (i == 0 ? 0.326f : i == 1 ? 0.14f : 0.18f)); if (i != DrumGame.Rattle) { var sh = UI.Image(stage, new Color(0f, 0f, 0.02f, 0.75f), UI.Soft, "Shadow"); sh.raycastTarget = false; UI.Place(sh.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), at[i] + new Vector2(0, -size[i].y * 0.45f), new Vector2(size[i].x * 1.25f, size[i].y * 0.34f)); } d.glow = UI.Image(stage, Color.clear, UI.Soft, "Glow"); d.glow.raycastTarget = false; d.glow.color = new Color(tint[i].r, tint[i].g, tint[i].b, 0f); UI.Place(d.glow.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), at[i] + new Vector2(0, size[i].y * 0.12f), size[i] * 2.5f);
                var pic = UI.Node("Drum_" + names[i], stage).gameObject.AddComponent<RawImage>(); pic.texture = Art(names[i]); pic.raycastTarget = false; d.pic = pic; d.rt = pic.rectTransform; UI.Place(d.rt, Vector2.zero, new Vector2(0.5f, 0.5f), at[i], size[i]);
            }
            // what flies up from the drums, and the sticks in your two hands (your hands are below the screen)
            air = new Fx(UI.Fill(UI.Node("Air", stage)), Color.white, 130);
            for (int i = 0; i < 2; i++) { var w = UI.Node("Stick", stage).gameObject.AddComponent<RawImage>(); w.texture = Art("stick"); w.raycastTarget = false; UI.Place(w.rectTransform, Vector2.zero, new Vector2(0.03f, 0.5f), new Vector2(-900, -900), new Vector2(430f, 60f)); drums[i].stick = w; Hold(i, 0f); }
            // the whole lower part of the screen is the drums
            float mid = l.rattle > 0 ? W * 0.15f : 0f; Pad(0f, W * 0.5f - mid, DrumGame.Low); Pad(W * 0.5f + mid, W, DrumGame.High); if (l.rattle > 0) Pad(W * 0.5f - mid, W * 0.5f + mid, DrumGame.Rattle);
            Back("‹ Back", Ladder); Words(Plate(new Vector2(0, 1), new Vector2(262, -16), new Vector2(330, 100)).transform, 38, UI.Gold, true, 20, 4, 20, 6).text = hero.ShortName; var score = Plate(Vector2.one, new Vector2(-36, -16), new Vector2(510, 100)); pips = LadderCards.Dots(score.transform, "Beats", DrumGame.Goal, 22f, 39f); strikes = LadderCards.Dots(score.transform, "Misses", DrumGame.Misses, -22f, 39f);
            bool roomy = W >= 1780f; var say = Plate(new Vector2(0.5f, 1), new Vector2(0, roomy ? -16 : -126), new Vector2(560, 100)); say.rectTransform.anchoredPosition = new Vector2(roomy ? -5 : 0, roomy ? -16 : -126); msg = Words(say.transform, 38, UI.Ink, false, 20, 8, 20, 42); sub = Words(say.transform, 25, UI.Mute, false, 16, 54, 16, 8);
            tokensAt = UI.Node("Beat", stage); UI.Place(tokensAt, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, roomy ? -172 : -282), new Vector2(10, 70));
            beatRow = H - (roomy ? 172f : 282f); high = new Fx(UI.Fill(UI.Node("High", stage)), Color.white, 60);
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

        /// <summary>A drum sounds, his or yours: its skin rings, and sparks and dust jump off it.</summary>
        void Sound(int hit, bool mine)
        {
            var d = drums[hit]; if (d == null) return; d.hit = 1f; var c = Of(hit); flare = Mathf.Max(flare, 0.5f);
            if (hit != DrumGame.Rattle) { air.Ring(d.skin, d.size.x * (hit == 0 ? 0.78f : 0.6f), hit == 0 ? 0.36f : 0.3f, new Color(c.r, c.g, c.b, 0.95f), 0.42f); air.Burst("spark", d.skin, mine ? 9 : 5, 420f, 0.6f, new Vector2(24, 24), c, UI.GoldBright); floor.Puff(d.at + new Vector2(-d.size.x * 0.36f, -d.size.y * 0.44f), 78f, -1f); floor.Puff(d.at + new Vector2(d.size.x * 0.36f, -d.size.y * 0.44f), 78f, 1f); }
            else air.Burst("spark", d.skin, mine ? 8 : 5, 340f, 0.55f, new Vector2(20, 20), c, UI.GoldBright);
        }

        /// <summary>Your stick by its drum: up and ready, or (down: 1) on the skin.</summary>
        void Hold(int i, float down)
        {
            var d = drums[i]; if (d == null || d.stick == null) return; float inward = i == 0 ? 1f : -1f; Vector2 hand = new Vector2(d.at.x + inward * 262f, -58f), rest = d.skin + new Vector2(inward * 84f, 96f), tip = Vector2.Lerp(rest, d.skin + new Vector2(inward * 26f, 14f), down), way = tip - hand;
            d.stick.rectTransform.anchoredPosition = hand; d.stick.rectTransform.sizeDelta = new Vector2(way.magnitude * 1.03f, 58f); d.stick.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        }

        void Strike(int hit) { if (drums[hit] == null) return; Sound(hit, true); drums[hit].swing = 1f; AudioManager.I.PlayClip(DrumSounds.Hit(hit), 0.9f); Haptics.Tick(); }

        void Tokens(bool shown)
        {
            UI.Clear(tokensAt); tokens.Clear(); tokensIn.Clear(); var beat = game.beat; if (beat.Count == 0) return; float last = Mathf.Max(1f, beat[beat.Count - 1].at), gap = Mathf.Min(104f, Mathf.Min(1180f, W - 260f) / last);   // spaced as they are in time
            beatGap = gap; beatLast = last; var beam = UI.Image(tokensAt, new Color(0.07f, 0.045f, 0.03f, 0.82f), UI.Pill, "Beam"); beam.raycastTarget = false; UI.Place(beam.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(last * gap + 110f, 84f));
            for (int i = 0; i < beat.Count; i++)
            {
                float s = Mathf.Min(66f, gap * 0.94f); var ring = Stone(tokensAt, "empty"); UI.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((beat[i].at - last * 0.5f) * gap, 0), new Vector2(s, s));
                var dot = Stone(ring.transform, beat[i].hit == DrumGame.Both ? "both" : beat[i].hit == DrumGame.High ? "high" : beat[i].hit == DrumGame.Rattle ? "rattle" : "low"); UI.Fill(dot.rectTransform);
                dot.gameObject.SetActive(shown); tokens.Add(ring); tokensIn.Add(dot);
            }
        }
        /// <summary>A carved stone of the beat (token_low, _high, _rattle, _both, _empty).</summary>
        static RawImage Stone(Transform p, string n) { var i = UI.Node("Token", p).gameObject.AddComponent<RawImage>(); i.texture = Art("token_" + n); i.raycastTarget = false; return i; }
        static Color Of(int hit) { return hit == DrumGame.High ? HighC : hit == DrumGame.Rattle ? RattleC : LowC; }
        void Fill(int i) { if (i >= 0 && i < tokensIn.Count) { tokensIn[i].gameObject.SetActive(true); tokens[i].rectTransform.localScale = Vector3.one * 1.3f; int h = game != null && i < game.beat.Count ? game.beat[i].hit : 0; var c = Of(h); high.Add("glint", new Vector2(W * 0.5f + (game.beat[i].at - beatLast * 0.5f) * beatGap, beatRow), Vector2.zero, 0.4f, new Vector2(130, 130), Color.Lerp(c, Color.white, 0.4f), 0f, 0f, 90f, 0.3f); } }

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
                    if (Time.unscaledTime - from >= game.beat[i].at * second) { int h = game.beat[i].hit; Fill(i); if (h != DrumGame.High && h != DrumGame.Rattle) Sound(0, false); if (h == DrumGame.High || h == DrumGame.Both) Sound(1, false); if (h == DrumGame.Rattle) Sound(2, false); var hc = Of(h); floor.Ring(new Vector2(lead.x, lead.y + 8f), 330f, 0.3f, new Color(hc.r, hc.g, hc.b, 0.9f), 0.5f); hitPose = h == DrumGame.Low ? "strike" : h == DrumGame.High ? "skill" : h == DrumGame.Rattle ? "windup" : "victory"; poseLeft = Mathf.Min(0.3f, second * 0.42f); i++; continue; }
                    yield return null;
                }
                if (id != run) { Object.Destroy(clip); yield break; } yield return Wait(Mathf.Max(0.45f, second * 0.9f), id); if (id != run) yield break;
                // yours
                listening = false; Tokens(false); Say("Your turn!", game.beat.Exists(n => n.hit == DrumGame.Both) ? UI.ByDevice("Two colours: both drums at once.", "Two colours: both drums at once (the up arrow).") : UI.ByDevice("Start when you like.", "Start when you like. The arrow keys work too.")); result = DrumGame.Tap.Good; answering = true;
                while (id == run && answering) { if (!Busy) { var w = game.Wait(Time.unscaledTime); if (w != DrumGame.Tap.Good) { result = w; answering = false; } } yield return null; }
                if (id != run) yield break; Object.Destroy(clip); Score();
                if (result != DrumGame.Tap.Done)
                {
                    Haptics.Hit(true); gust = 1f; AudioManager.I.PlayClip(CourtSounds.Groan, 0.3f); Say(result == DrumGame.Tap.Wrong ? "The wrong drum." : result == DrumGame.Tap.Early ? "Too quick." : "Too slow.", game.Over ? "" : "He plays it again."); Speak(leader.wrong); yield return Wait(1.9f, id); continue;
                }
                // the circle plays it with you
                yield return Wait(0.45f, id); if (id != run) yield break; Say(game.Won ? "Everybody now!" : "Yes!", game.Won ? "The whole city is here." : game.Circle <= 0 ? "" : game.Circle == 1 ? "Somebody joins in." : "The circle grows."); Speak(leader.right);
                int times = game.Won ? 3 : 2; float length = DrumSounds.Bar(game.beat) * times * second; var all = DrumSounds.Play(game.beat, second, times, Mathf.Max(1, game.Circle), Random.Range(1, 9999)); AudioManager.I.PlayClip(all, Mathf.Clamp01(0.8f * GameLab.By("drum.band"))); dancing = true; danceFrom = Time.unscaledTime; lastStep = -1; flare = 1f; if (game.Won) Petals();
                float until = danceFrom + length; int beatNow = -1; while (id == run && Time.unscaledTime < until) { int n = Mathf.FloorToInt((Time.unscaledTime - danceFrom) / second); if (n != beatNow) { beatNow = n; if (n % 2 == 0) Haptics.Tick(); } if (Time.unscaledTime - danceFrom > 1.8f && bubble.gameObject.activeSelf && !game.Won) Speak(null); yield return null; }
                dancing = false; yield return Wait(0.3f, id); Object.Destroy(all); if (id != run) yield break;
            }
            if (id != run) yield break; bool won = game.Won; string bond = DrumCircle.Finish(leader, won, game.misses); dancing = won; danceFrom = Time.unscaledTime; lastStep = -1; if (won) Petals(); else gust = 1f; AudioManager.I.PlayClip(won ? CourtSounds.Cheer : CourtSounds.Groan, 0.5f); Speak(won ? leader.done : leader.over); msg.transform.parent.gameObject.SetActive(false); UI.Clear(tokensAt); yield return Wait(1.6f, id); if (id != run) yield break;
            var l = DrumCircle.Ladder(); int at = l.FindIndex(x => x.id == leader.id); var next = won && at + 1 < l.Count ? l[at + 1] : null;
            var box = UI.Panel(stage); box.raycastTarget = true; panel = box.rectTransform; UI.Place(panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(980, 330));
            var t = UI.Text(panel, won ? "What a song!" : "The circle breaks up.", 46, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(880, 60));
            var s = UI.Text(panel, (won ? (game.misses == 0 ? "Not one miss. " : "") + "You were " + Mathf.RoundToInt(game.InTime * 100f) + "% in time." : "You got " + game.done + " of " + DrumGame.Goal + " beats.") + (bond != "" ? "\n" + bond : ""), 30, UI.Ink, TextAnchor.MiddleCenter); UI.Place(s.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -94), new Vector2(880, 84));
            if (next != null) Choice("Play with " + DrumCircle.Hero(next).ShortName, -215, 440, BtnStyle.Gold, () => Sit(next)); else Choice("Again", -215, 400, BtnStyle.Gold, () => Sit(leader)); Choice("Leave", 235, 360, BtnStyle.Dark, Ladder);
        }
        void Choice(string s, float x, float w, BtnStyle style, Action go) { var b = UI.Button(panel, s, go, style, 30); UI.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 32), new Vector2(w, 110)); }

        // ---------- every frame ----------

        void Petals() { for (int i = 0; i < 6; i++) high.Burst("petal", new Vector2(W * (0.1f + 0.16f * i), H * 0.42f), 8, 680f, 2.4f, new Vector2(34, 21), new Color(1f, 0.6f, 0.2f), new Color(1f, 0.82f, 0.3f), new Color(0.95f, 0.38f, 0.5f)); }

        /// <summary>The four fires: higher the more dance, flat for a moment after a miss, and embers from them over the whole place.</summary>
        void Burn(float dt)
        {
            if (fire == null) return; flare = Mathf.MoveTowards(flare, 0f, dt * 2.2f); gust = Mathf.MoveTowards(gust, 0f, dt * 0.9f); float tall = (0.72f + 0.6f * lightNow + 0.3f * flare) * (1f - 0.55f * gust);
            for (int i = 0; i < 4; i++)
            {
                nextFlame[i] -= dt; if (nextFlame[i] > 0f || dt <= 0f) continue; nextFlame[i] = Random.Range(0.045f, 0.085f); var at = FireAt(i); float s = Fires[i].z * k * tall;
                fire.Add("flame", at + new Vector2(Random.Range(-20f, 20f) * Fires[i].z * k, 30f * s), new Vector2(Random.Range(-10f, 10f), 78f * s), Random.Range(0.32f, 0.55f), new Vector2(46f, 84f) * s * Random.Range(0.75f, 1.2f), new Color(1f, Random.Range(0.72f, 0.95f), Random.Range(0.5f, 0.75f), 0.85f), 0f, 0f, 0f, -0.45f);
                if (gust > 0.3f) fire.Add("puff", at + new Vector2(0, 40f * s), new Vector2(Random.Range(-16f, 16f), 90f), 1.4f, Vector2.one * 60f * Fires[i].z, new Color(0.42f, 0.36f, 0.4f, 0.5f), 0f, 0f, 40f, 1.6f);
            }
            nextEmber -= dt; if (nextEmber > 0f || dt <= 0f) return; nextEmber = Random.Range(0.1f, 0.2f) / (0.35f + 1.5f * lightNow + flare); int f = Random.Range(0, 4);
            (air ?? fire).Add("spark", FireAt(f) + new Vector2(Random.Range(-24f, 24f), 50f), new Vector2(Random.Range(-46f, 46f), Random.Range(90f, 210f)), Random.Range(1.6f, 3.4f), Vector2.one * Random.Range(9f, 18f), new Color(1f, Random.Range(0.5f, 0.8f), 0.25f, 1f), 0f, 0f, 0f, -0.4f, 20f);
        }

        static bool Key(KeyCode a, KeyCode b) { return Input.GetKeyDown(a) || Input.GetKeyDown(b); }

        public override void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime), now = Time.unscaledTime; bool still = Settings.ReduceMotion; if (stage == null) return;
            if (game != null && !Busy) { if (Key(KeyCode.LeftArrow, KeyCode.A)) Tap(DrumGame.Low); if (Key(KeyCode.RightArrow, KeyCode.D)) Tap(DrumGame.High); if (Key(KeyCode.DownArrow, KeyCode.Space)) Tap(DrumGame.Rattle); if (Key(KeyCode.UpArrow, KeyCode.W)) Tap(DrumGame.Both); }
            float want = game == null ? 0.55f : game.Circle / (float)DrumGame.Goal; lightNow = Mathf.MoveTowards(lightNow, want, dt * 0.35f); if (game != null && dark != null) dark.color = new Color(0.05f, 0.02f, 0.09f, Mathf.Lerp(0.55f, 0.14f, lightNow));
            for (int i = 0; i < torches.Count; i++) { float f = still ? 1f : 0.86f + 0.14f * Mathf.Sin(now * (7f + i) + i * 2f) * Mathf.Sin(now * 3.1f + i); torches[i].color = i % 2 == 0 ? new Color(1f, 0.55f, 0.2f, (0.18f + 0.42f * lightNow) * f) : new Color(1f, 0.85f, 0.5f, (0.35f + 0.5f * lightNow) * f); }
            Burn(dt); fire.Tick(dt); if (floor != null) floor.Tick(dt); if (air != null) air.Tick(dt); if (high != null) high.Tick(dt);
            if (game == null || lead == null) return; if (poseLeft > 0f) poseLeft -= dt; float beat = (now - danceFrom) / Mathf.Max(0.2f, second); int step = Mathf.FloorToInt(beat);
            if (dancing && step != lastStep) { lastStep = step; flare = Mathf.Max(flare, 0.7f); floor.Ring(new Vector2(lead.x, lead.y + 8f), 420f, 0.3f, new Color(1f, 0.8f, 0.45f, 0.7f), 0.55f); foreach (var d in circle) if (d.shown > 0.9f) Land(d); Land(lead); }
            if (floorLight != null) { float pulse = dancing && !still ? Mathf.Pow(1f - Mathf.Repeat(beat, 1f), 2f) : 0f; floorLight.color = new Color(1f, 0.56f, 0.22f, (0.07f + 0.24f * lightNow) * (1f + 0.7f * pulse) * (1f - 0.5f * gust)); }
            Move(lead, dancing ? (step % 4 == 3 ? "skill" : step % 2 == 0 ? "victory" : "idle") : poseLeft > 0f ? hitPose : "idle", dancing, beat, still, now, 0);
            for (int i = 0; i < circle.Count; i++) { var d = circle[i]; bool here = i < game.Circle; if (here != d.here) { d.here = here; for (int n = 0; n < 4; n++) floor.Puff(new Vector2(d.x + Random.Range(-60f, 60f), d.y), 110f, Random.Range(-1f, 1f)); if (here) floor.Ring(new Vector2(d.x, d.y + 6f), 260f, 0.3f, new Color(1f, 0.84f, 0.5f, 0.85f)); } d.shown = Mathf.MoveTowards(d.shown, here ? 1f : 0f, dt * 2.6f); Move(d, dancing ? ((step + i) % 4 == 3 ? "skill" : (step + i) % 2 == 0 ? "victory" : "idle") : "idle", dancing, beat, still, now, i + 1); }
            foreach (var d in drums) if (d != null) { d.hit = Mathf.MoveTowards(d.hit, 0f, dt * 3f); d.lit = Mathf.MoveTowards(d.lit, listening ? 0.42f : 1f, dt * 3f); float li = Mathf.Max(d.lit, Mathf.Clamp01(d.hit * 1.8f)); d.pic.color = new Color(li, li, li, 1f); d.rt.localScale = new Vector3(1f + 0.05f * d.hit, 1f - 0.09f * d.hit, 1f); var c = d.glow.color; c.a = Mathf.Clamp01(d.hit * 1.6f); d.glow.color = c; if (d == drums[2] && !still) d.rt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 60f) * 13f * d.hit); }
            for (int i = 0; i < 2; i++) { var d = drums[i]; if (d == null || d.stick == null) continue; d.swing = Mathf.MoveTowards(d.swing, 0f, dt * 4.2f); Hold(i, d.swing * d.swing * (3f - 2f * d.swing)); float li = Mathf.Max(0.55f, d.lit); d.stick.color = new Color(li, li, li, 1f); d.rt.anchoredPosition = d.at + new Vector2(0, still ? 0f : 10f * Mathf.Sin(d.hit * Mathf.PI)); }
            foreach (var t in tokens) if (t != null) t.rectTransform.localScale = Vector3.one * Mathf.MoveTowards(t.rectTransform.localScale.x, 1f, dt * 2f);
        }

        void Land(Dancer d) { floor.Puff(new Vector2(d.x - d.size * 0.16f, d.y), d.size * 0.17f, -1f); floor.Puff(new Vector2(d.x + d.size * 0.16f, d.y), d.size * 0.17f, 1f); }

        void Move(Dancer d, string pose, bool dance, float beat, bool still, float now, int i)
        {
            Show(d, pose); float hop = dance && !still ? Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) : 0f, k = UI.EaseOutBack(Mathf.Clamp01(d.shown)), breath = still ? 0f : 0.008f * Mathf.Sin(now * 2f + i); d.rt.gameObject.SetActive(d.shown > 0.01f);
            int face = dance && !still && Mathf.FloorToInt(beat / 4f) % 2 == 1 ? -1 : 1; if (d.side > 0 && d != lead) face = -face; d.rt.localScale = new Vector3(k, k, 1f); float warm = Mathf.Clamp01(0.3f + 0.7f * lightNow + 0.25f * flare - 0.4f * gust); d.art.color = Color.Lerp(tone * new Color(0.74f, 0.7f, 0.84f, 1f), tone * new Color(1f, 0.965f, 0.9f, 1f), warm); d.shade.rectTransform.localScale = Vector3.one * (1f - 0.22f * hop); d.art.rectTransform.localScale = new Vector3(face * (1f - 0.04f * hop), 1f + breath + 0.05f * hop, 1f); d.art.rectTransform.anchoredPosition = new Vector2(0, hop * 34f);
        }
    }
}
