using UnityEngine;

namespace Aetherweave
{
    public static partial class Meshes
    {
        /// <summary>The four sloped sides of a square frustum, centred, base at y 0: half-width b at the bottom, t at the top.
        /// Used for the sloped base (talud) under each temple tier.</summary>
        public static Mesh Frustum(float b, float t, float h, float uvScale)
        {
            var bl = new Builder();
            float slope = Mathf.Sqrt(h * h + (b - t) * (b - t));
            for (int s = 0; s < 4; s++)
            {
                var rot = Quaternion.Euler(0, s * 90f, 0);
                var n = rot * new Vector3(0f, (b - t) / slope, h / slope);
                int a = bl.V(rot * new Vector3(-b, 0, b), n, new Vector2(0, 0), Color.white);
                int c = bl.V(rot * new Vector3(-t, h, t), n, new Vector2((b - t) / uvScale, slope / uvScale), Color.white);
                int d = bl.V(rot * new Vector3(t, h, t), n, new Vector2((b + t) / uvScale, slope / uvScale), Color.white);
                int e = bl.V(rot * new Vector3(b, 0, b), n, new Vector2(2f * b / uvScale, 0), Color.white);
                bl.Quad(a, c, d, e);
            }
            return bl.Build();
        }
    }

    /// <summary>The 3D Lodge's second pass of detail on the landmarks: the temple's sloped tier bases and twin
    /// shrines, the palace facade's pilasters, beam ends and planters, and the canal's quay walls, water stairs,
    /// mooring posts, moored canoes, reeds and arched bridges.</summary>
    public partial class LodgeCityScreen
    {
        Material mJade, mStraw, mReed;

        void BuildDetail(Transform root)
        {
            mJade = Lit(CityTex.Load("plaster_wall") ?? CityTex.Plaster(), new Color(0.45f, 0.75f, 0.72f));
            mStraw = Lit(CityTex.Load("wood_planks") ?? CityTex.Wood(), new Color(0.95f, 0.82f, 0.55f));
            mReed = Lit(null, C(104, 120, 62));
            var d = new GameObject("Detail").transform;
            d.SetParent(root, false);
            var statics = new GameObject("DetailStatic").transform;
            statics.SetParent(d, false);
            TempleDetail(statics);
            PalaceDetail(statics, d);
            CanalDetail(statics, d);
            Merge(statics);
        }

        // ---------- the temple ----------

        void TempleDetail(Transform s)
        {
            // a sloped base under the framed upright panel of every tier, and a moulding between them
            float[] half = { 28f, 23f, 18f, 13f };
            for (int i = 0; i < 4; i++)
            {
                float h = half[i], y = i * 4f;
                var talud = Piece("Talud", Meshes.Frustum(h + 0.9f, h, 2.2f, 3f), mStoneDark, s);
                talud.transform.position = new Vector3(0f, y, TZ);
                Block("TierMoulding", mStone, s, -h - 0.22f, h + 0.22f, y + 2.2f, y + 2.45f, TZ - h - 0.22f, TZ + h + 0.22f, 1f, false);
            }
            // twin shrines on the top platform, behind the Sunwheel room: rain (jade and white) and sun (red)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 9.6f, z = TZ - 9.4f, y = TempleTop;
                var body = side < 0 ? mPlaster : mStone;
                var roofA = side < 0 ? mJade : mRed;
                Block("Shrine", body, s, x - 2.1f, x + 2.1f, y, y + 3.4f, z - 2.1f, z + 2.1f, 2f);
                Block("ShrineFret", mFrieze, s, x - 2.14f, x + 2.14f, y + 2.6f, y + 3.3f, z - 2.14f, z + 2.14f, 0.7f, false);
                var dark = Lit(null, C(26, 18, 14));
                Block("ShrineDoor", dark, s, x - 0.7f, x + 0.7f, y, y + 2.3f, z + 2.1f, z + 2.16f, 1f, false);
                Block("ShrineLintel", mWood, s, x - 1.0f, x + 1.0f, y + 2.3f, y + 2.55f, z + 2.1f, z + 2.3f, 1f, false);
                float ry = y + 3.4f;
                float[] w = { 2.4f, 2.0f, 1.6f, 1.2f };
                for (int k = 0; k < w.Length; k++)
                {
                    float hh = k == 0 ? 0.3f : 0.95f;
                    Block("ShrineRoof", k % 2 == 0 ? roofA : mPlaster, s, x - w[k], x + w[k], ry, ry + hh, z - w[k], z + w[k], 1.5f, false);
                    ry += hh;
                }
                Block("ShrineCrest", mGold, s, x - 0.5f, x + 0.5f, ry, ry + 0.5f, z - 0.5f, z + 0.5f, 1f, false);
            }
        }

        // ---------- the palace facade ----------

        void PalaceDetail(Transform s, Transform live)
        {
            // pilasters framing the ground floor under the terrace
            float[] px = { -9.2f, -6.4f, -3.6f, 3.6f, 6.4f, 9.2f };
            foreach (var x in px)
            {
                Block("Pilaster", mStone, s, x - 0.32f, x + 0.32f, 0f, Upper - 1.0f, 21.7f, 22f, 1.5f, false);
                Block("PilasterCap", mGold, s, x - 0.4f, x + 0.4f, Upper - 1.2f, Upper - 1.0f, 21.62f, 22f, 1f, false);
            }
            // beam ends under the red band of the upper floor
            for (float x = -23.2f; x <= 23.3f; x += 1.5f)
            {
                if (Mathf.Abs(Mathf.Abs(x) - 14f) < 1.1f) continue;   // the banners hang there
                Block("Beam", mWood, s, x - 0.12f, x + 0.12f, 10.25f, 10.5f, 21.4f, 21.95f, 1f, false);
            }
            // stone planters with plants either side of the great door
            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = side < 0 ? -5.6f : 3.2f;
                Block("Planter", mStone, s, x0, x0 + 2.4f, 0f, 0.6f, 20.8f, 21.6f, 1f, false);
                Block("PlanterSoil", mDirt ?? mWood, s, x0 + 0.08f, x0 + 2.32f, 0.6f, 0.62f, 20.88f, 21.52f, 1f, false);
                Plant(live, new Vector3(x0 + 0.7f, 0.6f, 21.2f), 0.9f, 41 + side);
                Plant(live, new Vector3(x0 + 1.7f, 0.6f, 21.2f), 0.75f, 44 + side);
            }
        }

        // ---------- the canal ----------

        void CanalDetail(Transform s, Transform live)
        {
            // stone quay walls down to the water on both sides
            Block("QuayE", mStone, s, -30.08f, -30f, -2.2f, -0.01f, SZ0, SZ1, 2f, false);
            Block("QuayW", mStone, s, -36f, -35.92f, -2.2f, -0.01f, SZ0, SZ1, 2f, false);
            Block("QuayKerbE", mStoneDark, s, -30.14f, -30f, -0.35f, -0.01f, SZ0, SZ1, 1f, false);
            Block("QuayKerbW", mStoneDark, s, -36f, -35.86f, -0.35f, -0.01f, SZ0, SZ1, 1f, false);
            // water stairs: flights down the quay into the canal
            WaterStair(s, -30.08f, 1f, 22f);
            WaterStair(s, -35.92f, -1f, -24f);
            WaterStair(s, -35.92f, -1f, 22.5f);
            // mooring posts along the east quay, and canoes tied up
            float[] posts = { -25f, -19.5f, -7f, -1f, 8.5f, 19f, 25.5f };
            var postMat = mWood;
            foreach (var z in posts)
            {
                Round("Mooring", postMat, s, new Vector3(-30.45f, -2f, z), 0.13f, 2.55f, 10, 1f, false);
                Block("MooringCap", mStoneDark, s, -30.6f, -30.3f, 0.55f, 0.65f, z - 0.15f, z + 0.15f, 1f, false);
            }
            MooredCanoe(live, new Vector3(-31.0f, -1.45f, -22.2f), 0f);
            MooredCanoe(live, new Vector3(-31.0f, -1.45f, 18.6f), 0f);
            MooredCanoe(live, new Vector3(-35.0f, -1.45f, -4f), 180f);
            // reed beds in the canal's corners
            Reeds(s, new Vector3(-30.6f, -1.6f, SZ0 + 1.2f), 11);
            Reeds(s, new Vector3(-35.4f, -1.6f, SZ0 + 2.0f), 12);
            Reeds(s, new Vector3(-30.7f, -1.6f, SZ1 - 1.6f), 13);
            Reeds(s, new Vector3(-35.3f, -1.6f, SZ1 - 1.0f), 14);
            Reeds(s, new Vector3(-35.4f, -1.6f, 7.5f), 15);
            // the bridges get arched stone spandrels under their decks
            BridgeArch(s, -12f);
            BridgeArch(s, 14f);
        }

        /// <summary>A canoe tied up for show: it can't be boarded.</summary>
        void MooredCanoe(Transform live, Vector3 at, float yaw)
        {
            Canoe(live, at, yaw, false);
            canoes.RemoveAt(canoes.Count - 1);
        }

        Material matMat, basketMat;

        /// <summary>More for a market stall (front faces +x): a reed mat on the ground, baskets of produce in front,
        /// a shelf of pots behind the counter.</summary>
        void StallDetail(Transform root, Vector3 at, int i)
        {
            if (matMat == null)
            {
                matMat = Lit(CityTex.Load("wood_planks") ?? CityTex.Wood(), new Color(0.9f, 0.78f, 0.5f));
                basketMat = Lit(CityTex.Load("wood_planks") ?? CityTex.Wood(), new Color(0.85f, 0.66f, 0.38f));
            }
            var mat = Piece("ReedMat", Meshes.FlatQuad(2.2f, 3.6f), matMat, root);
            mat.transform.position = at + new Vector3(1.4f, 0.015f, 0f);
            Color[] fruit = { C(222, 92, 48), C(238, 196, 70), C(110, 168, 76), C(160, 70, 130), C(200, 60, 50) };
            for (int k = 0; k < 2; k++)
            {
                var bpos = at + new Vector3(0.9f, 0.02f, k == 0 ? -1.0f : 1.0f);
                var basket = Piece("Basket", Meshes.Cone(0.36f, 0.46f, 0.38f, 14, 300 + i * 3 + k, true), basketMat, root);
                basket.transform.position = bpos;
                var heap = Piece("Produce", Meshes.Rock(0.36f, 400 + i * 7 + k, 0.35f), Lit(null, fruit[(i + k * 2) % fruit.Length]), root);
                heap.transform.position = bpos + new Vector3(0f, 0.36f, 0f);
            }
            if (Quality >= 1)
            {
                Block("Shelf", mWood, root, at.x - 1.75f, at.x - 1.5f, 0f, 1.5f, at.z - 1.4f, at.z + 1.4f, 1f, false);
                for (int k = 0; k < 3; k++)
                {
                    var pot = Piece("ShelfPot", Meshes.Cone(0.14f, 0.2f, 0.32f, 10, 500 + i * 5 + k, true), Lit(CityTex.Plaster(), k == 1 ? C(170, 92, 60) : C(196, 120, 76)), root);
                    pot.transform.position = new Vector3(at.x - 1.62f, 1.5f, at.z - 0.9f + k * 0.9f);
                }
            }
        }

        /// <summary>A flight of steps down the quay at x (dir: which way the canal lies), starting at z and running north.</summary>
        void WaterStair(Transform s, float x, float dir, float z)
        {
            const int n = 6;
            for (int i = 0; i < n; i++)
            {
                float top = -0.25f - i * 0.25f;
                float xa = x, xb = x - dir * 0.9f;
                Block("WaterStep", mStone, s, Mathf.Min(xa, xb), Mathf.Max(xa, xb), -2.2f, top, z + i * 0.4f, z + (i + 1) * 0.4f, 1f, false);
            }
        }

        void Reeds(Transform s, Vector3 at, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < 14; i++)
            {
                float h = 1.4f + (float)rng.NextDouble() * 1.1f;
                var r = Piece("Reed", Meshes.Box(0.05f, h, 0.05f, 1f), mReed, s);
                r.transform.position = at + new Vector3((float)(rng.NextDouble() - 0.5) * 1.2f, 0f, (float)(rng.NextDouble() - 0.5) * 1.6f);
                r.transform.rotation = Quaternion.Euler((float)(rng.NextDouble() - 0.5) * 16f, 0f, (float)(rng.NextDouble() - 0.5) * 16f);
            }
        }

        /// <summary>Fills under a bridge deck with stone, leaving a round arch over the water (wide enough for a canoe).</summary>
        void BridgeArch(Transform s, float zc)
        {
            const float cx = -33f, yc = -1.7f, r = 2.6f, slice = 0.33f;
            for (float y = -2.2f; y < 0.95f - 0.01f; y += slice)
            {
                float yt = Mathf.Min(y + slice, 0.95f), ym = (y + yt) * 0.5f;
                float dy = ym - yc;
                float hw = dy < r ? Mathf.Sqrt(r * r - dy * dy) : 0f;
                if (dy < 0f) hw = r;
                if (cx - hw > -36f) Block("Spandrel", mStone, s, -36f, cx - hw, y, yt, zc - 1.45f, zc + 1.45f, 1f, false);
                if (cx + hw < -30f) Block("Spandrel", mStone, s, cx + hw, -30f, y, yt, zc - 1.45f, zc + 1.45f, 1f, false);
            }
        }
    }
}
