using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Add and edit heroes: identity, art, stats, skills, battle effects, costumes, voice, tap lines and episodes.</summary>
    public class CharacterLab : EditorWindow
    {
        GameDatabase db;
        CharacterData selected;
        BattleEffect selectedEffect;
        string search = "";
        int tab, mode, previewLevel = 1, previewCostume;
        Vector2 listScroll, bodyScroll;
        SerializedObject so;
        static readonly string[] Tabs = { "Identity", "Art & Costumes", "Stats", "Skills", "Voice & Stories", "Gacha" };

        [MenuItem("Aetherweave/Labs/Character Lab", false, 1)]
        public static void Open() { GetWindow<CharacterLab>("Character Lab").minSize = new Vector2(980, 600); }

        public static void Open(CharacterData c) { var w = GetWindow<CharacterLab>("Character Lab"); w.mode = 0; w.Select(c); }

        void Select(CharacterData c) { selected = c; so = c != null ? new SerializedObject(c) : null; GUI.FocusControl(null); }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
            mode = GUILayout.Toolbar(mode, new[] { "Heroes", "Battle Effects" }, GUILayout.Height(26));
            if (mode == 1) { EffectsGUI(); return; }
            EditorGUILayout.BeginHorizontal();
            ListGUI();
            EditorGUILayout.BeginVertical();
            if (selected == null) EditorGUILayout.HelpBox("Select a hero on the left, or create a new one.", MessageType.Info);
            else DetailGUI();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        void ListGUI()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(250));
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            foreach (var c in db.characters)
            {
                if (c == null || !LabUtil.SearchMatch(search, c.displayName, c.id, c.element.ToString(), c.personality.ToString())) continue;
                var r = EditorGUILayout.GetControlRect(false, 44);
                if (c == selected) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                LabUtil.DrawSprite(new Rect(r.x + 2, r.y + 2, 40, 40), c.portrait, Color.white);
                GUI.Label(new Rect(r.x + 48, r.y + 4, r.width - 50, 18), c.displayName, EditorStyles.boldLabel);
                GUI.Label(new Rect(r.x + 48, r.y + 22, r.width - 50, 18), c.rarity + "-star" + "  " + c.element + " · " + ClassInfo.Name(c.Class), EditorStyles.miniLabel);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { Select(c); Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("+ New hero", GUILayout.Height(28))) NewHero();
            EditorGUI.BeginDisabledGroup(selected == null);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Duplicate")) DuplicateHero();
            if (GUILayout.Button("Remove")) RemoveHero();
            EditorGUILayout.EndHorizontal();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndVertical();
        }

        void NewHero()
        {
            var c = LabUtil.CreateAsset<CharacterData>(LabUtil.DataRoot + "/Characters", "NewHero");
            c.id = "hero_" + System.DateTime.Now.ToString("HHmmss");
            c.displayName = "New Hero";
            c.skill = new SkillData { name = "New Skill" };
            c.ultimate = new UltimateData { name = "New Ultimate" };
            c.tapLines = new List<string> { "Hello, Weaver." };
            Undo.RecordObject(db, "Add hero");
            db.characters.Add(c);
            LabUtil.Dirty(c); LabUtil.Dirty(db);
            AssetDatabase.SaveAssets();
            Select(c);
            tab = 0;
        }

        void DuplicateHero()
        {
            var c = LabUtil.Duplicate(selected);
            c.id = selected.id + "_copy";
            c.displayName = selected.displayName + " (copy)";
            c.episodes = new List<StoryScene>();
            Undo.RecordObject(db, "Duplicate hero");
            db.characters.Add(c);
            LabUtil.Dirty(c); LabUtil.Dirty(db);
            AssetDatabase.SaveAssets();
            Select(c);
        }

        void RemoveHero()
        {
            if (!EditorUtility.DisplayDialog("Remove hero", "Remove " + selected.displayName + " from the game? The asset stays in the project so you can add it back.", "Remove", "Cancel")) return;
            Undo.RecordObject(db, "Remove hero");
            db.characters.Remove(selected);
            db.startingHeroes.Remove(selected);
            LabUtil.Dirty(db);
            Select(null);
        }

        void DetailGUI()
        {
            so.Update();
            EditorGUILayout.BeginHorizontal();
            LabUtil.Preview(selected.GetPortrait(previewCostume), 120, selected.GetTint(previewCostume));
            EditorGUILayout.BeginVertical();
            var big = new GUIStyle(EditorStyles.boldLabel); big.fontSize = 20;
            EditorGUILayout.LabelField(selected.displayName, big, GUILayout.Height(28));
            EditorGUILayout.LabelField(selected.rarity + "-star" + "   " + selected.title + "   ·   " + selected.element + " " + ClassInfo.Name(selected.Class) + "   ·   " + selected.personality);
            var st = Game.BaseStats(selected, db.battle, 1, 0, 0);
            EditorGUILayout.LabelField("Level 1:  HP " + st.hp + "   ATK " + st.atk + "   DEF " + st.def + "   SPD " + st.spd + "   Power " + st.Power);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select asset", GUILayout.Width(110))) { Selection.activeObject = selected; EditorGUIUtility.PingObject(selected); }
            bool starter = db.startingHeroes.Contains(selected);
            bool ns = GUILayout.Toggle(starter, " Starting hero", GUILayout.Width(120));
            if (ns != starter) { Undo.RecordObject(db, "Starting hero"); if (ns) db.startingHeroes.Add(selected); else db.startingHeroes.Remove(selected); LabUtil.Dirty(db); }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            tab = GUILayout.Toolbar(tab, Tabs, GUILayout.Height(24));
            bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
            switch (tab)
            {
                case 0:
                    Props("id", "displayName", "title", "rarity", "element", "role", "personality", "weapon", "quote");
                    EditorGUILayout.HelpBox(db != null && db.battle != null ? db.battle.DescribeSubclass(selected) : "Role is his class (main kit); personality is his subclass.", MessageType.None);
                    EditorGUILayout.HelpBox("Class: " + ClassInfo.Name(selected.Class) + " (set by the archetype). " + ClassInfo.Passive(selected.Class) + "\nGive them a matching skill and ultimate on the Skills tab: Guardian Guard/Bulwark, Striker Strike or Blast/Execute or Frenzy, Afflictor Venom or Shock/Plague or Storm, Controller Hinder/Stasis, Support Inspire, Rally or Pounce/Anthem, Healer Heal/Sanctuary, Duelist Riposte/Flourish, Specialist Trick/Gambit.", MessageType.None);
                    break;
                case 1: ArtTab(); break;
                case 2: StatsTab(); break;
                case 3: SkillsTab(); break;
                case 4: VoiceTab(); break;
                case 5: Props("inGachaPool", "limited"); GachaInfo(); break;
            }
            EditorGUILayout.EndScrollView();
            if (so.ApplyModifiedProperties()) LabUtil.Dirty(selected);
        }

        void Props(params string[] names)
        {
            foreach (var n in names)
            {
                var p = so.FindProperty(n);
                if (p != null) EditorGUILayout.PropertyField(p, true);
            }
        }

        void ArtTab()
        {
            EditorGUILayout.HelpBox("Drop any PNG or JPG into the project, then drag it here. Portrait art works best square (512x512 or larger) with the face in the upper middle. Battle sprite is optional; costumes can either recolour the portrait with a tint or replace it with new art.", MessageType.None);
            Props("portrait", "battleSprite");
            if (selected.portrait != null && GUILayout.Button("Make portrait art ready (Read/Write, uncompressed)", GUILayout.Width(360)))
            {
                AetherweaveImporter.MakePortraitReady(selected.portrait);
                AetherweaveImporter.MakePortraitReady(selected.battleSprite);
            }
            LabUtil.Header("Costumes");
            EditorGUILayout.LabelField("Costume 0 is the default portrait. Costumes are owned through event rewards (test mode opens them all); art in Resources/Costumes by id.", EditorStyles.miniLabel);
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < selected.CostumeCount; i++)
            {
                EditorGUILayout.BeginVertical(GUILayout.Width(110));
                LabUtil.Preview(selected.GetPortrait(i), 100, selected.GetTint(i));
                string n = i == 0 ? "Default" : selected.costumes[i - 1].name;
                if (GUILayout.Toggle(previewCostume == i, n, "Button", GUILayout.Width(100))) previewCostume = i;
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();
            Props("costumes");
            foreach (var c in selected.costumes) if (c.portrait != null && !c.portrait.texture.isReadable)
                {
                    EditorGUILayout.HelpBox("Costume art " + c.portrait.name + " is not readable; its edges won't fade in the story player.", MessageType.Warning);
                    if (GUILayout.Button("Fix " + c.portrait.name)) AetherweaveImporter.MakePortraitReady(c.portrait);
                }
        }

        void StatsTab()
        {
            LabUtil.Header("Stat tweak (this hero only, on top of rarity and class)");
            Props("statModifiers");
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Save tweak to content file", GUILayout.Width(200)))
            {
                string err = SaveModsToContent(selected);
                EditorUtility.DisplayDialog("Character Lab", err ?? "Saved " + selected.displayName + "'s stat tweak and ultimate charge (Skills tab, Ultimate > Strike) to default_content.json. Content updates and the balance sims now use it.", "OK");
            }
            if (GUILayout.Button("Reset to 1x", GUILayout.Width(100))) { Undo.RecordObject(selected, "Reset stat tweak"); selected.statModifiers = new StatModifiers(); LabUtil.Dirty(selected); so.Update(); }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("hp/atk/def multiply (1 = no change, 1.1 = +10%); Speed Bonus adds SPD. The game uses the hero asset at once; press Save so the next content update and the balance sims (Tools/sim) keep the same numbers.", MessageType.None);
            LabUtil.Header("Preview");
            previewLevel = EditorGUILayout.IntSlider("Level", previewLevel, 1, db.battle.maxLevel);
            var s = Game.BaseStats(selected, db.battle, previewLevel, 0, 0);
            EditorGUILayout.LabelField("HP " + s.hp + "    ATK " + s.atk + "    DEF " + s.def + "    SPD " + s.spd + "    Power " + s.Power, EditorStyles.boldLabel);
            LabUtil.Header("Compared with other heroes of the same rarity (level " + previewLevel + ")");
            foreach (var c in db.characters)
            {
                if (c == null || c.rarity != selected.rarity) continue;
                var cs = Game.BaseStats(c, db.battle, previewLevel, 0, 0);
                var r = EditorGUILayout.GetControlRect(false, 18);
                GUI.Label(new Rect(r.x, r.y, 170, 18), (c == selected ? "> " : "") + c.displayName);
                LabUtil.Bar(new Rect(r.x + 175, r.y + 4, r.width - 260, 10), cs.Power / 4000f, c == selected ? new Color(1f, 0.8f, 0.3f) : new Color(0.5f, 0.6f, 0.9f));
                GUI.Label(new Rect(r.xMax - 80, r.y, 80, 18), cs.Power.ToString());
            }
            EditorGUILayout.HelpBox("Global growth, role and rarity numbers live in the Battle Lab.", MessageType.None);
        }

        /// <summary>Writes this hero's stat tweak into default_content.json (hpMod, atkMod, defMod, spdMod after the hero's "id" line; 1x values are left out). Returns an error or null.</summary>
        static string SaveModsToContent(CharacterData c)
        {
            const string path = "Assets/Aetherweave/Content/default_content.json";
            if (!File.Exists(path)) return "Couldn't find " + path + ".";
            string text = File.ReadAllText(path);
            string nl = text.Contains("\r\n") ? "\r\n" : "\n";
            int chars = text.IndexOf("\"characters\"");
            int idAt = chars < 0 ? -1 : text.IndexOf("\"id\": \"" + c.id + "\"", chars);
            if (idAt < 0) return c.id + " isn't in the content file's hero list, so there is nothing to save to.";
            int start = text.LastIndexOf('{', idAt), end = -1, depth = 0;
            for (int i = start; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '"') { for (i++; i < text.Length && text[i] != '"'; i++) if (text[i] == '\\') i++; continue; }
                if (ch == '{') depth++;
                else if (ch == '}' && --depth == 0) { end = i; break; }
            }
            if (start < 0 || end < 0) return "Couldn't read " + c.id + "'s entry in the content file.";
            string obj = text.Substring(start, end - start + 1);
            obj = Regex.Replace(obj, "[ \\t]*\"(hpMod|atkMod|defMod|spdMod|ultStrike|skillSeal|skillSealOnly|sealEnergy|ultSeal|skillCleanse|skillWard|ultCleanse|ultWard|skillBurn|ultBurn|ultJudge|ultJudgeBonus|ultCost)\": [^,\\r\\n]*,?\\r?\\n", "");
            int lineEnd = obj.IndexOf('\n', obj.IndexOf("\"id\": \"" + c.id + "\"")) + 1;
            int lineStart = obj.LastIndexOf('\n', obj.IndexOf("\"id\": \"" + c.id + "\"")) + 1;
            string indent = Regex.Match(obj.Substring(lineStart), "^[ \\t]*").Value;
            var m = c.statModifiers ?? new StatModifiers();
            var add = new StringBuilder();
            System.Action<string, float> f = (k, v) => { if (Mathf.Abs(v - 1f) > 0.0001f && v > 0f) add.Append(indent + "\"" + k + "\": " + v.ToString("0.###", CultureInfo.InvariantCulture) + "," + nl); };
            f("hpMod", m.hp); f("atkMod", m.atk); f("defMod", m.def);
            if (m.speedBonus != 0) add.Append(indent + "\"spdMod\": " + m.speedBonus + "," + nl);
            if (c.ultimate != null && c.ultimate.strike > 0) add.Append(indent + "\"ultStrike\": " + c.ultimate.strike.ToString("0.###", CultureInfo.InvariantCulture) + "," + nl);
            if (c.skill != null && c.skill.seal > 0) add.Append(indent + "\"skillSeal\": " + c.skill.seal.ToString("0.###", CultureInfo.InvariantCulture) + "," + nl);
            if (c.skill != null && c.skill.sealOnly) add.Append(indent + "\"skillSealOnly\": true," + nl);
            if (c.skill != null && c.skill.sealEnergy > 0) add.Append(indent + "\"sealEnergy\": " + c.skill.sealEnergy.ToString("0.###", CultureInfo.InvariantCulture) + "," + nl);
            if (c.ultimate != null && c.ultimate.sealTurns > 0) add.Append(indent + "\"ultSeal\": " + c.ultimate.sealTurns + "," + nl);
            if (c.skill != null && c.skill.cleanse) add.Append(indent + "\"skillCleanse\": true," + nl);
            if (c.skill != null && c.skill.ward) add.Append(indent + "\"skillWard\": true," + nl);
            if (c.ultimate != null && c.ultimate.cleanse) add.Append(indent + "\"ultCleanse\": true," + nl);
            if (c.ultimate != null && c.ultimate.ward) add.Append(indent + "\"ultWard\": true," + nl);
            if (c.skill != null && c.skill.burn > 0) add.Append(indent + "\"skillBurn\": " + c.skill.burn.ToString("0.###", CultureInfo.InvariantCulture) + "," + nl);
            if (c.ultimate != null && c.ultimate.burn > 0) add.Append(indent + "\"ultBurn\": " + c.ultimate.burn.ToString("0.###", CultureInfo.InvariantCulture) + "," + nl);
            if (c.ultimate != null && c.ultimate.judgeBelow > 0) add.Append(indent + "\"ultJudge\": " + c.ultimate.judgeBelow.ToString("0.###", CultureInfo.InvariantCulture) + "," + nl);
            if (c.ultimate != null && c.ultimate.judgeBonus > 0) add.Append(indent + "\"ultJudgeBonus\": " + c.ultimate.judgeBonus.ToString("0.###", CultureInfo.InvariantCulture) + "," + nl);
            if (c.ultimate != null && c.ultimate.cost > 0) add.Append(indent + "\"ultCost\": " + c.ultimate.cost.ToString("0.###", CultureInfo.InvariantCulture) + "," + nl);
            obj = obj.Insert(lineEnd, add.ToString());
            File.WriteAllText(path, text.Substring(0, start) + obj + text.Substring(end + 1));
            AssetDatabase.ImportAsset(path);
            return null;
        }

        void SkillsTab()
        {
            Props("skill");
            EditorGUILayout.LabelField("In game: " + db.battle.DescribeSkill(selected.skill), LabUtil.Wrap);
            GUILayout.Space(8);
            Props("ultimate");
            EditorGUILayout.LabelField("In game: " + db.battle.DescribeUltimate(selected.ultimate), LabUtil.Wrap);
            EditorGUILayout.HelpBox("Power -1 and cooldown -1 use the defaults for the skill type in the Battle Lab (cooldowns are capped at its Max Skill Cooldown). Effects are edited in the Battle Effects tab at the top.", MessageType.None);
            EditorGUILayout.BeginHorizontal();
            if (selected.skill.effect != null && GUILayout.Button("Edit skill effect")) { mode = 1; selectedEffect = selected.skill.effect; }
            if (selected.ultimate.effect != null && GUILayout.Button("Edit ultimate effect")) { mode = 1; selectedEffect = selected.ultimate.effect; }
            EditorGUILayout.EndHorizontal();
        }

        void VoiceTab()
        {
            Props("voicePitch", "tapLines");
            LabUtil.Header("Story episodes");
            for (int i = 0; i < selected.episodes.Count; i++)
            {
                var ep = selected.episodes[i];
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Episode " + (i + 1) + "  (Bond " + (i < db.episodeBondRequirements.Length ? db.episodeBondRequirements[i] : i * 2) + ")", GUILayout.Width(170));
                var n = (StoryScene)EditorGUILayout.ObjectField(ep, typeof(StoryScene), false);
                if (n != ep) { Undo.RecordObject(selected, "Episode"); selected.episodes[i] = n; LabUtil.Dirty(selected); }
                EditorGUI.BeginDisabledGroup(ep == null);
                if (GUILayout.Button("Edit", GUILayout.Width(50))) StoryLab.Open(ep);
                if (GUILayout.Button("Play", GUILayout.Width(50))) LabUtil.PlayStory(ep);
                EditorGUI.EndDisabledGroup();
                if (GUILayout.Button("X", GUILayout.Width(24))) { Undo.RecordObject(selected, "Remove episode"); selected.episodes.RemoveAt(i); LabUtil.Dirty(selected); break; }
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("+ New episode for " + selected.ShortName, GUILayout.Width(260)))
            {
                var s = LabUtil.CreateAsset<StoryScene>(LabUtil.DataRoot + "/Stories/Episodes", selected.id + "_ep" + (selected.episodes.Count + 1));
                s.id = selected.id + "_ep" + (selected.episodes.Count + 1);
                s.title = "New Episode";
                s.owner = selected;
                s.background = db.Background("ruins");
                s.lines.Add(new StoryLine { kind = StoryLineKind.Narrate, text = "Scene description." });
                s.lines.Add(new StoryLine { kind = StoryLineKind.Say, speaker = selected, text = "Hello, Weaver." });
                LabUtil.Dirty(s);
                Undo.RecordObject(selected, "Add episode");
                selected.episodes.Add(s);
                db.stories.Add(s);
                LabUtil.Dirty(selected); LabUtil.Dirty(db);
                AssetDatabase.SaveAssets();
                StoryLab.Open(s);
            }
        }

        void GachaInfo()
        {
            int pool = 0;
            foreach (var c in db.characters) if (c != null && c.rarity == selected.rarity && c.inGachaPool && !c.limited) pool++;
            EditorGUILayout.HelpBox(selected.limited ? "Limited: appears only as the featured 5-star of a banner that names this hero." :
                selected.inGachaPool ? "In the general " + selected.rarity + "-star pool with " + pool + " heroes; each is equally likely when a " + selected.rarity + "-star is rolled off-banner." :
                "Not summonable. Use for story-only or starter heroes.", MessageType.Info);
            foreach (var b in db.gacha.banners)
                if (b.featured5 == selected || b.featured4.Contains(selected)) EditorGUILayout.LabelField("Featured on: " + b.name);
            if (GUILayout.Button("Open Gacha Lab", GUILayout.Width(160))) GachaLab.Open();
        }

        // ---------- effects ----------

        Vector2 fxScroll;
        void EffectsGUI()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(250));
            fxScroll = EditorGUILayout.BeginScrollView(fxScroll);
            foreach (var e in db.effects)
            {
                if (e == null) continue;
                var r = EditorGUILayout.GetControlRect(false, 26);
                if (e == selectedEffect) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                EditorGUI.DrawRect(new Rect(r.x + 2, r.y + 3, 20, 20), e.color);
                GUI.Label(new Rect(r.x + 28, r.y + 4, r.width, 18), e.displayName);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { selectedEffect = e; Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("+ New effect", GUILayout.Height(28)))
            {
                var e = LabUtil.CreateAsset<BattleEffect>(LabUtil.DataRoot + "/Effects", "NewEffect");
                e.displayName = "New Effect";
                Undo.RecordObject(db, "Add effect");
                db.effects.Add(e);
                LabUtil.Dirty(db);
                selectedEffect = e;
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical();
            if (selectedEffect == null) EditorGUILayout.HelpBox("Effects set the colour, size, particles, screen shake, flash and sound of a skill or ultimate. Assign them to heroes in the Skills tab. The Defend Shield effect also has a lingering aura: shape, size, opacity and pulse.", MessageType.Info);
            else
            {
                var eso = new SerializedObject(selectedEffect);
                eso.Update();
                var it = eso.GetIterator();
                it.NextVisible(true);
                while (it.NextVisible(false)) EditorGUILayout.PropertyField(it, true);
                if (eso.ApplyModifiedProperties()) LabUtil.Dirty(selectedEffect);
                LabUtil.Header("Preview");
                var r = GUILayoutUtility.GetRect(260, 260, GUILayout.Width(260), GUILayout.Height(260));
                EditorGUI.DrawRect(r, new Color(0.08f, 0.05f, 0.12f));
                float t = (float)(EditorApplication.timeSinceStartup % (selectedEffect.duration + 0.4f)) / Mathf.Max(0.1f, selectedEffect.duration);
                float k = Mathf.Clamp01(t);
                float size = Mathf.Lerp(20, 120 * selectedEffect.burstScale, 1 - (1 - k) * (1 - k));
                var c = selectedEffect.color; c.a = 1 - k;
                var center = r.center;
                Handles.color = c;
                Handles.DrawSolidDisc(center, Vector3.forward, size * 0.5f);
                for (int i = 0; i < selectedEffect.particles; i++)
                {
                    float ang = i * 2.39996f;
                    var p = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (60 + (i * 37 % 70)) * selectedEffect.burstScale * k;
                    Handles.DrawSolidDisc(p, Vector3.forward, 5);
                }
                if (selectedEffect.showAura)
                {
                    LabUtil.Header("Aura preview");
                    var ar = GUILayoutUtility.GetRect(260, 260, GUILayout.Width(260), GUILayout.Height(260));
                    EditorGUI.DrawRect(ar, new Color(0.08f, 0.05f, 0.12f));
                    var portrait = new Rect(ar.center.x - 60, ar.center.y - 80, 120, 160);
                    EditorGUI.DrawRect(portrait, new Color(0.35f, 0.3f, 0.45f));
                    float pulse = selectedEffect.auraPulseSpeed > 0 ? 0.5f + 0.5f * Mathf.Sin((float)EditorApplication.timeSinceStartup * selectedEffect.auraPulseSpeed * Mathf.PI * 2) : 0.5f;
                    float radius = 160 * selectedEffect.auraScale * 0.5f * (1 + selectedEffect.auraPulseSize * pulse);
                    var ac = selectedEffect.color;
                    Handles.color = new Color(ac.r, ac.g, ac.b, selectedEffect.auraShape == AuraShape.Ring ? 0 : selectedEffect.auraOpacity * Mathf.Lerp(0.35f, 0.55f, pulse));
                    if (selectedEffect.auraShape == AuraShape.Hexagon)
                    {
                        var pts = new Vector3[7];
                        for (int i = 0; i < 7; i++) { float a = i * Mathf.PI / 3; pts[i] = new Vector3(ar.center.x + Mathf.Cos(a) * radius, ar.center.y + Mathf.Sin(a) * radius, 0); }
                        Handles.DrawAAConvexPolygon(pts);
                        if (selectedEffect.auraRim) { Handles.color = new Color(Mathf.Min(1, ac.r + 0.25f), Mathf.Min(1, ac.g + 0.25f), Mathf.Min(1, ac.b + 0.25f), Mathf.Clamp01(selectedEffect.auraOpacity * 1.6f)); Handles.DrawAAPolyLine(4, pts); }
                    }
                    else
                    {
                        Handles.DrawSolidDisc(ar.center, Vector3.forward, radius);
                        if (selectedEffect.auraRim || selectedEffect.auraShape == AuraShape.Ring) { Handles.color = new Color(Mathf.Min(1, ac.r + 0.25f), Mathf.Min(1, ac.g + 0.25f), Mathf.Min(1, ac.b + 0.25f), Mathf.Clamp01(selectedEffect.auraOpacity * 1.6f)); Handles.DrawWireDisc(ar.center, Vector3.forward, radius, 4); }
                    }
                }
                Repaint();
                LabUtil.Header("Used by");
                if (db.battle != null && db.battle.defendEffect == selectedEffect) EditorGUILayout.LabelField("Defend action (set in Battle Lab > Rules > Defend)");
                foreach (var en in db.enemies) if (en != null && en.effect == selectedEffect) EditorGUILayout.LabelField(en.displayName + " · attacks");
                foreach (var ch in db.characters)
                {
                    if (ch == null) continue;
                    if (ch.skill.effect == selectedEffect) EditorGUILayout.LabelField(ch.displayName + " · skill " + ch.skill.name);
                    if (ch.ultimate.effect == selectedEffect) EditorGUILayout.LabelField(ch.displayName + " · ultimate " + ch.ultimate.name);
                }
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }
    }
}
