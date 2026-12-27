using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// 3D Lodge (Beta), stage 1: a first-person walk through the palace of Tonatitlan. It covers your room on the
    /// upper floor, the terrace, the two grand stairs and the palace courtyard (fountain, garden, great tree,
    /// training yard, oven, a market corner). The temple with its golden Sunwheel, the canals, the chinampas
    /// and the mountains are seen beyond the walls.
    /// Recruited heroes stand about as full-body standees that face you, breathe and wander a little; walk up
    /// to one and Talk opens a text box with his expressions and a button to his hero page.
    /// Built entirely from code (meshes, textures, light), like the 3D battle prototype, and given back on close.
    /// Phone: left thumb moves (a joystick appears where it lands), right thumb drags to look; a Run button.
    /// PC: WASD or arrows, drag with the mouse to look, Shift runs, Space jumps, E talks, Esc leaves.
    /// </summary>
    public partial class LodgeCityScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        /// <summary>A 3D screen keeps itself up to date: a redraw (RefreshScreen) would build a second world over the first.</summary>
        public override void Rebuild() { }
        // music is off in the 3D Lodge for now (the owner is adding district tracks); the ambience plays on its own
        public override MusicTrack Music { get { return MusicTrack.None; } }
        public override AudioClip MusicClip { get { return null; } }

        readonly CharacterData from;   // the hero whose lodge page opened this (you start next to him)
        public LodgeCityScreen(CharacterData from) { this.from = from; }

        // the world and what it borrowed from the scene (given back on close)
        GameObject world;
        Camera cam;
        Vector3 camPos; Quaternion camRot; float camFov, camNear, camFar; CameraClearFlags camClear; Color camBg; bool camOrtho;
        Light sceneLight; float sceneLightIntensity; int pixelLights = -1;
        Color ambient; bool fog; Color fogColor; FogMode fogMode; float fogStart, fogEnd;

        // the player
        CharacterController body;
        Transform player;
        float yaw, pitch, vy, bobT, bobAmt;
        bool running;
        Vector2 moveInput;
        const float Eye = 1.62f, WalkSpeed = 3.2f, RunSpeed = 6.2f, Gravity = -22f, JumpSpeed = 6.2f;

        // touch and mouse
        int moveFinger = -1, lookFinger = -1;
        Vector2 moveOrigin, lookLast, mouseLast;
        bool mouseLooking;
        RectTransform stickBase, stickKnob;

        // HUD
        RectTransform hud, talkHolder, controlsHolder;
        Button talkBtn; Text talkText;
        Text placeText, placeSub, clockText;
        CanvasGroup placeGroup;
        float placeShown = -10f;
        string currentPlace = "";
        Image runImg;

        // the time of day
        enum Tod { Dawn, Day, Dusk, Night }
        Tod tod;
        readonly List<Light> torches = new List<Light>();
        readonly List<Transform> flames = new List<Transform>();
        readonly List<Material> waters = new List<Material>();

        // heroes
        class Standee
        {
            public CharacterData c;
            public Transform root, card;
            public Vector3 home, target;
            public float seed, wait, radius, height, hop;
            public bool talking;
            // side profiles while he walks (default outfit only): the front art and the two sides, made the first time he walks
            public int wear, face;             // face: 0 front, -1 facing screen-left, 1 facing screen-right
            public float faceHold;
            public GameObject front, sideL, sideR;
            public bool sidesTried;
        }
        readonly List<Standee> standees = new List<Standee>();
        Standee near, talkingTo;

        // the talk box
        RectTransform talkBox;
        RawImage face;
        GameObject portraitHolder, namePlate;
        bool seatedInBoat;

        /// <summary>The nameplate shows for a speaker and hides for narration (the frame then holds the sun medallion; see Narrate).</summary>
        void ShowSpeakerFrame(bool on)
        {
            if (namePlate != null) namePlate.SetActive(on);
        }
        Text nameText, bodyText;
        Image emblemL, emblemR;
        Coroutine typing;
        int lastLine = -1;
        bool lineDone;

        public override void Build()
        {
            GameRoot.I.SetBackdrop(false);   // the 3D world shows through
            Open = this;   // for the editor's reachability check (LodgeCityAudit.cs)
            BuildWorld();
            BuildHud();
            Arrive();
        }

        public override void OnClose()
        {
            if (Open == this) Open = null;
            Pad.StopRumble();
            if (typing != null && GameRoot.I != null) GameRoot.I.StopCoroutine(typing);
            if (world != null) { world.SetActive(false); Object.Destroy(world); }   // hidden at once: Destroy waits for the frame end, and a 3D screen opened in the same frame looks up the scene light
            world = null;
            if (cam != null)
            {
                cam.transform.position = camPos; cam.transform.rotation = camRot;
                cam.fieldOfView = camFov; cam.nearClipPlane = camNear; cam.farClipPlane = camFar;
                cam.clearFlags = camClear; cam.backgroundColor = camBg; cam.orthographic = camOrtho;
            }
            if (sceneLight != null) sceneLight.intensity = sceneLightIntensity;
            if (pixelLights >= 0) QualitySettings.pixelLightCount = pixelLights;
            QualitySettings.shadowResolution = shadowRes;
            QualitySettings.shadows = shadowQ; QualitySettings.shadowDistance = shadowDist; QualitySettings.shadowCascades = shadowCasc;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog; RenderSettings.fogColor = fogColor; RenderSettings.fogMode = fogMode;
            RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
            if (renderState != null) { renderState.Restore(); renderState = null; }
            if (postProfile != null) { Object.Destroy(postProfile); postProfile = null; }
            if (skyCube != null) { Object.Destroy(skyCube); skyCube = null; }
            if (GameRoot.I != null) GameRoot.I.SetBackdrop(true);
        }

        RenderKit.SceneState renderState;
        ScriptableObject postProfile;
        Cubemap skyCube;

        public override void OnKey(KeyCode k)
        {
            if (k == KeyCode.Escape) { if (photo) ExitPhoto(); else if (talkingTo != null || talkCitizen != null) EndTalk(); else Leave(); }
        }

        void Leave()
        {
            if (from != null && Game.Owned(from.id) != null) GameRoot.I.Navigate(ScreenId.InteractRoom, from);
            else GameRoot.I.Navigate(ScreenId.Interact);
        }

        // =====================================================================
        // materials and pieces
        // =====================================================================

        static Shader UnlitShader { get { return RenderKit.SpriteShader; } }
        static Texture Soft { get { return UI.Soft != null ? UI.Soft.texture : null; } }

        /// <summary>A lit surface (URP Lit under URP, Legacy Diffuse otherwise; see RenderKit).</summary>
        static Material Lit(Texture tex, Color c) { return RenderKit.Lit(tex, c); }

        /// <summary>A lit natural surface with relief from its own texture (URP) and a little sheen.</summary>
        static Material Rough(Texture2D tex, Color c, float smooth, float bump)
        {
            var m = RenderKit.Lit(tex, c, smooth);
            RenderKit.Bump(m, RenderKit.NormalFrom(tex, 2.5f), bump);
            return m;
        }

        static Material Unlit(Texture tex, Color c, int queue) { return RenderKit.Unlit(tex, c, queue); }

        GameObject Piece(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>A solid box you can't walk through: x0..x1, y0..y1, z0..z1 in world units.</summary>
        GameObject Block(string name, Material mat, Transform parent, float x0, float x1, float y0, float y1, float z0, float z1, float uv = 2f, bool solid = true)
        {
            float w = x1 - x0, h = y1 - y0, d = z1 - z0;
            var go = Piece(name, BoxMesh(w, h, d, uv), mat, parent);
            go.transform.position = new Vector3((x0 + x1) * 0.5f, y0, (z0 + z1) * 0.5f);
            if (solid)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, h * 0.5f, 0); bc.size = new Vector3(w, h, d);
            }
            return go;
        }

        /// <summary>A round solid (a column, a basin, a trunk) with a convex collider.</summary>
        GameObject Round(string name, Material mat, Transform parent, Vector3 at, float r, float h, int seg = 20, float uv = 2f, bool solid = true)
        {
            var mesh = Meshes.Cylinder(r, h, seg, uv);
            var go = Piece(name, mesh, mat, parent);
            go.transform.position = at;
            if (solid) { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; mc.convex = true; }
            return go;
        }

        // =====================================================================
        // the world
        // =====================================================================

        Material mPaving;

        /// <summary>A lit surface: the artist's tex_<name> if present (shown in its own colours, tint used only as a gentle
        /// variation, tiled tileMetres per repeat), otherwise the code-made texture tinted to the palette.</summary>
        static Material Surface(string name, Texture fallback, Color tint, float tileMetres, Color? texTint = null, float smooth = 0.12f, float metal = 0f, float bump = 1f)
        {
            var tex = CityTex.Load(name);
            if (tex == null)
            {
                var f = RenderKit.Lit(fallback, tint, smooth, metal);
                RenderKit.Bump(f, RenderKit.NormalFrom(fallback as Texture2D, 2.5f), bump);
                return f;
            }
            var m = RenderKit.Lit(tex, texTint ?? Color.white, smooth, metal);
            RenderKit.Bump(m, CityTex.LoadNormal(name), bump);
            // the city's boxes map one repeat to 3 m on most surfaces (1 m on wood and trim): rescale to the spec's tile size
            float built = name == "wood_planks" || name == "fret_trim" ? 1f : 3f;
            m.mainTextureScale = new Vector2(built / tileMetres, built / tileMetres);
            return m;
        }

        Material mStone, mStoneDark, mFloor, mPlaster, mFrieze, mRed, mGold, mWood, mDirt, mSand, mLeaves, mBark, mGrass, mWater, mCloth, mTile;
        /// <summary>Still water for the fountain and pools (the lake's own material when URP is off).</summary>
        Material mPool;
        /// <summary>True when the water is URP's animated shader (then the extra ripple layer isn't needed).</summary>
        bool urpWater;

        void BuildWorld()
        {
            walkers.Clear(); citizenMats.Clear(); citizenRoot = null; nearCitizen = null; talkCitizen = null; folk.Clear(); folkDoors = null;
            world = new GameObject("Tonatitlan3D");
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("City Camera"); cg.transform.SetParent(world.transform, false); cam = cg.AddComponent<Camera>(); }
            camPos = cam.transform.position; camRot = cam.transform.rotation; camFov = cam.fieldOfView; camNear = cam.nearClipPlane; camFar = cam.farClipPlane;
            camClear = cam.clearFlags; camBg = cam.backgroundColor; camOrtho = cam.orthographic;
            cam.orthographic = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 64f; cam.nearClipPlane = 0.08f; cam.farClipPlane = 2300f;   // the lake reaches ~820 m out, the sky 1150 m; from Bram's yard (~500 m west) the far side of the sky is ~1650 m away
            renderState = RenderKit.SceneState.Capture(cam);
            sceneLight = Object.FindAnyObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }
            pixelLights = QualitySettings.pixelLightCount;
            shadowRes = QualitySettings.shadowResolution;
            shadowQ = QualitySettings.shadows; shadowDist = QualitySettings.shadowDistance; shadowCasc = QualitySettings.shadowCascades;
            ambient = RenderSettings.ambientLight;
            fog = RenderSettings.fog; fogColor = RenderSettings.fogColor; fogMode = RenderSettings.fogMode;
            fogStart = RenderSettings.fogStartDistance; fogEnd = RenderSettings.fogEndDistance;

            int hour = DateTime.Now.Hour;
            tod = hour >= 5 && hour < 8 ? Tod.Dawn : hour >= 8 && hour < 17 ? Tod.Day : hour >= 17 && hour < 20 ? Tod.Dusk : Tod.Night;

            // each surface takes the artist's texture from Resources/Textures/Lodge3D/tex_<name>.png when it's there
            // (in its own colours, tiled at the spec's size), else the code-made texture tinted to the palette
            // URP: each surface also gets a sheen (smoothness), relief (a normal map) and gold its metal
            mStone = Surface("stone_block_wall", CityTex.Stone(), new Color(0.92f, 0.82f, 0.68f), 4f, null, 0.12f, 0f, 1.1f);
            mStoneDark = Surface("temple_stone_dark", CityTex.Stone(), new Color(0.62f, 0.54f, 0.46f), 4f, null, 0.1f, 0f, 1.2f);
            mFloor = Surface("plaza_stone", CityTex.Flagstone(), new Color(0.9f, 0.8f, 0.66f), 4f, null, 0.22f, 0f, 0.9f);
            mPaving = Surface("stone_paving", CityTex.Flagstone(), new Color(0.9f, 0.8f, 0.66f), 4f, null, 0.18f, 0f, 1f);
            mTile = Surface("plaza_stone", CityTex.Flagstone(), new Color(0.78f, 0.6f, 0.46f), 4f, new Color(0.86f, 0.74f, 0.64f), 0.26f, 0f, 0.8f);
            mPlaster = Surface("plaster_wall", CityTex.Plaster(), new Color(0.96f, 0.88f, 0.74f), 4f, null, 0.06f, 0f, 0.6f);
            mFrieze = Surface("fret_trim", CityTex.Fret(), new Color(0.95f, 0.85f, 0.7f), 1f, null, 0.1f, 0f, 1.4f);
            mRed = Surface("roof_red", CityTex.Plaster(), new Color(0.66f, 0.16f, 0.12f), 4f, null, 0.24f, 0f, 0.7f);
            mGold = Surface("gold_leaf", CityTex.Plaster(), new Color(1f, 0.78f, 0.3f), 2f, null, 0.62f, 0.85f, 0.5f);
            mWood = Surface("wood_planks", CityTex.Wood(), new Color(0.72f, 0.5f, 0.34f), 2f, null, 0.2f, 0f, 1.2f);
            mCloth = Surface("banner_fabric_red", CityTex.Cloth(), Color.white, 2f, null, 0.03f, 0f, 0.5f);
            mDirt = Rough(ProtoTextures.Dirt(), new Color(0.7f, 0.56f, 0.42f), 0.04f, 1.2f);
            mSand = Rough(ProtoTextures.Sand(), new Color(0.95f, 0.85f, 0.68f), 0.06f, 0.8f);
            mLeaves = Rough(ProtoTextures.Leaves(), new Color(0.55f, 0.85f, 0.5f), 0.32f, 1f);
            mBark = Rough(ProtoTextures.Bark(), new Color(0.6f, 0.46f, 0.36f), 0.08f, 1.5f);
            mGrass = Rough(ProtoTextures.Grass(), new Color(0.62f, 0.86f, 0.5f), 0.1f, 0.9f);
            var lakeTex = CityTex.Load("water_lake");
            // URP: the animated water (flowing ripples, reflections, foam, depth); otherwise the painted tile, drifting
            mWater = RenderKit.Water(lakeTex ?? CityTex.Water(), C(62, 168, 160), C(12, 70, 88), new Vector2(0.05f, 0.16f), 7f, 0f, Settings.BatterySaver ? 0 : Quality);
            urpWater = mWater != null;
            if (urpWater)
            {
                mWater.SetFloat("_PatternStrength", lakeTex != null ? 0.32f : 0.14f);
                mPool = RenderKit.Water(lakeTex ?? CityTex.Water(), C(84, 186, 178), C(30, 104, 118), new Vector2(0.02f, 0.03f), 1.6f, 0.55f, Settings.BatterySaver ? 0 : Quality);
                mPool.SetFloat("_DepthFade", 0.9f); mPool.SetFloat("_FoamDist", 0.12f); mPool.SetFloat("_PatternStrength", 0.18f);
            }
            else
            {
                mWater = Unlit(lakeTex ?? CityTex.Water(), lakeTex != null ? new Color(Shade, Shade, Shade, 0.94f) : Dim(new Color(0.32f, 0.72f, 0.72f, 0.92f)), 2500);   // unlit, so dimmed by hand after dark
                mPool = mWater;
            }
            waters.Add(mWater);

            var root = world.transform;
            BuildLight(root);
            BuildSky(root);
            BuildCourtyard(root);
            BuildPalace(root);
            BuildRoom(root);
            BuildOllinRoom(root);
            BuildBeyond(root);
            BuildDecor(root);
            BuildBoards(root);
            BuildBarriers(root);
            BuildEventDressing(root);
            BuildPlayer(root);
            BuildSound();
            BuildStandees(root);
            BuildCitizens(root);
            PrepareHangouts();
            BuildLifeAmbient(root);
            BuildRealism(root);
            BuildWeather(root);
            BuildWeatherSound();
        }

        struct Look { public Color zenith, horizon, fog, ambient, sun, glow; public float sunInt, sunPitch, sunYaw, torch; }

        static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }

        Look LookNow()
        {
            var l = new Look();
            switch (tod)
            {
                case Tod.Dawn:
                    l.zenith = C(86, 110, 176); l.horizon = C(246, 196, 160); l.fog = C(230, 196, 176); l.ambient = C(122, 108, 110);
                    l.sun = C(255, 214, 178); l.sunInt = 0.85f; l.sunPitch = 14f; l.sunYaw = 80f; l.glow = C(255, 220, 170); l.torch = 0.7f;
                    break;
                case Tod.Day:
                    l.zenith = C(70, 130, 214); l.horizon = C(240, 224, 196); l.fog = C(226, 216, 196); l.ambient = C(124, 118, 108);
                    l.sun = C(255, 240, 214); l.sunInt = 0.95f; l.sunPitch = 52f; l.sunYaw = 150f; l.glow = C(255, 248, 220); l.torch = 0.35f;
                    break;
                case Tod.Dusk:
                    l.zenith = C(48, 56, 112); l.horizon = C(246, 156, 92); l.fog = C(200, 134, 104); l.ambient = C(100, 80, 82);
                    l.sun = C(255, 190, 132); l.sunInt = 0.85f; l.sunPitch = 10f; l.sunYaw = 200f; l.glow = C(255, 206, 130); l.torch = 1.4f;
                    break;
                default:
                    // night: dim blue moonlight, dark stone, and warm pools of light around the torches
                    l.zenith = C(8, 12, 34); l.horizon = C(30, 40, 78); l.fog = C(18, 24, 50); l.ambient = C(26, 30, 56);
                    l.sun = C(140, 166, 240); l.sunInt = 0.22f; l.sunPitch = 40f; l.sunYaw = 30f; l.glow = C(210, 224, 255); l.torch = 1.9f;
                    break;
            }
            return l;
        }

        Look look;

        ShadowQuality shadowQ; ShadowResolution shadowRes; float shadowDist; int shadowCasc;

        void BuildLight(Transform root)
        {
            look = LookNow();
            weather = WeatherToday();   // rain, a storm or morning mist (LodgeCityWeather)
            WeatherLook(ref look);
            var sunGo = new GameObject(tod == Tod.Night ? "Moon" : "Sun");
            sunGo.transform.SetParent(root, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = look.sun; sun.intensity = look.sunInt;
            sunGo.transform.rotation = Quaternion.Euler(look.sunPitch, look.sunYaw, 0f);
            // real shadows from the sun (or a faint moon), by Graphics quality: none on Low, hard and near on Medium,
            // soft and far on High (URP: up to 90 m in 4 cascades)
            RenderKit.SunShadows(sun, Quality, Settings.BatterySaver, tod == Tod.Night ? 0.45f : tod == Tod.Day ? 0.8f : 0.7f);
            if (RenderKit.Urp) sun.intensity = look.sunInt * (tod == Tod.Night ? 1.1f : 1.18f);   // a touch brighter for the tonemapper
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(root, false);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional; fill.color = Color.Lerp(look.zenith, Color.white, 0.4f); fill.intensity = tod == Tod.Night ? 0.08f : 0.3f;
            fillGo.transform.rotation = Quaternion.Euler(30f, look.sunYaw + 180f, 0f);
            RenderSettings.ambientLight = look.ambient;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = look.fog;
            RenderSettings.fogStartDistance = tod == Tod.Night ? 50f : 120f; RenderSettings.fogEndDistance = tod == Tod.Night ? 480f : 950f;   // the bigger world (Dec 20)
            WeatherFog();
            cam.backgroundColor = look.horizon;
            QualitySettings.pixelLightCount = Mathf.Max(pixelLights, Settings.BatterySaver ? 3 : 8);
            if (RenderKit.Urp)
            {
                // sky-blue light from above, the warm stone bouncing light up from below, and the sky (with the sun's
                // glow) reflected in polished stone, gold and the water
                var sky = Color.Lerp(look.ambient, look.zenith, 0.4f) * 1.15f;
                var ground = Color.Lerp(look.ambient, C(150, 110, 80), tod == Tod.Night ? 0.1f : 0.35f) * 0.7f;
                RenderKit.SetAmbient(sky, look.ambient, ground);
                var toSun = -(Quaternion.Euler(look.sunPitch, look.sunYaw, 0f) * Vector3.forward);
                skyCube = RenderKit.SkyCube(look.zenith, look.horizon, Color.Lerp(look.fog, C(70, 60, 50), 0.5f), toSun, look.glow * (tod == Tod.Night ? 0.35f : 1f));
                RenderKit.SetReflection(skyCube, tod == Tod.Night ? 0.6f : 1f);
            }
            int fx = Settings.BatterySaver ? 0 : Quality;
            RenderKit.CameraFX(cam, fx, true);
            postProfile = RenderKit.PostFX(root, GradeNow(), fx);
        }

        /// <summary>The colour grade for the time of day (URP post-processing): golden and warm at dawn and dusk,
        /// clear by day, cool with glowing torches at night.</summary>
        RenderKit.Grade GradeNow()
        {
            var g = new RenderKit.Grade();
            switch (tod)
            {
                case Tod.Dawn:
                    g.exposure = 0.12f; g.temperature = 9f; g.tint = 2f; g.saturation = 10f; g.contrast = 10f;
                    g.splitHighlights = new Color(0.62f, 0.52f, 0.44f); g.splitShadows = new Color(0.44f, 0.46f, 0.6f);
                    g.bloom = 0.7f; g.bloomThreshold = 0.9f; g.vignette = 0.24f;
                    break;
                case Tod.Day:
                    g.exposure = 0.1f; g.temperature = 4f; g.saturation = 10f; g.contrast = 12f;
                    g.splitHighlights = new Color(0.56f, 0.52f, 0.46f); g.splitShadows = new Color(0.46f, 0.49f, 0.56f);
                    g.bloom = 0.45f; g.bloomThreshold = 1f; g.vignette = 0.18f;
                    break;
                case Tod.Dusk:
                    // golden hour
                    g.exposure = 0.15f; g.temperature = 15f; g.tint = 3f; g.saturation = 14f; g.contrast = 14f;
                    g.splitHighlights = new Color(0.7f, 0.52f, 0.36f); g.splitShadows = new Color(0.4f, 0.42f, 0.62f); g.splitBalance = -10f;
                    g.bloom = 0.85f; g.bloomThreshold = 0.85f; g.vignette = 0.28f;
                    break;
                default:
                    g.exposure = 0.05f; g.temperature = -8f; g.saturation = -4f; g.contrast = 8f;
                    g.splitHighlights = new Color(0.62f, 0.5f, 0.38f); g.splitShadows = new Color(0.38f, 0.44f, 0.64f);
                    g.bloom = 1.1f; g.bloomThreshold = 0.78f; g.vignette = 0.32f;
                    break;
            }
            WeatherGrade(g);
            return g;
        }

        /// <summary>A sky dome with an equirectangular upper half mapped on: u round the horizon, v from the horizon (0) to
        /// the zenith (1), plus a skirt below the horizon at v 0. Seen from inside.</summary>
        static Mesh SkyDomeUV(float r, int seg, int rings)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j <= rings; j++)
            {
                float t = j / (float)rings, el = t * Mathf.PI * 0.5f;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    var p = new Vector3(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el)) * r + new Vector3(0f, -8f, 0f);
                    v.Add(p); n.Add(-p.normalized); uv.Add(new Vector2(1f - i / (float)seg, t));
                }
            }
            int row = seg + 1, sk = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                v.Add(new Vector3(Mathf.Cos(a) * r, -60f, Mathf.Sin(a) * r)); n.Add(Vector3.up); uv.Add(new Vector2(1f - i / (float)seg, 0f));
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a0 = j * row + i, a1 = (j + 1) * row + i, a2 = (j + 1) * row + i + 1, a3 = j * row + i + 1;
                    tri.Add(a0); tri.Add(a1); tri.Add(a2); tri.Add(a0); tri.Add(a2); tri.Add(a3);
                }
            for (int i = 0; i < seg; i++) { int a0 = sk + i, a1 = i, a2 = i + 1, a3 = sk + i + 1; tri.Add(a0); tri.Add(a1); tri.Add(a2); tri.Add(a0); tri.Add(a2); tri.Add(a3); }
            var m = new Mesh { name = "SkyDome" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds();
            return m;
        }

        void BuildSky(Transform root)
        {
            // a painted sky (owner's art pass, 20 Dec: the hand-painted skybox pack's upper halves, one per time of day) when
            // present, else the code gradient
            var skyTex = CityTex.Load(tod == Tod.Night ? "sky_pano_night" : tod == Tod.Dawn ? "sky_pano_dawn" : tod == Tod.Dusk ? "sky_pano_dusk" : "sky_pano_day");
            if (skyTex != null) { skyTex.wrapMode = TextureWrapMode.Repeat; Piece("Sky", SkyDomeUV(1150f, 64, 16), Unlit(skyTex, Color.white, 1000), root); }
            else Piece("Sky", Meshes.Dome(1150f, 40, 14, look.zenith, look.horizon), Unlit(null, Color.white, 1000), root);
            var dir = Quaternion.Euler(look.sunPitch, look.sunYaw, 0f) * Vector3.forward;
            var glowPos = -dir * 1050f;
            if (glowPos.y < 55f) glowPos.y = 55f;
            var g = Piece("SunGlow", Meshes.Quad(tod == Tod.Day ? 165f : 300f, tod == Tod.Day ? 165f : 300f, 0.5f), Unlit(Soft, new Color(look.glow.r, look.glow.g, look.glow.b, 0.85f), 1001), root);
            g.transform.position = glowPos; g.transform.rotation = Quaternion.LookRotation(glowPos);
            if (tod == Tod.Night)
            {
                var disc = Piece("MoonDisc", Meshes.Quad(44f, 44f, 0.5f), Unlit(UI.Circle != null ? UI.Circle.texture : null, C(236, 240, 255), 1002), root);
                disc.transform.position = glowPos * 0.98f; disc.transform.rotation = Quaternion.LookRotation(glowPos);
                if (skyTex == null) Piece("Stars", Meshes.Stars(1100f, 900, 5), Unlit(Soft, Color.white, 1001), root);   // the painted night sky has its own
            }
            // two rings of green peaks, hazier the farther they are (the painted panorama replaces the far ring later)
            Color haze = look.fog;
            // the painted panorama (pano_day / pano_night: a transparent-sky mountain band) replaces the far ring when delivered
            // (both code rings go: the near one would stand in front of the painting at almost its height)
            if (Panorama(root, look.fog)) return;
            Piece("FarPeaks", Meshes.Ridge(990f, 128, 110f, 330f, 31, Color.Lerp(C(70, 110, 96), haze, 0.55f), Color.Lerp(C(96, 140, 110), haze, 0.5f), Color.Lerp(C(150, 176, 150), haze, 0.45f), 0.15f, false, -55f), Unlit(null, Color.white, 1003), root);
            Piece("NearPeaks", Meshes.Ridge(770f, 128, 72f, 253f, 37, Color.Lerp(C(40, 84, 60), haze, 0.35f), Color.Lerp(C(56, 112, 70), haze, 0.3f), Color.Lerp(C(110, 150, 104), haze, 0.25f), 0.1f, false, -55f), Unlit(null, Color.white, 1004), root);
        }

        /// <summary>The painted mountain ring: an RGBA band wrapped once around the horizon on the inside of a cylinder,
        /// sky transparent so the game's own sky and day-night show through. pano_day serves dawn, day and dusk
        /// (tinted by the light), pano_night the night; with only one delivered it serves all four. False when none.</summary>
        bool Panorama(Transform root, Color fog)
        {
            var tex = tod == Tod.Night ? (CityTex.Load("pano_night") ?? CityTex.Load("pano_day")) : (CityTex.Load("pano_day") ?? CityTex.Load("pano_night"));
            if (tex == null) return false;
            const float R = 1050f, Bottom = -55f, H = 525f;   // a 4:1 band 2πR around: 380 m out, 190 m tall
            const int Seg = 96;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= Seg; i++)
            {
                float a = i / (float)Seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                v.Add(d * R + Vector3.up * Bottom); v.Add(d * R + Vector3.up * (Bottom + H));
                uv.Add(new Vector2(i / (float)Seg, 0.003f)); uv.Add(new Vector2(i / (float)Seg, 0.997f));
                if (i < Seg) { int b = i * 2; tri.Add(b); tri.Add(b + 1); tri.Add(b + 2); tri.Add(b + 2); tri.Add(b + 1); tri.Add(b + 3);
                               tri.Add(b); tri.Add(b + 2); tri.Add(b + 1); tri.Add(b + 2); tri.Add(b + 3); tri.Add(b + 1); }   // both sides
            }
            var mesh = new Mesh();
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
            Color tint = tod == Tod.Day || tod == Tod.Night ? Color.white : Color.Lerp(Color.white, fog, 0.35f);
            tex.wrapMode = TextureWrapMode.Repeat;
            Piece("Panorama", mesh, Unlit(tex, tint, 1003), root);
            return true;
        }

        // ---------- the courtyard: x -20..20, z -18..17, ground at y 0 ----------

        void BuildCourtyard(Transform root)
        {
            var yard = new GameObject("Courtyard").transform;
            yard.SetParent(root, false);
            // the paved floor (a little bigger than the walls) and a border of darker stone around the fountain
            Block("Floor", mFloor, yard, -24f, 24f, -0.4f, 0f, -22f, 36f, 3f);
            Piece("FountainRing", Meshes.Annulus(4.2f, 5.4f, 40, 2f), mTile, yard).transform.position = new Vector3(0, 0.01f, 0);

            // walls: east, west, and the south wall with a parapet in the middle looking out to the temple
            // the east wall opens onto the market (z -8..-4), the west wall onto the streets and canals (z -6..-2)
            Wall(yard, 20f, 21.2f, -19.2f, EastGate0, true);
            Wall(yard, 20f, 21.2f, EastGate1, 22f, true);
            Wall(yard, -21.2f, -20f, -19.2f, WestGate0, true);
            Wall(yard, -21.2f, -20f, WestGate1, 22f, true);
            SideGate(yard, 20.6f, EastGate0, EastGate1);
            SideGate(yard, -20.6f, WestGate0, WestGate1);
            Wall(yard, -21.2f, -5f, -19.2f, -18f, false);
            Wall(yard, 5f, 21.2f, -19.2f, -18f, false);
            // the south gate stands open onto the causeway to the temple; a carved lintel spans it
            Block("GateLintel", mFrieze, yard, -6.25f, 6.25f, 6.2f, 7.2f, -19.65f, -17.75f, 1f, false);   // a hair proud of the gateposts (their faces flickered together)
            // the gateposts either side, with braziers
            Block("GateL", mStone, yard, -6.2f, -5f, 0f, 7f, -19.6f, -17.8f, 2f);
            Block("GateR", mStone, yard, 5f, 6.2f, 0f, 7f, -19.6f, -17.8f, 2f);
            Brazier(yard, new Vector3(-5.6f, 7f, -18.7f), 0f);
            Brazier(yard, new Vector3(5.6f, 7f, -18.7f), 0f);

            // the fountain: a round basin, water, a column and a bowl that spills
            Round("Basin", mStone, yard, Vector3.zero, 3.4f, 0.75f, 32, 1.5f);
            Round("BasinLip", mFrieze, yard, new Vector3(0, 0.75f, 0), 3.5f, 0.12f, 32, 1f, false);
            var water = Piece("Water", Meshes.Disc(3.05f, 32, 2f), mPool, yard);
            water.transform.position = new Vector3(0, 0.66f, 0);
            Round("Column", mStone, yard, new Vector3(0, 0.6f, 0), 0.45f, 2.2f, 16, 1f);
            Round("Bowl", mGold, yard, new Vector3(0, 2.75f, 0), 1.15f, 0.28f, 24, 1f, false);
            var spill = Piece("Spill", Meshes.Disc(1.0f, 24, 2f), mPool, yard);
            spill.transform.position = new Vector3(0, 3.04f, 0);
            var mist = Piece("Mist", Meshes.Quad(3.4f, 2.6f, 0f), Unlit(Soft, new Color(0.8f, 0.95f, 1f, 0.22f), 2950), yard);
            mist.transform.position = new Vector3(0, 0.7f, 0);
            flames.Add(mist.transform);   // faces the camera like a flame

            // the garden (north-west): raised beds of earth, shrubs and flowers
            for (int i = 0; i < 3; i++)
            {
                float z0 = 4f + i * 3.6f;
                Block("Bed", mStoneDark, yard, -17f, -7f, 0f, 0.45f, z0, z0 + 2.4f, 1f);
                Block("Earth", mDirt, yard, -16.8f, -7.2f, 0.45f, 0.5f, z0 + 0.2f, z0 + 2.2f, 1f, false);
                for (int k = 0; k < 6; k++)
                {
                    var p = new Vector3(-16f + k * 1.6f + Random.Range(-0.3f, 0.3f), 0.5f, z0 + 1.2f + Random.Range(-0.5f, 0.5f));
                    if (k % 2 == 0) Plant(yard, p, 1.1f + (k % 3) * 0.2f, 40 + i * 7 + k);
                    else Flowers(yard, p, k + i * 3);
                }
            }

            // the great tree (north-east): a wide trunk and a crown of leaves
            Round("Trunk", mBark, yard, new Vector3(13f, 0, 9f), 1.0f, 6.5f, 16, 2f);
            Piece("Roots", Meshes.Disc(2.6f, 20, 2f), mDirt, yard).transform.position = new Vector3(13f, 0.02f, 9f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                var crown = Piece("Crown", Meshes.Rock(2.6f + (i % 2) * 0.6f, 70 + i, 0.3f), mLeaves, yard);
                crown.transform.position = new Vector3(13f + Mathf.Cos(a) * 2.6f, 6.4f + (i % 3) * 0.7f, 9f + Mathf.Sin(a) * 2.6f);
            }
            var top = Piece("CrownTop", Meshes.Rock(3.2f, 81, 0.3f), mLeaves, yard);
            top.transform.position = new Vector3(13f, 8.4f, 9f);
            // leafy fans round the crown's edge and on top, so it reads as leaves rather than one green lump
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f + 0.2f, r = 3.6f + (i % 3) * 0.6f;
                Plant(yard, new Vector3(13f + Mathf.Cos(a) * r, 5.2f + (i % 4) * 0.8f, 9f + Mathf.Sin(a) * r), 2.0f + (i % 2) * 0.5f, 200 + i);
            }
            for (int i = 0; i < 3; i++) Plant(yard, new Vector3(13f + (i - 1) * 1.6f, 9.6f, 9f + (i % 2) * 1.2f), 2.2f, 220 + i);

            // the training yard (south-west): a sand square, posts and a weapon rack
            Piece("Sand", Meshes.FlatQuad(10f, 8f), mSand, yard).transform.position = new Vector3(-12f, 0.02f, -11f);
            for (int i = 0; i < 3; i++)
            {
                float x = -15.5f + i * 3.5f;
                Round("Post", mWood, yard, new Vector3(x, 0, -14f), 0.22f, 1.9f, 10, 1f);
                Block("Arms", mWood, yard, x - 0.7f, x + 0.7f, 1.35f, 1.5f, -14.1f, -13.9f, 1f, false);
            }
            Block("Rack", mWood, yard, -18.5f, -17.8f, 0f, 1.8f, -13f, -9f, 1f);

            // the oven (east wall): a domed bread oven with a glowing mouth, and a bench
            var oven = Piece("Oven", Meshes.Rock(1.6f, 55, 0.05f), mPlaster, yard);
            oven.transform.position = new Vector3(18.2f, 0.8f, -1.5f);
            var oc = oven.AddComponent<BoxCollider>(); oc.center = Vector3.zero; oc.size = new Vector3(3f, 3f, 3f);
            var mouth = Piece("OvenGlow", Meshes.Quad(1.1f, 0.8f, 0f), Unlit(Soft, new Color(1f, 0.55f, 0.2f, 0.9f), 2990), yard);
            mouth.transform.position = new Vector3(16.6f, 0.3f, -1.5f); mouth.transform.rotation = Quaternion.Euler(0, 90, 0);
            Torch(yard, new Vector3(16.4f, 1.0f, -1.5f), 6f, 0.5f, 0f);
            Block("Bench", mWood, yard, 15.5f, 16.2f, 0f, 0.5f, 1.2f, 4.2f, 1f);

            // the south-east corner: a fruit stall and benches (the market itself is out through the east gate). A stall, not a
            // cart: no wheeled carts in the Canopy (owner, 26 Dec)
            Block("FruitStallLeg", mWood, yard, 16.3f, 16.5f, 0f, 1.2f, -15.7f, -14.5f, 1f);
            Block("FruitStallLeg", mWood, yard, 18.3f, 18.5f, 0f, 1.2f, -15.7f, -14.5f, 1f);
            Block("FruitStall", mWood, yard, 16.2f, 18.6f, 1.2f, 1.3f, -15.8f, -14.4f, 1f);
            for (int k = 0; k < 4; k++) { var fr = Piece("Fruit", Meshes.Rock(0.3f, 400 + k, 0.2f), Lit(null, k % 2 == 0 ? C(230, 120, 50) : C(240, 200, 70)), yard); fr.transform.position = new Vector3(16.6f + k * 0.55f, 1.4f, -15.1f); }
            Block("Bench", mWood, yard, 16.4f, 17.1f, 0f, 0.5f, -11.5f, -9f, 1f);

            // banners and torches along the walls
            for (int i = 0; i < 4; i++)
            {
                float z = -12f + i * 8f;
                if (!InGate(1, z)) Banner(yard, new Vector3(19.9f, 5.2f, z), -90f);
                if (!InGate(-1, z)) Banner(yard, new Vector3(-19.9f, 5.2f, z), 90f);
            }
            Brazier(yard, new Vector3(-8f, 0f, -16.5f), 1.2f);
            Brazier(yard, new Vector3(8f, 0f, -16.5f), 1.2f);
            Brazier(yard, new Vector3(-18.6f, 0f, 3.6f), 1.2f);
            Brazier(yard, new Vector3(9f, 0f, 14.5f), 1.2f);
            // stone benches around the fountain
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                var at = new Vector3(Mathf.Cos(a) * 6.4f, 0, Mathf.Sin(a) * 6.4f);
                var bench = Block("Seat", mStone, yard, at.x - 1.1f, at.x + 1.1f, 0f, 0.5f, at.z - 0.35f, at.z + 0.35f, 1f);
                bench.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, 0);
            }
        }

        const float EastGate0 = -8f, EastGate1 = -4f, WestGate0 = -6f, WestGate1 = -2f;
        static bool InGate(float side, float z) { return side > 0 ? z > EastGate0 - 0.8f && z < EastGate1 + 0.8f : z > WestGate0 - 0.8f && z < WestGate1 + 0.8f; }

        void SideGate(Transform root, float x, float z0, float z1)
        {
            Block("GatePost", mStone, root, x - 0.8f, x + 0.8f, 0f, 7f, z0 - 1f, z0, 2f);
            Block("GatePost", mStone, root, x - 0.8f, x + 0.8f, 0f, 7f, z1, z1 + 1f, 2f);
            Block("GateLintel", mFrieze, root, x - 0.8f, x + 0.8f, 6f, 7f, z0 - 1f, z1 + 1f, 1f, false);
            Brazier(root, new Vector3(x, 7f, z0 - 0.5f), 0f);
            Brazier(root, new Vector3(x, 7f, z1 + 0.5f), 0f);
        }

        void Wall(Transform root, float x0, float x1, float z0, float z1, bool side)
        {
            Block("Wall", mPlaster, root, x0, x1, 0f, 6f, z0, z1, 3f);
            Block("WallFoot", mStoneDark, root, x0 - 0.1f, x1 + 0.1f, 0f, 0.8f, z0 - 0.1f, z1 + 0.1f, 1.5f, false);
            Block("WallFret", mFrieze, root, x0 - 0.06f, x1 + 0.06f, 5.2f, 6.2f, z0 - 0.06f, z1 + 0.06f, 1f, false);
            // stepped merlons along the top
            float len = side ? z1 - z0 : x1 - x0;
            int n = Mathf.FloorToInt(len / 2.4f);
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n;
                if (side) { float z = Mathf.Lerp(z0, z1, t); Block("Merlon", mPlaster, root, x0, x1, 6.2f, 7f, z - 0.5f, z + 0.5f, 1f, false); }
                else { float x = Mathf.Lerp(x0, x1, t); Block("Merlon", mPlaster, root, x - 0.5f, x + 0.5f, 6.2f, 7f, z0, z1, 1f, false); }
            }
        }

        void Flowers(Transform root, Vector3 at, int seed)
        {
            Color[] cols = { C(240, 90, 120), C(255, 200, 70), C(250, 140, 60), C(200, 110, 230), C(255, 245, 235) };
            var col = cols[seed % cols.Length];
            for (int i = 0; i < 2; i++)
            {
                var f = Piece("Flowers", Meshes.Quad(0.9f, 0.6f, 0f), Unlit(Soft, Dim(col), 2400), root);
                f.transform.position = at + new Vector3(0, 0.25f, 0);
                f.transform.rotation = Quaternion.Euler(0, i * 90f + seed * 17f, 0);
            }
            Plant(root, at, 0.7f, 90 + seed);
        }

        void Stall(Transform root, Vector3 at, int i)
        {
            Block("Counter", mWood, root, at.x - 1.4f, at.x + 0.2f, 0f, 1.0f, at.z - 1.6f, at.z + 1.6f, 1f);
            for (int k = 0; k < 2; k++) Block("Pole", mWood, root, at.x - 1.5f, at.x - 1.3f, 0f, 2.6f, at.z + (k == 0 ? -1.7f : 1.5f), at.z + (k == 0 ? -1.5f : 1.7f), 1f);
            var awTex = CityTex.Load("awning_striped");
            var aw = Piece("Awning", Meshes.Box(2.4f, 0.08f, 3.6f, 1f), Lit(awTex ?? CityTex.Stripes(i), awTex != null && i % 3 != 0 ? (i % 3 == 1 ? new Color(0.75f, 0.95f, 1f) : new Color(1f, 0.9f, 0.7f)) : Color.white), root);
            aw.transform.position = at + new Vector3(-0.6f, 2.6f, 0);
            aw.transform.rotation = Quaternion.Euler(0, 0, -12f);
            // goods on the counter: little piles of colour
            Color[] goods = { C(230, 120, 60), C(240, 200, 80), C(120, 180, 90), C(180, 90, 160) };
            for (int k = 0; k < 3; k++)
            {
                var g = Piece("Goods", Meshes.Rock(0.28f, 120 + i * 5 + k, 0.2f), Lit(null, goods[(i + k) % goods.Length]), root);
                g.transform.position = at + new Vector3(-0.6f, 1.12f, -1f + k);
            }
            StallDetail(root, at, i);
        }

        Material bannerMat;

        /// <summary>The banners' cloth: the artist's woven fabric (one repeat across, 2.5 down the banner's length), else the code-made chevrons.</summary>
        Material BannerCloth()
        {
            if (bannerMat != null) return bannerMat;
            var t = CityTex.Load("banner_fabric_red");
            bannerMat = Lit(t ?? CityTex.Cloth(), Color.white);
            if (t != null) bannerMat.mainTextureScale = new Vector2(1f, 2.5f);
            return bannerMat;
        }

        /// <summary>A door you can't open, painted with the carved door (0–1 on one flat panel) when it's delivered,
        /// else a plain wooden slab. faceYaw turns the panel's face outward (0 faces -z).</summary>
        void Door(Transform root, Vector3 centreBottom, float w, float h, float faceYaw, float x0, float x1, float z0, float z1)
        {
            var t = CityTex.Load("door_wood_carved");
            if (t == null) { Block("Door", mWood, root, x0, x1, centreBottom.y, centreBottom.y + h, z0, z1, 1f, false); return; }
            if (doorMat == null) doorMat = Lit(t, Color.white);
            var d = Piece("Door", Meshes.Quad(w, h, 0f), doorMat, root);
            d.transform.position = centreBottom;
            d.transform.rotation = Quaternion.Euler(0, faceYaw, 0);
        }
        Material doorMat;

        void Banner(Transform root, Vector3 at, float yawDeg)
        {
            var b = Piece("Banner", Meshes.Quad(1.4f, 3.6f, 1f), BannerCloth(), root);
            b.transform.position = at; b.transform.rotation = Quaternion.Euler(0, yawDeg, 0);
            var rod = Piece("Rod", Meshes.Box(1.7f, 0.1f, 0.1f, 1f), mGold, root);
            rod.transform.position = at; rod.transform.rotation = Quaternion.Euler(0, yawDeg, 0);
        }

        void Brazier(Transform root, Vector3 at, float postH)
        {
            if (postH > 0f) Block("BrazierPost", mStoneDark, root, at.x - 0.28f, at.x + 0.28f, at.y, at.y + postH, at.z - 0.28f, at.z + 0.28f, 1f);
            // a round bowl, wider at the rim
            var bowl = Piece("Bowl", Meshes.Cone(0.3f, 0.5f, 0.34f, 14, 7, true), mGold, root);
            bowl.transform.position = at + new Vector3(0, postH, 0);
            var coals = Piece("Coals", Meshes.Disc(0.44f, 14, 1f), Unlit(Soft, new Color(1f, 0.45f, 0.15f, 0.9f), 2980), root);
            coals.transform.position = at + new Vector3(0, postH + 0.3f, 0);
            Torch(root, at + new Vector3(0, postH + 0.32f, 0), 9f, 0.8f, at.y);
        }

        /// <summary>A flame (a soft quad that faces you and flickers) with a warm point light.</summary>
        void Torch(Transform root, Vector3 top, float range, float size, float ground = float.NaN)
        {
            // a small flame with a bright core, a faint halo close around it, and (after dark) a warm pool on the ground
            var flame = Piece("Flame", Meshes.Quad(0.6f * size, 0.95f * size, 0f), Unlit(Soft, new Color(1f, 0.6f, 0.2f, 0.95f), 2990), root);
            flame.transform.position = top;
            flames.Add(flame.transform);
            var core = Piece("Core", Meshes.Quad(0.28f * size, 0.45f * size, 0f), Unlit(Soft, new Color(1f, 0.92f, 0.6f, 1f), 2991), root);
            core.transform.position = top + new Vector3(0, 0.05f, 0);
            flames.Add(core.transform);
            var halo = Piece("Halo", Meshes.Quad(1.3f * size, 1.3f * size, 0.5f), Unlit(Soft, new Color(1f, 0.55f, 0.2f, tod == Tod.Day ? 0.06f : 0.16f), 2989), root);
            halo.transform.position = top + new Vector3(0, 0.35f * size, 0);
            flames.Add(halo.transform);
            if (!float.IsNaN(ground) && tod != Tod.Day)
            {
                var pool = Piece("LightPool", Meshes.FlatQuad(range * 0.9f), Unlit(Soft, new Color(1f, 0.6f, 0.25f, tod == Tod.Night ? 0.22f : 0.12f), 2002), root);
                pool.transform.position = new Vector3(top.x, ground + 0.02f, top.z);
            }
            var lg = new GameObject("TorchLight");
            lg.transform.SetParent(root, false);
            lg.transform.position = top + new Vector3(0, 0.6f, 0);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.color = C(255, 150, 70); l.range = range; l.intensity = look.torch;
            torches.Add(l);
        }

        // ---------- the palace: north side, z 22..34; the terrace on columns at y 5, the grand stairs either side ----------

        const float Upper = 5f;   // the upper floor's height

        void BuildPalace(Transform root)
        {
            var pal = new GameObject("Palace").transform;
            pal.SetParent(root, false);
            // the ground floor mass and the upper floor either side of your room
            Block("GroundFloorW", mStone, pal, -24f, -9f, 0f, Upper, 22f, 36f, 3f);   // the middle is the throne hall (LodgeCityPlaces)
            Block("GroundFloorE", mStone, pal, 9f, 24f, 0f, Upper, 22f, 36f, 3f);
            Block("UpperWest", mPlaster, pal, -24f, -6.6f, Upper, 12f, 22f, 36f, 3f);
            // the upper floor east of your room, hollowed for Ollin's steward's room (owner, 26 Dec): x 7..13, z 23.2..32,
            // through the wall from yours, with a doorway between at z 27.9..29.3 (LodgeCityPersonal.BuildOllinRoom)
            Block("UpperEastFront", mPlaster, pal, 6.6f, 24f, Upper, 12f, 22f, OSz0, 3f);
            Block("UpperEastBack", mPlaster, pal, 6.6f, 24f, Upper, 12f, OSz1, 36f, 3f);
            Block("UpperEastEnd", mPlaster, pal, OSx1, 24f, Upper, 12f, OSz0, OSz1, 3f);
            Block("StewardCeiling", mPlaster, pal, 6.6f, OSx1, Upper + OSh, 12f, OSz0, OSz1, 3f);
            Block("StewardWallS", mPlaster, pal, 6.6f, OSx0, Upper, Upper + OSh, OSz0, 27.9f, 2f);
            Block("StewardWallN", mPlaster, pal, 6.6f, OSx0, Upper, Upper + OSh, 29.3f, OSz1, 2f);
            Block("StewardLintel", mPlaster, pal, 6.6f, OSx0, Upper + 2.7f, Upper + OSh, 27.9f, 29.3f, 1f);
            Block("UpperBack", mPlaster, pal, -6.6f, 6.6f, Upper, 12f, 32.6f, 36f, 3f);
            // the front wall of your room, with a doorway onto the terrace
            Block("FrontL", mPlaster, pal, -6.6f, -1.4f, Upper, 12f, 22f, 22.6f, 2f);
            Block("FrontR", mPlaster, pal, 1.4f, 6.6f, Upper, 12f, 22f, 22.6f, 2f);
            Block("Lintel", mPlaster, pal, -1.4f, 1.4f, Upper + 3.2f, 12f, 22f, 22.6f, 2f);
            Block("DoorFrame", mGold, pal, -1.6f, 1.6f, Upper + 3.2f, Upper + 3.5f, 21.9f, 22.05f, 1f, false);
            Block("RoomRoof", mWood, pal, -6.6f, 6.6f, 11.4f, 12f, 22f, 36f, 3f);   // seen from inside: a wooden ceiling
            // bands of carved fret and red along the facade, stepped crenellations on the roof
            Block("FretBand", mFrieze, pal, -24.05f, 24.05f, Upper - 1.0f, Upper, 21.94f, 22.0f, 1f, false);
            Block("RedBand", mRed, pal, -24.05f, 24.05f, 10.6f, 11.4f, 21.94f, 22.0f, 2f, false);
            Block("TopFret", mFrieze, pal, -24.05f, 24.05f, 11.4f, 12.2f, 21.9f, 22.0f, 1f, false);
            for (int i = 0; i < 16; i++)
            {
                float x = -22.5f + i * 3f;
                Block("Crest", mPlaster, pal, x - 0.7f, x + 0.7f, 12f, 13.2f, 22f, 23.2f, 1f, false);
                Block("CrestTop", mGold, pal, x - 0.3f, x + 0.3f, 13.2f, 13.6f, 22.3f, 22.9f, 1f, false);
            }
            // big banners on the facade
            Banner(pal, new Vector3(-14f, 10.4f, 21.9f), 180f);
            Banner(pal, new Vector3(14f, 10.4f, 21.9f), 180f);
            // ground floor: a colonnade under the terrace and a great door (closed, carved)
            Block("DoorGold", mGold, pal, -2.4f, 2.4f, 4.2f, 4.5f, 21.8f, 22f, 1f, false);

            // the terrace: a slab on columns, a balustrade along the front
            Block("Terrace", mStone, pal, -10f, 10f, Upper - 0.4f, Upper, 16.5f, 22f, 2f);
            Block("TerraceTiles", mTile, pal, -10f, 10f, Upper, Upper + 0.02f, 16.5f, 22f, 2f, false);
            for (int i = 0; i < 6; i++)
            {
                float x = -9.4f + i * 3.76f;
                Round("TerraceColumn", mStone, pal, new Vector3(x, 0, 17f), 0.38f, Upper - 0.4f, 14, 1.5f);
            }
            Block("Rail", mStone, pal, -10f, 10f, Upper, Upper + 1.05f, 16.5f, 16.85f, 1f);
            Block("RailCap", mGold, pal, -10.1f, 10.1f, Upper + 1.05f, Upper + 1.15f, 16.45f, 16.9f, 1f, false);
            Block("RailW", mStone, pal, -10f, -9.65f, Upper, Upper + 1.05f, 16.5f, 19f, 1f);
            Block("RailE", mStone, pal, 9.65f, 10f, Upper, Upper + 1.05f, 16.5f, 19f, 1f);
            Torch(pal, new Vector3(-9.8f, Upper + 1.3f, 16.7f), 8f, 0.6f, Upper);
            Torch(pal, new Vector3(9.8f, Upper + 1.3f, 16.7f), 8f, 0.6f, Upper);

            // the grand stairs: from the courtyard at x ±18 up to the terrace's ends at x ±10, along the facade
            for (int side = -1; side <= 1; side += 2)
            {
                const int steps = 20;
                for (int i = 0; i < steps; i++)
                {
                    float xa = side * (18f - i * 0.4f), xb = side * (18f - (i + 1) * 0.4f);
                    Block("Step", mStone, pal, Mathf.Min(xa, xb), Mathf.Max(xa, xb), 0f, (i + 1) * (Upper / steps), 19f, 22f, 1f);
                }
                // the outer balustrade of the stair, a sloping run of low blocks
                for (int i = 0; i < steps; i += 2)
                {
                    float xa = side * (18f - i * 0.4f), xb = side * (18f - (i + 2) * 0.4f);
                    float y = (i + 2) * (Upper / steps);
                    Block("StairRail", mStoneDark, pal, Mathf.Min(xa, xb), Mathf.Max(xa, xb), y, y + 0.9f, 18.75f, 19f, 1f);
                }
                Brazier(pal, new Vector3(side * 18.6f, 0f, 18.4f), 1.2f);
            }
        }

        // ---------- your room: upper floor, x -6..6, z 22.6..32.6 ----------

        void BuildRoom(Transform root)
        {
            var room = new GameObject("YourRoom").transform;
            room.SetParent(root, false);
            float y = Upper;
            Block("RoomFloor", Lit(CityTex.Wood(), new Color(0.78f, 0.56f, 0.38f)), room, -6f, 6f, y, y + 0.03f, 22.6f, 32.6f, 2f, false);
            // a red rug, the bed, a chest, a desk with a candle, a shelf of books, a wall hanging and a lantern
            var rug = Piece("Rug", Meshes.FlatQuad(5f, 4f), CityTex.Load("banner_fabric_red") != null ? mCloth : Lit(CityTex.Cloth(), Color.white), room);
            rug.transform.position = new Vector3(0, y + 0.05f, 26.6f);
            Block("BedFrame", mWood, room, -5.8f, -3.2f, y, y + 0.55f, 28.4f, 32.4f, 1f);
            Block("Blanket", CityTex.Load("banner_fabric_red") != null ? mCloth : Lit(CityTex.Cloth(), new Color(0.9f, 0.9f, 0.9f)), room, -5.7f, -3.3f, y + 0.55f, y + 0.75f, 28.5f, 31.4f, 1f, false);
            Block("Pillow", Lit(CityTex.Plaster(), new Color(0.98f, 0.94f, 0.86f)), room, -5.5f, -3.5f, y + 0.55f, y + 0.85f, 31.5f, 32.2f, 1f, false);
            Block("Headboard", mGold, room, -5.9f, -3.1f, y, y + 1.6f, 32.4f, 32.6f, 1f, false);
            Block("Chest", mWood, room, -5.2f, -3.8f, y, y + 0.7f, 27.3f, 28.2f, 1f);
            Block("ChestBand", mGold, room, -5.25f, -3.75f, y + 0.5f, y + 0.6f, 27.25f, 28.25f, 1f, false);
            Block("Desk", mWood, room, 3.4f, 5.8f, y, y + 0.85f, 29.8f, 31.4f, 1f);
            Block("Stool", mWood, room, 4.1f, 4.9f, y, y + 0.5f, 28.6f, 29.4f, 1f);
            Block("Book", mRed, room, 3.8f, 4.4f, y + 0.85f, y + 0.95f, 30.2f, 30.7f, 1f, false);
            Torch(room, new Vector3(5.3f, y + 1.0f, 30.9f), 7f, 0.35f);
            Block("Shelf", mWood, room, 5.6f, 6f, y + 0.2f, y + 2.6f, 24f, 27.6f, 1f);
            Color[] spines = { C(150, 40, 40), C(40, 90, 120), C(200, 150, 60), C(60, 110, 60), C(110, 60, 130) };
            var books = CityTex.Load("books");
            if (books != null)
                for (int r = 0; r < 3; r++)
                {
                    var row = Piece("Books", Meshes.Quad(3.4f, 0.6f, 0f), Lit(books, Color.white), room);
                    row.transform.position = new Vector3(5.58f, y + 0.27f + r * 0.8f, 25.8f);
                    row.transform.rotation = Quaternion.Euler(0, 90, 0);
                    row.GetComponent<Renderer>().material.mainTextureScale = new Vector2(2f, 1f);   // the shelf row tile repeats along
                }
            else
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 7; k++)
                    Block("Spine", Lit(null, spines[(r * 3 + k) % spines.Length]), room, 5.3f, 5.6f, y + 0.3f + r * 0.8f, y + 0.85f + r * 0.8f - (k % 3) * 0.05f, 24.2f + k * 0.48f, 24.6f + k * 0.48f, 1f, false);
            Banner(room, new Vector3(0, y + 4.6f, 32.5f), 180f);
            Torch(room, new Vector3(0, y + 5.4f, 27f), 12f, 0.5f);
            // a little loom for the Weaver, by the window side
            Block("LoomFrame", mWood, room, -5.8f, -5.6f, y, y + 2f, 23.6f, 25.8f, 1f);
            Block("LoomTop", mWood, room, -5.8f, -5.4f, y + 1.8f, y + 2f, 23.6f, 25.8f, 1f, false);
            var weave = Piece("Weave", Meshes.Quad(2f, 1.4f, 0f), Lit(CityTex.Cloth(), new Color(0.75f, 0.85f, 1f)), room);
            weave.transform.position = new Vector3(-5.55f, y + 0.4f, 24.7f); weave.transform.rotation = Quaternion.Euler(0, 90, 0);
            RoomKeepsakes(room, y);
        }


        /// <summary>
        /// Your room fills up as you play: a trophy for each campaign boss you've beaten (along the front wall, either side
        /// of the door), the costumes you've unlocked on a rack, and portraits of your favourite heroes over the desk.
        /// </summary>
        void RoomKeepsakes(Transform room, float y)
        {
            // boss trophies: a stone pedestal, a gold base and the boss's face on a little plaque, up to six
            var bosses = new List<EnemyData>();
            foreach (var st in Game.DB.stages)
            {
                if (st == null || !st.isBoss || !Game.Save.cleared.Contains(st.id)) continue;
                EnemyData boss = null;
                foreach (var w in st.waves) foreach (var e in w.enemies) if (e != null && (e.isBoss || boss == null)) boss = e;
                if (boss != null && boss.portrait != null && !bosses.Contains(boss)) bosses.Add(boss);
            }
            float[] tx = { -5.1f, -3.8f, -2.5f, 2.5f, 3.8f, 5.1f };
            for (int i = 0; i < tx.Length; i++)
            {
                Block("TrophyPlinth", mStone, room, tx[i] - 0.35f, tx[i] + 0.35f, y, y + 0.95f, 22.7f, 23.4f, 1f);
                if (i >= bosses.Count) continue;
                var b = bosses[bosses.Count - 1 - i];   // the latest first
                Block("TrophyBase", mGold, room, tx[i] - 0.3f, tx[i] + 0.3f, y + 0.95f, y + 1.05f, 22.8f, 23.3f, 1f, false);
                var mat = Unlit(b.portrait.texture, new Color(b.tint.r * 0.95f, b.tint.g * 0.95f, b.tint.b * 0.95f, 1f), 2465);
                var face = Piece("TrophyFace", Meshes.Card(0.58f, 0.58f, b.portrait, 0f, 0f), mat, room);
                face.transform.position = new Vector3(tx[i], y + 1.08f, 23.05f);
                face.transform.rotation = Quaternion.Euler(0, 180f, 0);   // facing into the room
                var frame = Piece("TrophyFrame", Meshes.Box(0.7f, 0.7f, 0.05f, 1f), mGold, room);
                frame.transform.position = new Vector3(tx[i], y + 1.02f, 23.12f);
            }

            // the costume rack: a bar on two posts between the shelf and the desk, with the costumes you've unlocked
            Block("RackPost", mWood, room, 2.1f, 2.25f, y, y + 2.1f, 27.1f, 27.25f, 1f);
            Block("RackPost", mWood, room, 5.35f, 5.5f, y, y + 2.1f, 27.1f, 27.25f, 1f);
            Block("RackBar", mGold, room, 2.1f, 5.5f, y + 2.0f, y + 2.08f, 27.12f, 27.22f, 1f, false);
            var looks = new List<KeyValuePair<CharacterData, int>>();
            foreach (var hs in Game.ActiveHeroes())   // one per card (shifts)
            {
                var c = Game.DB.Character(hs.id);
                if (c == null) continue;
                for (int k = 1; k < c.CostumeCount && looks.Count < 3; k++)
                    if (Game.CostumeOpen(c, k)) looks.Add(new KeyValuePair<CharacterData, int>(c, k));
            }
            for (int i = 0; i < 3; i++)
            {
                float x = 2.8f + i * 1.05f;
                var hanger = Piece("Hanger", Meshes.Box(0.7f, 0.05f, 0.05f, 1f), mWood, room);
                hanger.transform.position = new Vector3(x, y + 1.9f, 27.17f);
                if (i >= looks.Count) continue;
                // the costume itself hangs there: its full-body art at its own shape, hanging from the hanger
                var lc = looks[i].Key; int li = looks[i].Value;
                var body = lc.Body(li);
                bool full = body != null && lc.Costume(li).idFull != null;
                var spr = full ? body : lc.GetPortrait(li);
                if (spr == null) continue;
                float ch = full ? 1.75f : 1.1f, cw = full ? ch * spr.rect.width / Mathf.Max(1f, spr.rect.height) : 0.85f;
                var cm = Unlit(spr.texture, Dim(full ? Color.white : lc.GetTint(li)), 2466);
                var card = Piece("Costume", Meshes.Card(cw, ch, spr, 0f, 0f), cm, room);
                card.transform.position = new Vector3(x, y + 1.88f - ch, 27.1f);
            }

            // portraits of your favourite heroes (or those you're closest to) over the desk, in gold frames
            // the heroes you favourited on the Account screen (its five showcase slots); with none chosen, the three you're closest to
            var picks = new List<CharacterData>();
            foreach (var id in Game.Save.favorites) { if (string.IsNullOrEmpty(id)) continue; var c = Game.DB.Character(id); if (c != null && Game.Owned(id) != null && !picks.Contains(c) && picks.Count < 5) picks.Add(c); }
            if (picks.Count == 0)
            {
                var rest = new List<HeroSave>(Game.ActiveHeroes());
                rest.Sort((a, b) => b.bond != a.bond ? b.bond.CompareTo(a.bond) : b.bondPoints.CompareTo(a.bondPoints));
                foreach (var hs in rest) { var c = Game.DB.Character(hs.id); if (c != null && picks.Count < 3) picks.Add(c); }
            }
            // over the desk first, then over the bed
            var spots = new[] { new Vector2(1.7f, 2.2f), new Vector2(3.35f, 2.2f), new Vector2(5.0f, 2.2f), new Vector2(-3.3f, 2.6f), new Vector2(-4.95f, 2.6f) };
            for (int i = 0; i < picks.Count; i++)
            {
                float x = spots[i].x, py = y + spots[i].y;
                var frame = Piece("PortraitFrame", Meshes.Box(1.4f, 1.4f, 0.06f, 1f), mGold, room);
                frame.transform.position = new Vector3(x, py, 32.55f);
                var spr = picks[i].portrait;
                if (spr == null) continue;
                var pm = Unlit(spr.texture, Dim(Color.white), 2466);
                var pic = Piece("Portrait", Meshes.Card(1.2f, 1.2f, spr, 0f, 0f), pm, room);
                pic.transform.position = new Vector3(x, py + 0.1f, 32.5f);
            }
        }

        // ---------- beyond the walls: canals, the temple, the city, chinampas ----------

        /// <summary>True where the outer ring must stay clear: the temple island and causeway, the districts and the canoe route, the farm fields.</summary>
        static bool Blocked(Vector3 p, float pad)
        {
            if (Mathf.Abs(p.x) < 42f + pad && p.z < -30f + pad && p.z > -125f - pad) return true;
            if (Mathf.Abs(p.x) < 52f + pad && p.z > -36f - pad && p.z < 62f + pad) return true;
            if (Mathf.Abs(p.x) < 62f + pad && p.z > 28f - pad && p.z < 118f + pad) return true;   // the palace precinct and the canoe route round it
            if ((new Vector2(p.x, p.z) - new Vector2(ReynIsle.x, ReynIsle.z)).magnitude < 24f + pad) return true;   // Reyn's islet
            if (p.x < -30f && p.x > -62f && p.z < -16f && p.z > -46f) return true;                                  // and his canoe's way out
            if (Mathf.Abs(p.x) > 153f - pad) return true;   // the chinampas start at 153 (195 before the walls came in), beyond the city walls (20 Dec)
            if (p.x > 40f && p.z > -32f - pad && p.z < 8f + pad) return true;   // the canoe lane out to the fields
            if (p.x < -48f && p.z > -21f - pad && p.z < -10f + pad) return true;   // the West Causeway and the canoe beside it
            if (p.x > -156f && p.x < -40f && p.z > -146f && p.z < -22f) return true;   // the potters' quarter
            if (p.x > -156f && p.x < -54f && p.z > -12f && p.z < 156f) return true;    // the feather-workers' quarter
            if (p.x > 44f && p.x < 156f && p.z > -146f && p.z < -22f) return true;     // the stonemasons' quarter
            if (p.x > 56f && p.x < 156f && p.z > 2f && p.z < 170f) return true;        // the fishers' quarter and its dock
            float r = new Vector2(p.x, p.z).magnitude;
            return r < 46f || r > 100f;
        }

        void BuildBeyond(Transform root)
        {
            var far = new GameObject("Beyond").transform;
            far.SetParent(root, false);
            // water all around (the courtyard and the city stand on islands)
            var lake = Piece("Lake", Meshes.Disc(820f, 128, 6f, 10), mWater, far);
            lake.transform.position = new Vector3(0, -1.6f, 0);
            // the island under the palace (the courtyard floor sits on it)
            Block("Island", mStoneDark, far, -24f, 24f, -6f, -0.4f, -24f, 38f, 4f, false);
            BuildTemple(root);
            BuildMarket(root);
            BuildStreets(root);
            BuildDetail(root);
            BuildRooms(root);
            BuildPlaces(root);
            BuildPalaceGrounds(root);
            BuildReynCamp(root);
            BuildPipLoft(root);
            BuildHeraldHouse(root);   // Tzayul's bell loft on the temple plaza (owner-approved 23 Dec)
            BuildRenzoStall(root);   // the lamp, stool and bean baskets on Renzo's stall (owner-approved 23 Dec)
            BuildMarketGate(root);   // the market gate with Old Ixtli's picture (owner, 26 Dec)
            BuildDawnMural(root);   // Nilo's mural and scaffold on the temple's lowest tier (owner-approved 23 Dec)
            BuildMoonflowers(root);   // Lanu's ring of moonflowers in the palace garden, open after dark (owner-approved 23 Dec)
            BuildReedShallows(root);   // Pizo's reeds and fishing stones in the west canal by the pier (owner-approved 23 Dec)
            BuildRunnersConch(root);   // Tavi's runners' conch on the tavern roof (owner-approved 23 Dec; a conch, not a bell, owner 26 Dec)
            BuildBramYard(root);
            BuildLindenGarden(root);
            BuildQuarterSW(root);
            BuildQuarterNW(root);
            BuildQuarterSE(root);
            BuildQuarterNE(root);
            BuildWallsAndGates(root);
            BuildRingWest(root);
            BuildRingNorth(root);
            BuildRingEast(root);
            BuildRingSouth(root);
            BuildWesternMountain(root);

            // smaller pyramids and a ring of houses on islands around the palace
            // (the south-west pyramid is now the potters' quarter's own, LodgeCityQuarters)
            // (the south-east pyramid is now the stonemasons' quarter's own, LodgeCityQuarters)
            // (the north-east pyramid is now the fishers' quarter's own, LodgeCityQuarters)
            // (the north-west pyramid is now the feather-workers' quarter's own, LodgeCityQuarters)
            var rng = new System.Random(11);
            Color[] walls = { C(236, 214, 180), C(226, 196, 160), C(214, 180, 146), C(240, 222, 196) };
            var wallMats = new Material[walls.Length];
            var plasterTex = CityTex.Load("plaster_wall");
            for (int i = 0; i < walls.Length; i++) wallMats[i] = plasterTex != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[i], Color.white, 0.6f)) : Lit(CityTex.Plaster(), walls[i]);   // shared, to keep draw calls down
            // houses in little clusters round shared yards, fronts turned to the lake's middle
            var ring = new GameObject("RingHouses").transform;
            ring.SetParent(far, false);
            Vector2[] slots = { new Vector2(-7f, 0f), new Vector2(0f, -1f), new Vector2(7f, 0.5f), new Vector2(-4f, 9.5f), new Vector2(4.5f, 9f) };
            int clusters = Quality == 0 ? 14 : Quality == 1 ? 20 : 24, made = 0;
            for (int tries = 0; tries < 400 && made < clusters; tries++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 52f + (float)rng.NextDouble() * 40f;
                var c = new Vector3(Mathf.Cos(a) * r, -1.2f, Mathf.Sin(a) * r);
                if (Blocked(c, 9f)) continue;
                float yaw = Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg;   // fronts face the middle of the lake
                var rot = Quaternion.Euler(0, yaw, 0);
                int n = 3 + rng.Next(3), placed = 0;
                for (int k = 0; k < slots.Length && placed < n; k++)
                {
                    var p = c + rot * new Vector3(slots[k].x, 0f, slots[k].y);
                    if (Blocked(p, 4f)) continue;
                    float w = 4f + (float)rng.NextDouble() * 2.4f, d = 4.5f + (float)rng.NextDouble() * 3.5f, h = 3.2f + (float)rng.NextDouble() * 4f;
                    House(ring, far, p, yaw, w, d, h, wallMats[rng.Next(walls.Length)], 900 + made * 7 + k, Quality == 2 ? 2 : Quality == 1 ? 1 : 0, false, k >= 2);   // only the right-hand houses have room for a side stair
                    placed++;
                }
                if (placed == 0) continue;
                made++;
                // the cluster's islet: a paved yard with a stone kerb, and a potted plant in the middle up close
                var yard = new GameObject("Yard").transform;
                yard.SetParent(ring, false); yard.position = c; yard.rotation = rot;
                LBlock("Islet", mStone, yard, -11.5f, 11.5f, -0.9f, -0.02f, -5.2f, 18.5f, 3f);
                LBlock("YardPaving", mPaving, yard, -11.2f, 11.2f, -0.02f, 0f, -4.9f, 18.2f, 3f);
                if (Quality == 2) Pot(far, c + rot * new Vector3(0f, 0f, 5.2f), 300 + made);
            }
            Merge(ring);
            // chinampas: long green fields between canals, to the east and west, with rows of trees
            var field = Surface("grass_chinampa", ProtoTextures.Grass(), new Color(0.5f, 0.8f, 0.42f), 12f);   // the plot mosaic wants a big repeat (artist: 8-16 m)
            var crop = Surface("grass_chinampa", ProtoTextures.Grass(), new Color(0.72f, 0.86f, 0.4f), 12f, new Color(0.9f, 0.95f, 0.75f));
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                    {
                        if (side < 0 && col >= 1) continue;               // the west wall and shore came in (step 3): one column fits west
                        float x = side * (205f + col * 26f) + (side < 0 ? WestCut : -EastCut);   // outside the city walls (moved out 20 Dec; the west in again 42 m)
                        float z = -90f + row * 30f;
                        if (side < 0 && row == 2 && col == 0) continue;   // Linden's herb garden stands here (LodgeCityPersonal)
                        if (side < 0 && col >= 2) continue;               // the mainland's shore is at x -252 now (20 Dec): two columns fit west
                        Block("Chinampa", (row + col) % 3 == 0 ? crop : field, far, x - 10f, x + 10f, -1.8f, -1.2f, z - 11f, z + 11f, 4f, false);
                        if ((row + col) % 2 == 0)
                            for (int t = 0; t < 4; t++)
                            {
                                if (NatureTree(far, new Vector3(x - 9f, -1.2f, z - 9f + t * 6f), 300 + row * 9 + col + t, 4.2f)) continue;
                                var tree = Piece("Tree", Meshes.Rock(1.8f, 300 + row * 9 + col + t, 0.3f), mLeaves, far);
                                tree.transform.position = new Vector3(x - 9f, 1.2f, z - 9f + t * 6f);
                            }
                    }
        }


        // ---------- the temple: south across the causeway; four tiers, a stair you can climb, the Sunwheel room on top ----------

        const float TZ = -80f;           // the temple's centre
        const float TempleTop = 16f;     // the top platform's height
        readonly List<Renderer> shardLights = new List<Renderer>();

        void BuildTemple(Transform root)
        {
            var tem = new GameObject("Temple").transform;
            tem.SetParent(root, false);
            // the causeway from the courtyard gate, with low walls either side, and the temple plaza
            Block("Causeway", mPaving, tem, -4.6f, 4.6f, -6f, 0f, -46f, -22f, 3f);   // stops where the courtyard floor starts (the two flickered under the south gate)
            Block("CausewayWallW", mStoneDark, tem, -4.6f, -4.1f, 0f, 0.9f, -46f, -19.2f, 1f);
            Block("CausewayWallE", mStoneDark, tem, 4.1f, 4.6f, 0f, 0.9f, -46f, -19.2f, 1f);
            for (int i = 0; i < 4; i++) { float z = -24f - i * 6.5f; Torch(tem, new Vector3(-4.35f, 1.4f, z), 7f, 0.5f, 0f); Torch(tem, new Vector3(4.35f, 1.4f, z), 7f, 0.5f, 0f); }
            Block("Plaza", mPaving, tem, -36f, 36f, -6f, 0f, -114f, -46f, 3f);
            Block("PlazaEdge", mFrieze, tem, -36.2f, 36.2f, -0.3f, 0.05f, -46.3f, -46f, 1f, false);

            // four stepped tiers, each 4 m high, with a red band; their ledges can be walked from the stair
            float[] half = { 28f, 23f, 18f, 13f };
            for (int i = 0; i < 4; i++)
            {
                float h = half[i];
                Block("Tier", i % 2 == 0 ? mStone : mPlaster, tem, -h, h, i * 4f, (i + 1) * 4f, TZ - h, TZ + h, 3f);
                Block("TierBand", mRed, tem, -h - 0.1f, h + 0.1f, (i + 1) * 4f - 0.7f, (i + 1) * 4f - 0.02f, TZ - h - 0.1f, TZ + h + 0.1f, 2f, false);   // top just under the ledge floor (level with it, the two flickered)
                Block("TierFret", mFrieze, tem, -h - 0.06f, h + 0.06f, i * 4f + 2.5f, i * 4f + 3.25f, TZ - h - 0.06f, TZ + h + 0.06f, 0.75f, false);   // the fret runs round the upright panel, above the sloped base
            }
            // the grand stair up the north face: 65 steps of 0.25 m (the last level with the top), 8 m wide, with carved serpent
            // balustrades. It starts 0.3 m further out than the tiers' 0.3 m rhythm would put it, so each step meets a ledge
            // at the ledge's own height (it used to reach the first ledge 0.5 m short, more than you can step up)
            const int steps = 64;
            float z0 = TZ + 13f + steps * 0.3f + 0.3f;
            for (int i = 0; i <= steps; i++)
            {
                float za = z0 - i * 0.3f;
                Block("TempleStep", mStoneDark, tem, -4f, 4f, 0f, Mathf.Min((i + 1) * 0.25f, TempleTop), za - 0.3f, za, 1f);
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < steps; i += 4)
                {
                    if (i % 16 == 12 || (i % 16 == 0 && i > 0)) continue;   // 2.4 m gaps where the stair meets a ledge (4, 8 and 12 m), so you can step off onto it
                    float za = z0 - i * 0.3f;
                    Block("Balustrade", mStone, tem, side * 4f - 0.35f, side * 4f + 0.35f, 0f, (i + 4) * 0.25f + 0.8f, za - 1.2f, za, 1f);
                }
            // side steps in each gap (owner, 20 Dec: walking off the stair onto a ledge, you couldn't get back on). The ledge meets
            // the stair only at its front corner; beside the rest of the gap the stair stands up to 1 m above the ledge. So each
            // of those steps gets small steps down its side to the ledge, 0.25 m each, and you can climb back on anywhere in the gap
            for (int g = 12; g < steps; g += 16)
            {
                float L = (g / 16 + 1) * 4f;
                int iL = Mathf.RoundToInt(L / 0.25f) - 1;
                for (int i = iL + 1; i < g + 8; i++)
                {
                    float za = z0 - i * 0.3f, H = (i + 1) * 0.25f;
                    int n = Mathf.RoundToInt((H - L) / 0.25f);
                    for (int side = -1; side <= 1; side += 2)
                        for (int k = 1; k < n; k++)
                        {
                            float xa = 4f + (k - 1) * 0.4f, xb = 4f + k * 0.4f;
                            Block("TempleSideStep", mStoneDark, tem, side > 0 ? xa : -xb, side > 0 ? xb : -xa, L - 0.1f, H - k * 0.25f, za - 0.3f, za, 1f);
                        }
                }
            }
            // serpent heads at the foot of the stair (stylised: a carved block with a red tongue)
            for (int side = -1; side <= 1; side += 2)
            {
                Block("SerpentHead", mStone, tem, side * 4f - 0.6f, side * 4f + 0.6f, 0f, 1.4f, z0, z0 + 1.6f, 1f);
                Block("SerpentJaw", mFrieze, tem, side * 4f - 0.62f, side * 4f + 0.62f, 0.3f, 0.7f, z0 + 1.6f, z0 + 1.65f, 1f, false);
                Block("SerpentTongue", mRed, tem, side * 4f - 0.15f, side * 4f + 0.15f, 0.05f, 0.15f, z0 + 1.6f, z0 + 2.1f, 1f, false);
            }
            Brazier(tem, new Vector3(-6.5f, 0f, z0 - 1f), 1.2f);
            Brazier(tem, new Vector3(6.5f, 0f, z0 - 1f), 1.2f);
            // sun medallions set into the plaza either side of the stair (the strip in front is narrow, so one each side)
            var medal = CityTex.Load("plaza_medallion");
            if (medal != null)
                for (int side = -1; side <= 1; side += 2)
                {
                    var md = Piece("Medallion", Meshes.FlatQuad(5.2f), Unlit(medal, Dim(Color.white), 2001), tem);
                    md.transform.position = new Vector3(side * 22f, 0.02f, -49f);
                }

            // a temple door at the foot (beside the stair), a small chapel on the first ledge, an archive niche on the second
            Door(tem, new Vector3(8.5f, 0f, TZ + 28.06f), 3f, 3.2f, 180f, 7f, 10f, TZ + 27.95f, TZ + 28.05f);
            Block("DoorLintel", mGold, tem, 6.8f, 10.2f, 3.2f, 3.5f, TZ + 27.9f, TZ + 28.1f, 1f, false);
            Block("ChapelAltar", mStone, tem, 13f, 15f, 4f, 5f, TZ + 23.4f, TZ + 24.2f, 1f);
            Torch(tem, new Vector3(13.4f, 5.2f, TZ + 23.8f), 6f, 0.4f, 4f);
            Torch(tem, new Vector3(14.6f, 5.2f, TZ + 23.8f), 6f, 0.4f, 4f);
            Block("ScrollTable", mWood, tem, -12f, -10.4f, 8f, 8.85f, TZ + 18.6f, TZ + 19.6f, 1f);
            Block("ScrollRack", mWood, tem, -13.6f, -12.4f, 8f, 10.2f, TZ + 18.2f, TZ + 19.2f, 1f);
            for (int k = 0; k < 6; k++) Block("Scroll", Lit(CityTex.Plaster(), C(236, 220, 180)), tem, -13.5f, -12.5f, 8.3f + k * 0.32f, 8.5f + k * 0.32f, TZ + 18.1f, TZ + 18.3f, 1f, false);

            // the Sunwheel room: a round gold-walled room on the top platform, open to the north
            float y = TempleTop;
            Block("TopTiles", mTile, tem, -13f, 13f, y, y + 0.02f, TZ - 13f, TZ + 13f, 2f, false);
            const int segs = 22;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float deg = a * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, 90f)) < 22f) continue;   // the doorway faces north (toward the palace)
                var at = new Vector3(Mathf.Cos(a) * 7.3f, y, TZ + Mathf.Sin(a) * 7.3f);
                var seg = Piece("SunwheelWall", Meshes.Box(2.2f, 8.4f, 0.6f, 1f), mGold, tem);
                seg.transform.position = at;
                seg.transform.rotation = Quaternion.Euler(0, 90f - deg, 0);
                var bc = seg.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 4.2f, 0); bc.size = new Vector3(2.2f, 8.4f, 0.6f);
                var band = Piece("WallFret", Meshes.Box(2.25f, 0.7f, 0.66f, 0.7f), mFrieze, tem);
                band.transform.position = at + new Vector3(0, 7.4f, 0); band.transform.rotation = seg.transform.rotation;
            }
            // the wheel itself, standing at the back of the room, facing the door
            var wheelMat = Lit(CityTex.Sunwheel(), Color.white);
            wheelMat.mainTextureOffset = new Vector2(0.5f, 0.5f);
            var wheelC = new Vector3(0, y + 4.9f, TZ - 5.6f);   // high enough that the lowest shard socket clears the plinth
            var face = Piece("Sunwheel", Meshes.Disc(2.9f, 48, 5.8f), wheelMat, tem);
            face.transform.position = wheelC;
            face.transform.rotation = Quaternion.Euler(90f, 0, 0);
            var rim = Piece("SunwheelRim", Meshes.Annulus(2.85f, 3.2f, 48, 1f), mGold, tem);
            rim.transform.position = wheelC + new Vector3(0, 0, 0.02f); rim.transform.rotation = Quaternion.Euler(90f, 0, 0);
            Block("WheelPlinth", mStone, tem, -1.4f, 1.4f, y, y + 0.5f, TZ - 6.4f, TZ - 5.9f, 1f);
            var glow = Piece("SunwheelGlow", Meshes.Quad(11f, 11f, 0.5f), Unlit(Soft, new Color(1f, 0.82f, 0.4f, 0.3f), 2900), tem);
            glow.transform.position = wheelC + new Vector3(0, 0, -0.2f);
            // eight shard sockets round the wheel: lit for each chapter whose story you've finished
            int lit = ShardsRestored();
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 0.5f - i * Mathf.PI * 2f / 8f;
                var at = wheelC + new Vector3(Mathf.Cos(a) * 3.9f, Mathf.Sin(a) * 3.9f, 0.1f);
                var sock = Piece("ShardSocket", Meshes.Disc(0.42f, 16, 1f), Lit(null, C(60, 50, 44)), tem);
                sock.transform.position = at; sock.transform.rotation = Quaternion.Euler(90f, 0, 0);
                if (i < lit)
                {
                    var shard = Piece("Shard", Meshes.Quad(0.9f, 0.9f, 0.5f), Unlit(CityTex.Glint(), new Color(1f, 0.92f, 0.6f, 1f), 2994), tem);
                    shard.transform.position = at + new Vector3(0, 0, 0.12f);
                    var halo = Piece("ShardGlow", Meshes.Quad(1.8f, 1.8f, 0.5f), Unlit(Soft, new Color(1f, 0.8f, 0.4f, 0.6f), 2993), tem);
                    halo.transform.position = at + new Vector3(0, 0, 0.1f);
                    shardLights.Add(shard.GetComponent<MeshRenderer>());
                }
            }
            Torch(tem, new Vector3(-5.2f, y + 1.4f, TZ - 2f), 9f, 0.5f, y);
            Torch(tem, new Vector3(5.2f, y + 1.4f, TZ - 2f), 9f, 0.5f, y);
            // Bartholomew's shrine on the platform, east of the room
            Block("Shrine", mStone, tem, 10.2f, 11.8f, y, y + 1.1f, TZ + 3f, TZ + 5f, 1f);
            Block("ShrineCloth", mRed, tem, 10.15f, 11.85f, y + 0.8f, y + 1.12f, TZ + 2.95f, TZ + 5.05f, 1f, false);
            Torch(tem, new Vector3(11f, y + 1.4f, TZ + 4f), 6f, 0.4f, y);
            // the far face of the big wheel, seen from the palace: a gold disc above the doorway
            var outer = Piece("SunwheelOuter", Meshes.Disc(2.4f, 40, 4.8f), wheelMat, tem);
            outer.transform.position = new Vector3(0, y + 10.2f, TZ + 7.4f); outer.transform.rotation = Quaternion.Euler(90f, 0, 0);
            Block("CrownBand", mGold, tem, -3.2f, 3.2f, y + 8.4f, y + 12.8f, TZ + 6.9f, TZ + 7.3f, 1f, false);
        }

        /// <summary>Shards restored: one for each campaign chapter you've finished (all its stages cleared), at most eight.</summary>
        static int ShardsRestored()
        {
            var byChapter = new Dictionary<int, bool>();
            foreach (var st in Game.DB.stages)
            {
                if (st == null) continue;
                bool done = Game.Save.cleared.Contains(st.id);
                bool all;
                byChapter[st.chapter] = byChapter.TryGetValue(st.chapter, out all) ? all && done : done;
            }
            int n = 0;
            foreach (var kv in byChapter) if (kv.Value) n++;
            return Mathf.Min(8, n);
        }

        void Pyramid(Transform root, Vector3 at, float baseW, int tiers)
        {
            float h = 5f;
            for (int i = 0; i < tiers; i++)
            {
                float w = baseW - i * (baseW / (tiers + 1));
                Block("Tier", mStoneDark, root, at.x - w / 2, at.x + w / 2, at.y + i * h, at.y + (i + 1) * h, at.z - w / 2, at.z + w / 2, 3f, false);
            }
            float tw = baseW / (tiers + 1) * 0.9f;
            Block("Shrine", mRed, root, at.x - tw / 2, at.x + tw / 2, at.y + tiers * h, at.y + tiers * h + 4f, at.z - tw / 2, at.z + tw / 2, 2f, false);
        }


        // ---------- plants, decorations ----------

        /// <summary>How bright unlit things (plants, flags, standees) should be: they don't take the scene's light, so night dims them by hand.</summary>
        float Shade { get { return tod == Tod.Night ? 0.42f : tod == Tod.Dusk ? 0.8f : tod == Tod.Dawn ? 0.9f : 1f; } }

        Material matFrond;

        Color Dim(Color c) { float k = Shade; return new Color(c.r * k, c.g * k, c.b * k, c.a); }

        /// <summary>A leafy plant: three crossed fans of leaves (they sway a little, see UpdateLife).</summary>
        void Plant(Transform root, Vector3 at, float size, int seed)
        {
            if (matFrond == null) matFrond = Unlit(CityTex.Load("foliage_frond") ?? CityTex.Frond(), new Color(Shade, Shade, Shade, 1f), 2450);
            var holder = new GameObject("Plant").transform;
            holder.SetParent(root, false);
            holder.position = at;
            holder.rotation = Quaternion.Euler(0, seed * 37f, 0);
            // a stylized plant model when the nature pack is in (it sways the same way), else three crossed fans
            if (PlaceNature(NaturePlants[Mathf.Abs(seed) % NaturePlants.Length], holder, at, seed * 37f, 0.9f * size, 1.1f * size) != null)   // owner: the big flat plants were too big { swayers.Add(holder); return; }
            for (int i = 0; i < 3; i++)
            {
                var q = Piece("Fan", Meshes.Quad(1.4f * size, 1.4f * size, 0f), matFrond, holder);
                q.transform.localRotation = Quaternion.Euler(0, i * 60f, 0);
            }
            swayers.Add(holder);
        }
        readonly List<Transform> swayers = new List<Transform>();

        /// <summary>A terracotta pot with a plant (and sometimes flowers).</summary>
        void Pot(Transform root, Vector3 at, int seed)
        {
            var pot = Piece("Pot", Meshes.Cone(0.32f, 0.45f, 0.6f, 14, seed, true), Lit(CityTex.Plaster(), C(196, 104, 70)), root);
            pot.transform.position = at;
            var mc = pot.AddComponent<BoxCollider>(); mc.center = new Vector3(0, 0.3f, 0); mc.size = new Vector3(0.8f, 0.6f, 0.8f);
            Plant(root, at + new Vector3(0, 0.55f, 0), 0.75f, seed);
            if (seed % 2 == 0) Flowers(root, at + new Vector3(0, 0.75f, 0), seed);
        }

        void BuildDecor(Transform root)
        {
            var deco = new GameObject("Decor").transform;
            deco.SetParent(root, false);

            // papel picado: strings of cut-paper flags across the courtyard, with lanterns that glow after dark
            Color[] flagCols = { C(232, 62, 110), C(255, 176, 40), C(40, 170, 190), C(130, 70, 200), C(90, 190, 80), C(240, 110, 40) };
            var flagMats = new Material[flagCols.Length];
            for (int i = 0; i < flagCols.Length; i++) flagMats[i] = Unlit(CityTex.Picado(), new Color(flagCols[i].r * Shade, flagCols[i].g * Shade, flagCols[i].b * Shade, 0.95f), 2460);
            var cord = Lit(null, C(90, 70, 50));
            float[] rows = { -10f, -2f, 6f };
            for (int r = 0; r < rows.Length; r++)
            {
                float z = rows[r];
                int n = 30;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    float x = Mathf.Lerp(-19.8f, 19.8f, t);
                    float y = 6.6f - Mathf.Sin(t * Mathf.PI) * 1.4f;     // the cord sags in the middle
                    if (i < n)
                    {
                        float x2 = Mathf.Lerp(-19.8f, 19.8f, (i + 1) / (float)n), y2 = 6.6f - Mathf.Sin((i + 1) / (float)n * Mathf.PI) * 1.4f;
                        var seg = Piece("Cord", Meshes.Box(0.04f, 0.04f, Mathf.Sqrt((x2 - x) * (x2 - x) + (y2 - y) * (y2 - y)), 1f), cord, deco);
                        seg.transform.position = new Vector3((x + x2) * 0.5f, (y + y2) * 0.5f - 0.02f, z);
                        seg.transform.rotation = Quaternion.LookRotation(new Vector3(x2 - x, y2 - y, 0));
                    }
                    if (i % 3 == 1)
                    {
                        var flag = Piece("Flag", Meshes.Quad(0.85f, 0.95f, 1f), flagMats[(i / 3 + r) % flagMats.Length], deco);
                        flag.transform.position = new Vector3(x, y, z);
                        swayFlags.Add(flag.transform);
                    }
                    else if (i % 6 == 3 && tod != Tod.Day)
                    {
                        var lan = Piece("Lantern", Meshes.Quad(0.45f, 0.45f, 1f), Unlit(Soft, new Color(1f, 0.7f, 0.35f, 0.95f), 2992), deco);
                        lan.transform.position = new Vector3(x, y - 0.05f, z);
                        flames.Add(lan.transform);
                    }
                }
            }

            // a flower garland along the terrace rail
            Color[] blooms = { C(255, 150, 60), C(255, 210, 80), C(240, 90, 120) };
            for (int i = 0; i < 40; i++)
            {
                float x = -9.8f + i * 0.5f;
                var b = Piece("Bloom", Meshes.Quad(0.42f, 0.42f, 0.5f), Unlit(Soft, Dim(blooms[i % 3]), 2455), deco);
                b.transform.position = new Vector3(x, Upper + 0.95f - Mathf.Abs(Mathf.Sin(i * 0.8f)) * 0.25f, 16.4f);
                b.transform.rotation = Quaternion.Euler(0, 180, 0);
            }

            // pots of plants: round the fountain, at the foot of the stairs, on the terrace and in your room
            var pots = new[] { new Vector3(-4.8f, 0, -4.8f), new Vector3(4.8f, 0, -4.8f), new Vector3(-4.8f, 0, 4.8f), new Vector3(4.8f, 0, 4.8f),
                               new Vector3(-17.4f, 0, 18.2f), new Vector3(17.4f, 0, 18.2f), new Vector3(-7f, Upper, 21.3f), new Vector3(7f, Upper, 21.3f),
                               new Vector3(-9.2f, Upper, 17.2f), new Vector3(9.2f, Upper, 17.2f), new Vector3(2.6f, Upper, 31.8f), new Vector3(-1.9f, Upper, 31.8f),
                               new Vector3(-19.2f, 0, -16.8f), new Vector3(19.2f, 0, 13f) };
            for (int i = 0; i < pots.Length; i++) Pot(deco, pots[i], 200 + i);

            // vines hanging from the courtyard walls
            var vineMat = Unlit(CityTex.Vine(), new Color(Shade, Shade, Shade, 1f), 2440);
            for (int i = 0; i < 12; i++)
            {
                float z = -16f + i * 3.1f;
                if (i % 2 == 0) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (InGate(side, z + (side > 0 ? 1.2f : 0f))) continue;
                    var v = Piece("Vine", Meshes.Quad(1.2f, 3.4f, 1f), vineMat, deco);
                    v.transform.position = new Vector3(side * 19.95f, 6.2f, z + (side > 0 ? 1.2f : 0f));
                    v.transform.rotation = Quaternion.Euler(0, side > 0 ? -90f : 90f, 0);
                }
            }
        }
        readonly List<Transform> swayFlags = new List<Transform>();



        // ---------- invisible barriers: you can't step off a ledge or into the water except by the stairs and paths ----------

        Transform barriers;

        void Barrier(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            // one holder per visit, inside the world (so leaving the Lodge takes every barrier with it). Some places add
            // their barriers before BuildBarriers runs; they used to land loose in the scene and stay there after leaving.
            if (barriers == null || world == null || !barriers.IsChildOf(world.transform))
            {
                barriers = new GameObject("Barriers").transform;
                barriers.SetParent(world.transform, false);
            }
            var go = new GameObject("Barrier");
            go.transform.SetParent(barriers, false);
            go.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(Mathf.Max(0.1f, x1 - x0), y1 - y0, Mathf.Max(0.1f, z1 - z0));
        }

        /// <summary>A ring of barriers round a square ledge (half-width h, standing on height y), open where the grand stair meets it.</summary>
        void LedgeRing(float h, float y, float zc, bool stairGap)
        {
            const float t = 0.3f, up = 1.6f;
            Barrier(-h, h, y, y + up, zc - h, zc - h + t);                       // south
            Barrier(-h, -h + t, y, y + up, zc - h, zc + h);                      // west
            Barrier(h - t, h, y, y + up, zc - h, zc + h);                        // east
            if (stairGap) { Barrier(-h, -4.35f, y, y + up, zc + h - t, zc + h); Barrier(4.35f, h, y, y + up, zc + h - t, zc + h); }
            else Barrier(-h, h, y, y + up, zc + h - t, zc + h);
        }

        void BuildBarriers(Transform root)
        {
            // the temple's ledges and summit
            float[] half = { 28f, 23f, 18f, 13f };
            for (int i = 0; i < 4; i++) LedgeRing(half[i], (i + 1) * 4f, TZ, true);
            // the grand stair's sides, closed all the way up (the balustrades' gaps at the ledges let you step off, and
            // from a ledge there was no way back on): one wall each side for every 4 steps, 1.8 m above the steps
            {
                float sz0 = TZ + 13f + 64 * 0.3f + 0.3f;   // the stair's foot, as BuildTemple lays it
                for (int i = 0; i <= 64; i += 4)
                {
                    float za = sz0 - i * 0.3f, top = Mathf.Min((i + 4) * 0.25f, TempleTop) + 1.8f;
                    float len = Mathf.Min(4, 65 - i) * 0.3f;   // the last wall covers only the last step, not the top platform
                    Barrier(-4.35f, -3.95f, 0f, top, za - len, za);
                    Barrier(3.95f, 4.35f, 0f, top, za - len, za);
                }
            }
            // the temple plaza's edges (open where the causeway arrives)
            Barrier(-36.3f, -36f, 0f, 1.6f, -110f, -86f); Barrier(-36.3f, -36f, 0f, 1.6f, -82f, -46f);   // open at the two bridges to the potters' quarter
            Barrier(36f, 36.3f, 0f, 1.6f, -110f, GCz0); Barrier(36f, 36.3f, 0f, 1.6f, GCz1, -58f); Barrier(36f, 36.3f, 0f, 1.6f, -54f, -46f);   // open at the two bridges to the stonemasons' quarter and where the Great Ball Court runs out over the water
            Barrier(-36f, -2f, 0f, 1.6f, -114.3f, -114f); Barrier(2f, 36f, 0f, 1.6f, -114.3f, -114f);   // open at the South Causeway
            Barrier(-36f, -4.6f, 0f, 1.6f, -46f, -45.7f); Barrier(4.6f, 36f, 0f, 1.6f, -46f, -45.7f);
            // the strip of paving south of the courtyard wall, and the market's and the streets' edges beside it
            Barrier(-20f, -4.6f, 0f, 1.6f, -22.3f, -22f); Barrier(4.6f, 20f, 0f, 1.6f, -22.3f, -22f);
            Barrier(19.7f, 20f, 0f, 1.6f, MZ0, -22f);
            Barrier(-20f, -19.7f, 0f, 1.6f, SZ0, -22f);
            Barrier(SX0 - 0.3f, SX0, 0f, 1.6f, SZ0, -17.35f);                    // behind the west bank's houses,
            Barrier(SX0 - 0.3f, SX0, 0f, 1.6f, -15.15f, SZ1);                    // open at Vesper's alley onto the West Causeway
            // the piers: open only where you walk on from the bank
            Barrier(MX1 - 0.4f, 47.6f, 0f, 1.6f, -1.8f, -1.5f); Barrier(MX1 - 0.4f, 47.6f, 0f, 1.6f, 1.5f, 1.8f); Barrier(47.6f, 47.9f, 0f, 1.6f, -1.8f, 1.8f);
            Barrier(-33.2f, -30f, 0f, 1.6f, 1.7f, 2f); Barrier(-33.2f, -30f, 0f, 1.6f, 6f, 6.3f); Barrier(-33.5f, -33.2f, 0f, 1.6f, 1.7f, 6.3f);
            // Reyn's lookout: the corners either side of its steps
            Barrier(-27.5f, -27f, 2.5f, 4f, 22.45f, 22.7f); Barrier(-25f, -24.5f, 2.5f, 4f, 22.45f, 22.7f);
            // the bridges' steps: nothing to fall from at their sides but the canal; close the sides of the steps
            foreach (var zc in new[] { -12f, 14f })
                for (int side = -1; side <= 1; side += 2)
                {
                    Barrier(-38.6f, -36f, 0f, 2.2f, zc + side * 1.3f - (side > 0 ? 0f : 0.2f), zc + side * 1.3f + (side > 0 ? 0.2f : 0f));
                    Barrier(-30f, -27.4f, 0f, 2.2f, zc + side * 1.3f - (side > 0 ? 0f : 0.2f), zc + side * 1.3f + (side > 0 ? 0.2f : 0f));
                }
        }

        // ---------- map boards (fast travel) ----------

        class Board { public Vector3 at; }
        readonly List<Board> boards = new List<Board>();
        Board nearBoard;
        GameObject fastTravelBtn;

        /// <summary>Not from a canoe, the ball game, fishing, photo mode or a seat.</summary>
        bool CanFastTravel { get { return riding == null && !seatedInBoat && !ballGame && fishing == FishState.Off && !photo && sitting == null; } }

        void BuildBoards(Transform root)
        {
            var bt = new GameObject("MapBoards").transform;
            bt.SetParent(root, false);
            MapBoard(bt, new Vector3(0f, 0f, 11.5f), 180f);     // in the courtyard, north of the fountain, facing the gate
            MapBoard(bt, new Vector3(13f, 0f, -48.5f), 0f);     // on the temple plaza, facing the causeway (moved east of it when the gatehouse grew, 20 Dec)
            // one in each ring market (owner's plan, 20 Dec, "A tighter city"): at the market's near end, side-on to the lane
            // so it clears the first stall; placed by RingSide, so it moves with the ring when the ring is pulled in
            RingBoard(bt, RingWest, RWMarket.x); RingBoard(bt, RingNorth, RNMarket.x);
            RingBoard(bt, RingEast, REMarket.x); RingBoard(bt, RingSouth, RSMarket.x);
        }

        void RingBoard(Transform root, RingSide sd, float marketV0)
        {
            MapBoard(root, sd.P(17f, marketV0 + 0.9f), sd.alongZ ? 0f : 90f);   // its face runs across the band (along u)
        }

        /// <summary>Standing in a ring side's lane (u 26) at v, facing the band's buildings (toward the wall).</summary>
        static Dest RingDest(string name, RingSide sd, float v)
        {
            return new Dest { name = name, at = sd.P(26f, v, 0.05f), yaw = sd.YawFacing(false), open = true };
        }

        void MapBoard(Transform root, Vector3 at, float yawDeg)
        {
            var rot = Quaternion.Euler(0, yawDeg, 0);
            var holder = new GameObject("MapBoard").transform;
            holder.SetParent(root, false);
            holder.position = at; holder.rotation = rot;
            for (int side = -1; side <= 1; side += 2)
            {
                var post = Piece("Post", Meshes.Box(0.18f, 2.3f, 0.18f, 1f), mWood, holder);
                post.transform.localPosition = new Vector3(side * 1.3f, 0, 0);
            }
            var face = Piece("Board", Meshes.Box(2.6f, 1.6f, 0.12f, 1f), mWood, holder);
            face.transform.localPosition = new Vector3(0, 0.6f, 0);
            var paint = Lit(CityTex.MapBoard(), Color.white);
            for (int k = 0; k < 2; k++)
            {
                var pic = Piece("Painting", Meshes.Quad(2.36f, 1.4f, 0.5f), paint, holder);
                pic.transform.localPosition = new Vector3(0, 1.4f, k == 0 ? -0.07f : 0.07f);
                pic.transform.localRotation = Quaternion.Euler(0, k == 0 ? 0f : 180f, 0);   // the same map on both sides, never mirrored
            }
            var roof = Piece("BoardRoof", Meshes.Box(3f, 0.12f, 0.6f, 1f), mRed, holder);
            roof.transform.localPosition = new Vector3(0, 2.3f, 0);
            var bc = holder.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.15f, 0); bc.size = new Vector3(2.9f, 2.3f, 0.4f);
            boards.Add(new Board { at = at });
        }

        struct Dest { public string name; public Vector3 at; public float yaw; public bool open; }

        void ShowTravel()
        {
            var dests = TravelDests();
            var m = GameRoot.I.Modal(1400);
            ShowTravelList(m, dests);
        }

        /// <summary>Every place Fast travel goes (the big map labels them too).</summary>
        List<Dest> TravelDests()
        {
            var dests = new List<Dest>
            {
                new Dest { name = "Your Room", at = new Vector3(0, Upper + 0.05f, 25.5f), yaw = 180f, open = true },
                new Dest { name = "Palace Terrace", at = new Vector3(0, Upper + 0.05f, 19f), yaw = 180f, open = true },
                new Dest { name = "Palace Courtyard", at = new Vector3(0, 0.05f, -8f), yaw = 0f, open = true },
                new Dest { name = "Grand Audience Hall", at = new Vector3(0, 0.05f, 52f), yaw = 180f, open = true },
                new Dest { name = "Inner Court", at = new Vector3(0, 0.05f, 57.5f), yaw = 0f, open = true },
                new Dest { name = "Council Chamber", at = new Vector3(-29f, 0.05f, 69.5f), yaw = 270f, open = true },
                new Dest { name = "House of Birds", at = new Vector3(22f, 0.05f, 68.5f), yaw = 90f, open = true },
                new Dest { name = "Royal Gardens", at = new Vector3(0, 0.05f, 86f), yaw = 0f, open = true },
                new Dest { name = "Temple Plaza", at = new Vector3(0, 0.05f, -44f), yaw = 180f, open = true },
                new Dest { name = "Sunwheel Room", at = new Vector3(0, TempleTop + 0.05f, TZ + 5f), yaw = 180f, open = true },
                new Dest { name = "The Feather-workers' Quarter", at = new Vector3(-99.5f, 0.05f, 100f), yaw = 90f, open = true },
                new Dest { name = "The Stonemasons' Quarter", at = new Vector3(88f, 0.05f, -92f), yaw = 90f, open = true },
                new Dest { name = "The West Gate", at = new Vector3(-176f + WestCut, 0.05f, -16.25f), yaw = 270f, open = true },
                new Dest { name = "The Fishers' Quarter", at = new Vector3(98f, 0.05f, 120f), yaw = 0f, open = true },
                new Dest { name = "The Potters' Quarter", at = new Vector3(-52.5f, 0.05f, -92f), yaw = 270f, open = true },
                new Dest { name = "The Chinampas", at = FarmArrival, yaw = 0f, open = true },
                new Dest { name = "Mazātl's Herb Garden", at = new Vector3(-205.6f + WestCut, 0.05f, -21f), yaw = 180f, open = true },
                new Dest { name = "Bram's Training Yard", at = new Vector3(ShoreX - 4f, 0.05f, -16f), yaw = 270f, open = true },
                RingDest("The West Ring Market", RingWest, (RWMarket.x + RWMarket.y) * 0.5f),
                RingDest("The School", RingWest, 11f),
                RingDest("The North Ring Market", RingNorth, (RNMarket.x + RNMarket.y) * 0.5f),
                RingDest("The East Ring Market", RingEast, (REMarket.x + REMarket.y) * 0.5f),
                RingDest("The South Ring Market", RingSouth, (RSMarket.x + RSMarket.y) * 0.5f),
                RingDest("The Great Bathhouse", RingSouth, (RSBath.x + RSBath.y) * 0.5f),
                new Dest { name = "The Market (coming soon)", open = false },
                new Dest { name = "Streets and Canals (coming soon)", open = false },
            };
            dests.RemoveAll(d => !d.open);   // the "coming soon" entries are covered by the ring markets now
            return dests;
        }

        void ShowTravelList(RectTransform m, List<Dest> dests)
        {
            GameRoot.ModalTitle(m, "Fast travel");
            GameRoot.ModalText(m, "Where to? You'll be there in a moment.", 22, UI.Mute);
            // three columns, so the longer list (with the ring hubs) fits on a phone's screen
            var grid = UI.Node("Places", m);
            var gl = UI.Grid(grid, new Vector2(420, 60), new Vector2(14, 12));
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3;
            gl.childAlignment = TextAnchor.UpperCenter;
            UI.Size(grid, -1, ((dests.Count + 2) / 3) * 72);
            foreach (var d in dests)
            {
                var dd = d;
                var b = UI.Button(grid, d.name, () => { GameRoot.I.CloseModal(); GameRoot.I.StartCoroutine(Travel(dd)); }, BtnStyle.Dark, 22);
                var bt = b.GetComponentInChildren<Text>();
                if (bt != null) { bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 16; bt.resizeTextMaxSize = 22; }
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        Image fader;

        IEnumerator Travel(Dest d)
        {
            if (fader == null)
            {
                fader = UI.Image(hud, new Color(0, 0, 0, 0), UI.White, "Fade");
                UI.Fill(fader.rectTransform);
                fader.raycastTarget = false;
            }
            fader.transform.SetAsLastSibling();
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.35f) { if (fader == null) yield break; fader.color = new Color(0, 0, 0, t); yield return null; }
            if (player == null) yield break;
            PlacePlayer(d.at, d.yaw);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.45f) { if (fader == null) yield break; fader.color = new Color(0, 0, 0, 1f - t); yield return null; }
            if (fader != null) fader.color = new Color(0, 0, 0, 0);
        }

        // ---------- events on the map: festival dressing, and the current summon on a sign at the temple ----------

        void BuildEventDressing(Transform root)
        {
            var ev = new GameObject("EventDressing").transform;
            ev.SetParent(root, false);
            // the current summon: the featured banner's art on a framed sign on the temple plaza, facing the causeway
            BannerData shown = null;
            foreach (var b in Game.DB.gacha.OpenBanners()) { if (b.image == null) continue; if (shown == null || (b.limited && !shown.limited)) shown = b; }
            if (shown != null)
            {
                var sign = new GameObject("SummonSign").transform;
                sign.SetParent(ev, false);
                sign.position = new Vector3(14f, 0, -48.5f);
                for (int side = -1; side <= 1; side += 2) { var post = Piece("Post", Meshes.Box(0.25f, 5.8f, 0.25f, 1f), mGold, sign); post.transform.localPosition = new Vector3(side * 4.3f, 0, 0); }
                var frame = Piece("Frame", Meshes.Box(8.8f, 5.1f, 0.15f, 1f), mRed, sign);
                frame.transform.localPosition = new Vector3(0, 1.2f, -0.05f);
                var artMat = Unlit(shown.image.texture, Dim(Color.white), 2470);
                var art = Piece("Art", Meshes.Card(8.4f, 4.72f, shown.image, 0f, 0f), artMat, sign);
                art.transform.localPosition = new Vector3(0, 1.39f, 0.12f);
                art.transform.localRotation = Quaternion.Euler(0, 180f, 0);   // the face looks north, toward the causeway
                var bc = sign.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 3.4f, 0); bc.size = new Vector3(9f, 6.8f, 0.4f);
            }
            // a festival: marigold arches over the gate, garlands on the courtyard walls, and the event's art on the palace
            var fest = Game.DB.ActiveEvent;
            if (fest == null) return;
            BuildFestivalLanterns(ev);   // lantern strings over the courtyard; paper lanterns on the canal after dark (LodgeCityWeather)
            var marigold = Unlit(Soft, Dim(C(255, 150, 30)), 2456);
            var marigold2 = Unlit(Soft, Dim(C(255, 200, 60)), 2456);
            for (int i = 0; i <= 24; i++)
            {
                float t = i / 24f, a = t * Mathf.PI;
                var p = new Vector3(Mathf.Cos(a) * -5.6f, 2.2f + Mathf.Sin(a) * 4.6f, -19.7f);
                var f = Piece("Marigold", Meshes.Quad(0.7f, 0.7f, 0.5f), i % 2 == 0 ? marigold : marigold2, ev);
                f.transform.position = p;
                var g = Piece("Marigold", Meshes.Quad(0.7f, 0.7f, 0.5f), i % 2 == 0 ? marigold2 : marigold, ev);
                g.transform.position = p + new Vector3(0, 0, -26.4f);   // and one over the causeway's end at the plaza
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 36; i++)
                {
                    float z = -17f + i * 1.05f;
                    if (InGate(side, z)) continue;
                    var f = Piece("Garland", Meshes.Quad(0.5f, 0.5f, 0.5f), i % 2 == 0 ? marigold : marigold2, ev);
                    f.transform.position = new Vector3(side * 19.93f, 5.0f - Mathf.Abs(Mathf.Sin(i * 0.55f)) * 0.5f, z);
                    f.transform.rotation = Quaternion.Euler(0, side > 0 ? -90f : 90f, 0);
                }
            if (fest.background != null)
            {
                // above your door, on the palace front, facing the courtyard
                var art = Piece("FestivalArt", Meshes.Card(5.2f, 2.9f, fest.background, 0f, 0f), Unlit(fest.background.texture, Dim(Color.white), 2470), ev);
                art.transform.position = new Vector3(0, 8.4f, 21.8f);
                var frame = Piece("FestivalFrame", Meshes.Box(5.6f, 3.3f, 0.1f, 1f), mGold, ev);
                frame.transform.position = new Vector3(0, 8.2f, 21.9f);
            }
        }


        // ---------- the market (east of the courtyard): stalls, the tavern, the courier post, the dice table ----------

        const float MX0 = 21.2f, MX1 = 44f, MZ0 = -30f, MZ1 = 24f;   // the market's ground
        const float SX0 = -50f, SX1 = -21.2f, SZ0 = -30f, SZ1 = 30f; // the streets' ground (the canal runs x -36..-30)
        const float HouseFront = -43.5f;                             // the west bank's houses, a street's width back from the bridges
        static readonly Vector3 MarketDock = new Vector3(45.6f, 0f, 0f), StreetsDock = new Vector3(-31.4f, 0f, 4f);

        void BuildMarket(Transform root)
        {
            var mk = new GameObject("Market").transform;
            mk.SetParent(root, false);
            Block("MarketFloor", mPaving, mk, 20f, MX1, -6f, 0f, MZ0, MZ1, 3f);
            // low walls round the water's edge, open at the canoe pier
            Block("EdgeS", mStoneDark, mk, MX0, 37.4f, 0f, 0.9f, MZ0, MZ0 + 0.4f, 1f);   // the gap at x 37.4..39.6 leads to Pip's stable (LodgeCityPersonal)
            Block("EdgeS", mStoneDark, mk, 39.6f, MX1, 0f, 0.9f, MZ0, MZ0 + 0.4f, 1f);
            Block("EdgeN", mStoneDark, mk, MX0, MX1, 0f, 0.9f, MZ1 - 0.4f, MZ1, 1f);
            Block("EdgeE1", mStoneDark, mk, MX1 - 0.4f, MX1, 0f, 0.9f, MZ0, -21.6f, 1f);
            Block("EdgeE1b", mStoneDark, mk, MX1 - 0.4f, MX1, 0f, 0.9f, -18.4f, -10f, 1f);   // the gap below is the chinampa pier,
            Block("EdgeE1b", mStoneDark, mk, MX1 - 0.4f, MX1, 0f, 0.9f, -6f, -1.6f, 1f);     // and z -10..-6 the East Causeway
            Block("EdgeE2", mStoneDark, mk, MX1 - 0.4f, MX1, 0f, 0.9f, 1.6f, 6f, 1f);    // open at z 6..10: the humped bridge to the fishers' quarter
            Block("EdgeE2", mStoneDark, mk, MX1 - 0.4f, MX1, 0f, 0.9f, 10f, MZ1, 1f);
            Block("Pier", mWood, mk, MX1 - 0.4f, 47.6f, -1.2f, 0f, -1.5f, 1.5f, 1f);
            for (int k = 0; k < 2; k++) Round("PierPost", mWood, mk, new Vector3(47.3f, -1.8f, k == 0 ? -1.3f : 1.3f), 0.15f, 2.6f, 8, 1f, false);
            // stalls in two rows either side of the lane from the gate to the pier
            float[] xs = { 30f, 38f };
            float[] zs = { -22f, -12f, 10f };
            int n = 0;
            foreach (var x in xs) foreach (var z in zs) Stall(mk, new Vector3(x, 0, z), n++);
            // Mateo's blade stall: a rack of blades behind the counter
            for (int k = 0; k < 5; k++) Block("Blade", Lit(null, C(190, 196, 206)), mk, 38.6f, 38.7f, 1.0f, 2.2f, -13.2f + k * 0.55f, -13.1f + k * 0.55f, 1f, false);
            // Acoatl's pot, steaming on his counter
            Round("BrewPot", Lit(null, C(150, 84, 56)), mk, new Vector3(29.2f, 1.0f, -11.4f), 0.35f, 0.45f, 12, 1f, false);
            // the dice table (Hildergrant) with stools and cards
            Round("DiceTable", mWood, mk, new Vector3(27f, 0f, -24f), 0.95f, 0.85f, 16, 1f);
            for (int k = 0; k < 3; k++) { float a = k * 2.1f + 0.5f; Round("Stool", mWood, mk, new Vector3(27f + Mathf.Cos(a) * 1.7f, 0f, -24f + Mathf.Sin(a) * 1.7f), 0.3f, 0.5f, 10, 1f); }
            for (int k = 0; k < 4; k++) { var cd = Piece("Card", Meshes.FlatQuad(0.22f, 0.32f), Unlit(CityTex.Card(), Dim(Color.white), 2450), mk); cd.transform.position = new Vector3(26.6f + k * 0.25f, 0.87f, -24.1f + (k % 2) * 0.2f); cd.transform.rotation = Quaternion.Euler(0, k * 23f, 0); }
            // the tavern (Nsaku): its walk-in building and split counter are in LodgeCityRooms; the awning and barrels stay here
            var aw = Piece("TavernAwning", Meshes.Box(2.6f, 0.08f, 7.4f, 1f), Lit(CityTex.Stripes(1), Color.white), mk);
            aw.transform.position = new Vector3(32.8f, 3.1f, 18.5f); aw.transform.rotation = Quaternion.Euler(0, 0, 14f);
            for (int k = 0; k < 3; k++) Round("Barrel", mWood, mk, new Vector3(35f, 0f, 12.8f - k * 1.1f), 0.45f, 1.0f, 12, 1f);
            Torch(mk, new Vector3(33.6f, 2.6f, 16f), 7f, 0.4f, 0f);
            // the courier post (Mapach): a booth of cubbies
            Block("PostBooth", mWood, mk, 24f, 26.5f, 0f, 2.4f, 18f, 22f, 1f);
            for (int r = 0; r < 3; r++) for (int k = 0; k < 5; k++) Block("Hole", Lit(null, C(40, 28, 20)), mk, 26.5f, 26.55f, 0.9f + r * 0.45f, 1.2f + r * 0.45f, 18.4f + k * 0.7f, 18.9f + k * 0.7f, 1f, false);
            // knotted message cords hang from a rail along the front, and painted-cloth bundles sit in the cubbies (owner, 26 Dec: no paper letters)
            Block("CordRail", mWood, mk, 26.6f, 26.7f, 2.28f, 2.36f, 18.2f, 21.8f, 1f, false);
            Color[] cords = { C(196, 60, 52), C(236, 196, 70), C(70, 130, 170), C(240, 230, 205), C(90, 150, 80) };
            for (int k = 0; k < 9; k++) Block("MessageCord", Lit(null, cords[k % cords.Length]), mk, 26.62f, 26.68f, 1.5f + (k % 3) * 0.12f, 2.3f, 18.4f + k * 0.4f, 18.45f + k * 0.4f, 1f, false);
            for (int k = 0; k < 4; k++) Block("ClothBundle", Lit(null, k % 2 == 0 ? C(190, 120, 70) : C(120, 150, 170)), mk, 26.3f, 26.5f, 0.92f + (k % 3) * 0.45f, 1.1f + (k % 3) * 0.45f, 18.5f + k * 1.4f, 18.8f + k * 1.4f, 1f, false);
            // strings of lanterns and flags over the market
            CordOfFlags(mk, new Vector3(MX0 + 0.5f, 6f, -16f), new Vector3(MX1 - 0.5f, 6f, -16f), 1);
            CordOfFlags(mk, new Vector3(MX0 + 0.5f, 6f, 4f), new Vector3(MX1 - 0.5f, 6f, 4f), 3);
            Brazier(mk, new Vector3(23f, 0f, -2.6f), 1.2f);
            Brazier(mk, new Vector3(42.6f, 0f, -3f), 1.2f);
            Brazier(mk, new Vector3(42.6f, 0f, 3f), 1.2f);
            Canoe(mk, new Vector3(46.4f, -1.45f, 2.6f), 0f, true);
        }

        /// <summary>A sagging cord of papel picado between two points, with lanterns that glow after dark.</summary>
        void CordOfFlags(Transform root, Vector3 a, Vector3 b, int colourShift)
        {
            Color[] flagCols = { C(232, 62, 110), C(255, 176, 40), C(40, 170, 190), C(130, 70, 200), C(90, 190, 80), C(240, 110, 40) };
            var cord = Lit(null, C(90, 70, 50));
            int n = Mathf.Max(6, Mathf.RoundToInt(Vector3.Distance(a, b) / 1.3f));
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                var p = Vector3.Lerp(a, b, t) - new Vector3(0, Mathf.Sin(t * Mathf.PI) * 1.2f, 0);
                if (i < n)
                {
                    float t2 = (i + 1) / (float)n;
                    var p2 = Vector3.Lerp(a, b, t2) - new Vector3(0, Mathf.Sin(t2 * Mathf.PI) * 1.2f, 0);
                    var seg = Piece("Cord", Meshes.Box(0.04f, 0.04f, Vector3.Distance(p, p2), 1f), cord, root);
                    seg.transform.position = (p + p2) * 0.5f - new Vector3(0, 0.02f, 0);
                    seg.transform.rotation = Quaternion.LookRotation(p2 - p);
                }
                if (i % 3 == 1)
                {
                    var c = flagCols[(i / 3 + colourShift) % flagCols.Length];
                    var flag = Piece("Flag", Meshes.Quad(0.85f, 0.95f, 1f), Unlit(CityTex.Picado(), new Color(c.r * Shade, c.g * Shade, c.b * Shade, 0.95f), 2460), root);
                    flag.transform.position = p;
                    flag.transform.rotation = Quaternion.LookRotation(Vector3.Cross(b - a, Vector3.up));
                    swayFlags.Add(flag.transform);
                }
                else if (i % 6 == 3 && tod != Tod.Day)
                {
                    var lan = Piece("Lantern", Meshes.Quad(0.45f, 0.45f, 1f), Unlit(Soft, new Color(1f, 0.7f, 0.35f, 0.95f), 2992), root);
                    lan.transform.position = p - new Vector3(0, 0.05f, 0);
                    flames.Add(lan.transform);
                }
            }
        }

        // ---------- the streets and canals (west of the courtyard) ----------

        void BuildStreets(Transform root)
        {
            var st = new GameObject("Streets").transform;
            st.SetParent(root, false);
            // the two banks either side of the canal (x -36..-30); the canal is the lake's water showing through
            Block("EastBank", mPaving, st, -30f, -20f, -6f, 0f, SZ0, SZ1, 3f);
            Block("WestBank", mPaving, st, SX0, -36f, -6f, 0f, SZ0, SZ1, 3f);
            Block("BankEdgeS", mStoneDark, st, -30f, -21.2f, 0f, 0.9f, SZ0, SZ0 + 0.4f, 1f);
            Block("BankEdgeN", mStoneDark, st, -30f, -21.2f, 0f, 0.9f, SZ1 - 0.4f, SZ1, 1f);
            Block("WBankEdgeS", mStoneDark, st, SX0, -36f, 0f, 0.9f, SZ0, SZ0 + 0.4f, 1f);
            Block("WBankEdgeN", mStoneDark, st, SX0, -36f, 0f, 0.9f, SZ1 - 0.4f, SZ1, 1f);
            // canal-side railings, open at the bridges and the pier
            CanalRail(st, -30.35f, -30f, new[] { -13.3f, -10.7f, 2f, 6f, 12.7f, 15.3f });
            CanalRail(st, -36f, -35.65f, new[] { -13.3f, -10.7f, 12.7f, 15.3f, 99f, 99f });
            Bridge(st, -12f);
            Bridge(st, 14f);   // Mateo's bridge at night
            // the canoe pier on the east bank
            Block("Pier", mWood, st, -33.2f, -30f, -1.2f, 0f, 2f, 6f, 1f);
            Canoe(st, new Vector3(-34.6f, -1.45f, 4f), 0f, false);
            // houses along the west bank, with doors and dark windows, and an alley between two of them (Vesper's)
            var rng = new System.Random(5);
            Color[] walls = { C(236, 214, 180), C(214, 176, 140), C(226, 196, 160), C(200, 150, 120) };
            float z = SZ0 + 0.6f;
            int idx = 0;
            var houses = new GameObject("StreetHouses").transform;
            houses.SetParent(st, false);
            while (z < SZ1 - 4f)
            {
                float len = 5f + (float)rng.NextDouble() * 3f, h = 4.5f + (float)rng.NextDouble() * 3f;
                float z1 = Mathf.Min(z + len, SZ1 - 0.6f);
                var wm = CityTex.Load("plaster_wall") != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[idx % walls.Length], Color.white, 0.6f)) : Lit(CityTex.Plaster(), walls[idx % walls.Length]);
                // three of them are heroes' homes you can walk into: Toma's (first), Vesper's (by the alley), Mateo's (facing his bridge)
                string owner = idx == 0 ? "toma" : idx == 2 ? "vesper" : (z <= 14f && z1 >= 14f ? "kael" : null);
                if (owner != null && Game.DB.Character(owner) != null) HeroHome(houses, st, new Vector3(HouseFront, 0f, (z + z1) * 0.5f), -90f, z1 - z, HouseFront - (SX0 + 0.4f), h, wm, owner);
                else House(houses, st, new Vector3(HouseFront, 0f, (z + z1) * 0.5f), -90f, z1 - z, HouseFront - (SX0 + 0.4f), h, wm, 500 + idx, Quality >= 1 ? 2 : 1, true, false);
                z = z1 + (idx == 1 ? 2.2f : 0.25f);   // the second gap is the alley
                idx++;
            }
            Merge(houses);
            // Toma's lantern shop on the east bank: a booth hung with lanterns
            Block("LanternBooth", mWood, st, -26f, -23f, 0f, 1.0f, -21.5f, -18.5f, 1f);
            Block("LanternRoof", mRed, st, -26.2f, -22.8f, 2.6f, 2.75f, -21.7f, -18.3f, 1f, false);
            for (int k = 0; k < 2; k++) Block("Pole", mWood, st, -26.1f, -25.9f, 0f, 2.6f, k == 0 ? -21.6f : -18.6f, k == 0 ? -21.4f : -18.4f, 1f);
            Color[] lanCols = { C(255, 120, 60), C(255, 200, 80), C(240, 80, 100), C(120, 200, 255) };
            for (int k = 0; k < 6; k++)
            {
                var lan = Piece("ShopLantern", Meshes.Quad(0.5f, 0.6f, 1f), Unlit(Soft, new Color(lanCols[k % 4].r, lanCols[k % 4].g, lanCols[k % 4].b, tod == Tod.Day ? 0.75f : 1f), 2991), st);
                lan.transform.position = new Vector3(-24.5f, 2.4f, -21.2f + k * 0.55f);
                flames.Add(lan.transform);
            }
            // Reyn's lookout: a stone platform 2.5 m up, reached by steps from the south
            Block("Lookout", mStone, st, -27.5f, -24.5f, 0f, 2.5f, 22.5f, 25.5f, 2f);
            for (int k = 0; k < 10; k++) Block("LookoutStep", mStoneDark, st, -27f, -25f, 0f, (k + 1) * 0.25f, 18.5f + k * 0.4f, 18.9f + k * 0.4f, 1f);
            Block("LookoutRailN", mStone, st, -27.5f, -24.5f, 2.5f, 3.4f, 25.2f, 25.5f, 1f);
            Block("LookoutRailW", mStone, st, -27.5f, -27.2f, 2.5f, 3.4f, 22.5f, 25.5f, 1f);
            Block("LookoutRailE", mStone, st, -24.8f, -24.5f, 2.5f, 3.4f, 22.5f, 25.5f, 1f);
            Torch(st, new Vector3(-24.7f, 3.6f, 25.3f), 7f, 0.4f, 2.5f);
            // lanterns over the canal, torches along the banks
            CordOfFlags(st, new Vector3(-37f, 5.4f, -4f), new Vector3(-29f, 5.4f, -4f), 2);
            CordOfFlags(st, new Vector3(-37f, 5.4f, 22f), new Vector3(-29f, 5.4f, 22f), 4);
            for (int k = 0; k < 4; k++) Brazier(st, new Vector3(-28.8f, 0f, -24f + k * 14f), 1.2f);
        }

        void CanalRail(Transform root, float x0, float x1, float[] gaps)
        {
            // a run of low wall along z SZ0..SZ1, broken at each gap (pairs of z values)
            var cuts = new List<float> { SZ0 + 0.4f };
            for (int i = 0; i + 1 < gaps.Length; i += 2) { if (gaps[i] > 90f) continue; cuts.Add(gaps[i]); cuts.Add(gaps[i + 1]); }
            cuts.Add(SZ1 - 0.4f);
            cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i += 2) if (cuts[i + 1] - cuts[i] > 0.2f) Block("CanalRail", mStoneDark, root, x0, x1, 0f, 0.9f, cuts[i], cuts[i + 1], 1f);
        }

        /// <summary>An arched footbridge over the canal at z: a deck 1.25 m up (canoes pass under it), four steps on each bank.</summary>
        void Bridge(Transform root, float zc)
        {
            Block("BridgeDeck", mStone, root, -36f, -30f, 0.95f, 1.25f, zc - 1.5f, zc + 1.5f, 1f);
            Block("BridgeRailN", mFrieze, root, -36f, -30f, 1.25f, 2f, zc + 1.3f, zc + 1.5f, 1f);
            Block("BridgeRailS", mFrieze, root, -36f, -30f, 1.25f, 2f, zc - 1.5f, zc - 1.3f, 1f);
            for (int k = 0; k < 5; k++)
            {
                float top = (k + 1) * 0.25f;
                Block("BridgeStepE", mStone, root, -30f + (4 - k) * 0.5f, -30f + (5 - k) * 0.5f, 0f, top, zc - 1.3f, zc + 1.3f, 1f);
                Block("BridgeStepW", mStone, root, -36f - (5 - k) * 0.5f, -36f - (4 - k) * 0.5f, 0f, top, zc - 1.3f, zc + 1.3f, 1f);
            }
        }

        // ---------- canoes ----------

        class CanoeBoat
        {
            public Transform t; public bool atMarket;   // atMarket: at the route's far end (dockB)
            public Vector3[] route = Route; public Vector3 dockA = StreetsDock, dockB = MarketDock; public float yawA = 90f, yawB = 270f;
            public string trip = "On the canals";
            public float speed = 4.6f;
            public float gateAt = float.NaN;   // a ring canoe: the water gate it passes through (it waits while that gate is shut)
        }
        readonly List<CanoeBoat> canoes = new List<CanoeBoat>();

        void Canoe(Transform root, Vector3 at, float yawDeg, bool atMarket)
        {
            var holder = new GameObject("Canoe").transform;
            holder.SetParent(root, false);
            holder.position = at; holder.rotation = Quaternion.Euler(0, yawDeg, 0);
            var hull = Piece("Hull", Meshes.Box(0.95f, 0.42f, 3.4f, 1f), Lit(CityTex.Wood(), C(150, 96, 60)), holder);
            hull.transform.localPosition = new Vector3(0, -0.2f, 0);
            for (int e = -1; e <= 1; e += 2)
            {
                var tip = Piece("Tip", Meshes.Pyramid(0.95f, 0.9f), Lit(CityTex.Wood(), C(150, 96, 60)), holder);
                tip.transform.localPosition = new Vector3(0, 0.02f, e * 1.7f);
                tip.transform.localRotation = Quaternion.Euler(e * 90f, 0, 0);
                tip.transform.localScale = new Vector3(1f, 1f, 0.45f);
            }
            var band = Piece("Band", Meshes.Box(1.0f, 0.08f, 3.42f, 1f), mRed, holder);
            band.transform.localPosition = new Vector3(0, 0.12f, 0);
            var seat = Piece("Seat", Meshes.Box(0.8f, 0.05f, 0.4f, 1f), mWood, holder);
            seat.transform.localPosition = new Vector3(0, 0.05f, 0);
            canoes.Add(new CanoeBoat { t = holder, atMarket = atMarket });
        }

        // the route between the streets' pier and the market's pier: up the canal, round the north of the palace, down the east side
        static readonly Vector3[] Route =
        {
            // up the west canal, round the palace precinct's walls (Dec 20), and down to the market pier
            new Vector3(-34.6f, -1.45f, 4f), new Vector3(-33f, -1.45f, 26f), new Vector3(-42f, -1.45f, 31f), new Vector3(-53f, -1.45f, 42f),
            new Vector3(-54f, -1.45f, 100f), new Vector3(-42f, -1.45f, 112f), new Vector3(42f, -1.45f, 112f), new Vector3(54f, -1.45f, 100f),
            new Vector3(54f, -1.45f, 40f), new Vector3(50f, -1.45f, 26f), new Vector3(48f, -1.45f, 10f), new Vector3(46.4f, -1.45f, 2.6f)
        };

        CanoeBoat riding, dockCanoe;
        int rideLeg; bool rideForward;
        Vector3 nearDock; bool atDock;

        void StartRide(CanoeBoat c)
        {
            riding = c;
            rideForward = !c.atMarket;
            rideLeg = 0;
            body.enabled = false;
            moveFinger = -1; lookFinger = -1; HideStick();
            ShowPlace(c.trip, "Tonatitlan");
        }

        void UpdateRide(float dt)
        {
            if (riding == null) return;
            var route = riding.route;
            int n = route.Length;
            int nextIdx = rideForward ? rideLeg + 1 : n - 2 - rideLeg;
            if (nextIdx < 0 || nextIdx >= n) { EndRide(); return; }
            var target = route[nextIdx];
            var pos = riding.t.position; pos.y = target.y;
            var to = target - pos;
            float step = riding.speed * dt;
            if (to.magnitude <= step) { riding.t.position = target; rideLeg++; if (rideLeg >= n - 1) EndRide(); return; }
            var dir = to.normalized;
            riding.t.position = pos + dir * step + new Vector3(0, Mathf.Sin(Time.time * 2.2f) * 0.04f, 0);
            riding.t.rotation = Quaternion.Slerp(riding.t.rotation, Quaternion.LookRotation(dir), Mathf.Clamp01(dt * 2.5f));
            player.position = riding.t.position + new Vector3(0, 0.1f - Eye + 1.05f, 0);   // the camera sits in the canoe
        }

        void EndRide()
        {
            var c = riding;
            riding = null;
            if (c == null) return;
            c.atMarket = rideForward;
            var end = rideForward ? c.route[c.route.Length - 1] : c.route[0];
            c.t.position = end;
            c.t.rotation = Quaternion.Euler(0, 0, 0);
            if (rideForward) PlacePlayer(c.dockB + new Vector3(0, 0.05f, 0), c.yawB);
            else PlacePlayer(c.dockA + new Vector3(0, 0.05f, 0), c.yawA);
        }


        // ---------- hero hangouts: two or three heroes together, and a short scene when you walk up ----------

        // branch: 0 always, 1/2 only after that answer; options: a choice. In an invitation scene: guest, a line someone other
        // than the scene's hero says ("@hector|S:..."): who is that hero's id, or empty with name set for a person who isn't a
        // hero ("@Bram's Ma|S:..."); feast, a line that plays only once the Tlaxcatlan feast is cleared ("F>...")
        class HangLine { public string who, text, name; public Emotion mood; public int branch; public string[] options; public bool guest, feast; public int weighed; public HangLine(string who, Emotion mood, string text) { this.who = who; this.mood = mood; this.text = text; } }

        /// <summary>True once the Tlaxcatlan feast (Bram and Durgan's first meeting) is cleared: "F>" scene lines play from then on.</summary>
        static bool FeastDone { get { return Game.Save != null && Game.Save.cleared != null && Game.Save.cleared.Contains(DurganFreed); } }   // owner, 26 Dec: the "F>" lines are Durgan's, so they wait for Act 2
        /// <summary>A line that doesn't play as things stand: "F>" before the feast, "W>" before The Night of the Weighing is won, "w>" after it.</summary>
        static bool Waits(HangLine l) { return (l.feast && !FeastDone) || (l.weighed != 0 && (l.weighed > 0) != WeighingDone); }
        static bool WeighingDone { get { return Game.Save != null && Game.Save.events != null && Game.Save.events.Exists(e => e != null && e.id == "weighing" && e.cleared.Contains("b12")); } }
        class Hangout { public string id; public bool night; public string[] members; public Vector3[] at; public float[] face; public Vector3 centre; public HangLine[] lines; }

        // DRAFT lines, sent to the owner for approval (19 Dec); change them here
        [NoAutoStaticsCleanup] static readonly Hangout[] Hangouts =
        {
            // owner, 26 Dec: campaign heroes only (Tochin replaces Lumen)
            new Hangout { id = "garden", night = false, members = new[] { "rowan", "pip" },
                at = new[] { new Vector3(-12f, 0f, 2.8f), new Vector3(-10.2f, 0f, 2.3f) }, face = new[] { 90f, -90f }, centre = new Vector3(-11.1f, 0f, 2.5f),
                lines = new[] { new HangLine("pip", Emotion.Happy, "Mazātl, do flowers have names?"), new HangLine("rowan", Emotion.Happy, "All of them. That one's Itzel. She's very old."),
                                new HangLine("pip", Emotion.Surprised, "She's smaller than me!"), new HangLine("rowan", Emotion.Neutral, "Being old isn't about size. Say good morning to her.") } },
            new Hangout { id = "spar", night = false, members = new[] { "durgan", "bram" },
                at = new[] { new Vector3(-13.6f, 0f, -11f), new Vector3(-10.4f, 0f, -11f) }, face = new[] { 90f, -90f }, centre = new Vector3(-12f, 0f, -11f),
                lines = new[] { new HangLine("durgan", Emotion.Angry, "Weaver! Tell Bram that one didn't count!"), new HangLine("bram", Emotion.Neutral, "It counted. Your foot left the ring."),
                                new HangLine("durgan", Emotion.Surprised, "The ring moved!"), new HangLine("bram", Emotion.Happy, "...Best of five?"), new HangLine("durgan", Emotion.Happy, "HA! Best of five!") } },
            // the feather-workers' plaza after dark (approved 20 Dec)
            new Hangout { id = "plaza_music", night = true, members = new[] { "lumen", "cuica" },
                at = new[] { new Vector3(-98.2f, 0f, 101.4f), new Vector3(-96.4f, 0f, 102.2f) }, face = new[] { 60f, 240f }, centre = new Vector3(-97.3f, 0f, 101.8f),
                lines = new[] { new HangLine("lumen", Emotion.Happy, "Cuica! The fast one again. The one that sounds like morning."), new HangLine("cuica", Emotion.Serious, "It is evening. I am a fire dancer. Evening is mine."),
                                new HangLine("lumen", Emotion.Neutral, "Then I'll play it slowly, and you can be a sunset."), new HangLine("cuica", Emotion.Embarrassed, "...That's good. I hate that it's good. Play."),
                                new HangLine("lumen", Emotion.Happy, "I'll only do the forty verses.") } },
            new Hangout { id = "tavern", night = true, members = new[] { "hildergrant", "bram", "marrek" },
                at = new[] { new Vector3(30.6f, 0f, 17f), new Vector3(31f, 0f, 18.5f), new Vector3(30.6f, 0f, 20f) }, face = new[] { -60f, -90f, -120f }, centre = new Vector3(29.6f, 0f, 18.5f),
                lines = new[] { new HangLine("hildergrant", Emotion.Happy, "Gentlemen. One more hand, and the pot is all yours."), new HangLine("bram", Emotion.Happy, "HA! You said that three hands ago!"),
                                new HangLine("marrek", Emotion.Confused, "I've seen this deck before. It had fewer aces."), new HangLine("hildergrant", Emotion.Happy, "Then it's a lucky deck. Shall we?") } },
            new Hangout { id = "stars", night = true, members = new[] { "tezca", "elden" },   // owner, 26 Dec: Tezca in place of Ishan (summoned heroes keep to their own scenes)
                at = new[] { new Vector3(8f, TempleTop, -70f), new Vector3(8f, TempleTop, -71.8f) }, face = new[] { -90f, -90f }, centre = new Vector3(7f, TempleTop, -70.9f),
                lines = new[] { new HangLine("tezca", Emotion.Surprised, "That one, Elden. It wasn't there last week."), new HangLine("elden", Emotion.Serious, "There's a record of it. A star that comes back every forty years."),
                                new HangLine("tezca", Emotion.Happy, "Forty years. Then we're lucky to see it."), new HangLine("elden", Emotion.Neutral, "We're lucky to see many things. Paint it down.") } },
        };

        readonly List<Hangout> activeHangouts = new List<Hangout>();
        readonly HashSet<string> hangoutsPlayed = new HashSet<string>();
        List<HangLine> scene;
        int sceneIdx;

        /// <summary>The hangouts that happen now: the right time of day and every member recruited. Their members stand together.</summary>
        void PrepareHangouts()
        {
            bool night = tod == Tod.Night;
            foreach (var h in Hangouts)
            {
                if (h.night != night) continue;
                // a hero in his own place at this hour (his personal area) skips the hangout
                bool busy = false;
                foreach (var m in h.members) { SpotDef ps; if (PersonalSpot(m, night, out ps)) { busy = true; break; } }
                if (busy) continue;
                bool all = true;
                foreach (var m in h.members) if (standees.Find(x => x.c.id == m || Game.Card(x.c.id) == m) == null) { all = false; break; }   // a form counts as his card (the prince is Tezca)
                if (!all) continue;
                for (int i = 0; i < h.members.Length; i++)
                {
                    var st = standees.Find(x => x.c.id == h.members[i] || Game.Card(x.c.id) == h.members[i]);
                    st.home = h.at[i]; st.target = h.at[i]; st.radius = 0f;
                    st.root.position = h.at[i];
                }
                activeHangouts.Add(h);
            }
        }

        Standee Member(string id) { return standees.Find(x => x.c.id == id || Game.Card(x.c.id) == id); }

        void UpdateHangouts()
        {
            if (scene != null || talkingTo != null || talkCitizen != null || riding != null) return;
            foreach (var h in activeHangouts)
            {
                if (hangoutsPlayed.Contains(h.id)) continue;
                var d = h.centre - player.position;
                if (Mathf.Abs(d.y) > 1.5f) continue;
                d.y = 0;
                if (d.magnitude > 4.5f) continue;
                hangoutsPlayed.Add(h.id);
                scene = new List<HangLine>(h.lines);
                sceneIdx = 0;
                foreach (var m in h.members) { var st = Member(m); if (st != null) { st.hop = 1f; st.talking = true; } }
                moveFinger = -1; lookFinger = -1; HideStick(); mouseLooking = false;
                talkBox.gameObject.SetActive(true);
                if (talkButtons != null) talkButtons.gameObject.SetActive(false);
                ShowSceneLine();
                return;
            }
        }

        void ShowSceneLine()
        {
            // lines for the answer you didn't pick are skipped
            // and lines that wait for the Tlaxcatlan feast, before it
            while (sceneIdx < scene.Count && ((scene[sceneIdx].branch != 0 && scene[sceneIdx].branch != sceneBranch) || Waits(scene[sceneIdx]))) sceneIdx++;
            if (sceneIdx >= scene.Count) { EndTalk(); return; }
            var l = scene[sceneIdx];
            if (l.options != null) { Narrate(l.text); ShowChoice(l.options); return; }
            if (string.IsNullOrEmpty(l.who) && string.IsNullOrEmpty(l.name)) { Narrate(l.text); return; }   // narration (invitation scenes)
            // a guest in an invitation scene (another hero, or someone who isn't one): his name and face in the box, no standee
            if (l.guest) { SayGuest(l.who, l.name, l.text, l.mood); return; }
            var who = Member(l.who);
            if (who == null) { SayGuest(l.who, l.name, l.text, l.mood); return; }   // not in the city: the line still shows
            who.hop = 0.6f;
            SayAs(who, l.text, l.mood);
        }

        // ---------- life: fireflies, birds, petals, and each hero's own touch ----------

        class Mote { public Transform t; public Renderer r; public Vector3 p, v; public float age, life, size, spin, seed; public Color c; public int kind; }
        readonly List<Mote> motes = new List<Mote>();
        readonly List<Mote> fireflies = new List<Mote>();
        class Bird { public Transform root, l, r; public float radius, height, speed, angle, flap; }
        readonly List<Bird> birds = new List<Bird>();
        float petalTimer;
        Transform lifeRoot;
        readonly Dictionary<Standee, float> emitTimers = new Dictionary<Standee, float>();
        Material mSoftAdd, mNote, mGlint, mCard, mHeart;
        Color heartTint = new Color(1f, 0.45f, 0.6f, 1f);
        Material mSparkleFx;
        static readonly Color SparkleTint = new Color(1f, 0.86f, 0.45f, 1f);

        void BuildLifeAmbient(Transform root)
        {
            lifeRoot = new GameObject("Life").transform;
            lifeRoot.SetParent(root, false);
            mSoftAdd = Unlit(Soft, Color.white, 2995);
            mNote = Unlit(CityTex.Note(), Color.white, 2996);
            mGlint = Unlit(CityTex.Glint(), Color.white, 2996);
            mCard = Unlit(CityTex.Card(), Color.white, 2996);
            // owner, 23 Dec: Muse's painted heart (as on the home screen and Interact), else the plain one tinted pink
            mHeart = Unlit(UI.PopHeart != null ? UI.PopHeart.texture : UI.Heart != null ? UI.Heart.texture : null, Color.white, 2997);
            heartTint = UI.PopHeart != null ? Color.white : new Color(1f, 0.45f, 0.6f, 1f);
            mSparkleFx = Unlit(UI.Sparkle != null ? UI.Sparkle.texture : null, Color.white, 2997);   // owner, 25 Dec: the younger heroes' tap sparkle
            if (Settings.BatterySaver) return;
            // fireflies at dusk and night: around the garden, the tree and the fountain
            if (tod == Tod.Dusk || tod == Tod.Night)
            {
                var areas = new[] { new Vector3(-12f, 0, 9f), new Vector3(13f, 0, 9f), new Vector3(0, 0, 0), new Vector3(-12f, 0, -11f) };
                for (int i = 0; i < 40; i++)
                {
                    var a = areas[i % areas.Length];
                    var m = NewMote(mGlint, new Color(0.85f, 1f, 0.45f, 1f), 0.22f, 0);
                    m.p = a + new Vector3(Random.Range(-5f, 5f), Random.Range(0.6f, 3.2f), Random.Range(-4f, 4f));
                    m.seed = Random.value * 100f; m.life = 1e9f;
                    fireflies.Add(m);
                }
            }
            // birds by day: a few dark shapes wheeling high over the city
            if (tod == Tod.Day || tod == Tod.Dawn)
            {
                var bm = Lit(null, C(40, 34, 40));
                for (int i = 0; i < 7; i++)
                {
                    var b = new Bird { radius = Random.Range(30f, 70f), height = Random.Range(22f, 40f), speed = Random.Range(0.12f, 0.22f) * (i % 2 == 0 ? 1 : -1), angle = Random.value * 6.3f, flap = Random.value * 6f };
                    b.root = new GameObject("Bird").transform; b.root.SetParent(lifeRoot, false);
                    b.l = Piece("WingL", Meshes.Wing(-1), bm, b.root).transform;
                    b.r = Piece("WingR", Meshes.Wing(1), bm, b.root).transform;
                    b.root.localScale = Vector3.one * 0.9f;
                    birds.Add(b);
                }
            }
        }

        Mote NewMote(Material mat, Color c, float size, int kind)
        {
            var go = Piece("Mote", Meshes.Quad(1f, 1f, 0.5f), mat, lifeRoot);
            var m = new Mote { t = go.transform, r = go.GetComponent<MeshRenderer>(), c = c, size = size, kind = kind };
            m.r.material.color = c;   // each mote has its own copy (it fades on its own)
            return m;
        }

        /// <summary>A short-lived particle: kind 1 rises (smoke, notes, bubbles), 2 falls and sways (petals), 3 bursts (sparks, hearts).</summary>
        void Spawn(Material mat, Color c, Vector3 at, Vector3 vel, float size, float life, int kind)
        {
            if (Settings.BatterySaver || motes.Count > 160) return;
            var m = NewMote(mat, c, size, kind);
            m.p = at; m.v = vel; m.life = life; m.spin = mat == mHeart ? Random.Range(-15f, 15f) : Random.Range(-90f, 90f); m.seed = Random.value * 10f;   // hearts stay nearly upright
            motes.Add(m);
        }

        /// <summary>What a hero does at his spot, made visible: smoke from Brannoc's oven, notes from Lumen and Noct, sparks at Garrick's wall...</summary>
        void HeroTouch(Standee s, float dt)
        {
            float rate; Material mat; Color col; Vector3 off, vel; float size, life; int kind;
            var p = s.root.position;
            switch (s.c.id)
            {
                case "lumen": rate = 0.9f; mat = mNote; col = new Color(1f, 0.85f, 0.4f, 1f); off = new Vector3(0, s.height * 0.75f, 0); vel = new Vector3(0, 0.6f, 0); size = 0.32f; life = 2.6f; kind = 1; break;
                case "noct": rate = 1.2f; mat = mNote; col = new Color(0.75f, 0.55f, 1f, 1f); off = new Vector3(0, s.height * 0.7f, 0); vel = new Vector3(0, 0.45f, 0); size = 0.3f; life = 3f; kind = 1; break;
                case "garrick": rate = 0.6f; mat = mGlint; col = new Color(1f, 0.6f, 0.2f, 1f); off = new Vector3(-0.6f, 1.1f, 0); vel = new Vector3(0, 1.6f, 0); size = 0.16f; life = 0.8f; kind = 3; break;
                case "ishan": rate = 0.8f; mat = mGlint; col = new Color(0.7f, 0.85f, 1f, 1f); off = new Vector3(0, s.height * 0.9f, 0); vel = Vector3.zero; size = 0.2f; life = 1.4f; kind = 4; break;
                case "rowan": rate = 0.7f; mat = mSoftAdd; col = new Color(1f, 0.75f, 0.85f, 0.9f); off = new Vector3(0, s.height * 0.8f, 0); vel = new Vector3(0, -0.2f, 0); size = 0.14f; life = 3f; kind = 2; break;
                case "ozric": rate = 0.8f; mat = mSoftAdd; col = new Color(0.55f, 0.95f, 0.5f, 0.7f); off = new Vector3(0.4f, 0.9f, 0); vel = new Vector3(0, 0.5f, 0); size = 0.16f; life = 2.2f; kind = 1; break;
                case "hildergrant": rate = 1.6f; mat = mCard; col = Color.white; off = new Vector3(0, s.height * 0.7f, 0); vel = new Vector3(0, 0.9f, 0); size = 0.32f; life = 1.6f; kind = 3; break;
                case "durgan": case "bram": rate = 1.4f; mat = mSoftAdd; col = new Color(0.85f, 0.75f, 0.6f, 0.35f); off = new Vector3(0, 0.15f, 0); vel = new Vector3(0, 0.3f, 0); size = 0.8f; life = 1.4f; kind = 1; break;   // dust from the sparring
                case "vesper": rate = 1.6f; mat = mSoftAdd; col = new Color(0.35f, 0.2f, 0.5f, 0.45f); off = new Vector3(0, 0.6f, 0); vel = new Vector3(0, 0.2f, 0); size = 0.7f; life = 2f; kind = 1; break;
                case "toma": rate = tod == Tod.Day ? 0f : 0.5f; mat = mSoftAdd; col = new Color(1f, 0.75f, 0.35f, 0.6f); off = new Vector3(0.3f, s.height * 0.55f, 0); vel = new Vector3(0, 0.25f, 0); size = 0.25f; life = 1.6f; kind = 1; break;
                default: return;
            }
            if (rate <= 0f) return;
            float t;
            emitTimers.TryGetValue(s, out t);
            t -= dt;
            if (t <= 0f)
            {
                t = 1f / rate * Random.Range(0.7f, 1.3f);
                var jitter = new Vector3(Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f));
                var v = vel + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.1f, 0.2f), Random.Range(-0.25f, 0.25f));
                if (kind == 3) v += new Vector3(Random.Range(-0.8f, 0.8f), 0, Random.Range(-0.8f, 0.8f));
                if (kind == 4) { jitter = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.3f, 0.5f), Random.Range(-0.8f, 0.8f)); }
                Spawn(mat, col, p + off + jitter, v, size, life, kind);
            }
            emitTimers[s] = t;
        }

        void UpdateMotes(float dt)
        {
            var cp = cam.transform.position;
            float time = Time.time;
            // fireflies drift and blink
            foreach (var m in fireflies)
            {
                var wob = new Vector3(Mathf.PerlinNoise(m.seed, time * 0.3f) - 0.5f, Mathf.PerlinNoise(m.seed + 5f, time * 0.25f) - 0.5f, Mathf.PerlinNoise(m.seed + 9f, time * 0.3f) - 0.5f);
                m.t.position = m.p + wob * 2.4f;
                float blink = Mathf.Clamp01(Mathf.Sin(time * 1.7f + m.seed * 3f) * 1.4f);
                var c = m.c; c.a = blink; m.r.material.color = c;
                m.t.localScale = Vector3.one * m.size * (0.6f + blink * 0.6f);
                m.t.rotation = Quaternion.LookRotation(m.t.position - cp);
            }
            // particles
            for (int i = motes.Count - 1; i >= 0; i--)
            {
                var m = motes[i];
                m.age += dt;
                float k = m.age / m.life;
                if (k >= 1f || m.t == null) { if (m.t != null) Object.Destroy(m.t.gameObject); motes.RemoveAt(i); continue; }
                if (m.kind == 2) { m.v.y = -0.35f; m.p += (m.v + new Vector3(Mathf.Sin(time * 2f + m.seed) * 0.4f, 0, Mathf.Cos(time * 1.6f + m.seed) * 0.3f)) * dt; }
                else if (m.kind == 3) { m.v.y -= 2.5f * dt; m.p += m.v * dt; }
                else m.p += m.v * dt;
                m.t.position = m.p;
                m.t.rotation = Quaternion.LookRotation(m.p - cp) * Quaternion.Euler(0, 0, m.spin * m.age);
                float grow = m.kind == 1 && m.c.a < 0.5f ? 1f + k * 1.4f : 1f;   // smoke and dust spread as they rise
                m.t.localScale = Vector3.one * m.size * grow * (m.kind == 4 ? Mathf.Sin(k * Mathf.PI) : 1f);
                var c = m.c; c.a = m.c.a * (k < 0.15f ? k / 0.15f : 1f - Mathf.Max(0f, k - 0.6f) / 0.4f); m.r.material.color = c;
            }
            // petals drift down from the great tree and the garden by day
            if (tod != Tod.Night && !Settings.BatterySaver && (petalTimer -= dt) <= 0f)
            {
                petalTimer = 0.25f;
                bool tree = Random.value < 0.6f;
                var at = tree ? new Vector3(13f + Random.Range(-4f, 4f), 7.5f, 9f + Random.Range(-4f, 4f)) : new Vector3(Random.Range(-16f, -7f), 3f, Random.Range(4f, 14f));
                var col = Random.value < 0.5f ? new Color(1f, 0.78f, 0.86f, 0.95f) : new Color(1f, 0.95f, 0.8f, 0.95f);
                if (tree && Random.value < 0.4f) col = new Color(0.55f, 0.8f, 0.35f, 0.95f);   // a leaf now and then
                Spawn(mSoftAdd, col, at, Vector3.zero, 0.16f, 9f, 2);
            }
            // birds wheel and flap
            foreach (var b in birds)
            {
                b.angle += b.speed * dt;
                b.flap += dt * 9f;
                var pos = new Vector3(Mathf.Cos(b.angle) * b.radius, b.height + Mathf.Sin(b.angle * 3f) * 2f, Mathf.Sin(b.angle) * b.radius - 20f);
                var tangent = new Vector3(-Mathf.Sin(b.angle), 0, Mathf.Cos(b.angle)) * Mathf.Sign(b.speed);
                b.root.position = pos;
                b.root.rotation = Quaternion.LookRotation(tangent);
                float f = Mathf.Sin(b.flap) * 30f;
                b.l.localRotation = Quaternion.Euler(0, 0, f); b.r.localRotation = Quaternion.Euler(0, 0, -f);
            }
        }

        // =====================================================================
        // the player
        // =====================================================================

        void BuildPlayer(Transform root)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(root, false);
            player = go.transform;
            body = go.AddComponent<CharacterController>();
            body.height = 1.75f; body.radius = 0.32f; body.center = new Vector3(0, 0.875f, 0);
            body.stepOffset = 0.42f; body.slopeLimit = 50f; body.skinWidth = 0.04f;
        }

        void PlacePlayer(Vector3 at, float faceYaw)
        {
            body.enabled = false;
            player.position = at;
            body.enabled = true;
            yaw = faceYaw; pitch = 4f; vy = 0f;
            UpdateCamera(0f);
            UpdateDistricts(0f, true);
        }

        /// <summary>Where to stand to greet a hero: 2.6 m out on his open side if that's clear, else the nearest clear spot round him
        /// (ground under you at his level, room to stand, nothing solid between you and him), so you never start behind a
        /// counter or inside a stall.</summary>
        Vector3 ArriveSpot(Standee s, Vector3 dir)
        {
            dir.y = 0; dir = dir.normalized;
            var first = s.home + dir * 2.6f + new Vector3(0, 0.05f, 0);
            bool was = body.enabled;
            body.enabled = false;   // the player's own collider mustn't count
            Physics.SyncTransforms();
            var chest = s.home + Vector3.up * 1.3f;
            Vector3 found = first;
            bool ok = false;
            foreach (float d in new[] { 2.6f, 3.4f, 4.2f })
            {
                for (int k = 0; k < 8 && !ok; k++)
                {
                    float turn = (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * 45f;
                    var at = s.home + Quaternion.Euler(0, turn, 0) * dir * d;
                    RaycastHit hit;
                    if (!Physics.Raycast(at + Vector3.up * 2.5f, Vector3.down, out hit, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Mathf.Abs(hit.point.y - s.home.y) > 0.6f) continue;   // a drop, a ledge or the water
                    at.y = hit.point.y + 0.05f;
                    if (Physics.CheckCapsule(at + Vector3.up * 0.45f, at + Vector3.up * 1.75f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Linecast(at + Vector3.up * Eye, chest, out hit, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(s.root)) continue;
                    found = at; ok = true;
                }
                if (ok) break;
            }
            body.enabled = was;
            return found;
        }

        /// <summary>Starts next to the hero you came from (looking at him), else on the terrace outside your room.</summary>
        void Arrive()
        {
            if (ArriveAt.HasValue) { var at0 = ArriveAt.Value; ArriveAt = null; PlacePlayer(at0, 0f); ShowPlace(PlaceName(player.position), "Tonatitlan"); return; }   // back from the farm view
            Standee s = null;
            if (from != null) s = standees.Find(x => x.c == from);
            if (s != null)
            {
                // stand on the open side of him: in front of him outside the courtyard (the temple, the causeway),
                // toward the terrace's middle up there, toward the open yard south of the fountain below
                var open = s.home.y > 1f ? new Vector3(0, s.home.y, 20f) : new Vector3(0, 0, -9f);
                var dir = open - s.home; dir.y = 0;
                if (s.home.z < -19f || Mathf.Abs(s.home.x) > 21.2f) dir = Quaternion.Euler(0, RoutineSpot(s.c.id, tod == Tod.Night).face, 0) * Vector3.forward;
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
                var at = ArriveSpot(s, dir);
                var look = s.home - at; look.y = 0;
                PlacePlayer(at, Quaternion.LookRotation(look).eulerAngles.y);
            }
            else PlacePlayer(new Vector3(0, Upper + 0.05f, 20.5f), 180f);
            ShowPlace(PlaceName(player.position), "Tonatitlan");
        }

        public override void Update()
        {
            if (world == null || player == null) return;
            if (LoadingScreen.Covering) return;   // its opening waits for the loading card to lift
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            ReadInput(dt);
            if (riding != null) { moveInput = Vector2.zero; UpdateRide(dt); }
            else if (seatedInBoat) moveInput = Vector2.zero;   // an invitation canoe trip: sitting still in the boat
            else Move(dt);
            UpdateWalkers(dt);
            UpdateCamera(dt);
            UpdateStandees(dt);
            UpdateHangouts();
            UpdateNear();
            UpdateNearAct();
            UpdateFishing(dt);
            UpdateBall(dt);
            UpdateRoutines();
            // UpdateMusic();   // off for now: turn back on with the owner's city_* tracks
            UpdateAmbience(dt);
            UpdateLife(dt);
            UpdateRealism(dt);
            UpdateWeather(dt);
            UpdateHud();
            UpdateTags();
            UpdateMap();
            UpdateFarmBeds();   // the crops in the Lodge beds keep growing while you watch
        }

        void ReadInput(float dt)
        {
            moveInput = Vector2.zero;
            float turn = 0f, tilt = 0f;
            PadMenus();   // a controller's d-pad, A and B on whatever list or panel is open
            if (GameRoot.I.ModalOpen) { moveFinger = -1; lookFinger = -1; HideStick(); mouseLooking = false; return; }   // the Go to list is open
            bool talking = talkingTo != null || talkCitizen != null || scene != null;

            // touch: a joystick for the left thumb, look-drag for the right
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (OverUi(t.fingerId)) continue;
                    if (talking) { EndTalk(); talking = false; continue; }   // a tap outside the text box ends the chat
                    if (t.position.x < Screen.width * 0.42f && moveFinger < 0) { moveFinger = t.fingerId; moveOrigin = t.position; ShowStick(t.position); }
                    else if (lookFinger < 0) { lookFinger = t.fingerId; lookLast = t.position; }
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == moveFinger) { moveFinger = -1; HideStick(); }
                    if (t.fingerId == lookFinger) lookFinger = -1;
                }
                else
                {
                    if (t.fingerId == moveFinger)
                    {
                        float radius = Screen.height * 0.11f;
                        var v = (t.position - moveOrigin) / radius;
                        if (v.magnitude > 1f) v = v.normalized;
                        moveInput = v;
                        MoveKnob(v);
                    }
                    else if (t.fingerId == lookFinger)
                    {
                        var d = t.position - lookLast; lookLast = t.position;
                        float k = 150f / Mathf.Max(1f, Screen.height);
                        turn += d.x * k; tilt += d.y * k;
                    }
                }
            }
            if (Input.touchCount == 0) { if (moveFinger >= 0) HideStick(); moveFinger = -1; lookFinger = -1; }

            // the mouse: drag on empty space to look (left or right button)
            if (Input.touchCount == 0)
            {
                bool down = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1);
                if (down && talking && !OverUi(-1)) { EndTalk(); talking = false; down = false; }   // a click outside the text box ends the chat
                if (down && !talking && !OverUi(-1)) { mouseLooking = true; mouseLast = Input.mousePosition; }
                if (mouseLooking && (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
                {
                    Vector2 mp = Input.mousePosition;
                    var d = mp - mouseLast; mouseLast = mp;
                    float k = 150f / Mathf.Max(1f, Screen.height);
                    turn += d.x * k; tilt += d.y * k;
                }
                else mouseLooking = false;
            }

            // the keyboard
            if (!talking)
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveInput.y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveInput.y -= 1f;
                if (Input.GetKey(KeyCode.D)) moveInput.x += 1f;
                if (Input.GetKey(KeyCode.A)) moveInput.x -= 1f;
                if (Input.GetKey(KeyCode.RightArrow)) turn += 110f * dt;
                if (Input.GetKey(KeyCode.LeftArrow)) turn -= 110f * dt;
                if (moveInput.magnitude > 1f) moveInput = moveInput.normalized;
                if (Input.GetKeyDown(KeyCode.E)) Interact();
            }
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) NextLine();

            PadPlay(dt, talking, ref turn, ref tilt);   // a controller's sticks and buttons

            if (!talking)
            {
                yaw += turn;
                pitch = Mathf.Clamp(pitch - tilt, -70f, 70f);
            }
        }

        bool Shift { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Pad.Run; } }

        static bool OverUi(int finger)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return finger >= 0 ? es.IsPointerOverGameObject(finger) : es.IsPointerOverGameObject();
        }

        void Jump()
        {
            if (body != null && body.isGrounded && talkingTo == null) vy = JumpSpeed;
        }

        void Move(float dt)
        {
            if (photo) { PhotoFly(dt); return; }
            if (sitting != null) { if (moveInput.sqrMagnitude > 0.25f) StandUp(); else { UpdateSit(dt); return; } }
            if (!body.enabled) return;
            bool run = running || Shift;
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            var v = (fwd * moveInput.y + right * moveInput.x) * (run ? RunSpeed : WalkSpeed);
            if (body.isGrounded && vy < 0f) vy = -2f;
            vy += Gravity * dt;
            v.y = vy;
            body.Move(v * dt);
            float speed = new Vector2(v.x, v.z).magnitude;
            if (body.isGrounded && speed > 0.2f)
            {
                float before = bobT;
                bobT += dt * speed * 2.2f;
                if (Mathf.Floor(before / Mathf.PI) != Mathf.Floor(bobT / Mathf.PI)) Footstep(run);   // one step per half bob
            }
            bobAmt = Mathf.Lerp(bobAmt, body.isGrounded && speed > 0.2f ? 1f : 0f, dt * 8f);
            // never fall out of the world
            if (player.position.y < -8f) PlacePlayer(new Vector3(0, 0.1f, -6f), 0f);
        }

        void UpdateCamera(float dt)
        {
            var eye = player.position + new Vector3(0, Eye, 0);
            if (Settings.HeadBob) eye += new Vector3(0, Mathf.Sin(bobT * 2f) * 0.045f * bobAmt, 0) + Quaternion.Euler(0, yaw, 0) * new Vector3(Mathf.Cos(bobT) * 0.03f * bobAmt, 0, 0);
            if (sitting != null) eye = sitting.at + new Vector3(0, 0.75f, 0);   // seated
            eye += photoOffset;   // photo mode floats the camera free
            Quaternion want = Quaternion.Euler(pitch, yaw, 0);
            var facing = talkingTo ?? (scene != null ? speaking : null);
            if (facing != null)
            {
                // ease the view toward his face while he talks
                var faceAt = facing.root.position + new Vector3(0, facing.height * 0.78f, 0);
                var look = Quaternion.LookRotation(faceAt - eye);
                want = Quaternion.Slerp(cam.transform.rotation, look, Mathf.Clamp01(dt * 4f));
                var e = want.eulerAngles; yaw = e.y; pitch = e.x > 180f ? e.x - 360f : e.x;
            }
            cam.transform.position = eye;
            cam.transform.rotation = want;
        }

        // =====================================================================
        // heroes
        // =====================================================================

        struct SpotDef { public Vector3 at; public float face, wander; public SpotDef(float x, float y, float z, float face, float wander) { at = new Vector3(x, y, z); this.face = face; this.wander = wander; } }

        /// <summary>
        /// Where each hero stands in stage 1 (approved placement, 19 Dec). Palace heroes have their real spots on the
        /// terrace and by the stairs; temple, market and street heroes wait in the courtyard for their districts:
        /// temple heroes at the parapet looking out to the temple, market heroes at the market corner, street heroes
        /// along the west wall. "face" is the way he looks (degrees, 0 = north), "wander" how far he strays.
        /// </summary>
        static SpotDef Spot(string id, bool night)
        {
            id = Game.Card(id);
            if (night)
                switch (id)
                {
                    case "tezca": return new SpotDef(-7f, TempleTop, -69f, 90f, 0.6f);        // keeping watch from the Sunwheel ledge
                    case "kemmet": return new SpotDef(-8.5f, Upper, 19.8f, 180f, 0.3f);      // the palace terrace's west end, under the roof where his scene is (owner, 23 Dec: the roof has no way up)
                    case "bartholomew": return new SpotDef(8.5f, 0f, -50.3f, 0f, 0.3f);       // guarding the temple door
                    case "ishan": return new SpotDef(8f, TempleTop, -70f, -90f, 0.5f);        // stargazing on the summit
                    case "noct": return new SpotDef(5.5f, 0f, -49.5f, 0f, 0.6f);              // playing on the temple steps
                    case "rowan": return new SpotDef(-4.8f, 0f, -1.5f, 90f, 0.6f);            // by the fountain
                    case "lumen": return new SpotDef(-6.2f, 0f, 3f, -90f, 0.8f);              // playing to the crickets in the garden
                    case "durgan": return new SpotDef(-7.2f, 0f, -15.2f, 90f, 0f);            // arm-wrestling by the torch
                    case "bram": return new SpotDef(-5.8f, 0f, -15.2f, -90f, 0f);
                    case "kael": return new SpotDef(-33f, 1.25f, 14f, 90f, 0.1f);             // alone on the canal bridge, over still water
                    case "marrek": return new SpotDef(-31.6f, 0f, 5.4f, 90f, 0.3f);           // by a "quiet" boat at the pier
                    case "kesh": return new SpotDef(42f, 0f, -27f, 90f, 0.2f);                // a shadowy corner of the market
                    case "toma": return new SpotDef(-2.4f, 0f, -27f, 90f, 1f);                // lighting the causeway lanterns
                    case "finn": return new SpotDef(-29f, 0f, -6f, 90f, 0.6f);                // at the canal's edge for a night swim
                }
            switch (id)
            {
                // courtyard
                case "rowan": return new SpotDef(-12f, 0f, 2.8f, 0f, 1.0f);           // Linden in the garden
                case "thane": return new SpotDef(13f, 0f, 6.2f, 180f, 0f);            // under the great tree; roots go deep
                case "lumen": return new SpotDef(0f, 0f, -4.6f, 180f, 1f);            // performing at the fountain
                case "durgan": return new SpotDef(-13.6f, 0f, -11f, 90f, 1.4f);       // the training yard
                case "bram": return new SpotDef(-10.4f, 0f, -11f, -90f, 1.4f);
                case "garrick": return new SpotDef(-18.6f, 0f, 9.5f, 90f, 1f);        // mending the west wall
                // palace
                case "kemmet": return new SpotDef(-14.2f, 2.5f, 20.5f, 180f, 0f);      // halfway up the west grand stair, in the shade (owner, 23 Dec)
                case "aurelian": return new SpotDef(-2.5f, Upper, 17.6f, 180f, 1.2f); // on the terrace over the courtyard
                case "caelum": return new SpotDef(4.5f, Upper, 18.2f, 200f, 1.2f);
                case "lucien": return new SpotDef(-18.6f, 0f, 16.6f, 180f, 0.4f);     // at the foot of the west stair
                case "hector": return new SpotDef(18.6f, 0f, 16.6f, 180f, 0.4f);      // at the foot of the east stair
                case "corin": return new SpotDef(-6f, 0f, 19.6f, 180f, 1f);           // under the colonnade
                case "pip": return new SpotDef(6f, 0f, 19.6f, 180f, 1f);
                case "tavi": return new SpotDef(12.5f, 0f, 18f, 180f, 1.2f);          // by the palace stair, where the messengers wait (was on the stair's bottom step, 23 Dec check)
                // temple
                case "tezca": return new SpotDef(-6f, 0f, -50.5f, 0f, 1.0f);                  // at the foot of the grand stair
                case "bartholomew": return new SpotDef(9.5f, TempleTop, -76f, -90f, 0.3f);     // at the shrine on the summit
                case "elden": return new SpotDef(-32.6f, 0f, -60.4f, 180f, 0.3f);              // the Scroll Archive by the plaza, inside the door (the temple's ledges are closed off since the stair got its side walls; 23 Dec check)
                case "ishan": return new SpotDef(3f, TempleTop, -83f, 180f, 0.6f);             // in the Sunwheel room
                case "noct": return new SpotDef(13f, 0f, -51f, -90f, 0.6f);                    // the plaza east of the temple stair (the ledges are closed off; 23 Dec check)
                case "nilo": return new SpotDef(23.4f, 0f, -50.0f, 180f, 0.8f);
                case "xico": return new SpotDef(36.5f, 0f, -82f, 90f, 0.6f);                 // spear drills along the Great Ball Court's wall (owner-approved 24 Dec)
                case "cuica": return new SpotDef(-5.0f, 0f, -51.2f, 0f, 0.8f);               // dancing at the foot of the temple steps, across from Tzayul's morning spot (owner-approved 24 Dec)
                case "ari": return new SpotDef(-29.0f, 0f, -18.5f, -90f, 0.5f);              // on the bank of the Racing Reach, watching the water (owner-approved 24 Dec)               // at the foot of his Dawn Mural on the temple's lowest wall
                case "lin": return new SpotDef(-21.5f, 0f, -49f, 180f, 0.4f);                // the open plaza in front of the temple, west of the gatehouse, facing the temple (moved 26 Dec: his first spot was inside the temple's lowest tier)
                case "tzayul": return new SpotDef(5.0f, 0f, -51.2f, 0f, 0.8f);                // practising proclamations at the foot of the temple steps (was inside the stair, 23 Dec check)
                // the market
                case "hildergrant": return new SpotDef(27f, 0f, -22.3f, 180f, 0.4f);     // at the dice table
                case "ozric": return new SpotDef(31f, 0f, -12f, -90f, 0.3f);             // behind his tea-and-hex stall
                case "griff": return new SpotDef(31f, 0f, 16.3f, -90f, 0.5f);            // leaning on the tavern counter
                case "jasper": return new SpotDef(27.6f, 0f, 20f, 90f, 0.6f);            // at the courier post
                case "brannoc": return new SpotDef(-28.6f, 0f, 3.2f, 90f, 0.5f);         // Suamo on the canal bank by the pier, watching the water
                case "kusi": return new SpotDef(28.2f, 0f, 22.4f, 180f, 0.6f);           // by the courier post, swapping road news with the messengers
                case "kesh": return new SpotDef(34f, 0f, -4f, 180f, 3f);                 // working the crowd
                case "kael": return new SpotDef(39f, 0f, -12f, -90f, 0.2f);              // at the blade-seller's stall
                case "renzo": return new SpotDef(31f, 0f, 10f, -90f, 0.4f);              // behind his food stall, the one nearest the tavern (his bond-3 place)
                case "breno": return new SpotDef(36.5f, 0f, 8f, 180f, 0.8f);             // loitering by the market, flipping his coin
                // the streets and canals
                case "marrek": return new SpotDef(-28.6f, 0f, 6.8f, 90f, 0.6f);          // at the canal pier
                case "finn": return new SpotDef(-31.2f, 0f, 3f, 90f, 0.6f);              // on the pier
                case "pizo": return new SpotDef(-29.4f, 0f, 10.2f, 90f, 0.6f);           // poking along the canal edge by the pier
                case "lanu": return new SpotDef(-14.5f, 0f, 5.2f, 120f, 0.5f);           // under the garden trees (he keeps to the shade)
                case "reyn": return new SpotDef(-26f, 2.5f, 24f, 180f, 0.4f);            // up on the lookout
                case "vesper": return new SpotDef(-45.4f, 0f, -16.25f, 90f, 0.2f);       // in the alley (was inside the house beside it, 23 Dec check)
                case "toma": return new SpotDef(-27.2f, 0f, -20f, 90f, 0.6f);            // at his lantern shop
            }
            // anyone new: a free place around the fountain
            int h = Mathf.Abs(id.GetHashCode()) % 12;
            float a = h * Mathf.PI * 2f / 12f;
            return new SpotDef(Mathf.Cos(a) * 8.5f, 0f, Mathf.Sin(a) * 8.5f, -a * Mathf.Rad2Deg - 90f, 1f);
        }

        /// <summary>How tall a hero's standee is, relative to the usual 2.1 m (the little ones smaller, the big ones bigger).</summary>
        static float Scale(string id)
        {
            id = Game.Card(id);
            switch (id)
            {
                case "pip": return 0.78f;
                case "toma": return 0.82f;
                case "tezca": return 0.86f;
                case "rowan": case "lumen": case "jasper": return 0.92f;
                case "brannoc": return 1.18f;
                case "durgan": case "garrick": case "bram": case "ari": return 1.12f;   // Ari: huge and stocky (owner, 24 Dec)
                case "thane": case "bartholomew": return 1.08f;
            }
            return 1f;
        }

        Material matShadow;

        void BuildStandees(Transform root)
        {
            matShadow = Unlit(Soft, new Color(0, 0, 0, 0.5f), 2003);
            foreach (var hs in Game.ActiveHeroes())   // one per card (shifts)
            {
                var c = Game.DB.Character(hs.id);
                if (c == null) continue;
                int wear = Game.Wearing(c, hs);
                var spr = c.Body(wear) ?? c.GetPortrait(wear);   // he wears the costume chosen on his Costumes tab
                if (spr == null) continue;
                var sp = RoutineSpot(c.id, tod == Tod.Night);
                var s = new Standee { c = c, home = sp.at, target = sp.at, seed = Random.value * 10f, radius = sp.wander, wait = Random.Range(1f, 5f) };
                var go = new GameObject(c.id);
                go.transform.SetParent(root, false);
                go.transform.position = sp.at;
                s.root = go.transform;
                // the cut-out: the full-body picture at its own shape, standing on the ground
                float hgt = 2.1f * Scale(c.id);
                float aspect = spr.rect.height > 0 ? spr.rect.width / spr.rect.height : 0.5f;
                float w = hgt * aspect;
                if (c.Body(wear) == null) { hgt = 1.6f; w = 1.6f; }   // a square portrait while full art is missing
                s.height = hgt;
                var card = new GameObject("Card");
                card.transform.SetParent(go.transform, false);
                s.card = card.transform;
                var artMat = new Material(UnlitShader);
                artMat.mainTexture = spr.texture;
                float lit = Mathf.Lerp(Shade, 1f, 0.45f);   // a little dimmer after dark, but still easy to see
                artMat.color = new Color(lit, lit, lit, 1f);
                artMat.renderQueue = 2960;
                s.front = Piece("Art", Meshes.Card(w, hgt, spr, 0f, 0f), artMat, card.transform);
                s.wear = wear;
                var sh = Piece("Shadow", Meshes.FlatQuad(w * 0.9f + 0.5f, 0.9f), matShadow, go.transform);
                sh.transform.localPosition = new Vector3(0, 0.03f, 0);
                // you can't walk through him
                var cc = go.AddComponent<CapsuleCollider>();
                cc.center = new Vector3(0, 0.9f, 0); cc.radius = 0.3f; cc.height = 1.8f;
                standees.Add(s);
            }
        }

        void UpdateStandees(float dt)
        {
            var camPosNow = cam.transform.position;
            foreach (var s in standees)
            {
                if (s.root == null) continue;
                // wander: pick a nearby point, stroll to it, wait, again (never while talking)
                if (!s.talking && s.radius > 0f)
                {
                    var to = s.target - s.root.position; to.y = 0;
                    if (to.magnitude > 0.05f)
                    {
                        float step = Mathf.Min(to.magnitude, 0.7f * dt);
                        s.root.position += to.normalized * step;
                    }
                    else if ((s.wait -= dt) <= 0f)
                    {
                        var r = Random.insideUnitCircle * s.radius;
                        s.target = s.home + new Vector3(r.x, 0, r.y);
                        s.wait = Random.Range(3f, 8f);
                    }
                }
                // always face you
                var d = camPosNow - s.root.position; d.y = 0;
                if (d.sqrMagnitude > 0.001f) s.card.rotation = Quaternion.LookRotation(-d);
                // breathe and bob a little (more while walking)
                float t = Time.time + s.seed;
                bool walking = (s.target - s.root.position).sqrMagnitude > 0.01f && !s.talking;
                // walking across your view he shows his side profile, facing the way he goes; standing, his front
                int want = 0;
                if (walking && s.radius > 0f)
                {
                    var mv = s.target - s.root.position; mv.y = 0;
                    var right = cam.transform.right; right.y = 0;
                    float side = Vector3.Dot(mv.normalized, right.normalized);
                    if (Mathf.Abs(side) > 0.4f) want = side > 0f ? 1 : -1;
                    else if (s.face != 0 && Mathf.Abs(side) > 0.2f) want = s.face;   // a little hysteresis
                }
                if (want != s.face)
                {
                    s.faceHold += dt;
                    if (want != 0 || s.faceHold > 0.15f) { SetFacing(s, want); s.faceHold = 0f; }
                }
                else s.faceHold = 0f;
                float breath = 1f + Mathf.Sin(t * 1.9f) * 0.012f;
                s.card.localScale = new Vector3(1f, Settings.BatterySaver ? 1f : breath, 1f);
                float hopY = 0f;
                if (s.hop > 0f) { s.hop = Mathf.Max(0f, s.hop - dt * 2.4f); hopY = Mathf.Sin((1f - s.hop) * Mathf.PI) * 0.35f; }
                s.card.localPosition = new Vector3(0, (walking ? Mathf.Abs(Mathf.Sin(t * 7f)) * 0.06f : 0f) + hopY, 0);
            }
        }

        /// <summary>Shows his front art or a side profile (made the first time it's needed; default outfit only).</summary>
        void SetFacing(Standee s, int face)
        {
            if (face != 0 && !s.sidesTried)
            {
                s.sidesTried = true;
                s.sideL = SidePiece(s, false);
                s.sideR = SidePiece(s, true);
            }
            if (face < 0 && s.sideL == null) face = 0;
            if (face > 0 && s.sideR == null) face = 0;
            s.face = face;
            if (s.front != null) s.front.SetActive(face == 0);
            if (s.sideL != null) s.sideL.SetActive(face < 0);
            if (s.sideR != null) s.sideR.SetActive(face > 0);
        }

        GameObject SidePiece(Standee s, bool right)
        {
            var spr = SideArt.ForOutfit(s.c, s.wear, false, right);
            if (spr == null || s.card == null) return null;
            float hgt = s.height;
            float aspect = spr.rect.height > 0 ? spr.rect.width / spr.rect.height : 0.5f;
            var mat = new Material(UnlitShader);
            mat.mainTexture = spr.texture;
            float lit = Mathf.Lerp(Shade, 1f, 0.45f);
            mat.color = new Color(lit, lit, lit, 1f);
            mat.renderQueue = 2960;
            var go = Piece(right ? "SideR" : "SideL", Meshes.Card(hgt * aspect, hgt, spr, 0f, 0f), mat, s.card);
            go.SetActive(false);
            return go;
        }

        /// <summary>The one action button: ride a canoe, use a map board, or talk to whoever is close.</summary>
        void Interact()
        {
            if (photo) return;
            if (sitting != null && near == null) { StandUp(); return; }
            if (dockCanoe != null && !float.IsNaN(dockCanoe.gateAt) && !WaterGateOpenNear(dockCanoe.route[2])) { GameRoot.I.Toast("The water gate is shut. Its winch is on the wall walk above it."); return; }
            if (dockCanoe != null) StartRide(dockCanoe);
            else if (nearBoard != null) ShowTravel();
            else if (near != null) StartTalk(near);
            else if (nearCitizen != null) StartCitizenTalk(nearCitizen);
            else if (nearAct != null) nearAct.use();
        }

        void UpdateNear()
        {
            near = null; nearBoard = null; dockCanoe = null; nearCitizen = null;
            if (talkingTo != null || talkCitizen != null || riding != null || scene != null) return;
            foreach (var cn in canoes)
            {
                var dock = cn.atMarket ? cn.dockB : cn.dockA;
                var d = dock - player.position; d.y = 0;
                if (Mathf.Abs(player.position.y - dock.y) < 1f && d.magnitude < 2.6f) { dockCanoe = cn; return; }
            }
            foreach (var b in boards)
            {
                var d = b.at - player.position; d.y = 0;
                if (Mathf.Abs(b.at.y - player.position.y) < 1.5f && d.magnitude < 3f) { nearBoard = b; return; }
            }
            float best = 3.2f;
            var p = player.position;
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            foreach (var s in standees)
            {
                var d = s.root.position - p;
                if (Mathf.Abs(d.y) > 1.5f) continue;
                d.y = 0;
                float dist = d.magnitude;
                if (dist > best) continue;
                if (dist > 1.2f && Vector3.Dot(fwd, d.normalized) < 0.3f) continue;   // roughly in front of you
                best = dist; near = s;
            }
            if (near == null) nearCitizen = NearestCitizen(p, fwd);
        }

        void UpdateLife(float dt)
        {
            // flames face you and flicker; torch lights breathe
            var cp = cam.transform.position;
            float t = Time.time;
            for (int i = 0; i < flames.Count; i++)
            {
                var f = flames[i];
                if (f == null) continue;
                var d = cp - f.position; d.y = 0;
                if (d.sqrMagnitude > 0.001f) f.rotation = Quaternion.LookRotation(-d);
                if (!Settings.BatterySaver) f.localScale = new Vector3(1f, 1f + Mathf.Sin(t * 9f + i * 1.7f) * 0.08f, 1f);
            }
            if (!Settings.BatterySaver)
                for (int i = 0; i < torches.Count; i++)
                    if (torches[i] != null) torches[i].intensity = look.torch * (0.88f + Mathf.PerlinNoise(t * 3f, i * 3.1f) * 0.24f);
            // the water drifts
            foreach (var m in waters) m.mainTextureOffset = new Vector2(t * 0.012f, t * 0.008f);
            if (!Settings.BatterySaver)
            {
                // plants and paper flags stir in the breeze
                for (int i = 0; i < swayers.Count; i++) if (swayers[i] != null) swayers[i].localScale = new Vector3(1f, 1f + Mathf.Sin(t * 1.3f + i) * 0.025f, 1f);
                for (int i = 0; i < swayFlags.Count; i++) if (swayFlags[i] != null) swayFlags[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 2.1f + i * 0.7f) * 14f, 0, 0);
                foreach (var st in standees) if (st.root != null && (st.root.position - cp).sqrMagnitude < 900f) HeroTouch(st, dt);
            }
            if (lifeRoot != null) UpdateMotes(dt);
            UpdateDistricts(dt, false);
            UpdatePalace(dt);
        }

        // =====================================================================
        // HUD
        // =====================================================================

        void BuildHud()
        {
            hud = UI.Fill(UI.Node("Hud", root));

            // top-left: back to the 2D lodge
            var back = UI.Button(hud, "‹ " + (from != null ? "Lodge" : "Back"), Leave, BtnStyle.Dark, 22);
            var brt = back.GetComponent<RectTransform>();
            UI.Place(brt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(170, 58));

            // top-centre: where you are (fades a few seconds after you arrive in a new place)
            var pl = UI.Node("Place", hud);
            UI.Place(pl, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(900, 110));
            placeGroup = pl.gameObject.AddComponent<CanvasGroup>();
            placeGroup.blocksRaycasts = false;
            placeText = UI.Text(pl, "", 46, UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold);
            UI.Fill(placeText.rectTransform, 0, 0, 0, 44); UI.Shadow(placeText, 3);
            placeSub = UI.Text(pl, "", 24, UI.Ink, TextAnchor.LowerCenter, true, FontStyle.Italic);
            UI.Fill(placeSub.rectTransform, 0, 60, 0, 6); UI.Shadow(placeSub, 2);
            BuildWeatherIcon(pl);   // the day's weather, just left of the place name

            // top-right: the beta tag and the time of day
            var tag = UI.Text(hud, "3D Lodge · Beta", 20, UI.GoldLight, TextAnchor.UpperRight, true, FontStyle.Bold);
            UI.Place(tag.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -22), new Vector2(400, 28)); UI.Shadow(tag, 2);
            clockText = UI.Text(hud, "", 20, UI.Ink, TextAnchor.UpperRight);
            UI.Place(clockText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -52), new Vector2(400, 28)); UI.Shadow(clockText, 2);
            clockText.raycastTarget = false; tag.raycastTarget = false;

            // the joystick (shown where the left thumb lands)
            stickBase = UI.Node("Stick", hud);
            stickBase.anchorMin = stickBase.anchorMax = new Vector2(0.5f, 0.5f);
            stickBase.sizeDelta = new Vector2(220, 220);
            var ring = UI.Image(stickBase, new Color(1f, 0.92f, 0.75f, 0.35f), UI.Ring, "Ring"); UI.Fill(ring.rectTransform); ring.raycastTarget = false;
            var disc = UI.Image(stickBase, new Color(0, 0, 0, 0.18f), UI.Circle, "Disc"); UI.Fill(disc.rectTransform, 10, 10, 10, 10); disc.raycastTarget = false;
            var knob = UI.Image(stickBase, new Color(1f, 0.85f, 0.5f, 0.85f), UI.Circle, "Knob"); knob.raycastTarget = false;
            stickKnob = knob.rectTransform;
            stickKnob.anchorMin = stickKnob.anchorMax = new Vector2(0.5f, 0.5f); stickKnob.sizeDelta = new Vector2(96, 96);
            stickBase.gameObject.SetActive(false);

            // bottom-right: Jump and Run
            controlsHolder = UI.Node("Controls", hud);
            UI.Place(controlsHolder, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 30), new Vector2(360, 160));
            var run = RoundButton(controlsHolder, "Run", new Vector2(-10, 10), 140, () => { running = !running; RefreshRun(); });
            runImg = run;
            RefreshRun();

            // the Talk button (above Run, when someone is close)
            talkHolder = UI.Node("TalkHolder", hud);
            UI.Place(talkHolder, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 210), new Vector2(380, 84));
            talkBtn = UI.Button(talkHolder, "Talk", Interact, BtnStyle.Gold, 26);
            UI.Fill(talkBtn.GetComponent<RectTransform>());
            talkText = talkBtn.GetComponentInChildren<Text>();
            talkHolder.gameObject.SetActive(false);

            // the keyboard hint (PC only), or the controller's when a pad is in use
            keysHint = UI.Text(hud, KeyboardHint, 19, UI.Mute, TextAnchor.LowerLeft);
            UI.Place(keysHint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 22), new Vector2(1100, 28));
            UI.Shadow(keysHint, 2); keysHint.raycastTarget = false;
            keysHint.gameObject.SetActive(!Application.isMobilePlatform);

            BuildTalkBox();
            BuildTags();
            BuildPhotoUi();
            BuildActivities();
            BuildBallUi();
            BuildMap();
        }

        // ---------- name tags over heroes ----------

        readonly Dictionary<Standee, Text> tags = new Dictionary<Standee, Text>();

        void BuildTags()
        {
            var holder = UI.Node("Tags", hud);
            holder.SetAsFirstSibling();   // under the buttons and the text box
            foreach (var st in standees)
            {
                var t = UI.Text(holder, st.c.ShortName, 26, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                t.rectTransform.sizeDelta = new Vector2(320, 40);
                t.raycastTarget = false;
                UI.Shadow(t, 3);
                tags[st] = t;
            }
        }

        void UpdateTags()
        {
            foreach (var kv in tags)
            {
                var st = kv.Key; var t = kv.Value;
                if (st.root == null || t == null) continue;
                var head = st.root.position + new Vector3(0, st.height + 0.3f, 0);
                float dist = Vector3.Distance(head, cam.transform.position);
                var sp = cam.WorldToScreenPoint(head);
                bool target = st == goTarget;
                bool show = talkingTo == null && talkCitizen == null && sp.z > 0f && (dist < 9f || target);
                t.gameObject.SetActive(show);
                if (!show) continue;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, new Vector2(sp.x, sp.y), null, out local);
                t.rectTransform.anchoredPosition = local;
                float a = target ? 1f : Mathf.Clamp01((9f - dist) / 3f);
                var c = target ? UI.GoldBright : (st == near ? Color.white : UI.GoldLight);
                t.color = new Color(c.r, c.g, c.b, a);
                t.fontSize = target || st == near ? 30 : 24;
            }
        }

        // ---------- the minimap and "Go to" ----------

        RectTransform map, mapPlayer, mapPalace, mapTemple, mapPrecinct;
        readonly Dictionary<Standee, Image> mapDots = new Dictionary<Standee, Image>();
        Standee goTarget;
        Transform goBeam;
        RectTransform guide; Text guideText; RectTransform guideArrow;
        float MapW = 210f, MapH = 268f;   // the baked city map makes it bigger and square (LodgeCityCityMap.cs)
        /// <summary>Which map shows: 0 the palace front and courtyard, 1 the causeway and the temple, 2 the palace precinct.</summary>
        int mapZone;
        static int ZoneOf(Vector3 p) { return p.z < -19.5f ? 1 : p.z > 36.2f ? 2 : 0; }
        // the area each map shows
        float X0 { get { return mapZone == 1 ? -38f : mapZone == 2 ? -50f : -52f; } }
        float X1 { get { return mapZone == 1 ? 38f : mapZone == 2 ? 50f : 49f; } }
        float Z0 { get { return mapZone == 1 ? -116f : mapZone == 2 ? 32f : -32f; } }
        float Z1 { get { return mapZone == 1 ? -18f : mapZone == 2 ? 108f : 38f; } }
        float MapScale { get { return Mathf.Min(MapW / (X1 - X0), MapH / (Z1 - Z0)); } }   // same scale both ways, centred

        Vector2 MapPos(Vector3 w)
        {
            float k = MapScale;
            return new Vector2((w.x - (X0 + X1) * 0.5f) * k, (w.z - (Z0 + Z1) * 0.5f) * k);
        }

        void MapRect(RectTransform parent, float x0, float x1, float z0, float z1, Color c)
        {
            var img = UI.Image(parent, c, UI.White, "Shape");
            img.raycastTarget = false;
            var a = MapPos(new Vector3(x0, 0, z0)); var b = MapPos(new Vector3(x1, 0, z1));
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = (a + b) * 0.5f;
            img.rectTransform.sizeDelta = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
        }

        void MapDisc(RectTransform parent, Vector3 at, float r, Color c)
        {
            var img = UI.Image(parent, c, UI.Circle, "Disc");
            img.raycastTarget = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = MapPos(at);
            float px = r * 2f * MapScale;
            img.rectTransform.sizeDelta = new Vector2(px, px);
        }

        void BuildMap()
        {
            // owner, 25 Dec: the whole city, baked from above, when it's been baked (LodgeCityCityMap.cs); else the island maps
            if (LoadCityMap())
            {
                MapW = MapH = UI.Phone ? 330f : 300f;
                BuildCityMinimap();
                BuildMapButtons();
                return;
            }
            var bg = UI.Image(hud, new Color(0.06f, 0.045f, 0.035f, 0.72f), UI.RoundedSmall, "Map");
            map = bg.rectTransform;
            UI.Place(map, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -86), new Vector2(MapW + 16, MapH + 16));
            UI.Outline(bg, UI.GoldDeep, 2);
            bg.raycastTarget = false;
            var stone = new Color(0.78f, 0.68f, 0.52f, 0.85f);
            var water = new Color(0.2f, 0.45f, 0.5f, 0.5f);

            mapZone = 0;
            mapPalace = UI.Fill(UI.Node("PalaceMap", map));
            MapRect(mapPalace, X0, X1, Z0, Z1, water);
            MapRect(mapPalace, 20f, MX1, MZ0, MZ1, new Color(0.62f, 0.5f, 0.36f, 0.75f));           // the market
            MapRect(mapPalace, -30f, -20f, SZ0, SZ1, new Color(0.6f, 0.52f, 0.4f, 0.75f));          // the streets (east bank)
            MapRect(mapPalace, SX0, -36f, SZ0, SZ1, new Color(0.5f, 0.42f, 0.34f, 0.75f));          // the houses (west bank)
            MapRect(mapPalace, -36f, -30f, -13.5f, -10.5f, stone); MapRect(mapPalace, -36f, -30f, 12.5f, 15.5f, stone);   // bridges
            MapRect(mapPalace, -24f, 24f, -22f, 38f, new Color(0.5f, 0.44f, 0.36f, 0.6f));          // the palace island
            MapRect(mapPalace, -20f, 20f, -18f, 22f, new Color(0.55f, 0.48f, 0.38f, 0.5f));        // the courtyard
            MapRect(mapPalace, -24f, 24f, 22f, 36f, new Color(0.42f, 0.34f, 0.28f, 0.85f));        // the palace
            MapRect(mapPalace, -6f, 6f, 22.6f, 32.6f, new Color(0.62f, 0.44f, 0.3f, 0.9f));         // your room
            MapRect(mapPalace, -10f, 10f, 16.5f, 22f, new Color(0.7f, 0.62f, 0.5f, 0.8f));          // the terrace
            MapRect(mapPalace, -18f, -10f, 19f, 22f, stone); MapRect(mapPalace, 10f, 18f, 19f, 22f, stone);
            MapRect(mapPalace, -21.2f, -20f, -19.2f, WestGate0, stone); MapRect(mapPalace, -21.2f, -20f, WestGate1, 22f, stone);
            MapRect(mapPalace, 20f, 21.2f, -19.2f, EastGate0, stone); MapRect(mapPalace, 20f, 21.2f, EastGate1, 22f, stone);
            MapRect(mapPalace, -21.2f, -5f, -19.2f, -18f, stone); MapRect(mapPalace, 5f, 21.2f, -19.2f, -18f, stone);
            MapRect(mapPalace, -4.6f, 4.6f, -20f, -19.2f, stone);                                    // the gate, out to the causeway
            MapRect(mapPalace, -17f, -7f, 4f, 14.4f, new Color(0.35f, 0.55f, 0.3f, 0.7f));           // the garden
            MapRect(mapPalace, -17f, -7f, -15f, -7f, new Color(0.85f, 0.75f, 0.5f, 0.6f));            // the training yard
            MapDisc(mapPalace, Vector3.zero, 3.4f, new Color(0.35f, 0.7f, 0.75f, 0.9f));              // the fountain
            MapDisc(mapPalace, new Vector3(13f, 0, 9f), 3f, new Color(0.3f, 0.55f, 0.28f, 0.9f));     // the great tree

            mapZone = 1;
            mapTemple = UI.Fill(UI.Node("TempleMap", map));
            MapRect(mapTemple, -38f, 38f, -116f, -18f, water);
            MapRect(mapTemple, -4.6f, 4.6f, -46f, -18f, stone);                                       // the causeway
            MapRect(mapTemple, -36f, 36f, -114f, -46f, new Color(0.55f, 0.48f, 0.38f, 0.8f));         // the plaza
            MapRect(mapTemple, GCx0, GCx1, GCz0, GCz1, new Color(0.85f, 0.78f, 0.66f, 0.9f));         // the Great Ball Court
            float[] half = { 28f, 23f, 18f, 13f };
            for (int i = 0; i < 4; i++) MapRect(mapTemple, -half[i], half[i], TZ - half[i], TZ + half[i], new Color(0.62f + i * 0.06f, 0.52f + i * 0.05f, 0.4f, 0.9f));
            MapRect(mapTemple, -4f, 4f, TZ + 13f, TZ + 32.2f, new Color(0.4f, 0.34f, 0.3f, 0.95f));   // the grand stair
            MapDisc(mapTemple, new Vector3(0, 0, TZ), 7.3f, new Color(1f, 0.78f, 0.3f, 0.95f));       // the Sunwheel room

            mapZone = 2;
            mapPrecinct = UI.Fill(UI.Node("PrecinctMap", map));
            var dark = new Color(0.42f, 0.34f, 0.28f, 0.9f);
            MapRect(mapPrecinct, -50f, 50f, 32f, 108f, water);
            MapRect(mapPrecinct, PX0, PX1, PZ0, PZ1, new Color(0.55f, 0.48f, 0.38f, 0.6f));             // the precinct
            MapRect(mapPrecinct, -24f, 24f, 32f, 36f, dark);                                            // the palace front
            MapRect(mapPrecinct, -AHx, AHx, AHz0, AHz1, dark);                                          // the audience hall
            MapRect(mapPrecinct, -20f, 20f, 55f, 80f, new Color(0.7f, 0.62f, 0.5f, 0.8f));              // the inner court
            MapRect(mapPrecinct, -9f, 9f, 61f, 74f, new Color(0.35f, 0.7f, 0.75f, 0.9f));               // its pool
            MapRect(mapPrecinct, -24f, -20f, 55f, 84f, stone); MapRect(mapPrecinct, 20f, 24f, 55f, 84f, stone); MapRect(mapPrecinct, -24f, 24f, 80f, 84f, stone);
            MapDisc(mapPrecinct, CouncilC, CouncilR, dark);                                             // the council chamber
            MapRect(mapPrecinct, 24f, PX1, 56f, 83f, new Color(0.35f, 0.55f, 0.3f, 0.75f));             // the house of birds
            MapRect(mapPrecinct, PX0, 24f, 84f, PZ1, new Color(0.35f, 0.58f, 0.3f, 0.75f));             // the gardens
            MapRect(mapPrecinct, -26f, -12f, 85.5f, 91.5f, new Color(0.35f, 0.7f, 0.75f, 0.9f)); MapRect(mapPrecinct, 7f, 19f, 85.5f, 90.5f, new Color(0.35f, 0.7f, 0.75f, 0.9f));
            MapRect(mapPrecinct, 24f, PX1, 84f, PZ1, dark);                                             // the royal wing
            MapRect(mapPrecinct, PX0 - 1f, PX1 + 1f, PZ1 - 0.6f, PZ1 + 0.6f, stone); MapRect(mapPrecinct, PX0 - 0.6f, PX0 + 0.6f, PZ0, PZ1, stone); MapRect(mapPrecinct, PX1 - 0.6f, PX1 + 0.6f, PZ0, PZ1, stone);
            mapZone = 0;

            foreach (var st in standees)
            {
                var d = UI.Image(map, ElementInfo.Color(st.c.element), UI.Circle, "Dot");
                d.raycastTarget = false;
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                d.rectTransform.sizeDelta = new Vector2(9, 9);
                mapDots[st] = d;
            }
            var me = UI.Image(map, Color.white, UI.Triangle, "You");
            me.raycastTarget = false;
            mapPlayer = me.rectTransform;
            mapPlayer.anchorMin = mapPlayer.anchorMax = new Vector2(0.5f, 0.5f);
            mapPlayer.sizeDelta = new Vector2(18, 14);

            BuildMapButtons();
        }

        void BuildMapButtons()
        {
            // Find people under the map (owner, 25 Dec: was "Go to…")
            var go = UI.Button(hud, "Find people", ShowGoTo, BtnStyle.Dark, 22);
            UI.Place(go.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -86 - MapH - 26), new Vector2(MapW + 16, 56));
            // fast travel from anywhere: the map boards' list (owner's plan, 20 Dec)
            var ft = UI.Button(hud, "Fast travel", ShowTravel, BtnStyle.Dark, 22);
            UI.Place(ft.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -86 - MapH - 26 - 64), new Vector2(MapW + 16, 56));
            fastTravelBtn = ft.gameObject;

            // the guide: an arrow and a name under the place title, while you're heading somewhere
            guide = UI.Node("Guide", hud);
            UI.Place(guide, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(420, 80));
            var arrow = UI.Image(guide, UI.GoldBright, UI.Triangle, "Arrow");
            arrow.raycastTarget = false;
            guideArrow = arrow.rectTransform;
            UI.Place(guideArrow, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40, 0), new Vector2(44, 34));
            guideText = UI.Text(guide, "", 26, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Fill(guideText.rectTransform, 80, 0, 0, 0); UI.Shadow(guideText, 2); guideText.raycastTarget = false;
            guide.gameObject.SetActive(false);
        }

        void SetGoTo(Standee st)
        {
            if (goBeam != null) { flames.Remove(goBeam); Object.Destroy(goBeam.gameObject); goBeam = null; }
            goTarget = st;
            guide.gameObject.SetActive(st != null);
            if (st == null) return;
            // a column of soft gold light over him, so he's easy to spot from afar
            var beam = Piece("GuideBeam", Meshes.Quad(1.4f, 9f, 0f), Unlit(Soft, new Color(1f, 0.85f, 0.45f, 0.4f), 2993), st.root);
            beam.transform.localPosition = new Vector3(0, st.height * 0.6f, 0);
            goBeam = beam.transform;
            flames.Add(goBeam);
        }

        void UpdateMap()
        {
            if (cityMap != null) { UpdateCityMinimap(); UpdateGuide(); return; }
            mapZone = ZoneOf(player.position);
            mapPalace.gameObject.SetActive(mapZone == 0);
            mapTemple.gameObject.SetActive(mapZone == 1);
            mapPrecinct.gameObject.SetActive(mapZone == 2);
            foreach (var kv in mapDots)
            {
                if (kv.Key.root == null) continue;
                var wp = kv.Key.root.position;
                bool inZone = ZoneOf(wp) == mapZone;
                kv.Value.gameObject.SetActive(inZone || kv.Key == goTarget);
                var mp = MapPos(wp);
                kv.Value.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(mp.x, -MapW * 0.5f, MapW * 0.5f), Mathf.Clamp(mp.y, -MapH * 0.5f, MapH * 0.5f));
                bool t = kv.Key == goTarget;
                kv.Value.rectTransform.sizeDelta = t ? new Vector2(16, 16) : new Vector2(9, 9);
                if (t) kv.Value.color = UI.GoldBright;
            }
            var me = MapPos(player.position);
            mapPlayer.anchoredPosition = new Vector2(Mathf.Clamp(me.x, -MapW * 0.5f, MapW * 0.5f), Mathf.Clamp(me.y, -MapH * 0.5f, MapH * 0.5f));   // out on the lake: at the map's edge
            mapPlayer.localEulerAngles = new Vector3(0, 0, 90f - yaw);   // the triangle points along your view
            UpdateGuide();
        }

        void UpdateGuide()
        {
            if (goTarget != null)
            {
                var d = goTarget.root.position - player.position; d.y = 0;
                float dist = d.magnitude;
                if (dist < 3f) { SetGoTo(null); return; }   // you've arrived
                float ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - yaw;   // relative to where you're looking
                guideArrow.localEulerAngles = new Vector3(0, 0, 90f - ang);
                guideText.text = goTarget.c.ShortName + "  ·  " + Mathf.RoundToInt(dist) + " m";
            }
        }

        Image RoundButton(RectTransform parent, string label, Vector2 pos, float size, Action onTap)
        {
            var img = UI.Image(parent, new Color(0.08f, 0.06f, 0.05f, 0.6f), UI.Circle, label);
            UI.Place(img.rectTransform, new Vector2(1, 0), new Vector2(1, 0), pos, new Vector2(size, size));
            var ring = UI.Image(img.transform, new Color(1f, 0.8f, 0.42f, 0.9f), UI.Ring, "Ring"); UI.Fill(ring.rectTransform); ring.raycastTarget = false;
            var t = UI.Text(img.transform, label.ToUpperInvariant(), 22, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(t.rectTransform); t.raycastTarget = false;
            UI.Click(img, () => onTap());
            return img;
        }

        void RefreshRun()
        {
            if (runImg != null) runImg.color = running ? new Color(0.62f, 0.42f, 0.1f, 0.85f) : new Color(0.08f, 0.06f, 0.05f, 0.6f);
        }

        void ShowStick(Vector2 screen)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, screen, null, out local);
            stickBase.anchoredPosition = local;
            stickKnob.anchoredPosition = Vector2.zero;
            stickBase.gameObject.SetActive(true);
        }

        void MoveKnob(Vector2 v) { if (stickKnob != null) stickKnob.anchoredPosition = v * 70f; }
        void HideStick() { if (stickBase != null) stickBase.gameObject.SetActive(false); }

        // ---------- footsteps and ambience ----------

        AudioSource sfxSource, ambA, ambB;
        AudioClip stepStone, stepWood;
        string ambKey;
        float ambFade = 1f;

        void BuildSound()
        {
            stepStone = Resources.Load<AudioClip>("Audio/Lodge3D/step_stone");
            stepWood = Resources.Load<AudioClip>("Audio/Lodge3D/step_wood");
            sfxSource = world.AddComponent<AudioSource>(); sfxSource.playOnAwake = false;
            ambA = world.AddComponent<AudioSource>(); ambA.loop = true; ambA.playOnAwake = false; ambA.volume = 0f;
            ambB = world.AddComponent<AudioSource>(); ambB.loop = true; ambB.playOnAwake = false; ambB.volume = 0f;
        }

        /// <summary>Wood in your room and on the piers, stone everywhere else; each step a slightly different pitch.</summary>
        void Footstep(bool run)
        {
            if (sfxSource == null) return;
            var p = player.position;
            bool wood = (p.y > Upper - 0.5f && p.z > 22.3f && p.z < 33f) || p.x > MX1 - 0.4f || (p.x > 34.3f && p.x < 43.3f && p.z > 14.3f && p.z < 23.3f) || (p.x > -33.2f && p.x < -30f && p.z > 2f && p.z < 6f);
            var clip = wood ? stepWood : stepStone;
            if (clip == null) return;
            sfxSource.pitch = Random.Range(0.9f, 1.1f) * (run ? 1.08f : 1f);
            sfxSource.PlayOneShot(clip, (run ? 0.42f : 0.32f) * AudioManager.I.SfxVolume);
            PuddleStep(run);
        }

        /// <summary>Each district's ambience loops softly under the music and fades into the next as you cross:
        /// market chatter, canal water, temple wind and chimes, the courtyard fountain (birds by day, crickets by night).</summary>
        void UpdateAmbience(float dt)
        {
            if (ambA == null) return;
            var p = player.position;
            string key = p.z < -19.5f ? "amb_temple" : p.x > 20.4f ? "amb_market" : p.x < -20.4f ? "amb_canal" : (tod == Tod.Night ? "amb_courtyard_night" : "amb_courtyard_day");
            if (riding != null) key = "amb_canal";
            if (key != ambKey)
            {
                ambKey = key;
                var clip = Resources.Load<AudioClip>("Audio/Lodge3D/" + key);
                // the new loop starts on the quiet source and the two cross-fade
                var tmp = ambA; ambA = ambB; ambB = tmp;
                ambA.clip = clip; ambA.volume = 0f;
                if (clip != null) ambA.Play();
                ambFade = 0f;
            }
            ambFade = Mathf.Min(1f, ambFade + dt / 1.5f);
            float full = 0.55f * AudioManager.I.SfxVolume;
            ambA.volume = full * ambFade;
            ambB.volume = full * (1f - ambFade);
            if (ambFade >= 1f && ambB.isPlaying) ambB.Stop();
        }

        string musicZone;

        /// <summary>Each district can have its own track: Resources/Music/city_palace, city_market, city_streets, city_temple
        /// (the owner's placeholders, kept out of git). Without one, the lodge music plays.</summary>
        void UpdateMusic()
        {
            var p = player.position;
            string zone = p.z < -19.5f ? "temple" : p.x > 20.4f ? "market" : p.x < -20.4f ? "streets" : "palace";
            if (zone == musicZone) return;
            musicZone = zone;
            var clip = Resources.Load<AudioClip>("Music/city_" + zone) ?? Game.DB.LodgeMusic;
            if (clip != null && AudioManager.I.CurrentClip != clip) AudioManager.I.PlayMusicClip(clip);
        }

        void ShowPlace(string place, string sub)
        {
            currentPlace = place;
            placeText.text = place;
            placeSub.text = sub;
            placeShown = Time.time;
        }

        string PlaceName(Vector3 p)
        {
            var room = RoomName(p);
            if (room != null) return room;
            if (p.z < -46f)
            {
                if (p.y > TempleTop - 0.5f) return new Vector2(p.x, p.z - TZ).magnitude < 7.3f ? "Sunwheel Room" : "Temple Summit";
                return p.y > 1f ? "The Grand Stair" : "Temple Plaza";
            }
            if (p.z < -19.5f) return "Causeway";
            if (p.z > 36.2f) return "Palace Precinct";
            if (p.x > 20.4f) return p.x > MX1 ? "Market Pier" : "The Market";
            if (p.x < -20.4f) return p.x < -30f && p.x > -36f ? "Canal Bridge" : "Streets and Canals";
            if (p.y > Upper - 0.5f && p.z > 22.3f) return "Your Room";
            if (p.y > Upper - 0.5f && p.z > 16f) return "Palace Terrace";
            if (p.z > 18.5f && Mathf.Abs(p.x) > 10f) return "Grand Stair";
            return "Palace Courtyard";
        }

        void UpdateHud()
        {
            string place = PlaceName(player.position);
            if (place != currentPlace) ShowPlace(place, place == "Sunwheel Room" ? ShardsRestored() + " of 8 shards restored" : "Tonatitlan");
            float age = Time.time - placeShown;
            PlaceWeatherIcon();
            placeGroup.alpha = age < 3f ? Mathf.Clamp01(age * 3f) : Mathf.Clamp01(1f - (age - 3f) / 0.8f);
            clockText.text = (tod == Tod.Dawn ? "Dawn" : tod == Tod.Day ? "Day" : tod == Tod.Dusk ? "Dusk" : "Night") + " · " + DateTime.Now.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);

            bool talking = talkingTo != null || talkCitizen != null || scene != null;
            controlsHolder.gameObject.SetActive(!talking && riding == null && !Pad.Active);
            if (fastTravelBtn != null) fastTravelBtn.SetActive(!talking && CanFastTravel);   // the on-screen Run button hides while a controller is in use
            UpdatePadPrompts();
            talkHolder.gameObject.SetActive(!talking && riding == null && fishing == FishState.Off && (near != null || nearBoard != null || dockCanoe != null || nearCitizen != null || nearAct != null || sitting != null));
            if (talkText != null)
            {
                string key = Pad.Key("E", 'A');
                if (dockCanoe != null) talkText.text = (dockCanoe.route == FarmRoute ? (dockCanoe.atMarket ? "Canoe back to the market" : "Canoe to the chinampa fields") : "Ride a canoe") + key;
                else if (nearBoard != null) talkText.text = "Use the map board" + key;
                else if (near != null) talkText.text = "Talk to " + near.c.ShortName + key;
                else if (nearCitizen != null) talkText.text = "Talk to the " + nearCitizen.type.name + key;
                else if (sitting != null) talkText.text = "Stand up" + key;
                else if (nearAct != null) talkText.text = nearAct.label + key;
            }
        }

        // =====================================================================
        // talking
        // =====================================================================

        const float K = 1.2f;
        static Sprite Vn(string name) { return Resources.Load<Sprite>("UI/VN/" + name); }
        static readonly Color Bone = new Color32(242, 230, 216, 255);

        /// <summary>The Sun Temple text box from the story scenes, without the stage: his face, his nameplate, the line,
        /// and Hero page / Bye above the box's right end.</summary>
        void BuildTalkBox()
        {
            var boxArt = Vn("vn_dialogue_box");
            var boxImg = UI.Image(hud, boxArt != null ? Color.white : new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.96f), boxArt, "TalkBox");
            if (boxArt != null) { boxImg.type = Image.Type.Sliced; boxImg.pixelsPerUnitMultiplier = 1f / K; }
            talkBox = boxImg.rectTransform;
            talkBox.anchorMin = new Vector2(0, 0); talkBox.anchorMax = new Vector2(1, 0); talkBox.pivot = new Vector2(0.5f, 0);
            talkBox.sizeDelta = new Vector2(0, 302f * K); talkBox.anchoredPosition = Vector2.zero;
            UI.Click(boxImg, NextLine, false);

            var holder = UI.Node("Portrait", talkBox);
            portraitHolder = holder.gameObject;
            UI.Place(holder, new Vector2(0, 1), new Vector2(0, 1), new Vector2(184 * K, -86 * K), new Vector2(200 * K, 194 * K));
            var well = UI.Fill(UI.Node("Well", holder), 19 * K, 19 * K, 20 * K, 18 * K);
            well.gameObject.AddComponent<RectMask2D>();
            face = UI.Fill(UI.Node("Face", well)).gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            var frameArt = Vn("vn_portrait_frame");
            if (frameArt != null) { var fr = UI.Image(holder, Color.white, frameArt, "Frame"); UI.Fill(fr.rectTransform); fr.raycastTarget = false; }

            var plateArt = Vn("vn_nameplate");
            var plate = UI.Image(talkBox, plateArt != null ? Color.white : UI.BannerRed, plateArt, "Nameplate").rectTransform;
            namePlate = plate.gameObject;
            UI.Place(plate, new Vector2(0, 1), new Vector2(0, 1), new Vector2(98 * K, 2 * K), new Vector2(376 * K, 86 * K));
            emblemL = UI.Image(plate, Color.white, null, "EmblemL"); emblemL.preserveAspect = true;
            UI.Place(emblemL.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(50 * K, -45 * K), new Vector2(80 * K, 80 * K));
            emblemR = UI.Image(plate, Color.white, null, "EmblemR"); emblemR.preserveAspect = true;
            UI.Place(emblemR.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(324 * K, -45 * K), new Vector2(80 * K, 80 * K));
            emblemR.rectTransform.localScale = new Vector3(-1, 1, 1);
            nameText = UI.Text(plate, "", 40, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(nameText.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(188 * K, -45 * K), new Vector2(186 * K, 56 * K));
            nameText.resizeTextForBestFit = true; nameText.resizeTextMinSize = 18; nameText.resizeTextMaxSize = 40;

            bodyText = UI.Text(talkBox, "", 32, Bone, TextAnchor.UpperLeft);
            UI.Fill(bodyText.rectTransform, 408 * K, 126 * K, 210 * K, 22 * K);
            bodyText.raycastTarget = false;

            // Hero page and Bye, just above the box's right end
            var row = UI.Node("TalkButtons", talkBox);
            talkButtons = row;
            UI.Place(row, new Vector2(1, 1), new Vector2(1, 0), new Vector2(-200 * K, 10), new Vector2(1050, 64));
            UI.HLayout(row, 14, 0, TextAnchor.MiddleRight);
            UI.Size(UI.Button(row, "Hero page", () => { var c = talkingTo != null ? talkingTo.c : null; if (c != null) { HeroDetailScreen.StartTab = 3; GameRoot.I.Navigate(ScreenId.HeroDetail, c); } }, BtnStyle.Dark, 22), 210, 60);
            heartBtn = UI.Button(row, "Give a heart", GiveHeart, BtnStyle.Gold, 22);
            UI.Size(heartBtn, 250, 60);
            heartText = heartBtn.GetComponentInChildren<Text>();
            UI.Size(UI.Button(row, "Gift", ShowGifts, BtnStyle.Dark, 22), 140, 60);
            UI.Size(UI.Button(row, "Bye", EndTalk, BtnStyle.Dark, 22), 150, 60);
            AddInviteButton(row);

            talkBox.gameObject.SetActive(false);
        }

        Button heartBtn; Text heartText;
        RectTransform talkButtons;

        void RefreshHeart()
        {
            if (talkingTo == null || heartText == null) return;
            int left = Game.PetsLeft(talkingTo.c.id);
            heartText.text = left > 0 ? "Give a heart (" + left + ")" : "No hearts left today";
            heartBtn.interactable = left > 0;
            RefreshInvite();
        }

        /// <summary>Today's heart, given here like in the 2D lodge: hearts float up from him and he answers happily.</summary>
        void GiveHeart()
        {
            if (talkingTo == null) return;
            var c = talkingTo.c;
            bool bondUp;
            if (Game.Pet(c.id, out bondUp))
            {
                AudioManager.I.Sfx("heart");
                bool spk = UI.TapSparkle(c.id);   // owner, 25 Dec: one gold sparkle for a hero under 18, hearts for adults
                for (int i = 0; i < (spk ? 1 : 7); i++)
                    Spawn(spk ? mSparkleFx : mHeart, spk ? SparkleTint : heartTint, talkingTo.root.position + new Vector3(Random.Range(-0.4f, 0.4f), talkingTo.height * 0.7f, Random.Range(-0.2f, 0.2f)), new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(2.2f, 3.2f), Random.Range(-0.3f, 0.3f)), 0.3f, 1.4f, 3);
                talkingTo.hop = 1f;
                GameRoot.I.Toast("+" + Game.DB.interactBondPerTap + " bond with " + c.ShortName + (bondUp ? ". Bond rose to " + Game.Owned(c.id).bond + "! New stories may be open." : ""));
                if (bondUp) AudioManager.I.Sfx("buff");
                if (pool.Count > 0) { lastLine = Random.Range(0, pool.Count); Say(pool[lastLine].text, Emotion.Happy); }
            }
            else GameRoot.I.Toast(Game.HeartsLeftToday() <= 0 ? "All of today's hearts are given. Come back tomorrow!" : c.ShortName + " has had all his hearts today.");
            RefreshHeart();
        }

        /// <summary>Gifts, as in the 2D lodge: a Honey Treat, or the gold gift.</summary>
        void ShowGifts()
        {
            if (talkingTo == null) return;
            var c = talkingTo.c;
            var h = Game.Owned(c.id);
            bool maxed = h == null || h.bond >= Game.BondCap(h.id);
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, "A gift for " + c.ShortName);
            GameRoot.ModalText(m, maxed ? c.ShortName + "'s bond is already at its highest." : "Gifts raise his bond. Honey Treats come from the Shop.", 22, UI.Mute);
            var treat = UI.Button(m, "Honey Treat  (you have " + Game.Save.treats + ")  ·  +" + Shop.GiftBond(c.id, true) + " bond", () => { GameRoot.I.CloseModal(); Gift(true); }, BtnStyle.Gold, 24);
            UI.Size(treat, -1, 64); treat.interactable = !maxed && Game.Save.treats > 0;
            var gold = UI.Button(m, "Cacao gift  (" + Game.DB.giftCost.ToString("N0") + " beans)  ·  +" + Shop.GiftBond(c.id, false) + " bond", () => { GameRoot.I.CloseModal(); Gift(false); }, BtnStyle.Dark, 24);
            UI.Size(gold, -1, 64); gold.interactable = !maxed && Game.Save.gold >= Game.DB.giftCost;
            AddFishGifts(m, c, maxed);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        void Gift(bool treat)
        {
            if (talkingTo == null) return;
            var c = talkingTo.c;
            bool used, up;
            if (treat) up = Shop.UseTreat(c.id, out used);
            else
            {
                var h = Game.Owned(c.id);
                used = h != null && h.bond < Game.BondCap(h.id) && Game.Save.gold >= Game.DB.giftCost;
                up = false;
                if (used) { Game.Save.gold -= Game.DB.giftCost; up = Game.AddBond(c.id, Shop.GiftBond(c.id, false)); Game.Commit(); }
            }
            if (!used) return;
            AudioManager.I.Sfx("heart");
            bool spk2 = UI.TapSparkle(c.id);
            for (int i = 0; i < (spk2 ? 1 : 10); i++)
                Spawn(spk2 ? mSparkleFx : mHeart, spk2 ? SparkleTint : heartTint, talkingTo.root.position + new Vector3(Random.Range(-0.5f, 0.5f), talkingTo.height * 0.7f, Random.Range(-0.2f, 0.2f)), new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(2.4f, 3.6f), Random.Range(-0.3f, 0.3f)), 0.34f, 1.5f, 3);
            talkingTo.hop = 1f;
            GameRoot.I.Toast("+" + Shop.GiftBond(c.id, treat) + " bond with " + c.ShortName + (up ? ". Bond rose to " + Game.Owned(c.id).bond + "! New stories may be open." : ""));
            if (up) AudioManager.I.Sfx("buff");
            Say(pool.Count > 0 ? pool[Random.Range(0, pool.Count)].text : "For me? Thank you!", Emotion.Happy);
            GameRoot.I.RefreshTopBar();
        }

        void StartTalk(Standee s)
        {
            if (s == null) return;
            talkingTo = s; s.talking = true;
            s.hop = 1f;   // he hops, glad to see you (he already faces you)
            s.target = s.root.position;
            moveFinger = -1; lookFinger = -1; HideStick(); mouseLooking = false;
            nameText.resizeTextMaxSize = 40;
            nameText.text = s.c.ShortName.ToUpperInvariant();
            var es = Vn("vn_emblem_" + s.c.element.ToString().ToLowerInvariant());
            emblemL.sprite = es; emblemR.sprite = es;
            emblemL.enabled = emblemR.enabled = es != null;
            talkBox.gameObject.SetActive(true);
            lastLine = -1;
            RefreshHeart();
            // open with one of his own lines (the time-of-day greetings are shared by every hero of a personality,
            // so several heroes said the same thing); the greeting is only a fallback for a hero with no lines
            BuildPool(s);
            if (pool.Count > 0)
            {
                // open with something about where he is (a place line), then mix in his own lines
                int place = placeCount > 0 ? Random.Range(0, placeCount) : Random.Range(0, pool.Count);
                lastLine = place;
                Say(pool[place].text, pool[place].mood);
            }
            else Say(Game.DB.Greeting(s.c, DateTime.Now.Hour), Emotion.Happy);
        }

        Standee speaking;   // whoever says the line in the box (the hero you talk to, or one of a hangout)

        void NextLine()
        {
            if (talkCitizen != null) { NextCitizenLine(); return; }
            if (scene != null)
            {
                if (choosing) return;   // waiting for an answer
                if (!lineDone) { lineDone = true; return; }
                sceneIdx++;
                if (sceneIdx >= scene.Count) EndTalk(); else ShowSceneLine();
                return;
            }
            if (talkingTo == null) return;
            if (!lineDone) { lineDone = true; return; }   // the first tap finishes the line
            if (pool.Count == 0) { EndTalk(); return; }
            int k;
            do { k = Random.Range(0, pool.Count); } while (pool.Count > 1 && k == lastLine);
            lastLine = k;
            Say(pool[k].text, pool[k].mood);
        }

        // what he can say in this chat: his place lines (first, placeCount of them), then his own tap lines
        readonly List<LodgeLines.Line> pool = new List<LodgeLines.Line>();
        int placeCount;

        void BuildPool(Standee s)
        {
            pool.Clear();
            var place = Game.Card(s.c.id) == "tezca" && InTezcaRoom(s.root.position) ? LodgeLines.TezcaRoom
                      : s.c.id == "reyn" && InReynCamp(s.root.position) ? LodgeLines.ReynCamp
                      : s.c.id == "pip" && InPipLoft(s.root.position) ? LodgeLines.PipLoft
                      : s.c.id == "bram" && InBramYard(s.root.position) ? LodgeLines.BramYard
                      : s.c.id == "hector" && InHectorRoom(s.root.position) ? LodgeLines.HectorRoom
                      : s.c.id == "ollin" && InOllinRoom(s.root.position) ? LodgeLines.OllinRoom
                      : s.c.id == "kusi" && HeroCityHours.IsOut("kusi") && InKusiCauseway(s.root.position) ? LodgeLines.KusiCauseway
                      : s.c.id == "nilo" && HeroCityHours.IsOut("nilo") && InNiloMural(s.root.position) ? LodgeLines.NiloMural
                      : s.c.id == "xico" && HeroCityHours.IsOut("xico") && InXicoCourt(s.root.position) ? LodgeLines.XicoCourt
                      : s.c.id == "pizo" && HeroCityHours.IsOut("pizo") && InPizoReeds(s.root.position) ? LodgeLines.PizoReeds
                      : s.c.id == "tavi" && HeroCityHours.IsOut("tavi") && InTaviStair(s.root.position) ? LodgeLines.TaviStair
                      : s.c.id == "lin" && HeroCityHours.IsOut("lin") && InLinPlaza(s.root.position) ? LodgeLines.LinPlaza
                      : s.c.id == "renzo" && HeroCityHours.IsOut("renzo") && InRenzoStall(s.root.position) ? LodgeLines.RenzoStall
                      : s.c.id == "lanu" && HeroCityHours.IsOut("lanu") && InLanuGarden(s.root.position) ? LodgeLines.LanuGarden
                      : s.c.id == "cuica" && HeroCityHours.IsOut("cuica") && InCuicaSteps(s.root.position) ? LodgeLines.CuicaSteps
                      : s.c.id == "breno" && HeroCityHours.IsOut("breno") && InBrenoMarket(s.root.position) ? LodgeLines.BrenoMarket
                      : s.c.id == "rowan" && InLindenGarden(s.root.position) ? LodgeLines.LindenGarden
                      : s.c.id == "ozric" && InOzricHome(s.root.position) ? LodgeLines.OzricHome
                      : s.c.id == "toma" && InTomaWorkshop(s.root.position) ? LodgeLines.TomaWorkshop
                      : s.c.id == "jasper" && InJasperHome(s.root.position) ? LodgeLines.JasperHome
                      : s.c.id == "garrick" && InGarrickForge(s.root.position) ? LodgeLines.GarrickForge
                      : s.c.id == "durgan" && InCarvingYard(s.root.position) ? LodgeLines.DurganYard
                      : s.c.id == "marrek" && InMarrekHome(s.root.position) ? LodgeLines.MarrekHome
                      : LodgeLines.Bath.ContainsKey(Game.Card(s.c.id)) && !IsYounger(s.c.id) && BathingNow(s.c.id) && InGreatBathhouse(s.root.position) ? LodgeLines.Bath[Game.Card(s.c.id)]
                      : s.c.id == "kesh" && InGreatBathhouse(s.root.position) ? LodgeLines.KeshBath
                      : s.c.id == "durgan" && InGreatBathhouse(s.root.position) ? LodgeLines.DurganBath
                      : s.c.id == "kael" && InKaelSalle(s.root.position) ? LodgeLines.KaelSalle
                      : s.c.id == "noct" && InNoctTower(s.root.position) ? LodgeLines.NoctTower
                      : s.c.id == "hildergrant" && InHildParlour(s.root.position) ? LodgeLines.HildParlour
                      : s.c.id == "vesper" && UnderVesperArch(s.root.position) ? LodgeLines.VesperNook
                      : s.c.id == "lumen" && OnLumenStage(s.root.position) ? LodgeLines.LumenStage
                      : s.c.id == "caelum" && InCaelumPavilion(s.root.position) ? LodgeLines.CaelumPavilion
                      : s.c.id == "bartholomew" && InBartWorkshop(s.root.position) ? LodgeLines.BartWorkshop
                      : s.c.id == "lucien" && OnMoonTerrace(s.root.position) ? LodgeLines.LucienTerrace
                      : s.c.id == "corin" && InCorinClinic(s.root.position) ? LodgeLines.CorinClinic
                      : s.c.id == "kesh" && InEastMarket(s.root.position) ? LodgeLines.KeshMarket
                      : s.c.id == "aurelian" && OnAurelianSteps(s.root.position) ? LodgeLines.AurelianSteps
                      : s.c.id == "brannoc" && InSuamoHome(s.root.position) ? LodgeLines.SuamoHome
                      : s.c.id == "griff" && InGriffHome(s.root.position) ? LodgeLines.GriffHome
                      : s.c.id == "ishan" && OnStarPlatform(s.root.position) ? LodgeLines.IshanPlatform
                      : s.c.id == "elden" && InRingSchool(s.root.position) ? LodgeLines.EldenSchool
                      : s.c.id == "thane" && InThaneGrove(s.root.position) ? LodgeLines.ThaneGrove
                      : s.c.id == "finn" && OnFishersDock(s.root.position) ? LodgeLines.FinnDock : LodgeLines.For(s.c.id, tod == Tod.Night);
            if (place != null) pool.AddRange(place);
            placeCount = pool.Count;
            if (s.c.tapLines != null) foreach (var t in s.c.tapLines) pool.Add(new LodgeLines.Line(MoodOf(t), t));
        }

        /// <summary>A light guess at the line's feeling, for his face in the box (his own tap lines have no set expression).</summary>
        static Emotion MoodOf(string line)
        {
            if (string.IsNullOrEmpty(line)) return Emotion.Neutral;
            if (line.Contains("?!") || line.Contains("!?")) return Emotion.Surprised;
            if (line.EndsWith("?")) return Emotion.Confused;
            if (line.Contains("...") || line.Contains("…")) return Emotion.Serious;
            if (line.Contains("!")) return Emotion.Happy;
            return Emotion.Neutral;
        }

        void Say(string text, Emotion mood) { SayAs(talkingTo, text, mood); }

        void SayAs(Standee who, string text, Emotion mood)
        {
            speaking = who;
            speakingC = who.c;
            ShowSpeakerFrame(true);
            var c = who.c;
            nameText.resizeTextMaxSize = 40;
            nameText.text = c.ShortName.ToUpperInvariant();
            var es = Vn("vn_emblem_" + c.element.ToString().ToLowerInvariant());
            emblemL.sprite = es; emblemR.sprite = es;
            emblemL.enabled = emblemR.enabled = es != null;
            ShowFace(c.Expression(mood) ?? c.GetPortrait(Game.Owned(c.id) != null ? Game.Owned(c.id).costume : 0));
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            typing = GameRoot.I.StartCoroutine(Type(text));
        }

        /// <summary>A line from a guest of an invitation scene, who has no standee there: another hero (by id; owned or not, his
        /// name, element and face when the game has him) or someone who isn't a hero (by name: the plain nameplate, and a face
        /// only if their art is in Resources/Story/Cast, as in story scenes). The camera stays where it is.</summary>
        void SayGuest(string heroId, string name, string text, Emotion mood)
        {
            speaking = null;
            var c = !string.IsNullOrEmpty(heroId) && Game.DB != null ? Game.DB.Character(heroId) : null;
            speakingC = c;
            ShowSpeakerFrame(true);
            nameText.resizeTextMaxSize = c != null ? 40 : 28;   // "The girl with the broom" is longer than a hero's name (seen in Unity 26 Dec)
            nameText.text = GuestName(heroId, name).ToUpperInvariant();
            var es = c != null ? Vn("vn_emblem_" + c.element.ToString().ToLowerInvariant()) : null;
            emblemL.sprite = es; emblemR.sprite = es;
            emblemL.enabled = emblemR.enabled = es != null;
            ShowFace(GuestFace(heroId, name, mood));
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            typing = GameRoot.I.StartCoroutine(Type(text));
        }

        CharacterData speakingC;   // whose voice the line's blips use (null: narration, townsfolk, people who aren't heroes)

        /// <summary>The talk box's face: a square from the top of the picture, or none.</summary>
        void ShowFace(Sprite spr)
        {
            if (spr != null)
            {
                face.texture = spr.texture;
                var tr = spr.textureRect;
                float tw = spr.texture.width, th = spr.texture.height;
                if (tr.height > tr.width) { float side = tr.width; face.uvRect = new Rect(tr.x / tw, (tr.y + tr.height - side) / th, side / tw, side / th); }
                else face.uvRect = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
            }
            face.enabled = spr != null;
        }

        IEnumerator Type(string text)
        {
            lineDone = false;
            bodyText.text = "";
            // his recorded line when it is one; otherwise the text blips
            var vc = speaking != null ? speaking.c : speakingC;
            bool voiced = vc != null && Voice.Speak(vc, text, VoiceMood.Talk);
            for (int i = 1; i <= text.Length; i++)
            {
                if (lineDone || (talkingTo == null && talkCitizen == null && scene == null)) break;
                bodyText.text = text.Substring(0, i);
                if (Voice.SpeechSounds && vc != null && !voiced && i % 3 == 0 && AudioManager.I != null) AudioManager.I.Sfx("blip", vc.voicePitch);
                yield return new WaitForSecondsRealtime(0.024f);
            }
            if (bodyText != null) bodyText.text = text;
            lineDone = true;
        }

        void EndTalk()
        {
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            if (talkingTo != null) talkingTo.talking = false;
            talkingTo = null;
            EndCitizenTalk();
            if (scene != null) { foreach (var st in standees) st.talking = false; scene = null; }
            if (talkButtons != null) talkButtons.gameObject.SetActive(true);
            if (talkBox != null) talkBox.gameObject.SetActive(false);
            if (choiceRow != null) { Object.Destroy(choiceRow.gameObject); choiceRow = null; }
            choosing = false;
            if (inviteActive) { inviteActive = false; GameRoot.I.StartCoroutine(FinishInvite()); }
        }
    }

    /// <summary>Textures for the city, made in code and tileable: stone, flagstones, plaster, carved fret, wood, cloth, water.</summary>
    public static partial class CityTex
    {
        [AutoStaticsCleanup] static Texture2D stone, flag, plaster, fret, wood, cloth, water, wheel;
        static readonly Texture2D[] stripes = new Texture2D[3];

        static Texture2D Make(int size, Func<int, int, Color> f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGB24, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) px[y * size + x] = f(x, y);
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.Apply(true);
            return t;
        }

        static float N(int x, int y, int size, float freq, float seed)
        {
            float fx = x / (float)size * freq, fy = y / (float)size * freq;
            float u = x / (float)size, v = y / (float)size;
            float a = Mathf.PerlinNoise(seed + fx, seed * 1.37f + fy);
            float b = Mathf.PerlinNoise(seed + fx - freq, seed * 1.37f + fy);
            float c = Mathf.PerlinNoise(seed + fx, seed * 1.37f + fy - freq);
            float d = Mathf.PerlinNoise(seed + fx - freq, seed * 1.37f + fy - freq);
            float n = Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
            return Mathf.Clamp01(0.5f + (n - 0.5f) * 1.5f);
        }

        static Color Grey(float v) { return new Color(v, v, v, 1f); }

        [AutoStaticsCleanup] static readonly Dictionary<string, Texture2D> loaded = new Dictionary<string, Texture2D>();

        [AutoStaticsCleanup] static readonly Dictionary<string, Texture2D> loadedNormals = new Dictionary<string, Texture2D>();

        /// <summary>The normal map Aetherweave > Graphics made from tex_&lt;name&gt; (Resources/Textures/Lodge3D/nrm_&lt;name&gt;.png), or null.</summary>
        public static Texture2D LoadNormal(string name)
        {
            Texture2D t;
            if (loadedNormals.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>("Textures/Lodge3D/nrm_" + name);
            loadedNormals[name] = t;
            return t;
        }

        /// <summary>The artist's texture Resources/Textures/Lodge3D/tex_<name>.png, or null while it hasn't been delivered.</summary>
        public static Texture2D Load(string name)
        {
            Texture2D t;
            if (loaded.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>("Textures/Lodge3D/tex_" + name);
            loaded[name] = t;
            return t;
        }

        static Texture2D MakeA(int size, Func<int, int, Color> f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) px[y * size + x] = f(x, y);
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.Apply(true);
            return t;
        }

        [AutoStaticsCleanup] static Texture2D frond, vine, picado, note, glint, card;

        /// <summary>A fan of long leaves rising from the bottom centre (plants are three of these crossed).</summary>
        public static Texture2D Frond()
        {
            if (frond == null) frond = MakeA(128, (x, y) =>
            {
                float u = (x - 63.5f) / 64f, v = y / 127f;
                float best = 0f, shade = 0f;
                for (int i = 0; i < 7; i++)
                {
                    float ang = (i - 3) * 0.4f;                       // each leaf leans out a little more
                    float lx = u * Mathf.Cos(ang) - (v - 0.02f) * Mathf.Sin(ang), ly = u * Mathf.Sin(ang) + (v - 0.02f) * Mathf.Cos(ang);
                    float len = 0.78f + (i % 3) * 0.08f;
                    if (ly < 0f || ly > len) continue;
                    float bend = Mathf.Sin(ly / len * Mathf.PI) * 0.06f * Mathf.Sign(ang + 0.001f);
                    float w = 0.085f * Mathf.Sin(Mathf.Clamp01(ly / len) * Mathf.PI);
                    float d = Mathf.Abs(lx - bend);
                    if (d < w) { float a = Mathf.Clamp01((w - d) / 0.02f); if (a > best) { best = a; shade = 0.75f + 0.25f * (1f - d / w) - (d < 0.006f ? 0.2f : 0f); } }
                }
                return new Color(0.32f * shade, 0.62f * shade, 0.26f * shade, best);
            });
            return frond;
        }

        /// <summary>A hanging vine: a wavy stem with leaves, from the top edge down.</summary>
        public static Texture2D Vine()
        {
            if (vine == null) vine = MakeA(64, (x, y) =>
            {
                float v = 1f - y / 63f;                                  // 0 at the top
                float cx = 32f + Mathf.Sin(v * 9f) * 6f;
                float d = Mathf.Abs(x - cx);
                float a = d < 1.6f ? 1f : 0f;
                // leaves every so often, alternating sides
                for (int i = 0; i < 6; i++)
                {
                    float ly = (i + 0.5f) / 6f, side = i % 2 == 0 ? 1f : -1f;
                    float lx = 32f + Mathf.Sin(ly * 9f) * 6f + side * 6f;
                    float dx = (x - lx) / 6f, dy = (v - ly) * 63f / 4f;
                    if (dx * dx + dy * dy < 1f) a = 1f;
                }
                return new Color(0.28f, 0.55f, 0.24f, a * (v < 0.95f ? 1f : (1f - v) * 20f));
            });
            return vine;
        }

        /// <summary>Papel picado: a cut-paper flag (white; tinted per flag) with a scalloped edge and cut-out flowers.</summary>
        public static Texture2D Picado()
        {
            if (picado == null) picado = MakeA(64, (x, y) =>
            {
                float u = x / 63f, v = y / 63f;                           // v 0 at the bottom
                // scalloped bottom edge
                float edge = 0.08f + Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)) * 0.08f;
                if (v < edge || u < 0.04f || u > 0.96f) return new Color(1, 1, 1, 0);
                // cut-outs: a flower in the middle, diamonds around
                float fx = u - 0.5f, fy = v - 0.55f;
                float r = Mathf.Sqrt(fx * fx + fy * fy), ang = Mathf.Atan2(fy, fx);
                bool petal = r < 0.2f + 0.06f * Mathf.Cos(ang * 6f) && r > 0.07f;
                bool dia = Mathf.Abs(Mathf.Repeat(u * 4f, 1f) - 0.5f) + Mathf.Abs(v - 0.88f) * 4f < 0.25f;
                bool dot = r < 0.035f;
                return new Color(1, 1, 1, petal || dia || dot ? 0f : 1f);
            });
            return picado;
        }

        /// <summary>A music note: a round head, a stem and a flag.</summary>
        public static Texture2D Note()
        {
            if (note == null) note = MakeA(64, (x, y) =>
            {
                float hx = (x - 24f) / 12f, hy = (y - 16f) / 9f;
                bool head = hx * hx + hy * hy < 1f;
                bool stem = x >= 33 && x <= 37 && y >= 16 && y <= 56;
                bool flag = y >= 40 && y <= 56 && x >= 35 && x <= 35 + (56 - y) * 0.9f + 4;
                return new Color(1, 1, 1, head || stem || flag ? 1f : 0f);
            });
            return note;
        }

        /// <summary>A four-pointed glint (stars, sparks, fireflies up close).</summary>
        public static Texture2D Glint()
        {
            if (glint == null) glint = MakeA(64, (x, y) =>
            {
                float u = (x + 0.5f) / 64f * 2f - 1f, v = (y + 0.5f) / 64f * 2f - 1f;
                float au = Mathf.Abs(u), av = Mathf.Abs(v);
                float ray = Mathf.Max(Mathf.Clamp01(1f - av / Mathf.Max(0.001f, 0.16f * (1f - au))) * (1f - au),
                                      Mathf.Clamp01(1f - au / Mathf.Max(0.001f, 0.16f * (1f - av))) * (1f - av));
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) / 0.35f);
                return new Color(1, 1, 1, Mathf.Clamp01(ray + core * core));
            });
            return glint;
        }

        /// <summary>A playing card: cream face, red border and a diamond pip.</summary>
        public static Texture2D Card()
        {
            if (card == null) card = MakeA(64, (x, y) =>
            {
                if (x < 12 || x > 51 || y < 4 || y > 59) return new Color(0, 0, 0, 0);
                bool border = x < 15 || x > 48 || y < 7 || y > 56;
                bool pip = Mathf.Abs(x - 31.5f) / 9f + Mathf.Abs(y - 31.5f) / 13f < 1f;
                return border || pip ? new Color(0.75f, 0.12f, 0.12f, 1f) : new Color(0.97f, 0.93f, 0.84f, 1f);
            });
            return card;
        }

        /// <summary>Rough cut stone in courses of blocks.</summary>
        public static Texture2D Stone()
        {
            if (stone == null) stone = Make(128, (x, y) =>
            {
                int row = y / 32;
                int bx = (x + (row % 2) * 32) % 64;
                bool joint = y % 32 < 2 || bx < 2;
                float n = N(x, y, 128, 8f, 3f) * 0.5f + N(x, y, 128, 24f, 9f) * 0.5f;
                float v = 0.78f + n * 0.22f;
                return Grey(joint ? v * 0.62f : v);
            });
            return stone;
        }

        /// <summary>Square flagstones with grout lines, each slab a slightly different shade.</summary>
        public static Texture2D Flagstone()
        {
            if (flag == null) flag = Make(128, (x, y) =>
            {
                int cx = x / 32, cy = y / 32;
                bool joint = x % 32 < 2 || y % 32 < 2;
                float slab = 0.86f + ((cx * 7 + cy * 13) % 5) * 0.03f;
                float n = N(x, y, 128, 12f, 5f);
                return Grey(joint ? 0.5f : slab * (0.85f + n * 0.15f));
            });
            return flag;
        }

        public static Texture2D Plaster()
        {
            if (plaster == null) plaster = Make(64, (x, y) => Grey(0.88f + N(x, y, 64, 6f, 2f) * 0.12f));
            return plaster;
        }

        /// <summary>A carved band of step-fret (xicalcoliuhqui) with a border above and below.</summary>
        public static Texture2D Fret()
        {
            if (fret == null) fret = Make(64, (x, y) =>
            {
                if (y < 6 || y > 57) return Grey(0.82f);
                if (y < 9 || y > 54) return Grey(0.5f);
                // a stepped hook: the motif repeats every 32 px
                int u = x % 32, v = y - 9;   // v 0..45
                bool cut = false;
                if (v < 6 || v > 39) cut = u > 4 && u < 28;
                else if (u < 6) cut = v < 34;
                else if (u > 26) cut = v > 11;
                else if (v > 17 && v < 23) cut = u > 10;
                return Grey(cut ? 0.48f : 0.86f + N(x, y, 64, 8f, 4f) * 0.1f);
            });
            return fret;
        }

        public static Texture2D Wood()
        {
            if (wood == null) wood = Make(128, (x, y) =>
            {
                bool seam = x % 32 < 2;
                float grain = Mathf.Sin((y / 128f * 6f + N(x, y, 128, 4f, 7f) * 3f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float v = 0.8f + grain * 0.15f;
                return Grey(seam ? v * 0.6f : v);
            });
            return wood;
        }

        /// <summary>Red cloth with gold stepped chevrons (banners, the rug, the blanket).</summary>
        public static Texture2D Cloth()
        {
            if (cloth == null) cloth = Make(64, (x, y) =>
            {
                int u = x % 32, v = y % 32;
                int d = Mathf.Abs(u - 16) + v;
                bool gold = (d / 4) % 4 == 0;
                bool cream = x < 3 || x > 60;
                var red = new Color(0.66f, 0.12f, 0.1f);
                var g = new Color(0.95f, 0.72f, 0.28f);
                var c = cream ? new Color(0.96f, 0.9f, 0.78f) : gold ? g : red;
                float n = 0.9f + N(x, y, 64, 16f, 8f) * 0.1f;
                return new Color(c.r * n, c.g * n, c.b * n, 1f);
            });
            return cloth;
        }

        /// <summary>Market awning stripes in one of three colourings.</summary>
        public static Texture2D Stripes(int i)
        {
            i = Mathf.Abs(i) % 3;
            if (stripes[i] == null)
            {
                Color[] a = { new Color(0.72f, 0.14f, 0.12f), new Color(0.12f, 0.46f, 0.5f), new Color(0.86f, 0.56f, 0.16f) };
                var col = a[i];
                stripes[i] = Make(64, (x, y) => (x / 8) % 2 == 0 ? col : new Color(0.96f, 0.9f, 0.78f));
            }
            return stripes[i];
        }

        public static Texture2D Water()
        {
            if (water == null) water = Make(128, (x, y) =>
            {
                float n = N(x, y, 128, 6f, 1f) * 0.6f + N(x, y, 128, 18f, 3f) * 0.4f;
                float glint = Mathf.Clamp01((n - 0.72f) * 6f);
                return new Color(0.72f + glint * 0.28f, 0.86f + glint * 0.14f, 0.92f + glint * 0.08f, 1f);
            });
            return water;
        }

        static readonly Texture2D[] figures = new Texture2D[4];

        /// <summary>A townsperson's silhouette (four kinds: robed, with a basket on the head, with a staff, a child), white on clear; tinted dark.</summary>
        public static Texture2D Figure(int kind)
        {
            kind = Mathf.Abs(kind) % 4;
            if (figures[kind] == null) figures[kind] = MakeA(64, (x, y) =>
            {
                float u = (x - 31.5f) / 32f, v = y / 63f;                 // u -1..1 across, v 0 at the feet
                float headY = kind == 3 ? 0.62f : 0.84f, headR = kind == 3 ? 0.11f : 0.08f;
                float dx = u * 0.55f, dy = v - headY;
                bool head = dx * dx + dy * dy < headR * headR;
                float top = headY - headR * 1.2f;
                // a robe that widens to the feet
                float half = Mathf.Lerp(0.42f, 0.2f, Mathf.Clamp01(v / Mathf.Max(0.01f, top)));
                bool robe = v < top && Mathf.Abs(u) < half * (kind == 3 ? 1.1f : 1f);
                bool basket = kind == 1 && v > headY + 0.05f && v < headY + 0.15f && Mathf.Abs(u) < 0.32f;
                bool staff = kind == 2 && u > 0.5f && u < 0.56f && v < 0.95f;
                return new Color(1, 1, 1, head || robe || basket || staff ? 1f : 0f);
            });
            return figures[kind];
        }

        [AutoStaticsCleanup] static Texture2D mapBoard;

        /// <summary>The map board's painting: parchment, canals, the palace, the courtyard, the causeway and the temple.</summary>
        public static Texture2D MapBoard()
        {
            if (mapBoard == null)
            {
                mapBoard = Make(128, (x, y) =>
                {
                    float u = x / 127f, v = y / 127f;
                    var parch = new Color(0.9f, 0.82f, 0.64f) * (0.9f + N(x, y, 128, 6f, 4f) * 0.1f);
                    var ink = new Color(0.36f, 0.24f, 0.16f);
                    var water = new Color(0.45f, 0.66f, 0.68f);
                    bool border = u < 0.04f || u > 0.96f || v < 0.06f || v > 0.94f;
                    if (border) return ink;
                    // the palace island at the top, the temple island at the bottom, the causeway between, water around
                    bool palace = u > 0.3f && u < 0.7f && v > 0.62f && v < 0.9f;
                    bool temple = u > 0.25f && u < 0.75f && v > 0.1f && v < 0.38f;
                    bool causeway = u > 0.46f && u < 0.54f && v >= 0.38f && v <= 0.62f;
                    if (temple) { float d = Mathf.Max(Mathf.Abs(u - 0.5f) / 0.25f, Mathf.Abs(v - 0.24f) / 0.14f); return Color.Lerp(new Color(0.85f, 0.62f, 0.28f), ink, Mathf.Repeat(d * 4f, 1f) < 0.15f ? 1f : 0f); }
                    if (palace) return v > 0.82f ? new Color(0.6f, 0.2f, 0.16f) : Color.Lerp(parch, new Color(0.75f, 0.66f, 0.5f), 0.6f);
                    if (causeway) return new Color(0.7f, 0.6f, 0.46f);
                    return Color.Lerp(water, parch, 0.25f);
                });
                mapBoard.wrapMode = TextureWrapMode.Clamp;
            }
            return mapBoard;
        }

        /// <summary>The Sunwheel's face: concentric carved rings, rays and a bright centre, on gold.</summary>
        public static Texture2D Sunwheel()
        {
            if (wheel == null)
            {
                wheel = Make(256, (x, y) =>
                {
                    float u = (x - 127.5f) / 128f, v = (y - 127.5f) / 128f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Atan2(v, u);
                    float g = 0.86f;
                    if (r < 0.16f) g = 1f;
                    else if (r < 0.2f) g = 0.55f;
                    else if (r < 0.46f) g = (Mathf.Repeat(a / (Mathf.PI * 2f) * 8f, 1f) < 0.5f && r > 0.24f) ? 0.98f : 0.7f;
                    else if (r < 0.5f) g = 0.5f;
                    else if (r < 0.72f) g = Mathf.Repeat(a / (Mathf.PI * 2f) * 20f, 1f) < 0.3f ? 0.6f : 0.92f;
                    else if (r < 0.76f) g = 0.5f;
                    else if (r < 0.98f) g = Mathf.Repeat(a / (Mathf.PI * 2f) * 40f + r * 4f, 1f) < 0.4f ? 0.7f : 0.95f;
                    else g = 0.55f;
                    return new Color(g, g * 0.78f, g * 0.36f, 1f);
                });
                wheel.wrapMode = TextureWrapMode.Clamp;
            }
            return wheel;
        }
    }
}
