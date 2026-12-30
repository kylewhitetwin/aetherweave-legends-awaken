using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// The world map as one 3D land of our own (Kyle, 30 Dec): it replaces Muse's painted world in the look of the 3D city. Everything is
    /// built offline (Tools/art/world3d): the ground's pictures with every shadow in them, the ten places, the trees, roads and bridges with their
    /// light baked in, and where each mission stands. The game only draws it: no lights, no work on the processor (the shaders fold the land
    /// at the paper's edge, raise it behind the roll and leave lands not reached yet as bare paper).
    /// Canon: Tonatitlan has three causeways, north, south and west; the east is open water and canoes. Intipacha stands among its mountains.
    /// Without the files, or on a device that can't draw them, Muse's painted world stands in (CampaignMapPainting).
    /// </summary>
    public partial class CampaignMapScreen
    {
        // =====================================================================
        // the land's own numbers (world_land.bytes)
        // =====================================================================

        class LandData
        {
            public int w, h; public short[] height, shore;                    // thousandths of a world unit
            public Vector2[] node; public List<Vector3>[] next;                // the roads and voyages: from each point to (point, length, 1 at sea)
            public Dictionary<string, Vector3> stone = new Dictionary<string, Vector3>();   // stage id ("gate": the capital) to x, z and what it stands on: 0 ground, 1 a deck, 2 an islet

            float Grid(short[] g, float u, float v)
            {
                float x = Mathf.Clamp01(u) * (w - 1), y = Mathf.Clamp01(v) * (h - 1);
                int i = Mathf.Min(w - 2, (int)x), j = Mathf.Min(h - 2, (int)y); float fx = x - i, fy = y - j; int k = j * w + i;
                return Mathf.Lerp(Mathf.Lerp(g[k], g[k + 1], fx), Mathf.Lerp(g[k + w], g[k + w + 1], fx), fy) * 0.001f;
            }
            public float Height(float u, float v) { return Mathf.Max(0f, Grid(height, u, v)); }
            public float Shore(float u, float v) { return Grid(shore, u, v); }
        }
        [AutoStaticsCleanup] static LandData landData;
        [AutoStaticsCleanup] static bool world3D;     // the open world map is the 3D one
        [AutoStaticsCleanup] static bool oldWorld;    // Test Mode: look at Muse's painted world instead

        static byte[] Unzip(byte[] z)
        {
            using (var from = new GZipStream(new MemoryStream(z), CompressionMode.Decompress))
            using (var to = new MemoryStream()) { from.CopyTo(to); return to.ToArray(); }
        }

        static LandData ReadLand(byte[] zipped)
        {
            var d = Unzip(zipped);
            if (d.Length < 13 || d[0] != 'L' || d[4] != '1') throw new System.Exception("not a land");
            var L = new LandData(); int at = 5;
            L.w = System.BitConverter.ToInt32(d, at); L.h = System.BitConverter.ToInt32(d, at + 4); at += 8;
            int n = L.w * L.h;
            L.height = new short[n]; L.shore = new short[n];
            System.Buffer.BlockCopy(d, at, L.height, 0, n * 2); at += n * 2;
            System.Buffer.BlockCopy(d, at, L.shore, 0, n * 2); at += n * 2;
            L.node = new Vector2[System.BitConverter.ToInt32(d, at)]; at += 4;
            L.next = new List<Vector3>[L.node.Length];
            for (int i = 0; i < L.node.Length; i++) { L.node[i] = new Vector2(System.BitConverter.ToSingle(d, at), System.BitConverter.ToSingle(d, at + 4)); at += 8; L.next[i] = new List<Vector3>(); }
            int ne = System.BitConverter.ToInt32(d, at); at += 4;
            for (int i = 0; i < ne; i++)
            {
                int a = Short(d, at), b = Short(d, at + 2); int sea = d[at + 4]; at += 5;
                float l = (L.node[a] - L.node[b]).magnitude;
                L.next[a].Add(new Vector3(b, l, sea)); L.next[b].Add(new Vector3(a, l, sea));
            }
            int ns = System.BitConverter.ToInt32(d, at); at += 4;
            for (int i = 0; i < ns; i++)
            {
                int len = d[at]; string id = System.Text.Encoding.UTF8.GetString(d, at + 1, len); at += 1 + len;
                L.stone[id] = new Vector3(System.BitConverter.ToSingle(d, at), System.BitConverter.ToSingle(d, at + 4), d[at + 8]); at += 9;
            }
            return L;
        }

        /// <summary>Whether this device can draw the 3D world and its files are here.</summary>
        static bool Has3DWorld()
        {
            if (!SystemInfo.supports2DArrayTextures) return false;
            foreach (var s in new[] { "WorldGround", "WorldModel" }) { var sh = Resources.Load<Shader>("Shaders/" + s); if (sh == null || !sh.isSupported) return false; }
            if (landData == null)
            {
                var f = Resources.Load<TextAsset>("MapArt/world_land");
                if (f == null || Resources.Load<TextAsset>("MapArt/world_model") == null || Resources.Load<TextAsset>("MapArt/world_over") == null) return false;
                try { landData = ReadLand(f.bytes); } catch (System.Exception e) { Debug.LogWarning("The 3D world's land didn't load: " + e.Message); return false; }
                Resources.UnloadAsset(f);
            }
            return true;
        }

        // =====================================================================
        // the two worlds: where things lie in each
        // =====================================================================

        static Vector2 At3(float x, float z) { return new Vector2(x / 64f + 0.5f, z / 40f + 0.5f); }

        class Atlas
        {
            public Vector2[] region; public Vector3[] extra; public Vector2 lake, volcano, volcano2; public Vector2[] finds, spots;
            public Vector2[][] fleet; public Vector2[] fleetWay, march;
        }
        [AutoStaticsCleanup] static Atlas painted;
        static readonly Atlas Ours = new Atlas
        {
            region = new[] { At3(-12.2f, 5f), At3(-2.6f, 10.8f), At3(-11.6f, 13.9f), At3(-22.4f, -1.4f), At3(22.8f, 9f), At3(10.2f, 13.7f), At3(9.6f, 2f), At3(13.1f, -10.7f), At3(24f, -13.4f), At3(-1.2f, 1.9f), At3(-12.2f, 5.4f) },
            extra = new[] { new Vector3(13.6f / 64f + 0.5f, -3.6f / 40f + 0.5f, 7f), new Vector3(-26f / 64f + 0.5f, 9.5f / 40f + 0.5f, 0f) },   // the neck of land on the way to Intipacha; the golden west beyond the volcanoes
            lake = At3(-12.2f, 5f), volcano = At3(-19.4f, 7.6f), volcano2 = At3(-23.6f, 11.4f),
            finds = new[] { At3(-17.8f, 2f), At3(-11.4f, 8.85f), At3(-10f, 2.2f), At3(-21.7f, 9.7f), At3(-6.2f, 6.6f) },   // in the order of Finds
            spots = new[] { At3(1.9f, 10.2f), At3(-17.6f, 14f), At3(-26.4f, 8.2f), At3(-8.8f, -0.4f) },                 // in the order of SpotDefs
            fleet = new[]
            {
                new[] { At3(27.4f, 18.4f) },
                new[] { At3(24.6f, 17.8f) },
                new[] { At3(21.6f, 17.6f), At3(23.8f, 18.5f) },
                new[] { At3(19.2f, 18.6f), At3(21.2f, 17.7f) },
                new[] { At3(14.6f, 18.6f), At3(15.4f, 15.6f), At3(19.2f, 18.4f) },
                new[] { At3(14.7f, 16.8f), At3(15.2f, 13.6f), At3(13f, 18.4f), At3(15.3f, 11.3f) },
                new[] { At3(14.8f, 13.7f), At3(15.7f, 12.2f), At3(14.6f, 16.4f) },
                new[] { At3(14.7f, 13.4f), At3(15.8f, 14.6f), At3(14.4f, 16.6f) },
                new[] { At3(14.6f, 13.2f), At3(15.7f, 12.3f), At3(14.9f, 16f) },
                new[] { At3(14.6f, 13.2f), At3(15.7f, 12.3f), At3(14.9f, 15.7f), At3(13.2f, 17.4f) },
            },
            fleetWay = new[] { At3(29.4f, 19.2f), At3(27.4f, 18.4f), At3(24.6f, 17.8f), At3(21.6f, 18f), At3(19.2f, 18.6f), At3(15.4f, 17.6f), At3(15f, 15f), At3(14.6f, 13.8f), At3(14.6f, 13.6f), At3(14.6f, 13.4f), At3(14.6f, 13.2f) },
            march = new[] { At3(6.6f, 12.3f), At3(2.6f, 12.6f), At3(-1f, 11.9f), At3(-4.8f, 13f), At3(-8f, 12.2f), At3(-12.2f, 9.6f) },
        };

        /// <summary>Lays the map's places out for our own 3D world, or for Muse's painted one.</summary>
        static void UseWorld(bool ours)
        {
            if (painted == null)
                painted = new Atlas { region = (Vector2[])RegionAt.Clone(), extra = RegionExtra, lake = LakeAt, volcano = VolcanoAt, volcano2 = Volcano2At, fleet = FleetAt, fleetWay = FleetWay, march = MarchWay, finds = System.Array.ConvertAll(Finds, f => f.at) };
            world3D = ours;
            var a = ours ? Ours : painted;
            for (int i = 0; i < RegionAt.Length; i++) RegionAt[i] = a.region[i];
            RegionExtra = a.extra; LakeAt = a.lake; VolcanoAt = a.volcano; Volcano2At = a.volcano2; FleetAt = a.fleet; FleetWay = a.fleetWay; MarchWay = a.march;
            for (int i = 0; i < Finds.Length && i < a.finds.Length; i++) Finds[i].at = a.finds[i];
        }

        /// <summary>How high the land is (world units), whether or not the story has been there.</summary>
        static float Raw3D(float u, float v) { return landData.Height(u, v); }

        // =====================================================================
        // where the missions stand, and the ways between them
        // =====================================================================

        const float DeckTop = 0.055f;

        /// <summary>Each mission's own spot, by what happens in it (Tools/art/world3d/spots.py). A mission without one yet stands by its chapter's heart.</summary>
        static void Place3D()
        {
            legPaths = null; travelRoads.Clear(); travelRoadTo.Clear(); overflow.Clear();
            var st = MapStages; var spare = new int[RegionAt.Length];
            for (int i = 0; i < st.Count; i++)
            {
                var s = st[i];
                if (s == null || s.chapter < 0 || s.chapter >= RegionAt.Length) continue;
                Vector3 at; bool gate = CityOf(s) != null || s.AtHome || s.chapter == 0 || s.chapter == 10;
                if (landData.stone.TryGetValue(gate ? "gate" : s.id, out at)) { places[i] = new Place { uv = At3(at.x, at.y), loop = s.chapter, sea = at.z > 1.5f, lift = at.z > 0.5f ? DeckTop : 0f }; continue; }
                var c = RegionAt[s.chapter]; float a = spare[s.chapter]++ * 0.7f;
                for (float r = 0.06f; r < 0.2f; r += 0.01f)
                {
                    var p = new Vector2(c.x + Mathf.Cos(a) * r / Aspect, c.y + Mathf.Sin(a) * r);
                    if (landData.Shore(p.x, p.y) < 0.4f && r < 0.19f) continue;
                    places[i] = new Place { uv = p, loop = s.chapter }; break;
                }
            }
        }

        /// <summary>The shortest way along the roads and voyages between two points (world x, z): the points of it, each with whether the stretch to it is at sea.</summary>
        static List<Vector3> Way3D(Vector2 a, Vector2 b)
        {
            var L = landData; int from = Nearest(a), to = Nearest(b), n = L.node.Length;
            var far = new float[n]; var back = new int[n]; var wet = new bool[n]; var done = new bool[n];
            for (int i = 0; i < n; i++) { far[i] = 1e9f; back[i] = -1; }
            far[from] = 0f;
            while (true)
            {
                int k = -1; float best = 1e9f;
                for (int i = 0; i < n; i++) if (!done[i] && far[i] < best) { best = far[i]; k = i; }
                if (k < 0 || k == to) break;
                done[k] = true;
                foreach (var e in L.next[k])
                {
                    float w = best + e.y * (e.z > 0.5f ? 1.15f : 1f); int j = (int)e.x;
                    if (w < far[j]) { far[j] = w; back[j] = k; wet[j] = e.z > 0.5f; }
                }
            }
            if (from != to && back[to] < 0) return null;
            var o = new List<Vector3>();
            for (int k = to; ; k = back[k]) { o.Add(new Vector3(L.node[k].x, L.node[k].y, k != from && wet[k] ? 1f : 0f)); if (k == from) break; }
            o.Reverse();
            return o;
        }

        static int Nearest(Vector2 p)
        {
            int best = 0; float d = 1e9f;
            for (int i = 0; i < landData.node.Length; i++) { float q = (landData.node[i] - p).sqrMagnitude; if (q < d) { d = q; best = i; } }
            return best;
        }

        /// <summary>Tezca's way from one stone to another: along the roads on foot, by canoe or sail where it crosses water. Null for a short hop between neighbours.</summary>
        static Journey Journey3D(Vector3 a, Vector3 b)
        {
            var w = Way3D(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            if (w == null) return null;
            float len = 0f; bool any = false;
            for (int i = 1; i < w.Count; i++) { len += new Vector2(w[i].x - w[i - 1].x, w[i].y - w[i - 1].y).magnitude; any |= w[i].z > 0.5f; }
            if (!any && len < 2.4f) return null;
            var j = new Journey { lookS = 0.62f }; var pts = new List<Vector3> { a }; bool sea = false;
            for (int i = 1; i < w.Count; i++)
            {
                bool s = w[i].z > 0.5f;
                if (s != sea)
                {
                    if (pts.Count > 1) j.segs.Add(MakeSeg(sea, pts.ToArray()));
                    pts = new List<Vector3> { OnWay(w[i - 1], s) }; sea = s;
                }
                pts.Add(OnWay(w[i], s));
            }
            pts.Add(b);
            j.segs.Add(MakeSeg(sea, pts.ToArray()));
            return j;
        }

        static Vector3 OnWay(Vector3 p, bool sea)
        {
            var uv = At3(p.x, p.y);
            return sea ? new Vector3(p.x, 0.03f, p.y) : MapPoint(uv.x, uv.y);
        }

        /// <summary>Test Mode: the next chapter's way in, from the last stone of the one before.</summary>
        void Test3D()
        {
            int c = testLeg++ % 9 + 1; Vector3 a = landData.stone["gate"], b = a;
            foreach (var q in landData.stone)
            {
                if (q.Key == "gate") continue;
                int k = int.Parse(q.Key.Substring(0, q.Key.IndexOf('-'))) - 1;
                if (k == c - 1) a = q.Value; else if (k == c && b == landData.stone["gate"]) b = q.Value;
            }
            var ua = At3(a.x, a.y); var ub = At3(b.x, b.y); var from = MapPoint(ua.x, ua.y);
            var j = Journey3D(from, MapPoint(ub.x, ub.y));
            if (j == null) return;
            j.test = true; journey = j; token.gameObject.SetActive(true); token.localPosition = from + Vector3.up * 0.14f; viewC = new Vector2(a.x, a.y);
            GameRoot.I.Toast("Test journey: " + Roman[c - 1] + " to " + Roman[c]);
        }

        /// <summary>For the checks: what is wrong with the 3D world's data for these stages (a mission without a stone, a stone in the water, two too close, no way there); empty when all is well.</summary>
        public static string WorldFaults(byte[] land, List<StageData> stages)
        {
            var keep = landData; string o = "";
            landData = ReadLand(land);
            var last = "gate";
            foreach (var s in stages)
            {
                if (s == null || !s.InCampaign || CityOf(s) != null || s.AtHome || s.chapter <= 0 || s.chapter >= 10) continue;
                Vector3 at;
                if (!landData.stone.TryGetValue(s.id, out at)) { o += s.id + " has no stone; "; continue; }
                var uv = At3(at.x, at.y);
                if (at.z < 0.5f && landData.Height(uv.x, uv.y) < 0.02f) o += s.id + " in the water; ";
                foreach (var q in landData.stone) if (q.Key != s.id && (new Vector2(q.Value.x, q.Value.y) - new Vector2(at.x, at.y)).magnitude < 1f) o += s.id + " too near " + q.Key + "; ";
                var a = landData.stone[last];
                if (Way3D(new Vector2(a.x, a.y), new Vector2(at.x, at.y)) == null) o += "no way " + last + " to " + s.id + "; ";
                last = s.id;
            }
            landData = keep;
            return o;
        }

        // =====================================================================
        // the ground
        // =====================================================================

        class Ground3 { public GameObject go; public Material mat; public Rect at; public Texture2D pic; public string file; public float seen; }
        readonly List<Ground3> grounds3 = new List<Ground3>();
        GameObject farGround; Material farMat;
        class Chunk3 { public GameObject go; public Rect at; public bool extra; }
        readonly List<Chunk3> chunks3 = new List<Chunk3>();
        Material worldMat; Transform world3;
        readonly List<Material> worldMats = new List<Material>();    // everything that needs to know where the paper's window is
        readonly List<Object> worldMade = new List<Object>();        // meshes and pictures to let go with the screen
        [AutoStaticsCleanup] static Mesh[] worldChunks, propMeshes; [AutoStaticsCleanup] static Texture2DArray worldStuff;
        [AutoStaticsCleanup] static Texture2D worldOver, worldSketch, worldNoise, worldHeights;
        Texture2D blankTex; Color32[] blankPx; byte[] blankFrom, blankTo; float[] blankWhen;
        const int BlankW = 256, BlankH = 160;
        float worldWait;

        static Texture2D Picture(string file, bool mips)
        {
            var f = Resources.Load<TextAsset>("MapArt/" + file);
            if (f == null) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGB24, mips);
            t.LoadImage(f.bytes, true); Resources.UnloadAsset(f);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4;
            return t;
        }

        void Build3DWorld()
        {
            if (worldChunks == null || worldChunks.Length == 0 || worldChunks[0] == null) LoadWorldModel();
            if (worldOver == null) worldOver = Picture("world_over", true);
            if (worldNoise == null) worldNoise = NoisePicture();
            MakeBlank();
            world3 = new GameObject("World3D").transform; world3.SetParent(worldRoot, false);
            var ground = Resources.Load<Shader>("Shaders/WorldGround");
            // close up: 8 x 5 squares, each with its own sharp picture once it is wanted
            int n = quality >= 2 ? 64 : quality == 1 ? 48 : 32;
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 8; x++)
                {
                    var r = new Rect(-32f + x * 8f, -20f + y * 8f, 8f, 8f);
                    var m = GroundMesh(r, n, n); var g = new Ground3 { at = r, file = "world_" + x + "_" + y, mat = Ground3Mat(ground, worldOver) };
                    g.mat.mainTextureScale = new Vector2(1f / 8f, 1f / 5f); g.mat.mainTextureOffset = new Vector2(x / 8f, y / 5f);
                    g.go = Plain(m, g.mat); grounds3.Add(g);
                }
            // zoomed out: the whole world in one piece
            farMat = Ground3Mat(ground, worldOver);
            farGround = Plain(GroundMesh(new Rect(-32f, -20f, 64f, 40f), 192, 120), farMat);
            worldMat = new Material(Resources.Load<Shader>("Shaders/WorldModel")); worldMat.SetTexture("_Stuff", worldStuff); Tell(worldMat);
            for (int i = 0; i < worldChunks.Length; i++)
            {
                if (worldChunks[i] == null) continue;
                int c = i % 40;
                chunks3.Add(new Chunk3 { go = Plain(worldChunks[i], worldMat), at = new Rect(-32f + c % 8 * 8f, -20f + c / 8 * 8f, 8f, 8f), extra = i >= 40 });
            }
            foreach (var c in new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 })   // each chapter's stones pop up together
            {
                if (!chapterOpen[c]) continue;
                var g = new GameObject("Chapter" + (c + 1)).transform; g.SetParent(worldRoot, false);
                groups.Add(new Group { t = g, anchor = MapPoint(RegionAt[c].x, RegionAt[c].y), chapter = c });
            }
            if (actShown == 0) BuildAir();
            Update3DWorld();
        }

        GameObject Plain(Mesh m, Material mat)
        {
            var go = Piece(m.name, m, mat, world3); var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        Material Tell(Material m)
        {
            m.SetTexture("_Blank", blankTex); m.SetTexture("_Noise", worldNoise);
            worldMats.Add(m); return m;
        }

        Material Ground3Mat(Shader s, Texture2D pic)
        {
            var m = new Material(s) { mainTexture = pic };
            m.SetTexture("_Paper", ParchmentBack());
            if (worldSketch != null) m.SetTexture("_Sketch", worldSketch);
            return Tell(m);
        }

        Mesh GroundMesh(Rect r, int nx, int ny)
        {
            var v = new Vector3[(nx + 1) * (ny + 1)]; var uv = new Vector2[v.Length]; var t = new int[nx * ny * 6];
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = r.x + r.width * i / nx, z = r.y + r.height * j / ny; int k = j * (nx + 1) + i;
                    v[k] = new Vector3(x, Raw3D(x / 64f + 0.5f, z / 40f + 0.5f), z); uv[k] = new Vector2(i / (float)nx, j / (float)ny);
                }
            int at = 0;
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    t[at++] = a; t[at++] = c; t[at++] = d; t[at++] = a; t[at++] = d; t[at++] = b;
                }
            var m = new Mesh { name = "Ground" };
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = v; m.uv = uv; m.triangles = t; m.RecalculateBounds(); m.UploadMeshData(true);
            worldMade.Add(m);
            return m;
        }

        /// <summary>Tells the shaders where the paper's window is, shows only what is in it, and fetches the sharp pictures the view needs, one at a time.</summary>
        void Update3DWorld()
        {
            if (worldMat == null) return;
            var view = new Vector4(viewC.x, viewC.y, viewS, riseR);
            var win = new Vector4(HalfX, HalfZ, Mathf.Min(HalfX, contactR - 0.15f), FoldBand);
            float t = Mathf.Repeat(Time.unscaledTime, 3600f);
            var air = new Vector4(quality >= 1 ? 0.3f : 0f, t * -0.28f, t * -0.09f, t);
            float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 0.72f, viewS));   // zoomed out, cities stand bigger and most trees go
            var grow = new Vector4(Mathf.Lerp(1.55f, 1f, near), Mathf.Lerp(1.8f, 1f, near), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.56f, viewS)), Mathf.Lerp(1.5f, 1f, near));
            foreach (var m in worldMats) { m.SetVector("_View", view); m.SetVector("_Win", win); m.SetVector("_Air", air); m.SetVector("_Grow", grow); }
            bool close = viewS > 0.44f;
            farGround.SetActive(!close);
            Ground3 want = null; float wantD = 1e9f; int have = 0;
            foreach (var g in grounds3)
            {
                bool seen = close && Seen3(g.at, 0f);
                if (g.go.activeSelf != seen) g.go.SetActive(seen);
                if (g.pic != null) have++;
                if (!seen) continue;
                g.seen = Time.unscaledTime;
                float d = (g.at.center - viewC).sqrMagnitude;
                if (g.pic == null && d < wantD) { wantD = d; want = g; }
            }
            foreach (var c in chunks3)
            {
                bool seen = (!c.extra || grow.z > 0.02f) && Seen3(c.at, 1.6f);
                if (c.go.activeSelf != seen) c.go.SetActive(seen);
            }
            worldWait -= Time.unscaledDeltaTime;
            if (want == null || worldWait > 0f || (unrolling && have > 0)) return;
            worldWait = 0.08f;
            if (have >= (quality >= 2 ? 12 : quality == 1 ? 9 : 7))   // let go of the one longest out of sight
            {
                Ground3 old = null;
                foreach (var g in grounds3) if (g.pic != null && !g.go.activeSelf && (old == null || g.seen < old.seen)) old = g;
                if (old != null) DropPicture(old);
            }
            want.pic = Picture(want.file, true);
            if (want.pic == null) { want.pic = worldOver; return; }
            want.mat.mainTexture = want.pic; want.mat.mainTextureScale = Vector2.one; want.mat.mainTextureOffset = Vector2.zero;
        }

        void DropPicture(Ground3 g)
        {
            if (g.pic != null && g.pic != worldOver) Object.Destroy(g.pic);
            g.pic = null; g.mat.mainTexture = worldOver;
            g.mat.mainTextureScale = new Vector2(1f / 8f, 1f / 5f); g.mat.mainTextureOffset = new Vector2((g.at.x + 32f) / 64f, (g.at.y + 20f) / 40f);
        }

        bool Seen3(Rect r, float pad)
        {
            var a = OnPaper(r.xMin - pad, r.yMin - pad); var b = OnPaper(r.xMax + pad, r.yMax + pad);
            return b.x > -HalfX && a.x < Mathf.Min(HalfX, contactR) && b.y > -HalfZ && a.y < HalfZ;
        }

        void Free3DWorld()
        {
            foreach (var g in grounds3) if (g.pic != null && g.pic != worldOver) Object.Destroy(g.pic);
            foreach (var m in worldMats) if (m != null) Object.Destroy(m);
            foreach (var o in worldMade) if (o != null) Object.Destroy(o);
            if (blankTex != null) Object.Destroy(blankTex);
            grounds3.Clear(); chunks3.Clear(); worldMats.Clear(); worldMade.Clear(); worldMat = null; blankTex = null; trailNear3 = trailFar3 = null;
            if (worldOver != null) { Object.Destroy(worldOver); worldOver = null; }   // the meshes are kept for the session
        }

        /// <summary>The lean, as on the city's map: turned a little towards the side of the world in view.</summary>
        void LeanWorld(float dt)
        {
            float near = Mathf.Clamp01((viewS - 0.35f) / 0.4f);
            float turn = Mathf.Clamp(viewC.x / 20f, -1f, 1f) * CityTurn * 0.8f * near, tip = -Mathf.Clamp(viewC.y / 13f, -1f, 1f) * CityTip * near, k = 1f - Mathf.Exp(-dt * 2.2f);
            leanTurn = Mathf.Lerp(leanTurn, turn, k); leanTip = Mathf.Lerp(leanTip, tip, k);
        }

        // =====================================================================
        // lands not reached yet
        // =====================================================================

        static byte[] BlankGrid()
        {
            var o = new byte[BlankW * BlankH];
            for (int y = 0; y < BlankH; y++) for (int x = 0; x < BlankW; x++) o[y * BlankW + x] = (byte)Mathf.RoundToInt(255f * Blank((x + 0.5f) / BlankW, (y + 0.5f) / BlankH));
            return o;
        }

        void MakeBlank()
        {
            blankTo = BlankGrid(); blankFrom = null;
            bool any = false; foreach (var b in blankTo) any |= b > 0;
            if (revealPhase > 0 && revealPhase < 5)
            {
                // the map as it was before; each spot then inks in when the wash gets there, outward from the new land's heart
                foreach (var c in revealing) chapterOpen[c] = false;
                blankFrom = BlankGrid();
                foreach (var c in revealing) chapterOpen[c] = true;
                blankWhen = new float[blankTo.Length]; any = true;
                for (int y = 0; y < BlankH; y++)
                    for (int x = 0; x < BlankW; x++)
                    {
                        float u = (x + 0.5f) / BlankW, v = (y + 0.5f) / BlankH, d = 9f;
                        foreach (var c in revealing) d = Mathf.Min(d, new Vector2((u - RegionAt[c].x) * Aspect, v - RegionAt[c].y).magnitude);
                        blankWhen[y * BlankW + x] = Mathf.Clamp01(d / 0.34f + (Mathf.PerlinNoise(u * 16f, v * 16f) - 0.5f) * 0.3f) * 0.8f;
                    }
            }
            if (any && worldSketch == null) worldSketch = Sketch();
            blankPx = new Color32[blankTo.Length];
            blankTex = new Texture2D(BlankW, BlankH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            ShowBlank(blankFrom == null ? 1f : 0f);
        }

        /// <summary>How far the ink has spread over a newly reached land (0 not at all, 1 all of it).</summary>
        void ShowBlank(float k)
        {
            for (int i = 0; i < blankPx.Length; i++)
            {
                float b = blankFrom == null ? blankTo[i] : Mathf.Lerp(blankFrom[i], blankTo[i], Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - blankWhen[i]) / 0.2f)));
                byte q = (byte)b; blankPx[i] = new Color32(q, q, q, 255);
            }
            blankTex.SetPixels32(blankPx); blankTex.Apply(false, false);
        }

        /// <summary>A broken pencil line along every coast, for the lands still to come.</summary>
        static Texture2D Sketch()
        {
            const int W = 1024, H = 640; var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H, d = Mathf.Abs(landData.Shore(u, v));
                    float k = d < 0.12f ? (1f - Mathf.Clamp01((d - 0.03f) / 0.05f)) * Mathf.SmoothStep(0.25f, 0.45f, Mathf.PerlinNoise(u * 160f + 3f, v * 100f + 9f)) : 0f;
                    byte q = (byte)(k * 255f); px[y * W + x] = new Color32(q, q, q, 255);
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }

        // =====================================================================
        // the model's files
        // =====================================================================

        // world_model.bytes and world_props.bytes (gzip; Tools/art/world3d/export_b.py): "WRLD1", parts, then for each its corners as columns:
        // shorts (x, y, z in 1/1000; u, v in 1/512; its middle's x, y and the ground there in 1/1000), bytes (kind, stuff, r, g, b) and triangles
        static Mesh[] ReadParts(string file)
        {
            var f = Resources.Load<TextAsset>("MapArt/" + file);
            var d = Unzip(f.bytes); Resources.UnloadAsset(f);
            if (d.Length < 9 || d[0] != 'W' || d[4] != '1') throw new System.Exception("not a world");
            int at = 5, parts = System.BitConverter.ToInt32(d, at); at += 4;
            var made = new Mesh[parts];
            for (int c = 0; c < parts; c++)
            {
                int n = System.BitConverter.ToInt32(d, at), ni = System.BitConverter.ToInt32(d, at + 4); at += 8;
                if (n == 0) continue;
                int b = at + n * 16; const float k = 0.001f;
                var v = new List<Vector3>(n); var uv = new List<Vector3>(n); var foot = new List<Vector4>(n); var col = new List<Color32>(n);
                for (int i = 0; i < n; i++)
                {
                    v.Add(new Vector3(Short(d, at + i * 2) * k, Short(d, at + (n * 2 + i) * 2) * k, Short(d, at + (n + i) * 2) * k));
                    uv.Add(new Vector3(Short(d, at + (n * 3 + i) * 2) / 512f, Short(d, at + (n * 4 + i) * 2) / 512f, d[b + n + i]));
                    foot.Add(new Vector4(Short(d, at + (n * 5 + i) * 2) * k, Short(d, at + (n * 6 + i) * 2) * k, Short(d, at + (n * 7 + i) * 2) * k, d[b + i]));
                    col.Add(new Color32(d[b + n * 2 + i], d[b + n * 3 + i], d[b + n * 4 + i], 255));
                }
                at = b + n * 5;
                var tri = new int[ni]; System.Buffer.BlockCopy(d, at, tri, 0, ni * 4); at += ni * 4;
                var m = new Mesh { name = file + " " + c };
                m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, foot); m.SetColors(col); m.triangles = tri;
                m.RecalculateBounds();
                var box = m.bounds; box.Expand(new Vector3(3f, 1.5f, 3f)); m.bounds = box;   // it grows a little when zoomed out
                m.UploadMeshData(true);
                made[c] = m;
            }
            return made;
        }

        static void LoadWorldModel()
        {
            worldChunks = ReadParts("world_model"); propMeshes = ReadParts("world_props");
            var sheetFile = Resources.Load<TextAsset>("MapArt/world_model_tex");
            var sheet = new Texture2D(2, 2, TextureFormat.RGB24, false); sheet.LoadImage(sheetFile.bytes); Resources.UnloadAsset(sheetFile);
            if (worldStuff != null) Object.Destroy(worldStuff);
            worldStuff = StuffArray(sheet); Object.Destroy(sheet);
        }

        /// <summary>A sheet of stuffs, eight tiles to a row from the top left, as an array: each its own layer, so it can repeat.</summary>
        static Texture2DArray StuffArray(Texture2D sheet)
        {
            var px = sheet.GetPixels32(); int w = sheet.width, tile = w / 8, rows = sheet.height / tile;
            var a = new Texture2DArray(tile, tile, 8 * rows, TextureFormat.RGBA32, true); var one = new Color32[tile * tile];
            for (int s = 0; s < 8 * rows; s++)
            {
                int x0 = s % 8 * tile, y0 = (rows - 1 - s / 8) * tile;
                for (int y = 0; y < tile; y++) System.Array.Copy(px, (y0 + y) * w + x0, one, y * tile, tile);
                a.SetPixels32(one, s);
            }
            a.wrapMode = TextureWrapMode.Repeat; a.filterMode = FilterMode.Trilinear; a.anisoLevel = 4;
            a.Apply(true, true);
            return a;
        }
    }
}
