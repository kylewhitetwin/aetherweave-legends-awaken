using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The lake cities, in two looks (Kyle, 27 Dec: a stage per region). The market street: cobbles along a canal, stalls with
    /// striped awnings on our side, plaster houses on the other, a bridge, a street leading up to a temple. The canal gardens:
    /// the herb and maize plots on the water at the city's edge, its houses in the haze. What a fight's story adds comes as
    /// StageDress: the festival's paper flags, marigolds and clay lamps; a harbour city's white and blue with masts; the drums and torches of
    /// Tetzcatlan; an army's iron-grey cloth on the walls; overturned stalls. In war the houses burn.
    /// Layout decides where everything stands (tests check it), then Build puts it up, like the other places.
    /// </summary>
    public partial class CityStage : StagePlace
    {
        enum Kind { House, Temple, Stall, Fallen, Basket, Jar, Sack, Canoe, Mast, Fire, Drum, Pole, Plant, Bed, Crop, Fence, Tree, Front, Plank, Goods, Booth, Rug, Reeds, Across, Plot, Willow, Pads, Shelter }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts, d its size from front to back.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y, turn, d; public int seed; }

        /// <summary>The places this class builds.</summary>
        public static bool Mine(StageKind k) { return k == StageKind.City || k == StageKind.Gardens; }

        StageChoice look;
        bool Gardens { get { return look.kind == StageKind.Gardens; } }
        bool Has(StageDress d) { return (look.dress & d) != 0; }
        bool Night { get { return look.hour == StageHour.Night; } }
        bool Dark { get { return Night || look.hour == StageHour.Dusk; } }
        bool Burning { get { return look.mood == StageMood.War; } }
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        const float Quay = 8.3f, Bank = 12.6f, Level = -0.55f;       // our side ends, the other begins, the canal between
        const float BridgeAt = 1.1f;

        public static CityStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new CityStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(300 + (int)look.kind);
            s.fresh = Rebuilt(look) && StageShaders;
            s.Air(root, quality);
            s.TakeSavedLight(look);
            s.modelTint = new Color(0.72f, 0.78f, 0.62f);
            var k = new Near();
            s.Surfaces(k);
            s.Ground(k, root);
            if (s.fresh) s.FreshBackdrop(k, root);
            s.Scenery(k, root, quality); if (s.fresh) s.Defended(k);
            s.AddSavedProps(k, root, look.kind, quality);
            k.Emit(s, "CityNear", root);
            s.Painted(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        void Air(Transform root, int quality)
        {
            Color sun; float power, tilt, turn = 52f;
            Grade = new RenderKit.Grade
            {
                exposure = 0.05f, contrast = 11f, saturation = 5f, temperature = 6f, tint = 0f,
                bloom = 0.65f, bloomThreshold = 0.95f, vignette = 0.26f,
                filter = new Color(1f, 0.99f, 0.95f),
                splitShadows = new Color(0.43f, 0.47f, 0.57f), splitHighlights = new Color(0.61f, 0.56f, 0.45f), splitBalance = -10f
            };
            switch (look.hour)
            {
                case StageHour.Dawn:
                    sun = new Color(1f, 0.82f, 0.62f); power = 1.0f; tilt = 20f;
                    AmbientSky = new Color(0.55f, 0.58f, 0.70f); AmbientEquator = new Color(0.58f, 0.53f, 0.52f); AmbientGround = new Color(0.32f, 0.29f, 0.27f);
                    FogColor = new Color(0.84f, 0.74f, 0.66f); moteTint = new Color(1f, 0.90f, 0.72f);
                    break;
                case StageHour.Dusk:
                    sun = new Color(1f, 0.66f, 0.40f); power = 0.74f; tilt = 18f;
                    AmbientSky = new Color(0.47f, 0.45f, 0.60f); AmbientEquator = new Color(0.50f, 0.43f, 0.46f); AmbientGround = new Color(0.27f, 0.23f, 0.23f);
                    FogColor = new Color(0.74f, 0.52f, 0.44f); Grade.temperature = 10f; Grade.vignette = 0.32f; moteTint = new Color(1f, 0.76f, 0.44f);
                    break;
                case StageHour.Night:
                    sun = new Color(0.58f, 0.72f, 1f); power = 0.58f; tilt = 40f;
                    AmbientSky = new Color(0.25f, 0.32f, 0.50f); AmbientEquator = new Color(0.24f, 0.28f, 0.41f); AmbientGround = new Color(0.15f, 0.17f, 0.23f);
                    FogColor = new Color(0.12f, 0.17f, 0.29f); Grade.temperature = -4f; Grade.vignette = 0.34f; moteTint = new Color(1f, 0.80f, 0.50f);
                    break;
                default:
                    sun = new Color(1f, 0.95f, 0.80f); power = 1.12f; tilt = 42f;
                    AmbientSky = new Color(0.56f, 0.63f, 0.72f); AmbientEquator = new Color(0.56f, 0.57f, 0.55f); AmbientGround = new Color(0.34f, 0.32f, 0.28f);
                    FogColor = new Color(0.68f, 0.77f, 0.80f); moteTint = new Color(1f, 0.96f, 0.80f);
                    break;
            }
            FogStart = 36f; FogEnd = 105f;
            if (look.mood == StageMood.Mist)
            {
                FogColor = Color.Lerp(FogColor, new Color(0.76f, 0.80f, 0.82f), Night ? 0.3f : 0.6f); FogStart = 22f; FogEnd = 60f;
                power *= 0.75f; Grade.saturation -= 6f; moteTint = new Color(0.9f, 0.96f, 1f);
            }
            else if (look.mood == StageMood.Smoke || Burning)
            {
                FogColor = Color.Lerp(FogColor, Burning ? new Color(0.60f, 0.31f, 0.20f) : new Color(0.40f, 0.36f, 0.34f), Night ? 0.45f : 0.65f); FogStart = 27f; FogEnd = 78f;
                power *= 0.88f; Grade.contrast += 3f; moteFall = true; moteTint = Burning ? new Color(1f, 0.52f, 0.24f) : new Color(0.62f, 0.58f, 0.55f);
            }
            if (fresh) { if (Gardens) GardenAir(ref sun, ref power, ref tilt, ref turn); else FreshAir(ref sun, ref power, ref tilt, ref turn); }
            ClearColor = FogColor;
            MakeSun(root, quality, sun, power, tilt, turn, fresh ? 0.82f : 0.6f);
            if (fresh) LightFighters();
        }

        /// <summary>What an unlit thing of this colour would look like lying flat in this light.</summary>
        Color Lying(Color c, float a = 1f)
        {
            float down = Mathf.Max(0f, -(Sun.transform.rotation * Vector3.forward).y) * Sun.intensity;
            return new Color(c.r * (AmbientSky.r + Sun.color.r * down), c.g * (AmbientSky.g + Sun.color.g * down), c.b * (AmbientSky.b + Sun.color.b * down), a);
        }

        /// <summary>...and standing, facing us.</summary>
        Color Standing(Color c, float a = 1f)
        {
            return new Color(Mathf.Min(1f, c.r * (AmbientEquator.r + Sun.color.r * Sun.intensity * 0.45f)), Mathf.Min(1f, c.g * (AmbientEquator.g + Sun.color.g * Sun.intensity * 0.45f)), Mathf.Min(1f, c.b * (AmbientEquator.b + Sun.color.b * Sun.intensity * 0.45f)), a);
        }

        // ================================================================ surfaces, ground and canal

        HousePaint town;
        Material floor, stone, wattle, clay, sack, water, cloth, awning, soil, turf, leaves;

        void Surfaces(Near k)
        {
            float lit = Night ? (Has(StageDress.Held) ? 0.12f : 0.62f) : look.hour == StageHour.Dusk ? (Has(StageDress.Held) ? 0.15f : 0.42f) : 0f;
            // each city its own paint: Tonatitlan cream, ochre and red; Chalchapan shell white and sea blue; Tetzcatlan white stone and green
            if (Has(StageDress.Harbour)) town = TownPaint(new Color(0.74f, 0.86f, 0.98f), new Color(0.60f, 0.78f, 0.92f), new Color(0.17f, 0.46f, 0.82f), lit, true);
            else if (Has(StageDress.Drums)) town = TownPaint(new Color(0.80f, 0.90f, 0.98f), new Color(0.64f, 0.74f, 0.80f), new Color(0.12f, 0.40f, 0.30f), lit, true);
            else if (look.mood == StageMood.Smoke) town = TownPaint(new Color(0.62f, 0.58f, 0.58f), new Color(0.44f, 0.41f, 0.41f), new Color(0.62f, 0.52f, 0.50f), lit);     // sooty
            else town = TownPaint(new Color(0.76f, 0.80f, 0.82f), new Color(0.76f, 0.63f, 0.48f), new Color(0.80f, 0.78f, 0.78f), lit);
            floor = Gardens ? null : Mat("stone_paving", new Color(0.64f, 0.60f, 0.54f), Has(StageDress.Harbour) || Has(StageDress.Drums) ? new Color(0.80f, 0.86f, 0.92f) : new Color(0.84f, 0.80f, 0.78f), 0.1f, 0f, 1f);
            stone = Mat("stone_block_wall", new Color(0.62f, 0.57f, 0.50f), new Color(0.72f, 0.74f, 0.74f), 0.08f, 0f, 1f);
            wattle = Mat("farm_wattle", new Color(0.52f, 0.38f, 0.22f), new Color(0.92f, 0.84f, 0.72f), 0.05f, 0f, 1f);
            clay = Lit(ProtoTextures.Dirt(), new Color(0.74f, 0.42f, 0.27f), 0.16f);
            sack = Lit(ProtoTextures.Sand(), new Color(0.80f, 0.66f, 0.40f), 0.03f);
            turf = Mat("grass_chinampa", new Color(0.34f, 0.44f, 0.24f), new Color(0.66f, 0.72f, 0.50f), 0.05f, 0f, 0.7f);
            soil = Mat("farm_soil", new Color(0.32f, 0.22f, 0.15f), new Color(0.80f, 0.72f, 0.64f), 0.05f, 0f, 1f);
            cloth = Has(StageDress.Held) ? Lit(ProtoTextures.Sand(), new Color(0.27f, 0.30f, 0.37f), 0.08f) : Has(StageDress.Drums) ? Lit(ProtoTextures.Sand(), new Color(0.08f, 0.30f, 0.19f), 0.05f)
                : Mat("banner_fabric_red", new Color(0.70f, 0.13f, 0.10f), new Color(0.96f, 0.90f, 0.86f), 0.05f, 0f, 0.6f);
            var frond = CityTex.Load("foliage_frond"); leaves = Lit(frond != null ? frond : CityTex.Frond(), new Color(0.72f, 0.84f, 0.62f), 0.05f); AlphaCut(leaves, 0.45f);
            if (fresh) { FreshSurfaces(k); return; }
            k.flat.Add(town.window); k.flat.Add(town.door); if (town.night != null) k.flat.Add(town.night);
            k.flat.Add(clay); k.flat.Add(sack); k.flat.Add(wattle); k.flat.Add(leaves); k.flat.Add(turf); k.flat.Add(soil); k.flat.Add(town.trim); k.flat.Add(cloth); k.flat.Add(town.wood); if (Gardens) k.flat.Add(Path());
            if (floor != null) k.flat.Add(floor);
        }

        Material path;
        Material Path() { return path != null ? path : (path = Lit(ProtoTextures.Dirt(), new Color(0.52f, 0.42f, 0.30f), 0.04f)); }

        void Ground(Near k, Transform root)
        {
            if (fresh && Gardens) { GardenGround(k, root); return; }
            if (Gardens)
            {
                StageDraw.Floor(k[Path()], -70f, 80f, -14f, 6.1f, 0f, 3.2f); StageDraw.Floor(k[turf], -70f, 80f, 6.1f, Quay, 0f, 1.8f);
                StageDraw.Block(k[town.wood], 5f, -1f, Quay - 0.05f, 150f, 1.06f, 0.16f, 1.4f);       // planks hold the bank
                StageDraw.Floor(k[turf], -120f, 130f, 28f, 120f, -0.2f, 3f);
            }
            else
            {
                if (fresh) FreshGround(k); else StageDraw.Floor(k[floor], -70f, 80f, -14f, Quay, 0f, 1.7f);
                StageDraw.Block(k[stone], 5f, -1.2f, Quay - 0.2f, 150f, 1.34f, 0.5f, 1.4f);
                // the other bank, and the street up to the temple
                if (!fresh) StageDraw.Floor(k[floor], -90f, 100f, Bank, 120f, 0f, 2.2f);
                StageDraw.Block(k[stone], 5f, -1.2f, Bank + 0.2f, 190f, 1.34f, 0.5f, 1.4f);
                // steps down to the water, and the bridge: a low stone hump with a kerb on both sides
                for (int i = 0; i < 3; i++) StageDraw.Block(k[stone], -9.4f, -1.2f, Bank - 0.35f - i * 0.36f, 3.2f, 1.02f - i * 0.24f, 0.4f, 1.2f);
                const int N = 7; float len = (Bank - Quay) / N;
                for (int i = 0; i < N; i++)
                {
                    float t = (i + 0.5f) / N, up = 0.42f * Mathf.Sin(t * Mathf.PI), d = Quay + (i + 0.5f) * len;
                    StageDraw.Block(k[stone], BridgeAt, up - 0.42f, d, 2.9f, 0.46f, len + 0.02f, 1.3f);
                    for (int s = -1; s <= 1; s += 2) StageDraw.Block(k[stone], BridgeAt + s * 1.45f, up - 0.42f, d, 0.32f, 0.86f, len + 0.02f, 1.1f);
                }
                for (int s = -1; s <= 1; s += 2) for (int e = 0; e < 2; e++) StageDraw.Block(k[stone], BridgeAt + s * 1.45f, 0f, e == 0 ? Quay - 0.1f : Bank + 0.1f, 0.5f, 0.95f, 0.5f, 1.1f);
            }
            var t2 = CityTex.Load("water_lake");
            if (fresh) { var c = new StageMesh.Builder(); PaintedFloor(c, -60f, 70f, Quay - 0.3f, Bank + 0.3f, 1.2f, 5f, (s, d) => { float near = Mathf.Max(1f - (d - Quay) / 1.1f, 1f - (Bank - d) / 2.4f); near = Mathf.Max(near, 1f - Mathf.Abs(s - BridgeAt) / 2.3f); return new Color(Mathf.Lerp(1f, 0.7f, Mathf.Clamp01(near)), Mathf.Clamp01(near), 0f, 1f); }, Level); Piece("Canal", c.ToMesh("Canal"), WaterMat(Night ? new Color(0.03f, 0.09f, 0.17f) : look.hour == StageHour.Dusk ? new Color(0.16f, 0.18f, 0.28f) : new Color(0.14f, 0.32f, 0.36f), Night ? new Color(0.10f, 0.18f, 0.36f) : look.hour == StageHour.Dusk || Ashes ? Color.Lerp(FogColor, new Color(0.60f, 0.46f, 0.60f), 0.4f) : new Color(0.46f, 0.68f, 0.84f), new Color(0.34f, 0.27f, 0.20f), Clouds), root, false); return; }
            water = Lit(t2 != null ? t2 : ProtoTextures.Rock(), t2 != null ? new Color(0.40f, 0.45f, 0.42f) : new Color(0.24f, 0.42f, 0.44f), 0.8f, 0f);
            var w = new StageMesh.Builder();
            StageDraw.Floor(w, -90f, 100f, Quay - 0.4f, Gardens ? 32f : Bank + 0.4f, Level, 5f);
            Piece("Canal", w.ToMesh("Canal"), water, root, false);
        }

        // ================================================================ where everything stands

        /// <summary>The props of one of these places, for the tests: everything that stands up from the floor.</summary>
        public static List<Prop> Props(StageKind kind, StageDress dress, bool fires, int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(kind, dress, fires, detail))
                l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        static List<Item> Layout(StageKind kind, StageDress dress, bool fires, int detail)
        {
            var l = new List<Item>();
            var dice = new System.Random(80 + (int)kind);
            System.Func<float, float, float> roll = (a, b) => a + (float)dice.NextDouble() * (b - a);
            System.Action<Kind, float, float, float, float, float, float> put = (what, side, depth, r, h, y, d) =>
                l.Add(new Item { kind = what, side = side, depth = depth, r = r, h = h, y = y, d = d, turn = roll(0f, 360f), seed = l.Count });

            if (kind == StageKind.Gardens)
            {
                // low leaves in the near corners
                float[,] near = { { -9.7f, -5.7f }, { -8.3f, -6.3f }, { 6.8f, -6.6f }, { 8.3f, -6.2f }, { 9.7f, -5.7f } };
                for (int i = 0; i < near.GetLength(0); i++) put(Kind.Front, near[i, 0], near[i, 1], 0.7f, FrontHeight(near[i, 1]) * 0.9f, 0f, 0f);
                // the herb plots on our own bank, a fence, baskets of what's been picked
                put(Kind.Bed, -10.6f, 7.2f, 3.1f, 0.26f, 0f, 1.5f); put(Kind.Bed, 11.6f, 7.2f, 3.1f, 0.26f, 0f, 1.5f);
                for (int i = 0; i < 9; i++) { put(Kind.Crop, -13.2f + i * 0.65f, 7.2f + (i % 2 == 0 ? -0.35f : 0.35f), 0.36f, roll(0.55f, 0.78f), 0.22f, 1f); put(Kind.Crop, 9f + i * 0.65f, 7.2f + (i % 2 == 0 ? -0.35f : 0.35f), 0.36f, roll(0.55f, 0.78f), 0.22f, i < 5 ? 1f : 2f); }
                put(Kind.Basket, -6.2f, 7f, 0.42f, 0.5f, 0f, 0f); put(Kind.Basket, -5.2f, 7.3f, 0.36f, 0.42f, 0f, 0f); put(Kind.Basket, 6.9f, 7.1f, 0.42f, 0.5f, 0f, 0f); put(Kind.Jar, 6.1f, 7.4f, 0.32f, 0.8f, 0f, 0f);
                for (float s = -21f; s < -14.6f; s += 2.4f) put(Kind.Fence, s, 7.3f, 1.2f, 0.8f, 0f, 0f);
                for (float s = 16.2f; s < 24f; s += 2.4f) put(Kind.Fence, s, 7.3f, 1.2f, 0.8f, 0f, 0f);
                // the floating plots, canals between them: maize behind, herbs in front
                float[,] plots = { { -15.5f, 13.6f, 5f }, { -3.6f, 13.2f, 4.6f }, { 9.4f, 13.8f, 5.4f }, { 22.6f, 13.6f, 5f }, { -9.4f, 19.6f, 6f }, { 5.4f, 19.4f, 6f }, { 20.4f, 19.8f, 6.2f }, { -24.4f, 19.6f, 6f } };
                for (int i = 0; i < plots.GetLength(0); i++)
                {
                    float s = plots[i, 0], d = plots[i, 1], r = plots[i, 2];
                    put(Kind.Bed, s, d, r, 0.72f, Level - 0.05f, 3.3f);
                    int across = detail == 0 ? 7 : 12;
                    for (int row = 0; row < 3; row++)
                        for (int j = 0; j < across; j++)
                        {
                            int crop = i >= 4 ? 0 : (i + row) % 3 == 0 ? 0 : (i + row) % 3; if (i < 4 && row < 1 && crop == 0) crop = 1;       // maize only behind
                            put(Kind.Crop, s + ((j + 0.5f) / across - 0.5f) * (r * 2f - 0.8f) + roll(-0.1f, 0.1f), d - 1.05f + row * 1.05f, 0.5f, crop == 0 ? roll(1.7f, 2.2f) : roll(0.6f, 0.95f), 0.12f, crop);
                        }
                    put(Kind.Tree, s + (i % 2 == 0 ? r - 0.5f : 0.5f - r), d + 1.3f, 1.3f, roll(3.6f, 4.8f), 0.1f, 0f);
                }
                put(Kind.Canoe, 3.2f, 10.2f, 2.5f, 0.75f, Level - 0.1f, 0f); put(Kind.Canoe, -9.2f, 10.4f, 2.5f, 0.75f, Level - 0.1f, 0f);
                Rows(put, roll, new[,] { { 33f, 2.4f, 3.6f, 1f }, { 41f, 2.6f, 4.2f, 0f } });
                put(Kind.Temple, 14f, 52f, 8f, 5.4f, -0.2f, 4f);
                Overgrown(put, roll, detail);
                return l;
            }

            bool held = (dress & StageDress.Held) != 0, upset = (dress & StageDress.Upset) != 0, harbour = (dress & StageDress.Harbour) != 0, drums = (dress & StageDress.Drums) != 0;
            // our side of the canal: stalls left and right, the middle open to the bridge
            float[] stalls = { -18.6f, -14.7f, -10.8f, -7f, 8.4f, 12.2f, 16f, 19.8f };
            for (int i = 0; i < stalls.Length; i++)
            {
                bool down = upset && i % 2 == 1;
                if (drums) { if (i == 3 || i == 4) for (int j = 0; j < 2; j++) put(Kind.Drum, stalls[i] + (i == 3 ? -1f : 1f) * j * 1.7f, 7.1f, 0.62f, 1.25f, 0f, 0f); if (i == 3 || i == 4) continue; }
                put(down ? Kind.Fallen : Kind.Stall, stalls[i], 7.2f, 1.45f, down ? 1.3f : 2.55f, 0f, 1.5f);
            }
            put(Kind.Basket, -4.9f, 7.1f, 0.44f, 0.52f, 0f, 0f); put(Kind.Basket, -4f, 7.5f, 0.36f, 0.42f, 0f, 0f); put(Kind.Jar, 5.6f, 7.4f, 0.36f, 0.95f, 0f, 0f); put(Kind.Jar, 6.3f, 7.1f, 0.3f, 0.72f, 0f, 0f);
            put(Kind.Sack, 4.5f, 7.3f, 0.5f, 0.55f, 0f, 0f); put(Kind.Sack, -8.9f, 6.7f, 0.5f, 0.5f, 0f, 0f); put(Kind.Sack, 10.3f, 6.7f, 0.5f, 0.55f, 0f, 0f); put(Kind.Jar, -12.8f, 6.8f, 0.34f, 0.9f, 0f, 0f); put(Kind.Basket, 14.1f, 6.7f, 0.44f, 0.5f, 0f, 0f);
            if (upset) for (int i = 0; i < 9; i++) put(Kind.Plank, i < 5 ? -12f + i * 1.9f : 5f + (i - 5) * 2.7f, 6.6f + roll(0f, 0.5f), 0.6f, 0.1f, 0f, 0f);
            // on the canal
            put(Kind.Canoe, -6.4f, 10.7f, 2.5f, 0.75f, Level - 0.1f, 0f); put(Kind.Canoe, 7.2f, 10.2f, 2.5f, 0.75f, Level - 0.1f, 0f); put(Kind.Canoe, 17.6f, 10.8f, 2.5f, 0.75f, Level - 0.1f, 0f);
            if (harbour) { float[] masts = { -14.6f, -5.6f, 6.4f, 13f, 18.2f }; for (int i = 0; i < masts.Length; i++) put(Kind.Mast, masts[i], 11.2f, 0.9f, roll(4.6f, 5.4f), Level, 0f); }
            // fires after dark
            if (fires) { put(Kind.Fire, -2.9f, 7.4f, 0.45f, 1.55f, 0f, 0f); put(Kind.Fire, 3.3f, 7.4f, 0.45f, 1.55f, 0f, 0f); put(Kind.Fire, -12.9f, 7.5f, 0.45f, 1.55f, 0f, 0f); put(Kind.Fire, 14.2f, 7.5f, 0.45f, 1.55f, 0f, 0f); }
            if ((dress & StageDress.Festival) != 0) { float[] poles = { -16.6f, -5.6f, 6.9f, 18f }; for (int i = 0; i < poles.Length; i++) put(Kind.Pole, poles[i], 8f, 0.12f, 4.4f, 0f, 0f); }
            // the other side: rows of houses, the street between them, the temple at its end
            Rows(put, roll, new[,] { { 15.6f, 2.5f, 3.9f, 2f }, { 22.6f, 3f, 4.6f, 1f }, { 30f, 3f, 4.4f, 1f }, { 38f, 3f, 4f, 0f } });
            put(Kind.Temple, BridgeAt, 50f, 9f, 5f, 0f, 4f);
            for (int i = 0; i < 9; i++) { float s = -17f + i * 4.6f; if (Mathf.Abs(s - BridgeAt) > 2.6f) put(Kind.Plant, s, 13.4f, 0.55f, roll(0.8f, 1.3f), 0f, 0f); }
            // the rebuilt street (BattleStageMarket): houses closing our side of the street at both ends and carrying the rows on, and things close to us
            put(Kind.House, -23.4f, 1.6f, 2.4f, 4.7f, 0f, 2f); put(Kind.House, -28.6f, 5.2f, 2.6f, 4.2f, 0f, 2f); put(Kind.House, -24.2f, -3.2f, 2.2f, 3.6f, 0f, 2f); put(Kind.House, 27.2f, 4.6f, 2.6f, 4.4f, 0f, 2f); put(Kind.House, 30.6f, -0.8f, 2.4f, 3.8f, 0f, 2f);
            float[,] on = { { 15.4f, 2.6f, 4.2f, 2f }, { 22.4f, 3.2f, 4.8f, 1f }, { 31f, 3f, 4.6f, 1f } };
            for (int r = 0; r < on.GetLength(0); r++)
                for (int e = -1; e <= 1; e += 2)
                {
                    float s = 15.2f + on[r, 0] * 0.66f + 1.5f;
                    for (int i = 0; i < (detail == 0 ? 2 : e < 0 ? 5 : 3); i++) { float w = roll(3.6f, 5.4f); put(Kind.House, e * (s + w * 0.5f), on[r, 0] + roll(-0.4f, 0.4f), w * 0.5f, roll(on[r, 1], on[r, 2]), 0f, on[r, 3]); s += w + 0.3f; }
                }
            put(Kind.Jar, 8.0f, -6.2f, 0.42f, 1.2f, 0f, 0f); put(Kind.Basket, 6.9f, -6.5f, 0.46f, 0.55f, 0f, 0f); put(Kind.Sack, 9.3f, -5.9f, 0.6f, 0.75f, 0f, 0f);
            put(Kind.Front, 8.8f, -6.6f, 0.8f, 1.4f, 0f, 0f); put(Kind.Front, -8.9f, -6.2f, 0.8f, 1.25f, 0f, 0f); put(Kind.Front, -7.9f, -6.6f, 0.7f, 1.3f, 0f, 0f); put(Kind.Jar, -9.6f, -5.7f, 0.4f, 1.0f, 0f, 0f);
            Crammed(put, roll, detail);
            return l;
        }

        /// <summary>Rows of houses across the picture, a street's width left open in the middle: depth, least and most height, how much detail.</summary>
        static void Rows(System.Action<Kind, float, float, float, float, float, float> put, System.Func<float, float, float> roll, float[,] rows)
        {
            for (int r = 0; r < rows.GetLength(0); r++)
            {
                float depth = rows[r, 0], half = 13f + depth * 0.62f;
                for (float s = -half; s < half + 3f;)
                {
                    float w = roll(3.4f, 5.6f), mid = s + w * 0.5f;
                    if (Mathf.Abs(mid - BridgeAt) < w * 0.5f + 1.5f) { s = Mathf.Max(s + 0.6f, mid < BridgeAt ? s + 0.6f : BridgeAt + 1.55f); if (s < BridgeAt + 1.5f && s + 3.4f > BridgeAt - 1.5f) s = BridgeAt + 1.55f; continue; }
                    put(Kind.House, mid, depth + roll(-0.5f, 0.5f), w * 0.5f, roll(rows[r, 1], rows[r, 2]), 0f, rows[r, 3]);
                    s += w + (roll(0f, 1f) < 0.3f ? 1.1f : 0.14f);
                }
            }
        }

        // ================================================================ putting it up

        readonly List<Vector3> warm = new List<Vector3>();       // fires on the floor: side, depth, size
        readonly List<Vector3> hems = new List<Vector3>();       // the front edges of the awnings: side, height, depth
        readonly List<Vector3> roofs = new List<Vector3>();      // where kitchen smoke rises
        readonly List<Vector3> ruins = new List<Vector3>();      // where a burning house's smoke does
        Material[] crops;

        bool Fires { get { return (Dark && !Gardens && !Has(StageDress.Festival) && look.mood != StageMood.Smoke) || Has(StageDress.Drums); } }

        void Scenery(Near k, Transform root, int quality)
        {
            Material bed = null, hide = null; int lit = 0, houses = 0;
            if (Has(StageDress.Festival) && !Gardens)
            {
                var cord = new Vector3[25]; for (int j = 0; j < cord.Length; j++) { var c = OnString(j / 24f); cord[j] = At(c.x, c.y, c.z + 0.02f); }
                StageDraw.Tube(k[town.wood], cord, 0.025f, 0.025f, 4, 1f);
            }
            foreach (var i in Layout(look.kind, look.dress, Fires, detail))
            {
                var at = At(i.side, i.y, i.depth); if (fresh && Plundered(k, i, at)) continue; var right = StageMesh.YawRight(at, RestCamera); bool flip = i.seed % 2 == 0;
                Vector2 u0 = new Vector2(flip ? 1f : 0f, 0f), u1 = new Vector2(flip ? 0f : 1f, 1f);
                if (fresh && Gardens && Garden(k, i, at, right)) continue;
                switch (i.kind)
                {
                    case Kind.House:
                    {
                        float yaw = (Hash(i.seed * 1.9f) - 0.5f) * 5f, deep = 3.6f + 1.2f * Hash(i.seed * 2.3f); houses++;
                        if (fresh) FreshHouse(k, at, yaw, i.r * 2f, i.h, deep, i.seed, Mathf.Min((int)i.d, detail == 0 ? 1 : 2));
                        else House(k, town, at, yaw, i.r * 2f, i.h, deep, i.seed, Mathf.Min((int)i.d, detail == 0 ? 1 : 2));
                        if (i.d > 0.5f && houses % 5 == 2) roofs.Add(new Vector3(i.side + i.r * 0.5f, i.h + 0.3f, i.depth + 0.5f));
                        if (Burning && i.depth < 34f && houses % 3 == 1 && Mathf.Abs(i.side) < 26f)
                        {
                            Blaze(At(i.side, i.h - 0.1f, i.depth - 0.4f), 1.9f + Hash(i.seed) * 0.9f, i.seed); Blaze(At(i.side + i.r * 0.6f, i.h - 0.2f, i.depth - 0.2f), 1.3f, i.seed + 2f);
                            // out of its windows too, where the picture shows them
                            if (i.depth < 18f) { Blaze(At(i.side - i.r * 0.45f, i.h * 0.36f, i.depth - deep * 0.5f - 0.35f), 1.0f, i.seed + 4f); Blaze(At(i.side + i.r * 0.4f, i.h * 0.40f, i.depth - deep * 0.5f - 0.35f), 0.75f, i.seed + 7f); }
                            ruins.Add(new Vector3(i.side, i.h * 0.5f, i.depth - deep * 0.5f - 0.5f));
                        }
                        else if (look.mood == StageMood.Smoke && houses % 4 == 1 && i.depth < 34f && Mathf.Abs(i.side) < 26f) ruins.Add(new Vector3(i.side, i.h * 0.5f, i.depth - deep * 0.5f - 0.5f));
                        // long cloths on the walls: the city's own red, Tetzcatlan's green, or the grey of the army that holds it
                        if (i.depth < 18f && houses % 3 == 0 && !Gardens)
                        {
                            StageDraw.Block(k[cloth], i.side - i.r * 0.45f, i.h * 0.28f, i.depth - deep * 0.5f - 0.16f, 0.8f, i.h * 0.62f, 0.04f, 1.6f);
                            StageDraw.Block(k[town.wood], i.side - i.r * 0.45f, i.h * 0.89f, i.depth - deep * 0.5f - 0.18f, 1.1f, 0.09f, 0.09f, 1f);
                        }
                        break;
                    }
                    case Kind.Temple: SmallTemple(k, stone, town, at, 0f, i.r * 2f, 5, i.h / 5f * 0.8f); break;
                    case Kind.Goods: case Kind.Booth: case Kind.Rug: case Kind.Reeds: case Kind.Across: if (fresh) Cram(k, i, at, right); break;
                    case Kind.Stall: Stall(k, i, 0f); break;
                    case Kind.Fallen: if (fresh) Wreck(k, i); else Stall(k, i, 1f); break;
                    case Kind.Basket:
                        k[wattle].Frustum(at, i.r * 0.72f, i.r, i.h, 10, 1f, false, Quaternion.identity);
                        Heap(k[flip ? sack : town.trim], at + new Vector3(0f, i.h * 0.72f, 0f), i.r * 0.92f, i.h * 0.62f, i.seed);
                        break;
                    case Kind.Jar: Jar(k, at, i.r, i.h); break;
                    case Kind.Sack: Heap(k[sack], at, i.r, i.h, i.seed); break;
                    case Kind.Canoe: WaterStage.Canoe(k[town.wood], at, 30f + (i.seed * 37 % 24 - 12), i.r, i.h, 0f); if (fresh) Cargo(k, i, at, right); break;
                    case Kind.Mast:
                        k[town.wood].Frustum(at, 0.12f, 0.07f, i.h, 7, 1.2f, true, Quaternion.Euler(0f, 0f, i.seed % 5 - 2f));
                        k[town.wood].Frustum(At(i.side - 1.5f, i.y + i.h * 0.80f, i.depth), 0.06f, 0.05f, 3f, 6, 1.2f, true, Quaternion.Euler(0f, 120f, 0f) * Quaternion.Euler(90f, 0f, 0f));
                        k[sack].Frustum(At(i.side - 1.3f, i.y + i.h * 0.80f - 0.16f, i.depth - 0.05f), 0.13f, 0.13f, 2.6f, 7, 1.2f, true, Quaternion.Euler(0f, 120f, 0f) * Quaternion.Euler(90f, 0f, 0f));      // the furled sail
                        break;
                    case Kind.Fire:
                    {
                        if (bed == null) { bed = Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f); RenderKit.Emit(bed, new Color(3.2f, 1.45f, 0.35f)); k.flat.Add(bed); }
                        bool real = quality >= 2 && lit < 4; if (real) lit++;
                        Brazier(k, root, at, i.h / 2.2f, stone, clay, bed, 1f, real, i.seed * 1.7f, 2f);
                        warm.Add(new Vector3(i.side, i.depth, 1f));
                        break;
                    }
                    case Kind.Drum:
                        if (hide == null) { hide = Mat("jaguar_pelt", new Color(0.80f, 0.58f, 0.28f), new Color(1f, 0.94f, 0.84f), 0.05f, 0f, 0f); k.flat.Add(hide); }
                        k[town.wood].Frustum(at, i.r * 0.82f, i.r, i.h * 0.94f, 14, 1.2f, false, Quaternion.identity);
                        k[cloth].Frustum(at + new Vector3(0f, i.h * 0.42f, 0f), i.r * 0.95f, i.r * 0.98f, i.h * 0.22f, 14, 1f, false, Quaternion.identity);
                        k[hide].Frustum(at + new Vector3(0f, i.h * 0.94f, 0f), i.r * 1.05f, i.r * 1.02f, i.h * 0.06f, 14, 1f, true, Quaternion.identity);
                        break;
                    case Kind.Pole: k[town.wood].Frustum(at, 0.10f, 0.07f, i.h, 7, 1f, true, Quaternion.identity); break;
                    case Kind.Plank: k[town.wood].Box(at + new Vector3(0f, 0.06f, 0f), new Vector3(1.15f, 0.07f, 0.2f), Quaternion.Euler(0f, i.turn, 0f) * Quaternion.Euler(0f, 0f, 3f), 1.2f); break;
                    case Kind.Plant:
                        Jar(k, at, 0.3f, 0.5f); k[leaves].Card(at + new Vector3(0f, 0.36f, 0f), i.r * 2f, i.h, right, u0, u1);
                        break;
                    case Kind.Bed:
                        k[town.wood].Box(at + new Vector3(0f, i.h * 0.45f, 0f), new Vector3(i.r * 2f + 0.16f, i.h * 0.9f, i.d + 0.16f), StageDraw.Facing, 1.4f);
                        k[soil].Box(at + new Vector3(0f, i.h * 0.6f, 0f), new Vector3(i.r * 2f, i.h * 0.75f, i.d), StageDraw.Facing, 2f);
                        break;
                    case Kind.Crop: k[Crop((int)i.d)].Card(at, i.h * ((int)i.d == 0 ? 0.62f : 1.15f), i.h, right, u0, u1); break;
                    case Kind.Fence:
                        k[wattle].Box(at + new Vector3(0f, i.h * 0.5f, 0f), new Vector3(i.r * 2f, i.h, 0.1f), StageDraw.Facing, 1.6f, false, true);
                        k[town.wood].Frustum(At(i.side - i.r, 0f, i.depth), 0.08f, 0.06f, i.h + 0.22f, 6, 1f, true, Quaternion.identity);
                        break;
                    case Kind.Tree:
                        // the slim willows that hold a plot's banks
                        k[town.wood].Frustum(at, 0.16f, 0.09f, i.h * 0.7f, 7, 1.2f, false, Quaternion.identity);
                        for (int j = 0; j < 3; j++) k[leaves].Card(at + new Vector3(0f, i.h * (0.30f + j * 0.18f), 0f) + right * (0.35f * (j - 1)) - StageDraw.Away * (0.12f * j), i.r * 1.9f, i.h * 0.46f, right, u0, u1);
                        break;
                    case Kind.Front: k[leaves].Card(at, i.r * 2f, i.h, right, u0, u1); break;
                }
            }
        }

        void Heap(StageMesh.Builder b, Vector3 at, float r, float h, int seed) { int i = b.Count; Stone(b, at, r, h, seed); if (fresh) Round(b, i, at); }

        void Jar(Near k, Vector3 at, float r, float h)
        {
            k[clay].Frustum(at, r * 0.55f, r, h * 0.55f, 10, 1f, false, Quaternion.identity);
            k[clay].Frustum(at + new Vector3(0f, h * 0.55f, 0f), r, r * 0.5f, h * 0.32f, 10, 1f, false, Quaternion.identity);
            k[clay].Frustum(at + new Vector3(0f, h * 0.87f, 0f), r * 0.5f, r * 0.66f, h * 0.13f, 10, 1f, true, Quaternion.identity);
            if (fresh) for (int i = k[clay].Count - 12; i < k[clay].Count; i++) k[clay].col[i] = new Color(0.20f, 0.17f, 0.16f, 0.5f);      // it's dark inside
        }

        /// <summary>One of the farm's painted crops: maize, marigolds, beans.</summary>
        Material Crop(int n)
        {
            if (crops == null) crops = new Material[3];
            n = Mathf.Clamp(n, 0, 2);
            if (crops[n] == null)
            {
                var t = Resources.Load<Texture2D>("Farm/" + (n == 0 ? "grow_maize_3" : n == 1 ? "grow_marigold_3" : "grow_beans_3"));
                var m = Lit(t != null ? t : CityTex.Frond(), new Color(0.72f, 0.76f, 0.62f), 0.05f); if (t != null) t.wrapMode = TextureWrapMode.Clamp;
                AlphaCut(m, 0.45f); crops[n] = m;
            }
            return crops[n];
        }

        /// <summary>A market stall: a table of goods under a striped awning on four posts. down = 1 lays it on its side, goods spilt.</summary>
        void Stall(Near k, Item i, float down)
        {
            if (awning == null) { awning = Mat("awning_striped", new Color(0.80f, 0.30f, 0.22f), Has(StageDress.Harbour) ? new Color(0.62f, 0.86f, 1.05f) : new Color(0.92f, 0.88f, 0.84f), 0.05f, 0f, 0.6f); k.flat.Add(awning); }
            var at = At(i.side, 0f, i.depth); float w = i.r * 2f, d = i.d;
            var q = Quaternion.Euler(0f, 30f + (Hash(i.seed * 2.1f) - 0.5f) * (down > 0f ? 40f : 6f), 0f);
            if (down > 0f) { q = q * Quaternion.Euler(-82f, 0f, 0f); at += new Vector3(0f, 0.72f, 0f) + StageDraw.Away * 0.5f; }
            var wood = k[town.wood];
            wood.Box(at + q * new Vector3(0f, 0.78f, 0f), new Vector3(w * 0.92f, 0.1f, d * 0.7f), q, 1.2f);
            if (down <= 0f) k[Skirt(i)].Box(at + q * new Vector3(0f, 0.38f, -d * 0.32f), new Vector3(w * 0.9f, 0.76f, 0.05f), q, 1.4f);
            for (int s = -1; s <= 1; s += 2)
                for (int f = -1; f <= 1; f += 2)
                    wood.Box(at + q * new Vector3(s * w * 0.46f, (f < 0 ? 2.06f : 2.5f) * 0.5f, f * d * 0.44f), new Vector3(0.10f, f < 0 ? 2.06f : 2.5f, 0.10f), q, 1f);
            // the awning slopes toward us; seen from above and below
            Vector3 a = at + q * new Vector3(-w * 0.54f, 2.02f, -d * 0.62f), b = at + q * new Vector3(-w * 0.54f, 2.55f, d * 0.5f), c = at + q * new Vector3(w * 0.54f, 2.55f, d * 0.5f), e = at + q * new Vector3(w * 0.54f, 2.02f, -d * 0.62f);
            Vector2 ua = new Vector2(0f, 0f), ub = new Vector2(0f, 1f), uc = new Vector2(2f, 1f), ue = new Vector2(2f, 0f);
            if (fresh) StallRoof(k, i, at, q, w, d);
            else { k[awning].Quad(a, b, c, e, ua, ub, uc, ue); k[awning].Quad(e, c, b, a, ue, uc, ub, ua); }
            if (down > 0f)
            {
                // what was on it, on the ground
                for (int j = 0; j < 5; j++) Stone(k[j % 2 == 0 ? sack : town.trim], At(i.side + (Hash(i.seed + j * 1.3f) - 0.5f) * 2.6f, 0f, i.depth - 0.7f - 0.3f * Hash(j + i.seed * 2f)), 0.13f, 0.18f, i.seed + j);
                return;
            }
            if (!fresh || (i.seed % 4 != 1 && i.seed % 4 != 2)) hems.Add(new Vector3(i.side, 2.04f, i.depth - d * (fresh ? 0.66f : 0.62f)));
            if (fresh && goods != null) { OnTable(k, i, at, q, w, d); return; }
            for (int j = 0; j < 3; j++)
            {
                var g = at + q * new Vector3((j - 1) * w * 0.29f, 0.83f, -0.05f); int what = (i.seed + j) % 3;
                if (what == 2) { Jar(k, g, 0.2f, 0.5f); continue; }
                k[wattle].Frustum(g, 0.26f, 0.36f, 0.2f, 9, 1f, false, Quaternion.identity); Heap(k[what == 0 ? sack : town.trim], g + new Vector3(0f, 0.12f, 0f), 0.33f, 0.28f, i.seed + j);
            }
        }
        Material Skirt(Item i) { return i.seed % 2 == 0 ? cloth : wattle; }

        // ---------------------------------------------------------------- painted on the ground

        void Painted(Transform root)
        {
            var soft = SoftDotTexture(); var b = new StageMesh.Builder(); var solid = new Vector2(0.5f, 0.5f);
            // haze lying on the canal, and the house fronts' shade along the far bank
            var c0 = FogColor; c0.a = 0.16f; float y = Level + 0.01f, far = Gardens ? 32f : Bank; var c1 = FogColor; c1.a = Gardens ? 0.55f : 0.26f;
            b.ColoredQuad(At(-90f, y, Quay), At(-90f, y, far), At(100f, y, far), At(100f, y, Quay), c0, c1, c1, c0, solid);
            var shade = new Color(0.03f, 0.04f, 0.06f, 0.42f); var none = shade; none.a = 0f;
            b.ColoredQuad(At(-90f, y + 0.01f, Quay), At(-90f, y + 0.01f, Quay + 1.6f), At(100f, y + 0.01f, Quay + 1.6f), At(100f, y + 0.01f, Quay), shade, none, none, shade, solid);
            if (Gardens && !fresh)
            {
                // grass creeping over the trodden path from both sides, and tufts in it
                var green = Lying(new Color(0.24f, 0.31f, 0.13f)); var earth = Lying(new Color(0.42f, 0.34f, 0.24f));
                for (int i = 0; i < 30; i++)
                {
                    float w = Roll(2.6f, 5.5f); var c = i % 3 == 2 ? earth : green; c.a = Roll(0.5f, 0.85f);
                    StageDraw.Lie(b, -17f + i * 1.25f, 0.010f, i % 3 == 0 ? Roll(-7.4f, -5.2f) : i % 3 == 1 ? Roll(5.2f, 6.2f) : Roll(5.9f, 6.5f), w, w * Roll(0.22f, 0.36f), c);
                }
                for (int i = 0; i < 14; i++) { float w = Roll(0.6f, 1.6f); green.a = 0.5f; StageDraw.Lie(b, Roll(-13f, 16f), 0.010f, Roll(-4.6f, 4.8f), w, w * 0.4f, green); }
            }
            int f0 = b.Count; if (fresh) FreshPaint(b); if (Dark) for (int q = f0; q < b.Count; q++) { var cq = b.col[q]; float m = Night ? 0.42f : 0.72f; b.col[q] = new Color(cq.r * m, cq.g * m, cq.b * (Night ? 0.62f : 0.72f), cq.a); }
            else for (int i = 0; i < (detail == 0 ? 8 : 18); i++)
            {
                float w = Roll(1.8f, 4.8f);
                StageDraw.Lie(b, Roll(-14f, 17f), 0.012f, Roll(-5f, 5.6f), w, w * Roll(0.3f, 0.5f), i % 2 == 0 ? new Color(0.05f, 0.04f, 0.06f, look.mood == StageMood.Smoke || Burning ? 0.42f : 0.22f) : new Color(Sun.color.r, Sun.color.g, Sun.color.b, Night ? 0.07f : 0.16f));
            }
            // under each stall, and firelight, on every quality
            if (!fresh) foreach (var h in hems) StageDraw.Lie(b, h.x, 0.011f, h.z + 0.8f, 4.4f, 2.4f, new Color(0.04f, 0.03f, 0.05f, 0.42f));
            foreach (var f in warm) StageDraw.Lie(b, f.x, 0.02f, f.y - 1.3f, 5.4f, 3.6f, new Color(1f, 0.52f, 0.20f, Night ? 0.44f : 0.30f));
            Piece("GroundTones", b.ToMesh("GroundTones"), Unlit(soft, Color.white, 2001), root, false);
        }

        // ================================================================ what moves

        Drift[] rings, glints, puffs, papers, lamps, afloat;
        StageMesh.QuadBatch ringB, glintB, puffB, hemB, paperB, lampB, floatB;
        Color hemTint, glintTint;

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Vector3[] Strings = { new Vector3(-16.6f, 4.3f, 8f), new Vector3(-5.6f, 4.3f, 8f), new Vector3(6.9f, 4.3f, 8f), new Vector3(18f, 4.3f, 8f) };

        /// <summary>A point t of the way along the festival's strings, sagging between the poles.</summary>
        static Vector3 OnString(float t)
        {
            float x = Mathf.Clamp(t, 0f, 0.9999f) * (Strings.Length - 1); int i = (int)x; float f = x - i;
            var a = Strings[i]; var b = Strings[i + 1];
            return new Vector3(a.x + (b.x - a.x) * f, a.y - 1.1f * 4f * f * (1f - f) * 0.7f, a.z);
        }

        void Effects(Transform root)
        {
            var soft = SoftDotTexture();
            FireEffects(root, detail);
            MakeMotes(root, detail == 0 ? 10 : 24, soft);
            float far = Gardens ? 26f : Bank - 0.4f;
            rings = new Drift[detail == 0 ? 4 : 9]; for (int i = 0; i < rings.Length; i++) rings[i] = new Drift { p = new Vector3(Roll(-14f, 16f), Level + 0.04f, Roll(Quay + 0.9f, far - 0.9f)), speed = Roll(0.10f, 0.2f), phase = Roll(0f, 6.28f), size = Roll(0.9f, 1.7f) };
            ringB = Batch("Rings", rings.Length, Unlit(FarmArt.Ripple(), Color.white, 2002), root);
            glints = new Drift[detail == 0 ? 16 : 40]; for (int i = 0; i < glints.Length; i++) glints[i] = new Drift { p = new Vector3(Roll(-18f, 20f), Level + 0.03f, Roll(Quay + 0.5f, far)), speed = Roll(0.5f, 1.3f), phase = Roll(0f, 6.28f), size = Roll(0.5f, 1.2f) };
            glintTint = Burning || (Night && warm.Count > 0) ? new Color(1f, 0.60f, 0.28f) : Color.Lerp(Sun.color, Color.white, 0.4f); glintB = Batch("Glints", glints.Length, Unlit(soft, Color.white, 2002), root);
            if (hems.Count > 0)
            {
                // the awnings' fringe, stirring in the wind
                var t = CityTex.Load("awning_striped"); hemTint = Standing(Has(StageDress.Harbour) ? new Color(0.62f, 0.86f, 1f) : new Color(0.95f, 0.90f, 0.86f));
                hemB = Batch("Fringes", hems.Count * 4, Unlit(t != null ? (Texture)t : soft, Color.white, 2990), root);
            }
            // smoke: a thread from a few kitchens, a pillar from each burning house
            var from = ruins.Count > 0 ? ruins : roofs; int each = ruins.Count > 0 ? (detail == 0 ? 5 : 9) : (detail == 0 ? 4 : 7), many = Mathf.Min(from.Count, ruins.Count > 0 ? 7 : 5);
            if (many > 0)
            {
                puffs = new Drift[many * each];
                for (int i = 0; i < puffs.Length; i++) puffs[i] = new Drift { p = from[i % many], phase = (i / many + 0.13f * (i % many)) / (float)each, speed = ruins.Count > 0 ? 0.10f : 0.07f, size = (ruins.Count > 0 ? 3.4f : 0.9f) * Roll(0.8f, 1.2f) };
                System.Array.Sort(puffs, (a, b) => b.p.z.CompareTo(a.p.z));
                puffB = Batch("Smoke", puffs.Length, Unlit(soft, Color.white, 2988), root);
            }
            if (Has(StageDress.Festival) && !Gardens)
            {
                papers = new Drift[detail == 0 ? 36 : 66]; for (int i = 0; i < papers.Length; i++) papers[i] = new Drift { p = OnString((i + 0.5f) / papers.Length), phase = Roll(0f, 6.28f), speed = Roll(1.6f, 2.6f), size = 0.34f };
                paperB = Batch("PaperFlags", papers.Length, Unlit(null, Color.white, 2991), root);
                // hung from the strings: bunches of marigolds, and clay oil lamps between them (the native cities have no lanterns)
                lamps = new Drift[detail == 0 ? 9 : 14]; for (int i = 0; i < lamps.Length; i++) lamps[i] = new Drift { p = OnString((i + 0.5f) / lamps.Length), phase = Roll(0f, 6.28f), size = Roll(0.72f, 0.9f) };
                lampB = Batch("MarigoldsAndLamps", lamps.Length, Unlit(FestivalArt.Hangings(), Color.white, 2993), root);
                var half = new Vector2[lamps.Length * 4];      // the picture's left half is the flowers, its right half the lamp
                for (int i = 0; i < lamps.Length; i++) { float u = i % 2 == 0 ? 0f : 0.5f; half[i * 4] = new Vector2(u, 0f); half[i * 4 + 1] = new Vector2(u, 1f); half[i * 4 + 2] = new Vector2(u + 0.5f, 1f); half[i * 4 + 3] = new Vector2(u + 0.5f, 0f); }
                lampB.Mesh.uv = half;
                afloat = new Drift[detail == 0 ? 6 : 12]; for (int i = 0; i < afloat.Length; i++) afloat[i] = new Drift { p = new Vector3(Roll(-17f, 19f), Level, Roll(Quay + 1f, Bank - 0.8f)), phase = Roll(0f, 6.28f), speed = Roll(0.10f, 0.2f), size = Roll(0.5f, 0.7f) };
                System.Array.Sort(afloat, (a, b) => b.p.z.CompareTo(a.p.z));
                floatB = Batch("LampsOnLeaves", afloat.Length, Unlit(FestivalArt.Raft(), Color.white, 2989), root);
            }
            if (fresh) FreshEffects(root);
            Tick(0f, 0f, null);
        }

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Color[] PaperTint = { new Color(0.95f, 0.30f, 0.45f), new Color(1f, 0.78f, 0.22f), new Color(0.30f, 0.75f, 0.52f), new Color(0.30f, 0.60f, 0.95f), new Color(0.98f, 0.52f, 0.20f), new Color(0.72f, 0.40f, 0.86f) };

        static void Flat(StageMesh.QuadBatch q, int i, Vector3 mid, float w, float d, Color c) { q.SetLean(i, mid - StageDraw.Away * (d * 0.5f), w, 0f, StageDraw.Right, StageDraw.Away * d, c); }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            if (fresh) { FreshTick(time); if (Gardens) GardenTick(time, eye); }
            if (water != null) water.mainTextureOffset = new Vector2(Mathf.Repeat(-time * 0.012f, 1f), Mathf.Repeat(0.01f * Mathf.Sin(time * 0.4f), 1f));
            if (ringB != null)
            {
                for (int i = 0; i < rings.Length; i++)
                {
                    var f = rings[i]; float cyc = time * f.speed + f.phase, life = cyc - Mathf.Floor(cyc), turn = Mathf.Floor(cyc), w = f.size * (0.15f + life);
                    var c = glintTint; c.a = 0.45f * (1f - life) * Mathf.Clamp01(life * 8f);
                    Flat(ringB, i, At(f.p.x + (Hash(turn + i * 3.1f) - 0.5f) * 6f, f.p.y, f.p.z), w, w, c);
                }
                ringB.Apply();
            }
            if (glintB != null)
            {
                for (int i = 0; i < glints.Length; i++)
                {
                    var f = glints[i]; float a = Mathf.Max(0f, Mathf.Sin(time * 1.8f * f.speed + f.phase)); var c = glintTint; c.a = 0.55f * a * a * a;
                    Flat(glintB, i, At(f.p.x + 0.3f * Mathf.Sin(time * 0.3f + f.phase), f.p.y, f.p.z), f.size * (1f + a), 0.12f, c);
                }
                glintB.Apply();
            }
            if (hemB != null)
            {
                for (int i = 0; i < hems.Count; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        // hung from the top edge, so the foot of each piece is what moves
                        float w = 0.78f, s = hems[i].x + (j - 1.5f) * w, blow = 0.07f * Mathf.Sin(time * 2.4f + i * 1.7f + j * 0.8f) + 0.03f * Mathf.Sin(time * 5.3f + j * 2f); blow *= Gust;
                        var lean = StageDraw.Away * -blow; hemB.SetLean(i * 4 + j, At(s, hems[i].y - 0.30f, hems[i].z - 0.02f) - lean, w, 0.31f, StageDraw.Right, lean, hemTint);
                    }
                hemB.Apply();
            }
            if (puffB != null)
            {
                bool big = ruins.Count > 0;
                for (int i = 0; i < puffs.Length; i++)
                {
                    var f = puffs[i]; float life = Mathf.Repeat(time * f.speed + f.phase, 1f), size = f.size * (0.4f + 1.1f * life);
                    var at = At(f.p.x + life * life * (big ? 5f : 1.8f) + 0.12f * Mathf.Sin(time + i), f.p.y + life * (big ? 7f : 2.8f) - size * 0.4f, f.p.z);
                    var c = big ? Color.Lerp(Burning ? new Color(0.15f, 0.09f, 0.08f) : new Color(0.24f, 0.24f, 0.28f), Color.Lerp(FogColor, Burning ? new Color(0.17f, 0.13f, 0.13f) : new Color(0.42f, 0.42f, 0.46f), 0.65f), life) : Color.Lerp(FogColor, new Color(0.90f, 0.88f, 0.86f), Night ? 0.1f : 0.4f);
                    c.a = (big ? 0.80f : 0.26f) * Mathf.Sin(Mathf.Clamp01(life * 1.05f) * Mathf.PI);
                    puffB.Set(i, at, size, size, StageMesh.YawRight(at, eye), c);
                }
                puffB.Apply();
            }
            if (paperB != null)
            {
                for (int i = 0; i < papers.Length; i++)
                {
                    var f = papers[i]; var c = Standing(PaperTint[i % PaperTint.Length]); float blow = 0.16f * Mathf.Sin(time * f.speed + f.phase) * Mathf.Min(1.7f, Gust) - 0.12f * GustLean;
                    var lean = StageDraw.Right * blow; paperB.SetLean(i, At(f.p.x, f.p.y - f.size, f.p.z) - lean, f.size, f.size, StageDraw.Right, lean, c);
                }
                paperB.Apply();
            }
            if (lampB != null)
            {
                for (int i = 0; i < lamps.Length; i++)
                {
                    var f = lamps[i]; float swing = 0.07f * Mathf.Sin(time * 1.1f + f.phase) * Gust - 0.10f * GustLean, beat = 0.92f + 0.08f * Mathf.Sin(time * 3.1f + f.phase * 2f);
                    var foot = At(f.p.x, f.p.y - f.size - 0.08f, f.p.z - 0.06f); var lean = StageDraw.Right * swing;
                    // flowers take most of the hour's light and keep some of their own colour; the lamps bring their own, and flicker
                    var c = i % 2 == 0 ? Color.Lerp(Standing(Color.white), Color.white, 0.55f) : new Color(beat, beat, beat, 1f);
                    lampB.SetLean(i, foot - lean, f.size, f.size, StageDraw.Right, lean, c);
                }
                lampB.Apply();
            }
            if (floatB != null)
            {
                for (int i = 0; i < afloat.Length; i++)
                {
                    var f = afloat[i]; var at = At(-19f + Mathf.Repeat(f.p.x + 19f + time * f.speed, 40f), f.p.y - 0.06f + 0.03f * Mathf.Sin(time * 1.3f + f.phase), f.p.z);
                    floatB.Set(i, at, f.size, f.size, StageMesh.YawRight(at, eye), Color.white);
                }
                floatB.Apply();
            }
        }

        protected override void Disposed() { ringB = glintB = puffB = hemB = paperB = lampB = floatB = null; water = null; }
    }

    /// <summary>The festival's small pictures, painted by code once and kept between fights, like the soft dot and the flame.</summary>
    public static class FestivalArt
    {
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static Texture2D hangings, raft;

        public static Texture2D Make(int w, int h, System.Func<float, float, Color> at, bool mips = false)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mips); var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = at((x + 0.5f) / h, (y + 0.5f) / h);
            t.SetPixels32(px); t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.Apply(mips, true);      // mips for what lies flat or is seen small, or it would glitter
            return t;
        }

        /// <summary>Lays a colour over what is there, a shape's coverage deciding how much.</summary>
        public static void Over(ref Color c, Color top, float cover)
        {
            cover = Mathf.Clamp01(cover) * top.a; if (cover <= 0f) return;
            float a = cover + c.a * (1f - cover), k = cover / a;
            c = new Color(c.r + (top.r - c.r) * k, c.g + (top.g - c.g) * k, c.b + (top.b - c.b) * k, a);
        }
        const float Soft = 70f;       // how fast an edge goes from full to none, for a picture 128 high

        /// <summary>Left half: a round bunch of marigolds on its cord. Right half: a clay oil lamp hanging from three cords, lit.</summary>
        public static Texture2D Hangings() { return hangings != null ? hangings : (hangings = Make(256, 128, (x, y) => x < 1f ? Bunch(x, y) : HungLamp(x - 1f, y))); }

        /// <summary>A little clay lamp on a broad leaf, afloat, with a small flame.</summary>
        public static Texture2D Raft() { return raft != null ? raft : (raft = Make(128, 128, OnLeaf)); }

        static Color Bunch(float x, float y)
        {
            var c = new Color(0.90f, 0.45f, 0.08f, 0f);
            Over(ref c, new Color(0.42f, 0.32f, 0.18f, 1f), (0.012f - Mathf.Abs(x - 0.5f)) * Soft * (y > 0.75f ? 1f : 0f));
            // a few leaves at the top, then the flowers: an outer ring, an inner ring, one in the middle, nearer ones over farther
            for (int i = 0; i < 5; i++) { float a = (-60f + i * 30f) * Mathf.Deg2Rad, lx = 0.5f + Mathf.Sin(a) * 0.24f, ly = 0.66f + Mathf.Cos(a) * 0.17f; float dx = x - lx, dy = y - ly, u = dx * Mathf.Sin(a) + dy * Mathf.Cos(a), v = dx * Mathf.Cos(a) - dy * Mathf.Sin(a); Over(ref c, new Color(0.20f, 0.42f, 0.16f, 1f), (1f - Mathf.Sqrt(u * u / 0.0121f + v * v / 0.0022f)) * 6f); }
            for (int i = 0; i < 9; i++) { float a = i * 40f * Mathf.Deg2Rad; Flower(ref c, x, y, 0.5f + 0.27f * Mathf.Sin(a), 0.44f + 0.27f * Mathf.Cos(a), 0.135f, i % 2 == 0, 0.80f); }
            for (int i = 0; i < 5; i++) { float a = (i * 72f + 20f) * Mathf.Deg2Rad; Flower(ref c, x, y, 0.5f + 0.15f * Mathf.Sin(a), 0.44f + 0.15f * Mathf.Cos(a), 0.135f, i % 2 == 1, 0.92f); }
            Flower(ref c, x, y, 0.49f, 0.45f, 0.14f, true, 1f);
            return c;
        }

        /// <summary>One marigold: ruffled rings of petals, darker in the folds, gold or deep orange.</summary>
        public static void Flower(ref Color c, float x, float y, float cx, float cy, float r, bool gold, float bright)
        {
            float dx = x - cx, dy = y - cy, d = Mathf.Sqrt(dx * dx + dy * dy) / r; if (d > 1.1f) return;
            float a = Mathf.Atan2(dy, dx), edge = 0.93f + 0.07f * Mathf.Sin(a * 11f), ring = d * 3.4f + 0.16f * Mathf.Sin(a * 9f + Mathf.Floor(d * 3.4f) * 1.7f), fold = ring - Mathf.Floor(ring);
            float shade = bright * (0.66f + 0.34f * fold) * (0.90f + 0.12f * dy / r); var body = gold ? new Color(1f, 0.74f, 0.14f) : new Color(1f, 0.47f, 0.07f);
            Over(ref c, new Color(body.r * shade, body.g * shade, body.b * shade, 1f), (edge - d) * r * Soft);
        }

        static Color HungLamp(float x, float y)
        {
            var c = new Color(1f, 0.55f, 0.20f, 0f); float s = x - 0.5f;
            // three cords from one knot down to the rim
            for (int i = -1; i <= 1; i++) { float t = Mathf.Clamp01((1f - y) / 0.68f), at = i * 0.23f * t; if (y > 0.32f) Over(ref c, new Color(0.40f, 0.29f, 0.17f, 1f), (0.011f - Mathf.Abs(s - at)) * Soft); }
            Fire(ref c, s, y - 0.33f, 1f);
            Bowl(ref c, s, y - 0.12f, 1f);
            return c;
        }

        static Color OnLeaf(float x, float y)
        {
            var c = new Color(0.30f, 0.45f, 0.18f, 0f); float s = x - 0.5f;
            // the leaf lies on the water, so it is seen flat: a wide oval with a notch, a pale rib and veins
            float ly = (y - 0.17f) / 0.36f, d = Mathf.Sqrt(s * s / 0.2209f + ly * ly / 0.16f); bool notch = s > 0.30f && Mathf.Abs(ly) < (s - 0.30f) * 0.55f;
            float vein = Mathf.Min(Mathf.Abs(ly), Mathf.Abs(Mathf.Repeat(s * 7f + Mathf.Abs(ly) * 2.2f, 1f) - 0.5f) * 0.5f); float g = vein < 0.035f ? 1.25f : 1f - 0.25f * d;
            if (!notch) Over(ref c, new Color(0.24f * g, 0.44f * g, 0.18f * g, 1f), (1f - d) * 14f);
            Fire(ref c, s, y - 0.40f, 0.8f);
            Bowl(ref c, s, y - 0.18f, 0.82f);
            return c;
        }

        /// <summary>A shallow clay bowl, its foot at y 0, with a lit rim.</summary>
        static void Bowl(ref Color c, float s, float y, float size)
        {
            s /= size; y /= size; float w = 0.13f + 0.15f * Mathf.Sqrt(Mathf.Clamp01(y / 0.20f)), light = 0.62f + 0.38f * Mathf.Clamp01(y / 0.20f) - 0.5f * Mathf.Abs(s);
            if (y > 0f && y < 0.20f) Over(ref c, new Color(0.80f * light, 0.44f * light, 0.27f * light, 1f), (w - Mathf.Abs(s)) * Soft);
            float ry = (y - 0.20f) / 0.028f, rx = s / 0.29f; Over(ref c, new Color(0.96f, 0.62f, 0.36f, 1f), (1f - Mathf.Sqrt(rx * rx + ry * ry)) * 5f);
        }

        /// <summary>A small steady flame, its foot at y 0, with a faint warmth close round it.</summary>
        static void Fire(ref Color c, float s, float y, float size)
        {
            s /= size; y /= size; float gx = s / 0.20f, gy = (y - 0.10f) / 0.22f, g = Mathf.Clamp01(1f - Mathf.Sqrt(gx * gx + gy * gy)); Over(ref c, new Color(1f, 0.55f, 0.18f, 0.45f), g * g);
            if (y < -0.02f || y > 0.30f) return;
            float t = Mathf.Clamp01((y + 0.02f) / 0.32f), w = 0.068f * Mathf.Sin(Mathf.Pow(t, 0.6f) * Mathf.PI), inner = w * 0.5f;
            Over(ref c, new Color(1f, 0.58f, 0.14f, 1f), (w - Mathf.Abs(s)) * Soft); if (t < 0.7f) Over(ref c, new Color(1f, 0.94f, 0.66f, 1f), (inner - Mathf.Abs(s)) * Soft);
        }
    }
}
