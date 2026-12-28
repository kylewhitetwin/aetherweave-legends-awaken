using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The cloud forest (Lin's event, 27 Dec): a steep mountain path in southern China. Worn slabs where the fighters stand; behind
    /// them stone steps climbing away through very tall pines and bamboo, moss on everything, a small blank marker stone. On the
    /// left the ground stops at a rope rail and there is only a sea of cloud, thin peaks with pines on them standing out of it.
    /// Drawn for mist, by night and at dawn; the other hours and airs are the same place with the mist drawn back.
    /// Layout decides where everything stands (tests check it), then Build puts it up, like the other places.
    /// </summary>
    public class ForestStage : StagePlace
    {
        enum Kind { Pine, Bamboo, Marker, Rock, RailPost, Fern, Front }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y; public int seed; }

        StageChoice look;
        bool Night { get { return look.hour == StageHour.Night; } }
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        const float Edge = 7.3f, CloudY = -7f;

        public static ForestStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new ForestStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(505);
            s.Air(root, quality);
            s.TakeSavedLight(look);
            s.modelTint = new Color(0.60f, 0.74f, 0.62f);
            var k = new Near();
            s.Surfaces(k);
            s.Clouds(root);
            s.Hill(k);
            s.Slabs(k);
            s.Scenery(k, root);
            s.AddSavedProps(k, root, look.kind, quality);
            k.Emit(s, "ForestNear", root);
            s.FarPines(root);
            s.Painted(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        Color cloud;

        void Air(Transform root, int quality)
        {
            Color sun; float power, tilt, turn = 52f;
            Grade = new RenderKit.Grade
            {
                exposure = 0.05f, contrast = 10f, saturation = 0f, temperature = -2f, tint = -2f,
                bloom = 0.65f, bloomThreshold = 0.95f, vignette = 0.30f,
                filter = new Color(0.98f, 1f, 0.99f),
                splitShadows = new Color(0.43f, 0.50f, 0.54f), splitHighlights = new Color(0.57f, 0.56f, 0.48f), splitBalance = -8f
            };
            switch (look.hour)
            {
                case StageHour.Dawn:
                    sun = new Color(1f, 0.80f, 0.56f); power = 1.05f; tilt = 22f;
                    AmbientSky = new Color(0.58f, 0.62f, 0.68f); AmbientEquator = new Color(0.60f, 0.56f, 0.50f); AmbientGround = new Color(0.32f, 0.31f, 0.27f);
                    FogColor = new Color(0.86f, 0.76f, 0.66f); Grade.temperature = 6f; Grade.saturation = 4f; moteTint = new Color(1f, 0.92f, 0.70f);
                    break;
                case StageHour.Dusk:
                    sun = new Color(1f, 0.66f, 0.44f); power = 0.85f; tilt = 20f;
                    AmbientSky = new Color(0.46f, 0.47f, 0.58f); AmbientEquator = new Color(0.49f, 0.44f, 0.43f); AmbientGround = new Color(0.27f, 0.25f, 0.25f);
                    FogColor = new Color(0.62f, 0.50f, 0.47f); Grade.temperature = 5f; moteTint = new Color(1f, 0.80f, 0.54f);
                    break;
                case StageHour.Day:
                    sun = new Color(1f, 0.97f, 0.86f); power = 1.05f; tilt = 44f;
                    AmbientSky = new Color(0.55f, 0.62f, 0.64f); AmbientEquator = new Color(0.53f, 0.57f, 0.53f); AmbientGround = new Color(0.30f, 0.33f, 0.28f);
                    FogColor = new Color(0.68f, 0.76f, 0.76f); moteTint = new Color(1f, 1f, 0.86f);
                    break;
                default:
                    sun = new Color(0.68f, 0.82f, 1f); power = 0.68f; tilt = 46f;
                    AmbientSky = new Color(0.36f, 0.44f, 0.55f); AmbientEquator = new Color(0.33f, 0.40f, 0.46f); AmbientGround = new Color(0.20f, 0.24f, 0.26f);
                    FogColor = new Color(0.25f, 0.33f, 0.42f); Grade.vignette = 0.34f; moteTint = new Color(0.80f, 0.94f, 1f);
                    break;
            }
            FogStart = 28f; FogEnd = 84f;
            if (look.mood == StageMood.Mist) { FogColor = Color.Lerp(FogColor, Night ? new Color(0.50f, 0.58f, 0.66f) : new Color(0.86f, 0.87f, 0.85f), Night ? 0.55f : 0.4f); FogStart = 20f; FogEnd = 56f; power *= 0.88f; }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War) { FogColor = Color.Lerp(FogColor, new Color(0.42f, 0.36f, 0.34f), 0.55f); FogStart = 23f; FogEnd = 66f; moteFall = true; moteTint = new Color(0.64f, 0.60f, 0.58f); }
            cloud = Color.Lerp(FogColor, Color.white, Night ? 0.10f : 0.14f); if (look.mood == StageMood.Storm) cloud = StormCloud(cloud, look.hour); cloud.a = 1f;
            ClearColor = FogColor;
            MakeSun(root, quality, sun, power, tilt, turn, 0.5f);
        }

        /// <summary>What an unlit thing of this colour would look like lying flat in this light.</summary>
        Color Lying(Color c, float a)
        {
            float down = Mathf.Max(0f, -(Sun.transform.rotation * Vector3.forward).y) * Sun.intensity; return new Color(c.r * (AmbientSky.r + Sun.color.r * down), c.g * (AmbientSky.g + Sun.color.g * down), c.b * (AmbientSky.b + Sun.color.b * down), a);
        }

        Material slab, moss, earth, rock, bark, cane, rope, leaf;

        void Surfaces(Near k)
        {
            var t = CityTex.Load("plaster_wall"); slab = Lit(t != null ? t : ProtoTextures.Rock(), new Color(0.56f, 0.62f, 0.66f), 0.22f);
            moss = Mat("grass_chinampa", new Color(0.24f, 0.34f, 0.16f), new Color(0.52f, 0.66f, 0.46f), 0.05f, 0f, 0.7f); earth = Lit(ProtoTextures.Dirt(), new Color(0.25f, 0.23f, 0.18f), 0.08f); rock = Lit(ProtoTextures.Rock(), new Color(0.46f, 0.52f, 0.50f), 0.10f);
            var b = Resources.Load<Texture2D>("Models/Nature/Textures/Bark_NormalTree"); bark = Lit(b != null ? b : ProtoTextures.Bark(), b != null ? new Color(0.50f, 0.50f, 0.50f) : new Color(0.32f, 0.27f, 0.23f), 0.05f);
            cane = Lit(ProtoTextures.Sand(), new Color(0.42f, 0.56f, 0.26f), 0.25f); rope = Lit(ProtoTextures.Sand(), new Color(0.62f, 0.54f, 0.40f), 0.03f);
            leaf = Lit(InkArt.Trees(), new Color(1.05f, 1.10f, 1.0f), 0.05f); InkArt.Trees().wrapMode = TextureWrapMode.Clamp; AlphaCut(leaf, 0.42f);
            k.flat.Add(slab); k.flat.Add(moss); k.flat.Add(earth); k.flat.Add(cane); k.flat.Add(rope);
        }

        // ================================================================ the ground

        /// <summary>The middle of the climbing path at a depth, the hill's open side, and its height.</summary>
        static float PathAt(float depth) { float u = Mathf.Max(0f, depth - 7f); return -3.3f + 0.055f * Mathf.Pow(u, 1.6f); }
        static float Brink(float depth) { return PathAt(depth) - 2.3f - 0.25f * Mathf.Sin(depth * 0.9f); }
        static float Climb(float depth) { return 0.40f * Mathf.Max(0f, depth - Edge); }
        static float Ground(float side, float depth)
        {
            float off = Mathf.Max(0f, Mathf.Abs(side - PathAt(depth)) - 1.7f), up = Climb(depth); if (side < PathAt(depth)) return up - 0.25f * off;
            float in0 = Mathf.Clamp01((depth - Edge) / 2.5f); return up + in0 * (0.13f * Mathf.Min(off, 9f) + 0.32f * Mathf.Sin(side * 0.8f + depth * 0.5f) * Mathf.Clamp01(off / 2f) + 0.2f * Mathf.Sin(side * 0.37f - depth * 0.7f));
        }

        void Hill(Near k)
        {
            StageDraw.Floor(k[earth], -70f, 80f, -14f, Edge + 0.6f, -0.07f, 3.2f);
            const int Rows = 13, Cols = 17; float deep = 27f;
            for (int r = 0; r < Rows; r++)
            {
                float d0 = Mathf.Lerp(Edge, deep, r / (float)Rows), d1 = Mathf.Lerp(Edge, deep, (r + 1) / (float)Rows);
                for (int c = 0; c < Cols; c++)
                {
                    System.Func<int, float, Vector3> p = (i, d) => { float t = i / (float)Cols, s = Mathf.Lerp(Brink(d), 34f, t * (0.45f + 0.55f * t)); return At(s, Ground(s, d), d); };
                    Vector3 a = p(c, d0), b = p(c, d1), e = p(c + 1, d1), f = p(c + 1, d0); k[moss].Quad(a, b, e, f, new Vector2(a.x, a.z) * 0.45f, new Vector2(b.x, b.z) * 0.45f, new Vector2(e.x, e.z) * 0.45f, new Vector2(f.x, f.z) * 0.45f);
                }
                // the brink: bare rock going down into the cloud
                Vector3 g0 = At(Brink(d0), Ground(Brink(d0), d0), d0), g1 = At(Brink(d1), Ground(Brink(d1), d1), d1), u0 = At(Brink(d0) - 1.6f - Hash(r), CloudY - 1f, d0), u1 = At(Brink(d1) - 1.6f - Hash(r + 1), CloudY - 1f, d1);
                k[rock].Quad(u1, g1, g0, u0, new Vector2(d1 * 0.4f, 0f), new Vector2(d1 * 0.4f, 3f), new Vector2(d0 * 0.4f, 3f), new Vector2(d0 * 0.4f, 0f));
            }
            // a rough bank of moss where the paving meets the hill
            for (float s = Brink(Edge) + 0.2f; s < 30f; s += 0.62f)
            {
                if (Mathf.Abs(s - PathAt(Edge)) < 1.75f) continue;
                Stone(k[Hash(s * 3.3f) < 0.16f ? rock : moss], At(s, -0.06f, Edge + 0.16f * (Hash(s * 1.9f) - 0.5f)), 0.42f + 0.22f * Hash(s * 2.7f), 0.12f + 0.16f * Hash(s * 4.1f), (int)(s * 10f) + 700);
            }
            // where the fighters' ledge ends over the drop
            for (float s = -40f; s < Brink(Edge); s += 2.6f) { float e = Mathf.Min(s + 2.6f, Brink(Edge) + 0.4f), a = 0.5f * Hash(s), b = 0.5f * Hash(s + 2.6f); k[rock].Quad(At(s, CloudY, Edge + 1.2f + a), At(s, 0f, Edge + 0.2f * a), At(e, 0f, Edge + 0.2f * b), At(e, CloudY, Edge + 1.2f + b), new Vector2(s * 0.4f, 0f), new Vector2(s * 0.4f, 3f), new Vector2(e * 0.4f, 3f), new Vector2(e * 0.4f, 0f)); Stone(k[moss], At(s + 0.8f, -0.28f, Edge - 0.1f), 0.9f + 0.4f * a, 0.38f, (int)(s * 3f) + 200); }
        }

        void Slabs(Near k)
        {
            // big worn slabs fitted by hand, moss and earth between them
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 17; c++)
                {
                    float e = r * 19f + c * 5.3f; Vector3 a = Joint(c, r, 0), b = Joint(c, r, 1), d = Joint(c + 1, r, 1), f = Joint(c + 1, r, 0), mid = (a + b + d + f) * 0.25f; bool fight = c > 3 && c < 13 && r > 1 && r < 7; if (!fight && Hash(e) < 0.12f) continue;
                    float y = -0.012f - (fight ? 0.012f : 0.05f) * Hash(e + 3f); var p = new[] { a, b, d, f }; var q = new Vector3[4]; var u = new Vector2[4]; for (int i = 0; i < 4; i++) { var to = mid - p[i]; q[i] = p[i] + to * (0.085f / Mathf.Max(0.1f, to.magnitude)) + new Vector3(0f, y, 0f); u[i] = new Vector2(p[i].x / 4f + r * 0.31f, p[i].z / 4f + c * 0.17f); }
                    k[slab].Quad(q[0], q[1], q[2], q[3], u[0], u[1], u[2], u[3]); var low = new Vector3(0f, -0.2f, 0f); k[earth].Quad(q[3] + low, q[0] + low, q[0], q[3], u[3], u[0], u[0], u[3]);
                }
            // the steps, each a slab or two, none quite straight
            float d0 = Edge - 0.15f; const float Run = 0.60f;
            for (int i = 0; i < 27; i++)
            {
                float d = d0 + i * Run, up = Climb(d + Run) + 0.05f, w = 3.2f + 0.24f * (Hash(i * 1.3f) - 0.5f), s = PathAt(d) + 0.10f * (Hash(i * 2.7f) - 0.5f), cut = Hash(i * 3.9f) < 0.5f ? 0f : (Hash(i * 5.1f) - 0.5f) * 1.2f; var q = Quaternion.Euler(0.8f * (Hash(i) - 0.5f), 30f + 5f * (Hash(i * 4.3f) - 0.5f), 1.6f * (Hash(i * 6.1f) - 0.5f));
                if (cut == 0f) k[slab].Box(At(s, up - 0.2f, d + 0.35f), new Vector3(w, 0.4f, 0.78f), q, 2.6f);
                else { k[slab].Box(At(s - w * 0.25f + cut * 0.5f, up - 0.2f, d + 0.35f), new Vector3(w * 0.5f + cut - 0.05f, 0.4f, 0.78f), q, 2.6f); k[slab].Box(At(s + w * 0.25f + cut * 0.5f, up - 0.215f, d + 0.36f), new Vector3(w * 0.5f - cut - 0.05f, 0.4f, 0.78f), q, 2.6f); }
                if (Hash(i * 7.7f) < 0.45f) Stone(k[moss], At(s + (Hash(i * 8.3f) < 0.5f ? -1f : 1f) * w * 0.53f, up - 0.14f, d + 0.2f), 0.30f, 0.2f, i + 300);
            }
        }
/// <summary>A corner of the paving: each course has its own upright joints, so they never line up with the next one's.</summary>
        static Vector3 Joint(int c, int r, int end)
        {
            float e = r * 11.3f + c * 7.1f, side = -20.5f + c * 2.55f + (r % 3) * 0.85f + 1.1f * (Hash(e) - 0.5f) + 0.22f * (Hash(e + 5.7f + end) - 0.5f); int line = r + end;
            float depth = line >= 9 ? Edge + 0.1f : -8.6f + line * 1.76f + 0.16f * Mathf.Sin(side * 0.7f + line * 2.3f) + 0.10f * Mathf.Sin(side * 1.9f + line);
            return At(side, 0f, depth);
        }

        // ================================================================ where everything stands

        /// <summary>The props of this place, for the tests: everything that stands up from the ground.</summary>
        public static List<Prop> Props(int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(detail)) l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        static List<Item> Layout(int detail)
        {
            var l = new List<Item>(); var rnd = new System.Random(77); System.Func<float, float, float> roll = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            System.Action<Kind, float, float, float, float, float> put = (what, side, depth, r, h, y) => l.Add(new Item { kind = what, side = side, depth = depth, r = r, h = h, y = y, seed = l.Count });
            // tall pines up the slope, and a few rising past the ledge from far below
            float[,] pines = { { 0.9f, 10.2f, 0.42f }, { 6.6f, 10.8f, 0.52f }, { 11.9f, 9.4f, 0.46f }, { 17f, 11f, 0.55f }, { 22.5f, 9.8f, 0.5f }, { 3.4f, 15.4f, 0.46f }, { 9.6f, 16.2f, 0.5f }, { 15f, 17.4f, 0.5f }, { 20.6f, 16.6f, 0.5f }, { 7f, 21.6f, 0.45f }, { 13f, 22.6f, 0.45f } };
            for (int i = 0; i < (detail == 0 ? 8 : 11); i++) put(Kind.Pine, pines[i, 0], pines[i, 1], pines[i, 2], 13f, Ground(pines[i, 0], pines[i, 1]) - 0.3f);
            put(Kind.Pine, -9.2f, 10.4f, 0.48f, 19f, CloudY - 1f); put(Kind.Pine, -16.8f, 12.6f, 0.5f, 19f, CloudY - 1f); put(Kind.Pine, -22.6f, 10.2f, 0.5f, 19f, CloudY - 1f);
            // bamboo in groves
            float[,] grove = { { 9.2f, 8.6f, 1.5f }, { 14.4f, 8.4f, 1.6f }, { 3.6f, 11.6f, 1.2f }, { 19.6f, 8.6f, 1.6f }, { 12f, 13f, 1.8f } }; int cane = detail == 0 ? 6 : 10;
            for (int g = 0; g < 5; g++) for (int i = 0; i < cane; i++) { float s = grove[g, 0] + roll(-1f, 1f) * grove[g, 2], d = grove[g, 1] + roll(-0.8f, 1.2f); put(Kind.Bamboo, s, d, 0.3f, roll(7.5f, 10f), Ground(s, d) - 0.2f); }
            put(Kind.Marker, 1.0f, 7.9f, 0.36f, 1.05f, 0f);
            float[,] rocks = { { 2.1f, 8.2f, 0.55f }, { 5.1f, 8.3f, 0.85f }, { -0.7f, 8.4f, 0.45f }, { 11.4f, 7.8f, 0.7f }, { 17f, 7.9f, 0.9f }, { -6.4f, 7.6f, 0.6f } }; for (int i = 0; i < 6; i++) put(Kind.Rock, rocks[i, 0], rocks[i, 1], rocks[i, 2], rocks[i, 2] * 0.85f, -0.1f);
            for (float s = -25.4f; s < -6.6f; s += 2.35f) put(Kind.RailPost, s, 6.9f, 0.1f, 1.05f, 0f);
            for (int i = 0; i < (detail == 0 ? 7 : 14); i++) { float s = roll(-0.6f, 18f), d = roll(7.8f, 9.6f); put(Kind.Fern, s, d, 0.6f, roll(0.55f, 0.95f), Ground(s, d) - 0.05f); }
            float[,] near = { { -9.7f, -5.7f }, { -8.3f, -6.3f }, { 7f, -6.6f }, { 8.5f, -6.2f }, { 9.8f, -5.6f } }; for (int i = 0; i < 5; i++) put(Kind.Front, near[i, 0], near[i, 1], 0.6f, FrontHeight(near[i, 1]) * 0.9f, 0f);
            return l;
        }

        // ================================================================ putting it up

        Transform sway;

        void Scenery(Near k, Transform root)
        {
            var leaves = new StageMesh.Builder(); Vector3 last = Vector3.zero; bool first = true; var up = new Vector3(0f, 1f, 0f);
            foreach (var i in Layout(detail))
            {
                var at = At(i.side, i.y, i.depth); var right = StageMesh.YawRight(at, RestCamera);
                switch (i.kind)
                {
                    case Kind.Pine:
                    {
                        var lean = Quaternion.Euler(3f * (Hash(i.seed * 1.7f) - 0.5f), 0f, 5f * (Hash(i.seed * 2.9f) - 0.5f)); int sides = i.depth < 13f ? 11 : 8;
                        k[bark].Frustum(at, i.r * 1.5f, i.r, 1.2f, sides, 2.4f, false, lean); k[bark].Frustum(at + lean * (up * 1.18f), i.r, i.r * 0.55f, i.h - 1.2f, sides, 2.4f, false, lean); Stone(k[moss], at + up * 0.1f, i.r * 1.7f, 0.5f, i.seed + 60);
                        // flat boughs, the lowest well over everyone's head
                        float top = PictureTop(i.depth) + 1.6f, y = Mathf.Max(i.y + 3.2f, 2.6f); int n = 0;
                        for (; y < top && n < 7; n++, y += 0.85f + 0.4f * Hash(i.seed + n * 1.3f))
                        {
                            float way = n % 2 == 0 ? 1f : -1f, w = 2.5f + 1.1f * Hash(i.seed * 3f + n), h = w * 0.94f; var o = at + lean * (up * (y - i.y)) + right * (way * w * 0.46f) - StageDraw.Away * (0.12f + 0.05f * n); Card(leaves, o - up * (h * 0.42f), w, h, right, way > 0f, InkArt.Bough0, InkArt.Bough1);
                        }
                        break;
                    }
                    case Kind.Bamboo:
                    {
                        var lean = Quaternion.Euler(8f * (Hash(i.seed * 1.1f) - 0.5f), 0f, 9f * (Hash(i.seed * 2.3f) - 0.5f)); float r = 0.055f + 0.03f * Hash(i.seed * 3.7f); k[cane].Frustum(at, r, r * 0.55f, i.h, 6, 1.2f, false, lean);
                        if (detail > 0 && i.depth < 12f) for (int j = 1; j < 9; j++) k[cane].Frustum(at + lean * (up * (j * 0.62f)), r * 1.3f, r * 1.3f, 0.035f, 6, 1f, false, lean);
                        for (int j = 0; j < (detail == 0 ? 3 : 4); j++) { float y = 1.5f + j * 0.95f + 0.6f * Hash(i.seed + j * 2.1f), w = 1.0f + 0.6f * Hash(i.seed * 5f + j), way = Hash(i.seed * 7f + j) < 0.5f ? 1f : -1f; var o = at + lean * (up * y) + right * (way * w * 0.48f) - StageDraw.Away * 0.05f; Card(leaves, o - up * (w * 0.62f), w, w, right, way > 0f, InkArt.Spray0, InkArt.Spray1); }
                        break;
                    }
                    case Kind.Marker:
                        // a small old stone by the path: nothing written on it, moss on its shoulder
                        StageDraw.Block(k[rock], i.side, -0.05f, i.depth, 0.95f, 0.2f, 0.6f, 1.4f); k[slab].Box(at + up * 0.56f, new Vector3(0.56f, 0.86f, 0.24f), Quaternion.Euler(0f, 26f, 0f) * Quaternion.Euler(0f, 0f, 4f), 1.8f); k[slab].Box(at + up * 1.0f, new Vector3(0.40f, 0.16f, 0.22f), Quaternion.Euler(0f, 26f, 0f) * Quaternion.Euler(0f, 0f, 4f), 1.8f);
                        Stone(k[moss], at - StageDraw.Away * 0.26f - right * 0.3f, 0.3f, 0.2f, 42);
                        break;
                    case Kind.Rock: Stone(k[rock], at, i.r, i.h, i.seed); Stone(k[moss], at + up * (i.h * 0.52f), i.r * 0.72f, i.h * 0.52f, i.seed); break;
                    case Kind.RailPost:
                        k[bark].Frustum(at, 0.09f, 0.075f, i.h, 7, 1f, true, Quaternion.Euler(0f, 0f, 5f * (Hash(i.seed) - 0.5f)));
                        if (!first) for (int e = 0; e < 2; e++) { var p = new Vector3[6]; for (int j = 0; j < 6; j++) { float t = j / 5f; p[j] = Vector3.Lerp(last, at, t) + up * (0.94f - e * 0.42f - 0.16f * 4f * t * (1f - t)); } StageDraw.Tube(k[rope], p, 0.035f, 0.035f, 5, 0.5f); }
                        first = false; last = at;
                        break;
                    case Kind.Fern: if (!Nature(k, "Fern_1", at, i.seed * 47f, i.h, i.r * 2f, false)) Card(leaves, at, i.h, i.h, right, false, InkArt.Spray0, InkArt.Spray1); break;
                    case Kind.Front: if (!Nature(k, "Fern_1", at, i.seed * 47f, i.h, i.r * 2f, false)) Card(leaves, at, i.h, i.h, right, false, InkArt.Spray0, InkArt.Spray1); break;
                }
            }
            sway = Piece("Leaves", leaves.ToMesh("ForestLeaves"), leaf, root, false).transform;
        }

        static void Card(StageMesh.Builder b, Vector3 foot, float w, float h, Vector3 right, bool plain, Vector2 u0, Vector2 u1) { b.Card(foot, w, h, right, new Vector2(plain ? u0.x : u1.x, u0.y), new Vector2(plain ? u1.x : u0.x, u1.y)); }

        // ---------------------------------------------------------------- the sea of cloud

        void Clouds(Transform root)
        {
            var b = new StageMesh.Builder(); var mid = new Vector2(0.5f, 0.5f); var deep = Color.Lerp(cloud, new Color(cloud.r * 0.55f, cloud.g * 0.64f, cloud.b * 0.72f), 0.8f); deep.a = 1f; var far = FogColor; far.a = 1f;
            b.ColoredQuad(At(-260f, CloudY - 2f, 110f), At(-260f, 60f, 110f), At(260f, 60f, 110f), At(260f, CloudY - 2f, 110f), cloud, far, far, cloud, mid);
            b.ColoredQuad(At(-260f, CloudY, 26f), At(-260f, CloudY, 110f), At(260f, CloudY, 110f), At(260f, CloudY, 26f), Color.Lerp(deep, cloud, 0.6f), cloud, cloud, Color.Lerp(deep, cloud, 0.6f), mid); b.ColoredQuad(At(-260f, CloudY, 2f), At(-260f, CloudY, 26f), At(260f, CloudY, 26f), At(260f, CloudY, 2f), deep, Color.Lerp(deep, cloud, 0.6f), Color.Lerp(deep, cloud, 0.6f), deep, mid);
            // thin peaks standing in it, far to near: side, depth, half width, top
            float[,] p = { { -52f, 74f, 7f, 0.6f }, { -30f, 70f, 5.5f, 1.3f }, { -12f, 66f, 5f, 0.4f }, { -42f, 50f, 5.5f, 2.2f }, { -21f, 46f, 4.4f, 2.7f }, { -31f, 33f, 4.4f, 3.0f }, { -13.6f, 31f, 2.7f, 2.0f } };
            for (int i = 0; i < p.GetLength(0); i++) Peak(b, p[i, 0], p[i, 1], p[i, 2], p[i, 3], i * 13 + 5);
            Piece("CloudSea", b.ToMesh("CloudSea"), Unlit(SoftDotTexture(), Color.white, 1800), root, false);
        }

        Color Shade(float depth) { var c = Color.Lerp(Color.Lerp(FogColor, new Color(FogColor.r * 0.40f, FogColor.g * 0.50f, FogColor.b * 0.52f), 0.9f), FogColor, Mathf.Clamp01((depth - 22f) / 62f) * 0.85f); c.a = 1f; return c; }

        /// <summary>A steep pillar of rock, its feet lost in the cloud.</summary>
        void Peak(StageMesh.Builder b, float side, float depth, float half, float top, int seed)
        {
            const int N = 9; var mid = new Vector2(0.5f, 0.5f); var body = Shade(depth); var lit = Color.Lerp(body, FogColor, 0.35f); lit.a = 1f;
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N * 2f - 1f, c = (i + 1) / (float)N * 2f - 1f; System.Func<float, int, float> high = (t, n) => Mathf.Lerp(top, CloudY + 2f, Mathf.Pow(Mathf.Abs(t), 2.6f)) - (n == 0 || n == N ? 0f : 1.5f * Hash(seed + n * 1.9f)); float w = half * (0.72f + 0.28f * Mathf.Abs(a)), v = half * (0.72f + 0.28f * Mathf.Abs(c)); var tone = (i + seed) % 3 == 0 || a < -0.3f ? lit : body;
                b.ColoredQuad(At(side + a * w * 1.12f, CloudY - 1f, depth), At(side + a * w, high(a, i), depth), At(side + c * v, high(c, i + 1), depth), At(side + c * v * 1.12f, CloudY - 1f, depth), cloud, tone, tone, cloud, mid);
            }
        }

        /// <summary>Pines as pale shapes: on the peaks, and rank behind rank up the slope.</summary>
        void FarPines(Transform root)
        {
            var b = new StageMesh.Builder(); System.Action<float, float, float, float, bool, float> tree = (side, y, depth, h, old, a) =>
            {
                var c = Shade(depth); c.a = a; bool flip = Hash(side * 3.1f) < 0.5f; Vector2 u0 = old ? InkArt.OldPine0 : InkArt.TallPine0, u1 = old ? InkArt.OldPine1 : InkArt.TallPine1; StageDraw.Panel(b, side, y, depth, h * 0.52f, h, new Vector2(flip ? u1.x : u0.x, 0f), new Vector2(flip ? u0.x : u1.x, 1f), c);
            };
            tree(-42f, 1.0f, 49.8f, 4.6f, true, 0.75f); tree(-39.6f, 0.2f, 49.8f, 3.6f, true, 0.7f); tree(-21.4f, 1.6f, 45.8f, 4f, true, 0.8f); tree(-31.4f, 1.8f, 32.8f, 3.4f, true, 0.85f); tree(-29f, 0.9f, 32.8f, 2.8f, true, 0.85f); tree(-13.8f, 0.8f, 30.8f, 2.8f, true, 0.9f);
            for (int r = 0; r < 3; r++) { float d = 26.4f - r * 2.6f; for (float s = PathAt(d) + 1.2f + r; s < 30f; s += 3.1f) tree(s + Roll(-0.9f, 0.9f), Ground(s, d) - 0.6f, d, Roll(6.5f, 9f), false, 0.50f + 0.14f * r); }
            for (int i = 0; i < 5; i++) tree(-28f + i * 4.6f + Roll(-1f, 1f), CloudY - 0.5f, 21f + 2f * Hash(i * 2.3f), Roll(8.4f, 10.4f), false, 0.62f);
            Piece("FarPines", b.ToMesh("FarPines"), Unlit(InkArt.Trees(), Color.white, 2462), root, false);
        }

        // ---------------------------------------------------------------- painted on the ground

        void Painted(Transform root)
        {
            var b = new StageMesh.Builder(); var green = new Color(0.27f, 0.38f, 0.17f);
            StageDraw.Lie(b, 1f, 0.010f, 0.2f, 30f, 13f, Night ? new Color(0.72f, 0.84f, 0.96f, 0.13f) : new Color(1f, 0.92f, 0.74f, 0.10f));
            for (int i = 0; i < (detail == 0 ? 22 : 46); i++)
            {
                // moss, thick at the sides and thin where people walk
                float s = Roll(-15f, 18f), d = Roll(-6.6f, 6.8f), mid = Mathf.Clamp01(1.2f - Mathf.Abs(s - 1f) / 11f) * Mathf.Clamp01(1.1f - Mathf.Abs(d) / 6f), w = Roll(0.7f, 2.4f) * (1.2f - 0.6f * mid); StageDraw.Lie(b, s, 0.012f, d, w, w * Roll(0.3f, 0.5f), Lying(green, 0.78f - 0.45f * mid));
            }
            for (int i = 0; i < (detail == 0 ? 8 : 18); i++) { float w = Roll(1.8f, 4.6f); StageDraw.Lie(b, Roll(-14f, 17f), 0.014f, Roll(-5f, 5.6f), w, w * Roll(0.3f, 0.5f), i % 2 == 0 ? new Color(0.02f, 0.04f, 0.05f, 0.28f) : new Color(Sun.color.r, Sun.color.g, Sun.color.b, Night ? 0.08f : 0.14f)); }
            Piece("GroundTones", b.ToMesh("GroundTones"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);
        }

        // ================================================================ what moves

        Drift[] sea, wisps, falling; StageMesh.QuadBatch seaB, wispB, fallB;

        Drift[] Scatter(int n, float s0, float s1, float y0, float y1, float d0, float d1, float v0, float v1, float z0, float z1)
        {
            var a = new Drift[n]; for (int i = 0; i < n; i++) a[i] = new Drift { p = new Vector3(Roll(s0, s1), Roll(y0, y1), Roll(d0, d1)), speed = Roll(v0, v1), phase = Roll(0f, 6.28f), size = Roll(z0, z1) };
            System.Array.Sort(a, (p, q) => q.p.z.CompareTo(p.p.z)); return a;
        }

        void Effects(Transform root)
        {
            MakeMotes(root, detail == 0 ? 8 : 18, SoftDotTexture()); bool thick = look.mood == StageMood.Mist;
            var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank"); Texture pic = t != null ? (Texture)t : SoftDotTexture(); var puff = t != null ? new Color(1.5f, 1.5f, 1.5f, 1f) : Color.white;
            sea = Scatter(detail == 0 ? 8 : 18, -60f, 10f, CloudY - 0.5f, CloudY + 3.2f, 24f, 78f, 0.3f, 0.8f, 18f, 34f); seaB = Batch("CloudBanks", sea.Length, Unlit(pic, puff, 1801), root);
            wisps = Scatter((detail == 0 ? 5 : 11) - (thick ? 0 : 3), -28f, 30f, 0f, 1f, 8.4f, 21f, 0.18f, 0.42f, 9f, 16f); wispB = Batch("Wisps", wisps.Length, Unlit(pic, puff, 2984), root);
            falling = Scatter(detail == 0 ? 6 : 14, -14f, 17f, 0f, 7f, 5.6f, 11f, 0.35f, 0.7f, 0.14f, 0.24f); fallB = Batch("BambooLeaves", falling.Length, Unlit(null, Color.white, 2988), root);
            Tick(0f, 0f, null);
        }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            if (sway != null) sway.localRotation = Quaternion.Euler(0f, 30f, 0f) * Quaternion.Euler(0f, 0f, 0.16f * Mathf.Sin(time * 0.7f) * Gust) * Quaternion.Euler(0f, -30f, 0f);
            if (seaB != null)
            {
                for (int i = 0; i < sea.Length; i++) { var f = sea[i]; float s = -75f + Mathf.Repeat(f.p.x + 75f + time * f.speed, 95f); var at = At(s, f.p.y, f.p.z); seaB.Set(i, at, f.size, f.size * 0.24f, StageMesh.YawRight(at, eye), new Color(cloud.r, cloud.g, cloud.b, 0.85f * Mathf.Clamp01((s + 75f) / 14f) * Mathf.Clamp01((20f - s) / 14f))); }
                seaB.Apply();
            }
            if (wispB != null)
            {
                float most = look.mood == StageMood.Mist ? 0.46f : 0.22f;
                for (int i = 0; i < wisps.Length; i++) { var f = wisps[i]; float s = -34f + Mathf.Repeat(f.p.x + 34f + time * f.speed * (0.6f + 0.4f * Gust), 70f), low = s < Brink(f.p.z) ? -2.2f : Ground(s, f.p.z) - 0.6f; var at = At(s, Mathf.Lerp(low, low + 1.8f, f.p.y), f.p.z); wispB.Set(i, at, f.size, f.size * 0.19f, StageMesh.YawRight(at, eye), new Color(cloud.r, cloud.g, cloud.b, most * Mathf.Clamp01((s + 34f) / 10f) * Mathf.Clamp01((36f - s) / 10f))); }
                wispB.Apply();
            }
            if (fallB != null)
            {
                for (int i = 0; i < falling.Length; i++)
                {
                    // narrow leaves turning as they come down
                    var f = falling[i]; float y = 7f - Mathf.Repeat(7f - f.p.y + time * f.speed, 7f), a = 0.9f * Mathf.Sin(time * 1.4f + f.phase), s = -14f + Mathf.Repeat(f.p.x + 14f + time * 0.35f * Gust + 0.4f * Mathf.Sin(time + f.phase), 31f); var along = StageDraw.Right * Mathf.Cos(a) + new Vector3(0f, Mathf.Sin(a), 0f); var c = Lying(new Color(0.50f, 0.60f, 0.26f), Mathf.Clamp01(y / 0.4f) * Mathf.Clamp01((7f - y) / 0.8f));
                    fallB.SetLean(i, At(s, y, f.p.z), 0.05f, 0f, new Vector3(0f, Mathf.Cos(a), 0f) - StageDraw.Right * Mathf.Sin(a), along * f.size, c);
                }
                fallB.Apply();
            }
        }

        protected override void Disposed() { seaB = wispB = fallB = null; sway = null; }
    }
}
