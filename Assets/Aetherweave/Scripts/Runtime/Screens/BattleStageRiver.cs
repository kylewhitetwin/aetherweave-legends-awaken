using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The black river between two lands of the dead (Kemmet's Night of the Weighing, 27 Dec), in two looks. Plain: a flat stone
    /// landing among tall reeds on Kemmet's side; across the silent water the marigolds of the other side glow, and a road of
    /// petals climbs in curves into dark hills. StageDress.Marigold: on that road, between banks of flowers and low walls of
    /// volcanic stone with stepped frets, the river far below and Kemmet's shore a dark line beyond it.
    /// No stars and no moon: the flowers give the light, and a few small hearts drifting high up like fireflies. What lies across the
    /// water is unlit and painted far to near, so it looks the same on every quality. Egyptian shapes stand only on Kemmet's
    /// shore, Mesoamerican ones only on the marigold side. Other hours only lift or warm the dark a little.
    /// Layout decides where everything stands (tests check it), then Build puts it up, like the other places.
    /// </summary>
    public partial class RiverStage : StagePlace
    {
        enum Kind { Reeds, FrontReeds, Boat, Post, Lamp, Wall, WallEnd, Flowers, FrontFlowers }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y; public int seed; }

        StageChoice look;
        bool Road { get { return (look.dress & StageDress.Marigold) != 0; } }
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        const float Edge = 7.5f;                                  // our ground ends here
        const float Level = -0.55f, Far = 19.5f, Crest = 56f;       // plain: the water, the other bank, the top of its hills
        const float Deep = -3.8f, DeepNear = 25f, DeepFar = 48f;      // the road: the river far below, from here to there

        public static RiverStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new RiverStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(880);
            s.Air(root, quality);
            s.TakeSavedLight(look);
            var k = new Near(); if (StageShaders) s.Renew(k, quality);
            s.Water(root);
            if (s.Road) { s.Below(root); s.PetalFloor(k, root); } else { s.OtherSide(root); s.Landing(k); }
            s.Scenery(k, root); if (s.refit) { s.Dress(k); s.Peopled(k, root); }
            s.AddSavedProps(k, root, look.kind, quality);
            k.Emit(s, "RiverNear", root);
            s.Painted(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        Color dark, dusk;      // the dark overhead, and the faint glow where it meets the hills

        void Air(Transform root, int quality)
        {
            Grade = new RenderKit.Grade
            {
                exposure = 0.06f, contrast = 9f, saturation = 7f, temperature = 3f, tint = 2f,
                bloom = 0.95f, bloomThreshold = 0.9f, vignette = 0.32f,
                filter = new Color(1f, 0.98f, 0.98f),
                splitShadows = new Color(0.47f, 0.42f, 0.60f), splitHighlights = new Color(0.62f, 0.54f, 0.42f), splitBalance = -10f
            };
            // there is no sun here; the other hours are the same dark, a little lifted
            float lift = look.hour == StageHour.Day ? 1.45f : look.hour == StageHour.Night ? 1f : 1.2f;
            var warm = look.hour == StageHour.Dawn || look.hour == StageHour.Dusk ? new Color(1.10f, 0.98f, 0.92f) : Color.white;
            AmbientSky = new Color(0.40f, 0.37f, 0.55f) * lift * warm; AmbientEquator = new Color(0.46f, 0.36f, 0.42f) * lift * warm; AmbientGround = new Color(0.27f, 0.20f, 0.20f) * lift * warm;
            dark = new Color(0.030f, 0.022f, 0.055f) * lift; dusk = new Color(0.17f, 0.085f, 0.12f) * lift * warm; dark.a = dusk.a = 1f;
            FogColor = new Color(0.07f, 0.045f, 0.09f) * lift; FogColor.a = 1f; FogStart = 30f; FogEnd = 95f;
            moteTint = new Color(1f, 0.62f, 0.20f); moteFall = Road;                          // drifting petals on the road
            float power = Road ? 0.62f : 0.55f;
            if (look.mood == StageMood.Mist) { FogColor = Color.Lerp(FogColor, new Color(0.34f, 0.30f, 0.40f), 0.5f); FogStart = 20f; FogEnd = 60f; }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War) { FogColor = Color.Lerp(FogColor, new Color(0.30f, 0.17f, 0.13f), 0.5f); FogStart = 24f; FogEnd = 70f; moteFall = true; }
            ClearColor = dark;
            // the flowers' own light: from across the water, or from the banks on both sides of the road
            MakeSun(root, quality, new Color(1f, 0.72f, 0.44f), power, Road ? 48f : 30f, Road ? 70f : 196f, 0.35f);
        }

        // ================================================================ the river

        Material water;

        void Water(Transform root)
        {
            // perfectly black and still: no picture on it, only what it gives back
            water = Lit(null, new Color(0.012f, 0.011f, 0.018f), 0.92f, 0f);
            var b = new StageMesh.Builder();
            if (Road) StageDraw.Floor(b, -200f, 210f, 9f, DeepFar + 1f, Deep, 10f); else StageDraw.Floor(b, -130f, 140f, -14f, Far + 1f, Level, 10f);
            Piece("BlackWater", b.ToMesh("BlackWater"), water, root, false);
        }

        /// <summary>How high the other side lies: up from the water, hollow along the road, hills either side.</summary>
        static float Hill(float side, float depth)
        {
            float t = Mathf.Clamp01((depth - Far) / (Crest - Far)), off = Mathf.Clamp01(Mathf.Abs(side - RoadAt(depth)) / 16f);
            return Level + 0.02f + 2.3f * Mathf.Pow(t, 0.92f) + off * t * (0.2f + 1.7f * Mathf.PerlinNoise(side * 0.045f + 9f, 2.3f)) + 0.5f * off * Mathf.Sin(side * 0.21f + depth * 0.13f) * t;
        }

        /// <summary>Where the petal road runs at this depth: it swings wider the nearer it is.</summary>
        static float RoadAt(float depth) { float t = (depth - Far) / (Crest - Far); return -1.5f + 5f * t + 8.5f * (1f - 0.25f * t) * Mathf.Sin(t * 9.5f - 0.6f); }

        void OtherSide(Transform root)
        {
            var solid = new Vector2(0.5f, 0.5f); var b = new StageMesh.Builder();
            // the dark, with a breath of warmth low down
            b.ColoredQuad(At(-160f, -4f, 78f), At(-160f, 5f, 78f), At(170f, 5f, 78f), At(170f, -4f, 78f), dusk, dark, dark, dusk, solid);
            b.ColoredQuad(At(-160f, 5f, 78f), At(-160f, 60f, 78f), At(170f, 60f, 78f), At(170f, 5f, 78f), dark, dark, dark, dark, solid);
            // the hills, from the back to the front; warmer near the road and down by the flowers
            const int Rows = 12, Cols = 38;
            for (int r = Rows - 1; r >= 0; r--)
                for (int c = 0; c < Cols; c++)
                {
                    float d0 = Mathf.Lerp(Far, Crest, r / (float)Rows), d1 = Mathf.Lerp(Far, Crest, (r + 1) / (float)Rows), s0 = -58f + c * 3.2f, s1 = s0 + 3.2f;
                    b.ColoredQuad(At(s0, Hill(s0, d0), d0), At(s0, Hill(s0, d1), d1), At(s1, Hill(s1, d1), d1), At(s1, Hill(s1, d0), d0), Ground(s0, d0), Ground(s0, d1), Ground(s1, d1), Ground(s1, d0), solid);
                }
            Piece("OtherSide", b.ToMesh("OtherSide"), Unlit(SoftDotTexture(), Color.white, 1800), root, false);

            // the road: petals so thick they shine
            var p = new StageMesh.Builder(); const int N = 46;
            for (int i = N - 1; i >= 0; i--)
            {
                float d0 = Mathf.Lerp(Far + 0.1f, Crest, i / (float)N), d1 = Mathf.Lerp(Far + 0.1f, Crest, (i + 1) / (float)N), w0 = 2.5f - 0.5f * i / N, w1 = 2.5f - 0.5f * (i + 1) / N, a0 = RoadAt(d0), a1 = RoadAt(d1);
                Color c0 = RoadTint(d0), c1 = RoadTint(d1);
                for (int h = 0; h < 2; h++)
                {
                    // full in the middle, thinning to its sides
                    float x = h == 0 ? -1f : 1f; Color e0 = c0, e1 = c1; e0.a = e1.a = 0.25f; int n = p.Count;
                    Vector3 m0 = At(a0, Hill(a0, d0) + 0.05f, d0), m1 = At(a1, Hill(a1, d1) + 0.05f, d1), o0 = At(a0 + x * w0, Hill(a0, d0) + 0.05f, d0), o1 = At(a1 + x * w1, Hill(a1, d1) + 0.05f, d1);
                    Vector2 um0 = new Vector2(0f, d0 / 3f), um1 = new Vector2(0f, d1 / 3f), uo0 = new Vector2(x * w0 / 3f, d0 / 3f), uo1 = new Vector2(x * w1 / 3f, d1 / 3f);
                    p.Quad(m0, m1, o1, o0, um0, um1, uo1, uo0); p.col[n] = c0; p.col[n + 1] = c1; p.col[n + 2] = e1; p.col[n + 3] = e0;
                }
            }
            Piece("PetalRoad", p.ToMesh("PetalRoad"), Unlit(NetherArt.Petals(), new Color(1.5f, 1.4f, 1.2f, 1f), 1802), root, false);

            // the flowers: beds all along the water, then thinner up the slope, always thick beside the road
            var f = new StageMesh.Builder(); int rows = detail == 0 ? 11 : 19;
            for (int r = rows - 1; r >= 0; r--)
            {
                float t = r / (float)(rows - 1), depth = Far + 0.25f + 31f * Mathf.Pow(t, 1.35f), step = 1.25f + 0.75f * t;
                for (float s = -30f - 22f * t; s < 32f + 24f * t; s += step)
                {
                    float side = s + Roll(-0.7f, 0.7f), d = depth + Roll(-0.35f, 0.35f), away = Mathf.Abs(side - RoadAt(d)); if (away < 3.7f - 0.6f * t || Mathf.Abs(side - RoadAt(d + 1.8f)) < 3.1f) continue;
                    float thick = r < 4 ? 1f : Mathf.Clamp01(1.45f - away / 13f) * (1f - 0.30f * t) + 0.10f; if (Roll(0f, 1f) > thick) continue;
                    float w = Roll(1.7f, 2.4f) * (1f + 0.25f * t), glow = (1f - 0.50f * t) * Mathf.Clamp01(1.2f - away / 42f) * Roll(0.85f, 1.05f);
                    Bed(f, At(side, Hill(side, d) - 0.08f, d), w, w * 0.52f, new Color(glow, glow * 0.92f, glow * 0.86f, 1f), r * 31 + (int)(s * 7f));
                }
            }
            Piece("FarFlowers", f.ToMesh("FarFlowers"), Unlit(NetherArt.Flowers(), new Color(1.25f, 1.15f, 1.05f, 1f), 2460), root, false);

            // their light over them, and all of it lying on the water toward us
            var g = new StageMesh.Builder();
            for (int i = 0; i < 9; i++) { float s = -26f + i * 6.8f; StageDraw.Panel(g, s, Level - 1.4f, Far + 1.5f, 17f, 5.2f, Vector2.zero, Vector2.one, new Color(1f, 0.46f, 0.12f, 0.20f)); }
            for (float d = Far + 8f; d < Crest; d += 6f) StageDraw.Panel(g, RoadAt(d), Hill(RoadAt(d), d) - 1.6f, d, 9f, 3.4f, Vector2.zero, Vector2.one, new Color(1f, 0.50f, 0.14f, 0.17f));
            float y = Level + 0.03f;
            Color near = new Color(1f, 0.44f, 0.10f, 0f), far = new Color(1f, 0.50f, 0.14f, 0.50f), half = new Color(1f, 0.45f, 0.10f, 0.13f);
            g.ColoredQuad(At(-60f, y, Far - 3.2f), At(-60f, y, Far + 0.2f), At(66f, y, Far + 0.2f), At(66f, y, Far - 3.2f), half, far, far, half, solid);
            g.ColoredQuad(At(-60f, y, Far - 9f), At(-60f, y, Far - 3.2f), At(66f, y, Far - 3.2f), At(66f, y, Far - 9f), near, half, half, near, solid);
            for (int i = 0; i < (detail == 0 ? 12 : 26); i++) StageDraw.Lie(g, Roll(-28f, 30f), y + 0.01f, Far - Roll(1.6f, 4.6f), Roll(0.7f, 1.8f), Roll(3f, 6f), new Color(1f, 0.55f, 0.18f, Roll(0.12f, 0.30f)));
            Piece("FlowerLight", g.ToMesh("FlowerLight"), Unlit(SoftDotTexture(), Color.white, 2461), root, false);
        }

        /// <summary>The dark ground across the water, warmed by whatever flowers grow near.</summary>
        Color Ground(float side, float depth)
        {
            float t = Mathf.Clamp01((depth - Far) / (Crest - Far)), road = Mathf.Clamp01(1f - Mathf.Abs(side - RoadAt(depth)) / 9f), low = Mathf.Clamp01(1f - t * 2.6f) * Mathf.Clamp01(1.3f - Mathf.Abs(side) / 45f);
            var c = Color.Lerp(new Color(0.055f, 0.036f, 0.060f), dark, 0.35f * t);
            c = Color.Lerp(c, new Color(0.40f, 0.15f, 0.055f), 0.55f * Mathf.Max(road * road * (1f - 0.4f * t), low)); c = Color.Lerp(c, new Color(0.86f, 0.36f, 0.08f), 0.75f * Mathf.Clamp01(road * 9f - 7f)); c.a = 1f;
            return c;
        }
        static Color RoadTint(float depth) { float t = Mathf.Clamp01((depth - Far) / (Crest - Far)); return new Color(1f - 0.30f * t, 0.94f - 0.34f * t, 0.86f - 0.30f * t, 1f); }

        /// <summary>One bed of marigolds, standing toward us.</summary>
        static void Bed(StageMesh.Builder b, Vector3 foot, float w, float h, Color c, int seed)
        {
            int n = b.Count; bool flip = (seed & 1) == 0;
            b.Card(foot, w, h, StageMesh.YawRight(foot, RestCamera), new Vector2(flip ? 1f : 0f, 0f), new Vector2(flip ? 0f : 1f, 1f));
            for (int i = 0; i < 4; i++) b.col[n + i] = c;
        }

        // ================================================================ the landing

        void Landing(Near k)
        {
            // long flat slabs, laid close, worn smooth
            var slab = Plainly(CityTex.Load("plaster_wall") != null ? CityTex.Load("plaster_wall") : ProtoTextures.Rock(), new Color(0.40f, 0.40f, 0.52f), 0.35f);
            var gap = Plainly(null, new Color(0.05f, 0.045f, 0.06f), 0.2f); k.flat.Add(slab); k.flat.Add(gap);
            if (refit) { Slabs(k, slab, gap); return; }
            StageDraw.Floor(k[gap], -40f, 46f, -14f, Edge, -0.05f, 4f);
            StageDraw.Block(k[gap], 3f, -1.6f, Edge - 0.2f, 86f, 1.54f, 0.4f, 2f);
            for (int r = 0; r < 9; r++)
                for (float s = -30f + (r % 2) * 1.9f; s < 34f; s += 3.9f)
                {
                    float d = -9.4f + r * 1.9f, e = r * 13f + s, w = 3.84f, deep = 1.84f; if (d + deep * 0.5f > Edge + 0.1f) continue;
                    k[slab].Box(At(s, -0.055f - 0.012f * Hash(e), d), new Vector3(w, 0.1f, deep), Quaternion.Euler(0f, 30f + 0.3f * (Hash(e + 2f) - 0.5f), 0f), 3.4f);
                }
        }

        // ================================================================ on the petal road

        void PetalFloor(Near k, Transform root)
        {
            var earth = Plainly(ProtoTextures.Dirt(), new Color(0.30f, 0.22f, 0.24f), 0.05f); k.flat.Add(earth);
            StageDraw.Floor(k[earth], -60f, 70f, -14f, Edge, 0f, 3.4f);
            // petals over it: thick down the middle of the road, thin toward the banks. A grid, so each corner has its own share
            var b = new StageMesh.Builder(); const int Nx = 26, Nz = 12;
            System.Func<int, int, Vector3> at = (i, j) => At(-20f + i * 1.66f, 0.012f, -7.6f + j * 1.26f);
            System.Func<int, int, Color> tint = (i, j) =>
            {
                float s = -20f + i * 1.66f - 1f, d = -7.6f + j * 1.26f, a = Mathf.Clamp01(1.35f - Mathf.Abs(s) / 13.5f) * (0.62f + 0.38f * Mathf.PerlinNoise(i * 0.45f, j * 0.55f));
                // a clearer, paler patch where they fight, so everyone stands out
                float l = 0.80f + 0.12f * Mathf.PerlinNoise(i * 0.3f + 7f, j * 0.4f); return new Color(l, l * 0.90f, l * 0.84f, Mathf.Clamp01(a * (d < 5.5f ? 0.92f : 0.75f)));
            };
            for (int i = 0; i < Nx; i++)
                for (int j = 0; j < Nz; j++)
                {
                    Vector3 p0 = at(i, j), p1 = at(i, j + 1), p2 = at(i + 1, j + 1), p3 = at(i + 1, j); int n = b.Count;
                    b.Quad(p0, p1, p2, p3, new Vector2(i * 0.62f, j * 0.47f), new Vector2(i * 0.62f, (j + 1) * 0.47f), new Vector2((i + 1) * 0.62f, (j + 1) * 0.47f), new Vector2((i + 1) * 0.62f, j * 0.47f));
                    b.col[n] = tint(i, j); b.col[n + 1] = tint(i, j + 1); b.col[n + 2] = tint(i + 1, j + 1); b.col[n + 3] = tint(i + 1, j);
                }
            Piece("Petals", b.ToMesh("Petals"), Unlit(NetherArt.Petals(), Color.white, 2001), root, false);
        }

        /// <summary>How far down the hillside lies behind the walls.</summary>
        static float Fall(float depth) { float t = Mathf.Clamp01((depth - Edge) / (DeepNear - Edge)); return Mathf.Lerp(-0.25f, Deep, t); }
        static float DownRoad(float depth) { return 1f + 6f * Mathf.Sin((depth - Edge) * 0.24f); }

        /// <summary>From the road: the slope we came up, the river, Kemmet's shore as a dark line with its few lamps.</summary>
        void Below(Transform root)
        {
            var bank = new Color(0.050f, 0.036f, 0.070f, 1f); var shape = new Color(0.030f, 0.022f, 0.048f, 1f); var haze = Color.Lerp(dusk, new Color(0.26f, 0.15f, 0.27f), 0.55f); haze.a = 1f;
            var solid = new Vector2(0.5f, 0.5f); var b = new StageMesh.Builder();
            b.ColoredQuad(At(-220f, Deep - 6f, 118f), At(-220f, 3f, 118f), At(230f, 3f, 118f), At(230f, Deep - 6f, 118f), haze, dark, dark, haze, solid);
            b.ColoredQuad(At(-220f, 3f, 118f), At(-220f, 70f, 118f), At(230f, 70f, 118f), At(230f, 3f, 118f), dark, dark, dark, dark, solid);
            // the far shore: a low black bank, two stone gateways with sloping sides, a pair of needles, palms' worth of reeds
            b.ColoredQuad(At(-200f, Deep, DeepFar), At(-200f, Deep + 0.5f, 112f), At(210f, Deep + 0.5f, 112f), At(210f, Deep, DeepFar), bank, haze, haze, bank, solid);
            float[,] gates = { { -17f, 52f, 4.6f }, { 23f, 54f, 5.2f } };
            for (int i = 0; i < 2; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float g = gates[i, 0], d = gates[i, 1], h = gates[i, 2], x0 = g + s * h * 0.16f, x1 = g + s * h * 0.78f;
                    b.ColoredQuad(At(Mathf.Min(x0, x1), Deep, d), At(Mathf.Min(x0, x1) + h * (s < 0 ? 0.10f : 0.03f), Deep + h, d), At(Mathf.Max(x0, x1) - h * (s < 0 ? 0.03f : 0.10f), Deep + h, d), At(Mathf.Max(x0, x1), Deep, d), shape, shape, shape, shape, solid);
                    float n = g + s * h * 1.2f; b.ColoredQuad(At(n - 0.35f, Deep, d - 2f), At(n - 0.16f, Deep + h * 1.1f, d - 2f), At(n + 0.16f, Deep + h * 1.1f, d - 2f), At(n + 0.35f, Deep, d - 2f), shape, shape, shape, shape, solid);
                }
            Piece("KemmetsShore", b.ToMesh("KemmetsShore"), Unlit(SoftDotTexture(), Color.white, 1800), root, false);

            // the hillside with the road going down it, and flowers over it
            var hill = new StageMesh.Builder(); var glow = new Color(0.36f, 0.13f, 0.05f, 1f); var earth = new Color(0.060f, 0.038f, 0.055f, 1f);
            for (int r = 7; r >= 0; r--)
                for (int c = 0; c < 26; c++)
                {
                    float d0 = Mathf.Lerp(Edge, DeepNear, r / 8f), d1 = Mathf.Lerp(Edge, DeepNear, (r + 1) / 8f), s0 = -46f + c * 3.8f, s1 = s0 + 3.8f;
                    System.Func<float, float, Color> tone = (s, d) => Color.Lerp(earth, glow, 0.75f * Mathf.Clamp01(1f - Mathf.Abs(s - DownRoad(d)) / 11f) + 0.12f);
                    hill.ColoredQuad(At(s0, Fall(d0), d0), At(s0, Fall(d1), d1), At(s1, Fall(d1), d1), At(s1, Fall(d0), d0), tone(s0, d0), tone(s0, d1), tone(s1, d1), tone(s1, d0), solid);
                }
            // light on the river: the banks' orange at its near edge, and the lamps of the other side
            float y = Deep + 0.05f; Color o = new Color(1f, 0.45f, 0.12f, 0.42f), z = new Color(1f, 0.42f, 0.10f, 0f);
            hill.ColoredQuad(At(-90f, y, DeepNear), At(-90f, y, DeepNear + 15f), At(100f, y, DeepNear + 15f), At(100f, y, DeepNear), o, z, z, o, solid);
            for (int i = 0; i < 9; i++)
            {
                float s = -34f + i * 9f + 3f * Hash(i * 1.9f), d = DeepFar + 2f + 9f * Hash(i * 3.3f);
                StageDraw.Panel(hill, s, Deep + 0.1f, d, 1.7f, 1.7f, Vector2.zero, Vector2.one, new Color(1f, 0.72f, 0.36f, 0.85f)); StageDraw.Lie(hill, s * 0.97f, y, DeepFar - 5f, 0.9f, 9f, new Color(1f, 0.62f, 0.28f, 0.30f));
            }
            Piece("Hillside", hill.ToMesh("Hillside"), Unlit(SoftDotTexture(), Color.white, 2001), root, false);
            var p = new StageMesh.Builder();
            for (int i = 13; i >= 0; i--)
            {
                float d0 = Mathf.Lerp(Edge, DeepNear, i / 14f), d1 = Mathf.Lerp(Edge, DeepNear, (i + 1) / 14f), a0 = DownRoad(d0), a1 = DownRoad(d1); int n = p.Count; const float W = 2.1f;
                p.Quad(At(a0 - W, Fall(d0) + 0.06f, d0), At(a1 - W, Fall(d1) + 0.06f, d1), At(a1 + W, Fall(d1) + 0.06f, d1), At(a0 + W, Fall(d0) + 0.06f, d0), new Vector2(0f, d0 / 3f), new Vector2(0f, d1 / 3f), new Vector2(1.4f, d1 / 3f), new Vector2(1.4f, d0 / 3f));
                for (int j = 0; j < 4; j++) p.col[n + j] = new Color(1f, 0.90f, 0.80f, 1f);
            }
            Piece("RoadDown", p.ToMesh("RoadDown"), Unlit(NetherArt.Petals(), new Color(1.2f, 1.1f, 1f, 1f), 2002), root, false);
        }

        // ================================================================ where everything stands

        /// <summary>The props of one of the two looks, for the tests: everything that stands up from the floor.</summary>
        public static List<Prop> Props(bool road, int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(road, detail)) l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        static List<Item> Layout(bool road, int detail)
        {
            var l = new List<Item>(); var rnd = new System.Random(road ? 91 : 90);
            System.Func<float, float, float> roll = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            System.Action<Kind, float, float, float, float, float> put = (what, side, depth, r, h, y) => l.Add(new Item { kind = what, side = side, depth = depth, r = r, h = h, y = y, seed = l.Count });
            if (road)
            {
                // low walls behind, open where the road goes down; each ends in a stepped block
                float[,] runs = { { -24f, -3.6f }, { 5.6f, 28f } };
                for (int i = 0; i < 2; i++) { float len = (runs[i, 1] - runs[i, 0]) / 8f; for (int j = 0; j < 8; j++) put(Kind.Wall, runs[i, 0] + (j + 0.5f) * len, 7f, len * 0.5f, 0.86f, 0f); put(Kind.WallEnd, i == 0 ? runs[0, 1] + 0.45f : runs[1, 0] - 0.45f, 7f, 0.55f, 1.5f, 0f); }
                // flowers along the walls' feet, heaped at both sides, low ones in the near corners
                for (float s = -15f; s < 18f; s += 1.35f) if (s < -4.6f || s > 6.4f) put(Kind.Flowers, s + roll(-0.2f, 0.2f), 6.45f, 0.85f, roll(0.62f, 0.86f), -0.05f);
                int deep = detail == 0 ? 5 : 8;
                for (int i = 0; i < deep; i++)
                    for (int e = 0; e < 2; e++)
                    {
                        float d = 6f - i * 10f / deep;
                        put(Kind.Flowers, e == 0 ? -11.9f - roll(0f, 0.5f) : 13.9f + roll(0f, 0.5f), d, 1.1f, roll(0.95f, 1.2f), -0.05f); put(Kind.Flowers, e == 0 ? -13.9f - roll(0f, 0.6f) : 15.9f + roll(0f, 0.6f), d + 0.3f, 1.35f, roll(1.3f, 1.7f), 0f);
                    }
                float[,] low = { { -9.6f, -5.8f }, { -8f, -6.5f }, { 7f, -6.7f }, { 8.6f, -6.3f }, { 10f, -5.7f } };
                for (int i = 0; i < low.GetLength(0); i++) put(Kind.FrontFlowers, low[i, 0], low[i, 1], 1f, FrontHeight(low[i, 1]) * 0.86f, 0f);
                return l;
            }
            // tall reeds on both sides and a few at the edge; the middle stays open to the water
            int n = detail == 0 ? 16 : 30;
            for (int i = 0; i < n; i++)
            {
                bool left = i % 2 == 0; float t = i / (float)n, side = left ? -8.6f - 11f * t - roll(0f, 0.9f) : 10.6f + 11f * t + roll(0f, 0.9f);
                put(Kind.Reeds, side, roll(6.5f, 8.2f), 0.7f, roll(1.9f, 3.2f), -0.25f);
            }
            for (int i = 0; i < 5; i++) put(Kind.Reeds, i < 3 ? -6.6f + i * 0.9f : 6.6f + (i - 3) * 1.1f, 7.9f, 0.45f, roll(1.0f, 1.5f), -0.5f);
            float[,] near = { { -9.7f, -5.7f }, { -8.3f, -6.3f }, { 6.8f, -6.6f }, { 8.3f, -6.2f }, { 9.8f, -5.6f } };
            for (int i = 0; i < near.GetLength(0); i++) put(Kind.FrontReeds, near[i, 0], near[i, 1], 0.7f, FrontHeight(near[i, 1]) * 0.92f, 0f);
            put(Kind.Boat, 3.6f, 9.3f, 3.1f, 1.3f, Level);
            // two mooring stones like closed lotus buds, a clay lamp beside each
            put(Kind.Post, -3.4f, 6.9f, 0.34f, 1.5f, 0f); put(Kind.Post, 7.6f, 6.9f, 0.34f, 1.5f, 0f);
            put(Kind.Lamp, -2.5f, 6.7f, 0.17f, 0.2f, 0f); put(Kind.Lamp, 6.7f, 6.7f, 0.17f, 0.2f, 0f); put(Kind.Lamp, 1.8f, 7f, 0.17f, 0.2f, 0f);
            return l;
        }

        // ================================================================ putting it up

        readonly List<Vector3> warm = new List<Vector3>();       // lamplight on the floor: side, depth, size

        void Scenery(Near k, Transform root)
        {
            Material stone = Plainly(ProtoTextures.Rock(), new Color(0.27f, 0.25f, 0.34f), 0.22f), clay = null, gold = null, reeds = null, shade = null, straw = null, fret = null, volcanic = null;
            k.flat.Add(stone); var beds = new StageMesh.Builder();
            if (Road)      // down the hillside, thick along the road, before the nearer ones
                for (int r = 8; r >= 0; r--)
                    for (float s = -24f - r; s < 27f + r; s += 1.7f)
                    {
                        float d = 9.2f + r * 1.85f, side = s + Roll(-0.4f, 0.4f), away = Mathf.Abs(side - DownRoad(d)); if (away < 3.1f || Roll(0f, 1f) > 1.3f - away / 17f) continue;
                        float g = Roll(0.80f, 1f) * (1f - 0.02f * r); Bed(beds, At(side, Fall(d) - 0.1f, d), Roll(1.7f, 2.3f), Roll(0.8f, 1.05f), new Color(g, g * 0.93f, g * 0.88f, 1f), r * 31 + (int)(s * 7f));
                    }
            var list = Layout(Road, detail); list.Sort((a, b) => b.depth.CompareTo(a.depth));      // the flowers are drawn far to near
            foreach (var i in list)
            {
                var at = At(i.side, i.y, i.depth); var right = StageMesh.YawRight(at, RestCamera); bool flip = i.seed % 2 == 0; Vector2 u0 = new Vector2(flip ? 1f : 0f, 0f), u1 = new Vector2(flip ? 0f : 1f, 1f);
                switch (i.kind)
                {
                    case Kind.Reeds: case Kind.FrontReeds:
                    {
                        if (refit) { bool front = i.kind == Kind.FrontReeds; Reeds(k[sprung], at, i.h, front ? 0.55f : 0.62f, detail == 0 ? 8 : 13, i.seed, front ? new Color(0.08f, 0.10f, 0.13f) : new Color(0.20f, 0.22f, 0.20f), front ? new Color(0.24f, 0.24f, 0.28f) : new Color(0.66f, 0.60f, 0.40f)); break; }
                        if (reeds == null)
                        {
                            var t = Resources.Load<Texture2D>("Farm/grow_tule_3"); var pic = t != null ? t : CityTex.Frond();
                            reeds = Lit(pic, new Color(0.62f, 0.72f, 0.70f), 0.05f); shade = Lit(pic, new Color(0.30f, 0.34f, 0.42f), 0.05f); if (t != null) t.wrapMode = TextureWrapMode.Clamp;
                            AlphaCut(reeds, 0.45f); AlphaCut(shade, 0.45f); k.flat.Add(reeds); k.flat.Add(shade);
                        }
                        k[i.kind == Kind.Reeds ? reeds : shade].Card(at, i.h * 0.62f, i.h, right, u0, u1);
                        break;
                    }
                    case Kind.Boat:
                    {
                        // bundles of reeds bound together, both ends curling up
                        if (straw == null) { straw = Lit(ProtoTextures.Sand(), new Color(0.64f, 0.52f, 0.34f), 0.04f); k.flat.Add(straw); }
                        for (int j = 0; j < 5; j++)
                        {
                            var path = new Vector3[15]; float across = (j - 2) * 0.24f;
                            for (int q = 0; q < 15; q++) { float t = q / 7f - 1f, up = Mathf.Pow(Mathf.Abs(t), 3.2f); path[q] = At(i.side + t * i.r * (1f - 0.10f * up), i.y + 0.12f + up * i.h + 0.10f * Mathf.Abs(j - 2) * (1f - up), i.depth + across * (1f - 0.92f * Mathf.Abs(t))); }
                            StageDraw.Tube(k[straw], path, 0.17f, 0.17f, 7, 0.7f);
                        }
                        for (int j = -3; j <= 3; j++) { float t = j * 0.24f, up = Mathf.Pow(Mathf.Abs(t), 3.2f); StageDraw.Block(k[stone], i.side + t * i.r, i.y + 0.02f + up * i.h, i.depth, 0.09f, 0.42f, 1.36f * (1f - 0.92f * Mathf.Abs(t)) + 0.2f, 1f); }
                        break;
                    }
                    case Kind.Post:
                        if (gold == null) { gold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), Color.white, 0.5f, 0.4f, 0.4f); k.flat.Add(gold); }
                        k[stone].Frustum(at, i.r * 1.5f, i.r * 1.4f, 0.16f, 14, 1f, true, Quaternion.identity); k[stone].Frustum(at + new Vector3(0f, 0.16f, 0f), i.r * 0.8f, i.r * 0.66f, i.h * 0.55f, 14, 1f, false, Quaternion.identity);
                        k[gold].Frustum(at + new Vector3(0f, i.h * 0.60f, 0f), i.r * 0.76f, i.r * 0.76f, 0.10f, 14, 1f, true, Quaternion.identity);
                        k[stone].Frustum(at + new Vector3(0f, i.h * 0.66f, 0f), i.r * 0.66f, i.r * 1.02f, i.h * 0.12f, 14, 1f, false, Quaternion.identity); k[stone].Frustum(at + new Vector3(0f, i.h * 0.78f, 0f), i.r * 1.02f, 0.03f, i.h * 0.24f, 14, 1f, false, Quaternion.identity);
                        break;
                    case Kind.Lamp:
                        if (clay == null) { clay = Lit(ProtoTextures.Dirt(), new Color(0.78f, 0.45f, 0.29f), 0.16f); k.flat.Add(clay); }
                        k[clay].Frustum(at, i.r * 0.6f, i.r, i.h * 0.55f, 9, 1f, true, Quaternion.identity); Blaze(at + new Vector3(0f, i.h * 0.35f, 0f), 0.28f, i.seed * 2.3f); warm.Add(new Vector3(i.side, i.depth, 0.6f));
                        break;
                    case Kind.Wall: case Kind.WallEnd:
                    {
                        if (fret == null) { volcanic = Plainly(ProtoTextures.Rock(), new Color(0.40f, 0.34f, 0.40f), 0.08f); fret = Mat("fret_trim", new Color(0.46f, 0.36f, 0.32f), new Color(1.6f, 1.25f, 1.2f), 0.1f, 0f, 1f); k.flat.Add(volcanic); k.flat.Add(fret); }
                        if (i.kind == Kind.Wall)
                        {
                            StageDraw.Block(k[volcanic], i.side, -0.6f, i.depth, i.r * 2f, 0.6f + i.h * 0.32f, 0.72f, 1.4f); StageDraw.Block(k[fret], i.side, i.h * 0.32f, i.depth, i.r * 2f, 0.42f, 0.58f, 0.84f, true); StageDraw.Block(k[volcanic], i.side, i.h * 0.32f + 0.42f, i.depth, i.r * 2f, i.h * 0.68f - 0.42f, 0.76f, 1.4f);
                            break;
                        }
                        for (int j = 0; j < 3; j++) StageDraw.Block(k[volcanic], i.side, j * i.h * 0.36f, i.depth, i.r * (2f - j * 0.5f), i.h * 0.36f - (j == 2 ? 0.12f : 0f), 0.95f - j * 0.2f, 1.2f);
                        StageDraw.Block(k[fret], i.side, 0.10f, i.depth - 0.03f, i.r * 1.7f, 0.36f, 0.95f, 0.72f, true);
                        break;
                    }
                    case Kind.Flowers: if (refit) { FlowerClump(k[sprung], at + StageDraw.Right * (i.depth > 5.9f ? 0f : i.side > 0f ? 0.5f : -0.3f), i.h * 1.05f, i.r * 0.85f, detail == 0 ? 6 : 11, i.seed, Gold(i.seed), new Color(0.90f, 0.34f, 0.06f), RestCamera); break; } Bed(beds, at, i.r * 2.1f, i.h, new Color(0.98f, 0.92f, 0.88f, 1f), i.seed); break;
                    case Kind.FrontFlowers: if (refit) { FlowerClump(k[sprung], at, i.h, i.r * 0.8f, detail == 0 ? 6 : 10, i.seed, Gold(i.seed) * 0.6f, new Color(0.50f, 0.20f, 0.05f), RestCamera); break; } Bed(beds, at, i.r * 2f, i.h, new Color(0.52f, 0.45f, 0.46f, 1f), i.seed); break;
                }
            }
            if (beds.Count > 0) Piece("Flowers", beds.ToMesh("Flowers"), Unlit(NetherArt.Flowers(), new Color(1.1f, 1.02f, 0.96f, 1f), 2460), root, false);
        }

        // ================================================================ rebuilt, 31 Dec

        static Color Gold(int seed) { return Color.Lerp(new Color(1.15f, 0.46f, 0.06f), new Color(1.25f, 0.78f, 0.16f), Hash(seed * 1.7f)); }

        /// <summary>The flowers' glow falls on the stones now, and there is more on the landing to catch it.</summary>
        void Renew(Near k, int quality)
        {
            hearthTint = new Color(1f, 0.46f, 0.14f); hearths = new Vector4[6]; for (int i = 0; i < 6; i++) { var p = Road ? At(i % 2 == 0 ? -12f : 14f, 1.1f, -3f + 4f * (i / 2)) : At(-12f + i * 5.2f, 1.1f, 7.6f); hearths[i] = new Vector4(p.x, p.y, p.z, Road ? 1.0f : 1.7f); }
            Sun.intensity *= 1.5f; Grade.exposure += 0.30f; Grade.contrast = 12f; airMist = new Vector4(-2f, 0.2f, 30f, 0.2f); mistTint = new Color(0.30f, 0.20f, 0.34f); distance = 0.2f; BlurFrom = 90f; BlurTo = 300f;
            Refit(k, quality, 0f, new Color(1f, 0.62f, 0.28f, 0.55f), new Color(0.97f, 0.91f, 0.97f), 0.5f);
        }

        /// <summary>The landing's long slabs, each its own shade, worn and a little tilted, with the glow of the far bank lying on them.</summary>
        void Slabs(Near k, Material slab, Material gap)
        {
            foreach (var i in Layout(false, detail)) if (i.kind == Kind.Post || i.kind == Kind.Reeds) Darken(i.side, i.depth, i.r * 1.5f, i.r, 0.35f);
            StageDraw.Floor(k[gap], -40f, 46f, -14f, Edge, -0.10f, 4f); StageDraw.Block(k[gap], 3f, -1.6f, Edge - 0.2f, 86f, 1.5f, 0.4f, 2f); var b = k[slab];
            for (int r = 0; r < 10; r++) for (float s = -30f + (r % 2) * 1.9f; s < 34f; s += 3.9f) { float d = -11.3f + r * 1.9f, e = r * 13f + s, w = 3.80f, deep = 1.80f; if (d + deep * 0.5f > Edge + 0.1f) continue; int z = b.Count; b.Box(At(s, -0.055f - 0.022f * Hash(e), d), new Vector3(w, 0.1f, deep), Quaternion.Euler(0.5f * (Hash(e + 5f) - 0.5f), 30f + 0.8f * (Hash(e + 2f) - 0.5f), 0.4f * (Hash(e + 8f) - 0.5f)), 3.4f); var c = Color.Lerp(new Color(0.84f, 0.82f, 1f), new Color(1.12f, 1.02f, 1.10f), Hash(e * 1.9f)); for (; z < b.Count; z++) { var v = b.v[z]; float vs = v.x * 0.8660254f - (v.z - 0.7f) * 0.5f, vd = v.x * 0.5f + (v.z - 0.7f) * 0.8660254f; b.col[z] = Paint(c, LightAt(vs, vd) * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01((vd + 9f) / 8f)) * Mathf.Lerp(1f, 0.66f, Mathf.Clamp01((Mathf.Abs(vs - 1f) - 8f) / 10f))); } }
            // gold set between some of them, an eye and lotus in the middle
            var gold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), Color.white, 0.5f, 0.4f, 0.4f); k.flat.Add(gold); var g = k[gold]; for (int i = 0; i < 2; i++) { int z = g.Count; StageDraw.Lie(g, 1f, 0.006f, i == 0 ? 5.75f : -5.65f, 34f, 0.10f, Color.white); for (; z < g.Count; z++) g.n[z] = Vector3.up; }
            System.Func<float, float, Vector3> on = (rr, t) => At(1f + Mathf.Sin(t) * rr, 0.007f, 0.3f + Mathf.Cos(t) * rr * 0.8f); for (int j = 0; j < 2; j++) for (int i = 0; i < 48; i++) { float t0 = i * 6.2831853f / 48f, t1 = (i + 1f) * 6.2831853f / 48f, r0 = j == 0 ? 2.3f : 4.2f; int z = g.Count; g.Quad(on(r0, t0), on(r0 + 0.09f, t0), on(r0 + 0.09f, t1), on(r0, t1), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); for (; z < g.Count; z++) g.n[z] = Vector3.up; }
            for (int i = 0; i < 12; i++) { float t = i * Mathf.PI / 6f; var dir = (on(1f, t) - on(0f, t)).normalized; Blade(g, on(2.45f, t), dir, Vector3.zero, 1.6f, 0.30f, LeafShape, 4, Vector3.up, 0f, q => Color.white, true); Blade(g, on(0.3f, t), dir, Vector3.zero, 1.5f, 0.16f, LeafShape, 3, Vector3.up, 0f, q => Color.white, true); }
        }

        void Dress(Near k)
        {
            var s = k[solid]; var g = k[sprung]; int fl = detail == 0 ? 5 : 8;
            if (Road)
            {
                // candles and offerings among the flowers, feather arches over the gap in the walls
                for (int i = 0; i < 16; i++) { float x = i % 2 == 0 ? -10.9f - 1.2f * Hash(i) : 12.9f + 1.2f * Hash(i), d = -4.5f + 0.7f * i; if (d > 6f) { x = -9f + (i - 14) * 20f; d = 6.1f; } Candle(k, At(x, 0f, d), 0.26f + 0.3f * Hash(i * 2f), i % 4 == 0); } Jar(s, At(-10.9f, 0f, 5.2f), 1.1f, 10, Clay * 0.8f, new Color(0.9f, 0.6f, 0.2f)); Jar(s, At(13.3f, 0f, 4.9f), 1.2f, 10, Clay * 0.8f, new Color(0.9f, 0.6f, 0.2f)); Basket(s, At(-11.5f, 0f, 2.2f), 0.5f, 10, 2, new Color(1f, 0.56f, 0.12f)); Basket(s, At(13.5f, 0f, 1.6f), 0.5f, 10, 6, new Color(1f, 0.56f, 0.12f));
                Vector3 a0 = At(-3.3f, 1.4f, 7f), a1 = At(5.3f, 1.4f, 7f); int n = detail == 0 ? 18 : 30; for (int i = 0; i <= n; i++) { float t = i / (float)n, a = Mathf.PI * t; var p = Vector3.Lerp(a0, a1, 0.5f - 0.5f * Mathf.Cos(a)) + Vector3.up * (3.3f * Mathf.Sin(a)); Bloom(g, p, -StageDraw.Away + Vector3.up * 0.3f, 0.34f, Gold(i), new Color(0.9f, 0.36f, 0.08f), 6, 1); if (i < n) { float t2 = (i + 1f) / n, a2 = Mathf.PI * t2; Beam(s, p + StageDraw.Away * 0.1f, Vector3.Lerp(a0, a1, 0.5f - 0.5f * Mathf.Cos(a2)) + Vector3.up * (3.3f * Mathf.Sin(a2)) + StageDraw.Away * 0.1f, 0.06f, 0.06f, 5, new Color(0.34f, 0.24f, 0.20f, 0.8f), new Color(0.34f, 0.24f, 0.20f, 0.8f)); } } return;
            }
            // Kemmet's side: jars with stoppers, lotus bowls, lamps in rows, a pair of seated stone jackals
            foreach (float e in new[] { -1f, 1f }) { float x = e < 0f ? -6.0f : 10.4f; Jackal(k, At(x, 0f, 6.5f), 1.9f, e); for (int i = 0; i < 3; i++) Jar(s, At(x + e * (1.5f + 0.8f * i), 0f, 6.6f + 0.3f * (i % 2)), 1.0f + 0.35f * Hash(i + e), 10, new Color(0.40f, 0.36f, 0.50f), new Color(0.90f, 0.66f, 0.26f)); }
            for (int i = 0; i < 11; i++) { float x = -8.8f + i * 2f; Candle(k, At(x, 0f, 7.05f), 0.20f + 0.16f * Hash(i * 2f), i % 3 == 0); } float[,] low = { { -12.2f, 3.0f }, { 14.2f, 2.6f }, { -12.6f, 0.2f }, { 14.0f, -0.6f } }; for (int i = 0; i < 4; i++) { Jar(s, At(low[i, 0], 0f, low[i, 1]), 1.5f - 0.3f * (i / 2), 11, new Color(0.38f, 0.34f, 0.48f), new Color(0.90f, 0.66f, 0.26f)); Candle(k, At(low[i, 0] + 0.8f, 0f, low[i, 1] - 0.4f), 0.3f, i < 2); }
            for (int i = 0; i < 5; i++) { float x = new[] { -4.6f, -1.2f, 5.2f, 8.4f, 12f }[i]; for (int j = 0; j < 7; j++) { float a = j * 0.8976f + i; Blade(g, At(x, Level + 0.03f, 8.7f + 0.5f * (i % 2)), new Vector3(Mathf.Sin(a), 0.6f, Mathf.Cos(a)), Vector3.up * 0.2f, 0.42f, 0.13f, LeafShape, 2, Vector3.up - StageDraw.Away, 0.4f, t => Lit01(Color.Lerp(new Color(0.60f, 0.36f, 0.74f), new Color(1f, 0.86f, 0.96f), t), 1f)); } }
        }
        void Candle(Near k, Vector3 foot, float h, bool flame) { var s = k[solid]; int i = s.Count; s.Frustum(foot, 0.085f, 0.075f, h, 7, 1f, true, Quaternion.identity); for (; i < s.Count; i++) s.col[i] = new Color(1f, 0.90f, 0.72f, s.v[i].y > foot.y + h * 0.5f ? 1f : 0.6f); if (flame) Blaze(foot + Vector3.up * (h - 0.04f), 0.20f, foot.x * 3f); else Blade(k[sprung], foot + Vector3.up * h, Vector3.up, Vector3.zero, 0.15f, 0.035f, LeafShape, 2, -StageDraw.Away, 0f, t => new Color(1.9f, 1.1f, 0.35f, 1f)); }
        /// <summary>A jackal of black stone lying on its plinth, collared in gold.</summary>
        void Jackal(Near k, Vector3 foot, float h, float way)
        {
            var s = k[solid]; var c = new Color(0.17f, 0.15f, 0.22f); var gold = new Color(0.98f, 0.72f, 0.28f); var r = StageDraw.Right * -way; var u = Vector3.up; int i = s.Count; s.Box(foot + u * (h * 0.16f), new Vector3(h * 1.25f, h * 0.32f, h * 0.55f), StageDraw.Facing, 1f); for (; i < s.Count; i++) s.col[i] = Paint(c * 1.9f, s.v[i].y > foot.y + h * 0.2f ? 1f : 0.6f); i = s.Count; s.Box(foot + u * (h * 0.33f), new Vector3(h * 1.3f, h * 0.03f, h * 0.6f), StageDraw.Facing, 1f); for (; i < s.Count; i++) s.col[i] = Paint(gold, 1f);
            System.Func<float, float, Vector3> at = (x, y) => foot + r * (x * h) + u * (y * h); var c0 = Paint(c * 1.3f, 0.7f); var c1 = Paint(c * 1.7f, 1f); Limb(s, new[] { at(-0.50f, 0.42f), at(-0.34f, 0.50f), at(0f, 0.47f), at(0.26f, 0.53f), at(0.36f, 0.72f), at(0.40f, 0.92f) }, t => h * (t < 0.3f ? 0.06f + 0.30f * t : t < 0.6f ? 0.15f : 0.15f - 0.19f * (t - 0.6f)), (a, t) => 1f, (a, t) => Color.Lerp(c0, c1, 0.5f + 0.5f * t), 9, 1f); Beam(s, at(0.20f, 0.40f), at(0.60f, 0.38f), h * 0.055f, h * 0.045f, 7, c0, c1); Beam(s, at(0.36f, 0.96f), at(0.66f, 0.90f), h * 0.085f, h * 0.030f, 8, c1, c1); Ball(s, at(0.38f, 0.96f), h * 0.095f, 9, c * 1.7f); for (int e = -1; e <= 1; e += 2) Blade(s, at(0.33f, 1.02f) + StageDraw.Away * (e * h * 0.05f), u + r * -0.12f, Vector3.zero, h * 0.26f, h * 0.05f, LeafShape, 2, -StageDraw.Away, 0.2f, t => c1); Ball(s, at(0.44f, 0.985f) - StageDraw.Away * (h * 0.075f), h * 0.018f, 5, new Color(1.6f, 1.1f, 0.4f)); Beam(s, at(0.325f, 0.68f), at(0.345f, 0.76f), h * 0.125f, h * 0.115f, 10, Paint(gold, 1f), Paint(gold, 1f));
        }

        // ---------------------------------------------------------------- painted on the ground

        void Painted(Transform root)
        {
            var b = new StageMesh.Builder();
            // a paler floor under the fighters, warm toward whatever glows
            StageDraw.Lie(b, 1f, 0.013f, 0f, 32f, 14f, Road ? new Color(1f, 0.72f, 0.42f, 0.10f) : new Color(0.62f, 0.60f, 0.86f, 0.20f));
            if (!Road) StageDraw.Lie(b, 1f, 0.014f, 6.4f, 34f, 5f, new Color(1f, 0.50f, 0.18f, 0.26f));
            else for (int i = 0; i < 2; i++) StageDraw.Lie(b, i == 0 ? -11.5f : 13.5f, 0.016f, 1f, 8f, 13f, new Color(1f, 0.50f, 0.16f, 0.34f));
            for (int i = 0; i < (detail == 0 ? 6 : 14); i++) { float w = Roll(1.8f, 4.6f); StageDraw.Lie(b, Roll(-14f, 17f), 0.015f, Roll(-5.4f, 5.2f), w, w * Roll(0.3f, 0.5f), new Color(0.03f, 0.02f, 0.05f, Road ? 0.30f : 0.26f)); }
            foreach (var f in warm) StageDraw.Lie(b, f.x, 0.018f, f.y - 0.5f, 4.4f * f.z, 3f * f.z, new Color(1f, 0.55f, 0.22f, 0.55f));
            Piece("GroundTones", b.ToMesh("GroundTones"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);
        }

        // ================================================================ what moves

        Drift[] hearts, glints; int shown;
        StageMesh.QuadBatch heartB, glintB;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Color[] HeartTint = { new Color(1f, 0.80f, 0.40f), new Color(1f, 0.52f, 0.36f), new Color(1f, 0.66f, 0.30f), new Color(1f, 0.44f, 0.44f) };

        void Effects(Transform root)
        {
            FireEffects(root, detail);
            MakeMotes(root, detail == 0 ? 10 : 24, SoftDotTexture());
            // the hearts, high up; each has its light on the water under it
            shown = detail == 0 ? 8 : 13; hearts = new Drift[shown];
            for (int i = 0; i < shown; i++)
            {
                float d = Roll(10f, Road ? 34f : 26f), top = PictureTop(d);
                hearts[i] = new Drift { p = new Vector3((-1f + 2f * (i + Roll(0.2f, 0.8f)) / shown) * (d * 0.62f + 11f) + 1f, top * (Road ? Roll(0.52f, 0.86f) : Roll(0.66f, 0.93f)), d), speed = Roll(0.10f, 0.22f), phase = Roll(0f, 6.28f), size = Roll(0.95f, 1.35f) * (0.75f + d * 0.018f) };
            }
            System.Array.Sort(hearts, (a, b) => b.p.z.CompareTo(a.p.z));
            heartB = Batch("DriftingHearts", shown * 2, Unlit(NetherArt.Hearts(), Color.white, 2993), root);
            var uv = new Vector2[shown * 8];      // the picture's left half: the heart with its glow
            for (int i = 0; i < shown * 2; i++) { uv[i * 4] = new Vector2(0f, 0f); uv[i * 4 + 1] = new Vector2(0f, 1f); uv[i * 4 + 2] = new Vector2(0.498f, 1f); uv[i * 4 + 3] = new Vector2(0.498f, 0f); }
            heartB.Mesh.uv = uv;
            // the only thing that moves on the river: long slow threads of orange
            glints = new Drift[detail == 0 ? 10 : 22];
            for (int i = 0; i < glints.Length; i++) glints[i] = new Drift { p = new Vector3(Roll(-22f, 24f) * (Road ? 1.8f : 1f), 0f, Road ? Roll(DeepNear + 6f, DeepNear + 20f) : Far - 0.6f - 9f * Mathf.Pow(Roll(0f, 1f), 1.5f)), speed = Roll(0.2f, 0.5f), phase = Roll(0f, 6.28f), size = Roll(1.6f, 4.5f) };
            glintB = Batch("RiverThreads", glints.Length, Unlit(SoftDotTexture(), Color.white, 2462), root);
            Tick(0f, 0f, null);
        }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            if (heartB != null)
            {
                float level = Road ? Deep : Level, up = Mathf.Max(1f, eye.y - level);
                for (int i = 0; i < shown; i++)
                {
                    var f = hearts[i]; float beat = 0.86f + 0.14f * Mathf.Sin(time * 1.1f + f.phase * 2f), z = f.size;
                    var at = At(f.p.x + 1.1f * Mathf.Sin(time * f.speed + f.phase) + 0.5f * GustLean * Mathf.Sin(time), f.p.y + 0.28f * Mathf.Sin(time * 0.55f + f.phase), f.p.z); var c = HeartTint[i % HeartTint.Length];
                    c.a = beat; heartB.Set(i * 2, at - new Vector3(0f, z * 0.5f, 0f), z, z, StageMesh.YawRight(at, eye), c);
                    // where the water would show it: between its foot and the eye
                    float q = (at.y - level) / (at.y - level + up); var on = new Vector3(Mathf.Lerp(at.x, eye.x, q), level + 0.05f, Mathf.Lerp(at.z, eye.z, q));
                    c.a = 0.30f * beat * (on.z - at.z < 0f && Seen(on) ? 1f : 0f); heartB.SetLean(i * 2 + 1, on - StageDraw.Away * z * 0.9f, z * 0.8f, 0f, StageDraw.Right, StageDraw.Away * z * 1.8f, c);
                }
                heartB.Apply();
            }
            if (glintB != null)
            {
                for (int i = 0; i < glints.Length; i++)
                {
                    var f = glints[i]; float a = Mathf.Max(0f, Mathf.Sin(time * f.speed + f.phase)); var c = new Color(1f, 0.56f, 0.20f, 0.55f * a * a);
                    glintB.SetLean(i, At(f.p.x + 0.5f * Mathf.Sin(time * 0.12f + f.phase), (Road ? Deep : Level) + 0.06f, f.p.z), f.size, 0f, StageDraw.Right, StageDraw.Away * (Road ? 0.5f : 0.13f), c);
                }
                glintB.Apply();
            }
        }

        /// <summary>Whether a point lies on the open river, not under our ground or the other bank.</summary>
        bool Seen(Vector3 p) { float d = p.x * 0.5f + (p.z - 0.7f) * 0.8660254f; return Road ? d > DeepNear && d < DeepFar : d > Edge + 1f && d < Far; }

        protected override void Disposed() { heartB = glintB = null; water = null; }
    }
}
