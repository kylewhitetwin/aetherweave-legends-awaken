using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The canal gardens rebuilt (Kyle, 31 Dec: the market's and jungle's way, with more light, fog and effects). Gold early light across
    /// the water, mist lying on it, sunbeams; a path of trodden earth between overflowing beds; floating plots packed with maize,
    /// flowers and beans, slim willows at their banks, lilies, loaded canoes, herons, people at work; the white city far off in the haze.
    /// </summary>
    public partial class CityStage
    {
        Material plants, lake, soilMat, reedRoof;
        enum Plant { Marigold, Cosmos, Amaranth, Sunflower, Maize, Beans, Squash, Herbs, Lilies, Sedge, Nopal, Agave, Willow, Grass, Dahlia, Heron }

        void GardenAir(ref Color sun, ref float power, ref float tilt, ref float turn)
        {
            sun = new Color(1f, 0.86f, 0.60f); power = 1.62f; tilt = 32f; turn = 86f;
            AmbientSky = new Color(0.44f, 0.55f, 0.72f); AmbientEquator = new Color(0.50f, 0.52f, 0.56f); AmbientGround = new Color(0.42f, 0.38f, 0.26f);
            FogColor = new Color(0.72f, 0.82f, 0.90f); moteTint = new Color(1f, 0.92f, 0.66f); FogStart = 38f; FogEnd = 165f;
            Grade.exposure = 0.22f; Grade.contrast = 11f; Grade.saturation = 6f; Grade.temperature = 3f; Grade.bloom = 0.85f; Grade.vignette = 0.22f;
            airMist = new Vector4(-0.15f, 0.26f, 29f, 0.17f); mistTint = new Color(0.80f, 0.88f, 0.94f); distance = 0.34f; BlurFrom = 29f; BlurTo = 80f;
        }

        static readonly Vector4 GardenClouds = new Vector4(0.36f, 10f, 0.5f, 0.25f);

        void GardenSurfaces(Near k)
        {
            var grime = new Color(0.50f, 0.50f, 0.36f); var c = GardenClouds;
            var t = CityTex.Load("garden_plants"); if (t != null) { t.wrapMode = TextureWrapMode.Clamp; plants = LeafMat(t, new Color(1f, 0.97f, 0.90f), c); k.flat.Add(plants); }
            ground = GroundMat(CityTex.Load("farm_grass"), CityTex.LoadNormal("farm_grass"), ProtoTextures.Dirt(), new Color(0.80f, 0.80f, 0.62f), 0.8f, new Color(0.72f, 0.54f, 0.38f), new Vector4(0f, 0f, 1f, 0f), c); k.flat.Add(ground);
            soilMat = WornMat(CityTex.Load("farm_soil"), CityTex.LoadNormal("farm_soil"), new Color(0.86f, 0.74f, 0.62f), 1f, new Vector4(0.2f, 0.3f, 0.9f, 0f), grime, c); k.flat.Add(soilMat);
            reedRoof = WornMat(CityTex.Load("farm_thatch"), CityTex.LoadNormal("farm_thatch"), new Color(0.94f, 0.84f, 0.66f), 1f, new Vector4(0.1f, 0f, 0.8f, 0.05f), grime, c);
        }

        // ================================================================ ground and water

        /// <summary>The floating plots: middle, depth, half width (as the layout has them).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly float[,] Plots = { { -15.5f, 13.6f, 5f }, { -3.6f, 13.2f, 4.6f }, { 9.4f, 13.8f, 5.4f }, { 22.6f, 13.6f, 5f }, { -9.4f, 19.6f, 6f }, { 5.4f, 19.4f, 6f }, { 20.4f, 19.8f, 6.2f }, { -24.4f, 19.6f, 6f } };

        Color Bed(float s, float d)
        {
            float wob = Mathf.PerlinNoise(s * 0.31f + 3f, d * 0.31f + 8f) - 0.5f, wob2 = Mathf.PerlinNoise(s * 0.95f, d * 0.95f + 20f) - 0.5f;
            float way = Bell((d + 0.3f + 0.9f * Mathf.Sin(s * 0.17f) + wob * 2.6f) / 4.7f), down = Bell((s - 1.4f + wob * 2f) / 2.0f) * Mathf.Clamp01((d - 1f) / 3f);      // the path, and where it goes down to the water
            float wet = Bell((s - 1.6f) / 1.5f) * Bell((d - 7.3f) / 0.7f);
            float light = LightAt(s, d) * Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, (d + 9.5f) / 6.5f)) * Mathf.Lerp(1f, 0.68f, Mathf.SmoothStep(0f, 1f, (Mathf.Abs(s - 1f) - 8f) / 9f)) * Mathf.Lerp(1f, 0.66f, Mathf.Clamp01((d - 5f) / 1.5f) * (1f - down));
            return new Color(light, Mathf.Clamp01(Mathf.Max(way * 0.92f, down * 0.95f) + wob2 * 0.25f), Mathf.Clamp01(wet), 1f);
        }

        Color Lake(float s, float d)
        {
            float near = Mathf.Clamp01(1f - (d - Quay) / 1.3f);
            for (int i = 0; i < Plots.GetLength(0); i++)
            {
                float x = Mathf.Max(0f, Mathf.Abs(s - Plots[i, 0]) - Plots[i, 2]), front = Plots[i, 1] - 1.65f - d, z = front > 0f ? front * 0.55f : Mathf.Max(0f, d - Plots[i, 1] - 1.65f) * 1.6f;      // a bank is mirrored on our side of it
                near = Mathf.Max(near, 1f - Mathf.Sqrt(x * x + z * z) / 1.35f);
            }
            return new Color(Mathf.Lerp(1f, 0.72f, near), Mathf.Clamp01(near), 0f, 1f);
        }

        void GardenGround(Near k, Transform root)
        {
            foreach (var i in Layout(look.kind, look.dress, false, detail))
                if (i.y < 0.1f && (i.kind == Kind.Plot || i.kind == Kind.Basket || i.kind == Kind.Goods || i.kind == Kind.Jar || i.kind == Kind.Bed || i.kind == Kind.Fence) && i.depth < Quay) Darken(i.side + 0.15f, i.depth, i.r * 1.5f, 0.7f, 0.42f);
            PaintedFloor(k[ground], -34f, 38f, -14f, Quay, detail == 0 ? 0.9f : 0.65f, 1.6f, Bed);
            System.Func<float, float, Color> plain = (s, d) => new Color(0.8f, 0.12f, 0f, 1f);
            PaintedFloor(k[ground], -90f, -34f, -14f, Quay, 30f, 1.6f, plain); PaintedFloor(k[ground], 38f, 90f, -14f, Quay, 30f, 1.6f, plain); PaintedFloor(k[ground], -120f, 130f, 30f, 120f, 40f, 3f, plain, -0.2f);
            StageDraw.Block(k[town.wood], 5f, -1f, Quay - 0.05f, 150f, 1.04f, 0.16f, 1.4f);      // planks hold the bank, posts hold the planks
            for (float s = -18f; s < 22f; s += 1.9f) k[town.wood].Frustum(At(s, -0.9f, Quay + 0.07f), 0.09f, 0.08f, 1.05f + 0.16f * Hash(s), 6, 1f, true, Quaternion.identity);
            lake = WaterMat(new Color(0.07f, 0.28f, 0.32f), new Color(0.34f, 0.62f, 0.80f), new Color(0.16f, 0.26f, 0.12f), GardenClouds);
            var w = new StageMesh.Builder(); PaintedFloor(w, -40f, 46f, Quay - 0.3f, 24f, detail == 0 ? 1.4f : 0.8f, 5f, Lake, Level); PaintedFloor(w, -110f, -40f, Quay - 0.3f, 24f, 30f, 5f, (s, d) => Color.red, Level); PaintedFloor(w, 46f, 120f, Quay - 0.3f, 24f, 30f, 5f, (s, d) => Color.red, Level); PaintedFloor(w, -110f, 120f, 24f, 34f, 12f, 5f, (s, d) => Color.red, Level);
            Piece("Lake", w.ToMesh("Lake"), lake, root, false);
        }

        // ================================================================ what grows

        /// <summary>More than the plain layout has: a hedge of flowers from where the fighting ground ends, tall things at both sides, plots crammed,
        /// willows, lilies, reeds, huts, people, and low growth close to us. d is which plant.</summary>
        static void Overgrown(System.Action<Kind, float, float, float, float, float, float> put, System.Func<float, float, float> roll, int detail)
        {
            int[] low = { 0, 7, 1, 6, 0, 14, 7, 1 }, tall = { 2, 3, 5, 2, 4, 3, 14, 5 }; int n = 0;
            for (float s = -20f; s <= 22f; s += detail == 0 ? 1.05f : 0.95f, n++)
            {
                if (s > -2.0f && s < 4.6f) continue;       // the landing
                float h = roll(0.62f, 0.90f); put(Kind.Plot, s + roll(-0.15f, 0.15f), 6.0f + roll(0f, 0.3f), h * 0.6f, h, 0f, low[(n * 3 + 1) % low.Length]);
            }
            for (float s = -20f; s <= 22f; s += detail == 0 ? 1.3f : 1.2f, n++)
            {
                if (s > -3.0f && s < 5.6f) { if (s < -2.0f || s > 4.7f) put(Kind.Plot, s, 7.4f, 0.6f, 0.80f, 0f, 9); continue; }
                float out_ = Mathf.Clamp01((Mathf.Abs(s - 1.3f) - 3.5f) / 6f), h = roll(1.0f, 1.3f) + 0.75f * out_; put(Kind.Plot, s + roll(-0.2f, 0.2f), 7.3f + roll(0f, 0.5f), h * 0.52f, h, 0f, tall[(n * 5 + 2) % tall.Length]);
            }
            // sedge and lilies round the plots, thick between them
            for (int i = 0; i < Plots.GetLength(0); i++)
            {
                float s = Plots[i, 0], d = Plots[i, 1], r = Plots[i, 2];
                for (float x = -r; x <= r; x += detail == 0 ? 2.2f : 1.3f) put(Kind.Plot, s + x + roll(-0.3f, 0.3f), d - 1.72f, 0.5f, roll(0.55f, 0.85f), Level - 0.05f, x % 3f < 1.2f ? 9 : 13);
                for (int e = -1; e <= 1; e += 2) if (i < 4 || detail > 0) put(Kind.Willow, s + e * (r - 0.6f), d + 1.2f * e, 1.0f, roll(4.3f, 5.8f), 0.1f, 0f);
                if (i < 7) put(Kind.Willow, s + roll(-1.5f, 1.5f), d + 1.5f, 0.9f, roll(3.8f, 5.0f), 0.1f, 0f);
            }
            float[,] pads = { { -9.6f, 9.5f, 1.5f }, { 2.9f, 9.3f, 1.2f }, { 14.6f, 9.8f, 1.6f }, { -5.8f, 10.9f, 1.1f }, { 6.4f, 9.2f, 1.0f }, { -14f, 10.6f, 1.4f }, { 0.9f, 11.6f, 1.2f }, { 3.3f, 14.2f, 1.0f } };
            for (int i = 0; i < (detail == 0 ? 5 : 8); i++) put(Kind.Pads, pads[i, 0], pads[i, 1], pads[i, 2], 0.02f, Level + 0.03f, 8f);
            put(Kind.Canoe, -15.6f, 9.5f, 2.4f, 0.75f, Level - 0.1f, 0f); put(Kind.Canoe, -2.9f, 9.7f, 2.3f, 0.75f, Level - 0.1f, 0f); put(Kind.Canoe, 11.6f, 9.9f, 2.4f, 0.75f, Level - 0.1f, 0f);
            put(Kind.Shelter, -18.2f, 14.1f, 1.5f, 2.5f, 0.1f, 0f); put(Kind.Shelter, 12.2f, 14.6f, 1.5f, 2.6f, 0.1f, 0f); put(Kind.Shelter, -7.2f, 20.4f, 1.6f, 2.6f, 0.1f, 0f);
            put(Kind.Plot, -6.9f, 9.1f, 0.5f, 1.25f, Level, 15f); put(Kind.Plot, 10.6f, 10.4f, 0.5f, 1.15f, Level, 15f);
            // the city goes on behind, with no way left to see out past it (Kyle, 31 Dec: "a blank opening that needs to be filled"): trees along the far bank, then roof over roof
            for (float s = -46f; s <= 52f; s += detail == 0 ? 2.3f : 1.6f) put(Kind.Plot, s + roll(-0.5f, 0.5f), 30.6f + roll(0f, 1.2f), 1.6f, roll(3.0f, 4.6f), -0.2f, 12f);
            for (float s = -40f; s <= 46f; s += 2.2f) put(Kind.Plot, s + roll(-0.5f, 0.5f), 29.9f, 1.1f, roll(1.5f, 2.1f), -0.3f, 4f);
            float[,] back = { { 47f, 3.4f, 5.2f }, { 55f, 4.6f, 6.6f }, { 64f, 6f, 8.4f } };
            for (int r = 0; r < (detail == 0 ? 2 : 3); r++)
                for (float s = -46f - r * 9f; s < 52f + r * 9f;) { float w = roll(4.2f, 7.4f); put(Kind.House, s + w * 0.5f, back[r, 0] + roll(-0.8f, 0.8f), w * 0.5f, roll(back[r, 1], back[r, 2]), -0.2f, 0f); s += w + 0.1f; }
            // the harvest, waiting by the landing
            float[,] picked = { { -1.3f, 6.5f, 0.75f, 0f }, { 4.1f, 6.4f, 0.8f, 9f }, { 4.9f, 6.9f, 0.95f, 8f }, { -2.2f, 6.9f, 0.85f, 4f }, { -12.6f, 3.2f, 1.1f, 8f }, { 14.2f, 3.0f, 1.0f, 2f } };
            for (int i = 0; i < picked.GetLength(0); i++) put(Kind.Goods, picked[i, 0], picked[i, 1], picked[i, 2] * 0.52f, picked[i, 2], 0f, picked[i, 3]);
            // both ends and the near corners
            float[,] ends = { { -12.9f, 1.6f, 2.0f, 3f }, { -13.6f, 4.2f, 2.5f, 4f }, { -12.1f, -1.2f, 1.3f, 11f }, { 14.9f, 1.4f, 2.1f, 10f }, { 15.4f, 4.0f, 2.5f, 4f }, { 14.0f, -1.3f, 1.3f, 11f } };
            for (int i = 0; i < ends.GetLength(0); i++) put(Kind.Plot, ends[i, 0], ends[i, 1], ends[i, 2] * 0.52f, ends[i, 2], 0f, ends[i, 3]);
            float[,] front = { { -9.2f, -6.3f, 11f }, { -7.6f, -6.8f, 0f }, { -6.1f, -6.9f, 7f }, { 4.4f, -6.9f, 7f }, { 5.9f, -6.8f, 1f }, { 7.5f, -6.6f, 0f }, { 9.1f, -6.2f, 11f }, { 10.2f, -5.7f, 13f }, { -10.3f, -5.7f, 13f } };
            for (int i = 0; i < front.GetLength(0); i++) put(Kind.Plot, front[i, 0], front[i, 1], 0.85f, FrontHeight(front[i, 1]), 0f, front[i, 2]);
        }

        void Grow(Near k, Plant g, Vector3 foot, float w, float h, Vector3 right, bool flip, Color tint, float low, float high)
        {
            if (plants == null) return;
            var b = k[plants]; int i = b.Count, c = (int)g; Foliage(b, foot, w, h, right, flip, tint, low, high);
            for (int j = 0; j < 4; j++) b.uv[i + j] = new Vector2((c % 4 + 0.008f + b.uv[i + j].x * 0.984f) * 0.25f, (c / 4 + 0.006f + b.uv[i + j].y * 0.985f) * 0.25f);
        }

        /// <summary>Puts one of the garden's things up. False for what the market's code does as well.</summary>
        bool Garden(Near k, Item i, Vector3 at, Vector3 right)
        {
            bool flip = i.seed % 2 == 0; float vary = 0.88f + 0.16f * Hash(i.seed * 1.9f), far = Mathf.Clamp01((i.depth - 12f) / 14f); var tint = Color.Lerp(Color.white, new Color(0.92f, 1f, 1f), far);
            switch (i.kind)
            {
                case Kind.Plot:
                {
                    int g = (int)i.d; float high = vary, low = 0.34f;
                    if (i.depth < -4f) { tint = new Color(0.60f, 0.62f, 0.60f); high = 0.72f; } else if (i.depth < 5.5f) { tint = new Color(0.74f, 0.76f, 0.72f); high = 0.8f; } else if (i.depth < 6.8f) { tint = new Color(0.88f, 0.88f, 0.86f); high = 0.86f; }
                    Grow(k, (Plant)g, at - new Vector3(0f, 0.04f, 0f), i.h * (g == 15 ? 1f : 1.12f), i.h, right, flip, tint, g == 15 ? 0.8f : low, high); return true;
                }
                case Kind.Crop:
                {
                    // each plot its own colours: flowers in front, beans and amaranth, maize behind
                    int bed = (int)((i.side + 40f) / 5.3f); int[] front = { 0, 1, 14, 0, 7, 1 }, middle = { 2, 5, 3, 14, 2, 5 }; int kind = (int)i.d; if (i.depth < Quay) return true;      // our own beds are planted thicker by Overgrown
                    var g = kind == 0 ? Plant.Maize : (Plant)(kind == 1 ? front[bed % 6] : middle[(bed + 1) % 6]); float h = i.h * (kind == 0 ? 1.06f : kind == 1 ? 1.1f : 1.35f);
                    Grow(k, g, at, h * (kind == 0 ? 0.8f : 1.1f), h, right, flip, tint * vary + new Color(0f, 0f, 0f, 1f), 0.30f, 1f); return true;
                }
                case Kind.Bed:
                    if (i.depth < Quay) return true;
                    k[wattle].Box(at + new Vector3(0f, i.h * 0.44f, 0f), new Vector3(i.r * 2f + 0.12f, i.h * 0.88f, i.d + 0.12f), StageDraw.Facing, 1.5f); k[soilMat].Box(at + new Vector3(0f, i.h * 0.6f, 0f), new Vector3(i.r * 2f, i.h * 0.75f, i.d), StageDraw.Facing, 2f);
                    for (float x = -i.r; x < i.r; x += 1.5f) k[town.wood].Frustum(At(i.side + x + 0.4f, i.y, i.depth - i.d * 0.5f - 0.1f), 0.07f, 0.06f, i.h + 0.12f, 5, 1f, true, Quaternion.identity);
                    return true;
                case Kind.Tree: return true;      // the willows are Overgrown's
                case Kind.Willow:
                {
                    var p = new Vector3[5]; float lean = (Hash(i.seed * 3.1f) - 0.5f) * 0.7f; for (int j = 0; j < 5; j++) { float t = j / 4f; p[j] = at + Vector3.up * (i.h * 0.42f * t) + StageDraw.Right * (lean * t * t); }
                    Limb(k[town.wood], p, t => 0.15f - 0.06f * t, (a, t) => 1f, (a, t) => new Color(0.62f, 0.70f, 0.58f, 0.8f), 6, 1.4f);
                    for (int j = 0; j < 2; j++) Grow(k, Plant.Willow, p[1] + StageDraw.Right * (0.25f * (j * 2 - 1)) - StageDraw.Away * (0.24f + 0.1f * j) + Vector3.up * (j * 0.25f * i.h * 0.3f), i.h * (0.52f - 0.08f * j), i.h * (0.80f - 0.1f * j), right, j == 0 == flip, tint * (j == 0 ? 0.82f : 1f) + new Color(0f, 0f, 0f, 1f), 0.45f, 1f);
                    return true;
                }
                case Kind.Pads:
                {
                    if (plants == null) return true;
                    var b = k[plants]; int n = b.Count, c = (int)Plant.Lilies; var q = Quaternion.Euler(0f, i.turn, 0f); Vector3 u = q * Vector3.right * i.r, v = q * Vector3.forward * i.r; b.Quad(at - u - v, at - u + v, at + u + v, at + u - v, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
                    for (int j = 0; j < 4; j++) { b.uv[n + j] = new Vector2((c % 4 + 0.01f + b.uv[n + j].x * 0.98f) * 0.25f, (c / 4 + 0.01f + b.uv[n + j].y * 0.98f) * 0.25f); b.col[n + j] = new Color(1f, 1f, 1f, 0.95f); }
                    return true;
                }
                case Kind.Shelter:
                {
                    // four posts and a deep roof of reeds, where tools and people keep out of the sun
                    var q = Quaternion.Euler(0f, 30f + (Hash(i.seed) - 0.5f) * 14f, 0f); float w = i.r, d = 1.1f, e = i.h * 0.62f;
                    for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2) k[town.wood].Box(at + q * new Vector3(s * w * 0.9f, e * 0.5f, f * d * 0.85f), new Vector3(0.10f, e, 0.10f), q, 1f);
                    Vector3 a = at + q * new Vector3(-w - 0.35f, e - 0.1f, -d - 0.35f), b = at + q * new Vector3(w + 0.35f, e - 0.1f, -d - 0.35f), c = at + q * new Vector3(w + 0.35f, e - 0.1f, d + 0.35f), g = at + q * new Vector3(-w - 0.35f, e - 0.1f, d + 0.35f), l = at + q * new Vector3(-w * 0.55f, i.h, 0f), r = at + q * new Vector3(w * 0.55f, i.h, 0f); var t = k[reedRoof];
                    t.Quad(a, l, r, b, new Vector2(0f, 0f), new Vector2(0.4f, 1.2f), new Vector2(1.5f, 1.2f), new Vector2(2f, 0f)); t.Quad(c, r, l, g, new Vector2(0f, 0f), new Vector2(0.4f, 1.2f), new Vector2(1.5f, 1.2f), new Vector2(2f, 0f)); t.Quad(g, l, l, a, new Vector2(0f, 0f), new Vector2(0.6f, 1.2f), new Vector2(0.6f, 1.2f), new Vector2(1.2f, 0f)); t.Quad(b, r, r, c, new Vector2(0f, 0f), new Vector2(0.6f, 1.2f), new Vector2(0.6f, 1.2f), new Vector2(1.2f, 0f));
                    Ware(k, i.seed % 2 == 0 ? Good.Crates : Good.Sacks, at + q * new Vector3(0.2f, 0f, 0f), 1f, 0.95f, right, flip, 0.55f); return true;
                }
            }
            return false;
        }

        void GardenBackdrop(Near k, Transform root)
        {
            Sky(root, new Color(1f, 0.95f, 0.86f));
            SmallTemple(k, stone, town, At(BridgeAt + 0.6f, -0.2f, 52f), 0f, 15f, 6, 1.75f);      // at the end of the street we look up
            SmallTemple(k, stone, town, At(-27f, 0f, 58f), 6f, 17f, 6, 1.9f); SmallTemple(k, stone, town, At(38f, 0f, 62f), -5f, 15f, 5, 2f); SmallTemple(k, stone, town, At(-58f, 0f, 62f), 4f, 15f, 5, 2f);
            float[,] at = { { -4.9f, 12.3f, 1f }, { -2.2f, 12.25f, 5f }, { 8.2f, 12.9f, 8f }, { 11.6f, 12.8f, 1f }, { -14.3f, 12.7f, 9f }, { 5.0f, 18.4f, 4f }, { -10.8f, 18.6f, 2f } };
            for (int i = 0; i < (detail == 0 ? 4 : 7); i++) Stand(At(at[i, 0], 0.08f, at[i, 1]), 1.5f, (int)at[i, 2], i % 2 == 0, 1f);
        }

        /// <summary>What lies on the grass: blown petals, thick by the beds, small flowers in the green, stepping stones to the water.</summary>
        void GardenLitter(StageMesh.Builder b)
        {
            var petals = new[] { new Color(1f, 0.66f, 0.18f), new Color(0.96f, 0.52f, 0.72f), new Color(1f, 0.95f, 0.90f), new Color(0.90f, 0.26f, 0.26f), new Color(1f, 0.82f, 0.34f) };
            for (int i = 0; i < (detail == 0 ? 150 : 420); i++)
            {
                float d = i % 3 == 0 ? Roll(-7.5f, 5f) : i % 3 == 1 ? Roll(3.6f, 6.2f) : Roll(-8f, -4f), s = Roll(-16f, 18f); bool wild = i % 2 == 0 && Bed(s, d).g < 0.45f; float w = wild ? Roll(0.07f, 0.11f) : Roll(0.09f, 0.17f); var c = petals[(i * 7 + (int)(s + 40f) / 4) % petals.Length]; c *= 0.55f + 0.45f * Bed(s, d).r; c.a = 0.95f;
                if (wild) for (int j = 0; j < 4; j++) StageDraw.Lie(b, s + Roll(-0.35f, 0.35f), 0.02f, d + Roll(-0.2f, 0.2f), w, w * 0.8f, c);
                else StageDraw.Lie(b, s, 0.016f, d, w * 1.5f, w * 0.7f, c);
            }
        }

        Flutter wings;

        void GardenEffects(Transform root)
        {
            Crowd(root); SunGlow(root, -21f, 5.2f, 31f, 21f, 0.62f);
            Sunbeams(root, new[,] { { -9.5f, 8.8f, 2.4f }, { -4.6f, 11.5f, 3.2f }, { 0.6f, 15f, 3f }, { 6.8f, 10.4f, 2.6f }, { 12.6f, 13f, 3.2f } }, 0.17f);
            LowMist(root, detail == 0 ? 5 : 9, 8.9f, 24f, Level + 0.1f, dice);
            if (detail > 0) { wings = MakeWings(root, new[,] { { -9f, 6.3f }, { -4.6f, 6.8f }, { 4.9f, 6.5f }, { 9.6f, 6.9f }, { 13f, 6.2f }, { -12f, 7.4f } }, 1.15f, 0.26f, new[] { new Color(1f, 0.62f, 0.16f), new Color(1f, 0.90f, 0.40f), new Color(0.36f, 0.66f, 1f) }); birdB = Batch("Birds", Birds * 2, Unlit(null, new Color(0.98f, 0.96f, 0.92f, 0.95f), 2992), root); }
        }

        void GardenTick(float time, Vector3 eye) { TickMist(time, eye, 0.13f); if (wings != null) Fly(wings, time); }
    }
}
