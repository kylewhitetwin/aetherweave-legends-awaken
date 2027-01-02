using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Aetherweave
{
    /// <summary>
    /// War room, the scrolling world (owner-approved plan, 25 Dec): the world is 4x4 screens of land that slides and
    /// scales under a still parchment. Everything on the map (land, miniatures, stones, Tezca) lives under worldRoot,
    /// in world units (WorldW x WorldH, the old map times World); the view is a centre (viewC, in world x/z) and a
    /// scale (viewS: parchment units per world unit; 1 = a chapter fills the paper, about 0.23 = the whole world).
    ///
    /// The land is cut into TilesX x TilesY tiles. Each is a grid mesh over land and sea that wears the small overview
    /// painting at first, then its own sharp painting once that is done (painted a few rows a frame, nearest the view
    /// first, the furthest forgotten again). Near the paper's frame the relief and the miniatures fold down flat, and
    /// nothing reaches past the frame: tile vertices outside it are pulled onto its edge, objects outside are hidden.
    /// Drag to pan (it glides on a little), pinch or the wheel to zoom. A jade button brings the view back to Tezca.
    /// </summary>
    public partial class CampaignMapScreen
    {
        const float World = 4f;                             // the world is this many parchments across and down
        // a city's own map (CampaignCityMap) is smaller: the same view works over its size instead
        static float WorldW { get { return city != null ? city.w : MapW * World; } }
        static float WorldH { get { return city != null ? city.h : MapH * World; } }
        const int TilesX = 8, TilesY = 5;
        const float FrameM = 0.55f;                         // the paper's margin round the map window (parchment units)
        const float FoldBand = 1.3f;                        // relief folds flat over this last stretch before the frame
        const float ChapterS = 1f;
        float MaxS { get { return hearth ? 2.1f : 1.45f; } }   // the Hearth's city map comes closer
        static float MinS { get { return city != null ? Mathf.Max((MapH - 2f * FrameM) / WorldH, (MapW - 2f * FrameM) / WorldW) : (MapH - 2f * FrameM) / WorldH; } }   // zoomed right out: the whole world; a city's plan always fills the window

        Transform worldRoot;
        [AutoStaticsCleanup] static Vector2 savedC; [AutoStaticsCleanup] static float savedS; [AutoStaticsCleanup] static bool savedOurs;   // the view is kept for the session
        Vector2 viewC; float viewS = ChapterS;
        Vector2 glideV;                                     // pan speed after a drag lets go (world units a second)
        Vector2 viewGoalC; float viewGoalS; bool viewGoing; // a glide to a spot (a chapter badge, back to Tezca)
        Vector2 lastC; float lastS = -1f, lastR = -99f, lastRise = -1f;

        static float HalfX { get { return MapW * 0.5f - FrameM; } }
        static float HalfZ { get { return MapH * 0.5f - FrameM; } }

        /// <summary>World x/z (under worldRoot) of a point on the map.</summary>
        static Vector3 WorldAt(float u, float v) { return new Vector3((u - 0.5f) * WorldW, 0f, (v - 0.5f) * WorldH); }

        /// <summary>Where a world point lies on the parchment (x, z) for the current view.</summary>
        Vector2 OnPaper(float wx, float wz) { return new Vector2((wx - viewC.x) * viewS, (wz - viewC.y) * viewS); }

        /// <summary>How far inside the map window a parchment point is (negative outside), against the left edge
        /// too while the roll is still passing (contactR).</summary>
        float Inside(Vector2 p)
        {
            float right = Mathf.Min(HalfX, contactR - 0.15f);
            return Mathf.Min(Mathf.Min(p.x + HalfX, right - p.x), Mathf.Min(p.y + HalfZ, HalfZ - p.y));
        }

        /// <summary>1 well inside the window, 0 at its edge: how much relief a point keeps.</summary>
        float Fold(Vector2 p) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Inside(p) / FoldBand)); }

        void ClampView()
        {
            viewS = Mathf.Clamp(viewS, MinS, MaxS);
            float rx = Mathf.Max(0f, WorldW * 0.5f - HalfX / viewS), rz = Mathf.Max(0f, WorldH * 0.5f - HalfZ / viewS);
            viewC.x = Mathf.Clamp(viewC.x, -rx, rx); viewC.y = Mathf.Clamp(viewC.y, -rz, rz);
        }

        void BuildWorldRoot()
        {
            worldRoot = new GameObject("World").transform;
            worldRoot.SetParent(world.transform, false);   // identity while everything is built; the view is set after
        }

        void ApplyView()
        {
            worldRoot.localScale = new Vector3(viewS, viewS, viewS);
            worldRoot.localPosition = new Vector3(-viewC.x * viewS, 0.009f * (1f - Mathf.Min(1f, viewS)), -viewC.y * viewS);   // zoomed out the flat sea would sink into the paper: lift it
        }

        /// <summary>The first view: where it was left this session, else on Tezca's stone at chapter zoom.</summary>
        void StartView()
        {
            if (city != null) StartCityView();
            else if (savedS > 0f && savedOurs == world3D) { viewC = savedC; viewS = savedS; }
            else
            {
                var h = HexFor(tokenAt);
                viewC = h != null ? new Vector2(h.top.x, h.top.z) : new Vector2(WorldAt(RegionAt[0].x, RegionAt[0].y).x, WorldAt(RegionAt[0].x, RegionAt[0].y).z);
                viewS = ChapterS;
            }
            ClampView(); ApplyView();
        }

        // =====================================================================
        // the tiles
        // =====================================================================

        class Tile
        {
            public int tx, ty;
            public float u0, v0, u1, v1;
            public GameObject go;
            public Mesh mesh;
            public Material mat;
            public Vector3[] baseV;          // x, full height, z (world units, under worldRoot)
            public int[] region;
            public Vector3[] liveV;
            public int[] trisFull, trisHalf; public bool half;
            public bool resting = true;      // its vertices are at full height (nothing folded or pulled in)
            public Texture2D sharp; public int sharpMask = -1; public float lastSeen;
            public Rect paper;               // its world rect, for the visibility test
        }
        readonly List<Tile> tiles = new List<Tile>();
        int tileN;                           // grid cells per tile side

        void BuildTiles()
        {
            tileN = quality >= 2 ? 64 : quality == 1 ? 48 : 32;
            int N = tileN, V = N + 1;
            var coarse = revealTex != null && revealPhase > 0 ? revealTex : ParchmentTexture(quality);
            for (int ty = 0; ty < TilesY; ty++)
                for (int tx = 0; tx < TilesX; tx++)
                {
                    var t = new Tile { tx = tx, ty = ty, u0 = tx / (float)TilesX, u1 = (tx + 1) / (float)TilesX, v0 = ty / (float)TilesY, v1 = (ty + 1) / (float)TilesY };
                    t.baseV = new Vector3[V * V]; t.region = new int[V * V]; t.liveV = new Vector3[V * V];
                    var nrm = new Vector3[V * V]; var uvs = new Vector2[V * V];
                    for (int j = 0; j < V; j++)
                        for (int i = 0; i < V; i++)
                        {
                            float u = Mathf.Lerp(t.u0, t.u1, i / (float)N), v = Mathf.Lerp(t.v0, t.v1, j / (float)N);
                            float f = Land(u, v), mg;
                            var w = WorldAt(u, v);
                            int k = j * V + i;
                            t.baseV[k] = new Vector3(w.x, 0.009f + Height(u, v, f), w.z);
                            t.region[k] = Region(u, v, out mg);
                            uvs[k] = new Vector2(i / (float)N, j / (float)N);
                        }
                    float dx = WorldW / TilesX / N, dz = WorldH / TilesY / N;
                    for (int j = 0; j < V; j++)
                        for (int i = 0; i < V; i++)
                        {
                            float hl = t.baseV[j * V + Mathf.Max(0, i - 1)].y, hr = t.baseV[j * V + Mathf.Min(N, i + 1)].y;
                            float hd = t.baseV[Mathf.Max(0, j - 1) * V + i].y, hu = t.baseV[Mathf.Min(N, j + 1) * V + i].y;
                            nrm[j * V + i] = new Vector3((hl - hr) / (2f * dx), 1f, (hd - hu) / (2f * dz)).normalized;
                        }
                    t.trisFull = GridTris(N, 1); t.trisHalf = GridTris(N, 2);
                    System.Array.Copy(t.baseV, t.liveV, t.baseV.Length);
                    t.mesh = new Mesh { name = "Tile " + tx + "," + ty };
                    t.mesh.MarkDynamic();
                    t.mesh.vertices = t.liveV; t.mesh.normals = nrm; t.mesh.uv = uvs;
                    t.mesh.triangles = t.trisFull;
                    t.mesh.RecalculateBounds();
                    t.mat = RenderKit.Lit(coarse, Color.white, 0.16f);
                    coarse.wrapMode = TextureWrapMode.Clamp;
                    UseCoarse(t, coarse);
                    t.go = new GameObject(t.mesh.name);
                    t.go.transform.SetParent(worldRoot, false);
                    t.go.AddComponent<MeshFilter>().sharedMesh = t.mesh;
                    t.go.AddComponent<MeshRenderer>().sharedMaterial = t.mat;
                    var a = WorldAt(t.u0, t.v0); var b = WorldAt(t.u1, t.v1);
                    t.paper = Rect.MinMaxRect(a.x, a.z, b.x, b.z);
                    tiles.Add(t);
                }
            BuildMiniatures();
        }

        static int[] GridTris(int N, int step)
        {
            int V = N + 1; var t = new List<int>();
            for (int j = 0; j < N; j += step)
                for (int i = 0; i < N; i += step)
                {
                    int i1 = Mathf.Min(N, i + step), j1 = Mathf.Min(N, j + step);
                    int a = j * V + i, b = j * V + i1, c = j1 * V + i, d = j1 * V + i1;
                    t.Add(a); t.Add(c); t.Add(d); t.Add(a); t.Add(d); t.Add(b);
                }
            return t.ToArray();
        }

        /// <summary>A tile wears its share of the overview painting.</summary>
        void UseCoarse(Tile t, Texture2D coarse)
        {
            t.mat.mainTexture = coarse;
            t.mat.mainTextureScale = new Vector2(t.u1 - t.u0, t.v1 - t.v0);
            t.mat.mainTextureOffset = new Vector2(t.u0, t.v0);
        }

        Texture2D CoarseTex { get { return revealPhase > 0 && revealPhase < 5 && revealTex != null ? revealTex : parchTex; } }

        /// <summary>Folds and pulls in the tiles near the frame (and lifts the ones the roll has passed), hides the
        /// ones out of sight, and swaps detail as the zoom changes. Only tiles that touch the frame are recomputed.</summary>
        void UpdateTiles(bool force)
        {
            bool zoomedOut = viewS < 0.45f;
            int V = tileN + 1;
            float landRise = Mathf.SmoothStep(0f, 1f, revealRise) * (1f + Mathf.Sin(revealRise * Mathf.PI) * 0.08f);
            foreach (var t in tiles)
            {
                var a = OnPaper(t.paper.xMin, t.paper.yMin); var b = OnPaper(t.paper.xMax, t.paper.yMax);
                bool seen = b.x > -HalfX && a.x < Mathf.Min(HalfX, contactR) && b.y > -HalfZ && a.y < HalfZ;
                if (t.go.activeSelf != seen) t.go.SetActive(seen);
                if (!seen) continue;
                t.lastSeen = Time.unscaledTime;
                if (t.half != zoomedOut) { t.half = zoomedOut; t.mesh.triangles = zoomedOut ? t.trisHalf : t.trisFull; }
                // fully inside, past the fold band and behind the roll, with nothing rising: it can rest as built
                bool calm = a.x > -HalfX + FoldBand && b.x < HalfX - FoldBand && a.y > -HalfZ + FoldBand && b.y < HalfZ - FoldBand
                            && b.x < riseR - 2.6f && !TileRevealing(t);
                if (calm && t.resting && !force) continue;
                if (calm && !TileRevealing(t))
                {
                    System.Array.Copy(t.baseV, t.liveV, t.baseV.Length);
                    t.resting = true;
                }
                else
                {
                    float wx0 = viewC.x + (-HalfX) / viewS, wx1 = viewC.x + Mathf.Min(HalfX, contactR - 0.15f) / viewS;
                    float wz0 = viewC.y + (-HalfZ) / viewS, wz1 = viewC.y + HalfZ / viewS;
                    for (int k = 0; k < t.baseV.Length; k++)
                    {
                        var bv = t.baseV[k];
                        var p = OnPaper(bv.x, bv.z);
                        float fold = Fold(p);
                        // the roll: each strip springs up just after the roll has passed it
                        float rk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((riseR - p.x - 0.35f) / 1.9f));
                        float bounce = rk > 0f && rk < 1f && bv.y > 0.06f ? Mathf.Sin(rk * Mathf.PI) * 0.06f : 0f;
                        float rise = Revealing(t.region[k]) ? landRise : 1f;
                        float h = (bv.y - 0.009f) * fold * rise * (rk + bounce);
                        var lv = new Vector3(Mathf.Clamp(bv.x, wx0, wx1), 0.009f + h, Mathf.Clamp(bv.z, wz0, wz1));
                        t.liveV[k] = lv;
                    }
                    t.resting = false;
                }
                t.mesh.vertices = t.liveV;
                t.mesh.RecalculateBounds();
            }
        }

        bool TileRevealing(Tile t)
        {
            if (revealPhase <= 0 || revealPhase >= 5) return false;
            foreach (var c in revealing)
            {
                var r = RegionAt[c];
                if (r.x > t.u0 - 0.1f && r.x < t.u1 + 0.1f && r.y > t.v0 - 0.12f && r.y < t.v1 + 0.12f) return true;
            }
            return false;
        }

        // =====================================================================
        // sharp paintings, a few rows a frame, nearest the view first
        // =====================================================================

        class PaintJob { public Tile t; public Color32[] px; public int W, H, row, mask; public float[] field; public int GW, GH; }
        PaintJob job;
        static int SharpSize(int quality) { return quality >= 2 ? 1024 : quality == 1 ? 640 : 448; }
        static int SharpKeep(int quality) { return quality >= 2 ? 10 : quality == 1 ? 12 : 14; }

        void UpdatePainting()
        {
            if (revealPhase > 0 && revealPhase < 5) return;   // the reveal inks the overview; tiles sharpen after
            if (viewS < 0.4f) return;                           // the overview is sharp enough this far out
            int mask = OpenMask();
            if (job == null)
            {
                Tile best = null; float bestD = 1e9f;
                foreach (var t in tiles)
                {
                    if (!t.go.activeSelf || (t.sharp != null && t.sharpMask == mask)) continue;
                    float d = (t.paper.center - viewC).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = t; }
                }
                if (best == null) return;
                int W = SharpSize(quality), H = Mathf.RoundToInt(W * (best.paper.height / best.paper.width));
                job = new PaintJob { t = best, W = W, H = H, px = new Color32[W * H], row = 0, mask = mask };
                job.field = PaintField(best.u0, best.v0, best.u1, best.v1, W, H, out job.GW, out job.GH);
            }
            // about 6 ms of painting a frame
            float until = Time.realtimeSinceStartup + 0.006f;
            while (job.row < job.H && Time.realtimeSinceStartup < until)
            {
                int to = Mathf.Min(job.H, job.row + 4);
                PaintRows(job.t.u0, job.t.v0, job.t.u1, job.t.v1, job.W, job.H, job.px, job.row, to, job.field, job.GW, job.GH);
                job.row = to;
            }
            if (job.row < job.H) return;
            var tile = job.t;
            if (tile.sharp == null) { tile.sharp = new Texture2D(job.W, job.H, TextureFormat.RGBA32, true); tile.sharp.wrapMode = TextureWrapMode.Clamp; tile.sharp.anisoLevel = quality >= 1 ? 4 : 1; }
            tile.sharp.SetPixels32(job.px);
            tile.sharp.Apply(true, false);
            tile.sharpMask = job.mask;
            tile.mat.mainTexture = tile.sharp;
            tile.mat.mainTextureScale = Vector2.one; tile.mat.mainTextureOffset = Vector2.zero;
            job = null;
            ForgetFarPaintings();
        }

        /// <summary>Keeps only the sharp paintings nearest the view (the rest go back to the overview).</summary>
        void ForgetFarPaintings()
        {
            var have = new List<Tile>();
            foreach (var t in tiles) if (t.sharp != null) have.Add(t);
            if (have.Count <= SharpKeep(quality)) return;
            have.Sort((x, y) => (y.paper.center - viewC).sqrMagnitude.CompareTo((x.paper.center - viewC).sqrMagnitude));
            for (int i = 0; i < have.Count - SharpKeep(quality); i++)
            {
                var t = have[i];
                if (t.go.activeSelf) continue;
                Object.Destroy(t.sharp); t.sharp = null; t.sharpMask = -1;
                UseCoarse(t, CoarseTex);
            }
        }

        /// <summary>After a reveal: every tile goes back to the new overview until it is repainted with the new land.</summary>
        void RefreshTileTextures()
        {
            job = null;
            foreach (var t in tiles) { t.sharpMask = -1; UseCoarse(t, CoarseTex); }
        }

        void DestroyTiles()
        {
            foreach (var t in tiles) { if (t.sharp != null) Object.Destroy(t.sharp); if (t.mesh != null) Object.Destroy(t.mesh); if (t.mat != null) Object.Destroy(t.mat); }
            tiles.Clear(); job = null;
        }

        // =====================================================================
        // miniatures, stones and Tezca fold down near the frame, and hide past it
        // =====================================================================

        class Folder { public Transform t; public Vector3 basePos, baseScale; public float pop = 1f; public float radius; }
        readonly List<Folder> folders = new List<Folder>();

        /// <summary>Registers an object on the map to fold near the frame (call once it is placed).</summary>
        Folder Fold(Transform t, float radius = 0f)
        {
            var f = new Folder { t = t, basePos = t.localPosition, baseScale = t.localScale, radius = radius };
            folders.Add(f);
            return f;
        }

        void UpdateFolders()
        {
            foreach (var f in folders)
            {
                if (f.t == null) continue;
                var wp = worldRoot.InverseTransformPoint(f.t.parent.TransformPoint(f.basePos));
                var p = OnPaper(wp.x, wp.z);
                float inside = Inside(p) - f.radius * viewS;
                bool show = inside > 0.02f && f.pop > 0f;
                if (f.t.gameObject.activeSelf != show) f.t.gameObject.SetActive(show);
                if (!show) continue;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(inside / FoldBand)) * f.pop;
                f.t.localScale = new Vector3(f.baseScale.x, Mathf.Max(0.001f, f.baseScale.y * k), f.baseScale.z);
            }
        }

        // =====================================================================
        // each frame
        // =====================================================================

        /// <summary>Glides, clamps and applies the view, then refolds what changed.</summary>
        void UpdateView(float dt)
        {
            if (viewGoing)
            {
                float k = 1f - Mathf.Exp(-dt * 4f);
                viewC = Vector2.Lerp(viewC, viewGoalC, k);
                viewS = Mathf.Lerp(viewS, viewGoalS, k);
                if ((viewC - viewGoalC).sqrMagnitude < 0.0004f && Mathf.Abs(viewS - viewGoalS) < 0.002f) { viewC = viewGoalC; viewS = viewGoalS; viewGoing = false; }
            }
            else if (!dragging && glideV.sqrMagnitude > 0.0001f)
            {
                viewC += glideV * dt;
                glideV *= Mathf.Exp(-dt * 5f);
            }
            ClampView();
            bool changed = viewC.x != lastC.x || viewC.y != lastC.y || viewS != lastS || riseR != lastR || revealRise != lastRise;
            ApplyView();
            if (changed) SizeFoes();
            if (changed || unrolling) { UpdateTiles(lastS < 0f); UpdateFolders(); if (city != null) { UpdateCityPlane(); UpdateCityModel(); } }
            lastC = viewC; lastS = viewS; lastR = riseR; lastRise = revealRise;
            if (city != null) { citySavedC = viewC; citySavedS = viewS; citySavedId = city.id; }
            else { savedC = viewC; savedS = viewS; savedOurs = world3D; }
            if (!unrolling && city == null) UpdatePainting();
            if (city != null) UpdateCityLabels();
            UpdateBackToTezca();
            UpdateBadges();
        }

        /// <summary>Glides the view to a world point at a zoom.</summary>
        void GlideTo(Vector2 c, float s) { viewGoalC = c; viewGoalS = Mathf.Clamp(s, MinS, MaxS); viewGoing = true; glideV = Vector2.zero; }

        /// <summary>Drag to pan the world under the paper, pinch (or the wheel) to zoom about the window's middle.
        /// Taps on the buttons are left to them; a short touch that hardly moved is a tap on the map.</summary>
        void ReadInput(float dt)
        {
            var es = EventSystem.current;
            if (GameRoot.I.ModalOpen) { dragging = false; return; }   // the stage card is up
            if (hearth && findPanel != null) { dragging = false; return; }   // the list of people scrolls, not the map
            float paperPerPixel = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                float d = (a.position - b.position).magnitude;
                if (pinchLast > 0f) { viewS *= Mathf.Max(1f, d) / pinchLast; viewGoing = false; }
                pinchLast = d; dragging = false; glideV = Vector2.zero;
                return;
            }
            pinchLast = 0f;
            bool down = Input.GetMouseButton(0);
            Vector2 p = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                bool overUi = es != null && (Input.touchCount > 0 ? es.IsPointerOverGameObject(Input.GetTouch(0).fingerId) : es.IsPointerOverGameObject());
                dragging = !overUi && RectTransformUtility.RectangleContainsScreenPoint(root, p, null);   // not from the side menu
                dragLast = p; dragStart = p; dragStartTime = Time.unscaledTime;
                if (dragging) { glideV = Vector2.zero; viewGoing = false; }
            }
            if (dragging && down)
            {
                var d = (p - dragLast) * paperPerPixel / viewS;
                var move = new Vector2(-d.x, -d.y * 1.15f);
                viewC += move;
                if (dt > 0f) glideV = Vector2.Lerp(glideV, move / dt, 0.5f);
                dragLast = p;
            }
            if (Input.GetMouseButtonUp(0) && dragging && (p - dragStart).magnitude < Screen.height * 0.02f && Time.unscaledTime - dragStartTime < 0.45f) { glideV = Vector2.zero; TapAt(p); }
            if (!down) dragging = false;
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) { viewS *= 1f + wheel * 0.1f; viewGoing = false; }
        }

        // =====================================================================
        // chapter badges (zoomed out) and the arrow to the next stage
        // =====================================================================

        class Badge { public int chapter; public Vector3 at; public RectTransform rt; public CanvasGroup cg; }
        readonly List<Badge> badges = new List<Badge>();
        RectTransform badgeLayer, nextArrow;
        static readonly string[] Roman = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI" };

        void BuildBadges()
        {
            badgeLayer = UI.Fill(UI.Node("ChapterBadges", root));
            badgeLayer.SetSiblingIndex(labelLayer != null ? labelLayer.GetSiblingIndex() + 1 : 0);
            for (int c = 0; c < RegionAt.Length && city == null && actShown == 0; c++)   // no chapter badges on a city's map
            {
                if (!chapterOpen[c] || (c == 0 && chapterOpen[10])) continue;   // the siege's seal stands for the capital
                int ch = c;
                // a round seal with the chapter's number, so the painting stays in sight: gold for a chapter the story has
                // left behind, jade for the one it is in
                bool here = c == StoryAt();
                var rim = UI.Image(badgeLayer, new Color32(44, 24, 14, 255), UI.Circle, "Seal" + Roman[c]);
                var rt = rim.rectTransform;
                rt.sizeDelta = Vector2.one * (world3D ? 72f : 100f);   // smaller over the 3D world, so its cities stay in sight
                var face = UI.Image(rim.transform, here ? new Color32(30, 140, 112, 255) : new Color32(226, 176, 78, 255), UI.Circle, "Face");
                face.raycastTarget = false; UI.Fill(face.rectTransform, 7f, 7f, 7f, 7f);
                var num = UI.Text(rim.transform, Roman[c], world3D ? 28 : 38, here ? new Color32(255, 248, 226, 255) : new Color32(58, 32, 16, 255), TextAnchor.MiddleCenter, true, FontStyle.Bold);
                num.raycastTarget = false; UI.Fill(num.rectTransform);
                var b = rim.gameObject.AddComponent<UnityEngine.UI.Button>();
                rim.raycastTarget = true; if (world3D) rim.raycastPadding = new Vector4(-14f, -14f, -14f, -14f);   // still a full finger wide
                b.targetGraphic = rim;
                b.onClick.AddListener(() =>
                {
                    var w = WorldAt(RegionAt[ch].x, RegionAt[ch].y);
                    GlideTo(new Vector2(w.x, w.z), ChapterS);
                    AudioManager.I.Sfx("choice");
                    string name = Game.DB.ChapterName(ch);
                    GameRoot.I.Toast(string.IsNullOrEmpty(name) ? "Chapter " + Roman[ch] : name);
                });
                badges.Add(new Badge { chapter = c, at = MapPoint(RegionAt[c].x, RegionAt[c].y) + (world3D ? new Vector3(0f, 0.3f, -3.9f) : Vector3.up * 0.4f), rt = rt, cg = rim.gameObject.AddComponent<CanvasGroup>() });
            }
            nextArrow = UI.Text(root, "➤", 46, new Color32(120, 236, 190, 255), TextAnchor.MiddleCenter, true, FontStyle.Bold).rectTransform;
            nextArrow.anchorMin = nextArrow.anchorMax = new Vector2(0.5f, 0.5f);
            nextArrow.sizeDelta = new Vector2(70, 70);
            nextArrow.GetComponent<UnityEngine.UI.Text>().raycastTarget = false;
            nextArrow.gameObject.SetActive(false);
        }

        void UpdateBadges()
        {
            if (badgeLayer == null) return;
            bool show = !unrolling && viewS < 0.62f && (revealPhase == 0 || revealPhase == 5);
            foreach (var b in badges)
            {
                var p = OnPaper(b.at.x, b.at.z);
                bool vis = show && Inside(p) > 0.3f;
                float a = vis ? Mathf.Clamp01((0.62f - viewS) / 0.12f) : 0f;
                b.cg.alpha = a; b.cg.blocksRaycasts = a > 0.5f; b.cg.interactable = a > 0.5f;
                if (a <= 0f) continue;
                var sp = cam.WorldToScreenPoint(worldRoot.TransformPoint(b.at));
                Vector2 local;
                if (sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(badgeLayer, new Vector2(sp.x, sp.y), null, out local)) b.rt.anchoredPosition = local;
            }
            // the arrow at the frame's edge pointing to the next stage, while it is out of sight
            Hex next = null;
            foreach (var h in hexes) if (h.next) { next = h; break; }
            bool arrow = false;
            if (next != null && !unrolling && tokenShown >= 1f)
            {
                var p = OnPaper(next.top.x, next.top.z);
                if (Inside(p) < 0.2f)
                {
                    arrow = true;
                    float ex = HalfX - 0.55f, ez = HalfZ - 0.55f;
                    float k = Mathf.Min(ex / Mathf.Max(0.001f, Mathf.Abs(p.x)), ez / Mathf.Max(0.001f, Mathf.Abs(p.y)));
                    var edge = p * Mathf.Min(1f, k);
                    var sp = cam.WorldToScreenPoint(new Vector3(edge.x, 0.05f, edge.y));
                    var sc = cam.WorldToScreenPoint(new Vector3(0f, 0.05f, 0f));
                    Vector2 local;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, new Vector2(sp.x, sp.y), null, out local))
                    {
                        nextArrow.anchoredPosition = local;
                    }
                    var dir = new Vector2(sp.x - sc.x, sp.y - sc.y);
                    nextArrow.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.08f;
                    nextArrow.localScale = new Vector3(pulse, pulse, 1f);
                }
            }
            if (nextArrow.gameObject.activeSelf != arrow) nextArrow.gameObject.SetActive(arrow);
        }

        // =====================================================================
        // back to Tezca
        // =====================================================================

        UnityEngine.UI.Button backToTezca;

        void BuildBackToTezca()
        {
            backToTezca = UI.Button(root, "Find Tezca", () =>
            {
                if (token == null) return;
                var lp = token.localPosition;
                GlideTo(new Vector2(lp.x, lp.z), Mathf.Max(viewS, ChapterS));
                AudioManager.I.Sfx("choice");
            }, BtnStyle.Dark, 24);
            UI.Place(backToTezca.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 24), new Vector2(250, 100));
            if (city != null && cityChapters.Count > 1) UI.Place(backToTezca.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(1052, 24), new Vector2(206, 100));   // the card and its arrows hold the corner there
            backToTezca.gameObject.SetActive(false);
        }

        void UpdateBackToTezca()
        {
            if (backToTezca == null) return;
            bool off = false;
            if (token != null && tokenShown >= 1f && !unrolling)
            {
                var lp = token.localPosition;
                off = Inside(OnPaper(lp.x, lp.z)) < 0.4f;
            }
            if (backToTezca.gameObject.activeSelf != off) backToTezca.gameObject.SetActive(off);
        }
    }
}
