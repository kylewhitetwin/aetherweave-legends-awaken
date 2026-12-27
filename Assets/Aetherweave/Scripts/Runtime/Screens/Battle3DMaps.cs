using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    // =========================================================================
    // Battle maps for the 3D prototype, read from Resources/Battle3D/battle_maps.json.
    // Each map names an arena (the 3D scene), its time of day, its music, its monsters and a few looks.
    // Edit the maps in Aetherweave > Labs > Battle Map Lab (it writes the JSON), then press Play.
    // =========================================================================

    [System.Serializable]
    public class ProtoWave
    {
        /// <summary>Monster ids, as in Content/default_content.json (mossling, cinderbat, boss_elden...).</summary>
        public List<string> enemies = new List<string>();
    }

    [System.Serializable]
    public class ProtoCamera
    {
        public float yaw = 0f, pitch = 24f, distance = 15f;
    }

    [System.Serializable]
    public class ProtoMap
    {
        public string id = "map";
        public string name = "Battle Map";
        public string description = "";
        /// <summary>Campaign chapter this map belongs to (1-5), or 0 for none.</summary>
        public int chapter;
        /// <summary>The 3D scene: SunTemple, Desert, Forest, Summit, Jungle, ShatteredArches, SkyIsles, Duskwood, RootHollow, NightLoom.</summary>
        public string arena = "SunTemple";
        /// <summary>Noon, Dusk or Night.</summary>
        public string time = "Dusk";
        /// <summary>battle, boss, story, home, stage, chapter:1 to chapter:5, or res:Some/Path for a clip in a Resources folder.</summary>
        public string music = "battle";
        public string bossMusic = "boss";
        /// <summary>The campaign stage the monsters come from (its waves, level and power).</summary>
        public string stage = "1-4";
        public string bossStage = "";
        /// <summary>When filled, these waves replace the stage's own.</summary>
        public List<ProtoWave> waves = new List<ProtoWave>();
        public List<ProtoWave> bossWaves = new List<ProtoWave>();
        /// <summary>0 keeps the stage's own level / power.</summary>
        public int level;
        public float enemyPower;
        /// <summary>"" keeps the arena's own; or embers, sand, leaves, fireflies, petals, wind, snow, motes, glowworms, sparkles, none.</summary>
        public string particles = "";
        /// <summary>"" keeps the arena's own; or rain, snow, fog, ash, none.</summary>
        public string weather = "";
        public bool reflections = true;
        /// <summary>Optional colour overrides as hex ("#2a3468"); "" keeps the arena's own.</summary>
        public string skyTop = "", skyHorizon = "", fogColor = "";
        /// <summary>0 keeps the arena's own.</summary>
        public float fogStart, fogEnd, sunIntensity, torchIntensity;
        public ProtoCamera camera = new ProtoCamera();

        public ProtoArena Arena
        {
            get
            {
                foreach (ProtoArena a in System.Enum.GetValues(typeof(ProtoArena)))
                    if (string.Equals(a.ToString(), arena, System.StringComparison.OrdinalIgnoreCase)) return a;
                return ProtoArena.SunTemple;
            }
        }

        public ProtoTime Time
        {
            get
            {
                foreach (ProtoTime t in System.Enum.GetValues(typeof(ProtoTime)))
                    if (string.Equals(t.ToString(), time, System.StringComparison.OrdinalIgnoreCase)) return t;
                return ProtoTime.Dusk;
            }
        }

        /// <summary>Which fight this map sets up; two maps with the same key can swap scenery mid-fight.</summary>
        public string BattleKey(bool boss)
        {
            var w = boss ? bossWaves : waves;
            var s = boss && !string.IsNullOrEmpty(bossStage) ? bossStage : stage;
            var k = s + "|" + level + "|" + enemyPower;
            foreach (var x in w) k += "|" + string.Join(",", x.enemies.ToArray());
            return k;
        }
    }

    [System.Serializable]
    public class ProtoMapFile
    {
        /// <summary>Notes for anyone opening the file by hand (the Battle Map Lab keeps them).</summary>
        public List<string> _help = new List<string>();
        public string startMap = "";
        public List<ProtoMap> maps = new List<ProtoMap>();
    }

    public static partial class ProtoMaps
    {
        public const string ResourcePath = "Battle3D/battle_maps";
        [AutoStaticsCleanup] static ProtoMapFile file;

        /// <summary>Reads the JSON again (each time the prototype opens, so edits show up on the next Play).</summary>
        public static void Reload()
        {
            file = null;
            var ta = Resources.Load<TextAsset>(ResourcePath);
            if (ta != null)
            {
                try { file = JsonUtility.FromJson<ProtoMapFile>(ta.text); }
                catch (System.Exception e) { Debug.LogWarning("battle_maps.json could not be read: " + e.Message); }
            }
            if (file == null || file.maps == null || file.maps.Count == 0)
            {
                // nothing to read: one map, the original temple at dusk against stage 1-4
                file = new ProtoMapFile();
                file.maps.Add(new ProtoMap { id = "temple", name = "Sun Temple", arena = "SunTemple", time = "Dusk", stage = "1-4", bossStage = "1-6" });
            }
        }

        public static List<ProtoMap> All { get { if (file == null) Reload(); return file.maps; } }

        public static ProtoMap Get(string id)
        {
            foreach (var m in All) if (m != null && m.id == id) return m;
            return null;
        }

        /// <summary>The map picked in the menu, else the file's start map, else the first.</summary>
        public static ProtoMap Current
        {
            get
            {
                var m = Get(ProtoSettings.MapId);
                if (m == null && file != null) m = Get(file.startMap);
                return m ?? All[0];
            }
        }

        static StageData FindStage(string id)
        {
            if (string.IsNullOrEmpty(id) || Game.DB == null) return null;
            foreach (var s in Game.DB.stages) if (s != null && s.id == id) return s;
            return null;
        }

        /// <summary>The stage a map's fight uses: the campaign stage, or a copy with the map's own waves, level or power.</summary>
        public static StageData StageFor(ProtoMap m, bool boss)
        {
            string sid = boss && !string.IsNullOrEmpty(m.bossStage) ? m.bossStage : m.stage;
            var baseStage = FindStage(sid);
            var waves = boss ? m.bossWaves : m.waves;
            if (boss && waves.Count == 0 && string.IsNullOrEmpty(m.bossStage)) waves = m.waves;
            bool custom = waves.Count > 0 || m.level > 0 || m.enemyPower > 0;
            if (baseStage != null && !custom) return baseStage;

            var s = ScriptableObject.CreateInstance<StageData>();
            s.id = baseStage != null ? baseStage.id : (string.IsNullOrEmpty(sid) ? m.id : sid);
            s.displayName = baseStage != null ? baseStage.displayName : m.name;
            s.chapter = baseStage != null ? baseStage.chapter : Mathf.Max(0, m.chapter - 1);
            s.level = m.level > 0 ? m.level : baseStage != null ? baseStage.level : 3 + Mathf.Max(0, m.chapter - 1) * 6;
            s.enemyPower = m.enemyPower > 0 ? m.enemyPower : baseStage != null ? baseStage.enemyPower : 1f;
            s.enemyAttack = m.enemyPower > 0 ? m.enemyPower : baseStage != null ? baseStage.enemyAttack : 1f;
            s.isBoss = boss || (baseStage != null && baseStage.isBoss);
            s.waves = new List<EnemyWave>();
            if (waves.Count > 0)
            {
                foreach (var w in waves)
                {
                    var ew = new EnemyWave();
                    foreach (var id in w.enemies)
                    {
                        var e = Game.DB.Enemy(id);
                        if (e != null) ew.enemies.Add(e);
                        else Debug.LogWarning("battle_maps.json: no monster called '" + id + "' (map " + m.id + ")");
                    }
                    if (ew.enemies.Count > 0) s.waves.Add(ew);
                }
            }
            else if (baseStage != null) s.waves.AddRange(baseStage.waves);
            if (s.waves.Count == 0)
            {
                Debug.LogWarning("battle_maps.json: map " + m.id + " has no monsters; using stage 1-4.");
                var fallback = FindStage("1-4");
                if (fallback != null) return fallback;
            }
            return s;
        }

        /// <summary>The music a map asks for (null plays the normal battle track).</summary>
        public static AudioClip Music(string key, StageData stage)
        {
            var db = Game.DB;
            if (db == null || string.IsNullOrEmpty(key)) return null;
            key = key.Trim();
            string k = key.ToLowerInvariant();
            if (k == "battle") return db.BattleMusic;
            if (k == "boss") return db.bossMusic != null ? db.bossMusic : db.BattleMusic;
            if (k == "story") return db.storyMusic;
            if (k == "home") return db.HomeMusic;
            if (k == "stage") return db.StageMusic(stage);
            if (k.StartsWith("chapter:"))
            {
                int n;
                if (int.TryParse(k.Substring(8), out n) && n >= 1 && n <= db.chapterBattleMusic.Count && db.chapterBattleMusic[n - 1] != null) return db.chapterBattleMusic[n - 1];
                return db.BattleMusic;
            }
            if (k.StartsWith("res:"))
            {
                var clip = Resources.Load<AudioClip>(key.Substring(4));
                if (clip == null) Debug.LogWarning("battle_maps.json: no music at Resources/" + key.Substring(4));
                return clip;
            }
            return null;
        }

        public static bool Hex(string s, out Color c)
        {
            c = Color.white;
            return !string.IsNullOrEmpty(s) && ColorUtility.TryParseHtmlString(s.StartsWith("#") ? s : "#" + s, out c);
        }
    }

    /// <summary>The chapter maps: five scenes built from code, one for each campaign chapter.</summary>
    public partial class Battle3DScreen
    {
        ProtoMap map;
        class Bobber { public Transform t; public Vector3 home; public float phase, amount, spin; }
        readonly List<Bobber> bobbers = new List<Bobber>();

        /// <summary>Layers the map's own colour and light settings over the arena's.</summary>
        void ApplyMapLook()
        {
            if (map == null) return;
            Color c;
            if (ProtoMaps.Hex(map.skyTop, out c)) look.zenith = c;
            if (ProtoMaps.Hex(map.skyHorizon, out c)) look.horizon = c;
            if (ProtoMaps.Hex(map.fogColor, out c)) look.fog = c;
            if (map.fogStart > 0) look.fogStart = map.fogStart;
            if (map.fogEnd > 0) look.fogEnd = map.fogEnd;
            if (map.sunIntensity > 0) look.sunInt = map.sunIntensity;
            if (map.torchIntensity > 0) look.torch = map.torchIntensity;
        }

        void ApplyMapLife()
        {
            if (map == null || string.IsNullOrEmpty(map.particles)) return;
            switch (map.particles.Trim().ToLowerInvariant())
            {
                case "embers": lifeKind = LifeKind.Embers; break;
                case "sand": lifeKind = LifeKind.Sand; break;
                case "leaves": lifeKind = LifeKind.Leaves; break;
                case "fireflies": lifeKind = LifeKind.Fireflies; break;
                case "petals": lifeKind = LifeKind.Petals; break;
                case "wind": lifeKind = LifeKind.Wind; break;
                case "snow": lifeKind = LifeKind.Snow; break;
                case "motes": lifeKind = LifeKind.Motes; break;
                case "glowworms": lifeKind = LifeKind.Glowworms; break;
                case "sparkles": lifeKind = LifeKind.Sparkles; break;
                case "none": lifeKind = LifeKind.None; break;
            }
        }

        void UpdateBobbers(float time)
        {
            foreach (var b in bobbers)
            {
                if (b.t == null) continue;
                if (b.amount > 0) b.t.position = b.home + new Vector3(0, Mathf.Sin(time * 0.5f + b.phase) * b.amount, 0);
                if (b.spin != 0) b.t.localRotation = Quaternion.Euler(0, 0, time * b.spin) ;
            }
        }

        Material StoneMat(Color c) { return LitTex(UI.StoneTile != null ? UI.StoneTile.texture : null, c); }

        // ---------- Chapter I · The Shattered Arches ----------

        void BuildArches(Transform root)
        {
            var stoneTex = UI.StoneTile != null ? UI.StoneTile.texture : null;
            Ground(root, ProtoTextures.Grass(), timeOfDay == ProtoTime.Night ? C(96, 116, 100) : C(140, 160, 110), 41f, 5f);
            var floor = Piece("Floor", Meshes.Disc(ArenaRadius, 64, 4f, 14), LitTex(stoneTex, C(196, 184, 168)), root);
            floor.transform.position = new Vector3(0, 0.005f, 0);
            FightRing(root, C(200, 150, 70));
            // two sunken pools at the sides, still water that mirrors the arches
            for (int s = -1; s <= 1; s += 2)
            {
                var pool = ReflectiveFloor("Pool", Meshes.Blob(2.6f, 36, 11 + s), ProtoTextures.Dirt(), C(60, 86, 90), 0.7f, 0.006f, new Color(0.08f, 0.16f, 0.18f, 0.7f), root);
                pool.transform.position = new Vector3(s * 10.2f, 0.02f, 0.4f);
                Rocks(root, 6, 2.6f, 3.2f, C(150, 146, 136), 7 + s, 0.5f, new Vector3(s * 10.2f, 0, 0.4f));
            }
            // a ring of broken arches
            var stone = StoneMat(C(200, 190, 176));
            var moss = StoneMat(C(130, 150, 110));
            var rng = new System.Random(5);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + Mathf.PI / 8f;
                var centre = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 16.5f;
                var side = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a));
                bool broken = i % 3 == 1;
                for (int k = -1; k <= 1; k += 2)
                {
                    float h = broken && k == 1 ? 2.4f + (float)rng.NextDouble() : 6.2f;
                    var p = Piece("ArchPillar", Meshes.Box(1.1f, h, 1.1f, 1.5f), k == 1 && broken ? moss : stone, root);
                    p.transform.position = centre + side * (k * 2.2f);
                    p.transform.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
                    // ivy on the tops
                    var ivy = Piece("Ivy", Meshes.Rock(0.8f, i * 3 + k + 50, 0.3f), LitTex(ProtoTextures.Leaves(), C(70, 120, 60)), root);
                    ivy.transform.position = p.transform.position + new Vector3(0, h - 0.2f, 0);
                    ivy.transform.localScale = new Vector3(1.1f, 0.6f, 1.1f);
                }
                if (!broken)
                {
                    var lintel = Piece("Lintel", Meshes.Box(5.6f, 1f, 1.3f, 1.5f), stone, root);
                    lintel.transform.position = centre + new Vector3(0, 6.2f, 0);
                    lintel.transform.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
                }
                else
                {
                    // the fallen lintel lies in pieces
                    var piece = Piece("Fallen", Meshes.Box(2.6f, 0.9f, 1.2f, 1.5f), moss, root);
                    piece.transform.position = centre + side * 1.4f + new Vector3(0, 0.45f, 1.2f);
                    piece.transform.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 25f, 8f);
                }
            }
            // the great broken gateway behind the enemies, at the top of a stair
            for (int st = 0; st < 5; st++)
            {
                var step = Piece("Step", Meshes.Box(9f - st * 0.6f, 0.45f, 1.4f, 2f), stone, root);
                step.transform.position = new Vector3(0, st * 0.45f, 21f + st * 1.3f);
            }
            for (int k = -1; k <= 1; k += 2)
            {
                var gp = Piece("GatePillar", Meshes.Box(1.8f, k == 1 ? 11f : 7f, 1.8f, 1.5f), stone, root);
                gp.transform.position = new Vector3(k * 4.2f, 2.2f, 27f);
            }
            var arc = Piece("GateLintel", Meshes.Box(6f, 1.4f, 1.9f, 1.5f), stone, root);
            arc.transform.position = new Vector3(1.6f, 13.2f, 27f);
            arc.transform.rotation = Quaternion.Euler(0, 0, -14f);
            Piece("Ruins", Meshes.Ridge(43f, 96, 3f, 9f, 41, Tone(C(120, 112, 104)), Tone(C(150, 140, 128)), Tone(C(170, 160, 146)), 0.1f, true), Unlit(null, Color.white, 1004), root);
            Piece("FarHills", Meshes.Ridge(90f, 72, 6f, 18f, 43, Tone(C(70, 76, 80)), Tone(C(100, 100, 104)), Tone(C(130, 126, 128)), 0.7f, false), Unlit(null, Color.white, 1003), root);
            Bushes(root, 14, 15f, 19f, 71, C(80, 120, 64));
            var bronze = Metal(C(120, 86, 50));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f;
                Brazier(root, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 13.8f, bronze, 1.8f);
            }
            lifeKind = timeOfDay == ProtoTime.Noon ? LifeKind.Leaves : LifeKind.Motes;
        }

        // ---------- Chapter II · Skyreach Isles ----------

        void BuildSkyIsles(Transform root)
        {
            var stoneTex = UI.StoneTile != null ? UI.StoneTile.texture : null;
            // the arena is the flat top of a floating island
            var top = Piece("IslandTop", Meshes.Disc(16f, 64, 4f, 10), LitTex(ProtoTextures.Grass(), C(130, 170, 100)), root);
            top.transform.position = new Vector3(0, -0.04f, 0);
            var floor = Piece("Floor", Meshes.Disc(ArenaRadius, 64, 4f, 14), LitTex(stoneTex, C(214, 206, 190)), root);
            floor.transform.position = new Vector3(0, 0.005f, 0);
            FightRing(root, C(190, 150, 80));
            var under = Piece("Underside", Meshes.Cone(16f, 1.5f, 22f, 24, 31), LitTex(ProtoTextures.Rock(), C(150, 130, 116)), root);
            under.transform.position = new Vector3(0, -0.05f, 0);
            // a brass rail around the edge
            var brass = Metal(C(196, 150, 70));
            Piece("Rail", Meshes.Wall(15.6f, 0.12f, 64, 1f, 1), brass, root).transform.position = new Vector3(0, 1.1f, 0);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12f;
                var post = Piece("RailPost", Meshes.Box(0.18f, 1.2f, 0.18f, 1f), brass, root);
                post.transform.position = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 15.6f;
            }
            // brass gear towers and a cloudrail bridge to a market island
            for (int s = -1; s <= 1; s += 2)
            {
                var tower = Piece("GearTower", Meshes.Box(1.4f, 7f, 1.4f, 1.5f), StoneMat(C(190, 176, 156)), root);
                tower.transform.position = new Vector3(s * 12.5f, 0, 8f);
                var gear = Piece("Gear", Meshes.Gear(2.4f, 0.5f, 14), brass, root);
                gear.transform.position = new Vector3(s * 12.5f, 6.4f, 8f - 0.9f);
                bobbers.Add(new Bobber { t = gear.transform, home = gear.transform.position, spin = s * 20f });
                var small = Piece("SmallGear", Meshes.Gear(1.3f, 0.4f, 10), brass, root);
                small.transform.position = new Vector3(s * 12.5f + s * 2.9f, 7.6f, 8f - 0.9f);
                bobbers.Add(new Bobber { t = small.transform, home = small.transform.position, spin = -s * 37f });
            }
            var plank = LitTex(ProtoTextures.Bark(), C(150, 112, 80));
            for (int i = 0; i < 18; i++)
            {
                var p = Piece("Plank", Meshes.Box(2.4f, 0.16f, 0.8f, 1f), plank, root);
                p.transform.position = new Vector3(0, -0.1f - Mathf.Sin(i / 17f * Mathf.PI) * 1.2f, 16f + i * 1.0f);
            }
            for (int s = -1; s <= 1; s += 2)
                Piece("BridgeRope", Meshes.Box(0.08f, 0.08f, 18f, 1f), brass, root).transform.position = new Vector3(s * 1.2f, 0.9f, 24.5f);
            // islands drifting around the arena
            var rng = new System.Random(9);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f + 0.3f;
                float r = i == 0 ? 34f : 30f + (float)rng.NextDouble() * 34f;
                if (i == 0) a = 0f;   // the market island at the end of the bridge
                float size = i == 0 ? 8f : 3f + (float)rng.NextDouble() * 6f;
                var home = new Vector3(Mathf.Sin(a) * r, i == 0 ? -0.6f : -6f + (float)rng.NextDouble() * 16f, Mathf.Cos(a) * r);
                var isle = new GameObject("Isle").transform;
                isle.SetParent(root, false);
                isle.position = home;
                Piece("IsleTop", Meshes.Disc(size, 24, 3f, 3), LitTex(ProtoTextures.Grass(), C(120, 166, 96)), isle);
                Piece("IsleRock", Meshes.Cone(size, 0.6f, size * 1.6f, 14, 40 + i), LitTex(ProtoTextures.Rock(), C(146, 128, 112)), isle);
                int nTrees = i == 0 ? 0 : 1 + rng.Next(3);
                for (int k = 0; k < nTrees; k++)
                {
                    var tp = new Vector3((float)(rng.NextDouble() - 0.5) * size, 0, (float)(rng.NextDouble() - 0.5) * size);
                    var trunk = Piece("Trunk", Meshes.Cylinder(0.3f, 3f, 7, 1f), LitTex(ProtoTextures.Bark(), C(110, 88, 70)), isle);
                    trunk.transform.localPosition = tp;
                    var crown = Piece("Crown", Meshes.Rock(1.6f, i * 5 + k, 0.2f), LitTex(ProtoTextures.Leaves(), C(80, 140, 70)), isle);
                    crown.transform.localPosition = tp + new Vector3(0, 3.4f, 0);
                }
                if (i == 0)
                {
                    // market stalls with coloured awnings
                    Color[] awn = { C(200, 70, 60), C(230, 180, 60), C(70, 140, 190) };
                    for (int k = 0; k < 3; k++)
                    {
                        var stall = Piece("Stall", Meshes.Box(2f, 1.6f, 1.4f, 1f), LitTex(ProtoTextures.Bark(), C(150, 112, 80)), isle);
                        stall.transform.localPosition = new Vector3((k - 1) * 2.8f, 0, 3f);
                        var aw = Piece("Awning", Meshes.Box(2.4f, 0.15f, 1.9f, 1f), Lit(null, awn[k]), isle);
                        aw.transform.localPosition = new Vector3((k - 1) * 2.8f, 2.4f, 2.8f);
                        aw.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
                    }
                }
                if (i != 0) bobbers.Add(new Bobber { t = isle, home = home, phase = i * 1.7f, amount = 0.6f + (float)rng.NextDouble() });
            }
            var seaCol = timeOfDay == ProtoTime.Night ? C(50, 60, 100) : timeOfDay == ProtoTime.Dusk ? C(240, 180, 160) : C(240, 244, 250);
            var sea = Piece("CloudSea", Meshes.Disc(160f, 48, 30f, 4), Unlit(ProtoTextures.Cloud(), seaCol, 1002), root);
            sea.transform.position = new Vector3(0, -40f, 0);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                Brazier(root, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 13.9f, brass, 1.5f, true);
            }
            lifeKind = LifeKind.Wind;
        }

        // ---------- Chapter III · Duskwood ----------

        void BuildDuskwood(Transform root)
        {
            Ground(root, ProtoTextures.Grass(), C(70, 84, 76), 41f, 5f);
            var earth = Piece("Earth", Meshes.Disc(ArenaRadius, 64, 4f, 10), LitTex(ProtoTextures.Dirt(), C(110, 96, 86)), root);
            earth.transform.position = new Vector3(0, 0.005f, 0);
            FightRing(root, C(150, 110, 190));
            // a black pool that mirrors the lanterns
            var pool = ReflectiveFloor("Pool", Meshes.Blob(3f, 40, 21), ProtoTextures.Dirt(), C(30, 30, 46), 0.75f, 0.004f, new Color(0.05f, 0.05f, 0.1f, 0.8f), root);
            pool.transform.position = new Vector3(10.6f, 0.02f, -1f);
            // twisted dark trees close around the glade
            var rng = new System.Random(77);
            var bark = LitTex(ProtoTextures.Bark(), C(70, 60, 60));
            var leafA = LitTex(ProtoTextures.Leaves(), C(60, 70, 96));
            var leafB = LitTex(ProtoTextures.Leaves(), C(80, 60, 100));
            for (int i = 0; i < 36; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 16f + (float)rng.NextDouble() * 20f;
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                float h = 6f + (float)rng.NextDouble() * 5f;
                var pts = new[] { p, p + new Vector3((float)(rng.NextDouble() - 0.5) * 2f, h * 0.5f, (float)(rng.NextDouble() - 0.5) * 2f), p + new Vector3((float)(rng.NextDouble() - 0.5) * 3f, h, (float)(rng.NextDouble() - 0.5) * 3f) };
                Piece("Trunk", Meshes.Tube(pts, 0.5f, 0.15f, 7), bark, root);
                for (int k = 0; k < 3; k++)
                {
                    var b = Piece("Canopy", Meshes.Rock(2f + (float)rng.NextDouble(), i * 3 + k + 200, 0.25f), k % 2 == 0 ? leafA : leafB, root);
                    b.transform.position = pts[2] + new Vector3((float)(rng.NextDouble() - 0.5) * 2.4f, (float)rng.NextDouble() * 1.4f, (float)(rng.NextDouble() - 0.5) * 2.4f);
                    b.transform.localScale = new Vector3(1.2f, 0.7f, 1.2f);
                }
            }
            Piece("Treeline", Meshes.Ridge(42f, 120, 10f, 16f, 79, Tone(C(30, 30, 44)), Tone(C(44, 42, 62)), Tone(C(58, 54, 80)), 0.3f, false), Unlit(null, Color.white, 1004), root);
            // glowing mushrooms in clusters
            Color[] glow = { C(90, 230, 230), C(190, 120, 255), C(120, 255, 170) };
            for (int i = 0; i < 16; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 13.6f + (float)rng.NextDouble() * 3f;
                var c = glow[i % 3];
                var cap = Piece("Mushroom", Meshes.Rock(0.35f + (float)rng.NextDouble() * 0.3f, i + 300, 0.1f), Unlit(null, c, 2002), root);
                cap.transform.position = new Vector3(Mathf.Sin(a) * r, 0.25f, Mathf.Cos(a) * r);
                cap.transform.localScale = new Vector3(1f, 0.5f, 1f);
                var halo = Piece("MushroomGlow", Meshes.Quad(1.8f, 1.8f, 0.5f), Unlit(Soft, new Color(c.r, c.g, c.b, 0.35f), 2989), root);
                halo.transform.position = cap.transform.position + new Vector3(0, 0.3f, 0);
                flames.Add(halo.transform);
            }
            // lanterns on crooked posts
            var post = LitTex(ProtoTextures.Bark(), C(80, 66, 56));
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f + 0.5f;
                Brazier(root, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 14f, post, 2.4f, true);
            }
            Mist(root, 10, C(150, 130, 190), 0.22f);
            lifeKind = LifeKind.Fireflies;
        }

        // ---------- Chapter IV · Serpent Root Hollows ----------

        void BuildHollow(Transform root)
        {
            var stoneTex = UI.StoneTile != null ? UI.StoneTile.texture : null;
            Ground(root, ProtoTextures.Dirt(), C(96, 84, 72), 35f, 4f);
            var floor = Piece("Floor", Meshes.Disc(ArenaRadius, 64, 4f, 14), LitTex(stoneTex, C(140, 132, 118)), root);
            floor.transform.position = new Vector3(0, 0.005f, 0);
            FightRing(root, C(80, 200, 190));
            // drowned roots: a ring of dark water around the floor
            var water = ReflectiveFloor("RootWater", Meshes.Annulus(ArenaRadius + 0.6f, ArenaRadius + 3.6f, 96, 3f), ProtoTextures.Dirt(), C(30, 60, 64), 0.75f, 0.007f, new Color(0.04f, 0.12f, 0.14f, 0.75f), root);
            water.transform.position = new Vector3(0, 0.02f, 0);
            // great roots sweep down from the cave roof into the ground
            var root1 = LitTex(ProtoTextures.Bark(), C(110, 90, 76));
            var rng = new System.Random(13);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f + (float)rng.NextDouble() * 0.3f;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                float r = 19f + (float)rng.NextDouble() * 6f;
                var pts = new[] { d * (r + 6f) + new Vector3(0, 26f, 0), d * (r + 1f) + new Vector3(0, 12f, 0), d * r + new Vector3(0, 3f, 0), d * (r - 3f) + new Vector3(0, -0.5f, 0) };
                Piece("Root", Meshes.Tube(pts, 1.6f + (float)rng.NextDouble(), 0.5f, 9), root1, root);
            }
            // two roots arch right over the arena
            for (int s = -1; s <= 1; s += 2)
            {
                var pts = new[] { new Vector3(s * 22f, -1f, -6f), new Vector3(s * 14f, 12f, -2f), new Vector3(0, 17f, s * 3f), new Vector3(-s * 14f, 12f, 2f), new Vector3(-s * 22f, -1f, 6f) };
                Piece("ArchRoot", Meshes.Tube(pts, 1.3f, 1.3f, 9), root1, root);
            }
            // glowing fungus shelves and crystals
            Color[] glow = { C(90, 230, 220), C(120, 200, 255) };
            for (int i = 0; i < 14; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 17.5f + (float)rng.NextDouble() * 5f;
                var c = glow[i % 2];
                var crystal = Piece("Crystal", Meshes.Cone(0.5f, 0f, 1.6f + (float)rng.NextDouble() * 1.8f, 5, 500 + i, true), Unlit(null, c, 2002), root);
                crystal.transform.position = new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
                crystal.transform.rotation = Quaternion.Euler((float)(rng.NextDouble() - 0.5) * 30f, 0, (float)(rng.NextDouble() - 0.5) * 30f);
                var halo = Piece("CrystalGlow", Meshes.Quad(3f, 3f, 0.5f), Unlit(Soft, new Color(c.r, c.g, c.b, 0.3f), 2989), root);
                halo.transform.position = crystal.transform.position + new Vector3(0, 1f, 0);
                flames.Add(halo.transform);
            }
            // a cool light from the crystals across the floor
            for (int i = 0; i < 2; i++)
            {
                var lg = new GameObject("CrystalLight");
                lg.transform.SetParent(root, false);
                lg.transform.position = new Vector3(i == 0 ? -12f : 12f, 3f, 6f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.color = C(110, 230, 220); l.range = 18f; l.intensity = 1.2f;
            }
            Rocks(root, 18, 18f, 32f, C(110, 104, 96), 61, 1.6f);
            var stone = StoneMat(C(130, 126, 116));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                Brazier(root, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 12.2f, stone, 1.6f);
            }
            lifeKind = LifeKind.Glowworms;
        }

        /// <summary>The cave roof instead of a sky: dark rock, its glowworms like stars.</summary>
        void BuildCave(Transform root)
        {
            Piece("CaveRoof", Meshes.Dome(60f, 32, 12, C(14, 18, 20), C(36, 40, 40)), Unlit(null, Color.white, 1000), root);
            var worms = Piece("Glowworms", Meshes.Stars(58f, 520, 17), Unlit(Soft, C(110, 255, 230), 1001), root);
            worms.transform.localScale = new Vector3(1f, 0.7f, 1f);
            Piece("CaveWall", Meshes.Ridge(36f, 96, 14f, 26f, 89, C(20, 22, 24), C(34, 36, 36), C(48, 50, 48), 0.5f, false), Unlit(null, Color.white, 1004), root);
        }

        // ---------- Chapter V · The Loom of Night ----------

        void BuildLoom(Transform root)
        {
            // an obsidian floor inlaid with silver thread, polished like a mirror
            ReflectiveFloor("Floor", Meshes.Disc(ArenaRadius + 3f, 64, 4f, 14), UI.StoneTile != null ? UI.StoneTile.texture : null, C(70, 64, 90), 0.5f, 0f, new Color(0.08f, 0.06f, 0.14f, 0.6f), root);
            Piece("Inlay", Meshes.Annulus(ArenaRadius - 0.4f, ArenaRadius - 0.1f, 64, 1f), Unlit(null, C(200, 210, 255), 2002), root).transform.position = new Vector3(0, 0.02f, 0);
            Piece("Inlay2", Meshes.Annulus(6.6f, 6.8f, 64, 1f), Unlit(null, C(170, 150, 255), 2002), root).transform.position = new Vector3(0, 0.02f, 0);
            var edge = Piece("Edge", Meshes.Wall(ArenaRadius + 3f, 1.2f, 64, 2f, 1), StoneMat(C(60, 56, 80)), root);
            edge.transform.position = new Vector3(0, -1.2f, 0);
            // the floor stands on a wider terrace of dark stone that holds the loom
            Ground(root, ProtoTextures.Rock(), C(70, 64, 92), 40f, 5f, -1.2f);
            // giant spools stand around the floor
            var wood = LitTex(ProtoTextures.Bark(), C(110, 84, 110));
            var silver = Metal(C(190, 196, 220));
            var tops = new List<Vector3>();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + Mathf.PI / 8f;
                if (Mathf.Cos(a) < -0.6f) continue;   // keep the view from behind the heroes clear
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 14.9f;
                var core = Piece("Spool", Meshes.Cylinder(0.9f, 5f, 12, 1f), wood, root);
                core.transform.position = p + new Vector3(0, 0.6f, 0);
                var wound = Piece("Thread", Meshes.Cylinder(1.5f, 3.2f, 16, 1f), Unlit(null, i % 2 == 0 ? C(120, 110, 220) : C(220, 120, 200), 2001), root);
                wound.transform.position = p + new Vector3(0, 1.4f, 0);
                for (int k = 0; k < 2; k++)
                {
                    var disc = Piece("SpoolEnd", Meshes.Cylinder(1.8f, 0.4f, 16, 1f), silver, root);
                    disc.transform.position = p + new Vector3(0, k == 0 ? 0.6f : 5.2f, 0);
                }
                tops.Add(p + new Vector3(0, 5.8f, 0));
            }
            // the loom: two tall posts and a beam behind the enemies, threads running to every spool
            var loomWood = LitTex(ProtoTextures.Bark(), C(80, 64, 90));
            for (int s = -1; s <= 1; s += 2)
                Piece("LoomPost", Meshes.Box(1.4f, 23.2f, 1.4f, 2f), loomWood, root).transform.position = new Vector3(s * 9f, -1.2f, 26f);
            var beam = Piece("LoomBeam", Meshes.Box(20f, 1.4f, 1.6f, 2f), loomWood, root);
            beam.transform.position = new Vector3(0, 20f, 26f);
            var threadMat = Unlit(Soft, new Color(0.8f, 0.82f, 1f, 0.75f), 2995);
            for (int i = 0; i < tops.Count; i++)
            {
                var anchor = new Vector3(-8f + i * (16f / (tops.Count - 1)), 20f, 25.2f);
                var mid = (tops[i] + anchor) * 0.5f + new Vector3(0, -2f, 0);
                Piece("Thread", Meshes.Tube(new[] { tops[i], mid, anchor }, 0.06f, 0.06f, 4), threadMat, root);
            }
            for (int i = 0; i < 9; i++)
            {
                var p = new Vector3(-8f + i * 2f, -1f, 25.2f);
                Piece("Warp", Meshes.Tube(new[] { p, p + new Vector3(0, 20.9f, 0) }, 0.05f, 0.05f, 4), threadMat, root);
            }
            // a moon-orrery: silver rings turning slowly above the beam
            for (int k = 0; k < 3; k++)
            {
                var ring = Piece("Orrery", Meshes.Gear(3f + k * 1.4f, 0.12f, 0), silver, root);
                ring.transform.position = new Vector3(0, 27f, 26f);
                ring.transform.rotation = Quaternion.Euler(k * 30f, k * 50f, 0);
                bobbers.Add(new Bobber { t = ring.transform, home = ring.transform.position, spin = 8f + k * 6f });
            }
            Piece("FarHills", Meshes.Ridge(90f, 72, 6f, 16f, 97, Tone(C(40, 34, 70)), Tone(C(60, 50, 96)), Tone(C(90, 76, 130)), 0.6f, false), Unlit(null, Color.white, 1003), root);
            var silverMat = Metal(C(170, 176, 200));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f;
                Brazier(root, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 14.6f, silverMat, 1.6f, true);
            }
            lifeKind = LifeKind.Sparkles;
        }

        /// <summary>Low drifting banks of mist.</summary>
        void Mist(Transform root, int count, Color c, float alpha)
        {
            var rng = new System.Random(3);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 8f + (float)rng.NextDouble() * 16f;
                var m = Piece("Mist", Meshes.FlatQuad(14f + (float)rng.NextDouble() * 8f), Unlit(Soft, new Color(c.r, c.g, c.b, alpha), 2996), root);
                var home = new Vector3(Mathf.Sin(a) * r, 0.6f + (float)rng.NextDouble() * 0.8f, Mathf.Cos(a) * r);
                m.transform.position = home;
                bobbers.Add(new Bobber { t = m.transform, home = home, phase = i, amount = 0.25f });
            }
        }
    }

    public static partial class Meshes
    {
        /// <summary>A cone or frustum hanging down from y = 0 (island undersides), or rising up from it (crystals).</summary>
        public static Mesh Cone(float r0, float r1, float h, int seg, int seed, bool up = false)
        {
            var b = new Builder();
            var rng = new System.Random(seed);
            var jit = new float[seg];
            for (int i = 0; i < seg; i++) jit[i] = 1f + ((float)rng.NextDouble() - 0.5f) * 0.25f;
            bool down = !up;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float j = jit[i % seg];
                float u = i / (float)seg * 4f;
                if (down)
                {
                    b.V(d * r0 * j, d, new Vector2(u, 1), Color.white);
                    b.V(d * r1 * j + new Vector3(0, -h, 0), d, new Vector2(u, 0), Color.white);
                }
                else
                {
                    b.V(d * r0 * j, d, new Vector2(u, 0), Color.white);
                    b.V(d * r1 * j + new Vector3(0, h, 0), d, new Vector2(u, 1), Color.white);
                }
            }
            for (int i = 0; i < seg; i++) b.Quad(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2);
            return b.Build();
        }

        /// <summary>A tube along a path of points (roots, twisted trunks, threads), tapering from r0 to r1.</summary>
        public static Mesh Tube(Vector3[] pts, float r0, float r1, int sides)
        {
            var b = new Builder();
            // smooth the path a little
            var path = new List<Vector3>();
            for (int i = 0; i < pts.Length - 1; i++)
                for (int k = 0; k < 4; k++)
                {
                    float t = k / 4f;
                    var p0 = pts[Mathf.Max(0, i - 1)]; var p1 = pts[i]; var p2 = pts[i + 1]; var p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                    float t2 = t * t, t3 = t2 * t;
                    path.Add(0.5f * ((2f * p1) + (-1f * p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-1f * p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            path.Add(pts[pts.Length - 1]);
            int n = path.Count;
            var up = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                var fwd = (path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                var side = Vector3.Cross(fwd, Mathf.Abs(Vector3.Dot(fwd, up)) > 0.95f ? Vector3.right : up).normalized;
                var nrm = Vector3.Cross(side, fwd);
                float r = Mathf.Lerp(r0, r1, i / (float)(n - 1));
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    var d = side * Mathf.Cos(a) + nrm * Mathf.Sin(a);
                    b.V(path[i] + d * r, d, new Vector2(s / (float)sides * 2f, i / 3f), Color.white);
                }
            }
            int row = sides + 1;
            for (int i = 0; i < n - 1; i++)
                for (int s = 0; s < sides; s++) b.Quad(i * row + s, (i + 1) * row + s, (i + 1) * row + s + 1, i * row + s + 1);
            return b.Build();
        }

        /// <summary>A flat gear (or, with no teeth, a thin ring) in the XY plane.</summary>
        public static Mesh Gear(float r, float thick, int teeth)
        {
            var b = new Builder();
            int seg = Mathf.Max(24, teeth * 4);
            float inner = r * 0.78f;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float outer = teeth > 0 && (i / 2) % 2 == 0 ? r * 1.12f : r;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                b.V(d * inner, Vector3.back, Vector2.zero, Color.white);
                b.V(d * outer, Vector3.back, Vector2.zero, Color.white);
                b.V(d * inner + new Vector3(0, 0, thick), Vector3.forward, Vector2.zero, Color.white);
                b.V(d * outer + new Vector3(0, 0, thick), Vector3.forward, Vector2.zero, Color.white);
            }
            for (int i = 0; i < seg; i++)
            {
                int k = i * 4, nx = (i + 1) * 4;
                b.Quad(k, k + 1, nx + 1, nx);            // front face
                b.Quad(k + 2, k + 3, nx + 3, nx + 2);    // back face
                b.Quad(k + 1, k + 3, nx + 3, nx + 1);    // outer rim
            }
            if (teeth > 0)
            {
                // spokes
                for (int s = 0; s < 5; s++)
                {
                    float a = s * Mathf.PI * 2f / 5f;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var sd = new Vector3(-d.y, d.x, 0) * r * 0.08f;
                    int a0 = b.V(-sd + d * r * 0.12f, Vector3.back, Vector2.zero, Color.white);
                    int a1 = b.V(sd + d * r * 0.12f, Vector3.back, Vector2.zero, Color.white);
                    int a2 = b.V(sd + d * inner, Vector3.back, Vector2.zero, Color.white);
                    int a3 = b.V(-sd + d * inner, Vector3.back, Vector2.zero, Color.white);
                    b.Quad(a0, a1, a2, a3);
                }
            }
            return b.Build();
        }
    }
}
