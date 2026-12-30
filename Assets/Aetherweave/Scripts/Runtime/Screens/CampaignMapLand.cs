using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// War room, step 2: the land lifts out of the paper like a pop-up book. One relief mesh over the land, wearing
    /// the same painted parchment. Rebuilt 25 Dec for the new campaign: one region per Act 1 chapter (the lake of
    /// Tonatitlan, the jungle road, Tetzcatlan, Tlaxcatlan, Ek'chan, Chalchapan, the Olmec ruins, Intipacha, Paranatuba,
    /// Ehecatepec), each with its miniatures. Chapters not yet reached stay blank, flat paper until the player gets there.
    /// Chapter XI (the siege) is the capital's again: it has an entry of its own (its badge and its group) but its land
    /// is Chapter I's (LandOf). Any later chapter past the eleventh plays on the capital's region.
    /// </summary>
    public partial class CampaignMapScreen
    {
        /// <summary>Each Act 1 chapter's region centre (u, v), indexed by chapter.</summary>
        static readonly Vector2[] RegionAt =
        {
            new Vector2(0.3f, 0.62f),   // I    The Rising Sun: Tonatitlan's lake
            new Vector2(0.44f, 0.75f),   // II   The Jungle Road
            new Vector2(0.35f, 0.835f),   // III  Tetzcatlan
            new Vector2(0.16f, 0.5f),   // IV   Tlaxcatlan
            new Vector2(0.84f, 0.68f),   // V    Ek'chan
            new Vector2(0.56f, 0.78f),   // VI   Chalchapan
            new Vector2(0.625f, 0.555f),   // VII  The Olmec ruins
            new Vector2(0.67f, 0.2f),   // VIII Intipacha
            new Vector2(0.85f, 0.19f),   // IX   Paranatuba
            new Vector2(0.47f, 0.56f),   // X    Ehecatepec
            new Vector2(0.31f, 0.65f),   // XI   The siege: Tonatitlan again (its land is Chapter I's, see LandOf)
        };
        /// <summary>Extra centres that belong to a chapter's region (the isthmus is crossed on the way to Intipacha).</summary>
        static Vector3[] RegionExtra = { new Vector3(0.69f, 0.37f, 7f) };   // the isthmus is crossed on the way to Intipacha
        [AutoStaticsCleanup] static bool[] chapterOpen = { true, false, false, false, false, false, false, false, false, false, false };

        /// <summary>The map region a chapter plays in (past the eleventh, the capital's).</summary>
        static int ChapterRegion(int chapter) { return chapter >= 0 && chapter < RegionAt.Length ? chapter : 0; }

        /// <summary>The region whose land a chapter's entry paints: Chapter XI (the siege) is fought in the capital, on Chapter I's land.</summary>
        static int LandOf(int chapter) { return chapter == 10 ? 0 : chapter; }

        /// <summary>Distance to a region's heart; the capital's counts shorter close by (so its road rings the lake),
        /// but not far out at sea (a distant island stays with its own neighbours).</summary>
        static float RegionDist(float u, float v, Vector2 c, int ch)
        {
            float d = new Vector2((u - c.x) * Aspect, v - c.y).magnitude;
            if (ch != 0) return d;
            return d < 0.12f ? d / 1.35f : d - 0.12f + 0.12f / 1.35f;
        }

        /// <summary>The chapter region nearest this point and how far inside it this point is (0 at a border).</summary>
        static int Region(float u, float v, out float margin)
        {
            float d1 = 9f, d2 = 9f; int best = 0;
            for (int i = 0; i < RegionAt.Length + RegionExtra.Length; i++)
            {
                var c = i < RegionAt.Length ? RegionAt[i] : new Vector2(RegionExtra[i - RegionAt.Length].x, RegionExtra[i - RegionAt.Length].y);
                int ch = i < RegionAt.Length ? LandOf(i) : (int)RegionExtra[i - RegionAt.Length].z;
                float d = RegionDist(u, v, c, ch);   // the capital's region is wider near it: its road rings the lake
                if (d < d1) { if (ch != best) d2 = d1; d1 = d; best = ch; }
                else if (d < d2 && ch != best) d2 = d;
            }
            margin = d2 - d1;
            return best;
        }

        /// <summary>0 where the map is drawn, 1 where it is still blank (a chapter not yet reached), soft at the borders.</summary>
        static float Blank(float u, float v)
        {
            bool all = true; for (int i = 0; i < 10; i++) all &= chapterOpen[i];   // (XI has no land of its own)
            if (all) return 0f;
            // the edge wanders like wet paint, not straight across the paper
            float wu = u + ((Mathf.PerlinNoise(u * 9f + 4f, v * 7f + 11f) - 0.5f) * 0.09f + (Mathf.PerlinNoise(u * 31f + 2f, v * 23f + 6f) - 0.5f) * 0.03f) / Aspect;
            float wv = v + (Mathf.PerlinNoise(u * 9f + 14f, v * 7f + 1f) - 0.5f) * 0.09f + (Mathf.PerlinNoise(u * 31f + 12f, v * 23f + 16f) - 0.5f) * 0.03f;
            float near = 9f, far = 9f;   // to the nearest reached chapter, and to the nearest one not reached
            for (int i = 0; i < RegionAt.Length + RegionExtra.Length; i++)
            {
                var c = i < RegionAt.Length ? RegionAt[i] : new Vector2(RegionExtra[i - RegionAt.Length].x, RegionExtra[i - RegionAt.Length].y);
                int ch = i < RegionAt.Length ? LandOf(i) : (int)RegionExtra[i - RegionAt.Length].z;
                float d = RegionDist(wu, wv, c, ch);
                if (chapterOpen[ch]) near = Mathf.Min(near, d); else far = Mathf.Min(far, d);
            }
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(0.5f + (near - far) / 0.1f));
        }

        static int OpenMask() { int m = 0; for (int i = 0; i < chapterOpen.Length; i++) if (chapterOpen[i]) m |= 1 << i; return m; }

        /// <summary>A voyage's dashed route shows once the chapter it leads to is reached.</summary>
        static bool VoyageShown(int i) { return i >= 0 && i < VoyageLeg.Length && chapterOpen[VoyageLeg[i] + 1]; }

        /// <summary>The roads between chapters as inked lines (u, v), each with the chapter it leads to; built from the
        /// stage counts in ReadProgress so they meet each chapter's first and last stones.</summary>
        [AutoStaticsCleanup] static List<Vector2[]> travelRoads = new List<Vector2[]>();
        [AutoStaticsCleanup] static List<int> travelRoadTo = new List<int>();
        static readonly int[] stagesIn = new int[11];

        static int StagesIn(int chapter) { return chapter >= 0 && chapter < stagesIn.Length && stagesIn[chapter] > 0 ? stagesIn[chapter] : 18; }

        static void BuildTravelRoads()
        {
            travelRoads.Clear(); travelRoadTo.Clear();
            if (world3D) return;   // its roads are in the ground
            for (int i = 0; i < Legs.Length && i + 1 < RegionAt.Length; i++)
            {
                var L = Legs[i];
                var from = RoadStop(i, StagesIn(i) - 1, StagesIn(i)); var to = RoadStop(i + 1, 0, StagesIn(i + 1));
                var a = new List<Vector2> { from }; a.AddRange(L.walk);
                if (L.sea == null) { a.Add(to); travelRoads.Add(a.ToArray()); travelRoadTo.Add(i + 1); continue; }
                a.Add(L.sea[0]); travelRoads.Add(a.ToArray()); travelRoadTo.Add(i + 1);
                var b = new List<Vector2> { L.sea[L.sea.Length - 1] }; b.AddRange(L.walk2); b.Add(to);
                travelRoads.Add(b.ToArray()); travelRoadTo.Add(i + 1);
            }
        }

        /// <summary>Which chapters the player has reached: any stage of it open.</summary>
        static void ReadProgress()
        {
            // stones in each chapter's own loop: its city stages (plus every chapter's homecomings, in the capital's)
            for (int i = 0; i < stagesIn.Length; i++) stagesIn[i] = 0;
            bool anyCity = false;
            foreach (var s0 in MapStages)
            {
                if (s0 == null || s0.chapter < 0 || s0.chapter >= stagesIn.Length) continue;
                if (CityOf(s0) != null) { anyCity = true; continue; }   // a city with its own map: one gate stone stands for all of them
                if (s0.AtHome) stagesIn[0]++;
                else if (s0.chapter == 0 || (!s0.OnRoad && !s0.AtSea)) stagesIn[s0.chapter]++;
            }
            if (anyCity) stagesIn[0]++;
            BuildTravelRoads();
            BuildPlaces();
            if (city != null) BuildCityPlaces();   // on a city's map, only its own stones, at their spots in the city
            for (int i = 0; i < chapterOpen.Length; i++) chapterOpen[i] = i == 0;
            var st = Game.DB.stages;
            for (int i = 0; i < st.Count; i++)
                if (st[i] != null && st[i].InCampaign && Game.IsStageOpen(i)) chapterOpen[ChapterRegion(st[i].chapter)] = true;
            if (previewAll || actShown != 0) for (int i = 0; i < chapterOpen.Length; i++) chapterOpen[i] = true;   // Test Mode preview: the whole map
        }

        // ---------------------------------------------------------------------
        // the relief
        // ---------------------------------------------------------------------

        static Vector2 VolcanoAt = new Vector2(0.215f, 0.63f), Volcano2At = new Vector2(0.20f, 0.68f);   // the twin volcanoes west of the lake
        static readonly Vector2 CloudPeakAt = new Vector2(0.655f, 0.285f);

        /// <summary>Height of the land in world units at a point (0 at sea, in the lakes and in blank regions).</summary>
        static float Height(float u, float v, float f)
        {
            if (world3D && landData != null) return Raw3D(u, v) * Mathf.Clamp01(1f - Blank(u, v) * 2f);
            if (f <= 0f) return 0f;
            float m; int reg = Region(u, v, out m);
            float n1 = Mathf.PerlinNoise(u * 9f + 1.3f, v * 9f + 7.1f), n2 = Mathf.PerlinNoise(u * 23f + 5f, v * 23f + 1f);
            float coast = Mathf.SmoothStep(0f, 1f, f / 0.025f);
            float h = coast * (0.05f + n1 * 0.07f + n2 * 0.03f);
            float inland = Mathf.SmoothStep(0f, 1f, (f - 0.025f) / 0.08f);
            float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(u * 14f + 3f, v * 14f + 7f) * 2f - 1f);
            ridge *= ridge;
            // highlands round the lake and south; low coasts, swamps and flat limestone in the east; the Amazon flat
            float mount = reg == 0 || reg == 1 || reg == 2 ? 0.6f : reg == 3 ? 0.7f : reg == 9 ? 0.45f : reg == 5 ? 0.18f : reg == 6 ? 0.05f : reg == 4 ? 0.08f : reg == 8 ? 0.06f : 0.3f;
            h += inland * ridge * 0.6f * mount;
            if (reg == 6 || reg == 8) h *= 0.55f;   // swamp and river forest lie low
            // the Andes: a high spine down the southern continent's west side
            var p = new Vector2(u * Aspect, v);
            float andes = SegDist(p, IncaRoad) - 0.012f;
            if (v < 0.36f) h += Mathf.Exp(-andes * andes / (0.04f * 0.04f)) * (0.9f + Mathf.Pow(Mathf.PerlinNoise(u * 40f, v * 40f), 3f) * 0.6f) * Mathf.SmoothStep(0f, 1f, (0.36f - v) / 0.06f);
            // the twin volcanoes, each with a crater
            foreach (var vc in new[] { VolcanoAt, Volcano2At })
            {
                float dv = new Vector2((u - vc.x) * Aspect, v - vc.y).magnitude;
                h += 0.95f * Mathf.Exp(-dv * dv / (0.024f * 0.024f)) - 0.25f * Mathf.Exp(-dv * dv / (0.005f * 0.005f));
            }
            // a crater in the northern Andes: a ring of peaks round a hollow, always under cloud
            float de = new Vector2((u - CloudPeakAt.x) * Aspect, v - CloudPeakAt.y).magnitude;
            h += 0.4f * Mathf.Exp(-Mathf.Pow((de - 0.018f) / 0.008f, 2f)) - 0.3f * Mathf.Exp(-de * de / (0.012f * 0.012f));
            // a low basin round the lake, and the island city low and flat
            float lk = new Vector2((u - LakeAt.x) * Aspect / LakeRX, (v - LakeAt.y) / LakeRY).magnitude;
            h *= Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(0f, 1f, (lk - 1.1f) / 1.2f));
            float dc = new Vector2((u - LakeAt.x) * Aspect, v - LakeAt.y).magnitude;
            if (dc < CityR * 1.2f) h = 0.035f;
            h = Mathf.Max(0f, h);
            // unreached chapters stay flat paper: no relief past the middle of the fade (no ghost bumps on the blank)
            float bl = Blank(u, v);
            return h * Mathf.Clamp01(1f - bl * 2f);
        }

        // ---------------------------------------------------------------------
        // how the land rises as the roll passes (the tiles themselves are in CampaignMapView)
        // ---------------------------------------------------------------------

        class Group { public Transform t; public Vector3 anchor; public float k; public int chapter; }
        readonly List<Group> groups = new List<Group>();   // each chapter's miniatures, popping up together
        float riseR = -99f;                                // the line (parchment x) the land has risen up to

        /// <summary>The land rises behind the roll (up to parchment x R); each chapter's miniatures pop up a moment
        /// after the land under them, or once a newly reached chapter's land is up.</summary>
        void ApplyLand(float R)
        {
            riseR = R;
            if (worldRoot == null) return;
            foreach (var g in groups)
            {
                float px = (g.anchor.x - viewC.x) * viewS;
                float k = Mathf.Clamp01((R - px - 0.9f) / 0.9f);
                if (Revealing(g.chapter)) k = Mathf.Clamp01((revealRise - 0.45f) / 0.55f);   // a new chapter's miniatures pop once its land is up
                float s = k <= 0f ? 0f : k >= 1f ? 1f : 1f + Mathf.Sin(k * Mathf.PI) * 0.18f;
                if (g.k <= 0f && k > 0f && Mathf.Abs(px) < MapW * 0.5f) AudioManager.I.Sfx("flip");   // a papery pop as each chapter stands up
                g.k = k;
                g.t.gameObject.SetActive(k > 0f);
                g.t.localScale = new Vector3(1f, Mathf.Max(0.001f, k >= 1f ? 1f : s * k), 1f);
            }
            lastR = -99f;   // refold the tiles
        }

        /// <summary>The point on the map at u, v, on top of the land at full height (world units, under worldRoot).</summary>
        static Vector3 MapPoint(float u, float v)
        {
            var w = WorldAt(u, v);
            return new Vector3(w.x, 0.009f + Height(u, v, Land(u, v)), w.z);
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
            var wood = RenderKit.Lit(null, new Color32(120, 86, 56, 255), 0.2f);
            var thatch = RenderKit.Lit(null, new Color32(186, 150, 90, 255), 0.15f);
            var maize = RenderKit.Lit(null, new Color32(204, 176, 74, 255), 0.15f);
            var field = RenderKit.Lit(null, new Color32(104, 140, 66, 255), 0.15f);
            var mossy = RenderKit.Lit(null, new Color32(132, 140, 112, 255), 0.25f);
            var cloud = RenderKit.Lit(null, new Color32(244, 240, 232, 255), 0.1f);
            var ash = RenderKit.Lit(null, new Color32(60, 50, 44, 255), 0.2f);

            for (int c = 0; c < RegionAt.Length && actShown == 0; c++)
            {
                if (!chapterOpen[c]) continue;
                var g = new GameObject("Chapter" + (c + 1)).transform;
                g.SetParent(worldRoot, false);
                groups.Add(new Group { t = g, anchor = MapPoint(RegionAt[c].x, RegionAt[c].y), chapter = c });
                if (PaintedMarks(g, c)) continue;   // Muse's pictures (CampaignMapMarks); the block miniatures stand in without them
                switch (c)
                {
                    case 0: Tonatitlan(g, stone, plaster, red, gold); Forest(g, 0, 22, new Color32(78, 110, 58, 255)); break;
                    case 1: Forest(g, 1, 60, new Color32(52, 92, 50, 255)); Village(g, wood, ash, 0.455f, 0.745f, true); break;
                    case 2: LakeCity(g, stone, plaster, red, Lake2At, Lake2R); Forest(g, 2, 24, new Color32(66, 104, 56, 255)); break;
                    case 3: Fields(g, maize, field, 0.140f, 0.485f); BallCourt(g, stone, 0.175f, 0.515f); StepPyramid(g, stone, red, 0.155f, 0.520f, 3, 0.16f); Forest(g, 3, 16, new Color32(84, 110, 60, 255)); break;
                    case 4: StepPyramid(g, plaster, red, 0.817f, 0.650f, 5, 0.2f); Observatory(g, plaster, 0.830f, 0.665f); Forest(g, 4, 70, new Color32(46, 100, 54, 255)); break;
                    case 5: Stilts(g, wood, thatch, 0.578f, 0.785f); Forest(g, 5, 18, new Color32(70, 118, 66, 255)); break;
                    case 6: JaguarHead(g, mossy, 0.620f, 0.560f, 1f); JaguarHead(g, mossy, 0.635f, 0.540f, 0.75f); JaguarHead(g, mossy, 0.605f, 0.540f, 0.7f); Forest(g, 6, 40, new Color32(40, 76, 52, 255)); break;
                    case 7: Terraces(g, field, 0.680f, 0.172f); RopeBridge(g, wood, 0.660f, 0.235f); StepPyramid(g, stone, red, 0.670f, 0.200f, 3, 0.14f); Clouds(g, cloud, CloudPeakAt.x, CloudPeakAt.y); Forest(g, 7, 14, new Color32(96, 116, 70, 255)); break;
                    case 8: Forest(g, 8, 110, new Color32(36, 92, 48, 255)); Ruin(g, mossy, 0.880f, 0.165f); break;
                    case 9: StepPyramid(g, stone, red, 0.470f, 0.560f, 6, 0.34f); Forest(g, 9, 14, new Color32(84, 112, 62, 255)); break;
                }
                FinishGroup(g, MapPoint(RegionAt[c].x, RegionAt[c].y));
            }
        }

        // the landmarks were sized for the old one-screen map; on the 4x4 world a chapter fills the paper, so they
        // stand this much bigger round their chapter's heart
        const float MiniScale = 2.5f;

        /// <summary>Spreads and enlarges a chapter's landmarks round its heart (MiniScale), keeps each on the ground,
        /// and has each fold down near the paper's frame. The forest chunks are already at size.</summary>
        void FinishGroup(Transform g, Vector3 anchor)
        {
            for (int i = 0; i < g.childCount; i++)
            {
                var ch = g.GetChild(i);
                if (ch.name == "Trees") { Fold(ch, 1.6f); continue; }
                var p = ch.localPosition;
                float u0 = p.x / WorldW + 0.5f, v0 = p.z / WorldH + 0.5f;
                float ground0 = 0.009f + Height(u0, v0, Land(u0, v0));
                var np = new Vector3(anchor.x + (p.x - anchor.x) * MiniScale, 0f, anchor.z + (p.z - anchor.z) * MiniScale);
                float u1 = np.x / WorldW + 0.5f, v1 = np.z / WorldH + 0.5f;
                float ground1 = Land(u1, v1) > 0f ? 0.009f + Height(u1, v1, Land(u1, v1)) : 0.009f;
                np.y = ground1 + (p.y - ground0) * MiniScale;
                ch.localPosition = np;
                ch.localScale *= MiniScale;
                Fold(ch, 0.3f);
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
                float w = 0.22f - i * 0.045f;
                Mini("PyramidTier", Meshes.Box(w, 0.05f, w, 1f), stone, g, new Vector3(c.x, y + i * 0.05f, c.z));
            }
            Mini("Shrine", Meshes.Box(0.05f, 0.05f, 0.05f, 1f), red, g, new Vector3(c.x, y + 0.2f, c.z));
            Mini("Crest", Meshes.Pyramid(0.05f, 0.04f), gold, g, new Vector3(c.x, y + 0.25f, c.z));
            var water = RenderKit.Lit(null, new Color32(34, 96, 132, 255), 0.92f);
            var lake = Piece("LakeWater", Meshes.Disc(1f, 40, 1f), water, worldRoot);
            if (painting != null) lake.GetComponent<MeshRenderer>().enabled = false;   // the painting has its own water
            lake.transform.position = new Vector3(c.x, 0.013f, c.z);   // just above the flat painted tile
            lake.transform.localScale = new Vector3(LakeRX * WorldH * 1.12f, 1f, LakeRY * WorldH * 1.12f);
            Fold(lake.transform, LakeRX * WorldH * 1.12f);
            var rng = new System.Random(11);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.3f, r = 0.125f + (float)rng.NextDouble() * 0.035f;
                Mini("House", Meshes.Box(0.04f, 0.035f, 0.04f, 1f), plaster, g, new Vector3(c.x + Mathf.Cos(a) * r, y, c.z + Mathf.Sin(a) * r * 0.8f), a * Mathf.Rad2Deg);
            }
            foreach (var ang in new[] { 90f, 200f, 330f })
            {
                var d = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                float len = (Mathf.Lerp(LakeRY * WorldH, LakeRX * WorldH, Mathf.Abs(d.x)) - CityR * WorldH * 0.9f) / MiniScale;
                var cw = Mini("Causeway", Meshes.Box(0.035f, 0.015f, len, 1f), stone, g, new Vector3(c.x, 0.006f, c.z) + d * (len * 0.5f + 0.1f));
                cw.transform.rotation = Quaternion.LookRotation(d);
            }
        }

        /// <summary>A small lake city (Tetzcatlan): its water, a low pyramid and a ring of houses on the shore.</summary>
        void LakeCity(Transform g, Material stone, Material plaster, Material red, Vector2 at, float r)
        {
            var water = RenderKit.Lit(null, new Color32(62, 136, 172, 255), 0.92f);
            var c = MapPoint(at.x, at.y);
            var lake = Piece("LakeWater", Meshes.Disc(1f, 28, 1f), water, worldRoot);
            if (painting != null) lake.GetComponent<MeshRenderer>().enabled = false;   // the painting has its own water
            lake.transform.position = new Vector3(c.x, 0.013f, c.z);   // just above the flat painted tile
            lake.transform.localScale = new Vector3(r * WorldH * 1.1f, 1f, r * WorldH * 1.1f);
            Fold(lake.transform, r * WorldH * 1.1f);
            var shore = MapPoint(at.x + r * 1.6f / Aspect, at.y);
            for (int i = 0; i < 3; i++) Mini("Tier", Meshes.Box(0.12f - i * 0.03f, 0.04f, 0.12f - i * 0.03f, 1f), stone, g, shore + Vector3.up * (i * 0.04f));
            Mini("Shrine", Meshes.Box(0.035f, 0.035f, 0.035f, 1f), red, g, shore + Vector3.up * 0.12f);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                var p = MapPoint(at.x + Mathf.Cos(a) * r * 1.35f / Aspect, at.y + Mathf.Sin(a) * r * 1.35f);
                Mini("House", Meshes.Box(0.035f, 0.03f, 0.035f, 1f), plaster, g, p, a * Mathf.Rad2Deg);
            }
        }

        /// <summary>A step pyramid: tiers, a shrine on top.</summary>
        void StepPyramid(Transform g, Material stone, Material top, float u, float v, int tiers, float width)
        {
            var at = MapPoint(u, v);
            float step = width / (tiers + 1.5f);
            for (int i = 0; i < tiers; i++) Mini("Tier", Meshes.Box(width - i * step, 0.045f, width - i * step, 1f), stone, g, at + Vector3.up * (i * 0.045f));
            Mini("Shrine", Meshes.Box(step * 1.2f, 0.04f, step * 1.2f, 1f), top, g, at + Vector3.up * (tiers * 0.045f));
        }

        /// <summary>Ek'chan's observatory: a round tower with a dome.</summary>
        void Observatory(Transform g, Material plaster, float u, float v)
        {
            var at = MapPoint(u, v);
            Mini("Tower", Meshes.Cylinder(0.035f, 0.09f, 14, 1f), plaster, g, at);
            Mini("Dome", Meshes.Blob(0.036f, 12, 5), plaster, g, at + Vector3.up * 0.09f);
        }

        /// <summary>Maize fields: a patchwork of flat plots.</summary>
        void Fields(Transform g, Material maize, Material green, float u, float v)
        {
            var rng = new System.Random(21);
            for (int i = 0; i < 9; i++)
            {
                var at = MapPoint(u + ((i % 3) - 1) * 0.012f, v + ((i / 3) - 1) * 0.016f);
                Mini("Plot", Meshes.Box(0.1f, 0.012f, 0.14f, 1f), rng.NextDouble() < 0.5 ? maize : green, g, at, 8f);
            }
        }

        /// <summary>A ball court: an I-shaped sunken court between two banks.</summary>
        void BallCourt(Transform g, Material stone, float u, float v)
        {
            var at = MapPoint(u, v);
            Mini("CourtBankL", Meshes.Box(0.03f, 0.04f, 0.16f, 1f), stone, g, at + new Vector3(-0.05f, 0f, 0f));
            Mini("CourtBankR", Meshes.Box(0.03f, 0.04f, 0.16f, 1f), stone, g, at + new Vector3(0.05f, 0f, 0f));
            Mini("CourtEnds", Meshes.Box(0.13f, 0.02f, 0.03f, 1f), stone, g, at + new Vector3(0f, 0f, 0.09f));
            Mini("CourtEnds", Meshes.Box(0.13f, 0.02f, 0.03f, 1f), stone, g, at + new Vector3(0f, 0f, -0.09f));
        }

        /// <summary>A small village of huts (burned: dark, roofless) by the jungle road.</summary>
        void Village(Transform g, Material wood, Material ash, float u, float v, bool burned)
        {
            var rng = new System.Random(31);
            for (int i = 0; i < 6; i++)
            {
                var at = MapPoint(u + ((float)rng.NextDouble() - 0.5f) * 0.03f, v + ((float)rng.NextDouble() - 0.5f) * 0.03f);
                Mini("Hut", Meshes.Cylinder(0.025f, 0.03f, 8, 1f), burned ? ash : wood, g, at);
                if (!burned) Mini("Roof", Meshes.Pyramid(0.035f, 0.03f), wood, g, at + Vector3.up * 0.03f);
            }
        }

        /// <summary>Chalchapan's stilt houses along the shore, standing over the water on poles.</summary>
        void Stilts(Transform g, Material wood, Material thatch, float u, float v)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f;
                var p = MapPoint(u + Mathf.Cos(a) * 0.012f + i * 0.003f, v + Mathf.Sin(a) * 0.012f);
                p.y = Mathf.Max(p.y, 0.01f);
                Mini("Poles", Meshes.Box(0.02f, 0.05f, 0.02f, 1f), wood, g, new Vector3(p.x, 0.006f, p.z));
                Mini("Hut", Meshes.Box(0.045f, 0.03f, 0.04f, 1f), wood, g, new Vector3(p.x, 0.05f, p.z), a * 40f);
                Mini("Roof", Meshes.Pyramid(0.04f, 0.03f), thatch, g, new Vector3(p.x, 0.08f, p.z));
            }
        }

        /// <summary>An Olmec jaguar head: a great carved stone head with two round ears, half sunk in the swamp.</summary>
        void JaguarHead(Transform g, Material stone, float u, float v, float s)
        {
            var at = MapPoint(u, v);
            var head = Mini("JaguarHead", Meshes.Blob(0.07f * s, 12, 7), stone, g, at + Vector3.up * 0.03f * s);
            head.transform.localScale = new Vector3(1.1f, 0.95f, 1f);
            foreach (var x in new[] { -0.05f, 0.05f }) Mini("Ear", Meshes.Blob(0.024f * s, 8, 4), stone, g, at + new Vector3(x * s, 0.1f * s, 0f));
            Mini("Muzzle", Meshes.Blob(0.03f * s, 8, 4), stone, g, at + new Vector3(0f, 0.025f * s, -0.055f * s));
        }

        /// <summary>Intipacha's terraced fields stepping down a slope.</summary>
        void Terraces(Transform g, Material green, float u, float v)
        {
            var at = MapPoint(u, v);
            for (int i = 0; i < 5; i++) Mini("Terrace", Meshes.Box(0.2f - i * 0.025f, 0.03f, 0.05f, 1f), green, g, at + new Vector3(0f, i * 0.03f, i * 0.035f));
        }

        /// <summary>A rope bridge over a gorge on the great road.</summary>
        void RopeBridge(Transform g, Material wood, float u, float v)
        {
            var at = MapPoint(u, v);
            var b = Mini("Bridge", Meshes.Box(0.22f, 0.01f, 0.03f, 1f), wood, g, at + Vector3.up * 0.06f, 70f);
            Mini("Post", Meshes.Box(0.015f, 0.08f, 0.015f, 1f), wood, g, at + b.transform.right * 0.11f);
            Mini("Post", Meshes.Box(0.015f, 0.08f, 0.015f, 1f), wood, g, at - b.transform.right * 0.11f);
        }

        Transform clouds;
        /// <summary>A bank of cloud over the crater in the northern Andes.</summary>
        void Clouds(Transform g, Material cloud, float u, float v)
        {
            clouds = new GameObject("Clouds").transform; clouds.SetParent(g, false);
            var at = MapPoint(u, v);
            var rng = new System.Random(9);
            for (int i = 0; i < 7; i++)
            {
                var p = at + new Vector3(((float)rng.NextDouble() - 0.5f) * 0.4f, 0.35f + (float)rng.NextDouble() * 0.1f, ((float)rng.NextDouble() - 0.5f) * 0.3f);
                var c = Piece("Cloud", Meshes.Blob(0.06f + (float)rng.NextDouble() * 0.05f, 10, 40 + i), cloud, clouds);
                c.transform.position = p; c.transform.localScale = new Vector3(1.6f, 0.7f, 1.1f);
            }
        }

        /// <summary>An overgrown step-temple half lost in the forest.</summary>
        void Ruin(Transform g, Material stone, float u, float v)
        {
            var at = MapPoint(u, v);
            for (int i = 0; i < 3; i++) Mini("RuinTier", Meshes.Box(0.14f - i * 0.035f, 0.04f, 0.14f - i * 0.035f, 1f), stone, g, at + Vector3.up * (i * 0.04f), 18f);
        }

        /// <summary>Miniature trees scattered over a region's land, merged in chunks of about two world units (crowns and
        /// trunks), so each chunk can fold down and hide near the paper's frame on its own.</summary>
        void Forest(Transform g, int region, int count, Color crownCol)
        {
            count *= 6;                     // the 4x4 world has many times the land per chapter
            const float TreeScale = 2.2f;
            var rng = new System.Random(1000 + region * 37);
            var chunks = new Dictionary<Vector2Int, List<Vector3>>();
            int placed = 0, tries = 0;
            while (placed < count && tries < count * 50)
            {
                tries++;
                float u = RegionAt[region].x + ((float)rng.NextDouble() - 0.5f) * 0.24f;
                float v = RegionAt[region].y + ((float)rng.NextDouble() - 0.5f) * 0.26f;
                float f = Land(u, v), m;
                if (f < 0.01f || Region(u, v, out m) != region || m < 0.012f) continue;
                float h = Height(u, v, f);
                if (h > 0.35f) continue;   // not on the peaks
                if (InLake(u, v) || new Vector2((u - LakeAt.x) * Aspect / LakeRX, (v - LakeAt.y) / LakeRY).magnitude < 1.4f) continue;
                if (new Vector2((u - RegionAt[region].x) * Aspect, v - RegionAt[region].y).magnitude < 0.03f) continue;   // keep the landmark clear
                var at = MapPoint(u, v);
                var key = new Vector2Int(Mathf.FloorToInt(at.x / 2f), Mathf.FloorToInt(at.z / 2f));
                List<Vector3> list;
                if (!chunks.TryGetValue(key, out list)) { list = new List<Vector3>(); chunks[key] = list; }
                list.Add(at);
                placed++;
            }
            var crownMat = RenderKit.Lit(null, crownCol, 0.15f);
            var trunkMat = RenderKit.Lit(null, new Color32(84, 60, 40, 255), 0.15f);
            foreach (var kv in chunks)
            {
                var centre = new Vector3((kv.Key.x + 0.5f) * 2f, 0f, (kv.Key.y + 0.5f) * 2f);
                var chunk = new GameObject("Trees").transform;
                chunk.SetParent(g, false); chunk.localPosition = centre;
                var cv = new List<Vector3>(); var cn = new List<Vector3>(); var ct = new List<int>();
                var tv = new List<Vector3>(); var tn = new List<Vector3>(); var tt = new List<int>();
                foreach (var at in kv.Value)
                {
                    float s = (0.7f + (float)rng.NextDouble() * 0.4f) * TreeScale;
                    var local = at - centre;
                    AddCylinder(tv, tn, tt, local, 0.01f * s, 0.06f * s, 5);
                    AddCrown(cv, cn, ct, local + Vector3.up * 0.05f * s, 0.05f * s, 0.09f * s, 7);
                }
                Merged("Crowns", cv, cn, ct, crownMat, chunk);
                Merged("Trunks", tv, tn, tt, trunkMat, chunk);
            }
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

        /// <summary>Little life on the finished map: the cloud over the Andes crater drifts.</summary>
        void AnimateMap(float time)
        {
            RockFoes(time);
            if (clouds != null)
                for (int i = 0; i < clouds.childCount; i++)
                {
                    var c = clouds.GetChild(i);
                    c.localPosition += new Vector3(Mathf.Sin(time * 0.3f + i) * 0.0004f, 0f, Mathf.Cos(time * 0.25f + i * 1.7f) * 0.0003f);
                }
        }
    }
}
