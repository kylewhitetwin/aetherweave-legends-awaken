using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The indoor and underground places (Kyle, 27 Dec: a stage per region; the lab lists each by name). They share a floor, a
    /// long back wall that closes the view, fires and their light; each has its own middle:
    /// Halls, a stone passage with a deep doorway. Storeroom, crates, jars and sacks under a hole in the roof. Tomb, painted
    /// walls and stone coffins. Throne, a seat on a dais under a great sun of black stone. Roots, a teal cave of giant roots
    /// over black water (the Depths, and the tunnels). Sunwheel, the wheel chamber of Tonatitlan, where Act 1 ends: laid out
    /// after its painting (bg_sanctum), with the painted wheel itself, awake and turning, all eight shards burning.
    /// Real fire lights exist only on High, so every fire also lays a warm pool on the floor and the wall behind it, on every
    /// quality. By day light falls through the roof; after dark there are only the fires.
    /// </summary>
    public class HallStage : StagePlace
    {
        enum Kind { Pillar, Fire, Bowl, Crate, Jar, Sack, Timber, Coffin, Step, Seat, Frame, Banner, Root, Rubble, Rock }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y, turn; public int seed; }

        /// <summary>The places this class builds.</summary>
        public static bool Mine(StageKind k)
        {
            return k == StageKind.Halls || k == StageKind.Storeroom || k == StageKind.Tomb || k == StageKind.Throne || k == StageKind.Roots || k == StageKind.Sunwheel;
        }

        StageChoice look;
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }
        bool Is(StageKind k) { return look.kind == k; }
        bool Daylit { get { return look.hour == StageHour.Day || look.hour == StageHour.Dawn; } }

        /// <summary>How far back the wall stands; the cave has none.</summary>
        static float WallAt(StageKind k) { return k == StageKind.Sunwheel ? 13.2f : k == StageKind.Throne ? 10.8f : 8.8f; }

        public static HallStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new HallStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(130 + (int)look.kind);
            s.Air(root, quality);
            s.TakeSavedLight(look);
            var k = new Near();
            s.Surfaces();
            if (s.Is(StageKind.Roots)) s.Cave(k, root); else s.Room(k);
            s.Scenery(k, root, quality);
            if (s.Is(StageKind.Sunwheel)) s.Wheel(k, root);
            s.AddSavedProps(k, root, look.kind, quality);
            k.Emit(s, "HallNear", root);
            s.Painted(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        void Air(Transform root, int quality)
        {
            Color sun; float power, tilt = 50f, turn = 50f;
            Grade = new RenderKit.Grade
            {
                exposure = 0.05f, contrast = 11f, saturation = 4f, temperature = 6f, tint = 0f,
                bloom = 0.85f, bloomThreshold = 0.9f, vignette = 0.36f,
                filter = new Color(1f, 0.98f, 0.95f),
                splitShadows = new Color(0.44f, 0.46f, 0.56f), splitHighlights = new Color(0.62f, 0.56f, 0.44f), splitBalance = -10f
            };
            switch (look.hour)
            {
                case StageHour.Dawn:
                    sun = new Color(1f, 0.85f, 0.70f); power = 0.62f;
                    AmbientSky = new Color(0.46f, 0.44f, 0.48f); AmbientEquator = new Color(0.47f, 0.41f, 0.38f); AmbientGround = new Color(0.28f, 0.23f, 0.21f);
                    break;
                case StageHour.Dusk:
                    sun = new Color(1f, 0.76f, 0.52f); power = 0.58f;
                    AmbientSky = new Color(0.43f, 0.38f, 0.39f); AmbientEquator = new Color(0.45f, 0.36f, 0.31f); AmbientGround = new Color(0.26f, 0.20f, 0.17f);
                    break;
                case StageHour.Night:
                    sun = new Color(0.68f, 0.74f, 0.96f); power = 0.45f; Grade.temperature = 2f;
                    AmbientSky = new Color(0.36f, 0.36f, 0.44f); AmbientEquator = new Color(0.36f, 0.32f, 0.34f); AmbientGround = new Color(0.22f, 0.18f, 0.18f);
                    break;
                default:
                    sun = new Color(1f, 0.94f, 0.82f); power = 0.78f;
                    AmbientSky = new Color(0.52f, 0.50f, 0.52f); AmbientEquator = new Color(0.51f, 0.46f, 0.42f); AmbientGround = new Color(0.31f, 0.27f, 0.24f);
                    break;
            }
            FogColor = new Color(0.11f, 0.085f, 0.08f); FogStart = 30f; FogEnd = 74f;
            moteTint = new Color(1f, 0.84f, 0.56f);
            if (Is(StageKind.Roots))
            {
                sun = new Color(0.52f, 0.96f, 0.92f); power *= 0.95f; tilt = 60f;
                AmbientSky = new Color(AmbientSky.r * 0.62f, AmbientSky.g * 1.12f, AmbientSky.b * 1.10f); AmbientEquator = new Color(AmbientEquator.r * 0.62f, AmbientEquator.g * 1.12f, AmbientEquator.b * 1.14f); AmbientGround = new Color(AmbientGround.r * 0.6f, AmbientGround.g * 1.05f, AmbientGround.b * 1.1f);
                FogColor = new Color(0.05f, 0.23f, 0.25f); FogStart = 24f; FogEnd = 54f; Grade.temperature = -8f; moteTint = new Color(0.45f, 1f, 0.82f);
            }
            else if (Is(StageKind.Sunwheel))
            {
                // the wheel lights the room: gold from the back, whatever the hour
                sun = Color.Lerp(sun, new Color(1f, 0.80f, 0.48f), 0.7f); power = Mathf.Max(power, 0.62f);
                AmbientSky = Color.Lerp(AmbientSky, new Color(0.52f, 0.42f, 0.34f), 0.6f); AmbientEquator = Color.Lerp(AmbientEquator, new Color(0.56f, 0.42f, 0.29f), 0.6f);
                Grade.temperature = 10f; Grade.bloom = 1.1f; Grade.vignette = 0.4f; moteTint = new Color(1f, 0.86f, 0.46f);
            }
            else if (Is(StageKind.Throne)) { AmbientEquator = Color.Lerp(AmbientEquator, new Color(0.56f, 0.43f, 0.31f), 0.4f); Grade.temperature += 3f; }
            else if (Is(StageKind.Tomb)) { AmbientSky = Color.Lerp(AmbientSky, new Color(0.34f, 0.40f, 0.48f), 0.4f); Grade.temperature -= 3f; }

            if (look.mood == StageMood.Mist) { FogColor = Color.Lerp(FogColor, new Color(0.42f, 0.47f, 0.50f), 0.6f); FogStart = 20f; FogEnd = 52f; }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War)
            {
                bool war = look.mood == StageMood.War;
                FogColor = Color.Lerp(FogColor, war ? new Color(0.46f, 0.22f, 0.13f) : new Color(0.32f, 0.28f, 0.26f), 0.55f); FogStart = 23f; FogEnd = 64f;
                Grade.contrast += 3f; moteFall = true; moteTint = war ? new Color(1f, 0.52f, 0.22f) : new Color(0.62f, 0.58f, 0.55f);
            }
            ClearColor = FogColor;
            MakeSun(root, quality, sun, power, tilt, turn, 0.55f);
        }

        // ================================================================ surfaces and simple pieces

        Material floor, wall, dark, fret, gold, wood, bed;
        static Quaternion Facing { get { return Quaternion.Euler(0f, 30f, 0f); } }   // square to the camera's own left-right
        static Vector3 Right { get { return new Vector3(0.8660254f, 0f, -0.5f); } }
        static Vector3 Away { get { return new Vector3(0.5f, 0f, 0.8660254f); } }

        void Surfaces()
        {
            var warm = Is(StageKind.Throne) || Is(StageKind.Sunwheel);
            if (Is(StageKind.Storeroom) || Is(StageKind.Roots)) floor = Lit(ProtoTextures.Dirt(), Is(StageKind.Roots) ? new Color(0.50f, 0.54f, 0.50f) : new Color(0.62f, 0.52f, 0.42f), 0.05f);
            else floor = Mat("stone_paving", new Color(0.55f, 0.52f, 0.50f), warm ? new Color(0.80f, 0.68f, 0.60f) : new Color(0.72f, 0.72f, 0.80f), 0.2f, 0f, 0.8f);
            wall = Is(StageKind.Storeroom) ? Mat("plaster_wall", new Color(0.60f, 0.52f, 0.42f), new Color(0.62f, 0.54f, 0.46f), 0.05f, 0f, 0.8f)
                 : Mat("stone_block_wall", new Color(0.44f, 0.40f, 0.38f), warm ? new Color(0.56f, 0.44f, 0.38f) : new Color(0.52f, 0.54f, 0.60f), 0.08f, 0f, 1f);
            dark = Mat("temple_stone_dark", new Color(0.40f, 0.36f, 0.33f), new Color(1.35f, 1.30f, 1.28f), 0.12f, 0f, 1f);   // the carving is nearly black: lifted, or it vanishes in here
            fret = Mat("fret_trim", new Color(0.55f, 0.42f, 0.30f), new Color(1.3f, 1.2f, 1.1f), 0.2f, 0f, 1f);
            gold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), Color.white, 0.55f, 0.8f, 0.6f);
            wood = Mat("wood_planks", new Color(0.45f, 0.30f, 0.20f), new Color(1.12f, 0.96f, 0.80f), 0.08f, 0f, 1f);
        }

        /// <summary>A box standing square to the camera: its middle, its foot, and its size.</summary>
        static void Block(StageMesh.Builder b, float side, float foot, float depth, float w, float h, float d, float tile, bool band = false)
        {
            b.Box(At(side, foot + h * 0.5f, depth), new Vector3(w, h, d), Facing, tile, false, band);
        }

        /// <summary>An upright picture facing the camera's way, flat to the back wall.</summary>
        static void Panel(StageMesh.Builder b, float side, float foot, float depth, float w, float h, Vector2 uv0, Vector2 uv1, Color c)
        {
            int i = b.Count;
            b.Card(At(side, foot, depth), w, h, Right, uv0, uv1);
            for (int k = 0; k < 4; k++) b.col[i + k] = c;
        }

        /// <summary>A flat picture on the floor.</summary>
        static void Lie(StageMesh.Builder b, float side, float y, float depth, float w, float d, Color c)
        {
            int i = b.Count;
            b.Quad(At(side - w * 0.5f, y, depth - d * 0.5f), At(side - w * 0.5f, y, depth + d * 0.5f), At(side + w * 0.5f, y, depth + d * 0.5f), At(side + w * 0.5f, y, depth - d * 0.5f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            for (int k = 0; k < 4; k++) b.col[i + k] = c;
        }

        /// <summary>An upright disc (or ring, when inner isn't 0) facing the fight; uv is the picture's middle and half size.</summary>
        static void Disc(StageMesh.Builder b, Vector3 mid, float inner, float outer, int sides, Vector2 uvMid, Vector2 uvHalf, Color c)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * 2f * Mathf.PI / sides, a1 = (i + 1) * 2f * Mathf.PI / sides;
                Vector2 u0 = new Vector2(Mathf.Sin(a0), Mathf.Cos(a0)), u1 = new Vector2(Mathf.Sin(a1), Mathf.Cos(a1));
                System.Func<Vector2, float, Vector3> p = (u, r) => mid + Right * (u.x * r) + new Vector3(0f, u.y * r, 0f);
                System.Func<Vector2, float, Vector2> t = (u, r) => new Vector2(uvMid.x + u.x * uvHalf.x * r / outer, uvMid.y + u.y * uvHalf.y * r / outer);
                int k = b.Count;
                var n = -Away;
                b.QuadN(p(u0, inner), p(u0, outer), p(u1, outer), p(u1, inner), t(u0, inner), t(u0, outer), t(u1, outer), t(u1, inner), n, n, n, n);
                for (int q = 0; q < 4; q++) b.col[k + q] = c;
            }
        }

        static void Floor(StageMesh.Builder b, float s0, float s1, float d0, float d1, float y, float tile)
        {
            b.QuadN(At(s0, y, d0), At(s0, y, d1), At(s1, y, d1), At(s1, y, d0),
                new Vector2(s0 / tile, d0 / tile), new Vector2(s0 / tile, d1 / tile), new Vector2(s1 / tile, d1 / tile), new Vector2(s1 / tile, d0 / tile),
                Vector3.up, Vector3.up, Vector3.up, Vector3.up);
        }

        /// <summary>A bending tube through these points (roots): thick at the start, thin at the end.</summary>
        static void Tube(StageMesh.Builder b, Vector3[] path, float r0, float r1, int sides, float tile)
        {
            int n = path.Length;
            var ring = new Vector3[n, sides]; var nrm = new Vector3[n, sides];
            float run = 0f; var along = new float[n];
            for (int i = 0; i < n; i++)
            {
                var dir = (path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                var u = Vector3.Cross(dir, Away).normalized; var v = Vector3.Cross(dir, u);
                float r = Mathf.Lerp(r0, r1, i / (float)(n - 1));
                if (i > 0) run += (path[i] - path[i - 1]).magnitude;
                along[i] = run / tile;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * 2f * Mathf.PI / sides;
                    nrm[i, k] = u * Mathf.Cos(a) + v * Mathf.Sin(a); ring[i, k] = path[i] + nrm[i, k] * r;
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int q = (k + 1) % sides; float u0 = k * 1.6f / sides, u1 = (k + 1) * 1.6f / sides;
                    b.QuadN(ring[i, k], ring[i, q], ring[i + 1, q], ring[i + 1, k], new Vector2(u0, along[i]), new Vector2(u1, along[i]), new Vector2(u1, along[i + 1]), new Vector2(u0, along[i + 1]),
                        nrm[i, k], nrm[i, q], nrm[i + 1, q], nrm[i + 1, k]);
                }
        }

        // ================================================================ the rooms

        void Room(Near k)
        {
            float back = WallAt(look.kind);
            Floor(k[floor], -60f, 70f, -14f, back, 0f, Is(StageKind.Storeroom) ? 3.2f : 1.9f);
            Block(k[wall], 5f, 0f, back + 0.5f, 130f, 9f, 1f, Is(StageKind.Storeroom) ? 3f : 2.2f);
            if (Is(StageKind.Storeroom))
            {
                Block(k[wood], 5f, 3.9f, back - 0.12f, 130f, 0.34f, 0.3f, 1.4f);   // a beam along the wall, and a plank skirting
                Block(k[wood], 5f, 0f, back - 0.05f, 130f, 0.5f, 0.12f, 1.4f);
                return;
            }
            Block(k[dark], 5f, 0f, back - 0.12f, 130f, 0.7f, 0.3f, 1.6f);
            Block(k[fret], 5f, Is(StageKind.Tomb) ? 0.72f : 3.55f, back - 0.06f, 130f, 0.5f, 0.16f, 1f, true);
            Block(k[fret], 5f, 4.55f, back - 0.06f, 130f, 0.5f, 0.16f, 1f, true);

            if (Is(StageKind.Halls))
            {
                // the doorway: stepped jambs, a deep dark passage with a light at its end (Painted)
                for (int i = 0; i < 3; i++)
                {
                    float w = 1.55f + i * 0.42f, h = 3.3f + i * 0.34f, d = back - 0.12f - (2 - i) * 0.2f;
                    for (int s = -1; s <= 1; s += 2) Block(k[dark], 0.4f + s * (w + 0.21f), 0f, d, 0.42f, h, 0.5f, 1.5f);
                    Block(k[dark], 0.4f, h - 0.34f, d, w * 2f + 0.84f, 0.42f, 0.5f, 1.5f);
                }
                Block(k[gold], 0.4f, 4.06f, back - 0.6f, 1.1f, 0.22f, 0.1f, 1f);
            }
            else if (Is(StageKind.Throne)) Block(k[Runner()], 0.6f, 0.005f, 0.6f, 3.1f, 0.02f, 13.6f, 1.6f);
        }

        Material Runner() { return Mat("banner_fabric_red", new Color(0.70f, 0.13f, 0.10f), new Color(0.74f, 0.66f, 0.62f), 0.05f, 0f, 0.6f); }

        /// <summary>Under the ground: an earth shelf, black water beyond it, and the far side in the haze. No wall.</summary>
        void Cave(Near k, Transform root)
        {
            const float Edge = 8.4f;
            Floor(k[floor], -60f, 70f, -14f, Edge, 0f, 3.4f);
            var bank = k[Bark()];
            // the shelf's edge is bound with roots lying along it
            for (int i = 0; i < 11; i++)
            {
                float s = -26f + i * 5.6f;
                var path = new Vector3[6];
                for (int q = 0; q < 6; q++) path[q] = At(s + q * 1.45f, 0.02f + 0.2f * Mathf.Sin(q * 1.3f + i), Edge + 0.25f * Mathf.Sin(q * 1.9f + i * 2f));
                Tube(bank, path, 0.3f + 0.08f * (i % 3), 0.16f, 6, 1.6f);
            }
            // thin ones hanging down over the water
            float[,] hang = { { -8f, 12f, 3.4f }, { -2.6f, 10.5f, 4.2f }, { 0.4f, 14f, 3.2f }, { 3.6f, 10.8f, 3.9f }, { 7.8f, 14f, 2.8f }, { -11.6f, 14f, 3f }, { 12f, 11f, 3.8f }, { 17f, 13f, 3f }, { -17f, 11f, 3.6f } };
            for (int i = 0; i < hang.GetLength(0); i++)
            {
                var path = new Vector3[6];
                for (int q = 0; q < 6; q++) path[q] = At(hang[i, 0] + 0.35f * Mathf.Sin(q * 1.1f + i * 2f), Mathf.Lerp(9f, hang[i, 2], q / 5f), hang[i, 1]);
                Tube(bank, path, 0.15f, 0.03f, 5, 1.4f);
            }
            var t = CityTex.Load("water_lake");
            water = Lit(t != null ? t : ProtoTextures.Rock(), t != null ? new Color(0.20f, 0.26f, 0.24f) : new Color(0.05f, 0.14f, 0.16f), 0.85f, 0f);
            var w = new StageMesh.Builder();
            Floor(w, -80f, 90f, Edge - 0.3f, 60f, -0.55f, 7f);
            Piece("BlackWater", w.ToMesh("BlackWater"), water, root, false);
            // old steps and blocks standing in the water
            Block(k[wall], 11.5f, -0.6f, 16f, 6.4f, 1f, 4f, 1.6f); Block(k[wall], 12f, 0.4f, 16.6f, 4.4f, 0.8f, 2.8f, 1.6f); Block(k[wall], 12.4f, 1.2f, 17f, 2.6f, 2.6f, 1.6f, 1.6f);
            Block(k[wall], -13.6f, -0.6f, 19f, 5f, 1.5f, 3f, 1.6f); Block(k[wall], -14f, 0.9f, 19.4f, 3f, 1.2f, 2f, 1.6f);
        }
        Material water, barkMat;
        Material Bark()
        {
            if (barkMat != null) return barkMat;
            var t = Resources.Load<Texture2D>("Models/Nature/Textures/Bark_NormalTree");
            return barkMat = Lit(t != null ? t : ProtoTextures.Bark(), Is(StageKind.Roots) ? new Color(0.58f, 0.66f, 0.58f) : new Color(0.60f, 0.58f, 0.50f), 0.06f);
        }

        // ================================================================ where everything stands

        /// <summary>The props of one of these places, for the tests: everything that stands up from the floor.</summary>
        public static List<Prop> Props(StageKind kind, int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(kind, detail))
                l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        static List<Item> Layout(StageKind kind, int detail)
        {
            var l = new List<Item>();
            var dice = new System.Random(30 + (int)kind);
            float back = WallAt(kind);
            System.Func<float, float, float> roll = (a, b) => a + (float)dice.NextDouble() * (b - a);
            System.Action<Kind, float, float, float, float, float> put = (what, side, depth, r, h, y) =>
                l.Add(new Item { kind = what, side = side, depth = depth, r = r, h = h, y = y, turn = roll(0f, 360f), seed = l.Count });

            // broken stone in the near corners, below the feet
            float[,] near = { { -9.4f, -5.9f }, { -8.1f, -6.5f }, { 7.3f, -6.5f }, { 8.7f, -6.1f } };
            for (int i = 0; i < near.GetLength(0); i++) put(kind == StageKind.Storeroom ? Kind.Sack : Kind.Rubble, near[i, 0], near[i, 1], 0.55f, FrontHeight(near[i, 1]) * roll(0.55f, 0.8f), 0f);

            switch (kind)
            {
                case StageKind.Storeroom:
                    // stacks along the wall, a gap in the middle where the light falls
                    float[,] stacks = { { -14.6f, 3f }, { -11.4f, 2f }, { -8.2f, 3f }, { 4.4f, 2f }, { 7.6f, 3f }, { 10.8f, 2f }, { 14f, 3f }, { 17.4f, 2f }, { -18f, 2f } };
                    for (int i = 0; i < stacks.GetLength(0); i++)
                        for (int j = 0; j < (int)stacks[i, 1]; j++)
                            put(Kind.Crate, stacks[i, 0] + roll(-0.15f, 0.15f) + (j == 2 ? 0.1f : 0f), 7.7f + roll(-0.1f, 0.1f), 0.72f, 1.05f, j * 1.05f);
                    for (int i = 0; i < (detail == 0 ? 6 : 11); i++) put(Kind.Jar, i % 2 == 0 ? -6.2f + i * 0.42f : 9.2f - i * 0.6f + (i > 6 ? 8f : 0f), 7f + (i % 3) * 0.55f, 0.36f, roll(0.75f, 1.15f), 0f);
                    for (int i = 0; i < 6; i++) put(Kind.Sack, i < 3 ? -9.9f + i * 0.75f : 12.3f + (i - 3) * 0.75f, 6.7f + (i % 2) * 0.35f, 0.5f, 0.62f, 0f);
                    put(Kind.Timber, -5f, 8.1f, 0.2f, 4f, 0f); put(Kind.Timber, 2.7f, 8.1f, 0.2f, 4f, 0f); put(Kind.Timber, -12.9f, 8.1f, 0.2f, 4f, 0f); put(Kind.Timber, 12.4f, 8.1f, 0.2f, 4f, 0f);
                    put(Kind.Bowl, -3.2f, 7.4f, 0.4f, 1.2f, 0f); put(Kind.Bowl, 5.9f, 7f, 0.4f, 1.2f, 0f); put(Kind.Bowl, -16.4f, 7.4f, 0.4f, 1.2f, 0f); put(Kind.Bowl, 15.7f, 7.2f, 0.4f, 1.2f, 0f);
                    break;
                case StageKind.Tomb:
                    float[] piers = { -20.4f, -14.2f, -8f, -1.8f, 4.4f, 10.6f, 16.8f, 23f };
                    for (int i = 0; i < piers.Length; i++) put(Kind.Pillar, piers[i], back - 0.45f, 0.42f, 5.4f, 0f);
                    put(Kind.Coffin, -5f, 6.9f, 1.5f, 1.05f, 0f); put(Kind.Coffin, 7.6f, 6.9f, 1.5f, 1.05f, 0f); put(Kind.Coffin, -16f, 6.9f, 1.5f, 1.05f, 0f); put(Kind.Coffin, 18.4f, 6.9f, 1.5f, 1.05f, 0f);
                    put(Kind.Bowl, -8f, 7f, 0.45f, 1.3f, 0f); put(Kind.Bowl, -1.8f, 7f, 0.45f, 1.3f, 0f); put(Kind.Bowl, 4.4f, 7f, 0.45f, 1.3f, 0f); put(Kind.Bowl, 10.8f, 7f, 0.45f, 1.3f, 0f);
                    for (int i = 0; i < 6; i++) put(Kind.Jar, i < 3 ? 0.4f + i * 0.75f : -11f - (i - 3) * 0.7f, 7.6f - (i % 2) * 0.4f, 0.3f, roll(0.5f, 0.85f), 0f);
                    break;
                case StageKind.Throne:
                    for (int i = 0; i < 3; i++) put(Kind.Step, 0.6f, back - 1.5f + i * 0.42f, 3.6f - i * 0.6f, 0.26f, i * 0.26f);
                    put(Kind.Seat, 0.6f, back - 0.75f, 0.95f, 1.9f, 0.78f);
                    float[] cols = { -21f, -14.6f, -9.4f, -4.4f, 5.6f, 10.6f, 15.8f, 22f };
                    for (int i = 0; i < cols.Length; i++) put(Kind.Pillar, cols[i], back - 1.1f, 0.5f, 6.6f, 0f);
                    put(Kind.Banner, -6.9f, back - 0.5f, 0.8f, 5f, 0f); put(Kind.Banner, 8.1f, back - 0.5f, 0.8f, 5f, 0f); put(Kind.Banner, -12f, back - 0.5f, 0.8f, 5f, 0f); put(Kind.Banner, 13.2f, back - 0.5f, 0.8f, 5f, 0f);
                    put(Kind.Fire, -3.6f, 7.6f, 0.5f, 1.7f, 0f); put(Kind.Fire, 4.8f, 7.6f, 0.5f, 1.7f, 0f); put(Kind.Fire, -11f, 7.6f, 0.5f, 1.7f, 0f); put(Kind.Fire, 12.2f, 7.6f, 0.5f, 1.7f, 0f);
                    break;
                case StageKind.Roots:
                    // great roots coming down on both sides, thinner ones across the back; the middle stays open over the water
                    float[,] roots = { { -14f, 8.6f, 0.75f }, { -10.2f, 10.6f, 0.95f }, { -5.6f, 13.5f, 0.6f }, { 6.2f, 11.5f, 0.7f }, { 9.6f, 9.4f, 1.0f }, { 14.6f, 8.4f, 0.8f }, { -20f, 12f, 1f }, { 20.5f, 12f, 1f }, { 1.6f, 21f, 0.7f }, { -9f, 23f, 0.9f }, { 17f, 24f, 0.9f } };
                    for (int i = 0; i < roots.GetLength(0); i++) put(Kind.Root, roots[i, 0], roots[i, 1], roots[i, 2] * 1.5f, 9f, 0f);
                    put(Kind.Rock, -7.6f, 6.9f, 0.9f, 0.8f, 0f); put(Kind.Rock, -6.4f, 7.4f, 0.6f, 0.45f, 0f); put(Kind.Rock, 5f, 7.2f, 0.8f, 0.6f, 0f); put(Kind.Rock, 12.4f, 6.9f, 1f, 0.9f, 0f);
                    put(Kind.Bowl, -3.6f, 7.2f, 0.45f, 1.3f, 0f); put(Kind.Bowl, 7.4f, 7f, 0.45f, 1.3f, 0f);
                    break;
                case StageKind.Sunwheel:
                    // the painting's room: a stair up to the wheel between two painted piers, low walls with fires, columns down both sides
                    for (int i = 0; i < 5; i++) put(Kind.Step, 0.8f, back - 4.1f + i * 0.5f, 4.6f - i * 0.28f, 0.2f, i * 0.2f);
                    put(Kind.Frame, -2.35f, back - 0.75f, 0.42f, 6.4f, 0f); put(Kind.Frame, 3.95f, back - 0.75f, 0.42f, 6.4f, 0f);
                    float[,] aisle = { { -7.4f, 11.6f }, { 9f, 11.6f }, { -10.6f, 8.6f }, { 12.2f, 8.6f }, { -13.4f, 11.6f }, { 15f, 11.6f }, { -19.5f, 11.6f }, { 21f, 11.6f } };
                    for (int i = 0; i < aisle.GetLength(0); i++) put(Kind.Pillar, aisle[i, 0], aisle[i, 1], 0.55f, 7f, 0f);
                    put(Kind.Fire, -6.3f, 8f, 0.6f, 1.9f, 0f); put(Kind.Fire, 7.9f, 8f, 0.6f, 1.9f, 0f); put(Kind.Fire, -12.4f, 7f, 0.7f, 2.1f, 0f); put(Kind.Fire, 14f, 7f, 0.7f, 2.1f, 0f);
                    put(Kind.Banner, -9.2f, back - 0.5f, 0.8f, 5f, 0f); put(Kind.Banner, 10.8f, back - 0.5f, 0.8f, 5f, 0f);
                    put(Kind.Bowl, -4.55f, 9.7f, 0.4f, 0.95f, 0.95f); put(Kind.Bowl, 6.15f, 9.7f, 0.4f, 0.95f, 0.95f);       // on the low walls
                    break;
                default:
                    float[] line = { -21f, -15f, -9.2f, -4f, 4.8f, 10f, 15.8f, 22f };
                    for (int i = 0; i < line.Length; i++) put(Kind.Pillar, line[i], back - 0.8f, 0.5f, 6f, 0f);
                    put(Kind.Fire, -6.6f, 7.2f, 0.5f, 1.6f, 0f); put(Kind.Fire, 7.4f, 7.2f, 0.5f, 1.6f, 0f); put(Kind.Fire, -12.2f, 7.2f, 0.5f, 1.6f, 0f); put(Kind.Fire, 13f, 7.2f, 0.5f, 1.6f, 0f);
                    put(Kind.Jar, -2.8f, 7.9f, 0.34f, 0.9f, 0f); put(Kind.Jar, 3.5f, 7.9f, 0.34f, 0.95f, 0f);
                    break;
            }
            return l;
        }

        // ================================================================ putting it up

        /// <summary>A fire's foot on the floor, how strong it is, and its flicker.</summary>
        struct Glow { public float side, depth, y, size, phase; public bool raised; }
        readonly List<Glow> glowsAt = new List<Glow>();

        void Scenery(Near k, Transform root, int quality)
        {
            int lit = 0;
            Material cloth = null, clay = null, sack = null, rock = null;
            foreach (var i in Layout(look.kind, detail))
            {
                var at = At(i.side, i.y, i.depth);
                switch (i.kind)
                {
                    case Kind.Pillar:
                    {
                        var m = Is(StageKind.Throne) || Is(StageKind.Sunwheel) ? dark : wall;
                        Block(k[m], i.side, 0f, i.depth, i.r * 2f, i.h, i.r * 2f, 1.7f);
                        Block(k[dark], i.side, 0f, i.depth, i.r * 2.6f, 0.45f, i.r * 2.6f, 1.4f);
                        Block(k[fret], i.side, 3.1f, i.depth, i.r * 2.12f, 0.5f, i.r * 2.12f, 1f, true);
                        if (m == dark) Block(k[gold], i.side, 2.92f, i.depth, i.r * 2.2f, 0.1f, i.r * 2.2f, 1f);
                        break;
                    }
                    case Kind.Fire: case Kind.Bowl:
                    {
                        if (bed == null) { bed = Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f); RenderKit.Emit(bed, new Color(3.2f, 1.45f, 0.35f)); }
                        bool real = quality >= 2 && lit < 4 && i.side > -13f && i.side < 15f;
                        if (real) lit++;
                        Brazier(k, root, at, i.h / 2.2f, dark, gold, bed, 1f, real, i.seed * 1.7f, 2f);
                        glowsAt.Add(new Glow { side = i.side, depth = i.depth, y = i.y + i.h, raised = i.y > 0.1f, size = i.h / 1.6f, phase = i.seed * 1.7f });
                        break;
                    }
                    case Kind.Crate:
                    {
                        var turn = Quaternion.Euler(0f, 30f + (i.seed * 37 % 13 - 6), 0f); var mid = at + new Vector3(0f, i.h * 0.5f, 0f);
                        k[wood].Box(mid, new Vector3(i.r * 2f, i.h - 0.03f, i.r * 1.9f), turn, 1.3f);
                        // battens, and the mark burned into the front
                        var b = k[dark];
                        for (int s = -1; s <= 1; s += 2) b.Box(mid + turn * new Vector3(s * (i.r - 0.07f), 0f, -i.r * 0.95f - 0.02f), new Vector3(0.12f, i.h - 0.03f, 0.05f), turn, 1f);
                        b.Box(mid + turn * new Vector3(0f, -0.06f, -i.r * 0.95f - 0.005f), new Vector3(0.2f, 0.36f, 0.02f), turn, 1f); b.Box(mid + turn * new Vector3(0.1f, -0.19f, -i.r * 0.95f - 0.006f), new Vector3(0.38f, 0.12f, 0.02f), turn, 1f);
                        break;
                    }
                    case Kind.Jar:
                        if (clay == null) clay = Lit(ProtoTextures.Dirt(), new Color(0.74f, 0.44f, 0.30f), 0.16f);
                        k[clay].Frustum(at, i.r * 0.55f, i.r, i.h * 0.55f, 10, 1f, false, Quaternion.identity);
                        k[clay].Frustum(at + new Vector3(0f, i.h * 0.55f, 0f), i.r, i.r * 0.5f, i.h * 0.32f, 10, 1f, false, Quaternion.identity);
                        k[clay].Frustum(at + new Vector3(0f, i.h * 0.87f, 0f), i.r * 0.5f, i.r * 0.66f, i.h * 0.13f, 10, 1f, true, Quaternion.identity);
                        break;
                    case Kind.Sack:
                        if (sack == null) sack = Lit(ProtoTextures.Sand(), new Color(0.66f, 0.55f, 0.40f), 0.03f);
                        Stone(k[sack], at, i.r, i.h, i.seed);
                        break;
                    case Kind.Rubble: case Kind.Rock:
                        if (rock == null) rock = Lit(ProtoTextures.Rock(), Is(StageKind.Roots) ? new Color(0.44f, 0.54f, 0.50f) : new Color(0.46f, 0.43f, 0.41f), 0.08f);
                        Stone(k[rock], at, i.r, i.h, i.seed);
                        break;
                    case Kind.Timber: Block(k[wood], i.side, 0f, i.depth, 0.36f, i.h, 0.36f, 1.4f); break;
                    case Kind.Coffin:
                        Block(k[wall], i.side, 0f, i.depth, i.r * 2f, 0.72f, 1.3f, 1.4f);
                        Block(k[fret], i.side, 0.16f, i.depth, i.r * 2.03f, 0.4f, 1.34f, 1f, true);
                        Block(k[wall], i.side, 0.72f, i.depth, i.r * 2.14f, 0.2f, 1.5f, 1.4f); Block(k[gold], i.side, 0.92f, i.depth, i.r * 1.5f, 0.06f, 0.16f, 1f); Block(k[wall], i.side, 0.92f, i.depth + 0.12f, i.r * 1.7f, 0.12f, 0.7f, 1.4f);
                        break;
                    case Kind.Step:
                        Block(k[i.seed % 2 == 0 ? dark : wall], i.side, i.y, (i.depth + WallAt(look.kind)) * 0.5f, i.r * 2f, i.h, WallAt(look.kind) - i.depth, 1.5f);
                        Block(k[gold], i.side, i.y + i.h - 0.05f, i.depth - 0.01f, i.r * 2f, 0.05f, 0.04f, 1f);   // a gold nosing, so the stair reads in the dark
                        break;
                    case Kind.Seat:
                    {
                        // a high-backed stone seat, gold edges, a jaguar skin over it
                        var skin = Mat("jaguar_pelt", new Color(0.80f, 0.58f, 0.28f), new Color(0.90f, 0.84f, 0.76f), 0.05f, 0f, 0f);
                        Block(k[dark], i.side, i.y, i.depth, i.r * 2f, 0.62f, 0.9f, 1.2f); Block(k[dark], i.side, i.y, i.depth + 0.38f, i.r * 1.7f, i.h, 0.24f, 1.2f);
                        Block(k[skin], i.side, i.y + 0.62f, i.depth - 0.06f, i.r * 1.36f, 0.06f, 0.84f, 0.9f); Block(k[skin], i.side, i.y + 0.3f, i.depth - 0.48f, i.r * 1.0f, 0.38f, 0.05f, 0.9f);
                        for (int s = -1; s <= 1; s += 2) { Block(k[gold], i.side + s * i.r * 0.9f, i.y + 0.62f, i.depth - 0.02f, 0.2f, 0.36f, 0.86f, 1f); Block(k[gold], i.side + s * i.r * 0.86f, i.y, i.depth + 0.36f, 0.1f, i.h + 0.12f, 0.3f, 1f); }
                        Block(k[gold], i.side, i.y + i.h, i.depth + 0.36f, i.r * 1.8f, 0.14f, 0.3f, 1f);
                        break;
                    }
                    case Kind.Frame:
                    {
                        var paint = Mat("beam_painted", new Color(0.50f, 0.20f, 0.14f), new Color(1.15f, 1.05f, 1f), 0.1f, 0f, 0f);
                        Block(k[dark], i.side, 0f, i.depth, i.r * 2.5f, i.h, 0.9f, 1.5f);
                        Panel(k[paint], i.side, 1f, i.depth - 0.47f, i.r * 1.9f, 4.9f, new Vector2(0.10f, 0f), new Vector2(0.90f, 2.6f), Color.white);
                        for (int s = -1; s <= 1; s += 2) Block(k[gold], i.side + s * i.r * 1.02f, 1f, i.depth - 0.46f, 0.07f, 4.9f, 0.06f, 1f);
                        break;
                    }
                    case Kind.Banner:
                        // a long cloth flat to the wall
                        if (cloth == null) cloth = Runner();
                        Block(k[cloth], i.side, 1.5f, i.depth, i.r * 1.7f, i.h - 1.5f, 0.05f, 1.6f);
                        Block(k[gold], i.side, 1.42f, i.depth, i.r * 1.9f, 0.1f, 0.1f, 1f);
                        Disc(k[gold], At(i.side, 3.1f, i.depth - 0.05f), 0.26f, 0.44f, 16, new Vector2(0.5f, 0.5f), new Vector2(0.3f, 0.3f), Color.white);
                        break;
                    case Kind.Root:
                    {
                        // from above the picture down to the ground, spreading into three toes
                        float r = i.r / 1.5f, way = i.side < 1f ? 1f : -1f; int seed = i.seed; float foot = i.depth > 8.5f ? -0.7f : -0.05f;
                        var path = new Vector3[8];
                        for (int q = 0; q < 8; q++)
                        {
                            float t = q / 7f;
                            path[q] = At(i.side - way * (1f - t) * (1.8f + seed % 3) + 0.5f * Mathf.Sin(t * 5f + seed), Mathf.Lerp(9f, foot + 0.5f, Mathf.Pow(t, 0.85f)), i.depth + 0.4f * Mathf.Sin(t * 4f + seed * 2f));
                        }
                        Tube(k[Bark()], path, r, r * 0.72f, i.depth < 16f ? 9 : 6, 2.4f);
                        if (i.depth > 16f) break;
                        for (int j = 0; j < 4; j++)
                        {
                            float a = -1.9f + j * 1.1f + 0.2f * (seed % 3);
                            var toe = new Vector3[5];
                            for (int q = 0; q < 5; q++) { float t = q / 4f; toe[q] = path[7] + (Right * Mathf.Cos(a) - Away * (0.4f * Mathf.Sin(a) + 0.1f)) * (t * r * 3f) + new Vector3(0f, 0.35f * Mathf.Sin(t * 2.6f) - t * 0.55f, 0f); }
                            Tube(k[Bark()], toe, r * 0.46f, r * 0.10f, 6, 1.6f);
                        }
                        break;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- the Sunwheel

        static readonly Vector2 WheelInPicture = new Vector2(0.4934f, 0.5903f);        // the wheel's middle in bg_sanctum, and its half size
        static readonly Vector2 WheelHalf = new Vector2(0.1047f, 0.1861f);
        const float WheelSide = 0.8f, WheelR = 2.3f;
        static Vector3 WheelMid { get { return At(WheelSide, 3.12f, WallAt(StageKind.Sunwheel) - 0.62f); } }
        Transform turning;

        void Wheel(Near k, Transform root)
        {
            float back = WallAt(StageKind.Sunwheel);
            // the carved panel it stands against, and its gold rim
            Block(k[dark], WheelSide, 0.6f, back - 0.2f, 5.6f, 5.8f, 0.4f, 1.8f);
            Disc(k[gold], WheelMid - Away * 0.02f, WheelR * 0.985f, WheelR * 1.09f, 48, new Vector2(0.5f, 0.5f), new Vector2(1.4f, 1.4f), Color.white);
            // low walls either side of the stair, faced with the fret, a small fire on each
            for (int s = -1; s <= 1; s += 2)
            {
                Block(k[dark], WheelSide + s * 5.35f, 0f, back - 2.2f, 1.5f, 0.95f, 3.6f, 1.5f);
                Block(k[fret], WheelSide + s * 5.35f, 0.2f, back - 2.2f, 1.54f, 0.5f, 3.64f, 1f, true);
            }
            // animals painted along the walls, as in the chamber's own painting: the lower half of the garden mural
            var beasts = CityTex.Load("mural_4");
            if (beasts != null)
            {
                var m = Mat("mural_4", Color.white, new Color(1.0f, 0.84f, 0.70f), 0.06f, 0f, 0f);
                k.flat.Add(m);
                float[] sides = { -17.2f, -11.2f, 12.8f, 18.8f };
                for (int i = 0; i < sides.Length; i++) Panel(k[m], sides[i], 0.8f, back - 0.1f, 5.6f, 2.5f, new Vector2(i % 2, 0.02f), new Vector2(1 - i % 2, 0.62f), Color.white);
            }

            // the wheel's face: the painted one; without the picture, the city's
            Texture face = null; Vector2 mid = WheelInPicture, half = WheelHalf;
            var picture = Game.DB != null ? Game.DB.Background("sanctum") : null;
            if (picture != null && picture.texture != null && picture.name.Contains("sanctum")) face = picture.texture;
            else { face = CityTex.Sunwheel(); mid = half = new Vector2(0.5f, 0.5f); }
            var b = new StageMesh.Builder();
            Disc(b, Vector3.zero, 0f, WheelR, 48, mid, half, Color.white);
            // unlit: it is the light here
            var go = Piece("Sunwheel", b.ToMesh("Sunwheel"), Unlit(face, new Color(1f, 0.97f, 0.90f), 2001), root, false);
            go.transform.localPosition = WheelMid - Away * 0.04f;
            turning = go.transform;
        }

        // ---------------------------------------------------------------- what is painted on: light, shade, pictures

        void Painted(Transform root)
        {
            var soft = SoftDotTexture();
            var solid = new Vector2(0.5f, 0.5f);
            float back = WallAt(look.kind);
            var shade = new StageMesh.Builder();
            if (Is(StageKind.Roots))
            {
                // haze closing the cave, light standing in it, and that light lying on the water
                float far = 34f;
                var low = FogColor; low.a = 1f; var high = Color.Lerp(FogColor, new Color(0.02f, 0.06f, 0.09f), 0.55f); high.a = 1f;
                shade.ColoredQuad(At(-90f, -2f, far), At(-90f, 4f, far), At(100f, 4f, far), At(100f, -2f, far), low, high, high, low, solid);
                shade.ColoredQuad(At(-90f, 4f, far), At(-90f, 14f, far), At(100f, 14f, far), At(100f, 4f, far), high, high, high, high, solid);
                Piece("CaveHaze", shade.ToMesh("CaveHaze"), Unlit(soft, Color.white, 1800), root, false);
                var g = new StageMesh.Builder();
                float[,] pools = { { -3.5f, 28f, 13f }, { 8f, 30f, 10f }, { -19f, 29f, 10f }, { 25f, 29f, 11f } };
                for (int i = 0; i < pools.GetLength(0); i++)
                {
                    Panel(g, pools[i, 0], -0.55f - pools[i, 2] * 0.3f, pools[i, 1], pools[i, 2] * 1.4f, pools[i, 2], Vector2.zero, Vector2.one, new Color(0.18f, 0.86f, 0.80f, 0.42f));
                    Lie(g, pools[i, 0] * 0.8f, -0.52f, 17f, pools[i, 2] * 0.6f, 15f, new Color(0.22f, 0.92f, 0.84f, 0.26f));
                }
                Piece("CaveLight", g.ToMesh("CaveLight"), Unlit(soft, Color.white, 2001), root, false);
            }
            else
            {
                // the wall goes dark toward the top and the foot, so the fires carry it
                Color none = new Color(0.02f, 0.015f, 0.02f, 0f), deep = new Color(0.02f, 0.015f, 0.02f, 0.80f), some = new Color(0.02f, 0.015f, 0.02f, 0.42f);
                float d = back - 0.16f;
                shade.ColoredQuad(At(-60f, 2.6f, d), At(-60f, 6.6f, d), At(70f, 6.6f, d), At(70f, 2.6f, d), none, deep, deep, none, solid);
                shade.ColoredQuad(At(-60f, 0.008f, back - 2.6f), At(-60f, 0.008f, back - 0.2f), At(70f, 0.008f, back - 0.2f), At(70f, 0.008f, back - 2.6f), none, some, some, none, solid);
                if (Is(StageKind.Halls))
                {
                    // inside the doorway: dark, with a far light and its glow on the threshold
                    Color hole = new Color(0.03f, 0.022f, 0.025f, 1f);
                    shade.ColoredQuad(At(-1.15f, 0f, back - 0.3f), At(-1.15f, 3.1f, back - 0.3f), At(1.95f, 3.1f, back - 0.3f), At(1.95f, 0f, back - 0.3f), hole, hole, hole, hole, solid);
                    Panel(shade, 0.4f, -0.9f, back - 0.31f, 2.5f, 3.9f, Vector2.zero, Vector2.one, Daylit ? new Color(1f, 0.92f, 0.74f, 0.75f) : new Color(1f, 0.58f, 0.24f, 0.62f));
                    Lie(shade, 0.4f, 0.01f, back - 1.6f, 3.2f, 3.4f, Daylit ? new Color(1f, 0.92f, 0.74f, 0.4f) : new Color(1f, 0.58f, 0.24f, 0.34f));
                }
                Piece("Shade", shade.ToMesh("HallShade"), Unlit(soft, Color.white, 2001), root, false);
            }

            // worn, lighter ground where they fight: keeps the floor shadows and the rings easy to see
            var worn = new StageMesh.Builder();
            var pale = Is(StageKind.Roots) ? new Color(0.40f, 0.80f, 0.72f) : Is(StageKind.Sunwheel) || Is(StageKind.Throne) ? new Color(1f, 0.74f, 0.42f) : new Color(0.96f, 0.82f, 0.66f);
            Lie(worn, 1f, 0.012f, 0.4f, 34f, 15f, new Color(pale.r, pale.g, pale.b, 0.17f));
            for (int i = 0; i < (detail == 0 ? 8 : 16); i++)
            {
                float w = Roll(1.6f, 4.4f);
                Lie(worn, Roll(-14f, 17f), 0.014f, Roll(-5.6f, 5.6f), w, w * Roll(0.3f, 0.5f), i % 2 == 0 ? new Color(0.03f, 0.02f, 0.02f, 0.26f) : new Color(pale.r, pale.g, pale.b, 0.10f));
            }
            // light from the roof (by day; the moon through the granary's hole at any hour)
            bool shaft = Daylit || Is(StageKind.Storeroom);
            var beam = Daylit ? Color.Lerp(Sun.color, Color.white, 0.3f) : new Color(0.62f, 0.76f, 1f);
            if (shaft) Lie(worn, Is(StageKind.Storeroom) ? -0.6f : 1.2f, 0.016f, 3.6f, 7.5f, 4.2f, new Color(beam.r, beam.g, beam.b, 0.34f));
            Piece("Worn", worn.ToMesh("WornFloor"), Unlit(soft, Color.white, 2001), root, false);
            if (shaft)
            {
                var s = new StageMesh.Builder();
                float mid = Is(StageKind.Storeroom) ? -0.6f : 1.2f;
                for (int i = 0; i < 3; i++)
                {
                    float w = 1.3f + 0.5f * i, side = mid + (i - 1) * 1.1f;
                    s.color = new Color(beam.r, beam.g, beam.b, 0.15f);
                    Vector3 l = At(side - w * 0.5f, -1.2f, 6.2f + i * 0.3f), r = At(side + w * 0.5f, -1.2f, 6.2f + i * 0.3f), up = At(2.6f, 10f, 0.6f) - At(0f, 0f, 0f);
                    s.Quad(l, l + up, r + up, r, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
                }
                Piece("RoofLight", s.ToMesh("RoofLight"), Unlit(soft, Color.white, 2990), root, false);
            }

            if (Is(StageKind.Tomb)) Murals(root, back);
            if (Is(StageKind.Throne)) CarvedSun(root, new Vector3(0f, 3.55f, 0f) + At(0.6f, 0f, back - 0.2f), 1.95f);
            if (Is(StageKind.Sunwheel))
            {
                // the sun set in the chamber's floor, and red lines round it as in the painting
                var medal = CityTex.Load("plaza_medallion");
                if (medal != null)
                {
                    var m = Lit(medal, new Color(1.5f, 1.35f, 1.2f), 0.3f, 0.15f); AlphaCut(m, 0.4f); m.renderQueue = 2001;   // under the shadows and rings
                    var f = new StageMesh.Builder(); Lie(f, 1f, 0.02f, 0.6f, 6.4f, 6.4f, Color.white);
                    Piece("FloorSun", f.ToMesh("FloorSun"), m, root, false);
                }
                var red = new StageMesh.Builder(); var c = new Color(0.62f, 0.16f, 0.09f, 0.75f);
                for (int i = 0; i < 2; i++)
                {
                    float o = i * 0.5f, l = -9.6f - o, r = 11.6f + o, n = -4.9f - o, fa = 6f + o, w = 0.09f;
                    System.Action<float, float, float, float> bar = (s0, s1, d0, d1) => red.ColoredQuad(At(s0, 0.018f, d0), At(s0, 0.018f, d1), At(s1, 0.018f, d1), At(s1, 0.018f, d0), c, c, c, c, solid);
                    bar(l, r, fa - w, fa + w); bar(l - w, l + w, n, fa); bar(r - w, r + w, n, fa);
                }
                Piece("FloorLines", red.ToMesh("FloorLines"), Unlit(soft, Color.white, 2001), root, false);
            }
        }

        /// <summary>The tomb's painted walls: three of the city's murals in turn, darkened by age.</summary>
        void Murals(Transform root, float back)
        {
            string[] names = { "mural_1", "mural_3", "mural_6" };
            for (int i = 0; i < names.Length; i++)
            {
                if (CityTex.Load(names[i]) == null) continue;
                var b = new StageMesh.Builder();
                for (int j = i; j < 7; j += 3) Panel(b, -17.3f + j * 6.2f, 1.32f, back - 0.05f, 5.1f, 3.1f, Vector2.zero, Vector2.one, Color.white);
                Piece("Mural", b.ToMesh("Mural" + i), Mat(names[i], Color.white, new Color(1.15f, 1.06f, 0.96f), 0.06f, 0f, 0f), root, false);
            }
        }

        /// <summary>A great sun carved in black stone, with a gold rim, on the wall.</summary>
        void CarvedSun(Transform root, Vector3 mid, float r)
        {
            var medal = CityTex.Load("plaza_medallion");
            if (medal == null) return;
            var m = Lit(medal, new Color(1.5f, 1.3f, 1.15f), 0.3f, 0.2f); AlphaCut(m, 0.4f);
            var b = new StageMesh.Builder();
            Disc(b, mid, 0f, r, 40, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Color.white);
            Piece("CarvedSun", b.ToMesh("CarvedSun"), m, root, false);
            var g = new StageMesh.Builder();
            Disc(g, mid - Away * 0.02f, r * 0.99f, r * 1.07f, 40, new Vector2(0.5f, 0.5f), new Vector2(1.2f, 1.2f), Color.white);
            Piece("SunRim", g.ToMesh("SunRim"), gold, root, false);
        }

        // ================================================================ what moves

        Drift[] worms, rise, banks, drips;
        StageMesh.QuadBatch poolB, wormB, riseB, bankB, dripB, haloB, shardB;

        void Effects(Transform root)
        {
            var soft = SoftDotTexture();
            FireEffects(root, detail);
            // two pools a fire: on the floor in front of it and on whatever stands behind
            if (glowsAt.Count > 0) poolB = Batch("FirePools", glowsAt.Count * 2, Unlit(soft, Color.white, 2002), root);
            MakeMotes(root, detail == 0 ? 14 : 30, soft);
            if (Is(StageKind.Roots))
            {
                worms = new Drift[detail == 0 ? 40 : 110];
                for (int i = 0; i < worms.Length; i++) worms[i] = new Drift { p = new Vector3(Roll(-22f, 25f), i % 4 == 0 ? Roll(0f, 1.2f) : Roll(1.6f, 6.4f), Roll(7.6f, 25f)), speed = Roll(0.4f, 1.1f), phase = Roll(0f, 6.28f), size = Roll(0.07f, 0.2f) };
                wormB = Batch("Glowworms", worms.Length, Unlit(soft, Color.white, 2996), root);
            }
            if (Is(StageKind.Roots) || Is(StageKind.Storeroom) || Is(StageKind.Tomb))
            {
                // water dripping from above: a drop, then its ring
                drips = new Drift[detail == 0 ? 3 : 6];
                for (int i = 0; i < drips.Length; i++) drips[i] = new Drift { p = new Vector3(-12f + i * 5f + Roll(-1f, 1f), 0f, Is(StageKind.Roots) ? Roll(10f, 14f) : Roll(5.7f, 6.6f)), speed = Roll(0.16f, 0.26f), phase = Roll(0f, 1f), size = Roll(0.5f, 0.9f) };
                dripB = Batch("Drips", drips.Length, Unlit(FarmArt.Ripple(), Color.white, 2002), root);
            }
            if (Is(StageKind.Sunwheel))
            {
                haloB = Batch("WheelLight", 14, Unlit(soft, Color.white, 2002), root);      // halo, floor light, rays
                shardB = Batch("Shards", 16, Unlit(soft, Color.white, 2995), root);          // eight shards, each a glow and a spark
                rise = new Drift[detail == 0 ? 14 : 34];
                for (int i = 0; i < rise.Length; i++) rise[i] = new Drift { p = new Vector3(1f + Roll(-6f, 6f), 0f, Roll(-1.5f, 8f)), speed = Roll(0.10f, 0.24f), phase = Roll(0f, 1f), size = Roll(0.07f, 0.17f) };
                riseB = Batch("RisingLight", rise.Length, Unlit(soft, Color.white, 2997), root);   // behind the fighters
            }
            if (look.mood == StageMood.Mist || Is(StageKind.Roots))
            {
                var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank");
                banks = new Drift[detail == 0 ? 4 : 8];
                for (int i = 0; i < banks.Length; i++) banks[i] = new Drift { p = new Vector3(Roll(-20f, 24f), Is(StageKind.Roots) ? -0.9f : -0.5f, Is(StageKind.Roots) ? Roll(9.5f, 24f) : Roll(5.8f, 8f)), speed = Roll(0.12f, 0.35f), phase = 0f, size = Roll(8f, 13f) };
                bankB = Batch("MistBanks", banks.Length, Unlit(t != null ? t : soft, Color.white, 2992), root);
            }
            Tick(0f, 0f, null);
        }

        /// <summary>A quad in a batch from its foot along up, w wide along right (any direction, lying or standing).</summary>
        static void Set(StageMesh.QuadBatch q, int i, Vector3 foot, Vector3 up, Vector3 right, float w, Color c) { q.SetLean(i, foot, w, 0f, right, up, c); }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            if (water != null) water.mainTextureOffset = new Vector2(Mathf.Repeat(time * 0.006f, 1f), Mathf.Repeat(time * 0.004f, 1f));
            if (poolB != null)
            {
                float back = WallAt(look.kind), most = look.hour == StageHour.Day ? 0.34f : 0.52f;
                for (int i = 0; i < glowsAt.Count; i++)
                {
                    var g = glowsAt[i];
                    float beat = 1f + 0.16f * (Mathf.PerlinNoise(time * 2.6f, g.phase * 3f) - 0.5f) + 0.05f * Mathf.Sin(time * 7f + g.phase), w = 5.4f * g.size * beat, d = 3.6f * g.size * beat;
                    var c = new Color(1f, 0.52f, 0.20f, most * beat);
                    var fl = c; if (g.raised) fl.a = 0f;
                    Set(poolB, i * 2, At(g.side, 0.024f, g.depth - d * 0.62f), Away * d, Right, w, fl);
                    float h = 4.6f * g.size * beat; c.a = most * 0.85f * beat;
                    if (Is(StageKind.Roots)) c.a = 0f;   // nothing behind it to light
                    Set(poolB, i * 2 + 1, At(g.side, g.y + 0.5f - h * 0.5f, back - 0.18f), new Vector3(0f, h, 0f), Right, 4.4f * g.size * beat, c);
                }
                poolB.Apply();
            }
            if (wormB != null)
            {
                for (int i = 0; i < worms.Length; i++)
                {
                    var f = worms[i];
                    var at = At(f.p.x + 0.15f * Mathf.Sin(time * 0.3f + f.phase), f.p.y + 0.1f * Mathf.Sin(time * 0.5f * f.speed + f.phase), f.p.z);
                    float a = 0.45f + 0.5f * Mathf.Sin(time * f.speed + f.phase * 3f);
                    wormB.Set(i, at, f.size, f.size, StageMesh.YawRight(at, eye), i % 5 == 0 ? new Color(0.60f, 1f, 0.55f, a) : new Color(0.32f, 1f, 0.88f, a));
                }
                wormB.Apply();
            }
            if (dripB != null)
            {
                for (int i = 0; i < drips.Length; i++)
                {
                    var f = drips[i];
                    float life = Mathf.Repeat(time * f.speed + f.phase, 1f), open = Mathf.Clamp01((life - 0.7f) / 0.3f), w = f.size * (0.2f + open);
                    Set(dripB, i, At(f.p.x, Is(StageKind.Roots) ? -0.5f : 0.03f, f.p.z) - Away * (w * 0.5f), Away * w, Right, w, new Color(0.80f, 0.92f, 0.96f, open > 0f ? 0.5f * (1f - open) : 0f));
                }
                dripB.Apply();
            }
            if (bankB != null) MistBanks(bankB, banks, time, eye, Is(StageKind.Roots) ? 0.22f : 0.4f);
            if (haloB != null) TickWheel(time, eye);
        }

        /// <summary>The wheel turns, slowly; its light breathes over the room, and light comes up through the floor.</summary>
        void TickWheel(float time, Vector3 eye)
        {
            var mid = WheelMid;
            float angle = time * 4f, breath = 0.5f + 0.5f * Mathf.Sin(time * 0.8f);
            if (turning != null) turning.localRotation = Quaternion.AngleAxis(-angle, Away);
            var up = new Vector3(0f, 1f, 0f);
            float h = WheelR * (3.5f + 0.2f * breath);
            Set(haloB, 0, mid - Away * 0.1f - up * (h * 0.5f), up * h, Right, h, new Color(1f, 0.72f, 0.30f, 0.30f + 0.08f * breath));
            // its light down the stair and across the floor toward us
            Set(haloB, 1, At(WheelSide, 0.03f, -3.2f), Away * 13.5f, Right, 13f, new Color(1f, 0.78f, 0.38f, 0.46f + 0.08f * breath));
            for (int i = 0; i < 12; i++)
            {
                // rays standing out from the rim, long and short, going round the other way
                float a = (i * 30f - angle * 0.6f) * Mathf.Deg2Rad, len = (i % 2 == 0 ? 4.2f : 2.6f) * (0.85f + 0.3f * Mathf.Sin(time * 1.1f + i * 1.7f));
                var dir = Right * Mathf.Sin(a) + up * Mathf.Cos(a); var side = Right * Mathf.Cos(a) - up * Mathf.Sin(a);
                Set(haloB, 2 + i, mid - Away * 0.09f + dir * (WheelR * 0.72f), dir * len, side, 0.95f, new Color(1f, 0.86f, 0.50f, 0.46f));
            }
            haloB.Apply();
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + angle) * Mathf.Deg2Rad, beat = 0.8f + 0.2f * Mathf.Sin(time * 2.3f + i * 0.9f), big = 1.05f * beat, small = 0.36f * beat;
                var at = mid - Away * 0.14f + Right * (Mathf.Sin(a) * WheelR * 0.88f) + up * (Mathf.Cos(a) * WheelR * 0.88f);
                Set(shardB, i * 2, at - up * (big * 0.5f), up * big, Right, big, new Color(0.30f, 1f, 0.90f, 0.62f));
                Set(shardB, i * 2 + 1, at - up * (small * 0.5f), up * small, Right, small, new Color(0.94f, 1f, 0.98f, 1f));
            }
            shardB.Apply();
            for (int i = 0; i < rise.Length; i++)
            {
                var f = rise[i];
                float life = Mathf.Repeat(time * f.speed + f.phase, 1f);
                var at = At(f.p.x + 0.25f * Mathf.Sin(time * 0.6f + f.phase * 6.28f), life * 5.2f, f.p.z);
                float a = Mathf.Clamp01(life * 6f) * (1f - life), size = f.size;
                // drawn out upward, like threads of light
                riseB.Set(i, at, size, size * 4.5f, StageMesh.YawRight(at, eye), i % 3 == 0 ? new Color(0.45f, 1f, 0.92f, a) : new Color(1f, 0.88f, 0.52f, a));
            }
            riseB.Apply();
        }

        protected override void Disposed() { poolB = wormB = riseB = bankB = dripB = haloB = shardB = null; water = null; turning = null; }
    }
}
