using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The jungle rebuilt the way the market was (Kyle, 31 Dec): the light is painted in. Great trees with spread feet, moss and creepers;
    /// the sun falling through the leaves in patches that drift; a trail worn through the green, with puddles and roots; an old carved
    /// stone; flowers, butterflies; leaves that go from dark and close, through a sunlit middle, into haze. Every jungle hour and air;
    /// the maize fields are as they were. Without the shaders it falls back to the old look.
    /// </summary>
    public partial class JungleStage
    {
        bool fresh;
        /// <summary>Whether this place has the new look.</summary>
        public static bool Rebuilt(StageChoice c) { return c.kind == StageKind.Jungle; }

        bool NightTime { get { return look.hour == StageHour.Night; } }
        bool DuskTime { get { return look.hour == StageHour.Dusk; } }
        bool Smoky { get { return look.mood == StageMood.Smoke || look.mood == StageMood.War; } }

        // ================================================================ light

        /// <summary>What the leaves overhead take from the sun: how much, size of a patch (m), how it drifts.</summary>
        Vector4 canopy;

        void FreshAir(ref Color sun, ref float power, ref float tilt, ref float turn)
        {
            turn = 82f;      // from the left, across the picture
            if (look.hour == StageHour.Day)
            {
                sun = new Color(1f, 0.93f, 0.66f); power = 1.85f; tilt = 46f;
                AmbientSky = new Color(0.36f, 0.50f, 0.50f); AmbientEquator = new Color(0.38f, 0.48f, 0.44f); AmbientGround = new Color(0.30f, 0.32f, 0.20f);
                FogColor = new Color(0.58f, 0.72f, 0.56f); Grade.exposure = 0.22f; Grade.saturation = 2f; Grade.temperature = 2f; Grade.vignette = 0.24f;
            }
            else if (DuskTime) { power = 1.7f; tilt = 30f; AmbientSky = new Color(0.48f, 0.47f, 0.62f); AmbientEquator = new Color(0.50f, 0.43f, 0.46f); Grade.exposure = 0.55f; Grade.vignette = 0.24f; }
            else if (look.hour == StageHour.Dawn) { power = 1.4f; tilt = 30f; Grade.exposure = 0.15f; }
            else { power = 1.3f; Grade.exposure = 0.55f; Grade.vignette = 0.28f; AmbientSky = new Color(0.34f, 0.46f, 0.64f); AmbientEquator = new Color(0.31f, 0.42f, 0.54f); }
            FogStart = 22f; FogEnd = 62f; bool plain = look.hour == StageHour.Day && look.mood == StageMood.Clear; if (plain) { FogStart = 27f; FogEnd = 84f; } airMist = new Vector4(1.3f, NightTime ? 0.34f : plain ? 0.14f : 0.30f, 22f, NightTime ? 0.06f : 0.20f); distance = plain ? 0.38f : 0.55f; BlurFrom = 28f; BlurTo = 62f;
            canopy = new Vector4(NightTime ? 0.60f : look.mood == StageMood.Mist ? 0.30f : Smoky ? 0.45f : 0.74f, 2.7f, 0.10f, 0.05f);
        }

        void LightFighters()
        {
            mistTint = Color.Lerp(FogColor, Color.white, NightTime ? 0.05f : Smoky ? 0f : 0.25f);
            var tint = NightTime ? new Color(0.84f, 0.91f, 1f) : DuskTime ? new Color(1f, 0.91f, 0.82f) : look.hour == StageHour.Dawn ? new Color(1f, 0.96f, 0.90f) : new Color(0.98f, 0.99f, 0.91f);
            if (Smoky) tint = new Color(1f, 0.89f, 0.80f); else if (look.mood == StageMood.Mist) tint = new Color(0.95f, 0.98f, 0.97f);
            bool soft = look.mood == StageMood.Mist;
            FightersTake(tint, NightTime ? 0.45f : soft ? 0.2f : 0.55f, 0.40f, soft ? 0.28f : NightTime ? 0.45f : 0.55f);
        }

        // ================================================================ the ground

        /// <summary>The middle of the trail at a depth: it bends left and is gone behind a trunk.</summary>
        static float TrackAt(float depth) { float t = Mathf.Clamp01((depth - 6f) / 15f); return 0.3f - 6.4f * t * t; }

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly float[,] Pools = { { -5.6f, 2.6f, 1.9f, 0.5f }, { 7.9f, -2.9f, 2.1f, 0.6f }, { 0.9f, 7.6f, 1.2f, 0.8f }, { -3.2f, -3.6f, 1.9f, 0.5f }, { 11.0f, 1.6f, 1.6f, 0.5f } };

        Color Floor(float s, float d)
        {
            float wob = Mathf.PerlinNoise(s * 0.33f + 5f, d * 0.33f + 9f) - 0.5f, wob2 = Mathf.PerlinNoise(s * 0.9f + 20f, d * 0.9f) - 0.5f;
            // where feet have worn the green away: the clearing, and the trail off between the trees
            float x = (s - 1f) / 13.6f, z = (d - 0.3f) / 5.9f, r = Mathf.Sqrt(x * x + z * z) + wob * 0.7f + wob2 * 0.22f;
            float worn = 1f - Mathf.SmoothStep(0f, 1f, (r - 0.50f) / 0.62f);
            float trail = Bell((s - TrackAt(d) + wob * 1.2f) / (Mathf.Lerp(1.5f, 0.85f, (d - 5f) / 8f) + wob2)) * Mathf.Clamp01((d - 1f) / 3f);
            float earth = Mathf.Max(worn * 0.86f, trail * 0.92f) + 0.06f;
            float wet = 0f;
            for (int i = 0; i < Pools.GetLength(0); i++) wet = Mathf.Max(wet, Bell((s - Pools[i, 0]) / Pools[i, 2]) * Bell((d - Pools[i, 1]) / Pools[i, 3]));
            wet *= Mathf.Clamp01(earth * 1.5f - 0.35f);      // water stands on the trodden earth, not on the leaves
            float light = LightAt(s, d);
            light *= Mathf.Lerp(look.hour == StageHour.Day ? 0.46f : 0.66f, 1f, Mathf.SmoothStep(0f, 1f, (d + 9.3f) / 6.5f));
            light *= Mathf.Lerp(1f, 0.55f, Mathf.SmoothStep(0f, 1f, (Mathf.Abs(s - 1f) - 7f) / 9f));
            light *= Mathf.Lerp(1f, 0.40f, Mathf.Clamp01((d - 4.6f) / 2.2f) * (1f - trail * 0.8f));       // under the trees
            return new Color(light, Mathf.Clamp01(earth), Mathf.Clamp01(wet), 1f);
        }

        Material floor;

        void FreshGround(Near k)
        {
            var earth = DuskTime || Smoky ? new Color(0.62f, 0.46f, 0.34f) : new Color(0.62f, 0.49f, 0.35f);
            floor = GroundMat(CityTex.Load("grass_chinampa"), CityTex.LoadNormal("grass_chinampa"), ProtoTextures.Dirt(), new Color(0.60f, 0.52f, 0.54f), 0.8f, earth, new Vector4(0f, 0f, 1f, 0f), canopy);
            k.flat.Add(floor);
            foreach (var i in Layout(false, detail))
                switch (i.kind)
                {
                    case Kind.Trunk: if (i.depth < 12f) Darken(i.side + 0.5f, i.depth, i.r * 3.4f, i.r * 2.4f, 0.55f); break;
                    case Kind.Bush: case Kind.BigPlant: case Kind.Fern: Darken(i.side + 0.15f, i.depth, i.r * 1.5f, i.r * 0.9f, 0.45f); break;
                    case Kind.Rock: case Kind.Log: case Kind.Carved: Darken(i.side + 0.2f, i.depth, i.r * 1.5f, 0.9f, 0.5f); break;
                }
            PaintedFloor(k[floor], -32f, 36f, -14f, 12f, detail == 0 ? 0.9f : 0.62f, 1.5f, Floor);
            PaintedFloor(k[floor], -52f, 62f, 12f, 48f, 3f, 1.5f, Floor);
        }

        void FreshLitter(Transform root)
        {
            var b = new StageMesh.Builder(); var solid = new Vector2(0.5f, 0.5f); float lit = Bright;
            // fallen leaves: many where the trees are, few where people walk
            int n = detail == 0 ? 130 : detail == 1 ? 300 : 480;
            for (int i = 0; i < n; i++)
            {
                float side = Roll(-15f, 18f), depth = Roll(-6.5f, 9f), len = Roll(0.07f, 0.19f), a = Roll(0f, 6.28f), worn = Floor(side, depth).g, pick = Roll(0f, 1f);
                if (worn > 0.6f && i % 3 != 0) continue;
                var c = At(side, 0.03f + Roll(0f, 0.02f), depth); var u = new Vector3(Mathf.Sin(a) * len, 0f, Mathf.Cos(a) * len); var v = new Vector3(Mathf.Cos(a) * len * 0.42f, 0f, -Mathf.Sin(a) * len * 0.42f);
                var col = pick < 0.34f ? new Color(0.34f, 0.40f, 0.16f) : pick < 0.66f ? new Color(0.50f, 0.34f, 0.17f) : pick < 0.9f ? new Color(0.66f, 0.47f, 0.18f) : new Color(0.62f, 0.25f, 0.14f);
                float dim = lit * 0.9f * Mathf.Clamp01(Floor(side, depth).r + 0.15f); col = new Color(col.r * dim, col.g * dim, col.b * dim, 1f);
                b.ColoredQuad(c - u, c - v, c + u, c + v, col, col, Color.Lerp(col, Color.black, 0.3f), col, solid);
            }
            Piece("Litter", b.ToMesh("Litter"), Unlit(null, Color.white, 2002), root, false);
        }

        /// <summary>How bright unlit things are at this hour.</summary>
        float Bright { get { return NightTime ? 0.42f : DuskTime ? 0.78f : 1f; } }

        // ================================================================ what stands in it

        Material barkMat, mossy, carved, petals, creeper, jungle;

        void FreshSurfaces(Near k, out Material leaves)
        {
            var barkTex = Resources.Load<Texture2D>("Models/Nature/Textures/Bark_NormalTree"); var green = new Color(0.50f, 0.66f, 0.34f);
            barkMat = WornMat(barkTex != null ? barkTex : ProtoTextures.Bark(), null, new Color(0.92f, 0.96f, 0.90f), 0f, new Vector4(2.1f, 0.85f, 1f, 0.24f), green, canopy);
            mossy = WornMat(ProtoTextures.Rock(), null, new Color(0.58f, 0.62f, 0.50f), 0f, new Vector4(0.9f, 0.9f, 1f, 0.30f), green, canopy);
            carved = WornMat(CityTex.Load("temple_stone_dark"), CityTex.LoadNormal("temple_stone_dark"), new Color(1.75f, 1.95f, 1.75f), 1f, new Vector4(1.3f, 0.9f, 1f, 0.34f), green, canopy);
            var t = CityTex.Load("foliage_frond"); leaves = LeafMat(t != null ? t : CityTex.Frond(), new Color(1.0f, 0.97f, 0.84f), canopy);
            var j = CityTex.Load("jungle_leaves"); jungle = j != null ? LeafMat(j, new Color(1.0f, 0.98f, 0.90f), canopy) : null; if (j != null) { j.wrapMode = TextureWrapMode.Clamp; k.flat.Add(jungle); }
            creeper = LeafMat(CityTex.Vine(), new Color(0.78f, 0.90f, 0.58f), canopy); CityTex.Vine().wrapMode = TextureWrapMode.Clamp;
            var f = Resources.Load<Texture2D>("Models/Nature/Textures/Flowers"); petals = f != null ? LeafMat(f, new Color(1f, 0.96f, 0.92f), canopy) : null;
            modelsWorn = true; modelClouds = canopy; modelTint = new Color(0.80f, 0.84f, 0.66f);
            k.flat.Add(leaves); k.flat.Add(creeper); if (petals != null) k.flat.Add(petals); if (detail < 2) { k.flat.Add(mossy); k.flat.Add(carved); }
        }

        /// <summary>A leaf's paint at a depth: dark close to us, sunlit in the middle, blue and pale far off; each clump a little different.</summary>
        static Color Green(Item i)
        {
            float a = Hash(i.seed * 1.7f), far = Mathf.Clamp01((i.depth - 12f) / 20f);
            var c = Color.Lerp(new Color(0.62f, 0.78f, 0.50f), new Color(0.98f, 0.92f, 0.50f), a * 0.85f);
            if (i.seed % 5 == 2) c = new Color(0.50f, 0.74f, 0.62f);
            return Color.Lerp(c, new Color(0.72f, 0.86f, 0.80f), far);
        }

        /// <summary>A great tree: its foot spreads into folds, its trunk leans and turns, moss on its feet, dark up under the crown.</summary>
        void FreshTrunk(Near k, Item i)
        {
            bool near = i.depth < 12f; int seed = i.seed, steps = near ? 11 : 6, sides = near ? (detail == 0 ? 14 : 20) : 8; float r = i.r, high = 8.2f;
            float lx = (Hash(seed * 2.3f) - 0.5f) * 1.7f, lz = (Hash(seed * 3.9f) - 0.5f) * 1f, turn = Hash(seed * 5.1f) * 6.28f; int folds = 4 + seed % 3;
            var path = new Vector3[steps];
            for (int j = 0; j < steps; j++)
            {
                float t = j / (steps - 1f), y = high * t * t * 0.55f + high * t * 0.45f;      // closer rings at the foot
                path[j] = At(i.side, 0f, i.depth) + new Vector3(0f, y - 0.12f, 0f) + StageDraw.Right * (lx * t * t + 0.16f * r * Mathf.Sin(t * 7f + seed)) + StageDraw.Away * (lz * t * t);
            }
            System.Func<float, float> y01 = t => high * (t * t * 0.55f + t * 0.45f);
            var tone = Color.Lerp(new Color(0.86f, 0.84f, 0.76f), new Color(0.72f, 0.80f, 0.68f), Hash(seed * 7.7f));
            Limb(k[barkMat], path, t => r * (0.80f + 0.16f * (1f - t) + 0.62f * Mathf.Exp(-y01(t) / 0.75f)),
                (a, t) => 1f + Mathf.Exp(-y01(t) / 1.15f) * 0.46f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * folds * 0.5f + turn)), 1.6f) + 0.05f * Mathf.Sin(a * 3f + seed + t * 4f),
                (a, t) => { float fold = Mathf.Abs(Mathf.Cos(a * folds * 0.5f + turn)), up = y01(t); float moss = Mathf.Clamp01(0.5f + 0.9f * Mathf.Sin(a + turn) + 0.5f * Mathf.Sin(up * 2.3f + a * 2f) - up * 0.10f); return Paint(Color.Lerp(tone, new Color(0.50f, 0.80f, 0.36f), moss * 0.75f), Mathf.Lerp(Mathf.Lerp(0.45f, 1f, fold), 1f, Mathf.Clamp01(up / 2f)) * Mathf.Lerp(1f, 0.38f, Mathf.Clamp01((up - 2.6f) / 4f))); },
                sides, 2.2f);
            if (!near) return;
            // roots running out over the ground
            int roots = detail == 0 ? 3 : 5;
            for (int j = 0; j < roots; j++)
            {
                float a = turn + j * 6.28f / roots + Hash(seed + j) * 0.7f, len = r * (2.3f + 1.5f * Hash(seed * 1.3f + j)); var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var across = new Vector3(dir.z, 0f, -dir.x);
                var p = new Vector3[6];
                for (int q = 0; q < 6; q++) { float t = q / 5f; p[q] = At(i.side, 0f, i.depth) + dir * (r * 0.9f + len * t) + across * (0.3f * r * Mathf.Sin(t * 5f + j * 2f)) + Vector3.up * (0.42f * r * Mathf.Pow(1f - t, 1.7f) - 0.05f * t); }
                Limb(k[barkMat], p, t => r * Mathf.Lerp(0.30f, 0.05f, t), (x, t) => 1f, (x, t) => Paint(tone, Mathf.Lerp(0.6f, 0.9f, t)), 7, 2.2f);
            }
            // creepers climbing it, and a clump of leaves growing on the bark
            int wraps = detail == 0 ? 1 : 2;
            for (int j = 0; j < wraps; j++)
            {
                const int N = 18; var p = new Vector3[N]; float a0 = Hash(seed * 9.1f + j) * 6.28f, way = j == 0 ? 1f : -1f;
                for (int q = 0; q < N; q++)
                {
                    float t = q / (N - 1f), y = 0.1f + t * 6.4f; float f = Mathf.Clamp01(y / high); float tt = (-0.45f + Mathf.Sqrt(0.2025f + 2.2f * f)) / 1.1f; int s0 = Mathf.Clamp((int)(tt * (steps - 1)), 0, steps - 2);
                    var mid = Vector3.Lerp(path[s0], path[s0 + 1], tt * (steps - 1) - s0); float a = a0 + way * t * 5.2f, rr = r * (0.86f + 0.16f * (1f - t) + 0.8f * Mathf.Exp(-y / 0.75f)) + 0.03f;
                    p[q] = new Vector3(mid.x, y, mid.z) + new Vector3(Mathf.Sin(a) * rr, 0f, Mathf.Cos(a) * rr);
                }
                Limb(k[barkMat], p, t => 0.075f - 0.04f * t, (x, t) => 1f, (x, t) => Paint(new Color(0.62f, 0.84f, 0.46f), Mathf.Lerp(1f, 0.45f, t)), 5, 1f);
            }
            var eye = StageMesh.YawRight(path[0], RestCamera); var toward = new Vector3(eye.z, 0f, -eye.x);
            for (int j = seed % 2; j < 1 + seed % 2; j++)
            {
                float y = 2.3f + j * 0.9f + Hash(seed * 4.3f + j) * 0.8f, s = (j == 0 ? -1f : 1f) * r * 0.62f;
                Foliage(k[leafy], At(i.side, y, i.depth) + eye * s + toward * (r * 0.9f), 1.7f, 1.35f, eye, j == 0, new Color(0.62f, 0.74f, 0.46f), 0.35f, 0.95f);
                if (petals != null) for (int f = 0; f < 2; f++) Blossom(k, At(i.side + 0.42f * f - 0.2f, y + 0.5f + 0.2f * f, i.depth) + eye * s + toward * (r * 0.9f + 0.06f), 0.30f, eye, seed % 5);
            }
        }
        Material leafy;

        // where each flower is in the picture: lower left and upper right corners
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly float[,] FlowerAt = { { 0.02f, 0.58f, 0.47f, 1f }, { 0.55f, 0.58f, 1f, 1f }, { 0.34f, 0.32f, 0.69f, 0.67f }, { 0.0f, 0.02f, 0.44f, 0.45f }, { 0.62f, 0.03f, 0.99f, 0.44f } };

        void Blossom(Near k, Vector3 at, float size, Vector3 right, int which)
        {
            int i = k[petals].Count; which %= 5;
            k[petals].Card(at, size, size, right, new Vector2(FlowerAt[which, 0], FlowerAt[which, 1]), new Vector2(FlowerAt[which, 2], FlowerAt[which, 3]));
            for (int j = 0; j < 4; j++) { k[petals].n[i + j] = new Vector3(right.z * 0.5f, 0.9f, -right.x * 0.5f).normalized; k[petals].col[i + j] = Color.white; }
        }

        /// <summary>An old carved stone by the trail, sunk to one side, half grown over: somebody lived here once.</summary>
        void Carved(Near k, Item i)
        {
            var q = Quaternion.Euler(0f, 24f, 0f) * Quaternion.Euler(4f, 0f, -7f); var at = At(i.side, -0.15f, i.depth); var b = k[carved];
            System.Action<Vector3, Vector3, float> box = (mid, size, dark) => { int n = b.Count; b.Box(at + q * mid, size, q, 1.5f); for (; n < b.Count; n++) b.col[n] = Paint(Color.white, dark); };
            box(new Vector3(0f, 0.22f, 0f), new Vector3(1.7f, 0.44f, 1.2f), 0.8f); box(new Vector3(0f, 1.05f, 0f), new Vector3(1.16f, 1.3f, 0.72f), 1f); box(new Vector3(0f, 1.82f, 0f), new Vector3(1.42f, 0.26f, 0.92f), 1f);
            // a jaguar's face: ears, brow, eyes, a broad muzzle with its fangs
            box(new Vector3(0f, 1.42f, -0.40f), new Vector3(0.94f, 0.14f, 0.16f), 1f); box(new Vector3(0f, 1.02f, -0.50f), new Vector3(0.62f, 0.34f, 0.34f), 1.05f); box(new Vector3(0f, 1.15f, -0.69f), new Vector3(0.24f, 0.11f, 0.06f), 0.25f); for (int s = -1; s <= 1; s += 2) { box(new Vector3(s * 0.48f, 2.08f, -0.18f), new Vector3(0.34f, 0.34f, 0.24f), 1f); box(new Vector3(s * 0.48f, 2.07f, -0.31f), new Vector3(0.18f, 0.18f, 0.03f), 0.3f); box(new Vector3(s * 0.20f, 0.74f, -0.60f), new Vector3(0.10f, 0.24f, 0.08f), 1.25f); }
            for (int s = -1; s <= 1; s += 2) { box(new Vector3(s * 0.28f, 1.22f, -0.37f), new Vector3(0.22f, 0.16f, 0.05f), 0.18f); box(new Vector3(s * 0.66f, 1.2f, -0.05f), new Vector3(0.2f, 0.5f, 0.5f), 0.9f); }
            box(new Vector3(0f, 0.80f, -0.38f), new Vector3(0.66f, 0.22f, 0.08f), 0.9f); box(new Vector3(0f, 0.80f, -0.43f), new Vector3(0.48f, 0.08f, 0.02f), 0.15f);
        }

        // ================================================================ how thick it grows (Kyle, 31 Dec: "the jungle needs more density")

        /// <summary>What fills the jungle in: a wall of undergrowth from where the fighting ground ends, rising away from us and leaning over the
        /// trail; thin crooked trees between the great ones; a roof of leaves; big leaves at both sides. Cards, so it costs few triangles.</summary>
        static void Thicket(System.Action<Kind, float, float, float, float, float> put, System.Func<float, float, float> roll, int detail)
        {
            // rows: depth, height least and most, half width, gap between, room left for the trail
            float[,] rows = { { 6.7f, 0.85f, 1.25f, 1.15f, 1.75f, 1.9f }, { 8.3f, 1.5f, 2.2f, 1.5f, 2.1f, 1.7f }, { 10.4f, 2.2f, 3.1f, 1.9f, 2.5f, 1.5f }, { 13.2f, 3.0f, 4.0f, 2.4f, 3.0f, 1.3f }, { 17.5f, 3.8f, 5.0f, 3.0f, 3.6f, 0f }, { 23f, 4.6f, 5.8f, 3.6f, 4.4f, 0f } };
            for (int r = 0; r < rows.GetLength(0); r++)
            {
                float half = 13f + rows[r, 0] * 0.95f, step = rows[r, 4] * (detail == 0 ? 1.3f : 1f); int n = 0;
                for (float s = -half; s <= half + 2f; s += step, n++)
                {
                    float d = rows[r, 0] + roll(-0.35f, 0.5f) * (1f + r * 0.4f), at = s + roll(-0.4f, 0.4f), w = rows[r, 3] * roll(0.85f, 1.15f), h = roll(rows[r, 1], rows[r, 2]);
                    float off = at - TrackAt(d); if (rows[r, 5] > 0f && Mathf.Abs(off) < rows[r, 5] + w * 0.55f) { if (Mathf.Abs(off) < rows[r, 5] * 0.6f) continue; at = TrackAt(d) + (off < 0f ? -1f : 1f) * (rows[r, 5] + w * 0.55f); }
                    var kind = (n + r) % 4 == 1 ? Kind.Ears : (n + r) % 4 == 3 && r > 0 ? Kind.Banana : Kind.Bank;
                    if (kind != Kind.Bank) { h *= 1.25f; w = h * 0.5f; }
                    d = Mathf.Max(d, 5.55f + w * 0.5f); put(kind, at, d, w, h, 0f);
                }
            }
            int thin = detail == 0 ? 5 : detail == 1 ? 10 : 15;
            for (int i = 0; i < thin; i++)
            {
                float s = Mathf.Lerp(-17f, 20f, (i + roll(0.1f, 0.9f)) / thin), d = roll(8f, 17f); if (Mathf.Abs(s - TrackAt(d)) < 1.6f) s += s < TrackAt(d) ? -1.8f : 1.8f;
                put(Kind.Sapling, s, d, roll(0.11f, 0.22f), 7f, 0f);
            }
            // the roof, three layers of it, a few holes for the sun
            float[,] roof = { { 7.8f, 4.0f, 2.3f, 2.9f }, { 11.5f, 3.6f, 2.7f, 3.2f }, { 17f, 3.3f, 3.3f, 4.2f } };
            for (int r = 0; r < 3; r++)
            {
                int n = 0; float half = 13f + roof[r, 0] * 0.9f;
                for (float s = -half; s <= half + 2f; s += roof[r, 3], n++) { if (n % 5 == 3 - r && r < 2) continue; put(Kind.Roof, s + roll(-0.5f, 0.5f), roof[r, 0] + roll(-0.5f, 0.5f), roof[r, 2] * roll(0.9f, 1.15f), 4.4f, roof[r, 1] + roll(-0.35f, 0.35f)); }
            }
            // at the sides and in the near corners, as if we were looking in from behind them
            float[,] sides = { { -12.6f, 1.5f, 3.0f }, { -13.2f, 3.9f, 3.3f }, { -12.0f, -1.6f, 2.4f }, { 14.4f, 1.9f, 3.0f }, { 14.9f, 4.2f, 3.3f }, { 13.9f, -1.2f, 2.4f } };
            for (int i = 0; i < sides.GetLength(0); i++) put(i % 2 == 0 ? Kind.Ears : Kind.Banana, sides[i, 0], sides[i, 1], sides[i, 2] * 0.5f, sides[i, 2], 0f);
            float[,] low = { { -9.0f, -6.4f }, { -7.2f, -6.9f }, { -10.2f, -5.7f }, { 5.6f, -6.9f }, { 7.1f, -6.7f }, { 8.7f, -6.3f }, { 10.0f, -5.7f } };
            for (int i = 0; i < low.GetLength(0); i++) put(i % 2 == 0 ? Kind.Ears : Kind.Banana, low[i, 0], low[i, 1], 0.95f, FrontHeight(low[i, 1]), 0f);
        }

        /// <summary>One clump from the painted sheet: 0 elephant ears, 1 banana, 2 the bank of undergrowth, 3 leaves hanging down.</summary>
        static void Clump(StageMesh.Builder b, int cell, Vector3 foot, float w, float h, Vector3 right, bool flip, Color tint, float low, float high)
        {
            int i = b.Count; Foliage(b, foot, w, h, right, flip, tint, low, high);
            float u0 = cell % 2 * 0.5f, v0 = cell / 2 * 0.5f; for (int k = 0; k < 4; k++) b.uv[i + k] = new Vector2(u0 + 0.004f + b.uv[i + k].x * 0.492f, v0 + 0.002f + b.uv[i + k].y * 0.494f);
        }

        /// <summary>How lit a clump is: dark and quiet right behind the fighters, sun further in, haze beyond.</summary>
        void Thick(StageMesh.Builder b, Item i, Vector3 at, Vector3 right)
        {
            float a = Hash(i.seed * 2.9f); bool flip = i.seed % 2 == 0; int cell = i.kind == Kind.Ears ? 0 : i.kind == Kind.Banana ? 1 : i.kind == Kind.Bank ? 2 : 3;
            var c = Color.Lerp(new Color(0.66f, 0.84f, 0.66f), new Color(1f, 0.96f, 0.62f), a * Mathf.Clamp01((i.depth - 7.5f) / 5f)); c = Color.Lerp(c, new Color(0.80f, 0.92f, 0.86f), Mathf.Clamp01((i.depth - 14f) / 10f));
            float sun = Mathf.Lerp(0.52f, 1f, Mathf.Clamp01((i.depth - 6f) / 4f)) * (0.85f + 0.3f * a), foot = 0.14f;
            if (i.kind != Kind.Bank && i.seed % 7 == 3 && i.depth > 7f) c = i.seed % 2 == 0 ? new Color(1f, 0.56f, 0.50f) : new Color(1f, 0.86f, 0.40f);      // a few red and yellow ones
            if (i.depth < -4f) { c = new Color(0.44f, 0.56f, 0.44f); sun = look.hour == StageHour.Day ? 0.62f : 0.8f; }
            else if (i.depth < 5.5f) { c = new Color(0.50f, 0.62f, 0.50f); sun = 0.7f; }
            if (i.kind == Kind.Roof) { c = new Color(0.62f, 0.74f, 0.54f); foot = i.depth > 14f ? 0.95f : 0.66f; sun = 0.22f; c *= i.depth > 14f ? 1f : 0.9f; }      // lit from below the crown, dark above
            else c *= Mathf.Lerp(0.72f, 1f, Mathf.Clamp01((i.depth - 6f) / 3f));
            Clump(b, cell, at - new Vector3(0f, cell == 3 ? 0f : 0.06f, 0f), i.r * 2f, i.h, right, flip, c, foot, sun);
        }

        /// <summary>A thin tree reaching for the light, crooked.</summary>
        void Sapling(Near k, Item i)
        {
            const int N = 7; var p = new Vector3[N]; float lean = (Hash(i.seed * 3.7f) - 0.5f) * 4.6f, bow = (Hash(i.seed * 5.9f) - 0.5f) * 1.7f;
            for (int j = 0; j < N; j++) { float t = j / (N - 1f); p[j] = At(i.side, 0f, i.depth) + new Vector3(0f, i.h * t - 0.05f, 0f) + StageDraw.Right * (lean * t * t + bow * Mathf.Sin(t * 4.4f)); }
            var tone = i.seed % 3 == 0 ? new Color(0.62f, 0.76f, 0.52f) : new Color(0.80f, 0.78f, 0.68f);
            Limb(k[barkMat], p, t => i.r * (1f - 0.35f * t + 0.5f * Mathf.Exp(-t * 14f)), (a, t) => 1f, (a, t) => Paint(tone, Mathf.Lerp(0.85f, 0.34f, t)), 6, 1.4f);
            if (i.seed % 2 == 0 && jungle != null) { var at = p[2]; Clump(k[jungle], i.seed % 4 == 0 ? 0 : 1, at - Vector3.up * 0.2f, 1.1f, 1.1f, StageMesh.YawRight(at, RestCamera), i.seed % 4 == 0, new Color(0.74f, 0.86f, 0.60f), 0.4f, 0.9f); }
        }

        void Mushroom(Near k, Vector3 at, float r, Color cap)
        {
            var b = k[mossy]; int n = b.Count; b.Frustum(at, r * 0.28f, r * 0.20f, r * 1.3f, 5, 1f, false, Quaternion.identity); for (; n < b.Count; n++) b.col[n] = new Color(1f, 0.94f, 0.80f, 0.8f);
            var top = at + Vector3.up * (r * 1.2f); n = b.Count; int from = n; Stone(b, top, r, r * 0.8f, 3); for (; n < b.Count; n++) b.col[n] = cap; Round(b, from, top);
        }

        /// <summary>The Plume King's nest: a hill of stolen feathers, hats and festival cloth (the Festival of Dawnfeather).</summary>
        void PlumeNest(Near k, Transform root)
        {
            const float mid = 1.2f; var twig = new Color(0.62f, 0.50f, 0.34f, 1f); var plume = LeafMat(null, Color.white, canopy); k.flat.Add(plume); var f = k[plume];
            var kinds = new[] { new Color(0.10f, 0.58f, 0.42f), new Color(0.90f, 0.24f, 0.20f), new Color(0.98f, 0.72f, 0.20f), new Color(0.12f, 0.52f, 0.72f), new Color(0.96f, 0.90f, 0.78f), new Color(0.94f, 0.46f, 0.22f), new Color(0.52f, 0.28f, 0.62f) };
            // three heaps run together, every one of them shaggy with feathers
            float[,] heap = { { mid, 9.6f, 3.0f, 3.3f }, { mid - 3.7f, 8.9f, 2.4f, 2.0f }, { mid + 3.9f, 8.9f, 2.5f, 2.2f }, { mid - 0.3f, 8.3f, 2.0f, 1.3f } };
            for (int q = 0; q < 4; q++)
            {
                float s = heap[q, 0], d = heap[q, 1], r = heap[q, 2], h = heap[q, 3]; int n = k[barkMat].Count; Stone(k[barkMat], At(s, -0.2f, d), r * 0.60f, h * 0.84f, q + 3); for (; n < k[barkMat].Count; n++) k[barkMat].col[n] = twig; int rows = detail == 0 ? 6 : 9;
                for (int j = 0; j < rows; j++)
                {
                    float u = (j + 0.7f) / rows, y = h * u, w = r * 0.86f * Mathf.Sqrt(1f - u * u * 0.94f); int per = Mathf.RoundToInt((detail == 0 ? 18f : 27f) * w / r);
                    for (int i = 0; i < per; i++)
                    {
                        int seed = q * 977 + j * 53 + i; float a = (i + 0.6f * Hash(seed * 1.3f)) * 2f * Mathf.PI / per; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); if (Vector3.Dot(o, StageDraw.Away) > 0.35f) continue;
                        var c = kinds[(int)(Hash(seed * 2.7f) * 6.99f)]; var c2 = kinds[(int)(Hash(seed * 4.9f) * 6.99f)]; float l = 0.75f + 0.55f * Hash(seed * 3.3f); bool eye = seed % 4 == 0;
                        Blade(f, At(s, y, d) + o * (w * 0.92f), o * (0.75f + 0.5f * Hash(seed)) - Vector3.up * (0.55f - 0.5f * u + 0.5f * Hash(seed * 7.7f)), -Vector3.up * 0.25f, l, 0.17f, t => t < 0.15f ? 0.3f : 1.05f * (1f - 0.88f * t * t * t), detail == 0 ? 2 : 3, o + Vector3.up, 0.25f, t => { var v = (eye && t > 0.6f ? c2 : c) * Mathf.Lerp(0.42f, 1.12f, t); v.a = Mathf.Lerp(0.4f, 1f, t); return v; }, true);
                    }
                }
            }
            // a crown of long plumes, and what else was taken: cloth, beads, gold
            for (int i = 0; i < 15; i++) { float a = (i - 7) * 0.16f; var c = kinds[i % 3 == 0 ? 2 : i % 3 == 1 ? 0 : 1]; Blade(f, At(mid, 2.8f, 9.2f), StageDraw.Right * Mathf.Sin(a) + Vector3.up * Mathf.Cos(a), StageDraw.Right * (0.25f * Mathf.Sin(a)), 1.9f - 0.3f * Mathf.Abs(a), 0.16f, t => 0.35f + 0.8f * Mathf.Sin(Mathf.PI * t * 0.95f), 4, -StageDraw.Away, 0.2f, t => { var v = (t > 0.72f ? kinds[i % 2 == 0 ? 3 : 4] : c) * Mathf.Lerp(0.6f, 1.15f, t); v.a = 1f; return v; }, true); }
            Put(k, Goods.Blankets, mid - 5.9f, 0f, 6.5f, 1.3f); Put(k, HighArt.Gold, mid - 2.9f, 0f, 6.1f, 0.95f); Put(k, Goods.Strings, mid + 2.2f, 0f, 6.1f, 1.0f); Put(k, HighArt.Gold, mid + 5.2f, 0f, 6.2f, 1.0f, true); Put(k, HighArt.Blankets, mid + 6.9f, 0f, 6.7f, 1.5f); Put(k, Goods.Flowers, mid - 1.0f, 0f, 6.1f, 0.9f); Darken(mid, 6.9f, 6f, 1.2f, 0.5f);
            // feathers fallen all over the clearing
            var b = new StageMesh.Builder(); var tone = new[] { new Color(0.95f, 0.45f, 0.20f), new Color(0.15f, 0.65f, 0.60f), new Color(0.98f, 0.80f, 0.30f), new Color(0.96f, 0.92f, 0.82f), new Color(0.80f, 0.20f, 0.25f) };
            for (int i = 0; i < (detail == 0 ? 30 : 60); i++) { float s = -12f + 26f * Hash(i * 1.7f + 2f), d = -4f + 10f * Hash(i * 2.9f + 5f), a = 6.28f * Hash(i * 4.1f), l = 0.20f + 0.16f * Hash(i * 5.3f); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * l; var r = new Vector3(o.z, 0f, -o.x) * 0.24f; var c = At(s, 0.04f, d); b.color = tone[i % 5] * Bright; b.Quad(c - o, c - r, c + o, c + r, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f); }
            Piece("Feathers", b.ToMesh("Feathers"), Unlit(Texture2D.whiteTexture, Color.white, 2460), root, false);
        }

        void FreshScenery(Transform root)
        {
            var k = new Near(); Material leaves; FreshSurfaces(k, out leaves); leafy = leaves; FreshGround(k);
            var swaying = new[] { new StageMesh.Builder(), new StageMesh.Builder(), new StageMesh.Builder() };
            foreach (var i in Layout(false, detail))
            {
                var at = At(i.side, i.y, i.depth); var right = StageMesh.YawRight(at, RestCamera); bool flip = i.seed % 2 == 0; var green = Green(i);
                switch (i.kind)
                {
                    case Kind.Trunk: FreshTrunk(k, i); break;
                    case Kind.Palm: if (!Nature(k, flip ? "ExoticPalmYoung" : "ExoticPalmDefalt", at, i.turn, i.h)) Foliage(k[leaves], at, i.r * 2f, i.h, right, flip, green, 0.5f, 1f); break;
                    case Kind.Tree: if (!Nature(k, flip ? "CommonTree_5" : "CommonTree_3", at, i.turn, i.h)) Foliage(k[leaves], at, i.r * 2f, i.h, right, flip, green, 0.5f, 1f); break;
                    case Kind.Bush: if (!Nature(k, "Bush_Common_Flowers", at, i.turn, i.h, i.r * 2f, false)) Foliage(k[leaves], at, i.r * 2f, i.h, right, flip, green, 0.5f, 1f); break;
                    case Kind.BigPlant: if (!Nature(k, "Plant_1_Big", at, i.turn, i.h, i.r * 2f, false)) Foliage(k[leaves], at, i.r * 2f, i.h, right, flip, green, 0.5f, 1f); break;
                    case Kind.Fern: if (!Nature(k, "Fern_1", at, i.turn, i.h, i.r * 2f, false)) Foliage(k[leaves], at, i.r * 2f, i.h, right, flip, green, 0.5f, 1f); break;
                    case Kind.Leaves:
                        Foliage(k[leaves], at, i.r * 2f, i.h, right, flip, green, 0.30f, 1f);
                        if (petals != null && i.depth < 14f && i.seed % 3 == 0)
                            for (int j = 0; j < 3; j++) Blossom(k, At(i.side + (Hash(i.seed + j * 3.1f) - 0.5f) * i.r * 1.3f, i.h * (0.35f + 0.4f * Hash(i.seed * 2f + j)), i.depth - 0.12f), 0.20f + 0.10f * Hash(i.seed + j), right, i.seed / 3 + (j == 2 ? 1 : 0));
                        break;
                    case Kind.Bank: case Kind.Ears: case Kind.Banana:
                        if (jungle == null) Foliage(k[leaves], at, i.r * 2f, i.h, right, flip, green, 0.30f, 1f);
                        else Thick(i.depth > 5.5f && i.depth < 9.4f && i.kind != Kind.Bank ? swaying[i.seed % 3] : k[jungle], i, at, right);
                        if (petals != null && i.kind == Kind.Bank && i.depth > 7f && i.depth < 12f && i.seed % 4 == 0)
                            for (int j = 0; j < 3; j++) Blossom(k, At(i.side + (Hash(i.seed + j * 3.1f) - 0.5f) * i.r * 1.2f, i.h * (0.45f + 0.3f * Hash(i.seed * 2f + j)), i.depth - 0.15f), 0.18f + 0.10f * Hash(i.seed + j), right, i.seed / 4);
                        break;
                    case Kind.Roof: if (jungle != null) Thick(k[jungle], i, at, right); break;
                    case Kind.Sapling: Sapling(k, i); break;
                    case Kind.Dark: Foliage(k[leaves], at - new Vector3(0f, 0.05f, 0f), i.r * 2.2f, i.h, right, flip, look.hour == StageHour.Day ? new Color(0.36f, 0.46f, 0.36f) : new Color(0.50f, 0.56f, 0.46f), 0.45f, 0.75f); break;
                    case Kind.Vine: Foliage(k[creeper], at, i.r * 2f, i.h, right, flip, new Color(0.66f, 0.80f, 0.50f), 0.9f, 0.4f); break;
                    case Kind.Bough: Foliage(k[leaves], at, i.r * 2.3f, i.h, right, flip, new Color(0.46f, 0.58f, 0.36f), 0.85f, 0.35f, true); break;
                    case Kind.Rock: { int n = k[mossy].Count; Stone(k[mossy], at, i.r, i.h, i.seed); for (; n < k[mossy].Count; n++) k[mossy].col[n] = new Color(0.94f, 1f, 0.90f, 1f); break; }
                    case Kind.Carved: Carved(k, i); break;
                    case Kind.Log:
                    {
                        var p = new Vector3[7]; for (int j = 0; j < 7; j++) { float t = j / 6f; p[j] = At(i.side - i.r + 2f * i.r * t, i.h * (0.46f - 0.08f * t), i.depth + 0.25f * Mathf.Sin(t * 3f)); }
                        Limb(k[barkMat], p, t => i.h * Mathf.Lerp(0.52f, 0.40f, t), (a, t) => 1f + 0.06f * Mathf.Sin(a * 3f + t * 9f), (a, t) => new Color(0.74f, 0.86f, 0.56f, 0.9f), 12, 1.6f);
                        for (int j = 0; j < 6; j++) { float t = 0.12f + 0.14f * j; var top = Vector3.Lerp(p[0], p[6], t) + Vector3.up * (i.h * 0.40f) - StageDraw.Away * (0.12f * (j % 2)); Mushroom(k, top, 0.09f + 0.06f * Hash(j * 3.3f), j % 3 == 1 ? new Color(0.98f, 0.86f, 0.62f, 1f) : new Color(0.95f, 0.40f, 0.20f, 1f)); }
                        // its broken end
                        int c = k[barkMat].Count; var e = p[0]; var ax = (p[0] - p[1]).normalized; var u = Vector3.Cross(ax, Vector3.up).normalized; var v = Vector3.Cross(ax, u); k[barkMat].v.Add(e - ax * 0.08f); k[barkMat].n.Add(ax); k[barkMat].uv.Add(Vector2.zero); k[barkMat].col.Add(new Color(0.9f, 0.7f, 0.46f, 0.45f));
                        for (int j = 0; j <= 12; j++) { float a = j * 2f * Mathf.PI / 12f; k[barkMat].v.Add(e + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * i.h * 0.52f); k[barkMat].n.Add(ax); k[barkMat].uv.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.2f); k[barkMat].col.Add(new Color(1f, 0.82f, 0.58f, 0.95f)); }
                        for (int j = 0; j < 12; j++) { bool way = Vector3.Dot(Vector3.Cross(k[barkMat].v[c + 1 + j] - k[barkMat].v[c], k[barkMat].v[c + 2 + j] - k[barkMat].v[c]), ax) > 0f; k[barkMat].t.Add(c); k[barkMat].t.Add(c + (way ? 1 : 2) + j); k[barkMat].t.Add(c + (way ? 2 : 1) + j); }
                        break;
                    }
                }
            }
            // creepers slung from tree to tree
            float[,] sling = { { -13.5f, 8.2f, -7.2f, 9.2f, 6.3f }, { -7.2f, 9.2f, -3.2f, 14.2f, 6.1f }, { 6.8f, 9.6f, 13.8f, 8.4f, 6.4f }, { 3.8f, 15.4f, 6.8f, 9.6f, 6.0f } };
            for (int i = 0; i < sling.GetLength(0); i++)
            {
                var p = new Vector3[13]; for (int j = 0; j < 13; j++) { float t = j / 12f; p[j] = At(Mathf.Lerp(sling[i, 0], sling[i, 2], t), sling[i, 4] - 1.5f * 4f * t * (1f - t), Mathf.Lerp(sling[i, 1], sling[i, 3], t) - 0.9f); }
                Limb(k[barkMat], p, t => 0.06f, (a, t) => 1f, (a, t) => new Color(0.56f, 0.74f, 0.42f, 0.55f), 5, 1f);
            }
            AddSavedProps(k, root, look.kind, detail);
            if ((look.dress & StageDress.Nest) != 0) PlumeNest(k, root);
            k.Emit(this, "JungleNear", root);
            for (int i = 0; i < swaying.Length; i++) if (swaying[i].Count > 0) sway.Add(Piece("SwayingLeaves", swaying[i].ToMesh("SwayingLeaves" + i), jungle != null ? jungle : leaves, root, false).transform);
        }

        // ================================================================ butterflies

        StageMesh.QuadBatch wingB;
        const int Wings = 5;

        void FreshEffects(Transform root)
        {
            if (detail == 0 || look.hour != StageHour.Day || look.mood != StageMood.Clear) return;
            wingB = Batch("Butterflies", Wings * 2, Unlit(SoftDotTexture(), Color.white, 2994), root);
        }

        void FreshTick(float time)
        {
            if (wingB == null) return;
            for (int i = 0; i < Wings; i++)
            {
                float a = time * 0.28f + i * 2.4f; var at = At(-9f + i * 4.9f + 2.2f * Mathf.Sin(a) + 0.5f * Mathf.Sin(a * 3.1f), 1.5f + 0.5f * Mathf.Sin(a * 2.3f + i) + 0.12f * Mathf.Sin(time * 5f + i), 6.6f + 0.9f * Mathf.Cos(a * 1.3f));
                float open = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(time * 7f + i * 1.9f)); var c = i % 3 == 1 ? new Color(1f, 0.66f, 0.18f) : new Color(0.24f, 0.62f, 1f);
                for (int s = 0; s < 2; s++) { var side = StageDraw.Right * (s == 0 ? 1f : -1f); wingB.SetLean(i * 2 + s, at + side * (0.11f * open), 0.24f * open, 0.26f, StageDraw.Right, side * 0.05f, c); }
            }
            wingB.Apply();
        }
    }
}
