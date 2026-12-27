using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The gate that knocks (Lin's event, 27 Dec): a memory of southern China standing on Tonatitlan's causeway. Plain: a huge old
    /// gate of black wood across the causeway in silver mist, iron studs, a heavy bar, a tiled cap, and no wall on either side; a
    /// neat row of soup bowls steaming along its foot, a warm crack of light under it. By dawn and day it stands open and the
    /// mist lifts. StageDress.Inside: what is behind it, the burned street of a small town, quiet and empty, the gate's back at its end.
    /// Tiled roofs, iron and paper belong to this memory; there is no writing, no lantern and no flag in it.
    /// The gate stands left of the middle, so the turn order never hides all of it.
    /// Layout decides where everything stands (tests check it), then Build puts it up, like the other places.
    /// </summary>
    public class GateStage : StagePlace
    {
        enum Kind { Gate, Bowl, Post, House, Well, Cart, Beam, Rubble, Jar, FrontReeds }

        /// <summary>One thing in the layout: r is its half width, h its height, d its size from front to back.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, d; public int seed; }

        StageChoice look;
        bool Inside { get { return (look.dress & StageDress.Inside) != 0; } }
        bool Open { get { return !Inside && (look.hour == StageHour.Dawn || look.hour == StageHour.Day); } }
        bool Night { get { return look.hour == StageHour.Night; } }
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        const float Edge = 7.2f, Level = -0.75f;                       // the landing's far edge, the lake
        const float GateSide = -1.6f, GateDepth = 9.7f, GateHalf = 5.7f;     // plain: the gate and half its roof
        const float WayHalf = 4.9f;                                    // half the causeway that runs on through it
        const float BackSide = -5.3f, BackDepth = 17.5f, BackSize = 0.80f;   // inside: the same gate at the street's end

        public static GateStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new GateStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(318 + (s.Inside ? 1 : 0));
            s.Air(root, quality);
            s.TakeSavedLight(look);
            var k = new Near();
            s.Surfaces(k);
            if (s.Inside) s.Street(k); else s.Causeway(k, root);
            s.Scenery(k, root);
            s.AddSavedProps(k, root, look.kind, quality);
            k.Emit(s, "GateNear", root);
            if (!s.Inside) s.FarTrees(root);
            s.Painted(root);
            if (quality >= 2) s.Lights(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        void Air(Transform root, int quality)
        {
            Color sun; float power, tilt, turn = 46f;
            Grade = new RenderKit.Grade
            {
                exposure = 0.05f, contrast = 9f, saturation = -4f, temperature = -3f, tint = 0f,
                bloom = 0.75f, bloomThreshold = 0.95f, vignette = 0.30f,
                filter = new Color(0.98f, 0.99f, 1f),
                splitShadows = new Color(0.45f, 0.48f, 0.56f), splitHighlights = new Color(0.56f, 0.55f, 0.50f), splitBalance = -8f
            };
            switch (look.hour)
            {
                case StageHour.Dawn:
                    sun = new Color(1f, 0.80f, 0.56f); power = 1.05f; tilt = 22f; turn = 160f;       // from behind the open gate
                    AmbientSky = new Color(0.60f, 0.60f, 0.68f); AmbientEquator = new Color(0.64f, 0.56f, 0.52f); AmbientGround = new Color(0.38f, 0.33f, 0.31f);
                    FogColor = new Color(0.92f, 0.80f, 0.66f); FogStart = 30f; FogEnd = 88f; Grade.temperature = 8f; Grade.saturation = 5f; moteTint = new Color(1f, 0.90f, 0.66f);
                    break;
                case StageHour.Dusk:
                    sun = new Color(0.96f, 0.68f, 0.52f); power = 0.75f; tilt = 20f;
                    AmbientSky = new Color(0.46f, 0.46f, 0.58f); AmbientEquator = new Color(0.48f, 0.43f, 0.46f); AmbientGround = new Color(0.28f, 0.26f, 0.28f);
                    FogColor = new Color(0.60f, 0.50f, 0.50f); FogStart = 28f; FogEnd = 80f; moteTint = new Color(1f, 0.82f, 0.62f);
                    break;
                case StageHour.Day:
                    sun = new Color(1f, 0.97f, 0.90f); power = 0.95f; tilt = 42f;
                    AmbientSky = new Color(0.58f, 0.62f, 0.68f); AmbientEquator = new Color(0.57f, 0.58f, 0.58f); AmbientGround = new Color(0.36f, 0.36f, 0.35f);
                    FogColor = new Color(0.76f, 0.80f, 0.82f); FogStart = 32f; FogEnd = 95f; moteTint = new Color(1f, 1f, 0.94f);
                    break;
                default:
                    sun = new Color(0.72f, 0.82f, 1f); power = 0.62f; tilt = 44f;
                    AmbientSky = new Color(0.40f, 0.46f, 0.58f); AmbientEquator = new Color(0.37f, 0.41f, 0.49f); AmbientGround = new Color(0.23f, 0.25f, 0.29f);
                    FogColor = new Color(0.30f, 0.36f, 0.46f); FogStart = 26f; FogEnd = 78f; moteTint = new Color(0.86f, 0.92f, 1f);
                    break;
            }
            if (look.mood == StageMood.Mist) { FogColor = Color.Lerp(FogColor, Night ? new Color(0.60f, 0.67f, 0.75f) : new Color(0.84f, 0.86f, 0.87f), Night ? 0.62f : 0.5f); FogStart = 19f; FogEnd = 54f; power *= 0.9f; }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War)
            {
                FogColor = Color.Lerp(FogColor, new Color(0.31f, 0.28f, 0.28f), 0.6f); FogStart = 20f; FogEnd = 62f; moteFall = true; moteTint = new Color(0.66f, 0.64f, 0.64f);      // ash
                AmbientEquator = Color.Lerp(AmbientEquator, new Color(0.46f, 0.38f, 0.36f), 0.35f); Grade.saturation -= 2f;
            }
            ClearColor = FogColor;
            MakeSun(root, quality, sun, power, tilt, turn, 0.5f);
        }

        /// <summary>What an unlit thing of this colour would look like standing in this light.</summary>
        Color Standing(Color c, float a = 1f)
        {
            float l = Sun.intensity * 0.45f; return new Color(Mathf.Min(1f, c.r * (AmbientEquator.r + Sun.color.r * l)), Mathf.Min(1f, c.g * (AmbientEquator.g + Sun.color.g * l)), Mathf.Min(1f, c.b * (AmbientEquator.b + Sun.color.b * l)), a);
        }

        Material paving, stone, wood, iron, tile, plaster, pale, soot, reeds, water;

        void Surfaces(Near k)
        {
            var wall = CityTex.Load("plaster_wall"); Texture smooth = wall != null ? (Texture)wall : ProtoTextures.Rock();
            paving = Mat("stone_paving", new Color(0.62f, 0.60f, 0.58f), new Color(0.80f, 0.86f, 0.96f), 0.18f, 0f, 1f); stone = Mat("stone_block_wall", new Color(0.58f, 0.56f, 0.54f), new Color(0.66f, 0.74f, 0.84f), 0.1f, 0f, 1f);
            wood = Mat("wood_planks", new Color(0.13f, 0.11f, 0.11f), new Color(0.30f, 0.29f, 0.33f), 0.16f, 0f, 1f);       // black with age (or fire)
            iron = Lit(ProtoTextures.Rock(), new Color(0.40f, 0.42f, 0.47f), 0.45f, 0.35f);
            tile = Lit(smooth, new Color(0.34f, 0.38f, 0.46f), 0.22f);
            k.flat.Add(paving); k.flat.Add(iron);
            if (Inside)
            {
                plaster = Lit(smooth, new Color(0.60f, 0.59f, 0.60f), 0.05f); soot = Lit(null, new Color(0.035f, 0.032f, 0.036f), 0.02f); k.flat.Add(soot);
                pale = Lit(ProtoTextures.Dirt(), new Color(0.46f, 0.32f, 0.27f), 0.12f); k.flat.Add(pale);
            }
            else pale = Lit(smooth, new Color(0.98f, 1.0f, 1.04f), 0.4f);
        }

        // ================================================================ the ground

        void Causeway(Near k, Transform root)
        {
            StageDraw.Floor(k[paving], -70f, 80f, -14f, Edge, 0f, 1.7f);
            float l = GateSide - WayHalf, r = GateSide + WayHalf;
            StageDraw.Floor(k[paving], l, r, Edge, 80f, 0f, 1.7f);
            // its sides go down into the lake, with a kerb
            StageDraw.Block(k[stone], (l - 70f) * 0.5f, -1.6f, Edge - 0.2f, l + 70f, 1.78f, 0.5f, 1.5f); StageDraw.Block(k[stone], (r + 80f) * 0.5f, -1.6f, Edge - 0.2f, 80f - r, 1.78f, 0.5f, 1.5f);
            for (int s = -1; s <= 1; s += 2) StageDraw.Block(k[stone], GateSide + s * WayHalf, -1.6f, 43f, 0.5f, 1.78f, 72f, 1.5f);

            var t = CityTex.Load("water_lake");
            water = Lit(t != null ? t : ProtoTextures.Rock(), t != null ? (Night ? new Color(0.34f, 0.36f, 0.36f) : new Color(0.62f, 0.62f, 0.60f)) : new Color(0.24f, 0.34f, 0.40f), 0.8f, 0f);
            var b = new StageMesh.Builder(); StageDraw.Floor(b, -110f, 120f, Edge - 0.4f, 90f, Level, 7f); Piece("Lake", b.ToMesh("Lake"), water, root, false);
            // the mist lying on it
            var m = new StageMesh.Builder(); var solid = new Vector2(0.5f, 0.5f); float y = Level + 0.02f; Color c0 = FogColor, c1 = FogColor; c0.a = look.mood == StageMood.Mist ? 0.34f : 0.16f; c1.a = 0.88f;
            for (int s = 0; s < 2; s++) { float x0 = s == 0 ? -110f : r + 0.3f, x1 = s == 0 ? l - 0.3f : 120f; m.ColoredQuad(At(x0, y, Edge), At(x0, y, 34f), At(x1, y, 34f), At(x1, y, Edge), c0, c1, c1, c0, solid); m.ColoredQuad(At(x0, y, 34f), At(x0, y, 90f), At(x1, y, 90f), At(x1, y, 34f), c1, c1, c1, c1, solid); }
            Piece("LakeMist", m.ToMesh("LakeMist"), Unlit(SoftDotTexture(), Color.white, 2001), root, false);
        }

        void Street(Near k) { StageDraw.Floor(k[paving], -70f, 80f, -14f, 80f, 0f, 1.7f); }

        // ================================================================ where everything stands

        /// <summary>The props of one of the two looks, for the tests: everything that stands up from the floor.</summary>
        public static List<Prop> Props(bool inside, int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(inside, detail)) l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.h });
            return l;
        }

        static List<Item> Layout(bool inside, int detail)
        {
            var l = new List<Item>();
            System.Action<Kind, float, float, float, float, float> put = (what, side, depth, r, h, d) => l.Add(new Item { kind = what, side = side, depth = depth, r = r, h = h, d = d, seed = l.Count });
            if (!inside)
            {
                put(Kind.Gate, GateSide, GateDepth, GateHalf, 6f, 1f);
                // the bowls, one to a step, all along its foot
                int n = detail == 0 ? 13 : 17; for (int i = 0; i < n; i++) put(Kind.Bowl, GateSide - 4.4f + 8.8f * i / (n - 1), GateDepth - 1.55f, 0.21f, 0.2f, 0.42f);
                float[] posts = { -20f, -14.4f, -8.9f, 6f, 11.6f, 17.2f, 22.8f }; foreach (var s in posts) put(Kind.Post, s, Edge - 0.2f, 0.3f, 0.95f, 0.6f);
                float[,] near = { { -9.7f, -5.7f }, { 8.4f, -6.2f }, { 9.8f, -5.6f } }; for (int i = 0; i < 3; i++) put(Kind.FrontReeds, near[i, 0], near[i, 1], 0.7f, FrontHeight(near[i, 1]) * 0.9f, 0f);
                return l;
            }
            put(Kind.Gate, BackSide, BackDepth, GateHalf * BackSize, 6f * BackSize, 1f);
            // low houses on both sides of a street that bends away to the left; h is the eaves
            float[,] row = { { -12.9f, 10.6f, 2.7f, 2.5f, 3.8f }, { -19.2f, 10.9f, 3.0f, 2.7f, 3.8f }, { 0.9f, 13.6f, 2.5f, 2.3f, 3.6f }, { 7.4f, 10.9f, 2.8f, 2.5f, 3.8f }, { 14.1f, 10.4f, 3.1f, 2.7f, 3.8f }, { 21f, 10.8f, 3.0f, 2.5f, 3.8f },
                             { -12.6f, 18.2f, 2.9f, 2.4f, 3.6f }, { -19.6f, 19f, 3.2f, 2.6f, 3.6f }, { 4.4f, 20.4f, 3.0f, 2.5f, 3.6f }, { 11.6f, 19f, 3.2f, 2.6f, 3.6f }, { 19f, 19.6f, 3.2f, 2.4f, 3.6f } };
            for (int i = 0; i < (detail == 0 ? 9 : 11); i++) put(Kind.House, row[i, 0], row[i, 1], row[i, 2], row[i, 3], row[i, 4]);
            put(Kind.Well, 1.4f, 8.2f, 0.95f, 1.9f, 1.9f); put(Kind.Cart, 10.6f, 7.1f, 1.5f, 1.3f, 1.4f);
            put(Kind.Beam, -8.4f, 7.3f, 1.7f, 0.5f, 0.3f); put(Kind.Beam, -3.4f, 9.3f, 1.4f, 0.4f, 0.3f); put(Kind.Beam, 5.6f, 7.4f, 1.6f, 0.5f, 0.3f); put(Kind.Beam, 15.4f, 7.2f, 1.7f, 0.5f, 0.3f); put(Kind.Beam, -15.6f, 7.4f, 1.6f, 0.5f, 0.3f);
            float[,] heap = { { -9.8f, 8.1f, 0.8f }, { -7.2f, 8.5f, 0.5f }, { 4.4f, 9.2f, 0.7f }, { 12.9f, 7.9f, 0.7f }, { 17.6f, 7.9f, 0.9f }, { -16.8f, 8.2f, 0.8f }, { 3.4f, 8.6f, 0.35f } };
            for (int i = 0; i < heap.GetLength(0); i++) put(Kind.Rubble, heap[i, 0], heap[i, 1], heap[i, 2], heap[i, 2] * 0.55f, 1f);
            put(Kind.Jar, -6.1f, 7.4f, 0.32f, 0.8f, 0.6f); put(Kind.Jar, 3.1f, 7.5f, 0.28f, 0.62f, 0.6f); put(Kind.Jar, 8.3f, 7.6f, 0.34f, 0.85f, 0.6f);
            return l;
        }

        // ================================================================ putting it up

        readonly List<Vector3> bowls = new List<Vector3>(), embers = new List<Vector3>();
        Transform kite;

        void Scenery(Near k, Transform root)
        {
            foreach (var i in Layout(Inside, detail))
            {
                var at = At(i.side, 0f, i.depth); var up = new Vector3(0f, 1f, 0f);
                switch (i.kind)
                {
                    case Kind.Gate: Gate(k, at, StageDraw.Facing * Quaternion.Euler(0f, Inside ? -8f : 0f, 0f), Inside ? BackSize : 1f, Inside); break;
                    case Kind.Bowl:
                        k[pale].Frustum(at, i.r * 0.45f, i.r * 0.5f, 0.04f, 10, 1f, false, Quaternion.identity); k[pale].Frustum(at + up * 0.04f, i.r * 0.5f, i.r, i.h - 0.04f, 12, 1f, false, Quaternion.identity);
                        k[iron].Frustum(at + up * (i.h - 0.05f), i.r * 0.93f, i.r * 0.93f, 0.01f, 12, 1f, true, Quaternion.identity);     // the broth, dark
                        bowls.Add(at + up * i.h);
                        break;
                    case Kind.Post: StageDraw.Block(k[stone], i.side, 0f, i.depth, 0.56f, 0.72f, 0.56f, 1.2f); StageDraw.Block(k[stone], i.side, 0.72f, i.depth, 0.74f, 0.16f, 0.74f, 1.2f); break;
                    case Kind.House: House(k, i); break;
                    case Kind.Well:
                        for (int j = 0; j < 8; j++) { float a = j * Mathf.PI / 4f; k[stone].Box(at + new Vector3(Mathf.Sin(a) * 0.78f, 0.34f, Mathf.Cos(a) * 0.78f), new Vector3(0.68f, 0.68f, 0.28f), Quaternion.Euler(0f, j * 45f, 0f), 1.2f); }
                        k[soot].Frustum(at, 0.72f, 0.72f, 0.40f, 12, 1f, true, Quaternion.identity);
                        for (int s = -1; s <= 1; s += 2) StageDraw.Block(k[wood], i.side + s * 0.86f, 0f, i.depth, 0.13f, i.h, 0.13f, 1f);
                        StageDraw.Block(k[wood], i.side, i.h - 0.10f, i.depth, 2.0f, 0.14f, 0.14f, 1f); StageDraw.Tube(k[wood], new[] { At(i.side + 0.2f, i.h - 0.1f, i.depth), At(i.side + 0.2f, 0.95f, i.depth) }, 0.02f, 0.02f, 4, 1f);
                        k[wood].Frustum(At(i.side + 0.2f, 0.66f, i.depth), 0.15f, 0.19f, 0.30f, 9, 1f, false, Quaternion.identity);
                        break;
                    case Kind.Cart: Cart(k, at); break;
                    case Kind.Beam:
                    {
                        // fallen rafters, black, one across another; an ember here and there still in the wood
                        float y = Hash(i.seed * 2.3f) * 60f - 30f; var q = Quaternion.Euler(0f, 30f + y, 0f);
                        k[wood].Box(at + up * 0.12f, new Vector3(i.r * 2f, 0.2f, 0.2f), q * Quaternion.Euler(0f, 0f, 2f), 1f); k[wood].Box(at + up * 0.30f + StageDraw.Away * 0.1f, new Vector3(i.r * 1.5f, 0.17f, 0.17f), Quaternion.Euler(0f, 30f + y + 52f, 0f) * Quaternion.Euler(0f, 0f, 13f), 1f);
                        for (int j = 0; j < 3; j++) embers.Add(at + q * new Vector3((Hash(i.seed + j * 1.7f) - 0.5f) * i.r * 1.7f, 0.15f, -0.11f));
                        break;
                    }
                    case Kind.Rubble: for (int j = 0; j < 4; j++) Stone(k[j % 2 == 0 ? stone : tile], at + new Vector3((Hash(i.seed + j * 2.1f) - 0.5f) * i.r * 1.6f, 0f, (Hash(i.seed + j * 3.3f) - 0.5f) * i.r), i.r * (0.65f - 0.12f * j), i.h * (1f - 0.18f * j), i.seed + j); break;
                    case Kind.Jar:
                        k[pale].Frustum(at, i.r * 0.6f, i.r, i.h * 0.5f, 10, 1f, false, Quaternion.identity); k[pale].Frustum(at + up * (i.h * 0.5f), i.r, i.r * 0.55f, i.h * 0.38f, 10, 1f, false, Quaternion.identity); k[pale].Frustum(at + up * (i.h * 0.88f), i.r * 0.55f, i.r * 0.64f, i.h * 0.12f, 10, 1f, false, Quaternion.identity);
                        break;
                    case Kind.FrontReeds:
                        if (reeds == null) { var t = Resources.Load<Texture2D>("Farm/grow_tule_3"); reeds = Lit(t != null ? t : CityTex.Frond(), new Color(0.46f, 0.52f, 0.52f), 0.05f); if (t != null) t.wrapMode = TextureWrapMode.Clamp; AlphaCut(reeds, 0.45f); k.flat.Add(reeds); }
                        k[reeds].Card(at, i.h * 1.1f, i.h, StageMesh.YawRight(at, RestCamera), Vector2.zero, Vector2.one);
                        break;
                }
            }
            if (Inside) Kite(root);
        }

        /// <summary>The gate itself: o is the middle of its foot, q its facing (its front looks down local -z). back shows the inner side.</summary>
        void Gate(Near k, Vector3 o, Quaternion q, float s, bool back)
        {
            System.Func<float, float, float, Vector3> P = (x, y, z) => o + q * (new Vector3(x, y, z) * s);
            System.Action<Material, float, float, float, float, float, float> box = (m, x, y, z, w, h, d) => k[m].Box(P(x, y, z), new Vector3(w, h, d) * s, q, 1.5f);
            const float Leaf = 3.05f, Tall = 3.95f, Lift = 0.15f;
            for (int e = -1; e <= 1; e += 2)
            {
                box(stone, e * 3.62f, 0.22f, 0f, 1.35f, 0.44f, 1.35f); k[wood].Frustum(P(e * 3.62f, 0.44f, 0f), 0.44f * s, 0.40f * s, 4.4f * s, 14, 1.6f, false, q);
                // an iron shoe and two iron rings on each post
                k[iron].Frustum(P(e * 3.62f, 0.44f, 0f), 0.50f * s, 0.48f * s, 0.34f * s, 14, 1f, false, q); k[iron].Frustum(P(e * 3.62f, 2.3f, 0f), 0.46f * s, 0.46f * s, 0.12f * s, 14, 1f, false, q);
                // a brace running up to the roof
                k[wood].Box(P(e * 4.3f, 4.25f, 0f), new Vector3(1.5f, 0.2f, 0.26f) * s, q * Quaternion.Euler(0f, 0f, e * 34f), 1f);
                Door(k, P(e * 3.2f, Lift, 0f), q * Quaternion.Euler(0f, Open ? e * -74f : 0f, 0f), -e, s, Leaf + 0.12f, Tall, back);
            }
            box(wood, 0f, 4.42f, 0f, 8.6f, 0.42f, 0.50f); box(wood, 0f, 4.86f, 0f, 9.4f, 0.26f, 0.42f);
            for (int j = 0; j < 7; j++) box(wood, -3.6f + j * 1.2f, 4.64f, -0.34f, 0.22f, 0.22f, 0.5f);
            if (!back && !Open)
            {
                // the bar, in four iron hooks
                box(wood, 0f, 1.75f, -0.42f, 6.5f, 0.46f, 0.34f); for (int j = 0; j < 4; j++) { float x = -2.55f + j * 1.7f; box(iron, x, 1.72f, -0.44f, 0.20f, 0.62f, 0.44f); } box(iron, -3.2f, 1.75f, -0.42f, 0.12f, 0.52f, 0.40f); box(iron, 3.2f, 1.75f, -0.42f, 0.12f, 0.52f, 0.40f);
            }
            else if (Open) k[wood].Box(P(4.7f, 0.2f, -1.0f), new Vector3(3.4f, 0.36f, 0.34f), q * Quaternion.Euler(0f, 62f, 0f), 1.5f);        // the bar, laid aside
            Roof(k, P(0f, 0f, 0f), q, s, -GateHalf, GateHalf, GateHalf, 1.55f, 4.86f, 5.72f, 0.42f);
        }

        /// <summary>One leaf, hinged at o; way is the direction it reaches from its hinge.</summary>
        void Door(Near k, Vector3 o, Quaternion q, int way, float s, float wide, float tall, bool back)
        {
            System.Func<float, float, float, Vector3> P = (x, y, z) => o + q * (new Vector3(x * way, y, z) * s); int planks = 6; float w = wide / planks;
            for (int j = 0; j < planks; j++) k[wood].Box(P((j + 0.5f) * w, tall * 0.5f, 0.012f * (j % 3)), new Vector3(w - 0.025f, tall, 0.2f) * s, q, 1.5f);
            if (back) { for (int j = 0; j < 3; j++) k[wood].Box(P(wide * 0.5f, 0.55f + j * 1.42f, -0.16f), new Vector3(wide - 0.1f, 0.26f, 0.14f) * s, q, 1.5f); return; }
            // rows of iron studs, and a ring to knock with
            int rows = detail == 0 ? 5 : 7;
            for (int r = 0; r < rows; r++) for (int c = 0; c < 5; c++) k[iron].Frustum(P(wide * (c + 0.5f) / 5f, tall * (r + 0.5f) / rows, -0.09f), 0.105f * s, 0.035f * s, 0.10f * s, 7, 1f, true, q * Quaternion.Euler(-90f, 0f, 0f));
            var ring = new Vector3[13]; for (int j = 0; j < 13; j++) { float a = j * Mathf.PI / 6f; ring[j] = P(wide - 0.52f + 0.19f * Mathf.Sin(a), 2.48f - 0.19f * Mathf.Cos(a), -0.24f); }
            StageDraw.Tube(k[iron], ring, 0.035f * s, 0.035f * s, 6, 1f); k[iron].Frustum(P(wide - 0.52f, 2.67f, -0.09f), 0.15f * s, 0.10f * s, 0.12f * s, 10, 1f, true, q * Quaternion.Euler(-90f, 0f, 0f));
        }

        /// <summary>A tiled roof over local x from..to: hollow slopes to both sides of the ridge, corners lifting toward half, a rib over every joint.</summary>
        void Roof(Near k, Vector3 o, Quaternion q, float s, float from, float to, float half, float run, float eave, float ridge, float lift)
        {
            const int Down = 4; int across = Mathf.Max(2, Mathf.RoundToInt((to - from) / 0.9f));
            System.Func<float, float, int, float, Vector3> on = (x, t, e, up) => o + q * (new Vector3(x, eave + (ridge - eave) * Mathf.Pow(1f - t, 1.45f) + lift * Mathf.Pow(Mathf.Min(1f, Mathf.Abs(x) / half), 3f) * (0.35f + 0.65f * t) + up, e * run * t) * s);
            for (int e = -1; e <= 1; e += 2)
            {
                for (int i = 0; i < across; i++)
                    for (int j = 0; j < Down; j++)
                    {
                        float x0 = Mathf.Lerp(from, to, i / (float)across), x1 = Mathf.Lerp(from, to, (i + 1) / (float)across), t0 = j / (float)Down, t1 = (j + 1) / (float)Down; if (e > 0) { float z = x0; x0 = x1; x1 = z; }
                        Vector3 a = on(x0, t1, e, 0f), b = on(x0, t0, e, 0f), c = on(x1, t0, e, 0f), d = on(x1, t1, e, 0f); Vector2 ua = new Vector2(x0, t1), ub = new Vector2(x0, t0), uc = new Vector2(x1, t0), ud = new Vector2(x1, t1);
                        k[tile].Quad(a, b, c, d, ua, ub, uc, ud); var u = new Vector3(0f, -0.09f * s, 0f); k[wood].Quad(d + u, c + u, b + u, a + u, ud, uc, ub, ua);
                        if (j == Down - 1) k[tile].Quad(a + u, a, d, d + u, ua, ub, uc, ud);
                    }
                if (e > 0 && detail == 0) continue;
                int ribs = Mathf.RoundToInt((to - from) / (detail == 0 ? 0.42f : 0.30f));
                for (int i = 0; i <= ribs; i++)
                {
                    float x = Mathf.Lerp(from + 0.06f, to - 0.06f, i / (float)ribs); var p = new Vector3[Down + 1]; for (int j = 0; j <= Down; j++) p[j] = on(x, j == Down ? 1.02f : j / (float)Down, e, 0.02f);
                    StageDraw.Tube(k[tile], p, 0.075f * s, 0.085f * s, 5, 1f);
                }
            }
            // the ridge, its ends turned up when the roof is whole
            var r = new Vector3[9]; for (int j = 0; j < 9; j++) { float x = Mathf.Lerp(from, to, j / 8f), f = Mathf.Abs(x) / half; r[j] = on(x, 0f, 1, 0.10f + (f > 0.9f ? 0.16f : 0f)); }
            StageDraw.Tube(k[tile], r, 0.17f * s, 0.17f * s, 7, 1f);
        }

        /// <summary>A low town house after the fire: sooty walls, a doorway with no door, half its roof down to the black rafters.</summary>
        void House(Near k, Item i)
        {
            float yaw = (Hash(i.seed * 1.9f) - 0.5f) * 10f, w = i.r * 2f, h = i.h, d = i.d, door = (Hash(i.seed * 2.7f) - 0.5f) * (w - 2.6f), high = 1.95f; var q = Quaternion.Euler(0f, 30f + yaw, 0f); var o = At(i.side, 0f, i.depth);
            System.Func<float, float, float, Vector3> P = (x, y, z) => o + q * new Vector3(x, y, z); float front = -d * 0.5f;
            System.Action<Material, float, float, float, float, float, float> box = (m, x, y, z, ww, hh, dd) => k[m].Box(P(x, y, z), new Vector3(ww, hh, dd), q, 2.2f);
            // the front in pieces round its openings, the other three walls whole
            float l0 = -w * 0.5f, l1 = door - 0.55f, r0 = door + 0.55f, r1 = w * 0.5f; bool leftWide = l1 - l0 > r1 - r0; float a0 = leftWide ? l0 : r0, a1 = leftWide ? l1 : r1, win = (a0 + a1) * 0.5f, ww0 = Mathf.Min(0.95f, (a1 - a0) * 0.5f);
            box(plaster, leftWide ? (r0 + r1) * 0.5f : (l0 + l1) * 0.5f, h * 0.5f, front, leftWide ? r1 - r0 : l1 - l0, h, 0.22f); box(plaster, door, (h + high) * 0.5f, front, 1.1f, h - high, 0.22f);
            box(plaster, (a0 + win - ww0 * 0.5f) * 0.5f, h * 0.5f, front, win - ww0 * 0.5f - a0, h, 0.22f); box(plaster, (a1 + win + ww0 * 0.5f) * 0.5f, h * 0.5f, front, a1 - win - ww0 * 0.5f, h, 0.22f); box(plaster, win, 0.52f, front, ww0, 1.04f, 0.22f); box(plaster, win, (h + 1.72f) * 0.5f, front, ww0, h - 1.72f, 0.22f);
            for (int e = -1; e <= 1; e += 2) box(plaster, e * (w * 0.5f - 0.11f), h * 0.5f, 0f, 0.22f, h, d); box(plaster, 0f, h * 0.5f, d * 0.5f, w, h, 0.22f);
            box(soot, 0f, h * 0.49f, front + 0.45f, w - 0.5f, h * 0.98f, 0.05f);              // it is dark in there
            // black frames; a few bars left in the window
            box(wood, door - 0.58f, high * 0.5f, front - 0.06f, 0.14f, high, 0.2f); box(wood, door + 0.58f, high * 0.5f, front - 0.06f, 0.14f, high, 0.2f); box(wood, door, high + 0.06f, front - 0.06f, 1.4f, 0.15f, 0.22f); box(wood, win, 1.76f, front - 0.05f, ww0 + 0.2f, 0.1f, 0.18f); box(wood, win, 1.0f, front - 0.05f, ww0 + 0.2f, 0.1f, 0.18f);
            for (int j = 0; j < 4; j++) if (Hash(i.seed * 3.1f + j) > 0.35f) box(wood, win - ww0 * 0.5f + (j + 0.5f) * ww0 / 4f, 1.38f, front, 0.05f, 0.72f, 0.05f);
            box(stone, 0f, 0.12f, front - 0.1f, w + 0.2f, 0.24f, 0.3f);
            // the roof: some of it still tiled, the rest burned through
            float half = w * 0.5f + 0.35f, run = d * 0.5f + 0.55f, ridge = h + 1.25f, cut = Mathf.Lerp(-half * 0.25f, half * 0.55f, Hash(i.seed * 4.3f)); bool whole = i.seed % 4 == 1, flip = i.seed % 2 == 0;
            if (whole) Roof(k, o, q, 1f, -half, half, half, run, h, ridge, 0.2f); else Roof(k, o, q, 1f, flip ? -cut : -half, flip ? half : cut, half, run, h, ridge, 0.2f);
            for (int e = -1; e <= 1; e += 2)
            {
                // gable, in two thirds of its height, and rafters over the open part
                k[plaster].Quad(P(e * (w * 0.5f - 0.02f), h, -d * 0.5f), P(e * (w * 0.5f - 0.02f), ridge - 0.25f, 0f), P(e * (w * 0.5f - 0.02f), h, d * 0.5f), P(e * (w * 0.5f - 0.02f), h, d * 0.5f), Vector2.zero, new Vector2(0.8f, 0.5f), new Vector2(1.6f, 0f), new Vector2(1.6f, 0f));
                k[plaster].Quad(P(e * (w * 0.5f - 0.02f), h, d * 0.5f), P(e * (w * 0.5f - 0.02f), ridge - 0.25f, 0f), P(e * (w * 0.5f - 0.02f), h, -d * 0.5f), P(e * (w * 0.5f - 0.02f), h, -d * 0.5f), Vector2.zero, new Vector2(0.8f, 0.5f), new Vector2(1.6f, 0f), new Vector2(1.6f, 0f));
                if (whole) continue;
                float slope = Mathf.Atan2(ridge - h, run) * Mathf.Rad2Deg, len = Mathf.Sqrt(run * run + (ridge - h) * (ridge - h));
                for (float x = -half + 0.2f; x < half; x += 0.62f)
                {
                    if (flip ? x > -cut : x < cut) continue; float left = Hash(i.seed * 5.7f + x * 3f + e); if (left < 0.22f) continue; float part = left < 0.5f ? 0.55f : 1f;     // some broken short
                    k[wood].Box(P(x, Mathf.Lerp(ridge, h, 0.5f * part) - 0.10f, e * run * 0.5f * part), new Vector3(0.13f, 0.13f, len * part), q * Quaternion.Euler(e * slope, 0f, 0f), 1f);
                    if (e < 0 && Hash(x * 7f + i.seed) > 0.72f) embers.Add(P(x, Mathf.Lerp(ridge, h, part * 0.9f), e * run * part * 0.92f));
                }
            }
            if (!whole) k[wood].Box(P(0f, ridge - 0.14f, 0f), new Vector3(w, 0.17f, 0.17f), q, 1f);
        }

        void Cart(Near k, Vector3 o)
        {
            // tipped forward on its shafts, as somebody left it
            var q = Quaternion.Euler(0f, 30f + 24f, 0f) * Quaternion.Euler(0f, 0f, -11f); System.Func<float, float, float, Vector3> P = (x, y, z) => o + new Vector3(0f, 0.62f, 0f) + q * new Vector3(x, y, z);
            for (int j = 0; j < 4; j++) k[wood].Box(P(-0.1f, 0.10f, -0.42f + j * 0.28f), new Vector3(1.9f, 0.06f, 0.25f), q, 1f);
            for (int e = -1; e <= 1; e += 2)
            {
                k[wood].Box(P(0.35f, 0.03f, e * 0.50f), new Vector3(3.3f, 0.10f, 0.10f), q, 1f); k[wood].Box(P(-0.1f, 0.30f, e * 0.54f), new Vector3(1.9f, 0.07f, 0.06f), q, 1f); for (int j = 0; j < 3; j++) k[wood].Box(P(-0.95f + j * 0.85f, 0.2f, e * 0.54f), new Vector3(0.07f, 0.28f, 0.07f), q, 1f);
                var ring = new Vector3[17]; for (int j = 0; j < 17; j++) { float a = j * Mathf.PI / 8f; ring[j] = P(0.58f * Mathf.Sin(a) - 0.1f, 0.58f * Mathf.Cos(a), e * 0.72f); }
                StageDraw.Tube(k[wood], ring, 0.055f, 0.055f, 6, 1f); for (int j = 0; j < 4; j++) k[wood].Box(P(-0.1f, 0f, e * 0.72f), new Vector3(0.05f, 1.12f, 0.05f), q * Quaternion.Euler(0f, 0f, j * 45f), 1f);
            }
        }

        /// <summary>A child's paper kite, caught by its string on a burned beam that sticks out over the street.</summary>
        void Kite(Transform root)
        {
            var b = new StageMesh.Builder(); var mid = new Vector2(0.5f, 0.5f); Color red = Standing(new Color(0.82f, 0.22f, 0.17f)), cream = Standing(new Color(0.94f, 0.86f, 0.70f)), dark = Standing(new Color(0.22f, 0.18f, 0.16f)); var r = StageDraw.Right; var up = new Vector3(0f, 1f, 0f);
            // hung from its top corner; four panels, two and two, the sticks, a tail with three paper bows
            Vector3 top = Vector3.zero, low = up * -1.25f, l = r * -0.46f - up * 0.42f, e = r * 0.46f - up * 0.42f, c = up * -0.42f, f = StageDraw.Away * -0.02f;
            b.ColoredQuad(l, top, c, c, red, red, red, red, mid); b.ColoredQuad(c, top, e, e, cream, cream, cream, cream, mid); b.ColoredQuad(low, l, c, c, cream, cream, cream, cream, mid); b.ColoredQuad(low, c, e, e, red, red, red, red, mid);
            var w = r * 0.012f; b.ColoredQuad(low - w + f, top - w + f, top + w + f, low + w + f, dark, dark, dark, dark, mid); w = up * 0.012f; b.ColoredQuad(l - w + f, l + w + f, e + w + f, e - w + f, dark, dark, dark, dark, mid);
            Vector3 p = low; for (int j = 0; j < 8; j++) { var n = low + r * (0.11f * Mathf.Sin(j * 1.1f)) - up * (0.13f * (j + 1)); w = r * 0.012f; b.ColoredQuad(n - w, p - w, p + w, n + w, dark, dark, dark, dark, mid); if (j % 3 == 1) { var a = j % 2 == 0 ? red : cream; b.ColoredQuad(n - r * 0.12f - up * 0.05f, n - r * 0.12f + up * 0.05f, n, n, a, a, a, a, mid); b.ColoredQuad(n, n, n + r * 0.12f + up * 0.05f, n + r * 0.12f - up * 0.05f, a, a, a, a, mid); } p = n; }
            var go = Piece("Kite", b.ToMesh("Kite"), Unlit(null, Color.white, 2463), root, false); kite = go.transform; kite.localPosition = KiteAt;
        }
        static Vector3 KiteAt { get { return At(4.5f, 2.72f, 8.1f); } }

        // ---------------------------------------------------------------- shapes in the mist

        void FarTrees(Transform root)
        {
            var b = new StageMesh.Builder(); var shade = Color.Lerp(FogColor, Standing(new Color(0.30f, 0.36f, 0.36f)), look.mood == StageMood.Mist ? 0.55f : 0.8f);
            // side, depth, height, which: a willow or an old pine, on small banks nobody can see
            float[,] t = { { 21f, 33f, 6.6f, 1f }, { -25f, 31f, 6.4f, 0f }, { 12.5f, 26f, 6.0f, 0f }, { -14f, 25f, 5.9f, 1f }, { 18.6f, 20f, 6.6f, 0f }, { -20f, 18.5f, 6.4f, 0f }, { 9.4f, 16.5f, 5.6f, 1f }, { -11.6f, 15.5f, 5.6f, 0f } };
            for (int i = 0; i < t.GetLength(0); i++)
            {
                float d = t[i, 1], h = t[i, 2] + 0.6f; var c = shade; c.a = Mathf.Lerp(0.62f, 0.26f, Mathf.Clamp01((d - 15f) / 18f)); bool pine = t[i, 3] > 0.5f, flip = i % 2 == 0; Vector2 u0 = pine ? InkArt.OldPine0 : InkArt.Willow0, u1 = pine ? InkArt.OldPine1 : InkArt.Willow1;
                StageDraw.Panel(b, t[i, 0], Level - 0.1f, d, h * 0.62f, h, new Vector2(flip ? u1.x : u0.x, 0f), new Vector2(flip ? u0.x : u1.x, 1f), c);
            }
            Piece("MistTrees", b.ToMesh("MistTrees"), Unlit(InkArt.Trees(), Color.white, 2462), root, false);
        }

        // ---------------------------------------------------------------- painted on the ground

        void Painted(Transform root)
        {
            var b = new StageMesh.Builder(); var mid = new Vector2(0.5f, 0.5f);
            StageDraw.Lie(b, 1f, 0.011f, 0.2f, 32f, 14f, Night ? new Color(0.72f, 0.80f, 0.94f, 0.13f) : new Color(1f, 0.90f, 0.72f, 0.10f));
            for (int i = 0; i < (detail == 0 ? 8 : 18); i++) { float w = Roll(1.8f, 4.8f); StageDraw.Lie(b, Roll(-14f, 17f), 0.012f, Roll(-5.4f, 5.6f), w, w * Roll(0.3f, 0.5f), i % 3 == 0 ? new Color(0.70f, 0.72f, 0.78f, 0.14f) : new Color(0.03f, 0.03f, 0.05f, Inside ? 0.36f : 0.22f)); }
            if (Inside)
            {
                // drifts of ash, and the faint red of what still smoulders
                for (int i = 0; i < 12; i++) { float w = Roll(1.4f, 3.4f); StageDraw.Lie(b, Roll(-14f, 17f), 0.013f, Roll(5.4f, 8.6f), w, w * 0.4f, Standing(new Color(0.60f, 0.58f, 0.58f), 0.42f)); }
                foreach (var i in Layout(true, detail)) if (i.kind == Kind.Beam) StageDraw.Lie(b, i.side, 0.015f, i.depth - 0.35f, i.r * 1.9f, 1.3f, new Color(1f, 0.28f, 0.10f, 0.20f));
            }
            else if (Open)
                for (int i = 0; i < 4; i++) StageDraw.Lie(b, GateSide + i * 0.35f, 0.014f, GateDepth - 0.5f - i * 2.9f, 7.4f + i * 1.7f, 5f, new Color(1f, 0.76f, 0.42f, 0.36f - 0.07f * i));      // morning comes through
            else
            {
                // light under the gate: a bright crack, and its spill over the stones and the bowls
                var hot = new Color(1f, 0.80f, 0.46f, 1f); b.ColoredQuad(At(GateSide - 3.15f, 0.012f, GateDepth - 0.09f), At(GateSide - 3.15f, 0.15f, GateDepth - 0.05f), At(GateSide + 3.15f, 0.15f, GateDepth - 0.05f), At(GateSide + 3.15f, 0.012f, GateDepth - 0.09f), hot, hot, hot, hot, mid);
                b.ColoredQuad(At(GateSide - 3.0f, 0.014f, GateDepth - 0.75f), At(GateSide - 3.15f, 0.014f, GateDepth - 0.08f), At(GateSide + 3.15f, 0.014f, GateDepth - 0.08f), At(GateSide + 3.0f, 0.014f, GateDepth - 0.75f), new Color(1f, 0.62f, 0.26f, 0.30f), hot, hot, new Color(1f, 0.62f, 0.26f, 0.30f), mid);
                StageDraw.Lie(b, GateSide, 0.015f, GateDepth - 0.9f, 9.6f, 3.4f, new Color(1f, 0.60f, 0.26f, 0.62f)); StageDraw.Lie(b, GateSide, 0.016f, GateDepth - 2.4f, 8.6f, 5.4f, new Color(1f, 0.62f, 0.30f, 0.26f));
            }
            Piece("GroundTones", b.ToMesh("GroundTones"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);
        }

        void Lights(Transform root)
        {
            if (Open) return;
            float[,] put = Inside ? new[,] { { -8.4f, 0.7f, 6.9f }, { 5.6f, 0.7f, 7f } } : new[,] { { GateSide - 1.7f, 0.35f, GateDepth - 0.9f }, { GateSide + 1.7f, 0.35f, GateDepth - 0.9f } };
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject(Inside ? "EmberLight" : "LightUnderTheGate"); go.transform.SetParent(root, false); go.transform.localPosition = At(put[i, 0], put[i, 1], put[i, 2]);
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = Inside ? new Color(1f, 0.34f, 0.16f) : new Color(1f, 0.66f, 0.34f); l.range = Inside ? 4.5f : 5.5f; l.intensity = Inside ? 0.8f : 1.5f;
            }
        }

        // ================================================================ what moves

        Drift[] banks; StageMesh.QuadBatch bankB, steamB, emberB;

        void Effects(Transform root)
        {
            MakeMotes(root, detail == 0 ? (Inside ? 20 : 8) : Inside ? 46 : 16, SoftDotTexture());
            bool thick = look.mood == StageMood.Mist; var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank");
            banks = new Drift[(detail == 0 ? 6 : 13) - (thick ? 0 : 3)];
            for (int i = 0; i < banks.Length; i++) { bool near = i % 4 == 3 && thick; float d = near ? Roll(7.6f, 8.6f) : Roll(11f, 27f); banks[i] = new Drift { p = new Vector3(Roll(-26f, 28f), Inside ? Roll(-0.4f, 1.6f) : near ? -0.45f : Roll(-1.3f, 1.4f), d), speed = Roll(0.14f, 0.36f), phase = near ? 0.4f : 1f, size = Roll(10f, 18f) }; }
            System.Array.Sort(banks, (a, b) => b.p.z.CompareTo(a.p.z));
            bankB = Batch("MistBanks", banks.Length, Unlit(t != null ? t : SoftDotTexture(), t != null ? new Color(1.5f, 1.5f, 1.5f, 1f) : Color.white, 2984), root);
            if (bowls.Count > 0 && !Open) steamB = Batch("Steam", bowls.Count * 2, Unlit(SoftDotTexture(), Color.white, 2990), root);
            if (Inside && embers.Count > 0) emberB = Batch("Embers", embers.Count + 6, Unlit(SoftDotTexture(), Color.white, 2991), root);
            Tick(0f, 0f, null);
        }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            if (water != null) water.mainTextureOffset = new Vector2(Mathf.Repeat(-time * 0.006f, 1f), Mathf.Repeat(time * 0.004f, 1f));
            if (bankB != null)
            {
                float most = look.mood == StageMood.Mist ? 0.62f : look.mood == StageMood.Smoke ? 0.34f : 0.26f; var c = Color.Lerp(FogColor, Color.white, Inside ? 0f : Night ? 0.16f : 0.30f);
                for (int i = 0; i < banks.Length; i++)
                {
                    var f = banks[i]; float s = -34f + Mathf.Repeat(f.p.x + 34f + time * f.speed * (0.6f + 0.4f * Gust), 70f); var at = At(s, f.p.y, f.p.z); c.a = most * f.phase * Mathf.Clamp01((s + 34f) / 10f) * Mathf.Clamp01((36f - s) / 10f);
                    bankB.Set(i, at, f.size, f.size * 0.20f, StageMesh.YawRight(at, eye), c);
                }
                bankB.Apply();
            }
            if (steamB != null)
            {
                for (int i = 0; i < bowls.Count * 2; i++)
                {
                    // one thread after another, thin, leaning together
                    int n = i / 2; float life = Mathf.Repeat(time * 0.22f + Hash(n * 1.7f) + 0.5f * (i % 2), 1f), z = 0.16f + 0.34f * life; var at = bowls[n] + StageDraw.Right * (0.10f * Mathf.Sin(time * 0.7f + n * 0.4f + life * 3f) * life + 0.25f * GustLean * life) + new Vector3(0f, life * 0.95f - 0.05f, 0f);
                    steamB.Set(i, at, z, z * 1.7f, StageMesh.YawRight(at, eye), new Color(0.98f, 0.94f, 0.88f, 0.30f * Mathf.Sin(Mathf.Clamp01(life * 1.05f) * Mathf.PI)));
                }
                steamB.Apply();
            }
            if (emberB != null)
            {
                int n = embers.Count;
                for (int i = 0; i < n; i++) { float a = 0.5f + 0.5f * Mathf.Sin(time * (0.7f + 0.5f * Hash(i)) + i * 1.9f), z = 0.16f + 0.14f * Hash(i * 2.3f); emberB.Set(i, embers[i] - new Vector3(0f, z * 0.5f, 0f), z, z, StageMesh.YawRight(embers[i], eye), new Color(1f, 0.30f + 0.18f * a, 0.12f, 0.35f + 0.6f * a)); }
                for (int i = 0; i < 6; i++)
                {
                    // now and then a spark goes up
                    float cyc = time * 0.13f + i * 0.37f, life = cyc - Mathf.Floor(cyc); var from = embers[(int)(Hash(Mathf.Floor(cyc) * 3.1f + i) * 0.999f * n)]; var at = from + new Vector3(0f, life * 2.4f, 0f) + StageDraw.Right * (0.5f * life + 0.2f * Mathf.Sin(time * 1.6f + i)); float z = 0.075f * (1f - 0.5f * life);
                    emberB.Set(n + i, at, z, z, StageMesh.YawRight(at, eye), new Color(1f, 0.44f, 0.16f, Mathf.Clamp01(life * 8f) * (1f - life)));
                }
                emberB.Apply();
            }
            if (kite != null) kite.localRotation = Quaternion.AngleAxis((11f + 5f * Mathf.Sin(time * 0.9f) + 2f * Mathf.Sin(time * 2.3f)) * Mathf.Min(1.8f, Gust), StageDraw.Away) * Quaternion.Euler(0f, 8f * Mathf.Sin(time * 0.6f), 0f);
        }

        protected override void Disposed() { bankB = steamB = emberB = null; water = null; kite = null; }
    }
}
