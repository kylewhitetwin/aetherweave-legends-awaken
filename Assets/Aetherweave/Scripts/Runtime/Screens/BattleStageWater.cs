using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The water's edge, in two looks (Kyle, 27 Dec: a stage per region; fights on boats happen on a shore or a causeway).
    /// The causeway: a paved stone deck with a timber bridge in it, open water on both sides, garden islands and the island
    /// city behind, torches after dark. The shore: sand and mud running down into the shallows, reeds, palms, a beached canoe,
    /// a far bank in the haze. The water is the painted lake surface, lit like the rest, so it works on every quality; it
    /// drifts, and rings, glints, swells and foam move over it (flat quads in batches). No shader of its own.
    /// Layout decides where everything stands (tests check it), then Build puts it up, like the jungle.
    /// </summary>
    public class WaterStage : StagePlace
    {
        enum Kind { Reeds, FrontReeds, Palm, Bush, Rock, Log, Canoe, Torch, Post, Rail, Garden, FarBank, Leaves }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y, turn; public int seed; }

        StageChoice look;
        bool Deck { get { return look.kind == StageKind.Causeway; } }
        bool Dark { get { return look.hour == StageHour.Night || look.hour == StageHour.Dusk; } }
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        /// <summary>The water lies this far below the floor: well under the deck, just under the sand.</summary>
        float Level { get { return Deck ? -0.85f : -0.16f; } }

        const float DeckNear = -5.7f, DeckFar = 6.9f;

        /// <summary>Where the shore meets the water: a wandering line, further back at the sides.</summary>
        static float Waterline(float side)
        {
            float out0 = Mathf.Clamp01((Mathf.Abs(side - 1f) - 11f) / 6f);
            return 7.6f + 0.55f * Mathf.Sin(side * 0.42f + 0.6f) + 0.3f * Mathf.Sin(side * 1.07f + 2f) + out0 * 1.8f;
        }

        public static WaterStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new WaterStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(s.Deck ? 91 : 61);
            s.Air(root, quality);
            s.TakeSavedLight(look);
            s.modelTint = new Color(0.64f, 0.76f, 0.68f);
            s.Water(root);
            if (s.Deck) s.DeckFloor(root); else s.Sand(root);
            s.Scenery(root, quality);
            s.Haze(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        void Air(Transform root, int quality)
        {
            Color sun; float power, tilt, turn = 58f;
            Grade = new RenderKit.Grade
            {
                exposure = 0.05f, contrast = 11f, saturation = 4f, temperature = 3f, tint = 0f,
                bloom = 0.65f, bloomThreshold = 0.95f, vignette = 0.26f,
                filter = new Color(1f, 0.99f, 0.96f),
                splitShadows = new Color(0.42f, 0.48f, 0.58f), splitHighlights = new Color(0.60f, 0.56f, 0.46f), splitBalance = -10f
            };
            switch (look.hour)
            {
                case StageHour.Dawn:
                    sun = new Color(1f, 0.82f, 0.68f); power = 0.95f; tilt = 20f;
                    AmbientSky = new Color(0.58f, 0.63f, 0.74f); AmbientEquator = new Color(0.62f, 0.57f, 0.56f); AmbientGround = new Color(0.30f, 0.29f, 0.28f);
                    FogColor = new Color(0.82f, 0.75f, 0.73f); FogStart = 34f; FogEnd = 105f;
                    moteTint = new Color(1f, 0.90f, 0.78f);
                    break;
                case StageHour.Dusk:
                    sun = new Color(1f, 0.64f, 0.40f); power = 1.0f; tilt = 16f;
                    AmbientSky = new Color(0.50f, 0.47f, 0.62f); AmbientEquator = new Color(0.58f, 0.46f, 0.45f); AmbientGround = new Color(0.27f, 0.23f, 0.23f);
                    FogColor = new Color(0.80f, 0.55f, 0.46f); FogStart = 34f; FogEnd = 110f; Grade.temperature = 9f; Grade.vignette = 0.32f;
                    moteTint = new Color(1f, 0.74f, 0.44f);
                    break;
                case StageHour.Night:
                    sun = new Color(0.58f, 0.72f, 1f); power = 0.6f; tilt = 38f;
                    AmbientSky = new Color(0.24f, 0.32f, 0.50f); AmbientEquator = new Color(0.22f, 0.28f, 0.42f); AmbientGround = new Color(0.13f, 0.16f, 0.22f);
                    FogColor = new Color(0.12f, 0.18f, 0.31f); FogStart = 30f; FogEnd = 95f; Grade.temperature = -6f; Grade.vignette = 0.34f; Grade.filter = new Color(0.94f, 0.98f, 1f);
                    moteTint = new Color(0.62f, 0.80f, 1f);
                    break;
                default:
                    sun = new Color(1f, 0.95f, 0.82f); power = 1.2f; tilt = 40f;
                    AmbientSky = new Color(0.62f, 0.70f, 0.80f); AmbientEquator = new Color(0.62f, 0.64f, 0.62f); AmbientGround = new Color(0.36f, 0.35f, 0.31f);
                    FogColor = new Color(0.74f, 0.84f, 0.88f); FogStart = 42f; FogEnd = 135f;
                    moteTint = new Color(1f, 0.97f, 0.82f);
                    break;
            }
            if (look.mood == StageMood.Mist)
            {
                bool night = look.hour == StageHour.Night;
                FogColor = Color.Lerp(FogColor, new Color(0.80f, 0.85f, 0.87f), night ? 0.3f : 0.65f); FogStart = 22f; FogEnd = 58f;
                power *= 0.75f; Grade.saturation -= 6f; moteTint = new Color(0.9f, 0.96f, 1f);
            }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War)
            {
                bool war = look.mood == StageMood.War, night = look.hour == StageHour.Night;
                FogColor = Color.Lerp(FogColor, war ? new Color(0.58f, 0.32f, 0.22f) : new Color(0.50f, 0.45f, 0.42f), night ? 0.45f : 0.7f); FogStart = 26f; FogEnd = 80f;
                power *= 0.88f; Grade.contrast += 3f; moteTint = war ? new Color(1f, 0.52f, 0.24f) : new Color(0.62f, 0.58f, 0.55f); moteFall = true;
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
            c = Color.Lerp(c, FogColor, f); c.a = a * (1f - 0.6f * f);
            return c;
        }

        // ================================================================ the water and the floors

        Material water;
        const float WaterTile = 7f;

        void Water(Transform root)
        {
            var t = CityTex.Load("water_lake");
            // the painted surface is a bright pool blue: greener and duller for a lake, a little clearer off the coast
            var tint = Deck ? new Color(0.66f, 0.66f, 0.62f) : new Color(0.76f, 0.74f, 0.66f);
            water = Lit(t != null ? t : ProtoTextures.Rock(), t != null ? tint : new Color(0.30f, 0.50f, 0.58f), 0.8f, 0f);
            var b = new StageMesh.Builder();
            FlatQuad(b, -140f, 150f, -14f, 150f, Level, WaterTile);
            Piece("Water", b.ToMesh("Water"), water, root, false);

            // long soft bands of darker and lighter water, so it doesn't read as one flat colour
            var soft = SoftDotTexture();
            var bands = new StageMesh.Builder();
            // the sky lying on it: hardly any near us, more the flatter we look. It takes the paint's hard blue down too
            Color close = Color.Lerp(FogColor, new Color(0.30f, 0.42f, 0.40f), 0.55f), away = FogColor; close.a = 0.26f; away.a = 0.55f;
            float y0 = Level + 0.01f; var solid = new Vector2(0.5f, 0.5f);
            bands.ColoredQuad(At(-140f, y0, -14f), At(-140f, y0, 12f), At(150f, y0, 12f), At(150f, y0, -14f), close, close, close, close, solid);
            bands.ColoredQuad(At(-140f, y0, 12f), At(-140f, y0, 52f), At(150f, y0, 52f), At(150f, y0, 12f), close, away, away, close, solid);
            bands.ColoredQuad(At(-140f, y0, 52f), At(-140f, y0, 150f), At(150f, y0, 150f), At(150f, y0, 52f), away, away, away, away, solid);
            for (int i = 0; i < (detail == 0 ? 10 : 22); i++)
            {
                float side = Roll(-34f, 40f), depth = Roll(9f, 46f), w = Roll(9f, 22f), d = Roll(1.2f, 3f);
                var c = i % 3 == 0 ? Lying(new Color(0.75f, 0.92f, 0.95f), 0.22f) : new Color(0.02f, 0.09f, 0.14f, 0.26f);
                Lie(bands, At(side, Level + 0.02f, depth), w, d, Fogged(c, At(side, 0f, depth)));
            }
            Piece("WaterBands", bands.ToMesh("WaterBands"), Unlit(soft, Color.white, 2001), root, false);
        }

        /// <summary>A flat quad lying at p, w along the camera's left-right and d away from it, showing a whole texture.</summary>
        static void Lie(StageMesh.Builder b, Vector3 p, float w, float d, Color c)
        {
            Vector3 r = Right * (w * 0.5f), f = Away * (d * 0.5f);
            int i = b.Count;
            b.Quad(p - r - f, p - r + f, p + r + f, p + r - f, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            for (int k = 0; k < 4; k++) b.col[i + k] = c;
        }

        /// <summary>The camera's left-right and its depth, flat on the ground.</summary>
        static Vector3 Right { get { return new Vector3(0.8660254f, 0f, -0.5f); } }
        static Vector3 Away { get { return new Vector3(0.5f, 0f, 0.8660254f); } }

        static void FlatQuad(StageMesh.Builder b, float s0, float s1, float d0, float d1, float y, float tile)
        {
            b.QuadN(At(s0, y, d0), At(s0, y, d1), At(s1, y, d1), At(s1, y, d0),
                new Vector2(s0 / tile, d0 / tile), new Vector2(s0 / tile, d1 / tile), new Vector2(s1 / tile, d1 / tile), new Vector2(s1 / tile, d0 / tile),
                Vector3.up, Vector3.up, Vector3.up, Vector3.up);
        }

        /// <summary>A box standing along the camera's own left-right.</summary>
        static void Block(StageMesh.Builder b, float side, float y, float depth, float w, float h, float d, float tile)
        {
            b.Box(At(side, y, depth), new Vector3(w, h, d), Quaternion.Euler(0f, 30f, 0f), tile);
        }

        /// <summary>The timber bridge where the causeway is cut: from this side to that.</summary>
        const float BridgeLeft = -3.1f, BridgeRight = 3.6f;

        void DeckFloor(Transform root)
        {
            var paving = Mat("stone_paving", new Color(0.70f, 0.67f, 0.63f), new Color(0.80f, 0.82f, 0.86f), 0.12f, 0f, 1f);
            var edge = Mat("stone_block_wall", new Color(0.62f, 0.57f, 0.50f), new Color(0.74f, 0.74f, 0.74f), 0.1f, 0f, 1f);
            var wood = Mat("wood_planks", new Color(0.45f, 0.30f, 0.20f), new Color(0.82f, 0.76f, 0.70f), 0.08f, 0f, 1f);
            var k = new Near();
            float mid = (DeckNear + DeckFar) * 0.5f, deep = DeckFar - DeckNear;
            float[,] parts = { { -80f, BridgeLeft }, { BridgeRight, 90f } };
            for (int i = 0; i < 2; i++)
            {
                float s0 = parts[i, 0], s1 = parts[i, 1], c = (s0 + s1) * 0.5f, w = s1 - s0;
                FlatQuad(k[paving], s0, s1, DeckNear, DeckFar, 0f, 1.6f);
                // the sides going down into the water, and a course of kerb stones along both edges
                Block(k[edge], c, -0.76f, mid, w, 1.5f, deep, 1.6f);
                Block(k[edge], c, 0.07f, DeckNear + 0.25f, w, 0.16f, 0.5f, 1.2f);
                Block(k[edge], c, 0.17f, DeckFar - 0.3f, w, 0.36f, 0.6f, 1.2f);
                // a pier at the cut
                Block(k[edge], i == 0 ? s1 - 0.5f : s0 + 0.5f, -0.7f, mid, 1.1f, 1.38f, deep + 0.7f, 1.4f);
            }
            // the planks lie across the way, each a little higher or lower; gaps show the water between
            float at = BridgeLeft + 0.02f;
            for (int i = 0; at < BridgeRight - 0.2f; i++)
            {
                float w = Mathf.Min(0.46f, BridgeRight - at);
                Block(k[wood], at + w * 0.5f, -0.06f + 0.012f * (i * 7 % 4), mid + 0.05f * (i * 5 % 3 - 1), w - 0.035f, 0.12f, deep - 0.25f, 1.5f);
                at += w;
            }
            for (int i = 0; i < 3; i++) Block(k[wood], (BridgeLeft + BridgeRight) * 0.5f, -0.24f, DeckNear + 1f + i * (deep - 2f) * 0.5f, BridgeRight - BridgeLeft + 0.6f, 0.22f, 0.3f, 1.5f);
            k.Emit(this, "Deck", root);

            // the deck's shadow on the water in front and behind
            var soft = new StageMesh.Builder();
            var dark = new Color(0.01f, 0.04f, 0.07f, 0.5f); var none = new Color(0.01f, 0.04f, 0.07f, 0f);
            var solid = new Vector2(0.5f, 0.5f); float y = Level + 0.03f;
            soft.ColoredQuad(At(-80f, y, DeckFar), At(-80f, y, DeckFar + 2.4f), At(90f, y, DeckFar + 2.4f), At(90f, y, DeckFar), dark, none, none, dark, solid);
            soft.ColoredQuad(At(-80f, y, DeckNear - 1.6f), At(-80f, y, DeckNear), At(90f, y, DeckNear), At(90f, y, DeckNear - 1.6f), none, dark, dark, none, solid);
            Piece("DeckShade", soft.ToMesh("DeckShade"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);
        }

        void Sand(Transform root)
        {
            var clay = new Color(0.68f, 0.59f, 0.45f);
            var sand = Lit(ProtoTextures.Sand(), clay, 0.05f);
            var b = new StageMesh.Builder(); var wet = new StageMesh.Builder();
            var solid = new Vector2(0.5f, 0.5f);
            var mud = new Color(0.16f, 0.12f, 0.08f); var shallow = Lying(new Color(0.62f, 0.74f, 0.62f));
            System.Func<Vector3, Vector2> uv = p => new Vector2(p.x / 3.2f, p.z / 3.2f);
            const float Step = 1.5f;
            for (float s = -78f; s < 88f; s += Step)
            {
                float a = Waterline(s), z = Waterline(s + Step);
                // flat ground, then a gentle slope that goes under the water at the line
                Vector3 n0 = At(s, 0f, -14f), n1 = At(s + Step, 0f, -14f), f0 = At(s, 0f, a - 1.3f), f1 = At(s + Step, 0f, z - 1.3f);
                Vector3 w0 = At(s, Level, a), w1 = At(s + Step, Level, z), u0 = At(s, Level - 0.9f, a + 4f), u1 = At(s + Step, Level - 0.9f, z + 4f);
                b.QuadN(n0, f0, f1, n1, uv(n0), uv(f0), uv(f1), uv(n1), Vector3.up, Vector3.up, Vector3.up, Vector3.up);
                b.QuadN(f0, w0, w1, f1, uv(f0), uv(w0), uv(w1), uv(f1), Vector3.up, Vector3.up, Vector3.up, Vector3.up);
                b.QuadN(w0, u0, u1, w1, uv(w0), uv(u0), uv(u1), uv(w1), Vector3.up, Vector3.up, Vector3.up, Vector3.up);
                // the wet edge: damp sand darkening toward the line, and pale shallows beyond it
                Color c0 = new Color(mud.r, mud.g, mud.b, 0f), c1 = new Color(mud.r, mud.g, mud.b, 0.42f), p0 = shallow, p1 = shallow; p0.a = 0.62f; p1.a = 0f;
                Vector3 up = new Vector3(0f, 0.02f, 0f), d0 = At(s, 0.02f, a - 3f), d1 = At(s + Step, 0.02f, z - 3f);
                wet.ColoredQuad(d0, f0 + up, f1 + up, d1, c0, new Color(mud.r, mud.g, mud.b, 0.22f), new Color(mud.r, mud.g, mud.b, 0.22f), c0, solid);
                wet.ColoredQuad(f0 + up, w0 + up, w1 + up, f1 + up, new Color(mud.r, mud.g, mud.b, 0.22f), c1, c1, new Color(mud.r, mud.g, mud.b, 0.22f), solid);
                Vector3 e0 = At(s, Level + 0.02f, a + 3.4f), e1 = At(s + Step, Level + 0.02f, z + 3.4f);
                wet.ColoredQuad(w0 + up, e0, e1, w1 + up, p0, p1, p1, p0, solid);
            }
            Piece("Sand", b.ToMesh("ShoreSand"), sand, root, false);
            Piece("WetEdge", wet.ToMesh("WetEdge"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);

            // shells, pebbles and bits of reed; soft hollows and rises in the sand
            var bits = new StageMesh.Builder(); var rises = new StageMesh.Builder();
            for (int i = 0; i < (detail == 0 ? 70 : detail == 1 ? 170 : 260); i++)
            {
                float side = Roll(-16f, 19f), depth = Roll(-6.8f, 6.4f), len = Roll(0.05f, 0.16f), a = Roll(0f, 6.28f), pick = Roll(0f, 1f), thin = pick < 0.4f ? 0.2f : 0.7f;
                var c = At(side, 0.03f, depth);
                Vector3 u = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (pick < 0.4f ? len * 1.8f : len * 0.6f), v = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * (len * thin * 0.6f);
                var col = Lying(pick < 0.4f ? new Color(0.50f, 0.44f, 0.24f) : pick < 0.75f ? new Color(0.44f, 0.40f, 0.36f) : new Color(0.90f, 0.84f, 0.76f));
                bits.ColoredQuad(c - u, c - v, c + u, c + v, col, col, col, col, solid);
            }
            Piece("ShoreBits", bits.ToMesh("ShoreBits"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);
            for (int i = 0; i < (detail == 0 ? 10 : 22); i++)
            {
                float side = Roll(-15f, 18f), depth = Roll(-6f, 4.6f), w = Roll(2.4f, 6f);
                var c = i % 2 == 0 ? new Color(Sun.color.r, Sun.color.g, Sun.color.b, look.hour == StageHour.Night ? 0.06f : 0.16f) : new Color(0.18f, 0.12f, 0.07f, 0.24f);
                Lie(rises, At(side, 0.025f, depth), w, w * Roll(0.25f, 0.45f), c);
            }
            Piece("SandRises", rises.ToMesh("SandRises"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);
        }

        // ================================================================ where everything stands

        /// <summary>The props of this place, for the tests: everything that stands up from the floor or the water.</summary>
        public static List<Prop> Props(bool deck, bool torches, int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(deck, torches, detail))
                l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        static List<Item> Layout(bool deck, bool torches, int detail)
        {
            var l = new List<Item>();
            var dice = new System.Random(deck ? 22 : 21);
            System.Func<float, float, float> roll = (a, b) => a + (float)dice.NextDouble() * (b - a);
            System.Action<Kind, float, float, float, float, float> put = (kind, side, depth, r, h, y) =>
                l.Add(new Item { kind = kind, side = side, depth = depth, r = r, h = h, y = y, turn = roll(0f, 360f), seed = l.Count });

            if (deck)
            {
                // along the far kerb: torches after dark, plain stone posts by day; a rail on the bridge
                float[] posts = { -28.5f, -22f, -15.8f, -9.6f, -4.1f, 4.6f, 10.4f, 16.6f, 23f, 29.5f };
                for (int i = 0; i < posts.Length; i++) put(torches && i > 1 && i < 8 ? Kind.Torch : Kind.Post, posts[i], 6.55f, 0.42f, torches && i > 1 && i < 8 ? 1.55f : 0.95f, 0f);
                for (int i = 0; i < 4; i++) put(Kind.Rail, -2.25f + i * 1.67f, 6.55f, 0.835f, 0.95f, 0f);
                // reeds and lily water at the foot of the near side, below the feet
                float[,] front = { { -9.8f, -6.1f }, { -8.4f, -6.4f }, { -6.9f, -6.7f }, { 5.6f, -6.8f }, { 7.2f, -6.5f }, { 8.8f, -6.2f } };
                for (int i = 0; i < front.GetLength(0); i++) put(Kind.FrontReeds, front[i, 0], front[i, 1], 0.65f, FrontHeight(front[i, 1]) + 0.75f, -0.85f);
                // canoes tied up behind the deck, garden islands further out
                put(Kind.Canoe, -7.4f, 9.4f, 2.6f, 0.75f, -0.95f); put(Kind.Canoe, 8.2f, 10.6f, 2.6f, 0.75f, -0.95f);
                if (detail > 0) put(Kind.Canoe, 1.6f, 15.5f, 2.6f, 0.75f, -0.95f);
                float[,] gardens = { { -13f, 17f, 5.2f }, { 13.8f, 18.5f, 5.6f }, { -1f, 24f, 4.6f }, { 27f, 21f, 5f }, { -27f, 21f, 5f } };
                for (int i = 0; i < gardens.GetLength(0); i++) put(Kind.Garden, gardens[i, 0], gardens[i, 1], gardens[i, 2], 0.45f, -0.85f);
                for (int i = 0; i < gardens.GetLength(0); i++)
                    for (int j = 0; j < (detail == 0 ? 3 : 6); j++)
                        put(j % 3 == 2 ? Kind.Bush : Kind.Reeds, gardens[i, 0] + roll(-0.8f, 0.8f) * gardens[i, 2], gardens[i, 1] + roll(-1.2f, 1.2f), 0.9f, j % 3 == 2 ? roll(1f, 1.5f) : roll(1.5f, 2.3f), -0.45f);
                return l;
            }

            // the shore: dark reeds in the near corners
            float[,] near = { { -9.7f, -5.7f }, { -8.2f, -6.3f }, { -6.6f, -6.8f }, { 5.2f, -6.8f }, { 6.8f, -6.5f }, { 8.4f, -6.1f }, { 9.8f, -5.6f } };
            for (int i = 0; i < near.GetLength(0); i++) put(Kind.FrontReeds, near[i, 0], near[i, 1], 0.7f, FrontHeight(near[i, 1]), 0f);
            // reeds in clumps along the line, open water between them
            float[,] clumps = { { -12.6f, 2.4f }, { -6.2f, 1.5f }, { 5.6f, 1.2f }, { 12.2f, 2.6f }, { 20f, 3f }, { -20f, 3f } };
            for (int i = 0; i < clumps.GetLength(0); i++)
                for (int j = 0; j < (detail == 0 ? 4 : detail == 1 ? 7 : 9); j++)
                {
                    float s = clumps[i, 0] + roll(-1f, 1f) * clumps[i, 1];
                    put(Kind.Reeds, s, Waterline(s) + roll(-0.3f, 2.6f), 0.75f, roll(1.3f, 2.3f), -0.25f);
                }
            put(Kind.Canoe, -1.6f, 7.5f, 2.6f, 0.75f, -0.05f);                                   // drawn up on the sand
            put(Kind.Canoe, 9.4f, 13.5f, 2.6f, 0.75f, -0.26f);
            if (detail > 0) put(Kind.Canoe, -9.5f, 18f, 2.6f, 0.75f, -0.26f);
            put(Kind.Rock, 3.3f, 8.6f, 0.8f, 0.7f, -0.2f); put(Kind.Rock, 4.5f, 9.4f, 0.55f, 0.45f, -0.2f); put(Kind.Rock, -9.2f, 8.4f, 0.9f, 0.8f, -0.2f); put(Kind.Rock, 11.4f, 7.4f, 1f, 0.9f, -0.1f);
            put(Kind.Log, 7.6f, 6.7f, 1.5f, 0.42f, 0f);
            put(Kind.Palm, -12.2f, 6.9f, 1.8f, 6f, 0f); put(Kind.Palm, 13.4f, 6.8f, 1.8f, 6.4f, 0f);
            if (detail > 0) { put(Kind.Bush, -14.2f, 7f, 0.9f, 1.1f, 0f); put(Kind.Bush, 15.2f, 7f, 0.9f, 1.2f, 0f); }
            // the far bank, a low green line in the haze
            for (float s = -48f; s <= 56f; s += detail == 0 ? 5f : 3.4f) put(Kind.FarBank, s + roll(-0.8f, 0.8f), 47f + roll(-2f, 2f), 3.2f, roll(2.8f, 4.8f), -0.3f);
            // one spit of land nearer in, on the left
            for (int i = 0; i < (detail == 0 ? 4 : 8); i++) put(Kind.Leaves, -27f + i * 2.2f, 27f + roll(-1f, 1f), 1.9f, roll(1.8f, 3.4f), -0.2f);
            return l;
        }

        // ================================================================ putting it up

        readonly List<Transform> sway = new List<Transform>();
        Transform afloat;      // the canoes on the water, rocking together

        void Scenery(Transform root, int quality)
        {
            bool torches = Dark || look.mood == StageMood.War || look.mood == StageMood.Smoke || look.mood == StageMood.Storm;
            var k = new Near();
            var stone = Mat("temple_stone_dark", new Color(0.40f, 0.36f, 0.33f), Color.white, 0.1f, 0f, 1f);
            var gold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), Color.white, 0.55f, 0.8f, 0.6f);
            var post = Mat("stone_block_wall", new Color(0.62f, 0.57f, 0.50f), new Color(0.74f, 0.74f, 0.74f), 0.1f, 0f, 1f);
            var wood = Mat("wood_planks", new Color(0.40f, 0.28f, 0.18f), new Color(0.62f, 0.52f, 0.44f), 0.08f, 0f, 1f);
            var rock = Lit(ProtoTextures.Rock(), new Color(0.50f, 0.50f, 0.46f), 0.12f);
            var turf = Mat("grass_chinampa", new Color(0.32f, 0.42f, 0.22f), new Color(0.60f, 0.66f, 0.46f), 0.05f, 0f, 0.7f);
            var reeds = Cut(Resources.Load<Texture2D>("Farm/reed_clump"), new Color(1.0f, 1.05f, 0.85f));
            var tule = Cut(Resources.Load<Texture2D>("Farm/grow_tule_3"), new Color(0.72f, 0.80f, 0.62f));
            var shade = Cut(Resources.Load<Texture2D>("Farm/grow_tule_3"), new Color(0.40f, 0.48f, 0.38f));
            var leaves = Cut(CityTex.Load("foliage_frond"), new Color(0.74f, 0.86f, 0.70f));
            k.flat.Add(reeds); k.flat.Add(tule); k.flat.Add(shade); k.flat.Add(leaves); k.flat.Add(turf);
            Material bed = null;

            var swaying = new[] { new StageMesh.Builder(), new StageMesh.Builder() };
            var boats = new StageMesh.Builder();
            int lit = 0;
            foreach (var i in Layout(Deck, torches, detail))
            {
                var at = At(i.side, i.y, i.depth);
                var right = StageMesh.YawRight(at, RestCamera);
                bool flip = i.seed % 2 == 0;
                switch (i.kind)
                {
                    case Kind.Reeds:
                        if (i.seed % 3 == 0) Card(k[reeds], at, i.h * 0.78f, i.h, right, flip); else Card(swaying[i.seed % 2], at, i.h * 0.8f, i.h, right, flip);
                        break;
                    case Kind.FrontReeds: Card(k[shade], at, i.h * 1.1f, i.h, right, flip); break;
                    case Kind.FarBank: case Kind.Leaves: Card(k[leaves], at, i.r * 2f, i.h, right, flip); break;
                    case Kind.Palm: if (!Nature(k, flip ? "ExoticPalmCurve" : "ExoticPalmDefalt", at, i.turn, i.h)) Card(k[leaves], at, i.r * 2f, i.h, right); break;
                    case Kind.Bush: if (!Nature(k, "Bush_Common_Flowers", at, i.turn, i.h, i.r * 2f, false)) Card(k[leaves], at, i.r * 2f, i.h, right); break;
                    case Kind.Rock: Stone(k[rock], at, i.r, i.h, i.seed); break;
                    case Kind.Log: k[wood].Frustum(At(i.side - i.r, i.h * 0.5f, i.depth), i.h * 0.5f, i.h * 0.36f, i.r * 2f, 9, 1.4f, true, Quaternion.Euler(0f, 126f, 0f) * Quaternion.Euler(90f, 0f, 0f)); break;
                    case Kind.Canoe:
                    {
                        // broadside, a little turned; the first on the shore lies on the sand and doesn't rock
                        bool ashore = !Deck && i.y > -0.1f;
                        Canoe(ashore ? k[wood] : boats, at, 30f + (i.seed * 37 % 50 - 25), i.r, i.h, ashore ? 7f : 0f);
                        break;
                    }
                    case Kind.Torch:
                        if (bed == null) { bed = Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f); RenderKit.Emit(bed, new Color(3.2f, 1.45f, 0.35f)); }
                        // the middle four give real light, on High
                        bool near = i.side > -10f && i.side < 11f && lit < 4;
                        if (near) lit++;
                        Brazier(k, root, at, i.h / 2.2f, stone, gold, bed, 1f, near && quality >= 2, i.seed * 1.7f, 2f);
                        break;
                    case Kind.Post:
                        k[post].Box(at + new Vector3(0f, i.h * 0.42f, 0f), new Vector3(0.6f, i.h * 0.84f, 0.6f), Quaternion.Euler(0f, 30f, 0f), 1.2f);
                        k[post].Box(at + new Vector3(0f, i.h * 0.92f, 0f), new Vector3(0.8f, i.h * 0.16f, 0.8f), Quaternion.Euler(0f, 30f, 0f), 1.2f);
                        break;
                    case Kind.Rail:
                        k[wood].Frustum(At(i.side, 0f, i.depth), 0.09f, 0.08f, i.h, 6, 1f, true, Quaternion.identity);
                        for (int j = 0; j < 2; j++) Block(k[wood], i.side, i.h * (0.5f + 0.42f * j), i.depth, i.r * 2f, 0.09f, 0.07f, 1.2f);
                        break;
                    case Kind.Garden:
                        k[wood].Box(at + new Vector3(0f, i.h * 0.4f, 0f), new Vector3(i.r * 2f + 0.3f, i.h * 0.9f, 3.9f), Quaternion.Euler(0f, 30f + (i.seed * 13 % 9 - 4), 0f), 1.4f);
                        k[turf].Box(at + new Vector3(0f, i.h * 0.72f, 0f), new Vector3(i.r * 2f, i.h * 0.5f, 3.6f), Quaternion.Euler(0f, 30f + (i.seed * 13 % 9 - 4), 0f), 2f);
                        break;
                }
            }
            if (Deck) CityBehind(k, post, turf, wood);
            AddSavedProps(k, root, look.kind, quality);
            k.Emit(this, "WaterNear", root);
            for (int i = 0; i < swaying.Length; i++)
                if (swaying[i].Count > 0) sway.Add(Piece("SwayingReeds", swaying[i].ToMesh("SwayingReeds" + i), tule, root, false).transform);
            if (boats.Count > 0) afloat = Piece("Canoes", boats.ToMesh("Canoes"), wood, root, false).transform;

            LilyPads(root);
        }

        /// <summary>A cut-out plant picture as a lit, two-sided material that keeps the picture's edges.</summary>
        Material Cut(Texture2D t, Color tint)
        {
            var m = Lit(t != null ? t : CityTex.Frond(), tint, 0.05f);
            if (t != null && t.name != "tex_foliage_frond") t.wrapMode = TextureWrapMode.Clamp;   // as the farm uses its pictures (Lit sets repeat)
            AlphaCut(m, 0.45f);
            return m;
        }

        static void Card(StageMesh.Builder b, Vector3 foot, float w, float h, Vector3 right, bool flip = false)
        {
            b.Card(foot, w, h, right, new Vector2(flip ? 1f : 0f, 0f), new Vector2(flip ? 0f : 1f, 1f));
        }

        /// <summary>A dugout canoe: a hull drawn from nine cross-sections, open on top, with two thwarts. half is half its length.</summary>
        public static void Canoe(StageMesh.Builder b, Vector3 at, float yaw, float half, float high, float heel)
        {
            const int N = 10;
            var turn = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(heel, 0f, 0f);
            var ring = new Vector3[N + 1, 5]; var inner = new Vector3[N + 1, 5];
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N * 2f - 1f, t2 = t * t, w = 0.52f * Mathf.Sqrt(Mathf.Max(0f, 1f - t2 * t2)) + 0.03f, rise = t2 * t2, top = high * (0.62f + 0.38f * rise), low = high * 0.42f * rise;
                float x = t * half;
                Vector3[] o = { new Vector3(x, top, -w), new Vector3(x, low + 0.12f, -w * 0.78f), new Vector3(x, low, 0f), new Vector3(x, low + 0.12f, w * 0.78f), new Vector3(x, top, w) };
                for (int j = 0; j < 5; j++)
                {
                    ring[i, j] = at + turn * o[j];
                    var p = o[j]; p.z *= 0.84f; p.x *= 0.96f; if (j > 0 && j < 4) p.y += 0.07f;
                    inner[i, j] = at + turn * p;
                }
            }
            for (int i = 0; i < N; i++)
            {
                float u0 = i * 0.36f, u1 = (i + 1) * 0.36f;
                for (int j = 0; j < 4; j++)
                {
                    float v0 = j * 0.3f, v1 = (j + 1) * 0.3f;
                    b.Quad(ring[i, j], ring[i + 1, j], ring[i + 1, j + 1], ring[i, j + 1], new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
                    b.Quad(inner[i, j + 1], inner[i + 1, j + 1], inner[i + 1, j], inner[i, j], new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0), new Vector2(u0, v0));
                }
                // the rims
                b.Quad(ring[i, 0], inner[i, 0], inner[i + 1, 0], ring[i + 1, 0], new Vector2(u0, 0f), new Vector2(u0, 0.1f), new Vector2(u1, 0.1f), new Vector2(u1, 0f));
                b.Quad(inner[i, 4], ring[i, 4], ring[i + 1, 4], inner[i + 1, 4], new Vector2(u0, 0f), new Vector2(u0, 0.1f), new Vector2(u1, 0.1f), new Vector2(u1, 0f));
            }
            for (int s = -1; s <= 1; s += 2) b.Box(at + turn * new Vector3(s * half * 0.36f, high * 0.52f, 0f), new Vector3(0.24f, 0.05f, 0.86f), turn, 1f);
        }

        void LilyPads(Transform root)
        {
            var t = Resources.Load<Texture2D>("Farm/lily_pad");
            if (t == null) return;
            var m = Cut(t, new Color(0.74f, 0.80f, 0.66f));
            var b = new StageMesh.Builder();
            int n = detail == 0 ? 12 : 26;
            for (int i = 0; i < n; i++)
            {
                // in drifts; under the deck's near side too, where only a strip of water shows
                float group = i % 4, side = group < 2 ? -8.5f + group * 5f : 5.5f + group * 4.5f, depth = Deck ? 11.5f + group * 1.7f : 11.6f + group * 1.3f, size = Roll(0.5f, 0.95f);
                if (Deck && i % 3 == 0) { side = Roll(-7f, 9f); depth = -6.7f; size *= 0.8f; }
                var p = At(side + Roll(-1.9f, 1.9f), Level + 0.03f, depth + (Deck && i % 3 == 0 ? Roll(-0.4f, 0.4f) : Roll(-1.1f, 1.1f)));
                float a = Roll(0f, 6.28f);
                Vector3 u = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (size * 0.5f), v = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * (size * 0.5f);
                b.Quad(p - v - u, p - v + u, p + v + u, p + v - u, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            }
            Piece("LilyPads", b.ToMesh("LilyPads"), m, root, false);
        }

        /// <summary>The island city across the water, a few isles with open lake between them.</summary>
        void CityBehind(Near k, Material stone, Material green, Material wood)
        {
            float[,] put = { { -30f, 44f, 24f, 13f }, { -4f, 58f, 24f, 14f }, { 24f, 41f, 22f, 13f }, { 50f, 50f, 26f, 15f }, { -58f, 52f, 26f, 15f } };   // side, depth, width, depth of the isle
            int n = put.GetLength(0);
            var isles = new float[n, 4];
            for (int i = 0; i < n; i++) { var p = At(put[i, 0], 0f, put[i, 1]); isles[i, 0] = p.x; isles[i, 1] = p.z; isles[i, 2] = put[i, 2]; isles[i, 3] = put[i, 3]; }
            Vector3 a = At(-19f, 0f, 45f), b = At(-13f, 0f, 58f), c = At(8f, 0f, 58f), d = At(14f, 0f, 43f);
            float lit = look.hour == StageHour.Night ? 0.6f : look.hour == StageHour.Dusk ? 0.4f : 0f;
            var paint = TownPaint(new Color(0.84f, 0.84f, 0.82f), new Color(0.82f, 0.66f, 0.48f), new Color(0.90f, 0.88f, 0.86f), lit); paint.door = paint.wood = wood;
            TownOnIsles(k, stone, green, isles, new[,] { { a.x, a.z, b.x, b.z, 3f }, { c.x, c.z, d.x, d.z, 3f } }, 78, 1.9f, 3.1f, paint);
        }

        // ================================================================ haze behind

        void Haze(Transform root)
        {
            var b = new StageMesh.Builder();
            var solid = new Vector2(0.5f, 0.5f);
            float far = Deck ? 86f : 64f;
            var low = FogColor; low.a = 1f; var high = Color.Lerp(FogColor, Color.white, 0.12f); high.a = 1f;
            b.ColoredQuad(At(-150f, -3f, far), At(-150f, 18f, far), At(160f, 18f, far), At(160f, -3f, far), low, high, high, low, solid);
            var soft = SoftDotTexture();
            Piece("Haze", b.ToMesh("Haze"), Unlit(soft, Color.white, 1800), root, false);
            if (look.mood != StageMood.War && look.mood != StageMood.Smoke) return;
            // fires along the far side, and their light lying on the water toward us
            var g = new StageMesh.Builder(); var shine = new StageMesh.Builder();
            float[,] fires = { { -26f, 38f, 6f }, { -5f, 50f, 7f }, { 13f, 37f, 5f }, { 31f, 42f, 7f } };
            for (int i = 0; i < fires.GetLength(0); i++)
            {
                float s = fires[i, 0], d = fires[i, 1], z = fires[i, 2];
                var p = At(s, Level - z * 0.42f, d);
                g.color = new Color(1f, 0.46f, 0.14f, look.mood == StageMood.War ? 0.8f : 0.4f);
                g.Card(p, z * 1.5f, z, StageMesh.YawRight(p, RestCamera), Vector2.zero, Vector2.one);
                // a reflection runs from the fire straight toward the eye (which stands at side 0, 18.4 m in front)
                float to = 18.4f + d, n0 = 1f - 3f / to, n1 = 1f - d * 0.72f / to, y = Level + 0.04f, w0 = z * 0.34f, w1 = w0 * 0.6f;
                Vector3 fl = At(s * n0 - w0, y, to * n0 - 18.4f), fr = At(s * n0 + w0, y, to * n0 - 18.4f), nl = At(s * n1 - w1, y, to * n1 - 18.4f), nr = At(s * n1 + w1, y, to * n1 - 18.4f);
                shine.color = new Color(1f, 0.48f, 0.16f, look.mood == StageMood.War ? 0.6f : 0.22f);
                shine.Quad(nl, fl, fr, nr, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            }
            Piece("Fires", g.ToMesh("Fires"), Unlit(soft, Color.white, 2990), root, false);
            Piece("FireShine", shine.ToMesh("FireShine"), Unlit(soft, Color.white, 2002), root, false);
        }

        // ================================================================ what moves

        Drift[] rings, glints, swells, banks, birds, foam;
        StageMesh.QuadBatch ringB, glintB, swellB, bankB, birdB, foamB;
        Color ringTint, glintTint, foamTint, birdTint;

        Drift[] Scatter(int n, float s0, float s1, float d0, float d1, float v0, float v1, float z0, float z1)
        {
            var a = new Drift[n];
            for (int i = 0; i < n; i++) a[i] = new Drift { p = new Vector3(Roll(s0, s1), Level + 0.05f, Roll(d0, d1)), speed = Roll(v0, v1), phase = Roll(0f, 6.28f), size = Roll(z0, z1) };
            return a;
        }

        void Effects(Transform root)
        {
            var soft = SoftDotTexture();
            bool night = look.hour == StageHour.Night;
            float near = Deck ? DeckFar + 0.8f : 9.6f;
            FireEffects(root, detail);
            MakeMotes(root, detail == 0 ? 12 : 26, soft);

            // rings opening on the water (a fish, a drop), glints of sun or moon, slow swells, foam at the sand
            rings = Scatter(detail == 0 ? 7 : 16, -16f, 19f, near, 24f, 0.10f, 0.2f, 1.2f, 2.8f);
            ringTint = Lying(new Color(0.92f, 0.98f, 1f)); ringB = Batch("Rings", rings.Length, Unlit(FarmArt.Ripple(), Color.white, 2005), root);
            glints = Scatter(detail == 0 ? 30 : 80, 0f, 1f, near + 0.4f, 46f, 0.5f, 1.3f, 0.6f, 1.4f);
            for (int i = 0; i < glints.Length; i++)
            {
                // most lie in the sun's own path across the water, the rest anywhere; wider the further out
                var g = glints[i]; float spread = i % 3 == 0 ? 1f : 0.32f;
                g.p.x = 1f + (Roll(-1f, 1f) * spread + (i % 3 == 0 ? 0f : -0.18f)) * (10f + g.p.z * 0.62f);
                g.size *= 0.7f + g.p.z * 0.03f;
            }
            glintTint = night ? new Color(0.72f, 0.84f, 1f) : Color.Lerp(Sun.color, Color.white, 0.45f);
            glintB = Batch("Glints", glints.Length, Unlit(soft, Color.white, 2006), root);
            swells = Scatter(detail == 0 ? 8 : 18, -30f, 34f, near + 1f, 34f, 0.25f, 0.5f, 5f, 11f);
            swellB = Batch("Swells", swells.Length, Unlit(soft, Color.white, 2004), root);
            if (!Deck)
            {
                foam = new Drift[detail == 0 ? 26 : 40];
                for (int i = 0; i < foam.Length; i++) foam[i] = new Drift { p = new Vector3(Mathf.Lerp(-22f, 25f, i / (float)(foam.Length - 1)), Level + 0.06f, 0f), phase = Roll(0f, 0.9f), size = Roll(1.5f, 2.4f) };
                foamTint = Lying(new Color(0.95f, 0.98f, 0.98f)); foamB = Batch("Foam", foam.Length, Unlit(soft, Color.white, 2007), root);
            }
            // egrets wading by day
            var egret = Resources.Load<Texture2D>("Farm/egret");
            if (!Dark && look.mood != StageMood.War && look.mood != StageMood.Smoke && look.mood != StageMood.Storm && egret != null)
            {
                float[,] at = Deck ? new[,] { { -11.2f, 15.4f }, { 12f, 16.8f }, { 14.4f, 17f } } : new[,] { { -4.6f, 10.4f }, { 6.9f, 10.8f }, { 13.6f, 11.6f } };
                birds = new Drift[detail == 0 ? 2 : 3];
                for (int i = 0; i < birds.Length; i++) birds[i] = new Drift { p = new Vector3(at[i, 0], Deck ? -0.42f : Level - 0.1f, at[i, 1]), phase = i * 2.3f, size = 1.25f + 0.12f * i, speed = i == 1 ? -1f : 1f };
                birdTint = Fogged(Color.Lerp(AmbientEquator, Sun.color, 0.7f), At(0f, 0f, 12f)); birdTint.a = 1f;
                birdB = Batch("Egrets", birds.Length, Unlit(egret, Color.white, 2994), root);
            }
            if (look.mood == StageMood.Mist || look.hour == StageHour.Dawn)
            {
                var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank");
                banks = Scatter(detail == 0 ? 5 : 11, -20f, 24f, near + 1.5f, 30f, 0.15f, 0.4f, 9f, 16f);
                for (int i = 0; i < banks.Length; i++) banks[i].p.y = Level - Roll(0.2f, 0.6f);
                bankB = Batch("MistBanks", banks.Length, Unlit(t != null ? t : soft, Color.white, 2992), root);
            }
            Tick(0f, 0f, null);
        }

        /// <summary>A quad lying on the water in a batch: w along the camera's left-right, d away from it.</summary>
        static void Flat(StageMesh.QuadBatch q, int i, Vector3 mid, float w, float d, Color c) { q.SetLean(i, mid - Away * (d * 0.5f), w, 0f, Right, Away * d, c); }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            // the painted surface drifts to the right and a little toward us, with a slow sway
            if (water != null) water.mainTextureOffset = new Vector2(Mathf.Repeat(-time * 0.018f + 0.012f * Mathf.Sin(time * 0.5f), 1f), Mathf.Repeat(time * 0.012f + 0.010f * Mathf.Sin(time * 0.37f + 1f), 1f));
            for (int i = 0; i < sway.Count; i++)
                sway[i].localRotation = Quaternion.Euler(0f, 30f, 0f) * Quaternion.Euler(0f, 0f, Mathf.Sin(time * (0.8f + i * 0.17f) + i * 2.1f) * 0.22f * Gust) * Quaternion.Euler(0f, -30f, 0f);
            if (afloat != null) { afloat.localPosition = new Vector3(0f, 0.035f * Mathf.Sin(time * 0.9f) * Gust, 0f); afloat.localRotation = Quaternion.Euler(0.12f * Mathf.Sin(time * 0.7f), 0f, 0.10f * Mathf.Sin(time * 0.55f + 1f)); }

            if (ringB != null)
            {
                for (int i = 0; i < rings.Length; i++)
                {
                    var f = rings[i];
                    float cyc = time * f.speed + f.phase, life = cyc - Mathf.Floor(cyc), turn = Mathf.Floor(cyc);
                    // each one opens somewhere else
                    float s = f.p.x + (Hash(turn + i * 3.1f) - 0.5f) * 8f, d = f.p.z + (Hash(turn * 1.7f + i) - 0.5f) * 2f, w = f.size * (0.15f + life);
                    var c = ringTint; c.a = 0.55f * (1f - life) * Mathf.Clamp01(life * 8f);
                    var at = At(s, f.p.y, Mathf.Max(d, Deck ? DeckFar + 1.6f : 10f));
                    Flat(ringB, i, at, w, w, Fogged(c, at));
                }
                ringB.Apply();
            }
            if (glintB != null)
            {
                float most = look.mood == StageMood.Mist ? 0.25f : look.hour == StageHour.Night ? 0.55f : 0.8f;
                for (int i = 0; i < glints.Length; i++)
                {
                    var f = glints[i];
                    float a = Mathf.Sin(time * 1.9f * f.speed + f.phase); a = a > 0f ? a * a * a : 0f;
                    var at = At(f.p.x + 0.3f * Mathf.Sin(time * 0.3f + f.phase), f.p.y, f.p.z);
                    var c = glintTint; c.a = a * most;
                    Flat(glintB, i, at, f.size * (1f + a), f.size * 0.22f, Fogged(c, at));
                }
                glintB.Apply();
            }
            if (swellB != null)
            {
                for (int i = 0; i < swells.Length; i++)
                {
                    var f = swells[i];
                    // they roll in toward us and fade before the edge
                    float from = Deck ? DeckFar + 1.5f : 10.5f, span = 36f - from, life = Mathf.Repeat((36f - f.p.z) / span + time * f.speed / span, 1f);
                    var at = At(f.p.x + 0.6f * Mathf.Sin(time * 0.2f + f.phase), f.p.y - 0.02f, 36f - life * span);
                    float a = Mathf.Clamp01(life * 5f) * Mathf.Clamp01((1f - life) * 5f);
                    var c = i % 2 == 0 ? glintTint : new Color(0.02f, 0.08f, 0.14f); c.a = a * (i % 2 == 0 ? 0.26f : 0.30f);
                    Flat(swellB, i, at, f.size, 0.55f + life * 0.35f, Fogged(c, at));
                }
                swellB.Apply();
            }
            if (foamB != null)
            {
                for (int i = 0; i < foam.Length; i++)
                {
                    // the edge comes up the sand, thins and slides back
                    var f = foam[i];
                    float w = time * 0.75f + f.phase + f.p.x * 0.11f, up = 0.5f + 0.5f * Mathf.Sin(w);
                    var at = At(f.p.x, f.p.y + 0.02f, Waterline(f.p.x) + 0.35f - 0.55f * up);
                    var c = foamTint; c.a = 0.26f + 0.5f * Mathf.Clamp01(Mathf.Cos(w) * 0.6f + 0.4f);
                    Flat(foamB, i, at, f.size, 0.30f + 0.16f * up, c);
                }
                foamB.Apply();
            }
            if (birdB != null)
            {
                for (int i = 0; i < birds.Length; i++)
                {
                    // still for a while, then a dip and a look round
                    var f = birds[i];
                    float beat = Mathf.Repeat(time * 0.16f + f.phase, 1f), dip = beat < 0.16f ? Mathf.Sin(beat / 0.16f * Mathf.PI) : 0f;
                    var at = At(f.p.x, f.p.y, f.p.z);
                    var right = StageMesh.YawRight(at, eye) * f.speed;
                    birdB.SetLean(i, at, f.size * 0.75f, f.size * (1f - 0.10f * dip), right, right * (0.16f * dip * f.size), birdTint);
                }
                birdB.Apply();
            }
            if (bankB != null) MistBanks(bankB, banks, time, eye, look.mood == StageMood.Mist ? 0.55f : 0.32f);
        }

        protected override void Disposed() { ringB = glintB = swellB = bankB = birdB = foamB = null; water = null; afloat = null; sway.Clear(); }
    }
}
