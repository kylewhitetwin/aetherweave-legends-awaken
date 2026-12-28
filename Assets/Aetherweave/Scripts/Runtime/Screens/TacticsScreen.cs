using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Owner, 21 Dec: "Tactics (Beta)", a Fire Emblem-style prototype on one map, the Shattered Arches at dusk (rules in
    /// Battle/TacticsBoard.cs). Owner's picks: the plan as proposed (12x10, six heroes vs about eight monsters, Rout,
    /// phases, elements as the weapon triangle, supports, terrain, no permadeath); the heroes' cards standing on round
    /// bases like board-game minis; a tilted camera you can pan, pinch to zoom and twist to turn; opened from the Campaign.
    /// Tap a hero, tap a blue tile to move, then Attack / Skill / Ultimate / Wait; a forecast shows the numbers first.
    /// </summary>
    public partial class TacticsScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return Game.DB.battleMusic; } }
        public override void Rebuild() { }

        const float S = 1.6f;   // one tile, in world units

        TacticsBoard board;
        GameObject world;
        Camera cam;
        Vector3 camPos; Quaternion camRot; float camFov, camNear, camFar; CameraClearFlags camClear; Color camBg; bool camOrtho;
        Light sceneLight; float sceneLightIntensity;
        RenderKit.SceneState renderState;
        ScriptableObject post;
        int quality;

        // camera
        Vector3 look; float yaw = 0f, pitch = 52f, dist = 17f;
        Vector3 lookGoal; bool following;
        bool dragging; Vector2 dragLast, dragStart; float dragStartTime, pinchLast, twistLast; bool twisting;

        // the board's pieces
        Renderer[,] marks;
        class Mini
        {
            public TUnit t; public Transform root, card; public Renderer art, frame, hpFill, hpBack; public float hurt, lunge, fall = -1f; public Vector3 lungeTo; public Transform ring;
            // the chibi standing in for the card (TacticsChibis)
            public ChibiActor chibi; public Transform cT; public Mesh cMesh; public Material cMat; public bool cShader; public Color cTint = Color.white;
            public Vector2[] cpx, cuv; public Vector3[] cverts; public Vector3 face = Vector3.forward;
        }
        readonly Dictionary<TUnit, Mini> minis = new Dictionary<TUnit, Mini>();
        readonly List<Transform> flames = new List<Transform>();
        readonly List<Light> torches = new List<Light>();

        // play state
        enum Mode { Idle, Selected, Menu, Target, Forecast, Busy, Over, Canto }
        Mode mode = Mode.Idle;
        TUnit sel, aim; TAction act;
        Dictionary<Vector2Int, int> reach;

        // HUD
        RectTransform hud, infoPanel, menuPanel, forecastPanel, popLayer;
        Text titleText, bannerText, infoText, forecastText;
        Image infoArt;
        Button endBtn;
        CanvasGroup bannerGroup;

        public override void Build()
        {
            quality = Mathf.Clamp(Settings.LodgeQuality, 0, 2);
            if (Settings.BatterySaver) quality = Mathf.Min(quality, 1);
            GameRoot.I.SetBackdrop(false);
            board = MakeBoard(Random.Range(1, 99999));
            dangerOn = PlayerPrefs.GetInt("aw.tactics.danger", 0) == 1;
            BuildWorld();
            BuildHud();
            look = lookGoal = TileCentre(5.5f, 2.5f);
            UpdateCamera(1f);
            bool any = false; foreach (var t in board.Side(true)) any = true;
            if (!any) { RefreshHud(); ShowEnd("No heroes yet", "Recruit a hero to try the tactics prototype."); return; }
            // deploy first: pick and place the heroes, then Start battle (TacticsExtras)
            deploying = true;
            endBtn.gameObject.SetActive(false); dangerBtn.gameObject.SetActive(false);
            BuildDeployHud();
        }

        public override void OnClose()
        {
            if (world != null) { world.SetActive(false); Object.Destroy(world); }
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

        public static void Leave() { CampaignScreen.Return3D = ScreenId.Campaign; GameRoot.I.Navigate(ScreenId.Home); }   // back to Home, where the Beta menu is

        // =====================================================================
        // the world
        // =====================================================================

        static Vector3 TileCentre(float x, float y) { return new Vector3((x - (TacticsBoard.W - 1) * 0.5f) * S, 0f, (y - (TacticsBoard.H - 1) * 0.5f) * S); }
        float TileTop(int x, int y) { return board.tiles[x, y] == TTile.Pool ? 0.02f : 0.16f; }

        GameObject Piece(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static Texture2D Tex(string n) { return Resources.Load<Texture2D>("Textures/Lodge3D/tex_" + n); }
        static Texture2D Nrm(string n) { return Resources.Load<Texture2D>("Textures/Lodge3D/nrm_" + n); }
        static Material Stone(string n, Color c, float smooth)
        {
            var t = Tex(n);
            var m = RenderKit.Lit(t, c, smooth);
            var nr = Nrm(n); if (nr != null) RenderKit.Bump(m, nr, 0.9f);
            return m;
        }

        void BuildWorld()
        {
            world = new GameObject("TacticsMap");
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Tactics Camera"); cg.transform.SetParent(world.transform, false); cam = cg.AddComponent<Camera>(); }
            camPos = cam.transform.position; camRot = cam.transform.rotation; camFov = cam.fieldOfView; camNear = cam.nearClipPlane; camFar = cam.farClipPlane;
            camClear = cam.clearFlags; camBg = cam.backgroundColor; camOrtho = cam.orthographic;
            cam.orthographic = false; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(232, 150, 110, 255);
            cam.fieldOfView = 40f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 260f;
            sceneLight = Object.FindAnyObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }
            renderState = RenderKit.SceneState.Capture(cam);
            RenderKit.CameraFX(cam, quality, false);
            RenderKit.SetAmbient(new Color32(150, 120, 130, 255), new Color32(120, 92, 88, 255), new Color32(52, 40, 38, 255));
            RenderSettings.ambientLight = new Color32(120, 92, 88, 255);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(214, 150, 126, 255);
            RenderSettings.fogStartDistance = 40f; RenderSettings.fogEndDistance = 140f;
            QualitySettings.pixelLightCount = quality >= 2 ? 6 : quality == 1 ? 4 : 2;
            post = RenderKit.PostFX(world.transform, new RenderKit.Grade { exposure = 0.12f, contrast = 12f, saturation = 10f, temperature = 12f, bloom = 0.7f, bloomThreshold = 0.9f, vignette = 0.28f }, quality);

            var t = world.transform;
            // the dusk sun, low in the west
            var sg = new GameObject("Sun"); sg.transform.SetParent(t, false);
            var sun = sg.AddComponent<Light>(); sun.type = LightType.Directional;
            sun.color = new Color32(255, 186, 130, 255); sun.intensity = 1.05f;
            sg.transform.rotation = Quaternion.Euler(32f, -58f, 0f);
            RenderKit.SunShadows(sun, quality, Settings.BatterySaver, 0.75f);
            var fg = new GameObject("Fill"); fg.transform.SetParent(t, false);
            var fill = fg.AddComponent<Light>(); fill.type = LightType.Directional; fill.color = new Color32(150, 160, 220, 255); fill.intensity = 0.3f;
            fg.transform.rotation = Quaternion.Euler(40f, 120f, 0f);

            // sky and far hills
            Piece("Sky", Meshes.Dome(200f, 32, 12, new Color32(96, 92, 150, 255), new Color32(240, 160, 118, 255)), RenderKit.Unlit(null, Color.white, 1000), t);
            Piece("Hills", Meshes.Mountains(150f, 96, 8f, 26f, 5, new Color32(110, 76, 96, 255), new Color32(170, 110, 110, 255)), RenderKit.Unlit(null, Color.white, 1002), t);

            // the grass around the old courtyard
            var grassT = Tex("grass_chinampa");
            var grass = RenderKit.Lit(grassT != null ? (Texture)grassT : ProtoTextures.Grass(), new Color32(170, 160, 120, 255), 0.05f);
            if (Nrm("grass_chinampa") != null) RenderKit.Bump(grass, Nrm("grass_chinampa"), 0.8f);
            var g = Piece("Grass", Meshes.Box(90f, 0.2f, 90f, 4f), grass, t); g.transform.position = new Vector3(0, -0.2f, 0);

            BuildTiles(t);
            BuildDangerMarks(t);
            BuildRuins(t);
            BuildDressing(t);
            foreach (var u in board.units) AddMini(u);
        }

        void BuildTiles(Transform t)
        {
            var floor = Stone("plaza_stone", new Color32(222, 208, 190, 255), 0.22f);
            var floorB = Stone("plaza_stone", new Color32(200, 186, 170, 255), 0.22f);
            var ivy = RenderKit.Lit(ProtoTextures.Leaves(), new Color32(90, 150, 80, 255), 0.1f);
            var rim = Stone("temple_stone_dark", new Color32(140, 128, 120, 255), 0.15f);
            var water = RenderKit.Water(ProtoTextures.Dirt(), new Color32(70, 120, 120, 255), new Color32(20, 50, 60, 255), new Vector2(0.01f, 0.02f), 2f, 0.8f, Settings.BatterySaver ? 0 : quality)
                        ?? RenderKit.Lit(null, new Color32(60, 100, 110, 255), 0.85f);
            marks = new Renderer[TacticsBoard.W, TacticsBoard.H];
            var markMesh = Meshes.FlatQuad(S * 0.9f);
            for (int x = 0; x < TacticsBoard.W; x++)
                for (int y = 0; y < TacticsBoard.H; y++)
                {
                    var c = TileCentre(x, y);
                    var kind = board.tiles[x, y];
                    if (kind == TTile.Pool)
                    {
                        var basin = Piece("PoolRim", Meshes.Box(S * 0.98f, 0.06f, S * 0.98f, 1.2f), rim, t); basin.transform.position = c;
                        var w = Piece("Pool", Meshes.FlatQuad(S * 0.98f), water, t); w.transform.position = c + Vector3.up * 0.02f;
                    }
                    else
                    {
                        var tile = Piece("Tile", Meshes.Box(S * 0.96f, 0.16f, S * 0.96f, 1.6f), (x + y) % 2 == 0 ? floor : floorB, t);
                        tile.transform.position = c;
                        if (kind == TTile.Ivy)
                            for (int k = 0; k < 3; k++)
                            {
                                var leaf = Piece("Ivy", Meshes.Rock(0.32f + 0.08f * k, x * 31 + y * 7 + k, 0.25f), ivy, t);
                                leaf.transform.position = c + new Vector3(Mathf.Sin(k * 2.1f + x) * 0.42f, 0.2f, Mathf.Cos(k * 1.7f + y) * 0.42f);
                                leaf.transform.localScale = new Vector3(1.2f, 0.45f, 1.2f);
                            }
                    }
                    var mk = Piece("Mark", markMesh, RenderKit.Unlit(null, new Color(0.3f, 0.6f, 1f, 0.45f), 2600), t);
                    mk.transform.position = c + Vector3.up * (TileTop(x, y) + 0.02f);
                    marks[x, y] = mk.GetComponent<MeshRenderer>();
                    mk.SetActive(false);
                }
            // a worn border round the courtyard
            var border = Piece("Border", Meshes.Box(TacticsBoard.W * S + 0.8f, 0.1f, TacticsBoard.H * S + 0.8f, 2f), rim, t);
            border.transform.position = new Vector3(0, -0.02f, 0);
        }

        /// <summary>Ruin tiles: broken pillars; two ruins side by side carry a fallen-arch lintel between them.</summary>
        void BuildRuins(Transform t)
        {
            var block = Stone("stone_block_wall", new Color32(214, 200, 182, 255), 0.12f);
            var dark = Stone("temple_stone_dark", new Color32(190, 176, 160, 255), 0.15f);
            var moss = RenderKit.Lit(ProtoTextures.Leaves(), new Color32(80, 130, 70, 255), 0.1f);
            for (int x = 0; x < TacticsBoard.W; x++)
                for (int y = 0; y < TacticsBoard.H; y++)
                {
                    if (board.tiles[x, y] != TTile.Ruin) continue;
                    var c = TileCentre(x, y);
                    float h = 1.3f + Mathf.Abs(Mathf.Sin(x * 3.1f + y * 1.7f)) * 1.6f;
                    var p = Piece("Pillar", Meshes.Box(S * 0.7f, h, S * 0.7f, 1.4f), block, t);
                    p.transform.position = c + Vector3.up * 0.16f;
                    p.transform.rotation = Quaternion.Euler(0, (x * 13 + y * 7) % 10 - 5, 0);
                    var cap = Piece("Cap", Meshes.Box(S * 0.86f, 0.22f, S * 0.86f, 1.4f), dark, t);
                    cap.transform.position = c + Vector3.up * (0.16f + h);
                    cap.transform.rotation = Quaternion.Euler((x % 3 - 1) * 4f, 0, (y % 3 - 1) * 5f);
                    var mo = Piece("Moss", Meshes.Rock(0.3f, x * 5 + y, 0.3f), moss, t);
                    mo.transform.position = c + new Vector3(0.3f, 0.3f, -0.3f); mo.transform.localScale = new Vector3(1.3f, 0.5f, 1.3f);
                    // the arch: a lintel across to a ruin on the right
                    if (x + 1 < TacticsBoard.W && board.tiles[x + 1, y] == TTile.Ruin && x % 2 == 0)
                    {
                        float h2 = 1.3f + Mathf.Abs(Mathf.Sin((x + 1) * 3.1f + y * 1.7f)) * 1.6f;
                        var l = Piece("Lintel", Meshes.Box(S * 1.9f, 0.35f, S * 0.6f, 1.4f), dark, t);
                        l.transform.position = (c + TileCentre(x + 1, y)) * 0.5f + Vector3.up * (0.16f + Mathf.Min(h, h2) + 0.15f);
                    }
                }
        }

        /// <summary>Braziers at the four corners (torchlight on the cards), a few trees and fallen stones beyond the border.</summary>
        void BuildDressing(Transform t)
        {
            var bronze = RenderKit.Lit(null, new Color32(150, 104, 58, 255), 0.62f, 0.85f);
            var soft = UI.Soft != null ? UI.Soft.texture : null;
            var flame = RenderKit.Unlit(soft, new Color(1f, 0.6f, 0.22f, 0.95f), 3005);
            float ex = (TacticsBoard.W * 0.5f + 0.9f) * S, ez = (TacticsBoard.H * 0.5f + 0.9f) * S;
            foreach (var c in new[] { new Vector3(-ex, 0, -ez), new Vector3(ex, 0, -ez), new Vector3(-ex, 0, ez), new Vector3(ex, 0, ez) })
            {
                var post = Piece("Brazier", Meshes.Cylinder(0.18f, 1.5f, 10, 1f), bronze, t); post.transform.position = c;
                var bowl = Piece("Bowl", Meshes.Blob(0.5f, 14, 3), bronze, t); bowl.transform.position = c + Vector3.up * 1.6f; bowl.transform.localScale = new Vector3(1, 0.45f, 1);
                var f = Piece("Flame", Meshes.Quad(0.9f, 1.2f, 0f), flame, t); f.transform.position = c + Vector3.up * 1.7f; flames.Add(f.transform);
                var lg = new GameObject("Torch"); lg.transform.SetParent(t, false); lg.transform.position = c + Vector3.up * 2.2f;
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color32(255, 150, 70, 255); l.range = 9f; l.intensity = 1.6f;
                torches.Add(l);
            }
            var bark = RenderKit.Lit(ProtoTextures.Bark(), new Color32(110, 88, 70, 255), 0.1f);
            var leaves = RenderKit.Lit(ProtoTextures.Leaves(), new Color32(80, 130, 70, 255), 0.08f);
            var rng = new System.Random(4);
            for (int i = 0; i < 26; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 17f + (float)rng.NextDouble() * 14f;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.85f);
                float h = 3f + (float)rng.NextDouble() * 3f;
                var tr = Piece("Trunk", Meshes.Cylinder(0.3f, h, 7, 1f), bark, t); tr.transform.position = p;
                for (int k = 0; k < 3; k++)
                {
                    var b = Piece("Leaves", Meshes.Rock(1.6f + (float)rng.NextDouble(), i * 5 + k, 0.2f), leaves, t);
                    b.transform.position = p + new Vector3(((float)rng.NextDouble() - 0.5f) * 1.6f, h + (float)rng.NextDouble() * 1.2f, ((float)rng.NextDouble() - 0.5f) * 1.6f);
                }
            }
        }

        // ---------- the minis: a card on a round base ----------

        void AddMini(TUnit u)
        {
            var m = new Mini { t = u };
            var root = new GameObject(u.Name).transform;
            root.SetParent(world.transform, false);
            root.position = TileCentre(u.x, u.y) + Vector3.up * TileTop(u.x, u.y);
            m.root = root;
            bool boss = u.u.isBoss;
            float sc = boss ? 1.25f : 1f;
            var ec = ElementInfo.Color(u.u.element);
            var baseMat = RenderKit.Lit(null, u.IsHero ? (Color)new Color32(196, 150, 70, 255) : (Color)new Color32(70, 52, 52, 255), 0.6f, 0.8f);
            var b = Piece("Base", Meshes.Cylinder(0.56f * sc, 0.1f, 28, 1f), baseMat, root);
            var ring = Piece("Ring", Meshes.Annulus(0.5f * sc, 0.6f * sc, 32, 1f), RenderKit.Unlit(null, new Color(ec.r, ec.g, ec.b, 0.95f), 2601), root);
            ring.transform.localPosition = new Vector3(0, 0.105f, 0);
            m.ring = ring.transform;
            // the card stands up from the base and turns to face the camera
            var card = new GameObject("Card").transform; card.SetParent(root, false); card.localPosition = new Vector3(0, 0.1f, 0); card.localScale = Vector3.one * sc;
            m.card = card;
            float w = 1.05f, h = 1.4f;
            var art = u.u.Art;
            var slab = Piece("Slab", Meshes.Box(w + 0.08f, h + 0.08f, 0.06f, 1f), baseMat, card); slab.transform.localPosition = new Vector3(0, -0.04f, 0.06f);
            var artMat = RenderKit.Unlit(art != null ? art.texture : null, u.u.Tint, 3000);
            Sprite frame = u.IsHero && u.u.hero != null ? UI.CardFrameFor(u.u.hero) : null;
            if (frame != null)
            {
                var wdw = Widgets.FrameWindow;
                float aw = w * (wdw.z - wdw.x), ah = h * (wdw.w - wdw.y);
                m.art = Piece("Art", Meshes.Card(aw, ah, art, h * wdw.y, w * ((wdw.x + wdw.z) * 0.5f - 0.5f)), artMat, card).GetComponent<MeshRenderer>();
                var fr = Piece("Frame", Meshes.Card(w, h, frame, 0f, 0f), RenderKit.Unlit(frame.texture, Color.white, 3000), card);
                fr.transform.localPosition = new Vector3(0, 0, -0.03f);
                m.frame = fr.GetComponent<MeshRenderer>();
            }
            else m.art = Piece("Art", Meshes.Card(w, h, art, 0f, 0f), artMat, card).GetComponent<MeshRenderer>();
            // HP bar above the card
            m.hpBack = Piece("HpBack", Meshes.Quad(1.0f, 0.12f, 0.5f), RenderKit.Unlit(null, new Color(0, 0, 0, 0.7f), 3010), card).GetComponent<MeshRenderer>();
            m.hpBack.transform.localPosition = new Vector3(0, h + 0.18f, -0.04f);
            m.hpFill = Piece("HpFill", Meshes.Quad(0.96f, 0.08f, 0.5f), RenderKit.Unlit(null, u.IsHero ? new Color(0.45f, 0.9f, 0.5f) : new Color(0.95f, 0.35f, 0.3f), 3011), card).GetComponent<MeshRenderer>();
            m.hpFill.transform.localPosition = new Vector3(0, h + 0.18f, -0.05f);
            minis[u] = m;
            AttachMapChibi(m);   // his chibi instead of the card, when he has a set
        }

        // =====================================================================
        // HUD
        // =====================================================================

        void BuildHud()
        {
            // phone sizes (owner, 25 Dec: every platform uses the phone layout): big touch targets, readable text
            hud = UI.Fill(UI.Node("TacticsHud", root));
            BuildFlash();
            var back = UI.Button(hud, "‹ Story", Leave, BtnStyle.Dark, 32);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(240, 92));
            titleText = UI.Text(hud, "", 30, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(titleText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(980, 60));
            UI.Shadow(titleText, 2);
            endBtn = UI.Button(hud, "End Turn", AskEndTurn, BtnStyle.Gold, 32);
            UI.Place(endBtn.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(250, 92));
            // turn the view
            var rl = UI.Button(hud, "⟲", () => yaw -= 45f, BtnStyle.Dark, 40);
            UI.Place(rl.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-388, -20), new Vector2(100, 92));
            var rr = UI.Button(hud, "⟳", () => yaw += 45f, BtnStyle.Dark, 40);
            UI.Place(rr.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-284, -20), new Vector2(100, 92));
            // the danger zone toggle, under End Turn
            dangerBtn = UI.Button(hud, "Danger: off", ToggleDanger, BtnStyle.Dark, 26);
            UI.Place(dangerBtn.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -124), new Vector2(250, 76));
            // battle scenes on or off (Fire Emblem's animations switch)
            scenesOn = PlayerPrefs.GetInt("aw.tactics.anim", 1) == 1;
            scenesBtn = UI.Button(hud, "Scenes: on", ToggleScenes, BtnStyle.Dark, 26);
            UI.Place(scenesBtn.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -210), new Vector2(250, 76));
            RefreshScenesBtn();

            // the unit card, bottom left
            infoPanel = UI.Image(hud, new Color32(16, 12, 10, 225), null, "Info").rectTransform;
            UI.Place(infoPanel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 24), new Vector2(680, 236));
            infoPanel.pivot = new Vector2(0, 0); infoPanel.anchoredPosition = new Vector2(24, 24);
            UI.Trim(infoPanel.GetComponent<Image>(), UI.Gold, true);
            infoArt = UI.Image(infoPanel, Color.white, null, "Art"); infoArt.preserveAspect = true;
            UI.Place(infoArt.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(98, 0), new Vector2(166, 212));
            infoText = UI.Text(infoPanel, "", 26, Color.white, TextAnchor.UpperLeft, false, FontStyle.Normal);
            UI.Place(infoText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            infoText.rectTransform.offsetMin = new Vector2(196, 12); infoText.rectTransform.offsetMax = new Vector2(-14, -12);
            infoText.resizeTextForBestFit = true; infoText.resizeTextMinSize = 18; infoText.resizeTextMaxSize = 26;
            infoPanel.gameObject.SetActive(false);

            // the action menu, bottom right
            menuPanel = UI.Node("Menu", hud);
            UI.Place(menuPanel, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(340, 480));
            menuPanel.pivot = new Vector2(1, 0); menuPanel.anchoredPosition = new Vector2(-24, 24);
            var vl = menuPanel.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 12; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childAlignment = TextAnchor.LowerRight;
            menuPanel.gameObject.SetActive(false);

            // the forecast
            forecastPanel = UI.Image(hud, new Color32(16, 12, 10, 235), null, "Forecast").rectTransform;
            UI.Place(forecastPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(820, 300));
            forecastPanel.pivot = new Vector2(0.5f, 0); forecastPanel.anchoredPosition = new Vector2(0, 24);
            UI.Trim(forecastPanel.GetComponent<Image>(), UI.Gold, true);
            forecastText = UI.Text(forecastPanel, "", 30, Color.white, TextAnchor.UpperCenter, false, FontStyle.Normal);
            UI.Place(forecastText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            forecastText.rectTransform.offsetMin = new Vector2(20, 112); forecastText.rectTransform.offsetMax = new Vector2(-20, -16);
            forecastText.resizeTextForBestFit = true; forecastText.resizeTextMinSize = 20; forecastText.resizeTextMaxSize = 30;
            var ok = UI.Button(forecastPanel, "Confirm", () => { if (mode == Mode.Forecast) GameRoot.I.StartCoroutine(DoAction(sel, act, aim)); }, BtnStyle.Gold, 32);
            UI.Place(ok.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(140, 60), new Vector2(260, 88));
            var no = UI.Button(forecastPanel, "Back", () => { if (mode == Mode.Forecast) BeginTarget(act); }, BtnStyle.Dark, 32);
            UI.Place(no.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-140, 60), new Vector2(260, 88));
            forecastPanel.gameObject.SetActive(false);

            popLayer = UI.Fill(UI.Node("Pops", hud));
            bannerText = UI.Text(hud, "", 64, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Place(bannerText.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 60), new Vector2(0, 120));
            UI.Shadow(bannerText, 3);
            bannerGroup = bannerText.gameObject.AddComponent<CanvasGroup>(); bannerGroup.alpha = 0f; bannerGroup.blocksRaycasts = false;
            BuildHoldPanel();
        }

        void RefreshHud()
        {
            if (deploying) return;
            RefreshDanger();
            int foes = 0; foreach (var t in board.Side(false)) foes++;
            titleText.text = "Tactics  ·  beta     Round " + board.round + "  ·  " + (board.playerPhase ? "Player Phase" : "Enemy Phase") + "  ·  " + foes + " foes left";
            endBtn.interactable = board.playerPhase && (mode == Mode.Idle || mode == Mode.Selected);
        }

        void ShowInfo(TUnit u)
        {
            if (u == null) { infoPanel.gameObject.SetActive(false); return; }
            infoPanel.gameObject.SetActive(true);
            infoArt.sprite = u.u.Art; infoArt.color = u.u.Tint;
            var b = u.u;
            string role = u.IsHero ? ClassInfo.Name(b.cls) : (b.isBoss ? "Boss" : "Monster");
            string skill = u.IsHero && b.hero != null ? "\nSkill: " + b.hero.skill.name + (u.skillWait > 0 ? " (" + u.skillWait + " turns)" : " (ready)") : "";
            string tile = "\n" + TacticsBoard.TileName(board.tiles[u.x, u.y]);
            infoText.text = "<b>" + b.name + "</b>  <color=#" + ColorUtility.ToHtmlStringRGB(ElementInfo.Color(b.element)) + ">" + ElementInfo.Name(b.element) + "</color>  " + role +
                "\nHP " + Mathf.CeilToInt(b.hp) + " / " + Mathf.RoundToInt(b.maxHp) + (b.shield > 0 ? "  +" + Mathf.RoundToInt(b.shield) + " shield" : "") +
                "\nATK " + Mathf.RoundToInt(b.Stat(StatKind.ATK)) + "   DEF " + Mathf.RoundToInt(b.Stat(StatKind.DEF)) + "   Move " + u.move + "   Range " + (u.maxRange > 1 ? "1-" + u.maxRange : "1") +
                (u.IsHero ? "\nEnergy " + Mathf.RoundToInt(b.energy) + " / " + Mathf.RoundToInt(board.cfg.ultimateCost) : "") + skill + tile;
        }

        void ShowMenu()
        {
            for (int i = menuPanel.childCount - 1; i >= 0; i--) Object.Destroy(menuPanel.GetChild(i).gameObject);
            menuPanel.gameObject.SetActive(true);
            AddMenu("Attack", TAction.Attack, board.Targets(sel, TAction.Attack, sel.x, sel.y).Count > 0);
            if (sel.u.hero != null) AddMenu("Skill: " + sel.u.hero.skill.name, TAction.Skill, board.CanUse(sel, TAction.Skill) && board.Targets(sel, TAction.Skill, sel.x, sel.y).Count > 0);
            if (sel.u.hero != null && board.CanUse(sel, TAction.Ultimate)) AddMenu("Ultimate", TAction.Ultimate, board.Targets(sel, TAction.Ultimate, sel.x, sel.y).Count > 0);
            // the class command (Protect, Encore, Pull, Pilfer)
            string cmd = sel.u.hero != null ? TacticsBoard.CommandName(sel.u.cls) : null;
            if (cmd != null) AddMenu(cmd + (sel.cmdWait > 0 ? "  (" + sel.cmdWait + ")" : ""), TAction.Command, board.CanUse(sel, TAction.Command) && board.Targets(sel, TAction.Command, sel.x, sel.y).Count > 0);
            AddMenu("Wait", TAction.Wait, true);
            var undo = UI.Button(menuPanel, sel.moved ? "↶ Undo move" : "Cancel", UndoMove, BtnStyle.Dark, 28);
            undo.gameObject.AddComponent<LayoutElement>().preferredHeight = 84;
        }

        void AddMenu(string label, TAction a, bool on)
        {
            var b = UI.Button(menuPanel, label, () =>
            {
                if (mode != Mode.Menu) return;
                if (a == TAction.Wait) { board.Act(sel, TAction.Wait, null); AfterAction(); }
                else BeginTarget(a);
            }, a == TAction.Ultimate ? BtnStyle.Gold : BtnStyle.Dark, 28);
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = 84;
            b.interactable = on;
        }

        void HideMenus() { menuPanel.gameObject.SetActive(false); forecastPanel.gameObject.SetActive(false); }

        // =====================================================================
        // selection and actions
        // =====================================================================

        void ClearMarks() { foreach (var r in marks) if (r != null) r.gameObject.SetActive(false); }
        void Mark(int x, int y, Color c) { var r = marks[x, y]; r.gameObject.SetActive(true); r.material.color = c; }

        static readonly Color Blue = new Color(0.3f, 0.6f, 1f, 0.5f), Red = new Color(1f, 0.3f, 0.25f, 0.45f), Green = new Color(0.35f, 1f, 0.5f, 0.45f), Gold = new Color(1f, 0.82f, 0.3f, 0.6f), Faint = new Color(1f, 0.35f, 0.3f, 0.2f);

        void Deselect()
        {
            sel = null; aim = null; mode = Mode.Idle; reach = null;
            ClearPath(); ClearMarks(); HideMenus(); ShowInfo(null); RefreshHud();
        }

        void Select(TUnit u)
        {
            if (sel != u) ChibiPlay(u, "guard");   // ready stance
            sel = u; mode = Mode.Selected;
            HideMenus(); ClearMarks(); ShowInfo(u);
            reach = board.Reach(u);
            // where it can walk (blue), and what it could hit from there (faint red)
            var threat = new HashSet<Vector2Int>();
            foreach (var kv in reach)
                for (int x = 0; x < TacticsBoard.W; x++)
                    for (int y = 0; y < TacticsBoard.H; y++)
                    {
                        int d = TacticsBoard.Dist(kv.Key.x, kv.Key.y, x, y);
                        if (d >= u.minRange && d <= u.maxRange) threat.Add(new Vector2Int(x, y));
                    }
            foreach (var p in threat) if (!reach.ContainsKey(p) && board.Passable(p.x, p.y)) Mark(p.x, p.y, Faint);
            foreach (var kv in reach) Mark(kv.Key.x, kv.Key.y, Blue);
            Mark(u.x, u.y, Gold);
            lookGoal = MiniPos(u); following = true;
            RefreshHud();
        }

        /// <summary>A foe's reach: where it could walk and hit next phase.</summary>
        void ShowThreat(TUnit u)
        {
            ClearMarks(); ShowInfo(u);
            var r = board.Reach(u);
            foreach (var kv in r)
            {
                Mark(kv.Key.x, kv.Key.y, Faint);
                for (int x = 0; x < TacticsBoard.W; x++)
                    for (int y = 0; y < TacticsBoard.H; y++)
                    {
                        int d = TacticsBoard.Dist(kv.Key.x, kv.Key.y, x, y);
                        if (d >= u.minRange && d <= u.maxRange && board.Passable(x, y) && !r.ContainsKey(new Vector2Int(x, y))) Mark(x, y, Red);
                    }
            }
            Mark(u.x, u.y, Gold);
        }

        void BeginTarget(TAction a)
        {
            act = a; mode = Mode.Target;
            HideMenus(); ClearMarks();
            var ts = board.Targets(sel, a, sel.x, sel.y);
            bool helps = board.Helps(sel, a);
            foreach (var t in ts) Mark(t.x, t.y, helps ? Green : Red);
            Mark(sel.x, sel.y, Gold);
            if (ts.Count == 1) { aim = ts[0]; ShowForecast(); }
            else Toast(helps ? "Tap an ally" : "Tap a target");
        }

        void ShowForecast()
        {
            mode = Mode.Forecast;
            var f = board.Forecast(sel, act, aim, sel.x, sel.y);
            forecastPanel.gameObject.SetActive(true);
            string what = act == TAction.Attack ? "Attack" : act == TAction.Skill ? sel.u.hero.skill.name : act == TAction.Command ? TacticsBoard.CommandName(sel.u.cls) : sel.u.hero.ultimate.name;
            if (f.command)
            {
                forecastText.text = "<b>" + what + "</b> on " + aim.Name + "\n<size=24>" + TacticsBoard.CommandText(sel.u.cls) + "</size>";
                return;
            }
            if (f.helps)
            {
                string fx = f.heal > 0 ? "Heals " + f.heal : f.shield > 0 ? "Shield " + f.shield : "ATK +20% for 2 turns";
                forecastText.text = "<b>" + what + "</b>\n" + fx + (f.hits.Count > 1 ? "  on " + f.hits.Count + " allies" : "  on " + aim.Name);
            }
            else
            {
                string tri = f.weak ? "  <color=#7CFF9A>Weapon advantage!</color>" : f.resisted ? "  <color=#FF8A7A>Disadvantage</color>" : "";
                string sup = "";
                int sa = board.Supports(sel, sel.x, sel.y), sd = board.Supports(aim, aim.x, aim.y);
                if (sa > 0) sup += "  Support +" + (sa * 10) + "%";
                if (sd > 0) sup += "  Their support -" + (sd * 10) + "%";
                if (board.tiles[aim.x, aim.y] == TTile.Ivy) sup += TacticsBoard.Is(sel, Role.Afflictor) ? "  Cover ignored" : "  In cover";
                if (board.Flanking(sel, aim, sel.x, sel.y)) sup += "  Flanking +15%";
                float ch = board.ChargeBonus(sel, act); if (ch > 0f) sup += "  Charge +" + Mathf.RoundToInt(ch * 100) + "%";
                if (aim.protectedBy != null && !aim.protectedBy.Down && TacticsBoard.Dist(aim.x, aim.y, aim.protectedBy.x, aim.protectedBy.y) == 1) sup += "  <color=#FFD24A>" + aim.protectedBy.Name + " will take the hit</color>";
                forecastText.text = "<b>" + what + "</b> on " + aim.Name + tri +
                    "\nDeals <b>" + f.damage + "</b>" + (f.hits.Count > 1 ? " (+" + (f.hits.Count - 1) + " nearby)" : "") + (f.kills ? "  <color=#FFD24A>Defeats!</color>" : "  (" + Mathf.CeilToInt(aim.u.hp) + " HP)") +
                    "\n" + (f.canCounter ? "Counter: takes <b>" + f.counter + "</b>" + (f.counterKills ? " <color=#FF6A5A>and falls!</color>" : "") : act == TAction.Attack ? "No counter" : "Skills can't be countered") +
                    "\n<size=20>" + sup + "</size>";
            }
        }

        IEnumerator DoAction(TUnit a, TAction what, TUnit target)
        {
            mode = Mode.Busy; HideMenus(); ClearMarks();
            var ev = board.Act(a, what, target);
            yield return PlayAction(ev);   // the exchange as a battle scene (TacticsChibis)
            // a Vanguard's hit and run: he may still use the move he had left
            if (a.canto > 0 && !a.Down && !board.over && board.Reach(a, a.canto).Count > 1) { BeginCanto(a); yield break; }
            a.canto = 0;
            AfterAction();
        }

        void AfterAction()
        {
            Deselect();
            if (board.over) { EndFight(); return; }
            if (board.PhaseDone(true)) GameRoot.I.StartCoroutine(EnemyPhase());
        }

        IEnumerator EnemyPhase()
        {
            mode = Mode.Busy;
            yield return Play(board.EndPhase());
            if (board.over) { EndFight(); yield break; }
            yield return Banner("Enemy Phase", new Color32(255, 120, 100, 255));
            foreach (var t in new List<TUnit>(board.Side(false)))
            {
                if (board.over) break;
                if (t.Down) continue;
                lookGoal = MiniPos(t); following = true;
                yield return new WaitForSecondsRealtime(0.2f);
                yield return PlayAction(board.AutoTurn(t));
            }
            if (board.over) { EndFight(); yield break; }
            yield return Play(board.EndPhase());
            if (board.over) { EndFight(); yield break; }
            yield return Banner("Player Phase", new Color32(120, 190, 255, 255));
            mode = Mode.Idle; RefreshHud();
        }

        void EndFight()
        {
            mode = Mode.Over; RefreshHud();
            if (board.won) { foreach (var h in board.Side(true)) ChibiPlay(h, "victory"); AudioManager.I.Sfx("victory"); ShowEnd("Victory", "The Shattered Arches are clear in " + board.round + " rounds."); }
            else { AudioManager.I.Sfx("defeat"); ShowEnd("Defeat", "Every hero has retreated. Try again with better positions."); }
        }

        void ShowEnd(string title, string body)
        {
            mode = Mode.Over;
            var p = UI.Image(hud, new Color32(10, 8, 6, 235), null, "End").rectTransform;
            UI.Place(p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 360));
            var t = UI.Text(p, title.ToUpperInvariant(), 64, UI.Gold, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Place(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -70), new Vector2(0, 90));
            var b = UI.Text(p, body, 26, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Normal);
            UI.Place(b.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 10), new Vector2(-60, 90));
            var again = UI.Button(p, "Play again", () => GameRoot.I.Navigate(ScreenId.Tactics), BtnStyle.Gold, 26);
            UI.Place(again.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(130, 60), new Vector2(230, 70));
            var leave = UI.Button(p, "Story", Leave, BtnStyle.Dark, 26);
            UI.Place(leave.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 60), new Vector2(230, 70));
        }

        // =====================================================================
        // playing out events
        // =====================================================================

        Vector3 MiniPos(TUnit u) { return TileCentre(u.x, u.y) + Vector3.up * TileTop(u.x, u.y); }
        void PlaceMini(TUnit u) { Mini m; if (minis.TryGetValue(u, out m)) m.root.position = MiniPos(u); }

        /// <summary>Plays events on the map. <paramref name="shown"/>: the two units a battle scene already showed fighting;
        /// their exchange is skipped here (falls and anyone else still play).</summary>
        IEnumerator Play(List<TEvent> evs, HashSet<TUnit> shown = null)
        {
            foreach (var e in evs)
            {
                Mini s = e.source != null && minis.ContainsKey(e.source) ? minis[e.source] : null;
                Mini t = e.target != null && minis.ContainsKey(e.target) ? minis[e.target] : null;
                if (shown != null && e.kind != TEvent.Kind.Move && e.kind != TEvent.Kind.Phase)
                {
                    bool seen = (e.target == null || shown.Contains(e.target)) && (e.source == null || shown.Contains(e.source));
                    if (e.kind == TEvent.Kind.Down && t != null && shown.Contains(e.target)) { t.fall = 0f; ChibiPlay(e.target, "downed"); continue; }
                    if (seen) continue;
                }
                switch (e.kind)
                {
                    case TEvent.Kind.Move:
                        if (e.source != null && !e.source.IsHero) { ShowPath(e.fromX, e.fromY, e.path, PathRed); yield return new WaitForSecondsRealtime(0.25f); }
                        yield return Walk(s, e.path, e.fromX, e.fromY);
                        ClearPath();
                        break;
                    case TEvent.Kind.Phase:
                        RefreshHud();
                        break;
                    case TEvent.Kind.Skill:
                    case TEvent.Kind.Ultimate:
                        Toast(e.text, e.kind == TEvent.Kind.Ultimate ? UI.Gold : (Color)new Color32(190, 220, 255, 255));
                        AudioManager.I.Sfx(e.kind == TEvent.Kind.Ultimate ? "ult" : "skill");
                        if (s != null) Flash(s, e.kind == TEvent.Kind.Ultimate ? UI.Gold : ElementInfo.Color(e.source.u.element));
                        ChibiPlay(e.source, e.kind == TEvent.Kind.Ultimate ? "ultimate" : "skill");
                        yield return new WaitForSecondsRealtime(e.kind == TEvent.Kind.Ultimate ? 0.7f : 0.35f);
                        break;
                    case TEvent.Kind.Hit:
                    case TEvent.Kind.Counter:
                        if (s != null && t != null) { s.lunge = 1f; s.lungeTo = t.root.position; Face(e.source, t.root.position - s.root.position); Face(e.target, s.root.position - t.root.position); ChibiPlay(e.source, "attack"); }
                        if (!closeOn && s != null && t != null) { CloseUp(s, t); if (closeOn) yield return new WaitForSecondsRealtime(0.3f); }   // the camera pushes in on the exchange
                        AudioManager.I.Sfx("swing");
                        yield return new WaitForSecondsRealtime(0.16f);
                        HitFlash(e.crit);
                        ChibiPlay(e.target, "hurt");
                        if (t != null) { t.hurt = 1f; Pop(t, (e.kind == TEvent.Kind.Counter ? "Counter " : "") + e.amount + (e.crit ? "!" : ""), e.crit ? UI.Gold : (Color)Color.white, e.crit ? 46 : 38); }
                        if (e.weak && t != null) Pop(t, "WEAK", new Color32(124, 255, 154, 255), 26, 40f);
                        AudioManager.I.Sfx(e.crit ? "crit" : "hit");
                        Haptics.Hit(e.crit);
                        yield return new WaitForSecondsRealtime(0.32f);
                        break;
                    case TEvent.Kind.Heal:
                        if (t != null) Pop(t, "+" + e.amount, UI.Green, 36);
                        AudioManager.I.Sfx("heal");
                        yield return new WaitForSecondsRealtime(0.2f);
                        break;
                    case TEvent.Kind.Shield:
                        if (t != null) Pop(t, "Shield " + e.amount, new Color32(191, 228, 255, 255), 30);
                        AudioManager.I.Sfx("shield");
                        yield return new WaitForSecondsRealtime(0.2f);
                        break;
                    case TEvent.Kind.Buff:
                        if (t != null) Pop(t, (e.amount == 0 ? e.text : e.text + (e.amount > 0 ? " up" : " down")), e.amount == 0 ? (Color)new Color32(255, 214, 120, 255) : e.amount > 0 ? (Color)new Color32(126, 224, 160, 255) : (Color)new Color32(255, 140, 120, 255), 26);
                        yield return new WaitForSecondsRealtime(0.12f);
                        break;
                    case TEvent.Kind.Down:
                        ChibiPlay(e.target, "downed");
                        if (t != null) { t.fall = 0f; Pop(t, e.target.IsHero ? "Retreats" : "Defeated", e.target.IsHero ? (Color)new Color32(255, 170, 120, 255) : (Color)UI.Gold, 30, 50f); }
                        AudioManager.I.Sfx("death");
                        yield return new WaitForSecondsRealtime(0.45f);
                        break;
                }
            }
            if (closeOn) { yield return new WaitForSecondsRealtime(0.25f); closeOn = false; }
            RefreshHud();
        }

        IEnumerator Walk(Mini m, List<Vector2Int> path, int fx, int fy)
        {
            if (m == null) yield break;
            var from = TileCentre(fx, fy) + Vector3.up * TileTop(fx, fy);
            if (path == null || path.Count == 0) { m.root.position = MiniPos(m.t); yield break; }
            foreach (var p in path)
            {
                var to = TileCentre(p.x, p.y) + Vector3.up * TileTop(p.x, p.y);
                Face(m.t, to - from);
                float k = 0f;
                while (k < 1f)
                {
                    k += Time.unscaledDeltaTime / 0.11f;
                    float e = Mathf.Clamp01(k);
                    m.root.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.18f;
                    if (following) lookGoal = m.root.position;
                    yield return null;
                }
                from = to;
                AudioManager.I.Sfx("blip", 0.7f);
            }
            m.root.position = MiniPos(m.t);
        }

        void Flash(Mini m, Color c)
        {
            var lg = new GameObject("Flash"); lg.transform.SetParent(world.transform, false);
            lg.transform.position = m.root.position + Vector3.up * 1.4f;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = 6f; l.intensity = 3f;
            GameRoot.I.StartCoroutine(FadeLight(l, 0.6f));
        }

        IEnumerator FadeLight(Light l, float time)
        {
            float t = 0f; float i0 = l.intensity;
            while (t < 1f && l != null) { t += Time.unscaledDeltaTime / time; l.intensity = i0 * (1f - t); yield return null; }
            if (l != null) Object.Destroy(l.gameObject);
        }

        void Pop(Mini m, string text, Color c, int size, float lift = 0f)
        {
            var sp = cam.WorldToScreenPoint(m.root.position + Vector3.up * 2.2f);
            if (sp.z <= 0) return;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(popLayer, new Vector2(sp.x, sp.y), null, out local);
            var tx = UI.Text(popLayer, text, size, c, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Shadow(tx, 2); tx.raycastTarget = false;
            var rt = tx.rectTransform; rt.sizeDelta = new Vector2(420, 70); rt.anchoredPosition = local + new Vector2(0, lift);
            GameRoot.I.StartCoroutine(Float(tx));
        }

        IEnumerator Float(Text tx)
        {
            float t = 0f; var rt = tx.rectTransform; var p0 = rt.anchoredPosition;
            while (t < 1f && tx != null)
            {
                t += Time.unscaledDeltaTime / 1.1f;
                rt.anchoredPosition = p0 + new Vector2(0, 70f * t);
                var c = tx.color; c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f; tx.color = c;
                yield return null;
            }
            if (tx != null) Object.Destroy(tx.gameObject);
        }

        void Toast(string text) { Toast(text, Color.white); }
        void Toast(string text, Color c)
        {
            var tx = UI.Text(popLayer, text, 34, c, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Shadow(tx, 2); tx.raycastTarget = false;
            UI.Place(tx.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(900, 60));
            GameRoot.I.StartCoroutine(Float(tx));
        }

        IEnumerator Banner(string text, Color c)
        {
            bannerText.text = text.ToUpperInvariant(); bannerText.color = c;
            AudioManager.I.Sfx("open");
            float t = 0f;
            while (t < 1f) { t += Time.unscaledDeltaTime / 1.1f; bannerGroup.alpha = t < 0.2f ? t / 0.2f : t > 0.75f ? (1f - t) / 0.25f : 1f; yield return null; }
            bannerGroup.alpha = 0f;
        }

        // =====================================================================
        // every frame
        // =====================================================================

        public override void Update()
        {
            if (world == null || LoadingScreen.Covering) return;
            float dt = Time.unscaledDeltaTime, time = Time.unscaledTime;
            ReadInput();
            HoverPath();
            if (following) { look = Vector3.Lerp(look, lookGoal, Mathf.Clamp01(dt * 4f)); if ((look - lookGoal).sqrMagnitude < 0.01f) following = false; }
            UpdateCamera(dt);
            foreach (var f in flames) { var to = f.position - cam.transform.position; to.y = 0; if (to.sqrMagnitude > 0.01f) f.rotation = Quaternion.LookRotation(to); f.localScale = new Vector3(1f, 1f + Mathf.Sin(time * 13f + f.position.x) * 0.08f, 1f); }
            foreach (var l in torches) if (l != null) l.intensity = 1.6f * (0.82f + Mathf.PerlinNoise(time * 3f + l.transform.position.x, 0f) * 0.3f);
            var camFlat = cam.transform.forward; camFlat.y = 0;
            var face = camFlat.sqrMagnitude > 0.001f ? Quaternion.LookRotation(camFlat) : Quaternion.identity;
            foreach (var kv in minis)
            {
                var m = kv.Value; var u = m.t;
                if (m.fall >= 0f && m.chibi != null)
                {
                    // a chibi lies down (his downed pose), then fades away
                    m.fall = Mathf.Min(1.6f, m.fall + dt);
                    m.card.rotation = face;
                    UpdateMapChibi(m, dt, 1f, 0f);
                    if (m.fall > 1.1f) m.cMat.color = new Color(m.cMat.color.r, m.cMat.color.g, m.cMat.color.b, Mathf.Clamp01((1.6f - m.fall) * 2f));
                    if (m.fall >= 1.6f && m.root.gameObject.activeSelf) m.root.gameObject.SetActive(false);
                    continue;
                }
                if (m.fall >= 0f)
                {
                    m.fall = Mathf.Min(1f, m.fall + dt * 1.6f);
                    m.card.rotation = face * Quaternion.Euler(-85f * m.fall, 0, 0);
                    if (m.fall >= 1f && m.root.gameObject.activeSelf) m.root.gameObject.SetActive(false);
                    continue;
                }
                var off = Vector3.zero;
                if (m.lunge > 0f) { m.lunge = Mathf.Max(0f, m.lunge - dt * 4f); off = (m.lungeTo - m.root.position) * 0.35f * Mathf.Sin((1f - m.lunge) * Mathf.PI); off.y = 0; }
                if (m.hurt > 0f) { m.hurt = Mathf.Max(0f, m.hurt - dt * 3f); off += cam.transform.right * Mathf.Sin(time * 60f) * 0.1f * m.hurt; }
                m.card.localPosition = new Vector3(0, 0.1f, 0) + m.root.InverseTransformVector(off);
                m.card.rotation = face * Quaternion.Euler(0, Mathf.Sin(time * 0.9f + u.x) * 3f, 0);
                // spent units grey out; hurt flashes red
                float g = u.acted && (u.IsHero == board.playerPhase) ? 0.55f : 1f;
                var tint = u.u.Tint * g; tint.a = 1f;
                if (m.hurt > 0f) tint = Color.Lerp(tint, new Color(1f, 0.35f, 0.3f, 1f), m.hurt);
                if (m.art != null) m.art.material.color = tint;
                if (m.frame != null) m.frame.material.color = new Color(g, g, g, 1f);
                float hp = Mathf.Clamp01(u.u.HpRatio);
                m.hpFill.transform.localScale = new Vector3(Mathf.Max(0.001f, hp), 1, 1);
                m.hpFill.transform.localPosition = new Vector3(-0.48f * (1f - hp), m.hpFill.transform.localPosition.y, -0.05f);
                if (m.ring != null) m.ring.localRotation = Quaternion.Euler(0, time * 20f, 0);
                if (m.chibi != null) UpdateMapChibi(m, dt, g, m.hurt);
            }
        }

        void UpdateCamera(float dt)
        {
            pitch = Mathf.Clamp(pitch, 30f, 75f);
            dist = Mathf.Clamp(dist, 7f, 26f);
            look.x = Mathf.Clamp(look.x, -TacticsBoard.W * S * 0.5f, TacticsBoard.W * S * 0.5f);
            look.z = Mathf.Clamp(look.z, -TacticsBoard.H * S * 0.5f, TacticsBoard.H * S * 0.5f);
            // the attack close-up: nearer, lower, on the two fighters (TacticsExtras)
            var rot = Quaternion.Euler(closeOn ? Mathf.Min(pitch, 38f) : pitch, yaw, 0f);
            var want = (closeOn ? closeLook : look) - rot * Vector3.forward * (closeOn ? Mathf.Min(dist, 8.5f) : dist);
            float k = dt >= 1f ? 1f : Mathf.Clamp01(dt * (closeOn ? 6f : 10f));
            cam.transform.position = Vector3.Lerp(cam.transform.position, want, k);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, rot, k);
        }

        /// <summary>One finger drags the view; two fingers pinch to zoom and twist to turn; a short tap picks a tile.
        /// Mouse: drag, wheel to zoom, right-drag to turn.</summary>
        void ReadInput()
        {
            var es = EventSystem.current;
            if (GameRoot.I.ModalOpen) { dragging = false; return; }
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                var v = b.position - a.position;
                float d = v.magnitude, ang = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
                if (pinchLast > 0f) { dist = dist * pinchLast / Mathf.Max(1f, d); yaw -= Mathf.DeltaAngle(twistLast, ang); }
                pinchLast = d; twistLast = ang; dragging = false; following = false;
                return;
            }
            pinchLast = 0f;
            Vector2 p = Input.mousePosition;
            if (Input.GetMouseButtonDown(1)) { twisting = true; dragLast = p; }
            if (twisting) { if (Input.GetMouseButton(1)) { yaw += (p.x - dragLast.x) * 0.3f; pitch -= (p.y - dragLast.y) * 0.2f; dragLast = p; } else twisting = false; }
            bool down = Input.GetMouseButton(0);
            if (Input.GetMouseButtonDown(0))
            {
                bool overUi = es != null && (Input.touchCount > 0 ? es.IsPointerOverGameObject(Input.GetTouch(0).fingerId) : es.IsPointerOverGameObject());
                dragging = !overUi; dragLast = p; dragStart = p; dragStartTime = Time.unscaledTime; held = false;
                if (!overUi) HideHold();
            }
            // press and hold (still) for the full details of a unit or tile
            if (dragging && down && !held && (p - dragStart).magnitude < Screen.height * 0.02f && Time.unscaledTime - dragStartTime > 0.45f && mode != Mode.Busy)
            { held = true; HoldAt(p); }
            if (dragging && down && (p - dragStart).magnitude > Screen.height * 0.02f)
            {
                following = false;
                float wpp = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);
                var dl = (p - dragLast) * wpp;
                var right = Quaternion.Euler(0, yaw, 0) * Vector3.right; var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                look -= right * dl.x + fwd * dl.y * 1.3f;
            }
            if (dragging && down) dragLast = p;
            if (Input.GetMouseButtonUp(0) && dragging && !held && (p - dragStart).magnitude < Screen.height * 0.02f && Time.unscaledTime - dragStartTime < 0.5f) TapAt(p);
            if (!down) dragging = false;
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) dist *= 1f - wheel * 0.1f;
        }

        void TapAt(Vector2 screen)
        {
            TUnit u; int x, y;
            if (PickAt(screen, out u, out x, out y)) Tap(u, x, y);
        }

        /// <summary>What's under a screen point: the nearest standing card, else the unit on the tile; x is -1 off the board.</summary>
        bool PickAt(Vector2 screen, out TUnit unit, out int x, out int y)
        {
            unit = null; x = -1; y = -1;
            var ray = cam.ScreenPointToRay(screen);
            if (Mathf.Abs(ray.direction.y) < 0.001f) return false;
            // try the cards first (they stand up), then the ground
            TUnit hitUnit = null; float best = 0.9f;
            foreach (var kv in minis)
            {
                if (kv.Key.Down) continue;
                var c = kv.Value.root.position + Vector3.up * 0.8f;
                var sp = cam.WorldToScreenPoint(c);
                if (sp.z <= 0) continue;
                float dd = (new Vector2(sp.x, sp.y) - screen).magnitude / (Screen.height * 0.06f);
                if (dd < best) { best = dd; hitUnit = kv.Key; }
            }
            float tt = -ray.origin.y / ray.direction.y;
            var g = ray.origin + ray.direction * tt;
            x = Mathf.RoundToInt(g.x / S + (TacticsBoard.W - 1) * 0.5f); y = Mathf.RoundToInt(g.z / S + (TacticsBoard.H - 1) * 0.5f);
            bool onBoard = board.In(x, y);
            if (hitUnit == null && onBoard) hitUnit = board.At(x, y);
            unit = hitUnit;
            if (!onBoard) x = -1;
            return true;
        }

        void Tap(TUnit u, int x, int y)
        {
            if (deploying) { DeployTap(u, x, y); return; }
            switch (mode)
            {
                case Mode.Busy: case Mode.Over: return;
                case Mode.Idle:
                    if (u == null) return;
                    if (u.IsHero && !u.acted && board.playerPhase) { AudioManager.I.Sfx("blip"); Select(u); }
                    else if (!u.IsHero) ShowThreat(u);
                    else ShowInfo(u);
                    return;
                case Mode.Selected:
                {
                    if (u == sel) { mode = Mode.Menu; ShowMenu(); return; }   // act where it stands
                    if (x >= 0 && reach != null && reach.ContainsKey(new Vector2Int(x, y)) && (u == null || u == sel))
                    {
                        GameRoot.I.StartCoroutine(MoveThenMenu(x, y));
                        return;
                    }
                    if (u != null && u.IsHero && !u.acted) { Select(u); return; }
                    if (u != null && !u.IsHero) { ShowThreat(u); mode = Mode.Idle; sel = null; return; }
                    Deselect();
                    return;
                }
                case Mode.Menu:
                    if (u == null || u != sel) UndoMove();   // tapped away: take the move back
                    return;
                case Mode.Canto:
                    if (x >= 0 && reach != null && reach.ContainsKey(new Vector2Int(x, y)) && (u == null || u == sel) && !(x == sel.x && y == sel.y))
                        GameRoot.I.StartCoroutine(CantoMove(x, y));
                    else { sel.canto = 0; AfterAction(); }   // stay where he is
                    return;
                case Mode.Target:
                case Mode.Forecast:
                    if (u != null && board.Targets(sel, act, sel.x, sel.y).Contains(u)) { aim = u; ShowForecast(); AudioManager.I.Sfx("blip"); }
                    else if (mode == Mode.Target) { ClearMarks(); Mark(sel.x, sel.y, Gold); mode = Mode.Menu; ShowMenu(); }   // tapped away: back to the menu
                    return;
            }
        }

        /// <summary>Hit and run: show where the Vanguard can still go with his leftover move.</summary>
        void BeginCanto(TUnit a)
        {
            sel = a; mode = Mode.Canto; ClearMarks(); HideMenus(); ShowInfo(a);
            reach = board.Reach(a, a.canto);
            foreach (var kv in reach) Mark(kv.Key.x, kv.Key.y, Blue);
            Mark(a.x, a.y, Gold);
            Toast("Hit and run: tap a blue tile, or tap him to stay");
            RefreshHud();
        }

        IEnumerator CantoMove(int x, int y)
        {
            mode = Mode.Busy; ClearMarks();
            var path = board.PathTo(sel, x, y);
            int fx = sel.x, fy = sel.y;
            ShowPath(fx, fy, path, PathGold);
            board.MoveTo(sel, x, y);   // uses up the leftover move
            yield return Walk(minis[sel], path, fx, fy);
            ClearPath();
            AfterAction();
        }

        IEnumerator MoveThenMenu(int x, int y)
        {
            mode = Mode.Busy; ClearMarks();
            var path = board.PathTo(sel, x, y);
            int fx = sel.x, fy = sel.y;
            ShowPath(fx, fy, path, PathGold);
            board.MoveTo(sel, x, y);
            yield return Walk(minis[sel], path, fx, fy);
            ClearPath();
            ShowInfo(sel);
            Mark(sel.x, sel.y, Gold);
            mode = Mode.Menu; ShowMenu();
        }
    }
}
