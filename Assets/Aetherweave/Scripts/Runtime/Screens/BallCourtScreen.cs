using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>A half of the court: it counts the moment you touch it, not when you let go.</summary>
    public class CourtPad : MonoBehaviour, IPointerDownHandler
    {
        public Action onTap;
        public void OnPointerDown(PointerEventData e) { if (onTap != null) onTap(); }
    }

    /// <summary>
    /// The Great Ball Court (Kyle, 1 Jan 2027; tried in the mockup first): your record against each hero, a match one on one or two on two,
    /// and a lesson in the timing. The rules are BallMatch's (Core/BallCourt); this draws them over the court's painting, whose own two stone
    /// rings the gold ball goes through.
    /// </summary>
    public class BallCourtScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return HearthSounds.Music("The Great Ball Court"); } }

        // who you last chose, for the session (card ids)
        [AutoStaticsCleanup] static string lastFoe, lastMate; [AutoStaticsCleanup] static bool lastTwo;

        readonly CharacterData asked;
        List<CharacterData> players; CharacterData foe, second, mate; bool two, pickMate;
        float W, H;
        RectTransform stage, lobby, hud, endPanel; AudioSource crowd; float crowdWant;
        BallMatch match;

        public BallCourtScreen(CharacterData against = null) { asked = against; }

        public override void Build()
        {
            W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f;
            match = null; lobby = hud = endPanel = null;
            players = BallCourt.Players();
            foe = asked ?? players.Find(c => Game.Card(c.id) == lastFoe) ?? players.Find(c => BallCourt.Look(c).won == 0) ?? (players.Count > 0 ? players[0] : null);
            two = lastTwo && players.Count > 2;
            mate = players.Find(c => Game.Card(c.id) == lastMate);
            Settle();
            // the court, 1280 by 720 like the match's own places, filling the screen
            stage = UI.Node("Court", root);
            UI.Place(stage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280, 720));
            stage.localScale = Vector3.one * Mathf.Max(W / 1280f, H / 720f);
            Color light; Rect uv;
            var art = HearthScene.Backdrop("The Great Ball Court", "", HearthCity.Time, out light, out uv);
            if (art != null)
            {
                var raw = UI.Node("Art", stage).gameObject.AddComponent<RawImage>();
                raw.texture = art; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false;
                UI.Fill(raw.rectTransform, -16, -10, -16, -10);   // a little larger, for the shake
            }
            tone = Color.Lerp(Color.white, light, 0.35f); dust = air = null;
            life = art != null && art.name == "bg_ballcourt" ? new CourtLife(stage, light) : null;   // they stand where this painting has its ledges
            crowd = root.gameObject.GetComponent<AudioSource>();
            if (crowd == null) crowd = root.gameObject.AddComponent<AudioSource>();
            crowd.loop = true; crowd.playOnAwake = false; crowd.volume = 0f; crowdWant = 0f;
            Lobby();
        }
        Color tone = Color.white; CourtLife life; Fx dust, air; readonly RectTransform[] knobs = new RectTransform[2]; readonly float[] pushed = new float[2];

        public override void OnClose() { match = null; if (crowd != null) { crowd.Stop(); Object.Destroy(crowd); } crowd = null; }

        /// <summary>A partner who isn't the opponent, and somebody beside the opponent.</summary>
        void Settle()
        {
            if (foe == null) return;
            if (mate == null || mate == foe)
            {
                mate = null; int most = -1;   // the closest to you
                foreach (var c in players) { var o = Game.Owned(c.id); if (c != foe && o != null && o.bond > most) { most = o.bond; mate = c; } }
            }
            second = mate != null ? BallCourt.Beside(foe, mate, players) : null;
            if (second == null) two = false;
            lastFoe = Game.Card(foe.id); lastTwo = two; if (mate != null) lastMate = Game.Card(mate.id);
        }

        // ---------- before the match ----------

        void Lobby()
        {
            if (lobby != null) Object.Destroy(lobby.gameObject);
            lobby = UI.Fill(UI.Node("Lobby", root));
            var back = UI.Button(lobby, GameLab.On ? "‹ Lab" : "‹ City", () => GameRoot.I.Navigate(ScreenId.HearthMap), BtnStyle.Dark, 30);
            UI.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100));
            var plate = Plate(lobby, new Vector2(0, 1), new Vector2(262, -16), new Vector2(480, 100));
            var t = UI.Text(plate.transform, "The Ball Court", 36, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Fill(t.rectTransform, 20, 6, 20, 42);
            var sub = UI.Text(plate.transform, GameLab.On ? "The lab: nothing is kept" : !BallCourt.BondToday ? "Today\u2019s bond is done. Play for fun." : two ? "+" + BallCourt.TeamBond + " bond each for today\u2019s first match" : "+" + BallCourt.MatchBond + " bond for today\u2019s first match", 23, UI.Mute, TextAnchor.MiddleCenter);
            UI.Fill(sub.rectTransform, 16, 56, 16, 8);
            if (foe == null) return;
            if (players.Count > 2)
                for (int i = 0; i < 2; i++)
                {
                    bool duo = i == 1;
                    var b = UI.Button(lobby, duo ? "Two on two" : "One on one", () => { two = duo; if (!duo) pickMate = false; Settle(); Lobby(); }, two == duo ? BtnStyle.Gold : BtnStyle.Dark, 27);
                    UI.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36 + i * 246, -132), new Vector2(232, 100));
                }
            float listW = Mathf.Min(660f, W * 0.36f), mid = (W - listW - 36f) * 0.5f, tall = H - 470f;
            // who you face, standing on the court
            var line = new List<CharacterData> { foe }; if (two) line.Add(second);
            for (int i = 0; i < line.Count; i++)
            {
                var c = line[i]; var art = c.FullBody(Emotion.Neutral) ?? SideArt.Get(c, false, true) ?? c.GetPortrait(0);
                float h = tall * Size(c) * (two ? 0.94f : 1f);
                var img = UI.Image(lobby, tone, art, "Stand_" + c.id); img.raycastTarget = false; img.preserveAspect = true;
                UI.Place(img.rectTransform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(mid + (line.Count == 1 ? 0f : i == 0 ? -215f : 215f), 318), new Vector2(Mathf.Min(h * 1.1f, two ? 470f : 760f), h));
            }
            var says = Plate(lobby, new Vector2(0, 0), new Vector2(mid, 262), new Vector2(Mathf.Min(760f, mid * 2f - 40f), 56)); says.rectTransform.pivot = new Vector2(0.5f, 0);
            var st = UI.Text(says.transform, two ? foe.ShortName + " and " + second.ShortName + ". Your bond with " + mate.ShortName + " is " + Game.Owned(mate.id).bond + "." : BallCourt.StyleOf(foe).says, 27, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(st.rectTransform, 24, 0, 24, 2); st.resizeTextForBestFit = true; st.resizeTextMinSize = 20; st.resizeTextMaxSize = 27;
            var go = UI.Button(lobby, two ? "Play with " + mate.ShortName : "Play " + foe.ShortName, () => Play(BallMatch.Mode.Match), BtnStyle.Gold, 38);
            UI.Place((RectTransform)go.transform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(mid, 134), new Vector2(520, 116));
            var learn = UI.Button(lobby, "Show me the timing", () => Play(BallMatch.Mode.Watch), BtnStyle.Dark, 27);
            UI.Place((RectTransform)learn.transform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(mid, 20), new Vector2(360, 100));
            List(listW);
        }

        void List(float w)
        {
            var box = UI.Panel(lobby); box.raycastTarget = true;
            var rt = box.rectTransform; rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 0.5f);
            rt.offsetMin = new Vector2(-36f - w, 20); rt.offsetMax = new Vector2(-36, -16);
            int beaten = 0; foreach (var c in players) if (BallCourt.Look(c).won > 0) beaten++;
            bool partner = two && pickMate;
            var head = UI.Text(rt, partner ? "Your partner" : two ? "Play against" : "Your record", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Row(head.rectTransform, 32, -14, 32, 60);
            if (!two) { var n = UI.Text(rt, beaten + " of " + players.Count + " beaten", 26, UI.Mute, TextAnchor.MiddleRight, false, FontStyle.Bold); Row(n.rectTransform, 32, -14, 32, 60); }
            float top = 84f;
            if (two)
            {
                for (int i = 0; i < 2; i++)
                {
                    bool m = i == 1;
                    var b = UI.Button(rt, m ? "With " + mate.ShortName : "Against " + foe.ShortName, () => { pickMate = m; Lobby(); }, pickMate == m ? BtnStyle.Gold : BtnStyle.Dark, 26);
                    UI.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24 + i * ((w - 48f) * 0.5f + 6f), -80), new Vector2((w - 60f) * 0.5f, 100));
                }
                top = 192f;
            }
            var area = UI.Fill(UI.Node("List", rt), 18, top, 18, 22);
            var list = UI.Scroll(area, 10, 6); UI.AddScrollBar(list);
            foreach (var c in players)
            {
                if (two && (partner ? c == foe : c == mate)) continue;
                var who = c; var r = BallCourt.Look(c); var style = BallCourt.StyleOf(c); int level = BallCourt.Level(style);
                bool on = partner ? c == mate : c == foe;
                var row = UI.Image(list, on ? new Color(0.25f, 0.18f, 0.1f, 1f) : new Color(0.1f, 0.075f, 0.055f, 1f), UI.Pill, "Row_" + c.id);
                UI.Trim(row, on ? UI.GoldBright : UI.SandstoneDark); UI.Size(row, -1, 100, 1);
                UI.Click(row, () => { if (partner) mate = who; else foe = who; Settle(); Lobby(); });
                Face(row.transform, c, new Vector2(54, 0), 78);
                Cell(row.transform, c.ShortName, 29, UI.Ink, 106, 200);
                if (partner)
                {
                    var own = Game.Owned(c.id);
                    Cell(row.transform, "Bond " + (own != null ? own.bond : 0) + (style.skill > 0.68f ? ", strong" : style.skill > 0.5f ? ", steady" : ", learning"), 25, UI.Mute, 300, 220);
                }
                else
                {
                    for (int k = 0; k <= level; k++) { var dot = UI.Image(row.transform, LevelColor(level), UI.Circle, "Dot"); dot.raycastTarget = false; UI.Place(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(302 + k * 17, 0), new Vector2(12, 12)); }
                    Cell(row.transform, BallCourt.Levels[level], 25, LevelColor(level), 312 + (level + 1) * 17, 130);
                }
                int won = partner ? r.withWon : r.won, lost = partner ? r.withLost : r.lost;
                if (won + lost > 0)
                {
                    var n = UI.Text(row.transform, won + " – " + lost, 27, won > 0 ? UI.Green : UI.Mute, TextAnchor.MiddleRight, false, FontStyle.Bold); n.raycastTarget = false;
                    UI.Place(n.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(100, 60));
                }
                if (!partner && r.ring)   // you beat him with a shot through the stone ring
                {
                    var ring = UI.Image(row.transform, UI.GoldBright, UI.Ring, "Ring"); ring.raycastTarget = false;
                    UI.Place(ring.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-146, 0), new Vector2(34, 34));
                }
            }
        }

        static Color LevelColor(int k) { return k == 0 ? new Color32(159, 227, 184, 255) : k == 1 ? new Color32(255, 224, 138, 255) : k == 2 ? new Color32(255, 184, 104, 255) : new Color32(255, 143, 122, 255); }

        static void Row(RectTransform r, float left, float top, float right, float height)
        {
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1); r.offsetMin = new Vector2(left, top - height); r.offsetMax = new Vector2(-right, top);
        }

        static void Cell(Transform row, string s, int size, Color c, float x, float w)
        {
            var t = UI.Text(row, s, size, c, TextAnchor.MiddleLeft, false, FontStyle.Bold); t.raycastTarget = false;
            UI.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(w, 60));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = size;
        }

        static Image Plate(Transform p, Vector2 corner, Vector2 at, Vector2 size)
        {
            var i = UI.Image(p, new Color(0.07f, 0.045f, 0.03f, 0.88f), UI.Pill, "Plate"); i.raycastTarget = false;
            UI.Place(i.rectTransform, corner, corner, at, size);
            return i;
        }

        internal static void Face(Transform p, CharacterData c, Vector2 at, float size)
        {
            var ring = UI.Image(p, UI.Sandstone, UI.Circle, "Face"); ring.raycastTarget = false;
            UI.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            var el = ElementInfo.Color(c.element);
            var window = UI.Image(ring.transform, new Color(el.r * 0.36f, el.g * 0.36f, el.b * 0.36f, 1f), UI.Circle, "Window"); window.raycastTarget = false; UI.Fill(window.rectTransform, 3, 3, 3, 3);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = UI.Image(window.transform, Color.white, null, "Art"); art.raycastTarget = false;
            Widgets.FrameFace(art, c, size - 6f);
        }

        /// <summary>His height against the tallest, kept close enough that the small ones can be seen.</summary>
        static float Size(CharacterData c) { float cm = HearthScene.Tall(c); return cm <= 0f ? 0.95f : Mathf.Clamp(cm / 205f, 0.68f, 1.04f); }

        // ---------- the match ----------

        class Player { public CharacterData c; public RectTransform rt, bubble; public Image right, left, mood; public float moodLeft, h, step; public RectTransform under; public bool ran; }
        readonly List<Player> cast = new List<Player>(); Player partner;
        RawImage ballArt; Texture2D rubber, golden; float roll, trail; RectTransform ball, ballGlow, closing, hitRing, shade, mark, goodBar, perfectBar; Image glowImage, closingImage, hitImage, sayPlate; Text sayText, tally;

        void Play(BallMatch.Mode mode)
        {
            if (foe == null) return;
            if (lobby != null) Object.Destroy(lobby.gameObject);
            if (endPanel != null) Object.Destroy(endPanel.gameObject);
            lobby = endPanel = null;
            bool duo = two && mode == BallMatch.Mode.Match;
            var m = match = duo ? new BallMatch(mode, foe, second, mate) : new BallMatch(mode, foe);
            DrawCourt(m); DrawHud(m);
            m.Said = (s, k) => Say(s, k);
            m.Struck = (power, perfect) =>
            {
                AudioManager.I.PlayClip(CourtSounds.Thud, power, Random.Range(0.94f, 1.06f));
                if (perfect) AudioManager.I.PlayClip(CourtSounds.Chime, 0.35f);
                if (power > 0.5f) Haptics.Hit(power > 0.8f);
                crowdWant = Mathf.Min(0.34f, 0.06f + m.Rally * 0.028f); Knock(m, power, perfect);
            };
            m.Felt = Feel;
            m.Point = (yours, ring) =>
            {
                if (ring) { AudioManager.I.PlayClip(CourtSounds.Ring, 0.6f); Haptics.Big(); }
                AudioManager.I.PlayClip(yours ? CourtSounds.Cheer : CourtSounds.Groan, yours ? 0.55f : 0.4f);
                if (life != null) { if (yours) life.Cheer(ring ? 2f : 1f); else life.Groan(); }
                if (ring) Through(m); else if (!yours) for (int i = 0; i < 7; i++) dust.Puff(new Vector2(m.At().x + Random.Range(-30f, 30f), 70f), 46f, Random.Range(-1.5f, 1.5f));
                crowdWant = 0.06f; if (tally != null) tally.text = m.You + " – " + m.Him;
            };
            m.Marked = e => { if (mark == null) return; mark.gameObject.SetActive(true); mark.anchoredPosition = new Vector2(Mathf.Clamp(e / 0.35f, -0.98f, 0.98f) * BarW * 0.5f, 0); };
            m.Ended = (won, title, line) => End(m, won, title, line);
            crowd.clip = CourtSounds.Crowd; crowd.volume = 0f; crowdWant = mode == BallMatch.Mode.Match ? 0.06f : 0f; crowd.Play();
            m.Start();
            Draw();
        }

        static RectTransform At(RectTransform r, float x, float y, float w, float h) { return UI.Place(r, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x, -y), new Vector2(w, h)); }

        Player Stand(CharacterData c, float h)
        {
            var p = new Player { c = c, h = h };
            var under = Dot(new Color(0f, 0f, 0f, 0.5f), UI.Soft); p.under = At(under.rectTransform, 0, 0, h * 0.62f, h * 0.13f);   // his shadow stays on the stones when he jumps
            p.rt = UI.Node("Player_" + c.id, field); UI.Place(p.rt, new Vector2(0, 1), new Vector2(0.5f, 0), Vector2.zero, new Vector2(10, 10));
            p.right = Side(p, true); p.left = Side(p, false);
            // how he takes it: a round picture by his head
            var ring = UI.Image(p.rt, UI.GoldBright, UI.Circle, "Mood"); ring.raycastTarget = false; p.bubble = ring.rectTransform;
            UI.Place(p.bubble, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(h * 0.27f, h * 0.98f), new Vector2(104, 104));
            var window = UI.Image(ring.transform, new Color(0.26f, 0.19f, 0.12f, 1f), UI.Circle, "Window"); window.raycastTarget = false; UI.Fill(window.rectTransform, 4, 4, 4, 4);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            p.mood = UI.Image(window.transform, Color.white, null, "Art"); p.mood.raycastTarget = false; p.mood.preserveAspect = true;
            p.bubble.gameObject.SetActive(false);
            return p;
        }

        Image Side(Player p, bool right)
        {
            var art = SideArt.Get(p.c, false, right) ?? p.c.FullBody(Emotion.Neutral) ?? p.c.GetPortrait(0);
            var i = UI.Image(p.rt, tone, art, right ? "Right" : "Left"); i.raycastTarget = false; i.preserveAspect = true;
            float shape = art != null ? art.rect.width / Mathf.Max(1f, art.rect.height) : 0.6f;
            UI.Place(i.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(p.h * shape, p.h));
            return i;
        }

        RectTransform field;

        void DrawCourt(BallMatch m)
        {
            if (field != null) Object.Destroy(field.gameObject);
            field = UI.Fill(UI.Node("Match", stage)); cast.Clear(); partner = null;
            shade = At(Dot(new Color(0f, 0f, 0f, 0.42f), UI.Circle).rectTransform, 640, 505, 80, 20);
            dust = new Fx(UI.Fill(UI.Node("Dust", field)), tone, 70);
            foreach (var f in m.Foes) cast.Add(Stand(f.c, 290f * Size(f.c)));
            if (m.Mate != null) { partner = Stand(m.Mate, 400f * Size(m.Mate)); partner.left.enabled = false; cast.Add(partner); }
            glowImage = Dot(Color.clear, UI.Soft); ballGlow = At(glowImage.rectTransform, 0, 0, 300, 300);
            ballArt = UI.Node("Ball", field).gameObject.AddComponent<RawImage>(); ballArt.raycastTarget = false; ball = At(ballArt.rectTransform, 0, 0, 92, 92);
            rubber = Resources.Load<Texture2D>("Hearth/Court/ball"); golden = Resources.Load<Texture2D>("Hearth/Court/ball_gold"); ballArt.texture = rubber; roll = trail = 0f;
            hitImage = Dot(Color.clear, UI.Ring); hitRing = At(hitImage.rectTransform, 0, 0, 104, 104);
            closingImage = Dot(Color.white, UI.Ring); closing = At(closingImage.rectTransform, 0, 0, 104, 104);
            air = new Fx(UI.Fill(UI.Node("Air", field)), Color.white, 120);
        }

        Image Dot(Color c, Sprite s) { var i = UI.Image(field, c, s, "Dot"); i.raycastTarget = false; return i; }

        /// <summary>A hit: dust for an ordinary one, sparks for a perfect one, embers off a hard one, chips off the wall.</summary>
        void Knock(BallMatch m, float power, bool perfect)
        {
            if (air == null) return; var p = m.At(); var at = new Vector2(p.x, 720f - p.y); bool near = p.y > 440f; float big = near ? 1f : 0.45f;
            if (perfect) { air.Burst("spark", at, 20, 420f, 0.8f, new Vector2(20, 20), Fx.Gold, Color.white, new Color(1f, 0.66f, 0.25f)); air.Ring(at, 120f, 1f, Fx.Gold, 0.45f); }
            else if (power > 0.9f) { air.Burst("spark", at, 12, 260f, 0.7f, new Vector2(13, 13), new Color(1f, 0.5f, 0.2f), new Color(1f, 0.78f, 0.35f)); }
            else if (power < 0.35f) { air.Burst("drop", at, 9, 210f, 0.7f, new Vector2(7, 9), new Color(0.86f, 0.66f, 0.42f), new Color(0.62f, 0.42f, 0.28f)); }
            for (int i = 0; i < (near ? 5 : 3); i++) air.Add("puff", at + new Vector2(Random.Range(-14f, 14f), Random.Range(-10f, 10f)) * big, new Vector2(Random.Range(-70f, 70f), Random.Range(-10f, 60f)) * big, Random.Range(0.4f, 0.7f), Vector2.one * 46f * big, new Color(1f, 0.9f, 0.74f, 0.5f), 0f, 2f, 40f, 0.9f, 0f, Random.Range(0f, 360f));
        }

        /// <summary>Through the stone ring.</summary>
        void Through(BallMatch m)
        {
            var g = BallMatch.Rings[m.to.x < 640f ? 0 : 1]; var at = new Vector2(g.x, 720f - g.y); air.Ring(at, 90f, 1f, Fx.Gold, 0.7f); air.Ring(at, 130f, 1f, Color.white, 0.5f);
            for (int i = 0; i < 34; i++) { float a = i / 34f * Mathf.PI * 2f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); air.Add("spark", at + d * 30f, d * Random.Range(90f, 260f), Random.Range(0.7f, 1.3f), Vector2.one * Random.Range(12f, 22f), i % 3 == 0 ? Color.white : Fx.Gold, 180f, 1.6f, 0f, -0.4f); }
        }

        const float BarW = 760f;

        void DrawHud(BallMatch m)
        {
            if (hud != null) Object.Destroy(hud.gameObject);
            hud = UI.Fill(UI.Node("MatchHud", root));
            // the whole court is the button: its left half sends the ball left, its right half right
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                var pad = UI.Image(hud, new Color(0f, 0f, 0f, 0.001f), UI.White, side < 0 ? "Left" : "Right"); pad.raycastTarget = true;
                pad.rectTransform.anchorMin = new Vector2(i * 0.5f, 0); pad.rectTransform.anchorMax = new Vector2(0.5f + i * 0.5f, 1); pad.rectTransform.offsetMin = pad.rectTransform.offsetMax = Vector2.zero;
                pad.gameObject.AddComponent<CourtPad>().onTap = () => Tap(side);
                if (m.mode == BallMatch.Mode.Watch) continue;
                var knob = UI.Node("Knob", hud).gameObject.AddComponent<RawImage>(); knob.raycastTarget = false; knob.texture = Resources.Load<Texture2D>(side < 0 ? "Hearth/Court/knob_l" : "Hearth/Court/knob_r");
                knobs[i] = UI.Place(knob.rectTransform, new Vector2(i, 0), new Vector2(0.5f, 0.5f), new Vector2(side < 0 ? 156 : -156, 156), new Vector2(228, 228)); pushed[i] = 0f;
                var word = UI.Text(knob.transform, side < 0 ? "Left" : "Right", 34, UI.DarkText, TextAnchor.MiddleCenter, false, FontStyle.Bold); word.raycastTarget = false; UI.Fill(word.rectTransform, 0, 118, 0, 50);
            }
            var stop = UI.Button(hud, "Stop", () => StopPlaying(), BtnStyle.Dark, 30);
            UI.Place((RectTransform)stop.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(190, 100));
            if (m.mode == BallMatch.Mode.Match)
            {
                var plate = Plate(hud, new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(760, 92)); UI.Trim(plate, UI.Sandstone);
                var you = UI.Text(plate.transform, m.Mate != null ? "You & " + m.Mate.ShortName : "You", 29, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); UI.Fill(you.rectTransform, 40, 0, 460, 2);
                var him = UI.Text(plate.transform, m.Foes.Count > 1 ? m.Foes[0].c.ShortName + " & " + m.Foes[1].c.ShortName : m.Foes[0].c.ShortName, 29, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold); UI.Fill(him.rectTransform, 460, 0, 40, 2);
                foreach (var t in new[] { you, him }) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 29; }
                tally = UI.Text(plate.transform, "0 – 0", 48, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Fill(tally.rectTransform, 280, 0, 280, 2);
            }
            else
            {
                tally = null;
                for (int i = 0; i < 2; i++)
                {
                    var mode = i == 0 ? BallMatch.Mode.Watch : BallMatch.Mode.Try;
                    var b = UI.Button(hud, i == 0 ? "Watch, slowly" : "Try it yourself", () => Play(mode), m.mode == mode ? BtnStyle.Gold : BtnStyle.Dark, 28);
                    UI.Place((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(i == 0 ? -166 : 166, -16), new Vector2(320, 100));
                }
            }
            sayPlate = Plate(hud, new Vector2(0.5f, 1), new Vector2(0, -124), new Vector2(900, 62));
            sayText = UI.Text(sayPlate.transform, "", 29, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(sayText.rectTransform, 30, 2, 30, 4);
            sayText.resizeTextForBestFit = true; sayText.resizeTextMinSize = 20; sayText.resizeTextMaxSize = 29;
            // where your taps land
            var box = Plate(hud, new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(BarW + 60f, 112)); box.sprite = UI.Rounded;
            var track = UI.Image(box.transform, new Color32(109, 26, 30, 255), UI.White, "Track"); track.raycastTarget = false;
            UI.Place(track.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(BarW, 44));
            goodBar = Zone(track.transform, new Color32(47, 143, 91, 255)); perfectBar = Zone(track.transform, UI.GoldBright);
            var shine = UI.Node("Gloss", track.transform).gameObject.AddComponent<RawImage>(); shine.texture = Resources.Load<Texture2D>("Hearth/Court/gloss"); shine.raycastTarget = false; UI.Fill(shine.rectTransform); UI.Outline(track, UI.SandstoneDark, 2);
            mark = Zone(track.transform, Color.white); mark.sizeDelta = new Vector2(12, 44); mark.gameObject.SetActive(false); UI.Outline(mark.GetComponent<Image>(), UI.Obsidian, 2);
            string[] words = { "Too early", "Perfect", "Too late" };
            for (int i = 0; i < 3; i++) { var t = UI.Text(box.transform, words[i], 24, i == 1 ? UI.GoldBright : UI.Ink, i == 0 ? TextAnchor.MiddleLeft : i == 1 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight, false, FontStyle.Bold); UI.Fill(t.rectTransform, 30, 64, 30, 8); }
        }

        static RectTransform Zone(Transform p, Color c)
        {
            var i = UI.Image(p, c, UI.White, "Zone"); i.raycastTarget = false;
            return UI.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 44));
        }

        void Say(string s, BallMatch.Tone k)
        {
            if (sayText == null) return;
            sayText.text = s; sayPlate.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(sayText.preferredWidth + 70f, 260f, Mathf.Min(1180f, W - 560f)), 62);
            sayPlate.color = k == BallMatch.Tone.Gold ? UI.Gold : k == BallMatch.Tone.Good ? UI.Jade : k == BallMatch.Tone.Bad ? (Color)new Color32(143, 31, 36, 255) : new Color(0.07f, 0.045f, 0.03f, 0.9f);
            sayText.color = k == BallMatch.Tone.Gold ? UI.DarkText : UI.Ink;
        }

        static Emotion MoodOf(BallMatch.Mood m) { return m == BallMatch.Mood.Happy ? Emotion.Happy : m == BallMatch.Mood.Sad ? Emotion.Sad : Emotion.Surprised; }

        static void Portrait(Image i, CharacterData c, Emotion e, float size)
        {
            i.sprite = c.Expression(e) ?? c.GetPortrait(0);
            float shape = i.sprite != null ? i.sprite.rect.height / Mathf.Max(1f, i.sprite.rect.width) : 1f;
            UI.Place(i.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(size, size * Mathf.Max(1f, shape)));
        }

        void Feel(CharacterData c, BallMatch.Mood m)
        {
            var p = cast.Find(x => x.c == c); if (p == null) return;
            Portrait(p.mood, c, MoodOf(m), 96f); p.moodLeft = 1.7f; p.bubble.gameObject.SetActive(true);
            p.bubble.GetComponent<Image>().color = m == BallMatch.Mood.Happy ? UI.Green : m == BallMatch.Mood.Sad ? new Color(0.56f, 0.66f, 0.78f, 1f) : UI.GoldBright;
        }

        void Tap(int side)
        {
            if (match == null || match.mode == BallMatch.Mode.Watch || GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen) return;
            pushed[side < 0 ? 0 : 1] = 1f; match.Hit(side);
        }

        /// <summary>Ends a match or a lesson early (nothing is written). False when nobody was playing.</summary>
        public bool StopPlaying()
        {
            if (match == null && endPanel == null) return false;
            match = null; if (crowd != null) crowd.Stop();
            if (hud != null) Object.Destroy(hud.gameObject);
            if (field != null) Object.Destroy(field.gameObject);
            if (endPanel != null) Object.Destroy(endPanel.gameObject);
            hud = field = endPanel = null; cast.Clear(); partner = null; sayText = null; mark = null;
            stage.anchoredPosition = Vector2.zero;
            players = BallCourt.Players(); Settle(); Lobby();
            return true;
        }

        void End(BallMatch m, bool won, string title, string line)
        {
            string bond = BallCourt.Finish(m, won, won && m.ringShot);
            AudioManager.I.Sfx(won ? "victory" : "defeat");
            crowdWant = 0f; match = null; stage.anchoredPosition = Vector2.zero;
            if (hud != null) Object.Destroy(hud.gameObject); hud = null; sayText = null; mark = null;
            foreach (var r in new[] { ball, ballGlow, closing, hitRing, shade }) if (r != null) r.gameObject.SetActive(false);
            endPanel = UI.Fill(UI.Node("End", root));
            var dark = UI.Image(endPanel, new Color(0.05f, 0.035f, 0.025f, 0.55f), UI.White, "Dark"); dark.raycastTarget = true; UI.Fill(dark.rectTransform);
            int ups = bond.Split('\n').Length - 1;
            var box = UI.Panel(endPanel); box.raycastTarget = true;
            UI.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920, 560 + ups * 40));
            var t = UI.Text(box.transform, title, 50, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); Row(t.rectTransform, 40, -34, 40, 74);
            var score = UI.Text(box.transform, m.You + " – " + m.Him, 40, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold); Row(score.rectTransform, 40, -108, 40, 54);
            var ring = UI.Image(box.transform, UI.GoldBright, UI.Circle, "Face"); ring.raycastTarget = false;
            UI.Place(ring.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -184), new Vector2(150, 150));
            var window = UI.Image(ring.transform, new Color(0.26f, 0.19f, 0.12f, 1f), UI.Circle, "Window"); window.raycastTarget = false; UI.Fill(window.rectTransform, 5, 5, 5, 5);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = UI.Image(window.transform, Color.white, null, "Art"); art.raycastTarget = false; art.preserveAspect = true;
            Portrait(art, m.By.c, won ? Emotion.Surprised : Emotion.Happy, 140f);
            var say = UI.Text(box.transform, line == "" ? m.By.c.ShortName : "\u201c" + line + "\u201d", 32, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Italic);
            Row(say.rectTransform, 240, -184, 56, 150); say.resizeTextForBestFit = true; say.resizeTextMinSize = 22; say.resizeTextMaxSize = 32;
            var b = UI.Text(box.transform, bond, 29, UI.Green, TextAnchor.MiddleCenter, false, FontStyle.Bold); Row(b.rectTransform, 40, -350, 40, 56 + ups * 40);
            var again = UI.Button(box.transform, "Play again", () => Play(BallMatch.Mode.Match), BtnStyle.Gold, 32);
            UI.Place((RectTransform)again.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-190, 32), new Vector2(360, 108));
            var done = UI.Button(box.transform, "Done", () => StopPlaying(), BtnStyle.Dark, 32);
            UI.Place((RectTransform)done.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(190, 32), new Vector2(360, 108));
        }

        // ---------- every frame ----------

        static bool Pressed(KeyCode k) { try { return Input.GetKeyDown(k); } catch (InvalidOperationException) { return false; } }

        public override void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (crowd != null && crowd.isPlaying) crowd.volume = Mathf.MoveTowards(crowd.volume, AudioManager.I.SoundOn ? crowdWant * AudioManager.I.SfxVolume : 0f, dt * 0.25f);
            if (life != null) life.Tick(dt, match != null ? Mathf.Clamp01(match.Rally / 8f) : 0f);
            for (int i = 0; i < 2; i++) if (knobs[i] != null) { pushed[i] = Mathf.Max(0f, pushed[i] - dt * 6f); knobs[i].localScale = Vector3.one * (1f - 0.1f * pushed[i]); }
            if (field != null && dust != null) { dust.Tick(dt); air.Tick(dt); }
            if (match == null || GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen) return;
            if (Pressed(KeyCode.LeftArrow)) Tap(-1); else if (Pressed(KeyCode.RightArrow)) Tap(1);
            if (match == null) return;
            match.Tick(match.mode == BallMatch.Mode.Watch ? dt * 0.5f : dt);
            foreach (var p in cast)
            {
                if (p.moodLeft <= 0f) continue;
                p.moodLeft -= dt; if (p.moodLeft <= 0f) { p.bubble.gameObject.SetActive(false); continue; }
                float pop = UI.EaseOutBack(Mathf.Clamp01((1.7f - p.moodLeft) * 5f)) * Mathf.Clamp01(p.moodLeft * 6f); p.bubble.localScale = Vector3.one * pop;
            }
            if (match == null) return;
            Roll(match, match.mode == BallMatch.Mode.Watch ? dt * 0.5f : dt); Draw();
        }

        /// <summary>The ball turns as it flies and leaves light behind it when it is hot or golden; whoever runs kicks up dust.</summary>
        void Roll(BallMatch m, float dt)
        {
            bool gold = m.glow || m.phase == BallMatch.Phase.Ring, flies = m.phase == BallMatch.Phase.In || m.phase == BallMatch.Phase.Out || m.phase == BallMatch.Phase.Ring;
            if (flies) roll += dt * (m.phase == BallMatch.Phase.In ? 24f : -24f) * (m.hard ? 1.7f : 1.1f); trail -= dt;
            if (flies && trail <= 0f && (gold || m.hard && m.phase == BallMatch.Phase.In)) { trail = 0.028f; var p = m.At(); float s = ball.localScale.y; air.Add("spark", new Vector2(p.x, 720f - p.y) + new Vector2(Random.Range(-26f, 26f), Random.Range(-26f, 26f)) * s, new Vector2(Random.Range(-14f, 14f), Random.Range(-26f, 14f)), Random.Range(0.35f, 0.7f), Vector2.one * Random.Range(12f, 24f) * s, gold ? Fx.Gold : new Color(1f, 0.52f, 0.22f), 40f, 0f, 0f, -0.5f); }
            for (int i = 0; i < m.Foes.Count && i < cast.Count; i++)
            {
                var f = m.Foes[i]; var c = cast[i]; float gap = f.to - f.x; bool runs = Mathf.Abs(gap) > 2f; float way = gap < 0f ? 1f : -1f; c.step -= dt; var foot = new Vector2(640f + f.x, 212f);
                if (runs && c.step <= 0f) { c.step = 0.11f; dust.Puff(foot + new Vector2(way * 14f, 0f), 30f, way); }
                if (!runs && c.ran) for (int k = 0; k < 4; k++) dust.Puff(foot + new Vector2(Random.Range(-16f, 16f), 0f), 36f, f.left ? -1.4f : 1.4f);   // he stops short
                c.ran = runs;
            }
        }

        void Draw()
        {
            var m = match; if (m == null || ball == null) return;
            for (int i = 0; i < m.Foes.Count && i < cast.Count; i++)
            {
                var f = m.Foes[i]; var p = cast[i];
                p.rt.anchoredPosition = new Vector2(640f + f.x, -510f + f.step); p.rt.localEulerAngles = new Vector3(0, 0, -f.lean);
                p.under.anchoredPosition = new Vector2(640f + f.x, -508f); p.under.localScale = Vector3.one * (1f - f.step * 0.008f);
                p.left.enabled = f.left; p.right.enabled = !f.left;
                p.bubble.localEulerAngles = new Vector3(0, 0, f.lean);
            }
            if (partner != null)
            {
                float hop = Mathf.Sin(m.mateHop * Mathf.PI);
                partner.rt.anchoredPosition = new Vector2(330f, -640f + hop * 26f); partner.rt.localEulerAngles = new Vector3(0, 0, -hop * 9f);
                partner.under.anchoredPosition = new Vector2(330f, -638f); partner.under.localScale = Vector3.one * (1f - hop * 0.2f);
            }
            stage.anchoredPosition = m.shake > 0.3f && !Settings.ReduceMotion ? new Vector2(Random.Range(-m.shake, m.shake), Random.Range(-m.shake, m.shake) * 0.6f) * stage.localScale.x : Vector2.zero;
            var at = m.At(); float k = Mathf.Clamp01(m.t), near = m.pass ? 0.95f : 1.2f;
            float size = m.phase == BallMatch.Phase.In ? 0.36f + (near - 0.36f) * k * k : m.phase == BallMatch.Phase.Out ? 1.2f - 0.84f * k : m.phase == BallMatch.Phase.Ring ? 1.2f - 0.72f * k : 0.36f;
            var here = new Vector2(at.x, -at.y);
            ball.anchoredPosition = ballGlow.anchoredPosition = closing.anchoredPosition = here;
            ballGlow.localScale = Vector3.one * size; float give = m.burst * m.burst * 0.16f; ball.localScale = new Vector3(size * (1f + give), size * (1f - give), 1f);   // it gives when it is struck
            bool gold = m.glow || m.phase == BallMatch.Phase.Ring;
            glowImage.color = gold ? new Color(1f, 0.8f, 0.3f, 0.95f) : m.hard && m.phase == BallMatch.Phase.In ? new Color(1f, 0.38f, 0.16f, 0.9f) : Color.clear;
            ballArt.texture = gold ? golden : rubber; int pic = Mathf.FloorToInt(Mathf.Repeat(roll, 24f)) % 24; ballArt.uvRect = new Rect(pic % 6 / 6f, 1f - (pic / 6 + 1) / 4f, 1f / 6f, 0.25f);
            float deep = m.phase == BallMatch.Phase.In ? k : m.phase == BallMatch.Phase.Out ? 1f - k : 0f;
            shade.gameObject.SetActive(m.phase != BallMatch.Phase.Ring); shade.anchoredPosition = new Vector2(at.x, -(505f + 135f * deep)); shade.localScale = Vector3.one * size;
            hitImage.color = new Color(1f, 0.91f, 0.66f, m.burst * 0.8f); hitRing.anchoredPosition = new Vector2(m.spot.x, -m.spot.y); hitRing.localScale = Vector3.one * (2.5f - 1.5f * m.burst);
            bool on = m.phase == BallMatch.Phase.In && !m.tapped; float start = m.bank != 0 ? BallMatch.Bounce : 0.3f, r = Mathf.Clamp01((m.t - start) / (1f - start));
            closing.gameObject.SetActive(on);
            closingImage.color = m.glow ? UI.GoldBright : m.hard ? (Color)new Color32(255, 138, 76, 255) : Color.white;
            closing.localScale = Vector3.one * (4.5f - 3.5f * r) * Mathf.Max(0.4f, size);
            float good = m.Good / 0.35f * BarW;
            if (goodBar != null) { goodBar.sizeDelta = new Vector2(good, 44); perfectBar.sizeDelta = new Vector2(good * BallMatch.PerfectShare, 44); }
        }
    }
}
