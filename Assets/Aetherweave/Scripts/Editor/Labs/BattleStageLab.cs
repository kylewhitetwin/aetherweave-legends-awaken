using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Battle Stage Lab: see any HD-2D battle place in the real battle screen (Play mode, the free test fight), tune its
    /// light, stand props in it, count what it costs and take pictures. Works on a copy; only Save writes
    /// Resources/BattleStageLooks.asset, which real fights read (BattleStageLooks). The hooks into the battle screen are in
    /// BattleStageLabHooks.cs and exist only in the editor.
    /// </summary>
    public class BattleStageLab : EditorWindow
    {
        const string AssetPath = "Assets/Aetherweave/Resources/BattleStageLooks.asset";
        const string ModelFolder = "Assets/Aetherweave/Resources/Models/Nature";
        const string Pictures = "StagePictures";                       // beside Assets, ignored by git
        const int MaxDraws = 35, MaxTriangles = 60000, MaxLights = 4;   // the stage plan's budget for a mid-range phone
        const double Settle = 0.3;                                     // seconds without a change before the place is rebuilt

        static readonly string[] Places = { "Courtyard", "Jungle", "Fields", "Water: causeway", "Inside: stone hall", "Mountains: road", "City: market street", "Ruins", "Water: shore", "Inside: storeroom", "Inside: tomb", "Inside: throne hall", "Inside: roots (the Depths)", "Inside: Sunwheel chamber", "Mountains: rope bridge", "Mountains: high pass", "City: canal gardens", "Sun temple", "The black river", "Inside: Hall of Two Truths" };
        static readonly string[] Hours = { "Dawn", "Day", "Dusk", "Night" };
        static readonly string[] Airs = { "Clear", "Mist", "Smoke", "Siege", "Storm" };
        static readonly string[] LineUps = { "One in front, one behind", "Three small", "Three large", "A boss", "The chosen fight's own" };
        static readonly string[] Shared = { "Brazier", "Banner", "Leaves" };

        [SerializeField] StageChoice look = new StageChoice(StageKind.Jungle, StageHour.Day);   // kept while the window is open
        [SerializeField] int place = (int)StageKind.Jungle, hour = (int)StageHour.Day, air, quality = 1, lineUp, tab;
        [SerializeField] string fight = "";
        [SerializeField] bool fighters = true, screenOn = true, guides, moving;
        [SerializeField] BattleStageLooks draft;     // the working copy
        [SerializeField] string draftText = "", savedText = "";

        BattleStageScreen screen;     // the one we last set up
        [SerializeField] bool openWhenReady;   // kept while Play mode starts
        StageData dummy;              // the line-up's made-up fight
        double rebuildAt = -1;
        Vector2 scroll;
        string status = "";
        int draws, triangles, casters, lights;
        string[] models;
        // taking all the pictures: which one, which step, and the frame to go on at
        List<StageChoice> shots; int shot, shotStep, shotFrame; string shotFolder;

        [MenuItem("Aetherweave/Labs/Battle Stage Lab", false, 11)]
        public static void Open() { GetWindow<BattleStageLab>("Battle Stage Lab").minSize = new Vector2(460, 620); }

        // ---------------------------------------------------------------- the working copy

        void OnEnable()
        {
            saveChangesMessage = "The Battle Stage Lab has changes that aren't saved.";
            Undo.undoRedoPerformed += AfterUndo;
            if (draft == null)
            {
                bool had = !string.IsNullOrEmpty(draftText);
                draft = NewLooks();
                if (had) JsonUtility.FromJsonOverwrite(draftText, draft);   // the copy was lost but not its text
                else LoadSaved();
            }
            NoteChanges();
        }

        void OnDisable() { Undo.undoRedoPerformed -= AfterUndo; }

        void OnDestroy()
        {
            if (Live) { var s = Screen; s.LabGuides(false); s.LabSee(true, true); }
            if (dummy != null && !Live) DestroyImmediate(dummy);
            if (draft != null) { Undo.ClearUndo(draft); DestroyImmediate(draft); }
        }

        static BattleStageLooks NewLooks()
        {
            var a = CreateInstance<BattleStageLooks>();
            a.hideFlags = HideFlags.DontSave;   // survives entering Play, never lands in a scene
            return a;
        }

        static string TextOf(BattleStageLooks a) { return JsonUtility.ToJson(a); }

        static string SavedOnDisk()
        {
            var a = AssetDatabase.LoadAssetAtPath<BattleStageLooks>(AssetPath);
            if (a != null) return TextOf(a);
            a = NewLooks();
            string empty = TextOf(a);
            DestroyImmediate(a);
            return empty;
        }

        void LoadSaved() { savedText = SavedOnDisk(); JsonUtility.FromJsonOverwrite(savedText, draft); }

        void NoteChanges() { draftText = TextOf(draft); hasUnsavedChanges = draftText != savedText; }

        void AfterUndo() { NoteChanges(); Rebuild(0); Repaint(); }

        public override void SaveChanges()
        {
            if (Save()) base.SaveChanges();
        }

        bool Save()
        {
            if (SavedOnDisk() != savedText && !EditorUtility.DisplayDialog("The saved looks have changed", "Resources/BattleStageLooks.asset isn't what this window opened. Write over it?", "Write over it", "Cancel")) return false;
            var a = AssetDatabase.LoadAssetAtPath<BattleStageLooks>(AssetPath);
            bool made = a == null;
            if (made) a = CreateInstance<BattleStageLooks>();
            JsonUtility.FromJsonOverwrite(TextOf(draft), a);
            if (made) AssetDatabase.CreateAsset(a, AssetPath); else LabUtil.Dirty(a);
            AssetDatabase.SaveAssetIfDirty(a);
            savedText = TextOf(draft);
            NoteChanges();
            status = "Saved (" + System.DateTime.Now.ToString("HH:mm:ss") + "). Real fights use it from now on.";
            return true;
        }

        void Revert()
        {
            if (!EditorUtility.DisplayDialog("Go back to the saved looks?", "This throws away every change since the last Save, in all places. (Undo brings them back.)", "Throw them away", "Cancel")) return;
            Undo.RecordObject(draft, "Revert stage looks");
            LoadSaved();
            NoteChanges(); Rebuild(0);
            status = "Back to the saved looks.";
        }

        // ---------------------------------------------------------------- the stage in Play mode

        static BattleStageScreen Screen { get { return EditorApplication.isPlaying && GameRoot.I != null ? GameRoot.I.Current as BattleStageScreen : null; } }
        static bool Live { get { var s = Screen; return s != null && s.LabReady; } }

        /// <summary>What the light and the props are kept under: a place that isn't built yet is the courtyard.</summary>
        StageChoice Shown { get { return BattleStagePlaces.Shown(look); } }

        void Rebuild(double wait) { rebuildAt = EditorApplication.timeSinceStartup + wait; }

        void Update()
        {
            if (!EditorApplication.isPlaying) { screen = null; if (shots != null) StopShots("Stopped: Play mode ended."); return; }
            if (openWhenReady && GameRoot.I != null && GameRoot.I.Current != null) { openWhenReady = false; if (Screen == null) GameRoot.I.Navigate(ScreenId.BattleStage); Repaint(); }
            if (!Live) { if (shots != null) StopShots("Stopped: the stage was closed."); return; }
            var s = Screen;
            if (s != screen) { screen = s; ShowLineUp(); Rebuild(0); Repaint(); }
            if (shots != null) { StepShots(s); return; }
            if (rebuildAt >= 0 && EditorApplication.timeSinceStartup >= rebuildAt) { Show(s, look); Repaint(); }
            s.LabSee(fighters, screenOn);   // a new wave brings new fighters
            s.LabGuides(guides);
        }

        void Show(BattleStageScreen s, StageChoice c)
        {
            rebuildAt = -1;
            s.LabShow(c, quality, draft);
            s.LabCount(out draws, out triangles, out casters, out lights);
        }

        // ---------- dummy line-ups ----------

        void ShowLineUp()
        {
            var db = Game.DB;
            string[] want = lineUp == 0 ? new[] { "thornboar", "gloommoth" } : lineUp == 1 ? new[] { "mossling", "cinderbat", "mossling" }
                          : lineUp == 2 ? new[] { "sungolem", "stone_guardian", "cragroller" } : new[] { "boss_durgan" };
            var wave = new EnemyWave();
            foreach (var id in want) { var e = db.Enemy(id); if (e != null) wave.enemies.Add(e); }
            // the last wave of the mission picked in "Or a fight", at its own level
            var own = lineUp == 4 ? db.stages.Find(x => x != null && x.id == fight && x.waves.Count > 0) : null;
            if (own != null) { wave.enemies.Clear(); wave.enemies.AddRange(own.waves[own.waves.Count - 1].enemies); }
            if (wave.enemies.Count == 0) foreach (var e in db.enemies) if (e != null && e.isBoss == (lineUp == 3)) { wave.enemies.Add(e); break; }
            if (wave.enemies.Count == 0) { status = "No enemies found for that line-up."; return; }
            var fake = CreateInstance<StageData>();
            fake.hideFlags = HideFlags.DontSave;
            fake.id = "lab"; fake.displayName = "Battle Stage Lab"; fake.chapter = -1; fake.level = own != null ? own.level : 10;
            fake.waves = new List<EnemyWave> { wave };
            if (moving) Screen.LabPlay(fake); else Screen.LabLineUp(fake);
            if (dummy != null) DestroyImmediate(dummy);
            dummy = fake;
        }

        // ---------------------------------------------------------------- the window

        void OnGUI()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label(hasUnsavedChanges ? "Battle stages  •  unsaved changes" : "Battle stages", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            EditorGUI.BeginDisabledGroup(!hasUnsavedChanges);
            if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(70))) Save();
            if (GUILayout.Button("Revert", EditorStyles.toolbarButton, GUILayout.Width(70))) Revert();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.None);

            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("The lab shows places in the game's own battle screen, so the game has to be running. Your changes stay in this window when you start or stop it.", MessageType.Info);
                if (GUILayout.Button("Start the game and open the stage", GUILayout.Height(34))) { openWhenReady = true; LabUtil.EnterPlay(); }
                return;
            }
            if (!Live)
            {
                var s = Screen;
                if (s != null && !s.LabIsRealFight) EditorGUILayout.HelpBox("The stage is opening. If it stays empty, put at least one hero in your team first (Heroes > Build Team).", MessageType.Info);
                else
                {
                    bool fighting = GameRoot.I != null && GameRoot.I.CurrentId == ScreenId.Battle;
                    EditorGUILayout.HelpBox(fighting ? "A real fight is running. Opening the lab's stage leaves it." : "The lab's stage isn't open.", fighting ? MessageType.Warning : MessageType.Info);
                    if (GameRoot.I != null && GUILayout.Button("Open the stage", GUILayout.Height(34))) openWhenReady = true;
                }
                return;
            }
            if (shots != null)
            {
                EditorGUILayout.HelpBox("Taking picture " + (shot + 1) + " of " + shots.Count + ". Keep the Game view open" + (EditorApplication.isPaused ? ", and un-pause the game." : "."), MessageType.Info);
                if (GUILayout.Button("Stop")) StopShots("Stopped after " + shot + " pictures.");
                return;
            }

            LookGUI();
            SeeGUI();
            NumbersGUI();
            tab = GUILayout.Toolbar(tab, new[] { "Light", "Props", "Pictures" }, GUILayout.Height(24));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (tab == 0) LightGUI(); else if (tab == 1) PropsGUI(); else PicturesGUI();
            EditorGUILayout.EndScrollView();
        }

        static GUIContent Tip(string label, string tip) { return new GUIContent(label, tip); }

        // ---------- 1: look ----------

        void LookGUI()
        {
            LabUtil.Header("Look at");
            EditorGUI.BeginChangeCheck();
            var names = new string[Places.Length];
            for (int i = 0; i < names.Length; i++) names[i] = Places[i] + (BattleStagePlaces.Built((StageKind)i) ? "" : "  (not built yet)");
            EditorGUILayout.BeginHorizontal();
            place = EditorGUILayout.Popup("Place", place, names);
            if (GUILayout.Button("◀", GUILayout.Width(28))) place = (place + names.Length - 1) % names.Length;
            if (GUILayout.Button("▶", GUILayout.Width(28))) place = (place + 1) % names.Length;
            EditorGUILayout.EndHorizontal();
            hour = GUILayout.Toolbar(hour, Hours);
            air = GUILayout.Toolbar(air, Airs);
            quality = EditorGUILayout.Popup("Graphics quality", quality, new[] { "Low", "Medium", "High" });
            if (EditorGUI.EndChangeCheck())
            {
                var now = new StageChoice((StageKind)place, (StageHour)hour, (StageMood)air);
                if (now.kind == look.kind) now.dress = look.dress;      // the same place keeps its extras
                if (!now.Equals(look)) fight = "";
                look = now;
                Rebuild(0);
            }

            ExtrasGUI();

            var fights = Game.DB.stages.FindAll(s => s != null && s.InCampaign && s.waves.Count > 0);
            int at = fights.FindIndex(s => s.id == fight), was = at;
            EditorGUILayout.BeginHorizontal();
            string typed = EditorGUILayout.TextField(Tip("Or a fight", "Type a fight's number, like 2-4, to see its own place and light."), fight).Trim();
            if (typed != fight) { fight = typed; at = fights.FindIndex(s => s.id == typed); }
            var list = new string[fights.Count];
            for (int i = 0; i < list.Length; i++) list[i] = fights[i].id + "  " + fights[i].displayName;
            int picked = EditorGUILayout.Popup(at, list, GUILayout.Width(170));
            if (picked >= 0) at = picked;
            if (fights.Count > 0 && GUILayout.Button("◀", GUILayout.Width(28))) at = at <= 0 ? fights.Count - 1 : at - 1;
            if (fights.Count > 0 && GUILayout.Button("▶", GUILayout.Width(28))) at = (at + 1) % fights.Count;
            EditorGUILayout.EndHorizontal();
            if (at != was && at >= 0)
            {
                fight = fights[at].id;
                look = BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign, fights[at]);
                place = (int)look.kind; hour = (int)look.hour; air = (int)look.mood;
                if (lineUp == 4) ShowLineUp();
                Rebuild(0);
            }
            if (!BattleStagePlaces.Built(look.kind)) EditorGUILayout.HelpBox(Places[place] + " isn't built yet, so its fights show the courtyard in their own light. Light and props you change here are the courtyard's.", MessageType.Warning);
        }

        /// <summary>What else the place can show: the temple's summit, the city's festival, a flooded storeroom.</summary>
        void ExtrasGUI()
        {
            StageDress can = look.kind == StageKind.Temple ? StageDress.Summit : look.kind == StageKind.BlackRiver ? StageDress.Marigold : look.kind == StageKind.TwoTruths ? StageDress.Below : look.kind == StageKind.Storeroom ? StageDress.Flooded
                : look.kind == StageKind.City ? StageDress.Festival | StageDress.Harbour | StageDress.Drums | StageDress.Held | StageDress.Upset : look.kind == StageKind.Courtyard ? StageDress.School | StageDress.Stars | StageDress.Palace : StageDress.None;
            if (can == StageDress.None) return;
            EditorGUILayout.BeginHorizontal();
            foreach (StageDress d in System.Enum.GetValues(typeof(StageDress)))
            {
                if (d == StageDress.None || (can & d) == 0) continue;
                bool was = (look.dress & d) != 0, on = EditorGUILayout.ToggleLeft(Tip(d == StageDress.Summit ? "The summit" : d == StageDress.Marigold ? "Petal road" : d == StageDress.Below ? "Under the scale" : d == StageDress.Stars ? "Star tower" : d.ToString(), "An extra this place can show."), was, GUILayout.Width(90));
                if (on != was) { look.dress ^= d; fight = ""; Rebuild(0); }
            }
            EditorGUILayout.EndHorizontal();
        }

        // ---------- 2: see clearly ----------

        void SeeGUI()
        {
            LabUtil.Header("Show");
            EditorGUILayout.BeginHorizontal();
            fighters = EditorGUILayout.ToggleLeft(Tip("Fighters", "Show the heroes and enemies."), fighters, GUILayout.Width(90));
            screenOn = EditorGUILayout.ToggleLeft(Tip("Buttons and bars", "Show the battle screen's buttons, health bars and turn order."), screenOn, GUILayout.Width(130));
            guides = EditorGUILayout.ToggleLeft(Tip("Guides", "Green: the fighters' ground, keep props out. Orange: how tall things in front may be. Blue rulers, one mark per metre: how high the picture reaches at 6, 10, 15, 25 and 40 m deep."), guides, GUILayout.Width(80));
            EditorGUILayout.EndHorizontal();
            if (guides) EditorGUILayout.LabelField("Green: the fighters' ground. Orange: the tallest a thing in front may be. Blue: rulers, a mark every metre, as high as the picture reaches. The ground itself leaves the picture " + Mathf.RoundToInt(7.749f / 0.069927f - 18.351f) + " m back. Drawn for the camera's own view (Camera > Reset view).", LabUtil.Wrap);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            lineUp = EditorGUILayout.Popup("Enemies", lineUp, LineUps);
            moving = EditorGUILayout.ToggleLeft(Tip("Fight", "On: they really fight. Off: everyone stands still."), moving, GUILayout.Width(70));
            EditorGUILayout.EndHorizontal();
            if (EditorGUI.EndChangeCheck()) ShowLineUp();
        }

        // ---------- 5: numbers ----------

        void NumbersGUI()
        {
            LabUtil.Header("What this place costs");
            Number("Draw calls", draws, MaxDraws, "Each surface is drawn once, and " + casters + " of them again for shadows.");
            Number("Triangles", triangles, MaxTriangles, "The scenery's detail.");
            Number("Fire lights", lights, MaxLights, "Braziers light things around them on High quality only.");
            if (Settings.BatterySaver) EditorGUILayout.HelpBox("Battery Saver is on in the game's settings: no shadows, glow or blur, and fewer plants.", MessageType.Info);
        }

        static void Number(string label, int n, int max, string tip)
        {
            var r = EditorGUILayout.GetControlRect(false, 18);
            bool over = n > max;
            LabUtil.Bar(new Rect(r.x + 150, r.y + 3, r.width - 150, 12), n / (float)max, over ? new Color(0.9f, 0.25f, 0.2f) : n > max * 0.8f ? new Color(0.9f, 0.7f, 0.2f) : new Color(0.3f, 0.75f, 0.4f));
            GUI.Label(r, new GUIContent(label + "  " + n.ToString("N0") + " / " + max.ToString("N0") + (over ? "  over" : ""), tip), EditorStyles.label);
        }

        // ---------- 3: light ----------

        void LightGUI()
        {
            var c = Shown;
            var saved = draft.LightFor(c);
            var code = Screen.LabStage.CodeLight;
            if (code == null) return;
            string name = Places[(int)c.kind] + ", " + Hours[(int)c.hour].ToLowerInvariant() + ", " + Airs[(int)c.mood].ToLowerInvariant();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(name + (saved != null ? ": changed by hand" : ": the game's own light"), EditorStyles.boldLabel);
            EditorGUI.BeginDisabledGroup(saved == null);
            if (GUILayout.Button("Reset this light", GUILayout.Width(120)))
            {
                Undo.RecordObject(draft, "Reset stage light");
                draft.looks.RemoveAll(l => l != null && l.place == c.kind && l.hour == c.hour && l.air == c.mood);
                NoteChanges(); Rebuild(0);
                EditorGUI.EndDisabledGroup(); EditorGUILayout.EndHorizontal();
                return;
            }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();

            var v = (saved ?? code).Copy();
            EditorGUI.BeginChangeCheck();
            LabUtil.Header("Sun or moon");
            v.sun = EditorGUILayout.ColorField(Tip("Colour", "The main light's colour."), v.sun);
            v.sunStrength = EditorGUILayout.Slider(Tip("Strength", "How bright it is. Day is about 1.25, night 0.55."), v.sunStrength, 0f, 3f);
            v.sunTilt = EditorGUILayout.Slider(Tip("Height in the sky", "Low (10) makes long shadows, high (80) short ones."), v.sunTilt, 5f, 90f);
            v.sunTurn = EditorGUILayout.Slider(Tip("Direction", "Turns the light, and the shadows with it. 30 shines straight away from the camera."), v.sunTurn, -180f, 180f);
            LabUtil.Header("Light from all around");
            v.ambientSky = EditorGUILayout.ColorField(Tip("From above", "Lights the tops of things."), v.ambientSky);
            v.ambientSides = EditorGUILayout.ColorField(Tip("From the sides", "Lights walls and trunks, and fills the shadows."), v.ambientSides);
            v.ambientGround = EditorGUILayout.ColorField(Tip("From below", "Lights undersides."), v.ambientGround);
            LabUtil.Header("Fog");
            v.fog = EditorGUILayout.ColorField(Tip("Colour", "Far things fade into this."), v.fog);
            v.fogStart = EditorGUILayout.Slider(Tip("Starts at (m)", "Metres from the camera. The fighters stand 16 to 24 m off."), v.fogStart, 0f, 200f);
            v.fogEnd = EditorGUILayout.Slider(Tip("Thickest at (m)", "From here on there is only fog."), v.fogEnd, 10f, 500f);
            v.background = EditorGUILayout.ColorField(Tip("Background", "Behind everything. The scenery usually hides it."), v.background);
            LabUtil.Header("Colours of the whole picture (Medium and High quality)");
            v.exposure = EditorGUILayout.Slider(Tip("Brightness", "0 leaves it alone."), v.exposure, -2f, 2f);
            v.contrast = EditorGUILayout.Slider(Tip("Contrast", "Higher: darker darks, lighter lights."), v.contrast, -50f, 50f);
            v.saturation = EditorGUILayout.Slider(Tip("Colour strength", "-100 is grey."), v.saturation, -100f, 50f);
            v.temperature = EditorGUILayout.Slider(Tip("Cool to warm", "Blue on the left, gold on the right."), v.temperature, -50f, 50f);
            v.tint = EditorGUILayout.Slider(Tip("Green to pink", "0 leaves it alone."), v.tint, -50f, 50f);
            v.filter = EditorGUILayout.ColorField(Tip("Colour over everything", "White leaves it alone."), v.filter);
            v.shadowTone = EditorGUILayout.ColorField(Tip("Tone of the darks", "Mid grey leaves them alone."), v.shadowTone);
            v.highlightTone = EditorGUILayout.ColorField(Tip("Tone of the lights", "Mid grey leaves them alone."), v.highlightTone);
            v.splitBalance = EditorGUILayout.Slider(Tip("Darks or lights", "Which of the two tones covers more of the picture."), v.splitBalance, -100f, 100f);
            v.bloom = EditorGUILayout.Slider(Tip("Glow", "How far bright things glow."), v.bloom, 0f, 3f);
            v.bloomThreshold = EditorGUILayout.Slider(Tip("Glow from", "How bright a thing must be to glow. Lower: more glows."), v.bloomThreshold, 0f, 2f);
            v.vignette = EditorGUILayout.Slider(Tip("Dark corners", "0 is none."), v.vignette, 0f, 1f);
            if (!EditorGUI.EndChangeCheck()) return;

            Undo.RecordObject(draft, "Stage light");
            var entry = draft.looks.Find(l => l != null && l.place == c.kind && l.hour == c.hour && l.air == c.mood);
            if (entry == null) { entry = new BattleStageLooks.Look { place = c.kind, hour = c.hour, air = c.mood }; draft.looks.Add(entry); }
            entry.light = v;
            NoteChanges();
            Screen.LabLight(v);   // at once; the rebuild catches what is painted into the scenery (haze, the clearing's rim)
            Rebuild(Settle);
        }

        // ---------- 4: props ----------

        string[] Models()
        {
            if (models != null) return models;
            var l = new List<string>(Shared);
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder })) l.Add(Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)));
            return models = l.ToArray();
        }

        static string Plain(string model) { return model == "Leaves" ? "Clump of leaves" : model.Replace("UN_", "").Replace("Defalt", "Default").Replace("_", " ").Replace("ExoticPalm", "Palm ").Replace("CommonTree", "Tree").Replace("CactusFlowers", "Cactus with flowers"); }

        void PropsGUI()
        {
            var c = Shown;
            string here = Places[(int)c.kind];
            var props = draft.PropsFor(c.kind) ?? new List<StageProp>();
            EditorGUILayout.LabelField("Props you add to " + here + " stand there at every hour and in every air.", LabUtil.Wrap);
            var ids = Models();
            var names = new string[ids.Length];
            for (int i = 0; i < ids.Length; i++) names[i] = Plain(ids[i]);
            var placed = Screen.LabStage.Extras;
            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                if (p == null) continue;
                GUILayout.Space(6);
                EditorGUILayout.BeginHorizontal();
                int at = System.Array.IndexOf(ids, p.model);
                EditorGUI.BeginChangeCheck();
                var v = p.Copy();
                int now = EditorGUILayout.Popup((i + 1) + ".", at, names);
                if (now >= 0) v.model = ids[now];
                bool copy = GUILayout.Button("Duplicate", GUILayout.Width(80)), gone = GUILayout.Button("Remove", GUILayout.Width(70));
                EditorGUILayout.EndHorizontal();
                v.side = EditorGUILayout.Slider(Tip("Left or right", "Metres from the middle. The fighters use " + StagePlace.ClearLeft + " to " + StagePlace.ClearRight + "."), v.side, -40f, 45f);
                v.depth = EditorGUILayout.Slider(Tip("Nearer or further", "Metres from the middle. " + StagePlace.ClearFar + " and up is behind the fighters, " + StagePlace.ClearNear + " and down in front."), v.depth, -7f, 40f);
                v.height = EditorGUILayout.Slider(Tip("Height", "In metres. A hero is about 2.5. The width follows. A banner is at least 4."), v.height, 0.2f, 14f);
                if (p.model != "Brazier" && p.model != "Leaves") v.turn = EditorGUILayout.Slider(Tip("Turn", p.model == "Banner" ? "Past 180 the cloth hangs on the other side." : "Degrees around."), v.turn, 0f, 360f);
                bool changed = EditorGUI.EndChangeCheck();
                if (rebuildAt < 0 && i < placed.Count && placed.Count == props.Count)
                {
                    if (!placed[i].found) EditorGUILayout.HelpBox("There is no model called \"" + p.model + "\", so nothing stands here.", MessageType.Error);
                    else if (!placed[i].fits) EditorGUILayout.HelpBox(p.depth <= StagePlace.ClearNear
                        ? "Too tall for the front: it would cover the fighters. At this depth keep it under " + StagePlace.FrontHeight(p.depth).ToString("0.0") + " m."
                        : "In the fighters' way. Move it behind them (nearer or further: " + (StagePlace.ClearFar + placed[i].box.half * 0.5f).ToString("0.0") + " or more) or out to the side.", MessageType.Error);
                    else if (p.depth > 0f && p.height > StagePlace.PictureTop(p.depth)) EditorGUILayout.LabelField("Its top is above the picture (" + StagePlace.PictureTop(p.depth).ToString("0.0") + " m here).", EditorStyles.miniLabel);
                }
                if (gone) { Undo.RecordObject(draft, "Remove stage prop"); props.RemoveAt(i); Changed(0); return; }
                if (copy) { Undo.RecordObject(draft, "Duplicate stage prop"); var d = v; d.side += 2f; props.Insert(i + 1, d); Changed(0); return; }
                if (changed) { Undo.RecordObject(draft, "Move stage prop"); props[i] = v; Changed(Settle); }
            }
            GUILayout.Space(8);
            if (GUILayout.Button("+ Add a prop", GUILayout.Height(26)))
            {
                Undo.RecordObject(draft, "Add stage prop");
                var set = draft.propSets.Find(s => s != null && s.place == c.kind);
                if (set == null) { set = new BattleStageLooks.PropSet { place = c.kind }; draft.propSets.Add(set); }
                set.props.Add(new StageProp { model = ids[0], side = 0f, depth = 8f, height = 2.2f });
                Changed(0);
            }
        }

        void Changed(double wait) { draft.propSets.RemoveAll(s => s == null || s.props.Count == 0); NoteChanges(); Rebuild(wait); }

        // ---------- 6: pictures ----------

        static string PictureFolder() { string f = Path.GetFullPath(Pictures); Directory.CreateDirectory(f); return f; }
        static string NameOf(StageChoice c) { return c.kind + (c.dress != StageDress.None ? "_" + c.dress.ToString().Replace(", ", "_") : "") + "_" + c.hour + "_" + c.mood; }

        void PicturesGUI()
        {
            EditorGUILayout.LabelField("Pictures are the Game view exactly as you see it, at its own size. They go in the project's " + Pictures + " folder, outside the game.", LabUtil.Wrap);
            if (GUILayout.Button("Save a picture of this", GUILayout.Height(28)))
            {
                string file = Path.Combine(PictureFolder(), NameOf(look) + "_" + System.DateTime.Now.ToString("HHmmss") + ".png");
                ScreenCapture.CaptureScreenshot(file);
                EditorUtility.RevealInFinder(PictureFolder());
                status = "Picture saved: " + file;
            }
            if (GUILayout.Button("Save every hour and air of " + Places[(int)Shown.kind] + " (" + Hours.Length * Airs.Length + " pictures)", GUILayout.Height(28)))
            {
                shots = new List<StageChoice>();
                foreach (StageHour h in System.Enum.GetValues(typeof(StageHour))) foreach (StageMood m in System.Enum.GetValues(typeof(StageMood))) { var c = new StageChoice(Shown.kind, h, m); c.dress = look.dress; shots.Add(c); }
                shot = 0; shotStep = 0; shotFrame = 0; shotFolder = PictureFolder();
            }
            if (GUILayout.Button("Save every place the campaign fights in, and what each costs", GUILayout.Height(28))) ShootCampaign();
            EditorGUI.BeginDisabledGroup(filming);
            if (GUILayout.Button(filming ? "Filming..." : "Film 26 seconds of fighting", GUILayout.Height(28))) { lineUp = OwnLineUp(); moving = true; ShowLineUp(); GameRoot.I.StartCoroutine(Film(26f)); }
            EditorGUI.EndDisabledGroup();
        }

        [System.NonSerialized] bool filming;
        int OwnLineUp() { return string.IsNullOrEmpty(fight) ? lineUp : 4; }

        /// <summary>Films the fight: the game's clock moves a twentieth of a second per picture, however long each takes to save.</summary>
        System.Collections.IEnumerator Film(float seconds)
        {
            const int W = 640, H = 360, N = 4; string folder = PictureFolder(); filming = true; Time.captureFramerate = 20;
            foreach (var old in Directory.GetFiles(folder, "film_*.jpg")) File.Delete(old);
            var sheet = new Texture2D(W * N, H * N, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 0); int total = Mathf.RoundToInt(seconds * 20f), at = 0;
            for (int i = 0; i < total && EditorApplication.isPlaying; i++)
            {
                yield return new WaitForEndOfFrame();
                var shot = ScreenCapture.CaptureScreenshotAsTexture(); Graphics.Blit(shot, rt); DestroyImmediate(shot);
                var was = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), (at % N) * W, (N - 1 - at / N) * H); RenderTexture.active = was; at++;
                if (at == N * N || i == total - 1) { sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, "film_" + (i / (N * N)).ToString("00") + ".jpg"), sheet.EncodeToJPG(88)); at = 0; }
            }
            Time.captureFramerate = 0; filming = false; DestroyImmediate(sheet); RenderTexture.active = null; rt.Release(); DestroyImmediate(rt); status = "Filmed " + seconds + " seconds in " + folder; Repaint();
        }

        /// <summary>Every different place, hour, air and extra that the campaign's fights use, once each.</summary>
        void ShootCampaign()
        {
            shots = new List<StageChoice>();
            foreach (var f in Game.DB.stages)
            {
                if (f == null || !f.InCampaign || f.waves.Count == 0) continue;
                var c = BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign, f);
                if (!shots.Contains(c)) shots.Add(c);
            }
            shot = 0; shotStep = 0; shotFrame = 0; shotFolder = PictureFolder();
            File.WriteAllText(Path.Combine(shotFolder, "costs.txt"), "");
        }

        /// <summary>One small step a call: build, wait for it to be drawn, take the picture, wait for the file.</summary>
        void StepShots(BattleStageScreen s)
        {
            if (Time.frameCount < shotFrame) return;
            if (shotStep == 0) { Show(s, shots[shot]); s.LabGuides(guides); s.LabSee(fighters, false); shotStep = 1;
                File.AppendAllText(Path.Combine(shotFolder, "costs.txt"), NameOf(shots[shot]) + "\t" + draws + "\t" + triangles + "\n"); shotFrame = Time.frameCount + 8; }
            else if (shotStep == 1) { ScreenCapture.CaptureScreenshot(Path.Combine(shotFolder, NameOf(shots[shot]) + ".png")); shotStep = 2; shotFrame = Time.frameCount + 3; }
            else if (++shot >= shots.Count) { StopShots("Saved " + shots.Count + " pictures in " + shotFolder); EditorUtility.RevealInFinder(shotFolder); }
            else shotStep = 0;
            Repaint();
        }

        void StopShots(string say) { shots = null; status = say; Rebuild(0); Repaint(); }
    }
}
