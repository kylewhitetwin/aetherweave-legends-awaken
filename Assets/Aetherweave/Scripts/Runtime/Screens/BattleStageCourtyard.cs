using UnityEngine;

namespace Aetherweave
{
    /// <summary>The HD-2D battle stage "temple courtyard" (warm morning), built entirely in code as a diorama for ONE
    /// fixed camera (StagePlace has its numbers; this place was drawn when it stood at 17 m, see RestCam). Layers, near to far:
    /// a dark backlit foreground frame (a brazier and fronds in the bottom-left corner), the stone battle floor with its sun medallion, the
    /// courtyard wall, braziers and banners, the great stepped temple on the right, the lake with the city of
    /// Tonatitlan, then mountain ridges, a smoking volcano and the morning sky. Static scenery is merged into one mesh per material to keep draw calls low.
    /// The camera's far clip must reach about 600 m to see the sky card. By day it is the owner's warm morning; the same
    /// courtyard also stands at dusk, by night, in smoke and in the siege (Atmosphere).</summary>
    public class CourtyardStage : StagePlace
    {
        /// <summary>The painted dawn pano in the texture pack is a dark blue night-like sky, which reads wrong for a warm
        /// morning; while this is false the sky is a vertex-coloured gradient instead.</summary>
        static readonly bool UsePaintedSky = false;

        /// <summary>Where the camera rests; used to face static cut-outs toward it and when Tick gets no camera.</summary>
        static readonly Vector3 RestCam = new Vector3(-8.0f, 6.9f, -13.1f);   // the owner's view (tilt 19, turn 30, lens 30, distance 17) sits LEFT of centre, looking right

        StageMesh.QuadBatch smoke;
        StageChoice look;
        /// <summary>Dims the unlit sky and mountains to the hour (white by day).</summary>
        Color skyTint = Color.white;
        float fireStrength = 1f;

        /// <summary>Volcano crater (smoke source) and its smoke puffs.</summary>
        static readonly Vector3 Crater = new Vector3(-80f, 21.5f, 220f);
        const int SmokePuffs = 14;

        // ================================================================ build

        /// <summary>Builds everything under root (scenery, the sun light, braziers, motes, smoke).
        /// quality: 0 low, 1 medium, 2 high.</summary>
        public static CourtyardStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new CourtyardStage { look = look };
            s.Atmosphere(root, quality);
            s.TakeSavedLight(look);
            var kit = new Kit(s);
            s.Floor(kit, root);
            s.Courtyard(kit, root, quality);
            s.Temple(kit);
            s.Foreground(root);
            s.AddSavedProps(kit, root, StageKind.Courtyard, quality);
            kit.Emit(s, "CourtyardNear", root);
            s.City(root);
            s.Backdrop(root);
            s.Effects(root, quality);
            return s;
        }

        /// <summary>Sun, grade, fog, ambient and clear colour. The owner's warm morning is the base; the other hours and the
        /// smoke of Ehecatepec and the siege change it.</summary>
        void Atmosphere(Transform root, int quality)
        {
            Grade = new RenderKit.Grade
            {
                exposure = 0.1f, contrast = 12f, saturation = 10f, temperature = 12f, tint = 2f,
                bloom = 0.7f, bloomThreshold = 0.95f, vignette = 0.26f,
                filter = new Color(1f, 0.97f, 0.92f),
                splitShadows = new Color(0.43f, 0.46f, 0.60f),
                splitHighlights = new Color(0.66f, 0.56f, 0.42f),
                splitBalance = -10f
            };
            FogColor = new Color(0.93f, 0.79f, 0.64f);
            FogStart = 55f; FogEnd = 340f;
            AmbientSky = new Color(0.66f, 0.70f, 0.80f);
            AmbientEquator = new Color(0.80f, 0.67f, 0.52f);
            AmbientGround = new Color(0.42f, 0.34f, 0.26f);
            ClearColor = new Color(0.96f, 0.82f, 0.66f);
            var sun = new Color(1f, 0.83f, 0.62f);
            float power = 1.25f, tilt = 24f, turn = 62f;   // low, from the left and in front of the stage

            if (look.hour == StageHour.Dusk)
            {
                sun = new Color(1f, 0.60f, 0.36f); power = 1.1f; tilt = 16f;
                AmbientSky = new Color(0.50f, 0.46f, 0.62f); AmbientEquator = new Color(0.66f, 0.47f, 0.42f); AmbientGround = new Color(0.32f, 0.24f, 0.22f);
                FogColor = new Color(0.80f, 0.52f, 0.42f); FogStart = 45f; FogEnd = 260f;
                Grade.exposure = 0.02f; Grade.temperature = 16f; Grade.vignette = 0.3f;
                skyTint = new Color(0.95f, 0.72f, 0.66f); fireStrength = 1.5f;
            }
            else if (look.hour == StageHour.Night)
            {
                sun = new Color(0.56f, 0.68f, 1f); power = 0.55f; tilt = 38f;   // the moon
                AmbientSky = new Color(0.25f, 0.31f, 0.50f); AmbientEquator = new Color(0.25f, 0.27f, 0.42f); AmbientGround = new Color(0.15f, 0.15f, 0.22f);
                FogColor = new Color(0.13f, 0.17f, 0.30f); FogStart = 38f; FogEnd = 220f;
                Grade.temperature = -6f; Grade.saturation = 4f; Grade.vignette = 0.34f; Grade.filter = new Color(0.94f, 0.97f, 1f);
                skyTint = new Color(0.20f, 0.25f, 0.44f); fireStrength = 2f;
            }
            if (look.mood == StageMood.Mist)
            {
                FogStart = 24f; FogEnd = 120f; Grade.saturation -= 6f; power *= 0.8f;
            }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War)
            {
                // smoke hangs over the city behind; in the siege it glows from below and ash comes down
                bool war = look.mood == StageMood.War, night = look.hour == StageHour.Night;
                FogColor = Color.Lerp(FogColor, war ? new Color(0.62f, 0.33f, 0.22f) : new Color(0.50f, 0.44f, 0.41f), night ? 0.4f : 0.75f);
                FogStart = 26f; FogEnd = war ? 90f : 100f;
                power *= 0.85f; fireStrength = Mathf.Max(fireStrength, 1.4f);
                AmbientSky = Color.Lerp(AmbientSky, FogColor, 0.35f);
                skyTint = skyTint * (war ? new Color(0.78f, 0.58f, 0.50f) : new Color(0.72f, 0.70f, 0.70f));
                Grade.saturation -= war ? 2f : 8f; Grade.contrast += 3f;
                moteTint = war ? new Color(1f, 0.52f, 0.24f) : new Color(0.62f, 0.58f, 0.55f); moteFall = true;
            }
            else if (look.hour == StageHour.Night) moteTint = new Color(0.62f, 0.78f, 1f);
            if (look.hour != StageHour.Day || look.mood != StageMood.Clear) ClearColor = FogColor;
            MakeSun(root, quality, sun, power, tilt, turn);
        }

        // ---------------------------------------------------------------- materials

        /// <summary>The stage's materials and one mesh builder per material for the near scenery.</summary>
        class Kit : Near
        {
            public readonly Material paving, dark, plaster, fret, block, roof, gold, wood, cloth, fire;

            public Kit(CourtyardStage s)
            {
                // the paving and the temple blocks read too orange under the warm grade: a cool grey tint takes the
                // saturation down (the paving more than the temple, so the temple still stands apart)
                paving = s.Mat("stone_paving", new Color(0.70f, 0.67f, 0.63f), new Color(0.84f, 0.85f, 0.92f), 0.12f, 0f, 1f);
                dark = s.Mat("temple_stone_dark", new Color(0.40f, 0.36f, 0.33f), Color.white, 0.1f, 0f, 1f);
                plaster = s.Mat("plaster_wall", new Color(0.93f, 0.89f, 0.80f), Color.white, 0.08f, 0f, 0.6f);
                fret = s.Mat("fret_trim", new Color(0.55f, 0.42f, 0.30f), Color.white, 0.15f, 0f, 1f);
                block = s.Mat("stone_block_wall", new Color(0.69f, 0.63f, 0.56f), new Color(0.93f, 0.92f, 0.96f), 0.1f, 0f, 1f);
                roof = s.Mat("roof_red", new Color(0.66f, 0.20f, 0.14f), Color.white, 0.15f, 0f, 0.8f);
                gold = s.Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), Color.white, 0.55f, 0.8f, 0.6f);
                wood = s.Mat("wood_planks", new Color(0.45f, 0.30f, 0.20f), Color.white, 0.1f, 0f, 0.6f);
                cloth = s.Mat("banner_fabric_red", new Color(0.70f, 0.13f, 0.10f), Color.white, 0.05f, 0f, 0.6f);
                // the glowing ember bed in each bowl: glows under URP (bloom catches it); plain warm orange otherwise
                fire = s.Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f);
                RenderKit.Emit(fire, new Color(3.2f, 1.45f, 0.35f));
            }
        }

        // ---------------------------------------------------------------- layer 2: the battle floor

        void Floor(Kit k, Transform root)
        {
            // paving slab from z -20 to z 11 and x -80 to 40 (the turned camera looks out to the left), UVs in
            // world metres (1.5 m a tile, for the close camera)
            const float X0 = -80f, X1 = 40f, W = X1 - X0, CX = (X0 + X1) * 0.5f;
            k[k.paving].Box(new Vector3(CX, -0.5f, -4.5f), new Vector3(W, 1f, 31f), Quaternion.identity, 1.5f);
            // two low steps up to the raised terrace
            k[k.dark].Box(new Vector3(CX, 0.15f, 11.7f), new Vector3(W, 0.3f, 1.4f), Quaternion.identity, 2f);
            k[k.dark].Box(new Vector3(CX, 0.3f, 12.4f), new Vector3(W, 0.6f, 1.4f), Quaternion.identity, 2f);
            // the terrace the wall and the temple stand on (top at y 0.6), and its lip over the lake
            k[k.paving].Box(new Vector3(CX, -0.2f, 15f), new Vector3(W, 1.6f, 5f), Quaternion.identity, 1.5f);
            k[k.dark].Box(new Vector3(29.5f, 0.85f, 17.2f), new Vector3(21f, 0.5f, 0.6f), Quaternion.identity, 2f);
            k[k.dark].Box(new Vector3(CX, -0.2f, 17.5f), new Vector3(W, 1.6f, 0.4f), Quaternion.identity, 2f);

            // the sun medallion set into the floor at the centre
            var medTex = CityTex.Load("plaza_medallion");
            if (medTex != null)
            {
                var m = Lit(medTex, Color.white, 0.25f, 0.15f);
                RenderKit.Bump(m, CityTex.LoadNormal("plaza_medallion"), 1f);
                AlphaCut(m, 0.4f);
                var go = Piece("Medallion", StageMesh.Ground(6f, 6f), m, root, false);
                go.transform.localPosition = new Vector3(0f, 0.012f, 0.6f);
            }
        }

        // ---------------------------------------------------------------- layer 3a: wall, braziers, banners

        void Courtyard(Kit k, Transform root, int quality)
        {
            const float T = 0.6f;   // terrace top
            // low courtyard wall on the left behind the heroes: plaster, fret band cap, stone coping, pilasters
            // (x -56 .. -6.5: the turned camera sees the wall out to about x -40 at its left edge)
            k[k.plaster].Box(new Vector3(-31.25f, T + 1.25f, 13.6f), new Vector3(49.5f, 2.5f, 0.8f), Quaternion.identity, 3f);
            k[k.fret].Box(new Vector3(-31.25f, T + 2.75f, 13.6f), new Vector3(49.6f, 0.5f, 0.95f), Quaternion.identity, 1f, false, true);
            k[k.dark].Box(new Vector3(-31.25f, T + 3.1f, 13.6f), new Vector3(50f, 0.2f, 1.1f), Quaternion.identity, 2f);
            k[k.dark].Box(new Vector3(-31.25f, T + 0.2f, 13.5f), new Vector3(49.8f, 0.4f, 1f), Quaternion.identity, 2f);
            for (float x = -51.5f; x <= -7f; x += 5.5f)
                k[k.dark].Box(new Vector3(x, T + 1.6f, 13.3f), new Vector3(0.8f, 3.2f, 0.6f), Quaternion.identity, 2f);

            // braziers on stone stands along z 10
            float[] bx = { -12f, -5f, 2f, 12f };
            for (int i = 0; i < bx.Length; i++)
                Brazier(k, root, new Vector3(bx[i], 0f, 10f), 1f, k.dark, k.gold, k.fire, 1f, quality >= 2, i * 1.7f, fireStrength);

            // banner poles with hanging red cloth on the terrace
            Banner(k, root, new Vector3(-15f, T, 12.5f), 5f, -1f, k.dark, k.gold, k.wood, k.cloth, 0.3f);
            Banner(k, root, new Vector3(-8.5f, T, 12.5f), 5f, 1f, k.dark, k.gold, k.wood, k.cloth, 1.9f);
            Banner(k, root, new Vector3(15f, T, 12.5f), 5f, 1f, k.dark, k.gold, k.wood, k.cloth, 3.1f);

            // gold feather banners flanking the temple stair
            FeatherBanner(k, new Vector3(2.4f, T, 13.6f));
            FeatherBanner(k, new Vector3(9.6f, T, 13.6f));
        }

        /// <summary>A thin pole topped with a fan of gold and red feathers.</summary>
        void FeatherBanner(Kit k, Vector3 at)
        {
            k[k.dark].Box(at + new Vector3(0f, 0.25f, 0f), new Vector3(0.6f, 0.5f, 0.6f), Quaternion.identity, 1.5f);
            k[k.gold].Frustum(at + new Vector3(0f, 0.5f, 0f), 0.08f, 0.06f, 3.5f, 6, 1f, false, Quaternion.identity);
            var top = at + new Vector3(0f, 4f, 0f);
            for (int i = 0; i < 9; i++)
            {
                float a = -60f + i * 15f;
                var rot = Quaternion.Euler(0f, 0f, -a);
                var mat = i % 2 == 0 ? k.gold : k.roof;
                k[mat].Box(top + rot * new Vector3(0f, 0.75f, 0f), new Vector3(0.24f, 1.5f, 0.03f), rot, 1f);
            }
            k[k.gold].Frustum(top - new Vector3(0f, 0.15f, 0f), 0.22f, 0.22f, 0.3f, 10, 1f, true, Quaternion.identity);
        }

        // ---------------------------------------------------------------- layer 3b: the great temple

        void Temple(Kit k)
        {
            const float T = 0.6f, TierH = 1.5f;
            var c = new Vector3(6f, 0f, 24f);
            // the temple's own platform rising out of the lake (the terrace ends at z 17.5)
            k[k.dark].Box(new Vector3(c.x, -0.2f, c.z), new Vector3(28f, 1.6f, 20f), Quaternion.identity, 2f);
            for (int i = 0; i < 6; i++)
            {
                float w = 26f - i * 3.6f, d = 18f - i * 2.4f, y0 = T + i * TierH;
                k[k.block].Box(new Vector3(c.x, y0 + TierH * 0.5f, c.z), new Vector3(w, TierH, d), Quaternion.identity, 3f);
                // a dark coping band along each tier's top edge
                k[k.dark].Box(new Vector3(c.x, y0 + TierH - 0.12f, c.z), new Vector3(w + 0.2f, 0.28f, d + 0.2f), Quaternion.identity, 2f);
            }
            // a fret frieze around the lowest tier
            k[k.fret].Box(new Vector3(c.x, T + 0.75f, c.z), new Vector3(26.1f, 0.55f, 18.1f), Quaternion.identity, 1f, false, true);

            // the central stair: 30 small steps (0.3 m rise, 0.24 m run) standing 0.8 m proud of the tiers
            for (int s = 0; s < 30; s++)
            {
                float top = T + 0.3f * (s + 1), zf = 14.2f + 0.24f * s;
                float depth = c.z - zf;
                k[k.dark].Box(new Vector3(c.x, (T + top) * 0.5f, zf + depth * 0.5f), new Vector3(5f, top - T, depth), Quaternion.identity, 2f);
            }
            // balustrades (alfardas) either side of the stair, with serpent-head blocks at the foot
            float rise = 9f, run = 7.2f, len = Mathf.Sqrt(rise * rise + run * run);
            var tilt = Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = c.x + side * 2.9f;
                k[k.block].Box(new Vector3(x, T + rise * 0.5f + 0.25f, 14.1f + run * 0.5f), new Vector3(0.8f, 0.7f, len + 0.4f), tilt, 2f);
                k[k.dark].Box(new Vector3(x, T + 0.45f, 13.75f), new Vector3(1f, 0.9f, 1.1f), Quaternion.identity, 1f);
                k[k.gold].Box(new Vector3(x, T + 0.55f, 13.18f), new Vector3(0.6f, 0.18f, 0.06f), Quaternion.identity, 1f);
            }

            // the shrine on top: plaster walls, dark door, gold band, red roof and a roof comb
            float y = T + 6f * TierH;
            k[k.plaster].Box(new Vector3(c.x, y + 1.6f, c.z + 0.5f), new Vector3(6f, 3.2f, 4f), Quaternion.identity, 3f);
            k[k.dark].Box(new Vector3(c.x, y + 1f, c.z - 1.55f), new Vector3(1.4f, 2f, 0.12f), Quaternion.identity, 1f);
            k[k.gold].Box(new Vector3(c.x, y + 3.35f, c.z + 0.5f), new Vector3(6.3f, 0.35f, 4.3f), Quaternion.identity, 1f);
            k[k.roof].Box(new Vector3(c.x, y + 3.75f, c.z + 0.5f), new Vector3(6.9f, 0.5f, 4.9f), Quaternion.identity, 2f);
            k[k.plaster].Box(new Vector3(c.x, y + 4.6f, c.z + 0.6f), new Vector3(5f, 1.2f, 0.45f), Quaternion.identity, 3f);
            k[k.gold].Box(new Vector3(c.x, y + 5.25f, c.z + 0.6f), new Vector3(5.2f, 0.12f, 0.5f), Quaternion.identity, 1f);
        }

        // ---------------------------------------------------------------- layer 1: the foreground frame

        void Foreground(Transform root)
        {
            // a big dark brazier at the left edge of the owner's turned view (camera at x -8, looking right) (its bowl at the
            // corner, flames rising along the left edge below the front heroes). The right edge of this view is
            // where the enemies stand, so there is no foreground banner any more (the old one stood beside the
            // camera, out of the frame); the frond clusters sit only around the brazier, below the fighters' feet.
            // no foreground brazier for now: at the owner's view, with the heroes back in their stage rows (22 Dec), any
            // brazier near the camera rises into the back row; the low fronds frame the bottom instead

            // alpha-cut frond clusters, turned toward the resting camera
            var tex = CityTex.Load("foliage_frond");
            if (tex == null) return;
            var m = Lit(tex, new Color(0.5f, 0.55f, 0.45f), 0.05f, 0f);
            AlphaCut(m, 0.45f);
            var b = new StageMesh.Builder();
            float[,] fronds =
            {
                // x, z, size
                { -6.4f, -3.4f, 1.4f }, { -5.6f, -4.6f, 1.5f }, { 1.6f, -6.6f, 1.6f }, { 3.0f, -6.0f, 1.3f }   // two under the heroes' corner, two in the bottom-right corner
            };
            for (int i = 0; i < fronds.GetLength(0); i++)
            {
                var p = new Vector3(fronds[i, 0], -0.05f, fronds[i, 1]);
                float sz = fronds[i, 2];
                b.Card(p, sz * 1.2f, sz, StageMesh.YawRight(p, RestCam), Vector2.zero, Vector2.one);
            }
            Piece("Fronds", b.ToMesh("Fronds"), m, root, false);
        }

        // ---------------------------------------------------------------- layer 4: lake and city

        void City(Transform root)
        {
            // the lake, very wide, from the terrace out to the mountains' feet
            var waterTex = CityTex.Load("water_lake");
            var lakeMat = Lit(waterTex, waterTex != null ? new Color(0.70f, 0.74f, 0.76f) : new Color(0.42f, 0.55f, 0.60f), 0.85f, 0f);
            var lake = new StageMesh.Builder();
            lake.Plane(new Vector3(0f, -0.6f, 102.5f), 1000f, 245f, 8f);
            Piece("Lake", lake.ToMesh("Lake"), lakeMat, root, false);

            var plaster = Mat("plaster_wall", new Color(0.93f, 0.89f, 0.80f), Color.white, 0.08f, 0f, 0.4f);
            var red = Mat("roof_red", new Color(0.66f, 0.20f, 0.14f), Color.white, 0.12f, 0f, 0.4f);
            var stone = Mat("plaza_stone", new Color(0.68f, 0.62f, 0.54f), Color.white, 0.1f, 0f, 0.4f);
            var green = Mat("grass_chinampa", new Color(0.45f, 0.55f, 0.30f), Color.white, 0.05f, 0f, 0.4f);
            var bP = new StageMesh.Builder(); var bR = new StageMesh.Builder(); var bS = new StageMesh.Builder(); var bG = new StageMesh.Builder();
            var r = new System.Random(77);

            // islands: centre x, z, width, depth (left cluster x -90..-8, z 30..90; right cluster x 20..100, z 35..95)
            float[,] isles =
            {
                { -22f, 36f, 26f, 14f }, { -52f, 44f, 30f, 18f }, { -80f, 52f, 22f, 16f }, { -30f, 62f, 28f, 16f },
                { -62f, 78f, 32f, 18f }, { -18f, 84f, 20f, 14f },
                { 34f, 42f, 24f, 14f }, { 62f, 48f, 30f, 18f }, { 90f, 58f, 22f, 16f }, { 42f, 70f, 30f, 18f },
                { 76f, 86f, 32f, 16f }, { 28f, 92f, 20f, 12f }
            };
            for (int i = 0; i < isles.GetLength(0); i++)
            {
                var ic = new Vector3(isles[i, 0], 0f, isles[i, 1]);
                float iw = isles[i, 2], id = isles[i, 3];
                var rot = Quaternion.Euler(0f, (float)(r.NextDouble() * 16.0 - 8.0), 0f);
                // the island: a stone rim with a green top
                bS.Box(ic + new Vector3(0f, -0.3f, 0f), new Vector3(iw + 1.5f, 1f, id + 1.5f), rot, 3f);
                bG.Box(ic + new Vector3(0f, 0.25f, 0f), new Vector3(iw, 0.1f, id), rot, 3f);
                // houses in rows, a few gaps; one small temple on every third island
                bool hasTemple = i % 3 == 1;
                for (float lz = -id * 0.5f + 2.5f; lz < id * 0.5f - 2f; lz += 6.5f)
                {
                    for (float lx = -iw * 0.5f + 3f; lx < iw * 0.5f - 2f;)
                    {
                        float hw = 4f + (float)r.NextDouble() * 4f, hd = 4f + (float)r.NextDouble() * 2.5f, hh = 3f + (float)r.NextDouble() * 3f;
                        if (lx + hw * 0.5f > iw * 0.5f) break;
                        bool skip = r.NextDouble() < 0.18 || (hasTemple && Mathf.Abs(lx + hw * 0.5f) < 6f && Mathf.Abs(lz) < 5f);
                        if (!skip)
                        {
                            var hc = ic + rot * new Vector3(lx + hw * 0.5f, 0.3f + hh * 0.5f, lz);
                            bP.Box(hc, new Vector3(hw, hh, hd), rot, 3f);
                            double roll = r.NextDouble();
                            if (roll < 0.4) bR.Box(hc + new Vector3(0f, hh * 0.5f + 0.15f, 0f), new Vector3(hw + 0.4f, 0.3f, hd + 0.4f), rot, 2f);
                            else if (roll < 0.6) bR.Box(hc + new Vector3(0f, hh * 0.5f - 0.35f, 0f), new Vector3(hw + 0.08f, 0.35f, hd + 0.08f), rot, 2f);
                        }
                        lx += hw + 1f + (float)r.NextDouble() * 1.5f;
                    }
                }
                if (hasTemple)
                {
                    for (int t = 0; t < 3; t++)
                    {
                        float tw = 9f - t * 2.4f;
                        bS.Box(ic + new Vector3(0f, 0.3f + t * 1.6f + 0.8f, 0f), new Vector3(tw, 1.6f, tw), rot, 3f);
                    }
                    bP.Box(ic + new Vector3(0f, 5.1f + 1.1f, 0f), new Vector3(3f, 2.2f, 2.4f), rot, 3f);
                    bR.Box(ic + new Vector3(0f, 5.1f + 2.4f, 0f), new Vector3(3.6f, 0.4f, 3f), rot, 2f);
                }
            }

            // causeways across the lake: a long one out to the left of the temple, a short one on the right
            Causeway(bS, new Vector3(-26f, 0f, 17f), new Vector3(-58f, 0f, 150f), 4f);
            Causeway(bS, new Vector3(24f, 0f, 17f), new Vector3(40f, 0f, 36f), 3.5f);

            Piece("CityPlaster", bP.ToMesh("CityPlaster"), plaster, root, false);
            Piece("CityRed", bR.ToMesh("CityRed"), red, root, false);
            Piece("CityStone", bS.ToMesh("CityStone"), stone, root, false);
            Piece("CityGreen", bG.ToMesh("CityGreen"), green, root, false);
        }

        /// <summary>A thin causeway box from a to b (on the water) with low posts every 10 m.</summary>
        static void Causeway(StageMesh.Builder b, Vector3 a, Vector3 z, float width)
        {
            var d = z - a; d.y = 0f;
            float len = d.magnitude;
            var rot = Quaternion.LookRotation(d / len);
            var mid = (a + z) * 0.5f;
            b.Box(new Vector3(mid.x, -0.25f, mid.z), new Vector3(width, 0.7f, len), rot, 3f);
            for (float t = 5f; t < len; t += 10f)
                for (int s = -1; s <= 1; s += 2)
                    b.Box(a + rot * new Vector3(s * width * 0.5f, 0.35f, t), new Vector3(0.35f, 0.5f, 0.35f), rot, 1f);
        }

        // ---------------------------------------------------------------- layer 5: mountains, volcano, sky

        void Backdrop(Transform root)
        {
            var soft = UI.Soft != null ? UI.Soft.texture : null;
            var haze = new Color(0.95f, 0.81f, 0.66f);
            // one unlit mesh painted back to front (sky, sun glow, clouds, far ridge ... volcano): a single draw call.
            // Solid parts sample the middle of the soft texture (alpha 1), so they can share its material.
            var b = new StageMesh.Builder();
            var solid = new Vector2(0.5f, 0.5f);

            Texture2D pano = UsePaintedSky ? CityTex.Load("sky_pano_dawn") : null;
            if (pano == null)
            {
                // sky gradient: haze below the horizon, gold at it, peach then pale blue above
                float[] ys = { -40f, 8f, 40f, 90f, 200f };
                Color[] cs =
                {
                    haze, new Color(1f, 0.85f, 0.64f), new Color(0.97f, 0.86f, 0.76f),
                    new Color(0.80f, 0.82f, 0.86f), new Color(0.58f, 0.71f, 0.88f)
                };
                for (int i = 0; i < ys.Length - 1; i++)
                    b.ColoredQuad(new Vector3(-1200f, ys[i], 420f), new Vector3(-1200f, ys[i + 1], 420f), new Vector3(1200f, ys[i + 1], 420f), new Vector3(1200f, ys[i], 420f),
                        cs[i], cs[i + 1], cs[i + 1], cs[i], solid);
            }
            if (soft != null)
            {
                // a soft sun glow low on the left, and a few long peach clouds near the horizon
                b.color = new Color(1f, 0.88f, 0.62f, 0.85f);
                b.Card(new Vector3(-270f, -120f, 400f), 300f, 300f, StageMesh.YawRight(new Vector3(-270f, 0f, 400f), RestCam), Vector2.zero, Vector2.one);
                b.color = new Color(1f, 0.96f, 0.85f, 0.9f);
                b.Card(new Vector3(-262f, -10f, 398f), 70f, 70f, StageMesh.YawRight(new Vector3(-262f, 0f, 398f), RestCam), Vector2.zero, Vector2.one);
                float[,] clouds = { { -420f, 22f, 260f }, { -120f, 30f, 200f }, { 140f, 20f, 240f }, { 380f, 34f, 220f }, { 20f, 46f, 300f } };
                for (int i = 0; i < clouds.GetLength(0); i++)
                {
                    var p = new Vector3(clouds[i, 0], clouds[i, 1], 410f);
                    b.color = new Color(1f, 0.93f, 0.85f, 0.5f);
                    b.Card(p, clouds[i, 2], clouds[i, 2] * 0.12f, Vector3.right, Vector2.zero, Vector2.one);
                }
                b.color = Color.white;
            }

            // three ridges, far to near: each pre-hazed toward the fog colour (unlit isn't fogged), lit a touch on
            // the slopes that face the low sun on the left
            Ridge(b, 320f, 13f, 21f, new Color(0.84f, 0.73f, 0.73f), haze, 0.020f, 11, solid);
            Ridge(b, 270f, 10f, 17f, new Color(0.74f, 0.63f, 0.67f), haze, 0.028f, 23, solid);
            Ridge(b, 230f, 8f, 14f, new Color(0.63f, 0.54f, 0.60f), haze, 0.036f, 37, solid);

            // the volcano: a broad cone with a flat crater, shaded by facing (left side lit)
            int start = b.Count;
            b.Frustum(new Vector3(Crater.x, -3f, Crater.z), 75f, 6f, Crater.y + 3f, 28, 10f, true, Quaternion.identity);
            var lit = new Color(0.78f, 0.62f, 0.60f); var shade = new Color(0.56f, 0.47f, 0.54f); var top = new Color(0.45f, 0.38f, 0.42f);
            for (int i = start; i < b.Count; i++)
            {
                var n = b.n[i]; var p = b.v[i];
                var c = Color.Lerp(shade, lit, Mathf.Clamp01(0.5f - n.x * 0.8f));
                float h = Mathf.Clamp01((p.y + 3f) / (Crater.y + 3f));
                c = Color.Lerp(Color.Lerp(haze, c, 0.35f + 0.65f * h), top, h > 0.98f ? 0.6f : 0f);
                b.col[i] = c; b.uv[i] = solid;
            }

            var mat = Unlit(soft, skyTint, 1800);
            Piece("Backdrop", b.ToMesh("Backdrop"), mat, root, false);

            if (pano != null)
            {
                var sky = new StageMesh.Builder();
                sky.ColoredQuad(new Vector3(-1200f, -40f, 430f), new Vector3(-1200f, 240f, 430f), new Vector3(1200f, 240f, 430f), new Vector3(1200f, -40f, 430f),
                    Color.white, Color.white, Color.white, Color.white, Vector2.zero);
                for (int i = 0; i < 4; i++) sky.uv[i] = new Vector2(i < 2 ? 0f : 1f, i == 0 || i == 3 ? 0f : 1f);
                Piece("Sky", sky.ToMesh("Sky"), Unlit(pano, skyTint, 1790), root, false);
            }
        }

        /// <summary>A mountain ridge strip across x ±900 at depth z: three rows (foot, shoulder, crest) of vertex colour.</summary>
        static void Ridge(StageMesh.Builder b, float z, float low, float high, Color rock, Color haze, float freq, int seed, Vector2 uv)
        {
            const float step = 18f;
            float prevH = 0f;
            for (float x = -900f; x < 900f; x += step)
            {
                float h0 = RidgeH(x, low, high, freq, seed), h1 = RidgeH(x + step, low, high, freq, seed);
                // slopes rising to the right face the sun on the left: lighter
                float slope0 = (h0 - prevH) / step, slope1 = (h1 - h0) / step;
                prevH = h0;
                Color c0 = Color.Lerp(rock, Color.white, Mathf.Clamp(slope0 * 0.6f, -0.1f, 0.18f));
                Color c1 = Color.Lerp(rock, Color.white, Mathf.Clamp(slope1 * 0.6f, -0.1f, 0.18f));
                Color m0 = Color.Lerp(c0, haze, 0.45f), m1 = Color.Lerp(c1, haze, 0.45f);
                float zw0 = z + Mathf.Sin(x * 0.013f + seed) * 12f, zw1 = z + Mathf.Sin((x + step) * 0.013f + seed) * 12f;
                var f0 = new Vector3(x, -4f, zw0); var f1 = new Vector3(x + step, -4f, zw1);
                var s0 = new Vector3(x, h0 * 0.45f, zw0); var s1 = new Vector3(x + step, h1 * 0.45f, zw1);
                var t0 = new Vector3(x, h0, zw0); var t1 = new Vector3(x + step, h1, zw1);
                b.ColoredQuad(f0, s0, s1, f1, haze, m0, m1, haze, uv);
                b.ColoredQuad(s0, t0, t1, s1, m0, c0, c1, m1, uv);
            }
        }

        static float RidgeH(float x, float low, float high, float freq, int seed)
        {
            float n = Mathf.PerlinNoise(x * freq * 0.25f + seed, seed * 0.37f) * 0.65f
                    + Mathf.PerlinNoise(x * freq + seed * 1.7f, seed * 0.11f) * 0.35f;
            return Mathf.Lerp(low, high, Mathf.Clamp01((n - 0.25f) * 1.8f));
        }

        // ---------------------------------------------------------------- layer 6: glows, motes, smoke

        void Effects(Transform root, int quality)
        {
            FireEffects(root, quality);

            var soft = UI.Soft != null ? UI.Soft.texture : null;
            if (soft == null) { Tick(0f, 0f, null); return; }   // without the soft sprite motes and smoke would be hard squares

            int count = quality == 0 ? 24 : 50;
            MakeMotes(root, count, soft);
            // the volcano's smoke is drawn just after the backdrop, behind all the solid scenery
            smoke = Batch("VolcanoSmoke", SmokePuffs, Unlit(soft, skyTint, 1801), root);
            Tick(0f, 0f, null);
        }

        // ================================================================ per frame

        /// <summary>Called every frame: fire flicker, brazier light flicker, motes drifting, volcano smoke rising.
        /// Camera-facing quads (flames, embers, glows, motes, smoke) turn by yaw toward cam.</summary>
        public override void Tick(float time, float dt, Camera cam)
        {
            var camPos = cam != null ? cam.transform.position : RestCam;

            TickShared(time, dt, camPos);

            if (smoke != null)
            {
                for (int i = 0; i < SmokePuffs; i++)
                {
                    // each puff lives ~70 s: rises slowly, drifts right on the wind, swells and fades
                    float life = Mathf.Repeat(time / 70f + i / (float)SmokePuffs, 1f);
                    var p = Crater + new Vector3(life * 55f + Mathf.Sin(i * 1.7f + time * 0.05f) * 3f, life * 34f, life * 6f);
                    float size = 9f + life * 34f;
                    float a = Mathf.Sin(life * Mathf.PI) * 0.55f;
                    var c = Color.Lerp(new Color(0.62f, 0.55f, 0.56f), new Color(0.86f, 0.77f, 0.74f), life);
                    c.a = a;
                    smoke.Set(i, p - new Vector3(0f, size * 0.45f, 0f), size, size, StageMesh.YawRight(p, camPos), c);
                }
                smoke.Apply();
            }
        }

        protected override void Disposed() { smoke = null; }
    }
}
