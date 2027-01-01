using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The great temple plaza: the courtyard built anew (Kyle, 31 Dec: "this one should just be rebuilt because how plain it is"). A pyramid that
    /// rises out of the picture, its steps carved with suns, serpents and skulls, feathered serpents at the stair; a wall of masks and glyphs on the
    /// left with the garden's trees over it, a pillared hall on the right; worn slabs with grass in the joints and a bright sun set in them;
    /// banners, fans, censers, offerings; braziers whose light falls on the stone; the lake city and the volcano behind. Each hour and air
    /// changes it. Still to come: the story's own versions (the school, the star tower, the palace steps, the siege's ruin).
    /// The walls stand square to the world, so they run away from the camera; loose things are placed as the camera sees them (Things).
    /// </summary>
    public partial class CourtyardStage
    {
        bool fresh; int detail;
        bool NightTime { get { return look.hour == StageHour.Night; } }
        bool Ashen { get { return look.mood == StageMood.Smoke || look.mood == StageMood.War; } }
        bool Siege { get { return look.mood == StageMood.War; } }

        const float T = 0.6f;       // the terrace's top
        static readonly Vector3 Pyramid = new Vector3(7.5f, 0f, 29f);

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Vector3[] Bowls = { new Vector3(-10.6f, 0f, 10.4f), new Vector3(-3.4f, 0f, 10.6f), new Vector3(2.9f, 0f, 10.6f), new Vector3(12.1f, 0f, 10.6f), new Vector3(20f, 0f, 9.6f), new Vector3(28f, 0f, 9.0f) };

        // ================================================================ light

        void PlazaAir(ref Color sun, ref float power, ref float tilt, ref float turn)
        {
            bool dayClear = look.hour == StageHour.Day && !Ashen; turn = 62f;       // across the picture, but onto the pyramid's face
            if (look.hour == StageHour.Day)
            {
                sun = new Color(1f, 0.89f, 0.70f); power = Siege ? 0.95f : Ashen ? 1.0f : 1.62f; tilt = 36f;
                AmbientSky = new Color(0.44f, 0.53f, 0.70f); AmbientEquator = new Color(0.49f, 0.50f, 0.56f); AmbientGround = new Color(0.44f, 0.37f, 0.28f);
                if (!Ashen) { FogColor = new Color(0.86f, 0.86f, 0.84f); FogStart = 46f; FogEnd = 260f; }
            }
            else if (look.hour == StageHour.Dawn) { sun = new Color(1f, 0.78f, 0.56f); power = 1.4f; tilt = 24f; }
            else if (look.hour == StageHour.Dusk) { power = 1.45f; tilt = 22f; }
            else { sun = new Color(0.56f, 0.70f, 1f); power = 0.62f; tilt = 40f; AmbientSky = new Color(0.20f, 0.28f, 0.52f); AmbientEquator = new Color(0.19f, 0.24f, 0.42f); AmbientGround = new Color(0.13f, 0.14f, 0.23f); FogColor = new Color(0.14f, 0.20f, 0.35f); }
            Grade.exposure = NightTime ? 0.42f : Siege ? 0.12f : Ashen ? 0.16f : 0.20f; Grade.temperature = NightTime ? -3f : Ashen ? 6f : 3f; Grade.saturation = Siege ? 4f : Ashen ? 0f : 8f; Grade.vignette = 0.24f; Grade.bloom = NightTime ? 0.95f : 0.8f;
            airMist = new Vector4(-0.1f, NightTime ? 0.30f : Ashen ? 0.55f : 0.18f, 30f, 0.14f); if (Ashen) airMist.x = 1.4f;
            mistTint = Ashen ? FogColor : NightTime ? new Color(0.20f, 0.28f, 0.46f) : new Color(0.84f, 0.88f, 0.92f); distance = dayClear ? 0.32f : 0.5f; BlurFrom = Tower ? 70f : 31f; BlurTo = Tower ? 220f : 110f;
            // fire tells most at night; by day it only warms the stone beside it
            float f = NightTime ? 2.3f : look.hour == StageHour.Dusk ? 0.85f : Siege ? 1.3f : Ashen ? 0.8f : 0.30f; if (School) return;
            var burn = Tower ? Lamps : Palace ? new[] { new Vector3(0.3f, 0f, 11.6f), new Vector3(13.7f, 0f, 11.6f) } : Bowls; hearths = new Vector4[burn.Length];
            for (int i = 0; i < burn.Length; i++) hearths[i] = new Vector4(burn[i].x, 2.9f, burn[i].z - 0.3f, f);
        }

        void PlazaFighters()
        {
            var tint = NightTime ? new Color(0.88f, 0.91f, 1f) : look.hour == StageHour.Dusk ? new Color(1f, 0.90f, 0.80f) : Ashen ? new Color(0.99f, 0.93f, 0.87f) : new Color(1f, 0.97f, 0.91f);
            FightersTake(tint, 0.55f, 0.40f, NightTime ? 0.46f : 0.56f);
            if (NightTime) FighterRim = new Color(1f, 0.66f, 0.34f, 0.5f);      // the braziers' edge, not the moon's
        }

        // ================================================================ surfaces

        Vector4 drift;
        Material slabs, inlay, stucco, redPaint, rough, woodM, goldM, bedM, carvings, leavesM, growM, waresM, plants;
        static readonly Color LeafLow = new Color(0.13f, 0.27f, 0.12f), LeafHigh = new Color(0.47f, 0.64f, 0.26f);

        void Surfaces(Near k)
        {
            StartKit(k, detail, NightTime ? 0.25f : 0.36f); drift = new Vector4(NightTime ? 0.25f : 0.36f, 13f, 0.5f, 0.25f); var grime = new Color(0.52f, 0.46f, 0.38f); var old = new Vector4(1.3f, 0.7f, 0.9f, 0.18f);
            System.Func<string, Color, float, Vector4, Material> worn = (t, c, b, a) => WornMat(CityTex.Load(t), CityTex.LoadNormal(t), c, b, a, grime, drift);
            slabs = GroundMat(CityTex.Load("plaza_stone"), CityTex.LoadNormal("plaza_stone"), ProtoTextures.Dirt(), new Color(1.95f, 2.72f, 5.5f), 1f, new Color(0.56f, 0.52f, 0.36f), new Vector4(0.42f, 0f, 1f, 0f), drift); if (School) slabs.SetVector("_P1", new Vector4(0.72f, 0.60f, 0.42f, 1f));
            stucco = worn("plaster_wall", new Color(1.02f, 1.10f, 1.18f), 0.9f, old); redPaint = worn("roof_red", new Color(0.88f, 0.90f, 0.92f), 0.6f, new Vector4(1f, 0.5f, 0.9f, 0.16f));
            rough = worn("stone_block_wall", new Color(0.86f, 0.92f, 0.94f), 1f, old); woodM = worn("wood_planks", new Color(0.84f, 0.72f, 0.60f), 0.9f, new Vector4(0.5f, 0.4f, 0.6f, 0.1f));
            goldM = worn("gold_leaf", new Color(1.2f, 1.1f, 0.9f), 0.5f, new Vector4(0.1f, 0f, 0.3f, 0f)); bedM = Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f); RenderKit.Emit(bedM, new Color(3.2f, 1.45f, 0.35f));
            System.Func<string, Color, Material> cut = (t, c) => { var x = CityTex.Load(t); if (x == null) return null; x.wrapMode = TextureWrapMode.Clamp; var m = LeafMat(x, c, drift); k.flat.Add(m); return m; };
            carvings = cut("court_carvings", new Color(1f, 0.98f, 0.95f)); leavesM = cut("jungle_leaves", new Color(1f, 0.98f, 0.90f)); growM = cut("garden_plants", new Color(1f, 0.97f, 0.90f)); waresM = cut("market_goods", new Color(1f, 0.98f, 0.95f));
            inlay = WornMat(CityTex.Load("plaza_stone"), CityTex.LoadNormal("plaza_stone"), new Color(1.95f, 2.72f, 5.5f), 1f, new Vector4(0f, 0f, 1.6f, 0f), grime, drift); k.flat.Add(inlay);
            plants = sprung; k.flat.Add(plants);
            if (Tower) { slabs = GroundMat(CityTex.Load("plaza_stone"), CityTex.LoadNormal("plaza_stone"), ProtoTextures.Dirt(), new Color(1.0f, 1.65f, 4.6f), 1f, new Color(0.40f, 0.42f, 0.48f), new Vector4(0.3f, 0f, 1f, 0f), drift); darkStone = worn("stone_block_wall", new Color(0.62f, 0.72f, 0.92f), 1f, old); }
            if (Palace) { slabs = GroundMat(CityTex.Load("plaza_stone"), CityTex.LoadNormal("plaza_stone"), ProtoTextures.Dirt(), new Color(2.15f, 3.25f, 7.2f), 1f, new Color(0.60f, 0.60f, 0.46f), new Vector4(0.42f, 0f, 1f, 0f), drift); bluePaint = worn("plaster_wall", new Color(0.20f, 0.46f, 0.98f), 0.7f, old); stucco = worn("plaster_wall", new Color(1.10f, 1.22f, 1.40f), 0.8f, old); channel = WaterMat(new Color(0.06f, 0.30f, 0.42f), new Color(0.50f, 0.76f, 0.95f), new Color(0.55f, 0.72f, 0.80f), drift); k.flat.Add(channel); k.flat.Add(bluePaint); }
            if (School) { thatch = worn("farm_thatch", new Color(0.98f, 0.94f, 0.86f), 1f, new Vector4(0.1f, 0f, 0.9f, 0.1f)); }
            k.flat.Add(slabs); k.flat.Add(bedM); k.flat.Add(goldM); if (detail < 2) { k.flat.Add(redPaint); k.flat.Add(woodM); }
        }

        enum Carving { Suns, Serpents, Glyphs, Skulls, Snake, Mask, SunBanner, BirdBanner, Fan, Offering, Burner, Vines, Ivy, Planter, Rubble, Spoils }

        /// <summary>A carving on a wall that faces us (-z), or on one that faces left (-x).</summary>
        void Carve(Near k, Carving c, Vector3 foot, float w, float h, float light, bool left = false, Color? paint = null)
        {
            if (c == Carving.Vines || c == Carving.Ivy)
            {
                if (Ashen) return;
                bool climbs = c == Carving.Ivy; var right = left ? Vector3.back : Vector3.right;
                Creeper(k[plants], foot - right * (w * 0.5f) + (climbs ? Vector3.zero : Vector3.up * h), right, left ? Vector3.left : Vector3.back, w, h, Mathf.RoundToInt(w * (detail == 0 ? 2.0f : 2.9f)), Mathf.RoundToInt(foot.x * 7f + foot.y * 3f), climbs, LeafLow, LeafHigh); return;
            }
            if (carvings == null) return; bool strip = c == Carving.Suns || c == Carving.Serpents || c == Carving.Skulls;
            Picture(k[carvings], 4, (int)c, foot, w, h, left ? Vector3.back : Vector3.right, false, paint ?? Color.white, light, light, true, strip ? 0.655f : 1f);
        }

        /// <summary>The same carving over and over along a wall, as many as fit.</summary>
        void Frieze(Near k, Carving c, Vector3 from, float len, float h, float light, bool left = false)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(len / (h * 1.5f))); float w = len / n; var along = left ? Vector3.back : Vector3.right;
            for (int i = 0; i < n; i++) Carve(k, c, from + along * (w * (i + 0.5f)), w, h, light, left);
        }

        static void Painted(StageMesh.Builder b, Vector3 mid, Vector3 size, float tile, Color low, Color high)
        {
            int i = b.Count; b.Box(mid, size, Quaternion.identity, tile); for (; i < b.Count; i++) b.col[i] = b.v[i].y > mid.y ? high : low;
        }

        // ================================================================ the floor

        Color Slab(float x, float z)
        {
            // to the camera's own left-right and depth, for where the fighters and the picture's edges are
            float s = x * 0.8660254f - (z - 0.7f) * 0.5f, d = x * 0.5f + (z - 0.7f) * 0.8660254f, wob = Mathf.PerlinNoise(s * 0.27f + 5f, d * 0.27f + 2f) - 0.5f, wob2 = Mathf.PerlinNoise(s * 0.9f + 9f, d * 0.9f) - 0.5f;
            float edge = Mathf.Clamp01((Mathf.Abs(s - 1f) - 9f) / 7f) + Mathf.Clamp01((z - 8.6f) / 2.2f) * 0.75f + Mathf.Clamp01((-d - 4.2f) / 4f) * 0.7f;      // grass and earth gather where nobody walks
            if (School) edge += 0.34f; float grown = Mathf.Clamp01(0.06f + edge * 0.85f + wob * 0.9f + wob2 * 0.5f), wet = 0f; if (look.mood == StageMood.Mist || look.mood == StageMood.Storm) wet = Mathf.Max(Bell((s + 6.8f) / 2f) * Bell((d + 3.5f) / 0.55f), Bell((s - 8.6f) / 1.9f) * Bell((d - 4.3f) / 0.5f));
            float light = LightAt(s, d) * (1f + 0.22f * wob + 0.16f * wob2) * Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, (d + 9.5f) / 6.5f)) * Mathf.Lerp(1f, 0.62f, Mathf.SmoothStep(0f, 1f, (Mathf.Abs(s - 1f) - 8f) / 10f)) * Mathf.Lerp(1f, 0.66f, Mathf.Clamp01((z - 9.3f) / 1.7f));
            if (Ashen) light *= (Siege ? 0.80f : 0.88f) - (Siege ? 0.55f : 0.32f) * Mathf.Clamp01((Mathf.PerlinNoise(s * 0.33f + 31f, d * 0.38f + 17f) - 0.46f) * 3.2f);      // soot and scorch
            return new Color(light, grown, wet, 1f);
        }

        void Pave(StageMesh.Builder b, float x0, float x1, float z0, float z1, float step, System.Func<float, float, Color> paint, float y = 0f, float tile = 3.4f)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / step)), nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / step)), at = b.Count;
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float x = x0 + (x1 - x0) * i / nx, z = z0 + (z1 - z0) * j / nz; b.v.Add(new Vector3(x, y, z)); b.n.Add(Vector3.up); b.uv.Add(new Vector2(x / tile, z / tile)); b.col.Add(paint(x, z)); }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int a = at + j * (nx + 1) + i, c = a + nx + 1; b.t.Add(a); b.t.Add(c); b.t.Add(c + 1); b.t.Add(a); b.t.Add(c + 1); b.t.Add(a + 1); }
        }

        void PlazaFloor(Near k, Transform root)
        {
            if (!Own1) foreach (var t in Things(detail, Ashen)) if (t.y < 0.1f) Darken(t.side + 0.15f, t.depth, t.h * t.wide * 0.62f, 0.6f, 0.42f);
            if (Tower) foreach (var p in Lamps) Darken(p.x * 0.8660254f - (p.z - 0.7f) * 0.5f, p.x * 0.5f + (p.z - 0.7f) * 0.8660254f, 1.2f, 0.8f, 0.4f);
            if (!Own1) foreach (var p in Bowls) { float s = p.x * 0.8660254f - (p.z - 0.7f) * 0.5f, d = p.x * 0.5f + (p.z - 0.7f) * 0.8660254f; Darken(s + 0.2f, d, 1.3f, 0.9f, 0.45f); }
            if (!Own1) Darken(AltarAt.x * 0.8660254f - (AltarAt.z - 0.7f) * 0.5f + 0.4f, AltarAt.x * 0.5f + (AltarAt.z - 0.7f) * 0.8660254f, 4.6f, 4.2f, 0.5f);
            if (Tower) { Pave(k[slabs], -16f, 23f, -22f, 15f, detail == 0 ? 1.0f : 0.72f, Slab); StarChart(k); return; }
            Pave(k[slabs], -26f, 38f, -24f, 11f, detail == 0 ? 1.0f : 0.72f, Slab); System.Func<float, float, Color> plain = (x, z) => new Color(0.66f, 0.55f, 0f, 1f);
            Pave(k[slabs], -80f, -26f, -24f, 11f, 18f, plain); Pave(k[slabs], 38f, 90f, -24f, 11f, 18f, plain); Pave(k[slabs], -80f, 90f, 12.2f, 18f, 2.6f, (x, z) => new Color(0.80f, 0.45f, 0f, 1f), T);
            // two steps up to the terrace, their edges painted red, and its lip over the lake
            var st = k[rough]; Painted(st, new Vector3(5f, 0.15f, 11.4f), new Vector3(170f, 0.3f, 0.9f), 2f, new Color(0.9f, 0.88f, 0.84f, 0.7f), Color.white); Painted(st, new Vector3(5f, 0.3f, 12.0f), new Vector3(170f, 0.6f, 0.9f), 2f, new Color(0.9f, 0.88f, 0.84f, 0.7f), Color.white); Painted(st, new Vector3(5f, -0.4f, 18.1f), new Vector3(170f, 1.99f, 0.4f), 2f, Color.white, Color.white);
            Painted(k[redPaint], new Vector3(5f, 0.262f, 10.955f), new Vector3(170f, 0.075f, 0.03f), 2f, Color.white, Color.white); Painted(k[redPaint], new Vector3(5f, 0.562f, 11.555f), new Vector3(170f, 0.075f, 0.03f), 2f, Color.white, Color.white);
            if (School) { Chalk(k); return; }
            Inlay(k);
            var sun = CityTex.Load("plaza_medallion"); if (sun == null) return;
            var m = LeafMat(sun, NightTime ? new Color(2.5f, 2.5f, 2.3f) : new Color(3.0f, 2.9f, 2.5f), drift); var b = new StageMesh.Builder(); const float R = 3.5f; var mid = new Vector3(0f, 0.014f, 0.6f);
            b.Quad(mid + new Vector3(-R, 0f, -R), mid + new Vector3(-R, 0f, R), mid + new Vector3(R, 0f, R), mid + new Vector3(R, 0f, -R), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); Piece("Medallion", b.ToMesh("Medallion"), m, root, false);
        }

        /// <summary>Coloured stone set in the floor, worn by feet: rays and rings round the sun, and bands that cross the whole plaza.</summary>
        void Inlay(Near k)
        {
            var b = k[inlay]; var mid = new Vector3(0f, 0.009f, 0.6f); var clay = new Color(0.86f, 0.47f, 0.35f); var teal = new Color(0.45f, 0.66f, 0.62f); var pale = new Color(1.12f, 1.05f, 0.92f); if (Palace) { clay = new Color(0.30f, 0.46f, 0.72f); teal = new Color(0.62f, 0.78f, 0.86f); }
            System.Func<Color, float, float, Color> laid = (c, x, z) => { var o = c * (0.90f + 0.2f * Hash(x * 1.3f + z * 2.1f)); o.a = Slab(x, z).r; return o; };
            System.Action<Vector3, Vector3, Vector3, Vector3, Color> quad = (p0, p1, p2, p3, c) => { int i = b.Count; b.Quad(p0, p1, p2, p3, new Vector2(p0.x, p0.z) / 2.6f, new Vector2(p1.x, p1.z) / 2.6f, new Vector2(p2.x, p2.z) / 2.6f, new Vector2(p3.x, p3.z) / 2.6f); for (; i < b.Count; i++) { b.n[i] = Vector3.up; b.col[i] = laid(c, b.v[i].x, b.v[i].z); } };
            System.Func<float, float, Vector3> on = (r, a) => mid + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
            const int N = 48; float[,] rings = { { 3.62f, 3.92f, 0f }, { 6.5f, 6.72f, 2f }, { 6.8f, 7.35f, 1f }, { 7.43f, 7.6f, 0f } };
            for (int j = 0; j < 4; j++) for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2f / N, c = (i + (j == 2 ? 0.9f : 1f)) * Mathf.PI * 2f / N; quad(on(rings[j, 0], a), on(rings[j, 1], a), on(rings[j, 1], c), on(rings[j, 0], c), rings[j, 2] < 1f ? clay : rings[j, 2] < 2f ? (i % 2 == 0 ? teal : clay) : pale); }
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f, w = i % 2 == 0 ? 0.155f : 0.10f, far = i % 2 == 0 ? 6.35f : 5.3f; quad(on(4.05f, a - w), on(far, a), on(far, a), on(4.05f, a), i % 2 == 0 ? clay : teal); quad(on(4.05f, a), on(far, a), on(far, a), on(4.05f, a + w), (i % 2 == 0 ? clay : teal) * 0.84f); }
            // the bands: along the steps, and across
            System.Action<float, float, float, float, Color> band = (x0, x1, z0, z1, c) => { bool along = x1 - x0 > z1 - z0; float len = along ? x1 - x0 : z1 - z0; int n = Mathf.CeilToInt(len / 1.25f); for (int i = 0; i < n; i++) { float a = i / (float)n, e = (i + 0.96f) / n; float u0 = along ? Mathf.Lerp(x0, x1, a) : x0, u1 = along ? Mathf.Lerp(x0, x1, e) : x1, v0 = along ? z0 : Mathf.Lerp(z0, z1, a), v1 = along ? z1 : Mathf.Lerp(z0, z1, e); quad(new Vector3(u0, 0.007f, v0), new Vector3(u0, 0.007f, v1), new Vector3(u1, 0.007f, v1), new Vector3(u1, 0.007f, v0), c * (i % 2 == 0 ? 1f : 0.88f)); } };
            band(-24f, 36f, 8.6f, 9.15f, clay); band(-24f, 36f, 9.25f, 9.5f, teal); band(-24f, 36f, -8.3f, -7.75f, clay); band(-24f, 36f, -7.65f, -7.4f, teal);
            foreach (float x in new[] { -17f, -9.2f, 8.6f, 16.4f, 24.2f }) { band(x, x + 0.5f, -7.3f, 8.5f, clay); }
        }

        // ================================================================ the pyramid

        void Build(Near k, Transform root, int quality)
        {
            const int Tiers = 7; const float High = 2.05f; var c = Pyramid; var cream = new Color(0.97f, 0.94f, 0.86f, 1f); var shade = new Color(0.90f, 0.86f, 0.78f, 0.72f); var wall = k[stucco]; var red = k[redPaint]; float front0 = c.z - 14f;
            Painted(k[rough], new Vector3(c.x, -0.2f, c.z), new Vector3(36f, 1.6f, 28f), 2.4f, Color.white, Color.white);
            Carving[] bands = { Carving.Serpents, Carving.Suns, Carving.Skulls, Carving.Suns, Carving.Serpents, Carving.Suns, Carving.Suns };
            for (int i = 0; i < Tiers; i++)
            {
                float w = 33f - i * 3.9f, d = 26f - i * 3.3f, y = T + i * High, zf = c.z - d * 0.5f, xl = c.x - w * 0.5f; var body = i % 2 == 0 ? cream : new Color(0.96f, 0.80f, 0.62f, 1f); var low = body * 0.95f; low.a = 0.7f;
                Painted(wall, new Vector3(c.x, y + High * 0.5f, c.z), new Vector3(w, High, d), 3.2f, low, body);
                Painted(red, new Vector3(c.x, y + High - 0.13f, c.z), new Vector3(w + 0.34f, 0.26f, d + 0.34f), 2f, Color.white, Color.white); Painted(wall, new Vector3(c.x, y + High - 0.36f, c.z), new Vector3(w + 0.2f, 0.2f, d + 0.2f), 3f, shade, shade); Painted(red, new Vector3(c.x, y + 0.14f, c.z), new Vector3(w + 0.10f, 0.28f, d + 0.10f), 2f, new Color(0.9f, 0.9f, 0.9f, 0.8f), Color.white);
                if (i > 3 && detail == 0) continue;
                float gap = 4.2f, side = w * 0.5f - gap; if (side > 1f) { Frieze(k, bands[i], new Vector3(xl, y + 0.36f, zf - 0.035f), side, 1.16f, 0.9f); Frieze(k, bands[i], new Vector3(c.x + gap, y + 0.36f, zf - 0.035f), side, 1.16f, 0.9f); }
                Frieze(k, bands[i], new Vector3(xl - 0.035f, y + 0.36f, c.z + d * 0.5f), d, 1.16f, 0.9f, true);
                // creepers over the edges where nobody has cut them back
                if (i < 4 && !Siege) for (int j = 0; j < 3; j++) { float vx = xl + Hash(i * 3.1f + j * 1.7f) * (side - 2f) + 1f; Carve(k, Carving.Vines, new Vector3(j == 2 ? c.x + gap + 1.4f + Hash(i + j) * (side - 3f) : vx, y + High - 1.55f, zf - 0.20f), 2.1f, 1.6f, 0.95f); }
            }
            // the stair: worn steps with a red runner, between sloping balustrades
            int steps = detail == 0 ? 20 : 34; float rise = Tiers * High / steps, run = 11.2f / steps;
            for (int s = 0; s < steps; s++)
            {
                float top = T + rise * (s + 1), z = front0 - 1.6f + run * s; Painted(k[rough], new Vector3(c.x, top - rise * 0.5f, z + 1.2f), new Vector3(5.4f, rise, 2.4f), 2f, new Color(0.84f, 0.80f, 0.74f, 0.55f), new Color(1f, 0.97f, 0.92f, 1f));
                Painted(red, new Vector3(c.x, top - rise * 0.5f, z - 0.012f), new Vector3(2.1f, rise * 0.985f, 0.03f), 2f, new Color(0.8f, 0.8f, 0.8f, 0.6f), Color.white); Painted(red, new Vector3(c.x, top + 0.006f, z + run * 0.5f), new Vector3(2.1f, 0.02f, run), 2f, Color.white, Color.white);
            }
            float high = Tiers * High, long_ = Mathf.Sqrt(high * high + 11.2f * 11.2f); var tilt = Quaternion.Euler(-Mathf.Atan2(high, 11.2f) * Mathf.Rad2Deg, 0f, 0f);
            for (int e = -1; e <= 1; e += 2)
            {
                float x = c.x + e * 3.3f; int i = wall.Count; wall.Box(new Vector3(x, T + high * 0.5f + 0.2f, front0 - 1.7f + 5.6f), new Vector3(1.15f, 1.1f, long_), tilt, 2.4f); for (; i < wall.Count; i++) wall.col[i] = cream;
                i = red.Count; red.Box(new Vector3(x, T + high * 0.5f + 0.80f, front0 - 1.75f + 5.6f), new Vector3(1.3f, 0.16f, long_ + 0.1f), tilt, 2f); for (; i < red.Count; i++) red.col[i] = Color.white;
                Painted(k[rough], new Vector3(x, T + 0.45f, front0 - 2.2f), new Vector3(1.9f, 0.9f, 1.7f), 1.6f, shade, Color.white);
                if (carvings != null) Picture(k[carvings], 4, (int)Carving.Snake, new Vector3(x + e * 0.15f, T + 0.55f, front0 - 3.06f), 2.9f, 2.9f, Vector3.right, e > 0, Color.white, 0.8f, 1f);
            }
            // the shrine on top, seen when the camera drops
            float sy = T + high; Painted(wall, new Vector3(c.x, sy + 1.8f, c.z + 0.5f), new Vector3(5.6f, 3.6f, 4f), 3f, shade, cream); Painted(red, new Vector3(c.x, sy + 3.8f, c.z + 0.5f), new Vector3(6.4f, 0.5f, 4.8f), 2f, Color.white, Color.white); Painted(wall, new Vector3(c.x, sy + 5f, c.z + 0.6f), new Vector3(4.6f, 1.9f, 0.5f), 3f, cream, cream); Carve(k, Carving.Mask, new Vector3(c.x, sy + 3.95f, c.z + 0.3f), 2.1f, 2.1f, 1f);
            for (int i = 0; i < Bowls.Length; i++) Brazier(k, root, Bowls[i], 1f, rough, goldM, bedM, 1f, false, i * 1.7f, NightTime ? 1.5f : 1f);
            // fires on the steps of the pyramid after dark
            if (NightTime || Siege) for (int e = -1; e <= 1; e += 2) { Brazier(k, root, new Vector3(c.x + e * 6.4f, T + High, front0 + 1.0f), 0.62f, rough, goldM, bedM, 1f, false, e + 3f); Brazier(k, root, new Vector3(c.x + e * 9.6f, T, front0 - 1.2f), 0.7f, rough, goldM, bedM, 1f, false, e + 5f); }
            Wall(k); Hall(k); Altar(k, root);
            // tall trees between the wall and the pyramid, and past the hall, so no bare sky shows there
            if (Ashen) for (int i = 0; i < 4; i++) DeadTree(k[solid], new Vector3(-14f + i * 2.6f, 0f, 19f + i % 2), 8.5f, i * 3, new Color(0.24f, 0.19f, 0.17f)); else
            for (int i = 0; i < 9; i++)
            {
                float x = i < 6 ? -14.5f + i * 1.5f : 24f + (i - 6) * 4f, z = (i < 6 ? 19.6f : 21f) + Hash(i * 1.9f) * 2f, h = 6f + 1.6f * Hash(i * 3.7f); var foot = new Vector3(x, -0.5f, z);
                if (i % 2 == 0) k[woodM].Frustum(foot, 0.34f, 0.2f, h, 7, 1f, false, Quaternion.identity);
                for (int j = 0; j < 2; j++) Crown(k[plants], foot + new Vector3((Hash(i + j * 5.3f) - 0.5f) * 1.8f, h * 0.62f + j * 3f, 0f), new Vector3(2.5f - j * 0.4f, 2.2f, 2f), detail == 0 ? 18 : 32, i * 3 + j, LeafLow, Color.Lerp(LeafHigh, new Color(0.62f, 0.72f, 0.28f), j * 0.6f), RestCam);
            }
        }

        /// <summary>A stepped altar on the right of the plaza, with a stone mask on each face and a fire on top.</summary>
        void Altar(Near k, Transform root)
        {
            float x = AltarAt.x, z = AltarAt.z; var cream = new Color(0.97f, 0.92f, 0.82f, 1f); var low = new Color(0.9f, 0.84f, 0.76f, 0.65f);
            Painted(k[rough], new Vector3(x, 0.22f, z), new Vector3(5.2f, 0.44f, 5.2f), 2f, low, Color.white); Painted(k[stucco], new Vector3(x, 0.95f, z), new Vector3(3.9f, 1.1f, 3.9f), 3f, low, cream); Painted(k[redPaint], new Vector3(x, 1.58f, z), new Vector3(4.2f, 0.2f, 4.2f), 2f, Color.white, Color.white); Painted(k[stucco], new Vector3(x, 2.0f, z), new Vector3(2.5f, 0.7f, 2.5f), 3f, low, cream); Painted(k[redPaint], new Vector3(x, 2.42f, z), new Vector3(2.8f, 0.18f, 2.8f), 2f, Color.white, Color.white);
            Frieze(k, Carving.Skulls, new Vector3(x - 1.95f, 0.46f, z - 1.98f), 3.9f, 0.95f, 0.9f); Frieze(k, Carving.Skulls, new Vector3(x - 1.98f, 0.46f, z + 1.95f), 3.9f, 0.95f, 0.8f, true); Frieze(k, Carving.Serpents, new Vector3(x - 1.25f, 1.7f, z - 1.28f), 2.5f, 0.6f, 0.95f); Frieze(k, Carving.Serpents, new Vector3(x - 1.28f, 1.7f, z + 1.25f), 2.5f, 0.6f, 0.9f, true);
            Brazier(k, root, new Vector3(x, 2.5f, z), 0.85f, rough, goldM, bedM, 1f, false, 2.9f, NightTime ? 1.4f : 1f);
        }
        static readonly Vector3 AltarAt = new Vector3(23.5f, 0f, 4.4f);

        /// <summary>The wall on the left: painted foot, a frieze, glyph panels and masks between its pillars, creepers, and trees behind it.</summary>
        void Wall(Near k)
        {
            const float Z = 14.2f, X1 = -9.6f, X0 = -58f, H = 4.0f; float mid = (X0 + X1) * 0.5f, len = X1 - X0; var cream = new Color(0.97f, 0.92f, 0.82f, 1f); var low = new Color(0.92f, 0.86f, 0.76f, 0.7f); var wall = k[stucco]; var red = k[redPaint]; float face = Z - 0.5f;
            Painted(wall, new Vector3(mid, T + H * 0.5f, Z), new Vector3(len, H, 1f), 3.2f, low, cream); Painted(red, new Vector3(mid, T + 0.42f, Z), new Vector3(len + 0.1f, 0.84f, 1.1f), 2f, new Color(0.86f, 0.86f, 0.86f, 0.7f), Color.white); Painted(red, new Vector3(mid, T + H + 0.1f, Z), new Vector3(len + 0.3f, 0.26f, 1.4f), 2f, Color.white, Color.white); Painted(k[rough], new Vector3(mid, T + H + 0.36f, Z), new Vector3(len + 0.2f, 0.3f, 1.1f), 2f, Color.white, Color.white);
            Frieze(k, Carving.Serpents, new Vector3(-36f, T + H - 1.12f, face - 0.03f), X1 + 36f, 1.0f, 0.86f);
            int n = 0;
            for (float x = X1 - 0.5f; x > -38f; x -= 4.1f, n++)
            {
                Painted(wall, new Vector3(x, T + H * 0.5f + 0.2f, face - 0.18f), new Vector3(0.95f, H + 0.7f, 0.5f), 2.4f, low, cream); Painted(red, new Vector3(x, T + H + 0.62f, face - 0.18f), new Vector3(1.15f, 0.22f, 0.7f), 2f, Color.white, Color.white);
                if (n % 2 == 0) Carve(k, Carving.Mask, new Vector3(x - 2.05f, T + 0.92f, face - 0.05f), 1.95f, 1.95f, 0.95f); else Carve(k, Carving.Glyphs, new Vector3(x - 2.05f, T + 0.95f, face - 0.05f), 1.8f, 1.8f, 0.92f);
                if (!Siege && n % 2 == 1) Carve(k, Carving.Vines, new Vector3(x - 1.2f, T + H - 2.15f, face - 0.42f), 2.5f, 2.4f, 1f); if (n % 3 == 1) Carve(k, Carving.Ivy, new Vector3(x + 0.7f, T - 0.02f, face - 0.46f), 2.5f, 2.3f, 0.95f);
            }
            for (int p = 0; p < 9; p += 1 + (detail == 0 ? 1 : 0)) Painted(wall, new Vector3(X1 - 1.4f - p * 3f, T + H + 0.86f, Z), new Vector3(0.8f, 0.72f, 0.8f), 2f, cream, cream);      // merlons
            int trees = detail == 0 ? 7 : 11;
            if (!Ashen) for (int i = 0; i < trees; i++) Crown(k[plants], new Vector3(-9.6f - i * (30f / trees), T + 3.9f + 1.3f * Hash(i * 1.3f), Z + 2.3f + Hash(i * 2.9f) * 1.4f), new Vector3(2.5f, 1.9f + 0.5f * Hash(i * 3.3f), 1.9f), detail == 0 ? 22 : 36, i * 5 + 1, LeafLow, Color.Lerp(LeafHigh, new Color(0.66f, 0.70f, 0.24f), Hash(i * 4.1f)), RestCam);
        }

        /// <summary>The pillared hall on the right, where the floor used to run out into nothing.</summary>
        void Hall(Near k)
        {
            const float X0 = 20.5f, X1 = 62f, Z0 = 12.9f, Z1 = 17.6f, H = 4.3f; var cream = new Color(0.97f, 0.92f, 0.82f, 1f); var dim = new Color(0.72f, 0.60f, 0.50f, 0.34f); float mid = (X0 + X1) * 0.5f, len = X1 - X0;
            Painted(k[stucco], new Vector3(mid, T + H * 0.5f, Z1), new Vector3(len, H, 0.4f), 3.2f, dim, dim); Painted(k[stucco], new Vector3(X0 + 0.25f, T + H * 0.5f, (Z0 + Z1) * 0.5f + 0.6f), new Vector3(0.5f, H, Z1 - Z0 - 1.2f), 3f, new Color(0.9f, 0.86f, 0.78f, 0.8f), cream);
            Painted(k[stucco], new Vector3(mid, T + H + 0.5f, (Z0 + Z1) * 0.5f), new Vector3(len + 1f, 1.0f, Z1 - Z0 + 1.2f), 3.2f, cream, cream); Painted(k[redPaint], new Vector3(mid, T + H + 1.08f, (Z0 + Z1) * 0.5f), new Vector3(len + 1.3f, 0.24f, Z1 - Z0 + 1.5f), 2f, Color.white, Color.white); Painted(k[redPaint], new Vector3(mid, T + H + 0.05f, (Z0 + Z1) * 0.5f), new Vector3(len + 1.1f, 0.16f, Z1 - Z0 + 1.3f), 2f, Color.white, Color.white);
            Frieze(k, Carving.Suns, new Vector3(X0 - 0.4f, T + H + 0.12f, Z0 - 0.64f), 30f, 0.86f, 0.95f); Carve(k, Carving.Suns, new Vector3(X0 - 0.54f, T + H + 0.12f, (Z0 + Z1) * 0.5f), 4.6f, 0.86f, 0.95f, true);
            int n = 0;
            for (float x = X0 + 0.6f; x < X1; x += 3.1f, n++)
            {
                Painted(k[redPaint], new Vector3(x, T + H * 0.5f, Z0), new Vector3(0.82f, H, 0.82f), 2.2f, new Color(0.85f, 0.85f, 0.85f, 0.7f), new Color(1f, 1f, 1f, 0.8f)); Painted(k[stucco], new Vector3(x, T + 0.3f, Z0), new Vector3(1.15f, 0.6f, 1.15f), 2f, cream * 0.9f, cream); Painted(k[stucco], new Vector3(x, T + H - 0.25f, Z0), new Vector3(1.15f, 0.5f, 1.15f), 2f, new Color(0.9f, 0.86f, 0.78f, 0.6f), cream);
                if (n < 8) { Carve(k, n % 2 == 0 ? Carving.Glyphs : Carving.Mask, new Vector3(x + 1.55f, T + 1.0f, Z1 - 0.24f), 1.9f, 1.9f, 0.50f); if (n % 2 == 0) Carve(k, Siege ? Carving.Rubble : Carving.Offering, new Vector3(x + 1.5f, T, Z0 + 0.8f), 1.5f, 1.35f, 0.75f); }
                if (n % 3 == 1 && !Siege) Carve(k, Carving.Vines, new Vector3(x + 1.2f, T + H - 1.5f, Z0 - 0.72f), 2.4f, 1.9f, 0.95f);
            }
if (!Ashen) for (int i = 0; i < 7; i++) Crown(k[plants], new Vector3(X0 + 1.5f + i * 4f, T + H + 1.3f, Z1 + 2.4f), new Vector3(2.7f, 1.9f, 1.8f), detail == 0 ? 16 : 26, i * 7 + 3, LeafLow, LeafHigh, RestCam);
        }

        // ================================================================ loose things, as the camera sees them

        /// <summary>Something standing on the floor or the terrace: which sheet (0 carvings, 1 garden, 2 market goods, 3 jungle leaves), which picture, where, how tall, how wide for its height.</summary>
        struct Thing { public int sheet, cell; public float side, depth, h, wide, y; }

        static Thing At2(int sheet, Carving c, float x, float z, float h, float y = T, float wide = 1f) { return new Thing { sheet = sheet, cell = (int)c, side = x * 0.8660254f - (z - 0.7f) * 0.5f, depth = x * 0.5f + (z - 0.7f) * 0.8660254f, h = h, wide = wide, y = y }; }

        /// <summary>The props for the tests: everything that stands loose, and the braziers.</summary>
        public static List<Prop> Props(int detail, bool ashen)
        {
            var l = new List<Prop>(); foreach (var t in Things(detail, ashen)) l.Add(new Prop { what = t.sheet + ":" + t.cell, side = t.side, depth = t.depth, half = t.h * t.wide * 0.5f, height = t.y + t.h });
            foreach (var p in Bowls) l.Add(new Prop { what = "Brazier", side = p.x * 0.8660254f - (p.z - 0.7f) * 0.5f, depth = p.x * 0.5f + (p.z - 0.7f) * 0.8660254f, half = 0.5f, height = 2.2f }); return l;
        }

        static List<Thing> Things(int detail, bool ashen)
        {
            var l = new List<Thing>(); int n = 0;
            // along the foot of the steps, as far as the fighters leave room
            for (float x = -8.6f; x < 34f; x += detail == 0 ? 1.7f : 1.25f, n++)
            {
                bool bowl = false; foreach (var p in Bowls) if (Mathf.Abs(p.x - x) < 0.95f) bowl = true; if (bowl || Mathf.Abs(x - Pyramid.x) < 2.6f) continue;
                if (x < -5.6f) continue;
                int q = n % 6; var t = q == 0 ? At2(0, Carving.Planter, x, 10.7f, 1.35f, 0f) : q == 1 ? At2(1, 0, x, 10.6f, 0.85f, 0f, 1.1f) : q == 2 ? At2(0, Carving.Offering, x, 10.6f, 1.05f, 0f) : q == 3 ? At2(0, Carving.Burner, x, 10.7f, 1.15f, 0f) : q == 4 ? At2(1, (Carving)14, x, 10.6f, 0.9f, 0f, 1.1f) : At2(2, (Carving)5, x, 10.7f, 1.0f, 0f);
                if (ashen && (q == 1 || q == 4 || q == 5)) t = At2(0, q == 4 ? Carving.Spoils : Carving.Rubble, x, 10.6f, 1.2f, 0f, 1.1f); l.Add(t);
            }
            // on the terrace: fans beside the stair, great censers, planters, more offerings before the serpents
            float[,] up = { { 0.9f, 12.9f, 8f, 3.4f }, { 13.9f, 12.9f, 8f, 3.4f }, { -6.9f, 12.9f, 8f, 3.3f }, { 17.6f, 12.9f, 13f, 2.1f }, { -4.9f, 13.3f, 13f, 1.9f }, { -1.6f, 13.3f, 10f, 1.8f }, { 14.6f, 13.3f, 10f, 1.8f }, { 16.2f, 13.4f, 13f, 1.9f }, { 19.3f, 13.2f, 13f, 1.9f }, { 5.1f, 11.9f, 9f, 1.1f }, { 9.9f, 11.9f, 9f, 1.1f } };
            for (int i = 0; i < up.GetLength(0); i++) { if (ashen && i % 3 == 1) l.Add(At2(0, Carving.Rubble, up[i, 0], up[i, 1], 1.5f, T, 1.1f)); else l.Add(At2(0, (Carving)(int)up[i, 2], up[i, 0], up[i, 1], up[i, 3])); }
            // round the altar on the right
            l.Add(At2(0, Carving.Planter, 20.2f, 7.4f, 1.6f, 0f)); l.Add(At2(0, ashen ? Carving.Rubble : Carving.Offering, 20.2f, 4.6f, 1.2f, 0f)); l.Add(At2(0, Carving.Burner, 20.6f, 1.6f, 1.4f, 0f)); l.Add(At2(0, Carving.Planter, 26.9f, 7.6f, 2.1f, 0f)); l.Add(At2(0, ashen ? Carving.Spoils : Carving.Planter, 24f, 0.9f, 1.5f, 0f)); l.Add(At2(0, Carving.Planter, 29.5f, 5.5f, 1.8f, 0f));
            // grass where nobody walks
            float[,] tufts = { { -11.4f, -3.0f }, { -12.6f, -4.3f }, { 13.0f, -2.6f }, { 14.2f, -3.8f }, { 12.9f, 3.0f }, { 16.5f, 1.0f }, { 17.8f, 4.0f }, { 19.5f, 2.0f }, { -14f, 1f } };
            for (int i = 0; i < tufts.GetLength(0); i++) l.Add(new Thing { sheet = 1, cell = 13, side = tufts[i, 0], depth = tufts[i, 1], h = tufts[i, 1] < -3.3f ? 0.35f : 0.6f, wide = 1.5f });
            // both ends of the picture, and low in the near corners
            System.Action<int, int, float, float, float, float> put = (sheet, cell, s, d, h, w) => l.Add(new Thing { sheet = sheet, cell = cell, side = s, depth = d, h = h, wide = w, y = 0f });
            put(0, 13, -12.2f, 1.5f, 1.9f, 1f); put(0, 12, -13.6f, 3.3f, 2.4f, 1f); put(3, 0, -13.0f, -0.6f, 2.0f, 1f); put(0, 10, -11.6f, 3.6f, 1.5f, 1f); put(0, 13, 14.3f, 1.2f, 1.9f, 1f); put(3, 2, 15.6f, 3.4f, 2.3f, 1f); put(0, 10, 13.7f, 3.8f, 1.5f, 1f); put(3, 0, 14.5f, -1.0f, 1.9f, 1f);
            float[,] low = { { -9.4f, -6.2f, 3f, 0f }, { -8.0f, -6.7f, 1f, 11f }, { -6.5f, -6.9f, 1f, 13f }, { 4.8f, -6.9f, 1f, 13f }, { 6.2f, -6.8f, 3f, 0f }, { 7.9f, -6.5f, 1f, 11f }, { 9.4f, -6.1f, 3f, 1f }, { -10.4f, -5.7f, 1f, 13f } };
            for (int i = 0; i < low.GetLength(0); i++) { int sheet = (int)low[i, 2], cell = (int)low[i, 3]; if (ashen && i % 3 == 1) { sheet = 0; cell = 14; } put(sheet, cell, low[i, 0], low[i, 1], FrontHeight(low[i, 1]), 1.15f); }
            return l;
        }

        /// <summary>Plants and fans are modelled, not pictures; false for everything else.</summary>
        bool Grown(Near k, Thing t, int n)
        {
            var foot = At(t.side, t.y, t.depth); var b = k[plants]; int at = b.Count; bool few = detail == 0; var eye = RestCamera; var c = (Carving)t.cell;
            if (t.sheet == 0 && c == Carving.Fan) FeatherFan(b, foot, t.h, eye - foot + Vector3.back * 12f, few ? 13 : 17, n);
            else if (t.sheet == 0 && c == Carving.Planter) Planter(b, foot, t.h, detail, n, n % 2 == 0 ? new Color(0.96f, 0.56f, 0.14f) : new Color(0.90f, 0.28f, 0.36f));
            else if (t.sheet == 0 && c == Carving.Ivy || t.sheet == 3) Broadleaf(b, foot, t.h, few ? 13 : 20, n, LeafLow, LeafHigh);
            else if (t.sheet == 1 && t.cell == 13) Tuft(b, foot, t.h, t.h * t.wide * 0.38f, few ? 16 : 28, n, new Color(0.24f, 0.33f, 0.13f), new Color(0.66f, 0.70f, 0.32f));
            else if (t.sheet == 1 && t.cell == 11) Rosette(b, foot, t.h, few ? 13 : 20, n, new Color(0.14f, 0.32f, 0.24f), new Color(0.50f, 0.70f, 0.48f));
            else if (t.sheet == 1) FlowerClump(b, foot, t.h * 0.8f, t.h * 0.55f, few ? 5 : 8, n, t.cell == 0 ? new Color(0.99f, 0.64f, 0.12f) : new Color(0.88f, 0.22f, 0.34f), t.cell == 0 ? new Color(0.86f, 0.36f, 0.08f) : new Color(1f, 0.80f, 0.30f), eye);
            else return false;
            if (t.depth < -4f) { var dim = NightTime ? new Color(0.62f, 0.66f, 0.72f, 0.8f) : new Color(0.68f, 0.70f, 0.66f, 0.8f); for (; at < b.Count; at++) b.col[at] = b.col[at] * dim; }
            return true;
        }

        void Loose(Near k)
        {
            var sheets = new[] { carvings, growM, waresM, leavesM }; int n = 0;
            foreach (var was in Things(detail, Ashen))
            {
                var t = was; if (Ashen && t.sheet == 0 && (t.cell == (int)Carving.Fan || t.cell == (int)Carving.Planter)) { t.cell = (int)(n % 2 == 0 ? Carving.Rubble : Carving.Spoils); t.h = Mathf.Min(t.h, 1.5f); }
                n++; if (Tower || Own1 && t.depth > -4f) continue; if (Grown(k, t, n)) continue; var m = sheets[t.sheet]; if (m == null) continue;
                var at = At(t.side, t.y, t.depth); var tint = Color.white; float high = 1f, low = 0.55f; if (t.sheet == 3) low = 0.3f;
                if (t.depth < -4f) { tint = NightTime ? new Color(0.62f, 0.66f, 0.70f) : new Color(0.60f, 0.62f, 0.60f); high = 0.72f; } else if (t.depth < 5.5f) { tint = new Color(0.78f, 0.78f, 0.76f); high = 0.82f; } else if (t.y < 0.1f) high = 0.92f;
                Picture(k[m], t.sheet == 3 ? 2 : 4, t.cell, at - new Vector3(0f, 0.03f, 0f), t.h * t.wide, t.h, StageMesh.YawRight(at, RestCamera), n % 2 == 0, tint, low, high);
            }
        }

        // ================================================================ banners, the lake city, what moves

        /// <summary>Where banners hang: the top of the cloth, its size.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly float[,] Flags = { { -12.1f, 5.9f, 13.0f, 2.9f }, { -8.4f, 5.9f, 13.0f, 2.9f }, { -3.3f, 5.5f, 13.2f, 2.7f }, { 15.5f, 5.5f, 13.2f, 2.7f }, { 19.0f, 5.9f, 12.9f, 2.9f }, { 24.2f, 4.7f, 12.3f, 2.4f }, { 30.4f, 4.7f, 12.3f, 2.4f }, { -20.3f, 5.9f, 13.0f, 2.9f } };
        StageMesh.QuadBatch flagB; Flutter wingsB; StageMesh.QuadBatch ashB; Drift[] ash;

        void Banners(Near k, Transform root)
        {
            var t = CityTex.Load("court_carvings"); if (t == null) return; int n = Flags.GetLength(0);
            flagB = Batch("Flags", n, Unlit(t, Color.white, 2700), root); var uv = new Vector2[n * 4];
            for (int i = 0; i < n; i++)
            {
                float u0 = (i % 2 == 0 ? 2 : 3) * 0.25f + 0.032f, u1 = u0 + 0.186f, hi = 0.497f, lo = 0.262f; uv[i * 4] = new Vector2(u0, hi); uv[i * 4 + 1] = new Vector2(u0, lo); uv[i * 4 + 2] = new Vector2(u1, lo); uv[i * 4 + 3] = new Vector2(u1, hi);
                if (Flags[i, 2] < 12.6f) continue;      // those hang from the hall itself
                k[woodM].Frustum(new Vector3(Flags[i, 0], T, Flags[i, 2] + 0.10f), 0.10f, 0.08f, Flags[i, 1] - T + 0.35f, 7, 1f, true, Quaternion.identity); k[goldM].Frustum(new Vector3(Flags[i, 0], Flags[i, 1] + 0.3f, Flags[i, 2] + 0.10f), 0.13f, 0.01f, 0.45f, 7, 1f, false, Quaternion.identity); k[rough].Box(new Vector3(Flags[i, 0], T + 0.25f, Flags[i, 2] + 0.1f), new Vector3(0.7f, 0.5f, 0.7f), Quaternion.identity, 1.4f);
            }
            flagB.Mesh.uv = uv;
        }

        void Plaza(Transform root, int quality)
        {
            var k = new Near(); Surfaces(k); PlazaFloor(k, root); if (School) SchoolHouse(k, root); else if (Tower) StarTower(k, root); else if (Palace) PalaceSteps(k, root); else { Build(k, root, quality); if (Ashen) Wrecked(k); } Loose(k); if (!Own1) Banners(k, root); AddSavedProps(k, root, StageKind.Courtyard, quality);
            // the lake, and the city on its isles with real houses
            var lake = new StageMesh.Builder(); Pave(lake, -260f, 300f, 17f, 230f, 24f, (x, z) => new Color(1f, 0f, 0f, 1f), Tower ? -5.6f : -0.6f);
            Piece("Lake", lake.ToMesh("Lake"), WaterMat(NightTime ? new Color(0.03f, 0.08f, 0.16f) : new Color(0.08f, 0.28f, 0.36f), NightTime ? new Color(0.10f, 0.17f, 0.32f) : Ashen ? FogColor * 0.8f : new Color(0.42f, 0.66f, 0.84f), new Color(0.2f, 0.26f, 0.16f), drift), root, false);
            var town = new HousePaint { wallA = stucco, wallB = stucco, trim = redPaint, wood = woodM, window = WornMat(CityTex.Load("window"), null, new Color(0.86f, 0.82f, 0.78f), 0f, Vector4.zero, Color.white, drift), lit = NightTime ? 0.6f : look.hour == StageHour.Dusk ? 0.35f : 0f, reach = 140f }; town.door = town.window;
            if (town.lit > 0f) { var w = CityTex.Load("window_night"); town.night = Unlit(w != null ? (Texture)w : SoftDotTexture(), new Color(1f, 0.92f, 0.80f), 2003); }
            var far = new Near(); float[,] isles = { { -24f, 34f, 24f, 12f }, { -52f, 42f, 28f, 14f }, { -80f, 52f, 24f, 14f }, { -36f, 60f, 28f, 14f }, { 38f, 38f, 24f, 12f }, { 64f, 46f, 28f, 14f }, { 92f, 56f, 24f, 14f }, { 46f, 62f, 30f, 14f }, { 20f, 58f, 20f, 12f }, { -8f, 56f, 20f, 12f } }, roads = { { -26f, 17.5f, -58f, 150f, 4f }, { 30f, 17.5f, 40f, 33f, 3.5f } };
            if (detail == 0) { var few = new float[6, 4]; for (int i = 0; i < 6; i++) for (int j = 0; j < 4; j++) few[i, j] = isles[i < 3 ? i : i + 1, j]; isles = few; }
            var grass = WornMat(CityTex.Load("farm_grass"), null, new Color(0.80f, 0.84f, 0.62f), 0f, Vector4.zero, Color.white, drift); TownOnIsles(far, rough, grass, isles, roads, 77, 2.6f, 4.6f, town);
            if (growM != null) for (int i = 0; i < isles.GetLength(0); i++) for (int j = 0; j < 5; j++) { var at = new Vector3(isles[i, 0] + (Hash(i * 3.3f + j) - 0.5f) * isles[i, 2], 0.2f, isles[i, 1] - isles[i, 3] * 0.5f + 0.4f); float h = 4f + 2.5f * Hash(i + j * 2.7f); Picture(far[growM], 4, 12, at, h * 0.8f, h, StageMesh.YawRight(at, RestCam), j % 2 == 0, Color.white, 0.45f, 1f); }
            if (Tower) { far.Shrink(new Vector3(8f, 0f, 60f), 0.72f); far.Shift(new Vector3(0f, -5.2f, 24f)); }
            far.flat.Add(rough); far.flat.Add(grass); if (growM != null) far.flat.Add(growM);
            if (Siege) { Blaze(new Vector3(-22f, 3.4f, 30f), 4.2f, 0.3f); Blaze(new Vector3(-33f, 3f, 34f), 3.4f, 1.9f); Blaze(new Vector3(33f, 3.6f, 34f), 4.4f, 2.7f); Blaze(new Vector3(-16f, T + 3.9f, 14.4f), 2.1f, 4.1f); Blaze(new Vector3(27f, T + 5.2f, 15f), 2.4f, 5.3f); Blaze(new Vector3(15.6f, T + 2.1f, 16.6f), 1.8f, 0.9f); }
            k.Emit(this, "Plaza", root); far.Emit(this, "IsleTown", root);
            Backdrop(root); if (NightTime) Stars(root); if (Tower) CityLights(root); Effects(root, quality);
            if (!Ashen && look.hour != StageHour.Night && look.mood != StageMood.Storm) { SunGlow(root, -20f, 5.4f, 34f, 22f, 0.42f); Sunbeams(root, new[,] { { -7.6f, 8.6f, 2.4f }, { 0.4f, 11.4f, 3f }, { 8.8f, 13f, 3f } }, 0.13f); if (detail > 0) wingsB = MakeWings(root, new[,] { { -3.4f, 8.2f }, { 3.4f, 9.6f }, { 9f, 12f }, { 12.6f, 10.4f } }, 1.3f, 0.24f, new[] { new Color(1f, 0.62f, 0.16f), new Color(0.40f, 0.70f, 1f) }); }
            if (Ashen)
            {
                var dice = new System.Random(9); ash = new Drift[detail == 0 ? 10 : 20]; for (int i = 0; i < ash.Length; i++) ash[i] = new Drift { p = new Vector3(-26f + 60f * (float)dice.NextDouble(), 0f, 16f + 14f * (float)dice.NextDouble()), speed = 0.05f + 0.04f * (float)dice.NextDouble(), phase = (float)dice.NextDouble(), size = 5f + 5f * (float)dice.NextDouble() };
                ashB = Batch("SmokeColumns", ash.Length, Unlit(SoftDotTexture(), Color.white, 2988), root);
            }
            PlazaLitter(root); PlazaTick(0f, RestCam);
        }

        /// <summary>Petals by day, ash and embers' leavings when the city burns, and firelight pooled on the floor.</summary>
        void PlazaLitter(Transform root)
        {
            var b = new StageMesh.Builder(); var dice = new System.Random(21); System.Func<float, float, float> roll = (x, y) => x + (float)dice.NextDouble() * (y - x);
            var bits = Ashen ? new[] { new Color(0.20f, 0.18f, 0.18f), new Color(0.42f, 0.38f, 0.36f), new Color(0.58f, 0.24f, 0.16f) } : new[] { new Color(0.98f, 0.62f, 0.16f), new Color(0.90f, 0.28f, 0.20f), new Color(0.98f, 0.82f, 0.36f), new Color(0.48f, 0.56f, 0.24f) };
            for (int i = 0; i < (detail == 0 ? 90 : 260); i++) { float s = roll(-15f, 18f), d = i % 3 == 0 ? roll(-7f, 6f) : i % 3 == 1 ? roll(4.5f, 9f) : roll(-7.5f, -4f), z = 0.7f - s * 0.5f + d * 0.8660254f; if (z > 10.9f) continue; float w = roll(0.08f, 0.19f), l = NightTime ? 0.5f : 0.9f; var c = bits[i % bits.Length] * l; c.a = 0.9f; StageDraw.Lie(b, s, 0.022f, d, w * 1.5f, w * 0.8f, c); }
            Piece("PlazaLitter", b.ToMesh("PlazaLitter"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);
        }

        void Stars(Transform root)
        {
            var b = new StageMesh.Builder(); var dice = new System.Random(5);
            for (int i = 0; i < 260; i++) { float x = -420f + 940f * (float)dice.NextDouble(), y = 26f + 150f * (float)dice.NextDouble(), s = 0.5f + 1.3f * (float)(dice.NextDouble() * dice.NextDouble()), a = 0.35f + 0.65f * (float)dice.NextDouble(); b.color = new Color(0.86f, 0.92f, 1f, a); b.Card(new Vector3(x, y, 409f), s * 1.6f, s * 1.6f, Vector3.right, Vector2.zero, Vector2.one); }
            Piece("Stars", b.ToMesh("Stars"), Unlit(SoftDotTexture(), Color.white, 1802), root, false);
        }

        void PlazaTick(float time, Vector3 eye)
        {
            if (flagB != null)
            {
                float down = Mathf.Max(0f, -(Sun.transform.rotation * Vector3.forward).y); var lit = new Color(Mathf.Min(1f, AmbientEquator.r + Sun.color.r * Sun.intensity * 0.42f), Mathf.Min(1f, AmbientEquator.g + Sun.color.g * Sun.intensity * 0.42f), Mathf.Min(1f, AmbientEquator.b + Sun.color.b * Sun.intensity * 0.42f), 1f); if (NightTime) lit = Color.Lerp(lit, new Color(1f, 0.66f, 0.36f), 0.38f);
                for (int i = 0; i < Flags.GetLength(0); i++)
                {
                    float h = Flags[i, 3], sway = 0.13f * Mathf.Sin(time * 1.1f + i * 1.3f) + 0.05f * Mathf.Sin(time * 2.9f + i * 2.2f);
                    flagB.SetLean(i, new Vector3(Flags[i, 0], Flags[i, 1], Flags[i, 2]), h * 0.66f, -h, Vector3.right, new Vector3(sway, 0.06f * Mathf.Abs(sway), -0.12f - 0.4f * Mathf.Abs(sway)), lit);
                }
                flagB.Apply();
            }
            if (wingsB != null) Fly(wingsB, time);
            if (ashB != null)
            {
                for (int i = 0; i < ash.Length; i++)
                {
                    var f = ash[i]; float life = Mathf.Repeat(time * f.speed + f.phase, 1f), size = f.size * (0.5f + 1.1f * life); var at = At(f.p.x + life * 7f, life * 11f - 1f, f.p.z);
                    var c = Color.Lerp(Siege ? new Color(0.50f, 0.26f, 0.16f) : new Color(0.38f, 0.34f, 0.32f), new Color(0.30f, 0.27f, 0.27f), life); c.a = 0.42f * Mathf.Sin(life * Mathf.PI); ashB.Set(i, at, size, size, StageMesh.YawRight(at, eye), c);
                }
                ashB.Apply();
            }
        }
    }
}
