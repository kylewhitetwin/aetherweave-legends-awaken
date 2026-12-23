using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The event map (beta), first built as Campaign menu 3D beta 2 (owner, 21 Dec 2026): the patolli board. Owner,
    /// later that day: it fits an event better, so it moved to the event's Story tab as "Event map beta" (beside the
    /// mission list), dressed for the festival (papel picado, lanterns, feathers, festival colours in the paint). A woven reed mat on a stone floor, lit by two
    /// braziers, with the cross-shaped board of patolli painted on it in red ochre and black. Owner's choices: the
    /// painted reed mat; chapters I-IV each own an arm of the cross (five squares out along one lane, the boss on the
    /// rounded tip, the other lane the way back) and the last chapter is the stepped pyramid in the centre; the same
    /// jade Tezca piece as the war room; the five patolli beans are thrown before each move, just for show (they land
    /// on the number of squares he moves, up to five, and never change where he goes).
    /// This file: the room, the painted mat, the camera and input. PatolliBoard.cs: the squares, the piece, the beans.
    /// </summary>
    public partial class PatolliScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return Game.DB.CampaignMusic; } }

        [AutoStaticsCleanup] static bool openedThisSession;   // the full descent once a session, then a quick one

        /// <summary>The event this map belongs to (owner, 21 Dec: moved from the Campaign to the event's missions as
        /// "Event map beta"; it still shows the campaign stages until its event plan is agreed).</summary>
        public readonly EventData Event;
        public PatolliScreen(EventData e) { Event = e; }

        /// <summary>Redrawing a 3D screen means opening it again (so the old room is cleaned up first), e.g. after a
        /// story mission played over it.</summary>
        public override void Rebuild() { GameRoot.I.Navigate(ScreenId.CampaignBoard3D, Event); }

        const float Sq = 0.9f;           // one painted square, in world units
        const float MatSize = 14.8f;     // the mat is square, centred on the origin
        const float MatTop = 0.03f;      // the mat's top face

        GameObject world;
        Camera cam;
        Vector3 camPos; Quaternion camRot; float camFov, camNear, camFar; CameraClearFlags camClear; Color camBg; bool camOrtho;
        Light sceneLight; float sceneLightIntensity;
        RenderKit.SceneState renderState;
        ScriptableObject post;
        int quality;

        // the opening: the camera comes down out of the dark over the mat
        float intro, introLen;
        bool introducing;
        Button skipBtn;

        Vector3 look = Vector3.zero;
        float dist = 13.8f;
        const float Pitch = 60f, MinDist = 5f, MaxDist = 15f;
        bool dragging; Vector2 dragLast, dragStart; float pinchLast, dragStartTime;

        public override void Build()
        {
            quality = Mathf.Clamp(Settings.LodgeQuality, 0, 2);
            if (Settings.BatterySaver) quality = Mathf.Min(quality, 1);
            GameRoot.I.SetBackdrop(false);
            BuildWorld();
            BuildHud();
            introLen = openedThisSession ? 0.6f : 2.6f;
            openedThisSession = true;
            intro = 0f; introducing = true;
            if (token != null) look = new Vector3(token.position.x * 0.5f, 0f, token.position.z * 0.5f);
            UpdateCamera(0f);
            AudioManager.I.Sfx("open");
        }

        public override void OnClose()
        {
            if (world != null) { world.SetActive(false); Object.Destroy(world); }   // hidden at once: Destroy waits for the frame end, and a 3D screen opened in the same frame looks up the scene light
            world = null;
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
            world = new GameObject("PatolliRoom");
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Patolli Camera"); cg.transform.SetParent(world.transform, false); cam = cg.AddComponent<Camera>(); }
            camPos = cam.transform.position; camRot = cam.transform.rotation; camFov = cam.fieldOfView; camNear = cam.nearClipPlane; camFar = cam.farClipPlane;
            camClear = cam.clearFlags; camBg = cam.backgroundColor; camOrtho = cam.orthographic;
            cam.orthographic = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(12, 9, 7, 255);
            cam.fieldOfView = 42f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 120f;

            sceneLight = Object.FindAnyObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }
            renderState = RenderKit.SceneState.Capture(cam);
            RenderKit.CameraFX(cam, quality, false);
            // a dark stone room: firelight on the mat, the floor fading into shadow
            RenderKit.SetAmbient(new Color32(78, 60, 46, 255), new Color32(52, 40, 30, 255), new Color32(18, 12, 9, 255));
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(12, 9, 7, 255);
            RenderSettings.fogStartDistance = 17f; RenderSettings.fogEndDistance = 38f;
            QualitySettings.pixelLightCount = quality >= 2 ? 4 : quality == 1 ? 3 : 2;
            post = RenderKit.PostFX(world.transform, new RenderKit.Grade { exposure = 0.32f, contrast = 14f, saturation = 6f, temperature = 14f, bloom = 0.8f, bloomThreshold = 0.9f, vignette = 0.38f }, quality);

            BuildRoom();
            BuildFestival();
            BuildBoard();
        }

        // =====================================================================
        // the screen's own buttons
        // =====================================================================

        void BuildHud()
        {
            var back = UI.Button(root, "‹ Event", () => { CampaignScreen.Return3D = ScreenId.Campaign; GameRoot.I.Navigate(ScreenId.Event, Event); }, BtnStyle.Dark, 26);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(230, 70));
            var title = UI.Text(root, "Event Map  ·  beta", 30, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(760, 60));
            UI.Shadow(title, 2);
            skipBtn = UI.Button(root, "Skip ›", () => { intro = introLen; }, BtnStyle.Dark, 26);
            UI.Place(skipBtn.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(170, 70));
        }

        // =====================================================================
        // every frame
        // =====================================================================

        public override void Update()
        {
            if (world == null) return;
            if (LoadingScreen.Covering) return;   // its opening waits for the loading card to lift
            float dt = Time.unscaledDeltaTime;
            if (introducing)
            {
                intro += dt;
                float k = Mathf.Clamp01(intro / introLen);
                UpdateCamera(1f - Mathf.Pow(1f - k, 2.4f));
                if (k >= 1f)
                {
                    introducing = false;
                    if (skipBtn != null) skipBtn.gameObject.SetActive(false);
                }
            }
            else
            {
                if (!Busy) ReadInput();
                UpdateCamera(1f);
            }
            AnimateRoom();
            AnimateFestival();
            UpdateBoard(dt, introducing ? Mathf.Clamp01(intro / introLen) : 1f);
        }

        /// <summary>The camera: from high above the mat, turned a little, it comes down and settles at the play angle;
        /// after that, the player's pan and zoom.</summary>
        void UpdateCamera(float open)
        {
            var endRot = Quaternion.Euler(Pitch, 0f, 0f);
            var endPos = look - endRot * Vector3.forward * dist;
            if (open >= 1f) { cam.transform.position = endPos; cam.transform.rotation = endRot; return; }
            var startRot = Quaternion.Euler(84f, 28f, 0f);
            var startPos = Vector3.zero - startRot * Vector3.forward * 27f;
            float s = Mathf.SmoothStep(0f, 1f, open);
            cam.transform.position = Vector3.Lerp(startPos, endPos, s);
            cam.transform.rotation = Quaternion.Slerp(startRot, endRot, s);
        }

        /// <summary>Drag to pan, pinch (or the mouse wheel) to zoom; a short tap picks a square.</summary>
        void ReadInput()
        {
            var es = EventSystem.current;
            if (GameRoot.I.ModalOpen) { dragging = false; return; }   // the stage card is up
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                float d = (a.position - b.position).magnitude;
                if (pinchLast > 0f) dist = Mathf.Clamp(dist * pinchLast / Mathf.Max(1f, d), MinDist, MaxDist);
                pinchLast = d; dragging = false;
                return;
            }
            pinchLast = 0f;
            bool down = Input.GetMouseButton(0);
            Vector2 p = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                bool overUi = es != null && (Input.touchCount > 0 ? es.IsPointerOverGameObject(Input.GetTouch(0).fingerId) : es.IsPointerOverGameObject());
                dragging = !overUi; dragLast = p; dragStart = p; dragStartTime = Time.unscaledTime;
            }
            if (dragging && down)
            {
                float worldPerPixel = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);
                var dlt = (p - dragLast) * worldPerPixel;
                look -= new Vector3(dlt.x, 0f, dlt.y * 1.15f);
                dragLast = p;
            }
            if (Input.GetMouseButtonUp(0) && dragging && (p - dragStart).magnitude < Screen.height * 0.02f && Time.unscaledTime - dragStartTime < 0.45f) TapAt(p);
            if (!down) dragging = false;
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) dist = Mathf.Clamp(dist * (1f - wheel * 0.1f), MinDist, MaxDist);
            // keep the view over the board; zoomed in, you can roam out to the tips of the arms
            float r = Mathf.Lerp(5.6f, 2.2f, Mathf.InverseLerp(MinDist, MaxDist, dist));
            look.x = Mathf.Clamp(look.x, -r, r);
            look.z = Mathf.Clamp(look.z, -r - 0.4f, r);
        }

        // =====================================================================
        // the room: stone floor, the mat, two braziers, a few pots
        // =====================================================================

        class Fire { public Transform flame, glow; public Light light; public float seed, baseI; public Material coals; }
        readonly List<Fire> fires = new List<Fire>();

        [AutoStaticsCleanup] static Texture2D matTex;
        [AutoStaticsCleanup] static int matTexQ = -1;

        void BuildRoom()
        {
            var t = world.transform;
            // the floor: worn stone paving
            var floorMat = RenderKit.Lit(Tex("stone_paving"), new Color32(132, 116, 98, 255), 0.18f);
            RenderKit.Bump(floorMat, Nrm("stone_paving"), 0.9f);
            var floor = Piece("Floor", Meshes.Box(44f, 0.5f, 44f, 2.4f), floorMat, t);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);

            // the mat: the painted top, and a bound edge of darker reed under it
            if (matTex == null || matTexQ != quality) { if (matTex != null) Object.Destroy(matTex); matTex = MatTexture(quality); matTexQ = quality; }
            var top = Piece("Mat", Meshes.FlatQuad(MatSize), RenderKit.Lit(matTex, Color.white, 0.08f), t);
            top.transform.position = new Vector3(0f, MatTop, 0f);
            var edge = Piece("MatEdge", Meshes.Box(MatSize + 0.12f, MatTop - 0.004f, MatSize + 0.12f, 1f), RenderKit.Lit(null, new Color32(112, 82, 50, 255), 0.1f), t);
            edge.transform.position = Vector3.zero;

            // a dim key light for the piece's shadow; the braziers do the rest
            var kg = new GameObject("Key"); kg.transform.SetParent(t, false);
            var key = kg.AddComponent<Light>(); key.type = LightType.Directional;
            key.color = new Color32(255, 214, 170, 255); key.intensity = 0.6f;
            kg.transform.rotation = Quaternion.Euler(56f, -32f, 0f);
            RenderKit.SunShadows(key, quality, Settings.BatterySaver, 0.7f);

            // two braziers, left and right of the mat
            var clay = RenderKit.Lit(null, new Color32(146, 80, 50, 255), 0.2f);
            var darkClay = RenderKit.Lit(null, new Color32(92, 50, 34, 255), 0.15f);
            var soft = UI.Soft != null ? UI.Soft.texture : null;
            var flameMat = RenderKit.Unlit(soft, new Color(1f, 0.62f, 0.24f, 0.95f), 3005);
            var coreMat = RenderKit.Unlit(soft, new Color(1f, 0.9f, 0.62f, 1f), 3006);
            var spots = new[] { new Vector3(-9.2f, 0f, 2.6f), new Vector3(9.2f, 0f, 2.6f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var at = spots[i];
                var stem = Piece("BrazierStem", Meshes.Cylinder(0.22f, 0.95f, 16, 1f), darkClay, t); stem.transform.position = at;
                var foot = Piece("BrazierFoot", Meshes.Cylinder(0.5f, 0.12f, 20, 1f), darkClay, t); foot.transform.position = at;
                var bowl = Piece("BrazierBowl", Meshes.Blob(0.8f, 18, 11 + i), clay, t);
                bowl.transform.position = at + Vector3.up * 1.15f; bowl.transform.localScale = new Vector3(1f, 0.42f, 1f);
                var rim = Piece("BrazierRim", Meshes.Cylinder(0.74f, 0.08f, 24, 1f), darkClay, t); rim.transform.position = at + Vector3.up * 1.36f;
                var coalMat = RenderKit.Lit(null, new Color32(40, 18, 10, 255), 0.3f);
                RenderKit.Emit(coalMat, new Color(1f, 0.32f, 0.08f) * 1.2f);
                var coals = Piece("Coals", Meshes.Blob(0.62f, 14, 3 + i), coalMat, t);
                coals.transform.position = at + Vector3.up * 1.38f; coals.transform.localScale = new Vector3(1f, 0.25f, 1f);
                var f = new Fire { seed = i * 5.1f, baseI = quality >= 1 ? 3.4f : 2.6f, coals = coalMat };
                var fp = at + Vector3.up * 1.55f;
                var fl = Piece("Flame", Meshes.Quad(1.0f, 1.7f, 0.65f), flameMat, t); fl.transform.position = fp; f.flame = fl.transform;
                var core = Piece("FlameCore", Meshes.Quad(0.46f, 0.8f, 0.3f), coreMat, fl.transform); core.transform.localPosition = new Vector3(0, -0.05f, -0.01f);
                var gl = Piece("Glow", Meshes.Quad(6f, 6f, 0f), RenderKit.Unlit(soft, new Color(1f, 0.55f, 0.2f, 0.2f), 3004), t);
                gl.transform.position = fp + Vector3.up * 0.4f; f.glow = gl.transform;
                var lg = new GameObject("FireLight"); lg.transform.SetParent(t, false); lg.transform.position = fp + Vector3.up * 0.8f;
                f.light = lg.AddComponent<Light>(); f.light.type = LightType.Point; f.light.color = new Color32(255, 152, 72, 255);
                f.light.range = 22f; f.light.intensity = f.baseI; f.light.shadows = LightShadows.None;
                fires.Add(f);
            }

            // clay pots by the far corners, and a cacao cup on the mat's edge
            var rng = new System.Random(41);
            var pots = new[] { new Vector4(8.3f, -5.6f, 0.62f, 0f), new Vector4(9.3f, -4.4f, 0.42f, 1f), new Vector4(-8.5f, -5.4f, 0.55f, 2f), new Vector4(-8.2f, 6.4f, 0.7f, 3f), new Vector4(8.6f, 6.6f, 0.5f, 4f) };
            foreach (var pv in pots)
            {
                var potMat = RenderKit.Lit(null, (int)pv.w % 2 == 0 ? new Color32(160, 92, 58, 255) : new Color32(120, 66, 44, 255), 0.25f);
                var pot = Piece("Pot", Meshes.Blob(pv.z, 16, 20 + (int)pv.w), potMat, t);
                pot.transform.position = new Vector3(pv.x, pv.z * 0.95f, pv.y); pot.transform.localScale = new Vector3(1f, 1.15f, 1f);
                var neck = Piece("PotNeck", Meshes.Cylinder(pv.z * 0.42f, pv.z * 0.5f, 16, 1f), potMat, t);
                neck.transform.position = new Vector3(pv.x, pv.z * 1.85f, pv.y);
                var band = Piece("PotBand", Meshes.Cylinder(pv.z * 0.99f, pv.z * 0.12f, 20, 1f), RenderKit.Lit(null, new Color32(34, 24, 20, 255), 0.2f), t);
                band.transform.position = new Vector3(pv.x, pv.z * 1.05f, pv.y);
            }
            var cup = Piece("CacaoCup", Meshes.Cylinder(0.26f, 0.3f, 18, 1f), RenderKit.Lit(null, new Color32(150, 84, 52, 255), 0.3f), t);
            cup.transform.position = new Vector3(6.3f, MatTop, 6.3f);
            var cacao = Piece("Cacao", Meshes.Disc(0.22f, 18, 1f), RenderKit.Lit(null, new Color32(66, 36, 22, 255), 0.7f), t);
            cacao.transform.position = new Vector3(6.3f, MatTop + 0.27f, 6.3f);
            // marigold petals scattered off the board, in the empty corners of the cross
            var petal = RenderKit.Lit(null, new Color32(244, 150, 34, 255), 0.2f);
            var petal2 = RenderKit.Lit(null, new Color32(226, 92, 28, 255), 0.2f);
            for (int i = 0; i < 46; i++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * 6.6f, z = ((float)rng.NextDouble() * 2f - 1f) * 6.6f;
                if (Mathf.Abs(x) < Sq * 1.6f || Mathf.Abs(z) < Sq * 1.6f) continue;   // never on the board
                var pg = Piece("Petal", Meshes.Disc(0.07f + (float)rng.NextDouble() * 0.04f, 8, 1f), i % 3 == 0 ? petal2 : petal, t);
                pg.transform.position = new Vector3(x, MatTop + 0.003f + i * 0.0002f, z);
                pg.transform.localScale = new Vector3(1f, 1f, 0.6f);
                pg.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            }
        }

        // =====================================================================
        // the festival dressing: papel picado on strings round three sides, paper lanterns, feathers on the mat
        // =====================================================================

        class Flag { public Transform t; public float seed; }
        readonly List<Flag> flags = new List<Flag>();
        readonly List<Transform> lanterns = new List<Transform>();
        [AutoStaticsCleanup] static Texture2D picadoTex;

        void BuildFestival()
        {
            var t = world.transform;
            if (picadoTex == null) picadoTex = PicadoTexture();
            Color[] cols = { new Color32(232, 44, 120, 255), new Color32(36, 178, 186, 255), new Color32(250, 170, 40, 255), new Color32(132, 70, 200, 255), new Color32(90, 200, 90, 255), new Color32(240, 80, 60, 255) };
            var mats = new Material[cols.Length];
            for (int i = 0; i < cols.Length; i++) mats[i] = RenderKit.Unlit(picadoTex, cols[i], 3000);
            var wood = RenderKit.Lit(Tex("wood_planks"), new Color32(110, 76, 50, 255), 0.2f);
            var cord = RenderKit.Lit(null, new Color32(60, 44, 32, 255), 0.1f);
            // posts at the corners beyond the mat; strings along the far side and both sides, sagging between
            float px = 8.6f, pzN = 8.2f, pzS = -8.0f, top = 2.6f;
            var posts = new[] { new Vector3(-px, 0f, pzN), new Vector3(px, 0f, pzN), new Vector3(-px, 0f, pzS), new Vector3(px, 0f, pzS) };
            foreach (var p in posts) { var g = Piece("Post", Meshes.Cylinder(0.09f, top + 0.15f, 10, 1f), wood, t); g.transform.position = p; }
            var runs = new[] { new[] { posts[0], posts[1] }, new[] { posts[0], posts[2] }, new[] { posts[1], posts[3] } };
            int n = 0;
            foreach (var run in runs)
            {
                var a = run[0] + Vector3.up * top; var b = run[1] + Vector3.up * top;
                float len = (b - a).magnitude;
                int count = Mathf.RoundToInt(len / 0.62f);
                var along = (b - a).normalized;
                // the string: short straight pieces following the sag
                Vector3 prev = a;
                for (int i = 1; i <= 16; i++)
                {
                    float k = i / 16f;
                    var p = Vector3.Lerp(a, b, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.55f;
                    var seg = Piece("Cord", Meshes.Cylinder(0.012f, (p - prev).magnitude, 5, 1f), cord, t);
                    seg.transform.position = prev; seg.transform.rotation = Quaternion.FromToRotation(Vector3.up, (p - prev).normalized);
                    prev = p;
                }
                for (int i = 1; i < count; i++)
                {
                    float k = i / (float)count;
                    var p = Vector3.Lerp(a, b, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.55f;
                    var holder = new GameObject("Flag"); holder.transform.SetParent(t, false);
                    holder.transform.position = p;
                    // flags hang facing into the room (the camera sees their faces at its angle)
                    holder.transform.rotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up));
                    var f = Piece("Picado", Meshes.Quad(0.5f, 0.62f, 1f), mats[n++ % mats.Length], holder.transform);
                    f.transform.localPosition = Vector3.zero;
                    flags.Add(new Flag { t = holder.transform, seed = n * 1.37f });
                }
            }
            // paper lanterns hanging at the far corners and over the sides
            var paper = RenderKit.Lit(null, new Color32(250, 150, 60, 255), 0.2f);
            RenderKit.Emit(paper, new Color(0.9f, 0.42f, 0.12f));
            var paper2 = RenderKit.Lit(null, new Color32(230, 60, 110, 255), 0.2f);
            RenderKit.Emit(paper2, new Color(0.8f, 0.16f, 0.32f));
            var spots = new[] { new Vector3(-px, 1.6f, pzN), new Vector3(px, 1.6f, pzN), new Vector3(-px, 1.6f, 0.2f), new Vector3(px, 1.6f, 0.2f), new Vector3(0f, 1.45f, pzN) };
            for (int i = 0; i < spots.Length; i++)
            {
                var holder = new GameObject("Lantern"); holder.transform.SetParent(t, false); holder.transform.position = spots[i] + Vector3.up * 0.9f;
                var body = Piece("Paper", Meshes.Blob(0.32f, 16, 50 + i), i % 2 == 0 ? paper : paper2, holder.transform);
                body.transform.localPosition = Vector3.down * 0.9f; body.transform.localScale = new Vector3(1f, 1.25f, 1f);
                var capTop = Piece("Cap", Meshes.Cylinder(0.14f, 0.06f, 12, 1f), cord, holder.transform); capTop.transform.localPosition = Vector3.down * 0.55f;
                var hang = Piece("Cord", Meshes.Cylinder(0.01f, 0.5f, 5, 1f), cord, holder.transform); hang.transform.localPosition = Vector3.down * 0.5f;
                lanterns.Add(holder.transform);
            }
            // quetzal feathers dropped on the mat's empty corners
            var rng = new System.Random(17);
            Color[] fc = { new Color32(40, 170, 110, 255), new Color32(30, 120, 150, 255), new Color32(220, 60, 60, 255), new Color32(236, 190, 70, 255) };
            for (int i = 0; i < 18; i++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * 6.4f, z = ((float)rng.NextDouble() * 2f - 1f) * 6.4f;
                if (Mathf.Abs(x) < Sq * 1.8f || Mathf.Abs(z) < Sq * 1.8f) continue;
                var fm = RenderKit.Lit(null, fc[i % fc.Length], 0.45f);
                float flen = 0.7f + (float)rng.NextDouble() * 0.4f;
                var fe = Piece("Feather", Meshes.Disc(0.08f, 14, 1f), fm, t);
                fe.transform.position = new Vector3(x, MatTop + 0.004f + i * 0.0003f, z);
                fe.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                fe.transform.localScale = new Vector3(1f, 1f, flen / 0.16f);
                var shaft = Piece("Shaft", Meshes.FlatQuad(0.012f, flen * 1.08f), cord, fe.transform);
                shaft.transform.localPosition = Vector3.up * 0.002f; shaft.transform.localScale = new Vector3(1f, 1f, 0.16f / flen);
            }
        }

        /// <summary>A sheet of papel picado: white tissue with a cut pattern (a border of holes, a flower in the
        /// middle, diamonds round it), alpha 0 where it is cut. Tinted per flag.</summary>
        static Texture2D PicadoTexture()
        {
            const int W = 80, H = 100;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    bool cut = false;
                    // scalloped bottom edge
                    if (v < 0.08f && Mathf.Abs(Mathf.Repeat(u * 6f, 1f) - 0.5f) > Mathf.Sqrt(Mathf.Max(0f, v / 0.08f)) * 0.5f) cut = true;
                    // a row of small holes along the top and bottom borders
                    float bu = Mathf.Repeat(u * 7f, 1f) - 0.5f;
                    if ((Mathf.Abs(v - 0.9f) < 0.03f || Mathf.Abs(v - 0.15f) < 0.03f) && Mathf.Abs(bu) < 0.18f) cut = true;
                    // the flower: petals round a centre
                    float cx = u - 0.5f, cy = (v - 0.52f) * 1.25f;
                    float r = Mathf.Sqrt(cx * cx + cy * cy), ang = Mathf.Atan2(cy, cx);
                    float petal = 0.2f + 0.08f * Mathf.Cos(ang * 6f);
                    if (r < petal && r > 0.07f && Mathf.Cos(ang * 6f) > 0.15f) cut = true;
                    if (r < 0.04f) cut = true;
                    // diamonds in the corners of the middle panel
                    foreach (var d in new[] { new Vector2(0.16f, 0.3f), new Vector2(0.84f, 0.3f), new Vector2(0.16f, 0.74f), new Vector2(0.84f, 0.74f) })
                        if (Mathf.Abs(u - d.x) * 1.4f + Mathf.Abs(v - d.y) < 0.06f) cut = true;
                    px[y * W + x] = cut ? new Color32(255, 255, 255, 0) : new Color32(255, 255, 255, 235);
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "PapelPicado", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        void AnimateFestival()
        {
            float time = Time.unscaledTime;
            for (int i = 0; i < flags.Count; i++)
            {
                var f = flags[i];
                float sway = Mathf.Sin(time * 1.7f + f.seed) * 9f + Mathf.Sin(time * 3.9f + f.seed * 2f) * 3f;
                if (f.t.childCount > 0) f.t.GetChild(0).localRotation = Quaternion.Euler(sway, 0f, 0f);
            }
            for (int i = 0; i < lanterns.Count; i++)
                lanterns[i].localRotation = Quaternion.Euler(Mathf.Sin(time * 1.1f + i) * 3f, 0f, Mathf.Cos(time * 0.9f + i * 1.7f) * 3f);
        }

        /// <summary>The fires flicker and face the camera; their light and coals breathe with them.</summary>
        void AnimateRoom()
        {
            float time = Time.unscaledTime;
            foreach (var f in fires)
            {
                float n = Mathf.PerlinNoise(time * 2.6f + f.seed, f.seed * 0.7f), n2 = Mathf.PerlinNoise(time * 6.9f + f.seed * 2f, 1.3f);
                if (f.light != null) f.light.intensity = f.baseI * (0.8f + n * 0.32f + n2 * 0.1f);
                if (f.flame != null)
                {
                    var to = cam.transform.position - f.flame.position; to.y = 0f;
                    if (to.sqrMagnitude > 0.001f) f.flame.rotation = Quaternion.LookRotation(-to.normalized);
                    f.flame.localScale = new Vector3(0.85f + n2 * 0.25f, 0.8f + n * 0.45f, 1f);
                }
                if (f.glow != null) f.glow.rotation = cam.transform.rotation;
                if (f.coals != null) RenderKit.Emit(f.coals, new Color(1f, 0.32f, 0.08f) * (0.9f + n * 0.6f));
            }
        }

        // =====================================================================
        // the mat: woven reed (a diagonal twill, like a petate) with the board painted on it
        // =====================================================================

        // the festival's colours: magenta lines, marigold on the mission lane, turquoise triangles, black details
        static readonly Color PaintRed = new Color32(178, 34, 90, 255);
        static readonly Color PaintBlack = new Color32(32, 24, 20, 255);
        static readonly Color PaintOchre = new Color32(240, 160, 44, 255);
        static readonly Color PaintTeal = new Color32(24, 128, 134, 255);

        static Texture2D MatTexture(int q)
        {
            int N = q >= 2 ? 1280 : q == 1 ? 1024 : 768;
            var px = new Color32[N * N];
            float pix = MatSize / N;
            var straw = new Color(0.80f, 0.69f, 0.47f);
            var binding = new Color(0.52f, 0.37f, 0.21f);
            const float w = 0.11f;   // one reed strand
            for (int py = 0; py < N; py++)
            {
                float z = (py + 0.5f) * pix - MatSize * 0.5f;
                for (int pxi = 0; pxi < N; pxi++)
                {
                    float x = (pxi + 0.5f) * pix - MatSize * 0.5f;
                    // --- the weave
                    float a = (x + z) * 0.7071f, b = (x - z) * 0.7071f;
                    int ia = Mathf.FloorToInt(a / w), ib = Mathf.FloorToInt(b / w);
                    float fa = a / w - ia, fb = b / w - ib;
                    int cell = (ia + ib) & 3;
                    bool aTop = cell < 2;                       // twill: each strand goes over two, under two
                    float across = aTop ? fb : fa;
                    int strand = aTop ? ib : ia;
                    float span = aTop ? (cell + fa) * 0.5f : (cell - 2 + fb) * 0.5f;   // 0..1 along the strand's visible stretch
                    float shade = 0.7f + 0.3f * Mathf.Sin(Mathf.PI * across);
                    shade *= 0.93f + 0.07f * Mathf.Sin(across * 30f + strand * 1.7f);
                    shade *= 0.74f + 0.26f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(span)), 0.4f);
                    if (across < 0.05f || across > 0.95f) shade *= 0.55f;
                    float tone = 0.88f + 0.16f * Hash(strand, aTop ? 3 : 7);
                    var c = straw * shade * tone;
                    c.g *= 0.98f + 0.04f * Hash(strand, 11);
                    // old stains and wear
                    float stain = Mathf.PerlinNoise(x * 0.28f + 13f, z * 0.28f + 5f);
                    c *= 0.9f + 0.14f * stain;
                    // --- the bound edge
                    float edge = MatSize * 0.5f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                    if (edge < 0.3f)
                    {
                        float along = Mathf.Abs(x) > Mathf.Abs(z) ? z : x;
                        float wrap = 0.72f + 0.28f * Mathf.Abs(Mathf.Sin(along * 26f));
                        c = binding * wrap * (0.9f + 0.1f * stain);
                    }
                    else
                    {
                        // --- the painted board
                        float alpha; Color paint;
                        PaintAt(x, z, pix, out paint, out alpha);
                        if (alpha > 0f)
                        {
                            float dry = 0.8f + 0.2f * Mathf.PerlinNoise(x * 9f, z * 9f);
                            c = Color.Lerp(c, paint * (0.62f + 0.42f * shade), Mathf.Clamp01(alpha * dry));
                        }
                    }
                    px[py * N + pxi] = new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), 255);
                }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "PatolliMat", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        static float Hash(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        /// <summary>The paint at a point of the mat: the cross (red ochre lines; the stage lane washed ochre; black
        /// "danger" triangles on the way back; the rounded tips washed red with a black ring), the black X under the
        /// centre, the chapter numerals at the tips and a red frame round the whole.</summary>
        static void PaintAt(float x, float z, float pix, out Color paint, out float alpha)
        {
            paint = PaintRed; alpha = 0f;
            float lw = 0.03f;
            float ax = Mathf.Abs(x), az = Mathf.Abs(z);
            // the frame: a red band in from the bound edge, and a row of black dots inside it
            float fe = MatSize * 0.5f - Mathf.Max(ax, az);
            if (fe > 0.32f && fe < 0.44f) { paint = PaintRed; alpha = Line(Mathf.Abs(fe - 0.38f), 0.06f, pix); if (alpha > 0f) return; }
            if (fe > 0.5f && fe < 0.66f)
            {
                float along = ax > az ? z : x;
                float d = new Vector2(fe - 0.58f, Mathf.Repeat(along, 0.42f) - 0.21f).magnitude;
                if (d < 0.07f) { paint = Mathf.Repeat(along, 0.84f) < 0.42f ? PaintTeal : PaintOchre; alpha = Line(d, 0.045f, pix); return; }
            }
            if (ax <= Sq && az <= Sq)
            {
                // the centre: outlined, crossed by a black X (the pyramid stands on it)
                float dl = Mathf.Min(Sq - ax, Sq - az);
                if (dl < lw * 2f) { paint = PaintRed; alpha = Line(dl, lw, pix); return; }
                float dx = Mathf.Abs(ax - az) * 0.7071f;
                paint = PaintBlack; alpha = Mathf.Max(Line(dx, lw * 1.4f, pix), 0.3f);
                return;
            }
            if (ax > Sq && az > Sq) return;   // the empty corners between the arms
            int arm = az > Sq ? (z < 0f ? 0 : 2) : (x > 0f ? 1 : 3);
            var dir = ArmDir(arm); var side = ArmSide(arm);
            float s = x * dir.x + z * dir.z, t = x * side.x + z * side.z;
            if (s <= Sq * 6f)
            {
                if (Mathf.Abs(t) > Sq + lw) return;
                // the lines: the long edges, the middle of the two lanes, the cross lines between squares
                float dLine = Mathf.Min(Mathf.Abs(Mathf.Abs(t) - Sq), Mathf.Abs(t));
                float sq = (s - Sq) / Sq;   // 0..5 along the arm
                dLine = Mathf.Min(dLine, Mathf.Abs(sq - Mathf.Round(sq)) * Sq);
                float lineA = Line(dLine, lw, pix);
                if (lineA > 0.01f) { paint = PaintRed; alpha = lineA; return; }
                int k = Mathf.Clamp(Mathf.FloorToInt(sq), 0, 4);
                float u = sq - k, v = Mathf.Abs(t) / Sq;   // within the square: u outward, v across from the middle
                if (t < 0f)
                {
                    // the stage lane: an ochre wash, a small black dot in the middle
                    float dd = new Vector2((u - 0.5f) * Sq, (v - 0.5f) * Sq).magnitude;
                    if (dd < 0.07f) { paint = PaintBlack; alpha = Line(dd, 0.045f, pix) * 0.85f; return; }
                    paint = PaintOchre; alpha = 0.32f;
                    return;
                }
                // the way back: black triangles on two squares, three red dots on one
                if (k == 1 || k == 3)
                {
                    float tu = (u - 0.18f) / 0.64f, tv = v - 0.5f;
                    if (tu >= 0f && tu <= 1f && Mathf.Abs(tv) <= 0.3f * (1f - tu)) { paint = PaintTeal; alpha = 0.85f; }
                    return;
                }
                if (k == 2)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float dd = new Vector2((u - 0.5f - i * 0.25f) * Sq, (v - 0.5f + i * 0.2f) * Sq).magnitude;
                        if (dd < 0.08f) { paint = PaintRed; alpha = Line(dd, 0.05f, pix) * 0.9f; return; }
                    }
                }
                return;
            }
            // the rounded tip (the chapter's boss): red wash, a black ring, the outline
            float r = new Vector2(s - Sq * 6f, t).magnitude;
            if (r <= Sq + lw)
            {
                float edgeA = Line(Mathf.Min(Mathf.Abs(r - Sq), s - Sq * 6f), lw, pix);   // the arc, and the straight edge where it meets the arm
                if (edgeA > 0.01f) { paint = PaintRed; alpha = edgeA; return; }
                float ring = Line(Mathf.Abs(r - Sq * 0.62f), lw * 1.2f, pix);
                if (ring > 0.01f) { paint = PaintBlack; alpha = ring; return; }
                paint = PaintRed; alpha = 0.42f;
                return;
            }
            // the chapter's numeral beyond the tip, standing as seen from that side of the board
            float g = NumeralAt(arm, s - Sq * 7.2f, t, pix);
            if (g > 0f) { paint = PaintBlack; alpha = g; }
        }

        /// <summary>A painted roman numeral I-IV: strokes along the arm, read from the arm's tip (s 0..0.5 down the glyph).</summary>
        static float NumeralAt(int arm, float s, float t, float pix)
        {
            const float H = 0.5f, sw = 0.045f;
            if (s < -0.1f || s > H + 0.1f) return 0f;
            float best = 9f;
            System.Func<float, float> bar = tt => Seg(s, t, 0f, tt, H, tt);
            switch (arm)
            {
                case 0: best = bar(0f); break;
                case 1: best = Mathf.Min(bar(-0.11f), bar(0.11f)); break;
                case 2: best = Mathf.Min(bar(-0.2f), Mathf.Min(bar(0f), bar(0.2f))); break;
                default:
                    best = Mathf.Min(bar(-0.2f), Mathf.Min(Seg(s, t, 0f, 0f, H, 0.12f), Seg(s, t, 0f, 0.24f, H, 0.12f)));
                    break;
            }
            return Line(best, sw, pix) * 0.9f;
        }

        static float Seg(float px, float py, float ax, float ay, float bx, float by)
        {
            var p = new Vector2(px, py); var a = new Vector2(ax, ay); var b = new Vector2(bx, by);
            var ab = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return (p - (a + ab * k)).magnitude;
        }

        /// <summary>How much paint a line of half-width hw leaves at distance d (soft over about a pixel).</summary>
        static float Line(float d, float hw, float pix)
        {
            return Mathf.Clamp01((hw + pix * 0.75f - d) / (pix * 1.5f));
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
