using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Visual novel editor: scenes, lines, speakers, choices and branches, with a live preview and play-in-game.</summary>
    public class StoryLab : EditorWindow
    {
        GameDatabase db;
        StoryScene scene;
        int filter, selectedLine = -1;
        string search = "";
        Vector2 listScroll, lineScroll;
        static readonly string[] Filters = { "All", "Stage cutscenes", "Hero episodes" };

        [MenuItem("Aetherweave/Labs/Story Lab", false, 4)]
        public static void Open() { GetWindow<StoryLab>("Story Lab").minSize = new Vector2(1100, 640); }

        public static void Open(StoryScene s)
        {
            var w = GetWindow<StoryLab>("Story Lab");
            w.minSize = new Vector2(1100, 640);
            w.scene = s; w.selectedLine = -1;
        }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
            EditorGUILayout.BeginHorizontal();
            ListGUI();
            EditorGUILayout.BeginVertical();
            if (scene == null) EditorGUILayout.HelpBox("Select a scene on the left, or create one. Stage cutscenes play before a battle; hero episodes unlock with bond.", MessageType.Info);
            else
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.BeginVertical(GUILayout.MinWidth(480));
                SceneHeader();
                LinesGUI();
                EditorGUILayout.EndVertical();
                EditorGUILayout.BeginVertical(GUILayout.Width(400));
                PreviewGUI();
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        StageData StageUsing(StoryScene s)
        {
            foreach (var st in db.stages) if (st != null && (st.introScene == s || st.outroScene == s)) return st;
            return null;
        }

        void ListGUI()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(260));
            filter = GUILayout.Toolbar(filter, Filters, EditorStyles.miniButton);
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            foreach (var s in db.stories)
            {
                if (s == null) continue;
                bool ep = s.owner != null;
                if ((filter == 1 && ep) || (filter == 2 && !ep)) continue;
                if (!LabUtil.SearchMatch(search, s.title, s.id, ep ? s.owner.displayName : "")) continue;
                var r = EditorGUILayout.GetControlRect(false, 36);
                if (s == scene) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                GUI.Label(new Rect(r.x + 4, r.y + 2, r.width, 18), s.title, EditorStyles.boldLabel);
                var st = StageUsing(s);
                GUI.Label(new Rect(r.x + 4, r.y + 18, r.width, 16), ep ? s.owner.displayName + " episode" : st != null ? "Stage " + st.id : s.id, EditorStyles.miniLabel);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { scene = s; selectedLine = -1; GUI.FocusControl(null); Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("+ New scene", GUILayout.Height(26)))
            {
                var s = LabUtil.CreateAsset<StoryScene>(LabUtil.DataRoot + "/Stories", "story_new");
                s.id = "story_" + System.DateTime.Now.ToString("HHmmss");
                s.title = "New Scene";
                s.background = db.Background("ruins");
                s.lines.Add(new StoryLine { kind = StoryLineKind.Narrate, text = "Describe the scene." });
                LabUtil.Dirty(s);
                Undo.RecordObject(db, "Add scene"); db.stories.Add(s); LabUtil.Dirty(db);
                scene = s;
            }
            EditorGUI.BeginDisabledGroup(scene == null);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Duplicate"))
            {
                var s = LabUtil.Duplicate(scene);
                s.id = scene.id + "_copy"; s.title = scene.title + " (copy)";
                LabUtil.Dirty(s);
                Undo.RecordObject(db, "Duplicate scene"); db.stories.Add(s); LabUtil.Dirty(db);
                scene = s;
            }
            if (GUILayout.Button("Remove") && EditorUtility.DisplayDialog("Remove scene", "Remove \"" + scene.title + "\" from the game? Stages and heroes that use it will lose it. The asset stays in the project.", "Remove", "Cancel"))
            {
                Undo.RecordObject(db, "Remove scene");
                db.stories.Remove(scene);
                foreach (var st in db.stages) if (st != null) { if (st.introScene == scene) { st.introScene = null; LabUtil.Dirty(st); } if (st.outroScene == scene) { st.outroScene = null; LabUtil.Dirty(st); } }
                foreach (var c in db.characters) if (c != null && c.episodes.Remove(scene)) LabUtil.Dirty(c);
                LabUtil.Dirty(db);
                scene = null;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndVertical();
        }

        void SceneHeader()
        {
            var so = new SerializedObject(scene);
            so.Update();
            foreach (var n in new[] { "id", "title", "background", "music", "owner" }) EditorGUILayout.PropertyField(so.FindProperty(n));
            if (so.ApplyModifiedProperties()) LabUtil.Dirty(scene);

            EditorGUILayout.BeginHorizontal();
            var st = StageUsing(scene);
            var stageNames = new List<string> { "(no stage)" };
            foreach (var s in db.stages) stageNames.Add(s != null ? "Intro of " + s.id + " " + s.displayName : "-");
            int cur = st != null && st.introScene == scene ? db.stages.IndexOf(st) + 1 : 0;
            int pick = EditorGUILayout.Popup("Stage cutscene", cur, stageNames.ToArray());
            if (pick != cur)
            {
                if (cur > 0) { var old = db.stages[cur - 1]; Undo.RecordObject(old, "Cutscene"); old.introScene = null; LabUtil.Dirty(old); }
                if (pick > 0) { var nw = db.stages[pick - 1]; Undo.RecordObject(nw, "Cutscene"); nw.introScene = scene; LabUtil.Dirty(nw); }
            }
            EditorGUILayout.EndHorizontal();
            if (scene.owner != null && !scene.owner.episodes.Contains(scene))
            {
                EditorGUILayout.HelpBox(scene.owner.displayName + " does not list this scene as an episode yet.", MessageType.Warning);
                if (GUILayout.Button("Add as " + scene.owner.ShortName + "'s next episode")) { Undo.RecordObject(scene.owner, "Episode"); scene.owner.episodes.Add(scene); LabUtil.Dirty(scene.owner); }
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Play in game", GUILayout.Height(28))) LabUtil.PlayStory(scene);
            if (scene.owner != null && GUILayout.Button("Open " + scene.owner.ShortName + " in Character Lab", GUILayout.Height(28))) CharacterLab.Open(scene.owner);
            EditorGUILayout.EndHorizontal();
        }

        void LinesGUI()
        {
            LabUtil.Header("Lines (" + scene.lines.Count + ")");
            lineScroll = EditorGUILayout.BeginScrollView(lineScroll);
            var labels = new List<string>();
            foreach (var l in scene.lines) if (l.kind == StoryLineKind.Label && !string.IsNullOrEmpty(l.label)) labels.Add(l.label);
            int remove = -1, moveUp = -1, moveDown = -1, insert = -1;
            for (int i = 0; i < scene.lines.Count; i++)
            {
                var l = scene.lines[i];
                if (l.choices == null) l.choices = new List<StoryChoice>();
                var box = EditorGUILayout.BeginVertical("box");
                if (i == selectedLine) EditorGUI.DrawRect(box, new Color(0.3f, 0.45f, 0.8f, 0.15f));
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button((i + 1).ToString(), EditorStyles.miniButton, GUILayout.Width(34))) { selectedLine = i; GUI.FocusControl(null); }
                EditorGUI.BeginChangeCheck();
                var kind = (StoryLineKind)EditorGUILayout.EnumPopup(l.kind, GUILayout.Width(100));
                if (l.kind == StoryLineKind.Say || l.kind == StoryLineKind.Choice || l.kind == StoryLineKind.Stage)
                {
                    var sp = (CharacterData)EditorGUILayout.ObjectField(l.speaker, typeof(CharacterData), false, GUILayout.MinWidth(120));
                    var en = l.speaker == null ? (EnemyData)EditorGUILayout.ObjectField(l.enemySpeaker, typeof(EnemyData), false, GUILayout.MinWidth(100)) : null;
                    if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(scene, "Edit line"); l.kind = kind; l.speaker = sp; l.enemySpeaker = sp != null ? null : en; LabUtil.Dirty(scene); }
                }
                else if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(scene, "Edit line"); l.kind = kind; LabUtil.Dirty(scene); }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("↑", EditorStyles.miniButtonLeft, GUILayout.Width(24))) moveUp = i;
                if (GUILayout.Button("↓", EditorStyles.miniButtonMid, GUILayout.Width(24))) moveDown = i;
                if (GUILayout.Button("+", EditorStyles.miniButtonMid, GUILayout.Width(24))) insert = i;
                if (GUILayout.Button("X", EditorStyles.miniButtonRight, GUILayout.Width(24))) remove = i;
                EditorGUILayout.EndHorizontal();

                EditorGUI.BeginChangeCheck();
                string text = l.text, label = l.label, nameOverride = l.speakerNameOverride;
                Sprite bg = l.background; AudioClip sfx = l.sfx; int costume = l.costume;
                switch (l.kind)
                {
                    case StoryLineKind.Say:
                    case StoryLineKind.Narrate:
                        text = EditorGUILayout.TextArea(text ?? "", GUILayout.MinHeight(38));
                        if (l.kind == StoryLineKind.Say)
                        {
                            EditorGUILayout.BeginHorizontal();
                            nameOverride = EditorGUILayout.TextField("Name shown", nameOverride);
                            if (l.speaker != null) costume = EditorGUILayout.IntSlider("Costume", costume, -1, l.speaker.CostumeCount - 1);
                            if (l.speaker != null) l.emotion = (Emotion)EditorGUILayout.EnumPopup("Expression", l.emotion);
                            EditorGUILayout.EndHorizontal();
                            if (l.speaker != null || l.enemySpeaker != null) StagingGUI(l, false);
                        }
                        break;
                    case StoryLineKind.Stage:
                        EditorGUILayout.LabelField(l.speaker == null && l.enemySpeaker == null ? "No one named: Exit clears the stage, React quake shakes the scene." : "Moves this character without a line.", EditorStyles.miniLabel);
                        StagingGUI(l, true);
                        break;
                    case StoryLineKind.Background: bg = (Sprite)EditorGUILayout.ObjectField("Background", bg, typeof(Sprite), false); break;
                    case StoryLineKind.Sfx: sfx = (AudioClip)EditorGUILayout.ObjectField("Sound", sfx, typeof(AudioClip), false); break;
                    case StoryLineKind.Picture: label = EditorGUILayout.TextField(new GUIContent("Picture", "A file name in Resources/Story/Pictures, without .png. Empty puts the picture away."), label); l.at = EditorGUILayout.TextField(new GUIContent("At", "up: the faces are low, so it slides up while the text box is open. nudge: only a little."), l.at); break;
                    case StoryLineKind.Label: label = EditorGUILayout.TextField("Label name", label); break;
                    case StoryLineKind.Jump:
                        int li = Mathf.Max(0, labels.IndexOf(label));
                        if (labels.Count == 0) EditorGUILayout.HelpBox("Add a Label line to jump to.", MessageType.None);
                        else label = labels[EditorGUILayout.Popup("Jump to", li, labels.ToArray())];
                        break;
                    case StoryLineKind.Choice:
                        text = EditorGUILayout.TextField("Prompt (optional)", text);
                        break;
                    case StoryLineKind.End: EditorGUILayout.LabelField("Ends the scene here.", EditorStyles.miniLabel); break;
                }
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(scene, "Edit line");
                    l.text = text; l.label = label; l.speakerNameOverride = nameOverride; l.background = bg; l.sfx = sfx; l.costume = costume;
                    LabUtil.Dirty(scene);
                    selectedLine = i;
                }
                if (l.kind == StoryLineKind.Choice) ChoicesGUI(l, labels);
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();
            if (remove >= 0) { Undo.RecordObject(scene, "Remove line"); scene.lines.RemoveAt(remove); LabUtil.Dirty(scene); selectedLine = -1; }
            if (moveUp > 0) { Undo.RecordObject(scene, "Move line"); var t = scene.lines[moveUp]; scene.lines.RemoveAt(moveUp); scene.lines.Insert(moveUp - 1, t); LabUtil.Dirty(scene); selectedLine = moveUp - 1; }
            if (moveDown >= 0 && moveDown < scene.lines.Count - 1) { Undo.RecordObject(scene, "Move line"); var t = scene.lines[moveDown]; scene.lines.RemoveAt(moveDown); scene.lines.Insert(moveDown + 1, t); LabUtil.Dirty(scene); selectedLine = moveDown + 1; }
            if (insert >= 0) { Undo.RecordObject(scene, "Insert line"); scene.lines.Insert(insert + 1, NewLine(StoryLineKind.Say, insert)); LabUtil.Dirty(scene); selectedLine = insert + 1; }

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Add:", GUILayout.Width(34));
            foreach (StoryLineKind k in System.Enum.GetValues(typeof(StoryLineKind)))
                if (GUILayout.Button(k.ToString(), EditorStyles.miniButton))
                {
                    Undo.RecordObject(scene, "Add line");
                    scene.lines.Add(NewLine(k, scene.lines.Count - 1));
                    LabUtil.Dirty(scene);
                    selectedLine = scene.lines.Count - 1;
                    lineScroll.y = float.MaxValue;
                }
            EditorGUILayout.EndHorizontal();
        }

        StoryLine NewLine(StoryLineKind k, int after)
        {
            var l = new StoryLine { kind = k, choices = new List<StoryChoice>() };
            CharacterData last = scene.owner;
            for (int i = Mathf.Min(after, scene.lines.Count - 1); i >= 0; i--) if (scene.lines[i].speaker != null) { last = scene.lines[i].speaker; break; }
            if (k == StoryLineKind.Say) { l.speaker = last; l.text = "..."; }
            if (k == StoryLineKind.Narrate) l.text = "...";
            if (k == StoryLineKind.Choice)
            {
                l.speaker = last;
                l.choices.Add(new StoryChoice { text = "First option", reply = "Reply to the first option." });
                l.choices.Add(new StoryChoice { text = "Second option", reply = "Reply to the second option." });
            }
            if (k == StoryLineKind.Label) l.label = "label" + (scene.lines.Count + 1);
            return l;
        }

        static readonly string[] EnterStyles = { "", "walk", "run", "leap", "stride", "fade", "drop", "rise", "pass" };
        static readonly string[] ExitStyles = { "", "walk", "run", "flee", "leap", "stride", "fade", "sink", "light", "dark", "up", "drop", "stay" };
        static readonly string[] Sides = { "", "left", "right" };
        static readonly string[] Places = { "", "left", "centerleft", "center", "centerright", "right" };
        static readonly string[] Reacts = { "", "hop", "bounce", "shake", "lunge", "recoil", "slump", "nod", "turn", "flip", "quake" };

        static string Pick(string label, string value, string[] options)
        {
            int i = Mathf.Max(0, System.Array.IndexOf(options, value ?? ""));
            int j = EditorGUILayout.Popup(label, i, options, GUILayout.MinWidth(60));
            return options[j];
        }

        /// <summary>Entrance, exit, side, place and movement on the story stage (empty = automatic).</summary>
        void StagingGUI(StoryLine l, bool stageLine)
        {
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            float lw = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 42;
            string enter = Pick("Enter", l.enter, EnterStyles);
            string exit = Pick("Exit", l.exit, ExitStyles);
            string side = Pick("Side", l.side, Sides);
            string at = Pick("At", l.at, Places);
            string react = Pick("React", l.react, Reacts);
            EditorGUIUtility.labelWidth = lw;
            EditorGUILayout.EndHorizontal();
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(scene, "Edit staging");
                l.enter = enter; l.exit = exit; l.side = side; l.at = at; l.react = react;
                LabUtil.Dirty(scene);
            }
        }

        void ChoicesGUI(StoryLine l, List<string> labels)
        {
            EditorGUI.indentLevel++;
            int remove = -1;
            var jumpOptions = new List<string> { "(continue)" };
            jumpOptions.AddRange(labels);
            for (int c = 0; c < l.choices.Count; c++)
            {
                var ch = l.choices[c];
                EditorGUILayout.BeginVertical("helpbox");
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.BeginHorizontal();
                string t = EditorGUILayout.TextField("Option " + (c + 1), ch.text);
                if (GUILayout.Button("X", GUILayout.Width(24))) remove = c;
                EditorGUILayout.EndHorizontal();
                string reply = EditorGUILayout.TextField("Reply", ch.reply);
                int ji = string.IsNullOrEmpty(ch.jumpLabel) ? 0 : Mathf.Max(0, jumpOptions.IndexOf(ch.jumpLabel));
                int nj = EditorGUILayout.Popup("Then", ji, jumpOptions.ToArray());
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(scene, "Edit choice");
                    ch.text = t; ch.reply = reply; ch.jumpLabel = nj == 0 ? "" : jumpOptions[nj];
                    LabUtil.Dirty(scene);
                }
                EditorGUILayout.EndVertical();
            }
            if (remove >= 0) { Undo.RecordObject(scene, "Remove choice"); l.choices.RemoveAt(remove); LabUtil.Dirty(scene); }
            if (l.choices.Count < 4 && GUILayout.Button("+ option", GUILayout.Width(90))) { Undo.RecordObject(scene, "Add choice"); l.choices.Add(new StoryChoice { text = "Option", reply = "" }); LabUtil.Dirty(scene); }
            EditorGUI.indentLevel--;
        }

        void PreviewGUI()
        {
            LabUtil.Header("Preview");
            var r = GUILayoutUtility.GetRect(390, 220, GUILayout.Width(390), GUILayout.Height(220));
            Sprite bg = scene.background;
            int upto = selectedLine >= 0 ? Mathf.Min(selectedLine, scene.lines.Count - 1) : scene.lines.Count - 1;
            StoryLine show = null;
            Sprite art = null; Color tint = Color.white;
            for (int i = 0; i <= upto && i < scene.lines.Count; i++)
            {
                var l = scene.lines[i];
                if (l.kind == StoryLineKind.Background && l.background != null) bg = l.background;
                if (l.kind == StoryLineKind.Say || l.kind == StoryLineKind.Choice)
                {
                    if (l.speaker != null) { int cos = Mathf.Max(0, l.costume); art = l.speaker.GetPortrait(cos); tint = l.speaker.GetTint(cos); }
                    else if (l.enemySpeaker != null) { art = l.enemySpeaker.portrait; tint = Color.white; }
                }
                if (l.kind == StoryLineKind.Say || l.kind == StoryLineKind.Narrate || l.kind == StoryLineKind.Choice) show = l;
            }
            EditorGUI.DrawRect(r, Color.black);
            LabUtil.DrawSprite(r, bg, Color.white);
            bool narr = show != null && show.kind == StoryLineKind.Narrate;
            if (art != null) LabUtil.DrawSprite(new Rect(r.center.x - 90, r.y + 20, 180, 180), art, narr ? tint * new Color(0.5f, 0.5f, 0.55f, 1) : tint);
            var boxR = new Rect(r.x + 10, r.yMax - 70, r.width - 20, 62);
            EditorGUI.DrawRect(boxR, new Color(0.07f, 0.04f, 0.12f, 0.92f));
            if (show != null)
            {
                string speaker = narr ? "" : !string.IsNullOrEmpty(show.speakerNameOverride) ? show.speakerNameOverride : show.speaker != null ? show.speaker.ShortName : show.enemySpeaker != null ? show.enemySpeaker.displayName : "";
                var style = new GUIStyle(EditorStyles.wordWrappedMiniLabel); style.normal.textColor = Color.white; style.fontStyle = narr ? FontStyle.Italic : FontStyle.Normal; style.fontSize = 11;
                if (!string.IsNullOrEmpty(speaker))
                {
                    var plate = new Rect(boxR.x + 8, boxR.y - 10, 110, 18);
                    EditorGUI.DrawRect(plate, new Color(0.9f, 0.75f, 0.4f));
                    var ps = new GUIStyle(EditorStyles.miniBoldLabel); ps.normal.textColor = new Color(0.17f, 0.09f, 0.02f); ps.alignment = TextAnchor.MiddleCenter;
                    GUI.Label(plate, speaker, ps);
                }
                string body = show.kind == StoryLineKind.Choice ? "[Choice] " + string.Join("  /  ", show.choices.ConvertAll(c => c.text).ToArray()) : show.text;
                GUI.Label(new Rect(boxR.x + 8, boxR.y + 10, boxR.width - 16, boxR.height - 12), body, style);
            }
            EditorGUILayout.LabelField("Click a line number to preview the scene at that point.", EditorStyles.miniLabel);
            LabUtil.Header("Tips");
            EditorGUILayout.LabelField("• <b>Say</b>: a hero or enemy speaks. Leave the speaker empty for an unnamed voice, or set Name shown.\n• <b>Narrate</b>: italic narration; the last speaker dims.\n• <b>Choice</b>: 2 to 4 options, each with a reply from the line's speaker; optionally jump to a Label.\n• <b>Background</b>, <b>Sfx</b>: change the scene or play a sound.\n• <b>Label</b> and <b>Jump</b>: branch and loop.\n• <b>End</b>: stop the scene early (useful at the end of a branch).", LabUtil.Wrap);
            int words = 0;
            foreach (var l in scene.lines) if (!string.IsNullOrEmpty(l.text)) words += l.text.Split(' ').Length;
            EditorGUILayout.LabelField(scene.lines.Count + " lines · about " + words + " words · roughly " + Mathf.CeilToInt(words / 180f) + " min to read", EditorStyles.miniLabel);
        }
    }
}
