using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>The arenas of the Battle Simulation Prototype.</summary>
    public enum ProtoArena { SunTemple, Desert, Forest, Summit, Jungle, ShatteredArches, SkyIsles, Duskwood, RootHollow, NightLoom }

    /// <summary>The time of day the arena is lit for.</summary>
    public enum ProtoTime { Noon, Dusk, Night }

    /// <summary>The prototype's own settings, kept on the device (nothing in the save file).</summary>
    public static class ProtoSettings
    {
        /// <summary>The battle map picked in the menu (an id from battle_maps.json); "" uses the file's start map.</summary>
        public static string MapId { get { return PlayerPrefs.GetString("aw.proto.map", ""); } set { PlayerPrefs.SetString("aw.proto.map", value); } }
        /// <summary>-1 uses the map's own time of day; 0, 1, 2 force Noon, Dusk or Night.</summary>
        public static int TimeOverride { get { return Mathf.Clamp(PlayerPrefs.GetInt("aw.proto.timeOverride", -1), -1, 2); } set { PlayerPrefs.SetInt("aw.proto.timeOverride", value); } }
        /// <summary>0 = the map's normal fight, 1 = its boss fight.</summary>
        public static int Stage { get { return Mathf.Clamp(PlayerPrefs.GetInt("aw.proto.stage", 0), 0, 1); } set { PlayerPrefs.SetInt("aw.proto.stage", value); } }
        /// <summary>Camera turn speed, 0.5 to 2.</summary>
        public static float Sensitivity { get { return Mathf.Clamp(PlayerPrefs.GetFloat("aw.proto.sens", 1f), 0.5f, 2f); } set { PlayerPrefs.SetFloat("aw.proto.sens", value); } }
        /// <summary>0 = Low (no reflections, few particles), 1 = Medium, 2 = High.</summary>
        public static int Quality { get { return Settings.AutoQuality ? DeviceTier.Level : Mathf.Clamp(PlayerPrefs.GetInt("aw.proto.quality", Application.isMobilePlatform ? 1 : 2), 0, 2); } set { PlayerPrefs.SetInt("aw.proto.quality", value); Settings.AutoQuality = false; } }
        /// <summary>Battle speed: 1, 1.5 or 2 (the ×2 button doubles it again).</summary>
        public static float BattleSpeed { get { return Mathf.Clamp(PlayerPrefs.GetFloat("aw.proto.speed", 1f), 1f, 2f); } set { PlayerPrefs.SetFloat("aw.proto.speed", value); } }

        public static string ArenaName(ProtoArena a)
        {
            switch (a)
            {
                case ProtoArena.Desert: return "Sunscorch Ruins";
                case ProtoArena.Forest: return "Whisperleaf Glade";
                case ProtoArena.Summit: return "Skyfang Summit";
                case ProtoArena.Jungle: return "Jade Serpent Temple";
                case ProtoArena.ShatteredArches: return "The Shattered Arches";
                case ProtoArena.SkyIsles: return "Skyreach Isles";
                case ProtoArena.Duskwood: return "Duskwood";
                case ProtoArena.RootHollow: return "Serpent Root Hollows";
                case ProtoArena.NightLoom: return "The Loom of Night";
                default: return "Sun Temple";
            }
        }

        public static string ArenaBlurb(ProtoArena a)
        {
            switch (a)
            {
                case ProtoArena.Desert: return "Broken sandstone walls in the dunes, mesas on the horizon, drifting sand.";
                case ProtoArena.Forest: return "A ring of standing stones in a forest clearing, with a still pond that mirrors the trees.";
                case ProtoArena.Summit: return "A stepped pyramid above the clouds among snowy peaks, with serpent statues.";
                case ProtoArena.Jungle: return "A mossy temple floor ringed by a reflecting moat, with a great pyramid in the jungle.";
                case ProtoArena.ShatteredArches: return "A ring of broken arches, ivy and still pools, with a fallen gateway at the top of a stair.";
                case ProtoArena.SkyIsles: return "The top of a floating island with a brass rail, turning gears and a rope bridge to a market isle.";
                case ProtoArena.Duskwood: return "A dark glade of twisted trees, glowing mushrooms, lanterns, mist and a black pool.";
                case ProtoArena.RootHollow: return "A cavern of giant roots and glowworms, with crystals and drowned roots around the floor.";
                case ProtoArena.NightLoom: return "An obsidian mirror floor among giant spools, threads running up to a great loom and orrery.";
                default: return "The round temple arena with braziers and a polished floor that reflects the fight.";
            }
        }
    }

    /// <summary>Arenas, time of day, the living background and floor reflections for the 3D prototype.</summary>
    public partial class Battle3DScreen
    {
        GameObject env;                     // everything that belongs to the arena (rebuilt when the arena changes)
        ProtoArena arena;
        ProtoTime timeOfDay;
        Look look;
        Light sunLight, fillLight;
        float torchBase = 1.25f;
        ScriptableObject post;   // the time-of-day colour grade (destroyed with the arena)
        const int WaterLayer = 4;           // Unity's built-in "Water" layer: the reflection camera leaves it out

        /// <summary>The colours and light of one arena at one time of day.</summary>
        struct Look
        {
            public Color zenith, horizon, fog, ambient, sun, fill, glow;
            public float sunInt, fillInt, sunPitch, sunYaw, fogStart, fogEnd, torch, glowSize;
            public bool stars;
        }

        static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }

        static Look LookFor(ProtoArena a, ProtoTime t)
        {
            var l = new Look();
            switch (t)
            {
                case ProtoTime.Noon:
                    l.zenith = C(64, 128, 214); l.horizon = C(226, 222, 206); l.fog = C(214, 214, 204); l.ambient = C(112, 110, 106);
                    l.sun = C(255, 244, 222); l.sunInt = 0.85f; l.sunPitch = 62f; l.sunYaw = -30f;
                    l.fill = C(150, 170, 220); l.fillInt = 0.3f; l.glow = C(255, 250, 225); l.glowSize = 34f;
                    l.fogStart = 40f; l.fogEnd = 170f; l.torch = 0.55f;
                    break;
                case ProtoTime.Night:
                    l.zenith = C(8, 12, 34); l.horizon = C(34, 44, 84); l.fog = C(26, 32, 62); l.ambient = C(44, 52, 86);
                    l.sun = C(150, 176, 255); l.sunInt = 0.38f; l.sunPitch = 30f; l.sunYaw = 160f;
                    l.fill = C(70, 80, 140); l.fillInt = 0.2f; l.glow = C(210, 224, 255); l.glowSize = 16f;
                    l.fogStart = 24f; l.fogEnd = 120f; l.torch = 1.9f; l.stars = true;
                    break;
                default:   // dusk
                    l.zenith = C(42, 52, 104); l.horizon = C(236, 150, 96); l.fog = C(214, 140, 104); l.ambient = C(120, 96, 92);
                    l.sun = C(255, 204, 156); l.sunInt = 1.0f; l.sunPitch = 14f; l.sunYaw = 200f;
                    l.fill = C(120, 140, 220); l.fillInt = 0.35f; l.glow = C(255, 214, 140); l.glowSize = 70f;
                    l.fogStart = 30f; l.fogEnd = 140f; l.torch = 1.25f;
                    break;
            }
            // each place colours its sky a little differently
            switch (a)
            {
                case ProtoArena.Desert:
                    if (t == ProtoTime.Noon) { l.horizon = C(244, 222, 176); l.fog = C(236, 214, 170); l.zenith = C(58, 132, 222); l.sunInt = 0.9f; l.ambient = C(118, 108, 94); }
                    if (t == ProtoTime.Dusk) { l.horizon = C(250, 140, 74); l.fog = C(226, 132, 86); }
                    break;
                case ProtoArena.Forest:
                    if (t == ProtoTime.Noon) { l.horizon = C(206, 226, 228); l.fog = C(178, 204, 190); l.ambient = C(100, 112, 96); l.fogEnd = 120f; }
                    if (t == ProtoTime.Dusk) { l.horizon = C(232, 156, 120); l.fog = C(150, 120, 110); l.fogEnd = 110f; }
                    if (t == ProtoTime.Night) { l.fog = C(20, 30, 44); l.fogEnd = 90f; }
                    break;
                case ProtoArena.Summit:
                    l.zenith = Color.Lerp(l.zenith, C(20, 60, 170), 0.4f);
                    if (t == ProtoTime.Noon) { l.horizon = C(214, 232, 248); l.fog = C(214, 230, 244); l.fogStart = 70f; l.fogEnd = 260f; }
                    if (t == ProtoTime.Dusk) { l.horizon = C(246, 160, 130); l.fog = C(226, 160, 150); l.fogStart = 60f; l.fogEnd = 240f; }
                    if (t == ProtoTime.Night) { l.fogStart = 60f; l.fogEnd = 220f; }
                    break;
                case ProtoArena.Jungle:
                    if (t == ProtoTime.Noon) { l.horizon = C(196, 222, 196); l.fog = C(168, 200, 168); l.ambient = C(96, 112, 92); l.fogStart = 26f; l.fogEnd = 110f; }
                    if (t == ProtoTime.Dusk) { l.horizon = C(236, 150, 140); l.fog = C(170, 120, 120); l.fogStart = 22f; l.fogEnd = 100f; }
                    if (t == ProtoTime.Night) { l.fog = C(18, 34, 40); l.fogStart = 18f; l.fogEnd = 85f; }
                    break;
            }
            switch (a)
            {
                case ProtoArena.SkyIsles:
                    l.zenith = Color.Lerp(l.zenith, C(30, 90, 200), 0.35f);
                    if (t == ProtoTime.Noon) { l.horizon = C(206, 228, 250); l.fog = C(206, 226, 248); }
                    l.fogStart = 80f; l.fogEnd = 300f;
                    break;
                case ProtoArena.Duskwood:
                    if (t == ProtoTime.Noon) { l.horizon = C(170, 170, 180); l.fog = C(120, 120, 130); l.ambient = C(80, 84, 90); l.sunInt = 0.6f; }
                    if (t == ProtoTime.Dusk) { l.horizon = C(160, 100, 130); l.fog = C(90, 64, 96); l.ambient = C(70, 60, 80); }
                    if (t == ProtoTime.Night) { l.fog = C(34, 26, 54); l.ambient = C(40, 36, 64); }
                    l.fogStart = 14f; l.fogEnd = 70f; l.torch = Mathf.Max(l.torch, 1.5f);
                    break;
                case ProtoArena.RootHollow:
                    // underground: the time of day only tints the light that falls through the cracks
                    l.zenith = C(14, 18, 20); l.horizon = C(36, 40, 40); l.fog = C(16, 30, 32); l.ambient = C(52, 70, 70);
                    l.sun = t == ProtoTime.Noon ? C(220, 230, 210) : t == ProtoTime.Dusk ? C(240, 170, 130) : C(120, 150, 230);
                    l.sunInt = 0.3f; l.sunPitch = 70f; l.fogStart = 16f; l.fogEnd = 72f; l.torch = 1.6f; l.stars = false;
                    break;
                case ProtoArena.NightLoom:
                    if (t == ProtoTime.Night) { l.zenith = C(14, 8, 40); l.horizon = C(70, 50, 120); l.fog = C(40, 30, 80); l.ambient = C(60, 52, 100); }
                    if (t == ProtoTime.Dusk) { l.horizon = C(200, 120, 170); l.fog = C(120, 80, 130); }
                    break;
            }
            return l;
        }

        // =====================================================================
        // building
        // =====================================================================

        /// <summary>Builds (or rebuilds) the arena around the fighters: sky, light, ground, scenery, life and reflections.</summary>
        void BuildEnvironment()
        {
            if (env != null) Object.Destroy(env);
            flames.Clear(); braziers.Clear(); drifters.Clear(); flocks.Clear(); reflective.Clear(); emberSources.Clear(); shafts.Clear(); bobbers.Clear();
            map = realMap != null ? realMap : ProtoMaps.Current;   // a real fight uses its chapter's map, as the map file sets it
            arena = map.Arena;
            timeOfDay = realMap == null && ProtoSettings.TimeOverride >= 0 ? (ProtoTime)ProtoSettings.TimeOverride : map.Time;
            look = LookFor(arena, timeOfDay);
            ApplyMapLook();
            env = new GameObject("Environment");
            env.transform.SetParent(world.transform, false);
            var root = env.transform;

            // light
            var sunGo = new GameObject(timeOfDay == ProtoTime.Night ? "Moon" : "Sun");
            sunGo.transform.SetParent(root, false);
            sunLight = sunGo.AddComponent<Light>();
            sunLight.type = LightType.Directional; sunLight.color = look.sun; sunLight.intensity = look.sunInt;
            sunGo.transform.rotation = Quaternion.Euler(look.sunPitch, look.sunYaw, 0f);
            // real shadows from the sun or moon (Medium and High; off with Battery saver), like the 3D Lodge
            RenderKit.SunShadows(sunLight, ProtoSettings.Quality, Settings.BatterySaver, timeOfDay == ProtoTime.Night ? 0.55f : 0.75f);
            // the colour grade for the time of day: bright noon, warm dusk, cool night with stronger bloom on the fires
            if (post != null) Object.Destroy(post);
            post = RenderKit.PostFX(world.transform, timeOfDay == ProtoTime.Noon
                    ? new RenderKit.Grade { exposure = 0.05f, contrast = 8f, saturation = 8f, temperature = 2f, bloom = 0.4f, bloomThreshold = 1f, vignette = 0.22f }
                    : timeOfDay == ProtoTime.Dusk
                    ? new RenderKit.Grade { exposure = 0.15f, contrast = 12f, saturation = 10f, temperature = 12f, bloom = 0.75f, bloomThreshold = 0.9f, vignette = 0.3f }
                    : new RenderKit.Grade { exposure = 0.25f, contrast = 14f, saturation = -4f, temperature = -8f, bloom = 1f, bloomThreshold = 0.85f, vignette = 0.38f },
                ProtoSettings.Quality);
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(root, false);
            fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Directional; fillLight.color = look.fill; fillLight.intensity = look.fillInt;
            fillGo.transform.rotation = Quaternion.Euler(30f, look.sunYaw + 180f, 0f);
            RenderSettings.ambientLight = look.ambient;
            if (RenderKit.Urp) RenderKit.SetAmbient(look.ambient * 1.1f, look.ambient, look.ambient * 0.75f);   // URP reads the ambient probe
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = look.fog;
            RenderSettings.fogStartDistance = look.fogStart; RenderSettings.fogEndDistance = look.fogEnd;
            cam.backgroundColor = look.horizon;
            torchBase = look.torch;
            QualitySettings.pixelLightCount = Mathf.Max(pixelLights, ProtoSettings.Quality == 0 ? 2 : ProtoSettings.Quality == 1 ? 4 : 8);

            BuildSky(root);
            switch (arena)
            {
                case ProtoArena.Desert: BuildDesert(root); break;
                case ProtoArena.Forest: BuildForest(root); break;
                case ProtoArena.Summit: BuildSummit(root); break;
                case ProtoArena.Jungle: BuildJungle(root); break;
                case ProtoArena.ShatteredArches: BuildArches(root); break;
                case ProtoArena.SkyIsles: BuildSkyIsles(root); break;
                case ProtoArena.Duskwood: BuildDuskwood(root); break;
                case ProtoArena.RootHollow: BuildHollow(root); break;
                case ProtoArena.NightLoom: BuildLoom(root); break;
                default: BuildTemple(root); break;
            }
            ApplyMapLife();
            BuildLife(root);
            BuildAtmosphere(root);
            SetupReflection();
        }

        void BuildSky(Transform root)
        {
            if (arena == ProtoArena.RootHollow) { BuildCave(root); return; }
            Piece("Sky", Meshes.Dome(110f, 32, 12, look.zenith, look.horizon), Unlit(null, Color.white, 1000), root);
            // the sun (or moon) glow, placed along the light's direction
            var dir = Quaternion.Euler(look.sunPitch, look.sunYaw, 0f) * Vector3.forward;
            var glowPos = -dir * 100f;
            if (glowPos.y < 6f) glowPos.y = 6f + (timeOfDay == ProtoTime.Dusk ? 4f : 0f);
            var g = Piece("SunGlow", Meshes.Quad(look.glowSize, look.glowSize, 0.5f), Unlit(Soft, new Color(look.glow.r, look.glow.g, look.glow.b, timeOfDay == ProtoTime.Noon ? 0.75f : 0.9f), 1001), root);
            g.transform.position = glowPos; g.transform.rotation = Quaternion.LookRotation(glowPos);
            if (timeOfDay == ProtoTime.Night)
            {
                var disc = Piece("MoonDisc", Meshes.Quad(5f, 5f, 0.5f), Unlit(UI.Circle != null ? UI.Circle.texture : null, C(236, 240, 255), 1002), root);
                disc.transform.position = glowPos * 0.98f; disc.transform.rotation = Quaternion.LookRotation(glowPos);
                Piece("Stars", Meshes.Stars(104f, 420, 5), Unlit(Soft, Color.white, 1001), root);
            }
        }

        // ---------- shared pieces ----------

        static Texture Soft { get { return UI.Soft != null ? UI.Soft.texture : null; } }

        Material LitTex(Texture tex, Color c) { return Surface(tex, c); }

        /// <summary>Owner, 21 Dec: the arenas use the 3D Lodge's painted textures and normal maps where they fit (the
        /// UI stone and wall tiles, rock and grass become the Lodge's plaza stone, block wall, dark temple stone and
        /// chinampa grass), so they catch the light; the rest keep their textures. Tints stay as each arena sets them.</summary>
        public static Material Surface(Texture tex, Color c)
        {
            string key = null; float smooth = 0.12f;
            if (tex != null)
            {
                if (UI.StoneTile != null && tex == UI.StoneTile.texture) { key = "plaza_stone"; smooth = 0.22f; }
                else if (UI.WallTile != null && tex == UI.WallTile.texture) key = "stone_block_wall";
                else if (tex == ProtoTextures.Rock()) { key = "temple_stone_dark"; smooth = 0.18f; }
                else if (tex == ProtoTextures.Grass()) key = "grass_chinampa";
            }
            if (key != null)
            {
                var t = Resources.Load<Texture2D>("Textures/Lodge3D/tex_" + key);
                if (t != null)
                {
                    // the Lodge textures carry their own colour: lift the arena's tint toward white so they don't go muddy
                    var m = RenderKit.Lit(t, Color.Lerp(c, Color.white, 0.45f), smooth);
                    var n = Resources.Load<Texture2D>("Textures/Lodge3D/nrm_" + key);
                    if (n != null) RenderKit.Bump(m, n, 0.9f);
                    return m;
                }
            }
            return RenderKit.Lit(tex, c);
        }

        /// <summary>Bronze, brass, silver and gold trim: smooth and metallic, so torches and the sun glint on it.</summary>
        internal static Material Metal(Color c) { return RenderKit.Lit(null, c, 0.62f, 0.85f); }

        /// <summary>A brazier (or lantern) with a flickering flame and a warm point light.</summary>
        void Brazier(Transform root, Vector3 at, Material body, float postH, bool lantern = false)
        {
            var post = Piece("Brazier", Meshes.Box(lantern ? 0.45f : 0.55f, postH, lantern ? 0.45f : 0.55f, 1f), body, root);
            post.transform.position = at;
            var bowl = Piece("Bowl", Meshes.Box(lantern ? 0.7f : 0.9f, 0.3f, lantern ? 0.7f : 0.9f, 1f), body, root);
            bowl.transform.position = at + new Vector3(0, postH, 0);
            var top = at + new Vector3(0, postH + 0.3f, 0);
            var flame = Piece("Flame", Meshes.Quad(1.1f, 1.5f, 0f), Unlit(Soft, new Color(1f, 0.62f, 0.22f, 0.95f), 2990), root);
            flame.transform.position = top;
            flames.Add(flame.transform);
            var halo = Piece("Halo", Meshes.Quad(3.2f, 3.2f, 0.5f), Unlit(Soft, new Color(1f, 0.55f, 0.2f, timeOfDay == ProtoTime.Noon ? 0.18f : 0.35f), 2989), root);
            halo.transform.position = top + new Vector3(0, 0.5f, 0);
            flames.Add(halo.transform);
            var lg = new GameObject("BrazierLight");
            lg.transform.SetParent(root, false);
            lg.transform.position = top + new Vector3(0, 0.6f, 0) - new Vector3(at.x, 0, at.z).normalized * 0.6f;
            var bl = lg.AddComponent<Light>();
            bl.type = LightType.Point; bl.color = C(255, 150, 70); bl.range = timeOfDay == ProtoTime.Night ? 10f : 8f; bl.intensity = torchBase;
            braziers.Add(bl);
            emberSources.Add(top);
        }

        /// <summary>A ground disc out to the horizon (the fog hides its edge).</summary>
        void Ground(Transform root, Texture tex, Color c, float r, float uv, float y = -0.03f)
        {
            var g = Piece("Ground", Meshes.Disc(r, 72, uv, 16), LitTex(tex, c), root);
            g.transform.position = new Vector3(0, y, 0);
        }

        /// <summary>The ring that marks the fighting space, set into the floor.</summary>
        void FightRing(Transform root, Color c)
        {
            Piece("Ring", Meshes.Annulus(ArenaRadius - 0.35f, ArenaRadius - 0.1f, 64, 1f), Lit(null, c), root).transform.position = new Vector3(0, 0.015f, 0);
        }

        /// <summary>A floor that mirrors the fight when reflections are on (a plain lit floor otherwise).</summary>
        GameObject ReflectiveFloor(string name, Mesh mesh, Texture tex, Color c, float strength, float ripple, Color deep, Transform root)
        {
            Material m = null;
            // owner, 21 Dec: pools, ponds and moats (ripple > 0) use the 3D Lodge's flowing water; polished floors keep the mirror
            if (ripple > 0f)
            {
                bool night = timeOfDay == ProtoTime.Night;
                var shallow = Color.Lerp(c, new Color(0.3f, 0.62f, 0.62f), 0.5f) * (night ? 0.6f : 1f);
                var deepC = new Color(deep.r, deep.g, deep.b, 1f) * (night ? 0.7f : 1f);
                m = RenderKit.Water(tex, new Color(shallow.r, shallow.g, shallow.b, 1f), deepC, new Vector2(0.02f, 0.035f), 2.2f, 0.6f, Settings.BatterySaver ? 0 : ProtoSettings.Quality);
            }
            if (m == null && ProtoSettings.Quality > 0 && ReflectShader != null && (map == null || map.reflections))
            {
                m = RenderKit.Ready && RenderKit.Refs.reflect != null ? new Material(RenderKit.Refs.reflect) : new Material(ReflectShader);
                m.color = c;
                if (tex != null) { m.mainTexture = tex; tex.wrapMode = TextureWrapMode.Repeat; }
                m.SetFloat("_Strength", strength);
                m.SetFloat("_Ripple", ripple);
                m.SetColor("_Deep", deep);
                reflective.Add(m);
            }
            else if (m == null) m = LitTex(tex, Color.Lerp(c, new Color(deep.r, deep.g, deep.b, 1f), deep.a));
            var go = Piece(name, mesh, m, root);
            go.layer = WaterLayer;
            return go;
        }

        // ---------- 1. Sun Temple ----------

        void BuildTemple(Transform root)
        {
            Piece("Mountains", Meshes.Mountains(92f, 96, 7f, 22f, 7, Tone(C(92, 58, 82)), Tone(C(150, 88, 96))), Unlit(null, Color.white, 1002), root);
            Piece("Hills", Meshes.Mountains(70f, 96, 3f, 10f, 11, Tone(C(60, 44, 52)), Tone(C(104, 66, 70))), Unlit(null, Color.white, 1003), root);
            var stoneTex = UI.StoneTile != null ? UI.StoneTile.texture : null;
            // polished stone that catches the fight (stronger by torchlight)
            float shine = timeOfDay == ProtoTime.Noon ? 0.18f : timeOfDay == ProtoTime.Dusk ? 0.26f : 0.36f;
            ReflectiveFloor("Floor", Meshes.Disc(ArenaRadius, 64, 4f, 14), stoneTex, C(205, 190, 172), shine, 0f, new Color(0, 0, 0, 0), root);
            var apron = Piece("Apron", Meshes.Annulus(ArenaRadius, WallRadius, 64, 3f), LitTex(stoneTex, C(150, 132, 118)), root);
            apron.transform.position = new Vector3(0, -0.02f, 0);
            Piece("Wall", Meshes.Wall(WallRadius, WallHeight, 64, 5f, 6), Lit(UI.WallTile, C(230, 214, 196)), root);
            var ledge = Piece("Ledge", Meshes.Annulus(WallRadius - 0.6f, WallRadius + 0.4f, 64, 2f), Lit(UI.StoneTile, C(176, 150, 120)), root);
            ledge.transform.position = new Vector3(0, WallHeight, 0);
            if (UI.SunMedallion != null)
            {
                var med = Piece("Medallion", Meshes.FlatQuad(7f), Unlit(UI.SunMedallion.texture, new Color(1f, 1f, 1f, 0.55f), 2001), root);
                med.transform.position = new Vector3(0, 0.03f, 0);
            }
            FightRing(root, C(214, 162, 64));
            var stone = Lit(UI.StoneTile, C(196, 172, 148));
            var bronze = Metal(C(120, 86, 50));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f + Mathf.PI / 12f;
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (WallRadius - 0.7f);
                var pillar = Piece("Pillar" + i, Meshes.Box(1.3f, WallHeight + 1.4f, 1.3f, 1.5f), stone, root);
                pillar.transform.position = p;
                pillar.transform.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
                var cap = Piece("Cap" + i, Meshes.Box(1.8f, 0.45f, 1.8f, 1f), stone, root);
                cap.transform.position = p + new Vector3(0, WallHeight + 1.4f, 0);
                cap.transform.rotation = pillar.transform.rotation;
                if (i % 2 == 0) Brazier(root, p - p.normalized * 1.1f, bronze, 2.3f);
            }
            if (UI.BannerArt != null)
                for (int i = -1; i <= 1; i += 2)
                {
                    float a = i * 0.32f;
                    var b = Piece("Banner", Meshes.Quad(1.6f, 4.2f, 0f), Unlit(UI.BannerArt.texture, Color.white, 2002), root);
                    b.transform.position = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (WallRadius - 0.05f) + new Vector3(0, 0.6f, 0);
                    b.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)));
                }
            lifeKind = LifeKind.Embers;
        }

        // ---------- 2. Desert ----------

        void BuildDesert(Transform root)
        {
            var sand = ProtoTextures.Sand();
            Ground(root, sand, C(236, 206, 156), 47f, 6f);
            // the fighting floor: old flagstones half buried in sand
            var floor = Piece("Flagstones", Meshes.Disc(ArenaRadius, 64, 4f, 14), LitTex(UI.StoneTile != null ? UI.StoneTile.texture : null, C(226, 196, 150)), root);
            floor.transform.position = new Vector3(0, 0.005f, 0);
            var drift = Piece("SandDrift", Meshes.Annulus(ArenaRadius - 2.5f, ArenaRadius + 1.5f, 64, 6f), Unlit(sand, new Color(0.93f, 0.82f, 0.62f, 0.85f), 2001), root);
            drift.transform.position = new Vector3(0, 0.02f, 0);
            FightRing(root, C(196, 140, 70));
            // dunes close by, mesas far off
            Piece("Dunes", Meshes.Ridge(48f, 96, 1.5f, 6f, 21, Tone(C(206, 160, 104)), Tone(C(232, 196, 140)), Tone(C(246, 214, 164)), 0.85f, false), Unlit(null, Color.white, 1004), root);
            Piece("Mesas", Meshes.Ridge(88f, 72, 4f, 20f, 23, Tone(C(150, 82, 56)), Tone(C(196, 112, 70)), Tone(C(222, 146, 92)), 0.2f, true), Unlit(null, Color.white, 1003), root);
            // broken sandstone walls and toppled columns around the edge
            var sandstone = Lit(UI.StoneTile, C(228, 188, 136));
            var rng = new System.Random(31);
            for (int i = 0; i < 20; i++)
            {
                if (i % 5 == 2) continue;   // gaps in the wall
                float a = i * Mathf.PI * 2f / 20f;
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 16f;
                float h = 1.2f + (float)rng.NextDouble() * 3.2f;
                var w = Piece("Wall" + i, Meshes.Box(4.8f, h, 1.1f, 2f), sandstone, root);
                w.transform.position = p;
                w.transform.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, (float)(rng.NextDouble() - 0.5) * 4f);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.4f;
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 14.2f;
                bool fallen = i % 2 == 1;
                var col = Piece("Column" + i, Meshes.Cylinder(0.55f, fallen ? 4.5f : 3f + (float)rng.NextDouble() * 4f, 10, 1.5f), sandstone, root);
                col.transform.position = p + (fallen ? new Vector3(0, 0.55f, 0) : Vector3.zero);
                if (fallen) col.transform.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 70f, 90f);
            }
            // two obelisks behind the enemies
            for (int s = -1; s <= 1; s += 2)
            {
                var ob = Piece("Obelisk", Meshes.Box(1.2f, 9f, 1.2f, 2f), sandstone, root);
                ob.transform.position = new Vector3(s * 7.5f, 0, 19f);
                var tip = Piece("ObeliskTip", Meshes.Pyramid(1.3f, 1.4f), Metal(C(214, 162, 64)), root);
                tip.transform.position = new Vector3(s * 7.5f, 9f, 19f);
            }
            var bronze = Metal(C(120, 86, 50));
            if (timeOfDay != ProtoTime.Noon)
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                    Brazier(root, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 13.9f, bronze, 1.6f);
                }
            Rocks(root, 14, 18f, 40f, C(176, 130, 92), 41, 1.2f);
            lifeKind = LifeKind.Sand;
        }

        // ---------- 3. Forest ----------

        void BuildForest(Transform root)
        {
            var grass = ProtoTextures.Grass();
            Ground(root, grass, timeOfDay == ProtoTime.Night ? C(120, 150, 130) : C(150, 190, 120), 41f, 5f);
            // a worn earth circle where the fight happens
            var earth = Piece("Earth", Meshes.Disc(ArenaRadius, 64, 4f, 10), LitTex(ProtoTextures.Dirt(), C(176, 150, 118)), root);
            earth.transform.position = new Vector3(0, 0.005f, 0);
            FightRing(root, C(120, 160, 90));
            // a still pond to the side that mirrors the trees and the fight
            var pond = ReflectiveFloor("Pond", Meshes.Blob(3.2f, 40, 7), ProtoTextures.Dirt(), C(60, 90, 96), 0.72f, 0.006f, new Color(0.1f, 0.2f, 0.22f, 0.7f), root);
            pond.transform.position = new Vector3(-10.4f, 0.02f, 0.6f);
            Rocks(root, 7, 3.2f, 3.9f, C(140, 140, 130), 5, 0.5f, new Vector3(-10.4f, 0, 0.6f));
            // standing stones mark the circle
            var moss = Lit(UI.StoneTile, C(150, 162, 140));
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f + 0.31f;
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 14.6f;
                var st = Piece("Menhir" + i, Meshes.Box(1.2f, 3.2f + (i % 3) * 0.8f, 0.8f, 1.5f), moss, root);
                st.transform.position = p;
                st.transform.rotation = Quaternion.Euler((i % 2 == 0 ? 3f : -4f), a * Mathf.Rad2Deg, (i % 3 - 1) * 4f);
            }
            // the forest
            Piece("FarHills", Meshes.Ridge(90f, 72, 6f, 18f, 13, Tone(C(40, 70, 60)), Tone(C(70, 110, 90)), Tone(C(110, 140, 120)), 0.75f, false), Unlit(null, Color.white, 1003), root);
            Piece("Treeline", Meshes.Ridge(42f, 120, 9f, 15f, 17, Tone(C(28, 52, 34)), Tone(C(42, 80, 46)), Tone(C(60, 104, 58)), 0.3f, false), Unlit(null, Color.white, 1004), root);
            Trees(root, 34, 17f, 36f, 51, false);
            Bushes(root, 18, 15.5f, 19f, 61, C(70, 120, 60));
            var lantern = Lit(UI.StoneTile, C(140, 140, 130));
            if (timeOfDay != ProtoTime.Noon)
                for (int i = 0; i < 3; i++)
                {
                    float a = Mathf.PI * (0.25f + i * 0.75f);
                    Brazier(root, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 13.6f, lantern, 1.3f, true);
                }
            if (timeOfDay != ProtoTime.Night) LightShafts(root, 5, C(255, 240, 200));
            lifeKind = timeOfDay == ProtoTime.Noon ? LifeKind.Leaves : LifeKind.Fireflies;
        }

        // ---------- 4. Aztec mountain summit ----------

        void BuildSummit(Transform root)
        {
            var stoneTex = UI.StoneTile != null ? UI.StoneTile.texture : null;
            // the flat top of a stepped pyramid, high above the clouds
            var top = Piece("Top", Meshes.Box(32f, 1f, 32f, 4f), LitTex(stoneTex, C(200, 184, 164)), root);
            top.transform.position = new Vector3(0, -1f, 0);
            for (int i = 1; i <= 4; i++)
            {
                float s = 32f + i * 7f;
                var tier = Piece("Tier" + i, Meshes.Box(s, 3f, s, 4f), LitTex(stoneTex, Color.Lerp(C(186, 168, 150), C(130, 116, 104), i / 4f)), root);
                tier.transform.position = new Vector3(0, -1f - i * 3f, 0);
            }
            // a jade inlay around the fighting space and a sun stone at its heart
            Piece("Jade", Meshes.Annulus(ArenaRadius - 0.45f, ArenaRadius - 0.05f, 64, 1f), Lit(null, C(56, 160, 120)), root).transform.position = new Vector3(0, 0.015f, 0);
            if (UI.SunMedallion != null)
            {
                var med = Piece("SunStone", Meshes.FlatQuad(8f), Unlit(UI.SunMedallion.texture, new Color(1f, 1f, 1f, 0.5f), 2001), root);
                med.transform.position = new Vector3(0, 0.02f, 0);
            }
            // feathered-serpent statues at the four corners, with braziers between them
            var jade = Lit(UI.StoneTile, C(90, 170, 140));
            var stone = Lit(UI.StoneTile, C(190, 172, 150));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 19.5f;
                var plinth = Piece("Plinth", Meshes.Box(2.4f, 1.2f, 2.4f, 1.5f), stone, root);
                plinth.transform.position = p;
                var head = Piece("SerpentHead", Meshes.Box(1.8f, 1.6f, 2.6f, 1f), jade, root);
                head.transform.position = p + new Vector3(0, 1.2f, 0);
                head.transform.rotation = Quaternion.LookRotation(-p.normalized);
                var jaw = Piece("Jaw", Meshes.Box(1.6f, 0.5f, 2.2f, 1f), jade, root);
                jaw.transform.position = p + new Vector3(0, 1.0f, 0) - p.normalized * 0.4f;
                jaw.transform.rotation = head.transform.rotation;
                var crest = Piece("Crest", Meshes.Pyramid(1.2f, 1.4f), Metal(C(214, 162, 64)), root);
                crest.transform.position = p + new Vector3(0, 2.8f, 0);
                float b = a + Mathf.PI / 4f;
                Brazier(root, new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * 14.4f, stone, 1.7f);
            }
            // snowy peaks all around, a sea of cloud far below
            Piece("Peaks", Meshes.Ridge(70f, 64, 10f, 42f, 71, Tone(C(80, 80, 100)), Tone(C(120, 116, 130)), timeOfDay == ProtoTime.Night ? C(170, 180, 210) : Tone(C(246, 246, 250)), 0.1f, false, -24f), Unlit(null, Color.white, 1004), root);
            Piece("FarPeaks", Meshes.Ridge(98f, 64, 14f, 34f, 73, Tone(C(110, 120, 150)), Tone(C(150, 160, 190)), Tone(C(220, 226, 240)), 0.1f, false, -24f), Unlit(null, Color.white, 1003), root);
            var seaCol = timeOfDay == ProtoTime.Night ? C(60, 70, 110) : timeOfDay == ProtoTime.Dusk ? C(240, 176, 150) : C(244, 246, 250);
            var sea = Piece("CloudSea", Meshes.Disc(160f, 48, 30f, 4), Unlit(ProtoTextures.Cloud(), seaCol, 1002), root);
            sea.transform.position = new Vector3(0, -22f, 0);
            lifeKind = timeOfDay == ProtoTime.Night ? LifeKind.Snow : LifeKind.Wind;
        }

        // ---------- 5. Aztec jungle temple ----------

        void BuildJungle(Transform root)
        {
            var stoneTex = UI.StoneTile != null ? UI.StoneTile.texture : null;
            var jg = Piece("Ground", Meshes.Annulus(ArenaRadius + 4.3f, 55f, 96, 5f), LitTex(ProtoTextures.Grass(), timeOfDay == ProtoTime.Night ? C(90, 120, 100) : C(110, 150, 90)), root);
            jg.transform.position = new Vector3(0, -0.03f, 0);
            // mossy temple floor on a raised platform
            var floor = Piece("Floor", Meshes.Disc(ArenaRadius, 64, 4f, 14), LitTex(stoneTex, C(160, 176, 146)), root);
            floor.transform.position = new Vector3(0, 0.01f, 0);
            var lip = Piece("Lip", Meshes.Wall(ArenaRadius, 0.6f, 64, 2f, 1), LitTex(stoneTex, C(140, 156, 128)), root);
            lip.transform.position = new Vector3(0, -0.58f, 0);
            Piece("Jade", Meshes.Annulus(ArenaRadius - 0.45f, ArenaRadius - 0.05f, 64, 1f), Lit(null, C(56, 160, 120)), root).transform.position = new Vector3(0, 0.02f, 0);
            // a moat of still water around the platform that mirrors everything
            var water = ReflectiveFloor("Moat", Meshes.Annulus(ArenaRadius, ArenaRadius + 3.4f, 96, 3f), ProtoTextures.Dirt(), C(40, 80, 70), 0.7f, 0.008f, new Color(0.06f, 0.18f, 0.16f, 0.75f), root);
            water.transform.position = new Vector3(0, -0.45f, 0);
            var rim = Piece("Rim", Meshes.Annulus(ArenaRadius + 3.4f, ArenaRadius + 4.4f, 96, 2f), LitTex(stoneTex, C(130, 146, 120)), root);
            rim.transform.position = new Vector3(0, -0.02f, 0);
            var rimWall = Piece("RimWall", Meshes.Wall(ArenaRadius + 3.4f, 0.45f, 96, 2f, 1), LitTex(stoneTex, C(110, 126, 104)), root);
            rimWall.transform.position = new Vector3(0, -0.47f, 0);
            // the great pyramid behind the enemies, two smaller ones to the sides
            Pyramid(root, new Vector3(0, 0, 38f), 30f, 7, 3.2f, C(150, 160, 130), true);
            Pyramid(root, new Vector3(-34f, 0, 22f), 16f, 4, 2.6f, C(140, 150, 124), false);
            Pyramid(root, new Vector3(34f, 0, 24f), 18f, 5, 2.4f, C(140, 150, 124), false);
            // jungle: tall trees with palm crowns and broad canopies, a dark treeline beyond
            Piece("Canopy", Meshes.Ridge(56f, 120, 12f, 20f, 19, Tone(C(20, 44, 30)), Tone(C(34, 74, 42)), Tone(C(52, 100, 54)), 0.35f, false), Unlit(null, Color.white, 1004), root);
            Piece("FarHills", Meshes.Ridge(92f, 72, 10f, 26f, 29, Tone(C(40, 70, 64)), Tone(C(70, 104, 90)), Tone(C(110, 140, 120)), 0.6f, false), Unlit(null, Color.white, 1003), root);
            Trees(root, 26, 19f, 44f, 81, true);
            Bushes(root, 22, 17.6f, 22f, 91, C(50, 110, 56));
            var stone = Lit(UI.StoneTile, C(150, 160, 136));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                Brazier(root, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 12.4f, stone, 1.6f);
            }
            lifeKind = timeOfDay == ProtoTime.Noon ? LifeKind.Petals : LifeKind.Fireflies;
        }

        /// <summary>A stepped Aztec pyramid with a stair up the front and a shrine on top.</summary>
        void Pyramid(Transform root, Vector3 at, float baseSize, int tiers, float tierH, Color c, bool shrine)
        {
            var stoneTex = UI.StoneTile != null ? UI.StoneTile.texture : null;
            var mat = LitTex(stoneTex, c);
            var dark = LitTex(stoneTex, Color.Lerp(c, Color.black, 0.25f));
            float step = baseSize / (tiers * 2.6f);
            for (int i = 0; i < tiers; i++)
            {
                float s = baseSize - i * step * 2f;
                var t = Piece("Tier", Meshes.Box(s, tierH, s, 4f), i % 2 == 0 ? mat : dark, root);
                t.transform.position = at + new Vector3(0, i * tierH, 0);
            }
            // the stair faces the arena
            var toward = new Vector3(-at.x, 0, -at.z).normalized;
            var stair = Piece("Stair", Meshes.Box(baseSize * 0.18f, tiers * tierH, baseSize * 0.5f, 1.2f), dark, root);
            stair.transform.position = at + toward * (baseSize * 0.36f);
            stair.transform.rotation = Quaternion.LookRotation(toward) * Quaternion.Euler(-Mathf.Atan2(tiers * tierH, baseSize * 0.5f) * Mathf.Rad2Deg * 0.9f, 0, 0);
            if (!shrine) return;
            float topY = tiers * tierH;
            float ts = baseSize - tiers * step * 2f + step;
            var temple = Piece("Shrine", Meshes.Box(ts * 0.8f, tierH * 1.6f, ts * 0.8f, 2f), mat, root);
            temple.transform.position = at + new Vector3(0, topY, 0);
            var door = Piece("Door", Meshes.Quad(ts * 0.24f, tierH * 1.1f, 0f), Unlit(null, new Color(0.05f, 0.05f, 0.04f, 1f), 2002), root);
            door.transform.position = at + new Vector3(0, topY, 0) + toward * (ts * 0.41f);
            door.transform.rotation = Quaternion.LookRotation(-toward);
            var roof = Piece("Roof", Meshes.Box(ts * 0.9f, 0.6f, ts * 0.9f, 2f), Lit(null, C(56, 160, 120)), root);
            roof.transform.position = at + new Vector3(0, topY + tierH * 1.6f, 0);
            // a fire burning at the top, seen across the jungle at night
            if (timeOfDay != ProtoTime.Noon)
            {
                var f = Piece("PyreGlow", Meshes.Quad(5f, 5f, 0.5f), Unlit(Soft, new Color(1f, 0.6f, 0.25f, 0.8f), 2989), root);
                f.transform.position = at + new Vector3(0, topY + tierH * 2.6f, 0);
                flames.Add(f.transform);
            }
        }

        void Trees(Transform root, int count, float r0, float r1, int seed, bool jungle)
        {
            var rng = new System.Random(seed);
            var bark = LitTex(ProtoTextures.Bark(), jungle ? C(120, 104, 84) : C(110, 88, 70));
            var leafA = LitTex(ProtoTextures.Leaves(), jungle ? C(60, 130, 70) : C(80, 140, 70));
            var leafB = LitTex(ProtoTextures.Leaves(), jungle ? C(40, 100, 60) : C(60, 120, 60));
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(r0, r1, (float)rng.NextDouble());
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                // keep the view to the jungle pyramid clear
                if (jungle && p.z > 22f && Mathf.Abs(p.x) < 16f) continue;
                bool palm = jungle && rng.NextDouble() < 0.5;
                float h = palm ? 8f + (float)rng.NextDouble() * 5f : 4.5f + (float)rng.NextDouble() * (jungle ? 6f : 3.5f);
                var trunk = Piece("Trunk", Meshes.Cylinder(palm ? 0.28f : 0.4f, h, 7, 1f), bark, root);
                trunk.transform.position = p;
                trunk.transform.rotation = Quaternion.Euler((float)(rng.NextDouble() - 0.5) * (palm ? 12f : 5f), (float)rng.NextDouble() * 360f, 0);
                var topPt = trunk.transform.position + trunk.transform.rotation * new Vector3(0, h, 0);
                if (palm)
                {
                    for (int k = 0; k < 7; k++)
                    {
                        var leaf = Piece("Frond", Meshes.Leaf(4.2f, 0.9f, 1.6f), k % 2 == 0 ? leafA : leafB, root);
                        leaf.transform.position = topPt;
                        leaf.transform.rotation = Quaternion.Euler(-12f, k * (360f / 7f) + (float)rng.NextDouble() * 20f, 0);
                    }
                }
                else
                {
                    int blobs = jungle ? 4 : 3;
                    float crown = jungle ? 2.6f : 2.1f;
                    for (int k = 0; k < blobs; k++)
                    {
                        var off = new Vector3((float)(rng.NextDouble() - 0.5) * crown, (float)rng.NextDouble() * crown * 0.7f, (float)(rng.NextDouble() - 0.5) * crown);
                        var blob = Piece("Leaves", Meshes.Rock(crown * (0.8f + (float)rng.NextDouble() * 0.5f), seed + i * 7 + k, 0.18f), k % 2 == 0 ? leafA : leafB, root);
                        blob.transform.position = topPt + off;
                        blob.transform.localScale = new Vector3(1f, 0.8f, 1f);
                    }
                }
            }
        }

        void Bushes(Transform root, int count, float r0, float r1, int seed, Color c)
        {
            var rng = new System.Random(seed);
            var mat = LitTex(ProtoTextures.Leaves(), c);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Lerp(r0, r1, (float)rng.NextDouble());
                var b = Piece("Bush", Meshes.Rock(0.9f + (float)rng.NextDouble() * 0.9f, seed + i, 0.22f), mat, root);
                b.transform.position = new Vector3(Mathf.Sin(a) * r, 0.2f, Mathf.Cos(a) * r);
                b.transform.localScale = new Vector3(1.2f, 0.75f, 1.2f);
            }
        }

        void Rocks(Transform root, int count, float r0, float r1, Color c, int seed, float size, Vector3? around = null)
        {
            var rng = new System.Random(seed);
            var mat = LitTex(ProtoTextures.Rock(), c);
            var o = around ?? Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Lerp(r0, r1, (float)rng.NextDouble());
                var rock = Piece("Rock", Meshes.Rock(size * (0.5f + (float)rng.NextDouble()), seed * 13 + i, 0.3f), mat, root);
                rock.transform.position = o + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                rock.transform.localScale = new Vector3(1f, 0.6f + (float)rng.NextDouble() * 0.4f, 1f);
            }
        }

        /// <summary>Soft beams of sunlight slanting through the trees.</summary>
        void LightShafts(Transform root, int count, Color c)
        {
            var rng = new System.Random(5);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 6f + (float)rng.NextDouble() * 8f;
                var s = Piece("Shaft", Meshes.Quad(2.2f, 16f, 0f), Unlit(Soft, new Color(c.r, c.g, c.b, timeOfDay == ProtoTime.Dusk ? 0.12f : 0.16f), 2993), root);
                s.transform.position = new Vector3(Mathf.Sin(a) * r, -1f, Mathf.Cos(a) * r);
                shafts.Add(s.transform);
            }
        }

        /// <summary>Darkens or cools a scenery colour for the time of day.</summary>
        Color Tone(Color c)
        {
            switch (timeOfDay)
            {
                case ProtoTime.Night: return Color.Lerp(c * 0.35f, C(30, 40, 80), 0.35f);
                case ProtoTime.Dusk: return Color.Lerp(c, C(150, 90, 110), 0.15f);
                default: return Color.Lerp(c, look.horizon, 0.08f);
            }
        }

        // =====================================================================
        // the living background: clouds, birds and drifting particles
        // =====================================================================

        enum LifeKind { Embers, Sand, Leaves, Fireflies, Petals, Wind, Snow, Motes, Glowworms, Sparkles, None }
        LifeKind lifeKind;

        class Drifter { public Transform t; public Renderer r; public Vector3 pos, vel; public float age, life, size, phase, alpha; public bool cloud; }
        readonly List<Drifter> drifters = new List<Drifter>();
        class Flock { public Transform root; public float radius, height, speed, angle; public List<Transform> wings = new List<Transform>(); }
        readonly List<Flock> flocks = new List<Flock>();
        readonly List<Vector3> emberSources = new List<Vector3>();
        readonly List<Transform> shafts = new List<Transform>();

        void BuildLife(Transform root)
        {
            int q = ProtoSettings.Quality;
            // clouds drifting across the sky (not at night or underground; at the summit they pass below)
            if (timeOfDay != ProtoTime.Night && arena != ProtoArena.RootHollow)
            {
                var cloudCol = timeOfDay == ProtoTime.Dusk ? C(255, 196, 170) : C(255, 255, 255);
                int n = q == 0 ? 4 : 9;
                for (int i = 0; i < n; i++)
                {
                    var r = Piece("Cloud", Meshes.Quad(26f, 10f, 0.5f), Unlit(ProtoTextures.CloudPuff(), new Color(cloudCol.r, cloudCol.g, cloudCol.b, 0.75f), 1005), root).GetComponent<MeshRenderer>();
                    float a = i * Mathf.PI * 2f / n;
                    bool below = arena == ProtoArena.Summit || arena == ProtoArena.SkyIsles;
                    float y = below ? -12f + (i % 3) * 5f : 34f + (i % 3) * 8f;
                    float rad = below ? 40f + (i % 4) * 9f : 70f + (i % 3) * 10f;
                    drifters.Add(new Drifter { t = r.transform, r = r, pos = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad), cloud = true, phase = a, size = rad, alpha = 0.75f });
                }
            }
            // birds circling far off (bats at night)
            int flockCount = q == 0 || arena == ProtoArena.RootHollow ? 0 : q == 1 ? 1 : 2;
            if (arena == ProtoArena.Summit) flockCount = Mathf.Min(flockCount, 1);
            for (int f = 0; f < flockCount; f++)
            {
                var fl = new Flock { radius = 34f + f * 12f, height = arena == ProtoArena.Summit ? 6f + f * 4f : 18f + f * 6f, speed = (f % 2 == 0 ? 1f : -1f) * (0.12f + f * 0.03f), angle = f * 2.1f };
                fl.root = new GameObject("Flock").transform;
                fl.root.SetParent(root, false);
                var col = timeOfDay == ProtoTime.Night ? C(20, 20, 30) : C(40, 34, 40);
                var mat = Unlit(null, col, 2994);
                for (int b = 0; b < 5; b++)
                {
                    var bird = new GameObject("Bird").transform;
                    bird.SetParent(fl.root, false);
                    bird.localPosition = new Vector3((b - 2) * 1.4f, Mathf.Abs(b - 2) * -0.4f + (b % 2) * 0.3f, -Mathf.Abs(b - 2) * 1.2f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var w = Piece("Wing", Meshes.Wing(s), mat, bird);
                        fl.wings.Add(w.transform);
                    }
                }
                flocks.Add(fl);
            }
            // drifting particles near the fight
            int count = lifeKind == LifeKind.None ? 0 : q == 0 ? 12 : q == 1 ? 28 : 46;
            for (int i = 0; i < count; i++)
            {
                var r = Piece("Mote", Meshes.Quad(1f, 1f, 0.5f), Unlit(LifeTexture(), Color.white, 2997), root).GetComponent<MeshRenderer>();
                var d = new Drifter { t = r.transform, r = r };
                Respawn(d, true);
                drifters.Add(d);
            }
        }

        Texture LifeTexture()
        {
            switch (lifeKind)
            {
                case LifeKind.Leaves: case LifeKind.Petals: return ProtoTextures.Petal();
                case LifeKind.Sand: case LifeKind.Wind: return ProtoTextures.Streak();
                default: return Soft;
            }
        }

        void Respawn(Drifter d, bool first)
        {
            float a = Random.value * Mathf.PI * 2f, r = Random.Range(2f, 17f);
            d.age = 0f;
            d.phase = Random.value * 10f;
            Color c = Color.white;
            switch (lifeKind)
            {
                case LifeKind.Embers:
                {
                    var src = emberSources.Count > 0 ? emberSources[Random.Range(0, emberSources.Count)] : new Vector3(Mathf.Cos(a) * r, 0.5f, Mathf.Sin(a) * r);
                    d.pos = src + new Vector3(Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f));
                    d.vel = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.9f, 1.8f), Random.Range(-0.3f, 0.3f));
                    d.life = Random.Range(1.6f, 3.2f); d.size = Random.Range(0.1f, 0.2f); c = new Color(1f, Random.Range(0.45f, 0.7f), 0.2f, 1f);
                    break;
                }
                case LifeKind.Sand:
                    d.pos = new Vector3(Mathf.Cos(a) * r, Random.Range(0.1f, 1.6f), Mathf.Sin(a) * r);
                    d.vel = new Vector3(Random.Range(2.5f, 4.5f), 0, Random.Range(-0.4f, 0.4f));
                    d.life = Random.Range(1.5f, 3f); d.size = Random.Range(1.2f, 2.6f); c = new Color(0.95f, 0.85f, 0.65f, 0.5f);
                    break;
                case LifeKind.Wind:
                    d.pos = new Vector3(Mathf.Cos(a) * (r + 4f), Random.Range(0.5f, 6f), Mathf.Sin(a) * (r + 4f));
                    d.vel = new Vector3(Random.Range(4f, 7f), Random.Range(-0.2f, 0.2f), Random.Range(-1f, 1f));
                    d.life = Random.Range(1.2f, 2.2f); d.size = Random.Range(2f, 4f); c = new Color(1f, 1f, 1f, 0.4f);
                    break;
                case LifeKind.Snow:
                    d.pos = new Vector3(Mathf.Cos(a) * r, Random.Range(4f, 10f), Mathf.Sin(a) * r);
                    d.vel = new Vector3(Random.Range(0.4f, 1f), Random.Range(-1.1f, -0.6f), Random.Range(-0.3f, 0.3f));
                    d.life = Random.Range(5f, 9f); d.size = Random.Range(0.08f, 0.16f); c = new Color(0.9f, 0.95f, 1f, 1f);
                    break;
                case LifeKind.Leaves:
                case LifeKind.Petals:
                    d.pos = new Vector3(Mathf.Cos(a) * r, Random.Range(5f, 10f), Mathf.Sin(a) * r);
                    d.vel = new Vector3(Random.Range(0.3f, 0.9f), Random.Range(-0.9f, -0.5f), Random.Range(-0.3f, 0.3f));
                    d.life = Random.Range(7f, 12f); d.size = Random.Range(0.22f, 0.36f);
                    c = lifeKind == LifeKind.Petals ? (Random.value < 0.5f ? new Color(1f, 0.6f, 0.75f, 1f) : new Color(1f, 0.85f, 0.5f, 1f))
                                                     : (Random.value < 0.5f ? new Color(0.55f, 0.75f, 0.3f, 1f) : new Color(0.9f, 0.65f, 0.25f, 1f));
                    break;
                case LifeKind.Motes:
                    d.pos = new Vector3(Mathf.Cos(a) * r, Random.Range(0.5f, 6f), Mathf.Sin(a) * r);
                    d.vel = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(-0.05f, 0.12f), Random.Range(-0.15f, 0.15f));
                    d.life = Random.Range(5f, 9f); d.size = Random.Range(0.06f, 0.12f); c = new Color(1f, 0.9f, 0.65f, 0.8f);
                    break;
                case LifeKind.Glowworms:
                    d.pos = new Vector3(Mathf.Cos(a) * (r + 2f), Random.Range(0.5f, 8f), Mathf.Sin(a) * (r + 2f));
                    d.vel = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.1f, 0.1f), Random.Range(-0.2f, 0.2f));
                    d.life = Random.Range(4f, 8f); d.size = Random.Range(0.1f, 0.2f); c = new Color(0.45f, 1f, 0.92f, 1f);
                    break;
                case LifeKind.Sparkles:
                    d.pos = new Vector3(Mathf.Cos(a) * r, Random.Range(0.5f, 9f), Mathf.Sin(a) * r);
                    d.vel = new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(-0.35f, -0.1f), Random.Range(-0.1f, 0.1f));
                    d.life = Random.Range(3f, 6f); d.size = Random.Range(0.08f, 0.18f);
                    c = Random.value < 0.5f ? new Color(0.85f, 0.88f, 1f, 1f) : new Color(0.8f, 0.6f, 1f, 1f);
                    break;
                case LifeKind.Fireflies:
                    d.pos = new Vector3(Mathf.Cos(a) * r, Random.Range(0.4f, 3.5f), Mathf.Sin(a) * r);
                    d.vel = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.1f), Random.Range(-0.3f, 0.3f));
                    d.life = Random.Range(4f, 8f); d.size = Random.Range(0.12f, 0.22f); c = new Color(0.85f, 1f, 0.45f, 1f);
                    break;
            }
            if (first) d.age = Random.value * d.life;
            d.alpha = c.a;
            d.r.material.color = c;
            d.t.localScale = lifeKind == LifeKind.Sand || lifeKind == LifeKind.Wind ? new Vector3(d.size, d.size * 0.12f, 1f) : Vector3.one * d.size;
        }

        void UpdateEnvironment(float dt, float time)
        {
            UpdateBobbers(time);
            UpdateAtmosphere(dt, time);
            foreach (var l in braziers)
                if (l != null)
                {
                    // a living flicker (two noise rates), not a steady wobble
                    var lp = l.transform.position;
                    float n1 = Mathf.PerlinNoise(time * 3.2f + lp.x, lp.z), n2 = Mathf.PerlinNoise(time * 9.5f + lp.z, lp.x);
                    l.intensity = torchBase * (0.78f + n1 * 0.32f + n2 * 0.12f);
                }
            var camPos = cam.transform.position;
            foreach (var s in shafts)
            {
                if (s == null) continue;
                var to = s.position - camPos; to.y = 0;
                if (to.sqrMagnitude > 0.01f) s.rotation = Quaternion.LookRotation(to) * Quaternion.Euler(0, 0, 18f);
            }
            for (int i = 0; i < drifters.Count; i++)
            {
                var d = drifters[i];
                if (d.t == null) continue;
                if (d.cloud)
                {
                    d.phase += dt * 0.006f;
                    d.t.position = new Vector3(Mathf.Cos(d.phase) * d.size, d.pos.y, Mathf.Sin(d.phase) * d.size);
                    d.t.rotation = Quaternion.LookRotation(d.t.position - camPos);
                    continue;
                }
                d.age += dt;
                if (d.age >= d.life) { Respawn(d, false); continue; }
                var p = d.pos + d.vel * d.age;
                float k = d.age / d.life;
                switch (lifeKind)
                {
                    case LifeKind.Leaves: case LifeKind.Petals: case LifeKind.Snow:
                        p += new Vector3(Mathf.Sin(time * 1.3f + d.phase) * 0.6f, 0, Mathf.Cos(time * 1.1f + d.phase) * 0.4f);
                        break;
                    case LifeKind.Fireflies:
                        p += new Vector3(Mathf.Sin(time * 0.9f + d.phase) * 0.8f, Mathf.Sin(time * 1.7f + d.phase) * 0.3f, Mathf.Cos(time * 0.7f + d.phase) * 0.8f);
                        break;
                    case LifeKind.Glowworms: case LifeKind.Motes:
                        p += new Vector3(Mathf.Sin(time * 0.6f + d.phase) * 0.5f, Mathf.Sin(time * 1.1f + d.phase) * 0.2f, Mathf.Cos(time * 0.5f + d.phase) * 0.5f);
                        break;
                }
                d.t.position = p;
                if (lifeKind == LifeKind.Sand || lifeKind == LifeKind.Wind)
                {
                    // streaks lie along their motion, facing the camera
                    var fwd = (p - camPos).normalized;
                    var along = Vector3.ProjectOnPlane(d.vel, fwd);
                    d.t.rotation = Quaternion.LookRotation(fwd, Vector3.Cross(fwd, along.sqrMagnitude > 0.0001f ? along.normalized : Vector3.right));
                }
                else
                {
                    d.t.rotation = Quaternion.LookRotation(p - camPos) * Quaternion.Euler(0, 0, time * 90f * (d.phase - 5f) * 0.1f);
                }
                float fade = k < 0.15f ? k / 0.15f : k > 0.75f ? (1f - k) / 0.25f : 1f;
                if (lifeKind == LifeKind.Fireflies || lifeKind == LifeKind.Glowworms || lifeKind == LifeKind.Sparkles) fade *= 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(time * (lifeKind == LifeKind.Sparkles ? 6f : 2.4f) + d.phase));
                var c = d.r.material.color; c.a = d.alpha * fade; d.r.material.color = c;
            }
            foreach (var f in flocks)
            {
                if (f.root == null) continue;
                f.angle += dt * f.speed;
                var p = new Vector3(Mathf.Cos(f.angle) * f.radius, f.height + Mathf.Sin(time * 0.4f + f.radius) * 2f, Mathf.Sin(f.angle) * f.radius);
                var tangent = new Vector3(-Mathf.Sin(f.angle), 0, Mathf.Cos(f.angle)) * Mathf.Sign(f.speed);
                f.root.position = p;
                f.root.rotation = Quaternion.LookRotation(tangent);
                for (int w = 0; w < f.wings.Count; w++)
                {
                    float flap = Mathf.Sin(time * (timeOfDay == ProtoTime.Night ? 14f : 9f) + w * 0.7f) * 35f;
                    f.wings[w].localRotation = Quaternion.Euler(0, 0, (w % 2 == 0 ? 1f : -1f) * flap);
                }
            }
        }

        // =====================================================================
        // reflections: a mirrored camera renders the scene for the shiny floors and water
        // =====================================================================

        [AutoStaticsCleanup] static Shader reflectShader; [AutoStaticsCleanup] static bool reflectLooked;
        static Shader ReflectShader
        {
            get
            {
                if (!reflectLooked) { reflectLooked = true; reflectShader = Shader.Find(RenderKit.Urp ? "Aetherweave/PlanarReflectionURP" : "Aetherweave/PlanarReflection"); }
                return reflectShader != null && reflectShader.isSupported ? reflectShader : null;
            }
        }
        readonly List<Material> reflective = new List<Material>();
        Camera reflCam;
        RenderTexture reflRT;

        void SetupReflection()
        {
            if (reflective.Count == 0) { DropReflection(); return; }
            if (reflCam == null)
            {
                var go = new GameObject("ReflectionCamera");
                go.transform.SetParent(world.transform, false);
                reflCam = go.AddComponent<Camera>();
                reflCam.enabled = false;
            }
            MakeReflectionTexture();
        }

        void MakeReflectionTexture()
        {
            int div = ProtoSettings.Quality >= 2 ? 2 : 3;
            int w = Mathf.Max(64, Screen.width / div), h = Mathf.Max(64, Screen.height / div);
            if (reflRT != null && reflRT.width == w && reflRT.height == h) { foreach (var m in reflective) m.SetTexture("_ReflTex", reflRT); return; }
            if (reflRT != null) { reflRT.Release(); Object.Destroy(reflRT); }
            reflRT = new RenderTexture(w, h, 16);
            reflRT.name = "ArenaReflection";
            foreach (var m in reflective) m.SetTexture("_ReflTex", reflRT);
        }

        void DropReflection()
        {
            if (reflRT != null) { reflRT.Release(); Object.Destroy(reflRT); reflRT = null; }
            if (reflCam != null) { Object.Destroy(reflCam.gameObject); reflCam = null; }
        }

        /// <summary>Renders the scene mirrored in the floor plane (y = 0) into the reflection texture.</summary>
        void UpdateReflection()
        {
            if (reflCam == null || reflective.Count == 0 || cam == null) return;
            int div = ProtoSettings.Quality >= 2 ? 2 : 3;
            if (reflRT == null || reflRT.width != Mathf.Max(64, Screen.width / div) || reflRT.height != Mathf.Max(64, Screen.height / div)) MakeReflectionTexture();
            float planeY = arena == ProtoArena.Jungle ? -0.45f : (arena == ProtoArena.Forest || arena == ProtoArena.ShatteredArches || arena == ProtoArena.Duskwood || arena == ProtoArena.RootHollow) ? 0.02f : 0f;
            var normal = Vector3.up;
            float d = -planeY;
            var r = Matrix4x4.identity;
            r.m00 = 1f; r.m01 = 0f; r.m02 = 0f; r.m03 = 0f;
            r.m10 = 0f; r.m11 = -1f; r.m12 = 0f; r.m13 = -2f * d;
            r.m20 = 0f; r.m21 = 0f; r.m22 = 1f; r.m23 = 0f;
            r.m30 = 0f; r.m31 = 0f; r.m32 = 0f; r.m33 = 1f;
            reflCam.CopyFrom(cam);
            reflCam.enabled = false;
            reflCam.targetTexture = reflRT;
            reflCam.cullingMask = ~((1 << WaterLayer) | (1 << 5));
            reflCam.clearFlags = CameraClearFlags.SolidColor;
            reflCam.backgroundColor = cam.backgroundColor;
            reflCam.worldToCameraMatrix = cam.worldToCameraMatrix * r;
            // clip away everything below the floor so it does not show up in the reflection
            var cpos = reflCam.worldToCameraMatrix.MultiplyPoint(new Vector3(0, planeY + 0.04f, 0));
            var cnormal = reflCam.worldToCameraMatrix.MultiplyVector(normal).normalized;
            var clip = new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
            reflCam.projectionMatrix = cam.CalculateObliqueMatrix(clip);
            reflCam.transform.position = r.MultiplyPoint(cam.transform.position);
            var e = cam.transform.eulerAngles;
            reflCam.transform.eulerAngles = new Vector3(-e.x, e.y, e.z);
            GL.invertCulling = true;
            RenderKit.RenderTo(reflCam, reflRT);
            GL.invertCulling = false;
        }
    }

    /// <summary>Small textures made from noise for the natural arenas (sand, grass, earth, bark, leaves, rock, clouds).</summary>
    public static partial class ProtoTextures
    {
        [AutoStaticsCleanup] static Texture2D sand, grass, dirt, bark, leaves, rock, cloud, puff, petal, streak;

        static Texture2D Make(int size, System.Func<int, int, Color> f, bool alpha = false)
        {
            var t = new Texture2D(size, size, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) px[y * size + x] = f(x, y);
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.Apply(true);
            return t;
        }

        /// <summary>Tileable 2D noise: four Perlin samples blended so the texture's edges meet without seams or stripes.</summary>
        static float N(int x, int y, int size, float freq, float seed)
        {
            float fx = x / (float)size * freq, fy = y / (float)size * freq;
            float u = x / (float)size, v = y / (float)size;
            float a = Mathf.PerlinNoise(seed + fx, seed * 1.37f + fy);
            float b = Mathf.PerlinNoise(seed + fx - freq, seed * 1.37f + fy);
            float c = Mathf.PerlinNoise(seed + fx, seed * 1.37f + fy - freq);
            float d = Mathf.PerlinNoise(seed + fx - freq, seed * 1.37f + fy - freq);
            float n = Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
            // blending flattens the middle of the tile a little; stretch it back out
            return Mathf.Clamp01(0.5f + (n - 0.5f) * 1.5f);
        }

        static float Fbm(int x, int y, int size, float freq, float seed)
        {
            return N(x, y, size, freq, seed) * 0.55f + N(x, y, size, freq * 2f, seed + 11f) * 0.3f + N(x, y, size, freq * 4f, seed + 23f) * 0.15f;
        }

        public static Texture2D Sand()
        {
            if (sand == null) sand = Make(128, (x, y) =>
            {
                float rip = Mathf.Sin((y + Fbm(x, y, 128, 6f, 3f) * 40f) / 128f * Mathf.PI * 2f * 7f) * 0.5f + 0.5f;
                float n = Fbm(x, y, 128, 10f, 5f);
                float v = 0.82f + rip * 0.1f + (n - 0.5f) * 0.18f;
                return new Color(v, v * 0.97f, v * 0.92f, 1f);
            });
            return sand;
        }

        public static Texture2D Grass()
        {
            if (grass == null) grass = Make(128, (x, y) =>
            {
                float n = Fbm(x, y, 128, 8f, 9f), fine = N(x, y, 128, 48f, 2f);
                float v = 0.7f + (n - 0.5f) * 0.4f + (fine - 0.5f) * 0.35f;
                return new Color(v * 0.9f, v, v * 0.8f, 1f);
            });
            return grass;
        }

        public static Texture2D Dirt()
        {
            if (dirt == null) dirt = Make(128, (x, y) =>
            {
                float n = Fbm(x, y, 128, 8f, 17f), fine = N(x, y, 128, 40f, 4f);
                float v = 0.75f + (n - 0.5f) * 0.35f + (fine - 0.5f) * 0.2f;
                return new Color(v, v * 0.95f, v * 0.88f, 1f);
            });
            return dirt;
        }

        public static Texture2D Rock()
        {
            if (rock == null) rock = Make(64, (x, y) =>
            {
                float n = Fbm(x, y, 64, 6f, 29f);
                float v = 0.65f + (n - 0.5f) * 0.6f;
                return new Color(v, v, v * 0.96f, 1f);
            });
            return rock;
        }

        public static Texture2D Bark()
        {
            if (bark == null) bark = Make(64, (x, y) =>
            {
                float n = N(x, y, 64, 8f, 31f);
                float groove = Mathf.Sin((x / 64f + n * 0.15f) * Mathf.PI * 2f * 6f) * 0.5f + 0.5f;   // six bark ridges around the tile
                float v = 0.5f + groove * 0.25f + (n - 0.5f) * 0.4f;
                return new Color(v, v * 0.9f, v * 0.8f, 1f);
            });
            return bark;
        }

        public static Texture2D Leaves()
        {
            if (leaves == null) leaves = Make(64, (x, y) =>
            {
                float n = N(x, y, 64, 14f, 37f), f = N(x, y, 64, 30f, 3f);
                float v = 0.62f + (n - 0.5f) * 0.6f + (f - 0.5f) * 0.3f;
                return new Color(v * 0.9f, v, v * 0.8f, 1f);
            });
            return leaves;
        }

        public static Texture2D Cloud()
        {
            if (cloud == null) cloud = Make(128, (x, y) =>
            {
                float n = Fbm(x, y, 128, 5f, 41f);
                float v = Mathf.Clamp01(0.75f + (n - 0.5f) * 0.9f);
                return new Color(v, v, v, 1f);
            });
            return cloud;
        }

        /// <summary>A soft, lumpy cloud shape with a see-through edge.</summary>
        public static Texture2D CloudPuff()
        {
            if (puff == null) puff = Make(128, (x, y) =>
            {
                float u = (x - 64f) / 64f, v = (y - 50f) / 40f;
                float d = Mathf.Sqrt(u * u + v * v * 1.4f);
                float n = Fbm(x, y, 128, 6f, 47f);
                float a = Mathf.Clamp01((1f - d) * 1.6f + (n - 0.5f) * 1.2f) * (y > 34 ? 1f : Mathf.Clamp01(y / 34f));
                float shade = 0.82f + 0.18f * Mathf.Clamp01(y / 100f);
                return new Color(shade, shade, shade, a);
            }, true);
            return puff;
        }

        /// <summary>A small leaf or petal shape.</summary>
        public static Texture2D Petal()
        {
            if (petal == null) petal = Make(32, (x, y) =>
            {
                float u = (x - 15.5f) / 15.5f, v = (y - 15.5f) / 15.5f;
                float d = u * u * 2.6f + v * v;
                float a = Mathf.Clamp01((1f - d) * 4f);
                float vein = Mathf.Abs(u) < 0.06f ? 0.8f : 1f;
                return new Color(vein, vein, vein, a);
            }, true);
            return petal;
        }

        [AutoStaticsCleanup] static Texture2D chevrons;

        /// <summary>Gold chevrons pointing along the texture (for the aim line on the floor).</summary>
        public static Texture2D Chevrons()
        {
            if (chevrons == null) chevrons = Make(64, (x, y) =>
            {
                float u = Mathf.Abs((x - 31.5f) / 31.5f);
                float v = Mathf.Repeat(y / 64f + u * 0.45f, 1f);
                float band = Mathf.Clamp01(1f - Mathf.Abs(v - 0.5f) * 6f);
                float edge = Mathf.Clamp01((1f - u) * 3f);
                return new Color(1f, 1f, 1f, band * edge);
            }, true);
            return chevrons;
        }

        /// <summary>A long soft streak for blowing sand and wind.</summary>
        public static Texture2D Streak()
        {
            if (streak == null) streak = Make(64, (x, y) =>
            {
                float u = (x - 31.5f) / 31.5f, v = (y - 31.5f) / 31.5f;
                float a = Mathf.Clamp01(1f - Mathf.Abs(v)) * Mathf.Clamp01(1f - u * u);
                return new Color(1f, 1f, 1f, a * a);
            }, true);
            return streak;
        }
    }

    public static partial class Meshes
    {
        /// <summary>Points of light on a sphere, for a night sky.</summary>
        public static Mesh Stars(float r, int count, int seed)
        {
            var b = new Builder();
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float az = (float)rng.NextDouble() * Mathf.PI * 2f, el = Mathf.Asin((float)rng.NextDouble() * 0.95f + 0.04f);
                var dir = new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el));
                var right = Vector3.Cross(Vector3.up, dir).normalized;
                if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                var up = Vector3.Cross(dir, right);
                float s = 0.25f + (float)rng.NextDouble() * 0.45f;
                float br = 0.5f + (float)rng.NextDouble() * 0.5f;
                var col = new Color(br, br, Mathf.Min(1f, br + 0.1f), 1f);
                var c = dir * r + new Vector3(0, -8f, 0);
                int a0 = b.V(c - right * s - up * s, -dir, new Vector2(0, 0), col);
                int a1 = b.V(c - right * s + up * s, -dir, new Vector2(0, 1), col);
                int a2 = b.V(c + right * s + up * s, -dir, new Vector2(1, 1), col);
                int a3 = b.V(c + right * s - up * s, -dir, new Vector2(1, 0), col);
                b.Quad(a0, a1, a2, a3);
            }
            return b.Build();
        }

        /// <summary>A ring of hills: three bands of colour (base, middle, top). Smooth rolls gently; flatTop makes mesas.</summary>
        public static Mesh Ridge(float r, int seg, float minH, float maxH, int seed, Color baseCol, Color midCol, Color topCol, float smooth, bool flatTop, float baseY = -6f)
        {
            var b = new Builder();
            var rng = new System.Random(seed);
            float prev = minH;
            var heights = new float[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float target = minH + (float)rng.NextDouble() * (maxH - minH);
                if (flatTop && rng.NextDouble() < 0.55) target = prev;
                prev = Mathf.Lerp(target, prev, smooth);
                heights[i] = prev;
            }
            heights[seg] = heights[0];
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float h = heights[i];
                float jitter = 1f + ((i * 7919) % 13) / 130f;
                b.V(d * r * jitter + new Vector3(0, baseY, 0), -d, Vector2.zero, baseCol);
                b.V(d * r * jitter + new Vector3(0, h * 0.6f, 0), -d, Vector2.zero, midCol);
                b.V(d * (r * jitter + (flatTop ? 0f : 2f)) + new Vector3(0, h, 0), -d + Vector3.up * 0.4f, Vector2.zero, topCol);
            }
            for (int i = 0; i < seg; i++)
            {
                int k = i * 3, n = (i + 1) * 3;
                b.Quad(k, k + 1, n + 1, n);
                b.Quad(k + 1, k + 2, n + 2, n + 1);
            }
            return b.Build();
        }

        public static Mesh Cylinder(float radius, float h, int seg, float uvScale)
        {
            var b = new Builder();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float u = i / (float)seg * radius * Mathf.PI * 2f / uvScale;
                b.V(d * radius, d, new Vector2(u, 0), Color.white);
                b.V(d * radius * 0.85f + new Vector3(0, h, 0), d, new Vector2(u, h / uvScale), Color.white);
            }
            for (int i = 0; i < seg; i++) b.Quad(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2);
            int top = b.V(new Vector3(0, h, 0), Vector3.up, new Vector2(0.5f, 0.5f), Color.white);
            for (int i = 0; i < seg; i++) b.Tri(top, i * 2 + 1, i * 2 + 3);
            return b.Build();
        }

        /// <summary>A four-sided point (obelisk tips, statue crests).</summary>
        public static Mesh Pyramid(float w, float h)
        {
            var b = new Builder();
            float s = w / 2f;
            var tip = new Vector3(0, h, 0);
            var corners = new[] { new Vector3(-s, 0, -s), new Vector3(s, 0, -s), new Vector3(s, 0, s), new Vector3(-s, 0, s) };
            for (int i = 0; i < 4; i++)
            {
                var a = corners[i]; var c = corners[(i + 1) % 4];
                var n = Vector3.Cross(c - a, tip - a).normalized;
                b.Tri(b.V(a, n, Vector2.zero, Color.white), b.V(tip, n, new Vector2(0.5f, 1), Color.white), b.V(c, n, new Vector2(1, 0), Color.white));
            }
            return b.Build();
        }

        /// <summary>A lumpy ball (rocks, bushes, tree crowns), squashed flat at the bottom.</summary>
        public static Mesh Rock(float r, int seed, float bump)
        {
            var b = new Builder();
            var rng = new System.Random(seed);
            int rings = 6, seg = 9;
            var offs = new float[seg];
            for (int i = 0; i < seg; i++) offs[i] = 1f + ((float)rng.NextDouble() - 0.5f) * bump * 2f;
            for (int j = 0; j <= rings; j++)
            {
                float el = -0.2f + j / (float)rings * (Mathf.PI * 0.5f + 0.2f);
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    float k = offs[i % seg] * (1f + ((float)rng.NextDouble() - 0.5f) * bump);
                    if (j == rings) k = 1f;
                    var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el));
                    var p = d * r * k;
                    if (p.y < 0) p.y *= 0.3f;
                    b.V(p, d, new Vector2(i / (float)seg * 2f, j / (float)rings), Color.white);
                }
            }
            int row = seg + 1;
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++) b.Quad(j * row + i, (j + 1) * row + i, (j + 1) * row + i + 1, j * row + i + 1);
            return b.Build();
        }

        /// <summary>A palm frond: a long leaf that arches out from the trunk and droops at the tip.</summary>
        public static Mesh Leaf(float len, float width, float droop)
        {
            var b = new Builder();
            int seg = 6;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg;
                float z = t * len, y = t * 0.8f - t * t * droop, w = width * Mathf.Sin(Mathf.Min(1f, t * 1.2f + 0.1f) * Mathf.PI) * 0.5f;
                b.V(new Vector3(-w, y - w * 0.3f, z), Vector3.up, new Vector2(0, t), Color.white);
                b.V(new Vector3(w, y - w * 0.3f, z), Vector3.up, new Vector2(1, t), Color.white);
            }
            for (int i = 0; i < seg; i++) b.Quad(i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1);
            return b.Build();
        }

        /// <summary>A flat irregular pool shape.</summary>
        public static Mesh Blob(float r, int seg, int seed)
        {
            var b = new Builder();
            var rng = new System.Random(seed);
            int c0 = b.V(Vector3.zero, Vector3.up, new Vector2(0.5f, 0.5f), Color.white);
            var k = new float[seg];
            for (int i = 0; i < seg; i++) k[i] = 0.8f + (float)rng.NextDouble() * 0.35f;
            for (int i = 0; i < seg; i++) k[i] = (k[i] + k[(i + 1) % seg] + k[(i + seg - 1) % seg]) / 3f;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float rr = r * k[i % seg] * (Mathf.Abs(Mathf.Cos(a)) * 0.25f + 0.85f);
                var p = new Vector3(Mathf.Cos(a) * rr * 0.75f, 0, Mathf.Sin(a) * rr);
                b.V(p, Vector3.up, new Vector2(p.x / 4f, p.z / 4f), Color.white);
            }
            for (int i = 0; i < seg; i++) b.Tri(c0, c0 + 1 + i, c0 + 2 + i);
            return b.Build();
        }

        /// <summary>One bird wing (side -1 or 1), hinged at the body.</summary>
        public static Mesh Wing(int side)
        {
            var b = new Builder();
            int a = b.V(new Vector3(0, 0, 0.25f), Vector3.up, Vector2.zero, Color.white);
            int c = b.V(new Vector3(side * 1.1f, 0.1f, -0.15f), Vector3.up, Vector2.zero, Color.white);
            int d = b.V(new Vector3(0, 0, -0.35f), Vector3.up, Vector2.zero, Color.white);
            b.Tri(a, c, d);
            return b.Build();
        }
    }
}
