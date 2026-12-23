using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// War room, step 2: the land lifts out of the paper like a pop-up book. One relief mesh over the land, wearing
    /// the same painted parchment (so it reads as paper pushed up from below): coastal plains, hills, mountain
    /// ridges down the spine, the volcano by the lake, the Skyreach Isles as sheer plateaus. Each chapter's region
    /// gets its miniatures: Tonatitlan on its lake, the Shattered Arches, the isles' spire and floating rocks,
    /// the Duskwood forest, the Wyrmroot Hollows' cave and roots, the Loom of Night's dark frame. Chapters not yet
    /// reached stay blank, flat paper (their ink is left off the texture) until the player gets there.
    /// </summary>
    public partial class CampaignMapScreen
    {
        // the chapters' regions: whichever centre is nearest (u, v in parchment space)
        static readonly Vector2[] RegionAt =
        {
            new Vector2(0.24f, 0.70f),   // I   Shattered Arches: the highlands round Tonatitlan
            new Vector2(0.84f, 0.62f),   // II  Skyreach Isles: the eastern sea
            new Vector2(0.53f, 0.50f),   // III Duskwood: the jungle of the bend and the peninsula
            new Vector2(0.70f, 0.27f),   // IV  Wyrmroot Hollows: the southern highlands
            new Vector2(0.89f, 0.16f),   // V   Loom of Night: the far southern tip
        };
        [AutoStaticsCleanup] static bool[] chapterOpen = { true, false, false, false, false };

        /// <summary>The nearest chapter region and how far inside it this point is (0 at a border).</summary>
        static int Region(float u, float v, out float margin)
        {
            float d1 = 9f, d2 = 9f; int best = 0;
            for (int i = 0; i < RegionAt.Length; i++)
            {
                float d = new Vector2((u - RegionAt[i].x) * Aspect, v - RegionAt[i].y).magnitude;
                if (d < d1) { d2 = d1; d1 = d; best = i; } else if (d < d2) d2 = d;
            }
            margin = d2 - d1;
            return best;
        }

        /// <summary>0 where the map is drawn, 1 where it is still blank (a chapter not yet reached), soft at the borders.</summary>
        static float Blank(float u, float v)
        {
            float m; int r = Region(u, v, out m);
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(m / 0.06f));
            if (!chapterOpen[r]) return 0.5f + 0.5f * s;
            // near a border with a locked neighbour, fade toward blank
            float best = 9f; int second = -1;
            for (int i = 0; i < RegionAt.Length; i++)
            {
                if (i == r) continue;
                float d = new Vector2((u - RegionAt[i].x) * Aspect, v - RegionAt[i].y).magnitude;
                if (d < best) { best = d; second = i; }
            }
            return second >= 0 && !chapterOpen[second] ? 0.5f - 0.5f * s : 0f;
        }

        static int OpenMask() { int m = 0; for (int i = 0; i < chapterOpen.Length; i++) if (chapterOpen[i]) m |= 1 << i; return m; }

        /// <summary>Which chapters the player has reached: any stage of it open.</summary>
        static void ReadProgress()
        {
            for (int i = 0; i < chapterOpen.Length; i++) chapterOpen[i] = i == 0;
            var st = Game.DB.stages;
            for (int i = 0; i < st.Count; i++)
                if (st[i] != null && st[i].chapter >= 0 && st[i].chapter < chapterOpen.Length && Game.IsStageOpen(i)) chapterOpen[st[i].chapter] = true;
        }

        // ---------------------------------------------------------------------
        // the relief
        // ---------------------------------------------------------------------

        static readonly Vector2 VolcanoAt = new Vector2(0.33f, 0.60f);   // well inside chapter I, so its far side isn't cut by the blank

        /// <summary>Height of the land in world units at a point (0 at sea, in the lake and in blank regions).</summary>
        static float Height(float u, float v, float f)
        {
            if (f <= 0f) return 0f;
            float m; int reg = Region(u, v, out m);
            float n1 = Mathf.PerlinNoise(u * 9f + 1.3f, v * 9f + 7.1f), n2 = Mathf.PerlinNoise(u * 23f + 5f, v * 23f + 1f);
            float h;
            if (reg == 1)
            {
                // the Skyreach Isles: sheer-sided plateaus standing up out of the sea
                h = Mathf.SmoothStep(0f, 1f, f / 0.008f) * (0.42f + n2 * 0.12f);
            }
            else
            {
                float coast = Mathf.SmoothStep(0f, 1f, f / 0.025f);
                h = coast * (0.06f + n1 * 0.09f + n2 * 0.04f);
                float inland = Mathf.SmoothStep(0f, 1f, (f - 0.025f) / 0.08f);
                float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(u * 14f + 3f, v * 14f + 7f) * 2f - 1f);
                ridge *= ridge;
                float mount = reg == 0 ? 0.75f : reg == 2 ? 0.28f : reg == 3 ? 1.15f : 1.0f;
                h += inland * ridge * 0.6f * mount;
                if (reg == 4) h += inland * Mathf.Pow(Mathf.PerlinNoise(u * 40f, v * 40f), 4f) * 0.9f;   // the Loom: needle peaks
                // the volcano south-east of the lake, with a crater
                float dv = new Vector2((u - VolcanoAt.x) * Aspect, v - VolcanoAt.y).magnitude;
                h += 1.05f * Mathf.Exp(-dv * dv / (0.032f * 0.032f)) - 0.3f * Mathf.Exp(-dv * dv / (0.007f * 0.007f));
                // a low basin round the lake
                float lk = new Vector2((u - LakeAt.x) * Aspect / LakeRX, (v - LakeAt.y) / LakeRY).magnitude;
                h *= Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(0f, 1f, (lk - 1.1f) / 1.2f));
                // Tonatitlan's island: low and flat
                float dc = new Vector2((u - LakeAt.x) * Aspect, v - LakeAt.y).magnitude;
                if (dc < CityR * 1.2f) h = 0.035f;
            }
            // unreached chapters stay flat paper: no relief past the middle of the fade (no ghost bumps on the blank)
            float bl = Blank(u, v);
            return h * Mathf.Clamp01(1f - bl * 2f);
        }

        // ---------------------------------------------------------------------
        // the mesh, and how it rises as the roll passes
        // ---------------------------------------------------------------------

        Mesh landMesh;
        int landW, landH;
        float[] landHeight;              // full height per vertex
        int[] landRegion;                // the chapter each vertex belongs to (a newly reached one rises on its own)
        readonly List<Vector3> lv = new List<Vector3>();
        readonly List<Vector3> ln = new List<Vector3>();

        class Group { public Transform t; public float x; public float k; public int chapter; }
        readonly List<Group> groups = new List<Group>();   // each chapter's miniatures, popping up together

        void BuildLand()
        {
            landW = quality >= 2 ? 220 : quality == 1 ? 160 : 112;
            landH = Mathf.RoundToInt(landW / Aspect);
            int W = landW + 1, H = landH + 1;
            landHeight = new float[W * H];
            landRegion = new int[W * H];
            var fs = new float[W * H];
            var uvs = new List<Vector2>();
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    float u = i / (float)landW, v = j / (float)landH;
                    float f = Land(u, v);
                    fs[j * W + i] = f;
                    landHeight[j * W + i] = Height(u, v, f);
                    float mg; landRegion[j * W + i] = Region(u, v, out mg);
                    lv.Add(new Vector3((u - 0.5f) * MapW, 0f, (v - 0.5f) * MapH));
                    ln.Add(Vector3.up);
                    uvs.Add(new Vector2(u, v));
                }
            // normals from the full relief (they don't change as it rises; the eye won't catch it)
            float dx = MapW / landW, dz = MapH / landH;
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    float hl = landHeight[j * W + Mathf.Max(0, i - 1)], hr = landHeight[j * W + Mathf.Min(W - 1, i + 1)];
                    float hd = landHeight[Mathf.Max(0, j - 1) * W + i], hu = landHeight[Mathf.Min(H - 1, j + 1) * W + i];
                    ln[j * W + i] = new Vector3((hl - hr) / (2f * dx), 1f, (hd - hu) / (2f * dz)).normalized;
                }
            // only the cells that touch land (with a hair of sea, so the shore meets the paper cleanly)
            var tris = new List<int>();
            for (int j = 0; j < landH; j++)
                for (int i = 0; i < landW; i++)
                {
                    int a = j * W + i, b = a + 1, c = a + W, d = c + 1;
                    if (Mathf.Max(Mathf.Max(fs[a], fs[b]), Mathf.Max(fs[c], fs[d])) <= -0.002f) continue;
                    if (Mathf.Max(Mathf.Max(landHeight[a], landHeight[b]), Mathf.Max(landHeight[c], landHeight[d])) < 0.004f) continue;
                    tris.Add(a); tris.Add(c); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(b);
                }
            landMesh = new Mesh { name = "Land" };
            landMesh.MarkDynamic();
            landMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            landMesh.SetVertices(lv);
            landMesh.SetNormals(ln);
            landMesh.SetUVs(0, uvs);
            landMesh.SetTriangles(tris, 0);
            var go = new GameObject("Land");
            go.transform.SetParent(world.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = landMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mapMaterial;
            BuildMiniatures();
        }

        /// <summary>Raises the land behind the roll (the contact line at world x R): each column lifts over the
        /// stretch just after the roll has passed it; columns still under the roll hide below the table top.</summary>
        void ApplyLand(float R)
        {
            if (landMesh == null) return;
            int W = landW + 1, H = landH + 1;
            for (int i = 0; i < W; i++)
            {
                float x = (i / (float)landW - 0.5f) * MapW;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((R - x - 0.35f) / 1.9f));
                float bounce = k > 0f && k < 1f ? Mathf.Sin(k * Mathf.PI) * 0.06f : 0f;   // a little overshoot as it springs up
                for (int j = 0; j < H; j++)
                {
                    int idx = j * W + i;
                    var p = lv[idx];
                    float rk = Revealing(landRegion[idx]) ? Mathf.SmoothStep(0f, 1f, revealRise) * (1f + Mathf.Sin(revealRise * Mathf.PI) * 0.08f) : 1f;
                    p.y = x > R - 0.12f ? -0.06f : 0.009f + landHeight[idx] * rk * (k + bounce * (landHeight[idx] > 0.05f ? 1f : 0f));
                    lv[idx] = p;
                }
            }
            landMesh.SetVertices(lv);
            landMesh.RecalculateBounds();
            // the miniatures pop up with their region, a moment after the land under them
            foreach (var g in groups)
            {
                float k = Mathf.Clamp01((R - g.x - 0.9f) / 0.9f);
                if (Revealing(g.chapter)) k = Mathf.Clamp01((revealRise - 0.45f) / 0.55f);   // a new chapter's miniatures pop once its land is up
                float s = k <= 0f ? 0f : k >= 1f ? 1f : 1f + Mathf.Sin(k * Mathf.PI) * 0.18f;
                if (g.k <= 0f && k > 0f) AudioManager.I.Sfx("flip");   // a papery pop as each chapter stands up
                g.k = k;
                g.t.gameObject.SetActive(k > 0f);
                g.t.localScale = new Vector3(1f, Mathf.Max(0.001f, k >= 1f ? 1f : s * k), 1f);
            }
        }

        /// <summary>The world position on the map at u, v, on top of the land at full height.</summary>
        static Vector3 MapPoint(float u, float v)
        {
            return new Vector3((u - 0.5f) * MapW, 0.009f + Height(u, v, Land(u, v)), (v - 0.5f) * MapH);
        }

        // ---------------------------------------------------------------------
        // the miniatures: painted landmarks and forests, one group per chapter
        // ---------------------------------------------------------------------

        void BuildMiniatures()
        {
            var stone = RenderKit.Lit(null, new Color32(196, 182, 160, 255), 0.25f);
            var plaster = RenderKit.Lit(null, new Color32(236, 228, 210, 255), 0.2f);
            var red = RenderKit.Lit(null, new Color32(170, 58, 44, 255), 0.3f);
            var gold = RenderKit.Lit(null, new Color32(212, 164, 70, 255), 0.6f, 0.85f);
            var dark = RenderKit.Lit(null, new Color32(42, 30, 46, 255), 0.5f);
            var root = RenderKit.Lit(null, new Color32(92, 64, 42, 255), 0.2f);
            var glow = RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(0.7f, 0.4f, 1f, 0.55f), 3002);

            for (int c = 0; c < RegionAt.Length; c++)
            {
                if (!chapterOpen[c]) continue;
                var g = new GameObject("Chapter" + (c + 1)).transform;
                g.SetParent(world.transform, false);
                groups.Add(new Group { t = g, x = (RegionAt[c].x - 0.5f) * MapW, chapter = c });
                switch (c)
                {
                    case 0:
                        Tonatitlan(g, stone, plaster, red, gold);
                        ShatteredArch(g, stone, 0.33f, 0.78f, 25f);
                        ShatteredArch(g, stone, 0.17f, 0.78f, -40f);
                        Forest(g, 0, 28, new Color32(78, 110, 58, 255));
                        break;
                    case 1:
                        Spire(g, stone, gold, 0.80f, 0.62f);
                        FloatingRocks(g, stone, 0.86f, 0.64f);
                        Forest(g, 1, 14, new Color32(70, 120, 80, 255));
                        break;
                    case 2:
                        Forest(g, 2, 90, new Color32(48, 86, 52, 255));
                        Ruin(g, stone, 0.62f, 0.60f);
                        break;
                    case 3:
                        Hollow(g, dark, root, 0.70f, 0.28f);
                        Forest(g, 3, 24, new Color32(64, 82, 50, 255));
                        break;
                    case 4:
                        Loom(g, dark, glow, 0.90f, 0.16f);
                        Forest(g, 4, 12, new Color32(52, 46, 58, 255));
                        break;
                }
            }
        }

        GameObject Mini(string name, Mesh mesh, Material mat, Transform parent, Vector3 at, float yaw = 0f)
        {
            var go = Piece(name, mesh, mat, parent);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        /// <summary>Tonatitlan on its island: the great pyramid, white houses round it, causeways to the shore.</summary>
        void Tonatitlan(Transform g, Material stone, Material plaster, Material red, Material gold)
        {
            var c = MapPoint(LakeAt.x, LakeAt.y);
            float y = c.y;
            for (int i = 0; i < 4; i++)
            {
                float w = 0.28f - i * 0.06f;
                Mini("PyramidTier", Meshes.Box(w, 0.06f, w, 1f), stone, g, new Vector3(c.x, y + i * 0.06f, c.z));
            }
            Mini("Shrine", Meshes.Box(0.07f, 0.06f, 0.07f, 1f), red, g, new Vector3(c.x, y + 0.24f, c.z));
            // the lake's water, under the shore's edge (owner screenshot: bare paper there read as a raised disc)
            var water = RenderKit.Lit(null, new Color32(70, 128, 132, 255), 0.92f);
            var lake = Piece("LakeWater", Meshes.Disc(1f, 40, 1f), water, world.transform);
            lake.transform.position = new Vector3(c.x, 0.0065f, c.z);
            lake.transform.localScale = new Vector3(LakeRX * MapH * 1.12f, 1f, LakeRY * MapH * 1.12f);
            Mini("Crest", Meshes.Pyramid(0.06f, 0.05f), gold, g, new Vector3(c.x, y + 0.3f, c.z));
            var rng = new System.Random(11);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.3f, r = 0.2f + (float)rng.NextDouble() * 0.06f;
                var at = new Vector3(c.x + Mathf.Cos(a) * r, y, c.z + Mathf.Sin(a) * r * 0.8f);
                Mini("House", Meshes.Box(0.05f, 0.04f, 0.05f, 1f), plaster, g, at, a * Mathf.Rad2Deg);
            }
            // three causeways to the lake shore
            foreach (var ang in new[] { 90f, 200f, 330f })
            {
                var d = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                float len = Mathf.Lerp(LakeRY * MapH, LakeRX * MapH, Mathf.Abs(d.x)) - 0.12f;   // from the island's edge to the shore
                var cw = Mini("Causeway", Meshes.Box(0.04f, 0.015f, len, 1f), stone, g, new Vector3(c.x, 0.006f, c.z) + d * (len * 0.5f + 0.12f));
                cw.transform.rotation = Quaternion.LookRotation(d);
            }
        }

        /// <summary>A broken arch: two stone legs and half a lintel, a fallen block beside them.</summary>
        void ShatteredArch(Transform g, Material stone, float u, float v, float yaw)
        {
            var at = MapPoint(u, v);
            var a = new GameObject("ShatteredArch").transform; a.SetParent(g, false); a.position = at; a.rotation = Quaternion.Euler(0f, yaw, 0f);
            var l = Piece("Leg", Meshes.Box(0.06f, 0.3f, 0.06f, 1f), stone, a); l.transform.localPosition = new Vector3(-0.12f, 0f, 0f);
            var r = Piece("Leg", Meshes.Box(0.06f, 0.22f, 0.06f, 1f), stone, a); r.transform.localPosition = new Vector3(0.12f, 0f, 0f);
            var top = Piece("Lintel", Meshes.Box(0.18f, 0.05f, 0.07f, 1f), stone, a); top.transform.localPosition = new Vector3(-0.05f, 0.3f, 0f);
            top.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            var fell = Piece("Fallen", Meshes.Box(0.1f, 0.05f, 0.06f, 1f), stone, a); fell.transform.localPosition = new Vector3(0.22f, 0f, 0.06f);
            fell.transform.localRotation = Quaternion.Euler(0f, 30f, 12f);
        }

        /// <summary>The Skyreach spire: a slender tower with a gold crown on the largest isle.</summary>
        void Spire(Transform g, Material stone, Material gold, float u, float v)
        {
            var at = MapPoint(u, v);
            Mini("Spire", Meshes.Cylinder(0.05f, 0.5f, 10, 1f), stone, g, at);
            Mini("SpireCrown", Meshes.Pyramid(0.09f, 0.12f), gold, g, at + Vector3.up * 0.5f);
        }

        Transform floaters;
        /// <summary>Rocks hanging in the air over the isles (they drift a little, every frame).</summary>
        void FloatingRocks(Transform g, Material stone, float u, float v)
        {
            floaters = new GameObject("FloatingRocks").transform; floaters.SetParent(g, false);
            var at = MapPoint(u, v);
            var rng = new System.Random(5);
            for (int i = 0; i < 5; i++)
            {
                var p = at + new Vector3(((float)rng.NextDouble() - 0.5f) * 1.2f, 0.7f + (float)rng.NextDouble() * 0.5f, ((float)rng.NextDouble() - 0.5f) * 0.8f);
                var r = Piece("Rock", Meshes.Rock(0.06f + (float)rng.NextDouble() * 0.05f, 30 + i, 0.25f), stone, floaters);
                r.transform.position = p;
            }
        }

        /// <summary>An overgrown step-temple in the jungle.</summary>
        void Ruin(Transform g, Material stone, float u, float v)
        {
            var at = MapPoint(u, v);
            for (int i = 0; i < 3; i++) Mini("RuinTier", Meshes.Box(0.2f - i * 0.05f, 0.05f, 0.2f - i * 0.05f, 1f), stone, g, at + Vector3.up * (i * 0.05f), 18f);
        }

        /// <summary>Wyrmroot Hollows: a dark cave mouth in the highlands with great roots arching out of the ground.</summary>
        void Hollow(Transform g, Material dark, Material root, float u, float v)
        {
            var at = MapPoint(u, v);
            Mini("CaveMouth", Meshes.Blob(0.12f, 12, 9), dark, g, at + new Vector3(0f, 0.02f, -0.05f)).transform.localScale = new Vector3(1.4f, 0.8f, 0.5f);
            var rng = new System.Random(3);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f;
                var p0 = at + new Vector3(Mathf.Cos(a) * 0.35f, -0.02f, Mathf.Sin(a) * 0.25f);
                var p2 = at + new Vector3(Mathf.Cos(a + 1.1f) * 0.45f, -0.02f, Mathf.Sin(a + 1.1f) * 0.3f);
                var p1 = (p0 + p2) * 0.5f + Vector3.up * (0.22f + (float)rng.NextDouble() * 0.12f);
                var pts = new Vector3[7];
                for (int k = 0; k < 7; k++) { float t = k / 6f; pts[k] = (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2; }
                var tube = Piece("Root", Meshes.Tube(pts, 0.035f, 0.015f, 6), root, g);
                tube.transform.position = Vector3.zero;
            }
        }

        Renderer loomGlow;
        /// <summary>The Loom of Night: a dark frame of two obsidian posts and a beam, a violet glow strung between them.</summary>
        void Loom(Transform g, Material dark, Material glow, float u, float v)
        {
            var at = MapPoint(u, v);
            var a = new GameObject("Loom").transform; a.SetParent(g, false); a.position = at; a.rotation = Quaternion.Euler(0f, -30f, 0f);
            foreach (var x in new[] { -0.14f, 0.14f })
            {
                var p = Piece("Post", Meshes.Box(0.04f, 0.42f, 0.04f, 1f), dark, a); p.transform.localPosition = new Vector3(x, 0f, 0f);
            }
            var beam = Piece("Beam", Meshes.Box(0.38f, 0.04f, 0.05f, 1f), dark, a); beam.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            var gl = Piece("Weft", Meshes.Quad(0.3f, 0.36f, 0.2f), glow, a);
            loomGlow = gl.GetComponent<MeshRenderer>();
        }

        /// <summary>Miniature trees scattered over a region's land: a trunk and a rounded crown each, all merged
        /// into two meshes (crowns, trunks) for the region.</summary>
        void Forest(Transform g, int region, int count, Color crownCol)
        {
            var rng = new System.Random(1000 + region * 37);
            var cv = new List<Vector3>(); var cn = new List<Vector3>(); var ct = new List<int>();
            var tv = new List<Vector3>(); var tn = new List<Vector3>(); var tt = new List<int>();
            int placed = 0, tries = 0;
            while (placed < count && tries < count * 40)
            {
                tries++;
                float u = RegionAt[region].x + ((float)rng.NextDouble() - 0.5f) * 0.34f;
                float v = RegionAt[region].y + ((float)rng.NextDouble() - 0.5f) * 0.3f;
                float f = Land(u, v), m;
                if (f < 0.012f || Region(u, v, out m) != region || m < 0.02f) continue;
                float h = Height(u, v, f);
                if (h > 0.4f) continue;   // not on the peaks
                if (new Vector2((u - LakeAt.x) * Aspect / LakeRX, (v - LakeAt.y) / LakeRY).magnitude < 1.5f) continue;
                if (new Vector2((u - VolcanoAt.x) * Aspect, v - VolcanoAt.y).magnitude < 0.04f) continue;
                var at = new Vector3((u - 0.5f) * MapW, 0.009f + h, (v - 0.5f) * MapH);
                float s = 0.8f + (float)rng.NextDouble() * 0.5f;
                AddCylinder(tv, tn, tt, at, 0.012f * s, 0.07f * s, 5);
                AddCrown(cv, cn, ct, at + Vector3.up * 0.06f * s, 0.06f * s, 0.11f * s, 7);
                placed++;
            }
            if (placed == 0) return;
            Merged("Crowns", cv, cn, ct, RenderKit.Lit(null, crownCol, 0.15f), g);
            Merged("Trunks", tv, tn, tt, RenderKit.Lit(null, new Color32(84, 60, 40, 255), 0.15f), g);
        }

        void Merged(string name, List<Vector3> v, List<Vector3> n, List<int> t, Material mat, Transform parent)
        {
            var m = new Mesh { name = name };
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            Piece(name, m, mat, parent);
        }

        static void AddCylinder(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 at, float r, float h, int seg)
        {
            int b = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(at + d * r); n.Add(d); v.Add(at + d * r * 0.8f + Vector3.up * h); n.Add(d);
            }
            for (int i = 0; i < seg; i++) { int a0 = b + i * 2; t.Add(a0); t.Add(a0 + 1); t.Add(a0 + 3); t.Add(a0); t.Add(a0 + 3); t.Add(a0 + 2); }
        }

        /// <summary>A rounded crown: a squat double cone (a fat diamond), faceted like a painted miniature.</summary>
        static void AddCrown(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 at, float r, float h, int seg)
        {
            int b = v.Count;
            var top = at + Vector3.up * h; var mid = at + Vector3.up * (h * 0.38f);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var p0 = mid + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r; var p1 = mid + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r;
                // upper facet
                var nu = Vector3.Cross(p1 - top, p0 - top).normalized;
                int k = v.Count; v.Add(top); v.Add(p0); v.Add(p1); n.Add(nu); n.Add(nu); n.Add(nu); t.Add(k); t.Add(k + 2); t.Add(k + 1);
                // lower facet
                var nd = Vector3.Cross(p0 - at, p1 - at).normalized;
                k = v.Count; v.Add(at); v.Add(p0); v.Add(p1); n.Add(nd); n.Add(nd); n.Add(nd); t.Add(k); t.Add(k + 1); t.Add(k + 2);
            }
        }

        /// <summary>Little life on the finished map: the isles' rocks drift, the Loom's weft pulses.</summary>
        void AnimateMap(float time)
        {
            if (floaters != null)
                for (int i = 0; i < floaters.childCount; i++)
                {
                    var c = floaters.GetChild(i);
                    c.localPosition += Vector3.up * Mathf.Sin(time * 0.9f + i * 1.3f) * 0.0006f;
                    c.localRotation = Quaternion.Euler(0f, time * (8f + i * 3f), 0f);
                }
            if (loomGlow != null)
            {
                var c = loomGlow.material.color; c.a = 0.35f + 0.25f * Mathf.Sin(time * 1.7f); loomGlow.material.color = c;
                var to = cam.transform.position - loomGlow.transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.001f) loomGlow.transform.rotation = Quaternion.LookRotation(-to.normalized);
            }
        }
    }
}
