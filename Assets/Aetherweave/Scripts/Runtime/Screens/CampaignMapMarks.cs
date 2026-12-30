using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Muse's painted landmarks on the world map (29 Dec, Batch 2): each place, clumps of trees, the harbours, Aldent's ships and a cloud,
    /// as pictures that stand on the map facing the camera (its angle never changes). They fold down near the frame and pop up with
    /// their chapter like the block miniatures, which still stand in where a picture is missing. Pictures: Tools/art/map_marks.py.
    /// </summary>
    public partial class CampaignMapScreen
    {
        /// <summary>A chapter's landmark: its picture, where its middle stands, how wide it is (world units) and how much of the square it fills.</summary>
        struct Mark { public string pic; public float u, v, w, tall; public Mark(string pic, float u, float v, float w, float tall) { this.pic = pic; this.u = u; this.v = v; this.w = w; this.tall = tall; } }

        static readonly Mark[] ChapterMark =
        {
            new Mark("mark_tonatitlan", 0.3f, 0.622f, 2.3f, 0.68f),
            new Mark("mark_jungle_village", 0.4775f, 0.7375f, 1.7f, 0.89f),
            new Mark("mark_tetzcatlan", 0.336f, 0.842f, 1.9f, 0.71f),
            new Mark("mark_tlaxcatlan", 0.16f, 0.515f, 2.2f, 0.87f),
            new Mark("mark_ekchan", 0.825f, 0.665f, 2.3f, 0.7f),
            new Mark("mark_chalchapan", 0.585f, 0.79f, 2.1f, 0.73f),
            new Mark("mark_olmec", 0.622f, 0.56f, 2.1f, 0.51f),
            new Mark("mark_intipacha", 0.675f, 0.205f, 2.3f, 0.78f),
            new Mark("mark_paranatuba", 0.885f, 0.18f, 2.2f, 0.97f),
            new Mark("mark_ehecatepec", 0.47f, 0.575f, 2.7f, 0.84f),
        };
        // clumps of trees in each chapter: which, and how many
        static readonly string[] ChapterTrees = { "trees_jungle", "trees_jungle", "trees_pine", "trees_pine", "trees_jungle", "trees_palm", "trees_jungle", "trees_pine", "trees_jungle", "trees_pine" };
        static readonly int[] TreeClumps = { 7, 14, 9, 7, 13, 9, 11, 6, 18, 6 };

        [AutoStaticsCleanup] static Dictionary<string, Material> markMats;
        class TreeCard { public Transform t; public float w; }
        readonly List<TreeCard> treeCards = new List<TreeCard>();
        readonly List<Folder> landmarks = new List<Folder>();   // bigger from far off (SizeFoes)

        /// <summary>A picture's material (null when it isn't there). Kept for the session.</summary>
        static Material MarkMat(string pic)
        {
            if (markMats == null) markMats = new Dictionary<string, Material>();
            Material m;
            if (markMats.TryGetValue(pic, out m)) return m;
            var ta = Resources.Load<TextAsset>("MapArt/" + pic);
            if (ta != null)
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (t.LoadImage(ta.bytes)) { t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 2; m = RenderKit.Unlit(t, new Color(0.97f, 0.95f, 0.92f, 1f), 2950); }
                else Object.Destroy(t);
                Resources.UnloadAsset(ta);
            }
            markMats[pic] = m;
            return m;
        }

        /// <summary>Stands a picture on the map, its middle over a point: it leans back to face the camera, its foot on the ground.</summary>
        Transform MarkCard(string pic, Transform parent, Vector3 at, float w, float tall)
        {
            var mat = MarkMat(pic);
            if (mat == null) return null;
            var g = new GameObject(pic).transform; g.SetParent(parent, false);
            g.localPosition = new Vector3(at.x, at.y + 0.03f, at.z - 0.5f * w * tall * Mathf.Sin(Pitch * Mathf.Deg2Rad));
            var q = Piece("Picture", Meshes.Quad(w, w, 0f), mat, g);
            q.transform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
            var r = q.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        /// <summary>A chapter's landmark and trees as pictures. False: no picture, so the block miniatures stand in.</summary>
        bool PaintedMarks(Transform g, int c)
        {
            if (c >= ChapterMark.Length || MarkMat(ChapterMark[c].pic) == null) return false;
            var k = ChapterMark[c];
            landmarks.Add(Fold(MarkCard(k.pic, g, MapPoint(k.u, k.v), k.w, k.tall), 0.5f));
            if (c == 7)
            {
                // the crater in the northern Andes, a bank of cloud drifting before it
                var vo = MarkCard("mark_volcano", g, MapPoint(CloudPeakAt.x, CloudPeakAt.y), 2.1f, 1f); if (vo != null) Fold(vo, 0.5f);
                clouds = new GameObject("Clouds").transform; clouds.SetParent(g, false); clouds.localPosition = MapPoint(CloudPeakAt.x, CloudPeakAt.y);
                MarkCard("cloud_1", clouds, new Vector3(-0.8f, 0.35f, -0.5f), 1.1f, 0.62f);
                MarkCard("cloud_2", clouds, new Vector3(0.9f, 0.4f, 0.1f), 1.4f, 0.23f);
                Fold(clouds, 0.8f);
            }
            if (MarkMat(ChapterTrees[c]) == null) return true;
            var rng = new System.Random(500 + c * 37);
            var spots = new List<Vector2>();
            for (int tries = 0; tries < 900 && spots.Count < TreeClumps[c]; tries++)
            {
                float u = RegionAt[c].x + ((float)rng.NextDouble() - 0.5f) * 0.24f, v = RegionAt[c].y + ((float)rng.NextDouble() - 0.5f) * 0.26f, f = Land(u, v), m;
                if (f < 0.02f || Region(u, v, out m) != c || m < 0.012f || Height(u, v, f) > 0.3f || InLake(u, v)) continue;
                if (new Vector2((u - LakeAt.x) * Aspect / LakeRX, (v - LakeAt.y) / LakeRY).magnitude < 1.6f) continue;
                var p = new Vector2((u - 0.5f) * WorldW, (v - 0.5f) * WorldH);
                if ((p - new Vector2((k.u - 0.5f) * WorldW, (k.v - 0.5f) * WorldH)).magnitude < k.w * 0.5f + 0.8f) continue;   // keep the landmark clear
                bool near = false; foreach (var o in spots) if ((o - p).sqrMagnitude < 1.4f) { near = true; break; }
                if (near) continue;
                spots.Add(p);
                float w = 0.85f + (float)rng.NextDouble() * 0.4f;
                var t = MarkCard(ChapterTrees[c], g, MapPoint(u, v), w, 0.9f);
                Fold(t, 0.35f);
                treeCards.Add(new TreeCard { t = t, w = w });
            }
            return true;
        }

        /// <summary>Once the missions' stones stand: trees that would cover one go.</summary>
        void ClearTreesFromStones()
        {
            var keep = new List<Vector3>();   // stones, enemy camps, and the places to play
            foreach (var h in hexes) keep.Add(h.top);
            foreach (var f in foes) if (f.t != null && f.t.parent == worldRoot) keep.Add(f.t.localPosition);
            if (actShown == 0) foreach (var s in SpotDefs()) keep.Add(WorldAt(s.at.x, s.at.y));
            foreach (var tc in treeCards)
                foreach (var at in keep)
                {
                    var d = at - tc.t.localPosition;
                    if (Mathf.Abs(d.x) > tc.w * 0.5f + 0.35f || d.z < -0.35f || d.z > tc.w + 0.45f) continue;
                    folders.RemoveAll(f => f.t == tc.t);
                    Object.Destroy(tc.t.gameObject);
                    break;
                }
            treeCards.Clear();
        }
    }
}
