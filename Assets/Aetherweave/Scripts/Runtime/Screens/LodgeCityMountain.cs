using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The western mountain (owner-approved 20 Dec, "The western mountain: proposal for your decision"; nameless for now):
    /// a huge terraced mountain on the far western horizon, beyond Bram's shore, facing the city. The sanctuary of an older
    /// empire, in a clearly Andean style (fitted grey stone, steep thatch), kept by a few pilgrims and caretakers: the
    /// heart (the sun temple, the main stair, the houses near it) is tended; the outer terraces are greening over. A tall
    /// spire rises behind it. Two waterfalls, bands of mist, and the caretakers' fires after dark. A backdrop only for now;
    /// a beached canoe on Bram's shore points at it. It is lit (so the city's haze softens it) except its night lights,
    /// which shine through. On low graphics settings only the mountain shapes and the night lights are built.
    /// </summary>
    public partial class LodgeCityScreen
    {
        static readonly Vector3 MtnMain = new Vector3(-800f + WestIn, -10f, 40f);      // the main mountain's foot centre
        const float MtnR = 230f, MtnH = 260f, MtnP = 1.6f;                     // its radius, height and profile
        const float SanctY = 150f;                                              // the sanctuary's shelf height
        const float ShelfR0 = 122f, ShelfR1 = 160f;                             // the shelf, built out from the slope (radii from the axis)

        // the mist and spray turn to face you (without a flame's flicker)
        readonly List<Transform> mtnFacing = new List<Transform>();

        void UpdateMountainFacing()
        {
            if (cam == null) return;
            var cp = cam.transform.position;
            foreach (var f in mtnFacing) { if (f == null) continue; var d = cp - f.position; d.y = 0; if (d.sqrMagnitude > 0.01f) f.rotation = Quaternion.LookRotation(-d); }
        }

        /// <summary>A rugged cone as a mesh: height falls off as (r/R)^p, with seeded ridges and gullies.</summary>
        static Mesh MountainMesh(float R, float H, float p, int seed, float rough)
        {
            const int rings = 22, seg = 44;
            var rng = new System.Random(seed);
            float[] ph = new float[4], fr = { 3f, 5f, 8f, 13f }, am = { 0.12f, 0.08f, 0.05f, 0.03f };
            for (int k = 0; k < 4; k++) ph[k] = (float)rng.NextDouble() * 6.283f;
            var v = new List<Vector3>(); var tri = new List<int>();
            v.Add(new Vector3(0f, H, 0f));
            for (int j = 1; j <= rings; j++)
            {
                float t = j / (float)rings, r = R * t;
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg, n = 0f;
                    for (int k = 0; k < 4; k++) n += am[k] * Mathf.Sin(a * fr[k] + ph[k] + t * (k + 1) * 2.1f);
                    float h = H * (1f - Mathf.Pow(t, p)) * (1f + n * rough * (0.4f + t));
                    if (j == rings) h = -2f;
                    float rr = r * (1f + n * rough * 0.5f);
                    v.Add(new Vector3(Mathf.Cos(a) * rr, h, Mathf.Sin(a) * rr));
                }
            }
            for (int i = 0; i < seg; i++) { tri.Add(0); tri.Add(1 + (i + 1) % seg); tri.Add(1 + i); }
            for (int j = 1; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a0 = 1 + (j - 1) * seg + i, a1 = 1 + (j - 1) * seg + (i + 1) % seg;
                    int b0 = 1 + j * seg + i, b1 = 1 + j * seg + (i + 1) % seg;
                    tri.Add(a0); tri.Add(a1); tri.Add(b0);
                    tri.Add(a1); tri.Add(b1); tri.Add(b0);
                }
            // normals: summed face normals at each vertex
            var nrm = new Vector3[v.Count];
            for (int k = 0; k < tri.Count; k += 3)
            {
                var fn = Vector3.Cross(v[tri[k + 1]] - v[tri[k]], v[tri[k + 2]] - v[tri[k]]);
                nrm[tri[k]] += fn; nrm[tri[k + 1]] += fn; nrm[tri[k + 2]] += fn;
            }
            var nl = new List<Vector3>(); var uv = new List<Vector2>();
            for (int k = 0; k < v.Count; k++) { nl.Add(nrm[k].normalized); uv.Add(new Vector2(v[k].x / 40f, v[k].z / 40f)); }
            var m = new Mesh { name = "Mountain" };
            m.SetVertices(v); m.SetNormals(nl); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The main mountain's surface radius (from its axis) at height y.</summary>
        static float MtnRadiusAt(float y) { return MtnR * Mathf.Pow(Mathf.Clamp01(1f - (y - MtnMain.y) / MtnH), 1f / MtnP); }

        void BuildWesternMountain(Transform root)
        {
            var s = Holder(root, "WesternMountain");
            var st = Holder(s, "WesternMountainStatic");
            var rock = Lit(null, C(112, 114, 100));
            var rockHi = Lit(null, C(132, 130, 118));
            var grass = Lit(null, C(92, 132, 72));
            // the ground beyond the mainland's end, so nothing shows through under the mountains
            Block("FarGround", mGrass, st, -1120f + WestIn, -830f + WestIn, -6f, 0f, -620f, 620f, 20f, false);
            // the mountains: the main one, the tall spire behind, two shoulders
            Piece("MainMountain", MountainMesh(MtnR, MtnH, MtnP, 31, 1f), rock, st).transform.position = MtnMain;
            Piece("Spire", MountainMesh(95f, 390f, 1.15f, 37, 0.8f), rockHi, st).transform.position = new Vector3(-905f + WestIn, -10f, 120f);
            Piece("ShoulderS", MountainMesh(170f, 150f, 1.8f, 41, 1.2f), rock, st).transform.position = new Vector3(-760f + WestIn, -10f, -170f);
            Piece("ShoulderN", MountainMesh(150f, 130f, 1.8f, 43, 1.2f), grass, st).transform.position = new Vector3(-770f + WestIn, -10f, 250f);
            Piece("FarRange", MountainMesh(260f, 200f, 1.4f, 47, 1f), rockHi, st).transform.position = new Vector3(-1000f + WestIn, -10f, -60f);
            if (Quality >= 1) BuildMountainSanctuary(s, st);
            Merge(st);
            BuildMountainLights(s);
            // the hint: a canoe drawn up on Bram's shore, its nose towards the mountain
            var c = new GameObject("BeachedCanoe").transform; c.SetParent(s, false);
            c.position = new Vector3(ShoreX - 7f, 0.12f, 34f); c.rotation = Quaternion.Euler(0f, -90f, 4f);
            var hullMat = Lit(CityTex.Wood(), C(140, 92, 58));
            Piece("Hull", Meshes.Box(0.95f, 0.42f, 3.4f, 1f), hullMat, c);
            for (int e = -1; e <= 1; e += 2)
            {
                var tip = Piece("Tip", Meshes.Pyramid(0.95f, 0.9f), hullMat, c);
                tip.transform.localPosition = new Vector3(0f, 0.22f, e * 1.7f); tip.transform.localRotation = Quaternion.Euler(e * 90f, 0f, 0f); tip.transform.localScale = new Vector3(1f, 1f, 0.45f);
            }
            Block("Paddle", mWood, s, ShoreX - 5.6f, ShoreX - 5.45f, 0.05f, 0.12f, 33.2f, 35.4f, 1f, false);
        }

        /// <summary>The terraces, the sanctuary's buildings, the sun temple, the main stair, the waterfalls and the mist.</summary>
        void BuildMountainSanctuary(Transform s, Transform st)
        {
            var wall = Lit(CityTex.Plaster(), C(150, 146, 136));
            var tended = Lit(null, C(96, 140, 74));
            var wild = Lit(null, C(70, 104, 56));
            var thatch = Lit(null, C(186, 156, 100));
            var dark = Lit(null, C(40, 36, 32));
            float cx = MtnMain.x, cz = MtnMain.z;
            // terraces: curving steps on the face towards the city, from y 60 up to the saddle; the middle ones tended,
            // the outer ones greening over
            for (int lv = 0; lv < 11; lv++)
            {
                float y = 62f + lv * 8.4f, r = MtnRadiusAt(y) + 3f;
                int segs = 16;
                for (int i = 0; i < segs; i++)
                {
                    float a = Mathf.Lerp(-58f, 58f, (i + 0.5f) / segs), ar = a * Mathf.Deg2Rad;
                    float w = r * (116f / segs) * Mathf.Deg2Rad + 0.6f;
                    var at = new Vector3(cx + Mathf.Cos(ar) * r, y - 4f, cz + Mathf.Sin(ar) * r);
                    var rot = Quaternion.Euler(0f, -a + 90f, 0f);
                    var box = Piece("TerraceWall", Meshes.Box(w, 8f, 7f, 2f), wall, st); box.transform.position = at; box.transform.rotation = rot;
                    bool wildSeg = Mathf.Abs(a) > 34f || (lv < 3 && Mathf.Abs(a) > 20f);
                    var cap = Piece("TerraceGrass", Meshes.Box(w, 0.6f, 6.4f, 2f), wildSeg ? wild : tended, st); cap.transform.position = at + new Vector3(0f, 4.1f, 0f); cap.transform.rotation = rot;
                    if (wildSeg && (i + lv) % 3 == 0)
                    {
                        var bush = Piece("Overgrowth", Meshes.Rock(3.2f, 3000 + lv * 20 + i, 0.4f), wild, st);
                        bush.transform.position = at + new Vector3(Mathf.Cos(ar) * 3.2f, 4f, Mathf.Sin(ar) * 3.2f);
                    }
                }
            }
            // the shelf where the sanctuary stands: a great stone platform built out from the slope, like Machu Picchu's
            Block("Shelf", wall, st, cx + ShelfR0, cx + ShelfR1, SanctY - 52f, SanctY, cz - 52f, cz + 52f, 6f);
            Block("ShelfGrass", tended, st, cx + ShelfR0, cx + ShelfR1 - 0.5f, SanctY, SanctY + 0.3f, cz - 51.5f, cz + 51.5f, 6f, false);
            // houses: rows of grey stone houses with steep thatch; the outer ones roofless
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 7; k++)
                {
                    float hx = cx + ShelfR1 - 8f - row * 10f, hz = cz - 42f + k * 13f;
                    bool ruin = k == 0 || k == 6 || (row == 2 && k % 2 == 0);
                    Block("House", wall, st, hx - 3.5f, hx + 3.5f, SanctY, SanctY + 4f, hz - 2.6f, hz + 2.6f, 2f, false);
                    Block("Doorway", dark, st, hx + 3.5f, hx + 3.55f, SanctY, SanctY + 2.4f, hz - 0.5f, hz + 0.5f, 1f, false);
                    if (!ruin)
                    {
                        var roof = Piece("Thatch", Meshes.Pyramid(7.6f, 4.8f), thatch, st);
                        roof.transform.position = new Vector3(hx, SanctY + 4f, hz); roof.transform.localScale = new Vector3(1f, 1f, 0.75f);
                    }
                }
            // the sun temple at the top of the shelf: a curved tower and the carved sun stone on its knoll
            var tower = new Vector3(cx + ShelfR0 + 5f, SanctY, cz + 8f);
            Round("SunTemple", wall, st, tower, 7f, 9f, 24, 2f, false);
            Round("TempleCap", Lit(null, C(170, 140, 80)), st, tower + new Vector3(0f, 9f, 0f), 7.3f, 0.8f, 24, 1f, false);
            var knoll = Piece("Knoll", Meshes.Rock(10f, 3100, 0.2f), wall, st); knoll.transform.position = new Vector3(cx + ShelfR0 + 5f, SanctY, cz - 24f);
            Block("SunStone", Lit(null, C(170, 168, 160)), st, cx + ShelfR0 + 3.5f, cx + ShelfR0 + 6.5f, SanctY + 9f, SanctY + 13f, cz - 25.2f, cz - 22.8f, 1f, false);
            // the main stair, straight up the middle of the terraces
            for (int i = 0; i < 24; i++)
            {
                float y = 60f + i * 3.9f, r = MtnRadiusAt(y) + 6.5f;
                Block("MainStair", wall, st, cx + r - 2f, cx + r + 2f, y - 2f, y, cz - 2.5f, cz + 2.5f, 1f, false);
            }
            // two thin waterfalls off the cliffs either side, with a haze at their feet
            foreach (float a in new[] { -44f, 47f })
            {
                float ar = a * Mathf.Deg2Rad, r = MtnRadiusAt(100f) + 4f;
                var top = new Vector3(cx + Mathf.Cos(ar) * r, 0f, cz + Mathf.Sin(ar) * r);
                var fall = Piece("Waterfall", Meshes.Box(3.5f, 110f, 0.6f, 1f), Lit(null, C(214, 232, 240)), st);
                fall.transform.position = top + new Vector3(0f, 85f, 0f); fall.transform.rotation = Quaternion.Euler(0f, -a + 90f, 0f);
                var spray = Piece("Spray", Meshes.Quad(40f, 18f, 0f), Unlit(Soft, new Color(0.92f, 0.96f, 1f, 0.22f), 2945), s);
                spray.transform.position = top + new Vector3(8f, 34f, 0f);
                mtnFacing.Add(spray.transform);
            }
            // bands of mist on the slopes: thickest at dawn, light by day, faint at night
            float mist = tod == Tod.Dawn ? 0.32f : tod == Tod.Night ? 0.06f : 0.16f;
            for (int k = 0; k < 5; k++)
            {
                var band = Piece("Mist", Meshes.Quad(260f, 34f, 0f), Unlit(Soft, new Color(0.94f, 0.95f, 0.97f, mist), 2944), s);
                band.transform.position = new Vector3(cx + 150f - k * 18f, 70f + k * 26f, cz - 120f + k * 60f);
                mtnFacing.Add(band.transform);
            }
        }

        /// <summary>The caretakers' fires and lanterns: warm points across the tended heart, lit from dusk. They aren't
        /// softened by the city's haze, so they read from the walls at night.</summary>
        void BuildMountainLights(Transform s)
        {
            if (tod != Tod.Night && tod != Tod.Dusk) return;
            var rng = new System.Random(53);
            float cx = MtnMain.x, cz = MtnMain.z;
            for (int k = 0; k < 30; k++)
            {
                Vector3 p;
                if (k < 14) p = new Vector3(cx + ShelfR0 + 4f + (float)rng.NextDouble() * (ShelfR1 - ShelfR0 - 6f), SanctY + 3f, cz - 44f + (float)rng.NextDouble() * 88f);
                else
                {
                    float y = 70f + (float)rng.NextDouble() * 75f, a = ((float)rng.NextDouble() * 60f - 30f) * Mathf.Deg2Rad, r = MtnRadiusAt(y) + 7f;
                    p = new Vector3(cx + Mathf.Cos(a) * r, y + 1.5f, cz + Mathf.Sin(a) * r);
                }
                float size = k < 14 ? 6f : 4.5f;
                var glow = Piece("CaretakerFire", Meshes.Quad(size, size, 0f), Unlit(Soft, new Color(1f, 0.68f, 0.3f, tod == Tod.Night ? 0.95f : 0.6f), 2992), s);
                glow.transform.position = p;
                flames.Add(glow.transform);
            }
            // the beacon at the sun temple
            var beacon = Piece("TempleFire", Meshes.Quad(10f, 12f, 0f), Unlit(Soft, new Color(1f, 0.6f, 0.25f, 1f), 2993), s);
            beacon.transform.position = new Vector3(cx + ShelfR0 + 5f, SanctY + 12f, cz + 8f);
            flames.Add(beacon.transform);
        }
    }
}
