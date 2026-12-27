using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Campaign menu 3D beta (owner, 21 Dec 2026): the war room. A candle-lit table; a parchment map unrolls across it
    /// as the camera rises above, and the land lifts out of the paper. Later steps put the stages on carved hexes and
    /// Tezca's jade game piece on the board. The Story screen since 27 Dec (owner); the old Campaign screen is its "Mission list" button.
    /// Owner's choices: one big map for all five chapters round Tonatitlan; a carved jade Tezca; unreached land
    /// inks itself in; the full unroll the first time each session, then a quick one.
    /// Step 1 (this file and CampaignMapArt): the room, the table, the unroll, the inked map, the camera.
    /// </summary>
    public partial class CampaignMapScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return Game.DB.CampaignMusic; } }

        /// <summary>A redraw (a stamina refill, mail and so on call RefreshScreen) would build a second room over the
        /// first; the war room keeps itself up to date, so nothing to do.</summary>
        public override void Rebuild() { }

        [AutoStaticsCleanup] static bool unrolledThisSession;   // the full unroll once a session, then the quick one

        // the parchment, in world units: it lies on the table top (y 0) centred on the origin, the long side along x
        const float MapW = 16f, MapH = 10f;

        GameObject world;
        Camera cam;
        Vector3 camPos; Quaternion camRot; float camFov, camNear, camFar; CameraClearFlags camClear; Color camBg; bool camOrtho;
        Light sceneLight; float sceneLightIntensity;
        RenderKit.SceneState renderState;
        ScriptableObject post;
        int quality;

        // the unroll: 0 = rolled up at the left edge, 1 = flat
        float unrollTime, unrollLen, landWave;
        bool unrolling;
        Button skipBtn;

        // the camera after the unroll: fixed above the parchment (the world slides and scales under it instead)
        readonly Vector3 look = new Vector3(0f, 0f, 0.2f);
        const float dist = 13.5f;
        const float Pitch = 62f;
        bool dragging; Vector2 dragLast, dragStart; float pinchLast, dragStartTime;

        public override void Build()
        {
            quality = Mathf.Clamp(Settings.LodgeQuality, 0, 2);
            if (Settings.BatterySaver) quality = Mathf.Min(quality, 1);
            GameRoot.I.SetBackdrop(false);   // the 3D room shows through
            BuildWorld();
            BuildHud();
            BuildBackToTezca();
            BuildBadges();
            BuildLoreButton();
            // the full unroll the first time this session (tap Skip to cut it short), then a quick one
            CampaignScreen.FromList = false;
            bool newPlayer = Tutorial.Active && Game.Save.cleared.Count == 0;   // the quick one too for a new player's first look (owner, 27 Dec)
            unrollLen = unrolledThisSession || newPlayer ? 0.55f : 2.8f;
            unrolledThisSession = true;
            unrollTime = 0f; unrolling = true;
            ApplyUnroll(0f); landWave = contactR; ApplyLand(landWave);
            AudioManager.I.Sfx("open");
        }

        public override void OnClose()
        {
            DestroyTiles();
            DestroyCity();
            DestroyTravel();
            if (world != null) { world.SetActive(false); Object.Destroy(world); }   // hidden at once: Destroy waits for the frame end, and a 3D screen opened in the same frame looks up the scene light
            world = null;
            if (revealTex != null && revealPhase != 5) Object.Destroy(revealTex);   // left before the reveal finished: it plays again next time
            if (post != null) Object.Destroy(post);
            if (cam != null)
            {
                cam.transform.position = camPos; cam.transform.rotation = camRot;
                cam.fieldOfView = camFov; cam.nearClipPlane = camNear; cam.farClipPlane = camFar;
                cam.clearFlags = camClear; cam.backgroundColor = camBg; cam.orthographic = camOrtho;
            }
            if (sceneLight != null) sceneLight.intensity = sceneLightIntensity;
            if (renderState != null) { renderState.Restore(); renderState = null; }
            if (GameRoot.I != null) GameRoot.I.SetBackdrop(true);
        }

        void BuildWorld()
        {
            world = new GameObject("WarRoom");
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("WarRoom Camera"); cg.transform.SetParent(world.transform, false); cam = cg.AddComponent<Camera>(); }
            camPos = cam.transform.position; camRot = cam.transform.rotation; camFov = cam.fieldOfView; camNear = cam.nearClipPlane; camFar = cam.farClipPlane;
            camClear = cam.clearFlags; camBg = cam.backgroundColor; camOrtho = cam.orthographic;
            cam.orthographic = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(14, 10, 8, 255);
            cam.fieldOfView = 42f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 120f;

            sceneLight = Object.FindAnyObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }
            renderState = RenderKit.SceneState.Capture(cam);
            RenderKit.CameraFX(cam, quality, false);
            // a dark room: warm candle light on the table, the walls lost in shadow
            RenderKit.SetAmbient(new Color32(82, 64, 50, 255), new Color32(56, 42, 32, 255), new Color32(20, 14, 10, 255));   // owner screenshot: the map read too dark
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(14, 10, 8, 255);
            RenderSettings.fogStartDistance = 18f; RenderSettings.fogEndDistance = 40f;
            QualitySettings.pixelLightCount = quality >= 2 ? 6 : quality == 1 ? 4 : 2;
            post = RenderKit.PostFX(world.transform, new RenderKit.Grade { exposure = 0.35f, contrast = 14f, saturation = 4f, temperature = 12f, bloom = 0.7f, bloomThreshold = 0.9f, vignette = 0.34f }, quality);

            ReadProgress();   // which chapters are drawn and raised
            if (!previewAll && city == null) PrepareReveal();  // any chapter reached since the last visit inks itself in (not in the Test Mode preview: nothing is recorded)
            BuildRoom();
            BuildParchment();
            BuildWorldRoot();
            if (city != null) BuildCity();   // a city's own map (CampaignCityMap): its plan and buildings instead of the world's land
            else BuildTiles();
            BuildBoard();
            if (city == null) { BuildHarbours(); BuildFindsAndSpots(); }
            StartView();
            UpdateCamera(0f);
        }

        // =====================================================================
        // the screen's own buttons
        // =====================================================================

        void BuildHud()
        {
            var back = UI.Button(root, "‹ Home", Leave, BtnStyle.Dark, 30);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(230, 100));
            TutorialCoach.Mark("map_home", back);
            if (city != null)
            {
                var world = UI.Button(root, "World map", () => LeaveCity(false), BtnStyle.Dark, 28);
                UI.Place(world.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 24), new Vector2(260, 100));
            }
            // the mission list and the events, always in reach (owner, 27 Dec)
            var missions = UI.Button(root, "Mission list", CampaignScreen.OpenList, BtnStyle.Dark, 30);
            UI.Place(missions.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(290, 100));
            var ev = UI.Button(root, "Events", () => GameRoot.I.Navigate(ScreenId.Events), BtnStyle.Banner, 30);
            UI.Place(ev.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-328, -20), new Vector2(230, 100));
            var evText = ev.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (evText != null) evText.color = UI.Parchment;   // light on the red banner
            Unlocks.Badge(ev, Feature.Events);
            var title = UI.Text(root, city != null ? city.name : "World map", 30, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(560, 60));
            UI.Shadow(title, 2);
            skipBtn = UI.Button(root, "Skip ›", () => { unrollTime = unrollLen; }, BtnStyle.Dark, 26);
            UI.Place(skipBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 136), new Vector2(200, 100));
            // for testing the opening: roll it up and do it again
            if (TestMode.On)
            {
            var again = UI.Button(root, "Unroll again", () =>
            {
                unrollLen = 2.8f; unrollTime = 0f; unrolling = true; ApplyUnroll(0f);
                foreach (var g in groups) g.k = 0f;
                tokenShown = 0f; if (token != null) token.gameObject.SetActive(false); hops.Clear(); openAfterHops = -1;
                landWave = contactR; ApplyLand(landWave);
                skipBtn.gameObject.SetActive(true); AudioManager.I.Sfx("open");
            }, BtnStyle.Dark, 22);
            UI.Place(again.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(220, 100));
            }
            if (TestMode.On && city == null)
            {
                // testing only: forget the furthest chapter reached, so it inks itself in again
                var ink = UI.Button(root, "Test: ink in", () =>
                {
                    int open = OpenMask(), top = 0;
                    for (int c = 0; c < chapterOpen.Length; c++) if (chapterOpen[c]) top = c;
                    PlayerPrefs.SetInt(SeenKey, open & ~(1 << top)); PlayerPrefs.Save();
                    GameRoot.I.Navigate(ScreenId.CampaignMap3D);
                }, BtnStyle.Dark, 22);
                UI.Place(ink.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-260, 24), new Vector2(200, 100));
                // testing only: Tezca travels the next leg between chapters (walk, harbour, boat), one leg per tap
                var trip = UI.Button(root, "Test: journey", () => TestJourney(), BtnStyle.Dark, 22);
                UI.Place(trip.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-480, 24), new Vector2(210, 100));
                // testing only: put the hidden finds back on the map (their rewards can be found again)
                var refind = UI.Button(root, "Test: finds", () =>
                {
                    if (Game.Save.mapFinds != null) Game.Save.mapFinds.Clear();
                    Game.Commit();
                    GameRoot.I.Navigate(ScreenId.CampaignMap3D);
                }, BtnStyle.Dark, 22);
                UI.Place(refind.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-710, 24), new Vector2(200, 100));
                // testing only: the whole Act 1 map with stand-in stones for Chapters II to X (nothing is saved)
                var prevw = UI.Button(root, previewAll ? "Preview: off" : "Test: preview", TogglePreview, BtnStyle.Dark, 22);
                UI.Place(prevw.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-930, 24), new Vector2(210, 100));
            }
        }

        // =====================================================================
        // every frame
        // =====================================================================

        public override void Update()
        {
            if (world == null) return;
            if (LoadingScreen.Covering) return;   // its opening waits for the loading card to lift
            float dt = Time.unscaledDeltaTime;
            if (unrolling)
            {
                unrollTime += dt;
                float k = Mathf.Clamp01(unrollTime / unrollLen);
                // eases out like a heavy roll losing speed; the last stretch settles
                float e = 1f - Mathf.Pow(1f - k, 2.6f);
                ApplyUnroll(e);
                landWave = contactR; ApplyLand(landWave);
                UpdateView(dt);
                UpdateCamera(e);
                if (k >= 1f)
                {
                    unrolling = false;
                    if (skipBtn != null) skipBtn.gameObject.SetActive(false);
                    AudioManager.I.Sfx("page");
                }
            }
            else
            {
                // the land keeps rising for a moment after the paper lies flat, out to the far edge
                if (landWave < MapW * 0.5f + 3.4f) { landWave += dt * 6f; ApplyLand(landWave); }
                // a newly reached chapter inks itself in (it has the camera meanwhile)
                if (!UpdateReveal(dt, landWave >= MapW * 0.5f + 3.4f)) ReadInput(dt);
                UpdateView(dt);
                UpdateCamera(1f);
            }
            AnimateRoom(dt);
            AnimateMap(Time.unscaledTime);
            bool risen = !unrolling && landWave >= MapW * 0.5f + 3.4f && (revealPhase == 0 || revealPhase == 5);
            if (city != null) BeforeCityBoard(risen);
            UpdateBoard(dt, risen);   // the piece and labels wait for any reveal
            if (city != null) AfterCityBoard(dt);
        }

        /// <summary>The camera's path: low over the table edge by the rolled parchment, rising and swinging above
        /// the map as it opens; after that, the player's pan and zoom.</summary>
        void UpdateCamera(float open)
        {
            var endRot = Quaternion.Euler(Pitch, 0f, 0f);
            var endPos = look - endRot * Vector3.forward * dist;
            if (open >= 1f) { cam.transform.position = endPos; cam.transform.rotation = endRot; return; }
            var startLook = new Vector3(-MapW * 0.5f + 1.2f, 0.2f, 0f);
            var startPos = new Vector3(-MapW * 0.5f - 2.6f, 2.2f, -6.5f);
            var startRot = Quaternion.LookRotation(startLook - startPos);
            float s = Mathf.SmoothStep(0f, 1f, open);
            // an arc, not a straight line: the camera lifts first, then settles over the middle
            var mid = Vector3.Lerp(startPos, endPos, s) + Vector3.up * Mathf.Sin(s * Mathf.PI) * 2.5f;
            cam.transform.position = mid;
            cam.transform.rotation = Quaternion.Slerp(startRot, endRot, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open * 1.15f)));
        }

        // =====================================================================
        // small helpers
        // =====================================================================

        GameObject Piece(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static Texture2D Tex(string name) { return Resources.Load<Texture2D>("Textures/Lodge3D/tex_" + name); }
        static Texture2D Nrm(string name) { return Resources.Load<Texture2D>("Textures/Lodge3D/nrm_" + name); }
    }
}
