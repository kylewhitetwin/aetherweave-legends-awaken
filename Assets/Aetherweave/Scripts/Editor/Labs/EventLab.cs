using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Edit events: details, missions (battles, stories, trials), the event store, the mini-game, and stamina rules.</summary>
    public class EventLab : EditorWindow
    {
        GameDatabase db;
        EventData ev;
        TowerData tower;
        SerializedObject so, tso;
        int floorSel = -1;
        bool towersMode;
        int mode;
        SerializedObject dso;
        Vector2 dScroll;

        void DungeonGUI()
        {
            DungeonData d = null;
            foreach (var x in db.dungeons) if (x != null) { d = x; break; }
            if (d == null)
            {
                EditorGUILayout.HelpBox("No dungeon yet. Run Aetherweave > Setup > Apply Content Update for the Serpent Roots, or create one.", MessageType.Info);
                if (GUILayout.Button("+ New dungeon", GUILayout.Width(160))) { d = LabUtil.CreateAsset<DungeonData>("Assets/Aetherweave/Data/Dungeons", "Dungeon"); db.dungeons.Add(d); LabUtil.Dirty(db); }
                return;
            }
            EditorGUILayout.HelpBox("One run a day: floors are drawn from the monster pool by tier and reshuffled each day. HP and energy carry between floors; a blessing is chosen after each. The run gives one relic: 3-star up to floor 5, then the 4/5-star odds below, and a 5-star for clearing every floor.", MessageType.None);
            if (dso == null || dso.targetObject != d) dso = new SerializedObject(d);
            dso.Update();
            dScroll = EditorGUILayout.BeginScrollView(dScroll);
            foreach (var n in new[] { "id", "displayName", "subtitle", "description", "active", "background", "music", "accent", "choices", "pool", "floors", "chance4", "chance5" })
                EditorGUILayout.PropertyField(dso.FindProperty(n), true);
            if (dso.ApplyModifiedProperties()) LabUtil.Dirty(d);
            LabUtil.Header("Relic odds by floors cleared");
            for (int i = 1; i <= d.floors.Count; i++)
            {
                string o = i >= d.floors.Count ? "5★ guaranteed" : i <= 5 ? "3★" : "5★ " + (d.chance5.Length > i ? d.chance5[i] * 100 : 0).ToString("0") + "%  ·  4★ " + (d.chance4.Length > i ? d.chance4[i] * 100 : 0).ToString("0") + "%";
                EditorGUILayout.LabelField("Floor " + i + ": enemy level " + d.floors[i - 1].level + "   →   " + o);
            }
            if (GUILayout.Button("Reset today's run (play mode or saved game)", GUILayout.Width(320)) && Game.Save != null)
            { Game.Save.dungeon = new DungeonSave(); Game.Commit(); }
            EditorGUILayout.EndScrollView();
        }
        int tab, selected = -1;
        Vector2 listScroll, scroll;

        [MenuItem("Aetherweave/Labs/Event Lab", false, 6)]
        public static void Open() { GetWindow<EventLab>("Event Lab").minSize = new Vector2(980, 640); }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
            mode = GUILayout.Toolbar(mode, new[] { "Events", "Make an Event", "Battle Towers", "Daily Dungeon" }, GUILayout.Height(28));
            towersMode = mode == 2;
            if (mode == 1) { var open = EventMaker.GUI(db, ev); if (open != null) { ev = open; mode = 0; tab = 0; selected = -1; } return; }
            if (mode == 3) { DungeonGUI(); return; }
            if (towersMode) { TowersGUI(); return; }
            EditorGUILayout.BeginHorizontal();
            var names = new List<string>();
            int cur = -1;
            for (int i = 0; i < db.events.Count; i++) { names.Add(db.events[i] != null ? db.events[i].displayName : "(missing)"); if (db.events[i] == ev) cur = i; }
            if (ev == null && db.events.Count > 0) { ev = db.events[0]; cur = 0; }
            if (names.Count > 0)
            {
                int pick = EditorGUILayout.Popup(Mathf.Max(0, cur), names.ToArray(), GUILayout.Width(300));
                if (pick != cur) { ev = db.events[pick]; selected = -1; }
            }
            if (GUILayout.Button("+ New event", GUILayout.Width(120))) mode = 1;
            if (GUILayout.Button("+ Empty event", GUILayout.Width(120))) NewEvent();
            EditorGUILayout.EndHorizontal();
            if (ev == null)
            {
                EditorGUILayout.HelpBox("No events yet. Create one, or run Aetherweave > Setup > Apply Content Update for the Dawnfeather Festival.", MessageType.Info);
                StaminaGUI();
                return;
            }
            if (so == null || so.targetObject != ev) so = new SerializedObject(ev);
            int was = tab;
            tab = GUILayout.Toolbar(tab, new[] { "Event", "Missions", "Event Store", "Mini-game", "Stamina & Account", "Testing" }, GUILayout.Height(26));
            if (tab != was) selected = -1;
            so.Update();
            switch (tab)
            {
                case 0: EventGUI(); break;
                case 1: MissionsGUI(); break;
                case 2: StoreGUI(); break;
                case 3: MiniGUI(); break;
                case 4: StaminaGUI(); break;
                case 5: TestGUI(); break;
            }
            if (so.ApplyModifiedProperties()) LabUtil.Dirty(ev);
        }

        // ---------- towers ----------

        void TowersGUI()
        {
            EditorGUILayout.BeginHorizontal();
            var names = new List<string>();
            int cur = -1;
            for (int i = 0; i < db.towers.Count; i++) { names.Add(db.towers[i] != null ? db.towers[i].displayName : "(missing)"); if (db.towers[i] == tower) cur = i; }
            if (tower == null && db.towers.Count > 0) { tower = db.towers[0]; cur = 0; }
            if (names.Count > 0)
            {
                int pick = EditorGUILayout.Popup(Mathf.Max(0, cur), names.ToArray(), GUILayout.Width(300));
                if (pick != cur) { tower = db.towers[pick]; floorSel = -1; }
            }
            if (GUILayout.Button("+ New tower", GUILayout.Width(120)))
            {
                var t = LabUtil.CreateAsset<TowerData>(LabUtil.DataRoot + "/Towers", "NewTower");
                t.id = "tower_" + System.DateTime.Now.ToString("HHmmss"); t.displayName = "New Tower";
                Undo.RecordObject(db, "Add tower"); db.towers.Add(t); LabUtil.Dirty(db); LabUtil.Dirty(t);
                tower = t;
            }
            EditorGUILayout.EndHorizontal();
            if (tower == null) { EditorGUILayout.HelpBox("No towers yet. Create one, or run Aetherweave > Setup > Apply Content Update.", MessageType.Info); return; }
            if (tso == null || tso.targetObject != tower) tso = new SerializedObject(tower);
            tso.Update();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(330));
            foreach (var n in new[] { "id", "displayName", "subtitle", "active", "rule", "maxRarity", "background", "music", "accent" })
                EditorGUILayout.PropertyField(tso.FindProperty(n), true);
            EditorGUILayout.PropertyField(tso.FindProperty("description"), true);
            LabUtil.Header("Floors (" + tower.floors.Count + ")");
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            for (int i = tower.floors.Count - 1; i >= 0; i--)
            {
                var f = tower.floors[i];
                var r = EditorGUILayout.GetControlRect(false, 30);
                if (i == floorSel) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                if (tower.rule == TowerRule.SingleElement) EditorGUI.DrawRect(new Rect(r.x, r.y + 4, 6, 22), ElementInfo.Color(f.requiredElement));
                GUI.Label(new Rect(r.x + 12, r.y + 6, r.width - 12, 18), "Floor " + (i + 1) + ((i + 1) % 5 == 0 ? "  · boss" : "") + "   lv " + (f.stage != null ? f.stage.level : 0) + (tower.rule == TowerRule.SingleElement ? "   " + f.requiredElement : ""));
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { floorSel = i; GUI.FocusControl(null); Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ Floor on top"))
            {
                tso.ApplyModifiedProperties();
                Undo.RecordObject(tower, "Add floor");
                var st = LabUtil.CreateAsset<StageData>(LabUtil.DataRoot + "/Towers", tower.id + "_Floor" + (tower.floors.Count + 1));
                var prev = tower.floors.Count > 0 ? tower.floors[tower.floors.Count - 1].stage : null;
                st.id = tower.id + "-" + (tower.floors.Count + 1); st.chapter = 9; st.level = prev != null ? prev.level + 2 : 10; st.background = tower.background;
                st.waves = new List<EnemyWave> { new EnemyWave() };
                if (prev != null) { st.waves = new List<EnemyWave>(); foreach (var w in prev.waves) { var nw = new EnemyWave(); nw.enemies.AddRange(w.enemies); st.waves.Add(nw); } }
                LabUtil.Dirty(st);
                tower.floors.Add(new TowerFloor { stage = st, rewards = new List<RewardItem> { new RewardItem { kind = ShopItemKind.SkillScroll, amount = 3 } } });
                LabUtil.Dirty(tower); tso.Update();
                floorSel = tower.floors.Count - 1;
            }
            EditorGUI.BeginDisabledGroup(floorSel < 0 || floorSel >= tower.floors.Count);
            if (GUILayout.Button("Remove floor") && EditorUtility.DisplayDialog("Remove floor " + (floorSel + 1) + "?", "Floors above move down one.", "Remove", "Cancel"))
            { Undo.RecordObject(tower, "Remove floor"); tower.floors.RemoveAt(floorSel); LabUtil.Dirty(tower); tso.Update(); floorSel = -1; }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var arr = tso.FindProperty("floors");
            if (floorSel >= 0 && floorSel < arr.arraySize)
            {
                var f = tower.floors[floorSel];
                EditorGUILayout.LabelField("Floor " + (floorSel + 1), new GUIStyle(EditorStyles.boldLabel) { fontSize = 16 }, GUILayout.Height(24));
                var el = arr.GetArrayElementAtIndex(floorSel);
                if (tower.rule == TowerRule.SingleElement) EditorGUILayout.PropertyField(el.FindPropertyRelative("requiredElement"));
                EditorGUILayout.PropertyField(el.FindPropertyRelative("rewards"), true);
                EditorGUILayout.PropertyField(el.FindPropertyRelative("stage"));
                if (f.stage != null)
                {
                    LabUtil.Header("Battle");
                    var sso = new SerializedObject(f.stage);
                    sso.Update();
                    foreach (var n in new[] { "level", "isBoss", "waves" }) EditorGUILayout.PropertyField(sso.FindProperty(n), true);
                    if (sso.ApplyModifiedProperties()) LabUtil.Dirty(f.stage);
                    EditorGUILayout.LabelField("Recommended team power " + f.stage.RecommendedPower.ToString("N0") + ". Later floors are meant for highly invested heroes: level 60 and up, ascended, with weapons, relics and levelled moves.", LabUtil.Wrap);
                }
                if (GUILayout.Button("Play this floor (test, rules not checked)", GUILayout.Height(26))) { tso.ApplyModifiedProperties(); LabUtil.PlayTowerFloor(tower, floorSel); }
            }
            else EditorGUILayout.HelpBox("Select a floor on the left. Floor 1 is at the bottom of the list.", MessageType.Info);
            LabUtil.Header("Play Mode helpers");
            EditorGUI.BeginDisabledGroup(!Application.isPlaying || Game.Save == null);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Unlock all floors")) { TowerSys.Save(tower).cleared = Mathf.Max(0, tower.floors.Count - 1); Done(); }
            if (GUILayout.Button("Reset tower")) { Game.Save.towers.RemoveAll(x => x.id == tower.id); Done(); }
            if (GUILayout.Button("+50 scrolls, +20 tomes")) { Game.Save.scrolls += 50; Game.Save.tomes += 20; Done(); }
            EditorGUILayout.EndHorizontal();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            if (tso.ApplyModifiedProperties()) LabUtil.Dirty(tower);
        }

        void NewEvent()
        {
            var e = LabUtil.CreateAsset<EventData>(LabUtil.DataRoot + "/Events", "NewEvent");
            e.id = "event_" + System.DateTime.Now.ToString("HHmmss");
            e.displayName = "New Event";
            Undo.RecordObject(db, "Add event"); db.events.Add(e); LabUtil.Dirty(db); LabUtil.Dirty(e);
            ev = e; tab = 0;
        }

        void EventGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("The first active event is shown in the Events tab and in the Shop's Event Store button.", MessageType.None);
            foreach (var n in new[] { "id", "displayName", "subtitle", "description", "active", "startDate", "endDate", "needStage", "featuredHero", "talk", "background", "music", "currencyName", "currencyIcon" })
                EditorGUILayout.PropertyField(so.FindProperty(n), true);
            LabUtil.Preview(ev.background, 200, Color.white);
            GUILayout.Space(6);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Make first (shown in game)") && db.events.IndexOf(ev) > 0) { Undo.RecordObject(db, "Reorder events"); db.events.Remove(ev); db.events.Insert(0, ev); LabUtil.Dirty(db); }
            if (GUILayout.Button("Delete event") && EditorUtility.DisplayDialog("Delete " + ev.displayName + "?", "Removes the event from the game and from the content file. Its asset and mission stages stay on disk.", "Delete", "Cancel"))
            { EventMaker.Forget(ev); Undo.RecordObject(db, "Remove event"); db.events.Remove(ev); LabUtil.Dirty(db); ev = null; }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
        }

        // ---------- missions ----------

        void MissionsGUI()
        {
            var arr = so.FindProperty("missions");
            EditorGUILayout.HelpBox("Missions unlock in order. Battle missions cost stamina and give event currency on every win; Story missions play a scene and are free; Trials are hard bosses with one-time ticket or gem rewards.", MessageType.None);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(300));
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            for (int i = 0; i < ev.missions.Count; i++)
            {
                var m = ev.missions[i];
                var r = EditorGUILayout.GetControlRect(false, 34);
                if (i == selected) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                Color kc = m.kind == EventMissionKind.Story ? new Color(1f, 0.45f, 0.7f) : m.kind == EventMissionKind.Trial ? new Color(0.95f, 0.35f, 0.3f) : new Color(1f, 0.8f, 0.35f);
                EditorGUI.DrawRect(new Rect(r.x, r.y + 4, 6, 26), kc);
                GUI.Label(new Rect(r.x + 12, r.y + 1, r.width - 12, 18), (i + 1) + ". " + m.displayName, EditorStyles.boldLabel);
                GUI.Label(new Rect(r.x + 12, r.y + 17, r.width - 12, 16), m.kind + (m.kind == EventMissionKind.Story ? "" : " · lv " + (m.stage != null ? m.stage.level : 0) + " · " + m.staminaCost + " stamina · +" + m.currencyReward), EditorStyles.miniLabel);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { selected = i; GUI.FocusControl(null); Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ Battle")) AddMission(EventMissionKind.Battle);
            if (GUILayout.Button("+ Story")) AddMission(EventMissionKind.Story);
            if (GUILayout.Button("+ Trial")) AddMission(EventMissionKind.Trial);
            EditorGUILayout.EndHorizontal();
            EditorGUI.BeginDisabledGroup(selected < 0 || selected >= ev.missions.Count);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("▲") && selected > 0) { arr.MoveArrayElement(selected, selected - 1); selected--; }
            if (GUILayout.Button("▼") && selected < arr.arraySize - 1) { arr.MoveArrayElement(selected, selected + 1); selected++; }
            if (GUILayout.Button("Delete") && EditorUtility.DisplayDialog("Delete mission?", "Remove this mission from the event?", "Delete", "Cancel")) { arr.DeleteArrayElementAtIndex(selected); selected = -1; }
            EditorGUILayout.EndHorizontal();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (selected >= 0 && selected < arr.arraySize)
            {
                var el = arr.GetArrayElementAtIndex(selected);
                var m = ev.missions[selected];
                var end = el.GetEndProperty();
                var it = el.Copy();
                it.NextVisible(true);
                while (!SerializedProperty.EqualContents(it, end))
                {
                    bool story = m.kind == EventMissionKind.Story;
                    bool skip = (story && (it.name == "stage" || it.name == "staminaCost" || it.name == "currencyReward" || it.name == "firstClearTickets" || it.name == "firstClearGems" || it.name == "canSkip" || it.name == "goalReward")) || it.name == "goal" || (!story && it.name == "scene");
                    if (!skip) EditorGUILayout.PropertyField(it, true);
                    if (!it.NextVisible(false)) break;
                }
                if (m.kind != EventMissionKind.Story)
                {
                    if (m.stage == null)
                    {
                        if (GUILayout.Button("Create a battle stage for this mission", GUILayout.Height(28))) { so.ApplyModifiedProperties(); CreateStage(m); }
                    }
                    GoalGUI(el, m);
                    if (m.stage != null) StageGUI(m);
                }
                else if (m.scene != null && GUILayout.Button("Open in Story Lab", GUILayout.Width(180))) StoryLab.Open(m.scene);
                if (GUILayout.Button("Play this mission (test, no stamina)", GUILayout.Height(26))) { so.ApplyModifiedProperties(); LabUtil.PlayMission(ev, m); }
            }
            else EditorGUILayout.HelpBox("Select a mission, or add one.", MessageType.Info);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        void AddMission(EventMissionKind kind)
        {
            so.ApplyModifiedProperties();
            Undo.RecordObject(ev, "Add mission");
            int n = ev.missions.Count + 1;
            var m = new EventMission { id = "m" + n.ToString("00") + "_" + System.DateTime.Now.ToString("ss"), displayName = kind == EventMissionKind.Story ? "New Story" : kind == EventMissionKind.Trial ? "New Trial" : "New Mission", kind = kind,
                staminaCost = kind == EventMissionKind.Trial ? 25 : 12, currencyReward = kind == EventMissionKind.Trial ? 100 : 40, firstClearTickets = kind == EventMissionKind.Trial ? 3 : 0 };
            ev.missions.Add(m);
            if (kind != EventMissionKind.Story) CreateStage(m);
            LabUtil.Dirty(ev);
            so.Update();
            selected = ev.missions.Count - 1;
        }

        void CreateStage(EventMission m)
        {
            var st = LabUtil.CreateAsset<StageData>(LabUtil.DataRoot + "/Events/Stages", ev.id + "_" + m.id);
            st.id = ev.id + "-" + m.id; st.displayName = m.displayName; st.chapter = 9; st.level = 10; st.isBoss = m.kind == EventMissionKind.Trial;
            st.background = ev.background;
            st.waves = new List<EnemyWave> { new EnemyWave() };
            LabUtil.Dirty(st);
            Undo.RecordObject(ev, "Assign stage"); m.stage = st; LabUtil.Dirty(ev);
            so.Update();
        }

        [NoAutoStaticsCleanup] static readonly string[] GoalNames = { "No goals", "Bring an element", "Bring a hero", "Win without a class", "This many heroes or fewer", "This many elements", "Catch Snatchers", "Free hearts", "Use Skills", "Ultimates in one round", "Win within rounds", "Everyone above % health", "No soldier folds back up", "Both lions in one round", "Disobey orders" };

        /// <summary>The fight's special goal, picked from menus and written as the short rule EventGoals reads.</summary>
        void GoalGUI(SerializedProperty mission, EventMission m)
        {
            LabUtil.Header("Goals");
            EditorGUILayout.LabelField("Three for each fight: win, nobody knocked out, and this one.", LabUtil.Wrap);
            var p = mission.FindPropertyRelative("goal");
            string now = p.stringValue ?? ""; int cut = now.IndexOf(':');
            string kind = cut > 0 ? now.Substring(0, cut) : "", arg = cut > 0 ? now.Substring(cut + 1) : "";
            int was = System.Array.IndexOf(EventGoals.Kinds, kind) + 1, at = EditorGUILayout.Popup("Special goal", was, GoalNames);
            if (at != was) { kind = at == 0 ? "" : EventGoals.Kinds[at - 1]; arg = kind == "element" ? Element.Ember.ToString().ToLowerInvariant() : kind == "hero" ? (ev.featuredHero != null ? ev.featuredHero.id : "tezca") : kind == "without" ? Role.Healer.ToString() : kind == "catch" || kind == "free" ? "1" : kind == "folds" ? "none" : kind == "lions" ? "together" : kind == "disobey" ? "3" : kind == "health" ? "50" : kind == "rounds" ? "10" : kind == "heroes" ? "4" : "3"; }
            if (kind == "element") { Element e; System.Enum.TryParse(arg, true, out e); arg = ((Element)EditorGUILayout.EnumPopup("Element", e)).ToString().ToLowerInvariant(); }
            else if (kind == "without") { Role r; System.Enum.TryParse(arg, true, out r); arg = ((Role)EditorGUILayout.EnumPopup("Class", r)).ToString(); }
            else if (kind != "" && kind != "folds" && kind != "lions") arg = EditorGUILayout.TextField(kind == "hero" ? "Hero (id)" : kind == "catch" ? "How many (or: all)" : "Number", arg);
            string next = kind == "" ? "" : kind + ":" + arg;
            if (next != now) p.stringValue = next;
            if (next == "") return;
            string wrong = EventGoals.Problem(next, id => db.Character(id) != null);
            if (wrong != null) EditorGUILayout.HelpBox(wrong, MessageType.Warning);
            else EditorGUILayout.LabelField("Players read", EventGoals.Text(next, id => db.Character(id).ShortName));
            EditorGUILayout.PropertyField(mission.FindPropertyRelative("goalReward"));
        }

        /// <summary>Where the fight happens on the battle stage: menus instead of a typed rule.</summary>
        void PlaceGUI(SerializedObject stage)
        {
            var p = stage.FindProperty("battlePlace");
            StageChoice c; bool ok = BattleStagePlaces.Parse(p.stringValue, out c);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Battle place", GUILayout.Width(120));
            c.kind = (StageKind)EditorGUILayout.EnumPopup(c.kind); c.hour = (StageHour)EditorGUILayout.EnumPopup(c.hour); c.mood = (StageMood)EditorGUILayout.EnumPopup(c.mood);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Dressing", GUILayout.Width(120));
            foreach (StageDress d in System.Enum.GetValues(typeof(StageDress)))
            {
                if (d == StageDress.None) continue;
                bool on = (c.dress & d) != 0;
                if (EditorGUILayout.ToggleLeft(d.ToString(), on, GUILayout.Width(80)) != on) c.dress ^= d;
            }
            EditorGUILayout.EndHorizontal();
            string next = BattleStagePlaces.Words(c);
            if (next != p.stringValue && (ok || next != BattleStagePlaces.Words(new StageChoice(StageKind.Courtyard, StageHour.Day)))) p.stringValue = next;
        }

        void StageGUI(EventMission m)
        {
            LabUtil.Header("Battle");
            var sso = new SerializedObject(m.stage);
            sso.Update();
            PlaceGUI(sso);
            foreach (var n in new[] { "level", "enemyPower", "enemyAttack", "isBoss", "background", "waves", "introScene", "outroScene" })
            {
                var p = sso.FindProperty(n);
                if (p != null) EditorGUILayout.PropertyField(p, true);
            }
            if (sso.ApplyModifiedProperties()) LabUtil.Dirty(m.stage);
            EditorGUILayout.LabelField("Recommended team power " + m.stage.RecommendedPower.ToString("N0") + ". Monsters and bosses are edited in the Monster Lab.", LabUtil.Wrap);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Open Monster Lab", GUILayout.Width(160))) MonsterLab.Open();
            if (GUILayout.Button("Simulate in Battle Lab", GUILayout.Width(180))) BattleLab.Open();
            EditorGUILayout.EndHorizontal();
        }

        // ---------- store ----------

        void StoreGUI()
        {
            var arr = so.FindProperty("store");
            EditorGUILayout.HelpBox("Prices are in " + ev.CurrencyNames + ". Lifetime Limit is the limit for the whole event (0 = no limit). Kind decides what the item gives; Gear uses the gear fields; Costume gives the costume named in Costume (hero id/costume id, e.g. kael/ronin-ashwalker) and shows its portrait when there is no icon.", MessageType.None);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(300));
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            for (int i = 0; i < ev.store.Count; i++)
            {
                var item = ev.store[i];
                var r = EditorGUILayout.GetControlRect(false, 40);
                if (i == selected) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                LabUtil.DrawSprite(new Rect(r.x + 2, r.y + 2, 36, 36), item.icon, Color.white);
                GUI.Label(new Rect(r.x + 44, r.y + 2, r.width - 44, 18), item.displayName, EditorStyles.boldLabel);
                GUI.Label(new Rect(r.x + 44, r.y + 20, r.width - 44, 18), item.price + " · limit " + (item.lifetimeLimit > 0 ? item.lifetimeLimit.ToString() : "none"), EditorStyles.miniLabel);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { selected = i; GUI.FocusControl(null); Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ New"))
            {
                arr.InsertArrayElementAtIndex(arr.arraySize);
                var el = arr.GetArrayElementAtIndex(arr.arraySize - 1);
                el.FindPropertyRelative("id").stringValue = "es_" + System.DateTime.Now.ToString("HHmmss");
                el.FindPropertyRelative("displayName").stringValue = "New Item";
                el.FindPropertyRelative("enabled").boolValue = true;
                selected = arr.arraySize - 1;
            }
            EditorGUI.BeginDisabledGroup(selected < 0 || selected >= arr.arraySize);
            if (GUILayout.Button("Delete")) { arr.DeleteArrayElementAtIndex(selected); selected = -1; }
            if (GUILayout.Button("▲", GUILayout.Width(28)) && selected > 0) { arr.MoveArrayElement(selected, selected - 1); selected--; }
            if (GUILayout.Button("▼", GUILayout.Width(28)) && selected < arr.arraySize - 1) { arr.MoveArrayElement(selected, selected + 1); selected++; }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (selected >= 0 && selected < arr.arraySize)
            {
                var el = arr.GetArrayElementAtIndex(selected);
                LabUtil.Preview(ev.store[selected].icon, 110, Color.white);
                var end = el.GetEndProperty();
                var it = el.Copy();
                it.NextVisible(true);
                while (!SerializedProperty.EqualContents(it, end))
                {
                    if (it.name != "section" && it.name != "currency" && it.name != "dailyLimit") EditorGUILayout.PropertyField(it, true);
                    if (!it.NextVisible(false)) break;
                }
            }
            else EditorGUILayout.HelpBox("Select an item.", MessageType.Info);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        // ---------- mini-game ----------

        void MiniGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (ev.miniGame == MiniGameKind.Scales)
            {
                EditorGUILayout.HelpBox("Balance the Scales, full screen: a point for every second the beam is level, two once six in a row have lit the lamps, and 12 for being level when the feather lands. In tests a slow player scores about 20, a fair one 47 and a quick one 88. The falling items below aren't used.", MessageType.Info);
                foreach (var n in new[] { "miniGame", "miniGameName", "miniGameSeconds", "miniGameRewards" }) EditorGUILayout.PropertyField(so.FindProperty(n), true);
                EditorGUILayout.EndScrollView();
                return;
            }
            if (ev.miniGame == MiniGameKind.OneCut)
            {
                EditorGUILayout.HelpBox("One Cut, full screen: tap to cut each bat just before it reaches Lin. One life. Three levels (OneCutGame.Levels); lasting until first light opens the next one. A prize with Level 1 to 3 is given once for winning it, or with Clean for enough perfect cuts as well. After winning Hard, players can keep cutting for the score.", MessageType.Info);
                foreach (var n in new[] { "miniGame", "miniGameName", "miniGameSeconds", "miniGameRewards" }) EditorGUILayout.PropertyField(so.FindProperty(n), true);
                EditorGUILayout.EndScrollView();
                return;
            }
            if (ev.miniGame == MiniGameKind.FastWater)
            {
                EditorGUILayout.HelpBox("Fast Water, full screen: steer the canoe down the rapids and tap on the beat. Three levels (RapidsGame.Levels); reaching the lake opens the next one. A prize with Level 1 to 3 is given once for reaching the lake there, or with Clean for doing it with one bump or none. Missions with After Game wait until the lake is reached on any level, or three tries.", MessageType.Info);
                foreach (var n in new[] { "miniGame", "miniGameName", "miniGameSeconds", "miniGameRewards" }) EditorGUILayout.PropertyField(so.FindProperty(n), true);
                EditorGUILayout.EndScrollView();
                return;
            }
            EditorGUILayout.HelpBox("Feather Catch, full screen: feathers +1, long feathers +3, wasps -3, a caught Snatcher +5, the golden feather +10. Six in a row bring the drums (every 4th feather counts double), twelve bring Ehe. Reaching each score gives its reward once. A small event can have no mini-game: pick None.", MessageType.Info);
            foreach (var n in new[] { "miniGame", "miniGameName", "miniGameSeconds", "spawnRate", "fallSpeed", "thornChance", "rainbowChance", "miniGameRewards" })
                EditorGUILayout.PropertyField(so.FindProperty(n), true);
            float avg = (ev.spawnRate.x + ev.spawnRate.y) / 2f * ev.miniGameSeconds;
            float good = avg * (1 - ev.thornChance - ev.rainbowChance) + avg * ev.rainbowChance * 3;
            EditorGUILayout.LabelField("About " + Mathf.RoundToInt(avg) + " items fall per round; catching every good one scores about " + Mathf.RoundToInt(good) + ".", LabUtil.Wrap);
            EditorGUILayout.EndScrollView();
        }

        // ---------- stamina ----------

        void StaminaGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Stamina is spent on event missions only; campaign story stages are free. Spending stamina also gives account EXP 1:1, and campaign wins give 20 + 2 per stage level.", MessageType.None);
            var dso = new SerializedObject(db);
            dso.Update();
            foreach (var n in new[] { "staminaBase", "staminaPerLevel", "staminaRegenMinutes", "staminaRefillGems", "staminaRefillsPerDay", "accountXpBase", "accountXpStep", "maxAccountLevel", "redeemCodes" })
                EditorGUILayout.PropertyField(dso.FindProperty(n), true);
            if (dso.ApplyModifiedProperties()) LabUtil.Dirty(db);
            LabUtil.Header("Level curve");
            int xp = 0, need = db.accountXpBase;
            for (int l = 1; l <= Mathf.Min(10, db.maxAccountLevel); l++)
            {
                EditorGUILayout.LabelField("Level " + l + ":  max stamina " + (db.staminaBase + (l - 1) * db.staminaPerLevel) + ",  total EXP " + xp);
                xp += need; need += db.accountXpStep;
            }
            EditorGUILayout.LabelField("A full bar refills in about " + Mathf.RoundToInt(db.staminaBase * db.staminaRegenMinutes / 60f) + " hours at level 1.", LabUtil.Wrap);
            EditorGUILayout.EndScrollView();
        }

        void TestGUI()
        {
            EditorGUILayout.HelpBox("Play Mode helpers for this event. They change the save on this computer only.", MessageType.None);
            EditorGUI.BeginDisabledGroup(!Application.isPlaying || Game.Save == null);
            if (GUILayout.Button("+1,000 " + ev.CurrencyNames + "", GUILayout.Height(28))) { EventSys.Save(ev).currency += 1000; Done(); }
            if (GUILayout.Button("Fill stamina", GUILayout.Height(28))) { Account.Add(Account.MaxStamina); Done(); }
            if (GUILayout.Button("Unlock every mission (mark all but the last cleared)", GUILayout.Height(28)))
            {
                var s = EventSys.Save(ev);
                for (int i = 0; i < ev.missions.Count - 1; i++) if (!s.cleared.Contains(ev.missions[i].id)) s.cleared.Add(ev.missions[i].id);
                Done();
            }
            if (GUILayout.Button("Reset this event's progress", GUILayout.Height(28))) { Game.Save.events.RemoveAll(x => x.id == ev.id); Done(); }
            EditorGUI.EndDisabledGroup();
            if (!Application.isPlaying) EditorGUILayout.LabelField("Press Play to use these.", LabUtil.Wrap);
        }

        static void Done() { Game.Commit(); if (GameRoot.I != null) GameRoot.I.RefreshScreen(); }
    }
}
