using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// The Hearth's city map, a beta (Kyle, 1 Jan 2027; the rules are in Core/HearthCity): the story's 3D Tonatitlan without its
    /// missions or Tezca's piece. Drag to look about, pinch or the wheel to come closer. The light follows the hour, with lamps after
    /// dark. Each place has a pin: a hero's picture while he is there, an emblem for the places that are always open, a small dim
    /// picture for a hero who is out. "Who's Where" lists everybody and takes you to whoever is about.
    ///
    /// It is the same screen as the Story map (the city's model, camera and zoom), opened with hearth = true. What the Story map keeps
    /// between visits (which map, the view, Chapter XI's look) is put aside while it is open, and put back when it closes.
    /// </summary>
    public partial class CampaignMapScreen
    {
        readonly bool hearth;
        public CampaignMapScreen() { }
        public override AudioClip PlaceSound { get { return hearth ? HearthSounds.Place("") : null; } }
        public CampaignMapScreen(bool hearth) { this.hearth = hearth; }

        /// <summary>The whole city is in memory, so its map opens at once.</summary>
        public static bool CityLoaded { get { return cityWhole != null && cityWhole.Length > 0 && cityWhole[0] != null && cityTex != null && cityTexId == TonatitlanPlan.id + 0; } }

        class StoryKept { public CityPlan city; public Vector2 c; public float s; public string id; public bool walkIn, dry; public int act, test, look; }
        StoryKept kept;
        [AutoStaticsCleanup] static Vector2 hearthC; [AutoStaticsCleanup] static float hearthS;   // the view, for the session

        void EnterHearth()
        {
            kept = new StoryKept { city = city, c = citySavedC, s = citySavedS, id = citySavedId, walkIn = cityWalkInPending, dry = cityDry, act = actShown, test = lookTest, look = cityLook };
            city = TonatitlanPlan; cityWalkInPending = false; actShown = 0; lookTest = -1;
            if (hearthS <= 0f) { hearthC = new Vector2(-0.5f, -0.5f); hearthS = 0.66f; }
            citySavedC = hearthC; citySavedS = hearthS; citySavedId = city.id;
        }

        void LeaveHearth()
        {
            if (kept == null) return;
            hearthC = viewC; hearthS = viewS;
            if (lampMat != null) Object.Destroy(lampMat);
            if (lampMesh != null) Object.Destroy(lampMesh);
            lampMat = null; lampMesh = null;
            city = kept.city; citySavedC = kept.c; citySavedS = kept.s; citySavedId = kept.id; cityWalkInPending = kept.walkIn;
            cityDry = kept.dry; actShown = kept.act; lookTest = kept.test; cityLook = kept.look;
            kept = null;
        }

        /// <summary>The map lies open at once: no unrolling, no Tezca, no missions.</summary>
        void StartHearth()
        {
            if (!TestMode.On) { HearthCity.TestHour = -1; YourRoom.TestVisit = false; RoomParty.TestParty(false); }
            HearthDay.Visit();
            FitView();
            unrollTime = unrollLen = 0.01f; unrolling = false;
            ApplyUnroll(1f); landWave = 99f; ApplyLand(99f);
            BuildLamps();
            HourLight();
            UpdateView(0f); UpdateCamera(1f);
            pinLayer = UI.Fill(UI.Node("Pins", root));
            HearthHud();
            BuildPins();
            Welcome();
            AudioManager.I.Sfx("page");
        }

        void UpdateHearth(float dt)
        {
            if (HearthCity.Hour != shownHour) { HourLight(); BuildPins(); Welcome(); AudioManager.I.PlayMusicClip(MusicClip); AudioManager.I.PlayPlace(PlaceSound); if (clockText != null) clockText.text = ClockLine(); if (findPanel != null) FindPeople(); }
            if (clockText != null && DateTime.Now.Minute != shownMinute) { shownMinute = DateTime.Now.Minute; clockText.text = ClockLine(); }
            if (lampMat != null)
            {
                lampMat.SetVector("_View", new Vector4(viewC.x, viewC.y, viewS, 99f));
                lampMat.SetVector("_Win", new Vector4(HalfX, HalfZ, HalfX, 0.9f));
                lampMat.SetFloat("_Now", Mathf.Repeat(Time.unscaledTime, 4000f));
            }
            PlacePins();
        }

        // ---------- the light of the hour ----------

        int shownHour = -1, shownMinute = -1;
        Material lampMat; Mesh lampMesh; GameObject lamps;

        static Color HourTint(HearthPlaces.Time t)
        {
            switch (t)
            {
                case HearthPlaces.Time.Dawn: return new Color(1f, 0.87f, 0.85f);
                case HearthPlaces.Time.Dusk: return new Color(1f, 0.74f, 0.56f);
                case HearthPlaces.Time.Night: return new Color(0.33f, 0.42f, 0.70f);
            }
            return Color.white;
        }

        void HourLight()
        {
            shownHour = HearthCity.Hour;
            var t = HearthCity.Time; var c = HourTint(t);
            if (cityModelMat != null) cityModelMat.SetColor("_Tint", c);
            if (cityGroundMat != null) cityGroundMat.SetColor("_Tint", c);
            else if (cityPlane != null) cityPlane.GetComponent<MeshRenderer>().sharedMaterial.color = c;
            if (lamps == null) return;
            lamps.SetActive(t == HearthPlaces.Time.Night || t == HearthPlaces.Time.Dusk);
            lampMat.SetColor("_Color", new Color(1f, 0.6f, 0.27f) * (t == HearthPlaces.Time.Night ? 1f : 0.4f));
        }

        /// <summary>A lamp at every place, and more among the houses.</summary>
        void BuildLamps()
        {
            var sh = Resources.Load<Shader>("Shaders/CityLights");
            if (sh == null || !sh.isSupported) return;
            var spots = new List<Vector3>();   // x, z in metres, size
            foreach (var p in HearthCity.All) spots.Add(new Vector3(p.at.x, p.at.y, 15f));
            var rnd = new System.Random(11);
            for (int i = 0, tries = 0; i < (quality >= 1 ? 90 : 50) && tries < 2000; tries++)
            {
                float x = -128f + (float)rnd.NextDouble() * 256f, z = -142f + (float)rnd.NextDouble() * 284f;
                if (x > -54f && x < 54f && z > -125f && z < 116f) continue;                                     // the squares, the temple and the palace have their own
                if (Mathf.Abs(Mathf.Abs(x) - 61f) < 6f || Mathf.Abs(Mathf.Abs(z) - 121f) < 6f) continue;   // the canals
                spots.Add(new Vector3(x, z, 7f + (float)rnd.NextDouble() * 6f)); i++;
            }
            var v = new List<Vector3>(); var uv = new List<Vector4>(); var tri = new List<int>();
            for (int i = 0; i < spots.Count; i++)
            {
                var at = CityPoint(new Vector2(spots[i].x, spots[i].y)) + Vector3.up * 2.5f * CityM;
                int b = v.Count;
                for (int c = 0; c < 4; c++) { v.Add(at); uv.Add(new Vector4(c == 0 || c == 3 ? -1f : 1f, c < 2 ? -1f : 1f, spots[i].z * CityM, i * 0.618f % 1f)); }
                tri.Add(b); tri.Add(b + 2); tri.Add(b + 1); tri.Add(b); tri.Add(b + 3); tri.Add(b + 2);
            }
            lampMesh = new Mesh { name = "City lamps" };
            lampMesh.SetVertices(v); lampMesh.SetUVs(0, uv); lampMesh.SetTriangles(tri, 0);
            lampMesh.bounds = new Bounds(Vector3.up, new Vector3(city.w + 8f, 8f, city.h + 8f));
            lampMat = new Material(sh);
            lamps = Piece("City lamps", lampMesh, lampMat, worldRoot);
            var r = lamps.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        // ---------- the pins ----------

        class Pin { public HearthCity.Place p; public Vector3 at; public RectTransform rt; public CanvasGroup all, label; public bool quiet, busy; public Image ring;
            public float foot, half, wide; public RectTransform plate, tag; public Vector2 spot, push; public bool set, above; public float a, seen; }
        readonly List<Pin> pins = new List<Pin>();
        RectTransform pinLayer, notePanel, findPanel;
        string lit; float litUntil;

        static readonly Color Dim = new Color(0.34f, 0.32f, 0.34f, 1f);

        void BuildPins()
        {
            UI.Clear(pinLayer); pins.Clear();
            CloseNote();
            var fire = HearthDay.ByTheFire();
            // the quiet ones first, so the heroes' pictures lie over them
            var order = new List<HearthCity.Place>(HearthCity.All.FindAll(HearthCity.Shown));
            var here = new Dictionary<HearthCity.Place, List<CharacterData>>();
            foreach (var p in order) here[p] = p.Plaza ? fire.FindAll(c => c != Greeter()) : HearthCity.Here(p);   // the one who greets you is with you
            order.Sort((a, b) => { int d = Mathf.Min(1, here[a].Count) - Mathf.Min(1, here[b].Count); return d != 0 ? d : b.at.y.CompareTo(a.at.y); });
            foreach (var g in HearthGames.Open) pins.Add(MakeGamePin(g));   // under everybody's pictures
            foreach (var p in order) pins.Add(MakePin(p, here[p]));
            // for the first visit's guide: a hero's pin near the middle of the view, and your room
            Pin near = null; foreach (var p in pins) if (p.ring != null && p.busy && p.p.go != HearthCity.Go.Room && !p.p.Plaza && (near == null || (p.at - new Vector3(viewC.x, 0, viewC.y)).sqrMagnitude < (near.at - new Vector3(viewC.x, 0, viewC.y)).sqrMagnitude)) near = p;
            if (near == null) near = pins.Find(p => p.p.Plaza);
            if (near != null) TutorialCoach.Mark("hearth_pin", near.ring);
            var mine = pins.Find(p => p.p.go == HearthCity.Go.Room); if (mine != null) TutorialCoach.Mark("hearth_room", mine.ring);
            byWeight = new List<Pin>(pins); byWeight.Sort((a, b) => (a.p.go == HearthCity.Go.Room) != (b.p.go == HearthCity.Go.Room) ? (a.p.go == HearthCity.Go.Room ? -1 : 1) : a.busy != b.busy ? (a.busy ? -1 : 1) : a.quiet != b.quiet ? (a.quiet ? 1 : -1) : string.CompareOrdinal(a.p.id, b.p.id));
            PlacePins();
        }

        Pin MakePin(HearthCity.Place p, List<CharacterData> who)
        {
            var pin = new Pin { p = p, at = CityPoint(p.at) + Vector3.up * 0.25f };
            var asks = HearthCity.Asking(p);
            foreach (var f in asks)   // a hero who asks a favour there is there
            {
                var c = string.IsNullOrEmpty(f.hero) ? null : Game.DB.Character(f.hero);
                if (c != null && who.Count < 3 && !who.Contains(c)) who.Add(c);
            }
            pin.quiet = !p.open && who.Count == 0 && asks.Count == 0;
            pin.busy = who.Count > 0 || asks.Count > 0;
            pin.rt = UI.Node("Pin_" + p.id, pinLayer);
            pin.rt.anchorMin = pin.rt.anchorMax = new Vector2(0.5f, 0.5f); pin.rt.sizeDelta = new Vector2(10, 10);
            pin.all = pin.rt.gameObject.AddComponent<CanvasGroup>();
            Action tap = () => TapPin(p);
            float foot;
            if (who.Count > 0)
            {
                float size = who.Count > 1 ? 84f : 104f, step = size * 0.74f;
                for (int i = 0; i < who.Count; i++)
                {
                    var ring = Face(pin.rt, who[i], new Vector2((i - (who.Count - 1) * 0.5f) * step, 0f), size, false);
                    UI.Click(ring, tap); if (pin.ring == null) pin.ring = ring;
                }
                foot = size * 0.5f; pin.half = foot + (who.Count - 1) * 0.5f * step;
            }
            else if (pin.quiet)
            {
                var ring = Face(pin.rt, HearthCity.Regulars(p)[0], Vector2.zero, 62f, true);
                ring.raycastPadding = new Vector4(-12, -12, -12, -12);
                UI.Click(ring, tap); pin.ring = ring; foot = 31f;
            }
            else
            {
                var ring = UI.Image(pin.rt, UI.Sandstone, UI.Circle, "Emblem");
                UI.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(74, 74));
                ring.raycastPadding = new Vector4(-8, -8, -8, -8);
                var face = UI.Image(ring.transform, UI.Obsidian, UI.Circle, "Face"); face.raycastTarget = false; UI.Fill(face.rectTransform, 4, 4, 4, 4);
                var tex = Resources.Load<Texture2D>("UI/City/ic_" + p.id);
                if (tex != null)
                {
                    var ic = UI.Node("Icon", ring.transform).gameObject.AddComponent<RawImage>();
                    ic.texture = tex; ic.color = UI.GoldBright; ic.raycastTarget = false; UI.Fill(ic.rectTransform, 15, 15, 15, 15);
                }
                UI.Click(ring, tap); pin.ring = ring; foot = 37f;
            }
            // its name
            var plate = UI.Image(pin.rt, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.86f), UI.Pill, "Name"); UI.Click(plate, tap);   // the name opens it too
            var name = UI.Text(plate.transform, p.name, 24, pin.quiet ? UI.Mute : UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); name.raycastTarget = false;
            UI.Fill(name.rectTransform, 12, 0, 12, 2);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Place(plate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, -foot - 4f), new Vector2(name.preferredWidth + 34f, 38));
            pin.label = plate.gameObject.AddComponent<CanvasGroup>();
            pin.foot = foot; pin.plate = plate.rectTransform; pin.wide = name.preferredWidth + 34f; if (pin.half <= 0f) pin.half = foot;
            // what waits there
            string tag = p.go == HearthCity.Go.Room ? (who.Count > 0 ? "Visiting" : YourRoom.AnyNew ? "New" : null) : asks.Count > 0 ? "Needs you" : who.Exists(HearthDay.SceneNow) ? "New scene"
                : p.go == HearthCity.Go.Court && Aetherweave.BallCourt.BondToday ? "Match today" : p.go == HearthCity.Go.Farm && Unlocks.Has(Feature.Farm) && Farm.ReadyCount() > 0 ? "Ready" : null;
            if (tag != null)
            {
                var t = UI.Image(pin.rt, UI.BannerRed, UI.Pill, "New"); t.raycastTarget = false; UI.Trim(t, UI.GoldBright);
                UI.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(foot * 0.4f, foot), new Vector2(tag.Length > 9 ? 158 : tag.Length > 6 ? 138 : 100, 36));
                pin.tag = t.rectTransform;
                var tt = UI.Text(t.transform, tag, 22, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); tt.raycastTarget = false; UI.Fill(tt.rectTransform, 6, 0, 6, 2);
            }
            return pin;
        }

        /// <summary>A minigame's badge: square, where the places' pins are round. A tap opens the game.</summary>
        Pin MakeGamePin(HearthGames.Game g)
        {
            var pin = new Pin { p = new HearthCity.Place { id = "game_" + g.id, name = g.name, at = g.at, open = true, go = HearthCity.Go.None }, at = CityPoint(g.at) + Vector3.up * 0.25f, foot = 43f, half = 43f };
            pin.rt = UI.Node("Game_" + g.id, pinLayer); pin.rt.anchorMin = pin.rt.anchorMax = new Vector2(0.5f, 0.5f); pin.rt.sizeDelta = new Vector2(10, 10); pin.all = pin.rt.gameObject.AddComponent<CanvasGroup>();
            Action tap = () => GameRoot.I.Navigate(g.screen, g.arg);
            var hit = UI.Image(pin.rt, new Color(0, 0, 0, 0.001f), UI.White, "Badge"); UI.Place(hit.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86, 86)); hit.raycastPadding = new Vector4(-8, -8, -8, -8);
            var ic = UI.Node("Icon", hit.transform).gameObject.AddComponent<RawImage>(); ic.texture = Resources.Load<Texture2D>(g.Icon); ic.raycastTarget = false; UI.Fill(ic.rectTransform); UI.Click(hit, tap);
            var plate = UI.Image(pin.rt, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.86f), UI.Pill, "Name"); UI.Click(plate, tap);
            var name = UI.Text(plate.transform, g.name, 24, UI.GoldBright, TextAnchor.MiddleCenter, false, FontStyle.Bold); name.raycastTarget = false; UI.Fill(name.rectTransform, 12, 0, 12, 2); name.horizontalOverflow = HorizontalWrapMode.Overflow;
            pin.wide = name.preferredWidth + 34f; UI.Place(plate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, -pin.foot - 4f), new Vector2(pin.wide, 38)); pin.label = plate.gameObject.AddComponent<CanvasGroup>(); pin.plate = plate.rectTransform; return pin;
        }

        /// <summary>A hero in a round frame: his face turned right (as on the battle's cards), or his front portrait to compare.</summary>
        static Image Face(Transform parent, CharacterData c, Vector2 at, float size, bool dim)
        {
            var ring = UI.Image(parent, dim ? UI.SandstoneDark : UI.GoldBright, UI.Circle, "Face_" + c.id);
            UI.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            float line = dim ? 3f : 4.5f, inner = size - line * 2f;
            var el = ElementInfo.Color(c.element);
            var window = UI.Image(ring.transform, dim ? UI.Obsidian : new Color(el.r * 0.36f, el.g * 0.36f, el.b * 0.36f, 1f), UI.Circle, "Window");
            window.raycastTarget = false; UI.Fill(window.rectTransform, line, line, line, line);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = UI.Image(window.transform, Color.white, null, "Art"); art.raycastTarget = false;
            if (HearthCity.FrontFaces) { var h = Game.Owned(c.id); art.sprite = c.GetPortrait(h != null ? h.costume : 0); art.preserveAspect = true; UI.Fill(art.rectTransform); }
            else Widgets.FrameFace(art, c, inner);
            if (dim) art.color = Dim;
            return ring;
        }

        void PlacePins()
        {
            if (pinLayer == null) return;
            float near = Mathf.Clamp01((viewS - 0.72f) / 0.12f);                     // heroes who are out show from here on
            float names = Mathf.Clamp01((viewS - 0.56f) / 0.08f);
            float size = Mathf.Lerp(0.82f, 1.12f, Mathf.InverseLerp(MinS, 1.3f, viewS));
            foreach (var pin in pins)
            {
                float a = Mathf.Clamp01(Inside(OnPaper(pin.at.x, pin.at.z)) / 0.35f) * (pin.quiet ? near : 1f);
                if (lit == pin.p.id) a = Mathf.Max(a, Inside(OnPaper(pin.at.x, pin.at.z)) > 0f ? 1f : 0f);
                pin.all.alpha = a; pin.all.blocksRaycasts = pin.all.interactable = a > 0.5f;
                pin.a = a;
                if (a <= 0f) { pin.set = false; continue; }
                pin.label.alpha = pin.p.open ? names : pin.quiet ? near : Mathf.Max(near, lit == pin.p.id ? 1f : 0f);
                var sp = cam.WorldToScreenPoint(worldRoot.TransformPoint(pin.at));
                Vector2 lp;
                if (sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(pinLayer, new Vector2(sp.x, sp.y), null, out lp)) pin.spot = lp;
                bool found = lit == pin.p.id && Time.unscaledTime < litUntil;
                float beat = found ? 1.12f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
                pin.rt.localScale = new Vector3(size * beat, size * beat, 1f);
                if (lit == pin.p.id && pin.ring != null) pin.ring.color = found ? UI.JadeBright : pin.quiet ? UI.SandstoneDark : pin.p.open && !pin.busy ? UI.Sandstone : UI.GoldBright;
            }
            Spread(size);
            if (lit != null && Time.unscaledTime >= litUntil) lit = null;
        }

        List<Pin> byWeight = new List<Pin>();
        readonly List<Rect> taken = new List<Rect>();

        /// <summary>Close to each other (the palace, the market), the pins make room: the dim ones give way to the heroes, and a name that
        /// would lie over a picture or another name goes above its pin, or waits until you come closer.</summary>
        void Spread(float size)
        {
            const float most = 52f;   // no pin goes further than this from its place
            var to = new Vector2[byWeight.Count];
            for (int turn = 0; turn < 6; turn++)
                for (int i = 0; i < byWeight.Count; i++)
                    for (int j = i + 1; j < byWeight.Count; j++)
                    {
                        var a = byWeight[i]; var b = byWeight[j];   // a is never the lesser of the two
                        if (a.a <= 0.05f || b.a <= 0.05f) continue;
                        var d = b.spot + to[j] - a.spot - to[i];
                        float x = (a.half + b.half + 6f) * size - Mathf.Abs(d.x), y = (a.foot + b.foot + 6f) * size - Mathf.Abs(d.y);
                        if (x <= 0f || y <= 0f) continue;
                        var by = x < y ? new Vector2(d.x < 0f ? -x : x, 0f) : new Vector2(0f, d.y < 0f ? -y : y);
                        float give = a.quiet == b.quiet ? 0.5f : 0f;   // the share a takes
                        to[i] -= by * give; to[j] += by * (1f - give);
                        to[i] = new Vector2(Mathf.Clamp(to[i].x, -most, most), Mathf.Clamp(to[i].y, -most, most));
                        to[j] = new Vector2(Mathf.Clamp(to[j].x, -most, most), Mathf.Clamp(to[j].y, -most, most));
                    }
            float ease = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            taken.Clear();
            for (int i = 0; i < byWeight.Count; i++)
            {
                var p = byWeight[i];
                if (p.a <= 0f) continue;
                p.push = p.set ? p.push + (to[i] - p.push) * ease : to[i];
                p.rt.anchoredPosition = p.spot + p.push;
                if (p.quiet && p.a < 0.4f) continue;
                taken.Add(Around(p, 0f, 0f, p.half * 2f - 8f, p.foot * 2f - 8f, size));
                if (p.tag != null) taken.Add(Around(p, p.foot * 0.4f + p.tag.sizeDelta.x * 0.5f, p.foot, p.tag.sizeDelta.x, p.tag.sizeDelta.y, size));
            }
            foreach (var p in byWeight)
            {
                if (p.a <= 0f) continue;
                bool was = p.above, ok = false;
                for (int k = 0; k < 2 && !ok; k++)
                {
                    bool up = k == 0 ? was : !was;
                    float above = p.tag != null ? 60f : 24f;   // over the tag, when something waits there
                    var r = Around(p, 0f, up ? p.foot + above : -p.foot - 24f, p.wide - 6f, 32f, size);
                    if (taken.Exists(o => o.Overlaps(r))) continue;
                    ok = true; p.above = up;
                    if (p.label.alpha > 0.05f) taken.Add(r);
                }
                p.plate.anchoredPosition = new Vector2(0f, p.above ? p.foot + (p.tag != null ? 78f : 42f) : -p.foot - 4f);
                float want = ok || lit == p.p.id ? 1f : 0f;
                p.seen = p.set ? Mathf.MoveTowards(p.seen, want, Time.unscaledDeltaTime * 6f) : want;
                p.label.alpha *= p.seen; p.label.blocksRaycasts = p.label.alpha > 0.5f;
                p.set = true;
            }
        }

        static Rect Around(Pin p, float x, float y, float w, float h, float size)
        {
            var at = p.spot + p.push;
            return new Rect(at.x + (x - w * 0.5f) * size, at.y + (y - h * 0.5f) * size, w * size, h * size);
        }

        void TapPin(HearthCity.Place p)
        {
            bool someone = HearthCity.Here(p).Count > 0 || HearthCity.Asking(p).Count > 0;
            if (p.Plaza) { GameRoot.I.Navigate(ScreenId.Interact, "plaza"); return; }
            if (p.go == HearthCity.Go.Room || (!someone && p.go == HearthCity.Go.Court)) { CityPlaceScreen.Open(p.go); return; }   // with nobody to meet there, straight to the game
            if (someone || (p.open && (p.go == HearthCity.Go.None || p.go == HearthCity.Go.Shop))) { GameRoot.I.Navigate(ScreenId.CityPlace, p.id); return; }
            ShowNote(p);
        }

        // ---------- somebody to greet you ----------

        RectTransform welcome; HearthScene welcomePlayer;
        [AutoStaticsCleanup] static string greeted;   // he speaks on the first look of an hour, not every time you come back from a place

        /// <summary>Who comes to meet you: the pinned favourite, wherever he is, else the first by the fire (somebody with news comes first there).</summary>
        static CharacterData Greeter() { return HearthCity.Greeter(); }

        /// <summary>He stands at the foot of the map, big and close, with a word for you (Kyle, 1 Jan: the map had put everybody a step
        /// further away). Tap him to spend time or talk, without going anywhere first.</summary>
        void Welcome()
        {
            if (welcome != null) Object.Destroy(welcome.gameObject);
            welcome = null;
            var c = Greeter();
            if (c == null) return;
            var h = Game.Owned(c.id); int costume = h != null ? h.costume : 0;
            var portrait = c.GetPortrait(costume);
            var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
            const float size = 500f;
            welcome = UI.Node("Welcome", root);
            UI.Place(welcome, Vector2.zero, Vector2.zero, new Vector2(8, 0), new Vector2(size, size));   // his feet below the edge, the clock across him
            welcome.SetSiblingIndex(pinLayer.GetSiblingIndex() + 1);   // over the pins, under the buttons and the list
            var stand = UI.Fill(UI.Node("Stand", welcome));
            stand.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(Mathf.RoundToInt(size * 0.08f), 0);
            var art = cut != null ? HomeScreen.CutoutArt(stand, cut, c.GetTint(costume)) : UI.FadedArt(stand, portrait, c.GetTint(costume));
            UI.Fill(art.rectTransform);
            UI.Click(art, () => GreeterMenu(c)); TutorialCoach.Mark("hearth_greeter", welcome);
            if (HearthDay.SceneNow(c))
            {
                var tag = UI.Image(welcome, UI.BannerRed, UI.Pill, "New"); tag.raycastTarget = false; UI.Trim(tag, UI.GoldBright);
                UI.Place(tag.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-50, 128), new Vector2(138, 38));
                var tt = UI.Text(tag.transform, "New scene", 22, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); tt.raycastTarget = false; UI.Fill(tt.rectTransform, 6, 0, 6, 2);
            }
            string key = Game.Today + HearthCity.Hour + c.id;
            if (greeted == key) return;
            greeted = key;
            var bubble = UI.Image(welcome, new Color32(255, 248, 234, 240), UI.ParchmentTablet, "Bubble");
            UI.Place(bubble.rectTransform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(-70, -30), new Vector2(560, 132));
            UI.Trim(bubble, UI.Sandstone); UI.BubblePaper(bubble, 132); UI.NameTag(bubble, c.ShortName);
            string line = Birthdays.Greeting(c);
            var t = UI.Text(bubble.transform, line, 27, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft, true, FontStyle.Italic);
            UI.Fill(t.rectTransform, 42, 28, 42, 16);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 27;
            var go = bubble.gameObject;
            UI.Click(bubble, () => Object.Destroy(go), false);
            Voice.Speak(c, line, VoiceMood.Happy);
            Object.Destroy(go, 7f);
        }

        void GreeterMenu(CharacterData c)
        {
            if (welcomePlayer != null && welcomePlayer.Playing) return;
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, c.displayName);
            var news = HearthDay.For(c);
            UI.Size(UI.Button(m, "Spend time" + (news == HearthDay.News.Scene || news == HearthDay.News.Final ? "  (new)" : ""), () =>
            {
                GameRoot.I.CloseModal(); HearthDay.Looked(c);
                HearthScene.ShowInvites(c, () => LodgeCityScreen.InviteOptions(c.id), o => GameRoot.I.StartCoroutine(GreeterScene(c, o)), p => GameRoot.I.StartCoroutine(GreeterScene(c, p)));
            }, BtnStyle.Gold, 30), -1, 104);
            UI.Size(UI.Button(m, "Talk", () => { GameRoot.I.CloseModal(); GameRoot.I.Navigate(ScreenId.InteractRoom, c); }, BtnStyle.Dark, 30), -1, 104);
            bool pinned = HearthDay.Pinned(c);
            UI.Size(UI.Button(m, pinned ? "Let somebody else greet me" : "Always greet me", () => { GameRoot.I.CloseModal(); HearthDay.Pin(c, !pinned); BuildPins(); Welcome(); }, BtnStyle.Dark, 30), -1, 104);
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 260, 100);
        }

        System.Collections.IEnumerator GreeterScene(CharacterData c, LodgeCityScreen.InviteOption o)
        {
            if (welcomePlayer != null && welcomePlayer.Playing) yield break;
            var p = welcomePlayer = new HearthScene();
            var pair = o as LodgeCityScreen.PairOption;
            yield return pair != null ? p.PlayPair(c, pair) : p.Play(c, o);
            if (p.Finished && world != null && GameRoot.I.CurrentId == ScreenId.HearthMap) { BuildPins(); Welcome(); TodayPanel(); }
        }

        // ---------- the small card of a place with nobody in ----------

        void CloseNote() { if (notePanel != null) Object.Destroy(notePanel.gameObject); notePanel = null; }

        void ShowNote(HearthCity.Place p)
        {
            CloseNote();
            string text = p.go == HearthCity.Go.Farm ? "Plant, tend and harvest your plots." : p.go == HearthCity.Go.Kitchen ? "Cook dishes and feed your heroes." : HearthCity.Note(p);
            var helped = Favours.Helped(p.names); string word = null;   // the farm and the kitchen open from here: somebody you've helped has a word
            if (p.go != HearthCity.Go.None && helped.Count > 0) { int roll = HearthDay.Roll("city:" + p.id); var f = helped[roll % helped.Count]; var say = Favours.After(f.id); word = Favours.AskerName(f) + ": \u201C" + say[roll / 7 % say.Length] + "\u201D"; text += "\n" + word; }
            int lines = Mathf.Max(1, text.Split('\n').Length);
            var card = UI.Panel(root); card.raycastTarget = true;
            notePanel = card.rectTransform;
            float h = 214f + lines * 62f;
            UI.Place(notePanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(660, h));
            var t = UI.Text(notePanel, p.name, 34, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            t.rectTransform.anchorMin = new Vector2(0, 1); t.rectTransform.anchorMax = new Vector2(1, 1); t.rectTransform.pivot = new Vector2(0.5f, 1); t.rectTransform.offsetMin = new Vector2(30, -74); t.rectTransform.offsetMax = new Vector2(-30, -24);
            var b = UI.Text(notePanel, text, 27, UI.Ink, TextAnchor.MiddleCenter);
            UI.Fill(b.rectTransform, 40, 76, 40, 130);
            b.resizeTextForBestFit = true; b.resizeTextMinSize = 20; b.resizeTextMaxSize = 27;
            var row = UI.Node("Buttons", notePanel);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(580, 100));
            var hl = UI.HLayout(row, 16); hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            if (p.go != HearthCity.Go.None)
            {
                var go = p.go;
                UI.Size(UI.Button(row, go == HearthCity.Go.Farm ? "Open the farm" : "Open the kitchen", () => { CloseNote(); CityPlaceScreen.Open(go); }, BtnStyle.Gold, 28), 320, 100);
            }
            UI.Size(UI.Button(row, "Close", CloseNote, BtnStyle.Dark, 28), 200, 100);
            AudioManager.I.Sfx("choice");
        }

        // ---------- the screen's own buttons ----------

        Text clockText;

        static string ClockLine()
        {
            var t = HearthCity.Time;
            int h = HearthCity.Hour, m = HearthCity.TestHour >= 0 ? 0 : DateTime.Now.Minute;
            return t + " · " + (h % 12 == 0 ? 12 : h % 12) + ":" + m.ToString("00") + (h < 12 ? " AM" : " PM") + (HearthCity.TestHour >= 0 ? " (test)" : "");
        }

        void HearthHud()
        {
            var tabs = UI.Node("Tabs", root);
            UI.Place(tabs, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(760, 100));
            UI.VLayout(tabs, 0);
            Widgets.HeroTabs(tabs, 2);
            var plate = UI.Image(root, new Color(0.07f, 0.045f, 0.03f, 0.84f), UI.Pill, "Clock"); plate.raycastTarget = false;
            UI.Place(plate.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(36, 16), new Vector2(330, 100));
            var t = UI.Text(plate.transform, city.name, 32, UI.Gold, TextAnchor.LowerCenter, true, FontStyle.Bold);
            t.rectTransform.anchorMin = new Vector2(0, 0.44f); t.rectTransform.anchorMax = Vector2.one; t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            clockText = UI.Text(plate.transform, ClockLine(), 24, UI.Ink, TextAnchor.UpperCenter);
            clockText.rectTransform.anchorMin = Vector2.zero; clockText.rectTransform.anchorMax = new Vector2(1, 0.44f); clockText.rectTransform.offsetMin = clockText.rectTransform.offsetMax = Vector2.zero;
            var find = UI.Button(root, "Who's Where", FindPeople, BtnStyle.Gold, 30);
            UI.Place((RectTransform)find.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 16), new Vector2(270, 104));
            var left = Favours.Here().FindAll(f => HearthCity.AskedAt(f) != null);
            if (left.Count > 0)
            {
                var fav = UI.Button(root, "Somebody needs you", () => ShowFavour(left), BtnStyle.Dark, 26);
                UI.Place((RectTransform)fav.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-322, 16), new Vector2(330, 104));
            }
            // Test mode's own tools, for trying it out; without them everything is as the clock and the save say
            if (TestMode.On)
            {
                var test = UI.Button(root, "Test", BetaTools, BtnStyle.Dark, 24);
                UI.Place((RectTransform)test.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(382, 16), new Vector2(130, 100));
            }
            todayAt = UI.Node("Today", root); UI.Place(todayAt, Vector2.zero, Vector2.zero, new Vector2(TestMode.On ? 526 : 382, 16), new Vector2(TodayW * 3f + 24f, 100));
            TodayPanel();
            TutorialCoach.Mark("hearth_today", todayAt); TutorialCoach.Mark("hearth_find", find);
        }

        const float TodayW = 146f;
        RectTransform todayAt;

        /// <summary>What the day still has for you (Kyle, 1 Jan): the scene, the ball match and the heroes to find. Tap one to go there.</summary>
        void TodayPanel()
        {
            if (todayAt == null) return;
            UI.Clear(todayAt);
            var plate = UI.Image(todayAt, new Color(0.07f, 0.045f, 0.03f, 0.84f), UI.Pill, "Plate"); UI.Fill(plate.rectTransform);
            bool scene = !LodgeCityScreen.InviteSpentToday; int finds = HearthCity.FindsADay - HearthCity.FindsLeft;
            TodayPart(0, "Scene", scene ? "To do" : "Done", scene, () =>
            {
                var c = Game.OwnedCharacters().Find(x => HearthDay.SceneNow(x) && HearthCity.WhereIs(x) != null);
                if (c != null) GoTo(HearthCity.WhereIs(c)); else FindPeople();
            });
            TodayPart(1, "Ball match", Aetherweave.BallCourt.BondToday ? "To do" : "Done", Aetherweave.BallCourt.BondToday, () => GoTo(HearthCity.Get("court")));
            TodayPart(2, "Finds", finds + " of " + HearthCity.FindsADay, HearthCity.FindsLeft > 0, FindPeople);
        }

        void TodayPart(int i, string name, string state, bool waits, Action tap)
        {
            var hit = UI.Image(todayAt, new Color(0, 0, 0, 0.004f), UI.White, "Today_" + name); UI.Place(hit.rectTransform, Vector2.zero, Vector2.zero, new Vector2(12f + i * TodayW, 0), new Vector2(TodayW, 100));
            var n = UI.Text(hit.transform, name, 24, waits ? UI.Gold : UI.Mute, TextAnchor.LowerCenter, false, FontStyle.Bold); n.raycastTarget = false;
            n.rectTransform.anchorMin = new Vector2(0, 0.47f); n.rectTransform.anchorMax = Vector2.one; n.rectTransform.offsetMin = n.rectTransform.offsetMax = Vector2.zero;
            var s = UI.Text(hit.transform, state, 24, waits ? UI.Ink : UI.Mute, TextAnchor.UpperCenter); s.raycastTarget = false;
            s.rectTransform.anchorMin = Vector2.zero; s.rectTransform.anchorMax = new Vector2(1, 0.45f); s.rectTransform.offsetMin = s.rectTransform.offsetMax = Vector2.zero;
            UI.Click(hit, tap);
        }

        void BetaTools()
        {
            var m = GameRoot.I.Modal(820);
            GameRoot.ModalTitle(m, "Try the city map");
            GameRoot.ModalText(m, "Only in Test mode. A test hour gives no bond for finding heroes.", 22, UI.Mute);
            Transform row = null; int n = 0;
            Action<string, int> hour = (label, h) =>
            {
                if (n++ % 2 == 0) row = Widgets.Row(m, 100, 14);
                UI.Size(UI.Button(row, label, () => { GameRoot.I.CloseModal(); HearthCity.TestHour = h; }, BtnStyle.Dark, 28), 340, 100);
            };
            hour("Dawn, 6 AM", 6); hour("Day, 10 AM", 10); hour("Dusk, 6 PM", 18); hour("Night, 9 PM", 21); hour("The real hour", -1);
            UI.Size(UI.Button(m, YourRoom.TestVisit ? "Your room: nobody visits" : "Your room: somebody visits", () => { GameRoot.I.CloseModal(); YourRoom.TestVisit = !YourRoom.TestVisit; BuildPins(); Welcome(); }, BtnStyle.Dark, 28), -1, 100);
            UI.Size(UI.Button(m, RoomParty.Test ? "Your room: no party" : "Your room: a birthday party", () => { GameRoot.I.CloseModal(); RoomParty.TestParty(!RoomParty.Test); BuildPins(); Welcome(); }, BtnStyle.Dark, 28), -1, 100);
            var tales = Widgets.Row(m, 100, 14);
            UI.Size(UI.Button(tales, "Next story", () => { GameRoot.I.CloseModal(); Favours.TestDone = false; Favours.TestStep++; GameRoot.I.Navigate(ScreenId.HearthMap); }, BtnStyle.Dark, 28), 340, 100);
            UI.Size(UI.Button(tales, Favours.TestDone ? "Stories wait" : "All helped", () => { GameRoot.I.CloseModal(); Favours.TestDone = !Favours.TestDone; GameRoot.I.Navigate(ScreenId.HearthMap); }, BtnStyle.Dark, 28), 340, 100);
            var foot = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(foot, "Guide", () => { GameRoot.I.CloseModal(); if (TutorialCoach.I != null) TutorialCoach.I.Replay("hearth"); }, BtnStyle.Dark, 28), 260, 100);
            UI.Size(UI.Button(foot, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 260, 100);
        }

        int favourShown;
        /// <summary>Takes you to whoever asks a favour, one after the other.</summary>
        void ShowFavour(List<Favours.Favour> list)
        {
            var p = HearthCity.AskedAt(list[favourShown++ % list.Count]);
            if (p != null) GoTo(p);
        }

        void GoTo(HearthCity.Place p)
        {
            CloseFind(); CloseNote();
            var at = CityPoint(p.at);
            GlideTo(new Vector2(at.x, at.z), Mathf.Max(viewS, 1f));
            lit = p.id; litUntil = Time.unscaledTime + 3.5f;
            AudioManager.I.Sfx("choice");
        }

        // ---------- find people ----------

        void CloseFind() { if (findPanel != null) Object.Destroy(findPanel.gameObject); findPanel = null; }

        void FindPeople()
        {
            CloseFind(); CloseNote();
            var panel = UI.Panel(root, new Color32(28, 22, 18, 250)); panel.raycastTarget = true;
            findPanel = panel.rectTransform;
            findPanel.anchorMin = new Vector2(1, 0); findPanel.anchorMax = new Vector2(1, 1); findPanel.pivot = new Vector2(1, 0.5f);
            findPanel.offsetMin = new Vector2(-780, 8); findPanel.offsetMax = new Vector2(-8, -122);   // below the currencies
            var t = UI.Text(findPanel, "Who's Where", 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -22), new Vector2(420, 90));
            var close = UI.Button(findPanel, "Close", CloseFind, BtnStyle.Dark, 28);
            UI.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, -16), new Vector2(200, 100));
            var body = UI.Fill(UI.Node("Body", findPanel), 22, 124, 22, 20);
            var content = UI.Scroll(body, 10, 6);
            UI.AddScrollBar(content);
            var rows = new List<KeyValuePair<CharacterData, HearthCity.Place>>();
            foreach (var c in Game.OwnedCharacters()) rows.Add(new KeyValuePair<CharacterData, HearthCity.Place>(c, HearthCity.WhereIs(c)));
            var fresh = new HashSet<CharacterData>(); foreach (var r in rows) if (NewsOf(r.Key) != null) fresh.Add(r.Key);
            rows.Sort((a, b) => { int d = (fresh.Contains(a.Key) ? 0 : 1) - (fresh.Contains(b.Key) ? 0 : 1); if (d != 0) return d; d = (a.Value == null ? 1 : 0) - (b.Value == null ? 1 : 0); return d != 0 ? d : string.Compare(a.Key.ShortName, b.Key.ShortName, StringComparison.Ordinal); });
            foreach (var r in rows) FindRow(content, r.Key, r.Value);
        }

        /// <summary>What he has for you, for the list.</summary>
        static string NewsOf(CharacterData c)
        {
            if (Favours.Here().Exists(f => f.hero == Game.Card(c.id))) return "Needs you";
            return HearthDay.SceneNow(c) ? "New scene" : null;
        }

        void FindRow(Transform list, CharacterData c, HearthCity.Place p)
        {
            var row = UI.Image(list, p != null ? new Color32(58, 45, 28, 255) : new Color32(32, 26, 21, 255), UI.Pill, "Row_" + c.id);
            UI.Trim(row, p != null ? UI.Gold : UI.SandstoneDark); UI.Size(row, -1, 92);
            var holder = UI.Node("Face", row.transform); UI.Place(holder, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(76, 76));
            Face(holder, c, Vector2.zero, 76f, p == null).raycastTarget = false;
            var n = UI.Text(row.transform, c.ShortName, 28, UI.Parchment, TextAnchor.MiddleLeft, false, FontStyle.Bold); n.raycastTarget = false;
            UI.Place(n.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(102, 0), new Vector2(190, 60));
            n.resizeTextForBestFit = true; n.resizeTextMinSize = 18; n.resizeTextMaxSize = 28;
            string where;
            if (p != null) where = "Now: " + p.name;
            else
            {
                HeroCityHours.Entry e;
                where = HearthCity.Next(c.id, HearthCity.Hour, out e) ? Named(e) + ", " + HearthCity.When(c, e) : "About the city";
            }
            var w = UI.Text(row.transform, where, 24, p != null ? UI.GoldBright : UI.Mute, TextAnchor.MiddleLeft); w.raycastTarget = false;
            string mark = NewsOf(c);
            UI.Fill(w.rectTransform, 300, 4, mark != null ? 176 : 24, 4);
            if (mark != null)
            {
                var tag = UI.Image(row.transform, UI.BannerRed, UI.Pill, "New"); tag.raycastTarget = false; UI.Trim(tag, UI.GoldBright);
                UI.Place(tag.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(142, 40));
                var tt = UI.Text(tag.transform, mark, 22, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); tt.raycastTarget = false; UI.Fill(tt.rectTransform, 6, 0, 6, 2);
            }
            w.resizeTextForBestFit = true; w.resizeTextMinSize = 17; w.resizeTextMaxSize = 24;
            var to = p;
            if (to == null) { HeroCityHours.Entry e; if (HearthCity.Next(c.id, HearthCity.Hour, out e)) to = HearthCity.Named(e.place); }
            if (to != null) UI.Click(row, () => GoTo(to));
        }

        static string Named(HeroCityHours.Entry e) { var p = HearthCity.Named(e.place); return p != null ? p.name : e.place; }
    }
}
