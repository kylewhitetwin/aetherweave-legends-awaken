using Unity.Scripting.LifecycleManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The new battle stage (owner, 22 Dec 2026: "Battle look: HD-2D chibi battles", built from scratch; step 1 of 7).
    /// An HD-2D diorama made for one fixed camera: blurred props in front, the stone battle floor, the temple and the
    /// city behind, the mountains far away (CourtyardStage builds it). Heroes stand on the left facing right as their
    /// chibis, front row nearer the middle; enemies stand on the right as their chibis facing left (ChibiSet.ForEnemy: own set, or a borrowed one mirrored and tinted). Test mode only, from Home's "Battle Stage (Beta)"
    /// button. Step 1: the stage, its light and the resting camera. Step 2 (owner, 22 Dec): a real fight runs here on auto
    /// with the game's own BattleEngine, and everyone moves the HD-2D way (doc, "Movement"): melee leaps to the target and
    /// back, ranged half-leaps to mid-field and shoots, ally skills are a step, multi-hits hop between targets, counters
    /// dash, the back row arcs over the front, each hero by his class's move style (StageMoves). Camera moves, the
    /// Ultimate sequence and the new UI are steps 3 and 4. The camera panel lets the owner tune the resting view; his
    /// values are kept on this device.
    /// </summary>
    public partial class BattleStageScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        /// <summary>The world keeps itself up to date: a redraw (RefreshScreen) would build a second one over the first.</summary>
        public override void Rebuild() { }
        public override MusicTrack Music { get { return MusicTrack.Battle; } }
        public override AudioClip MusicClip { get { return Real ? outcome.MusicClip : null; } }
        public override bool LockModals { get { return Real && finished; } }

        // Every fight in the game takes place here (owner, 27 Dec 2026: "use the HD 2D battle system for battles"). A real
        // fight has an outcome: its team, rewards, results, Leave and Retry (BattleOutcome, shared with the 2D battle).
        // Without one it's the free test fight from the Beta menu, with the camera tools.
        readonly BattleOutcome outcome;
        bool Real { get { return outcome != null; } }
        bool finished;   // the fight is over and the results are on their way
        public BattleStageScreen() { practice = PracticeNext; PracticeNext = false; }
        public BattleStageScreen(BattleRequest r) { outcome = new BattleOutcome(r); }

        /// <summary>The build step shown in the title (doc, "Build order").</summary>
        const string Step = "5: enemies";

        // ---------- the resting camera (tunable; kept in PlayerPrefs) ----------
        const float DefPitch = 19f, DefYaw = 30f, DefFov = 30f, DefDist = 19.5f;   // the owner's view (22 Dec: "yes for now"; 23 Dec: "zoom out the camera a little", distance 17 -> 19.5)
        static float Pref(string k, float d) { return PlayerPrefs.GetFloat("aw.stage." + k, d); }
        static void SetPref(string k, float v) { PlayerPrefs.SetFloat("aw.stage." + k, v); }
        float pitch, yaw, fov, dist;
        bool drift = true;
        static readonly Vector3 Target = new Vector3(0f, 1.4f, 0.8f);

        // ---------- fighters ----------
        const float ChibiH = 2.5f, EnemyH = 2.4f, BossScale = 1.45f, LeaderScale = 1.22f;

        class Fig
        {
            public BattleUnit u;
            public Transform t;
            public Vector3 home;
            public readonly StageFx.Rider ride = new StageFx.Rider();
            public float scale;
            // a chibi
            public ChibiActor actor;
            public Mesh mesh;
            public Material mat;
            public bool shader;
            public Vector2[] px, uv;
            public Vector3[] verts;
            public int[] tris;
            public EnemyPuppet puppet;   // one picture with joints (an enemy with no set)
            // a flat sprite (enemies, and heroes without a chibi set)
            public bool flat;
            public bool mirror;   // a borrowed set drawn facing right, flipped to face the heroes
            public Color tint = Color.white;
            public Strings strings;   // the threads that hold a Threadbound (BattleStageThreads.cs)
            public Transform shadow;
            // the shadow the sun casts of him on the floor (places with LightsFighters)
            public Mesh castMesh; public Material castMat; public Vector3[] castVerts; public GameObject cast;
            public MeshRenderer renderer;
            // movement (step 2)
            public Vector3 pos;          // where his feet are now
            public StageMove move;       // the leap in progress, or null
            public float moveT;
            public MovePose pose;
            public bool away;            // off his home spot (returns after the action)
            public bool dashed;          // got there by a counter's dash (returns by dashing)
            public MoveStyle style;
            public float fade = 1f;      // a defeated enemy fades out
            public Transform ring;       // the target ring under an enemy (step 4)
            public EnemyKind kind;       // how an enemy moves (step 5)
            public float hover;          // a flyer floats this high over his shadow
            public bool full, fullSeen;  // his Ultimate is ready, and the player has been told
            public Signs signs; public readonly Aura aura = new Aura();   // the statuses the player has seen land, and how they look
        }

        readonly List<Fig> figs = new List<Fig>();
        [AutoStaticsCleanup] static int[] chibiTris, puppetTris;

        GameObject world, stageRoot;   // stageRoot: the place's own scenery, under world
        Camera cam;
        StagePlace stage;
        BattleEngine eng;
        StageData stageData;
        RenderKit.SceneState renderState;
        ScriptableObject post;
        Light sceneLight; float sceneLightIntensity;
        Vector3 camPos; Quaternion camRot; float camFov, camNear, camFar; CameraClearFlags camClear; Color camBg; bool camOrtho;
        Text camText, waveText, turnText, bannerText; Image bannerPlate; CanvasGroup bannerGroup;
        float time;
        // the fight (step 2)
        StageFx fx;
        Coroutine loop;
        bool ended;
        [AutoStaticsCleanup] static int speedKept;   // 0: not read yet, else the index + 1
        static int speedIdx { get { if (speedKept == 0) speedKept = Mathf.Clamp(PlayerPrefs.GetInt("aw.stage.speed", 0), 0, Speeds.Length - 1) + 1; return speedKept - 1; } set { speedKept = value + 1; PlayerPrefs.SetInt("aw.stage.speed", value); } }   // 1x, 2x, 3x (kept, also after the game closes)
        static readonly float[] Speeds = { 1f, 2f, 3f };
        float hitStop;                      // a short freeze on impact
        // step 3: the cinematic camera, the Ultimate sequence
        StageCam scam;
        StageCutIn cutIn;
        UltimateShow ults;
        readonly HashSet<BattleUnit> ultUsed = new HashSet<BattleUnit>();   // first Ultimate per hero per battle plays in full
        float slowMo;                       // real seconds of slow motion left (a hero falls)
        float dim, dimTo;                   // 0 = the stage lit, 1 = darkened for an Ultimate
        Fig dimFocus;                       // the one who stays lit while the stage darkens
        float sunBase = -1f;
        Color ambBase;
        bool ultLanding;                    // the next hit is the Ultimate's landing (a bigger shake and flash)
        BattleUnit ultBy;                   // whose finisher is on the stage: its hits land together, nobody hops from foe to foe
        readonly HashSet<Fig> ultHit = new HashSet<Fig>();
        ActionKind peek;                    // the move whose effect the aim shows (a command held down)
        BattleUnit ultLunge;                // his finisher is his first strike, so the leap the engine sends for it is skipped
        BattleUnit skillBy, specialBy;      // whose Skill is landing; which boss has warned and not struck yet
        readonly HashSet<Fig> skillHit = new HashSet<Fig>();
        static int Motion { get { return PlayerPrefs.GetInt("aw.stage.motion", 0); } set { PlayerPrefs.SetInt("aw.stage.motion", value); } }   // 0 Full, 1 Light, 2 Off
        static readonly string[] MotionNames = { "Full", "Light", "Off" };
        Text motionText;
        // step 4: the battle screen (StageHud) and your own turns
        StageHud hud;
        /// <summary>0: you play, 1: Auto, 2: Auto that saves Ultimates.</summary>
        static int AutoMode { get { return PlayerPrefs.GetInt("aw.stage.auto", 0); } set { PlayerPrefs.SetInt("aw.stage.auto", value); } }
        static bool Auto { get { return AutoMode > 0; } }
        bool paused;
        BattleUnit acting;                  // the hero whose command we're waiting for (null otherwise)
        bool targeting, committed;
        ActionKind pickedKind;
        BattleUnit selected, pickedTarget;  // selected: the last enemy you aimed at (kept between turns)
        readonly List<BattleUnit> legal = new List<BattleUnit>();
#if AW_URP
        UnityEngine.Rendering.Universal.DepthOfField dof;
#endif
        float bannerT;
        float sdt;                          // this frame's battle time step (speed and hit-stop applied)
        Text speedText;

        public override void Build()
        {
            pitch = Pref("pitch", DefPitch); yaw = Pref("yaw", DefYaw); fov = Pref("fov", DefFov); dist = Pref("dist", DefDist); if (Mathf.Approximately(dist, 17f)) dist = DefDist;   // a saved old default follows the new one
            if (practice) stageData = Game.DB.stages.Find(s => s != null && s.id == "1-1");   // the battle lesson from the Codex
            var team = Real ? outcome.Team() : practice && stageData != null ? Game.StageEntries(stageData) : Game.TeamEntries();
            if (!practice || stageData == null) stageData = Real ? outcome.Stage : Game.DB.stages.Find(s => s != null && s.id == "1-4" && s.waves.Count > 0);   // the new campaign: 1-3 is a story stage (25 Dec)
            if (stageData == null && !Real) stageData = Game.DB.stages.Find(s => s != null && s.waves.Count > 0);
            if (stageData == null || team.Count == 0)
            {
                var t = UI.Text(root, stageData == null ? "No stages found." : "Put at least one hero in your team first (Heroes > Build Team).", 32, UI.Ink, TextAnchor.MiddleCenter);
                UI.Fill(t.rectTransform);
                BackButton(root);
                return;
            }
            eng = new BattleEngine(stageData, team, Game.DB.battle, Real ? System.Environment.TickCount : 7, Real ? outcome.Formation : Game.Formation);
            if (Real) { outcome.eng = eng; outcome.root = root; outcome.clearStage = ClearForResults; eng.heroesHold = outcome.StoryOpeningBattle; if (outcome.NeedsCoach) StartLesson(false); }   // Tezca's lesson in the first fight
            else if (practice) { eng.heroesHold = true; StartLesson(false); }
            eng.NextWave();   // the first wave's enemies
            GameRoot.I.SetBackdrop(false);   // the 3D world shows through
            BuildWorld();
            fx = new StageFx(world.transform, root);
            PlaceAll();
            BuildHud();
            StartFight(false);
        }

        public override void OnClose()
        {
            ended = true;
            if (TutorialCoach.I != null) TutorialCoach.I.ClearHint();
            if (loop != null && GameRoot.I != null) GameRoot.I.StopCoroutine(loop);
            loop = null;
            if (fx != null) { fx.Clear(); fx = null; }
            if (cutIn != null) { cutIn.Clear(); cutIn = null; }
            if (hud != null) { hud.Clear(); hud = null; }
            if (ults != null) { ults.Dispose(); ults = null; }
            if (stage != null && stage.Sun != null && sunBase >= 0f) stage.Sun.intensity = sunBase;
            if (post != null) Object.Destroy(post);
            if (world != null) { world.SetActive(false); Object.Destroy(world); }
            world = null;
            if (stage != null) { stage.Dispose(); stage = null; }
            foreach (var f in figs) Drop(f);
            figs.Clear();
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

        public override void OnKey(KeyCode k)
        {
            if (k == KeyCode.Escape) { Leave(); return; }
            if (k == KeyCode.Alpha1) OnCommand(ActionKind.Attack);
            if (k == KeyCode.Alpha2) OnCommand(ActionKind.Skill);
            if (k == KeyCode.Alpha3) OnCommand(ActionKind.Ultimate);
            if (k == KeyCode.Alpha4) OnCommand(ActionKind.Defend);
        }

        /// <summary>Retreat (Escape, Android's Back): a real fight asks first; there is none in the story's opening battle.</summary>
        void Leave()
        {
            if (!Real) { GameRoot.I.Navigate(practice ? ScreenId.Account : ScreenId.Home); return; }
            if (!finished && !outcome.StoryOpeningBattle) { paused = true; outcome.AskRetreat(); }
        }

        /// <summary>Pause: the fight waits behind a card with Continue and Retreat (Kyle, 27 Dec: fewer, bigger buttons in the
        /// fight itself). It goes on when the card closes, however it closes (see Update).</summary>
        void PauseMenu()
        {
            if (paused || finished || GameRoot.I.ModalOpen || Time.unscaledTime - UltimateShow.ClosedAt < 0.6f) return;   // a second tap on a video's Skip lands on this button
            paused = true;
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, "Paused");
            UI.Size(UI.Button(m, "Continue", GameRoot.I.CloseModal, BtnStyle.Gold, 34), 520, 112);
            if (Real && !teaching) UI.Size(UI.Button(m, "Battle lesson", () => { GameRoot.I.CloseModal(); ReplayLesson(); }, BtnStyle.Dark, 34), 520, 112);
            if (practice || (Real && !outcome.StoryOpeningBattle)) UI.Size(UI.Button(m, "Retreat", () => { GameRoot.I.CloseModal(); Leave(); }, BtnStyle.Dark, 34), 520, 112);
        }

        // =====================================================================
        // the world: camera, light, the stage
        // =====================================================================

        void BuildWorld()
        {
            world = new GameObject("BattleStage");
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Stage Camera"); cg.transform.SetParent(world.transform, false); cam = cg.AddComponent<Camera>(); }
            camPos = cam.transform.position; camRot = cam.transform.rotation; camFov = cam.fieldOfView; camNear = cam.nearClipPlane; camFar = cam.farClipPlane;
            camClear = cam.clearFlags; camBg = cam.backgroundColor; camOrtho = cam.orthographic;
            renderState = RenderKit.SceneState.Capture(cam);
            cam.orthographic = false;   // the game's camera is orthographic for the 2D screens
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 2500f;

            // the scene's own light is dimmed; the stage brings its own sun
            sceneLight = Object.FindAnyObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }

            int q = ProtoSettings.Quality;
            stageRoot = new GameObject("Place"); stageRoot.transform.SetParent(world.transform, false);
            stage = BattleStagePlaces.Build(outcome, stageData, stageRoot.transform, q);   // the fight's own place and light
            ReadStage(q);
            scam = new StageCam(cam);
            ApplyMotion();
            PlaceCamera(0f);
            scam.Tick(0f, 0f, 0f);
        }

        /// <summary>Takes the background, ambient, fog and colour grade from the stage.</summary>
        void ReadStage(int q)
        {
            cam.backgroundColor = stage.ClearColor;
            RenderKit.CameraFX(cam, Settings.BatterySaver ? 0 : q, false);
            if (RenderKit.Urp) RenderKit.SetAmbient(stage.AmbientSky, stage.AmbientEquator, stage.AmbientGround);
            else RenderSettings.ambientLight = stage.AmbientEquator;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = stage.FogColor; RenderSettings.fogStartDistance = stage.FogStart; RenderSettings.fogEndDistance = stage.FogEnd;
            post = RenderKit.PostFX(world.transform, stage.Grade, Settings.BatterySaver ? 0 : q);
            AddDepthBlur(post, q);
            if (stage.Sun != null) sunBase = stage.Sun.intensity;
            ambBase = RenderSettings.ambientLight;
        }

        void ApplyMotion()
        {
            if (scam == null) return;
            scam.Motion = Motion == 0 ? 1f : Motion == 1 ? 0.5f : 0f;
        }

        /// <summary>
        /// The HD-2D blur. High: a true tilt-shift (owner, 22 Dec: "Foreground blur") — a Bokeh depth of field focused on
        /// the fighters, so the near fronds and the far city both go soft; its focus follows the camera's shots.
        /// Medium: a soft Gaussian blur on the far city and mountains only (lighter on phones). Low: none.
        /// </summary>
        void AddDepthBlur(ScriptableObject profile, int quality)
        {
#if AW_URP
            var p = profile as UnityEngine.Rendering.VolumeProfile;
            if (p == null || quality < 1 || Settings.BatterySaver) return;
            var d = p.Add<UnityEngine.Rendering.Universal.DepthOfField>(false);
            if (d == null) return;
            if (quality >= 2)
            {
                d.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Bokeh);
                d.focusDistance.Override(dist);
                d.aperture.Override(4f);
                d.focalLength.Override(70f);
                dof = d;
            }
            else
            {
                d.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Gaussian);
                d.gaussianStart.Override(stage != null ? stage.BlurFrom : 55f);
                d.gaussianEnd.Override(stage != null ? stage.BlurTo : 180f);
                d.gaussianMaxRadius.Override(0.8f);
            }
#endif
        }

        /// <summary>The resting view (side-on, turned toward the heroes, a long lens, a slow drift); StageCam blends the
        /// cinematic shots over it.</summary>
        void PlaceCamera(float t)
        {
            if (cam == null || scam == null) return;
            scam.SetRest(Target, pitch, yaw, fov, dist, drift);
            scam.Speed = Speeds[speedIdx];
        }

        // =====================================================================
        // fighters
        // =====================================================================

        void PlaceAll()
        {
            foreach (var f in figs) Drop(f);
            figs.Clear();
            Lay(eng.heroes, true);
            Lay(eng.enemies, false);
        }

        static void Drop(Fig f)
        {
            if (f.t != null) Object.Destroy(f.t.gameObject);
            Free(f.shadow); Free(f.ring); if (f.strings != null) { f.strings.Free(); f.strings = null; }
            DropCast(f);
            if (f.mesh != null) Object.Destroy(f.mesh);
            if (f.mat != null) Object.Destroy(f.mat);
        }

        /// <summary>A floor shadow or target ring goes with the mesh and material made for it (Unity doesn't free those itself).</summary>
        static void Free(Transform t)
        {
            if (t == null) return;
            var mf = t.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) Object.Destroy(mf.sharedMesh);
            var mr = t.GetComponent<MeshRenderer>(); if (mr != null && mr.sharedMaterial != null) Object.Destroy(mr.sharedMaterial);
            Object.Destroy(t.gameObject);
        }

        /// <summary>A new wave: the old enemies go, the new ones stand in their rows and make their entrance.</summary>
        void ReplaceEnemies()
        {
            for (int i = figs.Count - 1; i >= 0; i--) if (!figs[i].u.isHero) { Drop(figs[i]); figs.RemoveAt(i); }
            Lay(eng.enemies, false);
            foreach (var f in figs) if (!f.u.isHero) { if (f.u.isBoss) { GameRoot.I.StartCoroutine(BossArrives(f)); continue; } if (f.actor != null) f.actor.Play("entrance"); fx.Dust(f.home, 1.1f, false); }
        }

        /// <summary>A boss's entrance: dark fire, and he is there when it parts.</summary>
        IEnumerator BossArrives(Fig f)
        {
            f.fade = 0f; if (f.shadow != null) f.shadow.gameObject.SetActive(false);
            fx.Arrive(f.home, Tall(f), f.u.element); fx.Hear("boss_arrive", 0.95f);
            yield return Wait(StageFx.ArriveAt);
            if (f.t == null || f.u.dead) yield break;
            if (f.shadow != null) f.shadow.gameObject.SetActive(true);
            scam.Shake(0.45f);
            while (f.fade < 1f && !ended && f.t != null) { f.fade = Mathf.Min(1f, f.fade + sdt * 4f); yield return null; }
            f.fade = 1f;
        }

        /// <summary>
        /// Rows (doc, "Layout"): heroes on the left, the front row nearer the middle and the back row behind it, between
        /// the front row's gaps; each row runs from the far side (higher on screen, a little further out) to the near
        /// side. Enemies mirror them; a boss stands alone in the middle of his side. Laid out on the stage itself, not
        /// along the camera (owner, 22 Dec: "put the heroes back to where they were").
        /// </summary>
        void Lay(List<BattleUnit> side, bool heroes)
        {
            float sign = heroes ? -1f : 1f;
            bool rows = side.Exists(o => o.backRow) && side.Exists(o => !o.backRow);
            var front = rows ? side.FindAll(o => !o.backRow) : side;
            var back = rows ? side.FindAll(o => o.backRow) : new List<BattleUnit>();
            var lay = BattleStageLayout.Current;   // Aetherweave > Labs > Battle Stage Layout (23 Dec)
            LayRow(front, sign, lay.frontRow, 0f, side);
            LayRow(back, sign, lay.backRow, lay.backRowDepth, side);
            if (!heroes && lay.spreadEnemies) SpreadEnemies(lay.enemyOverlap);
        }

        /// <summary>Slides enemies whose figures or bars would cover each other apart (27 Dec; see StageSpacing). The layout's
        /// own spots are the starting point, so moving a slider still moves them.</summary>
        void SpreadEnemies(float overlap)
        {
            var foes = figs.FindAll(f => !f.u.isHero);
            if (foes.Count < 2) return;
            var rect = root != null ? root.rect : new Rect(0f, 0f, 1920f, 1080f);
            bool sized = rect.width > 100f && rect.height > 100f;
            var v = new StageSpacing.View
            {
                target = Target, pitch = pitch, yaw = yaw, fov = fov, dist = dist,
                width = sized ? rect.width : 1920f, height = sized ? rect.height : 1080f,
                hudScale = hud != null && hud.BottomScale > 0.1f ? hud.BottomScale : BattleStageLayout.Current.hudScale,
            };
            // room for a leap between the sides: no nearer than 4 units to the closest hero
            float leftmost = -1f;
            bool any = false;
            foreach (var f in figs) if (f.u.isHero) { float l = StageSpacing.Lateral(v, f.home) + 4f; if (!any || l > leftmost) leftmost = l; any = true; }
            var bodies = new List<StageSpacing.Body>();
            foreach (var f in foes) bodies.Add(BodyOf(f));
            StageSpacing.Spread(v, bodies, overlap, leftmost);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                f.home = f.pos = bodies[i].pos;
                f.t.position = f.home;
                if (f.shadow != null) f.shadow.position = f.home + new Vector3(0f, 0.03f, 0f);
                if (f.ring != null) f.ring.position = f.home + new Vector3(0f, 0.04f, 0f);
            }
        }

        /// <summary>How far his drawn figure reaches round his feet, from the idle picture's own measurements.</summary>
        static StageSpacing.Body BodyOf(Fig f)
        {
            float h = (f.flat && !f.u.isHero ? EnemyH : ChibiH) * f.scale;
            var b = new StageSpacing.Body { pos = f.home, left = -h * 0.48f, right = h * 0.48f, bottom = 0f, top = h, bar = !f.u.isBoss };
            SpritePoseJson p;
            if (f.actor != null && f.actor.set.poses.TryGetValue("idle", out p) && p.bbox != null && p.bbox.Length >= 4 && p.anchor != null && p.anchor.Length >= 2)
            {
                float k = ChibiH * f.scale / f.actor.set.HeightPx;
                float l = (p.bbox[0] - p.anchor[0]) * k, r = (p.bbox[2] - p.anchor[0]) * k;
                b.left = f.mirror ? -r : l; b.right = f.mirror ? -l : r;
                b.bottom = (p.anchor[1] - p.bbox[3]) * k; b.top = (p.anchor[1] - p.bbox[1]) * k;
            }
            b.bottom += f.hover; b.top += f.hover;
            return b;
        }

        static Vector3 Centre { get { return BattleStageLayout.Current.centre; } }
        /// <summary>The camera's left-right and depth, flat on the floor.</summary>
        Vector3 Right { get { float r = yaw * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(r), 0f, -Mathf.Sin(r)); } }
        Vector3 Depth { get { float r = yaw * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r)); } }
        Vector3 Spot(float lateral, float depth) { return Centre + Right * lateral + Depth * depth; }

        // HeroShift 1.2 (22 Dec: the far back-row hero was cut off at the left edge) and Gap 1.5 (23 Dec: "Wider gaps") are
        // on the layout asset now (BattleStageLayout), with the rest of the positions.

        void LayRow(List<BattleUnit> row, float sign, float baseX, float zShift, List<BattleUnit> side)
        {
            int n = row.Count;
            var lay = BattleStageLayout.Current;   // the numbers are on the layout asset now (were Gap 1.5, HeroShift 1.2, 0.45, boss 4.9 / 0.8)
            for (int i = 0; i < n; i++)
            {
                var u = row[i];
                float z = n == 1 ? lay.alone : Mathf.Lerp(lay.rowFar, lay.rowNear, i / (float)(n - 1)) * lay.gap;
                float x = sign * (baseX + z * lay.rowAngle);   // the far end of a row sits a little further out
                if (u.isBoss) { x = sign * lay.bossX; z = lay.bossDepth; }
                if (sign < 0f) { x += lay.heroShift; z += lay.heroDepth; }
                else { x += lay.enemyShift; z += lay.enemyDepth; }
                var nudge = lay.Nudge(sign < 0f, side.IndexOf(u), eng.formation);   // one fighter at a time, by his place in the team / wave (heroes: per formation)
                Add(u, new Vector3(x + nudge.x, 0f, z + zShift + nudge.y));
            }
        }

        /// <summary>The camera turned: everyone standing at home moves to the new rows.</summary>
        void Relayout()
        {
            if (eng == null || world == null) return;
            var keep = new List<Fig>(figs);
            figs.Clear();
            Lay(eng.heroes, true); Lay(eng.enemies, false);
            var fresh = new List<Fig>(figs);
            figs.Clear();
            foreach (var f in keep)
            {
                var nf = fresh.Find(x => x.u == f.u);
                if (nf != null) { if (!f.away && f.move == null) f.pos = nf.home; f.home = nf.home; }
                figs.Add(f);
            }
            foreach (var nf in fresh) Drop(nf);
        }

        // ---------- enemies by kind (step 5; owner, 22 Dec: "By kind", flyers "Hover and bob", sizes "By size class") ----------

        public enum EnemyKind { Soldier, Beast, Flyer, Heavy, Caster }

        /// <summary>How each enemy moves: beasts pounce, flyers swoop and hover, heavy ones stomp, casters cast where they
        /// stand, soldiers leap like heroes. By id, else by the art he shares (recolours), else the back row casts.</summary>
        [NoAutoStaticsCleanup] static readonly Dictionary<string, EnemyKind> Kinds = new Dictionary<string, EnemyKind>
        {
            { "mossling", EnemyKind.Beast }, { "thornboar", EnemyKind.Beast }, { "iron_boar", EnemyKind.Beast }, { "direwolf", EnemyKind.Beast }, { "reefjaw", EnemyKind.Beast },
            { "cinderbat", EnemyKind.Flyer }, { "gloommoth", EnemyKind.Flyer }, { "stormdrake", EnemyKind.Flyer }, { "ev_quetzal", EnemyKind.Flyer },
            { "sungolem", EnemyKind.Heavy }, { "silk_sentinel", EnemyKind.Heavy }, { "ev_golem", EnemyKind.Heavy },
            { "moth_acolyte", EnemyKind.Caster },
            { "glassfang_viper", EnemyKind.Beast }, { "ahuizotl", EnemyKind.Beast }, { "cragroller", EnemyKind.Heavy },
            { "stone_guardian", EnemyKind.Heavy }, { "weeping_mask", EnemyKind.Flyer },
            { "ev_plume_snatcher", EnemyKind.Beast }, { "ev_plume_king", EnemyKind.Heavy }, { "ev_ehe_big", EnemyKind.Flyer }, { "ev_plumed_storm", EnemyKind.Flyer },
            { "ev_heart_scarab", EnemyKind.Beast }, { "ev_scarab_swarm", EnemyKind.Heavy }, { "ev_obsidian_owl", EnemyKind.Flyer }, { "ev_hungry_one", EnemyKind.Beast }, { "ev_unweighed", EnemyKind.Caster },
        };

        /// <summary>Size on the stage (bosses are 1.45 regardless): small creatures a bit smaller, big ones bigger.</summary>
        [NoAutoStaticsCleanup] static readonly Dictionary<string, float> Sizes = new Dictionary<string, float>
        {
            { "mossling", 0.85f }, { "cinderbat", 0.85f }, { "gloommoth", 0.9f },
            { "thornboar", 1.15f }, { "sungolem", 1.2f }, { "silk_sentinel", 1.2f }, { "stormdrake", 1.2f }, { "ev_golem", 1.25f },
            { "cragroller", 1.2f }, { "stone_guardian", 1.25f }, { "ahuizotl", 1.1f }, { "weeping_mask", 0.85f },
            { "ev_plume_snatcher", 0.72f }, { "ev_heart_scarab", 0.72f }, { "ev_scarab_swarm", 1.1f }, { "ev_obsidian_owl", 1.25f },
        };

        static string BaseId(EnemyData e) { return e == null ? "" : e.portrait != null && !Kinds.ContainsKey(e.id) && !Sizes.ContainsKey(e.id) ? e.portrait.name : e.id; }

        static EnemyKind KindOf(EnemyData e)
        {
            EnemyKind k;
            if (e == null) return EnemyKind.Soldier;
            if (Kinds.TryGetValue(e.id, out k) || Kinds.TryGetValue(BaseId(e), out k)) return k;
            return e.backRow ? EnemyKind.Caster : EnemyKind.Soldier;
        }

        static float SizeOf(EnemyData e)
        {
            float s;
            if (e != null && (Sizes.TryGetValue(e.id, out s) || Sizes.TryGetValue(BaseId(e), out s))) return s;
            return 1f;
        }

        void Add(BattleUnit u, Vector3 pos)
        {
            var f = new Fig { u = u, home = pos, pos = pos, scale = u.Shadow ? (u.isBoss ? LeaderScale : 1f) : u.isBoss ? BossScale : 1f, style = StageMoves.StyleFor(u) };
            if (!u.isHero && !u.Shadow)
            {
                f.kind = KindOf(u.enemy);
                if (!u.isBoss) f.scale = SizeOf(u.enemy);
                f.style = f.kind == EnemyKind.Beast ? MoveStyle.Nimble : f.kind == EnemyKind.Heavy ? MoveStyle.Heavy
                        : f.kind == EnemyKind.Flyer || f.kind == EnemyKind.Caster ? MoveStyle.Graceful : u.isBoss ? MoveStyle.Heavy : MoveStyle.Steady;
                if (f.kind == EnemyKind.Flyer) f.hover = 1.1f;
            }
            var go = new GameObject(u.name);
            go.transform.SetParent(world.transform, false);
            go.transform.position = pos;
            f.t = go.transform;
            // a soft shadow on the floor
            var sh = new GameObject("Shadow");
            sh.transform.SetParent(world.transform, false);
            sh.transform.position = pos + new Vector3(0f, 0.03f, 0f);
            sh.AddComponent<MeshFilter>().sharedMesh = StageMesh.Ground(1.9f * f.scale, 0.95f * f.scale);
            sh.AddComponent<MeshRenderer>().sharedMaterial = RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(0.12f, 0.06f, 0.03f, 0.5f), 2003);
            f.shadow = sh.transform;
            if (!u.isHero && UI.Ring != null)
            {
                var rg = new GameObject("TargetRing");
                rg.transform.SetParent(world.transform, false);
                rg.transform.position = pos + new Vector3(0f, 0.04f, 0f);
                rg.AddComponent<MeshFilter>().sharedMesh = StageMesh.Ground(2.6f * f.scale, 1.3f * f.scale);
                rg.AddComponent<MeshRenderer>().sharedMaterial = RenderKit.Unlit(UI.Ring.texture, new Color(1f, 0.82f, 0.3f, 0.95f), 2004);
                rg.SetActive(false);
                f.ring = rg.transform;
            }
            ChibiSet set;
            if (u.isHero) set = ChibiSet.ForHero(u.hero);
            else
            {
                set = ChibiSet.ForEnemy(u.enemy, out f.mirror, out f.tint);   // enemy sets face left; a borrowed one is mirrored and tinted
                if (set == null) set = Borrowed(u.enemy, out f.mirror, out f.tint);
            }
            if (set == null && !u.isHero && Settings.ChibiBattle) set = Puppet(f);
            if (u.Shadow) f.tint = Color.white;   // the shader makes the shadow
            if (set != null) MakeChibi(f, set);
            else MakeFlat(f);
            figs.Add(f);
        }

        /// <summary>
        /// Enemies with no chibi set of their own (owner, 22 Dec: "Borrow a chibi set") stand as the nearest kind that has
        /// one, by their id or the art they share: the boars as the raider boar, the wolves as the war hound, the moths as
        /// the moth acolyte, the golems as the silk sentinel; the event bosses as the nearest set, tinted. Who has no near
        /// kind yet (the mosslings) keeps his card. Mirrored when the set faces right, like ChibiSet.ForEnemy.
        /// </summary>
        [NoAutoStaticsCleanup] static readonly Dictionary<string, string> BorrowMap = new Dictionary<string, string>
        {
            { "thornboar", "raider_boar" }, { "direwolf", "raider_warhound" }, { "gloommoth", "moth_acolyte" },
            { "sungolem", "silk_sentinel" }, { "ev_golem", "silk_sentinel" }, { "ev_quetzal", "stormdrake" },
            { "ev_shadowtezca", "tezca" }, { "ev_ghostcaptain", "raider_captain" },
            // the festival's, until their own pictures are in
            { "ev_plume_snatcher", "raider_badger" }, { "ev_plume_king", "raider_badger" }, { "ev_ehe_big", "stormdrake" }, { "ev_plumed_storm", "stormdrake" },
            { "ev_heart_scarab", "reefjaw" }, { "ev_scarab_swarm", "gloommoth" }, { "ev_obsidian_owl", "ev_quetzal" }, { "ev_hungry_one", "raider_boar" }, { "ev_unweighed", "moth_acolyte" },
        };
        [NoAutoStaticsCleanup] static readonly Dictionary<string, Color> BorrowTint = new Dictionary<string, Color>
        {
            { "ev_golem", new Color(0.62f, 1f, 0.72f) }, { "ev_quetzal", new Color(1f, 0.9f, 0.55f) },
            { "ev_shadowtezca", new Color(0.42f, 0.32f, 0.6f) }, { "ev_ghostcaptain", new Color(0.72f, 0.9f, 1f, 1f) },
            { "ev_plume_snatcher", new Color(1f, 0.8f, 0.55f) }, { "ev_plume_king", new Color(1f, 0.86f, 0.4f) },
            { "ev_ehe_big", new Color(0.6f, 1f, 0.95f) }, { "ev_plumed_storm", new Color(0.62f, 1f, 0.6f) },
            { "ev_heart_scarab", new Color(0.75f, 0.6f, 0.3f) }, { "ev_scarab_swarm", new Color(0.45f, 0.38f, 0.28f) }, { "ev_obsidian_owl", new Color(0.3f, 0.3f, 0.42f) },
            { "ev_hungry_one", new Color(0.7f, 0.9f, 0.6f) }, { "ev_unweighed", new Color(0.4f, 0.32f, 0.5f) },
        };

        static ChibiSet Borrowed(EnemyData e, out bool mirror, out Color tint)
        {
            mirror = false; tint = Color.white;
            if (e == null || !Settings.ChibiBattle) return null;
            string key;
            if (!BorrowMap.TryGetValue(e.id, out key) && (e.portrait == null || !BorrowMap.TryGetValue(e.portrait.name, out key))) return null;
            var s = ChibiSet.Load(key + "_chibi");
            if (s == null) return null;
            mirror = !s.FacesLeft;
            Color c;
            if (BorrowTint.TryGetValue(e.id, out c)) tint = c;
            else if (e.tint.a > 0f && e.tint != Color.white) tint = e.tint;   // a recoloured variant (Duskhorn, Nightmaw...)
            return s;
        }

        /// <summary>An enemy with one picture and no set: the picture gets joints and acts (EnemyPuppet), at the size it stood before.</summary>
        static ChibiSet Puppet(Fig f)
        {
            var art = f.u.Art; var t = art != null ? art.texture : null;
            if (t == null || t.width != t.height || Mathf.Abs(art.rect.width - t.width) > 2f) return null;   // a picture on a shared sheet keeps its card
            f.puppet = EnemyPuppet.For(art.name); f.tint = f.u.Tint;
            return ChibiSet.OnePicture(art.name, t, t.width * ChibiH / EnemyH, t.width * f.puppet.feet / 10f);
        }

        void MakeChibi(Fig f, ChibiSet set)
        {
            if (chibiTris == null) { chibiTris = ChibiMesh.Triangles(); puppetTris = EnemyPuppet.Triangles(); }
            int grid = f.puppet != null ? EnemyPuppet.Grid : ChibiMesh.Grid, n = (grid + 1) * (grid + 1); f.tris = f.puppet != null ? puppetTris : chibiTris;
            f.actor = new ChibiActor(set);
            if (f.mirror) f.actor.mirrorMotion = true;   // he lunges and recoils toward the heroes
            f.px = new Vector2[n]; f.uv = new Vector2[n]; f.verts = new Vector3[n];
            f.mesh = new Mesh(); f.mesh.MarkDynamic();
            f.mesh.vertices = f.verts; f.mesh.uv = f.uv; f.mesh.triangles = f.tris;
            f.t.gameObject.AddComponent<MeshFilter>().sharedMesh = f.mesh;
            var sh = Shader.Find("Aetherweave/ChibiSprite");
            f.shader = sh != null;
            f.mat = f.shader ? new Material(sh) : new Material(RenderKit.SpriteShader);
            f.mat.mainTexture = set.tex["idle"];
            f.mat.renderQueue = 3000;
            var mr = f.t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = f.mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (f.u.Shadow) { if (f.shader) f.mat.SetColor("_Bound", BoundEdge); else f.tint = ChibiSet.ThreadTint; f.strings = new Strings(world.transform, f.u.uid); }
            f.renderer = mr;
            f.actor.ranged = Ranged(f.u);   // the game's rule, not the art's guess
            f.actor.Play("entrance");
        }

        /// <summary>A unit with no chibi set (or with the Chibi battle style off): his battle art on a standing card, no frame.</summary>
        void MakeFlat(Fig f)
        {
            f.flat = true;
            var art = f.u.Art;
            float h = (f.u.isHero ? ChibiH : EnemyH) * f.scale;
            float w = h;
            if (art != null && art.rect.height > 0) w = h * art.rect.width / art.rect.height;
            Vector2 a = Vector2.zero, b = Vector2.one;
            if (art != null && art.texture != null)
            {
                var r = art.textureRect;
                a = new Vector2(r.xMin / art.texture.width, r.yMin / art.texture.height);
                b = new Vector2(r.xMax / art.texture.width, r.yMax / art.texture.height);
            }
            f.mesh = StageMesh.Card(w, h, a, b);
            f.t.gameObject.AddComponent<MeshFilter>().sharedMesh = f.mesh;
            f.mat = RenderKit.Unlit(art != null ? art.texture : null, f.u.Tint, 3000);
            var mr = f.t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = f.mat;
            f.renderer = mr;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Warm morning light on the sprites: a little gold on everyone, a touch darker toward the back.</summary>
        static readonly Color SpriteLight = new Color(1f, 0.95f, 0.86f);

        void StepFig(Fig f, float dt)
        {
            if (f.t == null) return;
            // where he is: on a leap, or standing still
            f.pose = new MovePose { pos = f.pos, squash = 1f };
            if (f.move != null)
            {
                f.moveT += dt;
                f.pose = f.move.Sample(f.moveT);
                if (f.moveT >= f.move.Duration) { f.pos = f.pose.pos; f.move = null; f.pose.squash = 1f; f.pose.spin = 0f; f.pose.lean = 0f; }
            }
            f.ride.step = f.pose.pos - f.ride.at; f.ride.at = f.pose.pos; if (f.ride.step.sqrMagnitude > 64f) f.ride.step = Vector3.zero;   // he was put somewhere else, not walked there
            if (f.actor != null)
            {
                var a = f.actor;
                var c = a.Step(dt);
                var set = a.set;
                if (f.mat.mainTexture != set.tex[c.pose]) f.mat.mainTexture = set.tex[c.pose];
                if (f.puppet != null) f.puppet.Build(a, c, set.Canvas, f.px, f.uv); else ChibiMesh.Build(set, c.pose, c, a.HeadLag, f.px, f.uv);
                float k = ChibiH * f.scale / set.HeightPx;   // world units per canvas pixel
                float u = ChibiH * f.scale / 300f;           // world units per stage px (the actor's offsets)
                // the stage moves him to his target, so the actor's own sideways dash in the attack is dropped
                float ox = a.Action == "attack" ? 0f : c.x * u, oy = f.puppet != null ? 0f : c.y * u;
                float mx = f.mirror ? -1f : 1f;
                for (int i = 0; i < f.px.Length; i++) f.verts[i] = new Vector3(mx * (f.px[i].x * k + ox), -f.px[i].y * k + oy, 0f);
                f.mesh.vertices = f.verts; f.mesh.uv = f.uv;
                f.mesh.RecalculateBounds();
                float lit = f == dimFocus ? 1f : 1f - 0.6f * dim;   // the stage darkens for an Ultimate; he stays lit
                // he takes the light of the place he is in now (the lab changes places under him)
                bool inLight = f.shader && stage != null && stage.LightsFighters;
                if (inLight && f.castMat == null) LightFighter(f); else if (!inLight && f.castMat != null) UnlightFighter(f);
                var tone = inLight ? stage.FighterTint : SpriteLight;
                f.mat.color = new Color(tone.r * f.tint.r * lit, tone.g * f.tint.g * lit, tone.b * f.tint.b * lit, c.alpha * f.fade);
                if (f.shader) { f.mat.SetColor("_Flash", new Color(c.fcol.r, c.fcol.g, c.fcol.b, c.flash)); f.mat.SetFloat("_Sat", c.sat); }
            }
            else if (f.mat != null)
            {
                var tc = f.u.Tint;
                float lit = f == dimFocus ? 1f : 1f - 0.6f * dim;
                f.mat.color = new Color(tc.r * lit, tc.g * lit, tc.b * lit, f.fade);
            }
            // face the camera (round the upright axis), then squash, flip and lean round his middle
            var p = f.pose.pos;
            if (f.hover > 0f && !(hud != null ? hud.Down(f.u) : f.u.dead)) p.y += f.hover + Mathf.Sin(time * 2.1f + f.home.x) * 0.12f;   // a flyer floats and bobs
            var to = p - cam.transform.position; to.y = 0f;
            var look = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to) : Quaternion.identity;
            float roll = f.pose.spin + f.pose.lean;   // both signed by StageMove (positive = anticlockwise on screen)
            var rot = look * Quaternion.Euler(0f, 0f, roll);
            float mid = ChibiH * f.scale * 0.5f;
            f.t.rotation = rot;
            f.t.position = p + Vector3.up * mid - rot * (Vector3.up * mid);
            float sq = Mathf.Max(0.3f, f.pose.squash);
            f.t.localScale = new Vector3(1f / Mathf.Sqrt(sq), sq, 1f);
            if (f.shadow != null)
            {
                float lift = Mathf.Clamp01((p.y - f.hover) / 3f);
                f.shadow.position = new Vector3(p.x, 0.03f, p.z);
                if (f.ring != null) f.ring.position = new Vector3(p.x, 0.04f, p.z);
                f.shadow.localScale = Vector3.one * (1f - 0.5f * lift);
            }
            if (f.castMat != null) StepCast(f, p, rot);
            if (f.strings != null) f.strings.Step(p, ChibiH * f.scale, Right, time, dt, hud != null ? hud.Down(f.u) : f.u.dead, f.fade * (f == dimFocus ? 1f : 1f - 0.6f * dim));
            StepSigns(f, p, dt);
        }

        static float Tall(Fig f) { return ChibiH * f.scale * (f.actor != null ? f.actor.set.Tall : 1f); }

        /// <summary>His shield, flames, stars and so on follow him (StageFx.Wear). They clear while the stage is dark for an Ultimate.</summary>
        void StepSigns(Fig f, Vector3 feet, float dt)
        {
            if (fx == null) return;
            if (hud == null || !hud.Hold) f.signs = Signs.Of(f.u);
            bool seen = f.fade > 0.5f && !ended && dimTo <= 0f && f.t.gameObject.activeSelf && !(hud != null ? hud.Down(f.u) : f.u.dead); var s = seen ? f.signs : new Signs(); var a = f.aura;
            a.shield = s.shield; a.ward = s.ward; a.seal = s.seal; a.stun = s.stun; a.poison = s.poison; a.up = s.up; a.down = s.down; a.regrow = s.regrow; a.burn = s.burn; a.taunt = s.taunt; a.counter = s.counter; a.kiss = s.kiss; a.mark = s.mark; a.thorns = s.thorns; a.rage = s.rage;
            if (f.actor != null)
            {
                f.actor.Stunned = s.stun; f.actor.Shut = s.shelled; f.actor.Raised = s.raised && !s.stun;
                if (s.stun) { var c = f.actor.set.Crown(f.actor.set.Has("stunned") ? "stunned" : f.actor.set.P("hurt")); float k = ChibiH * f.scale / f.actor.set.HeightPx; a.head = new Vector2(c.x * k * (f.mirror ? -1f : 1f), c.y * k); }
            }
            a.shelled = s.shelled; a.raised = s.raised; a.scent = s.scent; a.glow = s.glow;
            fx.Wear(a, feet, Tall(f), f.u.isHero ? 1f : -1f, dt);
            if (f.u.Kit && (hud == null || !hud.Hold))
            {
                bool full = f.u.ultCost > 0 && f.u.energy >= f.u.ultCost && f.u.ultSealed <= 0 && !f.u.dead;
                if (full && !f.full && f.fullSeen && seen && !f.away) { fx.Ready(feet, Tall(f)); if (f.u.isHero) fx.Hear("ult_ready", 0.9f); }
                f.full = full; f.fullSeen = true;   // whoever starts a fight full isn't news
            }
        }

        BattleUnit swinging;   // his next blow is the big one
        bool raging;   // the stat that goes up with his anger needs no arrows of its own

        /// <summary>An event has landed: what it did to him shows on him, with its sound.</summary>
        void Mark(BattleEvent e)
        {
            var w = FigOf(e.target); if (fx != null && w != null) fx.On = w.ride;
            try { MarkOn(e); } finally { if (fx != null) fx.On = null; }
        }
        void MarkOn(BattleEvent e)
        {
            var f = FigOf(e.target); if (f == null || fx == null) return;
            bool broke = f.signs.shield && !e.signs.shield && !e.deadNow; f.signs = e.signs;
            if (f.fade <= 0.5f) return;
            var feet = (f.move != null ? f.pose.pos : f.pos) + Vector3.up * f.hover; float h = Tall(f);
            if (broke) fx.ShieldBreak(feet, h);
            switch (e.type)
            {
                case BattleEventType.Heal: fx.Healed(feet, h); break;
                case BattleEventType.Shield: if (e.amount > 0) { fx.ShieldUp(feet, h); if (fx.Once("shield")) AudioManager.I.Sfx("shield"); } break;
                case BattleEventType.Taunt: fx.Challenge(feet, h); fx.Hear("boss_land", 0.7f); break;
                case BattleEventType.Buff: if (raging) { raging = false; break; } fx.Raised(feet, h, e.amount >= 0); break;   // silent, up and down (Kyle, 1 Jan): no sound has fitted yet
                case BattleEventType.Trait:
                    switch (e.text)
                    {
                        case "Burning": fx.Lit(feet, h); fx.Hear("ember_hit", 0.55f); break;
                        case "Enraged": case "Fury": raging = true; fx.Enrage(feet, h); fx.Hear("boss_rage", f.u.isBoss ? 0.95f : 0.6f); scam.Shake(f.u.isBoss ? 0.45f : 0.2f); break;
                        case "Counter stance": fx.Poised(feet, h); if (fx.Once("shield")) AudioManager.I.Sfx("shield", 1.2f); break;
                        case "Fire-kissed": fx.Kissed(feet, h); fx.Hear("ember_hit", 0.5f); break;
                        case "Marked": fx.Marked(feet, h); fx.Hear("marked", 0.9f); break;
                        case "Thorns": fx.Thorned(feet, h); fx.Hear("verdant_hit", 0.5f); break;
                        case "Poisoned": fx.Poisoned(feet, h); fx.Hear("poisoned", 0.9f); break;
                        case "Paralyzed": case "Stunned": fx.Stunned(feet, h); fx.Hear("stunned", 0.9f); break;
                        case "Sealed": case "Ultimate Sealed": if (e.source != e.target) { fx.Sealed(feet, h); fx.Hear("arcane_hit", 0.7f); } break;   // "Sealed" on himself only says he still is
                        case "Ward": case "Warded": fx.Warded(feet, h, f.u.isHero ? 1f : -1f); if (fx.Once("ward")) AudioManager.I.Sfx("shield", 1.15f); break;
                        case "Regrowth": fx.Healed(feet, h); if (fx.Once("heal")) AudioManager.I.Sfx("heal"); break;
                        case "Shell shut": fx.ShellShut(feet, h); fx.Hear("trick_shell", 0.9f); break;
                        case "Light eaten": { var m = FigOf(e.source); if (m != null) fx.LightEaten(Chest(f), Chest(m), h); fx.Hear("trick_moth", 0.85f); break; }
                        case "Quills": { var b = FigOf(e.source); if (b != null) fx.Pricked(b.pos, feet, h); fx.Hear("trick_quills", 0.85f); break; }
                        case "Glowing": fx.GlowUp(feet, h, 1); fx.Hear("trick_glow", 0.6f); break;
                        case "Glowing bright": fx.GlowUp(feet, h, 2); fx.Hear("trick_glow", 0.95f); break;
                        case "Light put out": fx.LightOut(feet, h); fx.Hear("trick_out", 0.85f); break;
                        case "Scented": fx.Scented(feet, h); fx.Hear("trick_scent", 0.85f); break;
                        case "Sword raised": fx.SwordUp(feet, h); fx.Hear("trick_sword", 0.9f); break;
                        case "Cleansed": case "Seal lifted": fx.Cleansed(feet, h); if (fx.Once("heal")) AudioManager.I.Sfx("heal", 1.12f); break;
                    }
                    break;
            }
        }

        static void DropCast(Fig f)
        {
            if (f.cast != null) Object.Destroy(f.cast);
            if (f.castMesh != null) Object.Destroy(f.castMesh);
            if (f.castMat != null) Object.Destroy(f.castMat);
            f.cast = null; f.castMesh = null; f.castMat = null; f.castVerts = null;
        }

        static void UnlightFighter(Fig f)
        {
            DropCast(f);
            var off = new Color(1f, 1f, 1f, 0f); f.mat.SetColor("_Rim", off); f.mat.SetColor("_Shade", off);
        }

        /// <summary>Gives a fighter the place's light: the sun's edge, the shaded side, and his own shadow on the floor.</summary>
        void LightFighter(Fig f)
        {
            // which way the sun comes from, as the camera sees it
            float from = stage.Sun != null && Vector3.Dot(stage.Sun.transform.forward, StageDraw.Right) < 0f ? 1f : -1f;
            f.mat.SetColor("_Rim", stage.FighterRim); f.mat.SetColor("_Shade", stage.FighterShade);
            f.mat.SetVector("_RimStep", new Vector4(from * 0.011f * (f.mirror ? -1f : 1f), 0.010f, from * (f.mirror ? 1f : -1f), 0f));
            f.castMat = new Material(f.mat.shader);
            f.castMat.SetFloat("_Silhouette", 1f); f.castMat.SetFloat("_Soft", 0.012f);
            var s = stage.ShadowTint; f.castMat.SetColor("_Flash", new Color(s.r, s.g, s.b, 0f));
            f.castMat.renderQueue = 2002;
            f.castVerts = new Vector3[f.verts.Length];
            f.castMesh = new Mesh(); f.castMesh.MarkDynamic();
            f.castMesh.vertices = f.castVerts; f.castMesh.uv = f.uv; f.castMesh.triangles = f.tris;
            f.cast = new GameObject("CastShadow");
            f.cast.transform.SetParent(world.transform, false);
            f.cast.AddComponent<MeshFilter>().sharedMesh = f.castMesh;
            var mr = f.cast.AddComponent<MeshRenderer>(); mr.sharedMaterial = f.castMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        }

        /// <summary>Lays his outline of this frame on the floor, away from the sun. p is where his feet are, rot how he's turned.</summary>
        void StepCast(Fig f, Vector3 p, Quaternion rot)
        {
            bool shown = f.shadow != null && f.shadow.gameObject.activeSelf && f.t.gameObject.activeSelf;
            if (f.cast == null) return;
            if (f.cast.activeSelf != shown) f.cast.SetActive(shown);
            if (!shown || stage.Sun == null) return;
            var sun = stage.Sun.transform.forward; float down = Mathf.Max(0.35f, -sun.y);
            var fall = new Vector3(sun.x / down, 0f, sun.z / down) * 0.62f;      // a little shorter than true, so it stays clear of the next fighter
            var at = f.t.position; var size = f.t.localScale; var b = new Bounds();
            for (int i = 0; i < f.verts.Length; i++)
            {
                var v = at + rot * new Vector3(f.verts[i].x * size.x, f.verts[i].y * size.y, 0f);
                f.castVerts[i] = new Vector3(v.x, 0.022f, v.z) + fall * Mathf.Max(0f, v.y);
                if (i == 0) b = new Bounds(f.castVerts[i], Vector3.zero); else b.Encapsulate(f.castVerts[i]);
            }
            f.castMesh.vertices = f.castVerts; f.castMesh.uv = f.uv; f.castMesh.bounds = b;
            if (f.castMat.mainTexture != f.mat.mainTexture) f.castMat.mainTexture = f.mat.mainTexture;
            f.castMat.color = new Color(1f, 1f, 1f, stage.ShadowTint.a * f.mat.color.a * (1f - dim));
        }

        int layoutSeen = -1;

        public override void Update()
        {
            if (world == null || cam == null) return;
            if (paused && !GameRoot.I.ModalOpen) paused = false;
            if (targeting) TapAssist.Rest();   // the stage reads its own taps then
            // the layout asset was edited (Inspector, Play mode): everyone standing at home moves to the new spots
            if (layoutSeen != BattleStageLayout.Version) { bool first = layoutSeen < 0; layoutSeen = BattleStageLayout.Version; if (!first) Relayout(); }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            time += dt;
            if (hitStop > 0f) hitStop -= dt;
            if (slowMo > 0f) slowMo -= dt;
            sdt = paused ? 0f : dt * Speeds[speedIdx] * (hitStop > 0f ? 0.04f : 1f) * (slowMo > 0f ? 0.3f : 1f);
            PlaceCamera(time);
            if (scam != null) scam.Tick(sdt, dt, time);
            StepDim(dt);
#if AW_URP
            if (dof != null) dof.focusDistance.Override(Vector3.Distance(cam.transform.position, Target));
#endif
            if (stage != null) stage.Tick(time, dt, cam);
            foreach (var f in figs) StepFig(f, sdt);
            if (fx != null) fx.Tick(sdt, cam);
            if (hud != null)
            {
                hud.TargetScale = BattleStageLayout.Current.hudScale;   // the Layout asset's HUD slider, live
                hud.Tick(dt, cam, FeetOf);
                // the banner sits just above the bottom row, at the bottom row's size (capped)
                if (bannerText != null)
                {
                    float bs = Mathf.Min(hud.BottomScale, 1.6f);
                    bs = Mathf.Clamp(hud.TopScale, 0.9f, 1.25f);
                    bannerPlate.rectTransform.localScale = new Vector3(bs, bs, 1f);
                    bannerPlate.rectTransform.anchoredPosition = new Vector2(0, -hud.TopInset + 14f);   // under the turn order, off the fighters (Kyle, 1 Jan)
                }
            }
            PulseTargets();
            if (targeting && !paused && Input.GetMouseButtonUp(0)) TapStage(Input.mousePosition);
            if (bannerText != null)
            {
                bannerT -= dt;
                var c = bannerText.color; c.a = Mathf.Clamp01(bannerT / 0.3f); bannerText.color = c; bannerPlate.gameObject.SetActive(c.a > 0.01f); bannerGroup.alpha = c.a;
            }
        }

        // =====================================================================
        // the fight (step 2): the game's own engine on auto, played out with leaps
        // =====================================================================

        Fig FigOf(BattleUnit u) { if (u == null) return null; foreach (var f in figs) if (f.u == u) return f; return null; }

        /// <summary>Starts the fight; with fresh, a new engine first (Restart fight).</summary>
        void StartFight(bool fresh)
        {
            if (loop != null && GameRoot.I != null) GameRoot.I.StopCoroutine(loop);
            ended = false; finished = false;
            if (fresh)
            {
                eng = new BattleEngine(stageData, Real ? outcome.Team() : Game.TeamEntries(), Game.DB.battle, System.Environment.TickCount, Game.Formation);
                eng.heroesHold = Real && outcome.StoryOpeningBattle;
                eng.NextWave();
                if (fx != null) fx.Clear();
                PlaceAll();
            }
            ShowWave();
            ultUsed.Clear();
            if (ults == null) ults = new UltimateShow(() => Speeds[speedIdx], () => ended);
            ults.Prepare(eng.heroes, Real ? outcome.StageLabel : "battle-stage-beta");
            if (cutIn == null) cutIn = new StageCutIn(root);
            if (hud != null) { hud.SetParty(eng.heroes); hud.SetEnemies(eng.enemies); hud.SetWinMark(stageData.winAt); hud.SetAuto(AutoNow ? AutoMode : 0); hud.asked = null; hud.SetSpeed(Speeds[speedIdx]); hud.HideCommands(); }
            acting = null; targeting = false; committed = false; ShowTargets(false); paused = false;
            dimTo = 0f; dimFocus = null;
            if (scam != null) scam.Release(0f);
            loop = GameRoot.I.StartCoroutine(Fight());
        }

        /// <summary>The results screen draws the team itself: the fighters, their effects and the battle's buttons go, the camera
        /// eases to its resting view, and the place stays behind it (Kyle, 29 Dec).</summary>
        bool ClearForResults()
        {
            if (world == null || stage == null) return false;
            if (hud != null) { hud.Clear(); hud = null; }
            if (fx != null) { fx.Clear(); fx = null; }
            foreach (var f in figs) Drop(f);
            figs.Clear();
            foreach (Transform c in root) c.gameObject.SetActive(false);
            dimTo = 0f; dimFocus = null; bannerText = null;
            if (scam != null) scam.Release(0f);
            return true;
        }

        /// <summary>Waits this many seconds of battle time (speed and hit-stop applied).</summary>
        IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s && !ended) { t += sdt; yield return null; }
        }

        IEnumerator Fight()
        {
            while (LoadingScreen.Covering) yield return null;   // the leap in waits for the loading card to lift
            yield return Intro();
            while (!ended)
            {
                var step = eng.Advance();
                if (step == BattleStep.WaveCleared)
                {
                    yield return Wait(0.8f);
                    eng.NextWave();
                    ReplaceEnemies();
                    ShowWave();
                    if (hud != null) { hud.SetEnemies(eng.enemies); hud.SetWinMark(stageData.winAt); }
                    if (selected != null && selected.dead) selected = null;
                    var boss = eng.enemies.Find(e => e.isBoss);
                    if (boss == null) fx.Hear("wave_start", 0.9f);
                    Banner(boss != null ? "Wave " + (eng.wave + 1) + "  ·  " + boss.name : "Wave " + (eng.wave + 1), boss != null ? (Color)new Color32(255, 120, 100, 255) : UI.Gold);
                    var bf = FigOf(boss);
                    if (bf != null)
                    {
                        // the boss entrance: push in on him, hold, pull back
                        scam.Shot(Chest(bf), 0.5f, 8f, -4f, 0.85f, 0.6f, 1.1f, 0.8f);
                        yield return Wait(2.2f);
                    }
                    else yield return Wait(1.1f);
                    continue;
                }
                if (step == BattleStep.Victory || step == BattleStep.Defeat)
                {
                    bool won = step == BattleStep.Victory, quiet = won && eng.Yielded;   // the story takes over (11-27): no fanfare
                    if (Real && outcome.NeedsCoach && !teaching) Tutorial.Finish("battle");
                    EndLesson();
                    finished = true;
                    if (!quiet) AudioManager.I.Sfx(won ? "victory" : "defeat");
                    if (!quiet) foreach (var f in figs) if (f.actor != null && !f.u.dead && f.u.isHero == won) f.actor.Play(won ? "victory" : "cheer");
                    Banner(eng.EndText(won), won ? UI.Gold : (Color)new Color32(255, 120, 100, 255));
                    if (won && !quiet)
                    {
                        // the victory swing to the heroes, then a slow push-in. The battle's own angle, aimed a little to their
                        // right: turned to the left it showed the empty end of the map (Kyle, 1 Jan)
                        var c = GroupCentre(true) + Right * 1.2f;
                        scam.Hold(c, 0.75f, 1f, -4f, 0.92f, 1.2f);
                        yield return Wait(1.3f);
                        scam.Hold(c, 0.55f, 3f, -5f, 0.86f, 4f);
                    }
                    if (hud != null) hud.HideCommands();
                    if (Real)
                    {
                        if (won)
                        {
                            UltimateShow.MissionWon();   // the next mission shows the Ultimate videos again
                            var alive = eng.heroes.FindAll(h => h != null && !h.dead && h.hero != null);
                            if (!quiet && alive.Count > 0) VoiceLines.Win(alive[Random.Range(0, alive.Count)].hero);
                        }
                        yield return new WaitForSecondsRealtime(won ? 1.6f : 1.4f);
                        ended = true;
                        yield return outcome.Finish(won);   // the rewards, the closing scene and the results screen
                        yield break;
                    }
                    ended = true;
                    if (practice) { yield return new WaitForSecondsRealtime(1.6f); if (GameRoot.I.Current == this) Leave(); }
                    yield break;
                }
                var u = eng.current;
                if (hud != null) { hud.SetTurnOrder(eng.TurnOrder(10), -1); hud.SetActing(u.isHero ? u : null); }
                if (eng.turnStart.Count > 0) yield return Shown(new List<BattleEvent>(eng.turnStart));
                List<BattleEvent> events;
                if (step == BattleStep.HeroTurn)
                {
                    BattleUnit target = null;
                    ActionKind kind = ActionKind.Attack;
                    committed = false;
                    if (!AutoNow)
                    {
                        // your move: the 2x2 commands, then tap an enemy (or the same command again for the glowing one)
                        acting = u;
                        hud.ShowCommands(u, eng);
                        // owner, 23 Dec ("I have to press each button twice"): one tap acts. The rings show who it will hit;
                        // tapping an enemy first picks a different target.
                        pickedKind = ActionKind.Attack;
                        legal.Clear(); legal.AddRange(eng.LegalTargets(u, ActionKind.Attack));
                        if (selected == null || selected.dead || !legal.Contains(selected)) selected = eng.DefaultTarget(u, ActionKind.Attack);
                        targeting = true;
                        ShowTargets(true);
                        TeachTurn(u);   // after the targets are known: the aim step points at one
                        hud.ShowCommands(u, eng);   // and after the lent energy
                        peek = ActionKind.Attack;
                        while (!committed && !AutoNow && !ended) { hud.SetAim(u, selected, peek); yield return null; }
                        hud.SetAim(null, null, ActionKind.Attack);
                        acting = null; targeting = false;
                        hud.HideCommands(); hud.Highlight(null); ShowTargets(false);
                        TeachDone();
                        if (committed) { kind = pickedKind; target = pickedTarget; }
                    }
                    if (!committed)
                    {
                        yield return Wait(0.3f);
                        eng.keepUlts = AutoMode == 2 && (hud == null || hud.asked != u);
                        kind = eng.AutoAction(u, out target);
                        eng.keepUlts = false; if (hud != null && hud.asked == u) { if (eng.CanUse(u, ActionKind.Ultimate)) { kind = ActionKind.Ultimate; target = eng.DefaultTarget(u, kind); } hud.asked = null; }
                    }
                    if (target == null || target.dead) target = eng.DefaultTarget(u, kind);
                    if (target != null && !target.isHero) selected = target;
                    events = eng.HeroAct(u, kind, target);
                }
                else
                {
                    yield return Wait(Mathf.Max(0.3f, Game.DB.battle.turnDelay));
                    events = eng.EnemyAct(u);
                }
                yield return Shown(events);
                yield return TellWeak();
                eng.EndTurn(u);
                yield return Wait(0.2f);
            }
        }

        /// <summary>Sends him on a move from where he is now.</summary>
        void Go(Fig f, Vector3 to, LeapKind kind, bool homeward)
        {
            if (f == null) return;
            // a back-row hero arcs high over the front row on the way out and back
            bool over = f.u.backRow && (kind == LeapKind.Leap || kind == LeapKind.HalfLeap);
            var style = homeward && f.kind == EnemyKind.Beast ? MoveStyle.Steady : f.style;   // a beast bounds back, no backflip
            f.move = new StageMove(f.pos, to, kind, style, over, homeward);
            f.moveT = 0f;
            f.pos = to;   // where he'll be once the move is done
            f.away = !homeward;
            if (homeward) f.dashed = false;
        }

        /// <summary>Waits for his move to finish, putting dust under his feet at take-off and landing.</summary>
        IEnumerator Travel(Fig f) { return Travel(f, false); }

        /// <summary>track: the camera leans along with him (the one acting).</summary>
        IEnumerator Travel(Fig f, bool track)
        {
            if (f == null || f.move == null) yield break;
            var m = f.move;
            bool up = false;
            float dust = f.style == MoveStyle.Heavy ? 1.25f : 0.9f;   // 1 = an ordinary landing (StageFx.Dust)
            bool down = false;
            while (f.move == m && !ended)
            {
                if (!up && f.moveT >= m.TakeOff && m.TakeOff > 0f) { up = true; fx.Dust(m.Sample(0f).pos, dust, f.style == MoveStyle.Heavy); }
                if (up && !down && f.moveT >= m.Land) { down = true; fx.Dust(m.Sample(m.Duration).pos, dust, f.style == MoveStyle.Heavy); }
                if (track && scam != null) scam.Track(f.pose.pos + new Vector3(0f, ChibiH * 0.5f, 0f), 0.3f);
                yield return null;
            }
            if (up && !down) fx.Dust(f.pos, dust, f.style == MoveStyle.Heavy);
        }

        /// <summary>The spot a melee fighter lands on to hit this target: beside him on the attacker's side of the
        /// screen (the camera's left-right, so it holds at any turn).</summary>
        Vector3 Strike(Fig attacker, Fig target)
        {
            float side = Vector3.Dot(attacker.home - target.pos, Right) >= 0f ? 1f : -1f;
            return target.pos + Right * side * (target.u.isBoss ? 2.3f : 1.5f);
        }

        /// <summary>The ranged half-leap spot: 40% of the way toward the target, never nearer than 3 m.</summary>
        Vector3 Mid(Fig attacker, Fig target)
        {
            var d = target.pos - attacker.home; d.y = 0f;
            float len = d.magnitude;
            if (len < 0.01f) return attacker.home;
            float go = Mathf.Min(len * 0.4f, Mathf.Max(0f, len - 3f));
            return attacker.home + d / len * go;
        }

        static Vector3 Chest(Fig f) { return f.pos + new Vector3(0f, ChibiH * f.scale * 0.55f + f.hover, 0f); }
        /// <summary>Where his numbers start: beside him at shoulder height, on the outer side (owner, 22 Dec: numbers over
        /// the head ran into the skill name).</summary>
        Vector3 Head(Fig f) { return f.pos + Right * ((f.u.isHero ? -1f : 1f) * (1.1f * f.scale)) + new Vector3(0f, ChibiH * f.scale * 0.75f + f.hover, 0f); }

        /// <summary>Heroes by class (the game's rule); enemies by row (the back row shoots or casts).</summary>
        static bool Ranged(BattleUnit u) { return u.Kit ? StageMoves.Ranged(u) : u.backRow; }

        /// <summary>The arc and the sound of a melee swing, just before it lands.</summary>
        void SwingAt(Fig a, Fig t, bool heavy)
        {
            if (a == null || t == null || a.u.dead) return;
            fx.Swing((Chest(a) + Chest(t)) * 0.5f, Vector3.Dot(t.pos - a.pos, Right) >= 0f, HitColour(a.u), heavy);
            AudioManager.I.Sfx(heavy ? "swing" : "whoosh", Random.Range(0.94f, 1.08f));
        }

        static Color HitColour(BattleUnit src) { return src != null ? ElementInfo.Color(src.element) : Color.white; }

        void Act(Fig f, string action) { if (f != null && f.actor != null && !f.u.dead) f.actor.Play(action); }

        /// <summary>The first foe this action hits, and whether it helps allies instead (heal, shield, buff).</summary>
        static BattleUnit FirstFoeHit(List<BattleEvent> events, int from, BattleUnit src)
        {
            for (int i = from; i < events.Count; i++)
            {
                var e = events[i];
                if (e.type == BattleEventType.Damage && e.source == src && e.target != null && e.target.isHero != src.isHero) return e.target;
                if (i > from && (e.type == BattleEventType.Lunge || e.type == BattleEventType.SkillCast || e.type == BattleEventType.UltimateCast)) break;
            }
            return null;
        }

        static BattleUnit FirstAllyHelped(List<BattleEvent> events, int from, BattleUnit src)
        {
            for (int i = from; i < events.Count; i++)
            {
                var e = events[i];
                if ((e.type == BattleEventType.Heal || e.type == BattleEventType.Shield || e.type == BattleEventType.Buff) && e.target != null && e.target.isHero == src.isHero) return e.target;
                if (i > from && (e.type == BattleEventType.Lunge || e.type == BattleEventType.SkillCast || e.type == BattleEventType.UltimateCast)) break;
            }
            return null;
        }

        /// <summary>Plays a turn with the health bars following it: each hit takes its own health as it lands (StageHud.Hold).</summary>
        IEnumerator Shown(List<BattleEvent> events)
        {
            if (hud != null) hud.Hold = true;
            yield return Play(events);
            if (hud != null) hud.Hold = false;   // whatever wasn't shown on its own is caught up here
        }

        /// <summary>This event is on the screen now: the bars may show it.</summary>
        void Landed(BattleEvent e) { if (hud != null) hud.Landed(e); Mark(e); }

        /// <summary>
        /// Plays one turn's events with movement (doc, "Movement"):
        /// Attack: melee leaps to the target and strikes; ranged half-leaps to mid-field and shoots.
        /// Skill on foes: melee leaps in; ranged casts where he stands and the shot travels. Skill on allies: a step.
        /// Ultimate (until step 3's sequence): melee leaps onto the target; ranged half-leaps to mid-field.
        /// More hits on other targets: a hop to each. A counter: a quick dash. Everyone who left goes home at the end.
        /// </summary>
        IEnumerator Play(List<BattleEvent> events)
        {
            var arrived = new HashSet<Fig>();   // who has struck from his current spot already (melee)
            ultBy = ultLunge = skillBy = specialBy = null; raging = false; swinging = null;
            for (int i = 0; i < events.Count && !ended; i++)
            {
                var e = events[i];
                if (e.type == BattleEventType.Lunge && ultLunge != null && e.source == ultLunge) { ultLunge = null; continue; }   // the finisher was this strike
                bool counters = e.type == BattleEventType.Trait && e.text == "Counter!";
                if (e.type == BattleEventType.Lunge || e.type == BattleEventType.SkillCast || e.type == BattleEventType.UltimateCast || e.type == BattleEventType.BossSpecial || counters) ultBy = null;
                if (e.type == BattleEventType.Lunge && e.source != skillBy || e.type == BattleEventType.UltimateCast || e.type == BattleEventType.BossSpecial || counters) skillBy = null;
                var sf = FigOf(e.source);
                var tf = FigOf(e.target);
                switch (e.type)
                {
                    case BattleEventType.Lunge:
                        if (tf == null) tf = FigOf(FirstFoeHit(events, i, e.source));   // the engine leaves the target out: it's whoever he hits next
                        if (sf != null && e.source == specialBy)
                        {
                            // the blow he warned of: it falls on all of them from where he stands
                            specialBy = null; var marked = FoesHit(events, i, e.source, false); ultHit.Clear();
                            if (marked.Count > 0)
                            {
                                ultBy = e.source; Act(sf, "attack"); fx.Finisher(marked, ChibiH, sf.u.element, sf.u.isHero);
                                yield return Wait(StageFx.FinisherLead); ultLanding = true; break;
                            }
                        }
                        if (sf == null || tf == null) break;
                        if (Ranged(sf.u) && !sf.u.isHero && sf.kind == EnemyKind.Caster)
                        {
                            Act(sf, "attack");   // a caster casts where he stands; the shot travels
                            yield return Wait(0.22f);
                            fx.Bolt(Chest(sf), Chest(tf), sf.u.element, 0.26f);
                            yield return Wait(0.26f);
                        }
                        else if (Ranged(sf.u))
                        {
                            Go(sf, Mid(sf, tf), LeapKind.HalfLeap, false);
                            yield return Travel(sf, true);
                            Act(sf, "attack");
                            yield return Wait(0.22f);
                            fx.Bolt(Chest(sf), Chest(tf), sf.u.element, 0.22f);
                            yield return Wait(0.22f);
                        }
                        else
                        {
                            Go(sf, Strike(sf, tf), LeapKind.Leap, false);
                            yield return Travel(sf, true);
                            scam.Shot((Chest(sf) + Chest(tf)) * 0.5f, 0.85f, 0f, 0f, 0.95f, 0.15f, 0.25f, 0.45f);   // a little closer on the strike
                            Act(sf, "attack");
                            yield return Wait(0.18f);
                            SwingAt(sf, tf, false);
                            yield return Wait(0.08f);
                        }
                        arrived.Add(sf);
                        break;

                    case BattleEventType.UltimateCast:
                        if (sf != null && sf.u.Kit) { yield return Ultimate(sf, e, events, i, arrived); break; }
                        goto case BattleEventType.SkillCast;

                    case BattleEventType.SkillCast:
                    case BattleEventType.BossSpecial:
                    {
                        if (sf == null) break;
                        bool ult = e.type == BattleEventType.UltimateCast;
                        bool special = e.type == BattleEventType.BossSpecial;
                        VoiceLines.Skill(sf.u.Kit ? sf.u.hero : sf.u.enemy != null ? sf.u.enemy.bossHero : null);
                        Banner(string.IsNullOrEmpty(e.text) ? (ult ? "Ultimate" : "Skill") : e.text,
                            ult ? (Color)new Color32(255, 214, 100, 255) : special ? (Color)new Color32(255, 120, 100, 255) : UI.GoldLight);
                        var foe = FirstFoeHit(events, i, e.source);
                        var ally = foe == null ? FirstAllyHelped(events, i, e.source) : null;
                        var foeF = FigOf(foe);
                        // the windup: push toward him
                        scam.Shot(Chest(sf), 0.8f, 0f, 0f, 0.95f, 0.25f, 0.25f, 0.5f);
                        if (foeF != null && !Ranged(sf.u))
                        {
                            Go(sf, Strike(sf, foeF), LeapKind.Leap, false);   // melee: into the fight
                            yield return Travel(sf, true);
                            arrived.Add(sf);
                        }
                        else if (foeF != null && ult)
                        {
                            Go(sf, Mid(sf, foeF), LeapKind.HalfLeap, false);   // an enemy's Ultimate from range
                            yield return Travel(sf, true);
                        }
                        else if (ally != null && ally != e.source)
                        {
                            var af = FigOf(ally);
                            if (af != null)
                            {
                                var d = af.pos - sf.home; d.y = 0f;
                                var spot = d.magnitude > 1.2f ? sf.home + d.normalized * 1.2f : af.pos;   // a step toward the ally, no leap
                                Go(sf, spot, LeapKind.Step, false);
                                yield return Travel(sf);
                            }
                        }
                        if (e.type == BattleEventType.SkillCast)
                        {
                            skillBy = e.source; skillHit.Clear(); fx.Gather(sf.pos + Vector3.up * sf.hover, Tall(sf), sf.u.element);
                            var cast = Game.DB != null ? Game.DB.Sound("skill") : null; if (cast != null && cast.clip != null) AudioManager.I.PlayClip(cast.clip, 0.55f);
                        }
                        bool warned = false;
                        if (special)
                        {
                            var marked = FoesHit(events, i, e.source, true); ultHit.Clear();
                            if (marked.Count > 0) { warned = true; specialBy = e.source; fx.Warn(sf.pos + Vector3.up * sf.hover, Tall(sf), marked, 1.1f); fx.Hear("boss_warn", 0.9f); }
                        }
                        Act(sf, ult ? "ultimate" : e.type == BattleEventType.SkillCast ? "skill" : "attack");
                        if (warned) yield return Wait(0.35f);
                        if (foeF != null && !Ranged(sf.u)) { yield return Wait(ult ? 0.6f : 0.36f); SwingAt(sf, foeF, true); yield return Wait(0.09f); }
                        else yield return Wait(ult ? 0.7f : 0.45f);
                        // a big enemy attack: push toward the hero it hits; a skill: pan with it to the target
                        if (foeF != null && (special || ult) && !sf.u.isHero) scam.Shot(Chest(foeF), 0.7f, 0f, 0f, 0.92f, 0.3f, 0.5f, 0.6f);
                        else if (foeF != null) scam.Shot(Chest(foeF), 0.88f, 0f, 0f, 0.97f, 0.25f, 0.2f, 0.5f);
                        break;
                    }

                    case BattleEventType.Trait:
                        Landed(e);
                        if (sf != null && e.text == "Counter!")
                        {
                            // the counter: a quick dash to whoever hit him
                            BattleUnit at = null;
                            for (int j = i + 1; j < events.Count; j++) if (events[j].type == BattleEventType.Damage && events[j].source == e.source) { at = events[j].target; break; }
                            var af = FigOf(at);
                            Banner("Counter!", UI.GoldLight);
                            if (af != null && !Ranged(sf.u))
                            {
                                Go(sf, Strike(sf, af), LeapKind.Dash, false);
                                sf.dashed = true;
                                yield return Travel(sf);
                                arrived.Add(sf);
                            }
                            Act(sf, "attack");
                            yield return Wait(0.14f);
                            if (af != null && !Ranged(sf.u)) SwingAt(sf, af, false);
                            yield return Wait(0.08f);
                        }
                        else if (tf != null && !string.IsNullOrEmpty(e.text)) fx.Number(Head(tf), e.text, UI.GoldLight, false);
                        if (tf != null && e.text == "Sunburst")
                        {
                            var row = FoesHit(events, i, e.source, false); Act(tf, "attack"); fx.Sunburst(tf.pos + Vector3.up * tf.hover, Tall(tf), row); fx.Hear("trick_burst", 0.95f);
                            scam.Shake(0.4f); yield return Wait(0.34f);
                        }
                        else if (tf != null && e.text == "Big swing") swinging = e.source;
                        else if (tf != null && (e.text == "Shell shut" || e.text == "Sword raised" || e.text == "Glowing bright")) yield return Wait(0.45f);   // time to read it
                        if (tf != null && e.text == "Gulp!")
                        {
                            // swallowed whole: he's gone until it spits him out
                            tf.fade = 0f; if (tf.shadow != null) tf.shadow.gameObject.SetActive(false);
                            Banner("Gulp!", new Color32(255, 190, 120, 255));
                            yield return Wait(0.5f);
                        }
                        else if (tf != null && e.text == "Spat out!")
                        {
                            tf.fade = 1f; if (tf.shadow != null) tf.shadow.gameObject.SetActive(true);
                            if (tf.actor != null && !tf.u.dead) tf.actor.Play("hurt");
                            yield return Wait(0.35f);
                        }
                        break;

                    case BattleEventType.Damage:
                    {
                        if (tf == null) break;
                        // burn and poison bite at the start of his turn: nobody hops over or shoots again for that
                        bool bite = i > 0 && events[i - 1].type == BattleEventType.Trait && (events[i - 1].text == "Burn" || events[i - 1].text == "Poison" || events[i - 1].text == "Quills");
                        // a melee hitter who's already struck someone else hops over to this target first
                        bool under = !bite && ultBy != null && e.source == ultBy && tf.u.isHero != ultBy.isHero, first = under && ultHit.Add(tf);   // under the finisher
                        if (under) { }
                        else if (!bite && sf != null && sf != tf && sf.away && arrived.Contains(sf) && !Ranged(sf.u))
                        {
                            var spot = Strike(sf, tf);
                            if ((spot - sf.pos).sqrMagnitude > 0.5f)
                            {
                                Go(sf, spot, LeapKind.Hop, false);
                                yield return Travel(sf);
                                Act(sf, "attack");
                                yield return Wait(0.12f);
                                SwingAt(sf, tf, false);
                                yield return Wait(0.08f);
                            }
                        }
                        else if (!bite && sf != null && sf != tf && !sf.away && Ranged(sf.u))
                        {
                            // cast where he stands: the shot travels
                            fx.Bolt(Chest(sf), Chest(tf), sf.u.element, 0.2f);
                            yield return Wait(0.2f);
                        }
                        var col = HitColour(e.source);
                        bool big = e.crit || e.weak;
                        Landed(e);
                        var el = e.source != null ? e.source.element : e.element;
                        if (bite) fx.Bite(Chest(tf), e.element);
                        else if (first) { }   // the finisher is his hit; more blows on him show as their own
                        else if (e.source != null && e.source == skillBy && tf.u.isHero != skillBy.isHero && skillHit.Add(tf)) fx.SkillHit(Chest(tf), tf.pos, Tall(tf), el, big, sf == null || Vector3.Dot(tf.pos - sf.pos, Right) >= 0f);
                        else fx.Impact(Chest(tf), tf.pos, el, big, sf == null || sf == tf ? !tf.u.isHero : Vector3.Dot(tf.pos - sf.pos, Right) >= 0f);
                        if (swinging != null && e.source == swinging) { swinging = null; fx.BigSwing(Chest(tf), tf.pos, Tall(tf)); fx.Hear("trick_swing", 0.95f); scam.Shake(0.45f); }
                        fx.Number(Head(tf), e.amount + (e.crit ? "!" : "") + (e.guarded ? "  GUARD" : ""),
                            e.crit ? (Color)new Color32(255, 208, 74, 255) : e.guarded ? (Color)new Color32(191, 228, 255, 255) : Color.white, e.crit);
                        if (e.weak) { TeachWeak(e.source, e.target); fx.Hear("weak_hit", 0.85f); }
                        if (e.weak) fx.Number(Head(tf) + Vector3.up * 0.8f, "WEAK", Color.Lerp(col, Color.white, 0.25f), false);
                        if (!tf.u.dead) Act(tf, e.guarded ? "guard" : "hurt");
                        hitStop = ultLanding ? 0.14f : first ? 0.02f : big ? 0.12f : 0.05f;
                        scam.Shake(ultLanding ? 0.6f : e.crit ? 0.35f : 0.15f);
                        ultLanding = false;
                        if (!bite) { AudioManager.I.Sfx(e.crit ? "crit" : "hit"); Haptics.Hit(e.crit); }
                        if (tf.u.isHero && !tf.u.dead) VoiceLines.Hit(tf.u.hero);
                        yield return Wait(first ? 0.05f : under ? 0.11f : 0.16f);
                        break;
                    }

                    case BattleEventType.Heal:
                        if (tf == null) break;
                        Landed(e);
                        if (e.source != null && e.source == skillBy && skillHit.Add(tf)) fx.SkillHelp(tf.pos, Tall(tf), e.source.element);
                        fx.Number(Head(tf), "+" + e.amount, UI.Green, false);
                        if (sf != tf && tf.actor != null && tf.actor.Action == "" && !tf.u.dead) tf.actor.Play("cheer");
                        AudioManager.I.Sfx("heal");
                        yield return Wait(0.1f);
                        break;

                    case BattleEventType.Shield:
                        Landed(e);
                        if (tf != null && e.source != null && e.source == skillBy && skillHit.Add(tf)) fx.SkillHelp(tf.pos, Tall(tf), e.source.element);
                        if (tf != null) fx.Number(Head(tf), "Shield", new Color32(191, 228, 255, 255), false);
                        yield return Wait(0.08f);
                        break;

                    case BattleEventType.Buff:
                        Landed(e);
                        if (tf != null && !string.IsNullOrEmpty(e.text)) fx.Number(Head(tf), (e.amount >= 0 ? "+" : "") + e.amount + "% " + e.text, e.amount >= 0 ? UI.GoldLight : (Color)new Color32(255, 140, 120, 255), false);
                        yield return Wait(0.08f);
                        break;

                    case BattleEventType.Defend:
                    case BattleEventType.Taunt:
                        Act(tf ?? sf, "guard");
                        if (e.type == BattleEventType.Taunt) Landed(e);
                        yield return Wait(0.3f);
                        break;

                    case BattleEventType.Death:
                        Landed(e);
                        if (tf == null) break;
                        if (tf.u.fled)
                        {
                            // a Snatcher runs for it, off his own side of the stage, bundle and all
                            Banner("Got away!", new Color32(255, 190, 120, 255));
                            Go(tf, tf.pos + Right * 9f, LeapKind.Dash, false);
                            GameRoot.I.StartCoroutine(FadeOut(tf));
                            yield return Travel(tf);
                            break;
                        }
                        if (tf.u.isBoss && !tf.u.isHero)
                        {
                            // light breaks out of him, then he is gone
                            if (tf.actor != null) tf.actor.Play("hurt");
                            fx.Fall(tf.pos + Vector3.up * tf.hover, Tall(tf), tf.u.element); fx.Hear("boss_fall", 0.95f); slowMo = 0.25f;
                            yield return Wait(StageFx.FallAt);
                            scam.Shake(0.55f); GameRoot.I.StartCoroutine(FadeOut(tf));
                            yield return Wait(0.7f);
                            break;
                        }
                        if (tf.actor != null) tf.actor.Play("downed");
                        if (tf.u.isHero) VoiceLines.KO(tf.u.hero);
                        if (!tf.u.isHero)
                        {
                            // a flash, then he dissolves into motes in his element colour
                            fx.Impact(Chest(tf), Color.white, false);
                            fx.Dissolve(tf.pos + Vector3.up * tf.hover, ChibiH * tf.scale, 1.4f * tf.scale, ElementInfo.Color(tf.u.element));
                            GameRoot.I.StartCoroutine(FadeOut(tf));
                        }
                        else { slowMo = 0.7f; scam.Shot(Chest(tf), 0.6f, 0f, -3f, 0.9f, 0.2f, 0.6f, 0.6f); }   // a hero falls: a slow beat on him
                        yield return Wait(0.3f);
                        break;

                    case BattleEventType.Revive:
                        Landed(e);
                        if (tf == null) break;
                        tf.fade = 1f;
                        if (tf.shadow != null) tf.shadow.gameObject.SetActive(true);
                        if (!tf.u.isHero) { tf.pos = tf.home; tf.away = false; }
                        if (tf.actor != null) tf.actor.Play("revive");
                        fx.Number(Head(tf), tf.u.isHero ? "Revived" : "Back again", UI.Green, false);
                        yield return Wait(0.4f);
                        break;
                }
            }
            if (dimTo > 0f) { dimTo = 0f; scam.Release(0.6f); }   // after an Ultimate: the stage lights up, the camera eases back
            // everyone who left goes home: leap back (a ranged hero hops back from mid-field; a counter dashes back)
            Fig last = null;
            foreach (var f in figs)
            {
                if (!f.away || f.u.dead && !f.u.isHero) continue;
                var kind = f.dashed ? LeapKind.Dash : Ranged(f.u) ? LeapKind.HalfLeap : LeapKind.Leap;
                if (f.u.dead) { f.pos = f.home; f.away = false; continue; }
                Go(f, f.home, kind, true);
                last = f;
            }
            if (last != null)
            {
                foreach (var f in figs) if (f.move != null && f != last) GameRoot.I.StartCoroutine(Travel(f));
                yield return Travel(last);
            }
            // a Snatcher hid: he scampers to his new place behind the others, and the rows close up
            if (events.Exists(x => x.type == BattleEventType.Trait && x.text == "Hides") || events.Exists(x => x.type == BattleEventType.Revive && x.target != null && !x.target.isHero))
            {
                var was = new Dictionary<Fig, Vector3>();
                foreach (var f in figs) if (!f.u.isHero && !f.u.dead) was[f] = f.pos;
                Relayout();
                Fig moved = null;
                foreach (var f in figs)
                {
                    Vector3 p;
                    if (!was.TryGetValue(f, out p) || (f.home - p).sqrMagnitude < 0.01f) continue;
                    f.pos = p;
                    Go(f, f.home, LeapKind.Hop, true);
                    moved = f;
                }
                if (moved != null)
                {
                    foreach (var f in figs) if (f.move != null && f != moved) GameRoot.I.StartCoroutine(Travel(f));
                    yield return Travel(moved);
                }
            }
        }

        // ---------- your turns (step 4) ----------

        Vector3? FeetOf(BattleUnit u) { var f = FigOf(u); if (f == null || f.fade <= 0f) return null; return f.pose.pos; }

        /// <summary>A command button (or a glowing party card for the Ultimate). Guard acts at once; a move that helps
        /// allies acts at once; a move on enemies lights the enemies it can reach and waits for a tap (tapping the same
        /// command again uses it on the lit one).</summary>
        void OnCommand(ActionKind k)
        {
            var u = acting;
            if (u == null || committed || paused || !eng.CanUse(u, k)) return;
            if (Refused(k)) { AudioManager.I.Sfx("click", 0.8f); return; }   // the lesson asks for one move
            if (k == ActionKind.Defend) { Commit(k, null); return; }
            var aim = selected != null && eng.CanTarget(u, k, selected) ? selected : eng.DefaultTarget(u, k);
            Commit(k, aim);   // one tap (owner, 23 Dec): on the picked enemy if this move can reach him, else its usual target
        }

        void Commit(ActionKind k, BattleUnit t)
        {
            pickedKind = k; pickedTarget = t; committed = true;
        }

        /// <summary>A tap on the stage while aiming: the nearest reachable enemy under the finger is the target.</summary>
        void TapStage(Vector2 sp)
        {
            if (hud != null && hud.Blocks(sp)) return;
            Fig best = null; float bestD = float.MaxValue;
            float reach = Screen.height * 0.12f;
            foreach (var f in figs)
            {
                if (f.u.isHero || f.u.dead || !legal.Contains(f.u)) continue;
                var s = cam.WorldToScreenPoint(Chest(f));
                if (s.z <= 0f) continue;
                float d = Vector2.Distance(sp, new Vector2(s.x, s.y));
                if (d < reach * f.scale * 1.6f && d < bestD) { bestD = d; best = f; }
            }
            if (best == null) return;
            TeachAimed();
            selected = best.u;   // picks the target; the next command goes to him (owner, 23 Dec: one tap per command)
            Haptics.Tick();
        }

        /// <summary>Rings under the enemies this move can reach; the one it will hit is bright and pulsing.</summary>
        void ShowTargets(bool on)
        {
            foreach (var f in figs) if (f.ring != null) f.ring.gameObject.SetActive(on && !f.u.dead && legal.Contains(f.u));
            if (!on) legal.Clear();
        }

        void PulseTargets()
        {
            if (!targeting) return;
            foreach (var f in figs)
            {
                if (f.ring == null || !f.ring.gameObject.activeSelf) continue;
                bool sel = f.u == selected;
                float k = sel ? 1f + 0.08f * Mathf.Sin(time * 7f) : 0.85f;
                f.ring.localScale = new Vector3(k, 1f, k);
                var mr = f.ring.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial.color = sel ? new Color(1f, 0.85f, 0.35f, 1f) : new Color(1f, 0.85f, 0.35f, 0.45f);
            }
        }

        Vector3 GroupCentre(bool heroes)
        {
            var c = Vector3.zero; int n = 0;
            foreach (var f in figs) if (f.u.isHero == heroes && !f.u.dead) { c += Chest(f); n++; }
            return n > 0 ? c / n : Target;
        }

        /// <summary>
        /// The battle start (owner, 22 Dec: "Heroes leap in"): the camera starts on the enemies and pans across to the
        /// heroes as they leap in from off screen to the left, one after another, landing in their spots; then rest.
        /// </summary>
        IEnumerator Intro()
        {
            var heroes = figs.FindAll(f => f.u.isHero);
            foreach (var f in heroes) { f.pos = f.home - Right * 11f; f.t.position = f.pos; }   // off screen, to the left
            scam.Hold(GroupCentre(false), 0.8f, 6f, 0f, 0.95f, 0f);
            var waits = figs.Find(f => f.u.isBoss && !f.u.isHero);   // a fight that opens on its boss: he makes his entrance first
            if (waits != null) { GameRoot.I.StartCoroutine(BossArrives(waits)); yield return Wait(1.0f); }
            yield return Wait(0.7f);
            // the pan aims where they LAND, a little towards where they come from, and wide enough for the whole group
            // (owner, 23 Dec: "the camera doesn't do a good job watching the heroes jump into battle": it used to aim at
            // the heroes' centre while they still waited off screen, framing empty floor, and they leapt out of its view)
            var land = Vector3.zero;
            foreach (var f in heroes) land += f.home + new Vector3(0f, ChibiH * f.scale * 0.55f + f.hover, 0f);
            if (heroes.Count > 0) land /= heroes.Count;
            scam.Hold(land - Right * 1.2f, 1.0f, -6f, 0f, 1f, 0.9f);
            yield return Wait(0.55f);   // the camera is most of the way there before the first one jumps
            for (int k = 0; k < heroes.Count; k++)
            {
                var f = heroes[k];
                Go(f, f.home, LeapKind.Leap, true);
                GameRoot.I.StartCoroutine(Travel(f));
                if (f.actor != null) f.actor.Play("entrance");
                yield return Wait(0.16f);
            }
            yield return Wait(0.8f);
            scam.Release(0.8f);
            yield return Wait(0.6f);
        }

        /// <summary>
        /// A hero's Ultimate (doc, "The Ultimate sequence"; owner's picks, 22 Dec). The first time per battle: his video
        /// if he has one (then straight to the leap), otherwise the stage darkens, the camera closes in on his ultimate
        /// pose and his full-body art sweeps across with the Ultimate's name. Later uses: a short version (darken, pose,
        /// leap, hit). Then he leaps — melee onto the target, ranged and support to centre stage, hanging there — and a
        /// wide shot catches the hit (the first hit lands with a bigger shake). The stage lights up after the events.
        /// </summary>
        IEnumerator Ultimate(Fig sf, BattleEvent e, List<BattleEvent> events, int i, HashSet<Fig> arrived)
        {
            var u = sf.u;
            bool ours = u.isHero, first = ours && !ultUsed.Contains(u);   // a Threadbound's is always the short version
            ultUsed.Add(u);
            var word = ours ? new Color32(255, 214, 100, 255) : new Color32(206, 160, 255, 255);
            string name = string.IsNullOrEmpty(e.text) ? "Ultimate" : e.text;
            bool leaps; var foe = FirstFoeAnyway(events, i, u, out leaps);   // a flurry or a charge reports its leap first
            var foeF = FigOf(foe);
            bool video = false;
            if (first && ults != null) yield return ults.VideoOnly(u, ok => video = ok);

            dimFocus = sf; dimTo = 1f;
            if (!video)
            {
                if (first)
                {
                    scam.Hold(Chest(sf), 0.42f, -12f, -6f, 0.8f, 0.35f);   // close on him
                    Act(sf, "ultimate");
                    OpenEmblem(sf, 2.15f);   // it stays behind him through the cut-in
                    yield return Wait(0.75f);
                    Sprite art = u.hero != null ? u.hero.FullBody(Emotion.Serious) : null;
                    AudioManager.I.Sfx("whoosh");
                    string tune = "banner_" + u.element.ToString().ToLowerInvariant(); fx.Hear(tune, 0.9f);   // leaves, fire, water, a bell or a hum
                    yield return cutIn.Play(u.hero != null ? u.hero.id : null, art, u.Art, u.Tint, u.hero != null ? u.hero.ShortName : u.name, u.hero != null ? u.hero.title : "", name, u.element, EmblemFor(sf), u.hero != null && u.hero.rarity >= 5, () => Speeds[speedIdx], () => { if (fx != null) fx.Hear(tune + "_out", 0.85f); });
                }
                else
                {
                    Banner(name, word); if (!ours) fx.Hear("boss_warn", 0.7f);
                    scam.Shot(Chest(sf), 0.65f, -8f, -4f, 0.88f, 0.2f, 0.25f, 0.4f);
                    Act(sf, "ultimate");
                    OpenEmblem(sf, 0.95f);
                    yield return Wait(0.65f);
                }
            }
            else Banner(name, word);

            // the leap
            if (foeF != null)
            {
                if (!Ranged(u)) { Go(sf, Strike(sf, foeF), LeapKind.Leap, false); arrived.Add(sf); }
                else Go(sf, Centre + new Vector3(0f, 0f, -0.6f), LeapKind.Leap, false);   // centre stage
                yield return Travel(sf, true);
                if (Ranged(u)) { sf.pos += Vector3.up * 0.9f; }   // he hangs in the air while he unleashes it
                // the wide shot as it lands
                scam.Hold((GroupCentre(!ours) + Chest(sf)) * 0.5f, 1.12f, 4f, 2f, 1.08f, 0.25f);
                Act(sf, "ultimate");
                var foes = FoesHit(events, i, u, true);
                if (sf.actor != null && sf.actor.set.data.ultfx == "cardring") fx.Volley(Chest(sf), foes, ChibiH);
                float big = 1f; foreach (var t in figs) if (t.u.isHero != ours && ultHit.Contains(t)) big = Mathf.Max(big, t.scale);
                ultHit.Clear(); ultBy = u; if (leaps) ultLunge = u;
                fx.Finisher(foes, ChibiH * Mathf.Min(1.5f, big), u.element, ours);
                yield return Wait(StageFx.FinisherLead);
            }
            else
            {
                // an Ultimate for allies (heals, shields): he rises where he stands
                scam.Hold(GroupCentre(ours), 1.0f, -6f, 0f, 1f, 0.3f);
                Act(sf, "ultimate");
                var team = new List<Vector3>(); foreach (var t in figs) if (t.u.isHero == ours && !t.u.dead && t.fade > 0.5f) team.Add(t.pos);
                fx.Blessing(team, ChibiH, EmblemFor(sf), u.element);
                yield return Wait(0.6f);
            }
            ultLanding = foeF != null;
        }

        static Emblem EmblemFor(Fig f) { return StageFx.EmblemOf(f.actor != null ? f.actor.set.data.ultfx : "", f.u.element); }

        void OpenEmblem(Fig f, float seconds)
        {
            fx.Charge(f.pos, Tall(f), EmblemFor(f), f.u.element, seconds);
            AudioManager.I.Sfx("ult");
        }

        /// <summary>The first foe he hits in this whole turn, and whether the engine sends a leap before it.</summary>
        static BattleUnit FirstFoeAnyway(List<BattleEvent> events, int from, BattleUnit src, out bool leaps)
        {
            leaps = false;
            for (int i = from + 1; i < events.Count; i++)
            {
                var e = events[i];
                if (e.type == BattleEventType.Lunge && e.source == src) leaps = true;
                if (e.type == BattleEventType.Damage && e.source == src && e.target != null && e.target.isHero != src.isHero) return e.target;
            }
            return null;
        }

        /// <summary>Where everyone he hits stands (and ultHit: who they are): until his next leap, or in the whole turn.</summary>
        List<Vector3> FoesHit(List<BattleEvent> events, int from, BattleUnit src, bool whole)
        {
            var l = new List<Vector3>(); ultHit.Clear();
            for (int i = from; i < events.Count; i++)
            {
                var e = events[i];
                if (!whole && i > from && (e.type == BattleEventType.Lunge || e.type == BattleEventType.SkillCast || e.type == BattleEventType.UltimateCast)) break;
                if (e.type != BattleEventType.Damage || e.source != src || e.target == null || e.target.isHero == src.isHero) continue;
                var f = FigOf(e.target); if (f != null && ultHit.Add(f)) l.Add(f.pos);
            }
            return l;
        }

        /// <summary>Darkens the stage toward dimTo (sun, ambient light and everyone but dimFocus).</summary>
        void StepDim(float dt)
        {
            dim = Mathf.MoveTowards(dim, dimTo, dt * 4f);
            if (stage != null && stage.Sun != null && sunBase >= 0f) stage.Sun.intensity = sunBase * (1f - 0.55f * dim);
            if (!RenderKit.Urp) RenderSettings.ambientLight = ambBase * (1f - 0.5f * dim);
            if (dim <= 0f && dimTo <= 0f) dimFocus = null;
        }

        IEnumerator FadeOut(Fig f)
        {
            yield return Wait(0.2f);
            while (f.fade > 0f && !ended) { f.fade -= sdt * 2.2f; yield return null; }
            f.fade = 0f;
            if (f.shadow != null) f.shadow.gameObject.SetActive(false);
        }

        // =====================================================================
        // HUD: back, title, the camera panel
        // =====================================================================

        void BackButton(RectTransform parent)
        {
            if (Real || practice) return;   // Retreat is on the Pause card
            var b = UI.Button(parent, "Back", Leave, BtnStyle.Dark, 26);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(17, -7), new Vector2(150, 78));
        }

        void BuildHud()
        {
            // Back, the wave tablet and the test buttons share one top-left group, scaled with the HUD's top row
            var topLeft = UI.Node("TopLeft", root);
            UI.Place(topLeft, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(540, 620));
            BackButton(topLeft);
            // owner, 23 Dec: the beta title line is gone; the stage and wave sit on a dark tablet beside Back
            var waveTab = UI.Image(topLeft, new Color(0.08f, 0.06f, 0.05f, 0.78f), UI.RoundedSmall, "WaveTablet");
            UI.Place(waveTab.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Real || practice ? 17 : 175, -7), new Vector2(Real || practice ? 295 : 230, 78));
            UI.Outline(waveTab, new Color(0.83f, 0.66f, 0.3f, 0.8f), 1.5f);
            waveText = UI.Text(waveTab.transform, "", 24, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(waveText.rectTransform, 18, 12, 18, 12);   // clear of the carved frame
            waveText.resizeTextForBestFit = true; waveText.resizeTextMinSize = 14; waveText.resizeTextMaxSize = 24; waveText.verticalOverflow = VerticalWrapMode.Truncate;   // so a long name shrinks to fit

            // the camera panel, bottom left
            var panel = UI.Image(topLeft, new Color(0.08f, 0.06f, 0.05f, 0.72f), UI.Rounded, "CameraPanel");
            UI.Place(panel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -196), new Vector2(560, 404));
            var pt = panel.transform;
            panel.gameObject.SetActive(false);   // folded away; the Camera button opens it
            var camB = UI.Button(topLeft, "Camera", () => panel.gameObject.SetActive(!panel.gameObject.activeSelf), BtnStyle.Dark, 22);
            UI.Place(camB.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -108), new Vector2(170, 64));
            var reB = UI.Button(topLeft, "Restart", () => StartFight(true), BtnStyle.Dark, 22);
            UI.Place(reB.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(206, -108), new Vector2(170, 64));
            camB.gameObject.SetActive(!Real && !practice); reB.gameObject.SetActive(!Real && !practice);   // the camera tools belong to the test fight
            Row(pt, 0, "Tilt", () => { pitch = Mathf.Clamp(pitch - 1f, 0f, 40f); Save(); }, () => { pitch = Mathf.Clamp(pitch + 1f, 0f, 40f); Save(); });
            Row(pt, 1, "Turn", () => { yaw = Mathf.Clamp(yaw - 2f, -40f, 40f); Save(); Relayout(); }, () => { yaw = Mathf.Clamp(yaw + 2f, -40f, 40f); Save(); Relayout(); });
            Row(pt, 2, "Lens", () => { fov = Mathf.Clamp(fov - 2f, 12f, 60f); Save(); }, () => { fov = Mathf.Clamp(fov + 2f, 12f, 60f); Save(); });
            Row(pt, 3, "Distance", () => { dist = Mathf.Clamp(dist - 1f, 12f, 60f); Save(); }, () => { dist = Mathf.Clamp(dist + 1f, 12f, 60f); Save(); });
            camText = UI.Text(pt, "", 20, UI.Ink, TextAnchor.MiddleLeft);
            UI.Place(camText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -304), new Vector2(520, 30));
            var driftB = UI.Button(pt, "Drift on/off", () => { drift = !drift; }, BtnStyle.Dark, 20);
            UI.Place(driftB.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -342), new Vector2(170, 54));
            var motB = UI.Button(pt, "", () => { Motion = (Motion + 1) % 3; ApplyMotion(); ShowMotion(); }, BtnStyle.Dark, 20);
            UI.Place(motB.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(376, -342), new Vector2(170, 54));
            motionText = motB.GetComponentInChildren<Text>(true);
            ShowMotion();
            var resetB = UI.Button(pt, "Reset view", () => { pitch = DefPitch; yaw = DefYaw; fov = DefFov; dist = DefDist; Save(); Relayout(); }, BtnStyle.Dark, 20);
            UI.Place(resetB.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(196, -342), new Vector2(170, 54));
            ShowCam();

            // the battle screen (step 4): turn order, party, commands, speed / auto / pause, enemy bars
            hud = new StageHud(root);
            hud.TopLeft = topLeft;
            hud.TargetScale = BattleStageLayout.Current.hudScale;
            hud.OnCommand = OnCommand;
            hud.OnUltimateTap = b => { if (b == acting) OnCommand(ActionKind.Ultimate); else if (AutoNow && AutoMode == 2) { hud.asked = hud.asked == b ? null : b; Haptics.Tick(); AudioManager.I.Sfx("click"); } };
            hud.OnPeek = k => peek = k;
            hud.OnCard = () => { if (finished || ended || teaching || paused) return false; paused = true; return true; };   // it goes on when the card closes (Update)
            hud.OnSpeed = () => { speedIdx = (speedIdx + 1) % Speeds.Length; hud.SetSpeed(Speeds[speedIdx]); };
            hud.OnAuto = () =>
            {
                if (teaching && !review && (practice || Tutorial.Active) && !(stepOn && step == Teach.Auto)) { GameRoot.I.Toast("Finish Tezca's lesson first"); return; }
                if (teaching) { EndLesson(); AutoMode = 1; } else AutoMode = (AutoMode + 1) % 3;
                hud.SetAuto(AutoNow ? AutoMode : 0);
                if (AutoNow && AutoMode == 2) GameRoot.I.Toast("Auto saves Ultimates. Tap a glowing portrait to use one.");
            };
            hud.OnPause = PauseMenu;
            bannerPlate = UI.Image(root, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.88f), UI.RoundedSmall, "MoveName"); bannerPlate.raycastTarget = false; UI.Trim(bannerPlate, UI.Gold);
            UI.Place(bannerPlate.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(400, 62)); bannerGroup = bannerPlate.gameObject.AddComponent<CanvasGroup>(); bannerGroup.blocksRaycasts = false;
            bannerText = UI.Text(bannerPlate.transform, "", 38, UI.GoldLight, TextAnchor.MiddleCenter, true);
            UI.Place(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 60)); bannerText.raycastTarget = false; bannerText.horizontalOverflow = HorizontalWrapMode.Overflow;
            bannerPlate.gameObject.SetActive(false);
            bannerText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            bannerText.color = new Color(1, 1, 1, 0);
            ShowWave();
        }

        void ShowMotion() { if (motionText != null) motionText.text = "Motion: " + MotionNames[Motion]; }


        void Banner(string s, Color c)
        {
            if (bannerText == null || string.IsNullOrEmpty(s)) return;
            bannerText.text = s; c.a = 1f; bannerText.color = c; bannerT = 1.4f; bannerPlate.gameObject.SetActive(true); bannerGroup.alpha = 1f;
            bannerPlate.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(bannerText.preferredWidth + 90f, 240f, 1100f), 62);
        }

        void Row(Transform parent, int i, string label, System.Action minus, System.Action plus)
        {
            float y = -20 - i * 70;
            var t = UI.Text(parent, label, 24, UI.Ink, TextAnchor.MiddleLeft);
            UI.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, y), new Vector2(180, 58));
            var m = UI.Button(parent, "-", () => minus(), BtnStyle.Dark, 30);
            UI.Place(m.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(210, y), new Vector2(110, 58));
            var p = UI.Button(parent, "+", () => plus(), BtnStyle.Dark, 30);
            UI.Place(p.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(340, y), new Vector2(110, 58));
        }

        void Save()
        {
            SetPref("pitch", pitch); SetPref("yaw", yaw); SetPref("fov", fov); SetPref("dist", dist);
            ShowCam();
        }

        void ShowCam()
        {
            if (camText != null) camText.text = "Tilt " + pitch.ToString("0") + "°   Turn " + yaw.ToString("0") + "°   Lens " + fov.ToString("0") + "°   Distance " + dist.ToString("0");
        }

        void ShowWave()
        {
            if (waveText != null && eng != null) waveText.text = (Real ? outcome.ShortLabel : "Stage " + stageData.id) + "\nWave " + (eng.wave + 1) + "/" + eng.WaveCount;
        }
    }
}
