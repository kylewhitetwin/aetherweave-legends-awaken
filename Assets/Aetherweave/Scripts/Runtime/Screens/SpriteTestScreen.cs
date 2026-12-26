using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>One pose of a battle sprite set (Resources/BattleSprites/&lt;set&gt;/set.json). Canvas pixels, y down.</summary>
    [Serializable]
    public class SpritePoseJson
    {
        public string id;
        public float[] anchor;   // where the feet touch the ground (x, y)
        public float[] bbox;     // x0, y0, x1, y1 of the drawn pixels
        public float[] neck;     // head pivot; empty = the head doesn't bob (lying poses)
        public float[] claws;    // x, y pairs the claw embers rise from
        public bool lying;
    }

    [Serializable]
    public class SpriteSetJson
    {
        public string name, hero;
        public string kind = "poses";   // drawn key poses that swap at the big moments
        public string fx = "embers";    // what rises from the hands: "embers" (fire claws), "sparkle" (gold, e.g. cards) or "clover" (green luck); ultfx "jadeflower" is Pip's
        public bool ranged;             // attacks from where he stands (a lunge and a throw) instead of dashing in
        public string ultfx = "none";   // what the game draws for the Ultimate: "cardring" (orbiting cards), "sunburst", "clover" or "none"
        public int canvas = 1024;
        public float heightPx = 900, heightM = 1.4f;
        public string facing = "right"; // which way the art faces: heroes "right", enemies "left" (the game mirrors his motion, not the picture)
        public SpritePoseJson[] poses;
    }

    /// <summary>
    /// Battle Sprite Test (owner, 22 Dec: "make a unity test screen", chibi direction): one sprite set in a small 3D
    /// temple courtyard against a dummy. The drawn key poses swap at the big moments; between swaps the sprite mesh
    /// bends (squash and stretch, lean, the head bobbing a beat behind the body on a spring) and the hit layer goes on
    /// top (wind-up, smear dash, hit-stop, shake, flashes, damage numbers, embers, dust). Battle logic and card data
    /// aren't touched. Opened from Aetherweave > Labs > Battle Sprite Test; a new set is just a new folder.
    /// </summary>
    public class SpriteTestScreen : GameScreen
    {
        public const string Folder = "BattleSprites";
        public override bool ShowTopBar { get { return false; } }
        public override MusicTrack Music { get { return MusicTrack.Battle; } }

        readonly string setId;
        SpriteSetJson set;
        readonly Dictionary<string, SpritePoseJson> poses = new Dictionary<string, SpritePoseJson>();
        readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();

        // the courtyard: Tezca stands at home, the dummy across the medallion. Choreography is in "stage pixels"
        // (the units of the preview video, where he is ~300 px tall); U turns them into metres.
        const float HomeX = 380f, FoeX = 930f, U = 1.4f / 300f;
        float K;   // metres per canvas pixel

        public SpriteTestScreen(string setId) { this.setId = string.IsNullOrEmpty(setId) ? "tezca_chibi" : setId; }

        // ---- scene objects
        GameObject world;
        Camera cam; Vector3 camPos; Quaternion camRot; float camFov, camNear, camFar; bool camOrtho; CameraClearFlags camClear; Color camBg;
        Light sceneLight; float sceneLightIntensity;
        Transform hero, foe, heroShadow, foeShadow;
        Mesh heroMesh; Material heroMat; bool fxShader;
        readonly List<Mesh> ghostMeshes = new List<Mesh>(); readonly List<MeshRenderer> ghostMr = new List<MeshRenderer>(); readonly List<Material> ghostMat = new List<Material>();
        readonly List<Transform> ghostT = new List<Transform>();
        Material foeMat, foeFlashMat; Transform foeFlash;
        FxBatch fxBack, fxFront, fxRings, fxStars, cardsBack, cardsFront;
        const int Grid = 14;

        // ---- UI
        Text label, setLabel, speedLabel; Image flashImg;
        readonly List<Popup> popups = new List<Popup>();
        class Popup { public Text t; public Vector3 at; public float t0; public bool crit; public Text critText; }

        // ---- playback
        float clock;              // real seconds since the screen opened (scaled by speed)
        float playStart = -99f, playFrom, playTo = -1f;
        float speed = 1f;
        readonly HashSet<string> fired = new HashSet<string>();
        readonly List<Vector2> hitstops = new List<Vector2>();   // (start, length) in play time
        float springA, springV, prevX; bool havePrev;
        float shake, punch, screenFlash, foeHitTau = -9f, foeJabTau = -9f;
        readonly List<Vector3[]> ghostPoses = new List<Vector3[]>(); readonly List<string> ghostIds = new List<string>(); readonly List<Vector3> ghostXf = new List<Vector3>();
        readonly List<Particle> parts = new List<Particle>();
        readonly List<Ring> rings = new List<Ring>();
        System.Random rng = new System.Random(3);

        // ---- the clips, in "Play all" order. A clip whose own pose is missing from the set is left out, and a
        // missing in-between pose (recover, skill_windup) falls back to a near one, so a 7-pose set still plays.
        class Clip { public string id, label, button; public float start, len; }
        readonly List<Clip> clips = new List<Clip>();
        float End { get { return clips.Count == 0 ? 0f : clips[clips.Count - 1].start + clips[clips.Count - 1].len; } }
        const float IMPACT_MELEE = 0.38f, IMPACT_RANGED = 0.47f;
        float ImpactOff { get { return set.ranged ? IMPACT_RANGED : IMPACT_MELEE; } }

        void BuildClips()
        {
            clips.Clear(); float t = 0f;
            Action<string, string, string, float, bool> add = (id, lab, btn, len, on) => { if (!on) return; clips.Add(new Clip { id = id, label = lab, button = btn, start = t, len = len }); t += len; };
            add("entrance", "ENTRANCE", "Entrance", 1.5f, Has("entrance"));
            add("idle", "IDLE", "Idle", 1.6f, true);
            add("attack", "ATTACK", "Attack", 1.6f, true);
            add("hurt", "HURT", "Hurt", 1.1f, true);
            add("guard", "GUARD", "Guard", 1.2f, Has("guard"));
            add("dodge", "DODGE", "Dodge", 1.1f, Has("dodge"));
            add("cheer", "CHEER", "Cheer", 1.6f, Has("cheer"));
            add("skill", "SKILL", "Skill", 2.3f, true);
            add("ultimate", "ULTIMATE", "Ultimate", 2.8f, Has("ultimate"));
            add("stunned", "STUNNED", "Stunned", 1.9f, Has("stunned"));
            add("lowhp", "LOW HP", "Low HP", 1.9f, Has("idle_low"));
            add("downed", "DOWNED", "Downed", 2.0f, true);
            add("reset", "RESET", null, 0.7f, true);
            add("victory", "VICTORY", "Victory", 2.8f, true);
        }
        Clip ClipAt(float tau) { foreach (var c in clips) if (tau >= c.start && tau < c.start + c.len) return c; return null; }
        Clip Get(string id) { foreach (var c in clips) if (c.id == id) return c; return null; }
        float S(string id) { var c = Get(id); return c == null ? float.MaxValue / 4 : c.start; }   // a missing clip's events never fire
        bool Has(string pose) { return poses.ContainsKey(pose); }
        Color FxCol { get { return set.fx == "sparkle" ? UI.GoldBright : set.fx == "clover" ? UI.JadeBright : set.fx == "water" ? UI.Aether : set.fx == "arcane" ? UI.Amethyst : UI.Ember; } }
        /// <summary>The first of these poses the set has (idle as the last resort).</summary>
        string P(params string[] ids) { foreach (var id in ids) if (poses.ContainsKey(id)) return id; return "idle"; }

        public override void Build()
        {
            var ta = Resources.Load<TextAsset>(Folder + "/" + setId + "/set");
            if (ta == null) { Missing("No sprite set at Resources/" + Folder + "/" + setId + "/set.json"); return; }
            set = JsonUtility.FromJson<SpriteSetJson>(ta.text);
            if (set == null || set.poses == null || set.poses.Length == 0) { Missing("set.json has no poses"); return; }
            K = set.heightM / Mathf.Max(1f, set.heightPx);
            foreach (var p in set.poses)
            {
                poses[p.id] = p;
                var t = Resources.Load<Texture2D>(Folder + "/" + setId + "/" + p.id);
                if (t != null) { t.wrapMode = TextureWrapMode.Clamp; tex[p.id] = t; }
            }
            foreach (var id in new List<string>(poses.Keys)) if (!tex.ContainsKey(id)) poses.Remove(id);   // a pose without its picture is skipped
            if (!poses.ContainsKey("idle")) { Missing("set.json needs an \"idle\" pose with its idle.png"); return; }
            BuildClips();
            GameRoot.I.SetBackdrop(false);
            BuildWorld();
            BuildUi();
        }

        void Missing(string why)
        {
            var t = UI.Text(root, why + "\n\nPut the pose PNGs and set.json in Assets/Aetherweave/Resources/" + Folder + "/" + setId + "/.", 30, UI.Ink, TextAnchor.MiddleCenter);
            UI.Fill(t.rectTransform, 160, 160, 160, 160);
            var b = UI.Button(root, "Back", () => GameRoot.I.Navigate(ScreenId.Home), BtnStyle.Dark);
            UI.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 40), new Vector2(220, 80));
        }

        public override void OnClose()
        {
            if (world != null) { world.SetActive(false); UnityEngine.Object.Destroy(world); }
            world = null;
            if (cam != null)
            {
                cam.transform.position = camPos; cam.transform.rotation = camRot; cam.fieldOfView = camFov;
                cam.nearClipPlane = camNear; cam.farClipPlane = camFar; cam.orthographic = camOrtho; cam.clearFlags = camClear; cam.backgroundColor = camBg;
            }
            if (sceneLight != null) sceneLight.intensity = sceneLightIntensity;
            if (GameRoot.I != null) GameRoot.I.SetBackdrop(true);
        }

        public override void OnKey(KeyCode k) { if (k == KeyCode.Escape) GameRoot.I.Navigate(ScreenId.Home); }

        // =====================================================================
        // world
        // =====================================================================

        static readonly Vector3 HomePos = new Vector3(-1.28f, 0f, 0f);
        Vector3 FoeHome { get { return HomePos + new Vector3((FoeX - HomeX) * U, 0f, 0f); } }

        void BuildWorld()
        {
            world = new GameObject("SpriteTest3D");
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Sprite Test Camera"); cg.transform.SetParent(world.transform, false); cam = cg.AddComponent<Camera>(); }
            camPos = cam.transform.position; camRot = cam.transform.rotation; camFov = cam.fieldOfView; camNear = cam.nearClipPlane; camFar = cam.farClipPlane;
            camOrtho = cam.orthographic; camClear = cam.clearFlags; camBg = cam.backgroundColor;
            cam.orthographic = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = UI.Obsidian;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f;
            sceneLight = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }

            // floor: plaza stone, tiled, with the sun medallion between the fighters
            var stone = Resources.Load<Texture2D>("Textures/Lodge3D/tex_plaza_stone");
            if (stone != null) stone.wrapMode = TextureWrapMode.Repeat;
            Quad("Floor", RenderKit.Unlit(stone, Color.Lerp(Color.white, UI.Sandstone, 0.25f), 1000), new Vector3(0, 0, 2f), new Vector2(18f, 12f), Quaternion.Euler(90, 0, 0), new Vector2(6f, 4f));
            var med = Resources.Load<Texture2D>("Textures/Lodge3D/tex_plaza_medallion");
            var disc = Disc(48); var mgo = Piece("Medallion", disc, RenderKit.Unlit(med, Color.white, 1001));
            mgo.transform.localPosition = new Vector3(0.05f, 0.003f, 0.35f); mgo.transform.localRotation = Quaternion.Euler(90, 0, 0); mgo.transform.localScale = Vector3.one * 2.6f;
            // back wall: the Sun Temple's carved dark stone with a fret band along the top and the base
            var wall = Resources.Load<Texture2D>("Textures/Lodge3D/tex_temple_stone_dark");
            if (wall != null) wall.wrapMode = TextureWrapMode.Repeat;
            Quad("Wall", RenderKit.Unlit(wall, Color.Lerp(Color.white, UI.SandstoneDark, 0.2f), 1000), new Vector3(0, 2.2f, 4.2f), new Vector2(18f, 4.4f), Quaternion.identity, new Vector2(7f, 1.7f));
            var fret = Resources.Load<Texture2D>("Textures/Lodge3D/tex_fret_trim");
            if (fret != null) fret.wrapMode = TextureWrapMode.Repeat;
            Quad("FretTop", RenderKit.Unlit(fret, Color.white, 1002), new Vector3(0, 3.7f, 4.19f), new Vector2(18f, 0.5f), Quaternion.identity, new Vector2(11f, 1f), new Vector2(0f, 0.3f), 0.5f);
            Quad("FretBase", RenderKit.Unlit(fret, Color.white, 1002), new Vector3(0, 0.3f, 4.19f), new Vector2(18f, 0.5f), Quaternion.identity, new Vector2(11f, 1f), new Vector2(0f, 0.3f), 0.5f);

            // shadows (soft ovals on the ground)
            var shadowTex = SoftDisc(64);
            heroShadow = Quad("HeroShadow", RenderKit.Unlit(shadowTex, new Color(0, 0, 0, 0.55f), 2990), HomePos + Vector3.up * 0.006f, new Vector2(1f, 1f), Quaternion.Euler(90, 0, 0), Vector2.one).transform;
            foeShadow = Quad("FoeShadow", RenderKit.Unlit(shadowTex, new Color(0, 0, 0, 0.45f), 2990), FoeHome + Vector3.up * 0.006f, new Vector2(1f, 1f), Quaternion.Euler(90, 0, 0), Vector2.one).transform;

            // the dummy: a plain chibi silhouette, no design
            var dt = DummyTexture(false); var dw = DummyTexture(true);
            foeMat = RenderKit.Unlit(dt, Color.white, 3000);
            foe = Quad("Dummy", foeMat, FoeHome, new Vector2(0.86f, 1.29f), Quaternion.identity, Vector2.one, Vector2.zero, 0f, new Vector2(0.5f, 0f)).transform;
            foeFlashMat = RenderKit.Unlit(dw, new Color(1, 1, 1, 0), 3001);
            foeFlash = Quad("DummyFlash", foeFlashMat, FoeHome, new Vector2(0.86f, 1.29f), Quaternion.identity, Vector2.one, Vector2.zero, 0f, new Vector2(0.5f, 0f)).transform;
            foeFlash.SetParent(foe, true);

            // the hero: a bendable mesh drawn with the chibi shader (hit flash and grey-out in the shader), and three
            // ghosts for the dash smear (the same shader as plain silhouettes)
            heroMat = SpriteMat(tex["idle"], 3003);
            hero = new GameObject("Hero").transform; hero.SetParent(world.transform, false); hero.localPosition = HomePos;
            heroMesh = NewGridMesh(); var hgo = Piece("Sprite", heroMesh, heroMat); hgo.transform.SetParent(hero, false);
            for (int i = 0; i < 3; i++)
            {
                var m = NewGridMesh(); var mat = SpriteMat(null, 3002); if (fxShader) mat.SetFloat("_Silhouette", 1f);
                var g = Piece("Ghost" + i, m, mat); ghostMeshes.Add(m); ghostMr.Add(g.GetComponent<MeshRenderer>()); ghostMat.Add(mat); ghostT.Add(g.transform);
                g.SetActive(false);
            }

            fxBack = new FxBatch(world.transform, UI.Soft != null ? UI.Soft.texture : SoftDisc(64), 2995);
            fxFront = new FxBatch(world.transform, UI.Soft != null ? UI.Soft.texture : SoftDisc(64), 3010);
            fxRings = new FxBatch(world.transform, UI.Ring != null ? UI.Ring.texture : SoftDisc(64), 3011);
            fxStars = new FxBatch(world.transform, UI.Star != null ? UI.Star.texture : SoftDisc(64), 3012);
            var card = CardTexture();
            cardsBack = new FxBatch(world.transform, card, 2996); cardsFront = new FxBatch(world.transform, card, 3009);
            PoseMesh("idle", heroMesh);
        }

        Material SpriteMat(Texture t, int queue)
        {
            var sh = Shader.Find("Aetherweave/ChibiSprite");
            fxShader = sh != null;
            if (!fxShader) return RenderKit.Unlit(t, Color.white, queue);   // no shader: plain sprites, no flash or grey
            var m = new Material(sh); m.color = Color.white; if (t != null) m.mainTexture = t; m.renderQueue = queue;
            m.SetColor("_Flash", new Color(1, 1, 1, 0)); m.SetFloat("_Sat", 1f);
            return m;
        }

        /// <summary>A playing card for the Ultimate's card ring: dark back, gold border, a red diamond (UIKit colours).</summary>
        static Texture2D CardTexture()
        {
            const int w = 64, h = 96;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); var px = new Color32[w * h];
            Color back = Color.Lerp(UI.Obsidian, UI.Amethyst, 0.25f), gold = UI.GoldBright, red = UI.Red;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = RoundRect(x + 0.5f, y + 0.5f, 1, 1, w - 1, h - 1, 7);
                    float a = Mathf.Clamp01(0.5f - d);
                    Color c = d > -5f ? gold : back;
                    if (d < -9f && d > -11f) c = Color.Lerp(back, gold, 0.6f);
                    float dm = Mathf.Abs(x + 0.5f - w / 2f) / 14f + Mathf.Abs(y + 0.5f - h / 2f) / 20f;
                    if (dm < 1f) c = dm > 0.75f ? gold : red;
                    px[y * w + x] = new Color(c.r, c.g, c.b, a);
                }
            t.SetPixels32(px); t.Apply(); t.wrapMode = TextureWrapMode.Clamp; return t;
        }

        GameObject Piece(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(world.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>A quad of size (w, h) metres; tiling repeats the texture; uvStart/vSpan crop a strip; pivot is the
        /// quad's own origin (0.5, 0.5 = centre, 0.5, 0 = bottom middle).</summary>
        GameObject Quad(string name, Material mat, Vector3 pos, Vector2 size, Quaternion rot, Vector2 tiling, Vector2 uvStart = default(Vector2), float vSpan = 0f, Vector2? pivot = null)
        {
            var pv = pivot ?? new Vector2(0.5f, 0.5f);
            float vs = vSpan > 0 ? vSpan : tiling.y;
            var m = new Mesh();
            float x0 = -pv.x * size.x, x1 = (1 - pv.x) * size.x, y0 = -pv.y * size.y, y1 = (1 - pv.y) * size.y;
            m.vertices = new[] { new Vector3(x0, y0, 0), new Vector3(x0, y1, 0), new Vector3(x1, y1, 0), new Vector3(x1, y0, 0) };
            m.uv = new[] { new Vector2(uvStart.x, uvStart.y), new Vector2(uvStart.x, uvStart.y + vs), new Vector2(uvStart.x + tiling.x, uvStart.y + vs), new Vector2(uvStart.x + tiling.x, uvStart.y) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            var go = Piece(name, m, mat);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            return go;
        }

        static Mesh Disc(int seg)
        {
            var v = new Vector3[seg + 1]; var uv = new Vector2[seg + 1]; var tri = new int[seg * 3];
            v[0] = Vector3.zero; uv[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                v[i + 1] = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0);
                uv[i + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.49f, 0.5f + Mathf.Sin(a) * 0.49f);
                tri[i * 3] = 0; tri[i * 3 + 1] = 1 + (i + 1) % seg; tri[i * 3 + 2] = 1 + i;
            }
            var m = new Mesh(); m.vertices = v; m.uv = uv; m.triangles = tri; m.RecalculateBounds(); return m;
        }

        static Texture2D SoftDisc(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt(Sq((x + 0.5f) / n - 0.5f) + Sq((y + 0.5f) / n - 0.5f)) * 2f;
                    float a = Mathf.Clamp01(1f - d); a = a * a * (3 - 2 * a);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(); t.wrapMode = TextureWrapMode.Clamp; return t;
        }

        static float Sq(float v) { return v * v; }

        /// <summary>A plain chibi silhouette (big head, ears, short body): the test opponent. white = the flash copy.</summary>
        static Texture2D DummyTexture(bool white)
        {
            const int w = 200, h = 300;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); var px = new Color32[w * h];
            Color body = white ? Color.white : Color.Lerp(UI.Obsidian, UI.Disabled, 0.55f);
            Color rim = white ? Color.white : Color.Lerp(body, UI.Sandstone, 0.35f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fy = h - 1 - y;   // drawn top-down, stored bottom-up
                    float d = DummySdf(x, fy);
                    float a = Mathf.Clamp01(0.5f - d);
                    var c = d > -3f ? rim : body;
                    px[y * w + x] = new Color(c.r, c.g, c.b, a);
                }
            t.SetPixels32(px); t.Apply(); t.wrapMode = TextureWrapMode.Clamp; return t;
        }

        static float DummySdf(float x, float y)
        {
            float d = Circle(x, y, 100, 57, 47);
            d = Mathf.Min(d, Tri(x, y, 60, 40, 56, 0, 88, 20)); d = Mathf.Min(d, Tri(x, y, 140, 40, 144, 0, 112, 20));
            d = Mathf.Min(d, RoundRect(x, y, 64, 100, 136, 200, 30)); d = Mathf.Min(d, RoundRect(x, y, 40, 112, 64, 180, 12)); d = Mathf.Min(d, RoundRect(x, y, 136, 112, 160, 180, 12));
            d = Mathf.Min(d, RoundRect(x, y, 70, 192, 98, 292, 13)); d = Mathf.Min(d, RoundRect(x, y, 102, 192, 130, 292, 13));
            return d;
        }
        static float Circle(float x, float y, float cx, float cy, float r) { return Mathf.Sqrt(Sq(x - cx) + Sq(y - cy)) - r; }
        static float RoundRect(float x, float y, float x0, float y0, float x1, float y1, float r)
        {
            float cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, hx = (x1 - x0) / 2 - r, hy = (y1 - y0) / 2 - r;
            float qx = Mathf.Abs(x - cx) - hx, qy = Mathf.Abs(y - cy) - hy;
            return Mathf.Sqrt(Sq(Mathf.Max(qx, 0)) + Sq(Mathf.Max(qy, 0))) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }
        static float Tri(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float s1 = (bx - ax) * (y - ay) - (by - ay) * (x - ax), s2 = (cx - bx) * (y - by) - (cy - by) * (x - bx), s3 = (ax - cx) * (y - cy) - (ay - cy) * (x - cx);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -1f : 1f;
        }

        // =====================================================================
        // the bendable sprite mesh
        // =====================================================================

        static Mesh NewGridMesh()
        {
            var m = new Mesh(); m.MarkDynamic();
            int n = Grid + 1; var v = new Vector3[n * n]; var tri = new int[Grid * Grid * 6]; int k = 0;
            for (int j = 0; j < Grid; j++)
                for (int i = 0; i < Grid; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                    tri[k++] = a; tri[k++] = c; tri[k++] = d; tri[k++] = a; tri[k++] = d; tri[k++] = b;
                }
            m.vertices = v; m.uv = new Vector2[n * n]; m.triangles = tri; return m;
        }

        // canvas pixel of each grid vertex for the pose on a mesh (uv follow the pose's box)
        readonly Dictionary<Mesh, Vector2[]> meshPx = new Dictionary<Mesh, Vector2[]>();

        void PoseMesh(string id, Mesh m)
        {
            var p = poses[id]; int n = Grid + 1; var px = new Vector2[n * n]; var uv = new Vector2[n * n];
            float c = set.canvas;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = Mathf.Lerp(p.bbox[0], p.bbox[2], i / (float)Grid), y = Mathf.Lerp(p.bbox[1], p.bbox[3], j / (float)Grid);
                    px[j * n + i] = new Vector2(x, y); uv[j * n + i] = new Vector2(x / c, 1f - y / c);
                }
            meshPx[m] = px; m.uv = uv;
        }

        /// <summary>A 2D affine map in canvas pixels (y down): x' = a x + b y + c, y' = d x + e y + f.</summary>
        struct Aff
        {
            public float a, b, c, d, e, f;
            public static Aff Make(float tx, float ty, float rotDeg, float sx, float sy)
            {
                float cs = Mathf.Cos(rotDeg * Mathf.Deg2Rad), sn = Mathf.Sin(rotDeg * Mathf.Deg2Rad);
                return new Aff { a = cs * sx, b = -sn * sy, c = tx, d = sn * sx, e = cs * sy, f = ty };
            }
            public static Aff operator *(Aff p, Aff q)
            {
                return new Aff { a = p.a * q.a + p.b * q.d, b = p.a * q.b + p.b * q.e, c = p.a * q.c + p.b * q.f + p.c, d = p.d * q.a + p.e * q.d, e = p.d * q.b + p.e * q.e, f = p.d * q.c + p.e * q.f + p.f };
            }
            public Vector2 Apply(Vector2 v) { return new Vector2(a * v.x + b * v.y + c, d * v.x + e * v.y + f); }
        }

        /// <summary>Vertices for a pose: the body map everywhere, blending into the head map above the neck.</summary>
        void Deform(Mesh m, string id, Aff body, Aff? head)
        {
            var p = poses[id]; var px = meshPx[m]; var v = new Vector3[px.Length];
            float band = 0.055f * set.canvas;
            for (int i = 0; i < px.Length; i++)
            {
                var q = body.Apply(px[i]);
                if (head.HasValue && p.neck != null && p.neck.Length == 2)
                {
                    float u = Mathf.Clamp01((p.neck[1] + band - px[i].y) / (2 * band)); u = u * u * (3 - 2 * u);
                    q = Vector2.Lerp(q, head.Value.Apply(px[i]), u);
                }
                v[i] = new Vector3(q.x * K, -q.y * K, 0f);
            }
            m.vertices = v; m.RecalculateBounds();
        }

        // =====================================================================
        // choreography (the same timings as the preview video)
        // =====================================================================

        struct Pose
        {
            public string pose, label; public float x, y, sx, sy, lean, hr, hy, sat, alpha, flash; public Color fcol;
        }

        static float SS(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        static float EOut(float u) { u = Mathf.Clamp01(u); return 1 - (1 - u) * (1 - u) * (1 - u); }
        static float EIn(float u) { u = Mathf.Clamp01(u); return u * u * u; }
        static float L(float a, float b, float u) { return a + (b - a) * u; }

        Pose Choreo(float tau, float idleT)
        {
            var c = new Pose { pose = "idle", sx = 1, sy = 1, sat = 1, alpha = 1, fcol = Color.white, label = "IDLE" };
            var clip = tau >= 0 ? ClipAt(tau) : null;
            bool low = clip != null && clip.id == "lowhp";
            float per = low ? 0.95f : 1.6f, amp = low ? 1.7f : 1f;   // low HP: quicker, heavier breathing
            float ph = 2 * Mathf.PI * idleT / per;
            float bx = 1 - 0.012f * amp * Mathf.Sin(ph), by = 1 + 0.028f * amp * Mathf.Sin(ph);
            c.sx = bx; c.sy = by; c.hr = 2.2f * amp * Mathf.Sin(ph - 0.9f); c.lean = 1.2f * Mathf.Sin(ph * 0.5f);
            c.hy = -10f * amp * Mathf.Sin(ph - 0.7f);   // canvas px
            if (clip == null) return Done(c);
            float u = tau - clip.start; c.label = clip.label;
            float dash = set.ranged ? 70f : FoeX - HomeX - 175f;
            float hop = set.ranged ? 40f : 95f;
            string rec = P("recover", "idle");
            switch (clip.id)
            {
                case "entrance":
                    if (u < 0.6f) { c.pose = "entrance"; float k = u / 0.6f; c.x = L(-300, 0, EOut(k)); c.y = -170 * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * 0.5f + 0.5f)); c.sx = 0.92f; c.sy = 1.1f; c.lean = L(8, 0, k); c.hr = -4; c.hy = 0; }
                    else if (u < 0.95f) { c.pose = rec; float k = (u - 0.6f) / 0.35f; float land = Mathf.Exp(-k * 5) * Mathf.Cos(k * 14); c.sx = 1 + 0.16f * land; c.sy = 1 - 0.18f * land; c.hy = 14 * (1 - k); }
                    break;
                case "attack":
                    if (u < 0.26f) { c.pose = "windup"; float k = EOut(u / 0.18f); c.sx = L(1, 1.1f, k); c.sy = L(1, 0.88f, k); c.lean = L(0, -7, k); c.x = L(0, -22, k); c.hr = -4 * k; c.hy = 12 * k; }
                    else if (u < 0.38f) { c.pose = u < 0.33f ? "windup" : "strike"; float k = EIn((u - 0.26f) / 0.12f); c.x = L(-22, dash, k); c.sx = 1.28f; c.sy = 0.82f; c.lean = 10; c.hr = 6; }
                    else if (u < 0.72f) { c.pose = "strike"; float k = (u - 0.38f) / 0.34f; c.x = dash + 22 * EOut(k); c.sx = L(0.9f, 1, EOut(k * 2)); c.sy = L(1.12f, 1, EOut(k * 2)); c.lean = L(8, 3, k); c.hr = L(5, 0, k); c.hy = 0; }
                    else if (u < 1.1f) { c.pose = u < 1.02f ? P("recover", "windup") : rec; float k = (u - 0.72f) / 0.38f; c.x = L(dash + 22, 0, SS(k)); c.y = -hop * Mathf.Sin(Mathf.PI * k); if (k < 0.5f) { c.sx = 0.9f; c.sy = 1.12f; } else { c.sx = 1; c.sy = 1; } c.lean = L(-6, 0, k); c.hr = -3; c.hy = 0; }
                    else if (u < 1.35f) { c.pose = rec; float k = (u - 1.1f) / 0.25f; c.sx = L(1.14f, bx, EOut(k)); c.sy = L(0.86f, by, EOut(k)); }
                    break;
                case "hurt":
                    if (u < 0.5f)
                    {
                        c.pose = "hurt"; float k = u / 0.5f;
                        c.x = -85 * EOut(Mathf.Min(1, u / 0.14f)) * (1 - SS((u - 0.14f) / 0.36f)); c.lean = -9 * (1 - SS(k)); c.hr = -8 * (1 - SS(k)); c.hy = 0;
                        c.sx = L(0.88f, 1, EOut(k)); c.sy = L(1.1f, 1, EOut(k)); c.flash = Mathf.Max(0, 1 - u / 0.16f) * 0.5f; c.fcol = UI.Red;
                    }
                    else if (u < 0.85f) { c.pose = rec; float k = (u - 0.5f) / 0.35f; c.sx = L(1.08f, bx, EOut(k)); c.sy = L(0.92f, by, EOut(k)); c.hy = 8 * (1 - k); }
                    break;
                case "guard":
                    if (u < 0.12f) { float k = EOut(u / 0.12f); c.sx = L(1, 1.06f, k); c.sy = L(1, 0.94f, k); }
                    else if (u < 0.75f)
                    {
                        c.pose = "guard"; float k = u - 0.2f;
                        c.x = k < 0 ? 0 : -34 * EOut(Mathf.Min(1, k / 0.08f)) * (1 - SS((k - 0.1f) / 0.4f));
                        float sq = k < 0 ? 0 : Mathf.Exp(-k * 10) * Mathf.Cos(k * 30);
                        c.sx = 1 + 0.1f * sq; c.sy = 1 - 0.1f * sq; c.lean = k < 0 ? 0 : -4 * (1 - SS(k / 0.4f)); c.hr = 0; c.hy = 0;
                        if (k >= 0 && k < 0.1f) { c.flash = 0.35f * (1 - k / 0.1f); c.fcol = UI.Parchment; }
                    }
                    else if (u < 1.0f) { c.pose = rec; float k = (u - 0.75f) / 0.25f; c.sx = L(1.06f, bx, EOut(k)); c.sy = L(0.94f, by, EOut(k)); }
                    break;
                case "dodge":
                    if (u < 0.1f) { float k = EOut(u / 0.1f); c.sx = L(1, 1.08f, k); c.sy = L(1, 0.92f, k); }
                    else if (u < 0.62f) { c.pose = "dodge"; float k = (u - 0.1f) / 0.52f; c.x = -110 * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * 1.6f) * 0.5f) * (1 - SS((k - 0.55f) / 0.45f)); c.y = -46 * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * 1.8f)); c.lean = -10 * (1 - SS(k)); c.sx = 0.94f; c.sy = 1.06f; c.hr = -5 * (1 - k); c.hy = 0; }
                    else if (u < 0.9f) { c.pose = rec; float k = (u - 0.62f) / 0.28f; c.sx = L(1.1f, bx, EOut(k)); c.sy = L(0.9f, by, EOut(k)); }
                    break;
                case "cheer":
                    if (u < 0.14f) { float k = EOut(u / 0.14f); c.sx = L(1, 1.1f, k); c.sy = L(1, 0.88f, k); c.hy = 12 * k; }
                    else if (u < 1.25f) { c.pose = "cheer"; float k = u - 0.14f; float pop = Mathf.Exp(-k * 8) * Mathf.Cos(k * 24); c.sx = 1 - 0.1f * pop; c.sy = 1 + 0.14f * pop; c.y = -26 * Mathf.Sin(Mathf.PI * Mathf.Min(1, k / 0.35f)); c.hr = 3 * Mathf.Sin(k * 7); c.hy = -6 * Mathf.Abs(Mathf.Sin(k * 7)); c.lean = 0; }
                    else { c.pose = rec; float k = (u - 1.25f) / 0.35f; c.sx = L(1.06f, bx, EOut(k)); c.sy = L(0.94f, by, EOut(k)); }
                    break;
                case "skill":
                case "ultimate":
                    {
                        bool ult = clip.id == "ultimate";
                        float wind = ult ? 0.55f : 0.4f, peakEnd = ult ? 2.2f : 1.9f;
                        if (u < wind)
                        {
                            float k = EOut(u / wind);
                            if (Has("skill_windup")) { c.pose = "skill_windup"; c.sx = L(1, 1.06f, k); c.sy = L(1, 0.92f, k); c.hy = 6 * k; c.x = ult ? 4 * Mathf.Sin(u * 70) * k : 0; }
                            else { c.sx = L(1, 1.12f, k); c.sy = L(1, 0.86f, k); c.hy = 16 * k; }
                        }
                        else if (u < peakEnd)
                        {
                            c.pose = ult ? "ultimate" : "skill"; float k = u - wind;
                            float pop = Mathf.Exp(-k * 9) * Mathf.Cos(k * 26) * (ult ? 1.3f : 1f);
                            c.sx = 1 - 0.12f * pop; c.sy = 1 + 0.16f * pop; c.y = (ult ? -40 : -22) * EOut(k / 0.3f) + 3 * Mathf.Sin(k * 7);
                            c.hr = 2 * Mathf.Sin(k * 6); c.hy = -6 * Mathf.Sin(k * 7 + 1); c.lean = 0;
                        }
                        else { c.pose = rec; float k = (u - peakEnd) / (clip.len - peakEnd); c.sx = L(1.1f, bx, EOut(k)); c.sy = L(0.9f, by, EOut(k)); c.y = (ult ? -40 : -22) * (1 - EOut(k * 2)); }
                        break;
                    }
                case "stunned":
                    c.pose = "stunned"; c.lean = 7 * Mathf.Sin(u * 4.2f); c.x = 8 * Mathf.Sin(u * 2.1f); c.hr = -6 * Mathf.Sin(u * 4.2f - 0.6f); c.hy = 0;
                    if (u < 0.25f) { c.flash = 0.4f * (1 - u / 0.25f); c.fcol = UI.Amethyst; }
                    break;
                case "lowhp":
                    {
                        c.pose = "idle_low";
                        float pulse = Mathf.Repeat(u, 0.95f); if (pulse < 0.18f) { c.flash = 0.16f * (1 - pulse / 0.18f); c.fcol = UI.Red; }
                        break;
                    }
                case "downed":
                    if (u < 0.32f) { c.pose = "hurt"; float k = u / 0.32f; c.x = -40 * EOut(k); c.lean = -12 * EOut(k); c.flash = Mathf.Max(0, 1 - u / 0.14f) * 0.45f; c.fcol = UI.Red; c.hr = -10 * EOut(k); c.hy = 0; }
                    else
                    {
                        c.pose = "downed"; float k = u - 0.32f;
                        c.x = -40 - 30 * EOut(k / 0.3f);
                        c.y = k < 0.18f ? -60 * (1 - EOut(k / 0.18f)) : (k < 0.34f ? -14 * Mathf.Sin(Mathf.PI * (k - 0.18f) / 0.16f) : 0);
                        if (k < 0.18f) { c.sx = 0.94f; c.sy = 1.06f; }
                        else if (k < 0.34f) { c.sx = 1.1f; c.sy = 0.9f; }
                        else { c.sx = L(1.06f, 1, EOut((k - 0.34f) / 0.2f)); c.sy = L(0.94f, 1, EOut((k - 0.34f) / 0.2f)); }
                        c.lean = 0; c.hr = 0; c.hy = 0;
                        c.sat = L(1, 0.45f, SS((k - 0.5f) / 0.9f)); c.alpha = L(1, 0.85f, SS((k - 0.6f) / 0.9f));   // a lighter grey-out, not ghostly
                    }
                    break;
                case "reset":
                    {
                        float k = EOut(u / 0.35f); c.x = L(-70, 0, k); float pop = Mathf.Exp(-u * 8) * Mathf.Cos(u * 22);
                        c.sx = 1 - 0.1f * pop; c.sy = 1 + 0.14f * pop; c.sat = L(0.6f, 1, k); c.alpha = L(0.85f, 1, k);
                        break;
                    }
                case "victory":
                    if (u < 0.16f) { float k = EOut(u / 0.16f); c.sx = L(1, 1.14f, k); c.sy = L(1, 0.84f, k); c.hy = 16 * k; }
                    else if (u < 0.62f) { c.pose = "victory"; float k = (u - 0.16f) / 0.46f; c.y = -120 * Mathf.Sin(Mathf.PI * k); if (k < 0.45f) { c.sx = 0.88f; c.sy = 1.15f; } else { c.sx = 0.96f; c.sy = 1.05f; } c.hr = -5 * Mathf.Sin(Mathf.PI * k); c.hy = 0; c.lean = 0; }
                    else
                    {
                        c.pose = "victory"; float k = u - 0.62f; float land = Mathf.Exp(-k * 7) * Mathf.Cos(k * 20);
                        c.sx = 1 + 0.14f * land; c.sy = 1 - 0.16f * land; c.y = k > 0.5f ? -4 * Mathf.Abs(Mathf.Sin(k * 5.5f)) : 0;
                        c.hr = 2.5f * Mathf.Sin(k * 5.5f); c.hy = -6 * Mathf.Abs(Mathf.Sin(k * 5.5f)); c.lean = 0;
                    }
                    break;
            }
            return Done(c);
        }

        /// <summary>A pose the set lacks falls back to a near one.</summary>
        Pose Done(Pose c)
        {
            if (!poses.ContainsKey(c.pose)) c.pose = c.pose == "stunned" ? P("hurt") : "idle";
            return c;
        }

        // =====================================================================
        // playback
        // =====================================================================

        /// <summary>Hit-stop freezes in story time: (when, length).</summary>
        IEnumerable<Vector2> Freezes()
        {
            yield return new Vector2(S("attack") + ImpactOff, 0.11f);
            yield return new Vector2(S("hurt"), 0.07f);
            yield return new Vector2(S("guard") + 0.2f, 0.06f);
        }

        void Play(float from, float to)
        {
            playStart = clock; playFrom = from; playTo = to; fired.Clear(); hitstops.Clear();
            var fs = new List<Vector2>(Freezes()); fs.Sort((a, b) => a.x.CompareTo(b.x));
            float before = 0f;
            foreach (var f in fs)
                if (f.x >= from && f.x < to) { hitstops.Add(new Vector2(f.x - from + before, f.y)); before += f.y; }
        }
        void PlayClip(string id) { var c = Get(id); if (c != null) Play(c.start, c.start + c.len + (id == "victory" ? 1.2f : 0f)); }

        /// <summary>Story time of the current clip (play time minus the hit-stop freezes), or -1 when idling.</summary>
        float Story()
        {
            if (playTo <= 0) return -1f;
            float t = clock - playStart, tau = t;
            foreach (var h in hitstops) if (t > h.x) tau -= Mathf.Min(h.y, t - h.x);
            return playFrom + tau;
        }

        bool Frozen()
        {
            if (playTo <= 0) return false;
            float t = clock - playStart;
            foreach (var h in hitstops) if (t >= h.x && t < h.x + h.y) return true;
            return false;
        }

        // =====================================================================
        // frame
        // =====================================================================

        public override void Update()
        {
            if (world == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f) * speed;
            clock += dt;
            float tau = Story();
            bool frozen = Frozen();
            if (tau >= 0 && tau >= playTo) { playTo = -1f; tau = -1f; }
            var c = Choreo(tau < 0 ? -1f : tau, clock);
            if (tau >= 0) Events(tau);
            if (frozen) dt = 0f;

            // the head lags the body on a spring
            float rx = HomeX + c.x;
            float vx = havePrev && dt > 0 ? (rx - prevX) / dt : 0f;
            if (dt > 0)
            {
                float target = Mathf.Clamp(-vx * 0.012f, -14f, 14f);
                springV += (60f * (target - springA) - 9f * springV) * dt; springA += springV * dt;
                prevX = rx; havePrev = true;
            }

            // ---- hero mesh
            var p = poses[c.pose];
            if (heroMat.mainTexture != tex[c.pose]) { heroMat.mainTexture = tex[c.pose]; PoseMesh(c.pose, heroMesh); }
            var body = Aff.Make(0, 0, c.lean, c.sx, c.sy) * Aff.Make(-p.anchor[0], -p.anchor[1], 0, 1, 1);
            Aff? head = null;
            if (p.neck != null && p.neck.Length == 2)
                head = body * Aff.Make(p.neck[0], p.neck[1] + c.hy, c.hr + springA, 1, 1) * Aff.Make(-p.neck[0], -p.neck[1], 0, 1, 1);
            Deform(heroMesh, c.pose, body, head);
            var pos = HomePos + new Vector3(c.x * U, -c.y * U, 0f);
            hero.localPosition = pos; Billboard(hero);
            heroMat.color = new Color(1, 1, 1, c.alpha);
            if (fxShader) { heroMat.SetColor("_Flash", new Color(c.fcol.r, c.fcol.g, c.fcol.b, c.flash)); heroMat.SetFloat("_Sat", c.sat); }
            var cur = tau >= 0 ? ClipAt(tau) : null; float cu = cur != null ? tau - cur.start : 0f; string cid = cur != null ? cur.id : "";

            // ---- dash smear ghosts
            if (cid == "attack" && cu >= 0.27f && cu < 0.44f && dt > 0) { ghostXf.Add(pos); ghostIds.Add(c.pose); ghostPoses.Add(heroMesh.vertices); }
            else if (ghostXf.Count > 0 && dt > 0) { ghostXf.RemoveAt(0); ghostIds.RemoveAt(0); ghostPoses.RemoveAt(0); }
            while (ghostXf.Count > 4) { ghostXf.RemoveAt(0); ghostIds.RemoveAt(0); ghostPoses.RemoveAt(0); }
            for (int i = 0; i < ghostMeshes.Count; i++)
            {
                int gi = ghostXf.Count - 2 - i;
                bool on = gi >= 0;
                ghostMr[i].gameObject.SetActive(on);
                if (!on) continue;
                string gid = ghostIds[gi];
                var gc = FxCol;
                ghostMat[i].mainTexture = tex[gid];
                if (fxShader) { ghostMat[i].SetColor("_Flash", new Color(gc.r, gc.g, gc.b, 1f)); ghostMat[i].color = new Color(1, 1, 1, 0.3f - 0.08f * i); }
                else ghostMat[i].color = new Color(gc.r, gc.g, gc.b, 0.18f - 0.05f * i);
                PoseMesh(gid, ghostMeshes[i]); ghostMeshes[i].vertices = ghostPoses[gi]; ghostMeshes[i].RecalculateBounds();
                ghostT[i].localPosition = ghostXf[gi] + new Vector3(0, 0, 0.02f * (i + 1)); ghostT[i].localRotation = hero.localRotation;
            }

            // ---- hero shadow: shrinks as he leaves the ground
            float lift = Mathf.Max(0f, -c.y);
            float wid = (p.lying ? 1.9f : 1.2f) * c.sx * (1f - Mathf.Min(0.5f, lift / 260f));
            heroShadow.localPosition = new Vector3(pos.x, 0.006f, pos.z); heroShadow.localScale = new Vector3(wid * 0.95f, 0.34f, 1f);
            heroShadow.GetComponent<MeshRenderer>().sharedMaterial.color = new Color(0, 0, 0, 0.55f * (1f - Mathf.Min(0.6f, lift / 200f)) * c.alpha);

            // ---- foe: recoil on the hit, a jab when it hits back
            float tauS = tau < 0 ? -1f : tau;
            float hu = tauS - foeHitTau, ju = tauS - foeJabTau;
            float fdx = (hu >= 0 && hu < 1.2f ? 42f * Mathf.Exp(-Mathf.Max(0, hu) * 6f) * (hu < 0.1f ? 1f : Mathf.Cos((hu - 0.1f) * 16f)) : 0f)
                      - (ju >= 0 && ju < 0.3f ? 70f * Mathf.Sin(Mathf.PI * Mathf.Min(1, ju / 0.3f)) : 0f);
            float fsq = hu >= 0 && hu < 1f ? Mathf.Exp(-hu * 8f) * Mathf.Cos(hu * 24f) : 0f;
            foe.localPosition = FoeHome + new Vector3(fdx * U, 0, 0); foe.localScale = new Vector3(1 + 0.16f * fsq, 1 - 0.14f * fsq, 1);
            Billboard(foe);
            foeShadow.localPosition = new Vector3(foe.localPosition.x, 0.006f, foe.localPosition.z); foeShadow.localScale = new Vector3(0.95f, 0.28f, 1f);
            float ff = (hu >= 0 && hu < 0.2f) ? 0.9f * (1 - hu / 0.2f) : 0f; if (frozen && hu >= 0 && hu < 0.01f) ff = 0.9f;
            foeFlashMat.color = new Color(1, 1, 1, ff);

            // ---- camera: a fixed 3/4 view, pushing in on the attack and skill, shaking on hits
            float atkPush = cid == "attack" ? 0.08f * SS((cu - 0.2f) / 0.2f) * (1 - SS((cu - 0.8f) / 0.4f)) : 0f;
            bool isUlt = cid == "ultimate";
            float skillPush = (cid == "skill" || isUlt) ? (isUlt ? 0.16f : 0.1f) * SS(cu / 0.4f) * (1 - SS((cu - (isUlt ? 2.0f : 1.7f)) / 0.5f)) : 0f;
            if (dt > 0) punch *= Mathf.Pow(0.82f, dt * 30f);
            float zoom = 1f + punch + atkPush + skillPush;
            var focus = new Vector3(0.05f + (set.ranged ? 0.7f : 1.4f) * (atkPush / 0.08f) * 0.5f - 0.9f * Mathf.Min(1f, skillPush / 0.1f), 0.75f, 0.3f);
            var basePos = focus + new Vector3(-1.3f, 1.15f, -5.4f);
            var sk = new Vector3(Rand(-1, 1), Rand(-1, 1) * 0.7f, 0) * shake * 0.004f;
            if (dt > 0) shake *= Mathf.Pow(0.85f, dt * 30f);
            cam.transform.position = basePos + sk; cam.transform.LookAt(focus + sk);
            cam.fieldOfView = 34f / zoom;

            // ---- particles from the claws, the skill glow, and everything else
            if (dt > 0)
            {
                var pp = poses[c.pose];
                if (pp.claws != null)
                    for (int i = 0; i + 1 < pp.claws.Length; i += 2)
                        for (int n = 0; n < (c.pose == "skill" || c.pose == "ultimate" || c.pose == "skill_windup" ? 3 : 1); n++)
                        {
                            var w = SpriteToWorld(pp, body, new Vector2(pp.claws[i] + Rand(-28, 28), pp.claws[i + 1] + Rand(-28, 28)));
                            if (set.fx == "sparkle" || set.fx == "clover" || set.fx == "water" || set.fx == "arcane")
                            {
                                if (rng.NextDouble() < 0.45) continue;
                                bool star = rng.NextDouble() < 0.18;
                                var pc = set.fx == "clover" ? Color.Lerp(UI.JadeBright, star ? UI.GoldBright : UI.Green, Rand(0, 0.5f))
                                       : set.fx == "water" ? Color.Lerp(UI.Aether, star ? UI.Parchment : UI.StarBlue, Rand(0, 0.5f))
                                       : set.fx == "arcane" ? Color.Lerp(UI.Amethyst, star ? UI.GoldBright : UI.Parchment, Rand(0, 0.4f))
                                       : Color.Lerp(UI.GoldBright, UI.Parchment, Rand(0, 0.6f));
                                parts.Add(new Particle { pos = w, vel = new Vector3(Rand(-0.08f, 0.08f), Rand(0.04f, 0.18f), 0), life = Rand(0.4f, 0.8f), size = star ? Rand(0.06f, 0.1f) : Rand(0.02f, 0.04f), col = pc, front = true, star = star, grav = 0.05f });
                            }
                            else Spawn(w, new Vector3(Rand(-0.07f, 0.07f), Rand(0.2f, 0.42f), 0), Rand(0.25f, 0.55f), Rand(0.03f, 0.055f), Color.Lerp(UI.Ember, UI.GoldBright, Rand(0, 0.5f)), true, 0.28f);
                        }
                StepParticles(dt);
            }
            fxBack.Begin(); fxFront.Begin(); fxRings.Begin(); fxStars.Begin(); cardsBack.Begin(); cardsFront.Begin();
            if (cid == "skill" || isUlt)
            {
                // the glow builds through the wind-up and blooms at the peak
                float k = SS(cu / (isUlt ? 0.55f : 0.4f)) * (1 - SS((cu - (isUlt ? 2.0f : 1.7f)) / 0.4f)) * (isUlt ? 1.35f : 1f);
                var gcol = FxCol;
                fxBack.Quad(pos + new Vector3(0, 0.7f, 0.05f), isUlt ? 3.0f : 2.2f, new Color(gcol.r, gcol.g * 0.9f, gcol.b * 0.6f, 0.55f * k), cam);
                if (isUlt && set.ultfx == "cardring") CardRing(pos, cu);
                if (isUlt && set.ultfx == "sunburst") Sunburst(pos, cu);
                if (isUlt && set.ultfx == "clover") CloverBurst(pos, cu);
                if (isUlt && set.ultfx == "jadeflower") FlowerBurst(pos, cu);
                if (isUlt && set.ultfx == "splash") Splash(pos, cu);
            }
            if (cid == "stunned")
                for (int i = 0; i < 3; i++)
                {
                    float a = cu * 4.5f + i * Mathf.PI * 2 / 3;
                    var top = SpriteToWorld(p, body, new Vector2((p.bbox[0] + p.bbox[2]) / 2, p.bbox[1] + 20));
                    fxStars.Quad(top + new Vector3(Mathf.Cos(a) * 0.22f, 0.06f + 0.03f * Mathf.Sin(a * 2), Mathf.Sin(a) * 0.12f), 0.11f, UI.GoldBright, cam);
                }
            foreach (var pt in parts)
            {
                float u = pt.age / pt.life;
                var col = pt.col; col.a *= 1 - u;
                if (pt.star) fxStars.Quad(pt.pos, pt.size * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(pt.age * 18f))), col, cam);
                else (pt.front ? fxFront : fxBack).Quad(pt.pos, pt.size * (1 - 0.4f * u), col, cam);
            }
            foreach (var rg in rings)
            {
                float u = (clock - rg.t0) / 0.35f;
                if (u < 0 || u >= 1) continue;
                var col = rg.col; col.a = 1 - u;
                fxRings.Quad(rg.at, rg.r1 * EOut(u) * 2f, col, cam);
            }
            fxBack.End(); fxFront.End(); fxRings.End(); fxStars.End(); cardsBack.End(); cardsFront.End();

            // ---- UI: label, damage numbers, screen flash
            label.text = c.label;
            screenFlash *= dt > 0 ? Mathf.Pow(0.6f, dt * 30f) : 1f;
            flashImg.color = new Color(1, 1, 1, screenFlash);
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var pu = popups[i]; float age = clock - pu.t0;
                if (age > 1f) { UnityEngine.Object.Destroy(pu.t.gameObject); if (pu.critText != null) UnityEngine.Object.Destroy(pu.critText.gameObject); popups.RemoveAt(i); continue; }
                var wp = pu.at + Vector3.up * (0.25f * EOut(age / 0.8f));
                Vector2 lp; var sp = cam.WorldToScreenPoint(wp);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out lp);
                float a = 1 - SS((age - 0.65f) / 0.35f), s = 1 + 0.7f * Mathf.Exp(-age * 14f);
                pu.t.rectTransform.anchoredPosition = lp; pu.t.rectTransform.localScale = Vector3.one * s;
                var col = pu.t.color; col.a = a; pu.t.color = col;
                if (pu.critText != null) { pu.critText.rectTransform.anchoredPosition = lp + new Vector2(0, 54); var cc = pu.critText.color; cc.a = a; pu.critText.color = cc; }
            }
        }

        Vector3 SpriteToWorld(SpritePoseJson p, Aff body, Vector2 px)
        {
            var q = body.Apply(px);
            return hero.localPosition + hero.localRotation * new Vector3(q.x * K, -q.y * K, -0.03f);
        }

        void Billboard(Transform t)
        {
            var d = t.position - cam.transform.position; d.y = 0;
            if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        static void Snd(string key) { if (AudioManager.I != null) AudioManager.I.Sfx(key); }

        float Rand(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        // =====================================================================
        // events
        // =====================================================================

        bool Once(string name, float tau, float when)
        {
            if (tau < when || fired.Contains(name)) return false;
            fired.Add(name); return true;
        }

        Vector3 Stage(float sx, float sy) { return HomePos + new Vector3((sx - HomeX) * U, sy * U, 0f); }   // stage px; sy up

        void Events(float tau)
        {
            float a0 = S("attack"), hu0 = S("hurt");
            if (Once("entrjump", tau, S("entrance") + 0.02f)) Snd("whoosh");
            if (Once("entrland", tau, S("entrance") + 0.6f)) { shake = 6; Dust(Stage(HomeX, 0), 20, 0.35f); Snd("impact"); }
            if (Once("dashdust", tau, a0 + 0.27f)) { Dust(Stage(HomeX - 10, 0), set.ranged ? 6 : 14, 0.15f); Snd("whoosh"); }
            if (set.ranged && Once("throw", tau, a0 + 0.34f))
            {
                // the cards streak from his hand to the dummy
                var from = Stage(HomeX + 120, 200); var to = Stage(FoeX - 20, 160);
                for (int i = 0; i < 26; i++)
                {
                    float lag = Rand(0f, 0.6f);
                    parts.Add(new Particle { pos = Vector3.Lerp(from, to, -lag * 0.2f), vel = (to - from) / 0.13f * Rand(0.85f, 1.1f), life = 0.13f + lag * 0.05f, size = Rand(0.04f, 0.08f), col = UI.GoldBright, front = true, grav = 0f });
                }
            }
            if (Once("impact", tau, a0 + ImpactOff))
            {
                foeHitTau = tau; shake = 14; punch = 0.07f; screenFlash = 0.16f;
                var at = Stage(FoeX - 20, 160);
                Burst(at, 60, 2.0f, FxCol, 0.2f, 0.55f, 0.025f, 0.05f);
                Burst(at, 20, 0.9f, UI.GoldBright, 0.15f, 0.35f, 0.04f, 0.07f);
                rings.Add(new Ring { at = at, t0 = clock, col = UI.GoldBright, r1 = 0.7f });
                Pop(Stage(FoeX + 10, 300), "2,431", UI.GoldBright, true);
                Snd("crit");
            }
            if (Once("land", tau, a0 + 1.1f)) Dust(Stage(HomeX, 0), 18, 0.35f);
            if (Once("hurt", tau, hu0))
            {
                foeJabTau = tau - 0.12f; shake = 9; punch = 0.03f;
                var at = Stage(HomeX + 40, 170);
                Burst(at, 26, 1.25f, UI.Amethyst, 0.2f, 0.45f, 0.025f, 0.05f);
                rings.Add(new Ring { at = at, t0 = clock, col = UI.Amethyst, r1 = 0.42f });
                Pop(Stage(HomeX - 10, 320), "-612", UI.Red, false);
                Snd("hit");
            }
            float g0 = S("guard");
            if (Once("guardjab", tau, g0 + 0.08f)) foeJabTau = tau;
            if (Once("block", tau, g0 + 0.2f))
            {
                shake = 6; punch = 0.02f;
                var at = Stage(HomeX + 90, 170);
                Burst(at, 30, 1.6f, UI.Parchment, 0.15f, 0.35f, 0.02f, 0.04f);
                rings.Add(new Ring { at = at, t0 = clock, col = UI.Parchment, r1 = 0.45f });
                Pop(Stage(HomeX - 10, 330), "BLOCK", UI.Sandstone, false, 34); Pop(Stage(HomeX - 10, 270), "-96", UI.Red, false, 30);
                Snd("shield");
            }
            float d0 = S("dodge");
            if (Once("dodgejab", tau, d0 + 0.12f)) { foeJabTau = tau; Snd("whoosh"); }
            if (Once("miss", tau, d0 + 0.26f)) { Pop(Stage(HomeX + 30, 330), "MISS", UI.Parchment, false, 34); Dust(Stage(HomeX - 40, 0), 8, 0.2f); }
            if (Once("cheer", tau, S("cheer") + 0.2f))
            {
                Snd("buff"); punch = 0.02f;
                for (int i = 0; i < 40; i++)
                    parts.Add(new Particle { pos = Stage(HomeX + Rand(-120, 120), Rand(0, 60)), vel = new Vector3(Rand(-0.05f, 0.05f), Rand(0.5f, 1.1f), 0), life = Rand(0.6f, 1.2f), size = Rand(0.03f, 0.06f), col = UI.GoldBright, front = rng.NextDouble() < 0.5, grav = 0f });
                rings.Add(new Ring { at = Stage(HomeX, 20), t0 = clock, col = UI.GoldBright, r1 = 0.9f });
                Pop(Stage(HomeX, 340), "ATK UP", UI.GoldBright, false, 34);
            }
            float s0 = S("skill"), u0 = S("ultimate");
            if (Has("skill_windup") && Once("skillcharge", tau, s0 + 0.02f)) Snd("charge");
            if (Once("skillpop", tau, s0 + 0.4f))
            {
                punch = 0.05f; shake = 5; screenFlash = 0.12f;
                rings.Add(new Ring { at = Stage(HomeX, 150), t0 = clock, col = UI.GoldBright, r1 = 1.2f });
                Burst(Stage(HomeX, 160), 70, 1.4f, FxCol, 0.5f, 1.1f, 0.025f, 0.05f, -0.2f);
                Snd("skill");
            }
            if (Once("ultcharge", tau, u0 + 0.02f)) Snd("charge");
            if (Once("ultpop", tau, u0 + 0.55f))
            {
                punch = 0.08f; shake = 10; screenFlash = 0.22f;
                rings.Add(new Ring { at = Stage(HomeX, 160), t0 = clock, col = UI.GoldBright, r1 = 1.8f });
                rings.Add(new Ring { at = Stage(HomeX, 160), t0 = clock + 0.12f, col = UI.Parchment, r1 = 1.2f });
                Burst(Stage(HomeX, 170), 120, 1.9f, FxCol, 0.6f, 1.3f, 0.025f, 0.06f, -0.2f);
                Snd("ult");
            }
            if (Once("stun", tau, S("stunned"))) { foeJabTau = tau - 0.12f; shake = 7; Burst(Stage(HomeX + 40, 170), 18, 1.0f, UI.Amethyst, 0.2f, 0.45f, 0.025f, 0.05f); Pop(Stage(HomeX, 340), "STUNNED", UI.Amethyst, false, 34); Snd("debuff"); }
            if (Once("lowhp", tau, S("lowhp") + 0.05f)) { Pop(Stage(HomeX, 340), "LOW HP", UI.Red, false, 30); Snd("weak"); }
            float dn = S("downed");
            if (Once("downhit", tau, dn)) { shake = 10; foeJabTau = tau - 0.12f; Burst(Stage(HomeX + 40, 170), 20, 1.1f, UI.Amethyst, 0.25f, 0.6f, 0.025f, 0.05f); Snd("hit"); }
            if (Once("thud", tau, dn + 0.5f)) { shake = 7; Dust(Stage(HomeX - 60, 0), 26, 0.5f); Snd("defeat"); }
            if (Once("revive", tau, S("reset"))) { Burst(Stage(HomeX - 40, 120), 44, 0.8f, UI.GoldBright, 0.4f, 0.9f, 0.025f, 0.05f, -0.4f); Snd("heal"); }
            float w0 = S("victory");
            if (Once("winjump", tau, w0 + 0.16f)) Dust(Stage(HomeX, 0), 10, 0.2f);
            if (Once("winland", tau, w0 + 0.62f))
            {
                Dust(Stage(HomeX, 0), 14, 0.3f); Snd("victory");
                for (int i = 0; i < 26; i++)
                    parts.Add(new Particle { pos = Stage(HomeX + Rand(-150, 150), Rand(180, 380)), vel = new Vector3(Rand(-0.1f, 0.1f), Rand(0.05f, 0.2f), 0), life = Rand(0.6f, 1.3f), size = Rand(0.06f, 0.11f), col = UI.GoldBright, star = true, front = true, grav = 0.05f });
            }
        }

        /// <summary>The Ultimate's ring of cards: gathers in during the wind-up, spins wide at the peak, scatters at the end.
        /// Cards behind him go in the back batch, cards in front in the front batch.</summary>
        void CardRing(Vector3 heroPos, float u)
        {
            const int n = 12;
            float grow = EOut((u - 0.25f) / 0.45f), fade = 1 - SS((u - 2.05f) / 0.35f);
            if (grow <= 0 || fade <= 0) return;
            float r = L(0.25f, 1.0f, grow) + 0.25f * SS((u - 2.0f) / 0.4f);
            var centre = heroPos + new Vector3(0, 0.72f, 0);
            for (int i = 0; i < n; i++)
            {
                float a = u * 2.6f + i * Mathf.PI * 2 / n;
                var off = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * 0.18f * r + 0.05f * Mathf.Sin(u * 3 + i), Mathf.Sin(a) * r * 0.55f);
                var col = new Color(1, 1, 1, fade * Mathf.Clamp01(grow * 1.5f));
                float flip = Mathf.Abs(Mathf.Cos(a * 1.5f + u * 4));   // each card turns as it orbits
                (off.z > 0 ? cardsBack : cardsFront).Card(centre + off, 0.16f * Mathf.Max(0.25f, flip), 0.24f, a * Mathf.Rad2Deg * 0.4f + 15f * Mathf.Sin(u * 5 + i), col, cam);
                if (rng.NextDouble() < 0.25) parts.Add(new Particle { pos = centre + off, vel = Vector3.zero, life = 0.35f, size = Rand(0.02f, 0.035f), col = UI.GoldBright, front = off.z <= 0, grav = 0f });
            }
        }

        /// <summary>Ollin's Ultimate: a fountain of water arcing up around him and raining back down, with a ring of spray.</summary>
        void Splash(Vector3 heroPos, float u)
        {
            if (u < 0.5f || u > 2.1f) return;
            var foot = heroPos + new Vector3(0, 0.1f, 0);
            for (int i = 0; i < 4; i++)
            {
                float a = Rand(0, Mathf.PI * 2), s = Rand(0.6f, 1.2f);
                parts.Add(new Particle { pos = foot + new Vector3(Mathf.Cos(a) * 0.35f, 0, Mathf.Sin(a) * 0.2f), vel = new Vector3(Mathf.Cos(a) * s * 0.6f, Rand(2.4f, 3.4f), Mathf.Sin(a) * s * 0.3f), life = Rand(0.8f, 1.2f), size = Rand(0.04f, 0.08f), col = Color.Lerp(UI.Aether, UI.StarBlue, Rand(0, 0.6f)), front = Mathf.Sin(a) < 0, grav = -4.5f });
            }
            if (Mathf.Repeat(u, 0.5f) < 0.02f) rings.Add(new Ring { at = foot + new Vector3(0, 0.05f, 0), t0 = clock, col = UI.Aether, r1 = 1.1f });
        }

        /// <summary>Pip's Ultimate: a four-leaf clover of light opening behind him, turning slowly, shedding green motes.</summary>
        void CloverBurst(Vector3 heroPos, float u)
        {
            float k = SS((u - 0.35f) / 0.3f) * (1 - SS((u - 2.05f) / 0.4f));
            if (k <= 0) return;
            var centre = heroPos + new Vector3(0, 0.85f, 0.08f);
            float spin = u * 0.7f, size = L(0.4f, 1f, EOut((u - 0.35f) / 0.4f));
            fxBack.Quad(centre, 2.0f * size, new Color(UI.Jade.r, UI.Jade.g, UI.Jade.b, 0.35f * k), cam);
            for (int i = 0; i < 4; i++)
            {
                // each leaf is a heart: two lobes side by side along the leaf's direction
                float a = spin + i * Mathf.PI / 2; var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var side = new Vector3(-dir.y, dir.x, 0);
                for (int j = -1; j <= 1; j += 2)
                    fxBack.Quad(centre + (dir * 0.42f + side * 0.13f * j) * size, 0.5f * size, new Color(UI.JadeBright.r, UI.JadeBright.g, UI.JadeBright.b, 0.75f * k), cam);
            }
            fxBack.Quad(centre, 0.45f * size, new Color(UI.GoldBright.r, UI.GoldBright.g, UI.GoldBright.b, 0.8f * k), cam);
            if (rng.NextDouble() < 0.5) parts.Add(new Particle { pos = centre + new Vector3(Rand(-0.6f, 0.6f), Rand(-0.6f, 0.6f), 0) * size, vel = new Vector3(Rand(-0.1f, 0.1f), Rand(0.1f, 0.3f), 0), life = Rand(0.5f, 0.9f), size = Rand(0.025f, 0.05f), col = UI.JadeBright, front = rng.NextDouble() < 0.4, grav = 0f });
        }

        /// <summary>Pip's Ultimate (26 Dec): a four-petal jade flower of light, pointed petals round a gold centre.</summary>
        void FlowerBurst(Vector3 heroPos, float u)
        {
            float k = SS((u - 0.35f) / 0.3f) * (1 - SS((u - 2.05f) / 0.4f));
            if (k <= 0) return;
            var centre = heroPos + new Vector3(0, 0.85f, 0.08f);
            float spin = u * 0.6f, size = L(0.4f, 1f, EOut((u - 0.35f) / 0.4f));
            fxBack.Quad(centre, 2.0f * size, new Color(UI.Jade.r, UI.Jade.g, UI.Jade.b, 0.35f * k), cam);
            for (int i = 0; i < 4; i++)
            {
                float a = spin + i * Mathf.PI / 2; var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                for (int j = 0; j < 4; j++)
                    fxBack.Quad(centre + dir * (0.18f + 0.17f * j) * size, (0.48f - 0.105f * j) * size, new Color(UI.JadeBright.r, UI.JadeBright.g, UI.JadeBright.b, 0.75f * k), cam);
            }
            fxBack.Quad(centre, 0.42f * size, new Color(UI.GoldBright.r, UI.GoldBright.g, UI.GoldBright.b, 0.85f * k), cam);
            if (rng.NextDouble() < 0.5) parts.Add(new Particle { pos = centre + new Vector3(Rand(-0.6f, 0.6f), Rand(-0.6f, 0.6f), 0) * size, vel = new Vector3(Rand(-0.1f, 0.1f), Rand(0.1f, 0.3f), 0), life = Rand(0.5f, 0.9f), size = Rand(0.025f, 0.05f), col = UI.JadeBright, front = rng.NextDouble() < 0.4, grav = 0f });
        }

        /// <summary>Tezca's Ultimate: a sun disc rising behind him with slowly turning rays.</summary>
        void Sunburst(Vector3 heroPos, float u)
        {
            float k = SS((u - 0.3f) / 0.35f) * (1 - SS((u - 2.05f) / 0.4f));
            if (k <= 0) return;
            var centre = heroPos + new Vector3(0, 0.95f, 0.08f);
            fxBack.Quad(centre, 1.7f * L(0.6f, 1f, k), new Color(UI.GoldBright.r, UI.GoldBright.g, UI.GoldBright.b * 0.7f, 0.7f * k), cam);
            fxBack.Quad(centre, 0.9f * L(0.6f, 1f, k), new Color(1f, 0.97f, 0.85f, 0.6f * k), cam);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2 / 12 + u * 0.5f;
                for (int j = 1; j <= 3; j++)
                    fxBack.Quad(centre + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (0.35f + 0.28f * j) * k, 0.26f - 0.05f * j, new Color(UI.Ember.r, UI.Ember.g, UI.Ember.b, 0.45f * k / j), cam);
            }
        }

        // =====================================================================
        // particles
        // =====================================================================

        class Particle { public Vector3 pos, vel; public float life, age, size, grav; public Color col; public bool front, star; }
        class Ring { public Vector3 at; public float t0, r1; public Color col; }

        void Spawn(Vector3 p, Vector3 v, float life, float size, Color c, bool front, float grav)
        {
            if (parts.Count > 600) return;
            parts.Add(new Particle { pos = p, vel = v, life = life, size = size, col = c, front = front, grav = grav });
        }

        void Burst(Vector3 at, int n, float speedM, Color c, float lifeA, float lifeB, float sizeA, float sizeB, float grav = 0.4f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Rand(0, Mathf.PI * 2), s = Rand(0.35f, 1f) * speedM;
                Spawn(at, new Vector3(Mathf.Cos(a) * s, Mathf.Sin(a) * s + speedM * 0.25f, Rand(-0.2f, 0.2f)), Rand(lifeA, lifeB), Rand(sizeA, sizeB), c, true, -grav * 3f);
            }
        }

        void Dust(Vector3 at, int n, float spread)
        {
            for (int i = 0; i < n; i++)
            {
                float d = rng.NextDouble() < 0.5 ? -1 : 1;
                var c = UI.Sandstone; c.a = 0.55f;
                Spawn(at + new Vector3(Rand(-spread, spread), 0.02f, Rand(-0.1f, 0.1f)), new Vector3(d * Rand(0.15f, 0.65f), Rand(0.05f, 0.3f), 0), Rand(0.4f, 0.8f), Rand(0.07f, 0.14f), c, false, 0.1f);
            }
        }

        void StepParticles(float dt)
        {
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i]; p.age += dt;
                if (p.age >= p.life) { parts.RemoveAt(i); continue; }
                p.vel *= Mathf.Pow(0.95f, dt * 30f); p.vel.y += p.grav * dt; p.pos += p.vel * dt;
            }
        }

        void Pop(Vector3 at, string text, Color c, bool crit, int size = 46)
        {
            var t = UI.Text(root, text, size, c, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 80));
            UI.Outline(t, UI.Obsidian, 3);
            Text ct = null;
            if (crit)
            {
                ct = UI.Text(root, "CRITICAL", 22, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(ct.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 40));
                UI.Outline(ct, UI.Obsidian, 2);
            }
            popups.Add(new Popup { t = t, at = at, t0 = clock, crit = crit, critText = ct });
        }

        // =====================================================================
        // UI
        // =====================================================================

        void BuildUi()
        {
            flashImg = UI.Image(root, new Color(1, 1, 1, 0), UI.White, "ScreenFlash"); UI.Fill(flashImg.rectTransform); flashImg.raycastTarget = false;
            label = UI.Text(root, "IDLE", 40, UI.Ink, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Place(label.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -28), new Vector2(600, 60)); UI.Outline(label, UI.Obsidian, 2);
            setLabel = UI.Text(root, (set.name ?? setId) + " · Battle Sprite Test", 24, UI.Mute, TextAnchor.UpperLeft);
            UI.Place(setLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -88), new Vector2(800, 40)); UI.Outline(setLabel, UI.Obsidian, 2);

            // two rows of buttons: Play all and one per clip the set has, then speed and back
            var rows = new[] { UI.Node("Controls2", root), UI.Node("Controls1", root) };
            for (int r = 0; r < 2; r++) { UI.Place(rows[r], new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18 + r * 86), new Vector2(1860, 78)); UI.HLayout(rows[r], 10, 0, TextAnchor.MiddleCenter); }
            var items = new List<KeyValuePair<string, Action>>();
            items.Add(new KeyValuePair<string, Action>("Play all", () => Play(0f, End + 1.2f)));
            foreach (var cl in clips)
            {
                if (cl.button == null) continue; var id = cl.id;
                items.Add(new KeyValuePair<string, Action>(cl.button, id == "idle" ? (Action)(() => { playTo = -1f; }) : () => PlayClip(id)));
            }
            int half = (items.Count + 2 + 1) / 2;
            for (int i = 0; i < items.Count; i++) Btn(rows[i < half ? 1 : 0], items[i].Key, items[i].Value, i == 0 ? BtnStyle.Gold : BtnStyle.Dark);
            var sb = Btn(rows[0], "Speed 1x", () => { speed = speed >= 1f ? 0.5f : speed >= 0.5f ? 0.25f : 1f; speedLabel.text = "Speed " + (speed >= 1f ? "1x" : speed >= 0.5f ? "½x" : "¼x"); }, BtnStyle.Ghost);
            speedLabel = sb.GetComponentInChildren<Text>();
            Btn(rows[0], "Back", () => GameRoot.I.Navigate(ScreenId.Home), BtnStyle.Ghost);
            Play(0f, End + 1.2f);   // run the whole sequence once on open
        }

        Button Btn(RectTransform bar, string label, Action a, BtnStyle s)
        {
            var b = UI.Button(bar, label, a, s, 24);
            UI.Size(b, label.Length > 7 ? 180 : 150, 70);
            return b;
        }

        // =====================================================================
        // a batch of camera-facing quads in one mesh (vertex colours)
        // =====================================================================

        class FxBatch
        {
            readonly Mesh mesh; readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> tri = new List<int>();
            public FxBatch(Transform parent, Texture tex, int queue)
            {
                mesh = new Mesh(); mesh.MarkDynamic();
                var go = new GameObject("Fx" + queue); go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = RenderKit.Unlit(tex, Color.white, queue);
            }
            public void Begin() { v.Clear(); c.Clear(); uv.Clear(); tri.Clear(); }
            public void Quad(Vector3 at, float size, Color col, Camera cam)
            {
                var r = cam.transform.right * (size * 0.5f); var u = cam.transform.up * (size * 0.5f);
                int i = v.Count;
                v.Add(at - r - u); v.Add(at - r + u); v.Add(at + r + u); v.Add(at + r - u);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                c.Add(col); c.Add(col); c.Add(col); c.Add(col);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
            }
            /// <summary>A w x h card facing the camera, turned rotDeg in its own plane.</summary>
            public void Card(Vector3 at, float w, float h, float rotDeg, Color col, Camera cam)
            {
                var q = Quaternion.AngleAxis(rotDeg, cam.transform.forward);
                var r = q * cam.transform.right * (w * 0.5f); var u = q * cam.transform.up * (h * 0.5f);
                int i = v.Count;
                v.Add(at - r - u); v.Add(at - r + u); v.Add(at + r + u); v.Add(at + r - u);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                c.Add(col); c.Add(col); c.Add(col); c.Add(col);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
            }
            public void End()
            {
                mesh.Clear(); mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
            }
        }
    }
}
