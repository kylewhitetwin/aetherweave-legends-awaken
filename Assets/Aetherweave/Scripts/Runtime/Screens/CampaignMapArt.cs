using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The war room's art, all built in code: the candle-lit table and its props, the parchment (its painted
    /// texture: aged paper, the inked coast of the land, ripple lines at sea, a compass rose and a double border),
    /// and the parchment's mesh, which rolls up and unrolls (a spiral of paper whose outer layer peels off onto
    /// the table as the roll travels across it).
    /// </summary>
    public partial class CampaignMapScreen
    {
        // ---------------------------------------------------------------------
        // the land (rebuilt 25 Dec for the new campaign): a fantasy Mesoamerica and South America, in parchment space
        // (u 0..1 west to east, v 0..1 south to north). The home nation's highlands in the north-west round the lake of
        // Tonatitlan (the centrepiece), the Gulf to the north-east, the Ek'chan peninsula reaching north into it, a narrow
        // isthmus running south-east, and the southern continent: the Andes down its west side, the Amazon forest east,
        // the Ashen Sea along the eastern edge. Islands scatter east of the peninsula.
        // ---------------------------------------------------------------------

        const float Aspect = MapW / MapH;   // parchment space is squashed; distances are measured with u stretched by this

        // the 4x4-screen world (owner, 25 Dec): thick land, a chapter area about a screen across, long roads between them
        static readonly Vector2[] Spine =
        {
            new Vector2(0.1f, 0.8f), new Vector2(0.2f, 0.74f), new Vector2(0.32f, 0.66f), new Vector2(0.46f, 0.6f), new Vector2(0.58f, 0.54f), new Vector2(0.66f, 0.45f), new Vector2(0.69f, 0.38f), new Vector2(0.7f, 0.31f)
        };
        static readonly float[] SpineW = { 0.16f, 0.2f, 0.22f, 0.18f, 0.14f, 0.08f, 0.05f, 0.06f };
        // blobs: u, v, radius (in v units)
        static readonly Vector3[] Blobs =
        {
            new Vector3(0.34f, 0.81f, 0.11f),   // Tetzcatlan's highlands
            new Vector3(0.44f, 0.75f, 0.11f),   // the jungle road
            new Vector3(0.54f, 0.76f, 0.07f),   // Chalchapan's gulf shore
            new Vector3(0.16f, 0.5f, 0.14f),   // Tlaxcatlan's southern highlands
            new Vector3(0.47f, 0.54f, 0.12f),   // Ehecatepec
            new Vector3(0.615f, 0.535f, 0.09f),   // the Olmec swamp coast
            new Vector3(0.83f, 0.63f, 0.1f), new Vector3(0.85f, 0.72f, 0.1f), new Vector3(0.8f, 0.79f, 0.07f),   // the Ek'chan peninsula, cut off by a strait
            new Vector3(0.68f, 0.2f, 0.13f),   // the southern continent: the northern Andes
            new Vector3(0.84f, 0.18f, 0.15f),   // the Amazon
            new Vector3(0.76f, 0.1f, 0.11f), new Vector3(0.92f, 0.24f, 0.08f), new Vector3(0.62f, 0.09f, 0.07f),
            new Vector3(0.07f, 0.66f, 0.08f),   // the western coast
        };
        static readonly Vector3[] Isles =
        {
            new Vector3(0.87f, 0.42f, 0.035f), new Vector3(0.93f, 0.47f, 0.028f), new Vector3(0.8f, 0.42f, 0.025f), new Vector3(0.95f, 0.36f, 0.022f), new Vector3(0.9f, 0.53f, 0.02f),   // the Caribbean chain
            new Vector3(0.12f, 0.22f, 0.03f), new Vector3(0.2f, 0.16f, 0.022f),   // two in the western ocean
        };
        // round seas cut into the land: the gulf between Chalchapan and Ek'chan, the strait south of the peninsula
        static readonly Vector3[] Seas = { new Vector3(0.69f, 0.72f, 0.07f), new Vector3(0.73f, 0.56f, 0.035f) };
        static Vector2 LakeAt = new Vector2(0.3f, 0.62f);
        const float LakeRX = 0.05f, LakeRY = 0.04f, CityR = 0.011f;
        static readonly Vector2 Lake2At = new Vector2(0.36f, 0.835f);   // Tetzcatlan's lake
        const float Lake2R = 0.025f;

        /// <summary>Signed: above 0 on land, below 0 at sea or in a lake; roughly the distance to the shore in v units.</summary>
        static float Land(float u, float v)
        {
            if (world3D && landData != null) return landData.Shore(u, v) / 40f;
            var p = new Vector2(u * Aspect, v);
            float f = -1f;
            for (int i = 0; i + 1 < Spine.Length; i++)
            {
                var a = new Vector2(Spine[i].x * Aspect, Spine[i].y); var b = new Vector2(Spine[i + 1].x * Aspect, Spine[i + 1].y);
                var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float w = Mathf.Lerp(SpineW[i], SpineW[i + 1], t);
                f = Mathf.Max(f, w - (p - (a + ab * t)).magnitude);
            }
            foreach (var bl in Blobs) f = Mathf.Max(f, bl.z - (p - new Vector2(bl.x * Aspect, bl.y)).magnitude);
            foreach (var il in Isles) f = Mathf.Max(f, il.z - (p - new Vector2(il.x * Aspect, il.y)).magnitude);
            foreach (var se in Seas) f = Mathf.Min(f, (p - new Vector2(se.x * Aspect, se.y)).magnitude - se.z);
            // a ragged coast: three octaves of noise (bays, coves and a ragged edge)
            f += (Mathf.PerlinNoise(u * 7f + 3.1f, v * 7f + 1.7f) - 0.5f) * 0.06f + (Mathf.PerlinNoise(u * 19f + 8.2f, v * 19f + 4.4f) - 0.5f) * 0.03f
               + (Mathf.PerlinNoise(u * 47f + 1.9f, v * 47f + 6.3f) - 0.5f) * 0.016f + (Mathf.PerlinNoise(u * 110f, v * 110f) - 0.5f) * 0.007f;
            // the lake, with the island city in it
            var lk = new Vector2((u - LakeAt.x) * Aspect / LakeRX, (v - LakeAt.y) / LakeRY);
            f = Mathf.Min(f, (lk.magnitude - 1f) * Mathf.Min(LakeRX, LakeRY));   // a smooth shore (a jump drew a broken line)
            float city = CityR - (p - new Vector2(LakeAt.x * Aspect, LakeAt.y)).magnitude;
            f = Mathf.Max(f, city);
            // Tetzcatlan's smaller lake
            f = Mathf.Min(f, (p - new Vector2(Lake2At.x * Aspect, Lake2At.y)).magnitude - Lake2R);
            // nothing reaches the border
            float edge = Mathf.Min(Mathf.Min(u, 1f - u) * Aspect, Mathf.Min(v, 1f - v)) - 0.035f;
            return Mathf.Min(f, edge);
        }

        static bool InLake(float u, float v)
        {
            return new Vector2((u - LakeAt.x) * Aspect / LakeRX, (v - LakeAt.y) / LakeRY).sqrMagnitude < 1.3f
                || new Vector2((u - Lake2At.x) * Aspect, v - Lake2At.y).magnitude < Lake2R * 1.15f;
        }

        // rivers and roads drawn in ink on the land (u, v polylines)
        static readonly Vector2[] Amazon = { new Vector2(0.7f, 0.19f), new Vector2(0.76f, 0.17f), new Vector2(0.82f, 0.2f), new Vector2(0.88f, 0.18f), new Vector2(0.95f, 0.24f) };
        static readonly Vector2[] LakamtunRiver = { new Vector2(0.80f, 0.62f), new Vector2(0.825f, 0.66f), new Vector2(0.82f, 0.70f), new Vector2(0.845f, 0.74f) };
        static readonly Vector2[] IncaRoad = { new Vector2(0.66f, 0.34f), new Vector2(0.665f, 0.27f), new Vector2(0.655f, 0.2f), new Vector2(0.66f, 0.13f), new Vector2(0.65f, 0.06f) };

        /// <summary>The journey from one chapter to the next (leg i: chapter i to chapter i+1): a road on land, and where
        /// there is sea between, a harbour, a voyage, a harbour and the road on.</summary>
        class Leg { public Vector2[] walk, sea, walk2; }
        static readonly Leg[] Legs =
        {
            new Leg { walk = new Vector2[] {  } },   // I to II
            new Leg { walk = new Vector2[] {  } },   // II to III
            new Leg { walk = new Vector2[] { new Vector2(0.24f, 0.76f), new Vector2(0.15f, 0.64f) } },   // III to IV
            new Leg { walk = new Vector2[] { new Vector2(0.24f, 0.505f), new Vector2(0.42f, 0.462f), new Vector2(0.6f, 0.455f), new Vector2(0.71f, 0.45f) }, sea = new[] { new Vector2(0.71f, 0.45f), new Vector2(0.75f, 0.51f), new Vector2(0.774f, 0.566f) }, walk2 = new Vector2[] {  } },   // IV to V
            new Leg { walk = new Vector2[] { new Vector2(0.778f, 0.692f) }, sea = new[] { new Vector2(0.778f, 0.692f), new Vector2(0.7f, 0.78f), new Vector2(0.6f, 0.81f) }, walk2 = new Vector2[] {  } },   // V to VI
            new Leg { walk = new Vector2[] { new Vector2(0.515f, 0.765f), new Vector2(0.502f, 0.732f), new Vector2(0.525f, 0.695f), new Vector2(0.58f, 0.655f) } },   // VI to VII
            new Leg { walk = new Vector2[] { new Vector2(0.665f, 0.44f), new Vector2(0.706f, 0.365f), new Vector2(0.702f, 0.3f) } },   // VII to VIII
            new Leg { walk = new Vector2[] { new Vector2(0.76f, 0.16f) } },   // VIII to IX
            new Leg { walk = new Vector2[] { new Vector2(0.87f, 0.29f) }, sea = new[] { new Vector2(0.85f, 0.314f), new Vector2(0.83f, 0.36f), new Vector2(0.78f, 0.38f), new Vector2(0.735f, 0.42f), new Vector2(0.71f, 0.45f) }, walk2 = new Vector2[] { new Vector2(0.62f, 0.42f), new Vector2(0.53f, 0.47f) } },   // IX to X
        };
        // the voyages, as dashed lines at sea: the legs that cross water
        static readonly Vector2[][] Voyages = { Legs[3].sea, Legs[4].sea, Legs[8].sea };
        static readonly int[] VoyageLeg = { 3, 4, 8 };

        static float SegDist(Vector2 p, Vector2[] line)
        {
            float best = 9f;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var a = new Vector2(line[i].x * Aspect, line[i].y); var b = new Vector2(line[i + 1].x * Aspect, line[i + 1].y);
                var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
            }
            return best;
        }

        /// <summary>How far along a polyline the nearest point is (in stretched units), for dashes.</summary>
        static float SegAlong(Vector2 p, Vector2[] line)
        {
            float best = 9f, along = 0f, run = 0f;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var a = new Vector2(line[i].x * Aspect, line[i].y); var b = new Vector2(line[i + 1].x * Aspect, line[i + 1].y);
                var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = (p - (a + ab * t)).magnitude;
                if (d < best) { best = d; along = run + ab.magnitude * t; }
                run += ab.magnitude;
            }
            return along;
        }

        // ---------------------------------------------------------------------
        // the parchment texture (made once a run, at the size the graphics setting allows)
        // ---------------------------------------------------------------------

        [AutoStaticsCleanup] static Texture2D parchTex, parchBack;
        [AutoStaticsCleanup] static int parchQuality = -1, parchMask = -1;
        Material mapMaterial;

        static readonly Color32 Ink = new Color32(58, 36, 22, 255);

        static Texture2D ParchmentTexture(int quality)
        {
            if (parchTex != null && parchQuality == quality && parchMask == PaintKey()) return parchTex;   // again only when the quality or the reached chapters change
            int W, H;
            var px = PaintParchment(quality, out W, out H);
            if (parchTex != null) Object.Destroy(parchTex);
            parchTex = new Texture2D(W, H, TextureFormat.RGBA32, true);
            parchTex.SetPixels32(px);
            parchTex.Apply(true, true);   // mipmaps, then let the CPU copy go
            parchTex.wrapMode = TextureWrapMode.Clamp;
            parchTex.anisoLevel = quality >= 1 ? 4 : 1;
            parchQuality = quality; parchMask = PaintKey();
            return parchTex;
        }

        static int PaintSize(int quality) { return quality >= 2 ? 1792 : quality == 1 ? 1408 : 1024; }

        /// <summary>Paints the whole world for the chapters now reached (chapterOpen), small: the overview every tile
        /// wears until its own sharp painting is ready, and what a reveal inks in.</summary>
        static Color32[] PaintParchment(int quality, out int W, out int H)
        {
            W = PaintSize(quality); H = Mathf.RoundToInt(W / Aspect);
            return PaintArea(0f, 0f, 1f, 1f, W, H);
        }

        /// <summary>Paints the part of the world between (u0, v0) and (u1, v1) into a W x H picture. Line widths are
        /// set in world units, so every tile and the overview draw the same lines at their own sharpness.</summary>
        static Color32[] PaintArea(float u0, float v0, float u1, float v1, int W, int H)
        {
            int GW, GH;
            var field = PaintField(u0, v0, u1, v1, W, H, out GW, out GH);
            var px = new Color32[W * H];
            PaintRows(u0, v0, u1, v1, W, H, px, 0, H, field, GW, GH);
            return px;
        }

        /// <summary>The land on a coarse grid over the area (GW x GH cells); the painter reads the shore distance from it.</summary>
        static float[] PaintField(float u0, float v0, float u1, float v1, int W, int H, out int GW, out int GH)
        {
            GW = Mathf.Clamp(W / 4, 48, 320); GH = Mathf.Clamp(Mathf.RoundToInt(GW * (v1 - v0) / ((u1 - u0) * Aspect)), 24, 320);
            var field = new float[(GW + 1) * (GH + 1)];
            for (int y = 0; y <= GH; y++) for (int x = 0; x <= GW; x++) field[y * (GW + 1) + x] = Land(u0 + (u1 - u0) * x / GW, v0 + (v1 - v0) * y / GH);
            return field;
        }

        /// <summary>Paints rows y0 to y1 of the area's W x H picture into px.</summary>
        static void PaintRows(float u0, float v0, float u1, float v1, int W, int H, Color32[] px, int y0, int y1, float[] field, int GW, int GH)
        {
            float pxPerV = H / (v1 - v0);   // field units are v units
            var rng = new System.Random(4211);
            var stains = new Vector4[6];
            for (int i = 0; i < stains.Length; i++) stains[i] = new Vector4((float)rng.NextDouble(), (float)rng.NextDouble(), 0.03f + (float)rng.NextDouble() * 0.07f, 0.4f + (float)rng.NextDouble() * 0.6f);
            float paintDetail = painting != null ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2800f, 5600f, W / (u1 - u0))) : 0f;
            Vector2 rose = new Vector2(0.33f, 0.21f); float roseR = 0.07f;   // in the open western ocean
            for (int y = y0; y < y1; y++)
            {
                float v = v0 + (v1 - v0) * (y + 0.5f) / H;
                for (int x = 0; x < W; x++)
                {
                    float u = u0 + (u1 - u0) * (x + 0.5f) / W;
                    // aged paper: mottled, fibrous, darker and browner toward the ragged edge
                    float mott = Mathf.PerlinNoise(u * 6f, v * 6f) * 0.6f + Mathf.PerlinNoise(u * 23f + 5f, v * 23f + 2f) * 0.4f;
                    float fib = Mathf.PerlinNoise(u * 140f, v * 14f);
                    float edgeD = Mathf.Min(Mathf.Min(u, 1f - u) * Aspect, Mathf.Min(v, 1f - v)) + (Mathf.PerlinNoise(u * 30f, v * 30f) - 0.5f) * 0.03f;
                    float burn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edgeD / 0.09f));
                    float lum = (0.88f + mott * 0.12f + (fib - 0.5f) * 0.04f) * Mathf.Lerp(0.5f, 1f, burn);
                    float r = 236f * lum, g = 218f * lum * Mathf.Lerp(0.92f, 1f, burn), b = 176f * lum * Mathf.Lerp(0.8f, 1f, burn);
                    // tea stains: a faint ring with a soft middle
                    foreach (var s in stains)
                    {
                        float d = new Vector2((u - s.x) * Aspect, v - s.y).magnitude / s.z;
                        if (d < 1.1f) { float k = (Mathf.Exp(-Mathf.Pow((d - 1f) / 0.05f, 2f)) * 0.06f + (d < 1f ? 0.03f : 0f)) * s.w; r *= 1f - k * 0.6f; g *= 1f - k * 0.75f; b *= 1f - k; }
                    }
                    float pr = r, pg = g, pb = b;   // the bare paper, for chapters not yet reached
                    // the land: a faint green-brown wash, its coast inked, a band of hatching inside it, ripples offshore
                    float gx = (u - u0) / (u1 - u0) * GW, gy = (v - v0) / (v1 - v0) * GH;
                    int ix = Mathf.Clamp((int)gx, 0, GW - 1), iy = Mathf.Clamp((int)gy, 0, GH - 1);
                    float fx = Mathf.Clamp01(gx - ix), fy = Mathf.Clamp01(gy - iy);
                    int G1 = GW + 1;
                    float f00 = field[iy * G1 + ix], f10 = field[iy * G1 + ix + 1], f01 = field[(iy + 1) * G1 + ix], f11 = field[(iy + 1) * G1 + ix + 1];
                    float f = Mathf.Lerp(Mathf.Lerp(f00, f10, fx), Mathf.Lerp(f01, f11, fx), fy);
                    float dPx = f * pxPerV;   // signed distance to the shore, in pixels (the field is close to a distance)
                    float ink = 0f;
                    float scale = Mathf.Max(0.6f, pxPerV * Aspect / 4096f);   // line widths are fixed in world units (at chapter zoom they look as they did on the old one-screen map), never thinner than readable on the overview
                    // the lake is water inside the land: a wash, no sea ripples
                    bool inLake = InLake(u, v);
                    if (painting != null)
                    {
                        // Muse's painting, soaking out into bare paper at the world's edge
                        float cr, cg, cb; Painted(u, v, paintDetail, out cr, out cg, out cb);
                        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((edgeD - 0.034f) / 0.03f));
                        r = Mathf.Lerp(r, cr, k); g = Mathf.Lerp(g, cg, k); b = Mathf.Lerp(b, cb, k);
                    }
                    else if (f > 0f)
                    {
                        // land: a warm green-ochre wash, lighter on the rises, so it stands clear of the sea
                        float hill = Mathf.PerlinNoise(u * 11f + 2f, v * 11f + 9f);
                        r *= 0.84f + hill * 0.06f; g *= 0.93f + hill * 0.04f; b *= 0.72f + hill * 0.04f;   // olive, less yellow
                    }
                    else
                    {
                        // sea and lake: a faint blue-green wash, strongest along the shore
                        float near = Mathf.Clamp01(1f + dPx / (34f * scale));
                        float k = (inLake ? 0.55f : 0.18f + near * 0.3f);
                        r *= 1f - 0.16f * k; g *= 1f - 0.04f * k; b *= 1f + 0.02f * k;
                        // a lake is painted in its water's own colour, so it reads the same where its 3D water hides near the frame
                        if (inLake) { r = Mathf.Lerp(r, 84f, 0.7f); g = Mathf.Lerp(g, 136f, 0.7f); b = Mathf.Lerp(b, 136f, 0.7f); }
                    }
                    if (painting == null) ink = Mathf.Max(ink, 1f - Mathf.Clamp01((Mathf.Abs(dPx) - 0.9f * scale) / (0.9f * scale)));
                    if (painting != null) { }
                    else if (f < 0f && !inLake)
                    {
                        for (int k = 1; k <= 4; k++)
                        {
                            float at = -k * 7f * scale;
                            float w = Mathf.Abs(dPx - at);
                            ink = Mathf.Max(ink, (1f - Mathf.Clamp01((w - 0.35f * scale) / (0.7f * scale))) * (0.55f / k));
                        }
                    }
                    else if (f > 0f && dPx < 9f * scale)   // (not in the lake: that hatched it all over)
                    {
                        // shore hatching: short diagonal strokes just inside the coast
                        float h = Mathf.Repeat((u * Aspect + v) * pxPerV / (4.2f * scale), 1f);
                        ink = Mathf.Max(ink, (h < 0.22f ? 0.35f : 0f) * (1f - dPx / (9f * scale)));
                    }
                    // rivers (a blue wash with an inked edge), the great Inca road (dotted) and the voyages (dashed, at sea)
                    var sp2 = new Vector2(u * Aspect, v);
                    if (painting != null) { }   // the painting has its own rivers, and the story trail its own roads
                    else if (f > 0f)
                    {
                        float rd = Mathf.Min(SegDist(sp2, Amazon), SegDist(sp2, LakamtunRiver)) * pxPerV;
                        float rw = 2.2f * scale;
                        if (rd < rw) { float k = 1f - rd / rw; r = Mathf.Lerp(r, 120f, k * 0.7f); g = Mathf.Lerp(g, 150f, k * 0.7f); b = Mathf.Lerp(b, 150f, k * 0.7f); }
                        ink = Mathf.Max(ink, (1f - Mathf.Clamp01(Mathf.Abs(rd - rw) / (0.6f * scale))) * 0.6f);
                        float roadD = SegDist(sp2, IncaRoad) * pxPerV;
                        if (roadD < 1.1f * scale && Mathf.Repeat(SegAlong(sp2, IncaRoad) * pxPerV / (6f * scale), 1f) < 0.5f) ink = Mathf.Max(ink, 0.75f);
                        // the roads between chapters: a firm dashed line, once the chapter it leads to is reached
                        for (int ri = 0; ri < travelRoads.Count; ri++)
                        {
                            if (!chapterOpen[travelRoadTo[ri]]) continue;
                            float td = SegDist(sp2, travelRoads[ri]) * pxPerV;
                            if (td < 1.4f * scale && Mathf.Repeat(SegAlong(sp2, travelRoads[ri]) * pxPerV / (8f * scale), 1f) < 0.7f) ink = Mathf.Max(ink, 0.8f);
                        }
                    }
                    else if (!inLake)
                    {
                        for (int vi = 0; vi < Voyages.Length; vi++)
                        {
                            if (!VoyageShown(vi)) continue;
                            float vd = SegDist(sp2, Voyages[vi]) * pxPerV;
                            if (vd < 1.2f * scale && Mathf.Repeat(SegAlong(sp2, Voyages[vi]) * pxPerV / (9f * scale), 1f) < 0.55f) ink = Mathf.Max(ink, 0.7f);
                        }
                    }
                    // chapters not yet reached: bare paper, no land drawn (it inks itself in once you get there)
                    if (ink > 0f) { r = Mathf.Lerp(r, Ink.r, ink); g = Mathf.Lerp(g, Ink.g, ink); b = Mathf.Lerp(b, Ink.b, ink); }
                    float blank = Blank(u, v);
                    if (blank > 0f)
                    {
                        r = Mathf.Lerp(r, pr, blank); g = Mathf.Lerp(g, pg, blank); b = Mathf.Lerp(b, pb, blank);
                        // not reached yet: a faint pencil sketch of the coasts, lakes and the great river, broken like a
                        // quick hand drawing, so the world's size shows before its ink does
                        float pen = 1f - Mathf.Clamp01((Mathf.Abs(dPx) - 0.7f * scale) / (0.8f * scale));
                        if (f > 0f) { float rv = SegDist(sp2, Amazon) * pxPerV; pen = Mathf.Max(pen, (1f - Mathf.Clamp01(Mathf.Abs(rv - 1.6f * scale) / (0.7f * scale))) * 0.8f); }
                        float gap = Mathf.PerlinNoise(u * 260f + 3f, v * 260f + 9f);
                        pen *= Mathf.SmoothStep(0.25f, 0.45f, gap) * blank * 0.58f;
                        if (pen > 0f) { r = Mathf.Lerp(r, 96f, pen); g = Mathf.Lerp(g, 90f, pen); b = Mathf.Lerp(b, 84f, pen); }
                    }
                    ink = 0f;
                    // the compass rose in the western sea: two rings and an eight-pointed star
                    var rp = new Vector2((u - rose.x) * Aspect, v - rose.y);
                    float rr = rp.magnitude / roseR;
                    if (rr < 1.08f)
                    {
                        float a = Mathf.Atan2(rp.y, rp.x);
                        float main = Mathf.Pow(Mathf.Abs(Mathf.Cos(2f * a)), 14f), diag = Mathf.Pow(Mathf.Abs(Mathf.Sin(2f * a)), 14f) * 0.62f;
                        float lim = 0.1f + 0.9f * Mathf.Max(main, diag);
                        if (rr < lim) ink = Mathf.Max(ink, Mathf.Sin(a * 4f) > 0f ? 0.85f : 0.45f);   // half of each point shaded
                        ink = Mathf.Max(ink, 1f - Mathf.Clamp01(Mathf.Abs(rr - 1f) * roseR * pxPerV / (0.9f * scale)));
                        ink = Mathf.Max(ink, (1f - Mathf.Clamp01(Mathf.Abs(rr - 0.9f) * roseR * pxPerV / (0.6f * scale))) * 0.7f);
                    }
                    // a double border with corner blocks
                    float bd = Mathf.Min(Mathf.Min(u, 1f - u) * Aspect, Mathf.Min(v, 1f - v));
                    float bpx = bd * pxPerV;
                    ink = Mathf.Max(ink, 1f - Mathf.Clamp01(Mathf.Abs(bpx - 0.035f * pxPerV) / (1.3f * scale)));
                    ink = Mathf.Max(ink, (1f - Mathf.Clamp01(Mathf.Abs(bpx - 0.046f * pxPerV) / (0.7f * scale))) * 0.8f);
                    float cu = Mathf.Min(u, 1f - u) * Aspect, cv = Mathf.Min(v, 1f - v);
                    if (cu > 0.03f && cu < 0.052f && cv > 0.03f && cv < 0.052f) ink = Mathf.Max(ink, 0.75f);
                    if (ink > 0f) { r = Mathf.Lerp(r, Ink.r, ink); g = Mathf.Lerp(g, Ink.g, ink); b = Mathf.Lerp(b, Ink.b, ink); }
                    px[y * W + x] = new Color32((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(g, 0, 255), (byte)Mathf.Clamp(b, 0, 255), 255);
                }
            }
            if (painting != null) PaintTrail(u0, v0, u1, v1, W, H, px, y0, y1);
        }

        [AutoStaticsCleanup] static Texture2D paperFrame;

        /// <summary>The parchment's own face: aged paper darkening toward its ragged edge, and an inked double border
        /// with corner blocks just outside the map window (the scrolling world shows inside it).</summary>
        static Texture2D PaperFrame()
        {
            if (paperFrame != null) return paperFrame;
            int W = 1024, H = Mathf.RoundToInt(W / Aspect);
            var px = new Color32[W * H];
            float ppu = W / MapW;                                 // pixels per parchment unit
            float wx = MapW * 0.5f - FrameM, wz = MapH * 0.5f - FrameM;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    float mott = Mathf.PerlinNoise(u * 6f, v * 6f) * 0.6f + Mathf.PerlinNoise(u * 23f + 5f, v * 23f + 2f) * 0.4f;
                    float fib = Mathf.PerlinNoise(u * 140f, v * 14f);
                    float edgeD = Mathf.Min(Mathf.Min(u, 1f - u) * Aspect, Mathf.Min(v, 1f - v)) + (Mathf.PerlinNoise(u * 30f, v * 30f) - 0.5f) * 0.03f;
                    float burn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edgeD / 0.05f));
                    float lum = (0.86f + mott * 0.12f + (fib - 0.5f) * 0.04f) * Mathf.Lerp(0.5f, 1f, burn);
                    float r = 236f * lum, g = 218f * lum * Mathf.Lerp(0.92f, 1f, burn), b = 176f * lum * Mathf.Lerp(0.8f, 1f, burn);
                    // distance outside the map window, in pixels (the border hugs it)
                    float px0 = (u - 0.5f) * MapW, pz0 = (v - 0.5f) * MapH;
                    float out_ = Mathf.Max(Mathf.Abs(px0) - wx, Mathf.Abs(pz0) - wz) * ppu;
                    float ink = 0f;
                    ink = Mathf.Max(ink, 1f - Mathf.Clamp01(Mathf.Abs(out_ - 2.5f) / 1.6f));
                    ink = Mathf.Max(ink, (1f - Mathf.Clamp01(Mathf.Abs(out_ - 9f) / 0.9f)) * 0.8f);
                    // a soft shadow of age just outside the window, where the map meets the frame
                    if (out_ > 0f && out_ < 14f) { float k = (1f - out_ / 14f) * 0.12f; r *= 1f - k; g *= 1f - k; b *= 1f - k; }
                    float cx = Mathf.Abs(px0) - wx, cz = Mathf.Abs(pz0) - wz;
                    if (cx * ppu > 0f && cx * ppu < 12f && cz * ppu > 0f && cz * ppu < 12f) ink = Mathf.Max(ink, 0.75f);
                    if (ink > 0f) { r = Mathf.Lerp(r, Ink.r, ink); g = Mathf.Lerp(g, Ink.g, ink); b = Mathf.Lerp(b, Ink.b, ink); }
                    px[y * W + x] = new Color32((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(g, 0, 255), (byte)Mathf.Clamp(b, 0, 255), 255);
                }
            paperFrame = new Texture2D(W, H, TextureFormat.RGBA32, true);
            paperFrame.SetPixels32(px);
            paperFrame.Apply(true, true);
            paperFrame.wrapMode = TextureWrapMode.Clamp;
            return paperFrame;
        }

        /// <summary>The back of the paper: plain aged parchment, no ink (it shows on the outside of the roll).</summary>
        static Texture2D ParchmentBack()
        {
            if (parchBack != null) return parchBack;
            int W = 256, H = 160;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, v = y / (float)H;
                    float lum = 0.82f + Mathf.PerlinNoise(u * 9f, v * 9f) * 0.12f + (Mathf.PerlinNoise(u * 90f, v * 9f) - 0.5f) * 0.05f;
                    px[y * W + x] = new Color32((byte)(222 * lum), (byte)(200 * lum), (byte)(156 * lum), 255);
                }
            parchBack = new Texture2D(W, H, TextureFormat.RGBA32, true);
            parchBack.SetPixels32(px);
            parchBack.Apply(true, true);
            parchBack.wrapMode = TextureWrapMode.Repeat;
            return parchBack;
        }

        // ---------------------------------------------------------------------
        // the rolling parchment: one grid, front (the map) and back (plain) as two sub-meshes
        // ---------------------------------------------------------------------

        const int NX = 140, NY = 36;
        const float PaperT = 0.0045f, CoreR = 0.07f;   // paper thickness and the roll's empty core
        Mesh parchMesh;
        float contactR;
        readonly List<Vector3> pv = new List<Vector3>();
        readonly List<Vector3> pn = new List<Vector3>();

        void BuildParchment()
        {
            parchMesh = new Mesh();
            parchMesh.name = "Parchment";
            parchMesh.MarkDynamic();
            var uv = new List<Vector2>();
            var uvBack = new List<Vector2>();
            int row = NX + 1;
            for (int side = 0; side < 2; side++)
                for (int j = 0; j <= NY; j++)
                    for (int i = 0; i <= NX; i++)
                    {
                        pv.Add(Vector3.zero); pn.Add(Vector3.up);
                        // front: the whole map; back: the plain paper tiled
                        uv.Add(side == 0 ? new Vector2(i / (float)NX, j / (float)NY) : new Vector2(i / (float)NX * 6f, j / (float)NY * 4f));
                    }
            var front = new List<int>(); var back = new List<int>();
            int off = row * (NY + 1);
            for (int j = 0; j < NY; j++)
                for (int i = 0; i < NX; i++)
                {
                    int a = j * row + i, b = a + 1, c = a + row, d = c + 1;
                    front.Add(a); front.Add(c); front.Add(d); front.Add(a); front.Add(d); front.Add(b);
                    back.Add(off + a); back.Add(off + d); back.Add(off + c); back.Add(off + a); back.Add(off + b); back.Add(off + d);
                }
            parchMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            parchMesh.SetVertices(pv);
            parchMesh.SetNormals(pn);
            parchMesh.SetUVs(0, uv);
            parchMesh.subMeshCount = 2;
            parchMesh.SetTriangles(front, 0);
            parchMesh.SetTriangles(back, 1);
            var go = new GameObject("Parchment");
            go.transform.SetParent(world.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = parchMesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mFront = RenderKit.Lit(PaperFrame(), Color.white, 0.16f);   // the map itself lies on it as tiles (CampaignMapView)
            mapMaterial = mFront;
            mFront.mainTexture.wrapMode = TextureWrapMode.Clamp;
            var mBack = RenderKit.Lit(ParchmentBack(), new Color(0.95f, 0.92f, 0.86f), 0.1f);
            mr.sharedMaterials = new[] { mFront, mBack };
        }

        /// <summary>Lays the paper out for an unroll amount (0 rolled up at the left edge, 1 flat). The flat part
        /// lies on the table; past the roll's contact line the paper winds round a spiral whose outer radius
        /// shrinks as less paper is left in it.</summary>
        void ApplyUnroll(float open)
        {
            if (parchMesh == null) return;
            float x0 = -MapW * 0.5f;
            float R = x0 + Mathf.Clamp01(open) * MapW;           // the contact line
            contactR = R;
            float left = MapW * (1f - Mathf.Clamp01(open));       // paper still in the roll
            float k = PaperT / Mathf.PI;
            float rOut = Mathf.Sqrt(CoreR * CoreR + k * left);
            int row = NX + 1, off = row * (NY + 1);
            for (int i = 0; i <= NX; i++)
            {
                float s = i / (float)NX * MapW;
                float a = (x0 + s) - R;                           // arc length past the contact line
                Vector3 p, n;
                if (a <= 0f) { p = new Vector3(x0 + s, 0.004f, 0f); n = Vector3.up; }
                else
                {
                    float r = Mathf.Sqrt(Mathf.Max(CoreR * CoreR, rOut * rOut - k * a));
                    float th = 2f * (rOut - r) / k;               // the spiral's angle at this arc length
                    float sn = Mathf.Sin(th), cs = Mathf.Cos(th);
                    p = new Vector3(R + r * sn, rOut - r * cs + 0.004f, 0f);
                    n = new Vector3(-sn, cs, 0f);                 // the map side faces the roll's centre
                }
                for (int j = 0; j <= NY; j++)
                {
                    float z = (j / (float)NY - 0.5f) * MapH;
                    int idx = j * row + i;
                    pv[idx] = new Vector3(p.x, p.y, z); pn[idx] = n;
                    pv[off + idx] = new Vector3(p.x, p.y, z) - n * 0.0025f; pn[off + idx] = -n;
                }
            }
            parchMesh.SetVertices(pv);
            parchMesh.SetNormals(pn);
            parchMesh.RecalculateBounds();
        }

        // ---------------------------------------------------------------------
        // the room: the table, candles and props
        // ---------------------------------------------------------------------

        class Candle { public Transform flame, glow; public Light light; public float seed, baseI; public bool bowl; }
        readonly List<Candle> candles = new List<Candle>();
        Light key;

        void BuildKeyLight(Transform t)
        {
            // a dim key light from above the far side: soft shadows under the roll, the props and (later) the token
            var kg = new GameObject("Key"); kg.transform.SetParent(t, false);
            key = kg.AddComponent<Light>(); key.type = LightType.Directional;
            key.color = new Color32(255, 222, 184, 255); key.intensity = 0.95f;
            kg.transform.rotation = Quaternion.Euler(58f, -28f, 0f);
            RenderKit.SunShadows(key, quality, Settings.BatterySaver, 0.75f);
        }

        void BuildRoom()
        {
            if (BuildTable()) return;   // the council table (CampaignMapTable); the old candle-lit one stands in without its files
            var t = world.transform;
            // the table: a broad slab of dark planks with a thick rim
            var planks = Tex("wood_planks");
            var topMat = RenderKit.Lit(planks, new Color32(120, 84, 58, 255), 0.22f);
            RenderKit.Bump(topMat, Nrm("wood_planks"), 0.8f);
            var top = Piece("TableTop", Meshes.Box(27f, 0.5f, 18f, 3f), topMat, t);
            top.transform.position = new Vector3(0f, -0.5f, 0f);
            var rimMat = RenderKit.Lit(planks, new Color32(70, 46, 30, 255), 0.3f);
            foreach (var r in new[] { new Vector4(0f, 9.15f, 27.6f, 0.5f), new Vector4(0f, -9.15f, 27.6f, 0.5f), new Vector4(13.8f, 0f, 0.5f, 18.8f), new Vector4(-13.8f, 0f, 0.5f, 18.8f) })
            {
                var rim = Piece("TableRim", Meshes.Box(r.z, 0.75f, r.w, 2f), rimMat, t);
                rim.transform.position = new Vector3(r.x, -0.6f, r.y);
            }
            BuildKeyLight(t);

            // candles at the four corners, beyond the parchment
            var wax = RenderKit.Lit(null, new Color32(236, 222, 196, 255), 0.35f);
            var brass = RenderKit.Lit(null, new Color32(176, 132, 62, 255), 0.6f, 0.85f);
            var flameMat = RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(1f, 0.72f, 0.32f, 0.95f), 3005);
            var coreMat = RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(1f, 0.96f, 0.8f, 1f), 3006);
            var cs = new[] { new Vector3(-10.9f, 1.05f, 5.9f), new Vector3(10.7f, 1.3f, 6.1f), new Vector3(11.1f, 0.95f, -6.4f), new Vector3(-10.6f, 1.2f, -6.6f) };
            for (int i = 0; i < cs.Length; i++)
            {
                var at = new Vector3(cs[i].x, 0f, cs[i].z); float h = cs[i].y;
                var dish = Piece("Dish", Meshes.Cylinder(0.55f, 0.06f, 24, 1f), brass, t); dish.transform.position = at;
                var stick = Piece("Candle", Meshes.Cylinder(0.2f, h, 18, 1f), wax, t); stick.transform.position = at + Vector3.up * 0.06f;
                var c = new Candle { seed = i * 7.3f, baseI = quality >= 1 ? 2.2f : 1.6f };
                var fp = at + Vector3.up * (h + 0.2f);
                var fl = Piece("Flame", Meshes.Quad(0.34f, 0.6f, 0.15f), flameMat, t); fl.transform.position = fp; c.flame = fl.transform;
                var core = Piece("FlameCore", Meshes.Quad(0.14f, 0.26f, 0.08f), coreMat, fl.transform); core.transform.localPosition = new Vector3(0, -0.05f, -0.01f);
                var gl = Piece("Glow", Meshes.Quad(2.6f, 2.6f, 0f), RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(1f, 0.6f, 0.25f, 0.22f), 3004), t);
                gl.transform.position = fp + Vector3.up * 0.1f; c.glow = gl.transform;
                var lg = new GameObject("CandleLight"); lg.transform.SetParent(t, false); lg.transform.position = fp + Vector3.up * 0.15f;
                c.light = lg.AddComponent<Light>(); c.light.type = LightType.Point; c.light.color = new Color32(255, 168, 92, 255);
                c.light.range = 17f; c.light.intensity = c.baseI; c.light.shadows = LightShadows.None;
                candles.Add(c);
            }

            // an ink pot and its quill, by the right-hand edge
            var glass = RenderKit.Lit(null, new Color32(20, 22, 26, 255), 0.85f);
            var pot = Piece("InkPot", Meshes.Cylinder(0.48f, 0.5f, 24, 1f), glass, t); pot.transform.position = new Vector3(9.7f, 0f, -2.6f);
            var neck = Piece("InkNeck", Meshes.Cylinder(0.22f, 0.16f, 18, 1f), glass, t); neck.transform.position = new Vector3(9.7f, 0.42f, -2.6f);
            // the quill leans out of the pot, up and toward the map
            var qDir = new Vector3(-0.45f, 0.78f, 0.42f).normalized;
            var shaft = Piece("QuillShaft", Meshes.Cylinder(0.025f, 2.5f, 6, 1f), RenderKit.Lit(null, new Color32(200, 186, 150, 255), 0.3f), t);
            shaft.transform.position = new Vector3(9.7f, 0.2f, -2.6f);
            shaft.transform.rotation = Quaternion.FromToRotation(Vector3.up, qDir);
            var quill = Piece("Quill", Meshes.Leaf(1.8f, 0.42f, 0.1f), RenderKit.Lit(null, new Color32(226, 220, 206, 255), 0.2f), t);
            quill.transform.position = shaft.transform.position + qDir * 0.75f;
            quill.transform.rotation = Quaternion.LookRotation(qDir, Vector3.up);

            // a jade dagger driven into the table, pinning the parchment's far-right corner
            var jade = RenderKit.Lit(null, new Color32(52, 150, 112, 255), 0.75f);
            var gold = RenderKit.Lit(null, new Color32(212, 164, 70, 255), 0.65f, 0.9f);
            var dag = new GameObject("Dagger"); dag.transform.SetParent(t, false);
            dag.transform.position = new Vector3(MapW * 0.5f - 0.35f, 0f, MapH * 0.5f - 0.35f);
            dag.transform.rotation = Quaternion.Euler(8f, 35f, -6f);
            var blade = Piece("Blade", Meshes.Pyramid(0.22f, 1.5f), jade, dag.transform);
            blade.transform.localPosition = new Vector3(0f, 1.1f, 0f); blade.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);   // point down, into the wood
            blade.transform.localScale = new Vector3(1f, 1f, 0.3f);
            var guard = Piece("Guard", Meshes.BevelBox(0.62f, 0.1f, 0.16f, 0.03f, 1f), gold, dag.transform); guard.transform.localPosition = new Vector3(0f, 1.12f, 0f);
            var grip = Piece("Grip", Meshes.Cylinder(0.07f, 0.55f, 12, 1f), RenderKit.Lit(null, new Color32(62, 38, 24, 255), 0.3f), dag.transform); grip.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var pommel = Piece("Pommel", Meshes.Blob(0.11f, 10, 3), gold, dag.transform); pommel.transform.localPosition = new Vector3(0f, 1.8f, 0f);

            // brass dividers lying open by the left-hand edge, and a scatter of obsidian markers
            var div = new GameObject("Dividers"); div.transform.SetParent(t, false); div.transform.position = new Vector3(-9.6f, 0.04f, -3.2f);
            foreach (var ang in new[] { -12f, 14f })
            {
                var leg = Piece("Leg", Meshes.BevelBox(0.09f, 0.05f, 2.4f, 0.02f, 1f), brass, div.transform);
                leg.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
                leg.transform.localPosition = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0f, 1.2f);
            }
            var hinge = Piece("Hinge", Meshes.Cylinder(0.12f, 0.08f, 14, 1f), brass, div.transform); hinge.transform.localPosition = Vector3.zero;
            var obs = RenderKit.Lit(null, new Color32(18, 16, 20, 255), 0.9f);
            var rng = new System.Random(77);
            for (int i = 0; i < 7; i++)
            {
                var m = Piece("Marker", Meshes.Cylinder(0.16f, 0.1f, 14, 1f), obs, t);
                m.transform.position = new Vector3(9.2f + (float)rng.NextDouble() * 2.6f, 0f, 1.5f + (float)rng.NextDouble() * 4.6f);
            }
        }

        /// <summary>Candle flames flicker and face the camera; their light breathes with them.</summary>
        void AnimateRoom(float dt)
        {
            float time = Time.unscaledTime;
            foreach (var c in candles)
            {
                float n = Mathf.PerlinNoise(time * 3.1f + c.seed, c.seed * 0.7f), n2 = Mathf.PerlinNoise(time * 7.3f + c.seed * 2f, 1.3f);
                if (c.light != null) c.light.intensity = c.baseI * (0.82f + n * 0.3f + n2 * 0.08f);
                if (c.flame != null)
                {
                    var to = cam.transform.position - c.flame.position; to.y = 0f;
                    if (c.bowl) c.flame.rotation = cam.transform.rotation;   // a wide fire, seen well from above
                    else if (to.sqrMagnitude > 0.001f) c.flame.rotation = Quaternion.LookRotation(-to.normalized);
                    c.flame.localScale = new Vector3(0.9f + n2 * 0.2f, 0.85f + n * 0.35f, 1f);
                }
                if (c.glow != null) c.glow.rotation = cam.transform.rotation;
            }
        }
    }
}
