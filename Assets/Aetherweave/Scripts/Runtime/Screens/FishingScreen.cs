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
    /// <summary>The water: a press, a drag and letting go, at once and anywhere on it.</summary>
    public class WaterPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<Vector2> down, drag, up; int finger = int.MinValue;
        Vector2 At(PointerEventData e)
        {
            Vector2 p; var rt = (RectTransform)transform; RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out p);
            return new Vector2(p.x - rt.rect.xMin, rt.rect.yMax - p.y);   // from the top left
        }
        public void OnPointerDown(PointerEventData e) { if (finger != int.MinValue) return; finger = e.pointerId; if (down != null) down(At(e)); }
        public void OnDrag(PointerEventData e) { if (e.pointerId == finger && drag != null) drag(At(e)); }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId != finger) return; finger = int.MinValue; if (up != null) up(At(e)); }
        void OnDisable() { finger = int.MinValue; }
    }

    /// <summary>
    /// Fishing (Kyle, 1 Jan 2027; tried in the mockup first): the canals, the lake or the seaside in the light of the hour, the shadows under the
    /// water, a friend beside you on the pier, and the fish book. The rules are FishingTrip's (Core/Fishing). The fish (Resources/Hearth/Fish) and
    /// the seaside are stand-ins until Muse's arrive: the same names replace them, heads to the right.
    /// </summary>
    public class FishingScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        static string Place(Fishing.Spot s) { return s == Fishing.Spot.Canals ? "The Canals" : s == Fishing.Spot.Lake ? "The Reed Shallows" : "The Seaside"; }
        public override AudioClip MusicClip { get { return HearthSounds.Music(Place(spot)); } }
        public override AudioClip PlaceSound { get { return HearthSounds.Place(Place(spot)); } }

        readonly string from;
        Fishing.Spot spot; HearthPlaces.Time time; CharacterData pal; FishingTrip trip;
        float W, H, scale, hidden;   // the painting's scale, and how much of it is above the screen
        Color light = Color.white, tone = Color.white;
        RectTransform water, tackle, hud, sheet, friend;
        bool aiming; Vector2 aim;
        // what moves on the water and over it (Kyle, 2 Jan 2027)
        Fx surf, air, show; RawImage bob, leaper, cardFish, cardLight, cardWater; float nextGlint, nextWake, cheer, leap = 9f, leapWay = 1f, cardAge, flyUp = -1f; bool fought, leapt; Vector2 leapFrom; FishingTrip.Shadow prize; Action open;
        /// <summary>How far down its picture a fish's mouth is, where that isn't the middle.</summary>
        [NoAutoStaticsCleanup] static readonly Dictionary<string, float> mouths = new Dictionary<string, float> { { "sword", 0.59f }, { "juil", 0.44f }, { "knife", 0.33f }, { "eel", 0.56f }, { "flying", 0.75f }, { "rooster", 0.72f }, { "snook", 0.58f }, { "moray", 0.61f }, { "sail", 0.55f }, { "lookdown", 0.54f }, { "parrot", 0.55f } };
        static float Mouth(Fishing.Kind k) { float m; return mouths.TryGetValue(k.id, out m) ? m : 0.5f; }

        public FishingScreen(string place = null) { from = place; spot = Fishing.Last; }

        public override void OnClose() { trip = null; if (prize != null) Fishing.Keep(prize.kind); prize = null; open = null; }   // a catch you didn't wait for is kept

        public override void Build()
        {
            W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f;
            sheet = null; aiming = false; prize = null; open = null; flyUp = -1f; leap = 9f; cheer = 0f; fought = leapt = false; show = null; cardFish = null; time = HearthCity.Time; pal = Fishing.Pal(); shadows.Clear(); rings.Clear(); glints.Clear();
            scale = Mathf.Max(W / 1920f, H / 1080f); float over = 1080f * scale - H; hidden = over * 0.72f;   // a wide phone sees more of the water than of the sky
            Painting();
            water = UI.Fill(UI.Node("Water", root)); water.gameObject.AddComponent<RectMask2D>();
            for (int i = 0; i < 22; i++) { var g = UI.Image(water, Color.clear, UI.Soft, "Glint"); g.raycastTarget = false; glints.Add(g); }
            surf = new Fx(UI.Fill(UI.Node("Surf", water)), tone, 90); aimRing = Dot(water, UI.Ring, new Color(1f, 0.89f, 0.63f, 1f)); aimRing.gameObject.SetActive(false);
            Friend(); Pier();
            tackle = UI.Fill(UI.Node("Tackle", root)); Tackle(); air = new Fx(UI.Fill(UI.Node("Air", root)), tone, 130);
            var pad = UI.Image(root, new Color(0, 0, 0, 0.001f), UI.White, "Pad"); pad.raycastTarget = true; UI.Fill(pad.rectTransform);
            var p = pad.gameObject.AddComponent<WaterPad>(); p.down = Down; p.drag = Drag; p.up = Up;
            hud = UI.Fill(UI.Node("Hud", root)); Hud();
            Begin();
        }

        void Begin()
        {
            float half = W * 0.5f / (1920f * scale);
            trip = new FishingTrip(spot, time, pal != null ? Game.Card(pal.id) : "", Random.Range(1, 1000000), 0.5f - half + 0.01f, 0.5f + half - 0.01f, (H * 0.755f + hidden) / (1080f * scale));
            var t = trip;
            t.Said = Say; t.Landed = Landed;
            t.Splash = (x, y, n) => { for (int i = 0; i < n; i++) Ripple(x, y, -0.18f * i); if (trip == t) Spray(At(x, y), n, Near(y)); };
            t.Sound = s => { AudioManager.I.PlayClip(FishingSounds.Get(s), s == "bite" ? 0.9f : 0.55f, Random.Range(0.96f, 1.04f)); if (s == "bite") Haptics.Hit(true); else if (s == "nibble") Haptics.Tick(); };
            t.Start();
            if (pal != null) Say("Drag on the water, then let go to cast", pal.ShortName + ": " + Fishing.Helps(Game.Card(pal.id)));
        }

        // ---------- the place ----------

        /// <summary>A spot of the painting (0 to 1 from its top left) on the screen, from the screen's top left.</summary>
        Vector2 At(float x, float y) { return new Vector2((x * 1920f - 960f) * scale + W * 0.5f, y * 1080f * scale - hidden); }
        Vector2 Water(Vector2 screen) { return new Vector2(((screen.x - W * 0.5f) / scale + 960f) / 1920f, (screen.y + hidden) / (1080f * scale)); }
        static void Put(RectTransform r, Vector2 at, float w, float h) { UI.Place(r, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(at.x, -at.y), new Vector2(w, h)); }
        static float Near(float y) { return Mathf.Lerp(0.55f, 1.15f, Mathf.Clamp01((y - 0.6f) / 0.24f)); }

        static Image Dot(Transform p, Sprite s, Color c) { var i = UI.Image(p, c, s, "Dot"); i.raycastTarget = false; return i; }

        void Painting()
        {
            Rect uv; var art = HearthScene.Backdrop(Place(spot), "", time, out light, out uv);
            tone = Color.Lerp(Color.white, light, 0.45f);
            if (art != null)
            {
                var raw = UI.Node("Painting", root).gameObject.AddComponent<RawImage>(); raw.texture = art; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false;
                Put(raw.rectTransform, At(0.5f, 0.5f), 1920f * scale, 1080f * scale);
            }
            if (time != HearthPlaces.Time.Dawn) return;
            var mist = Dot(root, UI.Soft, new Color(1f, 0.94f, 0.88f, 0.5f)); Put(mist.rectTransform, At(0.5f, 0.52f), W * 1.7f, 330f * scale);
        }

        void Friend()
        {
            friend = null; if (pal == null) return;
            var own = Game.Owned(pal.id); int costume = own != null ? own.costume : 0; var portrait = pal.GetPortrait(costume);
            var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
            float size = H * 0.5f; friend = UI.Node("Friend", root);
            var art = cut != null ? HomeScreen.CutoutArt(friend, cut, pal.GetTint(costume) * tone) : UI.FadedArt(friend, portrait, pal.GetTint(costume) * tone);
            UI.Fill(art.rectTransform);
            UI.Place(friend, new Vector2(1, 0), new Vector2(1, 0), new Vector2(20, PierH - size * 0.1f), new Vector2(size, size));
        }

        const float PierH = 138f;
        void Pier()
        {
            var pier = UI.Node("Pier", root); pier.anchorMin = Vector2.zero; pier.anchorMax = new Vector2(1, 0); pier.pivot = new Vector2(0.5f, 0); pier.offsetMin = Vector2.zero; pier.offsetMax = new Vector2(0, PierH);
            var wood = UI.Node("Wood", pier).gameObject.AddComponent<RawImage>(); wood.texture = Resources.Load<Texture2D>("Hearth/Fish/pier"); wood.color = tone; wood.raycastTarget = false; UI.Fill(wood.rectTransform);
        }

        // ---------- pole, line and float ----------

        readonly List<Image> pole = new List<Image>(), line = new List<Image>(); readonly List<Image> bands = new List<Image>(); Image floatTop, floatRim, gaugeBack, gauge; RawImage caught; Text bangText;
        const int Poles = 18, Handle = 4;
        Image aimRing; readonly List<Image> glints = new List<Image>();

        void Tackle()
        {
            pole.Clear(); line.Clear(); bands.Clear();
            for (int i = 0; i < 16; i++) { var l = Dot(tackle, UI.White, new Color(1f, 0.98f, 0.91f, 0.85f)); line.Add(l); }
            for (int i = 0; i < Poles; i++)   // a cane, round in the light, with a cord-wrapped handle
            {
                var s = Dot(tackle, UI.White, Color.white); var g = s.gameObject.AddComponent<UIGradient>(); bool grip = i < Handle;
                g.top = (Color)(grip ? new Color32(150, 58, 40, 255) : new Color32(236, 196, 122, 255)) * tone; g.bottom = (Color)(grip ? new Color32(62, 18, 14, 255) : new Color32(112, 70, 30, 255)) * tone; pole.Add(s);
            }
            for (int i = 0; i < 13; i++) bands.Add(Dot(tackle, UI.White, (Color)(i < 9 ? new Color32(222, 176, 96, 255) : new Color32(92, 54, 24, 255)) * tone));   // the cord's turns, then the cane's joints
            floatRim = Dot(tackle, UI.Circle, new Color(1f, 0.96f, 0.87f, 1f)); floatTop = Dot(floatRim.transform, UI.Circle, new Color32(217, 65, 44, 255));
            UI.Place(floatTop.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(19, 17));
            bob = UI.Node("Float", tackle).gameObject.AddComponent<RawImage>(); bob.texture = Resources.Load<Texture2D>("Hearth/Fish/float"); bob.raycastTarget = false; leaper = UI.Node("Leap", tackle).gameObject.AddComponent<RawImage>(); leaper.raycastTarget = false; leaper.gameObject.SetActive(false);
            caught = UI.Node("Catch", tackle).gameObject.AddComponent<RawImage>(); caught.raycastTarget = false; caught.gameObject.SetActive(false);
            gaugeBack = Dot(tackle, UI.Ring, new Color(0f, 0f, 0f, 0.55f)); gauge = Dot(tackle, UI.Ring, UI.JadeBright); gauge.type = Image.Type.Filled; gauge.fillMethod = Image.FillMethod.Radial360; gauge.fillOrigin = 2; gaugeBack.gameObject.SetActive(false); gauge.gameObject.SetActive(false);
            bangText = UI.Text(tackle, "!", 96, UI.GoldBright, TextAnchor.MiddleCenter, true, FontStyle.Bold); bangText.raycastTarget = false; bangText.verticalOverflow = VerticalWrapMode.Overflow;
        }

        /// <summary>A bent line in straight pieces.</summary>
        static void Bend(List<Image> parts, Vector2 a, Vector2 c, Vector2 b, float thickA, float thickB)
        {
            var was = a;
            for (int i = 0; i < parts.Count; i++)
            {
                float t = (i + 1f) / parts.Count, u = 1f - t; var at = u * u * a + 2f * u * t * c + t * t * b; var d = at - was;
                Put(parts[i].rectTransform, (at + was) * 0.5f, d.magnitude + 1.5f, Mathf.Lerp(thickA, thickB, t));
                parts[i].rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg); was = at;
            }
        }

        // ---------- shadows and rings ----------

        /// <summary>nose: where it is held, 0 its middle, 1 its mouth (-1 its mouth, just turned round).</summary>
        class Shape { public RectTransform rt; public RawImage[] art; public Image halo, shine, mark; public float nose; public int way; }
        readonly Dictionary<FishingTrip.Shadow, Shape> shadows = new Dictionary<FishingTrip.Shadow, Shape>(); readonly List<FishingTrip.Shadow> left = new List<FishingTrip.Shadow>();
        class Ring { public RawImage i; public float x, y, t = 9f; }
        readonly List<Ring> rings = new List<Ring>();

        /// <summary>A shadow is its fish drawn this often, each a little aside and faint, so its edge is soft as under water.</summary>
        const int Copies = 9;
        static Texture2D Art(Fishing.Kind k) { return Resources.Load<Texture2D>("Hearth/Fish/" + k.id); }
        static float Shape01(Texture2D t) { return t != null && t.width > 0 ? t.height / (float)t.width : 0.4f; }
        float Length(float cm) { return 2400f * scale / 1.25f * 1.3f * (0.02f + 0.01f * Mathf.Sqrt(cm)); }

        void Ripple(float x, float y, float t)
        {
            var r = rings.Find(q => q.t >= 1.1f);
            if (r == null) { if (rings.Count > 24) return; var pic = UI.Node("Ring", water).gameObject.AddComponent<RawImage>(); pic.texture = Resources.Load<Texture2D>("Hearth/Fx/ripple"); pic.raycastTarget = false; r = new Ring { i = pic }; rings.Add(r); }
            r.x = x; r.y = y; r.t = t;
        }

        Vector2 Low(Vector2 at) { return new Vector2(at.x, H - at.y); }   // the effects count from the bottom left

        /// <summary>Water thrown up: a few drops for a nibble, a crown of them for something heavy.</summary>
        void Spray(Vector2 at, int n, float near, float more = 1f)
        {
            if (air == null) return; var p = Low(at); var white = new Color(0.94f, 1f, 1f, 0.95f); var pale = new Color(0.7f, 0.9f, 0.94f, 0.9f); int drops = Mathf.RoundToInt((n == 1 ? 3 : n == 2 ? 11 : n == 3 ? 16 : 28) * more); float k = near * scale;
            air.Burst("drop", p, drops, (n == 1 ? 190f : n == 2 ? 330f : n == 3 ? 400f : 560f) * k * more, n == 1 ? 0.45f : 0.75f, new Vector2(n == 1 ? 10f : 15f, n == 1 ? 13f : 21f) * k, white, pale);
            if (n > 1) for (int i = 0; i < n; i++) surf.Add("puff", p + new Vector2(Random.Range(-34f, 34f) * k, 4f), new Vector2(Random.Range(-30f, 30f), Random.Range(4f, 26f)), Random.Range(0.4f, 0.8f), new Vector2(86f, 46f) * k, new Color(0.95f, 1f, 1f, 0.6f), 0f, 1f, 0f, 0.9f);
        }

        Shape Of(FishingTrip.Shadow f)
        {
            Shape s; if (shadows.TryGetValue(f, out s)) return s;
            s = new Shape { rt = UI.Node("Shadow_" + f.kind.id, water) };
            if (time == HearthPlaces.Time.Night) s.halo = Dot(s.rt, UI.Soft, Color.clear);   // the moon on the water behind it
            if (f.kind.glows && time == HearthPlaces.Time.Night) { s.shine = Dot(s.rt, UI.Soft, Color.clear); }
            s.art = new RawImage[Copies]; for (int i = 0; i < Copies; i++) { s.art[i] = UI.Node("Art", s.rt).gameObject.AddComponent<RawImage>(); s.art[i].texture = Art(f.kind); s.art[i].raycastTarget = false; }
            if (f.kind.rarity >= 2 && pal != null && Game.Card(pal.id) == "pizo") s.mark = Dot(s.rt, UI.Ring, UI.GoldBright);
            shadows[f] = s; return s;
        }

        // ---------- the words and buttons ----------

        Image say; Text sayText, subText, title; RectTransform bars, fishBar; Button ask;
        const float SayW = 900f, SayH = 150f, SayY = 12f, BarW = 690f;   // the carved frame takes about 20 on every side

        void Hud()
        {
            UI.Clear(hud);
            var back = UI.Button(hud, GameLab.On ? "‹ Lab" : "‹ City", () => GameRoot.I.Navigate(ScreenId.HearthMap), BtnStyle.Dark, 30);
            UI.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100));
            var plate = UI.Image(hud, new Color(0.07f, 0.045f, 0.03f, 0.88f), UI.Pill, "Plate"); plate.raycastTarget = false;
            UI.Place(plate.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(262, -16), new Vector2(430, 100));
            var t = UI.Text(plate.transform, Fishing.Name(spot), 36, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Fill(t.rectTransform, 20, 6, 20, 42);
            title = UI.Text(plate.transform, "", 24, UI.Mute, TextAnchor.MiddleCenter); UI.Fill(title.rectTransform, 16, 56, 16, 8);
            bool xook = Game.OwnedCharacters().Exists(c => Game.Card(c.id) == "finn");
            ask = UI.Button(hud, xook ? "Ask Xook" : "Other places", Spots, BtnStyle.Dark, 28); UI.Place((RectTransform)ask.transform, Vector2.one, Vector2.one, new Vector2(-36, -16), new Vector2(230, 100));
            var book = UI.Button(hud, "Fish book", Book, BtnStyle.Dark, 28); UI.Place((RectTransform)book.transform, Vector2.one, Vector2.one, new Vector2(-282, -16), new Vector2(230, 100));
            if (Fishing.Pals().Count > 0)
            {
                var with = UI.Button(hud, pal != null ? "" : "+", Friends, BtnStyle.Dark, 46);   // who sits with you: his face, or a place for somebody
                UI.Place((RectTransform)with.transform, Vector2.one, Vector2.one, new Vector2(-528, -16), new Vector2(112, 100));
                if (pal != null) BallCourtScreen.Face(with.transform, pal, new Vector2(56, 0), 74);
            }
            if (TestMode.On)
            {
                var test = UI.Button(hud, "Test: " + time, NextTime, BtnStyle.Dark, 24); UI.Place((RectTransform)test.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -128), new Vector2(210, 100));
                if (Fishing.At(spot).Exists(k => k.rarity == 4)) { var big = UI.Button(hud, "Test: legend", Legend, BtnStyle.Dark, 24); UI.Place((RectTransform)big.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(262, -128), new Vector2(230, 100)); }
                bool two = Fishing.At(spot).Exists(k => k.rarity == 4); var hit = UI.Button(hud, "Test: catch", Hook, BtnStyle.Dark, 24); UI.Place((RectTransform)hit.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(two ? 508 : 262, -128), new Vector2(230, 100));
            }
            say = UI.Image(hud, new Color(0.07f, 0.045f, 0.03f, 0.9f), UI.Rounded, "Say"); say.raycastTarget = false; UI.Trim(say, UI.SandstoneDark);
            UI.Place(say.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, SayY), new Vector2(SayW, SayH));
            sayText = UI.Text(say.transform, "", 33, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(sayText.rectTransform, 40, 26, 40, 80);
            subText = UI.Text(say.transform, "", 26, UI.Mute, TextAnchor.MiddleCenter); UI.Fill(subText.rectTransform, 40, 72, 40, 32);
            subText.resizeTextForBestFit = true; subText.resizeTextMinSize = 18; subText.resizeTextMaxSize = 26;
            bars = UI.Fill(UI.Node("Bars", say.transform), 40, 74, 40, 32);
            fishBar = Bar("Fish", 20f, UI.Gold); bars.gameObject.SetActive(false);
            Count();
        }

        RectTransform Bar(string name, float x, Color c)
        {
            var t = UI.Text(bars, name, 26, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); UI.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(84, 42));
            var track = UI.Image(bars, new Color(0, 0, 0, 0.7f), UI.White, "Track"); track.raycastTarget = false; UI.Place(track.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 88f, 0), new Vector2(BarW, 30));
            var fill = UI.Image(track.transform, c, UI.White, "Fill"); fill.raycastTarget = false;
            return UI.Place(fill.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 30));
        }

        void Count() { if (title != null) title.text = Fishing.Caught(spot) + " of " + Fishing.At(spot).Count + " caught"; }

        void Say(string s, string sub) { if (sayText == null) return; if (sayText.text != s) sayText.text = s; if (subText.text != sub) subText.text = sub; }

        void NextTime()
        {
            HearthCity.TestHour = time == HearthPlaces.Time.Dawn ? 12 : time == HearthPlaces.Time.Day ? 18 : time == HearthPlaces.Time.Dusk ? 22 : 6; if (GameLab.On) GameLab.Hour = HearthCity.TestHour;
            GameRoot.I.Navigate(ScreenId.Fishing, from);
        }

        /// <summary>Test mode: the first tap puts a fish on the hook, the second lands it, to see the fight and the catch without waiting for a bite.</summary>
        void Hook()
        {
            if (trip == null || sheet != null) return; if (trip.state == FishingTrip.State.Reel) { trip.away = -1f; return; }
            if (trip.state != FishingTrip.State.Idle || trip.fish.Count == 0) return;
            var f = trip.fish[Random.Range(0, trip.fish.Count)]; f.gone = false; f.busy = true; trip.Cast(0.5f, (trip.far + trip.near) * 0.5f); trip.on = f; trip.state = FishingTrip.State.Bite; trip.Press(); trip.Release();
        }

        void Legend()
        {
            if (trip == null || trip.state != FishingTrip.State.Idle) return;
            var f = trip.Add(Fishing.At(spot).Find(k => k.rarity == 4), false); f.x = 0.5f; f.y = (trip.far + trip.near) * 0.5f; f.speed = 0.03f;
            Say("Something huge is down there...", "Cast near the biggest shadow.");
        }

        // ---------- your hand ----------

        bool Busy { get { return trip == null || sheet != null || GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen; } }

        void Down(Vector2 p) { if (Busy) return; if (trip.state == FishingTrip.State.Idle) { aiming = true; Drag(p); } else trip.Press(); }
        void Drag(Vector2 p) { if (!aiming) return; var w = Water(p - new Vector2(0, 62)); aim = new Vector2(trip.InX(w.x), trip.InY(w.y)); }   // a little above the finger, to be seen
        void Up(Vector2 p) { if (trip != null) trip.Release(); if (aiming && !Busy) trip.Cast(aim.x, aim.y); aiming = false; }

        // ---------- sheets ----------

        /// <summary>Closes the book, the places or the friends; a fish that was waiting for an answer is kept. False when nothing was open.</summary>
        public bool CloseSheet()
        {
            if (sheet == null) return false;
            if (onShut != null) { var f = onShut; onShut = null; f(); return true; }
            Shut(); return true;
        }
        Action onShut;
        void Shut() { if (sheet != null) Object.Destroy(sheet.gameObject); sheet = null; onShut = null; }

        /// <summary>A panel over the water; returns its middle.</summary>
        RectTransform Sheet(string head, float w, float h)
        {
            Shut(); if (trip != null) trip.Release(); aiming = false;
            sheet = UI.Fill(UI.Node("Sheet", root));
            var dark = UI.Image(sheet, new Color(0.04f, 0.027f, 0.02f, 0.66f), UI.White, "Dark"); dark.raycastTarget = true; UI.Fill(dark.rectTransform);
            var box = UI.Panel(sheet); box.raycastTarget = true; UI.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Mathf.Min(w, W - 60f), Mathf.Min(h, H - 30f)));
            if (head == "") return box.rectTransform;
            var t = UI.Text(box.transform, head, 42, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); Row(t.rectTransform, 44, -22, 260, 84);
            var close = UI.Button(box.transform, "Close", () => CloseSheet(), BtnStyle.Dark, 28); UI.Place((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-28, -18), new Vector2(200, 100));
            return box.rectTransform;
        }

        static void Row(RectTransform r, float left, float top, float right, float height) { r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1); r.offsetMin = new Vector2(left, top - height); r.offsetMax = new Vector2(-right, top); }

        static RawImage Picture(Transform p, Fishing.Kind k, Vector2 at, float w, float h, bool known)
        {
            var tex = Art(k); var i = UI.Node("Fish", p).gameObject.AddComponent<RawImage>(); i.texture = tex; i.raycastTarget = false; i.color = known ? Color.white : new Color(0.02f, 0.015f, 0.01f, 1f);
            float s = Shape01(tex), fw = Mathf.Min(w, h / Mathf.Max(0.01f, s)); UI.Place(i.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(at.x, -at.y), new Vector2(fw, fw * s)); return i;
        }

        void Landed(FishingTrip.Shadow f)
        {
            var c = Fishing.Land(f.kind, f.cm, pal); Haptics.Hit(f.kind.rarity >= 2); Count(); cheer = 1f; if (Settings.ReduceMotion) { Card(f, c); return; }
            // it comes out of the water towards you, and only then is the card shown
            prize = f; flyUp = 0f; open = () => Card(f, c); leapFrom = At(trip.hookX, trip.hookY); Spray(leapFrom, 4, 1.15f, 1.3f); for (int i = 0; i < 4; i++) Ripple(trip.hookX, trip.hookY, -0.14f * i); Say("You caught it!", "");
        }

        /// <summary>The catch, held up in the light.</summary>
        void Card(FishingTrip.Shadow f, Fishing.Catch c)
        {
            prize = null; open = null; cardAge = 0f;
            string tag = c.isNew ? "New in your book" : c.biggest ? "Your biggest yet" : "";
            var box = Sheet("", 800, 690);
            // water behind it, with the light moving in it
            var pool = UI.Image(box, Color.white, UI.White, "Pool"); pool.raycastTarget = false; UI.Place(pool.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(736, 290)); var g = pool.gameObject.AddComponent<UIGradient>(); bool dark = time == HearthPlaces.Time.Night; g.top = dark ? new Color(0.12f, 0.24f, 0.4f) : new Color(0.24f, 0.56f, 0.6f); g.bottom = dark ? new Color(0.03f, 0.07f, 0.16f) : new Color(0.05f, 0.22f, 0.28f); pool.gameObject.AddComponent<RectMask2D>();
            string[] shine = { "#dff4ee", "#8fe0c0", "#8fc8ff", "#d8a8ff", "#ffd36a" }; Color light2; ColorUtility.TryParseHtmlString(shine[Mathf.Clamp(f.kind.rarity, 0, 4)], out light2);
            cardWater = UI.Node("Net", pool.transform).gameObject.AddComponent<RawImage>(); var net = Resources.Load<Texture2D>("Hearth/Garden/caustic"); if (net != null) net.wrapMode = TextureWrapMode.Repeat; cardWater.texture = net; cardWater.raycastTarget = false; cardWater.color = new Color(0.8f, 1f, 1f, 0.22f); UI.Fill(cardWater.rectTransform);
            cardLight = UI.Node("Rays", pool.transform).gameObject.AddComponent<RawImage>(); cardLight.texture = Resources.Load<Texture2D>("Hearth/Fish/rays"); cardLight.raycastTarget = false; light2.a = f.kind.glows || f.kind.rarity >= 2 ? 0.75f : 0.34f; cardLight.color = light2; UI.Place(cardLight.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 900));
            cardFish = Picture(pool.transform, f.kind, new Vector2(0, 145), 620, 250, true); show = new Fx(UI.Fill(UI.Node("Show", box)), Color.white, 110);
            var spot2 = new Vector2(box.sizeDelta.x * 0.5f, box.sizeDelta.y - 175f); show.Burst("drop", spot2, 18, 520f, 0.9f, new Vector2(16, 22), new Color(0.85f, 0.98f, 1f), Color.white); light2.a = 1f; if (c.isNew || c.biggest || f.kind.rarity >= 2) { show.Ring(spot2, 360f, 0.6f, light2, 0.8f); show.Burst("spark", spot2, 20 + f.kind.rarity * 8, 620f, 1.2f, new Vector2(24, 24), light2, Color.white); } if (f.kind.rarity >= 3) show.Burst("petal", spot2, 26, 760f, 2.4f, new Vector2(32, 20), new Color(1f, 0.62f, 0.2f), new Color(1f, 0.84f, 0.35f), light2);
            if (tag != "")
            {
                var p = UI.Image(box, UI.Red, UI.Pill, "Tag"); p.raycastTarget = false; UI.Place(p.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -326), new Vector2(300, 46));
                var tt = UI.Text(p.transform, tag, 26, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(tt.rectTransform, 8, 0, 8, 2);
            }
            var n = UI.Text(box, f.kind.name, 48, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); Row(n.rectTransform, 30, -378, 30, 66);
            var i2 = UI.Text(box, c.cm + " cm  ·  " + Fishing.Rarities[f.kind.rarity], 30, UI.Ink, TextAnchor.MiddleCenter); Row(i2.rectTransform, 30, -446, 30, 42);
            if (c.bond != "") { var b = UI.Text(box, c.bond, 27, UI.Green, TextAnchor.MiddleCenter, false, FontStyle.Bold); Row(b.rectTransform, 30, -490, 30, 40); }
            Action<bool> done = keep =>
            {
                if (keep) Fishing.Keep(f.kind);
                Shut(); if (trip == null) return;
                if (c.opened.HasValue) { trip.Again("There\u2019s a new place to fish!", "Press " + askLabel + " to go to " + Fishing.Name(c.opened.Value).ToLowerInvariant() + "."); calling = true; }
                else trip.Again(keep ? "Into the basket." : "It slips back into the water.", "Cast again whenever you like.");
            };
            onShut = () => done(true);
            var k1 = UI.Button(box, "Keep it", () => done(true), BtnStyle.Gold, 32); UI.Place((RectTransform)k1.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-182, 30), new Vector2(344, 108));
            var k2 = UI.Button(box, "Let it go", () => done(false), BtnStyle.Dark, 32); UI.Place((RectTransform)k2.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(182, 30), new Vector2(344, 108));
        }
        bool calling;
        string askLabel { get { return Game.OwnedCharacters().Exists(c => Game.Card(c.id) == "finn") ? "Ask Xook" : "Other places"; } }

        /// <summary>Where to fish: the places that are open, and how far off the others are.</summary>
        void Spots()
        {
            if (Landing) return; calling = false; bool xook = askLabel == "Ask Xook";
            var box = Sheet(askLabel, 980, TestMode.On ? 810 : 690);
            var sub = UI.Text(box, "Where shall we fish?", 28, UI.Mute, TextAnchor.MiddleLeft); Row(sub.rectTransform, 46, -106, 46, 42);
            for (int i = 0; i < 3; i++)
            {
                var s = (Fishing.Spot)i; bool open = Fishing.Open(s), here = s == spot;
                var row = UI.Image(box, here ? new Color(0.3f, 0.21f, 0.11f, 1f) : new Color(0.12f, 0.085f, 0.06f, 1f), UI.Rounded, "Spot"); UI.Trim(row, here ? UI.GoldBright : UI.SandstoneDark); Row(row.rectTransform, 36, -160 - i * 166, 36, 152);
                var n = UI.Text(row.transform, Fishing.Name(s), 36, open ? UI.Gold : UI.Mute, TextAnchor.MiddleLeft, true, FontStyle.Bold); n.raycastTarget = false; Row(n.rectTransform, 32, -12, 32, 50);
                int need = Fishing.Needs(s), has = Fishing.Has(s);
                var d = UI.Text(row.transform, open ? Fishing.About(s) : (xook ? "Xook will take you once you have caught " : "Opens once you have caught ") + need + (s == Fishing.Spot.Lake ? " of the 8 canal fish." : " of the 16 freshwater fish."), 27, UI.Ink, TextAnchor.MiddleLeft); d.raycastTarget = false; Row(d.rectTransform, 32, -62, 32, 38);
                if (open) { var g = UI.Text(row.transform, Fishing.Caught(s) + " of " + Fishing.At(s).Count + " caught", 26, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold); g.raycastTarget = false; Row(g.rectTransform, 32, -102, 32, 36); UI.Click(row, () => Go(s)); continue; }
                var track = UI.Image(row.transform, new Color(0, 0, 0, 0.7f), UI.White, "Track"); track.raycastTarget = false; UI.Place(track.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -112), new Vector2(640, 18));
                var fill = UI.Image(track.transform, UI.Gold, UI.White, "Fill"); fill.raycastTarget = false; UI.Place(fill.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(640f * Mathf.Clamp01(has / (float)Mathf.Max(1, need)), 18));
                var of = UI.Text(row.transform, has + " of " + need, 26, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold); of.raycastTarget = false; UI.Place(of.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(696, -102), new Vector2(180, 38));
            }
            if (!TestMode.On) return;
            var all = UI.Button(box, Fishing.TestOpen ? "Test: lock them again" : "Test: open every place", () => { Fishing.TestOpen = !Fishing.TestOpen; if (Fishing.Open(spot)) Spots(); else Go(Fishing.Spot.Canals); }, BtnStyle.Dark, 26);
            UI.Place((RectTransform)all.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(420, 100));
        }

        void Go(Fishing.Spot s) { if (s == spot) { Shut(); return; } Fishing.Last = s; Game.Commit(); GameRoot.I.Navigate(ScreenId.Fishing, from); }

        bool Landing { get { return trip != null && trip.state == FishingTrip.State.Landed; } }

        void Friends()
        {
            if (Landing) return;
            var l = Fishing.Pals(); l.Add(null);
            var box = Sheet("Who sits with you?", 980, 150 + l.Count * 126);
            for (int i = 0; i < l.Count; i++)
            {
                var c = l[i]; bool on = c == pal;
                var row = UI.Image(box, on ? new Color(0.3f, 0.21f, 0.11f, 1f) : new Color(0.12f, 0.085f, 0.06f, 1f), UI.Pill, "Who"); UI.Trim(row, on ? UI.GoldBright : UI.SandstoneDark); Row(row.rectTransform, 36, -124 - i * 124, 36, 112);
                if (c != null) BallCourtScreen.Face(row.transform, c, new Vector2(64, 0), 90);
                var n = UI.Text(row.transform, c != null ? c.ShortName : "On your own", 32, UI.Gold, TextAnchor.MiddleLeft, false, FontStyle.Bold); n.raycastTarget = false; UI.Fill(n.rectTransform, 128, 8, 24, 56);
                var d = UI.Text(row.transform, c != null ? Fishing.Helps(Game.Card(c.id)) : "Just you and the water.", 27, UI.Ink, TextAnchor.MiddleLeft); d.raycastTarget = false; UI.Fill(d.rectTransform, 128, 54, 24, 12);
                UI.Click(row, () => { if (on) { Shut(); return; } Fishing.Bring(c != null ? Game.Card(c.id) : "alone"); GameRoot.I.Navigate(ScreenId.Fishing, from); });
            }
        }

        // ---------- the fish book ----------

        void Book()
        {
            if (Landing) return;
            int got = 0; foreach (var k in Fishing.All) if (Fishing.Look(k.id).total > 0) got++;
            var box = Sheet("Fish book", 1560, H - 30f);
            var n = UI.Text(box, got + " of " + Fishing.All.Count + " caught.  " + (GameLab.On ? "This is the lab\u2019s book. It isn\u2019t kept." : "Fish you keep make good gifts: " + (Fishing.GiftsLeft > 0 ? Fishing.GiftsLeft + " more today." : "no more today.")), 27, UI.Mute, TextAnchor.MiddleLeft); Row(n.rectTransform, 46, -106, 260, 40);
            var area = UI.Fill(UI.Node("List", box), 30, 156, 24, 26); var list = UI.Scroll(area, 14, 8); UI.AddScrollBar(list);
            float cw = (Mathf.Min(1560f, W - 60f) - 30f - 24f - 60f - 3f * 14f) / 4f;
            for (int s = 0; s < 3; s++)
            {
                var spotKinds = Fishing.At((Fishing.Spot)s);
                var h = UI.Text(list, Fishing.Name((Fishing.Spot)s) + "   " + Fishing.Caught((Fishing.Spot)s) + " of " + spotKinds.Count, 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(h, -1, 56, 1);
                for (int i = 0; i < spotKinds.Count; i += 4)
                {
                    var row = UI.Node("Row", list); UI.Size(row, -1, 326, 1);
                    for (int j = i; j < i + 4 && j < spotKinds.Count; j++) Card(row, spotKinds[j], (j - i) * (cw + 14f), cw);
                }
            }
        }

        void Card(RectTransform row, Fishing.Kind k, float x, float w)
        {
            var log = Fishing.Look(k.id); bool known = log.total > 0;
            var c = UI.Image(row, new Color(0.13f, 0.09f, 0.065f, 1f), UI.Rounded, "Card_" + k.id); UI.Trim(c, known ? UI.Sandstone : UI.SandstoneDark, true); UI.Place(c.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, 0), new Vector2(w, 324));
            // its own water behind it, so a fish you haven't met is a shadow in the sea and not black on black; no carved frame inside the book's own
            var sea = UI.Image(c.transform, Color.white, UI.White, "Water"); sea.raycastTarget = false; UI.Place(sea.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(w - 16f, 122)); var g = sea.gameObject.AddComponent<UIGradient>(); float lit = known ? 1f : 0.62f;
            g.top = Color.Lerp(Color.black, new Color(0.24f, 0.56f, 0.6f), lit); g.bottom = Color.Lerp(Color.black, new Color(0.05f, 0.24f, 0.3f), lit);
            Picture(c.transform, k, new Vector2(0, 69), w - 60f, 104, known);
            var n = UI.Text(c.transform, known ? k.name : "Not caught yet", 28, known ? UI.Ink : UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold); n.raycastTarget = false; Row(n.rectTransform, 22, -134, 16, 38);
            var d = UI.Text(c.transform, Fishing.Rarities[k.rarity] + "\n" + Fishing.Times(k) + (known ? "\nBiggest " + log.best + " cm\nCaught " + log.total : ""), 23, UI.Mute, TextAnchor.UpperLeft); d.raycastTarget = false; Row(d.rectTransform, 22, -172, log.have > 0 ? 152 : 16, 124);
            if (log.have <= 0) return;
            var b = UI.Button(c.transform, "Give (" + log.have + ")", () => Give(k), BtnStyle.Gold, 24); UI.Place((RectTransform)b.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -186), new Vector2(138, 100)); b.interactable = Fishing.GiftsLeft > 0;
        }

        /// <summary>Who gets it: everybody who hasn't had a fish today and has bond to gain.</summary>
        void Give(Fishing.Kind k)
        {
            var box = Sheet("Who is the " + k.name + " for?", 1080, H - 30f); onShut = Book;
            var takers = Fishing.Takers();
            var n = UI.Text(box, "One fish a day each, " + Fishing.GiftsLeft + " more today.", 27, UI.Mute, TextAnchor.MiddleLeft); Row(n.rectTransform, 46, -106, 260, 40);
            var area = UI.Fill(UI.Node("List", box), 30, 156, 24, 26); var list = UI.Scroll(area, 10, 8); UI.AddScrollBar(list);
            foreach (var c in takers)
            {
                var who = c; var row = UI.Image(list, new Color(0.12f, 0.085f, 0.06f, 1f), UI.Pill, "Who"); UI.Trim(row, UI.SandstoneDark); UI.Size(row, -1, 104, 1);
                BallCourtScreen.Face(row.transform, c, new Vector2(58, 0), 82);
                var t = UI.Text(row.transform, c.ShortName, 30, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); t.raycastTarget = false; UI.Fill(t.rectTransform, 118, 0, 420, 2);
                var b = UI.Text(row.transform, "Bond " + Game.Owned(c.id).bond + "   +" + Fishing.GiftBond(k, c), 27, UI.Green, TextAnchor.MiddleRight, false, FontStyle.Bold); b.raycastTarget = false; UI.Fill(b.rectTransform, 420, 0, 40, 2);
                UI.Click(row, () => { var said = Fishing.Give(k, who); if (said == null) return; AudioManager.I.Sfx("heart"); GameRoot.I.Toast(said); Book(); });
            }
            if (takers.Count == 0) { var t = UI.Text(list, "Everybody has had a fish from you today.", 30, UI.Ink, TextAnchor.MiddleCenter); UI.Size(t, -1, 120, 1); }
        }

        // ---------- every frame ----------

        public override void Update()
        {
            if (trip == null || water == null) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (!Busy) trip.Tick(dt);
            if (trip != null) Draw(dt);
        }

        /// <summary>The line and the ring round the float: grey when slack, jade, gold, then red as it is about to snap.</summary>
        static Color StrainColor(float s)
        {
            if (s < 0.12f) return new Color(0.75f, 0.77f, 0.8f, 1f);
            return s < 0.5f ? UI.JadeBright : s < 0.72f ? Color.Lerp(UI.JadeBright, UI.GoldBright, (s - 0.5f) / 0.22f) : Color.Lerp(UI.GoldBright, new Color(1f, 0.2f, 0.16f, 1f), (s - 0.72f) / 0.13f);
        }

        /// <summary>The water's own life, the fish that leaps as it fights, and the catch coming up.</summary>
        void Live(float dt, float now, bool reel, bool night)
        {
            if (surf == null) return; surf.Tick(dt); air.Tick(dt); if (show != null && cardFish != null) show.Tick(dt); var t = trip;
            nextGlint -= dt; if (nextGlint <= 0f && dt > 0f)
            {
                nextGlint = Random.Range(0.18f, 0.45f); float y = Random.Range(0.6f, 0.83f); var p = Low(At(Random.Range(t.left, t.right), y)); surf.Add("glint", p, Vector2.zero, 0.9f, Vector2.one * Random.Range(26f, 60f) * Near(y) * scale, night ? new Color(0.75f, 0.87f, 1f, 0.7f) : new Color(1f, 0.98f, 0.88f, 0.85f));
                if (Random.value < 0.4f) { bool fly = time == HearthPlaces.Time.Night || time == HearthPlaces.Time.Dusk; air.Add("spark", new Vector2(Random.Range(0f, W), Random.Range(H * 0.24f, H * 0.6f)), new Vector2(Random.Range(-22f, 22f), Random.Range(-6f, 20f)), Random.Range(3f, 5.5f), Vector2.one * (fly ? Random.Range(13f, 24f) : Random.Range(7f, 13f)), fly ? new Color(0.86f, 1f, 0.45f, 0.95f) : new Color(1f, 0.96f, 0.8f, 0.5f), 0f, 0f, 0f, 0f, 26f); }
            }
            // what the line does to the water
            bool lies = t.state == FishingTrip.State.Wait || reel; nextWake -= dt; if (lies && nextWake <= 0f && dt > 0f) { nextWake = reel ? (t.fighting ? 0.07f : 0.16f) : 1.1f; float near = Near(t.hookY) * scale; var p = Low(At(t.hookX, t.hookY)); surf.Add("ripple", p, Vector2.zero, reel ? 0.7f : 1.5f, new Vector2(52f, 19f) * near, new Color(0.94f, 1f, 1f, reel ? 0.7f : 0.45f), 0f, 0f, 0f, 1.5f); if (reel && t.fighting && leap >= 1f) { surf.Add("puff", p + new Vector2(Random.Range(-20f, 20f) * near, 0f), new Vector2(Random.Range(-50f, 50f), Random.Range(0f, 30f)), 0.5f, new Vector2(70f, 40f) * near, new Color(0.96f, 1f, 1f, 0.7f), 0f, 1f, 0f, 0.8f); if (Random.value < 0.4f) Spray(At(t.hookX, t.hookY), 1, Near(t.hookY), 1.4f); } }
            // a fight begins: most of them come right out of the water
            if (!reel) { fought = false; leapt = false; } else if (t.fighting != fought) { fought = t.fighting; if (fought && t.away > 0.52f && !Settings.ReduceMotion && (!leapt || Random.value < 0.5f)) { leapt = true; leap = 0f; leapWay = Random.value < 0.5f ? 1f : -1f; leapFrom = At(t.hookX, t.hookY); Spray(leapFrom, 3, Near(t.hookY), 1.15f); } }
            if (leap < 1f && t.on != null && reel)
            {
                float was = leap; leap += dt / 0.72f; var tex = Art(t.on.kind); float near = Near(t.hookY), len = Mathf.Min(Length(t.on.cm) * near * 1.05f, 520f), q = Mathf.Clamp01(leap), high = (70f + len * 0.45f); var at = leapFrom + new Vector2(leapWay * (q - 0.5f) * (len * 0.9f + 60f), -Mathf.Sin(q * Mathf.PI) * high + len * 0.06f);
                leaper.gameObject.SetActive(q < 1f); leaper.texture = tex; Put(leaper.rectTransform, at, len, len * Shape01(tex)); leaper.rectTransform.localScale = new Vector3(leapWay, 1f, 1f); leaper.rectTransform.localEulerAngles = new Vector3(0, 0, leapWay * (Mathf.Lerp(62f, -62f, q) + 9f * Mathf.Sin(now * 34f))); leaper.color = new Color(tone.r, tone.g, tone.b, Mathf.Clamp01(Mathf.Min(q, 1f - q) * 9f));
                if (Random.value < dt * 34f) air.Add("drop", Low(at), new Vector2(Random.Range(-60f, 60f), Random.Range(0f, 70f)), 0.6f, new Vector2(12f, 17f) * near * scale, new Color(0.94f, 1f, 1f, 0.9f), 620f); if (was < 0.95f && leap >= 0.95f) Spray(leapFrom + new Vector2(leapWay * (len * 0.45f + 30f), 0f), 3, near, 1.2f);
            }
            else { leap = 9f; if (leaper.gameObject.activeSelf) leaper.gameObject.SetActive(false); }
            // the catch on its way up
            if (flyUp >= 0f && prize != null)
            {
                flyUp += dt / 0.95f; float q = Mathf.Clamp01(flyUp), e = 1f - (1f - q) * (1f - q); var tex = Art(prize.kind); float len = Mathf.Lerp(Mathf.Min(Length(prize.cm) * 1.05f, 640f), 620f, e); var at = Vector2.Lerp(leapFrom, new Vector2(W * 0.5f, H * 0.34f), e) - new Vector2(0, Mathf.Sin(q * Mathf.PI) * 90f); caught.gameObject.SetActive(true); caught.texture = tex; Put(caught.rectTransform, at, len, len * Shape01(tex)); caught.rectTransform.pivot = new Vector2(0.5f, 0.5f); caught.color = Color.Lerp(tone, Color.white, e); caught.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(58f, 0f, e) + 12f * Mathf.Sin(now * 30f) * (1f - q));
                if (Random.value < dt * 46f) air.Add("drop", Low(at) + new Vector2(Random.Range(-len, len) * 0.35f, 0f), new Vector2(Random.Range(-50f, 50f), Random.Range(-20f, 50f)), 0.7f, new Vector2(14f, 20f), new Color(0.94f, 1f, 1f, 0.95f), 700f);
                if (flyUp >= 1.12f) { flyUp = -1f; caught.gameObject.SetActive(false); var o = open; open = null; if (o != null) o(); }
            }
            // on the card it still moves a little
            if (cardFish != null && sheet != null)
            {
                cardAge += dt; if (!Settings.ReduceMotion) { float pop = UI.EaseOutBack(Mathf.Clamp01(cardAge * 2.6f)); cardFish.rectTransform.localScale = new Vector3(0.7f + 0.3f * pop, (0.7f + 0.3f * pop) * (1f + 0.012f * Mathf.Sin(now * 5f)), 1f); cardFish.rectTransform.localEulerAngles = new Vector3(0, 0, 2.2f * Mathf.Sin(now * 1.6f) + 9f * Mathf.Sin(now * 26f) * Mathf.Clamp01(0.7f - cardAge)); cardLight.rectTransform.localEulerAngles = new Vector3(0, 0, now * 9f); var u = cardWater.uvRect; cardWater.uvRect = new Rect(now * 0.02f, now * 0.013f, 736f / 620f, 290f / 620f); if (show != null && Random.value < dt * 2.4f) show.Add("glint", new Vector2(Random.Range(120f, 680f), Random.Range(430f, 620f)), Vector2.zero, 0.8f, Vector2.one * Random.Range(40f, 90f), new Color(1f, 1f, 0.95f, 0.9f), 0f, 0f, 40f, 0.3f); }
            }
        }

        void Draw(float dt)
        {
            var t = trip; float now = Time.unscaledTime; bool night = time == HearthPlaces.Time.Night, sea = spot == Fishing.Spot.Seaside, reel = t.state == FishingTrip.State.Reel;
            for (int i = 0; i < glints.Count; i++)
            {
                float x = t.left + Mathf.Repeat(i * 0.618f, 1f) * (t.right - t.left), y = 0.58f + Mathf.Repeat(i * 0.755f, 1f) * 0.26f;
                Put(glints[i].rectTransform, At(x + Mathf.Sin(now * 0.25f + i) * 0.008f, y), 70f * scale * Near(y), 5f); glints[i].color = new Color(1f, 0.96f, 0.87f, (0.16f + 0.16f * Mathf.Sin(now * 1.2f + i * 2f)) * (night ? 0.6f : 1f));
            }
            // the shadows
            left.Clear(); foreach (var k in shadows.Keys) if (!t.fish.Contains(k)) left.Add(k);
            foreach (var k in left) { Object.Destroy(shadows[k].rt.gameObject); shadows.Remove(k); }
            foreach (var f in t.fish)
            {
                var s = Of(f); bool hooked = f == t.on && (reel || t.state == FishingTrip.State.Bite); bool up = hooked && reel && (t.away < 0.5f || leap < 1f);
                s.rt.gameObject.SetActive(!up); if (up) continue;
                float x = hooked ? t.hookX : f.x, y = hooked ? t.hookY : f.y, len = Length(f.cm) * Near(y), tall = len * Shape01(s.art[0].texture as Texture2D) * 0.72f;
                // a fish that comes for the bait has its mouth at the float, not its back; turning round leaves it where it is
                if (s.way != f.way) { if (s.way != 0) s.nose = -s.nose; s.way = f.way; }
                s.nose = Mathf.MoveTowards(s.nose, f == t.on && f.busy ? 1f : 0f, dt * 1.4f);
                Put(s.rt, At(x, y), len, tall); s.rt.pivot = new Vector2(0.5f + 0.5f * s.nose, 0.5f); s.rt.localEulerAngles = new Vector3(0, 0, hooked ? Mathf.Sin(f.beat * 0.5f) * 17f : Mathf.Sin(f.beat) * 2.2f); s.rt.localScale = new Vector3(f.way, 1f, 1f);
                bool glow = s.shine != null;
                var ink = glow ? new Color(0.45f, 0.68f, 1f, 0.16f) : night ? new Color(0f, 0.01f, 0.05f, 0.17f) : new Color(0.03f, 0.13f, 0.16f, 0.115f); ink.a *= f.shown; float aside = Mathf.Clamp(tall * 0.07f, 2.5f, 11f);
                for (int i = 0; i < Copies; i++)
                {
                    float turn = i * Mathf.PI * 0.5f + (i > 4 ? Mathf.PI * 0.25f : 0f), off = i == 0 ? 0f : i > 4 ? aside * 0.55f : aside, ox = Mathf.Cos(turn) * off, oy = Mathf.Sin(turn) * off;
                    UI.Fill(s.art[i].rectTransform, ox, -oy, -ox, oy); s.art[i].color = ink;
                }
                if (s.halo != null) { s.halo.color = new Color(0.6f, 0.78f, 1f, f.shown * 0.34f); UI.Place(s.halo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(len * 1.7f, tall * 2.6f)); }
                if (glow) { s.shine.color = new Color(0.55f, 0.82f, 1f, f.shown * 0.45f); UI.Place(s.shine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(len * 1.5f, tall * 3.2f)); }
                if (s.mark != null) { s.mark.color = new Color(1f, 0.84f, 0.43f, f.gone ? 0f : 0.55f + 0.35f * Mathf.Sin(now * 5f)); UI.Place(s.mark.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(len * 1.3f, len * 0.6f)); }
            }
            foreach (var r in rings)
            {
                if (r.t < 1.1f) r.t += dt; bool on = r.t >= 0f && r.t < 1.1f; r.i.color = new Color(1f, 1f, 1f, on ? 0.75f * (1f - r.t / 1.1f) : 0f);
                if (on) { float s = 190f * scale * r.t * Near(r.y); Put(r.i.rectTransform, At(r.x, r.y), s, s * 0.36f); }
            }
            aimRing.gameObject.SetActive(aiming); if (aiming) { float s = 92f * scale * Near(aim.y); Put(aimRing.rectTransform, At(aim.x, aim.y), s, s * 0.44f); }
            // the pole, the line and the float
            float bend = reel ? t.strain * 120f : t.state == FishingTrip.State.Bite ? 56f : 0f;
            var tip = new Vector2(W * 0.47f - bend * 0.3f, H * 0.55f + bend); var grip = new Vector2(W * 0.5f - 690f, H + 34f); var mid = new Vector2(W * 0.5f - 400f, H * 0.735f);
            Bend(pole, grip, mid, tip, 30f, 5f); for (int i = 0; i < Handle; i++) pole[i].rectTransform.sizeDelta += new Vector2(0, 9f);
            for (int i = 0; i < bands.Count; i++)
            {
                float at01 = i < 9 ? (i + 1) * (Handle / (float)Poles) / 9f : 0.34f + (i - 9) * 0.17f, u = 1f - at01; var d = 2f * u * (mid - grip) + 2f * at01 * (tip - mid);
                Put(bands[i].rectTransform, u * u * grip + 2f * u * at01 * mid + at01 * at01 * tip, i < 9 ? 4f : 5f, Mathf.Lerp(30f, 5f, at01) + (i < 9 ? 11f : 3f)); bands[i].rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            }
            bool outThere = t.state != FishingTrip.State.Idle && t.state != FishingTrip.State.Landed;
            float risk = Mathf.InverseLerp(0.45f, 0.85f, t.strain); var cord = reel ? StrainColor(t.strain) : new Color(1f, 0.98f, 0.91f, 0.85f);
            foreach (var l in line) { l.enabled = outThere || aiming; l.color = cord; }
            floatRim.gameObject.SetActive(outThere); bob.gameObject.SetActive(outThere); gauge.gameObject.SetActive(reel); gaugeBack.gameObject.SetActive(reel); bangText.gameObject.SetActive(t.state == FishingTrip.State.Bite);
            bool seen = reel && t.away < 0.5f; if (flyUp < 0f) caught.gameObject.SetActive(seen);
            if (outThere)
            {
                var at = At(t.hookX, t.hookY); float size = 30f * Near(Mathf.Clamp(t.hookY, 0.6f, 0.84f));
                if (t.state == FishingTrip.State.Cast) { float k = Mathf.Clamp01(t.T / FishingTrip.Flight); at = Vector2.Lerp(tip, at, k); at.y -= Mathf.Sin(k * Mathf.PI) * 170f; }
                float dip = t.state == FishingTrip.State.Wait ? Mathf.Sin(now * 2.4f) * (sea ? 11f : 3.5f) + (t.T - t.dipped < 0.25f ? size * 0.4f : 0f) : t.state == FishingTrip.State.Bite ? size * 0.9f : 0f;
                Bend(line, tip, new Vector2((tip.x + at.x) * 0.5f, t.state == FishingTrip.State.Cast ? Mathf.Min(tip.y, at.y) - 30f : Mathf.Max(tip.y, at.y) + (reel ? (1f - t.strain) * 50f : 56f)), at + (reel && !Settings.ReduceMotion ? new Vector2(0, Mathf.Sin(now * 70f) * 4f * risk) : Vector2.zero), 2.6f + (reel ? 3.4f * risk : 0f), 2f + (reel ? 2.6f * risk : 0f));
                if (reel) { Put(gaugeBack.rectTransform, at, 176, 176); Put(gauge.rectTransform, at, 176, 176); gauge.fillAmount = Mathf.Clamp01(t.strain); gauge.color = cord; gauge.rectTransform.localScale = gaugeBack.rectTransform.localScale = Vector3.one * (1f + (Settings.ReduceMotion ? 0f : 0.07f * risk * Mathf.Sin(now * 22f))); }
                Put(floatRim.rectTransform, at + new Vector2(0, dip), size, size); floatTop.rectTransform.sizeDelta = new Vector2(size * 0.94f, size * 0.55f);
                float under = t.state == FishingTrip.State.Bite ? 0.4f : 1f; floatRim.color = floatTop.color = Color.clear; bool flies = t.state == FishingTrip.State.Cast; float tall = size * 2.5f, sunk = flies ? 0f : Mathf.Clamp01(0.16f + dip / Mathf.Max(1f, size) * 0.5f);
                // the painted float stands in the water: what is under it isn't drawn
                bob.enabled = !seen; bob.uvRect = new Rect(0, sunk, 1, 1f - sunk); Put(bob.rectTransform, at, tall * 0.5f, tall * (1f - sunk)); bob.rectTransform.pivot = new Vector2(0.5f, 0f); bob.rectTransform.localEulerAngles = new Vector3(0, 0, flies ? now * 500f % 360f : (reel ? -24f : 0f) + (Settings.ReduceMotion ? 0f : Mathf.Sin(now * 1.9f) * 5f)); bob.color = new Color(tone.r, tone.g, tone.b, under);
                if (bangText.gameObject.activeSelf) Put(bangText.rectTransform, at - new Vector2(0, 92 + Mathf.Abs(Mathf.Sin(now * 9f)) * 12f), 80, 120);
                if (seen)
                {
                    var tex = Art(t.on.kind); caught.texture = tex; float len = Mathf.Min(Length(t.on.cm) * 1.05f, 640f);
                    Put(caught.rectTransform, at, len, len * Shape01(tex)); caught.rectTransform.pivot = new Vector2(0.97f, 1f - Mouth(t.on.kind));   // held by the mouth
                    caught.color = new Color(tone.r, tone.g, tone.b, Mathf.Clamp01((0.5f - t.away) * 4f)); caught.rectTransform.localEulerAngles = new Vector3(0, 0, 26f + Mathf.Sin(t.on.beat * 0.5f) * 18f);
                }
            }
            else if (aiming) { var at = At(aim.x, aim.y); Bend(line, tip, new Vector2((tip.x + at.x) * 0.5f, Mathf.Min(tip.y, at.y) - 110f), at, 2.6f, 2f); }
            // the words' box
            if (bars.gameObject.activeSelf != reel) { bars.gameObject.SetActive(reel); subText.gameObject.SetActive(!reel); }
            if (reel)
            {
                fishBar.sizeDelta = new Vector2(BarW * Mathf.Clamp01(1f - t.away), 30); sayText.color = t.fighting ? UI.GoldBright : UI.Ink;
            }
            else sayText.color = UI.Ink;
            if (ask != null) ask.transform.localScale = Vector3.one * (calling && !Settings.ReduceMotion ? 1f + 0.05f * Mathf.Sin(now * 5f) : 1f);
            if (friend != null) { cheer = Mathf.MoveTowards(cheer, 0f, dt * 0.9f); float jump = Settings.ReduceMotion ? 0f : Mathf.Abs(Mathf.Sin(cheer * Mathf.PI * 3f)) * 0.05f * Mathf.Clamp01(cheer * 2f); friend.localScale = new Vector3(1f - jump * 0.4f, 1f + 0.006f * Mathf.Sin(now * 1.7f) + jump, 1f); }
            Live(dt, now, reel, night);
        }
    }
}
