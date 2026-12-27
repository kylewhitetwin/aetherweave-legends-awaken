using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The mountains, in three looks (Kyle, 27 Dec: a stage per region). The road: fitted stone on a ledge, with terraced
    /// slopes across the drop. The rope bridge: fought on the bridge itself, planks and rope over a gorge. The high pass: a
    /// paved shelf in light snow, the summit of both towers too. The camera never sees sky, so height is shown downward: the
    /// floor ends, and beyond it lie a sea of cloud far below, peaks that only just reach through it, and cloud drifting past
    /// underneath. Layout decides where everything stands (tests check it), then Build puts it up, like the other places.
    /// </summary>
    public class MountainStage : StagePlace
    {
        enum Kind { Pine, Shoulder, Rock, Wall, Post, Cairn, Drift, Fire, Camp, Banner, Tuft, FrontTuft, Pylon, Column }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y, turn; public int seed; }

        /// <summary>The places this class builds.</summary>
        public static bool Mine(StageKind k) { return k == StageKind.Mountains || k == StageKind.RopeBridge || k == StageKind.HighPass; }

        StageChoice look;
        bool Bridge { get { return look.kind == StageKind.RopeBridge; } }
        bool High { get { return look.kind == StageKind.HighPass; } }
        /// <summary>The Wind of Knives (Kemmet's Night of the Weighing): the high pass in a storm at night.</summary>
        bool Knives { get { return High && look.hour == StageHour.Night && look.mood == StageMood.Storm; } }
        bool Dark { get { return look.hour == StageHour.Night || look.hour == StageHour.Dusk; } }
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        const float Edge = 7.4f;                              // where the ground stops
        const float BridgeNear = -5.7f, BridgeFar = 6.5f;     // the bridge's two sides
        const float CloudY = -13f;                            // the cloud sea

        public static MountainStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new MountainStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(210 + (int)look.kind);
            if (s.Knives) s.stormSlant = 3.4f;
            s.Air(root, quality);
            s.TakeSavedLight(look);
            s.Tint();
            s.modelTint = s.High ? new Color(0.78f, 0.86f, 0.84f) : new Color(0.76f, 0.82f, 0.70f);
            var k = new Near();
            s.Surfaces(k);
            s.Beyond(k, root);
            if (s.Bridge) s.BridgeFloor(k); else s.Ledge(k);
            s.Scenery(k, root, quality);
            s.AddSavedProps(k, root, look.kind, quality);
            k.Emit(s, "MountainNear", root);
            s.Painted(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        float veil;            // how far mist or smoke hides the peaks
        Color cloud, sky;      // the cloud sea, lit by this hour; and what lies past the last peaks

        void Air(Transform root, int quality)
        {
            Color sun; float power, tilt, turn = 60f;
            Grade = new RenderKit.Grade
            {
                exposure = 0.05f, contrast = 13f, saturation = 2f, temperature = -2f, tint = 0f,
                bloom = 0.6f, bloomThreshold = 0.95f, vignette = 0.26f,
                filter = new Color(0.98f, 0.99f, 1f),
                splitShadows = new Color(0.42f, 0.48f, 0.60f), splitHighlights = new Color(0.58f, 0.56f, 0.48f), splitBalance = -10f
            };
            switch (look.hour)
            {
                case StageHour.Dawn:
                    sun = new Color(1f, 0.80f, 0.64f); power = 1.05f; tilt = 18f;
                    AmbientSky = new Color(0.54f, 0.60f, 0.76f); AmbientEquator = new Color(0.58f, 0.54f, 0.58f); AmbientGround = new Color(0.34f, 0.32f, 0.36f);
                    FogColor = new Color(0.86f, 0.76f, 0.76f); cloud = new Color(0.95f, 0.82f, 0.79f); Grade.temperature = 2f;
                    moteTint = new Color(1f, 0.92f, 0.82f);
                    break;
                case StageHour.Dusk:
                    sun = new Color(1f, 0.64f, 0.42f); power = 1.05f; tilt = 15f;
                    AmbientSky = new Color(0.46f, 0.46f, 0.64f); AmbientEquator = new Color(0.55f, 0.45f, 0.48f); AmbientGround = new Color(0.28f, 0.25f, 0.29f);
                    FogColor = new Color(0.76f, 0.56f, 0.52f); cloud = new Color(0.88f, 0.64f, 0.56f); Grade.temperature = 6f; Grade.vignette = 0.32f;
                    moteTint = new Color(1f, 0.78f, 0.52f);
                    break;
                case StageHour.Night:
                    sun = new Color(0.60f, 0.74f, 1f); power = 0.62f; tilt = 40f;
                    AmbientSky = new Color(0.25f, 0.32f, 0.52f); AmbientEquator = new Color(0.23f, 0.28f, 0.42f); AmbientGround = new Color(0.15f, 0.17f, 0.24f);
                    FogColor = new Color(0.17f, 0.23f, 0.38f); cloud = new Color(0.27f, 0.35f, 0.54f); Grade.temperature = -6f; Grade.vignette = 0.34f;
                    moteTint = new Color(0.70f, 0.84f, 1f);
                    break;
                default:
                    sun = new Color(1f, 0.96f, 0.86f); power = 1.25f; tilt = 40f;
                    AmbientSky = new Color(0.60f, 0.68f, 0.82f); AmbientEquator = new Color(0.60f, 0.63f, 0.68f); AmbientGround = new Color(0.38f, 0.38f, 0.40f);
                    FogColor = new Color(0.66f, 0.75f, 0.86f); cloud = new Color(0.79f, 0.84f, 0.90f); sky = new Color(0.60f, 0.74f, 0.90f);   // held down, with some blue, so white hair and white Ultimates stand out
                    moteTint = new Color(1f, 1f, 0.96f);
                    break;
            }
            FogStart = 38f; FogEnd = 150f;
            if (look.hour != StageHour.Day) sky = cloud;
            if (look.mood == StageMood.Mist)
            {
                FogColor = Color.Lerp(FogColor, new Color(0.76f, 0.81f, 0.86f), look.hour == StageHour.Night ? 0.3f : 0.7f); cloud = Color.Lerp(cloud, FogColor, 0.85f); FogStart = 20f; FogEnd = 84f;
                power *= 0.72f; Grade.saturation -= 6f; moteTint = new Color(0.9f, 0.96f, 1f);
            }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War)
            {
                bool war = look.mood == StageMood.War, night = look.hour == StageHour.Night;
                var smoke = war ? new Color(0.60f, 0.36f, 0.27f) : new Color(0.62f, 0.55f, 0.53f);
                FogColor = Color.Lerp(FogColor, smoke, night ? 0.4f : 0.6f); cloud = Color.Lerp(cloud, smoke, night ? 0.3f : 0.4f); FogStart = 30f; FogEnd = 115f;
                power *= 0.88f; Grade.contrast += 3f; moteFall = true; moteTint = war ? new Color(1f, 0.52f, 0.24f) : new Color(0.62f, 0.58f, 0.55f);
            }
            else if (look.mood == StageMood.Storm) cloud = StormCloud(cloud, look.hour);
            if (look.mood != StageMood.Clear) sky = cloud;
            ClearColor = sky;
            MakeSun(root, quality, sun, power, tilt, turn, 0.6f);
        }

        /// <summary>A colour laid lightly over the light, the cloud and the fog (Prism Spire). The fighters keep their own colours.</summary>
        void Tint()
        {
            if (look.tint.a <= 0f) return;
            var t = look.tint; float top = Mathf.Max(0.01f, Mathf.Max(t.r, Mathf.Max(t.g, t.b)));
            t = new Color(t.r / top, t.g / top, t.b / top);   // as bright as white, so the place doesn't darken
            Sun.color = Color.Lerp(Sun.color, t, 0.22f);
            AmbientSky = Color.Lerp(AmbientSky, AmbientSky * t, 0.28f); AmbientEquator = Color.Lerp(AmbientEquator, AmbientEquator * t, 0.28f);
            cloud = Color.Lerp(cloud, cloud * t, 0.24f); sky = Color.Lerp(sky, sky * t, 0.24f); FogColor = Color.Lerp(FogColor, FogColor * t, 0.24f); ClearColor = Color.Lerp(ClearColor, ClearColor * t, 0.24f);
            moteTint = t;
        }

        // ================================================================ surfaces

        Material paving, stone, rock, wood, rope, turf, snow, bed, cloth, gold;

        void Surfaces(Near k)
        {
            paving = Mat("stone_paving", new Color(0.62f, 0.62f, 0.62f), High ? new Color(0.62f, 0.72f, 0.92f) : new Color(0.68f, 0.73f, 0.84f), 0.1f, 0f, 1f);
            stone = Mat("stone_block_wall", new Color(0.58f, 0.57f, 0.56f), High ? new Color(0.50f, 0.66f, 0.84f) : new Color(0.62f, 0.72f, 0.80f), 0.08f, 0f, 1f);
            rock = Lit(ProtoTextures.Rock(), High ? new Color(0.66f, 0.70f, 0.78f) : new Color(0.60f, 0.58f, 0.55f), 0.06f);
            wood = Mat("wood_planks", new Color(0.45f, 0.32f, 0.22f), new Color(0.86f, 0.80f, 0.74f), 0.06f, 0f, 1f);
            rope = Lit(ProtoTextures.Sand(), new Color(0.74f, 0.62f, 0.42f), 0.03f);
            turf = Mat("grass_chinampa", new Color(0.36f, 0.44f, 0.24f), new Color(0.74f, 0.72f, 0.48f), 0.04f, 0f, 0.6f);
            snow = Lit(ProtoTextures.Sand(), look.hour == StageHour.Day ? new Color(0.68f, 0.73f, 0.83f) : new Color(0.80f, 0.85f, 0.94f), 0.16f);
            k.flat.Add(turf);
        }
        Material Bed() { if (bed == null) { bed = Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f); RenderKit.Emit(bed, new Color(3.2f, 1.45f, 0.35f)); } return bed; }

        // ================================================================ what lies beyond the edge

        void Beyond(Near k, Transform root)
        {
            // the cloud sea and the peaks standing in it: one unlit mesh, painted far to near
            var b = new StageMesh.Builder(); var solid = new Vector2(0.5f, 0.5f);
            var deep = Color.Lerp(cloud, new Color(cloud.r * 0.36f, cloud.g * 0.45f, cloud.b * 0.60f), 0.85f); deep.a = 1f; cloud.a = 1f; sky.a = 1f;
            // looking straight down it is darker (the valley shows through); far off it is all light
            b.ColoredQuad(At(-900f, CloudY - 6f, 420f), At(-900f, CloudY - 6f, 1500f), At(900f, CloudY - 6f, 1500f), At(900f, CloudY - 6f, 420f), sky, sky, sky, sky, solid);
            b.ColoredQuad(StagePlace.At(-900f, CloudY - 6f, 130f), StagePlace.At(-900f, CloudY - 6f, 420f), StagePlace.At(900f, CloudY - 6f, 420f), StagePlace.At(900f, CloudY - 6f, 130f), cloud, sky, sky, cloud, solid);
            var dn = Color.Lerp(deep, cloud, 0.7f);
            float y = CloudY - 6f; float[] at = { -60f, 14f, 46f, 130f }; Color[] shade = { deep, deep, dn, cloud };
            for (int i = 0; i < 3; i++) b.ColoredQuad(At(-300f, y, at[i]), At(-300f, y, at[i + 1]), At(300f, y, at[i + 1]), At(300f, y, at[i]), shade[i], shade[i + 1], shade[i + 1], shade[i], solid);
            if (Bridge)
            {
                // a river's pale thread at the bottom of the gorge, winding toward us under the planks
                var water = Color.Lerp(deep, cloud, 0.55f);
                for (int i = 0; i < 12; i++)
                {
                    float d0 = -14f + i * 6f, d1 = d0 + 6f, s0 = 1f + 4f * Mathf.Sin(i * 0.7f), s1 = 1f + 4f * Mathf.Sin((i + 1) * 0.7f);
                    b.ColoredQuad(At(s0 - 1.6f, y + 0.1f, d0), At(s1 - 1.6f, y + 0.1f, d1), At(s1 + 1.6f, y + 0.1f, d1), At(s0 + 1.6f, y + 0.1f, d0), water, water, water, water, solid);
                }
            }
            veil = look.mood == StageMood.Mist ? 0.62f : look.mood == StageMood.Storm ? 0.5f : look.mood == StageMood.Clear ? 0f : 0.25f;
            var far = Color.Lerp(new Color(0.40f, 0.47f, 0.60f), cloud, 0.62f); var mid = Color.Lerp(new Color(0.34f, 0.40f, 0.50f), cloud, 0.42f); var near = Color.Lerp(new Color(0.30f, 0.34f, 0.40f), cloud, 0.24f);
            float dim = look.hour == StageHour.Night ? 0.5f : look.hour == StageHour.Dusk ? 0.85f : 1f;
            Peaks(b, 128f, -9.5f, -1.6f, Shade(far, dim), 8f, 5, solid);
            Peaks(b, 98f, -9f, 0.6f, Shade(mid, dim), 6.5f, 12, solid);
            if (detail > 0) Peaks(b, 72f, -12f, 0.2f, Shade(near, dim), 5.5f, 31, solid);
            Piece("CloudSea", b.ToMesh("CloudSea"), Unlit(SoftDotTexture(), Color.white, 1800), root, false);

            if (Bridge) Gorge(k); else Slopes(k);
            if (High && look.mood == StageMood.Smoke) Pyramid(k);
        }

        static Color Shade(Color c, float dim) { return new Color(c.r * dim, c.g * dim, c.b * dim, 1f); }

        /// <summary>A row of peaks rising out of the cloud at this depth: creased faces in sun and shade, snow of uneven depth on top.</summary>
        void Peaks(StageMesh.Builder b, float depth, float low, float high, Color rockCol, float step, int seed, Vector2 uv)
        {
            float half = depth * 0.95f + 40f, foot = CloudY - 5f;
            bool night = look.hour == StageHour.Night;
            var white = Color.Lerp(cloud, Color.white, night ? 0.12f : look.mood == StageMood.Storm ? 0.18f : look.hour == StageHour.Day ? 0.35f : 0.6f); var blue = Color.Lerp(white, rockCol, 0.38f); white.a = blue.a = 1f;
            var lit = Color.Lerp(rockCol, Sun.color, night ? 0.05f : 0.17f); lit.a = 1f;
            float hide = Mathf.Clamp01(veil * depth / 98f);       // the further, the paler: these are unlit, so the fog can't do it
            white = Color.Lerp(white, cloud, hide); blue = Color.Lerp(blue, cloud, hide); lit = Color.Lerp(lit, cloud, hide); rockCol = Color.Lerp(rockCol, cloud, hide);
            const int Folds = 8;
            for (float s = -half; s < half; s += step * 2f)
            {
                int i = Mathf.RoundToInt(s / step) + seed * 17;
                float h = Mathf.Lerp(low, high, Hash(i * 1.37f)), w = step * (1.5f + Hash(i * 2.11f) * 1.5f), at = s + (Hash(i * 3.3f) - 0.5f) * step, z = depth + Hash(i * 0.7f) * 8f;
                float side = at + (Hash(i * 5.1f) - 0.5f) * w * 0.5f;                 // the top stands off centre
                var top = At(side, h, z);
                for (int j = 0; j < Folds; j++)
                {
                    // each crease runs from the top to the cloud; two bends in it, and its own snow line
                    float e = i * 7.3f + j * 1.9f, e1 = e + 1.9f; bool sunny = (j % 2 == 0) == (j < Folds / 2);
                    var body = sunny ? lit : Color.Lerp(rockCol, lit, j < Folds / 2 ? 0.35f : 0f); var cap = sunny ? white : blue;
                    Vector3 a1 = Crease(at, side, w, h, z, j, 0.24f + 0.26f * Hash(e), foot, e), b1 = Crease(at, side, w, h, z, j + 1, 0.24f + 0.26f * Hash(e1), foot, e1);
                    Vector3 a2 = Crease(at, side, w, h, z, j, 1f, foot, e), b2 = Crease(at, side, w, h, z, j + 1, 1f, foot, e1);
                    b.ColoredQuad(a1, top, top, b1, cap, cap, cap, cap, uv);
                    b.ColoredQuad(a2, a1, b1, b2, cloud, body, body, cloud, uv);
                }
            }
        }

        /// <summary>A point on crease j of a peak, t of the way down from its top.</summary>
        static Vector3 Crease(float at, float side, float w, float h, float z, int j, float t, float foot, float e)
        {
            float across = at + w * (j / 4f - 1f) + (Hash(e * 1.7f) - 0.5f) * w * 0.12f;
            return At(Mathf.Lerp(side, across, t), Mathf.Lerp(h, foot, Mathf.Pow(t, 0.86f)), z - 0.3f * t);
        }

        /// <summary>
        /// A standing mass of rock, wider at the foot, its sides cracked and uneven, from the foot at "at" up to h. Its top (and the
        /// upper part of its sides, from ring capFrom) is covered with the second material: grass on a cliff, snow on a crag.
        /// </summary>
        static void Crag(StageMesh.Builder body, StageMesh.Builder cover, Vector3 at, float foot, float top, float h, int rings, int seg, int capFrom, int seed)
        {
            System.Func<int, int, Vector3> p = (y, x) =>
            {
                x = x % seg; float t = y / (float)rings, a = (x + 0.3f * Hash(seed + y * 3.1f + x)) * 2f * Mathf.PI / seg;
                float r = Mathf.Lerp(foot, top, Mathf.Pow(t, 0.8f)) * (0.84f + 0.30f * Hash(seed * 1.3f + x * 2.7f + y * 0.9f));
                return at + new Vector3(Mathf.Sin(a) * r, h * (t + (y == 0 ? 0f : 0.10f * (Hash(seed + x * 1.9f + y * 5.3f) - 0.5f))), Mathf.Cos(a) * r);
            };
            for (int y = 0; y < rings; y++)
                for (int x = 0; x < seg; x++)
                {
                    float u0 = x * 1.6f, u1 = u0 + 1.6f, v0 = y * 1.1f, v1 = v0 + 1.1f;
                    (y >= capFrom ? cover : body).Quad(p(y, x + 1), p(y + 1, x + 1), p(y + 1, x), p(y, x), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1), new Vector2(u0, v0));
                }
            var mid = at + new Vector3(0f, h * 1.02f, 0f);
            for (int x = 0; x < seg; x++) cover.Quad(p(rings, x + 1), mid, p(rings, x), p(rings, x), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f));
        }

        /// <summary>A hill cut into terraces: round steps of wall and green, each a little smaller and off centre.</summary>
        void Hill(Near k, float side, float depth, float foot, float wide, int steps, float rise, float shrink, int seed)
        {
            for (int i = 0; i < steps; i++)
            {
                float r = wide - i * shrink; if (r < 1.5f) break;
                var c = At(side + (Hash(seed + i * 1.7f) - 0.5f) * shrink * 0.8f, foot + i * rise, depth + (Hash(seed + i * 2.9f) - 0.5f) * shrink * 0.8f);
                var turn = Quaternion.Euler(0f, 360f * Hash(seed + i * 0.61f), 0f);
                k[stone].Frustum(c, r, r - 0.25f, rise, 18, r * 1.9f, false, turn);
                k[turf].Frustum(c + new Vector3(0f, rise - 0.12f, 0f), r + 0.02f, r - 0.12f, 0.16f, 18, r * 0.8f, true, turn);
            }
        }

        /// <summary>Across the drop, left and right with the middle open to the cloud: terraced hills, or crags in snow on the high pass.</summary>
        void Slopes(Near k)
        {
            if (High)
            {
                Crag(k[rock], k[snow], At(-29f, CloudY - 3f, 32f), 17f, 0.6f, 19.2f, 7, 13, 5, 3); Crag(k[rock], k[snow], At(-17f, CloudY - 3f, 41f), 11f, 0.4f, 15.6f, 7, 11, 5, 11);
                Crag(k[rock], k[snow], At(35f, CloudY - 3f, 34f), 18f, 0.6f, 19.6f, 7, 13, 5, 23); Crag(k[rock], k[snow], At(24f, CloudY - 3f, 46f), 11f, 0.4f, 15f, 7, 11, 5, 31);
            }
            else
            {
                int n = detail == 0 ? 8 : 9;
                Hill(k, -31f, 36f, CloudY - 1f, 25f, n, 1.85f, 2.35f, 4); Hill(k, 37f, 39f, CloudY - 1f, 27f, n, 1.85f, 2.35f, 9);
                Hill(k, -17f, 47f, CloudY - 3f, 17f, 6, 1.7f, 2.5f, 15); Hill(k, 21f, 53f, CloudY - 2.5f, 18f, 6, 1.7f, 2.6f, 21);
                Hill(k, -5f, 58f, CloudY - 4f, 15f, 4, 1.7f, 2.9f, 27);
            }
            // rough ground tumbling away just past the edge
            for (int i = 0; i < 9; i++) Stone(k[rock], At(-20f + i * 5.4f + Hash(i) * 2f, -3.4f - Hash(i * 2f) * 1.6f, Edge + 2f + Hash(i * 3f) * 2f), 2.2f + Hash(i * 4f) * 1.4f, 2.2f + Hash(i * 5f), i + 40);
        }

        /// <summary>The gorge: cliffs with grass on top, stepping away on both sides, sheer down into the cloud.</summary>
        void Gorge(Near k)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 5; i++)
                {
                    float depth = 15f + i * 9.5f, side = s * (20f + i * 3.4f + 3f * Hash(i * 1.3f + s)) + 1f, h = 21.5f - i * 0.7f - 2.4f * Hash(i * 2.1f + s * 3f);
                    Crag(k[rock], k[turf], At(side, -19f, depth), 11.5f, 7.6f, h, 6, 12, 6, i * 5 + s * 2 + 7);
                }
            // the near sides, under the picture's foot
            Crag(k[rock], k[turf], At(-20f, -19f, -13f), 10f, 7f, 16f, 5, 11, 5, 61); Crag(k[rock], k[turf], At(18f, -19f, -13f), 9f, 6f, 15f, 5, 11, 5, 67);
        }

        /// <summary>The great pyramid in its plain below, seen from the pass (10-4), before the smoke is drawn.</summary>
        void Pyramid(Near k)
        {
            for (int i = 0; i < 5; i++) k[stone].Box(At(3f, -12.2f + i * 1.7f, 62f), new Vector3(24f - i * 4.4f, 1.7f, 18f - i * 3.2f), Quaternion.Euler(0f, 38f, 0f), 3f);
        }

        // ================================================================ the floors

        void Ledge(Near k)
        {
            StageDraw.Floor(k[paving], -60f, 70f, -14f, Edge, 0f, 1.8f);
            // the ledge's own face, for the shots that look along it
            StageDraw.Block(k[stone], 5f, -3f, Edge - 0.2f, 130f, 2.98f, 0.5f, 1.8f);
        }

        void BridgeFloor(Near k)
        {
            float mid = (BridgeNear + BridgeFar) * 0.5f, deep = BridgeFar - BridgeNear;
            // planks laid across the way, uneven, with gaps; stone landings beyond the picture's sides
            for (int i = 0; i < 88; i++)
            {
                float w = 0.56f, side = -23.4f + i * w;
                float drop = -0.07f + 0.018f * (i * 7 % 5), shift = 0.10f * (i * 5 % 4 - 1.5f);
                k[wood].Box(At(side + w * 0.5f, drop, mid + shift), new Vector3(w - 0.05f, 0.11f, deep - 0.3f), Quaternion.Euler(0f, 30f + (i * 11 % 5 - 2) * 0.25f, 0f), 1.5f);
            }
            // four great ropes under the planks, and the hand ropes with their lacing
            float[] under = { BridgeNear + 0.5f, -2f, 2.4f, BridgeFar - 0.5f };
            foreach (var d in under) Rope(k, d, 0f, -0.26f, 0.13f, 0f);
            Rope(k, BridgeFar - 0.05f, 1.25f, 0f, 0.09f, 0.9f); Rope(k, BridgeFar - 0.05f, 0.62f, 0f, 0.05f, 0.45f);
            Rope(k, BridgeNear + 0.1f, 0.62f, 0f, 0.07f, 0f);
            for (int i = 0; i < 40; i++)
            {
                // lacing: slanting cords from the hand rope to the planks, leaning one way and then the other
                float s = -23f + i * 1.24f, y = Sag(s, 1.25f, 0.9f), lean = i % 2 == 0 ? 0.62f : -0.62f;
                StageDraw.Tube(k[rope], new[] { At(s, y, BridgeFar - 0.05f), At(s + lean, -0.05f, BridgeFar - 0.05f) }, 0.032f, 0.032f, 4, 1f);
                if (i % 2 == 0) StageDraw.Tube(k[rope], new[] { At(s, 0.62f, BridgeNear + 0.1f), At(s, -0.05f, BridgeNear + 0.1f) }, 0.032f, 0.032f, 4, 1f);
            }
        }

        /// <summary>The hand rope's height along the bridge: lowest in the middle, climbing to the pylons.</summary>
        static float Sag(float side, float low, float rise) { float t = Mathf.Clamp((side - 1f) / 15f, -1.6f, 1.6f); return low + rise * t * t; }

        void Rope(Near k, float depth, float low, float offset, float r, float rise)
        {
            var path = new Vector3[17];
            for (int i = 0; i < path.Length; i++) { float s = -23f + i * 3f; path[i] = At(s, Sag(s, low, rise) + offset, depth); }
            StageDraw.Tube(k[rope], path, r, r, 6, 0.8f);
        }

        // ================================================================ where everything stands

        /// <summary>The props of one of these places, for the tests: everything that stands up from the floor.</summary>
        public static List<Prop> Props(StageKind kind, bool dark, int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(kind, dark, detail))
                l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        static List<Item> Layout(StageKind kind, bool dark, int detail)
        {
            var l = new List<Item>();
            var dice = new System.Random(50 + (int)kind);
            System.Func<float, float, float> roll = (a, b) => a + (float)dice.NextDouble() * (b - a);
            System.Action<Kind, float, float, float, float, float> put = (what, side, depth, r, h, y) =>
                l.Add(new Item { kind = what, side = side, depth = depth, r = r, h = h, y = y, turn = roll(0f, 360f), seed = l.Count });

            if (kind == StageKind.RopeBridge)
            {
                // the stone posts that hold the ropes, in pairs at both ends; fires on them after dark
                float[] ends = { -13.6f, 15.4f };
                foreach (var s in ends) put(Kind.Pylon, s, 7.1f, 0.8f, 3.4f, -0.2f);
                if (dark) { put(Kind.Fire, -9.6f, 6.9f, 0.4f, 1.5f, 0f); put(Kind.Fire, 11.2f, 6.9f, 0.4f, 1.5f, 0f); }
                return l;
            }

            bool high = kind == StageKind.HighPass;
            // the near corners, below the feet: only dry grass on the road, nothing on the pass
            float[,] near = { { -9.5f, -5.8f }, { -8.2f, -6.4f }, { 6.9f, -6.6f }, { 8.4f, -6.2f }, { 9.7f, -5.7f } };
            for (int i = 0; !high && i < near.GetLength(0); i++) put(Kind.FrontTuft, near[i, 0], near[i, 1], 0.4f, FrontHeight(near[i, 1]) * roll(0.45f, 0.8f), 0f);

            // a low wall along the drop, broken in places so the depth shows between
            float[,] runs = { { -23f, -17.4f }, { -14.8f, -8.8f }, { -6.4f, -2.6f }, { 4.4f, 8.4f }, { 11f, 16.6f }, { 19.4f, 26f } };
            for (int i = 0; i < runs.GetLength(0); i++)
                for (float s = runs[i, 0]; s < runs[i, 1] - 0.4f; s += 1.4f) put(Kind.Wall, s + 0.7f, Edge - 0.45f, 0.7f, high ? roll(0.36f, 0.62f) : roll(0.52f, 0.72f), 0f);

            if (high)
            {
                // two great shoulders of rock, cairns, drifts of snow, old standing stones
                put(Kind.Shoulder, -18.2f, 10.5f, 5.4f, 6.8f, -2f); put(Kind.Shoulder, 20.6f, 11f, 5.8f, 7.4f, -2f);
                put(Kind.Cairn, -7.6f, 7f, 0.6f, 1.35f, 0f); put(Kind.Cairn, 9.7f, 7f, 0.6f, 1.55f, 0f);
                put(Kind.Column, -11.6f, 7.2f, 0.45f, 3.1f, 0f); put(Kind.Column, -2.2f, 7.1f, 0.42f, 1.5f, 0f); put(Kind.Column, 4.1f, 7.1f, 0.42f, 2.2f, 0f); put(Kind.Column, 13.4f, 7.2f, 0.45f, 3.4f, 0f);
                for (int i = 0; i < (detail == 0 ? 6 : 9); i++) put(Kind.Drift, -15f + i * 3.7f + roll(-0.9f, 0.9f), 6.6f + roll(0f, 0.3f), roll(0.7f, 1.1f), roll(0.14f, 0.24f), 0f);
                if (dark) { put(Kind.Fire, -5f, 6.9f, 0.45f, 1.6f, 0f); put(Kind.Fire, 6.9f, 6.9f, 0.45f, 1.6f, 0f); put(Kind.Fire, -14f, 7f, 0.45f, 1.6f, 0f); put(Kind.Fire, 16f, 7f, 0.45f, 1.6f, 0f); }
                return l;
            }
            put(Kind.Shoulder, -17.6f, 9.8f, 5f, 6f, -2f); put(Kind.Shoulder, 20f, 10.4f, 5.4f, 6.6f, -2f);
            put(Kind.Pine, -12.6f, 8.8f, 1.4f, 5.6f, -0.9f); put(Kind.Pine, -15.4f, 8f, 1.4f, 6.4f, 0f); put(Kind.Pine, 14.6f, 8.8f, 1.4f, 5.8f, -0.9f); put(Kind.Pine, 17.4f, 8f, 1.4f, 6.6f, 0f);
            if (detail > 0) { put(Kind.Pine, -9.6f, 12f, 1.4f, 5.4f, -3f); put(Kind.Pine, 11.4f, 12.6f, 1.4f, 5.6f, -3.2f); }
            put(Kind.Rock, -7.6f, 7.1f, 0.7f, 0.8f, 0f); put(Kind.Rock, 9.8f, 7.1f, 0.8f, 0.95f, 0f); put(Kind.Rock, -11.4f, 6.8f, 0.9f, 0.7f, 0f);
            put(Kind.Banner, -1.6f, 7f, 0.75f, 4.2f, 0f); put(Kind.Banner, 3.4f, 7f, 0.75f, 4.2f, 0f);       // the road's marker flags, in the wind
            for (int i = 0; i < (detail == 0 ? 6 : 12); i++) put(Kind.Tuft, i % 2 == 0 ? roll(-16f, -3f) : roll(5f, 19f), roll(6.3f, 6.7f), 0.4f, roll(0.4f, 0.7f), 0f);
            if (dark) { put(Kind.Camp, 0.9f, 6.8f, 0.8f, 1.6f, 0f); }
            return l;
        }

        // ================================================================ putting it up

        readonly List<Vector3> warm = new List<Vector3>();   // fires: side, depth, size
        readonly List<Transform> flags = new List<Transform>();

        void Scenery(Near k, Transform root, int quality)
        {
            Material tuft = null; int lit = 0;
            foreach (var i in Layout(look.kind, Dark, detail))
            {
                var at = At(i.side, i.y, i.depth);
                switch (i.kind)
                {
                    case Kind.Pine:
                        if (!Nature(k, i.seed % 2 == 0 ? "Pine_5" : "Pine_4", at, i.turn, i.h)) k[turf].Frustum(at, i.r, 0.05f, i.h, 8, 1.4f, false, Quaternion.identity);
                        break;
                    case Kind.Shoulder:
                        // a great rock with smaller ones against it
                        Stone(k[rock], at, i.r, i.h, i.seed); Stone(k[rock], at + StageDraw.Right * (i.side < 0f ? 3.6f : -3.8f) - StageDraw.Away * 0.6f, i.r * 0.55f, i.h * 0.6f, i.seed + 7);
                        if (High) Stone(k[snow], at + new Vector3(0f, i.h * 0.52f, 0f), i.r * 0.80f, i.h * 0.53f, i.seed); 
                        break;
                    case Kind.Rock: Stone(k[rock], at, i.r, i.h, i.seed); break;
                    case Kind.Drift: Stone(k[snow], at, i.r, i.h, i.seed); break;
                    case Kind.Wall:
                        k[stone].Box(at + new Vector3(0f, i.h * 0.5f, 0f), new Vector3(i.r * 2f - 0.04f, i.h, 0.55f), Quaternion.Euler(0f, 30f + (i.seed * 7 % 5 - 2), 0f), 1.3f);
                        if (High) k[snow].Box(at + new Vector3(0f, i.h + 0.04f, 0f), new Vector3(i.r * 2f - 0.02f, 0.10f, 0.6f), Quaternion.Euler(0f, 30f + (i.seed * 7 % 5 - 2), 0f), 1.3f);
                        break;
                    case Kind.Cairn:
                        for (int j = 0; j < 5; j++) { float r = i.r * (1f - j * 0.17f); Stone(k[rock], at + new Vector3(0.05f * (j % 2), j * i.h * 0.19f, 0f), r, i.h * 0.27f, i.seed + j); }
                        break;
                    case Kind.Column:
                        StageDraw.Block(k[stone], i.side, 0f, i.depth, i.r * 2.5f, 0.3f, i.r * 2.5f, 1.2f); StageDraw.Block(k[stone], i.side, 0.3f, i.depth, i.r * 1.7f, i.h - 0.3f, i.r * 1.7f, 1.2f);
                        StageDraw.Block(k[snow], i.side, i.h, i.depth, i.r * 1.8f, 0.09f, i.r * 1.8f, 1.2f);
                        break;
                    case Kind.Pylon:
                        StageDraw.Block(k[stone], i.side, -5f, i.depth, i.r * 3.4f, 5f, i.r * 3.4f, 1.6f);
                        StageDraw.Block(k[stone], i.side, 0f, i.depth, i.r * 2f, i.h, i.r * 2f, 1.4f); StageDraw.Block(k[stone], i.side, i.h, i.depth, i.r * 2.5f, 0.34f, i.r * 2.5f, 1.4f);
                        StageDraw.Tube(k[rope], new[] { At(i.side - i.r * 1.1f, 2.1f, i.depth - i.r * 1.1f), At(i.side + i.r * 1.1f, 2.2f, i.depth - i.r * 1.1f) }, 0.12f, 0.12f, 6, 0.8f);
                        break;
                    case Kind.Tuft: case Kind.FrontTuft:
                        if (tuft == null) { var t = Resources.Load<Texture2D>("Farm/reed_clump"); tuft = Lit(t != null ? t : CityTex.Frond(), new Color(0.92f, 0.86f, 0.60f), 0.04f); if (t != null) t.wrapMode = TextureWrapMode.Clamp; AlphaCut(tuft, 0.45f); k.flat.Add(tuft); }
                        k[tuft].Card(at, i.h * 1.3f, i.h, StageMesh.YawRight(at, RestCamera), new Vector2(i.seed % 2, 0f), new Vector2(1 - i.seed % 2, 0.62f));   // the lower part only: dry grass, no bulrushes
                        break;
                    case Kind.Fire:
                    {
                        var iron = Mat("temple_stone_dark", new Color(0.40f, 0.36f, 0.33f), Color.white, 0.1f, 0f, 1f); if (gold == null) gold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), Color.white, 0.55f, 0.8f, 0.6f);
                        bool real = quality >= 2 && lit < 4; if (real) lit++;
                        Brazier(k, root, at, i.h / 2.2f, iron, gold, Bed(), 1f, real, i.seed * 1.7f, 2f);
                        warm.Add(new Vector3(i.side, i.depth, 1f));
                        break;
                    }
                    case Kind.Camp:
                    {
                        if (look.hour != StageHour.Night) break;       // the camp on the road is for the night (8-7)
                        bool real = quality >= 2 && lit < 4; if (real) lit++;
                        Campfire(k, root, at, 1.05f, rock, wood, Bed(), real, 2.3f);
                        warm.Add(new Vector3(i.side, i.depth, 1.7f));
                        break;
                    }
                    case Kind.Banner:
                    {
                        // a pole with a long narrow flag that streams in the wind (Tick)
                        if (cloth == null) cloth = Mat("banner_fabric_red", new Color(0.70f, 0.13f, 0.10f), new Color(0.92f, 0.86f, 0.82f), 0.05f, 0f, 0.6f);
                        k[wood].Frustum(at, 0.08f, 0.055f, i.h, 7, 1f, true, Quaternion.identity);
                        var f = new StageMesh.Builder();
                        for (int j = 0; j < 5; j++)
                        {
                            // narrower toward its end, a little wave in it
                            float x0 = j * 0.42f, x1 = (j + 1) * 0.42f, h0 = 0.62f * (1f - j * 0.13f), h1 = 0.62f * (1f - (j + 1) * 0.13f), z0 = 0.07f * Mathf.Sin(j * 1.4f), z1 = 0.07f * Mathf.Sin((j + 1) * 1.4f);
                            Vector3 p0 = StageDraw.Right * x0 + StageDraw.Away * z0, p1 = StageDraw.Right * x1 + StageDraw.Away * z1; var up = new Vector3(0f, 1f, 0f);
                            f.Quad(p0 - up * h0, p0, p1, p1 - up * h1, new Vector2(x0, 0f), new Vector2(x0, 0.6f), new Vector2(x1, 0.6f), new Vector2(x1, 0f));
                            f.Quad(p1 - up * h1, p1, p0, p0 - up * h0, new Vector2(x1, 0f), new Vector2(x1, 0.6f), new Vector2(x0, 0.6f), new Vector2(x0, 0f));
                        }
                        var go = Piece("Flag", f.ToMesh("Flag"), cloth, root, false);
                        go.transform.localPosition = at + new Vector3(0f, i.h - 0.08f, 0f);
                        flags.Add(go.transform);
                        break;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- painted on the ground

        void Painted(Transform root)
        {
            var soft = SoftDotTexture();
            var b = new StageMesh.Builder();
            bool night = look.hour == StageHour.Night;
            var light = new Color(Sun.color.r, Sun.color.g, Sun.color.b, night ? 0.10f : 0.18f);
            for (int i = 0; i < (detail == 0 ? 8 : 18); i++)
            {
                float w = Roll(2f, 5.2f);
                StageDraw.Lie(b, Roll(-14f, 17f), 0.012f, Roll(-5f, 5.4f), w, w * Roll(0.3f, 0.5f), i % 2 == 0 ? new Color(0.06f, 0.07f, 0.10f, Bridge ? 0.16f : 0.24f) : light);
            }
            if (High)
            {
                // snow blown into the joints and along the edges; bare stone where they fight
                float down = Mathf.Max(0f, -(Sun.transform.rotation * Vector3.forward).y) * Sun.intensity;
                var white = new Color(Mathf.Min(1f, AmbientSky.r + Sun.color.r * down + 0.08f), Mathf.Min(1f, AmbientSky.g + Sun.color.g * down + 0.08f), Mathf.Min(1f, AmbientSky.b + Sun.color.b * down + 0.10f), 1f);
                for (int i = 0; i < (detail == 0 ? 18 : 34); i++)
                {
                    // each patch is a few small overlapping drifts, so its edge is ragged
                    bool middle = i % 3 == 2; float side = Roll(-17f, 20f), depth = i % 3 == 0 ? Roll(5.4f, 7f) : i % 3 == 1 ? Roll(-6.6f, -4.2f) : Roll(-4f, 5f);
                    for (int j = 0; j < (middle ? 3 : 5); j++)
                    {
                        float w = middle ? Roll(0.4f, 1.1f) : Roll(0.7f, 2f);
                        white.a = middle ? 0.40f : 0.80f;
                        StageDraw.Lie(b, side + Roll(-1.4f, 1.4f), 0.014f, depth + Roll(-0.35f, 0.35f), w, w * Roll(0.25f, 0.42f), white);
                    }
                }
            }
            foreach (var f in warm) StageDraw.Lie(b, f.x, 0.02f, f.y - 1.3f * f.z, 5.6f * f.z, 3.8f * f.z, new Color(1f, 0.52f, 0.20f, 0.42f));   // firelight, on every quality
            if (b.Count > 0) Piece("GroundTones", b.ToMesh("GroundTones"), Unlit(soft, Color.white, 2001), root, false);
        }

        // ================================================================ what moves

        Drift[] banks, wisps, flakes, gusts, smoke;
        Drift[] knives;
        StageMesh.QuadBatch knifeB, bankB, wispB, flakeB, gustB, smokeB;

        Drift[] Scatter(int n, float s0, float s1, float y0, float y1, float d0, float d1, float v0, float v1, float z0, float z1)
        {
            var a = new Drift[n];
            for (int i = 0; i < n; i++) a[i] = new Drift { p = new Vector3(Roll(s0, s1), Roll(y0, y1), Roll(d0, d1)), speed = Roll(v0, v1), phase = Roll(0f, 6.28f), size = Roll(z0, z1) };
            System.Array.Sort(a, (p, q) => q.p.z.CompareTo(p.p.z));   // far to near: each batch is one draw
            return a;
        }

        void Effects(Transform root)
        {
            var soft = SoftDotTexture();
            var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank"); Texture mist = t != null ? (Texture)t : soft;
            var puff = t != null ? new Color(1.5f, 1.5f, 1.5f, 1f) : Color.white;       // the drawn bank is grey: bring it up to the cloud's own colour
            FireEffects(root, detail);
            MakeMotes(root, detail == 0 ? 10 : 22, soft);
            // rolling cloud far below, between the peaks; nearer wisps sliding under the edge
            banks = Scatter(detail == 0 ? 12 : 26, -80f, 90f, CloudY - 4f, CloudY + 0.5f, 34f, 118f, 0.5f, 1.3f, 26f, 48f);
            bankB = Batch("CloudBanks", banks.Length, Unlit(mist, puff, 1801), root);   // behind all the solid scenery
            wisps = Scatter(detail == 0 ? 6 : 12, -24f, 28f, Bridge ? -9f : -5.4f, Bridge ? -4f : -2.2f, Bridge ? -9f : Edge + 2.5f, 26f, 0.5f, 1.2f, 9f, 17f);
            wispB = Batch("Wisps", wisps.Length, Unlit(mist, puff, 2991), root);
            gusts = Scatter(detail == 0 ? 4 : 9, -18f, 20f, 0.4f, 4.6f, 5.6f, 11f, 7f, 12f, 2.6f, 5f);
            gustB = Batch("Wind", gusts.Length, Unlit(soft, Color.white, 2994), root);
            if (High)
            {
                flakes = Scatter(detail == 0 ? 26 : 70, -16f, 19f, 0f, 7f, -4f, 13f, 0.5f, 1.0f, 0.05f, 0.12f);
                flakeB = Batch("Snow", flakes.Length, Unlit(soft, Color.white, 2996), root);     // under the fighters, so no face is speckled
            }
            if (Knives)
            {
                // black glass in the wind: a few slivers, turning, a cold gleam on each as it comes round
                knives = Scatter(detail == 0 ? 7 : 16, -20f, 22f, 0.8f, 5.6f, 5.8f, 13f, 6f, 11f, 0.7f, 1.35f);
                knifeB = Batch("Knives", knives.Length, Unlit(NetherArt.Shard(), Color.white, 2995), root);
                var turn = new Vector2[knives.Length * 4]; for (int i = 0; i < knives.Length; i++) { turn[i * 4] = new Vector2(0f, 0f); turn[i * 4 + 1] = new Vector2(1f, 0f); turn[i * 4 + 2] = new Vector2(1f, 1f); turn[i * 4 + 3] = new Vector2(0f, 1f); }
                knifeB.Mesh.uv = turn;       // the picture lies along the wind
            }
            if (look.mood == StageMood.Smoke || look.mood == StageMood.War)
            {
                smoke = Scatter(detail == 0 ? 15 : 36, 0f, 1f, 0f, 1f, 57f, 60f, 0.035f, 0.035f, 5f, 8f);
                smokeB = Batch("Smoke", smoke.Length, Unlit(soft, Color.white, 2990), root);
            }
            Tick(0f, 0f, null);
        }

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] static readonly float[] SmokeSide = { -9f, 6f, 15f };

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            if (bankB != null)
            {
                for (int i = 0; i < banks.Length; i++)
                {
                    var f = banks[i];
                    float half = f.p.z * 0.75f + 30f, s = -half + Mathf.Repeat(f.p.x + half + time * f.speed, half * 2f), fade = Mathf.Clamp01((half - Mathf.Abs(s)) / 14f);
                    var at = At(s, f.p.y + 0.4f * Mathf.Sin(time * 0.15f + f.phase), f.p.z);
                    bankB.Set(i, at, f.size, f.size * 0.26f, StageMesh.YawRight(at, eye), new Color(cloud.r, cloud.g, cloud.b, 0.85f * fade));
                }
                bankB.Apply();
            }
            if (wispB != null)
            {
                float most = look.mood == StageMood.Mist ? 0.75f : 0.46f;
                for (int i = 0; i < wisps.Length; i++)
                {
                    var f = wisps[i];
                    float s = -30f + Mathf.Repeat(f.p.x + 30f + time * f.speed, 64f);
                    var at = At(s, f.p.y, f.p.z);
                    wispB.Set(i, at, f.size, f.size * 0.25f, StageMesh.YawRight(at, eye), new Color(cloud.r, cloud.g, cloud.b, most * Mathf.Clamp01((s + 30f) / 9f) * Mathf.Clamp01((34f - s) / 9f)));
                }
                wispB.Apply();
            }
            if (gustB != null)
            {
                for (int i = 0; i < gusts.Length; i++)
                {
                    // a thin streak of wind crosses now and then
                    var f = gusts[i];
                    float cyc = Mathf.Repeat(time * f.speed / 62f + f.phase, 1f), s = -22f + cyc * 62f, a = s > 24f ? 0f : 0.22f * Mathf.Clamp01((s + 22f) / 8f) * Mathf.Clamp01((24f - s) / 8f);
                    var at = At(s, f.p.y + 0.25f * Mathf.Sin(s * 0.4f + f.phase), f.p.z);
                    gustB.Set(i, at, f.size, 0.035f, StageMesh.YawRight(at, eye), new Color(1f, 1f, 1f, a));
                }
                gustB.Apply();
            }
            if (knifeB != null)
            {
                for (int i = 0; i < knives.Length; i++)
                {
                    var f = knives[i]; float s = -24f + Mathf.Repeat(f.p.x + 24f + time * f.speed, 50f), a = -0.35f + 0.5f * Mathf.Sin(time * 1.7f + f.phase), spin = Mathf.Sin(time * (3f + f.phase * 0.4f) + f.phase);
                    var at = At(s, f.p.y - 0.06f * s + 0.2f * Mathf.Sin(time * 1.3f + f.phase), f.p.z);
                    Vector3 along = StageDraw.Right * Mathf.Cos(a) + new Vector3(0f, Mathf.Sin(a), 0f), across = new Vector3(0f, Mathf.Cos(a), 0f) - StageDraw.Right * Mathf.Sin(a);
                    float fade = Mathf.Clamp01((s + 24f) / 5f) * Mathf.Clamp01((26f - s) / 5f), gleam = Mathf.Clamp01(spin * 1.6f - 0.7f);
                    float l = 0.42f + 0.75f * gleam, w = f.size * (0.16f + 0.22f * Mathf.Abs(spin));
                    knifeB.SetLean(i, at - along * (f.size * 0.5f), w, 0f, across, along * f.size, new Color(l * 0.80f, l * 0.92f, l * 1.05f, fade));
                }
                knifeB.Apply();
            }
            if (flakeB != null)
            {
                for (int i = 0; i < flakes.Length; i++)
                {
                    var f = flakes[i];
                    float y = 7f - Mathf.Repeat(7f - f.p.y + time * f.speed, 7f), s = -16f + Mathf.Repeat(f.p.x + 16f + time * (1.1f + f.speed) + 0.4f * Mathf.Sin(time * 1.2f + f.phase), 35f);
                    var at = At(s, y, f.p.z);
                    flakeB.Set(i, at, f.size, f.size, StageMesh.YawRight(at, eye), new Color(1f, 1f, 1f, 0.85f * Mathf.Clamp01(y / 0.4f) * Mathf.Clamp01((7f - y) / 0.8f)));
                }
                flakeB.Apply();
            }
            if (smokeB != null)
            {
                bool war = look.mood == StageMood.War;
                for (int i = 0; i < smoke.Length; i++)
                {
                    // three columns rising from the plain, bending with the wind
                    var f = smoke[i];
                    float life = Mathf.Repeat(time * f.speed + i / (float)smoke.Length, 1f), size = f.size * (0.4f + 0.9f * life);
                    var at = At(SmokeSide[i % 3] + life * life * 11f, CloudY + 4f + life * 12f, f.p.z);
                    var c = Color.Lerp(war ? new Color(0.62f, 0.28f, 0.14f) : new Color(0.26f, 0.23f, 0.23f), new Color(0.44f, 0.40f, 0.41f), life); c.a = 0.72f * Mathf.Sin(Mathf.Clamp01(life * 1.1f) * Mathf.PI);
                    smokeB.Set(i, at, size, size, StageMesh.YawRight(at, eye), c);
                }
                smokeB.Apply();
            }
            for (int i = 0; i < flags.Count; i++)
                flags[i].localRotation = Quaternion.Euler(0f, (9f * Mathf.Sin(time * 2.3f + i * 1.9f) + 5f * Mathf.Sin(time * 5.1f + i)) * Mathf.Min(2f, Gust), 0f) * Quaternion.AngleAxis(-6f + 5f * Mathf.Sin(time * 1.7f + i * 2.4f), StageDraw.Away);
        }

        protected override void Disposed() { knifeB = bankB = wispB = flakeB = gustB = smokeB = null; flags.Clear(); }
    }
}
