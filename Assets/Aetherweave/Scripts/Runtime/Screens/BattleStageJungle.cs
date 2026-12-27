using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The jungle, and the open maize fields as its second look (Kyle, 27 Dec: a stage per region). A trodden clearing where
    /// the fighters stand; behind it great trunks with roots and vines, ferns, palms and bushes, then rows of leaves fading
    /// into green haze. The fields have rows of maize running away from the camera, a thatched hut and a wattle fence.
    /// Layout first decides where everything stands (tests check it keeps out of the fighters' way), then Build puts it up:
    /// models and cards merged into one mesh per material. Low graphics and Battery Saver get fewer plants, no light shafts
    /// and fewer drifting things.
    /// </summary>
    public class JungleStage : StagePlace
    {
        enum Kind { Trunk, Palm, Tree, Bush, BigPlant, Fern, Leaves, Dark, Vine, Bough, Rock, Log, Maize, YoungMaize, Hut, Fence, Basket, Stump }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts (vines and boughs hang).</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y, turn; public int seed; }

        StageChoice look;
        bool Fields { get { return look.kind == StageKind.Fields; } }
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        public static JungleStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new JungleStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(look.kind == StageKind.Fields ? 71 : 41);
            s.Air(root, quality);
            s.TakeSavedLight(look);
            s.modelTint = new Color(0.74f, 0.78f, 0.66f);
            s.Ground(root);
            s.Scenery(root);
            s.Haze(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        void Air(Transform root, int quality)
        {
            Color sun; float power, tilt, turn = 55f;
            Grade = new RenderKit.Grade
            {
                exposure = 0.05f, contrast = 12f, saturation = 6f, temperature = 6f, tint = -2f,
                bloom = 0.6f, bloomThreshold = 0.95f, vignette = 0.28f,
                filter = new Color(1f, 0.99f, 0.94f),
                splitShadows = new Color(0.42f, 0.50f, 0.52f), splitHighlights = new Color(0.60f, 0.56f, 0.42f), splitBalance = -10f
            };
            switch (look.hour)
            {
                case StageHour.Dawn:
                    sun = new Color(1f, 0.86f, 0.68f); power = 1.0f; tilt = 24f;
                    AmbientSky = new Color(0.56f, 0.64f, 0.68f); AmbientEquator = new Color(0.56f, 0.56f, 0.48f); AmbientGround = new Color(0.26f, 0.27f, 0.20f);
                    FogColor = new Color(0.72f, 0.74f, 0.64f);
                    break;
                case StageHour.Dusk:
                    sun = new Color(1f, 0.70f, 0.46f); power = 1.0f; tilt = 22f;
                    AmbientSky = new Color(0.48f, 0.47f, 0.58f); AmbientEquator = new Color(0.50f, 0.43f, 0.40f); AmbientGround = new Color(0.24f, 0.21f, 0.19f);
                    FogColor = new Color(0.62f, 0.47f, 0.38f); Grade.temperature = 10f; Grade.saturation = 0f; Grade.vignette = 0.32f;
                    moteTint = new Color(1f, 0.72f, 0.38f);
                    break;
                case StageHour.Night:
                    sun = new Color(0.56f, 0.70f, 1f); power = 0.55f; tilt = 40f;
                    AmbientSky = new Color(0.22f, 0.30f, 0.44f); AmbientEquator = new Color(0.20f, 0.27f, 0.36f); AmbientGround = new Color(0.12f, 0.15f, 0.18f);
                    FogColor = new Color(0.10f, 0.17f, 0.24f); Grade.temperature = -6f; Grade.vignette = 0.34f; Grade.filter = new Color(0.94f, 0.98f, 1f);
                    moteTint = new Color(0.62f, 0.80f, 1f);
                    break;
                default:
                    sun = new Color(1f, 0.94f, 0.74f); power = 1.25f; tilt = 42f;
                    AmbientSky = new Color(0.54f, 0.64f, 0.56f); AmbientEquator = new Color(0.50f, 0.56f, 0.42f); AmbientGround = new Color(0.24f, 0.26f, 0.17f);
                    FogColor = Fields ? new Color(0.78f, 0.80f, 0.62f) : new Color(0.50f, 0.64f, 0.46f);
                    moteTint = new Color(1f, 0.94f, 0.62f);
                    break;
            }
            // measured from the camera: the fighters stand 16 to 24 m off, the jungle's last leaves about 50 m
            FogStart = Fields ? 34f : 26f; FogEnd = Fields ? 95f : 66f;
            if (look.mood == StageMood.Mist)
            {
                FogColor = Color.Lerp(FogColor, new Color(0.78f, 0.84f, 0.82f), 0.65f); FogStart = 21f; FogEnd = 48f;
                power *= 0.75f; Grade.saturation -= 6f; moteTint = new Color(0.9f, 0.96f, 1f);
            }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War)
            {
                FogColor = Color.Lerp(FogColor, new Color(0.56f, 0.36f, 0.26f), 0.6f); FogStart = 22f; FogEnd = 54f;
                power *= 0.9f; Grade.contrast += 3f; moteTint = new Color(1f, 0.50f, 0.20f);
            }
            ClearColor = FogColor;
            MakeSun(root, quality, sun, power, tilt, turn, 0.6f);
        }

        // ================================================================ the ground

        void Ground(Transform root)
        {
            var grass = Mat("grass_chinampa", new Color(0.32f, 0.42f, 0.22f), Fields ? new Color(0.72f, 0.74f, 0.52f) : new Color(0.56f, 0.62f, 0.44f), 0.05f, 0f, 0.7f);
            // the ground runs along the camera's own left-right, so the fields' furrows run straight away from it
            var g = new StageMesh.Builder();
            GroundQuad(g, -70f, 80f, -14f, 75f, 0f, 1.7f);
            Piece("Ground", g.ToMesh("JungleGround"), grass, root, false);
            if (Fields)
            {
                var soil = Mat("farm_soil", new Color(0.36f, 0.24f, 0.16f), new Color(0.95f, 0.86f, 0.74f), 0.05f, 0f, 1f);
                var f = new StageMesh.Builder();
                GroundQuad(f, -48f, -1.8f, 6.2f, 40f, 0.015f, 3f);
                GroundQuad(f, 2.2f, 56f, 6.2f, 40f, 0.015f, 3f);
                Piece("Furrows", f.ToMesh("FieldFurrows"), soil, root, false);
            }
            // the trodden clearing the fighters stand in, with an uneven rim, and the track leading off between the trees
            var clay = Fields ? new Color(0.62f, 0.48f, 0.32f) : new Color(0.44f, 0.35f, 0.24f);
            var earth = Lit(ProtoTextures.Dirt(), clay, 0.04f);
            var e = new StageMesh.Builder();
            // its rim fades into the grass: a strip of the same earth, unlit but in the colour this light gives it
            var fade = new StageMesh.Builder();
            float down = Mathf.Max(0f, -(Sun.transform.rotation * Vector3.forward).y) * Sun.intensity;
            var full = new Color(clay.r * (AmbientSky.r + Sun.color.r * down), clay.g * (AmbientSky.g + Sun.color.g * down), clay.b * (AmbientSky.b + Sun.color.b * down), 1f);
            // unlit surfaces get no fog, so the strips carry it themselves (over the earth texture's middle grey, 0.72)
            System.Func<Vector3, float, Color> Edge = (p, a) =>
            {
                float f = Mathf.Clamp01(((p - RestCamera).magnitude - FogStart) / (FogEnd - FogStart));
                var c = Color.Lerp(full, new Color(FogColor.r / 0.72f, FogColor.g / 0.72f, FogColor.b / 0.72f), f); c.a = a;
                return c;
            };
            const int Rim = 48;
            var rim = new Vector3[Rim]; var outer = new Vector3[Rim];
            for (int i = 0; i < Rim; i++)
            {
                float a = i * 2f * Mathf.PI / Rim, wob = 1f + 0.05f * Mathf.Sin(a * 5f + 1f) + 0.04f * Mathf.Sin(a * 11f + 2f), wide = 1.5f + 0.6f * Mathf.Sin(a * 9f);
                float side = Mathf.Sin(a) * 13.8f * wob, depth = Mathf.Cos(a) * 5.6f * wob;
                rim[i] = At(1f + side, 0.02f, -0.6f + depth);
                outer[i] = At(1f + side + Mathf.Sin(a) * wide, 0.035f, -0.6f + depth + Mathf.Cos(a) * wide);
            }
            var mid = At(1f, 0.02f, -0.6f);
            for (int i = 0; i < Rim; i++)
            {
                int q = (i + 1) % Rim;
                e.QuadN(mid, rim[i], rim[q], rim[q], World(mid), World(rim[i]), World(rim[q]), World(rim[q]), Vector3.up, Vector3.up, Vector3.up, Vector3.up);
                // it starts a little inside the solid edge, so no line shows between them
                Vector3 lift = new Vector3(0f, 0.015f, 0f), in0 = Vector3.Lerp(rim[i], mid, 0.06f) + lift, in1 = Vector3.Lerp(rim[q], mid, 0.06f) + lift;
                Strip(fade, in0, rim[i] + lift, rim[q] + lift, in1, Edge(in0, 0f), Edge(rim[i], 1f), Edge(rim[q], 1f), Edge(in1, 0f));
                Strip(fade, rim[i] + lift, outer[i], outer[q], rim[q] + lift, Edge(rim[i], 1f), Edge(outer[i], 0f), Edge(outer[q], 0f), Edge(rim[q], 1f));
            }
            // the track: solid in the middle, fading to both sides
            const float TY = 0.03f, FY = 0.04f;
            Vector3 l0 = At(-1.6f, TY, 4.2f), r0 = At(1.8f, TY, 4.2f);
            for (int i = 1; i <= 9; i++)
            {
                float d = 4.2f + i * 4f, c = Fields ? 0.2f : Mathf.Sin(i * 0.55f) * 1.6f, w = 1.1f + 0.2f * Mathf.Sin(i * 2.1f);
                Vector3 l1 = At(c - w, TY, d), r1 = At(c + w, TY, d);
                e.QuadN(l0, l1, r1, r0, World(l0), World(l1), World(r1), World(r0), Vector3.up, Vector3.up, Vector3.up, Vector3.up);
                Vector3 up = new Vector3(0f, FY - TY, 0f), off = At(1.2f, 0f, 0f) - At(0f, 0f, 0f);
                Strip(fade, l0 - off + up, l1 - off + up, l1 + up, l0 + up, Edge(l0, 0f), Edge(l1, 0f), Edge(l1, 1f), Edge(l0, 1f));
                Strip(fade, r0 + up, r1 + up, r1 + off + up, r0 + off + up, Edge(r0, 1f), Edge(r1, 1f), Edge(r1, 0f), Edge(r0, 0f));
                l0 = l1; r0 = r1;
            }
            Piece("Clearing", e.ToMesh("Clearing"), earth, root, false);
            Piece("ClearingRim", fade.ToMesh("ClearingRim"), Unlit(ProtoTextures.Dirt(), Color.white, 2001), root, false);

            // fallen leaves (or straw) and soft pools of light and shade: flat, unlit, one mesh each
            var litter = new StageMesh.Builder();
            var solid = new Vector2(0.5f, 0.5f);
            float lit = Shade;
            int n = detail == 0 ? 90 : detail == 1 ? 220 : 340;
            for (int i = 0; i < n; i++)
            {
                float side = Roll(-15f, 18f), depth = Roll(-6.5f, 9f), len = Roll(0.10f, 0.24f), a = Roll(0f, 6.28f);
                var c = At(side, 0.045f, depth);
                var u = new Vector3(Mathf.Sin(a) * len, 0f, Mathf.Cos(a) * len); var v = new Vector3(Mathf.Cos(a) * len * 0.4f, 0f, -Mathf.Sin(a) * len * 0.4f);
                float pick = Roll(0f, 1f);
                var col = Fields ? Color.Lerp(new Color(0.72f, 0.58f, 0.30f), new Color(0.52f, 0.42f, 0.22f), pick)
                                 : pick < 0.45f ? new Color(0.36f, 0.42f, 0.18f) : pick < 0.8f ? new Color(0.52f, 0.36f, 0.18f) : new Color(0.60f, 0.46f, 0.20f);
                col = new Color(col.r * lit, col.g * lit, col.b * lit, 1f);
                litter.ColoredQuad(c - u, c - v, c + u, c + v, col, col, col, col, solid);
            }
            var soft = SoftDotTexture();
            Piece("Litter", litter.ToMesh("Litter"), Unlit(soft, Color.white, 2002), root, false);
            var pools = new StageMesh.Builder();
            for (int i = 0; i < (detail == 0 ? 8 : 18); i++)
            {
                bool bright = i % 2 == 0;
                float side = Roll(-14f, 17f), depth = Roll(-5f, 9f), w = Roll(1.6f, 4.2f), d = w * Roll(0.35f, 0.6f);
                pools.color = bright ? new Color(Sun.color.r, Sun.color.g, Sun.color.b, look.hour == StageHour.Night || look.mood == StageMood.Mist ? 0.10f : 0.30f) : new Color(0.03f, 0.05f, 0.03f, Fields ? 0.16f : 0.34f);
                pools.Quad(At(side - w * 0.5f, 0.05f, depth - d * 0.5f), At(side - w * 0.5f, 0.05f, depth + d * 0.5f), At(side + w * 0.5f, 0.05f, depth + d * 0.5f), At(side + w * 0.5f, 0.05f, depth - d * 0.5f),
                    new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            }
            Piece("LightPools", pools.ToMesh("LightPools"), Unlit(soft, Color.white, 2002), root, false);
        }

        /// <summary>How bright unlit things are at this hour.</summary>
        float Shade { get { return look.hour == StageHour.Night ? 0.42f : look.hour == StageHour.Dusk ? 0.78f : 1f; } }

        static void Strip(StageMesh.Builder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c0, Color c1, Color c2, Color c3)
        {
            int i = b.Count;
            b.QuadN(p0, p1, p2, p3, World(p0), World(p1), World(p2), World(p3), Vector3.up, Vector3.up, Vector3.up, Vector3.up);
            b.col[i] = c0; b.col[i + 1] = c1; b.col[i + 2] = c2; b.col[i + 3] = c3;
        }

        static Vector2 World(Vector3 p) { return new Vector2(p.x / 3.5f, p.z / 3.5f); }

        static void GroundQuad(StageMesh.Builder b, float s0, float s1, float d0, float d1, float y, float tile)
        {
            b.QuadN(At(s0, y, d0), At(s0, y, d1), At(s1, y, d1), At(s1, y, d0),
                new Vector2(s0 / tile, d0 / tile), new Vector2(s0 / tile, d1 / tile), new Vector2(s1 / tile, d1 / tile), new Vector2(s1 / tile, d0 / tile),
                Vector3.up, Vector3.up, Vector3.up, Vector3.up);
        }

        // ================================================================ where everything stands

        /// <summary>The props of this place, for the tests: everything that stands up from the floor.</summary>
        public static List<Prop> Props(bool fields, int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(fields, detail))
                l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        static List<Item> Layout(bool fields, int detail)
        {
            var l = new List<Item>();
            var dice = new System.Random(fields ? 12 : 11);
            System.Func<float, float, float> roll = (a, b) => a + (float)dice.NextDouble() * (b - a);
            System.Action<Kind, float, float, float, float, float> put = (kind, side, depth, r, h, y) =>
                l.Add(new Item { kind = kind, side = side, depth = depth, r = r, h = h, y = y, turn = roll(0f, 360f), seed = l.Count });

            // the near rim, below the nearest feet: low dark ferns in the bottom corners of the picture
            float[,] front = { { -9.6f, -5.6f }, { -8.0f, -6.3f }, { -6.4f, -6.7f }, { 4.6f, -6.8f }, { 6.2f, -6.5f }, { 7.8f, -6.1f }, { 9.4f, -5.6f } };
            for (int i = 0; i < front.GetLength(0); i++)
                put(Kind.Dark, front[i, 0], front[i, 1], 0.8f, FrontHeight(front[i, 1]) * roll(0.8f, 1f), 0f);

            if (fields)
            {
                // the hut on the right, its fence, baskets by the door
                put(Kind.Hut, 9.5f, 11.5f, 2.9f, 4.6f, 0f);
                put(Kind.Basket, 6.2f, 8.6f, 0.45f, 0.55f, 0f); put(Kind.Basket, 7.1f, 8.2f, 0.4f, 0.75f, 0f);
                for (float s = -15f; s < -3f; s += 2.6f) put(Kind.Fence, s, 6.9f, 1.25f, 0.85f, 0f);
                for (float s = 13.4f; s < 20f; s += 2.6f) put(Kind.Fence, s, 6.9f, 1.25f, 0.85f, 0f);
                // maize in rows running away from the camera, one to a furrow: young plants first, so heads stand clear of it
                int rows = detail == 0 ? 6 : detail == 1 ? 9 : 12;
                for (float side = -30f; side <= 36f; side += 1.5f)
                {
                    if (side > -2.6f && side < 3f) continue;                       // the track
                    for (int i = 0; i < rows; i++)
                    {
                        float depth = 8.1f + i * (i < 6 ? 1.35f : 1.7f);
                        if (side > 4.6f && side < 13.4f && depth < 15.5f) continue;   // the hut's yard
                        if (Mathf.Abs(side - 2f) > 17f + depth * 0.55f) continue;   // never in the picture
                        bool young = i < 2;
                        put(young ? Kind.YoungMaize : Kind.Maize, side + roll(-0.18f, 0.18f), depth + roll(-0.2f, 0.2f), young ? 0.55f : 0.85f, young ? roll(1.0f, 1.35f) : roll(2.0f, 2.6f), 0f);
                    }
                }
                put(Kind.Tree, -13f, 25f, 2.6f, 6.4f, 0f); put(Kind.Tree, 20f, 24f, 2.6f, 6.8f, 0f);
                if (detail > 0) put(Kind.Tree, 6.5f, 29f, 2.6f, 6f, 0f);
                put(Kind.Bush, 13.8f, 9.6f, 0.9f, 1.1f, 0f); put(Kind.Bush, -16.5f, 8.2f, 0.9f, 1.2f, 0f);
                put(Kind.Stump, 5.2f, 7.4f, 0.4f, 0.5f, 0f);
                for (float s = -34f; s <= 44f; s += detail == 0 ? 3.6f : 2.4f) put(Kind.Leaves, s + roll(-0.6f, 0.6f), 33f + roll(-1.5f, 1.5f), 2.6f, roll(3.6f, 5.2f), 0f);
                return l;
            }

            // three rows of trunks; the middle stays open where the track goes
            float[,] near = { { -13.5f, 8.2f, 0.75f }, { -7.2f, 9.2f, 0.95f }, { 6.8f, 9.6f, 1.05f }, { 13.8f, 8.4f, 0.8f } };
            for (int i = 0; i < near.GetLength(0); i++) put(Kind.Trunk, near[i, 0], near[i, 1], near[i, 2], 11f, 0f);
            float[,] second = { { -17f, 14f, 0.6f }, { -10.6f, 15.5f, 0.7f }, { -4f, 14.2f, 0.55f }, { 3.8f, 16f, 0.7f }, { 11f, 14.6f, 0.65f }, { 18f, 15f, 0.6f } };
            for (int i = 0; i < second.GetLength(0); i++) put(Kind.Trunk, second[i, 0], second[i, 1], second[i, 2], 11f, 0f);
            if (detail > 0) for (float s = -26f; s <= 34f; s += 5.2f) put(Kind.Trunk, s + roll(-1.4f, 1.4f), roll(21f, 27f), roll(0.4f, 0.65f), 11f, 0f);

            put(Kind.Palm, -10.4f, 10.8f, 1.8f, 5.0f, 0f); put(Kind.Palm, 10.4f, 11.6f, 1.8f, 5.4f, 0f);
            if (detail > 0) { put(Kind.Palm, -1.8f, 18.5f, 1.8f, 5.2f, 0f); put(Kind.Tree, 7f, 20f, 2.4f, 6.4f, 0f); put(Kind.Tree, -13f, 19.5f, 2.4f, 6.2f, 0f); }

            put(Kind.Log, -3.4f, 7.6f, 1.6f, 0.62f, 0f);
            put(Kind.Rock, 3.9f, 7.2f, 0.8f, 0.75f, 0f); put(Kind.Rock, 5.0f, 7.8f, 0.6f, 0.5f, 0f); put(Kind.Rock, -10.2f, 7.4f, 0.8f, 0.9f, 0f); put(Kind.Rock, 11.2f, 7.4f, 0.7f, 0.65f, 0f);

            int greens = detail == 0 ? 10 : detail == 1 ? 18 : 26;
            for (int i = 0; i < greens; i++)
            {
                float side = Mathf.Lerp(-17f, 20f, (i + roll(0.1f, 0.9f)) / greens), depth = roll(6.9f, 11.5f);
                if (side > -3.4f && side < 3.6f) side = side < 0f ? -3.4f : 3.6f;       // beside the track
                var kind = i % 5 == 0 ? Kind.Bush : i % 5 == 2 ? Kind.BigPlant : Kind.Fern;
                put(kind, side, depth, kind == Kind.Fern ? 1.1f : 0.95f, kind == Kind.Bush ? roll(1.0f, 1.5f) : kind == Kind.BigPlant ? roll(1.3f, 2.1f) : roll(0.6f, 1.0f), 0f);
            }
            // rows of leaves, each taller and hazier than the one before
            float[,] rowsOf = { { 11.5f, 2.6f, 1.6f, 2.4f }, { 17f, 2.6f, 2.4f, 3.6f }, { 23f, 3f, 3.4f, 4.8f }, { 30f, 3.4f, 4.4f, 6f } };
            for (int r = detail == 0 ? 1 : 0; r < 4; r++)
            {
                float half = 15f + rowsOf[r, 0] * 0.75f;
                for (float s = -half; s <= half + 3f; s += rowsOf[r, 1])
                {
                    if (r < 3 && Mathf.Abs(s - 0.4f) < 2.2f) continue;             // the track
                    float h = roll(rowsOf[r, 2], rowsOf[r, 3]);
                    put(Kind.Leaves, s + roll(-0.7f, 0.7f), rowsOf[r, 0] + roll(-1.2f, 1.2f), h * 0.55f, h, 0f);
                }
            }
            // what hangs into the top of the picture: vines, and boughs of leaves
            int vines = detail == 0 ? 7 : 14;
            for (int i = 0; i < vines; i++)
            {
                float len = roll(1.6f, 3.4f);
                put(Kind.Vine, Mathf.Lerp(-15f, 18f, (i + roll(0.1f, 0.9f)) / vines), roll(7.5f, 15f), 0.35f, len, 6.8f - len);
            }
            float[] boughs = { -14f, -10.5f, -6.6f, 5.6f, 9.4f, 13.6f, 17f };
            for (int i = 0; i < boughs.Length; i++) put(Kind.Bough, boughs[i], roll(7.6f, 9.4f), 1.7f, 2.4f, 4.7f + roll(0f, 0.7f));
            return l;
        }

        // ================================================================ putting it up

        /// <summary>Plants that sway a little, in three meshes that lean one after the other.</summary>
        readonly List<Transform> sway = new List<Transform>();

        void Scenery(Transform root)
        {
            var k = new Near();
            var barkTex = Resources.Load<Texture2D>("Models/Nature/Textures/Bark_NormalTree");
            var bark = Lit(barkTex != null ? barkTex : ProtoTextures.Bark(), barkTex != null ? new Color(0.50f, 0.54f, 0.44f) : new Color(0.42f, 0.33f, 0.24f), 0.05f);
            var rock = Lit(ProtoTextures.Rock(), new Color(0.56f, 0.62f, 0.48f), 0.06f);
            var leaves = Leafy("foliage_frond", Fields ? new Color(0.74f, 0.80f, 0.58f) : new Color(0.80f, 0.92f, 0.74f));
            var dark = Leafy("foliage_frond", new Color(0.40f, 0.48f, 0.38f));
            var vine = Lit(CityTex.Vine(), new Color(0.50f, 0.56f, 0.44f), 0.05f); AlphaCut(vine, 0.4f); CityTex.Vine().wrapMode = TextureWrapMode.Clamp;
            var thatch = Mat("farm_thatch", new Color(0.62f, 0.48f, 0.26f), new Color(0.74f, 0.70f, 0.60f), 0.04f, 0f, 1f);
            var wattle = Mat("farm_wattle", new Color(0.48f, 0.36f, 0.22f), new Color(0.90f, 0.86f, 0.78f), 0.06f, 0f, 1f);
            var plaster = Mat("plaster_wall", new Color(0.80f, 0.70f, 0.54f), new Color(0.86f, 0.74f, 0.58f), 0.05f, 0f, 0.6f);
            var maize = Plant("grow_maize_3"); var young = Plant("grow_maize_2");
            k.flat.Add(leaves); k.flat.Add(dark); k.flat.Add(vine); k.flat.Add(maize); k.flat.Add(young);

            var swaying = new[] { new StageMesh.Builder(), new StageMesh.Builder(), new StageMesh.Builder() };
            foreach (var i in Layout(Fields, detail))
            {
                var at = At(i.side, i.y, i.depth);
                var right = StageMesh.YawRight(at, RestCamera);
                switch (i.kind)
                {
                    case Kind.Trunk: Trunk(k[bark], at, i); break;
                    case Kind.Palm: if (!Nature(k, i.seed % 2 == 0 ? "ExoticPalmYoung" : "ExoticPalmDefalt", at, i.turn, i.h)) Card(k[leaves], at, i.r * 2f, i.h, right); break;
                    case Kind.Tree: if (!Nature(k, i.seed % 2 == 0 ? "CommonTree_5" : "CommonTree_3", at, i.turn, i.h)) Card(k[leaves], at, i.r * 2f, i.h, right); break;
                    case Kind.Bush: if (!Nature(k, "Bush_Common_Flowers", at, i.turn, i.h, i.r * 2f, false)) Card(k[leaves], at, i.r * 2f, i.h, right); break;
                    case Kind.BigPlant: if (!Nature(k, "Plant_1_Big", at, i.turn, i.h, i.r * 2f, false)) Card(k[leaves], at, i.r * 2f, i.h, right); break;
                    case Kind.Fern: if (!Nature(k, "Fern_1", at, i.turn, i.h, i.r * 2f, false)) Card(k[leaves], at, i.r * 2f, i.h, right); break;
                    case Kind.Leaves:
                        if (i.depth < 14f) Card(swaying[i.seed % 3], at, i.r * 2f, i.h, right, i.seed % 2 == 0); else Card(k[leaves], at, i.r * 2f, i.h, right, i.seed % 2 == 0);
                        break;
                    case Kind.Dark: Card(k[dark], at - new Vector3(0f, 0.05f, 0f), i.r * 2f, i.h, right, i.seed % 2 == 0); break;
                    case Kind.Vine: Card(k[vine], at, i.r * 2f, i.h, right); break;
                    case Kind.Bough: k[dark].Card(at, i.r * 2f, i.h, right, new Vector2(i.seed % 2, 1f), new Vector2(1 - i.seed % 2, 0f)); break;   // upside down: leaves hang from above
                    case Kind.Rock: Stone(k[rock], at, i); break;
                    case Kind.Log:
                    {
                        var lie = Quaternion.Euler(0f, 112f, 0f) * Quaternion.Euler(90f, 0f, 0f);
                        var from = At(i.side - i.r, i.h * 0.5f, i.depth);
                        k[bark].Frustum(from, i.h * 0.5f, i.h * 0.42f, i.r * 2f, 10, 1.6f, true, lie);
                        break;
                    }
                    case Kind.Maize: Card(k[maize], at, i.r * 2f, i.h, right, i.seed % 2 == 0); break;
                    case Kind.YoungMaize: Card(k[young], at, i.r * 2f, i.h, right, i.seed % 2 == 0); break;
                    case Kind.Hut: Hut(k, i, plaster, thatch, bark, wattle); break;
                    case Kind.Fence:
                        k[wattle].Box(at + new Vector3(0f, i.h * 0.5f, 0f), new Vector3(i.r * 2f, i.h, 0.1f), Quaternion.Euler(0f, 30f, 0f), 1.6f, false, true);
                        k[bark].Frustum(At(i.side - i.r, 0f, i.depth), 0.09f, 0.07f, i.h + 0.25f, 6, 1f, true, Quaternion.identity);
                        break;
                    case Kind.Basket: k[wattle].Frustum(at, i.r * 0.75f, i.r, i.h, 10, 1f, true, Quaternion.identity); break;
                    case Kind.Stump: k[bark].Frustum(at, i.r * 1.15f, i.r * 0.9f, i.h, 10, 1.4f, true, Quaternion.identity); break;
                }
            }
            AddSavedProps(k, root, look.kind, detail);
            k.Emit(this, "JungleNear", root);
            for (int i = 0; i < swaying.Length; i++)
                if (swaying[i].Count > 0) sway.Add(Piece("SwayingLeaves", swaying[i].ToMesh("SwayingLeaves" + i), leaves, root, false).transform);
        }

        /// <summary>A cut-out plant picture as a lit, two-sided material.</summary>
        Material Leafy(string tex, Color tint)
        {
            var t = CityTex.Load(tex);
            var m = Lit(t != null ? t : CityTex.Frond(), tint, 0.05f);
            AlphaCut(m, 0.45f);
            return m;
        }

        /// <summary>One of the farm's painted crops.</summary>
        Material Plant(string name)
        {
            var t = Resources.Load<Texture2D>("Farm/" + name);
            var m = Lit(t != null ? t : CityTex.Frond(), new Color(0.64f, 0.70f, 0.56f), 0.05f);
            if (t != null) t.wrapMode = TextureWrapMode.Clamp;   // as the farm uses it (Lit sets it to repeat)
            AlphaCut(m, 0.45f);
            return m;
        }

        static void Card(StageMesh.Builder b, Vector3 foot, float w, float h, Vector3 right, bool flip = false)
        {
            b.Card(foot, w, h, right, new Vector2(flip ? 1f : 0f, 0f), new Vector2(flip ? 0f : 1f, 1f));
        }

        /// <summary>A great trunk: a flared foot, roots running out over the ground, a slight lean. Its crown is above the picture.</summary>
        static void Trunk(StageMesh.Builder b, Vector3 at, Item i)
        {
            float r = i.r; int sides = i.depth < 12f ? 12 : 8;
            var lean = Quaternion.Euler((i.seed * 37 % 7 - 3) * 0.8f, 0f, (i.seed * 53 % 7 - 3) * 0.8f);
            b.Frustum(at - new Vector3(0f, 0.1f, 0f), r * 1.55f, r * 1.02f, 1.1f, sides, 2.6f, false, lean);
            b.Frustum(at + lean * new Vector3(0f, 0.98f, 0f), r * 1.03f, r * 0.8f, i.h - 1f, sides, 2.6f, false, lean);
            if (i.depth > 12f) return;
            for (int j = 0; j < 6; j++)
            {
                float a = i.turn + j * 60f + (j * 29 % 5) * 5f;
                var turn = Quaternion.Euler(0f, a, 0f);
                b.Frustum(at + turn * new Vector3(0f, 0.62f * r, r * 0.8f), r * 0.36f, r * 0.10f, r * 2.1f, 6, 1.6f, false, turn * Quaternion.Euler(108f, 0f, 0f));
            }
        }

        /// <summary>A lumpy half-buried stone.</summary>
        static void Stone(StageMesh.Builder b, Vector3 at, Item i)
        {
            const int Seg = 9, Rings = 4;
            var dice = new System.Random(i.seed * 31 + 5);
            var p = new Vector3[Rings + 1, Seg];
            for (int y = 0; y <= Rings; y++)
                for (int x = 0; x < Seg; x++)
                {
                    float el = y / (float)Rings * Mathf.PI * 0.5f, a = x * 2f * Mathf.PI / Seg, k = y == Rings ? 1f : 0.86f + (float)dice.NextDouble() * 0.28f;
                    p[y, x] = at + new Vector3(Mathf.Sin(a) * Mathf.Cos(el) * i.r * k, Mathf.Sin(el) * i.h * Mathf.Min(1f, k) - 0.05f, Mathf.Cos(a) * Mathf.Cos(el) * i.r * k);
                }
            for (int y = 0; y < Rings; y++)
                for (int x = 0; x < Seg; x++)
                {
                    int x1 = (x + 1) % Seg;
                    float u0 = x * 0.5f, u1 = (x + 1) * 0.5f, v0 = y * 0.35f, v1 = (y + 1) * 0.35f;
                    b.Quad(p[y, x1], p[y + 1, x1], p[y + 1, x], p[y, x], new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1), new Vector2(u0, v0));
                }
        }

        /// <summary>The farmer's hut: clay walls on a low step, a dark door, a deep thatched roof.</summary>
        void Hut(Near k, Item i, Material wall, Material thatch, Material wood, Material wattle)
        {
            var turn = Quaternion.Euler(0f, 12f, 0f);   // its door looks toward the fight, not straight at the camera
            var at = At(i.side, 0f, i.depth);
            const float W = 4.4f, D = 3.4f, H = 2.3f;
            k[wall].Box(at + new Vector3(0f, 0.1f, 0f), new Vector3(W + 0.5f, 0.2f, D + 0.5f), turn, 2.4f);
            k[wall].Box(at + new Vector3(0f, 0.2f + H * 0.5f, 0f), new Vector3(W, H, D), turn, 2.4f);
            k[wattle].Box(at + new Vector3(0f, 0.55f, 0f), new Vector3(W + 0.06f, 0.7f, D + 0.06f), turn, 1.4f, false, true);
            var hole = Lit(null, new Color(0.06f, 0.045f, 0.035f), 0f);
            k.flat.Add(hole);
            k[hole].Box(at + turn * new Vector3(-0.5f, 1.1f, -D * 0.5f - 0.02f), new Vector3(1f, 1.8f, 0.08f), turn, 1f);
            for (int s = -1; s <= 1; s += 2) k[wood].Box(at + turn * new Vector3(-0.5f + s * 0.58f, 1.15f, -D * 0.5f - 0.05f), new Vector3(0.14f, 1.95f, 0.14f), turn, 1f);
            k[wood].Box(at + turn * new Vector3(-0.5f, 2.12f, -D * 0.5f - 0.05f), new Vector3(1.4f, 0.14f, 0.16f), turn, 1f);
            // the roof: four slopes from wide eaves to a short ridge
            float ex = W * 0.5f + 0.65f, ez = D * 0.5f + 0.65f, ey = H - 0.05f, ry = i.h, rx = W * 0.22f;
            System.Func<float, float, float, Vector3> P = (x, y, z) => at + turn * new Vector3(x, y, z);
            Vector3 a = P(-ex, ey, -ez), b = P(ex, ey, -ez), c = P(ex, ey, ez), d = P(-ex, ey, ez), l = P(-rx, ry, 0f), r = P(rx, ry, 0f);
            var t = k[thatch];
            float up = 1.7f, wide = ex * 2f / 2f, deep = ez * 2f / 2f, rl = (ex - rx) / 2f, rr = (ex + rx) / 2f;
            t.Quad(a, l, r, b, new Vector2(0f, 0f), new Vector2(rl, up), new Vector2(rr, up), new Vector2(wide, 0f));
            t.Quad(c, r, l, d, new Vector2(0f, 0f), new Vector2(rl, up), new Vector2(rr, up), new Vector2(wide, 0f));
            t.Quad(d, l, l, a, new Vector2(0f, 0f), new Vector2(deep * 0.5f, up), new Vector2(deep * 0.5f, up), new Vector2(deep, 0f));
            t.Quad(b, r, r, c, new Vector2(0f, 0f), new Vector2(deep * 0.5f, up), new Vector2(deep * 0.5f, up), new Vector2(deep, 0f));
        }

        // ================================================================ haze behind, light from above

        void Haze(Transform root)
        {
            // the wall of haze that closes the view, in the fog's own colour, darker toward the ground
            var b = new StageMesh.Builder();
            var solid = new Vector2(0.5f, 0.5f);
            float far = Fields ? 52f : 38f;
            var low = Color.Lerp(FogColor, new Color(0.10f, 0.16f, 0.08f), Fields ? 0.12f : 0.25f); low.a = 1f;
            var high = Color.Lerp(FogColor, Color.white, 0.12f); high.a = 1f;
            b.ColoredQuad(At(-90f, -2f, far), At(-90f, 16f, far), At(100f, 16f, far), At(100f, -2f, far), low, high, high, low, solid);
            var soft = SoftDotTexture();
            if (look.mood == StageMood.Smoke)
            {
                // fires somewhere behind the trees
                float[,] glow = { { -9f, 26f, 15f }, { 9f, 30f, 19f }, { 21f, 25f, 12f } };
                for (int i = 0; i < glow.GetLength(0); i++)
                {
                    var p = At(glow[i, 0], -glow[i, 2] * 0.35f, far - 0.5f - i * 0.1f);
                    b.color = new Color(1f, 0.46f, 0.14f, 0.75f);
                    b.Card(p, glow[i, 2] * 1.6f, glow[i, 2], StageMesh.YawRight(p, RestCamera), Vector2.zero, Vector2.one);
                }
                b.color = Color.white;
            }
            Piece("Haze", b.ToMesh("Haze"), Unlit(soft, Color.white, 1800), root, false);

            // shafts of light through the leaves
            if (Fields || detail == 0 || look.hour == StageHour.Night || look.mood != StageMood.Clear) return;
            var s = new StageMesh.Builder();
            float[,] shaft = { { -8.5f, 8f, 2.0f }, { -3.2f, 10.5f, 2.6f }, { 1.4f, 13f, 3f }, { 8.6f, 9f, 2.2f }, { 14f, 11f, 2.6f } };
            for (int i = 0; i < shaft.GetLength(0); i++)
            {
                float side = shaft[i, 0], d = shaft[i, 1], w = shaft[i, 2];
                s.color = new Color(Sun.color.r, Sun.color.g, Sun.color.b, 0.13f);
                Vector3 l = At(side - w * 0.5f, -1.5f, d), r = At(side + w * 0.5f, -1.5f, d), up = At(side - 3.4f, 10f, d) - At(side, 0f, d);
                s.Quad(l, l + up, r + up, r, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            }
            Piece("LightShafts", s.ToMesh("LightShafts"), Unlit(soft, Color.white, 2990), root, false);   // just under the fighters (3000)
        }

        // ================================================================ what moves

        /// <summary>Things that drift: leaves falling, fireflies, banks of mist, smoke.</summary>
        class Drift { public Vector3 p; public float speed, phase, size; }
        Drift[] falling, flies, banks, puffs;
        StageMesh.QuadBatch fallB, flyB, bankB, puffB;

        Drift[] Scatter(int n, float s0, float s1, float y0, float y1, float d0, float d1, float v0, float v1, float z0, float z1)
        {
            var a = new Drift[n];
            for (int i = 0; i < n; i++) a[i] = new Drift { p = new Vector3(Roll(s0, s1), Roll(y0, y1), Roll(d0, d1)), speed = Roll(v0, v1), phase = Roll(0f, 6.28f), size = Roll(z0, z1) };
            return a;
        }

        void Effects(Transform root)
        {
            var soft = SoftDotTexture();
            bool dark = look.hour == StageHour.Night || look.hour == StageHour.Dusk;
            MakeMotes(root, detail == 0 ? 14 : 30, soft);
            if (!Fields && !dark) { falling = Scatter(detail == 0 ? 6 : 14, -13f, 16f, 0f, 7f, 5.6f, 13f, 0.35f, 0.7f, 0.12f, 0.22f); fallB = Batch("FallingLeaves", falling.Length, Unlit(soft, Color.white, 2995), root); }
            if (dark && look.mood == StageMood.Clear) { flies = Scatter(detail == 0 ? 8 : 20, -14f, 17f, 0.4f, 3.4f, 5.6f, 15f, 0.5f, 1.1f, 0.10f, 0.2f); flyB = Batch("Fireflies", flies.Length, Unlit(soft, Color.white, 2996), root); }
            if (look.mood == StageMood.Mist || look.hour == StageHour.Dawn)
            {
                var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank");
                banks = Scatter(detail == 0 ? 4 : 9, -20f, 24f, -1.0f, -0.4f, 6.5f, 22f, 0.15f, 0.4f, 9f, 15f);
                bankB = Batch("MistBanks", banks.Length, Unlit(t != null ? t : soft, Color.white, 2992), root);
            }
            if (look.mood == StageMood.Smoke) { puffs = Scatter(detail == 0 ? 6 : 14, 0f, 1f, 0f, 1f, 24f, 33f, 0.05f, 0.09f, 4f, 7f); puffB = Batch("Smoke", puffs.Length, Unlit(soft, Color.white, 2991), root); }
            FireEffects(root, detail);   // only when a brazier was placed by hand
            Tick(0f, 0f, null);
        }

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] static readonly float[] FireSide = { -9f, 9f, 21f };

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            for (int i = 0; i < sway.Count; i++)   // the leaves lean about the ground line, a few centimetres at the tips
                sway[i].localRotation = Quaternion.Euler(0f, 30f, 0f) * Quaternion.Euler(0f, 0f, Mathf.Sin(time * (0.7f + i * 0.13f) + i * 2.1f) * 0.18f) * Quaternion.Euler(0f, -30f, 0f);
            if (fallB != null)
            {
                for (int i = 0; i < falling.Length; i++)
                {
                    var f = falling[i];
                    f.p.y -= f.speed * dt; if (f.p.y < 0f) f.p.y += 7f;
                    var at = At(f.p.x + Mathf.Sin(time * 1.3f + f.phase) * 0.5f, f.p.y, f.p.z);
                    float a = Mathf.Clamp01(f.p.y / 0.5f) * Mathf.Clamp01((7f - f.p.y) / 0.8f), turn = Mathf.Abs(Mathf.Sin(time * 2.2f + f.phase));
                    fallB.Set(i, at, f.size * (0.35f + 0.65f * turn), f.size * 0.7f, StageMesh.YawRight(at, eye), i % 3 == 0 ? new Color(0.86f, 0.66f, 0.24f, a) : new Color(0.56f, 0.70f, 0.26f, a));
                }
                fallB.Apply();
            }
            if (flyB != null)
            {
                for (int i = 0; i < flies.Length; i++)
                {
                    var f = flies[i];
                    var at = At(f.p.x + Mathf.Sin(time * 0.4f * f.speed + f.phase) * 1.4f, f.p.y + Mathf.Sin(time * 0.7f * f.speed + f.phase * 2f) * 0.5f, f.p.z);
                    float a = Mathf.Clamp01(Mathf.Sin(time * 1.6f * f.speed + f.phase * 3f)) * 0.95f;
                    flyB.Set(i, at, f.size, f.size, StageMesh.YawRight(at, eye), new Color(0.86f, 1f, 0.42f, a));
                }
                flyB.Apply();
            }
            if (bankB != null)
            {
                float strength = (look.mood == StageMood.Mist ? 0.55f : 0.3f);
                for (int i = 0; i < banks.Length; i++)
                {
                    var f = banks[i];
                    float s = -26f + Mathf.Repeat(f.p.x + 26f + time * f.speed, 56f);
                    var at = At(s, f.p.y, f.p.z);
                    float a = strength * Mathf.Clamp01((s + 26f) / 8f) * Mathf.Clamp01((30f - s) / 8f);
                    bankB.Set(i, at, f.size, f.size * 0.25f, StageMesh.YawRight(at, eye), new Color(0.92f, 0.97f, 0.96f, a));
                }
                bankB.Apply();
            }
            if (puffB != null)
            {
                for (int i = 0; i < puffs.Length; i++)
                {
                    var f = puffs[i];
                    float life = Mathf.Repeat(time * f.speed + i / (float)puffs.Length, 1f);
                    var at = At(FireSide[i % FireSide.Length] + life * 6f + Mathf.Sin(f.phase) * 2f, life * 9f - 1f, f.p.z);
                    float size = f.size * (0.6f + life);
                    puffB.Set(i, at, size, size, StageMesh.YawRight(at, eye), Color.Lerp(new Color(0.46f, 0.26f, 0.16f, 0.55f * Mathf.Sin(life * Mathf.PI)), new Color(0.32f, 0.28f, 0.27f, 0.5f * Mathf.Sin(life * Mathf.PI)), life));
                }
                puffB.Apply();
            }
        }

        protected override void Disposed() { fallB = flyB = bankB = puffB = null; sway.Clear(); }
    }
}
