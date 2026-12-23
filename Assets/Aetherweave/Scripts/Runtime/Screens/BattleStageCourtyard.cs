using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherweave
{
    /// <summary>The HD-2D battle stage "temple courtyard" (warm morning), built entirely in code as a diorama for ONE
    /// fixed camera (tilt 19°, turned 30° so it sits to the left looking right, 30° vertical FOV, 17 m from (0, 1.4, 0.8):
    /// resting at about (-8.0, 6.9, -13.1)). Layers, near to far:
    /// a dark backlit foreground frame (a brazier and fronds in the bottom-left corner), the stone battle floor with its sun medallion, the
    /// courtyard wall, braziers and banners, the great stepped temple on the right, the lake with the city of
    /// Tonatitlan, then mountain ridges, a smoking volcano and the morning sky. Fighters stand at x -7..7, z -2.5..3;
    /// x -8..8, z -3..4 is kept clear. Static scenery is merged into one mesh per material to keep draw calls low.
    /// The camera's far clip must reach about 600 m to see the sky card.</summary>
    public partial class CourtyardStage
    {
        /// <summary>The directional key light (its own GameObject under root).</summary>
        public Light Sun;
        /// <summary>Colour grade for RenderKit.PostFX.</summary>
        public RenderKit.Grade Grade;
        /// <summary>Linear fog colour and distances.</summary>
        public Color FogColor; public float FogStart, FogEnd;
        /// <summary>Ambient colours for RenderKit.SetAmbient.</summary>
        public Color AmbientSky, AmbientEquator, AmbientGround;
        /// <summary>Camera background behind everything (the morning haze).</summary>
        public Color ClearColor;

        /// <summary>The painted dawn pano in the texture pack is a dark blue night-like sky, which reads wrong for a warm
        /// morning; while this is false the sky is a vertex-coloured gradient instead.</summary>
        static readonly bool UsePaintedSky = false;

        /// <summary>Where the camera rests; used to face static cut-outs toward it and when Tick gets no camera.</summary>
        static readonly Vector3 RestCam = new Vector3(-8.0f, 6.9f, -13.1f);   // the owner's view (tilt 19, turn 30, lens 30, distance 17) sits LEFT of centre, looking right

        // ---------------------------------------------------------------- animated pieces

        /// <summary>One brazier's fire: where its flames stand (in the bowl), its size, brightness, flicker phase and
        /// its optional point light. The flames, glow halo and embers are quads in shared batches (see Tick).</summary>
        class Flame
        {
            public Light light;
            public Vector3 foot;
            public float scale, bright, phase, baseIntensity;
        }

        /// <summary>The flame layers drawn per brazier, back to front: width, height (metres at scale 1), sideways
        /// offset of the foot, tint (multiplies the flame texture's white core → yellow → orange gradient).</summary>
        static readonly float[] LayerW = { 0.95f, 0.5f, 0.68f, 0.36f };
        static readonly float[] LayerH = { 1.25f, 0.85f, 0.98f, 0.55f };
        static readonly float[] LayerX = { 0f, 0.24f, -0.06f, 0f };
        static readonly Color[] LayerTint =
        {
            new Color(1f, 0.46f, 0.16f, 0.80f),   // deep orange back
            new Color(1f, 0.60f, 0.22f, 0.80f),   // a side tongue (swaps sides slowly)
            new Color(1f, 0.84f, 0.42f, 0.90f),   // yellow middle
            new Color(1f, 0.97f, 0.86f, 0.95f)    // pale hot core
        };
        int embersPer;

        /// <summary>A hanging cloth that sways gently from its top edge.</summary>
        class Cloth { public Transform t; public float phase; }

        readonly List<Flame> flames = new List<Flame>();
        readonly List<Cloth> cloths = new List<Cloth>();
        StageMesh.QuadBatch glows, fire, embers, motes, smoke;

        // gold motes over the battle floor
        Vector3[] motePos;
        float[] moteSpeed, motePhase, moteSize;
        System.Random rng = new System.Random(2026);

        /// <summary>Volcano crater (smoke source) and its smoke puffs.</summary>
        static readonly Vector3 Crater = new Vector3(-80f, 21.5f, 220f);
        const int SmokePuffs = 14;

        float Rand(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        // ================================================================ build

        /// <summary>Builds everything under root (scenery, the sun light, braziers, motes, smoke).
        /// quality: 0 low, 1 medium, 2 high.</summary>
        public static CourtyardStage Build(Transform root, int quality)
        {
            var s = new CourtyardStage();
            s.Atmosphere();
            s.MakeSun(root, quality);
            var kit = new Kit(quality);
            s.Floor(kit, root);
            s.Courtyard(kit, root, quality);
            s.Temple(kit);
            s.Foreground(kit, root);
            kit.Emit(root);
            s.City(root);
            s.Backdrop(root);
            s.Effects(root, quality);
            return s;
        }

        /// <summary>The warm-morning grade, fog, ambient and clear colour.</summary>
        void Atmosphere()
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
        }

        void MakeSun(Transform root, int quality)
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.Euler(24f, 62f, 0f);   // low, from the left and in front of the stage
            Sun = go.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.color = new Color(1f, 0.83f, 0.62f);
            Sun.intensity = 1.25f;
            RenderKit.SunShadows(Sun, quality, Settings.BatterySaver, 0.7f);
        }

        // ---------------------------------------------------------------- materials and builders

        /// <summary>The stage's materials and one mesh builder per material for the near scenery.</summary>
        class Kit
        {
            public Material paving, dark, plaster, fret, block, roof, gold, wood, cloth, fire;
            public Material fgDark, fgGold, fgWood, fgCloth;
            readonly Dictionary<Material, StageMesh.Builder> near = new Dictionary<Material, StageMesh.Builder>();
            readonly List<Material> order = new List<Material>();

            public Kit(int quality)
            {
                // the paving and the temple blocks read too orange under the warm grade: a cool grey tint takes the
                // saturation down (the paving more than the temple, so the temple still stands apart)
                paving = Mat("stone_paving", new Color(0.70f, 0.67f, 0.63f), new Color(0.84f, 0.85f, 0.92f), 0.12f, 0f, 1f);
                dark = Mat("temple_stone_dark", new Color(0.40f, 0.36f, 0.33f), Color.white, 0.1f, 0f, 1f);
                plaster = Mat("plaster_wall", new Color(0.93f, 0.89f, 0.80f), Color.white, 0.08f, 0f, 0.6f);
                fret = Mat("fret_trim", new Color(0.55f, 0.42f, 0.30f), Color.white, 0.15f, 0f, 1f);
                block = Mat("stone_block_wall", new Color(0.69f, 0.63f, 0.56f), new Color(0.93f, 0.92f, 0.96f), 0.1f, 0f, 1f);
                roof = Mat("roof_red", new Color(0.66f, 0.20f, 0.14f), Color.white, 0.15f, 0f, 0.8f);
                gold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), Color.white, 0.55f, 0.8f, 0.6f);
                wood = Mat("wood_planks", new Color(0.45f, 0.30f, 0.20f), Color.white, 0.1f, 0f, 0.6f);
                cloth = Mat("banner_fabric_red", new Color(0.70f, 0.13f, 0.10f), Color.white, 0.05f, 0f, 0.6f);
                // the glowing ember bed in each bowl: glows under URP (bloom catches it); plain warm orange otherwise
                fire = RenderKit.Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f);
                RenderKit.Emit(fire, new Color(3.2f, 1.45f, 0.35f));
                // the foreground frame is backlit: the same surfaces at 55% brightness
                var fg = new Color(0.55f, 0.55f, 0.55f);
                fgDark = Mat("temple_stone_dark", new Color(0.40f, 0.36f, 0.33f) * fg, fg, 0.1f, 0f, 1f);
                fgGold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f) * fg, fg, 0.5f, 0.8f, 0.6f);
                fgWood = Mat("wood_planks", new Color(0.45f, 0.30f, 0.20f) * fg, fg, 0.1f, 0f, 0.6f);
                fgCloth = Mat("banner_fabric_red", new Color(0.70f, 0.13f, 0.10f) * fg, fg, 0.05f, 0f, 0.6f);
            }

            /// <summary>The shared builder for a material (one merged mesh each at the end).</summary>
            public StageMesh.Builder this[Material m]
            {
                get
                {
                    StageMesh.Builder b;
                    if (!near.TryGetValue(m, out b)) { b = new StageMesh.Builder(); near[m] = b; order.Add(m); }
                    return b;
                }
            }

            /// <summary>Turns every builder into one shadow-casting mesh object.</summary>
            public void Emit(Transform root)
            {
                for (int i = 0; i < order.Count; i++)
                {
                    var b = near[order[i]];
                    if (b.Count == 0) continue;
                    StageMesh.Piece("Stage_" + i, b.ToMesh("CourtyardNear" + i), order[i], root, true);
                }
            }
        }

        /// <summary>A lit material from the artist's texture (tinted), or a plain colour when the texture is missing.</summary>
        static Material Mat(string tex, Color fallback, Color tint, float smooth, float metal, float bump)
        {
            var t = CityTex.Load(tex);
            var m = RenderKit.Lit(t, t != null ? tint : fallback, smooth, metal);
            if (t != null) RenderKit.Bump(m, CityTex.LoadNormal(tex), bump);
            return m;
        }

        /// <summary>Makes a lit material alpha-cut (cut-out foliage, the round medallion) in URP Lit and legacy Standard.</summary>
        static void AlphaCut(Material m, float cutoff)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Mode", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = 2450;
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
                var m = RenderKit.Lit(medTex, Color.white, 0.25f, 0.15f);
                RenderKit.Bump(m, CityTex.LoadNormal("plaza_medallion"), 1f);
                AlphaCut(m, 0.4f);
                var go = StageMesh.Piece("Medallion", StageMesh.Ground(6f, 6f), m, root, false);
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
                Brazier(k, root, new Vector3(bx[i], 0f, 10f), 1f, false, quality >= 2, i * 1.7f);

            // banner poles with hanging red cloth on the terrace
            Banner(k, root, new Vector3(-15f, T, 12.5f), 5f, -1f, false, 0.3f);
            Banner(k, root, new Vector3(-8.5f, T, 12.5f), 5f, 1f, false, 1.9f);
            Banner(k, root, new Vector3(15f, T, 12.5f), 5f, 1f, false, 3.1f);

            // gold feather banners flanking the temple stair
            FeatherBanner(k, new Vector3(2.4f, T, 13.6f));
            FeatherBanner(k, new Vector3(9.6f, T, 13.6f));
        }

        /// <summary>A brazier: plinth, pillar, bronze bowl, flickering fire, glow (and a point light when asked).</summary>
        void Brazier(Kit k, Transform root, Vector3 at, float scale, bool foreground, bool light, float phase)
        {
            var stone = foreground ? k.fgDark : k.dark;
            var metal = foreground ? k.fgGold : k.gold;
            float s = scale;
            k[stone].Box(at + new Vector3(0f, 0.15f * s, 0f), new Vector3(1.2f, 0.3f, 1.2f) * s, Quaternion.identity, 1.5f);
            k[stone].Box(at + new Vector3(0f, 0.95f * s, 0f), new Vector3(0.7f, 1.3f, 0.7f) * s, Quaternion.identity, 1.5f);
            k[stone].Box(at + new Vector3(0f, 1.67f * s, 0f), new Vector3(1.05f, 0.15f, 1.05f) * s, Quaternion.identity, 1.5f);
            k[metal].Frustum(at + new Vector3(0f, 1.74f * s, 0f), 0.35f * s, 0.85f * s, 0.45f * s, 12, 1f, false, Quaternion.identity);
            k[metal].Frustum(at + new Vector3(0f, 2.13f * s, 0f), 0.86f * s, 0.92f * s, 0.08f * s, 12, 1f, false, Quaternion.identity);
            k[k.fire].Frustum(at + new Vector3(0f, 2.1f * s, 0f), 0.8f * s, 0.8f * s, 0.04f * s, 12, 1f, true, Quaternion.identity);

            // the flames themselves are soft camera-facing sprites in shared batches (Effects / Tick); they stand a
            // little below the ember bed so their soft feet hide in the bowl. The backlit foreground brazier keeps a
            // glowing (slightly dimmer) fire.
            var f = new Flame { foot = at + new Vector3(0f, 2.0f * s, 0f), scale = s, bright = foreground ? 0.85f : 1f, phase = phase };
            if (light)
            {
                var lg = new GameObject("BrazierLight");
                lg.transform.SetParent(root, false);
                lg.transform.localPosition = at + new Vector3(0f, 2.8f * s, 0f);
                f.light = lg.AddComponent<Light>();
                f.light.type = LightType.Point;
                f.light.color = new Color(1f, 0.62f, 0.3f);
                f.light.range = 6f;
                f.baseIntensity = 1.6f;
                f.light.intensity = f.baseIntensity;
            }
            flames.Add(f);
        }

        /// <summary>A banner pole with a crossbar and a hanging cloth; side -1 hangs the cloth to the left of the pole.</summary>
        void Banner(Kit k, Transform root, Vector3 at, float height, float side, bool foreground, float phase)
        {
            var stone = foreground ? k.fgDark : k.dark;
            var metal = foreground ? k.fgGold : k.gold;
            var wood = foreground ? k.fgWood : k.wood;
            k[stone].Box(at + new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.6f, 0.8f), Quaternion.identity, 1.5f);
            k[wood].Frustum(at + new Vector3(0f, 0.6f, 0f), 0.13f, 0.1f, height - 0.6f, 8, 1f, false, Quaternion.identity);
            k[metal].Frustum(at + new Vector3(0f, height, 0f), 0.16f, 0.01f, 0.45f, 8, 1f, false, Quaternion.identity);
            float barX = side * 0.95f;
            k[metal].Box(at + new Vector3(barX, height - 0.35f, 0f), new Vector3(2.1f, 0.12f, 0.12f), Quaternion.identity, 1f);

            // the cloth hangs from its top edge (pivot at the crossbar) so it can sway
            var cb = new StageMesh.Builder();
            const float w = 1.6f, len = 3.2f;
            cb.Box(new Vector3(0f, -len * 0.5f, 0f), new Vector3(w, len, 0.04f), Quaternion.identity, 1.6f);
            var go = StageMesh.Piece("BannerCloth", cb.ToMesh("BannerCloth"), foreground ? k.fgCloth : k.cloth, root, true);
            go.transform.localPosition = at + new Vector3(barX, height - 0.42f, 0.02f);
            cloths.Add(new Cloth { t = go.transform, phase = phase });
            // a gold weight bar along the bottom hem
            k[metal].Box(at + new Vector3(barX, height - 0.42f - len, 0.02f), new Vector3(w + 0.1f, 0.08f, 0.08f), Quaternion.identity, 1f);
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

        void Foreground(Kit k, Transform root)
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
            var m = RenderKit.Lit(tex, new Color(0.5f, 0.55f, 0.45f), 0.05f, 0f);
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
            StageMesh.Piece("Fronds", b.ToMesh("Fronds"), m, root, false);
        }

        // ---------------------------------------------------------------- layer 4: lake and city

        void City(Transform root)
        {
            // the lake, very wide, from the terrace out to the mountains' feet
            var waterTex = CityTex.Load("water_lake");
            var lakeMat = RenderKit.Lit(waterTex, waterTex != null ? new Color(0.70f, 0.74f, 0.76f) : new Color(0.42f, 0.55f, 0.60f), 0.85f, 0f);
            var lake = new StageMesh.Builder();
            lake.Plane(new Vector3(0f, -0.6f, 102.5f), 1000f, 245f, 8f);
            StageMesh.Piece("Lake", lake.ToMesh("Lake"), lakeMat, root, false);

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

            StageMesh.Piece("CityPlaster", bP.ToMesh("CityPlaster"), plaster, root, false);
            StageMesh.Piece("CityRed", bR.ToMesh("CityRed"), red, root, false);
            StageMesh.Piece("CityStone", bS.ToMesh("CityStone"), stone, root, false);
            StageMesh.Piece("CityGreen", bG.ToMesh("CityGreen"), green, root, false);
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

            var mat = RenderKit.Unlit(soft, Color.white, 1800);
            StageMesh.Piece("Backdrop", b.ToMesh("Backdrop"), mat, root, false);

            if (pano != null)
            {
                var sky = new StageMesh.Builder();
                sky.ColoredQuad(new Vector3(-1200f, -40f, 430f), new Vector3(-1200f, 240f, 430f), new Vector3(1200f, 240f, 430f), new Vector3(1200f, -40f, 430f),
                    Color.white, Color.white, Color.white, Color.white, Vector2.zero);
                for (int i = 0; i < 4; i++) sky.uv[i] = new Vector2(i < 2 ? 0f : 1f, i == 0 || i == 3 ? 0f : 1f);
                StageMesh.Piece("Sky", sky.ToMesh("Sky"), RenderKit.Unlit(pano, Color.white, 1790), root, false);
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
            // brazier fire: a warm halo behind (3050), the flame sprites (3051, back to front per brazier) and the
            // rising embers (3052), all from textures made here so they never depend on the UI sprites
            if (flames.Count > 0)
            {
                var dot = SoftDotTexture();
                glows = new StageMesh.QuadBatch("BrazierGlows", flames.Count, RenderKit.Unlit(dot, Color.white, 3050), root);
                fire = new StageMesh.QuadBatch("BrazierFlames", flames.Count * LayerW.Length, RenderKit.Unlit(FlameTexture(), Color.white, 3051), root);
                embersPer = quality == 0 ? 3 : 6;
                embers = new StageMesh.QuadBatch("BrazierEmbers", flames.Count * embersPer, RenderKit.Unlit(dot, Color.white, 3052), root);
            }

            var soft = UI.Soft != null ? UI.Soft.texture : null;
            if (soft == null) { Tick(0f, 0f, null); return; }   // without the soft sprite motes and smoke would be hard squares

            int count = quality == 0 ? 24 : 50;
            motePos = new Vector3[count]; moteSpeed = new float[count]; motePhase = new float[count]; moteSize = new float[count];
            for (int i = 0; i < count; i++)
            {
                motePos[i] = new Vector3(Rand(-14f, 14f), Rand(0f, 7f), Rand(-6f, 10f));
                moteSpeed[i] = Rand(0.18f, 0.45f);
                motePhase[i] = Rand(0f, 6.28f);
                moteSize[i] = Rand(0.07f, 0.17f);
            }
            motes = new StageMesh.QuadBatch("Motes", count, RenderKit.Unlit(soft, Color.white, 3060), root);
            // the volcano's smoke is drawn just after the backdrop, behind all the solid scenery
            smoke = new StageMesh.QuadBatch("VolcanoSmoke", SmokePuffs, RenderKit.Unlit(soft, Color.white, 1801), root);
            Tick(0f, 0f, null);
        }

        /// <summary>A cheap repeatable 0..1 hash (ember scatter).</summary>
        static float Hash(float n)
        {
            float x = Mathf.Sin(n * 12.9898f + 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        [AutoStaticsCleanup] static Texture2D flameTex, dotTex;

        /// <summary>A soft teardrop flame (64 × 128, made once): white-hot core → yellow → orange toward the edges,
        /// alpha fading softly at the sides, the round foot and the pointed tip.</summary>
        /// <summary>0 below e0, 1 above e1, a smooth S between (GLSL smoothstep).</summary>
        static float Edge(float e0, float e1, float x)
        {
            float u = Mathf.Clamp01((x - e0) / (e1 - e0));
            return u * u * (3f - 2f * u);
        }

        static Texture2D FlameTexture()
        {
            if (flameTex != null) return flameTex;
            const int W = 64, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var px = new Color32[W * H];
            var hot = new Color(1f, 0.98f, 0.90f); var yel = new Color(1f, 0.84f, 0.38f); var org = new Color(1f, 0.46f, 0.12f);
            for (int y = 0; y < H; y++)
            {
                float v = (y + 0.5f) / H;   // 0 bottom .. 1 tip
                // the half-width: a round bulb low down, tapering to a point at the top
                const float bulb = 0.3f;
                float r = v < bulb ? Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((bulb - v) / bulb, 2f)))
                                   : Mathf.Pow(Mathf.Max(0f, 1f - (v - bulb) / (1f - bulb)), 1.3f);
                r *= 0.92f;
                for (int x = 0; x < W; x++)
                {
                    float u = ((x + 0.5f) / W) * 2f - 1f;
                    float d = r > 0.001f ? Mathf.Abs(u) / r : 9f;   // 0 centre line .. 1 the flame's edge
                    // Edge() is the shader-style smoothstep; Unity's Mathf.SmoothStep(from, to, t) blends from..to
                    // instead, which left the flames at about 2% alpha (owner screenshot, 22 Dec: no flames)
                    float a = 1f - Edge(0.25f, 1f, d);
                    a *= Edge(0f, 0.12f, v);                       // soft foot
                    a *= 1f - Edge(0.8f, 1f, v);                  // soft tip
                    // heat: high in the middle of the bulb, falling toward the edges and the tip
                    float heat = Mathf.Clamp01((1f - d) * 1.3f - Mathf.Max(0f, v - 0.25f) * 0.9f);
                    var c = heat > 0.5f ? Color.Lerp(yel, hot, (heat - 0.5f) * 2f) : Color.Lerp(org, yel, heat * 2f);
                    c.a = Mathf.Clamp01(a);
                    px[y * W + x] = c;
                }
            }
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.Apply(false, true);
            flameTex = t;
            return t;
        }

        /// <summary>A soft round white dot (32 × 32, made once) for the fire halos and embers.</summary>
        static Texture2D SoftDotTexture()
        {
            if (dotTex != null) return dotTex;
            const int S = 32;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * S + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
                }
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.Apply(false, true);
            dotTex = t;
            return t;
        }

        // ================================================================ per frame

        /// <summary>Called every frame: fire flicker, brazier light flicker, motes drifting, volcano smoke rising.
        /// Camera-facing quads (flames, embers, glows, motes, smoke) turn by yaw toward cam.</summary>
        public void Tick(float time, float dt, Camera cam)
        {
            var camPos = cam != null ? cam.transform.position : RestCam;

            int layers = LayerW.Length;
            for (int i = 0; i < flames.Count; i++)
            {
                var f = flames[i];
                float s = f.scale;
                float n1 = Mathf.PerlinNoise(time * 3.1f, f.phase * 3f) - 0.5f;
                float n2 = Mathf.PerlinNoise(f.phase * 5f, time * 4.3f) - 0.5f;
                if (f.light != null) f.light.intensity = f.baseIntensity * (0.85f + n2 * 0.5f + n1 * 0.2f);
                var right = StageMesh.YawRight(f.foot, camPos);
                // toward the camera (horizontal), to lift the front layers a hair off the back ones
                var toCam = new Vector3(right.z, 0f, -right.x);

                if (glows != null)
                {
                    float g = 2.9f * s * (1f + n2 * 0.15f);
                    var gc = f.foot + new Vector3(0f, 0.55f * s, 0f);
                    glows.Set(i, gc - new Vector3(0f, g * 0.5f, 0f) - toCam * 0.3f * s, g, g, right,
                        new Color(f.bright, 0.58f * f.bright, 0.24f * f.bright, (0.34f + n1 * 0.12f) * f.bright));
                }

                if (fire != null)
                {
                    for (int L = 0; L < layers; L++)
                    {
                        float pl = f.phase * 3f + L * 1.37f;
                        float nh = Mathf.PerlinNoise(time * (3.4f + L * 0.8f), pl) - 0.5f;
                        float nw = Mathf.PerlinNoise(pl + 7.3f, time * (2.7f + L * 0.6f)) - 0.5f;
                        float h = LayerH[L] * s * (1f + nh * (L == 3 ? 0.25f : 0.4f));
                        float w = LayerW[L] * s * (1f + nw * 0.16f);
                        // the side tongue drifts from one side of the bowl to the other
                        float ox = LayerX[L] * (L == 1 ? Mathf.Sin(time * 0.45f + f.phase) : 1f);
                        var foot = f.foot + right * (ox * s) + toCam * (0.02f * L * s);
                        // the tip sways sideways (more for the taller, outer layers)
                        float sway = (Mathf.Sin(time * (2.2f + L * 0.7f) + pl) * 0.07f + nw * 0.12f) * s * (L == 3 ? 0.5f : 1f);
                        var c = LayerTint[L];
                        c = new Color(c.r * f.bright, c.g * f.bright, c.b * f.bright, Mathf.Clamp01(c.a * (0.88f + nh * 0.3f)));
                        fire.SetLean(i * layers + L, foot, w, h, right, right * sway, c);
                    }
                }

                if (embers != null)
                {
                    for (int j = 0; j < embersPer; j++)
                    {
                        float rate = 0.5f + 0.3f * Hash(j * 1.91f + f.phase);
                        float cyc = time * rate + j / (float)embersPer + f.phase;
                        float life = cyc - Mathf.Floor(cyc);
                        float seed = Mathf.Floor(cyc) * 7.31f + j * 3.7f + f.phase * 11f;
                        float sx = (Hash(seed) - 0.5f) * 0.7f, sz = (Hash(seed + 1.3f) - 0.5f) * 0.5f;
                        var p = f.foot + right * ((sx + Mathf.Sin(time * 3f + seed) * 0.08f * life) * s) + toCam * (sz * s)
                              + new Vector3(0f, (0.35f + life * 1.1f) * s, 0f);
                        float sz2 = (0.05f + 0.035f * Hash(seed + 2.1f)) * s * (1f - 0.45f * life);
                        var ec = Color.Lerp(new Color(1f, 0.92f, 0.55f), new Color(1f, 0.42f, 0.12f), life);
                        ec.a = Mathf.Clamp01(life * 8f) * (1f - life) * 1.2f * f.bright;
                        embers.Set(i * embersPer + j, p - new Vector3(0f, sz2 * 0.5f, 0f), sz2, sz2, right, ec);
                    }
                }
            }
            if (glows != null) glows.Apply();
            if (fire != null) fire.Apply();
            if (embers != null) embers.Apply();

            for (int i = 0; i < cloths.Count; i++)
            {
                var c = cloths[i];
                c.t.localRotation = Quaternion.Euler(Mathf.Sin(time * 0.9f + c.phase) * 3f, 0f, Mathf.Sin(time * 0.6f + c.phase * 1.3f) * 1.5f);
            }

            if (motes != null)
            {
                for (int i = 0; i < motePos.Length; i++)
                {
                    var p = motePos[i];
                    p.y += moteSpeed[i] * dt;
                    if (p.y > 7f) p = new Vector3(Rand(-14f, 14f), 0f, Rand(-6f, 10f));
                    motePos[i] = p;
                    float ph = motePhase[i];
                    var at = p + new Vector3(Mathf.Sin(time * 0.7f + ph) * 0.35f, 0f, Mathf.Cos(time * 0.5f + ph) * 0.2f);
                    // fade in from the floor and out near the top
                    float edge = Mathf.Clamp01(p.y / 0.8f) * Mathf.Clamp01((7f - p.y) / 1.2f);
                    float a = (0.35f + 0.35f * Mathf.Sin(time * 2.1f + ph * 2f)) * edge;
                    float sz = moteSize[i];
                    motes.Set(i, at - new Vector3(0f, sz * 0.5f, 0f), sz, sz, StageMesh.YawRight(at, camPos), new Color(1f, 0.85f, 0.45f, a));
                }
                motes.Apply();
            }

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
    }

    /// <summary>Mesh helpers for the battle stages: a builder that writes boxes, frustums, quads and cards straight into
    /// one vertex list (so many pieces merge into one mesh per material), plus small stand-alone meshes.
    /// Normals are computed here (the builder never needs RecalculateNormals).</summary>
    public static class StageMesh
    {
        /// <summary>Accumulates geometry with transforms already applied; ToMesh turns it into one Mesh
        /// (32-bit indices when it passes 65k vertices).</summary>
        public class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color> col = new List<Color>();
            public readonly List<int> t = new List<int>();
            /// <summary>Vertex colour for the pieces added next (used by unlit materials).</summary>
            public Color color = Color.white;

            public int Count { get { return v.Count; } }

            /// <summary>A quad from corners a, b, c, d given clockwise as seen from its front, with per-corner normals.</summary>
            public void QuadN(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud,
                Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                n.Add(na); n.Add(nb); n.Add(nc); n.Add(nd);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                col.Add(color); col.Add(color); col.Add(color); col.Add(color);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            /// <summary>A flat quad, corners clockwise as seen from its front; the normal comes from the winding.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                var nm = Vector3.Cross(b - a, c - a).normalized;
                QuadN(a, b, c, d, ua, ub, uc, ud, nm, nm, nm, nm);
            }

            /// <summary>A flat quad with its own corner colours and one shared uv (for vertex-coloured unlit pieces).</summary>
            public void ColoredQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, Vector2 uvAll)
            {
                int i = v.Count;
                Quad(a, b, c, d, uvAll, uvAll, uvAll, uvAll);
                col[i] = ca; col[i + 1] = cb; col[i + 2] = cc; col[i + 3] = cd;
            }

            /// <summary>A flat floor quad at p (centre), w along x and d along z, facing up, UVs in world metres / tile.</summary>
            public void Plane(Vector3 p, float w, float d, float tile)
            {
                float x0 = p.x - w * 0.5f, x1 = p.x + w * 0.5f, z0 = p.z - d * 0.5f, z1 = p.z + d * 0.5f;
                Quad(new Vector3(x0, p.y, z0), new Vector3(x0, p.y, z1), new Vector3(x1, p.y, z1), new Vector3(x1, p.y, z0),
                    new Vector2(x0 / tile, z0 / tile), new Vector2(x0 / tile, z1 / tile), new Vector2(x1 / tile, z1 / tile), new Vector2(x1 / tile, z0 / tile));
            }

            /// <summary>An upright card standing on foot (its bottom centre), w wide and h tall, spanning along right
            /// (horizontal); seen from the side right × up faces away from (the camera side). UVs uvMin..uvMax.</summary>
            public void Card(Vector3 foot, float w, float h, Vector3 right, Vector2 uvMin, Vector2 uvMax)
            {
                var r = right * (w * 0.5f);
                var up = new Vector3(0f, h, 0f);
                Quad(foot - r, foot - r + up, foot + r + up, foot + r,
                    new Vector2(uvMin.x, uvMin.y), new Vector2(uvMin.x, uvMax.y), new Vector2(uvMax.x, uvMax.y), new Vector2(uvMax.x, uvMin.y));
            }

            /// <summary>A box at center with size (before rotation), turned by rot. UVs run in metres / tile from the box's
            /// own axes so neighbouring boxes continue the pattern. bottom adds the underside; band maps the side faces' v
            /// 0..1 over the box height (for trim strips such as the fret band).</summary>
            public void Box(Vector3 center, Vector3 size, Quaternion rot, float tile, bool bottom = false, bool band = false)
            {
                var h = size * 0.5f;
                // each face: outward normal axis, and two in-plane axes u, v with cross(u, v) = -normal so the
                // corner order (-u-v, -u+v, +u+v, +u-v) is clockwise from outside
                Face(center, h, rot, tile, band, size, new Vector3(0, 1, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1));
                if (bottom) Face(center, h, rot, tile, band, size, new Vector3(0, -1, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 0));
                Face(center, h, rot, tile, band, size, new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 1, 0));
                Face(center, h, rot, tile, band, size, new Vector3(-1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1));
                Face(center, h, rot, tile, band, size, new Vector3(0, 0, 1), new Vector3(0, 1, 0), new Vector3(1, 0, 0));
                Face(center, h, rot, tile, band, size, new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(0, 1, 0));
            }

            void Face(Vector3 center, Vector3 h, Quaternion rot, float tile, bool band, Vector3 size, Vector3 nrm, Vector3 u, Vector3 w)
            {
                var c = Mul(nrm, h);
                var hu = Mul(u, h); var hw = Mul(w, h);
                var la = c - hu - hw; var lb = c - hu + hw; var lc = c + hu + hw; var ld = c + hu - hw;
                QuadN(center + rot * la, center + rot * lb, center + rot * lc, center + rot * ld,
                    BoxUV(la, nrm, center, size, tile, band), BoxUV(lb, nrm, center, size, tile, band),
                    BoxUV(lc, nrm, center, size, tile, band), BoxUV(ld, nrm, center, size, tile, band),
                    rot * nrm, rot * nrm, rot * nrm, rot * nrm);
            }

            static Vector3 Mul(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }

            /// <summary>Texture coordinates for a box corner: tops use x/z, x-facing sides z/y, z-facing sides x/y.</summary>
            static Vector2 BoxUV(Vector3 local, Vector3 nrm, Vector3 center, Vector3 size, float tile, bool band)
            {
                var p = local + center;
                float vSide = band ? (local.y + size.y * 0.5f) / size.y : p.y / tile;
                if (Mathf.Abs(nrm.y) > 0.5f) return new Vector2(p.x / tile, p.z / tile);
                if (Mathf.Abs(nrm.x) > 0.5f) return new Vector2(p.z / tile, vSide);
                return new Vector2(p.x / tile, vSide);
            }

            /// <summary>A tapered cylinder (cone when r1 is 0) standing on basePos, height h, smooth side normals;
            /// cap adds a flat top. rot turns it about its base.</summary>
            public void Frustum(Vector3 basePos, float r0, float r1, float h, int sides, float tile, bool cap, Quaternion rot)
            {
                float slope = (r0 - r1) / Mathf.Max(h, 0.001f);
                float around = 2f * Mathf.PI * Mathf.Max(r0, r1);
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * 2f * Mathf.PI / sides, a1 = (i + 1) * 2f * Mathf.PI / sides;
                    var d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)); var d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                    var n0 = rot * new Vector3(d0.x, slope, d0.z).normalized; var n1 = rot * new Vector3(d1.x, slope, d1.z).normalized;
                    var b0 = basePos + rot * (d0 * r0); var b1 = basePos + rot * (d1 * r0);
                    var t0 = basePos + rot * (d0 * r1 + new Vector3(0f, h, 0f)); var t1 = basePos + rot * (d1 * r1 + new Vector3(0f, h, 0f));
                    float u0 = around * i / sides / tile, u1 = around * (i + 1) / sides / tile, vt = h / tile;
                    // going from angle i+1 back to i keeps the winding clockwise seen from outside
                    QuadN(b1, t1, t0, b0, new Vector2(u1, 0f), new Vector2(u1, vt), new Vector2(u0, vt), new Vector2(u0, 0f), n1, n1, n0, n0);
                }
                if (cap && r1 > 0f)
                {
                    var up = rot * Vector3.up;
                    var ct = basePos + rot * new Vector3(0f, h, 0f);
                    int c = v.Count;
                    v.Add(ct); n.Add(up); uv.Add(new Vector2(0.5f, 0.5f)); col.Add(color);
                    for (int i = 0; i <= sides; i++)
                    {
                        float a = i * 2f * Mathf.PI / sides;
                        var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                        v.Add(ct + rot * (d * r1)); n.Add(up); uv.Add(new Vector2(0.5f + d.x * 0.5f, 0.5f + d.z * 0.5f)); col.Add(color);
                    }
                    for (int i = 0; i < sides; i++) { t.Add(c); t.Add(c + 1 + i); t.Add(c + 2 + i); }
                }
            }

            /// <summary>Merges an existing mesh in, moved, turned and scaled (normals turned and renormalised).</summary>
            public void Add(Mesh m, Vector3 pos, Quaternion rot, Vector3 scale)
            {
                if (m == null || m.vertices == null) return;
                int i0 = v.Count;
                var mv = m.vertices; var mn = m.normals; var mu = m.uv; var mc = m.colors; var mt = m.triangles;
                for (int i = 0; i < mv.Length; i++)
                {
                    v.Add(pos + rot * Mul(mv[i], scale));
                    var nn = mn != null && i < mn.Length ? mn[i] : Vector3.up;
                    var inv = new Vector3(scale.x != 0f ? nn.x / scale.x : 0f, scale.y != 0f ? nn.y / scale.y : 0f, scale.z != 0f ? nn.z / scale.z : 0f);
                    n.Add((rot * inv).normalized);
                    uv.Add(mu != null && i < mu.Length ? mu[i] : Vector2.zero);
                    col.Add(mc != null && i < mc.Length ? mc[i] : color);
                }
                if (mt != null) for (int i = 0; i < mt.Length; i++) t.Add(mt[i] + i0);
            }

            /// <summary>The accumulated geometry as one mesh.</summary>
            public Mesh ToMesh(string name)
            {
                var m = new Mesh();
                m.name = name;
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.vertices = v.ToArray();
                m.normals = n.ToArray();
                m.uv = uv.ToArray();
                m.colors = col.ToArray();
                m.triangles = t.ToArray();
                m.RecalculateBounds();
                return m;
            }
        }

        /// <summary>A set of camera-facing soft quads in one dynamic mesh (one draw call), rewritten every frame.</summary>
        public class QuadBatch
        {
            readonly Mesh mesh;
            readonly Vector3[] verts;
            readonly Color[] cols;

            public QuadBatch(string name, int count, Material mat, Transform root)
            {
                verts = new Vector3[count * 4];
                cols = new Color[count * 4];
                var uvs = new Vector2[count * 4];
                var nrm = new Vector3[count * 4];
                var tris = new int[count * 6];
                for (int i = 0; i < count; i++)
                {
                    uvs[i * 4] = new Vector2(0f, 0f); uvs[i * 4 + 1] = new Vector2(0f, 1f); uvs[i * 4 + 2] = new Vector2(1f, 1f); uvs[i * 4 + 3] = new Vector2(1f, 0f);
                    for (int k = 0; k < 4; k++) nrm[i * 4 + k] = new Vector3(0f, 0f, -1f);
                    tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 1; tris[i * 6 + 2] = i * 4 + 2;
                    tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 2; tris[i * 6 + 5] = i * 4 + 3;
                }
                mesh = new Mesh();
                mesh.name = name;
                mesh.MarkDynamic();
                mesh.vertices = verts;
                mesh.normals = nrm;
                mesh.uv = uvs;
                mesh.colors = cols;
                mesh.triangles = tris;
                mesh.RecalculateBounds();
                Piece(name, mesh, mat, root, false);
            }

            /// <summary>Places quad i: standing on foot (bottom centre), w × h, spanning along right, tinted col.</summary>
            public void Set(int i, Vector3 foot, float w, float h, Vector3 right, Color col)
            {
                var r = right * (w * 0.5f);
                var up = new Vector3(0f, h, 0f);
                verts[i * 4] = foot - r; verts[i * 4 + 1] = foot - r + up; verts[i * 4 + 2] = foot + r + up; verts[i * 4 + 3] = foot + r;
                cols[i * 4] = col; cols[i * 4 + 1] = col; cols[i * 4 + 2] = col; cols[i * 4 + 3] = col;
            }

            /// <summary>Like Set, but the top edge is shifted by lean (a flame's sway); the foot stays put.</summary>
            public void SetLean(int i, Vector3 foot, float w, float h, Vector3 right, Vector3 lean, Color col)
            {
                var r = right * (w * 0.5f);
                var up = new Vector3(0f, h, 0f) + lean;
                verts[i * 4] = foot - r; verts[i * 4 + 1] = foot - r + up; verts[i * 4 + 2] = foot + r + up; verts[i * 4 + 3] = foot + r;
                cols[i * 4] = col; cols[i * 4 + 1] = col; cols[i * 4 + 2] = col; cols[i * 4 + 3] = col;
            }

            /// <summary>Uploads this frame's positions and colours.</summary>
            public void Apply()
            {
                mesh.vertices = verts;
                mesh.colors = cols;
                mesh.RecalculateBounds();
            }
        }

        /// <summary>The horizontal "right" direction of a quad at p turned (by yaw only) to face a viewer at eye.</summary>
        public static Vector3 YawRight(Vector3 p, Vector3 eye)
        {
            var d = p - eye; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return Vector3.right;
            d = d.normalized;
            return new Vector3(d.z, 0f, -d.x);
        }

        /// <summary>A GameObject under parent with this mesh and material; shadows sets whether it casts.</summary>
        public static GameObject Piece(string name, Mesh mesh, Material mat, Transform parent, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A flat quad on y = 0 centred at the origin, w along x and d along z, UV 0..1, normal up
        /// (blob shadows, floor decals).</summary>
        public static Mesh Ground(float w, float d)
        {
            var b = new Builder();
            float x = w * 0.5f, z = d * 0.5f;
            b.Quad(new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, 0f, -z),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            return b.ToMesh("Ground");
        }

        /// <summary>An upright quad standing on y = 0, centred on x, from y 0 to h, in the local XY plane facing -z, so
        /// it is seen the right way round when looking along local +z (turn it with
        /// Quaternion.LookRotation(pos - camPos)). UVs from uvMin (bottom-left) to uvMax (top-right); normals -z.</summary>
        public static Mesh Card(float w, float h, Vector2 uvMin, Vector2 uvMax)
        {
            var b = new Builder();
            b.Card(Vector3.zero, w, h, Vector3.right, uvMin, uvMax);
            return b.ToMesh("Card");
        }

        /// <summary>Merges meshes into one, each moved, turned and scaled (null arrays mean no change).</summary>
        public static Mesh Merge(Mesh[] parts, Vector3[] pos, Quaternion[] rot, Vector3[] scale, string name)
        {
            var b = new Builder();
            for (int i = 0; i < parts.Length; i++)
                b.Add(parts[i], pos != null ? pos[i] : Vector3.zero, rot != null ? rot[i] : Quaternion.identity, scale != null ? scale[i] : Vector3.one);
            return b.ToMesh(name);
        }
    }
}
