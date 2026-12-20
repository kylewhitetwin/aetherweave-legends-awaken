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
    /// Phone: left thumb moves (a joystick appears where it lands), right thumb drags to look; Run and Jump buttons.
    /// PC: WASD or arrows, drag with the mouse to look, Shift runs, Space jumps, E talks, Esc leaves.
    /// </summary>
    public class LodgeCityScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return Game.DB.LodgeMusic; } }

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
            public float seed, wait, radius, height;
            public bool talking;
        }
        readonly List<Standee> standees = new List<Standee>();
        Standee near, talkingTo;

        // the talk box
        RectTransform talkBox;
        RawImage face;
        Text nameText, bodyText;
        Image emblemL, emblemR;
        Coroutine typing;
        int lastLine = -1;
        bool lineDone;

        public override void Build()
        {
            GameRoot.I.SetBackdrop(false);   // the 3D world shows through
            BuildWorld();
            BuildHud();
            Arrive();
        }

        public override void OnClose()
        {
            if (typing != null && GameRoot.I != null) GameRoot.I.StopCoroutine(typing);
            if (world != null) Object.Destroy(world);
            world = null;
            if (cam != null)
            {
                cam.transform.position = camPos; cam.transform.rotation = camRot;
                cam.fieldOfView = camFov; cam.nearClipPlane = camNear; cam.farClipPlane = camFar;
                cam.clearFlags = camClear; cam.backgroundColor = camBg; cam.orthographic = camOrtho;
            }
            if (sceneLight != null) sceneLight.intensity = sceneLightIntensity;
            if (pixelLights >= 0) QualitySettings.pixelLightCount = pixelLights;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog; RenderSettings.fogColor = fogColor; RenderSettings.fogMode = fogMode;
            RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
            if (GameRoot.I != null) GameRoot.I.SetBackdrop(true);
        }

        public override void OnKey(KeyCode k)
        {
            if (k == KeyCode.Escape) { if (talkingTo != null) EndTalk(); else Leave(); }
        }

        void Leave()
        {
            if (from != null && Game.Owned(from.id) != null) GameRoot.I.Navigate(ScreenId.InteractRoom, from);
            else GameRoot.I.Navigate(ScreenId.Interact);
        }

        // =====================================================================
        // materials and pieces
        // =====================================================================

        static Shader LitShader { get { var s = Shader.Find("Legacy Shaders/Diffuse"); return s != null ? s : Shader.Find("Sprites/Default"); } }
        static Shader UnlitShader { get { return Shader.Find("Sprites/Default"); } }
        static Texture Soft { get { return UI.Soft != null ? UI.Soft.texture : null; } }

        static Material Lit(Texture tex, Color c)
        {
            var m = new Material(LitShader);
            m.color = c;
            if (tex != null) { m.mainTexture = tex; tex.wrapMode = TextureWrapMode.Repeat; }
            return m;
        }

        static Material Unlit(Texture tex, Color c, int queue)
        {
            var m = new Material(UnlitShader);
            m.color = c;
            if (tex != null) m.mainTexture = tex;
            m.renderQueue = queue;
            return m;
        }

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
            var go = Piece(name, Meshes.Box(w, h, d, uv), mat, parent);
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

        Material mStone, mStoneDark, mFloor, mPlaster, mFrieze, mRed, mGold, mWood, mDirt, mSand, mLeaves, mBark, mGrass, mWater, mCloth, mTile;

        void BuildWorld()
        {
            world = new GameObject("Tonatitlan3D");
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("City Camera"); cg.transform.SetParent(world.transform, false); cam = cg.AddComponent<Camera>(); }
            camPos = cam.transform.position; camRot = cam.transform.rotation; camFov = cam.fieldOfView; camNear = cam.nearClipPlane; camFar = cam.farClipPlane;
            camClear = cam.clearFlags; camBg = cam.backgroundColor; camOrtho = cam.orthographic;
            cam.orthographic = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 64f; cam.nearClipPlane = 0.06f; cam.farClipPlane = 520f;
            sceneLight = Object.FindFirstObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }
            pixelLights = QualitySettings.pixelLightCount;
            ambient = RenderSettings.ambientLight;
            fog = RenderSettings.fog; fogColor = RenderSettings.fogColor; fogMode = RenderSettings.fogMode;
            fogStart = RenderSettings.fogStartDistance; fogEnd = RenderSettings.fogEndDistance;

            int hour = DateTime.Now.Hour;
            tod = hour >= 5 && hour < 8 ? Tod.Dawn : hour >= 8 && hour < 17 ? Tod.Day : hour >= 17 && hour < 20 ? Tod.Dusk : Tod.Night;

            mStone = Lit(CityTex.Stone(), new Color(0.92f, 0.82f, 0.68f));
            mStoneDark = Lit(CityTex.Stone(), new Color(0.62f, 0.54f, 0.46f));
            mFloor = Lit(CityTex.Flagstone(), new Color(0.9f, 0.8f, 0.66f));
            mTile = Lit(CityTex.Flagstone(), new Color(0.78f, 0.6f, 0.46f));
            mPlaster = Lit(CityTex.Plaster(), new Color(0.96f, 0.88f, 0.74f));
            mFrieze = Lit(CityTex.Fret(), new Color(0.95f, 0.85f, 0.7f));
            mRed = Lit(CityTex.Plaster(), new Color(0.66f, 0.16f, 0.12f));
            mGold = Lit(CityTex.Plaster(), new Color(1f, 0.78f, 0.3f));
            mWood = Lit(CityTex.Wood(), new Color(0.72f, 0.5f, 0.34f));
            mCloth = Lit(CityTex.Cloth(), Color.white);
            mDirt = Lit(ProtoTextures.Dirt(), new Color(0.7f, 0.56f, 0.42f));
            mSand = Lit(ProtoTextures.Sand(), new Color(0.95f, 0.85f, 0.68f));
            mLeaves = Lit(ProtoTextures.Leaves(), new Color(0.55f, 0.85f, 0.5f));
            mBark = Lit(ProtoTextures.Bark(), new Color(0.6f, 0.46f, 0.36f));
            mGrass = Lit(ProtoTextures.Grass(), new Color(0.62f, 0.86f, 0.5f));
            mWater = Unlit(CityTex.Water(), new Color(0.32f, 0.72f, 0.72f, 0.92f), 2500);
            waters.Add(mWater);

            var root = world.transform;
            BuildLight(root);
            BuildSky(root);
            BuildCourtyard(root);
            BuildPalace(root);
            BuildRoom(root);
            BuildBeyond(root);
            BuildPlayer(root);
            BuildStandees(root);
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
                    l.zenith = C(48, 56, 112); l.horizon = C(246, 156, 92); l.fog = C(222, 150, 110); l.ambient = C(124, 98, 92);
                    l.sun = C(255, 196, 140); l.sunInt = 1.0f; l.sunPitch = 12f; l.sunYaw = 200f; l.glow = C(255, 206, 130); l.torch = 1.3f;
                    break;
                default:
                    l.zenith = C(10, 14, 38); l.horizon = C(40, 50, 92); l.fog = C(30, 36, 70); l.ambient = C(54, 60, 96);
                    l.sun = C(160, 184, 255); l.sunInt = 0.42f; l.sunPitch = 36f; l.sunYaw = 30f; l.glow = C(210, 224, 255); l.torch = 2.0f;
                    break;
            }
            return l;
        }

        Look look;

        void BuildLight(Transform root)
        {
            look = LookNow();
            var sunGo = new GameObject(tod == Tod.Night ? "Moon" : "Sun");
            sunGo.transform.SetParent(root, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = look.sun; sun.intensity = look.sunInt;
            sunGo.transform.rotation = Quaternion.Euler(look.sunPitch, look.sunYaw, 0f);
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(root, false);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional; fill.color = Color.Lerp(look.zenith, Color.white, 0.4f); fill.intensity = 0.3f;
            fillGo.transform.rotation = Quaternion.Euler(30f, look.sunYaw + 180f, 0f);
            RenderSettings.ambientLight = look.ambient;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = look.fog;
            RenderSettings.fogStartDistance = tod == Tod.Night ? 40f : 70f; RenderSettings.fogEndDistance = tod == Tod.Night ? 230f : 330f;
            cam.backgroundColor = look.horizon;
            QualitySettings.pixelLightCount = Mathf.Max(pixelLights, Settings.BatterySaver ? 3 : 8);
        }

        void BuildSky(Transform root)
        {
            Piece("Sky", Meshes.Dome(420f, 40, 14, look.zenith, look.horizon), Unlit(null, Color.white, 1000), root);
            var dir = Quaternion.Euler(look.sunPitch, look.sunYaw, 0f) * Vector3.forward;
            var glowPos = -dir * 380f;
            if (glowPos.y < 20f) glowPos.y = 20f;
            var g = Piece("SunGlow", Meshes.Quad(tod == Tod.Day ? 60f : 110f, tod == Tod.Day ? 60f : 110f, 0.5f), Unlit(Soft, new Color(look.glow.r, look.glow.g, look.glow.b, 0.85f), 1001), root);
            g.transform.position = glowPos; g.transform.rotation = Quaternion.LookRotation(glowPos);
            if (tod == Tod.Night)
            {
                var disc = Piece("MoonDisc", Meshes.Quad(16f, 16f, 0.5f), Unlit(UI.Circle != null ? UI.Circle.texture : null, C(236, 240, 255), 1002), root);
                disc.transform.position = glowPos * 0.98f; disc.transform.rotation = Quaternion.LookRotation(glowPos);
                Piece("Stars", Meshes.Stars(400f, 600, 5), Unlit(Soft, Color.white, 1001), root);
            }
            // two rings of green peaks, hazier the farther they are (the painted panorama replaces the far ring later)
            Color haze = look.fog;
            Piece("FarPeaks", Meshes.Ridge(360f, 96, 40f, 120f, 31, Color.Lerp(C(70, 110, 96), haze, 0.55f), Color.Lerp(C(96, 140, 110), haze, 0.5f), Color.Lerp(C(150, 176, 150), haze, 0.45f), 0.15f, false, -20f), Unlit(null, Color.white, 1003), root);
            Piece("NearPeaks", Meshes.Ridge(280f, 96, 26f, 92f, 37, Color.Lerp(C(40, 84, 60), haze, 0.35f), Color.Lerp(C(56, 112, 70), haze, 0.3f), Color.Lerp(C(110, 150, 104), haze, 0.25f), 0.1f, false, -20f), Unlit(null, Color.white, 1004), root);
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
            Wall(yard, 20f, 21.2f, -19.2f, 22f, true);
            Wall(yard, -21.2f, -20f, -19.2f, 22f, true);
            Wall(yard, -21.2f, -5f, -19.2f, -18f, false);
            Wall(yard, 5f, 21.2f, -19.2f, -18f, false);
            Block("Parapet", mStone, yard, -5f, 5f, 0f, 1.1f, -19.2f, -18.4f, 2f);
            Block("ParapetCap", mFrieze, yard, -5.2f, 5.2f, 1.1f, 1.3f, -19.35f, -18.25f, 1f);
            // the gateposts either side, with braziers
            Block("GateL", mStone, yard, -6.2f, -5f, 0f, 7f, -19.6f, -17.8f, 2f);
            Block("GateR", mStone, yard, 5f, 6.2f, 0f, 7f, -19.6f, -17.8f, 2f);
            Brazier(yard, new Vector3(-5.6f, 7f, -18.7f), 0f);
            Brazier(yard, new Vector3(5.6f, 7f, -18.7f), 0f);

            // the fountain: a round basin, water, a column and a bowl that spills
            Round("Basin", mStone, yard, Vector3.zero, 3.4f, 0.75f, 32, 1.5f);
            Round("BasinLip", mFrieze, yard, new Vector3(0, 0.75f, 0), 3.5f, 0.12f, 32, 1f, false);
            var water = Piece("Water", Meshes.Disc(3.05f, 32, 2f), mWater, yard);
            water.transform.position = new Vector3(0, 0.66f, 0);
            Round("Column", mStone, yard, new Vector3(0, 0.6f, 0), 0.45f, 2.2f, 16, 1f);
            Round("Bowl", mGold, yard, new Vector3(0, 2.75f, 0), 1.15f, 0.28f, 24, 1f, false);
            var spill = Piece("Spill", Meshes.Disc(1.0f, 24, 2f), mWater, yard);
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
                    if (k % 2 == 0)
                    {
                        var shrub = Piece("Shrub", Meshes.Rock(0.55f, 40 + i * 7 + k, 0.25f), mLeaves, yard);
                        shrub.transform.position = p + new Vector3(0, 0.3f, 0);
                    }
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
            Torch(yard, new Vector3(16.4f, 1.0f, -1.5f), 6f, 0.7f);
            Block("Bench", mWood, yard, 15.5f, 16.2f, 0f, 0.5f, 1.2f, 4.2f, 1f);

            // a market corner (south-east) until the market itself is built: three stalls with striped awnings
            for (int i = 0; i < 3; i++)
            {
                float z = -15.5f + i * 4.2f;
                Stall(yard, new Vector3(17.2f, 0, z), i);
            }

            // banners and torches along the walls
            for (int i = 0; i < 4; i++)
            {
                float z = -12f + i * 8f;
                Banner(yard, new Vector3(19.9f, 5.2f, z), -90f);
                Banner(yard, new Vector3(-19.9f, 5.2f, z), 90f);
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
                var f = Piece("Flowers", Meshes.Quad(0.9f, 0.6f, 0f), Unlit(Soft, col, 2400), root);
                f.transform.position = at;
                f.transform.rotation = Quaternion.Euler(0, i * 90f + seed * 17f, 0);
            }
            var leaf = Piece("Leaf", Meshes.Rock(0.35f, 90 + seed, 0.3f), mLeaves, root);
            leaf.transform.position = at + new Vector3(0, 0.05f, 0);
        }

        void Stall(Transform root, Vector3 at, int i)
        {
            Block("Counter", mWood, root, at.x - 1.4f, at.x + 0.2f, 0f, 1.0f, at.z - 1.6f, at.z + 1.6f, 1f);
            for (int k = 0; k < 2; k++) Block("Pole", mWood, root, at.x - 1.5f, at.x - 1.3f, 0f, 2.6f, at.z + (k == 0 ? -1.7f : 1.5f), at.z + (k == 0 ? -1.5f : 1.7f), 1f);
            var aw = Piece("Awning", Meshes.Box(2.4f, 0.08f, 3.6f, 1f), Lit(CityTex.Stripes(i), Color.white), root);
            aw.transform.position = at + new Vector3(-0.6f, 2.6f, 0);
            aw.transform.rotation = Quaternion.Euler(0, 0, -12f);
            // goods on the counter: little piles of colour
            Color[] goods = { C(230, 120, 60), C(240, 200, 80), C(120, 180, 90), C(180, 90, 160) };
            for (int k = 0; k < 3; k++)
            {
                var g = Piece("Goods", Meshes.Rock(0.28f, 120 + i * 5 + k, 0.2f), Lit(null, goods[(i + k) % goods.Length]), root);
                g.transform.position = at + new Vector3(-0.6f, 1.12f, -1f + k);
            }
        }

        void Banner(Transform root, Vector3 at, float yawDeg)
        {
            var b = Piece("Banner", Meshes.Quad(1.4f, 3.6f, 1f), Lit(CityTex.Cloth(), Color.white), root);
            b.transform.position = at; b.transform.rotation = Quaternion.Euler(0, yawDeg, 0);
            var rod = Piece("Rod", Meshes.Box(1.7f, 0.1f, 0.1f, 1f), mGold, root);
            rod.transform.position = at; rod.transform.rotation = Quaternion.Euler(0, yawDeg, 0);
        }

        void Brazier(Transform root, Vector3 at, float postH)
        {
            if (postH > 0f) Block("BrazierPost", mStoneDark, root, at.x - 0.28f, at.x + 0.28f, at.y, at.y + postH, at.z - 0.28f, at.z + 0.28f, 1f);
            Block("Bowl", mGold, root, at.x - 0.45f, at.x + 0.45f, at.y + postH, at.y + postH + 0.3f, at.z - 0.45f, at.z + 0.45f, 1f, false);
            Torch(root, at + new Vector3(0, postH + 0.3f, 0), 9f, 1f);
        }

        /// <summary>A flame (a soft quad that faces you and flickers) with a warm point light.</summary>
        void Torch(Transform root, Vector3 top, float range, float size)
        {
            var flame = Piece("Flame", Meshes.Quad(1.0f * size, 1.4f * size, 0f), Unlit(Soft, new Color(1f, 0.62f, 0.22f, 0.95f), 2990), root);
            flame.transform.position = top;
            flames.Add(flame.transform);
            var halo = Piece("Halo", Meshes.Quad(3f * size, 3f * size, 0.5f), Unlit(Soft, new Color(1f, 0.55f, 0.2f, tod == Tod.Day ? 0.14f : 0.32f), 2989), root);
            halo.transform.position = top + new Vector3(0, 0.5f * size, 0);
            flames.Add(halo.transform);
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
            Block("GroundFloor", mStone, pal, -24f, 24f, 0f, Upper, 22f, 36f, 3f);
            Block("UpperWest", mPlaster, pal, -24f, -6.6f, Upper, 12f, 22f, 36f, 3f);
            Block("UpperEast", mPlaster, pal, 6.6f, 24f, Upper, 12f, 22f, 36f, 3f);
            Block("UpperBack", mPlaster, pal, -6.6f, 6.6f, Upper, 12f, 32.6f, 36f, 3f);
            // the front wall of your room, with a doorway onto the terrace
            Block("FrontL", mPlaster, pal, -6.6f, -1.4f, Upper, 12f, 22f, 22.6f, 2f);
            Block("FrontR", mPlaster, pal, 1.4f, 6.6f, Upper, 12f, 22f, 22.6f, 2f);
            Block("Lintel", mPlaster, pal, -1.4f, 1.4f, Upper + 3.2f, 12f, 22f, 22.6f, 2f);
            Block("DoorFrame", mGold, pal, -1.6f, 1.6f, Upper + 3.2f, Upper + 3.5f, 21.9f, 22.05f, 1f, false);
            Block("RoomRoof", mStone, pal, -6.6f, 6.6f, 11.4f, 12f, 22f, 36f, 3f);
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
            Block("GreatDoor", mWood, pal, -2.2f, 2.2f, 0f, 4.2f, 21.85f, 22f, 1f, false);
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
            Torch(pal, new Vector3(-9.8f, Upper + 1.3f, 16.7f), 8f, 0.6f);
            Torch(pal, new Vector3(9.8f, Upper + 1.3f, 16.7f), 8f, 0.6f);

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
            var rug = Piece("Rug", Meshes.FlatQuad(5f, 4f), Lit(CityTex.Cloth(), Color.white), room);
            rug.transform.position = new Vector3(0, y + 0.05f, 26.6f);
            Block("BedFrame", mWood, room, -5.8f, -3.2f, y, y + 0.55f, 28.4f, 32.4f, 1f);
            Block("Blanket", Lit(CityTex.Cloth(), new Color(0.9f, 0.9f, 0.9f)), room, -5.7f, -3.3f, y + 0.55f, y + 0.75f, 28.5f, 31.4f, 1f, false);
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
        }

        // ---------- beyond the walls: canals, the temple, the city, chinampas ----------

        void BuildBeyond(Transform root)
        {
            var far = new GameObject("Beyond").transform;
            far.SetParent(root, false);
            // water all around (the courtyard and the city stand on islands)
            var lake = Piece("Lake", Meshes.Disc(300f, 64, 6f, 4), mWater, far);
            lake.transform.position = new Vector3(0, -1.6f, 0);
            // the island under the palace, and the causeway south to the temple
            Block("Island", mStoneDark, far, -40f, 40f, -6f, -0.4f, -40f, 60f, 4f, false);
            Block("Causeway", mStone, far, -6f, 6f, -6f, -0.6f, -110f, -40f, 3f, false);

            // the great temple: five stepped tiers, a stair up the front and the golden Sunwheel room on top
            var tz = -140f;
            float tierH = 6f, baseW = 56f;
            for (int i = 0; i < 5; i++)
            {
                float w = baseW - i * 9f;
                Block("Tier", i % 2 == 0 ? mStone : mPlaster, far, -w / 2, w / 2, -1f + i * tierH, -1f + (i + 1) * tierH, tz - w / 2, tz + w / 2, 4f, false);
                Block("TierBand", mRed, far, -w / 2 - 0.2f, w / 2 + 0.2f, -1f + (i + 1) * tierH - 0.8f, -1f + (i + 1) * tierH, tz - w / 2 - 0.2f, tz + w / 2 + 0.2f, 3f, false);
            }
            float topY = -1f + 5 * tierH;
            // the stair on the north face, a long ramp of steps
            for (int i = 0; i < 30; i++)
            {
                float y0 = -1f + i;
                float z1 = tz + baseW / 2 + 2f - i * 0.66f;   // from the foot of the first tier up to the top platform
                Block("TempleStep", mStoneDark, far, -4f, 4f, y0, y0 + 1f, z1 - 0.66f, z1, 1f, false);
            }
            // the Sunwheel room: a round drum of gold with the wheel's face turned toward the palace
            var drum = Piece("SunwheelRoom", Meshes.Cylinder(8f, 7f, 40, 3f), mGold, far);
            drum.transform.position = new Vector3(0, topY, tz);
            var wheelMat = Lit(CityTex.Sunwheel(), Color.white);
            wheelMat.mainTextureOffset = new Vector2(0.5f, 0.5f);   // the disc's UVs are centred on 0
            var face = Piece("SunwheelFace", Meshes.Disc(7.4f, 48, 14.8f), wheelMat, far);
            face.transform.position = new Vector3(0, topY + 3.6f, tz + 8.2f);
            face.transform.rotation = Quaternion.Euler(90f, 0, 0);   // turned to face the palace (north)
            var shine = Piece("SunwheelShine", Meshes.Quad(26f, 26f, 0.5f), Unlit(Soft, new Color(1f, 0.82f, 0.4f, tod == Tod.Night ? 0.45f : 0.3f), 2900), far);
            shine.transform.position = new Vector3(0, topY + 3.6f, tz + 9f);
            Torch(far, new Vector3(-9f, topY + 0.5f, tz + 9f), 30f, 2.5f);
            Torch(far, new Vector3(9f, topY + 0.5f, tz + 9f), 30f, 2.5f);

            // smaller pyramids and a ring of houses on islands around the palace
            Pyramid(far, new Vector3(-95f, -1f, -60f), 30f, 4);
            Pyramid(far, new Vector3(100f, -1f, -75f), 34f, 4);
            Pyramid(far, new Vector3(70f, -1f, 95f), 24f, 3);
            Pyramid(far, new Vector3(-80f, -1f, 105f), 22f, 3);
            var rng = new System.Random(11);
            Color[] walls = { C(236, 214, 180), C(226, 196, 160), C(214, 180, 146), C(240, 222, 196) };
            var wallMats = new Material[walls.Length];
            for (int i = 0; i < walls.Length; i++) wallMats[i] = Lit(CityTex.Plaster(), walls[i]);   // shared, to keep draw calls down
            for (int i = 0; i < 90; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 46f + (float)rng.NextDouble() * 50f;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (Mathf.Abs(p.x) < 14f && p.z < -30f) continue;   // keep the view down the causeway to the temple clear
                float w = 4f + (float)rng.NextDouble() * 6f, d = 4f + (float)rng.NextDouble() * 6f, h = 3f + (float)rng.NextDouble() * 6f;
                var mat = wallMats[rng.Next(walls.Length)];
                Block("House", mat, far, p.x - w / 2, p.x + w / 2, -1.2f, h, p.z - d / 2, p.z + d / 2, 3f, false);
                Block("Roofline", mRed, far, p.x - w / 2 - 0.1f, p.x + w / 2 + 0.1f, h - 0.5f, h, p.z - d / 2 - 0.1f, p.z + d / 2 + 0.1f, 2f, false);
                if (rng.NextDouble() < 0.25) Block("Pennant", mRed, far, p.x - 0.1f, p.x + 0.1f, h, h + 2.5f, p.z - 0.1f, p.z + 0.1f, 1f, false);
            }
            // chinampas: long green fields between canals, to the east and west, with rows of trees
            var field = Lit(ProtoTextures.Grass(), new Color(0.5f, 0.8f, 0.42f));
            var crop = Lit(ProtoTextures.Grass(), new Color(0.72f, 0.86f, 0.4f));
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                    {
                        float x = side * (115f + col * 26f);
                        float z = -90f + row * 30f;
                        Block("Chinampa", (row + col) % 3 == 0 ? crop : field, far, x - 10f, x + 10f, -1.8f, -1.2f, z - 11f, z + 11f, 4f, false);
                        if ((row + col) % 2 == 0)
                            for (int t = 0; t < 4; t++)
                            {
                                var tree = Piece("Tree", Meshes.Rock(1.8f, 300 + row * 9 + col + t, 0.3f), mLeaves, far);
                                tree.transform.position = new Vector3(x - 9f, 1.2f, z - 9f + t * 6f);
                            }
                    }
        }

        void Pyramid(Transform root, Vector3 at, float baseW, int tiers)
        {
            float h = 5f;
            for (int i = 0; i < tiers; i++)
            {
                float w = baseW - i * (baseW / (tiers + 1));
                Block("Tier", i % 2 == 0 ? mStone : mPlaster, root, at.x - w / 2, at.x + w / 2, at.y + i * h, at.y + (i + 1) * h, at.z - w / 2, at.z + w / 2, 4f, false);
            }
            float tw = baseW / (tiers + 1) * 0.9f;
            Block("Shrine", mRed, root, at.x - tw / 2, at.x + tw / 2, at.y + tiers * h, at.y + tiers * h + 4f, at.z - tw / 2, at.z + tw / 2, 2f, false);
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
        }

        /// <summary>Starts next to the hero you came from (looking at him), else on the terrace outside your room.</summary>
        void Arrive()
        {
            Standee s = null;
            if (from != null) s = standees.Find(x => x.c == from);
            if (s != null)
            {
                // stand on the open side of him: toward the terrace's middle up there, toward the open yard south of the fountain below
                var open = s.home.y > 1f ? new Vector3(0, s.home.y, 20f) : new Vector3(0, 0, -9f);
                var dir = open - s.home; dir.y = 0;
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
                var at = s.home + dir.normalized * 2.6f + new Vector3(0, 0.05f, 0);
                var look = s.home - at; look.y = 0;
                PlacePlayer(at, Quaternion.LookRotation(look).eulerAngles.y);
            }
            else PlacePlayer(new Vector3(0, Upper + 0.05f, 20.5f), 180f);
            ShowPlace(PlaceName(player.position), "Tonatitlan");
        }

        public override void Update()
        {
            if (world == null || player == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            ReadInput(dt);
            Move(dt);
            UpdateCamera(dt);
            UpdateStandees(dt);
            UpdateNear();
            UpdateLife(dt);
            UpdateHud();
        }

        void ReadInput(float dt)
        {
            moveInput = Vector2.zero;
            float turn = 0f, tilt = 0f;
            bool talking = talkingTo != null;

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
                if (Input.GetKeyDown(KeyCode.Space)) Jump();
                if (Input.GetKeyDown(KeyCode.E) && near != null) StartTalk(near);
            }
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) NextLine();

            if (!talking)
            {
                yaw += turn;
                pitch = Mathf.Clamp(pitch - tilt, -70f, 70f);
            }
        }

        bool Shift { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); } }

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
            if (body.isGrounded && speed > 0.2f) bobT += dt * speed * 2.2f;
            bobAmt = Mathf.Lerp(bobAmt, body.isGrounded && speed > 0.2f ? 1f : 0f, dt * 8f);
            // never fall out of the world
            if (player.position.y < -8f) PlacePlayer(new Vector3(0, 0.1f, -6f), 0f);
        }

        void UpdateCamera(float dt)
        {
            var eye = player.position + new Vector3(0, Eye, 0);
            if (Settings.HeadBob) eye += new Vector3(0, Mathf.Sin(bobT * 2f) * 0.045f * bobAmt, 0) + Quaternion.Euler(0, yaw, 0) * new Vector3(Mathf.Cos(bobT) * 0.03f * bobAmt, 0, 0);
            Quaternion want = Quaternion.Euler(pitch, yaw, 0);
            if (talkingTo != null)
            {
                // ease the view toward his face while he talks
                var faceAt = talkingTo.root.position + new Vector3(0, talkingTo.height * 0.78f, 0);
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
        static SpotDef Spot(string id)
        {
            switch (id)
            {
                // courtyard
                case "rowan": return new SpotDef(-12f, 0f, 2.8f, 0f, 1.0f);           // Linden in the garden
                case "thane": return new SpotDef(13f, 0f, 6.2f, 180f, 0f);            // under the great tree; roots go deep
                case "lumen": return new SpotDef(0f, 0f, -4.6f, 180f, 1f);            // performing at the fountain
                case "brannoc": return new SpotDef(15.3f, 0f, -1.5f, -90f, 0.8f);     // by the oven
                case "durgan": return new SpotDef(-13.6f, 0f, -11f, 90f, 1.4f);       // the training yard
                case "bram": return new SpotDef(-10.4f, 0f, -11f, -90f, 1.4f);
                case "garrick": return new SpotDef(-18.6f, 0f, 9.5f, 90f, 1f);        // mending the west wall
                // palace
                case "aurelian": return new SpotDef(-2.5f, Upper, 17.6f, 180f, 1.2f); // on the terrace over the courtyard
                case "caelum": return new SpotDef(4.5f, Upper, 18.2f, 200f, 1.2f);
                case "lucien": return new SpotDef(-18.6f, 0f, 16.6f, 180f, 0.4f);     // at the foot of the west stair
                case "hector": return new SpotDef(18.6f, 0f, 16.6f, 180f, 0.4f);      // at the foot of the east stair
                case "corin": return new SpotDef(-6f, 0f, 19.6f, 180f, 1f);           // under the colonnade
                case "pip": return new SpotDef(6f, 0f, 19.6f, 180f, 1f);
                // temple heroes wait at the parapet, looking out to the temple
                case "tezca": return new SpotDef(-2.6f, 0f, -16.8f, 180f, 1.2f);
                case "bartholomew": return new SpotDef(3.2f, 0f, -16.8f, 180f, 0.5f);
                case "elden": return new SpotDef(-6.2f, 0f, -15.0f, 160f, 0.8f);
                case "ishan": return new SpotDef(7.4f, 0f, -15.4f, 200f, 0.8f);
                case "noct": return new SpotDef(0.4f, 0f, -14.6f, 180f, 1f);
                // market heroes at the market corner
                case "hildergrant": return new SpotDef(14.8f, 0f, -15.4f, 90f, 0.8f);
                case "ozric": return new SpotDef(14.8f, 0f, -11.2f, 90f, 0.6f);
                case "griff": return new SpotDef(14.8f, 0f, -7.0f, 90f, 0.8f);
                case "jasper": return new SpotDef(11.6f, 0f, -12.8f, 120f, 1.2f);
                case "kesh": return new SpotDef(11.8f, 0f, -8.6f, 60f, 1.4f);
                case "kael": return new SpotDef(9.2f, 0f, -15.8f, 150f, 0.3f);
                // street heroes along the west wall
                case "marrek": return new SpotDef(-17.6f, 0f, -4.5f, 90f, 1f);
                case "finn": return new SpotDef(-16.4f, 0f, -2f, 90f, 1.2f);
                case "reyn": return new SpotDef(-17.8f, 0f, 0.6f, 60f, 0.8f);
                case "vesper": return new SpotDef(-18.8f, 0f, 14.6f, 120f, 0.3f);
                case "toma": return new SpotDef(-15.2f, 0f, -6.4f, 60f, 1f);
            }
            // anyone new: a free place around the fountain
            int h = Mathf.Abs(id.GetHashCode()) % 12;
            float a = h * Mathf.PI * 2f / 12f;
            return new SpotDef(Mathf.Cos(a) * 8.5f, 0f, Mathf.Sin(a) * 8.5f, -a * Mathf.Rad2Deg - 90f, 1f);
        }

        /// <summary>How tall a hero's standee is, relative to the usual 2.1 m (the little ones smaller, the big ones bigger).</summary>
        static float Scale(string id)
        {
            switch (id)
            {
                case "pip": return 0.78f;
                case "toma": return 0.82f;
                case "tezca": return 0.86f;
                case "rowan": case "lumen": case "jasper": return 0.92f;
                case "brannoc": return 1.18f;
                case "durgan": case "garrick": case "bram": return 1.12f;
                case "thane": case "bartholomew": return 1.08f;
            }
            return 1f;
        }

        Material matShadow;

        void BuildStandees(Transform root)
        {
            matShadow = Unlit(Soft, new Color(0, 0, 0, 0.5f), 2003);
            foreach (var hs in Game.Save.heroes)
            {
                var c = Game.DB.Character(hs.id);
                if (c == null) continue;
                var spr = c.FullBody(Emotion.Neutral) ?? c.GetPortrait(hs.costume);
                if (spr == null) continue;
                var sp = Spot(c.id);
                var s = new Standee { c = c, home = sp.at, target = sp.at, seed = Random.value * 10f, radius = sp.wander, wait = Random.Range(1f, 5f) };
                var go = new GameObject(c.id);
                go.transform.SetParent(root, false);
                go.transform.position = sp.at;
                s.root = go.transform;
                // the cut-out: the full-body picture at its own shape, standing on the ground
                float hgt = 2.1f * Scale(c.id);
                float aspect = spr.rect.height > 0 ? spr.rect.width / spr.rect.height : 0.5f;
                float w = hgt * aspect;
                if (c.FullBody(Emotion.Neutral) == null) { hgt = 1.6f; w = 1.6f; }   // a square portrait while full art is missing
                s.height = hgt;
                var card = new GameObject("Card");
                card.transform.SetParent(go.transform, false);
                s.card = card.transform;
                var artMat = new Material(UnlitShader);
                artMat.mainTexture = spr.texture;
                artMat.renderQueue = 2960;
                Piece("Art", Meshes.Card(w, hgt, spr, 0f, 0f), artMat, card.transform);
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
                float breath = 1f + Mathf.Sin(t * 1.9f) * 0.012f;
                s.card.localScale = new Vector3(1f, Settings.BatterySaver ? 1f : breath, 1f);
                s.card.localPosition = new Vector3(0, walking ? Mathf.Abs(Mathf.Sin(t * 7f)) * 0.06f : 0f, 0);
            }
        }

        void UpdateNear()
        {
            near = null;
            if (talkingTo != null) return;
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
            var jump = RoundButton(controlsHolder, "Jump", new Vector2(-10, 10), 140, Jump);
            var run = RoundButton(controlsHolder, "Run", new Vector2(-180, 10), 120, () => { running = !running; RefreshRun(); });
            runImg = run;
            RefreshRun();

            // the Talk button (above Jump, when someone is close)
            talkHolder = UI.Node("TalkHolder", hud);
            UI.Place(talkHolder, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 210), new Vector2(380, 84));
            talkBtn = UI.Button(talkHolder, "Talk", () => { if (near != null) StartTalk(near); }, BtnStyle.Gold, 26);
            UI.Fill(talkBtn.GetComponent<RectTransform>());
            talkText = talkBtn.GetComponentInChildren<Text>();
            talkHolder.gameObject.SetActive(false);

            // the keyboard hint (PC only)
            if (!Application.isMobilePlatform)
            {
                var hint = UI.Text(hud, "WASD move · drag to look · Shift run · Space jump · E talk · Esc leave", 19, UI.Mute, TextAnchor.LowerLeft);
                UI.Place(hint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 22), new Vector2(900, 28));
                UI.Shadow(hint, 2); hint.raycastTarget = false;
            }

            BuildTalkBox();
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

        void ShowPlace(string place, string sub)
        {
            currentPlace = place;
            placeText.text = place;
            placeSub.text = sub;
            placeShown = Time.time;
        }

        string PlaceName(Vector3 p)
        {
            if (p.y > Upper - 0.5f && p.z > 22.3f) return "Your Room";
            if (p.y > Upper - 0.5f && p.z > 16f) return "Palace Terrace";
            if (p.z > 18.5f && Mathf.Abs(p.x) > 10f) return "Grand Stair";
            return "Palace Courtyard";
        }

        void UpdateHud()
        {
            string place = PlaceName(player.position);
            if (place != currentPlace) ShowPlace(place, "Tonatitlan");
            float age = Time.time - placeShown;
            placeGroup.alpha = age < 3f ? Mathf.Clamp01(age * 3f) : Mathf.Clamp01(1f - (age - 3f) / 0.8f);
            clockText.text = (tod == Tod.Dawn ? "Dawn" : tod == Tod.Day ? "Day" : tod == Tod.Dusk ? "Dusk" : "Night") + " · " + DateTime.Now.ToString("HH:mm");

            bool talking = talkingTo != null;
            controlsHolder.gameObject.SetActive(!talking);
            talkHolder.gameObject.SetActive(!talking && near != null);
            if (near != null && talkText != null) talkText.text = "Talk to " + near.c.ShortName + (Application.isMobilePlatform ? "" : "  (E)");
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
            UI.Place(holder, new Vector2(0, 1), new Vector2(0, 1), new Vector2(184 * K, -86 * K), new Vector2(200 * K, 194 * K));
            var well = UI.Fill(UI.Node("Well", holder), 19 * K, 19 * K, 20 * K, 18 * K);
            well.gameObject.AddComponent<RectMask2D>();
            face = UI.Fill(UI.Node("Face", well)).gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            var frameArt = Vn("vn_portrait_frame");
            if (frameArt != null) { var fr = UI.Image(holder, Color.white, frameArt, "Frame"); UI.Fill(fr.rectTransform); fr.raycastTarget = false; }

            var plateArt = Vn("vn_nameplate");
            var plate = UI.Image(talkBox, plateArt != null ? Color.white : UI.BannerRed, plateArt, "Nameplate").rectTransform;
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
            UI.Place(row, new Vector2(1, 1), new Vector2(1, 0), new Vector2(-200 * K, 10), new Vector2(460, 64));
            UI.HLayout(row, 14, 0, TextAnchor.MiddleRight);
            UI.Size(UI.Button(row, "Hero page", () => { var c = talkingTo != null ? talkingTo.c : null; if (c != null) { HeroDetailScreen.StartTab = 3; GameRoot.I.Navigate(ScreenId.HeroDetail, c); } }, BtnStyle.Dark, 22), 210, 60);
            UI.Size(UI.Button(row, "Bye", EndTalk, BtnStyle.Dark, 22), 150, 60);

            talkBox.gameObject.SetActive(false);
        }

        void StartTalk(Standee s)
        {
            if (s == null) return;
            talkingTo = s; s.talking = true;
            moveFinger = -1; lookFinger = -1; HideStick(); mouseLooking = false;
            nameText.text = s.c.ShortName.ToUpperInvariant();
            var es = Vn("vn_emblem_" + s.c.element.ToString().ToLowerInvariant());
            emblemL.sprite = es; emblemR.sprite = es;
            emblemL.enabled = emblemR.enabled = es != null;
            talkBox.gameObject.SetActive(true);
            lastLine = -1;
            Say(Game.DB.Greeting(s.c.personality, DateTime.Now.Hour), Emotion.Happy);
        }

        void NextLine()
        {
            if (talkingTo == null) return;
            if (!lineDone) { lineDone = true; return; }   // the first tap finishes the line
            var lines = talkingTo.c.tapLines;
            if (lines == null || lines.Count == 0) { EndTalk(); return; }
            int k;
            do { k = Random.Range(0, lines.Count); } while (lines.Count > 1 && k == lastLine);
            lastLine = k;
            string line = lines[k];
            Say(line, MoodOf(line));
        }

        /// <summary>A light guess at the line's feeling, for his face in the box.</summary>
        static Emotion MoodOf(string line)
        {
            if (string.IsNullOrEmpty(line)) return Emotion.Neutral;
            if (line.Contains("?!") || line.Contains("!?")) return Emotion.Surprised;
            if (line.EndsWith("?")) return Emotion.Confused;
            if (line.Contains("...") || line.Contains("…")) return Emotion.Serious;
            if (line.Contains("!")) return Emotion.Happy;
            return Emotion.Neutral;
        }

        void Say(string text, Emotion mood)
        {
            var c = talkingTo.c;
            var spr = c.Expression(mood) ?? c.GetPortrait(Game.Owned(c.id) != null ? Game.Owned(c.id).costume : 0);
            if (spr != null)
            {
                face.texture = spr.texture;
                var tr = spr.textureRect;
                float tw = spr.texture.width, th = spr.texture.height;
                if (tr.height > tr.width) { float side = tr.width; face.uvRect = new Rect(tr.x / tw, (tr.y + tr.height - side) / th, side / tw, side / th); }
                else face.uvRect = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
            }
            face.enabled = spr != null;
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            typing = GameRoot.I.StartCoroutine(Type(text));
        }

        IEnumerator Type(string text)
        {
            lineDone = false;
            bodyText.text = "";
            if (talkingTo != null) Voice.Speak(talkingTo.c, text, VoiceMood.Talk);
            for (int i = 1; i <= text.Length; i++)
            {
                if (lineDone || talkingTo == null) break;
                bodyText.text = text.Substring(0, i);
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
            if (talkBox != null) talkBox.gameObject.SetActive(false);
        }
    }

    /// <summary>Textures for the city, made in code and tileable: stone, flagstones, plaster, carved fret, wood, cloth, water.</summary>
    public static class CityTex
    {
        static Texture2D stone, flag, plaster, fret, wood, cloth, water, wheel;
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
