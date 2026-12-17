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
        SerializedObject so;
        int tab, selected = -1;
        Vector2 listScroll, scroll;

        [MenuItem("Aetherweave/Labs/Event Lab", false, 6)]
        public static void Open() { GetWindow<EventLab>("Event Lab").minSize = new Vector2(980, 640); }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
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
            if (GUILayout.Button("+ New event", GUILayout.Width(120))) NewEvent();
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
            foreach (var n in new[] { "id", "displayName", "subtitle", "description", "active", "endDate", "featuredHero", "background", "currencyName", "currencyIcon" })
                EditorGUILayout.PropertyField(so.FindProperty(n), true);
            LabUtil.Preview(ev.background, 200, Color.white);
            GUILayout.Space(6);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Make first (shown in game)") && db.events.IndexOf(ev) > 0) { Undo.RecordObject(db, "Reorder events"); db.events.Remove(ev); db.events.Insert(0, ev); LabUtil.Dirty(db); }
            if (GUILayout.Button("Delete event") && EditorUtility.DisplayDialog("Delete " + ev.displayName + "?", "Removes the event from the database. Its asset and mission stages stay on disk.", "Delete", "Cancel"))
            { Undo.RecordObject(db, "Remove event"); db.events.Remove(ev); LabUtil.Dirty(db); ev = null; }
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
                    bool skip = (story && (it.name == "stage" || it.name == "staminaCost" || it.name == "currencyReward" || it.name == "firstClearTickets" || it.name == "firstClearGems")) || (!story && it.name == "scene");
                    if (!skip) EditorGUILayout.PropertyField(it, true);
                    if (!it.NextVisible(false)) break;
                }
                if (m.kind != EventMissionKind.Story)
                {
                    if (m.stage == null)
                    {
                        if (GUILayout.Button("Create a battle stage for this mission", GUILayout.Height(28))) { so.ApplyModifiedProperties(); CreateStage(m); }
                    }
                    else StageGUI(m);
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

        void StageGUI(EventMission m)
        {
            LabUtil.Header("Battle");
            var sso = new SerializedObject(m.stage);
            sso.Update();
            foreach (var n in new[] { "level", "isBoss", "background", "waves", "introScene", "outroScene" })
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
            EditorGUILayout.HelpBox("Prices are in " + ev.currencyName + "s. Lifetime Limit is the limit for the whole event (0 = no limit). Kind decides what the item gives; Gear uses the gear fields.", MessageType.None);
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
            EditorGUILayout.HelpBox("Feather Catch: the featured hero catches falling currency feathers (+1) and rainbow feathers (+3) and dodges thorn seeds (−3). Reaching each score gives its reward once.", MessageType.None);
            foreach (var n in new[] { "miniGameName", "miniGameSeconds", "spawnRate", "fallSpeed", "thornChance", "rainbowChance", "miniGameRewards" })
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
            if (GUILayout.Button("+1,000 " + ev.currencyName + "s", GUILayout.Height(28))) { EventSys.Save(ev).currency += 1000; Done(); }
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
