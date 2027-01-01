using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The sun temple of Tonatitlan (the rebuilt Dawnfeather Festival, 27 Dec), in two looks. Plain: a landing halfway up the great
    /// stair, broad steps climbing out of the picture between serpent balustrades, the city and its lake far below on the left.
    /// StageDress.Summit: the flat top, a low altar with its fire, nothing around but sky.
    /// This is the one place with real sky. The camera looks down, and its top edge stays under level, so a true horizon is never
    /// in the picture; but from this high up the lake lies 22 m below and ends at a painted sky 103 m off, whose foot stands a
    /// third of the way down the picture. Sun, moon, stars, ridges and a smoking mountain are painted on it (one unlit mesh).
    /// Layout decides where everything stands (tests check it), then Build puts it up, like the other places.
    /// </summary>
    public partial class TempleStage : StagePlace
    {
        enum Kind { Serpent, Wall, Fire, Banner, Altar, Lamp, Merlon, Jar, Flowers }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y; public int seed; }

        StageChoice look;
        bool Summit { get { return (look.dress & StageDress.Summit) != 0; } }
        bool Storm { get { return look.mood == StageMood.Storm; } }
        bool Night { get { return look.hour == StageHour.Night; } }
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        const float LakeY = -22f, SkyDepth = 103f;      // see above: these two set where the horizon falls
        const float Edge = 7.6f;                        // the floor's far edge
        const float StairLeft = -1.0f, StairRight = 11.4f, StairFoot = 6.9f, Rise = 0.30f, Run = 0.46f;

        public static TempleStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new TempleStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(640); s.stormDepth = SkyDepth - 4f; s.stormReach = 0.8f;
            s.Air(root, quality);
            s.TakeSavedLight(look);
            if (s.Storm) { s.high = StormCloud(s.high, look.hour); s.low = StormCloud(s.low, look.hour); }
            var k = new Near(); if (StageShaders) s.Renew(k, quality);
            s.Surfaces(k);
            s.Sky(root);
            s.Below(root);
            if (s.Summit) s.Top(k, root); else s.Stair(k);
            s.Scenery(k, root, quality);
            if (s.refit) { s.Dress(k, root); s.Peopled(k, root); }
            s.AddSavedProps(k, root, look.kind, quality);
            k.Emit(s, "TempleNear", root);
            s.Painted(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        Color high, low, ridge, disc;      // the sky's top and foot, the far ridges, the sun or moon
        float DiscSide { get { return Summit ? 10f : -41f; } }

        void Air(Transform root, int quality)
        {
            Color sun; float power, tilt, turn = 56f;
            Grade = new RenderKit.Grade
            {
                exposure = 0.05f, contrast = 11f, saturation = 5f, temperature = 4f, tint = 0f,
                bloom = 0.8f, bloomThreshold = 0.95f, vignette = 0.26f,
                filter = new Color(1f, 0.99f, 0.96f),
                splitShadows = new Color(0.43f, 0.47f, 0.58f), splitHighlights = new Color(0.61f, 0.56f, 0.45f), splitBalance = -10f
            };
            switch (look.hour)
            {
                case StageHour.Dawn:
                    // on the summit the sun comes up straight behind the altar; on the stair it lights the steps from the left
                    sun = new Color(1f, 0.74f, 0.46f); power = 1.15f; tilt = Summit ? 17f : 20f; if (Summit) turn = 192f;
                    AmbientSky = new Color(0.60f, 0.56f, 0.66f); AmbientEquator = new Color(0.72f, 0.56f, 0.48f); AmbientGround = new Color(0.40f, 0.30f, 0.26f);
                    high = new Color(0.52f, 0.60f, 0.80f); low = new Color(1f, 0.74f, 0.44f); ridge = new Color(0.62f, 0.44f, 0.50f); disc = new Color(1f, 0.95f, 0.74f);
                    FogColor = new Color(0.93f, 0.68f, 0.50f); Grade.temperature = 12f; Grade.bloom = 1.1f; moteTint = new Color(1f, 0.86f, 0.50f);
                    break;
                case StageHour.Dusk:
                    sun = new Color(1f, 0.60f, 0.36f); power = 0.82f; tilt = 18f;
                    AmbientSky = new Color(0.47f, 0.44f, 0.62f); AmbientEquator = new Color(0.55f, 0.43f, 0.46f); AmbientGround = new Color(0.28f, 0.23f, 0.25f);
                    high = new Color(0.34f, 0.32f, 0.56f); low = new Color(0.96f, 0.50f, 0.34f); ridge = new Color(0.40f, 0.27f, 0.40f); disc = new Color(1f, 0.70f, 0.42f);
                    FogColor = new Color(0.72f, 0.45f, 0.43f); Grade.temperature = 9f; Grade.vignette = 0.32f; moteTint = new Color(1f, 0.74f, 0.44f);
                    break;
                case StageHour.Night:
                    sun = new Color(0.58f, 0.72f, 1f); power = 0.62f; tilt = 40f;
                    AmbientSky = new Color(0.26f, 0.33f, 0.53f); AmbientEquator = new Color(0.25f, 0.29f, 0.43f); AmbientGround = new Color(0.16f, 0.18f, 0.25f);
                    high = new Color(0.07f, 0.10f, 0.23f); low = new Color(0.20f, 0.29f, 0.48f); ridge = new Color(0.10f, 0.15f, 0.28f); disc = new Color(0.90f, 0.95f, 1f);
                    FogColor = new Color(0.15f, 0.22f, 0.38f); Grade.temperature = -5f; Grade.vignette = 0.34f; moteTint = new Color(1f, 0.82f, 0.52f);
                    break;
                default:
                    sun = new Color(1f, 0.95f, 0.82f); power = 1.08f; tilt = 42f;
                    AmbientSky = new Color(0.55f, 0.63f, 0.74f); AmbientEquator = new Color(0.55f, 0.57f, 0.58f); AmbientGround = new Color(0.35f, 0.33f, 0.30f);
                    high = new Color(0.36f, 0.57f, 0.84f); low = new Color(0.72f, 0.82f, 0.88f); ridge = new Color(0.46f, 0.58f, 0.70f); disc = new Color(1f, 0.98f, 0.88f);
                    FogColor = new Color(0.66f, 0.77f, 0.84f); moteTint = new Color(1f, 0.96f, 0.80f);
                    break;
            }
            FogStart = 60f; FogEnd = 260f;
            if (look.mood == StageMood.Mist)
            {
                var mist = new Color(0.78f, 0.82f, 0.85f); float m = Night ? 0.25f : 0.55f;
                FogColor = Color.Lerp(FogColor, mist, m); high = Color.Lerp(high, FogColor, 0.6f); low = Color.Lerp(low, FogColor, 0.7f); ridge = Color.Lerp(ridge, FogColor, 0.6f); FogStart = 26f; FogEnd = 135f; power *= 0.8f; Grade.saturation -= 6f;
            }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War)
            {
                var smoke = look.mood == StageMood.War ? new Color(0.58f, 0.31f, 0.21f) : new Color(0.46f, 0.42f, 0.40f); float m = Night ? 0.4f : 0.6f;
                FogColor = Color.Lerp(FogColor, smoke, m); high = Color.Lerp(high, smoke, m * 0.8f); low = Color.Lerp(low, smoke, m); ridge = Color.Lerp(ridge, smoke, 0.5f); FogStart = 34f; FogEnd = 160f; power *= 0.88f; Grade.contrast += 3f;
                moteFall = true; moteTint = look.mood == StageMood.War ? new Color(1f, 0.52f, 0.24f) : new Color(0.62f, 0.58f, 0.55f);
            }
            ClearColor = high;
            MakeSun(root, quality, sun, power, tilt, turn, 0.6f);
        }

        /// <summary>What an unlit thing of this colour would look like lying flat in this light.</summary>
        Color Lying(Color c, float a = 1f)
        {
            float down = Mathf.Max(0f, -(Sun.transform.rotation * Vector3.forward).y) * Sun.intensity;
            return new Color(c.r * (AmbientSky.r + Sun.color.r * down), c.g * (AmbientSky.g + Sun.color.g * down), c.b * (AmbientSky.b + Sun.color.b * down), a);
        }

        // ================================================================ surfaces

        Material floor, step, jade, stone, carved, fret, red, gold, clay, bed, petals;

        void Surfaces(Near k)
        {
            floor = Mat("plaza_stone", new Color(0.62f, 0.56f, 0.50f), new Color(1.15f, 1.52f, 2.4f), 0.16f, 0f, 0.8f);
            step = Mat("plaster_wall", new Color(0.74f, 0.70f, 0.64f), new Color(0.60f, 0.66f, 0.74f), 0.08f, 0f, 0.6f);
            stone = Mat("stone_block_wall", new Color(0.62f, 0.57f, 0.50f), new Color(0.78f, 0.80f, 0.84f), 0.08f, 0f, 1f);
            carved = Mat("temple_stone_dark", new Color(0.42f, 0.39f, 0.36f), new Color(2.3f, 2.5f, 2.8f), 0.12f, 0f, 1f);
            fret = Mat("fret_trim", new Color(0.55f, 0.42f, 0.30f), new Color(1.15f, 1.10f, 1.05f), 0.15f, 0f, 1f);
            red = Mat("roof_red", new Color(0.66f, 0.20f, 0.14f), new Color(0.60f, 0.62f, 0.64f), 0.1f, 0f, 0.5f);
            gold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), Color.white, 0.55f, 0.8f, 0.6f);
            clay = Plainly(ProtoTextures.Dirt(), new Color(0.74f, 0.42f, 0.27f), 0.16f); if (refit) floor = GroundMat(CityTex.Load("plaza_stone"), CityTex.LoadNormal("plaza_stone"), ProtoTextures.Dirt(), Summit ? new Color(1.9f, 2.5f, 4.6f) : new Color(1.75f, 2.4f, 4.5f), 1f, new Color(0.52f, 0.52f, 0.38f), new Vector4(0.38f, 0f, 1f, 0f), overhead);
            bed = Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f); RenderKit.Emit(bed, new Color(3.2f, 1.45f, 0.35f));
            k.flat.Add(floor); k.flat.Add(carved); k.flat.Add(fret); k.flat.Add(red); k.flat.Add(gold); k.flat.Add(clay); k.flat.Add(bed);
        }

        // ================================================================ sky, lake and city

        void Sky(Transform root)
        {
            var b = new StageMesh.Builder(); var mid = new Vector2(0.5f, 0.5f); const float W = 420f;
            high.a = low.a = 1f; ridge.a = 1f;
            // most of the change happens in the strip the camera shows; above it the colour holds
            float[] ys = { LakeY - 4f, LakeY + 1.5f, LakeY + 9f, LakeY + 22f, 120f };
            Color[] cs = { low, low, Color.Lerp(low, high, 0.42f), high, high };
            for (int i = 0; i < 4; i++) b.ColoredQuad(At(-W, ys[i], SkyDepth), At(-W, ys[i + 1], SkyDepth), At(W, ys[i + 1], SkyDepth), At(W, ys[i], SkyDepth), cs[i], cs[i + 1], cs[i + 1], cs[i], mid);
            bool clear = look.mood == StageMood.Clear || look.mood == StageMood.Mist;
            if (Night && !Storm)
                for (int i = 0; i < 70; i++)
                {
                    float s = Roll(-90f, 100f), y = LakeY + 5f + Roll(0f, 1f) * 28f, z = Roll(0.08f, 0.22f); var c = new Color(0.86f, 0.92f, 1f, Roll(0.4f, 1f));
                    b.ColoredQuad(At(s - z, y, SkyDepth - 0.2f), At(s, y + z, SkyDepth - 0.2f), At(s + z, y, SkyDepth - 0.2f), At(s, y - z, SkyDepth - 0.2f), c, c, c, c, mid);
                }
            if (clear)
            {
                // the sun (or moon) and the glow round it. On the summit at dawn it is great and half risen; by day it stands out of sight
                bool dawn = look.hour == StageHour.Dawn, great = dawn && Summit; float r = great ? 9.4f : dawn ? 6f : look.hour == StageHour.Dusk ? 6f : 3.4f, up = great ? LakeY + 3.4f : look.hour == StageHour.Night ? LakeY + 13f : LakeY + 2.6f;
                if (look.hour != StageHour.Day)
                {
                    var glow = Color.Lerp(disc, low, Night ? 0.4f : 0.35f);
                    float[] size = { 9f, 5f, 2.7f }, a = { Night ? 0.16f : 0.42f, Night ? 0.22f : 0.55f, Night ? 0.35f : 0.75f };
                    for (int i = 0; i < 3; i++) { var c = glow; c.a = a[i]; StageDraw.Panel(b, DiscSide, up - r * size[i], SkyDepth - 0.4f - i * 0.1f, r * size[i] * 2f, r * size[i] * 2f, Vector2.zero, Vector2.one, c); }
                    var d = disc; d.a = 1f; StageDraw.Disc(b, At(DiscSide, up, SkyDepth - 0.8f), 0f, r, 48, mid, Vector2.zero, d);
                }
            }
            // two far ridges, and the smoking mountain between them
            var back = Color.Lerp(ridge, low, 0.5f); back.a = 1f; var foot = Color.Lerp(ridge, low, 0.72f); foot.a = 1f;
            Ridge(b, SkyDepth - 1f, 2.0f, 5.6f, 7f, 3, back, foot, mid);
            Mountain(b, -30f, SkyDepth - 1.3f, 21f, 10.5f, Color.Lerp(ridge, low, 0.3f), foot, mid);
            Ridge(b, SkyDepth - 1.6f, 0.6f, 2.8f, 5f, 8, ridge, foot, mid);
            Piece("TempleSky", b.ToMesh("TempleSky"), Unlit(SoftDotTexture(), Color.white, 1800), root, false);
        }

        static void Ridge(StageMesh.Builder b, float depth, float least, float most, float pace, int seed, Color c, Color foot, Vector2 uv)
        {
            for (float s = -170f; s < 180f; s += pace)
            {
                int i = Mathf.RoundToInt(s / pace) + seed * 101;
                float h0 = Mathf.Lerp(least, most, Hash(i * 1.37f)), h1 = Mathf.Lerp(least, most, Hash((i + 1) * 1.37f));
                b.ColoredQuad(At(s, LakeY - 2f, depth), At(s, LakeY + h0, depth), At(s + pace, LakeY + h1, depth), At(s + pace, LakeY - 2f, depth), foot, c, c, foot, uv);
            }
        }

        static void Mountain(StageMesh.Builder b, float side, float depth, float half, float high, Color c, Color foot, Vector2 uv)
        {
            c.a = 1f; var lit = Color.Lerp(c, Color.white, 0.10f); lit.a = 1f; float top = half * 0.13f;
            b.ColoredQuad(At(side - half, LakeY - 2f, depth), At(side - top, LakeY + high, depth), At(side, LakeY + high * 0.96f, depth), At(side - half * 0.1f, LakeY - 2f, depth), foot, lit, lit, foot, uv);
            b.ColoredQuad(At(side - half * 0.1f, LakeY - 2f, depth), At(side, LakeY + high * 0.96f, depth), At(side + top, LakeY + high, depth), At(side + half, LakeY - 2f, depth), foot, c, c, foot, uv);
        }

        Material water;

        /// <summary>The lake far below with Tonatitlan's isles on it, and the temple's own lower steps going down to them.</summary>
        void Below(Transform root)
        {
            var go = new GameObject("FarBelow"); go.transform.SetParent(root, false); go.transform.localPosition = new Vector3(0f, LakeY, 0f);
            var t = CityTex.Load("water_lake");
            water = Lit(t != null ? t : ProtoTextures.Rock(), t != null ? new Color(0.46f, 0.54f, 0.58f) : new Color(0.24f, 0.42f, 0.48f), 0.8f, 0f);
            var w = new StageMesh.Builder(); StageDraw.Floor(w, -220f, 230f, 4f, SkyDepth + 1f, 0f, 9f); Piece("FarLake", w.ToMesh("FarLake"), water, go.transform, false);
            // the sky lying on it: all of it by the horizon, less toward us; the sun's own path in it
            var s = new StageMesh.Builder(); var mid = new Vector2(0.5f, 0.5f); Color c0 = low, c1 = low; c0.a = 0.10f; c1.a = 0.72f;
            s.ColoredQuad(At(-220f, 0.05f, 20f), At(-220f, 0.05f, SkyDepth), At(230f, 0.05f, SkyDepth), At(230f, 0.05f, 20f), c0, c1, c1, c0, mid);
            if (look.hour != StageHour.Day && (look.mood == StageMood.Clear || look.mood == StageMood.Mist))
                for (int i = 0; i < 9; i++)
                {
                    float d = SkyDepth - 1f - i * 4.6f, at = DiscSide * (d + 18.35f) / (SkyDepth + 18.35f), wide = (Night ? 7f : 17f) * (1f - i * 0.06f); var c = Color.Lerp(disc, low, 0.3f); c.a = (Night ? 0.42f : 0.62f) * (1f - i * 0.08f);
                    StageDraw.Lie(s, at + (i % 2 == 0 ? 0.6f : -0.6f), 0.07f, d, wide, 5.2f, c);
                }
            Piece("LakeLight", s.ToMesh("LakeLight"), Unlit(SoftDotTexture(), Color.white, 2001), go.transform, false);

            var k = new Near(); var town = Mat("stone_block_wall", new Color(0.62f, 0.57f, 0.50f), new Color(0.62f, 0.64f, 0.68f), 0.06f, 0f, 0f);
            k.flat.Add(town);
            float lit = Night ? 0.7f : look.hour == StageHour.Dusk || Storm ? 0.45f : 0f;
            var p = TownPaint(new Color(0.80f, 0.81f, 0.82f), new Color(0.80f, 0.66f, 0.50f), new Color(0.88f, 0.85f, 0.84f), lit); p.wallB = p.wallA; p.wood = p.door = town;
            // laid out at twice the size and then shrunk: from up here a house is a toy
            const float Small = 0.5f; var centre = At(0f, 0f, 84f);
            float[,] put = Summit ? new[,] { { -34f, 82f, 21f, 9f }, { -9f, 88f, 18f, 8f }, { 22f, 83f, 22f, 9f }, { 47f, 90f, 19f, 8f }, { -58f, 90f, 20f, 8f }, { 6f, 97f, 16f, 6f }, { 66f, 82f, 18f, 9f } }
                                  : new[,] { { -52f, 80f, 21f, 9f }, { -30f, 86f, 18f, 8f }, { -13f, 79f, 16f, 8f }, { -68f, 90f, 19f, 8f }, { -40f, 71f, 16f, 7f }, { -20f, 96f, 15f, 6f }, { 4f, 90f, 16f, 7f } };
            int n = detail == 0 ? 5 : 7; var isles = new float[n, 4]; for (int i = 0; i < n; i++) { var c = centre + (At(put[i, 0], 0f, put[i, 1]) - centre) * (1f / Small); isles[i, 0] = c.x; isles[i, 1] = c.z; isles[i, 2] = put[i, 2] / Small; isles[i, 3] = put[i, 3] / Small; }
            var roads = new float[3, 5]; for (int i = 0; i < 3; i++) { int a = i == 2 ? 3 : i, z = i == 2 ? 0 : i + 1; if (Summit && i == 2) z = 2; roads[i, 0] = isles[a, 0]; roads[i, 1] = isles[a, 1]; roads[i, 2] = isles[z, 0]; roads[i, 3] = isles[z, 1]; roads[i, 4] = 3f; }
            TownOnIsles(k, town, town, isles, roads, 91, 2.6f, 5f, p);
            k.Shrink(centre, Small);
            // the great steps of the pyramid under us: each further out and lower
            for (int i = 0; i < 5; i++) StageDraw.Block(k[town], 4f, 22f - 4.6f - i * 4.2f, Edge + 1.4f + i * 2.6f, 150f, 3.9f, 3.4f, 2.4f);
            k.Emit(this, "FarBelow", go.transform);
        }

        // ================================================================ the two floors

        void Stair(Near k)
        {
            Paving(k);
            StageDraw.Block(k[stone], -31.4f, -1.4f, Edge - 0.3f, 60f, 1.62f, 0.6f, 1.8f);             // a kerb along the open side
            // the flight itself, a painted edge on every step, far enough up for any shot
            float mid = (StairLeft + StairRight) * 0.5f, wide = StairRight - StairLeft; int steps = 34;
            for (int i = 0; i < steps; i++)
            {
                StageDraw.Block(k[step], mid, i * Rise - (i == 0 ? 0f : 0.3f), StairFoot + i * Run + 0.6f, wide, Rise + (i == 0 ? 0f : 0.3f), 1.2f, 2.6f);
                StageDraw.Block(k[i % 6 == 5 ? red : carved], mid, (i + 1) * Rise - 0.07f, StairFoot + i * Run - 0.02f, wide, 0.08f, 0.06f, 1.6f);
            }
            // balustrades: a flat band of stone on each side of the flight, red along its top, ending in the serpents
            float len = steps * Mathf.Sqrt(Rise * Rise + Run * Run), slope = Mathf.Atan2(Rise, Run) * Mathf.Rad2Deg; var q = StageDraw.Facing * Quaternion.Euler(-slope, 0f, 0f);
            foreach (var s in new[] { StairLeft - 0.55f, StairRight + 0.55f })
            {
                var c = At(s, steps * Rise * 0.5f + 0.30f, StairFoot + steps * Run * 0.5f);
                k[stone].Box(c, new Vector3(1.1f, 0.95f, len), q, 1.8f); k[red].Box(c + q * new Vector3(0f, 0.5f, 0f), new Vector3(1.16f, 0.09f, len), q, 2f);
            }
            // the temple's own terraces beside the flight: to the right all the way, to the left only a little, then open air
            Terraces(k, StairRight + 1.1f, 60f); Terraces(k, StairLeft - 2.7f, StairLeft - 1.1f);
        }

        void Terraces(Near k, float from, float to)
        {
            float mid = (from + to) * 0.5f, w = to - from;
            for (int i = 0; i < 4; i++)
            {
                float d = 8.2f + i * 3.4f, y = i * 2.3f;
                StageDraw.Block(k[stone], mid, y, d + 2f, w, 2.3f, 4f, 2.2f);
                StageDraw.Block(k[fret], mid, y + 1.35f, d + 1.96f, w + 0.08f, 0.5f, 4f, 1f, true);
                StageDraw.Block(k[red], mid, y + 2.12f, d + 1.94f, w + 0.14f, 0.2f, 4.1f, 2f);
            }
        }

        void Top(Near k, Transform root)
        {
            Paving(k);
            // a kerb with a red band; stepped merlons stand on it (Scenery)
            StageDraw.Block(k[stone], 5f, -1.6f, Edge - 0.3f, 130f, 1.88f, 0.6f, 1.8f); StageDraw.Block(k[red], 5f, 0.10f, Edge - 0.31f, 130f, 0.12f, 0.64f, 2f);
            var medal = CityTex.Load("plaza_medallion");
            if (medal == null) return;
            var m = Lit(medal, new Color(1.25f, 1.2f, 1.12f), 0.3f, 0.15f); AlphaCut(m, 0.4f); m.renderQueue = 2001;      // under the shadows and rings
            var f = new StageMesh.Builder(); StageDraw.Lie(f, 1f, 0.010f, 0.6f, 7.4f, 7.4f, Color.white);
            Piece("SummitSun", f.ToMesh("SummitSun"), m, root, false);
        }

        // ================================================================ where everything stands

        /// <summary>The props of one of the two looks, for the tests: everything that stands up from the floor.</summary>
        public static List<Prop> Props(bool summit, int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(summit, detail)) l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        static List<Item> Layout(bool summit, int detail)
        {
            var l = new List<Item>();
            System.Action<Kind, float, float, float, float, float> put = (what, side, depth, r, h, y) => l.Add(new Item { kind = what, side = side, depth = depth, r = r, h = h, y = y, seed = l.Count });
            if (summit)
            {
                put(Kind.Altar, -0.7f, 6.7f, 1.5f, 0.86f, 0f); put(Kind.Fire, -0.7f, 6.75f, 0.5f, 1.25f, 0.86f);
                for (int i = 0; i < 2; i++) { put(Kind.Lamp, -1.75f + i * 2.1f, 6.35f, 0.16f, 0.2f, 0.86f); put(Kind.Flowers, -2.7f + i * 4f, 6.5f, 0.5f, 0.5f, 0f); }
                put(Kind.Fire, -8.6f, 7f, 0.5f, 1.7f, 0f); put(Kind.Fire, 9.2f, 7f, 0.5f, 1.7f, 0f); put(Kind.Fire, 16.4f, 7f, 0.5f, 1.7f, 0f);
                put(Kind.Banner, -11.6f, 7f, 1.0f, 5f, 0f);
                for (float s = -23.5f; s < 27f; s += 1.9f) if (Mathf.Abs(s + 0.7f) > 2.4f) put(Kind.Merlon, s, Edge - 0.3f, 0.42f, 0.5f, 0.28f);
                put(Kind.Jar, -5.4f, 6.8f, 0.34f, 0.85f, 0f); put(Kind.Jar, -4.7f, 7f, 0.28f, 0.65f, 0f); put(Kind.Jar, 5.4f, 6.8f, 0.34f, 0.9f, 0f); put(Kind.Flowers, 6.3f, 6.7f, 0.5f, 0.5f, 0f);
                return l;
            }
            put(Kind.Serpent, StairLeft - 0.55f, 6.5f, 1.0f, 2.1f, 0f); put(Kind.Serpent, StairRight + 0.55f, 6.5f, 1.0f, 2.1f, 0f);
            put(Kind.Fire, StairLeft - 2.6f, 6.9f, 0.5f, 1.7f, 0f); put(Kind.Fire, StairRight + 2.4f, 7f, 0.5f, 1.75f, 0f); put(Kind.Fire, -12.4f, 6.9f, 0.5f, 1.7f, 0f); put(Kind.Fire, 18.6f, 7f, 0.5f, 1.75f, 0f);
            put(Kind.Banner, StairRight + 4.6f, 7.2f, 1.0f, 5f, 0f);
            // offerings and clay lamps on the lowest steps
            for (int i = 0; i < 4; i++) put(Kind.Lamp, StairLeft + 1.4f + i * 3.1f, StairFoot + 0.22f, 0.16f, 0.2f, Rise);
            put(Kind.Flowers, StairLeft + 0.8f, 6.6f, 0.5f, 0.5f, 0f); put(Kind.Flowers, StairRight - 0.8f, 6.6f, 0.5f, 0.5f, 0f); put(Kind.Jar, StairLeft - 1.7f, 6.6f, 0.3f, 0.7f, 0f); put(Kind.Jar, StairLeft - 4.2f, 6.8f, 0.34f, 0.9f, 0f);
            for (float s = -25f; s < StairLeft - 4f; s += 1.9f) put(Kind.Merlon, s, Edge - 0.3f, 0.42f, 0.5f, 0.22f);
            return l;
        }

        // ================================================================ putting it up

        readonly List<Vector4> warm = new List<Vector4>();       // firelight on the floor: side, depth, size, strength

        void Scenery(Near k, Transform root, int quality)
        {
            int lit = 0; Material cloth = null, wood = null;
            bool bright = look.hour == StageHour.Day && !Storm;
            foreach (var i in Layout(Summit, detail))
            {
                var at = At(i.side, i.y, i.depth);
                switch (i.kind)
                {
                    case Kind.Serpent: Serpent(k, i); break;
                    case Kind.Altar:
                        StageDraw.Block(k[stone], i.side, 0f, i.depth, i.r * 2.3f, 0.2f, 1.7f, 1.4f); StageDraw.Block(k[carved], i.side, 0.2f, i.depth, i.r * 2f, i.h - 0.34f, 1.35f, 1.5f);
                        StageDraw.Block(k[fret], i.side, 0.30f, i.depth, i.r * 2.03f, 0.34f, 1.38f, 0.7f, true); StageDraw.Block(k[stone], i.side, i.h - 0.14f, i.depth, i.r * 2.2f, 0.14f, 1.55f, 1.4f);
                        StageDraw.Block(k[gold], i.side, i.h - 0.19f, i.depth, i.r * 2.08f, 0.06f, 1.43f, 1f);
                        break;
                    case Kind.Fire:
                    {
                        bool real = quality >= 2 && lit < 4; if (real) lit++;
                        Brazier(k, root, at, i.h / 2.2f, carved, gold, bed, 1f, real, i.seed * 1.7f, bright ? 1f : 2f);
                        warm.Add(new Vector4(i.side, i.depth, i.y > 0.5f ? 1.5f : 1f, bright ? 0.16f : 0.42f));
                        break;
                    }
                    case Kind.Lamp:
                        k[clay].Frustum(at, i.r * 0.6f, i.r, i.h * 0.55f, 9, 1f, true, Quaternion.identity);
                        Blaze(at + new Vector3(0f, i.h * 0.35f, 0f), 0.24f, i.seed * 2.3f);
                        break;
                    case Kind.Banner:
                        if (cloth == null) { cloth = Mat("banner_fabric_red", new Color(0.70f, 0.13f, 0.10f), new Color(0.96f, 0.90f, 0.86f), 0.05f, 0f, 0.6f); wood = step; }
                        Banner(k, root, at, i.h, i.side < 0f ? -1f : 1f, carved, gold, wood, cloth, i.seed * 1.3f);
                        break;
                    case Kind.Merlon:
                        // the stepped little battlement: two blocks, one on the other
                        StageDraw.Block(k[stone], i.side, i.y, i.depth, i.r * 2f, i.h * 0.55f, 0.42f, 1.2f); StageDraw.Block(k[stone], i.side, i.y + i.h * 0.55f, i.depth, i.r * 1.05f, i.h * 0.45f, 0.42f, 1.2f);
                        break;
                    case Kind.Jar:
                        if (refit) { Jar(k[solid], at, i.h * 1.2f, detail == 0 ? 8 : 11, Clay, i.seed % 2 == 0 ? Cream : new Color(0.18f, 0.48f, 0.48f)); break; }
                        k[clay].Frustum(at, i.r * 0.55f, i.r, i.h * 0.55f, 10, 1f, false, Quaternion.identity); k[clay].Frustum(at + new Vector3(0f, i.h * 0.55f, 0f), i.r, i.r * 0.5f, i.h * 0.32f, 10, 1f, false, Quaternion.identity);
                        k[clay].Frustum(at + new Vector3(0f, i.h * 0.87f, 0f), i.r * 0.5f, i.r * 0.66f, i.h * 0.13f, 10, 1f, true, Quaternion.identity);
                        break;
                    case Kind.Flowers:
                    {
                        if (refit) { FlowerClump(k[sprung], at, i.h * 1.25f, 0.62f, detail == 0 ? 6 : 10, i.seed, new Color(1f, 0.60f, 0.12f), new Color(0.84f, 0.34f, 0.08f), RestCamera); break; }
                        // marigolds, laid down as an offering
                        var t = Resources.Load<Texture2D>("Farm/grow_marigold_3");
                        if (petals == null) { petals = Lit(t != null ? t : CityTex.Frond(), new Color(0.86f, 0.84f, 0.76f), 0.05f); if (t != null) t.wrapMode = TextureWrapMode.Clamp; AlphaCut(petals, 0.45f); k.flat.Add(petals); }
                        var right = StageMesh.YawRight(at, RestCamera);
                        for (int j = 0; j < 3; j++) k[petals].Card(at + right * ((j - 1) * 0.4f) - StageDraw.Away * (j == 1 ? 0.12f : 0f), i.h * 1.15f, i.h * (j == 1 ? 1f : 0.86f), right, new Vector2(j % 2, 0f), new Vector2(1 - j % 2, 1f));
                        break;
                    }
                }
            }
        }

        /// <summary>A plumed serpent's head at the foot of a balustrade, looking out at us: open jaws, fangs, gold eyes, a fan of feathers.</summary>
        void Serpent(Near k, Item i)
        {
            const float Big = 1.3f;
            if (jade == null) { jade = Mat("plaster_wall", new Color(0.24f, 0.46f, 0.36f), new Color(0.24f, 0.52f, 0.46f), 0.14f, 0f, 0.6f); k.flat.Add(jade); }
            var q = StageDraw.Facing; var o = At(i.side, i.y, i.depth);
            System.Func<float, float, float, Vector3> P = (x, y, z) => o + q * (new Vector3(x, y, z) * Big);
            k[stone].Box(P(0f, 0.12f, 0.15f), new Vector3(1.5f, 0.24f, 1.5f) * Big, q, 1.4f);
            // the plumes stand behind the head: long blades, red and pale by turns, a gold eye on each
            for (int j = 0; j < 11; j++)
            {
                float a = (-100f + j * 20f) * Mathf.Deg2Rad, len = j % 2 == 0 ? 1.0f : 0.86f; Vector3 up = q * new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f), across = q * new Vector3(Mathf.Cos(a), -Mathf.Sin(a), 0f), root = P(0f, 0.92f, 0.46f + 0.03f * (j % 2));
                Blade(k[j % 2 == 0 ? red : step], root + up * (0.30f * Big), up * (len * Big), across * (0.19f * Big));
                Blade(k[gold], root + up * (0.62f * Big) - StageDraw.Away * 0.03f, up * (0.26f * Big), across * (0.07f * Big));
            }
            // head and lower jaw, each drawn through its own cross-sections: z, half width, underside, top
            Loft(k[jade], P, new[,] { { 0.60f, 0.50f, 0.70f, 1.20f }, { 0.30f, 0.64f, 0.66f, 1.44f }, { -0.05f, 0.63f, 0.70f, 1.42f }, { -0.40f, 0.50f, 0.78f, 1.22f }, { -0.75f, 0.42f, 0.86f, 1.18f }, { -1.02f, 0.36f, 0.94f, 1.26f }, { -1.14f, 0.20f, 1.02f, 1.24f } });
            Loft(k[jade], P, new[,] { { 0.45f, 0.48f, 0.26f, 0.60f }, { 0.00f, 0.50f, 0.22f, 0.50f }, { -0.50f, 0.42f, 0.20f, 0.42f }, { -0.88f, 0.32f, 0.22f, 0.40f }, { -1.02f, 0.16f, 0.27f, 0.38f } });
            Loft(k[red], P, new[,] { { 0.30f, 0.44f, 0.44f, 0.84f }, { -0.10f, 0.42f, 0.40f, 0.86f }, { -0.45f, 0.34f, 0.40f, 0.62f } });      // the throat
            Loft(k[red], P, new[,] { { -0.30f, 0.12f, 0.44f, 0.52f }, { -0.85f, 0.11f, 0.42f, 0.47f }, { -1.12f, 0.09f, 0.28f, 0.33f }, { -1.30f, 0.03f, 0.12f, 0.15f } });      // the tongue, over the lip
            for (int s = -1; s <= 1; s += 2)
            {
                // long fangs in front, small ones behind; two more from below
                Fang(k, P(s * 0.27f, 0.98f, -0.92f), 0.085f, -0.46f); Fang(k, P(s * 0.10f, 1.00f, -1.02f), 0.05f, -0.22f); Fang(k, P(s * 0.38f, 0.88f, -0.62f), 0.06f, -0.26f); Fang(k, P(s * 0.24f, 0.36f, -0.82f), 0.06f, 0.24f);
                // round eyes under a heavy brow, a curl at the nose
                Stone(k[gold], P(s * 0.50f, 1.16f, -0.16f), 0.19f * Big, 0.30f * Big, 3); Stone(k[carved], P(s * 0.55f, 1.22f, -0.29f), 0.085f * Big, 0.16f * Big, 5);
                Loft(k[step], P, new[,] { { 0.22f, 0.10f, 1.40f, 1.52f }, { -0.10f, 0.17f, 1.42f, 1.60f }, { -0.36f, 0.13f, 1.34f, 1.48f }, { -0.46f, 0.04f, 1.32f, 1.38f } }, s * 0.46f);
                Stone(k[jade], P(s * 0.15f, 1.18f, -1.02f), 0.13f * Big, 0.18f * Big, 9);
            }
        }

        /// <summary>A feather: narrow at the root, widest past the middle, pointed; seen from both sides.</summary>
        static void Blade(StageMesh.Builder b, Vector3 root, Vector3 up, Vector3 half)
        {
            Vector3 a = root - half * 0.45f, z = root + half * 0.45f, l = root + up * 0.68f - half, r = root + up * 0.68f + half, tip = root + up;
            Vector2 u0 = new Vector2(0f, 0f), u1 = new Vector2(0f, 0.7f), u2 = new Vector2(0.4f, 0.7f), u3 = new Vector2(0.4f, 0f), ut = new Vector2(0.2f, 1f);
            b.Quad(a, l, r, z, u0, u1, u2, u3); b.Quad(l, tip, r, r, u1, ut, u2, u2); b.Quad(z, r, l, a, u3, u2, u1, u0); b.Quad(r, tip, l, l, u2, ut, u1, u1);
        }

        void Fang(Near k, Vector3 root, float r, float len)
        {
            var q = StageDraw.Facing * Quaternion.Euler(len < 0f ? 172f : -6f, 0f, 0f);
            k[step].Frustum(root, r * 1.3f, 0.005f, Mathf.Abs(len) * 1.3f, 7, 1f, false, q);
        }

        /// <summary>A rounded body through cross-sections given as z, half width, underside and top; closed at its near end.</summary>
        static void Loft(StageMesh.Builder b, System.Func<float, float, float, Vector3> at, float[,] cut, float side = 0f)
        {
            const int Seg = 10; int n = cut.GetLength(0); var p = new Vector3[n, Seg]; var mid = new Vector3[n];
            for (int y = 0; y < n; y++)
            {
                float w = cut[y, 1], lo = cut[y, 2], hi = cut[y, 3], c = (lo + hi) * 0.5f, h = (hi - lo) * 0.5f; mid[y] = at(side, c, cut[y, 0]);
                for (int x = 0; x < Seg; x++)
                {
                    // a little squarer than an ellipse, like cut stone
                    float a = (x + 0.5f) * 2f * Mathf.PI / Seg, sx = Mathf.Sin(a), cy = Mathf.Cos(a);
                    p[y, x] = at(side + Mathf.Sign(sx) * Mathf.Pow(Mathf.Abs(sx), 0.75f) * w, c + Mathf.Sign(cy) * Mathf.Pow(Mathf.Abs(cy), 0.75f) * h, cut[y, 0]);
                }
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < Seg; x++)
                {
                    int x1 = (x + 1) % Seg; float u0 = x * 0.16f, u1 = u0 + 0.16f, v0 = y * 0.22f, v1 = v0 + 0.22f; bool end = y == n - 1;
                    // rings run clockwise as we see them and come toward us
                    if (end) b.Quad(p[y, x], p[y, x1], mid[y], mid[y], new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u0, v1), new Vector2(u0, v1));
                    else b.Quad(p[y, x], p[y, x1], p[y + 1, x1], p[y + 1, x], new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
                }
        }

        // ---------------------------------------------------------------- painted on the ground

        // ================================================================ rebuilt, 31 Dec

        /// <summary>The new light on the old temple: brighter stone, fires that light it, fighters lit to match.</summary>
        void Renew(Near k, int quality)
        {
            bool dark = Night || look.hour == StageHour.Dusk || Storm; Sun.intensity *= Night ? 1.25f : Storm ? 1.1f : 1.32f; Sun.shadowStrength = 0.8f; Grade.exposure += Night ? 0.36f : Storm ? 0.55f : 0.20f; Grade.contrast = 13f; Grade.saturation += 3f; airMist = new Vector4(-4f, 0.25f, 30f, 0.15f); mistTint = Color.Lerp(FogColor, Color.white, 0.15f); distance = 0.25f; BlurFrom = 80f; BlurTo = 260f;
            if (dark) { var at = new List<Vector4>(); foreach (var i in Layout(Summit, detail)) if (i.kind == Kind.Fire && at.Count < 6) { var p = At(i.side, i.y + 1.8f, i.depth); at.Add(new Vector4(p.x, p.y, p.z, Night ? 2.1f : 1.5f)); } hearths = at.ToArray(); }
            var s = Sun.color; Refit(k, quality, Storm ? 0.2f : 0.36f, dark ? new Color(1f, 0.68f, 0.36f, 0.5f) : new Color(s.r, s.g * 0.96f, s.b * 0.86f, 0.55f), Night ? new Color(0.88f, 0.91f, 1f) : look.hour == StageHour.Day ? new Color(1f, 0.97f, 0.91f) : new Color(1f, 0.91f, 0.84f), Night ? 0.46f : 0.55f);
        }

        void Paving(Near k)
        {
            if (!refit) { StageDraw.Floor(k[floor], -60f, 70f, -14f, Edge, 0f, 5.2f); return; }
            foreach (var i in Layout(Summit, detail)) if (i.kind != Kind.Merlon && i.y < 0.1f) Darken(i.side + 0.2f, i.depth, i.r * 1.6f, i.r * 1.1f, 0.45f); if (!Summit) Darken((StairLeft + StairRight) * 0.5f, StairFoot + 0.2f, 7f, 0.8f, 0.35f);
            System.Func<float, float, Color> paint = (s, d) => { float wob = Mathf.PerlinNoise(s * 0.27f + 5f, d * 0.27f + 2f) - 0.5f, wob2 = Mathf.PerlinNoise(s * 0.9f + 9f, d * 0.9f) - 0.5f, edge = Mathf.Clamp01((Mathf.Abs(s - 1f) - 9f) / 8f) + Mathf.Clamp01((d - 5f) / 2.4f) * 0.6f; float l = LightAt(s, d) * Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, (d + 9.5f) / 6.8f)) * Mathf.Lerp(1f, 0.68f, Mathf.SmoothStep(0f, 1f, (Mathf.Abs(s - 1f) - 8f) / 10f)) * (1f + 0.22f * wob); return new Color(l, Mathf.Clamp01(0.05f + 0.6f * edge + 0.9f * wob + 0.5f * wob2), Storm ? Mathf.Clamp01(0.25f + 1.4f * wob) : 0f, 1f); };
            PaintedFloor(k[floor], -28f, 32f, -14f, Edge, detail == 0 ? 1f : 0.7f, 3.4f, paint); PaintedFloor(k[floor], -60f, -28f, -14f, Edge, 9f, 3.4f, paint); PaintedFloor(k[floor], 32f, 70f, -14f, Edge, 9f, 3.4f, paint);
            // rays of coloured stone: round the sun on the summit, a broad band before the stair
            var laid = WornMat(CityTex.Load("plaza_stone"), null, new Color(1.9f, 2.5f, 4.6f), 0f, new Vector4(0f, 0f, 1.5f, 0f), Color.white, overhead); k.flat.Add(laid); var q = k[laid]; var clay2 = new Color(0.86f, 0.44f, 0.32f); var teal = new Color(0.40f, 0.64f, 0.60f); var pale = new Color(1.1f, 0.96f, 0.74f);
            System.Action<Vector3, Vector3, Vector3, Vector3, Color> put = (a, b, c, e, col) => { int z = q.Count; q.Quad(a, b, c, e, new Vector2(a.x, a.z) / 3f, new Vector2(b.x, b.z) / 3f, new Vector2(c.x, c.z) / 3f, new Vector2(e.x, e.z) / 3f); for (; z < q.Count; z++) { var v = q.v[z]; q.n[z] = Vector3.up; q.col[z] = Paint(col, paint(v.x * 0.8660254f - (v.z - 0.7f) * 0.5f, v.x * 0.5f + (v.z - 0.7f) * 0.8660254f).r); } };
            System.Func<float, float, Vector3> on = (r, t) => At(1f + Mathf.Sin(t) * r, 0.007f, 0.6f + Mathf.Cos(t) * r); float[] ring = { 3.75f, 3.95f, 6.0f, 6.18f, 6.28f, 6.85f, 6.95f, 7.12f }; const int N = 52; for (int j = 0; j < 4; j++) for (int i = 0; i < N; i++) { float t0 = i * 6.2831853f / N, t1 = (i + (j == 2 ? 0.9f : 1f)) * 6.2831853f / N; put(on(ring[j * 2], t0), on(ring[j * 2 + 1], t0), on(ring[j * 2 + 1], t1), on(ring[j * 2], t1), j == 2 ? (i % 2 == 0 ? clay2 : teal) : j == 1 ? pale : clay2); }
            for (int i = 0; i < 16; i++) { float t = i * Mathf.PI / 8f, w = i % 2 == 0 ? 0.14f : 0.09f; put(on(4.05f, t - w), on(i % 2 == 0 ? 5.85f : 5.1f, t), on(i % 2 == 0 ? 5.85f : 5.1f, t), on(4.05f, t + w), i % 2 == 0 ? clay2 : teal); }
            if (Summit) return; for (int i = 0; i < 12; i++) { float t = i * Mathf.PI / 6f; put(on(0.5f, t - 0.24f), on(3.5f, t - 0.07f), on(3.5f, t + 0.07f), on(0.5f, t + 0.24f), i % 2 == 0 ? pale : clay2); }
        }

        /// <summary>The festival's own things: feather fans, flowers in pots, garlands, drums, baskets of petals, and petals all over the stone.</summary>
        void Dress(Near k, Transform root)
        {
            if (Bare) return; var s = k[solid]; var g = k[sprung]; int few = detail == 0 ? 1 : 0; System.Action<float, float, float, int> fan = (x, d, h, seed) => { if (Storm) return; var f = At(x, 0f, d); FeatherFan(g, f, h, RestCamera - f + StageDraw.Away * -10f, few > 0 ? 11 : 15, seed); };
            var bloom = new[] { new Color(1f, 0.58f, 0.12f), new Color(0.92f, 0.24f, 0.36f), new Color(1f, 0.90f, 0.66f) };
            if (Summit) { fan(-3.9f, 7.0f, 3.0f, 1); fan(2.6f, 7.0f, 3.0f, 2); fan(13.2f, 6.9f, 2.7f, 3); Planter(g, At(-6.9f, 0f, 6.9f), 1.5f, detail, 2, bloom[0]); Planter(g, At(7.5f, 0f, 6.9f), 1.5f, detail, 4, bloom[1]); Planter(g, At(11.2f, 0f, 7.0f), 1.4f, detail, 6, bloom[2]); Drum(s, At(-9.9f, 0f, 6.4f), 1.2f, 12, new Color(0.62f, 0.34f, 0.19f), new Color(0.18f, 0.52f, 0.52f)); }
            else { fan(StairLeft - 3.9f, 7.0f, 3.1f, 1); fan(StairRight + 3.6f, 7.0f, 3.1f, 2); fan(-10.3f, 7.0f, 2.8f, 3); Planter(g, At(-7.9f, 0f, 6.8f), 1.5f, detail, 2, bloom[0]); Planter(g, At(StairRight + 5.9f, 0f, 6.7f), 1.6f, detail, 4, bloom[1]); for (int i = 0; i < 7; i++) for (int e = 0; e < 2; e++) { float d = StairFoot + 0.62f + i * 2f * Run; FlowerClump(g, At(e == 0 ? StairLeft + 0.55f : StairRight - 0.55f, (i * 2 + 1) * Rise, d), 0.62f, 0.34f, detail == 0 ? 4 : 6, i * 3 + e, bloom[(i + e) % 3], new Color(1f, 0.82f, 0.30f), RestCamera); } }
            // the two ends of the floor, and low in the near corners
            Planter(g, At(-12.4f, 0f, 3.4f), 1.9f, detail, 7, bloom[1]); Planter(g, At(14.4f, 0f, 2.8f), 1.9f, detail, 8, bloom[0]); Jar(s, At(-11.7f, 0f, 1.2f), 1.1f, 10, Clay, Cream); Jar(s, At(13.6f, 0f, 0.7f), 1.2f, 10, Clay, new Color(0.18f, 0.48f, 0.48f)); Drum(s, At(-13.6f, 0f, 5.6f), 1.5f, 12, new Color(0.62f, 0.34f, 0.19f), new Color(0.84f, 0.30f, 0.20f)); Drum(s, At(15.8f, 0f, 5.2f), 1.4f, 12, new Color(0.56f, 0.30f, 0.17f), new Color(0.18f, 0.52f, 0.52f)); Basket(s, At(13.3f, 0f, 4.8f), 0.55f, 10, 3, bloom[0]); Basket(s, At(-11.6f, 0f, 4.9f), 0.52f, 10, 5, bloom[1]);
            float[,] low = { { -9.5f, -6.1f }, { -8.1f, -6.7f }, { 6.9f, -6.9f }, { 8.3f, -6.5f }, { 9.7f, -5.9f } }; for (int i = 0; i < 5; i++) { float h = FrontHeight(low[i, 1]); if (i % 2 == 0) FlowerClump(g, At(low[i, 0], 0f, low[i, 1]), h * 0.85f, 0.7f, detail == 0 ? 5 : 8, i, bloom[i % 3] * 0.62f, new Color(0.6f, 0.45f, 0.2f), RestCamera); else Rosette(g, At(low[i, 0], 0f, low[i, 1]), h, 13, i, new Color(0.08f, 0.20f, 0.13f), new Color(0.30f, 0.44f, 0.26f)); }
            // garlands from pole to pole above the floor's edge
            float y = 4.1f, d0 = 7.15f; float[] poles = Summit ? new[] { -14.5f, -6.2f, 4.4f, 12.2f, 20f } : new[] { -21f, -14.4f, -6.4f }; for (int i = 0; i < poles.Length; i++) { Beam(s, At(poles[i], 0f, d0), At(poles[i], y + 0.2f, d0), 0.09f, 0.07f, 7, Paint(Timber * 0.8f, 0.6f), Paint(Timber * 1.2f, 1f)); Ball(s, At(poles[i], y + 0.32f, d0), 0.15f, 8, new Color(0.98f, 0.76f, 0.32f)); if (i == 0) continue; var a = At(poles[i - 1], y, d0); var b = At(poles[i], y, d0); int n = Mathf.RoundToInt((poles[i] - poles[i - 1]) / (detail == 0 ? 0.62f : 0.42f)); for (int j = 0; j <= n; j++) { float t = j / (float)n; var p = Vector3.Lerp(a, b, t) - Vector3.up * (0.8f * 4f * t * (1f - t)); Bloom(g, p, -StageDraw.Away + Vector3.up * 0.2f, 0.20f, bloom[j % 3], new Color(1f, 0.84f, 0.34f), 5, 1); } }
            for (int i = 0; i < (detail == 0 ? 70 : 170); i++) { float x = Roll(-14f, 17f), d = Roll(-7f, 6.6f), a = Roll(0f, 6.28f); var c = bloom[i % 3]; Blade(g, At(x, 0.02f, d), new Vector3(Mathf.Sin(a), 0.06f, Mathf.Cos(a)), Vector3.zero, Roll(0.14f, 0.26f), 0.06f, LeafShape, 1, Vector3.up, 0.1f, t => Lit01(c, 0.8f), true); }
        }

        void Painted(Transform root)
        {
            var b = new StageMesh.Builder();
            for (int i = 0; i < (detail == 0 ? 8 : 18); i++)
            {
                float w = Roll(1.8f, 4.8f);
                StageDraw.Lie(b, Roll(-14f, 17f), 0.011f, Roll(-5f, 5.4f), w, w * Roll(0.3f, 0.5f), i % 2 == 0 ? new Color(0.05f, 0.04f, 0.07f, 0.24f) : new Color(Sun.color.r, Sun.color.g, Sun.color.b, Night ? 0.07f : 0.15f));
            }
            if (Summit && look.hour == StageHour.Dawn && look.mood == StageMood.Clear)
                for (int i = 0; i < 4; i++) StageDraw.Lie(b, 1.6f - i * 0.5f, 0.012f, 4.6f - i * 3f, 9f + i * 2.5f, 5.5f, new Color(1f, 0.70f, 0.34f, 0.30f - i * 0.05f));      // the sunrise reaching across the floor
            foreach (var f in warm) StageDraw.Lie(b, f.x, 0.014f, f.y - 1.3f * f.z, 5.4f * f.z, 3.6f * f.z, new Color(1f, 0.52f, 0.20f, f.w));
            Piece("GroundTones", b.ToMesh("GroundTones"), Unlit(SoftDotTexture(), Color.white, 2001), root, false);
        }

        // ================================================================ what moves

        Drift[] clouds, plume;
        StageMesh.QuadBatch cloudB, rayB;

        void Effects(Transform root)
        {
            var soft = SoftDotTexture();
            FireEffects(root, detail);
            MakeMotes(root, detail == 0 ? 12 : 28, soft);
            var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank"); var puff = t != null ? new Color(1.5f, 1.5f, 1.5f, 1f) : Color.white; var pic = t != null ? (Texture)t : soft;
            // the mountain's smoke, and long clouds over the ridges (the storm brings its own), in one batch
            plume = new Drift[detail == 0 ? 6 : 10]; for (int i = 0; i < plume.Length; i++) plume[i] = new Drift { phase = i / (float)plume.Length, size = Roll(3f, 4.4f) };
            clouds = new Drift[Storm ? 0 : detail == 0 ? 6 : 11];
            for (int i = 0; i < clouds.Length; i++) clouds[i] = new Drift { p = new Vector3(Roll(-95f, 105f), LakeY + (Night ? Roll(4f, 7f) : Roll(5f, 19f)), SkyDepth - 2.2f - i * 0.1f), speed = Roll(0.25f, 0.6f), phase = Roll(0f, 6.28f), size = Roll(20f, 44f) };
            cloudB = Batch("TempleClouds", plume.Length + clouds.Length, Unlit(pic, puff, 1802), root);
            if (Summit && look.hour == StageHour.Dawn && look.mood == StageMood.Clear) rayB = Batch("SunRays", 9, Unlit(soft, Color.white, 1803), root);
            Tick(0f, 0f, null);
        }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            if (water != null) water.mainTextureOffset = new Vector2(Mathf.Repeat(-time * 0.004f, 1f), Mathf.Repeat(time * 0.003f, 1f));
            if (cloudB != null)
            {
                int n = plume.Length;
                for (int i = 0; i < n; i++)
                {
                    var f = plume[i]; float life = Mathf.Repeat(time * 0.018f + f.phase, 1f), z = f.size * (0.6f + 1.7f * life); var p = Color.Lerp(ridge, low, 0.35f + 0.4f * life); p.a = 0.75f * Mathf.Sin(Mathf.Clamp01(life * 1.05f) * Mathf.PI);
                    cloudB.Set(i, At(-30f + life * life * 16f, LakeY + 10f + life * 9f - z * 0.4f, SkyDepth - 2f), z * 1.3f, z, StageDraw.Right, p);
                }
                var body = Color.Lerp(high, low, 0.55f); var c = Color.Lerp(body, look.hour == StageHour.Day ? Color.white : disc, Night ? 0.10f : 0.42f);
                for (int i = 0; i < clouds.Length; i++)
                {
                    var f = clouds[i]; float s = -125f + Mathf.Repeat(f.p.x + 125f + time * f.speed, 260f); var at = At(s, f.p.y, f.p.z);
                    c.a = 0.62f * Mathf.Clamp01((s + 125f) / 25f) * Mathf.Clamp01((135f - s) / 25f);
                    cloudB.Set(n + i, at, f.size, f.size * 0.15f, StageDraw.Right, c);
                }
                cloudB.Apply();
            }
            if (rayB != null)
            {
                // broad soft beams fanning up from the rising sun, breathing
                for (int i = 0; i < 9; i++)
                {
                    float a = (-76f + i * 19f + 2.5f * Mathf.Sin(time * 0.11f + i)) * Mathf.Deg2Rad; var up = StageDraw.Right * Mathf.Sin(a) + new Vector3(0f, Mathf.Cos(a), 0f); var across = StageDraw.Right * Mathf.Cos(a) - new Vector3(0f, Mathf.Sin(a), 0f);
                    var c = new Color(1f, 0.90f, 0.62f, 0.20f + 0.07f * Mathf.Sin(time * 0.5f + i * 1.9f));
                    rayB.SetLean(i, At(DiscSide, LakeY + 3.4f, SkyDepth - 2.6f) - up * 22f, 6.5f, 0f, across, up * 62f, c);
                }
                rayB.Apply();
            }
        }

        protected override void Disposed() { cloudB = rayB = null; water = null; }
    }
}
