using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>The places a fight can happen. The ones without a builder yet show the courtyard (BattleStagePlaces.Built).</summary>
    public enum StageKind { Courtyard, Jungle, Fields, Causeway, Halls, Mountains, City, Ruins, Shore, Storeroom, Tomb, Throne, Roots, Sunwheel, RopeBridge, HighPass, Gardens, Temple, BlackRiver, TwoTruths }

    /// <summary>What else a city place shows: who holds it and what has happened there. More than one may apply. (Flooded is the storeroom's, Summit the
    /// temple's, Marigold the black river's, Below the Hall of Two Truths'; School, Stars and Palace the courtyard's.)</summary>
    [System.Flags] public enum StageDress { None = 0, Festival = 1, Harbour = 2, Drums = 4, Held = 8, Upset = 16, Flooded = 32, Summit = 64, Marigold = 128, Below = 256, School = 512, Stars = 1024, Palace = 2048,
        // what the story says of a fight (1 Jan): nobody about; the lake's wild shore, a jungle river, the open sea, black reef, the invaders' boat yard; the quarry gate; a burning village; the gate of the city in the clouds; the broken aqueduct; the Plume King's nest; the black sanctuary; a store lit by moss; the stone docks of Lakamtun; a feast; the lake run low (Chapter XI); a room of bare stone, as its scene paints it; a village after the fire
        Empty = 4096, Reeds = 8192, Jungle = 16384, Sea = 32768, Reef = 65536, Boats = 131072, Quarry = 262144, Village = 524288, CloudGate = 1048576, Aqueduct = 2097152, Nest = 4194304, BlackSun = 8388608, Moss = 16777216, Docks = 33554432, Feast = 67108864, Low = 134217728, Bare = 268435456, Burned = 536870912 }   // saved looks keep the number: add new ones at the end
    public enum StageHour { Dawn, Day, Dusk, Night }
    /// <summary>What hangs in the air: nothing, mist, the smoke of a burned place, the siege (smoke and ash), or a storm
    /// (rain, gusts, far lightning: BattleStageStorm).</summary>
    public enum StageMood { Clear, Mist, Smoke, War, Storm }

    /// <summary>Where a fight happens and in what light.</summary>
    [System.Serializable]
    public struct StageChoice
    {
        public StageKind kind; public StageHour hour; public StageMood mood;
        /// <summary>A colour laid lightly over the place's light (Prism Spire: the floor's element); clear is none.</summary>
        public Color tint;
        /// <summary>The city's extras (the festival's flowers and lamps, an enemy's banners, overturned stalls...); other places ignore it.</summary>
        public StageDress dress;
        public StageChoice(StageKind k, StageHour h, StageMood m = StageMood.Clear) { kind = k; hour = h; mood = m; tint = new Color(0f, 0f, 0f, 0f); dress = StageDress.None; }
        public override string ToString() { return kind + " " + hour + " " + mood; }
    }

    /// <summary>
    /// One HD-2D battle place (the courtyard, the jungle...): what BattleStageScreen reads (light, fog, colour grade), the
    /// per-frame Tick, Dispose, and the pieces the places share: materials, merged meshes, braziers, banners, drifting motes,
    /// nature models. Everything a place makes goes through Own, so Dispose can destroy it; textures, models and other
    /// things from Resources, and the code-made textures kept between fights, are never owned.
    /// </summary>
    public abstract partial class StagePlace
    {
        /// <summary>The directional key light (its own GameObject under root).</summary>
        public Light Sun;
        /// <summary>Colour grade for RenderKit.PostFX.</summary>
        public RenderKit.Grade Grade;
        /// <summary>Linear fog colour and distances.</summary>
        public Color FogColor; public float FogStart, FogEnd;
        /// <summary>Ambient colours for RenderKit.SetAmbient.</summary>
        public Color AmbientSky, AmbientEquator, AmbientGround;
        /// <summary>Camera background behind everything.</summary>
        public Color ClearColor;

        // what the place's light does to the fighters (BattleStageScreen reads it); off in the places that aren't rebuilt yet
        /// <summary>Whether the fighters take this place's light: tint, a lit edge, a shaded side, and a shadow cast by the sun.</summary>
        public bool LightsFighters;
        /// <summary>The fighters' colour in this light; the edge the sun lights and the shade on the other side (alpha = how much); their shadow.</summary>
        public Color FighterTint = Color.white, FighterRim, FighterShade, ShadowTint;

        // ---------------------------------------------------------------- the frame: where things may stand

        // Places are laid out as the camera sees them: "side" is left-right and "depth" away from the camera, in metres
        // from the layout's centre (0, 0, 0.7), like the fighters' rows. The camera is the owner's: tilt 19°, turned 30°,
        // lens 30°, 19.5 m from (0, 1.4, 0.8). Its top edge points 4° below level, so nothing far and high is ever seen:
        // the picture ends about 6 m up at depth 6, 5.4 m at 15 and 3.7 m at 40.

        /// <summary>Where that camera rests; static cut-outs are turned to face it.</summary>
        protected static readonly Vector3 RestCamera = new Vector3(-9.22f, 7.75f, -15.17f);

        /// <summary>No prop stands in here: the rows of the owner's layout with every nudge (27 Dec: side -8.9 to 10.8,
        /// depth -4.2 to 4.5), half a figure round them, and room to land behind them. StageSpacing only slides enemies
        /// toward the heroes, so it stays inside.</summary>
        public const float ClearLeft = -10.2f, ClearRight = 12.2f, ClearNear = -4.4f, ClearFar = 5.5f;

        const float Cos30 = 0.8660254f, CentreZ = 0.7f;

        /// <summary>A stage point from side, height and depth.</summary>
        public static Vector3 At(float side, float y, float depth)
        {
            return new Vector3(side * Cos30 + depth * 0.5f, y, CentreZ - side * 0.5f + depth * Cos30);
        }

        /// <summary>How tall something in front of the fighters may be, so it stays below the nearest one's feet.</summary>
        public static float FrontHeight(float depth) { return Mathf.Max(0f, (-3.6f - depth) * 0.5f); }

        /// <summary>How high the picture reaches at a depth (metres): anything above it is out of the frame.</summary>
        public static float PictureTop(float depth) { return 7.749f - (depth + 18.351f) * 0.069927f; }

        /// <summary>A thing a place stands somewhere (kept for the tests).</summary>
        public struct Prop { public string what; public float side, depth, half, height; }

        /// <summary>Whether a prop keeps out of the fighters' way.</summary>
        public static bool Fits(Prop p)
        {
            bool beside = p.side + p.half <= ClearLeft || p.side - p.half >= ClearRight;
            if (p.depth - p.half * 0.5f >= ClearFar) return true;
            if (p.depth <= ClearNear) return p.height <= FrontHeight(p.depth) + 0.001f;
            return beside;
        }

        // ---------------------------------------------------------------- what this place owns

        readonly List<Object> owned = new List<Object>();
        readonly HashSet<Object> ownedSet = new HashSet<Object>();

        /// <summary>Marks a mesh or material this place made, to be destroyed with it.</summary>
        protected T Own<T>(T o) where T : Object
        {
            if (!ReferenceEquals(o, null) && ownedSet.Add(o)) owned.Add(o);
            return o;
        }
        /// <summary>How many things Dispose will destroy (for the tests).</summary>
        public int OwnedCount { get { return owned.Count; } }

        /// <summary>Destroys the meshes and materials this place made. The scene objects go with the screen's world.</summary>
        public void Dispose()
        {
            for (int i = 0; i < owned.Count; i++) if (owned[i] != null) Object.Destroy(owned[i]);
            owned.Clear(); ownedSet.Clear();
            glows = fire = embers = motes = null;
            StopStorm();
            flames.Clear(); cloths.Clear();
            Disposed();
        }
        /// <summary>A place drops its own batches here, so a late Tick can't touch them.</summary>
        protected virtual void Disposed() { }

        /// <summary>Called every frame; the camera-facing quads turn toward cam.</summary>
        public abstract void Tick(float time, float dt, Camera cam);

        // ---------------------------------------------------------------- materials and meshes

        protected Material Lit(Texture tex, Color c, float smooth = 0.12f, float metal = 0f) { return Own(RenderKit.Lit(tex, c, smooth, metal)); }
        protected Material Unlit(Texture tex, Color c, int queue) { return Own(RenderKit.Unlit(tex, c, queue)); }

        /// <summary>Whether the rebuilt places' shaders can be used (URP, and this device runs them).</summary>
        protected static bool StageShaders
        {
            get
            {
                if (!RenderKit.Ready) return false;
                var a = Shader.Find("Aetherweave/StageLit"); var b = Shader.Find("Aetherweave/StageGround");
                return a != null && b != null && a.isSupported && b.isSupported && Shader.Find("Aetherweave/StageWater") != null;
            }
        }

        /// <summary>The air of a rebuilt place, set before its surfaces are made: low mist (top in metres, strength, how far from the camera it starts, light through
        /// leaves), its colour, and how strongly distance softens and pales things.</summary>
        protected Vector4 airMist; protected Color mistTint = Color.white; protected float distance;
        /// <summary>Up to six fires whose light falls on the surfaces, on every quality: where they burn and how strongly (set before the surfaces are made).</summary>
        protected Vector4[] hearths; protected Color hearthTint = new Color(1f, 0.50f, 0.19f);
        /// <summary>Where Medium graphics' blur begins and is full, in metres from the camera (the fighters stand 16 to 24 m off).</summary>
        public float BlurFrom = 55f, BlurTo = 180f;

        /// <summary>Moving water (StageWater.shader). Mesh colours: red baked light, green how near a bank.</summary>
        protected Material WaterMat(Color deep, Color zenith, Color bank, Vector4 clouds)
        {
            var m = Stage("Aetherweave/StageWater", null, null, Color.white, 0f, clouds);
            m.SetVector("_P0", new Vector4(deep.r, deep.g, deep.b, 1f)); m.SetVector("_P1", new Vector4(zenith.r, zenith.g, zenith.b, 1f)); m.SetVector("_P3", new Vector4(bank.r, bank.g, bank.b, 1f));
            return m;
        }

        Material Stage(string shader, Texture tex, Texture normal, Color tint, float bump, Vector4 clouds)
        {
            var m = Own(new Material(Shader.Find(shader)));
            m.color = tint;
            if (tex != null) { m.mainTexture = tex; tex.wrapMode = TextureWrapMode.Repeat; }
            if (normal != null) { m.SetTexture("_BumpMap", normal); normal.wrapMode = TextureWrapMode.Repeat; }
            m.SetFloat("_BumpScale", normal != null ? bump : 0f);
            m.SetVector("_P2", clouds);
            if (hearths != null) for (int i = 0; i < hearths.Length && i < 6; i++) m.SetVector("_F" + i, hearths[i]);
            if (hearths != null) m.SetVector("_FT", new Vector4(hearthTint.r, hearthTint.g, hearthTint.b, 0f));
            m.SetVector("_P4", airMist); m.SetVector("_P5", new Vector4(mistTint.r, mistTint.g, mistTint.b, distance));
            return m;
        }

        /// <summary>A weathered surface (StageLit.shader): age is grime height, strength, colour change, streaks. Mesh colours paint it; their alpha is baked light.</summary>
        protected Material WornMat(Texture tex, Texture normal, Color tint, float bump, Vector4 age, Color grime, Vector4 clouds)
        {
            var m = Stage("Aetherweave/StageLit", tex, normal, tint, bump, clouds);
            m.SetVector("_P0", age); m.SetVector("_P1", new Vector4(grime.r, grime.g, grime.b, 1f));
            return m;
        }

        /// <summary>The same for leaves: cut out, seen from both sides, no grime.</summary>
        protected Material LeafMat(Texture tex, Color tint, Vector4 clouds)
        {
            var m = WornMat(tex, null, tint, 0f, new Vector4(0.1f, 0f, 0.55f, 0f), Color.white, clouds);
            m.EnableKeyword("_CUT"); m.SetFloat("_Cutoff", 0.45f); m.SetFloat("_Cull", 0f); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450;
            return m;
        }

        /// <summary>A painted ground (StageGround.shader): paving, with loose earth over it where the mesh colours say so.</summary>
        protected Material GroundMat(Texture tex, Texture normal, Texture loose, Color tint, float bump, Color earth, Vector4 mood, Vector4 clouds)
        {
            var m = Stage("Aetherweave/StageGround", tex, normal, tint, bump, clouds);
            if (loose != null) { m.SetTexture("_Tex2", loose); loose.wrapMode = TextureWrapMode.Repeat; }
            m.SetVector("_P0", mood); m.SetVector("_P1", new Vector4(earth.r, earth.g, earth.b, 1f));
            return m;
        }

        /// <summary>The event places keep their own building but wear the new surfaces: worn stone, firelight, distance (31 Dec). Set after the light, before the first surface.</summary>
        protected bool refit; protected float refitLift = 1.25f;
        protected void Refit(Near k, int quality, float clouds, Color rimLight, Color tint, float shadow) { refit = true; StartKit(k, quality, clouds); FightersTake(tint, 0.55f, 0.40f, shadow); FighterRim = rimLight; }
        /// <summary>A plain coloured surface: the old lit one, or the new worn one.</summary>
        protected Material Plainly(Texture t, Color c, float smooth) { return refit ? WornMat(t, null, new Color(c.r * refitLift, c.g * refitLift, c.b * refitLift), 0f, new Vector4(0.6f, 0.4f, 0.7f, 0.12f), new Color(0.52f, 0.46f, 0.38f), overhead) : Lit(t, c, smooth); }

        readonly Dictionary<string, Material> surfaces = new Dictionary<string, Material>();

        /// <summary>A lit material from the artist's texture (tinted), or a plain colour when the texture is missing.</summary>
        protected Material Mat(string tex, Color fallback, Color tint, float smooth, float metal, float bump)
        {
            // the same surface asked for twice is one material, so its pieces stay one mesh
            string key = tex + tint.r + "," + tint.g + "," + tint.b + "," + smooth + "," + metal + "," + bump;
            Material m;
            if (surfaces.TryGetValue(key, out m)) return m;
            var t = CityTex.Load(tex);
            if (refit && t != null) { m = Aged(tex, new Color(tint.r * refitLift, tint.g * refitLift, tint.b * refitLift), bump, 1.1f, 0.18f); surfaces[key] = m; return m; }
            m = Lit(t, t != null ? tint : fallback, smooth, metal);
            if (t != null) RenderKit.Bump(m, CityTex.LoadNormal(tex), bump);
            surfaces[key] = m;
            return m;
        }

        /// <summary>Makes a lit material alpha-cut (cut-out foliage, the round medallion) in URP Lit and legacy Standard.</summary>
        protected static void AlphaCut(Material m, float cutoff)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Mode", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = 2450;
        }

        /// <summary>A scene object with a mesh and material that belong to this place.</summary>
        protected GameObject Piece(string name, Mesh mesh, Material mat, Transform root, bool shadows)
        {
            Own(mesh); Own(mat);
            return StageMesh.Piece(name, mesh, mat, root, shadows && !overcast);
        }

        /// <summary>A batch of camera-facing quads that belongs to this place.</summary>
        protected StageMesh.QuadBatch Batch(string name, int count, Material mat, Transform root)
        {
            Own(mat);
            var q = new StageMesh.QuadBatch(name, count, mat, root);
            Own(q.Mesh);
            return q;
        }

        /// <summary>One mesh builder per material, for the still scenery.</summary>
        protected class Near
        {
            readonly Dictionary<Material, StageMesh.Builder> near = new Dictionary<Material, StageMesh.Builder>();
            readonly List<Material> order = new List<Material>();
            /// <summary>Materials whose pieces cast no shadow (small plants).</summary>
            public readonly HashSet<Material> flat = new HashSet<Material>();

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

            /// <summary>Shrinks everything gathered so far toward a point (a town made small, far below).</summary>
            public void Shrink(Vector3 to, float size)
            {
                foreach (var b in near.Values) for (int i = 0; i < b.v.Count; i++) b.v[i] = to + (b.v[i] - to) * size;
            }

            /// <summary>Moves everything gathered so far.</summary>
            public void Shift(Vector3 by) { foreach (var b in near.Values) for (int i = 0; i < b.v.Count; i++) b.v[i] += by; }

            /// <summary>Gives everything gathered so far its reflection: the same again, upside down under a floor at height y. It
            /// goes into the same meshes, so it costs no draw calls; the floor over it must let a little through.</summary>
            public void Reflect(float y)
            {
                foreach (var b in near.Values)
                {
                    int n = b.v.Count, m = b.t.Count;
                    for (int i = 0; i < n; i++) { var p = b.v[i]; p.y = 2f * y - p.y; var q = b.n[i]; q.y = -q.y; b.v.Add(p); b.n.Add(q); b.uv.Add(b.uv[i]); b.col.Add(b.col[i]); }
                    for (int i = 0; i + 2 < m; i += 3) { b.t.Add(b.t[i] + n); b.t.Add(b.t[i + 2] + n); b.t.Add(b.t[i + 1] + n); }
                }
            }

            /// <summary>Turns every builder into one mesh object.</summary>
            public void Emit(StagePlace place, string name, Transform root)
            {
                for (int i = 0; i < order.Count; i++)
                {
                    var b = near[order[i]];
                    if (b.Count == 0) continue;
                    place.Piece("Stage_" + i, b.ToMesh(name + i), order[i], root, !flat.Contains(order[i]));
                }
            }
        }

        protected void MakeSun(Transform root, int quality, Color color, float intensity, float tilt, float turn, float shadow = 0.7f)
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.Euler(tilt, turn, 0f);
            Sun = go.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.color = color;
            Sun.intensity = intensity;
            sunTilt = tilt; sunTurn = turn;
            RenderKit.SunShadows(Sun, quality, Settings.BatterySaver, shadow);
        }

        // ---------------------------------------------------------------- tuned by hand (Battle Stage Lab)

        float sunTilt, sunTurn;
        /// <summary>The light the code gave this place, before anything saved was put over it.</summary>
        public StageLight CodeLight { get; private set; }

        /// <summary>Right after a place has set its light: a look saved for exactly this place, hour and air replaces it.</summary>
        protected void TakeSavedLight(StageChoice c)
        {
            if (c.mood == StageMood.Storm) StormLight(c);
            CodeLight = ReadLight();
            var looks = BattleStageLooks.Current;
            var saved = looks != null ? looks.LightFor(c) : null;
            if (saved != null) Use(saved);
        }

        StageLight ReadLight()
        {
            var g = Grade;
            return new StageLight
            {
                sun = Sun != null ? Sun.color : Color.white, sunStrength = Sun != null ? Sun.intensity : 0f, sunTilt = sunTilt, sunTurn = sunTurn,
                ambientSky = AmbientSky, ambientSides = AmbientEquator, ambientGround = AmbientGround,
                fog = FogColor, fogStart = FogStart, fogEnd = FogEnd, background = ClearColor,
                exposure = g.exposure, contrast = g.contrast, saturation = g.saturation, temperature = g.temperature, tint = g.tint,
                bloom = g.bloom, bloomThreshold = g.bloomThreshold, vignette = g.vignette, splitBalance = g.splitBalance,
                filter = g.filter, shadowTone = g.splitShadows, highlightTone = g.splitHighlights
            };
        }

        /// <summary>Puts a light on this place (the screen then reads fog, ambient and grade from it again).</summary>
        public void Use(StageLight l)
        {
            if (l == null) return;
            flashAdded = 0f;
            if (Sun != null) { Sun.color = l.sun; Sun.intensity = l.sunStrength; Sun.transform.rotation = Quaternion.Euler(l.sunTilt, l.sunTurn, 0f); }
            AmbientSky = l.ambientSky; AmbientEquator = l.ambientSides; AmbientGround = l.ambientGround;
            FogColor = l.fog; FogStart = l.fogStart; FogEnd = Mathf.Max(l.fogStart + 1f, l.fogEnd); ClearColor = l.background;
            Grade = new RenderKit.Grade
            {
                exposure = l.exposure, contrast = l.contrast, saturation = l.saturation, temperature = l.temperature, tint = l.tint,
                bloom = l.bloom, bloomThreshold = l.bloomThreshold, vignette = l.vignette, splitBalance = l.splitBalance,
                filter = l.filter, splitShadows = l.shadowTone, splitHighlights = l.highlightTone
            };
        }

        /// <summary>A prop placed by hand, as it came out: its size, whether its model exists, whether it's out of the way.</summary>
        public struct Placed { public Prop box; public bool found, fits; }
        /// <summary>The props placed by hand, in the asset's order.</summary>
        public readonly List<Placed> Extras = new List<Placed>();

        /// <summary>The size of a prop placed by hand. False (and nothing is built) when there is no such model.</summary>
        public static bool Box(StageProp p, out Prop box) { return Box(p, p != null && !Shared(p.model) ? ReadModel(p.model) : null, out box); }

        static bool Shared(string model) { return model == "Brazier" || model == "Banner" || model == "Leaves"; }

        static bool Box(StageProp p, List<ModelPart> parts, out Prop box)
        {
            box = new Prop { what = p != null ? p.model : "" };
            if (p == null) return false;
            box.side = p.side; box.depth = p.depth; box.height = p.height;
            if (p.height <= 0f) return false;
            if (p.model == "Brazier") { box.half = 0.6f * p.height / BrazierTall; return true; }
            if (p.model == "Banner") { box.height = Mathf.Max(BannerLeast, p.height); box.half = 2f; return true; }
            if (p.model == "Leaves") { box.half = p.height * 0.6f; return true; }
            float top, wide; Measure(parts, out top, out wide);
            if (top < 0.0001f) return false;
            box.half = wide * 0.5f * p.height / top;
            return true;
        }

        const float BrazierTall = 2.2f, BannerLeast = 4f;   // a brazier's own height; a banner's cloth is 3.2 m long
        Material bed;

        /// <summary>Merges the props placed by hand in with the place's own scenery, before it becomes meshes.</summary>
        protected void AddSavedProps(Near k, Transform root, StageKind place, int quality)
        {
            var looks = BattleStageLooks.Current;
            var list = looks != null ? looks.PropsFor(place) : null;
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                Prop box;
                bool found = Box(p, p != null && !Shared(p.model) ? Model(p.model) : null, out box);
                Extras.Add(new Placed { box = box, found = found, fits = found && Fits(box) });
                if (!found) continue;
                var at = At(p.side, 0f, p.depth);
                if (p.model == "Brazier" || p.model == "Banner")
                {
                    var stone = Mat("temple_stone_dark", new Color(0.40f, 0.36f, 0.33f), Color.white, 0.1f, 0f, 1f);
                    var gold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), Color.white, 0.55f, 0.8f, 0.6f);
                    if (p.model == "Brazier")
                    {
                        if (bed == null) { bed = Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f); RenderKit.Emit(bed, new Color(3.2f, 1.45f, 0.35f)); }
                        Brazier(k, root, at, p.height / BrazierTall, stone, gold, bed, 1f, quality >= 2, i * 1.7f);
                    }
                    else Banner(k, root, at, box.height, p.turn > 180f ? -1f : 1f, stone, gold,
                        Mat("wood_planks", new Color(0.45f, 0.30f, 0.20f), Color.white, 0.1f, 0f, 0.6f), Mat("banner_fabric_red", new Color(0.70f, 0.13f, 0.10f), Color.white, 0.05f, 0f, 0.6f), i * 1.3f);
                }
                else if (p.model == "Leaves")
                {
                    if (clump == null) { var t = CityTex.Load("foliage_frond"); clump = Lit(t != null ? t : CityTex.Frond(), new Color(0.80f, 0.92f, 0.74f), 0.05f); AlphaCut(clump, 0.45f); k.flat.Add(clump); }
                    k[clump].Card(at, p.height * 1.2f, p.height, StageMesh.YawRight(at, RestCamera), Vector2.zero, Vector2.one);
                }
                else Nature(k, p.model, at, p.turn, p.height, 0f, !p.model.StartsWith("Fern") && !p.model.StartsWith("Bush") && !p.model.StartsWith("Plant"));
            }
        }
        Material clump;

        // ---------------------------------------------------------------- nature models

        /// <summary>A model's parts as plain arrays, in the model's own space.</summary>
        class ModelPart { public Vector3[] v, n; public Vector2[] uv; public int[] t; public Material src; }
        readonly Dictionary<string, List<ModelPart>> models = new Dictionary<string, List<ModelPart>>();
        readonly Dictionary<Texture, Material> modelMats = new Dictionary<Texture, Material>();
        readonly Dictionary<Color, Material> modelFlat = new Dictionary<Color, Material>();
        /// <summary>Tints the textured nature models to suit the place.</summary>
        protected Color modelTint = Color.white;
        /// <summary>In the rebuilt places: the nature models get their surfaces too, with this drifting shade.</summary>
        protected bool modelsWorn; protected Vector4 modelClouds;
        readonly HashSet<Material> casts = new HashSet<Material>();

        List<ModelPart> Model(string name)
        {
            List<ModelPart> parts;
            if (!models.TryGetValue(name, out parts)) models[name] = parts = ReadModel(name);
            return parts;
        }

        static List<ModelPart> ReadModel(string name)
        {
            var parts = new List<ModelPart>();
            if (string.IsNullOrEmpty(name)) return parts;
            var prefab = Resources.Load<GameObject>("Models/Nature/" + name);
            if (prefab == null) return parts;
            var top = prefab.transform;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>();
                if (mesh == null || mr == null) continue;
                var v = mesh.vertices; var n = mesh.normals; var uv = mesh.uv;
                if (v == null || v.Length == 0) continue;
                // relative to the model's top object, whose own turn and size the 3D Lodge ignores too (PlaceNature)
                for (int i = 0; i < v.Length; i++) v[i] = top.InverseTransformPoint(mf.transform.TransformPoint(v[i]));
                for (int i = 0; n != null && i < n.Length; i++) n[i] = top.InverseTransformDirection(mf.transform.TransformDirection(n[i])).normalized;
                var mats = mr.sharedMaterials;
                for (int s = 0; s < mesh.subMeshCount; s++)
                    parts.Add(new ModelPart { v = v, n = n, uv = uv, t = mesh.GetTriangles(s), src = mats != null && mats.Length > 0 ? mats[Mathf.Min(s, mats.Length - 1)] : null });
            }
            return parts;
        }

        /// <summary>The game's own lit material for a model's (as LodgeCityNature does it), one per texture.</summary>
        Material ModelMat(Near k, Material src, bool shadows)
        {
            var tex = src != null ? src.mainTexture : null;
            Material m;
            if (tex == null)
            {
                var c = src != null ? src.color : Color.white;
                if (!modelFlat.TryGetValue(c, out m)) modelFlat[c] = m = Lit(null, c);
            }
            else if (!modelMats.TryGetValue(tex, out m))
            {
                string n = (src.name + " " + tex.name).ToLowerInvariant();
                bool leafy = n.Contains("leaf") || n.Contains("leaves") || n.Contains("flower") || n.Contains("grass") || n.Contains("fern") || n.Contains("plant");
                if (modelsWorn) m = leafy ? LeafMat(tex, modelTint, modelClouds) : WornMat(tex, null, modelTint, 0f, new Vector4(1.2f, 0.5f, 0.9f, 0.12f), new Color(0.55f, 0.62f, 0.40f), modelClouds);
                else { m = Lit(tex, modelTint); if (leafy) AlphaCut(m, 0.45f); }
                modelMats[tex] = m;
            }
            // one material is one mesh: it casts as soon as one of its plants should
            if (shadows) { casts.Add(m); k.flat.Remove(m); } else if (!casts.Contains(m)) k.flat.Add(m);
            return m;
        }

        /// <summary>A model's height above its foot and its width, in its own units.</summary>
        static void Measure(List<ModelPart> parts, out float top, out float wide)
        {
            top = 0f; wide = 0f;
            if (parts == null) return;
            foreach (var p in parts) foreach (var v in p.v) { top = Mathf.Max(top, v.y); wide = Mathf.Max(wide, Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.z)) * 2f); }
        }

        /// <summary>Merges a nature model in, scaled to a height (and no wider than maxWidth). False if it isn't there.</summary>
        protected bool Nature(Near k, string name, Vector3 at, float yaw, float height, float maxWidth = 0f, bool shadows = true)
        {
            var parts = Model(name);
            float top, wide; Measure(parts, out top, out wide);
            if (top < 0.0001f) return false;
            float s = height / top;
            if (maxWidth > 0f && wide * s > maxWidth) s = maxWidth / wide;
            foreach (var p in parts) k[ModelMat(k, p.src, shadows)].Add(p.v, p.n, p.uv, p.t, at, Quaternion.Euler(0f, yaw, 0f), s);
            return true;
        }

        // ---------------------------------------------------------------- the city on the lake

        /// <summary>The island city seen across the water: isles are centre x, z, width, depth; roads are causeways, from x, z
        /// to x, z and a width; tall scales the houses' height. Four meshes in all.</summary>
        protected void IslandCity(Transform root, float[,] isles, float[,] roads, int seed, float tall = 1f)
        {
            var plaster = Mat("plaster_wall", new Color(0.93f, 0.89f, 0.80f), Color.white, 0.08f, 0f, 0.4f);
            var red = Mat("roof_red", new Color(0.66f, 0.20f, 0.14f), Color.white, 0.12f, 0f, 0.4f);
            var stone = Mat("plaza_stone", new Color(0.68f, 0.62f, 0.54f), Color.white, 0.1f, 0f, 0.4f);
            var green = Mat("grass_chinampa", new Color(0.45f, 0.55f, 0.30f), Color.white, 0.05f, 0f, 0.4f);
            var bP = new StageMesh.Builder(); var bR = new StageMesh.Builder(); var bS = new StageMesh.Builder(); var bG = new StageMesh.Builder();
            var r = new System.Random(seed);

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
                        float hw = 4f + (float)r.NextDouble() * 4f, hd = 4f + (float)r.NextDouble() * 2.5f, hh = (3f + (float)r.NextDouble() * 3f) * tall;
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

            for (int i = 0; i < roads.GetLength(0); i++)
                Causeway(bS, new Vector3(roads[i, 0], 0f, roads[i, 1]), new Vector3(roads[i, 2], 0f, roads[i, 3]), roads[i, 4]);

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

        /// <summary>A lumpy half-buried stone.</summary>
        protected static void Stone(StageMesh.Builder b, Vector3 at, float r, float h, int seed)
        {
            const int Seg = 9, Rings = 4;
            var dice = new System.Random(seed * 31 + 5);
            var p = new Vector3[Rings + 1, Seg];
            for (int y = 0; y <= Rings; y++)
                for (int x = 0; x < Seg; x++)
                {
                    float el = y / (float)Rings * Mathf.PI * 0.5f, a = x * 2f * Mathf.PI / Seg, k = y == Rings ? 1f : 0.86f + (float)dice.NextDouble() * 0.28f;
                    p[y, x] = at + new Vector3(Mathf.Sin(a) * Mathf.Cos(el) * r * k, Mathf.Sin(el) * h * Mathf.Min(1f, k) - 0.05f, Mathf.Cos(a) * Mathf.Cos(el) * r * k);
                }
            for (int y = 0; y < Rings; y++)
                for (int x = 0; x < Seg; x++)
                {
                    int x1 = (x + 1) % Seg;
                    float u0 = x * 0.5f, u1 = (x + 1) * 0.5f, v0 = y * 0.35f, v1 = (y + 1) * 0.35f;
                    b.Quad(p[y, x1], p[y + 1, x1], p[y + 1, x], p[y, x], new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1), new Vector2(u0, v0));
                }
        }

        /// <summary>Something that drifts: a leaf, a firefly, a bank of mist, a glint (p is side, height, depth).</summary>
        protected class Drift { public Vector3 p; public float speed, phase, size; }

        /// <summary>Banks of mist sliding past, left to right, fading in and out at the sides.</summary>
        protected static void MistBanks(StageMesh.QuadBatch batch, Drift[] banks, float time, Vector3 eye, float strength)
        {
            for (int i = 0; i < banks.Length; i++)
            {
                var f = banks[i];
                float s = -26f + Mathf.Repeat(f.p.x + 26f + time * f.speed, 56f);
                var at = At(s, f.p.y, f.p.z);
                float a = strength * Mathf.Clamp01((s + 26f) / 8f) * Mathf.Clamp01((30f - s) / 8f);
                batch.Set(i, at, f.size, f.size * 0.25f, StageMesh.YawRight(at, eye), new Color(0.92f, 0.97f, 0.96f, a));
            }
            batch.Apply();
        }

        // ---------------------------------------------------------------- braziers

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
        [NoAutoStaticsCleanup] static readonly float[] LayerW = { 0.95f, 0.5f, 0.68f, 0.36f };
        [NoAutoStaticsCleanup] static readonly float[] LayerH = { 1.25f, 0.85f, 0.98f, 0.55f };
        [NoAutoStaticsCleanup] static readonly float[] LayerX = { 0f, 0.24f, -0.06f, 0f };
        [NoAutoStaticsCleanup] static readonly Color[] LayerTint =
        {
            new Color(1f, 0.46f, 0.16f, 0.80f),   // deep orange back
            new Color(1f, 0.60f, 0.22f, 0.80f),   // a side tongue (swaps sides slowly)
            new Color(1f, 0.84f, 0.42f, 0.90f),   // yellow middle
            new Color(1f, 0.97f, 0.86f, 0.95f)    // pale hot core
        };
        int embersPer;
        readonly List<Flame> flames = new List<Flame>();
        StageMesh.QuadBatch glows, fire, embers;

        /// <summary>A brazier: plinth, pillar, bronze bowl, flickering fire, glow (and a point light when asked).</summary>
        protected void Brazier(Near k, Transform root, Vector3 at, float scale, Material stone, Material metal, Material bed, float bright, bool light, float phase, float strength = 1f)
        {
            float s = scale;
            k[stone].Box(at + new Vector3(0f, 0.15f * s, 0f), new Vector3(1.2f, 0.3f, 1.2f) * s, Quaternion.identity, 1.5f);
            k[stone].Box(at + new Vector3(0f, 0.95f * s, 0f), new Vector3(0.7f, 1.3f, 0.7f) * s, Quaternion.identity, 1.5f);
            k[stone].Box(at + new Vector3(0f, 1.67f * s, 0f), new Vector3(1.05f, 0.15f, 1.05f) * s, Quaternion.identity, 1.5f);
            k[metal].Frustum(at + new Vector3(0f, 1.74f * s, 0f), 0.35f * s, 0.85f * s, 0.45f * s, 12, 1f, false, Quaternion.identity);
            k[metal].Frustum(at + new Vector3(0f, 2.13f * s, 0f), 0.86f * s, 0.92f * s, 0.08f * s, 12, 1f, false, Quaternion.identity);
            k[bed].Frustum(at + new Vector3(0f, 2.1f * s, 0f), 0.8f * s, 0.8f * s, 0.04f * s, 12, 1f, true, Quaternion.identity);

            // the flames themselves are soft camera-facing sprites in shared batches (FireEffects / TickFires); they stand
            // a little below the ember bed so their soft feet hide in the bowl
            var f = new Flame { foot = at + new Vector3(0f, 2.0f * s, 0f), scale = s, bright = bright, phase = phase };
            if (light)
            {
                var lg = new GameObject("BrazierLight");
                lg.transform.SetParent(root, false);
                lg.transform.localPosition = at + new Vector3(0f, 2.8f * s, 0f);
                f.light = lg.AddComponent<Light>();
                f.light.type = LightType.Point;
                f.light.color = new Color(1f, 0.62f, 0.3f);
                f.light.range = 6f * (0.5f + 0.5f * strength);
                f.baseIntensity = 1.6f * strength;
                f.light.intensity = f.baseIntensity;
            }
            flames.Add(f);
        }

        /// <summary>A campfire: a ring of stones, crossed logs, the same fire as a brazier's.</summary>
        protected void Campfire(Near k, Transform root, Vector3 at, float scale, Material stone, Material wood, Material bed, bool light, float phase)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2f * Mathf.PI / 9f;
                Stone(k[stone], at + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (0.72f * scale), 0.2f * scale, 0.2f * scale, i + 3);
            }
            for (int i = 0; i < 4; i++)
                k[wood].Frustum(at + Quaternion.Euler(0f, i * 90f + 20f, 0f) * new Vector3(0f, 0.04f, 0.5f * scale), 0.09f * scale, 0.07f * scale, 0.72f * scale, 6, 1f, true, Quaternion.Euler(0f, i * 90f + 20f, 0f) * Quaternion.Euler(-58f, 0f, 0f));
            k[bed].Frustum(at, 0.5f * scale, 0.4f * scale, 0.07f, 10, 1f, true, Quaternion.identity);
            var f = new Flame { foot = at + new Vector3(0f, 0.05f, 0f), scale = 1.25f * scale, bright = 1f, phase = phase };
            if (light)
            {
                var lg = new GameObject("CampfireLight");
                lg.transform.SetParent(root, false);
                lg.transform.localPosition = at + new Vector3(0f, 1.2f, 0f);
                f.light = lg.AddComponent<Light>();
                f.light.type = LightType.Point; f.light.color = new Color(1f, 0.62f, 0.3f); f.light.range = 10f;
                f.baseIntensity = 3.2f; f.light.intensity = f.baseIntensity;
            }
            flames.Add(f);
        }

        /// <summary>A bare fire with nothing under it (something burning).</summary>
        protected void Blaze(Vector3 at, float scale, float phase) { flames.Add(new Flame { foot = at, scale = scale, bright = 1f, phase = phase }); }

        /// <summary>The batches for the braziers' fires, once they all stand.</summary>
        protected void FireEffects(Transform root, int quality)
        {
            // a warm halo behind (3050), the flame sprites (3051, back to front per brazier) and the rising embers (3052),
            // all from textures made here so they never depend on the UI sprites
            if (flames.Count == 0) return;
            var dot = SoftDotTexture();
            glows = Batch("BrazierGlows", flames.Count, Unlit(dot, Color.white, 3050), root);
            fire = Batch("BrazierFlames", flames.Count * LayerW.Length, Unlit(FlameTexture(), Color.white, 3051), root);
            embersPer = quality == 0 ? 3 : 6;
            embers = Batch("BrazierEmbers", flames.Count * embersPer, Unlit(dot, Color.white, 3052), root);
        }

        // ---------------------------------------------------------------- banners

        /// <summary>A hanging cloth that sways gently from its top edge.</summary>
        class Cloth { public Transform t; public float phase; }
        readonly List<Cloth> cloths = new List<Cloth>();

        /// <summary>A banner pole with a crossbar and a hanging cloth; side -1 hangs the cloth to the left of the pole.</summary>
        protected void Banner(Near k, Transform root, Vector3 at, float height, float side, Material stone, Material metal, Material wood, Material cloth, float phase)
        {
            k[stone].Box(at + new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.6f, 0.8f), Quaternion.identity, 1.5f);
            k[wood].Frustum(at + new Vector3(0f, 0.6f, 0f), 0.13f, 0.1f, height - 0.6f, 8, 1f, false, Quaternion.identity);
            k[metal].Frustum(at + new Vector3(0f, height, 0f), 0.16f, 0.01f, 0.45f, 8, 1f, false, Quaternion.identity);
            float barX = side * 0.95f;
            k[metal].Box(at + new Vector3(barX, height - 0.35f, 0f), new Vector3(2.1f, 0.12f, 0.12f), Quaternion.identity, 1f);

            // the cloth hangs from its top edge (pivot at the crossbar) so it can sway
            var cb = new StageMesh.Builder();
            const float w = 1.6f, len = 3.2f;
            cb.Box(new Vector3(0f, -len * 0.5f, 0f), new Vector3(w, len, 0.04f), Quaternion.identity, 1.6f);
            var go = Piece("BannerCloth", cb.ToMesh("BannerCloth"), cloth, root, true);
            go.transform.localPosition = at + new Vector3(barX, height - 0.42f, 0.02f);
            cloths.Add(new Cloth { t = go.transform, phase = phase });
            // a gold weight bar along the bottom hem
            k[metal].Box(at + new Vector3(barX, height - 0.42f - len, 0.02f), new Vector3(w + 0.1f, 0.08f, 0.08f), Quaternion.identity, 1f);
        }

        // ---------------------------------------------------------------- motes

        System.Random rng = new System.Random(2026);
        protected float Rand(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        StageMesh.QuadBatch motes;
        Vector3[] motePos;
        float[] moteSpeed, motePhase, moteSize;
        /// <summary>The colour of the motes over the battle floor; moteFall makes them sink (ash) instead of rise.</summary>
        protected Color moteTint = new Color(1f, 0.85f, 0.45f);
        protected bool moteFall;

        protected void MakeMotes(Transform root, int count, Texture soft)
        {
            if (overcast) return;                 // the rain takes their place
            motePos = new Vector3[count]; moteSpeed = new float[count]; motePhase = new float[count]; moteSize = new float[count];
            for (int i = 0; i < count; i++)
            {
                motePos[i] = new Vector3(Rand(-14f, 14f), Rand(0f, 7f), Rand(-6f, 10f));
                moteSpeed[i] = Rand(0.18f, 0.45f);
                motePhase[i] = Rand(0f, 6.28f);
                moteSize[i] = Rand(0.07f, 0.17f);
            }
            motes = Batch("Motes", count, Unlit(soft, Color.white, 3060), root);
        }

        // ---------------------------------------------------------------- code-made textures (kept between fights)

        /// <summary>A cheap repeatable 0..1 hash (ember scatter).</summary>
        protected static float Hash(float n)
        {
            float x = Mathf.Sin(n * 12.9898f + 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        [AutoStaticsCleanup] static Texture2D flameTex, dotTex;

        /// <summary>0 below e0, 1 above e1, a smooth S between (GLSL smoothstep).</summary>
        static float Edge(float e0, float e1, float x)
        {
            float u = Mathf.Clamp01((x - e0) / (e1 - e0));
            return u * u * (3f - 2f * u);
        }

        /// <summary>A soft teardrop flame (64 × 128, made once): white-hot core → yellow → orange toward the edges,
        /// alpha fading softly at the sides, the round foot and the pointed tip.</summary>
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
        protected static Texture2D SoftDotTexture()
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

        // ---------------------------------------------------------------- per frame

        /// <summary>The braziers, the banners and the motes.</summary>
        protected void TickShared(float time, float dt, Vector3 camPos)
        {
            TickStorm(time, dt, camPos);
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
                        float sway = (Mathf.Sin(time * (2.2f + L * 0.7f) + pl) * 0.07f + nw * 0.12f) * s * (L == 3 ? 0.5f : 1f) * Gust;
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
                c.t.localRotation = Quaternion.Euler(Mathf.Sin(time * 0.9f + c.phase) * 3f * Gust, 0f, Mathf.Sin(time * 0.6f + c.phase * 1.3f) * 1.5f * Gust + GustLean * 7f);
            }

            if (motes != null)
            {
                for (int i = 0; i < motePos.Length; i++)
                {
                    var p = motePos[i];
                    p.y += (moteFall ? -moteSpeed[i] : moteSpeed[i]) * dt;
                    if (p.y > 7f) p = new Vector3(Rand(-14f, 14f), 0f, Rand(-6f, 10f));
                    else if (p.y < 0f) p = new Vector3(Rand(-14f, 14f), 7f, Rand(-6f, 10f));
                    motePos[i] = p;
                    float ph = motePhase[i];
                    var at = p + new Vector3(Mathf.Sin(time * 0.7f + ph) * 0.35f, 0f, Mathf.Cos(time * 0.5f + ph) * 0.2f);
                    // fade in from the floor and out near the top
                    float edge = Mathf.Clamp01(p.y / 0.8f) * Mathf.Clamp01((7f - p.y) / 1.2f);
                    float a = (0.35f + 0.35f * Mathf.Sin(time * 2.1f + ph * 2f)) * edge;
                    float sz = moteSize[i];
                    motes.Set(i, at - new Vector3(0f, sz * 0.5f, 0f), sz, sz, StageMesh.YawRight(at, camPos), new Color(moteTint.r, moteTint.g, moteTint.b, a));
                }
                motes.Apply();
            }
        }
    }
}
