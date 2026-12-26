using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Battle Map Lab: edit the 3D Battle Simulation Prototype's maps (one per campaign chapter and more):
    /// the arena, time of day, music, the normal and boss fights (stage and monster waves), the looks and the camera.
    /// The maps are kept in Resources/Battle3D/battle_maps.json, which the game reads when the prototype opens.
    /// </summary>
    public class BattleMapLab : EditorWindow
    {
        const string JsonPath = "Assets/Aetherweave/Resources/Battle3D/battle_maps.json";
        static readonly string[] Particles = { "", "embers", "sand", "leaves", "fireflies", "petals", "wind", "snow", "motes", "glowworms", "sparkles", "none" };
        static readonly string[] ParticleNames = { "Arena's own", "Embers", "Blowing sand", "Falling leaves", "Fireflies", "Petals", "Wind", "Snow", "Dust motes", "Glowworms", "Sparkles", "None" };
        static readonly string[] MusicKeys = { "battle", "boss", "stage", "story", "home", "chapter:1", "chapter:2", "chapter:3", "chapter:4", "chapter:5", "res:" };
        static readonly string[] MusicNames = { "Battle theme", "Boss theme", "The stage's own music", "Story theme", "Home theme", "Chapter 1 battle", "Chapter 2 battle", "Chapter 3 battle", "Chapter 4 battle", "Chapter 5 battle", "Custom clip (Resources)" };

        GameDatabase db;
        ProtoMapFile file;
        bool dirty;
        int selected, tab;
        Vector2 listScroll, scroll;
        string status = "";

        [MenuItem("Aetherweave/Labs/Battle Map Lab", false, 8)]
        public static void Open() { GetWindow<BattleMapLab>("Battle Map Lab").minSize = new Vector2(980, 640); }

        void OnEnable() { Load(); }

        void Load()
        {
            file = null;
            var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            if (ta != null)
            {
                try { file = JsonUtility.FromJson<ProtoMapFile>(ta.text); }
                catch (System.Exception e) { status = "Could not read the file: " + e.Message; }
            }
            if (file == null) file = new ProtoMapFile();
            if (file.maps == null) file.maps = new List<ProtoMap>();
            dirty = false;
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, file.maps.Count - 1));
        }

        void Save()
        {
            if (file._help == null || file._help.Count == 0) file._help = DefaultHelp();
            string json = JsonUtility.ToJson(file, true);
            string dir = System.IO.Path.GetDirectoryName(JsonPath);
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(JsonPath, json + "\n");
            AssetDatabase.ImportAsset(JsonPath);
            dirty = false;
            status = "Saved " + file.maps.Count + " maps to " + JsonPath + "  (" + System.DateTime.Now.ToString("HH:mm:ss") + ")";
        }

        static List<string> DefaultHelp()
        {
            return new List<string>
            {
                "Battle maps for the 3D Battle Simulation Prototype. Edit them in Aetherweave > Labs > Battle Map Lab (or here by hand), then press Play.",
                "arena: SunTemple, Desert, Forest, Summit, Jungle, ShatteredArches, SkyIsles, Duskwood, RootHollow, NightLoom. time: Noon, Dusk or Night.",
                "music / bossMusic: battle, boss, story, home, stage, chapter:1 to chapter:5, or res:Folder/Clip for an AudioClip in a Resources folder.",
                "stage / bossStage: the campaign stage the fight comes from. waves / bossWaves: optional monster ids that replace the stage's waves.",
                "level / enemyPower / fogStart / fogEnd / sunIntensity / torchIntensity: 0 keeps the default. Colours are hex (#2a3468) or empty."
            };
        }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
            if (file == null) Load();

            // the toolbar
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label(dirty ? "Battle maps  •  unsaved changes" : "Battle maps", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(70))) Save();
            if (GUILayout.Button("Revert", EditorStyles.toolbarButton, GUILayout.Width(70)) && (!dirty || EditorUtility.DisplayDialog("Revert?", "Throw away the unsaved changes?", "Revert", "Cancel"))) Load();
            if (GUILayout.Button("Open JSON", EditorStyles.toolbarButton, GUILayout.Width(90))) { var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath); if (ta != null) { Selection.activeObject = ta; EditorGUIUtility.PingObject(ta); } }
            EditorGUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.None);

            EditorGUILayout.BeginHorizontal();
            ListGUI();
            EditorGUILayout.BeginVertical();
            if (selected >= 0 && selected < file.maps.Count) MapGUI(file.maps[selected]);
            else EditorGUILayout.HelpBox("Add a map with + New.", MessageType.Info);
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        // ---------- the list of maps ----------

        void ListGUI()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(300));
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            for (int i = 0; i < file.maps.Count; i++)
            {
                var m = file.maps[i];
                var r = EditorGUILayout.GetControlRect(false, 46);
                if (i == selected) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                Swatch(new Rect(r.x + 2, r.y + 3, 56, 40), m.Arena, m.Time);
                bool start = m.id == file.startMap;
                GUI.Label(new Rect(r.x + 64, r.y + 3, r.width - 64, 18), (start ? "★ " : "") + m.name, EditorStyles.boldLabel);
                GUI.Label(new Rect(r.x + 64, r.y + 22, r.width - 64, 18), (m.chapter > 0 ? "Chapter " + m.chapter + " · " : "") + m.arena + " · " + m.time + " · " + m.id, EditorStyles.miniLabel);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { selected = i; GUI.FocusControl(null); Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ New"))
            {
                file.maps.Add(new ProtoMap { id = "map_" + System.DateTime.Now.ToString("HHmmss"), name = "New Map", arena = "SunTemple", time = "Dusk", stage = "1-4", bossStage = "1-6" });
                selected = file.maps.Count - 1; dirty = true;
            }
            bool has = selected >= 0 && selected < file.maps.Count;
            EditorGUI.BeginDisabledGroup(!has);
            if (GUILayout.Button("Duplicate"))
            {
                var copy = JsonUtility.FromJson<ProtoMap>(JsonUtility.ToJson(file.maps[selected]));
                copy.id += "_copy"; copy.name += " (copy)";
                file.maps.Insert(selected + 1, copy); selected++; dirty = true;
            }
            if (GUILayout.Button("Delete") && EditorUtility.DisplayDialog("Delete map?", "Remove \"" + file.maps[selected].name + "\"?", "Delete", "Cancel"))
            { file.maps.RemoveAt(selected); selected = Mathf.Max(0, selected - 1); dirty = true; }
            if (GUILayout.Button("▲", GUILayout.Width(28)) && selected > 0) { Swap(selected, selected - 1); selected--; }
            if (GUILayout.Button("▼", GUILayout.Width(28)) && selected < file.maps.Count - 1) { Swap(selected, selected + 1); selected++; }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        void Swap(int a, int b) { var t = file.maps[a]; file.maps[a] = file.maps[b]; file.maps[b] = t; dirty = true; }

        // ---------- one map ----------

        void MapGUI(ProtoMap m)
        {
            // header: name, swatch and the play buttons
            EditorGUILayout.BeginHorizontal();
            var sr = GUILayoutUtility.GetRect(120, 70, GUILayout.Width(120), GUILayout.Height(70));
            Swatch(sr, m.Arena, m.Time);
            EditorGUILayout.BeginVertical();
            GUILayout.Label(m.name, EditorStyles.boldLabel);
            GUILayout.Label(ProtoSettings.ArenaBlurb(m.Arena), LabUtil.Wrap);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("▶ Play this map", GUILayout.Height(26))) PlayMap(m, false);
            if (GUILayout.Button("▶ Play boss fight", GUILayout.Height(26))) PlayMap(m, true);
            EditorGUI.BeginDisabledGroup(file.startMap == m.id);
            if (GUILayout.Button(file.startMap == m.id ? "★ Start map" : "Make start map", GUILayout.Height(26))) { file.startMap = m.id; dirty = true; }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            tab = GUILayout.Toolbar(tab, new[] { "Map", "Fights", "Look", "Camera" }, GUILayout.Height(24));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUI.BeginChangeCheck();
            switch (tab)
            {
                case 0: MapTab(m); break;
                case 1: FightsTab(m); break;
                case 2: LookTab(m); break;
                case 3: CameraTab(m); break;
            }
            if (EditorGUI.EndChangeCheck()) dirty = true;
            Problems(m);
            EditorGUILayout.EndScrollView();
        }

        void MapTab(ProtoMap m)
        {
            m.id = EditorGUILayout.TextField(new GUIContent("Id", "A short unique name. Changing it resets players who picked this map."), m.id);
            m.name = EditorGUILayout.TextField("Name", m.name);
            EditorGUILayout.LabelField("Description (shown in Change arena; empty uses the arena's own)");
            m.description = EditorGUILayout.TextArea(m.description, GUILayout.Height(44));
            m.chapter = EditorGUILayout.IntSlider(new GUIContent("Chapter", "0 = not a chapter map"), m.chapter, 0, 5);
            if (m.chapter > 0) EditorGUILayout.LabelField(" ", db.ChapterName(m.chapter - 1), EditorStyles.miniLabel);
            LabUtil.Header("Scene");
            var arena = (ProtoArena)EditorGUILayout.EnumPopup("Arena", m.Arena);
            m.arena = arena.ToString();
            var time = (ProtoTime)EditorGUILayout.EnumPopup("Time of day", m.Time);
            m.time = time.ToString();
            if (arena == ProtoArena.RootHollow) EditorGUILayout.HelpBox("Serpent Root Hollows is underground: the time of day only tints the light.", MessageType.None);
            LabUtil.Header("Music");
            m.music = MusicField("Normal fight", m.music);
            m.bossMusic = MusicField("Boss fight", m.bossMusic);
        }

        string MusicField(string label, string key)
        {
            int idx = System.Array.IndexOf(MusicKeys, key);
            bool custom = key != null && key.StartsWith("res:");
            if (custom) idx = MusicKeys.Length - 1;
            if (idx < 0) idx = 0;
            int now = EditorGUILayout.Popup(label, idx, MusicNames);
            if (now != MusicKeys.Length - 1) return MusicKeys[now];
            // a custom clip must sit in a Resources folder so the game can load it by name
            string path = custom ? key.Substring(4) : "";
            AudioClip clip = null;
            if (!string.IsNullOrEmpty(path))
            {
                var guids = AssetDatabase.FindAssets(System.IO.Path.GetFileName(path) + " t:AudioClip");
                foreach (var g in guids)
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    if (ResourcesPath(p) == path) { clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p); break; }
                }
            }
            EditorGUI.indentLevel++;
            var picked = (AudioClip)EditorGUILayout.ObjectField("Clip", clip, typeof(AudioClip), false);
            if (picked != clip)
            {
                string rp = picked != null ? ResourcesPath(AssetDatabase.GetAssetPath(picked)) : null;
                if (picked != null && rp == null) EditorUtility.DisplayDialog("Not in a Resources folder", "Move the clip into a folder called Resources (for example Assets/Aetherweave/Resources/Music) so the game can load it.", "OK");
                else path = rp ?? "";
            }
            if (clip == null && !string.IsNullOrEmpty(path)) EditorGUILayout.HelpBox("No clip found at Resources/" + path + ".", MessageType.Warning);
            EditorGUI.indentLevel--;
            return "res:" + path;
        }

        static string ResourcesPath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            int i = assetPath.IndexOf("/Resources/");
            if (i < 0) return null;
            string p = assetPath.Substring(i + 11);
            int dot = p.LastIndexOf('.');
            return dot > 0 ? p.Substring(0, dot) : p;
        }

        void FightsTab(ProtoMap m)
        {
            EditorGUILayout.HelpBox("Each map has a normal fight and a boss fight (Menu > Battle in the game). A fight takes its level, power and waves from a campaign stage; fill in waves here to use your own monsters instead.", MessageType.None);
            m.level = EditorGUILayout.IntField(new GUIContent("Monster level", "0 keeps the stage's own level"), m.level);
            m.enemyPower = EditorGUILayout.FloatField(new GUIContent("Monster power", "Multiplies monster HP and ATK. 0 keeps the stage's own"), m.enemyPower);
            LabUtil.Header("Normal fight");
            m.stage = StageField("Stage", m.stage, false);
            WavesGUI(m.waves, m.stage, "normal");
            LabUtil.Header("Boss fight");
            m.bossStage = StageField("Stage", m.bossStage, true);
            WavesGUI(m.bossWaves, string.IsNullOrEmpty(m.bossStage) ? m.stage : m.bossStage, "boss");
            if (string.IsNullOrEmpty(m.bossStage) && m.bossWaves.Count == 0) EditorGUILayout.HelpBox("No boss stage or waves: the boss fight uses the normal fight.", MessageType.None);
        }

        string StageField(string label, string id, bool allowNone)
        {
            var ids = new List<string>(); var names = new List<string>();
            if (allowNone) { ids.Add(""); names.Add("(none)"); }
            foreach (var s in db.stages)
                if (s != null) { ids.Add(s.id); names.Add(s.id + "  " + s.displayName + (s.isBoss ? "  (boss)" : "") + "  · Lv " + s.level); }
            int idx = ids.IndexOf(id ?? "");
            if (idx < 0 && !string.IsNullOrEmpty(id)) { ids.Add(id); names.Add(id + "  (not found)"); idx = ids.Count - 1; }
            if (idx < 0) idx = 0;
            int now = EditorGUILayout.Popup(label, idx, names.ToArray());
            return ids.Count > 0 ? ids[now] : "";
        }

        void WavesGUI(List<ProtoWave> waves, string stageId, string key)
        {
            var stage = db.Stage(stageId);
            if (waves.Count == 0)
            {
                string from = stage != null ? WaveText(stage) : "no stage picked";
                EditorGUILayout.LabelField("Waves", "the stage's own: " + from, LabUtil.Wrap);
                EditorGUI.BeginDisabledGroup(stage == null);
                if (GUILayout.Button("Use my own waves (start from the stage's)", GUILayout.Width(300)))
                {
                    foreach (var w in stage.waves) { var pw = new ProtoWave(); foreach (var e in w.enemies) if (e != null) pw.enemies.Add(e.id); waves.Add(pw); }
                    dirty = true;
                }
                EditorGUI.EndDisabledGroup();
                return;
            }
            var ids = new List<string>(); var names = new List<string>();
            foreach (var e in db.enemies)
                if (e != null) { ids.Add(e.id); names.Add(e.displayName + "  (" + e.id + ")" + (e.isBoss ? "  boss" : "")); }
            for (int w = 0; w < waves.Count; w++)
            {
                var wave = waves[w];
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Wave " + (w + 1), EditorStyles.boldLabel, GUILayout.Width(60));
                for (int i = 0; i < wave.enemies.Count; i++)
                {
                    EditorGUILayout.BeginVertical(GUILayout.Width(150));
                    var e = db.Enemy(wave.enemies[i]);
                    var pr = GUILayoutUtility.GetRect(64, 64, GUILayout.Width(64), GUILayout.Height(64));
                    LabUtil.DrawSprite(pr, e != null ? e.portrait : null, e != null ? e.tint : Color.white);
                    int idx = ids.IndexOf(wave.enemies[i]);
                    if (idx < 0) { ids.Add(wave.enemies[i]); names.Add(wave.enemies[i] + "  (not found)"); idx = ids.Count - 1; }
                    int now = EditorGUILayout.Popup(idx, names.ToArray(), GUILayout.Width(146));
                    if (now != idx) { wave.enemies[i] = ids[now]; dirty = true; }
                    if (GUILayout.Button("Remove", EditorStyles.miniButton, GUILayout.Width(70))) { wave.enemies.RemoveAt(i); dirty = true; GUIUtility.ExitGUI(); }
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.BeginVertical(GUILayout.Width(90));
                EditorGUI.BeginDisabledGroup(wave.enemies.Count >= 5);
                if (GUILayout.Button("+ Monster")) { wave.enemies.Add(ids.Count > 0 ? ids[0] : "mossling"); dirty = true; }
                EditorGUI.EndDisabledGroup();
                if (GUILayout.Button("Delete wave")) { waves.RemoveAt(w); dirty = true; GUIUtility.ExitGUI(); }
                EditorGUILayout.EndVertical();
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(4);
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ Wave", GUILayout.Width(100))) { waves.Add(new ProtoWave { enemies = new List<string> { ids.Count > 0 ? ids[0] : "mossling" } }); dirty = true; }
            if (GUILayout.Button("Use the stage's waves", GUILayout.Width(170)) && EditorUtility.DisplayDialog("Use the stage's waves?", "Clear these waves and use the stage's own?", "Clear", "Cancel")) { waves.Clear(); dirty = true; }
            EditorGUILayout.EndHorizontal();
        }

        static string WaveText(StageData s)
        {
            var parts = new List<string>();
            foreach (var w in s.waves)
            {
                var n = new List<string>();
                foreach (var e in w.enemies) if (e != null) n.Add(e.displayName);
                parts.Add(string.Join(", ", n.ToArray()));
            }
            return string.Join("  |  ", parts.ToArray());
        }

        void LookTab(ProtoMap m)
        {
            int p = System.Array.IndexOf(Particles, (m.particles ?? "").ToLowerInvariant());
            m.particles = Particles[EditorGUILayout.Popup("Drifting particles", Mathf.Max(0, p), ParticleNames)];
            m.reflections = EditorGUILayout.Toggle(new GUIContent("Reflections", "Mirror floors and water (they also need Graphics Medium or High in the game)"), m.reflections);
            LabUtil.Header("Sky and fog (unticked keeps the arena's own)");
            m.skyTop = HexField("Sky top", m.skyTop, new Color32(42, 52, 104, 255));
            m.skyHorizon = HexField("Sky horizon", m.skyHorizon, new Color32(236, 150, 96, 255));
            m.fogColor = HexField("Fog colour", m.fogColor, new Color32(214, 140, 104, 255));
            m.fogStart = OptionalSlider("Fog starts at", m.fogStart, 5f, 150f, 30f);
            m.fogEnd = OptionalSlider("Fog ends at", m.fogEnd, 30f, 320f, 140f);
            LabUtil.Header("Light (unticked keeps the arena's own)");
            m.sunIntensity = OptionalSlider("Sun / moon", m.sunIntensity, 0.05f, 2f, 1f);
            m.torchIntensity = OptionalSlider("Braziers", m.torchIntensity, 0.05f, 3f, 1.25f);
        }

        string HexField(string label, string hex, Color fallback)
        {
            Color c;
            bool on = ProtoMaps.Hex(hex, out c);
            EditorGUILayout.BeginHorizontal();
            bool now = EditorGUILayout.Toggle(label, on);
            EditorGUI.BeginDisabledGroup(!now);
            var picked = EditorGUILayout.ColorField(on ? c : fallback);
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            return now ? "#" + ColorUtility.ToHtmlStringRGB(picked).ToLowerInvariant() : "";
        }

        static float OptionalSlider(string label, float value, float min, float max, float fallback)
        {
            EditorGUILayout.BeginHorizontal();
            bool on = EditorGUILayout.Toggle(label, value > 0f);
            EditorGUI.BeginDisabledGroup(!on);
            float v = EditorGUILayout.Slider(value > 0f ? value : fallback, min, max);
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            return on ? v : 0f;
        }

        void CameraTab(ProtoMap m)
        {
            if (m.camera == null) m.camera = new ProtoCamera();
            EditorGUILayout.HelpBox("Where the camera starts (and where View in the game returns it). Yaw turns around the arena (0 = behind your team), pitch tilts down, distance zooms.", MessageType.None);
            m.camera.yaw = EditorGUILayout.Slider("Yaw", m.camera.yaw, -180f, 180f);
            m.camera.pitch = EditorGUILayout.Slider("Pitch", m.camera.pitch, 8f, 62f);
            m.camera.distance = EditorGUILayout.Slider("Distance", m.camera.distance, 8f, 22f);
            if (GUILayout.Button("Reset to the default view", GUILayout.Width(200))) { m.camera = new ProtoCamera(); dirty = true; }
        }

        // ---------- checks ----------

        void Problems(ProtoMap m)
        {
            var p = new List<string>();
            if (string.IsNullOrEmpty(m.id)) p.Add("The map needs an id.");
            foreach (var o in file.maps) if (o != m && o.id == m.id) { p.Add("Another map has the id \"" + m.id + "\"."); break; }
            if (!string.IsNullOrEmpty(m.stage) && db.Stage(m.stage) == null) p.Add("No stage called " + m.stage + ".");
            if (!string.IsNullOrEmpty(m.bossStage) && db.Stage(m.bossStage) == null) p.Add("No stage called " + m.bossStage + ".");
            if (string.IsNullOrEmpty(m.stage) && m.waves.Count == 0) p.Add("The normal fight has no stage and no waves.");
            foreach (var list in new[] { m.waves, m.bossWaves })
                foreach (var w in list)
                {
                    if (w.enemies.Count == 0) p.Add("A wave has no monsters.");
                    foreach (var id in w.enemies) if (db.Enemy(id) == null) p.Add("No monster called \"" + id + "\".");
                }
            if (!string.IsNullOrEmpty(file.startMap) && ProtoFind(file.startMap) == null) p.Add("The start map \"" + file.startMap + "\" does not exist.");
            if (p.Count > 0) EditorGUILayout.HelpBox(string.Join("\n", p.ToArray()), MessageType.Warning);
        }

        ProtoMap ProtoFind(string id) { foreach (var o in file.maps) if (o.id == id) return o; return null; }

        void PlayMap(ProtoMap m, bool boss)
        {
            if (dirty) Save();
            LabUtil.PlayBattleMap(m.id, boss);
        }

        /// <summary>A small picture of the map: its sky over its ground, for the list and the header.</summary>
        static void Swatch(Rect r, ProtoArena a, ProtoTime t)
        {
            Color top, hor, ground;
            switch (t)
            {
                case ProtoTime.Noon: top = new Color32(64, 128, 214, 255); hor = new Color32(226, 222, 206, 255); break;
                case ProtoTime.Night: top = new Color32(8, 12, 34, 255); hor = new Color32(34, 44, 84, 255); break;
                default: top = new Color32(42, 52, 104, 255); hor = new Color32(236, 150, 96, 255); break;
            }
            switch (a)
            {
                case ProtoArena.Desert: ground = new Color32(232, 196, 140, 255); break;
                case ProtoArena.Forest: ground = new Color32(110, 150, 80, 255); break;
                case ProtoArena.Summit: ground = new Color32(186, 168, 150, 255); break;
                case ProtoArena.Jungle: ground = new Color32(60, 110, 96, 255); break;
                case ProtoArena.ShatteredArches: ground = new Color32(196, 184, 168, 255); break;
                case ProtoArena.SkyIsles: ground = new Color32(130, 170, 100, 255); break;
                case ProtoArena.Duskwood: ground = new Color32(70, 84, 76, 255); break;
                case ProtoArena.RootHollow: top = new Color32(14, 18, 20, 255); hor = new Color32(36, 40, 40, 255); ground = new Color32(110, 96, 86, 255); break;
                case ProtoArena.NightLoom: ground = new Color32(70, 64, 90, 255); break;
                default: ground = new Color32(205, 190, 172, 255); break;
            }
            if (t == ProtoTime.Night && a != ProtoArena.RootHollow) ground = Color.Lerp(ground * 0.4f, new Color32(30, 40, 80, 255), 0.3f);
            float skyH = r.height * 0.68f;
            int bands = 8;
            for (int i = 0; i < bands; i++)
                EditorGUI.DrawRect(new Rect(r.x, r.y + skyH * i / bands, r.width, skyH / bands + 1), Color.Lerp(top, hor, i / (float)(bands - 1)));
            EditorGUI.DrawRect(new Rect(r.x, r.y + skyH, r.width, r.height - skyH), ground);
        }
    }
}
