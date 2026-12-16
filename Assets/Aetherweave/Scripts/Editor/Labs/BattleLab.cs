using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Tune battle rules, build stages and enemies, and simulate fights to check difficulty.</summary>
    public class BattleLab : EditorWindow
    {
        GameDatabase db;
        int tab;
        Vector2 scroll, listScroll;
        StageData stage;
        EnemyData enemy;
        SerializedObject cfgSO;

        // simulator
        readonly CharacterData[] simTeam = new CharacterData[5];
        int simLevel = 10, simAwakening, simBond, simRuns = 200, simStage;
        string simReport = "";
        readonly List<string> sweep = new List<string>();

        [MenuItem("Aetherweave/Labs/Battle Lab", false, 2)]
        public static void Open() { GetWindow<BattleLab>("Battle Lab").minSize = new Vector2(900, 600); }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
            if (db.battle == null) { EditorGUILayout.HelpBox("The Game Database has no Battle Config.", MessageType.Error); return; }
            tab = GUILayout.Toolbar(tab, new[] { "Rules", "Stages", "Enemies", "Simulator" }, GUILayout.Height(26));
            switch (tab)
            {
                case 0: RulesGUI(); break;
                case 1: StagesGUI(); break;
                case 2: EnemiesGUI(); break;
                case 3: SimGUI(); break;
            }
        }

        void RulesGUI()
        {
            if (cfgSO == null || cfgSO.targetObject != db.battle) cfgSO = new SerializedObject(db.battle);
            cfgSO.Update();
            EditorGUILayout.HelpBox("These numbers drive every battle: damage formula, energy, cooldowns, default skill strength, hero growth, enemy scaling, rewards and pacing. Changes apply the next time a battle starts. Use the Simulator tab to see their effect.", MessageType.None);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var it = cfgSO.GetIterator();
            it.NextVisible(true);
            while (it.NextVisible(false)) EditorGUILayout.PropertyField(it, true);
            EditorGUILayout.EndScrollView();
            if (cfgSO.ApplyModifiedProperties()) LabUtil.Dirty(db.battle);
            if (GUILayout.Button("Reset to defaults", GUILayout.Width(160)) && EditorUtility.DisplayDialog("Reset battle rules", "Restore every battle number to its default?", "Reset", "Cancel"))
            {
                Undo.RecordObject(db.battle, "Reset battle rules");
                var fresh = CreateInstance<BattleConfig>();
                EditorUtility.CopySerialized(fresh, db.battle);
                DestroyImmediate(fresh);
                LabUtil.Dirty(db.battle);
            }
        }

        // ---------- stages ----------

        void StagesGUI()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(240));
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            for (int i = 0; i < db.stages.Count; i++)
            {
                var s = db.stages[i];
                if (s == null) continue;
                var r = EditorGUILayout.GetControlRect(false, 22);
                if (s == stage) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                GUI.Label(r, s.id + "  " + s.displayName + (s.isBoss ? "  (boss)" : ""));
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { stage = s; Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("+ New stage", GUILayout.Height(26)))
            {
                var s = LabUtil.CreateAsset<StageData>(LabUtil.DataRoot + "/Stages", "Stage_new");
                var last = db.stages.Count > 0 ? db.stages[db.stages.Count - 1] : null;
                s.id = last != null ? (last.chapter + 1) + "-" + (CountChapter(last.chapter) + 1) : "1-1";
                s.displayName = "New Stage"; s.chapter = last != null ? last.chapter : 0; s.level = last != null ? last.level + 2 : 1;
                s.background = last != null ? last.background : db.Background("ruins");
                s.waves.Add(new EnemyWave());
                if (db.enemies.Count > 0) s.waves[0].enemies.Add(db.enemies[0]);
                Undo.RecordObject(db, "Add stage"); db.stages.Add(s); LabUtil.Dirty(db); LabUtil.Dirty(s);
                stage = s;
            }
            EditorGUI.BeginDisabledGroup(stage == null);
            EditorGUILayout.BeginHorizontal();
            int idx = stage != null ? db.stages.IndexOf(stage) : -1;
            if (GUILayout.Button("Move up") && idx > 0) { Undo.RecordObject(db, "Reorder"); db.stages.RemoveAt(idx); db.stages.Insert(idx - 1, stage); LabUtil.Dirty(db); }
            if (GUILayout.Button("Move down") && idx >= 0 && idx < db.stages.Count - 1) { Undo.RecordObject(db, "Reorder"); db.stages.RemoveAt(idx); db.stages.Insert(idx + 1, stage); LabUtil.Dirty(db); }
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("Remove from campaign") && EditorUtility.DisplayDialog("Remove stage", "Remove " + stage.id + " from the campaign? The asset stays in the project.", "Remove", "Cancel"))
            { Undo.RecordObject(db, "Remove stage"); db.stages.Remove(stage); LabUtil.Dirty(db); stage = null; }
            EditorGUI.EndDisabledGroup();
            LabUtil.Header("Chapter names");
            var dso = new SerializedObject(db);
            dso.Update();
            EditorGUILayout.PropertyField(dso.FindProperty("chapterNames"), true);
            dso.ApplyModifiedProperties();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical();
            if (stage == null) EditorGUILayout.HelpBox("Select a stage. Stages are played in list order; each opens after the one before it is cleared.", MessageType.Info);
            else StageDetail();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        int CountChapter(int ch) { int n = 0; foreach (var s in db.stages) if (s != null && s.chapter == ch) n++; return n; }

        void StageDetail()
        {
            var so = new SerializedObject(stage);
            so.Update();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var n in new[] { "id", "displayName", "chapter", "level", "isBoss", "background" }) EditorGUILayout.PropertyField(so.FindProperty(n));
            if (stage.background != null) LabUtil.Preview(stage.background, 200, Color.white);
            LabUtil.Header("Cutscenes");
            EditorGUILayout.PropertyField(so.FindProperty("introScene"));
            EditorGUILayout.PropertyField(so.FindProperty("outroScene"));
            EditorGUILayout.BeginHorizontal();
            if (stage.introScene != null && GUILayout.Button("Edit intro", GUILayout.Width(100))) StoryLab.Open(stage.introScene);
            if (stage.introScene == null && GUILayout.Button("+ Create intro cutscene", GUILayout.Width(180)))
            {
                var s = LabUtil.CreateAsset<StoryScene>(LabUtil.DataRoot + "/Stories/Stages", "stage_" + stage.id);
                s.id = "stage_" + stage.id; s.title = stage.displayName; s.background = stage.background;
                s.lines.Add(new StoryLine { kind = StoryLineKind.Narrate, text = "Describe the scene." });
                LabUtil.Dirty(s);
                Undo.RecordObject(db, "Add story"); db.stories.Add(s); LabUtil.Dirty(db);
                stage.introScene = s; LabUtil.Dirty(stage);
                StoryLab.Open(s);
            }
            EditorGUILayout.EndHorizontal();
            LabUtil.Header("Waves");
            for (int w = 0; w < stage.waves.Count; w++)
            {
                var wave = stage.waves[w];
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Wave " + (w + 1), EditorStyles.boldLabel);
                if (GUILayout.Button("X wave", GUILayout.Width(70))) { Undo.RecordObject(stage, "Remove wave"); stage.waves.RemoveAt(w); LabUtil.Dirty(stage); break; }
                EditorGUILayout.EndHorizontal();
                for (int i = 0; i < wave.enemies.Count; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    var e = (EnemyData)EditorGUILayout.ObjectField(wave.enemies[i], typeof(EnemyData), false);
                    if (e != wave.enemies[i]) { Undo.RecordObject(stage, "Enemy"); wave.enemies[i] = e; LabUtil.Dirty(stage); }
                    if (wave.enemies[i] != null)
                    {
                        var en = wave.enemies[i];
                        float hp = en.hpMultiplier * (db.battle.enemyHpBase + stage.level * db.battle.enemyHpPerLevel);
                        float atk = en.atkMultiplier * (db.battle.enemyAtkBase + stage.level * db.battle.enemyAtkPerLevel);
                        GUILayout.Label(en.element + "  HP " + Mathf.RoundToInt(hp) + "  ATK " + Mathf.RoundToInt(atk), GUILayout.Width(220));
                    }
                    if (GUILayout.Button("X", GUILayout.Width(24))) { Undo.RecordObject(stage, "Remove enemy"); wave.enemies.RemoveAt(i); LabUtil.Dirty(stage); break; }
                    EditorGUILayout.EndHorizontal();
                }
                if (wave.enemies.Count < 4 && GUILayout.Button("+ enemy", GUILayout.Width(90))) { Undo.RecordObject(stage, "Add enemy"); wave.enemies.Add(db.enemies.Count > 0 ? db.enemies[0] : null); LabUtil.Dirty(stage); }
                EditorGUILayout.EndVertical();
            }
            if (GUILayout.Button("+ Add wave", GUILayout.Width(120))) { Undo.RecordObject(stage, "Add wave"); stage.waves.Add(new EnemyWave()); LabUtil.Dirty(stage); }
            GUILayout.Space(10);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Play this stage in game", GUILayout.Height(30))) LabUtil.PlayStage(stage);
            if (GUILayout.Button("Simulate", GUILayout.Height(30))) { simStage = db.stages.IndexOf(stage); tab = 3; }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
            if (so.ApplyModifiedProperties()) LabUtil.Dirty(stage);
        }

        // ---------- enemies ----------

        void EnemiesGUI()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(240));
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            foreach (var e in db.enemies)
            {
                if (e == null) continue;
                var r = EditorGUILayout.GetControlRect(false, 40);
                if (e == enemy) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                LabUtil.DrawSprite(new Rect(r.x + 2, r.y + 2, 36, 36), e.portrait, Color.white);
                GUI.Label(new Rect(r.x + 44, r.y + 10, r.width, 20), e.displayName + (e.isBoss ? "  (boss)" : ""));
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { enemy = e; Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("+ New enemy", GUILayout.Height(26)))
            {
                var e = LabUtil.CreateAsset<EnemyData>(LabUtil.DataRoot + "/Enemies", "NewEnemy");
                e.id = "enemy_" + System.DateTime.Now.ToString("HHmmss");
                Undo.RecordObject(db, "Add enemy"); db.enemies.Add(e); LabUtil.Dirty(db);
                enemy = e;
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical();
            if (enemy == null) EditorGUILayout.HelpBox("Select an enemy. HP and ATK multiply the per-level enemy numbers in Rules.", MessageType.Info);
            else
            {
                var so = new SerializedObject(enemy);
                so.Update();
                EditorGUILayout.BeginHorizontal();
                LabUtil.Preview(enemy.portrait, 140, Color.white);
                EditorGUILayout.BeginVertical();
                var it = so.GetIterator();
                it.NextVisible(true);
                while (it.NextVisible(false)) EditorGUILayout.PropertyField(it, true);
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();
                if (so.ApplyModifiedProperties()) LabUtil.Dirty(enemy);
                LabUtil.Header("Appears in");
                foreach (var s in db.stages)
                {
                    if (s == null) continue;
                    foreach (var w in s.waves) if (w.enemies.Contains(enemy)) { EditorGUILayout.LabelField(s.id + " " + s.displayName); break; }
                }
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        // ---------- simulator ----------

        void SimGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Runs battles with the real battle rules, the heroes playing on auto. Use it to check that a stage is winnable at the level you expect.", MessageType.None);
            var names = LabUtil.Names(db.characters, c => c.displayName);
            for (int i = 0; i < 5; i++)
            {
                if (simTeam[i] == null && db.startingHeroes.Count > i) simTeam[i] = db.startingHeroes[i];
                int cur = simTeam[i] != null ? db.characters.IndexOf(simTeam[i]) : -1;
                int n = EditorGUILayout.Popup("Hero " + (i + 1), cur, names);
                if (n != cur && n >= 0) simTeam[i] = db.characters[n];
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Use starting team")) for (int i = 0; i < 5; i++) simTeam[i] = i < db.startingHeroes.Count ? db.startingHeroes[i] : null;
            if (GUILayout.Button("Use strongest 5-star")) { int k = 0; foreach (var c in db.characters) if (c != null && c.rarity == 5 && k < 5) simTeam[k++] = c; }
            EditorGUILayout.EndHorizontal();
            simLevel = EditorGUILayout.IntSlider("Hero level", simLevel, 1, db.battle.maxLevel);
            simAwakening = EditorGUILayout.IntSlider("Awakening", simAwakening, 0, 6);
            simBond = EditorGUILayout.IntSlider("Bond", simBond, 0, 5);
            simStage = EditorGUILayout.Popup("Stage", Mathf.Clamp(simStage, 0, Mathf.Max(0, db.stages.Count - 1)), LabUtil.Names(db.stages, s => s.id + " " + s.displayName));
            simRuns = EditorGUILayout.IntSlider("Battles", simRuns, 10, 2000);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Simulate stage", GUILayout.Height(30)) && db.stages.Count > 0) simReport = Report(db.stages[simStage], simRuns, true);
            if (GUILayout.Button("Sweep every stage", GUILayout.Height(30)))
            {
                sweep.Clear();
                foreach (var s in db.stages) if (s != null) sweep.Add(Report(s, Mathf.Min(simRuns, 200), false));
            }
            EditorGUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(simReport)) EditorGUILayout.LabelField(simReport, LabUtil.Wrap);
            if (sweep.Count > 0)
            {
                LabUtil.Header("Win rate by stage at level " + simLevel);
                foreach (var line in sweep) EditorGUILayout.LabelField(line, LabUtil.Wrap);
            }
            EditorGUILayout.EndScrollView();
        }

        string Report(StageData s, int runs, bool detail)
        {
            var team = new List<HeroEntry>();
            foreach (var c in simTeam) if (c != null) team.Add(new HeroEntry { character = c, stats = Game.BaseStats(c, db.battle, simLevel, simAwakening, simBond) });
            if (team.Count == 0) return "Pick at least one hero.";
            int wins = 0, turns = 0, rounds = 0, deaths = 0;
            var dmg = new Dictionary<string, float>();
            for (int i = 0; i < runs; i++)
            {
                var r = BattleEngine.Simulate(s, team, db.battle, 1000 + i);
                if (r.won) wins++;
                turns += r.turns; rounds += r.rounds; deaths += r.heroDeaths;
                foreach (var kv in r.damage) { float v; dmg.TryGetValue(kv.Key, out v); dmg[kv.Key] = v + kv.Value; }
            }
            float rate = wins / (float)runs;
            string verdict = rate >= 0.95f ? "<color=#7ee0a0>comfortable</color>" : rate >= 0.6f ? "<color=#ffd060>fair</color>" : rate >= 0.25f ? "<color=#ffa050>hard</color>" : "<color=#ff6060>wall</color>";
            int power = 0;
            foreach (var h in team) power += h.stats.Power;
            string line = "<b>" + s.id + " " + s.displayName + "</b>   win " + Mathf.RoundToInt(rate * 100) + "%  (" + verdict + ")   avg rounds " + (rounds / (float)runs).ToString("0.0") + "   heroes lost " + (deaths / (float)runs).ToString("0.0") + "   team power " + power + " vs recommended " + s.RecommendedPower;
            if (!detail) return line;
            float total = 0;
            foreach (var v in dmg.Values) total += v;
            line += "\n\nDamage share:";
            foreach (var kv in dmg)
            {
                var c = db.Character(kv.Key);
                line += "\n  " + (c != null ? c.displayName : kv.Key) + "  " + Mathf.RoundToInt(kv.Value / Mathf.Max(1, total) * 100) + "%";
            }
            return line;
        }
    }
}
