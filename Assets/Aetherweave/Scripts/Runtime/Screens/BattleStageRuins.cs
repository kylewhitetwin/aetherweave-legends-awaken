using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The drowned ruins (Kyle, 27 Dec: a stage per region). Old paving breaking up into black water; beyond it three giant
    /// jaguar heads sunk in the mud (his own art), fallen pillars, walls with roots over them, the jungle closing in behind.
    /// The heads stand where the battle screen leaves room (HeadSpots, a test checks it). Each has mud banked along the
    /// water where its painted edge comes up, and its own reflection, so the waterline never looks like a cut.
    /// Layout decides where everything stands (tests check it), then Build puts it up, like the other places.
    /// </summary>
    public class RuinsStage : StagePlace
    {
        enum Kind { Head, Pillar, Drum, Wall, Tree, Mud, Reeds, FrontReeds, Leaves, Trunk, Fern }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y, turn; public int seed; }

        StageChoice look;
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        const float Level = -0.13f;      // the black water, just under the paving

        // the heads: side, depth, height of the whole picture, how much of it is under water, width to height
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly float[,] Heads = { { -5.85f, 14f, 4.65f, 0.13f, 0.995f }, { 0.25f, 11.6f, 2.9f, 0.22f, 1.043f }, { 5.5f, 8.8f, 2.95f, 0.13f, 1.499f } };
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly string[] HeadArt = { "ruins_head_a", "ruins_head_b", "ruins_head_c" };
        // where each picture's lower edge runs, left to right, as a part of its height
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly float[,] MudEdge =
        {
            { 0.39f, 0.24f, 0.12f, 0.10f, 0.11f, 0.04f, 0.01f, 0.02f, 0.03f, 0.07f, 0.12f, 0.15f },
            { 0.11f, 0.08f, 0.04f, 0.04f, 0.00f, 0.03f, 0.04f, 0.09f, 0.08f, 0.14f, 0.22f, 0.29f },
            { 0.29f, 0.20f, 0.17f, 0.10f, 0.06f, 0.08f, 0.04f, 0.04f, 0.01f, 0.00f, 0.07f, 0.12f }
        };

        /// <summary>What shows of each head, for the test: middle, waterline, depth, half width, height above the water.</summary>
        public static List<float[]> HeadSpots
        {
            get
            {
                var l = new List<float[]>();
                for (int i = 0; i < Heads.GetLength(0); i++) l.Add(new[] { Heads[i, 0], Level, Heads[i, 1], Heads[i, 2] * Heads[i, 4] * 0.5f, Heads[i, 2] * (1f - Heads[i, 3]) });
                return l;
            }
        }

        public static RuinsStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new RuinsStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(77);
            s.Air(root, quality);
            s.TakeSavedLight(look);
            s.modelTint = new Color(0.62f, 0.72f, 0.58f);
            s.Water(root);
            var k = new Near();
            s.Paving(k);
            s.Scenery(k, root);
            s.AddSavedProps(k, root, look.kind, quality);
            k.Emit(s, "RuinsNear", root);
            s.Mirror(root);
            s.Glow(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        void Air(Transform root, int quality)
        {
            Color sun; float power, tilt, turn = 40f;
            Grade = new RenderKit.Grade
            {
                exposure = 0.05f, contrast = 13f, saturation = 2f, temperature = 0f, tint = -4f,
                bloom = 0.65f, bloomThreshold = 0.95f, vignette = 0.30f,
                filter = new Color(0.98f, 1f, 0.96f),
                splitShadows = new Color(0.40f, 0.50f, 0.52f), splitHighlights = new Color(0.58f, 0.57f, 0.44f), splitBalance = -10f
            };
            switch (look.hour)
            {
                case StageHour.Dawn:
                    sun = new Color(1f, 0.84f, 0.68f); power = 0.95f; tilt = 24f;
                    AmbientSky = new Color(0.54f, 0.62f, 0.66f); AmbientEquator = new Color(0.54f, 0.55f, 0.50f); AmbientGround = new Color(0.25f, 0.27f, 0.22f);
                    FogColor = new Color(0.66f, 0.69f, 0.62f); moteTint = new Color(1f, 0.92f, 0.74f);
                    break;
                case StageHour.Dusk:
                    sun = new Color(1f, 0.66f, 0.42f); power = 1.0f; tilt = 24f;
                    AmbientSky = new Color(0.47f, 0.47f, 0.60f); AmbientEquator = new Color(0.50f, 0.44f, 0.44f); AmbientGround = new Color(0.23f, 0.22f, 0.22f);
                    FogColor = new Color(0.56f, 0.44f, 0.40f); Grade.temperature = 7f; Grade.vignette = 0.34f;
                    moteTint = new Color(0.84f, 1f, 0.46f);          // fireflies
                    break;
                case StageHour.Night:
                    sun = new Color(0.56f, 0.72f, 1f); power = 0.6f; tilt = 40f;
                    AmbientSky = new Color(0.23f, 0.32f, 0.46f); AmbientEquator = new Color(0.21f, 0.28f, 0.38f); AmbientGround = new Color(0.12f, 0.16f, 0.19f);
                    FogColor = new Color(0.10f, 0.18f, 0.25f); Grade.temperature = -6f; Grade.vignette = 0.36f;
                    moteTint = new Color(0.76f, 1f, 0.50f);
                    break;
                default:
                    sun = new Color(1f, 0.95f, 0.78f); power = 1.15f; tilt = 42f;
                    AmbientSky = new Color(0.52f, 0.62f, 0.58f); AmbientEquator = new Color(0.50f, 0.56f, 0.46f); AmbientGround = new Color(0.24f, 0.27f, 0.20f);
                    FogColor = new Color(0.56f, 0.65f, 0.56f); moteTint = new Color(1f, 0.96f, 0.70f);
                    break;
            }
            FogStart = 27f; FogEnd = 72f;
            if (look.mood == StageMood.Mist)
            {
                FogColor = Color.Lerp(FogColor, new Color(0.72f, 0.77f, 0.76f), look.hour == StageHour.Night ? 0.3f : 0.55f); FogStart = 18f; FogEnd = 44f;
                power *= 0.75f; Grade.saturation -= 6f;
            }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War)
            {
                bool war = look.mood == StageMood.War;
                FogColor = Color.Lerp(FogColor, war ? new Color(0.56f, 0.33f, 0.24f) : new Color(0.50f, 0.46f, 0.43f), look.hour == StageHour.Night ? 0.4f : 0.6f); FogStart = 23f; FogEnd = 58f;
                power *= 0.9f; Grade.contrast += 3f; moteFall = true; moteTint = war ? new Color(1f, 0.52f, 0.24f) : new Color(0.62f, 0.58f, 0.55f);
            }
            ClearColor = FogColor;
            MakeSun(root, quality, sun, power, tilt, turn, 0.6f);
        }

        /// <summary>What an unlit thing of this colour would look like lying flat in this light.</summary>
        Color Lying(Color c, float a = 1f)
        {
            float down = Mathf.Max(0f, -(Sun.transform.rotation * Vector3.forward).y) * Sun.intensity;
            return new Color(c.r * (AmbientSky.r + Sun.color.r * down), c.g * (AmbientSky.g + Sun.color.g * down), c.b * (AmbientSky.b + Sun.color.b * down), a);
        }

        /// <summary>A colour as the fog leaves it at a point (unlit things get none).</summary>
        Color Fogged(Color c, Vector3 p)
        {
            float f = Mathf.Clamp01(((p - RestCamera).magnitude - FogStart) / (FogEnd - FogStart)), a = c.a;
            c = Color.Lerp(c, FogColor, f); c.a = a;
            return c;
        }

        // ================================================================ black water and broken paving

        Material water;

        void Water(Transform root)
        {
            var t = CityTex.Load("water_lake");
            water = Lit(t != null ? t : ProtoTextures.Rock(), new Color(0.17f, 0.11f, 0.09f), 0.86f, 0f);
            var b = new StageMesh.Builder();
            StageDraw.Floor(b, -120f, 130f, -14f, 130f, Level, 6f);
            Piece("BlackWater", b.ToMesh("BlackWater"), water, root, false);
            // the sky and the haze lying on it: hardly any near us, more the further out
            var s = new StageMesh.Builder(); var solid = new Vector2(0.5f, 0.5f); float y = Level + 0.01f;
            Color c0 = FogColor, c1 = FogColor, c2 = FogColor; c0.a = 0.05f; c1.a = 0.24f; c2.a = 0.85f;
            float[] at = { -14f, 6f, 24f, 60f, 130f }; Color[] col = { c0, c0, c1, c2, c2 };
            for (int i = 0; i < 4; i++) s.ColoredQuad(At(-120f, y, at[i]), At(-120f, y, at[i + 1]), At(130f, y, at[i + 1]), At(130f, y, at[i]), col[i], col[i + 1], col[i + 1], col[i], solid);
            Piece("WaterSheen", s.ToMesh("WaterSheen"), Unlit(SoftDotTexture(), Color.white, 2001), root, false);
            // the haze behind everything
            var h = new StageMesh.Builder(); var low = FogColor; low.a = 1f; var high = Color.Lerp(FogColor, Color.white, 0.10f); high.a = 1f;
            h.ColoredQuad(At(-150f, -3f, 74f), At(-150f, 18f, 74f), At(160f, 18f, 74f), At(160f, -3f, 74f), low, high, high, low, solid);
            Piece("Haze", h.ToMesh("Haze"), Unlit(SoftDotTexture(), Color.white, 1800), root, false);
        }

        Material paving, worn, slime, stone, fret, bark, mud, moss, leaves, dark, tule;

        /// <summary>Old slabs, each lying a little its own way; whole where they fight, gone here and there, breaking up into the water behind.</summary>
        void Paving(Near k)
        {
            // smooth old stone, cracked and wet, in two shades
            var t = CityTex.Load("plaster_wall");
            paving = Lit(t != null ? t : ProtoTextures.Rock(), new Color(0.50f, 0.61f, 0.70f), 0.42f); worn = Lit(t != null ? t : ProtoTextures.Rock(), new Color(0.43f, 0.55f, 0.60f), 0.42f);
            slime = Lit(ProtoTextures.Dirt(), new Color(0.10f, 0.115f, 0.075f), 0.4f); k.flat.Add(slime);      // their sides, dark with weed
            k.flat.Add(paving); k.flat.Add(worn);
            const int Rows = 13, Cols = 26;
            for (int row = 0; row < Rows; row++)
                for (int i = 0; i < Cols; i++)
                {
                    float e = row * 31.7f + i * 7.13f;
                    Vector2 a = Joint(i, row), b = Joint(i, row + 1), c = Joint(i + 1, row + 1), d = Joint(i + 1, row), mid = (a + b + c + d) * 0.25f;
                    bool fight = mid.x > -9.5f && mid.x < 11.5f && mid.y > -4f && mid.y < 3.6f;
                    float gone = fight ? 0f : mid.y > 4.8f ? 0.22f + (mid.y - 4.8f) * 0.24f : 0.17f;
                    if (Hash(e) < gone) continue;
                    var kind = k[Hash(e + 12f) < 0.4f ? worn : paving];
                    // under the fighters nearly level; elsewhere sunk and tipped, some with one side under water
                    float tip = fight ? 0.012f : mid.y > 4.4f ? 0.13f : 0.07f, y = -0.012f - (fight ? 0.012f : 0.06f) * Hash(e + 3f), tx = (Hash(e + 1f) - 0.5f) * tip, tz = (Hash(e + 4f) - 0.5f) * tip;
                    if (Hash(e + 8f) < 0.36f)
                    {
                        // cracked across, and the halves a little apart
                        Vector2 m0 = Vector2.Lerp(a, b, 0.3f + 0.4f * Hash(e + 9f)), m1 = Vector2.Lerp(d, c, 0.3f + 0.4f * Hash(e + 10f));
                        Slab(kind, k[slime], a, m0, m1, d, 0.115f, y, tx, tz); Slab(kind, k[slime], m0, b, c, m1, 0.115f, y - 0.012f, -tx, tz);
                    }
                    else Slab(kind, k[slime], a, b, c, d, 0.14f, y, tx, tz);
                }
        }

        /// <summary>Where the corners of four slabs meet: a grid shaken out of line.</summary>
        static Vector2 Joint(int i, int row)
        {
            float e = row * 17.3f + i * 5.9f;
            return new Vector2(-26f + i * 2.05f + (row % 2) * 0.8f + (Hash(e) - 0.5f) * 0.75f, -9.2f + row * 1.42f + (Hash(e + 2.7f) - 0.5f) * 0.6f);
        }

        /// <summary>One slab from its four corners (side, depth), drawn in from the joints by "in0", tipped by tx and tz over its width.</summary>
        static void Slab(StageMesh.Builder q, StageMesh.Builder edge, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float in0, float y, float tx, float tz)
        {
            var mid = (a + b + c + d) * 0.25f;
            var p = new[] { a, b, c, d }; var top = new Vector3[4]; var low = new Vector3[4]; var uv = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                var to = mid - p[i]; float len = Mathf.Max(0.01f, to.magnitude); p[i] = p[i] + to * (in0 * 1.6f / len);
                float h = Mathf.Min(-0.004f, y + (p[i].x - mid.x) * tx + (p[i].y - mid.y) * tz);
                top[i] = At(p[i].x, h, p[i].y); low[i] = At(p[i].x, h - 0.3f, p[i].y); uv[i] = new Vector2(p[i].x / 4.2f + mid.y * 0.31f, p[i].y / 4.2f + mid.x * 0.17f);
            }
            q.Quad(top[0], top[1], top[2], top[3], uv[0], uv[1], uv[2], uv[3]);
            // only the sides the camera can see: the near one, and left and right
            edge.Quad(low[3], low[0], top[0], top[3], uv[3], uv[0], uv[0], uv[3]); edge.Quad(low[0], low[1], top[1], top[0], uv[0], uv[1], uv[1], uv[0]); edge.Quad(low[2], low[3], top[3], top[2], uv[2], uv[3], uv[3], uv[2]);
        }

        // ================================================================ where everything stands

        /// <summary>The props of this place, for the tests: everything that stands up from the floor or the water.</summary>
        public static List<Prop> Props(int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(detail))
                l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        static List<Item> Layout(int detail)
        {
            var l = new List<Item>();
            var dice = new System.Random(707);
            System.Func<float, float, float> roll = (a, b) => a + (float)dice.NextDouble() * (b - a);
            System.Action<Kind, float, float, float, float, float> put = (what, side, depth, r, h, y) =>
                l.Add(new Item { kind = what, side = side, depth = depth, r = r, h = h, y = y, turn = roll(0f, 360f), seed = l.Count });

            for (int i = 0; i < Heads.GetLength(0); i++)
            {
                float H = Heads[i, 2], W = H * Heads[i, 4], sunk = Heads[i, 3];
                put(Kind.Head, Heads[i, 0], Heads[i, 1], W * 0.5f, H, Level - sunk * H);
                // mud banked against it, higher where its painted edge comes up out of the water
                for (int j = 0; j < 12; j++)
                {
                    float up = Mathf.Max(0f, MudEdge[i, j] - sunk) * H;
                    put(Kind.Mud, Heads[i, 0] + ((j + 0.5f) / 12f - 0.5f) * W, Heads[i, 1] - 0.12f - (up > 0.3f ? 0.2f : 0.75f) * Hash(i * 5f + j * 1.7f), W / 12f * (0.95f + 0.9f * Hash(j + i * 3f)), up + 0.16f + 0.24f * Hash(j * 2.3f + i), Level - 0.05f);
                }
                // a few lumps further out, so the bank has no straight edge
                for (int j = 0; j < 5; j++) put(Kind.Mud, Heads[i, 0] + (Hash(i * 9f + j * 3.7f) - 0.5f) * W * 1.25f, Heads[i, 1] - 0.9f - 0.9f * Hash(i * 4f + j * 2.9f), 0.16f + 0.26f * Hash(j + i * 7f), 0.12f + 0.12f * Hash(j * 5f + i), Level - 0.04f);
                put(Kind.Reeds, Heads[i, 0] + (i == 1 ? 0.42f : -0.36f) * W, Heads[i, 1] - 0.7f, 0.45f, 0.95f, Level - 0.05f);
                put(Kind.Fern, Heads[i, 0] - W * 0.44f, Heads[i, 1] - 0.4f, 0.5f, 0.7f, Level); put(Kind.Fern, Heads[i, 0] + W * 0.43f, Heads[i, 1] - 0.4f, 0.5f, 0.75f, Level);
            }
            // walls of the outer court, stepped where they fell, with trees grown over them
            float[,] walls = { { -17.2f, 9f, 1.9f, 3.4f }, { -13.6f, 9f, 1.5f, 2.5f }, { -11.2f, 9.1f, 0.8f, 1.2f }, { 12.4f, 9.4f, 0.9f, 1.3f }, { 15f, 9.4f, 1.5f, 2.7f }, { 18.6f, 9.4f, 1.9f, 3.6f } };
            for (int i = 0; i < walls.GetLength(0); i++) put(Kind.Wall, walls[i, 0], walls[i, 1], walls[i, 2], walls[i, 3], -0.3f);
            put(Kind.Tree, -14.6f, 10f, 1f, 10f, 2.0f); put(Kind.Tree, 16.4f, 10.4f, 1.1f, 10f, 2.2f);
            // pillars, standing, broken, and one fallen into its drums
            put(Kind.Pillar, -10f, 10.6f, 0.6f, 3.9f, -0.3f); put(Kind.Pillar, -2.35f, 9.4f, 0.5f, 1.5f, -0.3f); put(Kind.Pillar, 2.45f, 9.2f, 0.5f, 1.1f, -0.3f); put(Kind.Pillar, 10.6f, 9f, 0.6f, 3.2f, -0.3f);
            put(Kind.Pillar, -21f, 8.2f, 0.6f, 3.4f, -0.3f); put(Kind.Pillar, 22.6f, 8.6f, 0.6f, 3.8f, -0.3f);
            put(Kind.Drum, -4.6f, 7.3f, 0.75f, 0.9f, -0.2f); put(Kind.Drum, -6.3f, 7.6f, 0.75f, 0.9f, -0.32f); put(Kind.Drum, -8.3f, 7.3f, 0.75f, 0.9f, -0.26f); put(Kind.Drum, 9.6f, 7.2f, 0.7f, 0.85f, -0.3f);
            // reeds at the paving's edge
            for (int i = 0; i < (detail == 0 ? 8 : 16); i++)
            {
                float s = i % 2 == 0 ? roll(-15f, -8.4f) : roll(9f, 18f);
                put(Kind.Reeds, s, roll(7.4f, 8.6f), 0.6f, roll(0.9f, 1.6f), Level - 0.05f);
            }
            float[,] near = { { -9.7f, -5.7f }, { -8.3f, -6.3f }, { 6.8f, -6.6f }, { 8.3f, -6.2f }, { 9.8f, -5.6f } };
            for (int i = 0; i < near.GetLength(0); i++) put(Kind.FrontReeds, near[i, 0], near[i, 1], 0.7f, FrontHeight(near[i, 1]) * 0.9f, 0f);
            // the jungle around the clearing: trunks, then leaves, each row taller and hazier
            float[] trunks = { -25f, -18f, -11.5f, -4.5f, 2.6f, 9.5f, 15.8f, 23f, 31f };
            for (int i = 0; i < trunks.Length; i++) put(Kind.Trunk, trunks[i] + roll(-0.8f, 0.8f), roll(23f, 29f), roll(0.45f, 0.75f), 11f, -0.2f);
            float[,] rows = { { 21f, 2.8f, 2f, 3.2f }, { 28f, 3.2f, 3.4f, 5f }, { 36f, 3.8f, 5f, 6.6f } };
            for (int r = 0; r < 3; r++)
            {
                float half = 16f + rows[r, 0] * 0.75f;
                for (float s = -half; s <= half + 3f; s += rows[r, 1]) { float h = roll(rows[r, 2], rows[r, 3]); put(Kind.Leaves, s + roll(-0.8f, 0.8f), rows[r, 0] + roll(-1.2f, 1.2f), h * 0.6f, h, -0.25f); }
            }
            return l;
        }

        // ================================================================ putting it up

        readonly List<Vector4> bands = new List<Vector4>();   // carved bands that can glow: side, height, depth, width

        void Scenery(Near k, Transform root)
        {
            stone = Mat("temple_stone_dark", new Color(0.36f, 0.36f, 0.33f), new Color(1.05f, 1.15f, 1.08f), 0.16f, 0f, 1f);
            fret = Mat("fret_trim", new Color(0.45f, 0.40f, 0.32f), new Color(0.70f, 0.78f, 0.66f), 0.14f, 0f, 1f);
            var barkTex = Resources.Load<Texture2D>("Models/Nature/Textures/Bark_NormalTree");
            bark = Lit(barkTex != null ? barkTex : ProtoTextures.Bark(), barkTex != null ? new Color(0.40f, 0.46f, 0.42f) : new Color(0.38f, 0.31f, 0.23f), 0.08f);
            mud = Lit(ProtoTextures.Dirt(), new Color(0.17f, 0.145f, 0.10f), 0.25f);
            moss = Mat("grass_chinampa", new Color(0.30f, 0.38f, 0.18f), new Color(0.46f, 0.52f, 0.30f), 0.04f, 0f, 0.5f);
            var frond = CityTex.Load("foliage_frond"); if (frond == null) frond = CityTex.Frond();
            leaves = Lit(frond, new Color(0.62f, 0.74f, 0.58f), 0.05f); AlphaCut(leaves, 0.45f);
            var reed = Resources.Load<Texture2D>("Farm/grow_tule_3");
            tule = Lit(reed != null ? reed : CityTex.Frond(), new Color(0.58f, 0.66f, 0.48f), 0.05f); dark = Lit(reed != null ? reed : CityTex.Frond(), new Color(0.32f, 0.40f, 0.30f), 0.05f);
            if (reed != null) reed.wrapMode = TextureWrapMode.Clamp;
            AlphaCut(tule, 0.45f); AlphaCut(dark, 0.45f);
            k.flat.Add(leaves); k.flat.Add(tule); k.flat.Add(dark); k.flat.Add(mud); k.flat.Add(moss);

            int head = 0;
            foreach (var i in Layout(detail))
            {
                var at = At(i.side, i.y, i.depth);
                var right = StageMesh.YawRight(at, RestCamera);
                bool flip = i.seed % 2 == 0;
                Vector2 u0 = new Vector2(flip ? 1f : 0f, 0f), u1 = new Vector2(flip ? 0f : 1f, 1f);
                switch (i.kind)
                {
                    case Kind.Head:
                    {
                        var t = CityTex.Load(HeadArt[head++]);
                        if (t == null) { Stone(k[stone], new Vector3(at.x, Level, at.z), i.r, i.h * 0.8f, i.seed); break; }   // a plain boulder if the picture is missing
                        var m = Lit(t, new Color(0.86f, 0.90f, 0.86f), 0.05f); t.wrapMode = TextureWrapMode.Clamp;
                        AlphaCut(m, 0.5f); k.flat.Add(m);
                        k[m].Card(at, i.r * 2f, i.h, StageDraw.Right, Vector2.zero, Vector2.one);
                        break;
                    }
                    case Kind.Mud: Stone(k[i.seed % 4 == 1 && i.h < 0.6f ? moss : mud], at, i.r, i.h, i.seed); break;
                    case Kind.Wall:
                        StageDraw.Block(k[stone], i.side, i.y, i.depth, i.r * 2f, i.h, 1.1f, 2.2f);
                        StageDraw.Block(k[moss], i.side + 0.05f, i.y + i.h - 0.03f, i.depth, i.r * 2f + 0.05f, 0.11f, 1.18f, 1.6f);
                        if (i.h > 2f) Band(k, i.side, i.y + i.h * 0.62f, i.depth, i.r * 2f + 0.02f, 0.5f, 1.14f);
                        break;
                    case Kind.Pillar:
                        StageDraw.Block(k[stone], i.side, i.y, i.depth, i.r * 2.7f, 0.5f, i.r * 2.7f, 1.6f); StageDraw.Block(k[stone], i.side, i.y + 0.5f, i.depth, i.r * 2f, i.h - 0.5f, i.r * 2f, 1.6f);
                        if (i.h > 1.4f) Band(k, i.side, i.y + i.h * 0.66f, i.depth, i.r * 2f + 0.1f, 0.42f, i.r * 2f + 0.1f);
                        // the break on top isn't level
                        k[stone].Box(at + new Vector3(0f, i.h, 0f), new Vector3(i.r * 1.75f, 0.3f, i.r * 1.75f), Quaternion.Euler(9f, 38f, -8f), 1.6f);
                        break;
                    case Kind.Drum:
                    {
                        var lie = Quaternion.Euler(0f, 120f + (i.seed * 37 % 40 - 20), 0f) * Quaternion.Euler(90f, 0f, 0f);
                        k[stone].Frustum(At(i.side - i.r, i.y + i.h * 0.5f, i.depth), i.h * 0.5f, i.h * 0.48f, i.r * 1.8f, 14, 1.8f, true, lie);
                        break;
                    }
                    case Kind.Tree: Rooted(k, i); break;
                    case Kind.Reeds: k[tule].Card(at, i.h * 0.85f, i.h, right, u0, u1); break;
                    case Kind.FrontReeds: k[dark].Card(at, i.h * 1.1f, i.h, right, u0, u1); break;
                    case Kind.Leaves: k[leaves].Card(at, i.r * 2f, i.h, right, u0, u1); break;
                    case Kind.Trunk: k[bark].Frustum(at, i.r * 1.5f, i.r, 1.4f, 8, 2.6f, false, Quaternion.identity); k[bark].Frustum(at + new Vector3(0f, 1.38f, 0f), i.r, i.r * 0.8f, i.h - 1.4f, 8, 2.6f, false, Quaternion.identity); break;
                    case Kind.Fern: if (!Nature(k, "Fern_1", at, i.turn, i.h, i.r * 2f, false)) k[leaves].Card(at, i.r * 2f, i.h, right, u0, u1); break;
                }
            }
        }

        /// <summary>A carved band around a wall or pillar.</summary>
        void Band(Near k, float side, float y, float depth, float w, float h, float d)
        {
            StageDraw.Block(k[fret], side, y, depth, w, h, d, h * 2f, true);
            bands.Add(new Vector4(side, y, depth - d * 0.5f - 0.02f, w)); bandHigh.Add(h);
        }
        readonly List<float> bandHigh = new List<float>();

        /// <summary>A strangler tree sitting on a wall, its roots running down over the stones into the water.</summary>
        void Rooted(Near k, Item i)
        {
            k[bark].Frustum(At(i.side, i.y - 0.6f, i.depth), i.r * 1.7f, i.r, 1.6f, 10, 2.4f, false, Quaternion.identity);
            k[bark].Frustum(At(i.side, i.y + 0.98f, i.depth), i.r, i.r * 0.8f, i.h, 10, 2.4f, false, Quaternion.identity);
            for (int j = 0; j < (detail == 0 ? 6 : 9); j++)
            {
                float reach = (j - 4f) * 0.72f + 0.4f * (Hash(i.seed + j) - 0.5f), front = i.depth - 1.7f - 0.35f * Hash(i.seed * 2f + j);
                var path = new Vector3[6];
                path[0] = At(i.side + reach * 0.2f, i.y + 0.7f, i.depth - 0.4f);
                path[1] = At(i.side + reach * 0.55f, i.y + 0.55f - 0.1f * Mathf.Abs(reach), i.depth - 0.9f);
                for (int n = 2; n < 5; n++) path[n] = At(i.side + reach * (0.5f + n * 0.2f) + 0.22f * (Hash(j * 3f + n) - 0.5f), Mathf.Lerp(i.y + 0.4f, 0.1f, (n - 1) / 3.2f), Mathf.Lerp(i.depth - 1.25f, front, (n - 1) / 3f));
                path[5] = At(i.side + reach * 1.6f, Level - 0.25f, front - 0.35f);
                StageDraw.Tube(k[bark], path, 0.26f - 0.012f * j, 0.08f, 6, 1.2f);
            }
        }

        // ---------------------------------------------------------------- what the water gives back

        /// <summary>The heads upside down on the black water, where the eye would see them; a dark pool at each one's foot.</summary>
        void Mirror(Transform root)
        {
            var pools = new StageMesh.Builder(); float y = Level + 0.03f;
            float high = RestCamera.y - Level, back = 18.35f;      // the eye: this far above the water, this far in front of depth 0
            for (int i = 0; i < Heads.GetLength(0); i++)
            {
                float side = Heads[i, 0], d = Heads[i, 1], H = Heads[i, 2], W = H * Heads[i, 4], sunk = Heads[i, 3];
                StageDraw.Lie(pools, side, y - 0.01f, d - 0.5f, W * 1.35f, 2.2f, Fogged(new Color(0.01f, 0.02f, 0.02f, 0.70f), At(side, 0f, d)));
                var t = CityTex.Load(HeadArt[i]);
                if (t == null) continue;
                var b = new StageMesh.Builder();
                const int N = 5; float most = look.mood == StageMood.Mist ? 0.22f : 0.38f;
                for (int j = 0; j < N; j++)
                {
                    float h0 = (1f - sunk) * H * j / N, h1 = (1f - sunk) * H * (j + 1) / N, k0 = high / (high + h0), k1 = high / (high + h1);
                    float d0 = (d + back) * k0 - back, d1 = (d + back) * k1 - back, v0 = sunk + h0 / H, v1 = sunk + h1 / H;
                    int n = b.Count;
                    b.Quad(At((side - W * 0.5f) * k1, y, d1), At((side - W * 0.5f) * k0, y, d0), At((side + W * 0.5f) * k0, y, d0), At((side + W * 0.5f) * k1, y, d1), new Vector2(0f, v1), new Vector2(0f, v0), new Vector2(1f, v0), new Vector2(1f, v1));
                    var c0 = Lying(new Color(0.62f, 0.68f, 0.64f), most * (1f - j / (float)N)); var c1 = c0; c1.a = most * (1f - (j + 1) / (float)N);
                    b.col[n] = c1; b.col[n + 1] = c0; b.col[n + 2] = c0; b.col[n + 3] = c1;
                }
                mirrors.Add(Piece("Reflection", b.ToMesh("Reflection" + i), Unlit(t, Color.white, 2002), root, false).transform);
            }
            // light and shade lying over the stones
            for (int i = 0; i < (detail == 0 ? 8 : 18); i++)
            {
                float w = Roll(1.8f, 4.6f);
                StageDraw.Lie(pools, Roll(-14f, 17f), 0.012f, Roll(-5f, 5f), w, w * Roll(0.3f, 0.5f), i % 2 == 0 ? new Color(0.02f, 0.04f, 0.03f, 0.36f) : new Color(Sun.color.r, Sun.color.g, Sun.color.b, look.hour == StageHour.Night || look.mood == StageMood.Mist ? 0.08f : 0.16f));
            }
            Piece("Pools", pools.ToMesh("Pools"), Unlit(SoftDotTexture(), Color.white, 2001), root, false);
        }
        readonly List<Transform> mirrors = new List<Transform>();

        // ---------------------------------------------------------------- the carvings wake

        Material glow;

        void Glow(Transform root)
        {
            // only when it gets dark and the air is clear (7-4): jade light in the carved bands, breathing slowly
            if (look.mood != StageMood.Clear || (look.hour != StageHour.Dusk && look.hour != StageHour.Night)) return;
            var t = CityTex.Load("fret_trim"); var b = new StageMesh.Builder();
            for (int i = 0; i < bands.Count; i++)
                StageDraw.Panel(b, bands[i].x, bands[i].y, bands[i].z, bands[i].w, bandHigh[i], new Vector2(0f, 0f), new Vector2(bands[i].w / (bandHigh[i] * 2f), 1f), Color.white);
            glow = Unlit(t != null ? (Texture)t : SoftDotTexture(), Jade, 2990);
            Piece("CarvingGlow", b.ToMesh("CarvingGlow"), glow, root, false);
        }

        static Color Jade { get { return new Color(0.50f, 2.1f, 1.45f, 0.5f); } }

        // ================================================================ what moves

        Drift[] rings, glints, banks;
        StageMesh.QuadBatch ringB, glintB, bankB;
        Color ringTint, glintTint;

        Drift[] Scatter(int n, float s0, float s1, float d0, float d1, float v0, float v1, float z0, float z1)
        {
            var a = new Drift[n];
            for (int i = 0; i < n; i++) a[i] = new Drift { p = new Vector3(Roll(s0, s1), Level + 0.05f, Roll(d0, d1)), speed = Roll(v0, v1), phase = Roll(0f, 6.28f), size = Roll(z0, z1) };
            System.Array.Sort(a, (p, q) => q.p.z.CompareTo(p.p.z));
            return a;
        }

        void Effects(Transform root)
        {
            var soft = SoftDotTexture();
            FireEffects(root, detail);
            MakeMotes(root, detail == 0 ? 14 : 34, soft);
            // rings opening on the water, some right at the heads; threads of light on it
            rings = Scatter(detail == 0 ? 8 : 18, -13f, 15f, 8f, 18f, 0.09f, 0.18f, 1.2f, 2.8f);
            for (int i = 0; i < rings.Length; i += 3) { int h = i / 3 % Heads.GetLength(0); rings[i].p.x = Heads[h, 0] + Roll(-1.5f, 1.5f); rings[i].p.z = Heads[h, 1] - 1.2f; }
            ringTint = Lying(new Color(0.80f, 0.92f, 0.88f)); ringB = Batch("Rings", rings.Length, Unlit(FarmArt.Ripple(), Color.white, 2002), root);
            glints = Scatter(detail == 0 ? 16 : 40, -16f, 19f, 7.6f, 26f, 0.4f, 1.0f, 0.8f, 2.2f);
            glintTint = Color.Lerp(Sun.color, FogColor, 0.4f); glintB = Batch("Glints", glints.Length, Unlit(soft, Color.white, 2002), root);
            if (look.mood == StageMood.Mist || look.hour == StageHour.Dawn || look.hour == StageHour.Dusk)
            {
                var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank");
                banks = Scatter(detail == 0 ? 5 : 11, -22f, 26f, 8.6f, 24f, 0.15f, 0.4f, 8f, 15f);
                for (int i = 0; i < banks.Length; i++) banks[i].p.y = Level - Roll(0.2f, 0.7f);
                bankB = Batch("MistBanks", banks.Length, Unlit(t != null ? t : soft, new Color(1.3f, 1.3f, 1.3f, 1f), 2992), root);
            }
            Tick(0f, 0f, null);
        }

        static void Flat(StageMesh.QuadBatch q, int i, Vector3 mid, float w, float d, Color c) { q.SetLean(i, mid - StageDraw.Away * (d * 0.5f), w, 0f, StageDraw.Right, StageDraw.Away * d, c); }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            if (water != null) water.mainTextureOffset = new Vector2(Mathf.Repeat(-time * 0.006f, 1f), Mathf.Repeat(time * 0.004f + 0.006f * Mathf.Sin(time * 0.3f), 1f));
            for (int i = 0; i < mirrors.Count; i++) mirrors[i].localPosition = StageDraw.Right * (0.035f * Mathf.Sin(time * 0.8f + i * 2f));
            if (glow != null)
            {
                // a slow swell with a second, weaker beat after it, like a hum
                float beat = 0.5f + 0.5f * Mathf.Sin(time * 1.5f), after = Mathf.Max(0f, Mathf.Sin(time * 1.5f - 1.3f));
                var c = Jade; c.a = 0.16f + 0.50f * beat * beat + 0.12f * after; glow.color = c;
            }
            if (ringB != null)
            {
                for (int i = 0; i < rings.Length; i++)
                {
                    var f = rings[i];
                    float cyc = time * f.speed + f.phase, life = cyc - Mathf.Floor(cyc), turn = Mathf.Floor(cyc), w = f.size * (0.15f + life);
                    float s = f.p.x + (i % 3 == 0 ? 0f : (Hash(turn + i * 3.1f) - 0.5f) * 6f);
                    var c = ringTint; var at = At(s, f.p.y, f.p.z); c = Fogged(c, at); c.a = 0.5f * (1f - life) * Mathf.Clamp01(life * 8f);
                    Flat(ringB, i, at, w, w, c);
                }
                ringB.Apply();
            }
            if (glintB != null)
            {
                for (int i = 0; i < glints.Length; i++)
                {
                    var f = glints[i];
                    float a = Mathf.Max(0f, Mathf.Sin(time * 1.3f * f.speed + f.phase));
                    var c = glintTint; c.a = 0.30f * a * a;
                    Flat(glintB, i, At(f.p.x + 0.3f * Mathf.Sin(time * 0.25f + f.phase), f.p.y - 0.01f, f.p.z), f.size, 0.10f, c);
                }
                glintB.Apply();
            }
            if (bankB != null)
            {
                float most = look.mood == StageMood.Mist ? 0.55f : 0.24f;
                for (int i = 0; i < banks.Length; i++)
                {
                    var f = banks[i];
                    float s = -28f + Mathf.Repeat(f.p.x + 28f + time * f.speed, 60f);
                    var at = At(s, f.p.y, f.p.z);
                    bankB.Set(i, at, f.size, f.size * 0.2f, StageMesh.YawRight(at, eye), new Color(FogColor.r, FogColor.g, FogColor.b, most * Mathf.Clamp01((s + 28f) / 8f) * Mathf.Clamp01((32f - s) / 8f)));
                }
                bankB.Apply();
            }
        }

        protected override void Disposed() { ringB = glintB = bankB = null; water = glow = null; mirrors.Clear(); }
    }
}
