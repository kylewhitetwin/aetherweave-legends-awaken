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
    /// button. Step 1 shows the stage, its light and the resting camera; nobody fights yet (moves, camera moves, the
    /// Ultimate sequence and the new UI are steps 2 to 4). The camera panel lets the owner tune the resting view; his
    /// values are kept on this device.
    /// </summary>
    public class BattleStageScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }

        // ---------- the resting camera (tunable; kept in PlayerPrefs) ----------
        const float DefPitch = 11f, DefYaw = -10f, DefFov = 30f, DefDist = 31f;
        static float Pref(string k, float d) { return PlayerPrefs.GetFloat("aw.stage." + k, d); }
        static void SetPref(string k, float v) { PlayerPrefs.SetFloat("aw.stage." + k, v); }
        float pitch, yaw, fov, dist;
        bool drift = true;
        static readonly Vector3 Target = new Vector3(0f, 1.4f, 0.8f);

        // ---------- fighters ----------
        const float ChibiH = 2.5f, EnemyH = 2.4f, BossScale = 1.45f;

        class Fig
        {
            public BattleUnit u;
            public Transform t;
            public Vector3 home;
            public float scale;
            // a chibi
            public ChibiActor actor;
            public Mesh mesh;
            public Material mat;
            public bool shader;
            public Vector2[] px, uv;
            public Vector3[] verts;
            // a flat sprite (enemies, and heroes without a chibi set)
            public bool flat;
            public bool mirror;   // a borrowed set drawn facing right, flipped to face the heroes
            public Color tint = Color.white;
        }

        readonly List<Fig> figs = new List<Fig>();
        static int[] chibiTris;

        GameObject world;
        Camera cam;
        CourtyardStage stage;
        BattleEngine eng;
        StageData stageData;
        RenderKit.SceneState renderState;
        ScriptableObject post;
        Light sceneLight; float sceneLightIntensity;
        Vector3 camPos; Quaternion camRot; float camFov, camNear, camFar; CameraClearFlags camClear; Color camBg; bool camOrtho;
        Text camText, waveText;
        float time;

        public override void Build()
        {
            pitch = Pref("pitch", DefPitch); yaw = Pref("yaw", DefYaw); fov = Pref("fov", DefFov); dist = Pref("dist", DefDist);
            var team = Game.TeamEntries();
            stageData = Game.DB.stages.Find(s => s != null && s.id == "1-3");
            if (stageData == null && Game.DB.stages.Count > 0) stageData = Game.DB.stages[Mathf.Min(2, Game.DB.stages.Count - 1)];
            if (stageData == null || team.Count == 0)
            {
                var t = UI.Text(root, stageData == null ? "No stages found." : "Put at least one hero in your team first (Heroes > Build Team).", 32, UI.Ink, TextAnchor.MiddleCenter);
                UI.Fill(t.rectTransform);
                BackButton();
                return;
            }
            eng = new BattleEngine(stageData, team, Game.DB.battle, 7, Game.Formation);
            eng.NextWave();   // the first wave's enemies
            GameRoot.I.SetBackdrop(false);   // the 3D world shows through
            BuildWorld();
            PlaceAll();
            BuildHud();
        }

        public override void OnClose()
        {
            if (post != null) Object.Destroy(post);
            if (world != null) { world.SetActive(false); Object.Destroy(world); }
            world = null;
            foreach (var f in figs) { if (f.mesh != null) Object.Destroy(f.mesh); if (f.mat != null) Object.Destroy(f.mat); }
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
            if (k == KeyCode.Escape) GameRoot.I.Navigate(ScreenId.Home);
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
            sceneLight = Object.FindFirstObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }

            int q = ProtoSettings.Quality;
            stage = CourtyardStage.Build(world.transform, q);
            cam.backgroundColor = stage.ClearColor;
            RenderKit.CameraFX(cam, Settings.BatterySaver ? 0 : q, false);
            if (RenderKit.Urp) RenderKit.SetAmbient(stage.AmbientSky, stage.AmbientEquator, stage.AmbientGround);
            else RenderSettings.ambientLight = stage.AmbientEquator;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = stage.FogColor; RenderSettings.fogStartDistance = stage.FogStart; RenderSettings.fogEndDistance = stage.FogEnd;
            post = RenderKit.PostFX(world.transform, stage.Grade, Settings.BatterySaver ? 0 : q);
            AddDepthBlur(post, q);
            PlaceCamera(0f);
        }

        /// <summary>The HD-2D blur on the far city and mountains (URP, Medium and High): a soft Gaussian depth of field
        /// that starts behind the temple. The near props stay sharp for now; a true tilt-shift comes with the camera work.</summary>
        static void AddDepthBlur(ScriptableObject profile, int quality)
        {
#if AW_URP
            var p = profile as UnityEngine.Rendering.VolumeProfile;
            if (p == null || quality < 1 || Settings.BatterySaver) return;
            var dof = p.Add<UnityEngine.Rendering.Universal.DepthOfField>(false);
            if (dof == null) return;
            dof.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(55f);
            dof.gaussianEnd.Override(180f);
            dof.gaussianMaxRadius.Override(quality >= 2 ? 1.2f : 0.8f);
            dof.highQualitySampling.Override(quality >= 2);
#endif
        }

        /// <summary>The resting view: side-on, turned a little toward the heroes, a long lens, and a slow drift.</summary>
        void PlaceCamera(float t)
        {
            if (cam == null) return;
            float dy = drift ? Mathf.Sin(t * 0.21f) * 0.6f : 0f;      // degrees of slow side-to-side drift
            float dx = drift ? Mathf.Sin(t * 0.13f + 1f) * 0.25f : 0f; // a little sideways travel, metres
            var rot = Quaternion.Euler(pitch, yaw + dy, 0f);
            var target = Target + new Vector3(dx, 0f, 0f);
            cam.fieldOfView = fov;
            cam.transform.rotation = rot;
            cam.transform.position = target - rot * Vector3.forward * dist;
        }

        // =====================================================================
        // fighters
        // =====================================================================

        void PlaceAll()
        {
            foreach (var f in figs) { if (f.t != null) Object.Destroy(f.t.gameObject); if (f.mesh != null) Object.Destroy(f.mesh); if (f.mat != null) Object.Destroy(f.mat); }
            figs.Clear();
            Lay(eng.heroes, true);
            Lay(eng.enemies, false);
        }

        /// <summary>
        /// Rows (doc, "Layout"): heroes on the left, the front row nearer the middle and the back row behind it; each
        /// row runs from the far side (higher on screen, a little further out) to the near side. Enemies mirror them;
        /// a boss stands alone in the middle of his side.
        /// </summary>
        void Lay(List<BattleUnit> side, bool heroes)
        {
            float sign = heroes ? -1f : 1f;
            bool rows = side.Exists(o => o.backRow) && side.Exists(o => !o.backRow);
            var front = rows ? side.FindAll(o => !o.backRow) : side;
            var back = rows ? side.FindAll(o => o.backRow) : new List<BattleUnit>();
            LayRow(front, sign, 3.2f, 0f);
            LayRow(back, sign, 5.9f, 0.7f);
        }

        void LayRow(List<BattleUnit> row, float sign, float baseX, float zShift)
        {
            int n = row.Count;
            for (int i = 0; i < n; i++)
            {
                var u = row[i];
                float z = n == 1 ? 0.4f : Mathf.Lerp(2.2f, -1.6f, i / (float)(n - 1));
                float x = sign * (baseX + z * 0.45f);   // the far end of a row sits a little further out
                if (u.isBoss) { x = sign * 4.9f; z = 0.8f; }
                Add(u, new Vector3(x, 0f, z + zShift));
            }
        }

        void Add(BattleUnit u, Vector3 pos)
        {
            var f = new Fig { u = u, home = pos, scale = u.isBoss ? BossScale : 1f };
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
            ChibiSet set;
            if (u.isHero) set = ChibiSet.ForHero(u.hero);
            else set = ChibiSet.ForEnemy(u.enemy, out f.mirror, out f.tint);   // enemy sets face left; a borrowed one is mirrored and tinted
            if (set != null) MakeChibi(f, set);
            else MakeFlat(f);
            figs.Add(f);
        }

        void MakeChibi(Fig f, ChibiSet set)
        {
            if (chibiTris == null) chibiTris = ChibiMesh.Triangles();
            int n = (ChibiMesh.Grid + 1) * (ChibiMesh.Grid + 1);
            f.actor = new ChibiActor(set);
            if (f.mirror) f.actor.mirrorMotion = true;   // he lunges and recoils toward the heroes
            f.px = new Vector2[n]; f.uv = new Vector2[n]; f.verts = new Vector3[n];
            f.mesh = new Mesh(); f.mesh.MarkDynamic();
            f.mesh.vertices = f.verts; f.mesh.uv = f.uv; f.mesh.triangles = chibiTris;
            f.t.gameObject.AddComponent<MeshFilter>().sharedMesh = f.mesh;
            var sh = Shader.Find("Aetherweave/ChibiSprite");
            f.shader = sh != null;
            f.mat = f.shader ? new Material(sh) : new Material(RenderKit.SpriteShader);
            f.mat.mainTexture = set.tex["idle"];
            f.mat.renderQueue = 3000;
            var mr = f.t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = f.mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Warm morning light on the sprites: a little gold on everyone, a touch darker toward the back.</summary>
        static readonly Color SpriteLight = new Color(1f, 0.95f, 0.86f);

        void StepFig(Fig f, float dt)
        {
            if (f.t == null) return;
            f.t.position = f.home;
            if (f.actor != null)
            {
                var a = f.actor;
                var c = a.Step(dt);
                var set = a.set;
                if (f.mat.mainTexture != set.tex[c.pose]) f.mat.mainTexture = set.tex[c.pose];
                ChibiMesh.Build(set, c.pose, c, a.HeadLag, f.px, f.uv);
                float k = ChibiH * f.scale / set.HeightPx;   // world units per canvas pixel
                float u = ChibiH * f.scale / 300f;           // world units per stage px (the actor's offsets)
                float ox = c.x * u, oy = c.y * u;
                float mx = f.mirror ? -1f : 1f;
                for (int i = 0; i < f.px.Length; i++) f.verts[i] = new Vector3(mx * (f.px[i].x * k + ox), -f.px[i].y * k + oy, 0f);
                f.mesh.vertices = f.verts; f.mesh.uv = f.uv;
                f.mesh.RecalculateBounds();
                f.mat.color = new Color(SpriteLight.r * f.tint.r, SpriteLight.g * f.tint.g, SpriteLight.b * f.tint.b, c.alpha);
                if (f.shader) { f.mat.SetColor("_Flash", new Color(c.fcol.r, c.fcol.g, c.fcol.b, c.flash)); f.mat.SetFloat("_Sat", c.sat); }
            }
            // face the camera (turning round the upright axis only, so they stand straight)
            var to = f.t.position - cam.transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.001f) f.t.rotation = Quaternion.LookRotation(to);
        }

        public override void Update()
        {
            if (world == null || cam == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            time += dt;
            PlaceCamera(time);
            if (stage != null) stage.Tick(time, dt, cam);
            foreach (var f in figs) StepFig(f, dt);
        }

        // =====================================================================
        // HUD: back, title, the camera panel
        // =====================================================================

        void BackButton()
        {
            var b = UI.Button(root, "Back", () => GameRoot.I.Navigate(ScreenId.Home), BtnStyle.Dark, 26);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(170, 76));
        }

        void BuildHud()
        {
            BackButton();
            var title = UI.Text(root, "Battle Stage (Beta)  ·  Temple courtyard  ·  step 1: the stage and the resting camera", 24, UI.Ink, TextAnchor.MiddleLeft);
            UI.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(214, -26), new Vector2(1200, 64));
            title.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.7f);

            // the camera panel, bottom left
            var panel = UI.Image(root, new Color(0.08f, 0.06f, 0.05f, 0.72f), UI.Rounded, "CameraPanel");
            UI.Place(panel.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 24), new Vector2(560, 404));
            var pt = panel.transform;
            Row(pt, 0, "Tilt", () => { pitch = Mathf.Clamp(pitch - 1f, 0f, 40f); Save(); }, () => { pitch = Mathf.Clamp(pitch + 1f, 0f, 40f); Save(); });
            Row(pt, 1, "Turn", () => { yaw = Mathf.Clamp(yaw - 2f, -40f, 40f); Save(); }, () => { yaw = Mathf.Clamp(yaw + 2f, -40f, 40f); Save(); });
            Row(pt, 2, "Lens", () => { fov = Mathf.Clamp(fov - 2f, 12f, 60f); Save(); }, () => { fov = Mathf.Clamp(fov + 2f, 12f, 60f); Save(); });
            Row(pt, 3, "Distance", () => { dist = Mathf.Clamp(dist - 1f, 12f, 60f); Save(); }, () => { dist = Mathf.Clamp(dist + 1f, 12f, 60f); Save(); });
            camText = UI.Text(pt, "", 20, UI.Ink, TextAnchor.MiddleLeft);
            UI.Place(camText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -304), new Vector2(520, 30));
            var driftB = UI.Button(pt, "Drift on/off", () => { drift = !drift; }, BtnStyle.Dark, 20);
            UI.Place(driftB.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -342), new Vector2(170, 54));
            var resetB = UI.Button(pt, "Reset view", () => { pitch = DefPitch; yaw = DefYaw; fov = DefFov; dist = DefDist; Save(); }, BtnStyle.Dark, 20);
            UI.Place(resetB.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(196, -342), new Vector2(170, 54));
            ShowCam();

            // bottom right: replay the entrance, the next wave
            var entB = UI.Button(root, "Replay entrance", () => { foreach (var f in figs) if (f.actor != null) f.actor.Play("entrance"); }, BtnStyle.Dark, 22);
            UI.Place(entB.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(280, 72));
            var waveB = UI.Button(root, "Next wave", NextWave, BtnStyle.Dark, 22);
            UI.Place(waveB.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 108), new Vector2(280, 72));
            waveText = UI.Text(root, "", 20, UI.Ink, TextAnchor.MiddleRight);
            UI.Place(waveText.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 188), new Vector2(420, 32));
            waveText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.7f);
            ShowWave();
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

        void NextWave()
        {
            if (eng == null) return;
            if (!eng.HasNextWave)
            {
                // back to the first wave: a fresh engine (the same team and stage)
                eng = new BattleEngine(stageData, Game.TeamEntries(), Game.DB.battle, 7, Game.Formation);
            }
            eng.NextWave();
            PlaceAll();
            ShowWave();
        }

        void ShowWave()
        {
            if (waveText != null && eng != null) waveText.text = "Stage " + stageData.id + ", wave " + (eng.wave + 1) + " of " + eng.WaveCount;
        }
    }
}
