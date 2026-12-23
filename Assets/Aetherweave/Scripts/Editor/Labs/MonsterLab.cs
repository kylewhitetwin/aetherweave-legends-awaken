using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Create and tune monsters and hero bosses: art, element, tier, stats, traits, boss specials, and where they appear.</summary>
    public class MonsterLab : EditorWindow
    {
        GameDatabase db;
        int tab, previewLevel = 10, newBossHero;
        Vector2 listScroll, scroll;
        EnemyData selected;
        string search = "";

        [MenuItem("Aetherweave/Labs/Monster Lab", false, 2)]
        public static void Open() { GetWindow<MonsterLab>("Monster Lab").minSize = new Vector2(980, 620); }

        public static void Open(EnemyData e) { var w = GetWindow<MonsterLab>("Monster Lab"); w.selected = e; w.tab = e != null && e.isBoss ? 1 : 0; }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
            tab = GUILayout.Toolbar(tab, new[] { "Monsters", "Hero Bosses", "Scaling" }, GUILayout.Height(26));
            if (tab == 2) { ScalingGUI(); return; }
            bool bosses = tab == 1;
            EditorGUILayout.BeginHorizontal();
            ListGUI(bosses);
            EditorGUILayout.BeginVertical();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (selected == null || selected.isBoss != bosses)
                EditorGUILayout.HelpBox(bosses
                    ? "Hero bosses are heroes fought as enemies. Their boss special is a version of their own ultimate. Create one from any hero with the button on the left, then place it in a stage wave in Battle Lab > Stages."
                    : "Monsters are the regular enemies of the campaign. Tier is a label for difficulty (1 weakest); the HP, ATK and DEF multipliers scale the per-level enemy numbers in Battle Lab > Rules. Traits give each monster a twist.", MessageType.Info);
            else DetailGUI();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        List<EnemyData> Filtered(bool bosses)
        {
            var l = new List<EnemyData>();
            foreach (var e in db.enemies) if (e != null && e.isBoss == bosses && LabUtil.SearchMatch(search, e.displayName, e.id)) l.Add(e);
            l.Sort((a, b) => a.tier != b.tier ? a.tier - b.tier : a.hpMultiplier.CompareTo(b.hpMultiplier));
            return l;
        }

        void ListGUI(bool bosses)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(270));
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            foreach (var e in Filtered(bosses))
            {
                var r = EditorGUILayout.GetControlRect(false, 46);
                if (e == selected) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                EditorGUI.DrawRect(new Rect(r.x + 1, r.y + 1, 44, 44), ElementInfo.Color(e.element));
                LabUtil.DrawSprite(new Rect(r.x + 3, r.y + 3, 40, 40), e.portrait, e.tint);
                GUI.Label(new Rect(r.x + 52, r.y + 4, r.width - 52, 18), e.displayName, EditorStyles.boldLabel);
                GUI.Label(new Rect(r.x + 52, r.y + 23, r.width - 52, 18), "Tier " + e.tier + " · " + e.element + (e.trait != MonsterTrait.None ? " · " + e.trait : ""), EditorStyles.miniLabel);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { selected = e; GUI.FocusControl(null); Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            if (!bosses)
            {
                if (GUILayout.Button("+ New monster", GUILayout.Height(28))) NewMonster();
            }
            else
            {
                var names = LabUtil.Names(db.characters, c => c.displayName);
                newBossHero = EditorGUILayout.Popup(Mathf.Clamp(newBossHero, 0, Mathf.Max(0, names.Length - 1)), names);
                if (GUILayout.Button("+ New hero boss from this hero", GUILayout.Height(28)) && db.characters.Count > 0) NewHeroBoss(db.characters[newBossHero]);
            }
            EditorGUI.BeginDisabledGroup(selected == null || selected.isBoss != bosses);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Duplicate")) Duplicate();
            if (GUILayout.Button("Delete")) Delete();
            EditorGUILayout.EndHorizontal();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndVertical();
        }

        void NewMonster()
        {
            var e = LabUtil.CreateAsset<EnemyData>(LabUtil.DataRoot + "/Enemies", "NewMonster");
            e.id = "monster_" + System.DateTime.Now.ToString("HHmmss");
            e.displayName = "New Monster";
            e.tier = 1;
            Undo.RecordObject(db, "Add monster"); db.enemies.Add(e); LabUtil.Dirty(db); LabUtil.Dirty(e);
            selected = e;
        }

        void NewHeroBoss(CharacterData c)
        {
            var e = LabUtil.CreateAsset<EnemyData>(LabUtil.DataRoot + "/Enemies", "boss_" + c.id);
            e.id = "boss_" + c.id;
            e.isBoss = true; e.bossHero = c; e.tier = 5;
            e.hpMultiplier = 5f; e.atkMultiplier = 1.35f; e.defMultiplier = 1.1f; e.speed = 100;
            SyncFromHero(e);
            Undo.RecordObject(db, "Add hero boss"); db.enemies.Add(e); LabUtil.Dirty(db); LabUtil.Dirty(e);
            selected = e;
        }

        static void SyncFromHero(EnemyData e)
        {
            var c = e.bossHero;
            if (c == null) return;
            Undo.RecordObject(e, "Sync from hero");
            e.displayName = c.ShortName + ", Threadbound";
            e.portrait = c.portrait;
            e.element = c.element;
            e.speed = 90 + Mathf.RoundToInt(Game.BaseStats(c, LabUtil.DB().battle, 1, 0, 0).spd * 0.15f);
            if (e.tint == Color.white) e.tint = new Color(0.86f, 0.74f, 1f, 1f);
            e.bossSkillName = c.ultimate.name;
            e.effect = c.ultimate.effect;
            e.description = c.title + ", bound by stolen threads.";
            LabUtil.Dirty(e);
        }

        void Duplicate()
        {
            var copy = LabUtil.Duplicate(selected);
            copy.id = selected.id + "_copy";
            copy.displayName = selected.displayName + " (copy)";
            Undo.RecordObject(db, "Duplicate monster"); db.enemies.Add(copy); LabUtil.Dirty(db); LabUtil.Dirty(copy);
            selected = copy;
        }

        void Delete()
        {
            int uses = 0;
            foreach (var s in db.stages) if (s != null) foreach (var w in s.waves) uses += w.enemies.FindAll(x => x == selected).Count;
            if (!EditorUtility.DisplayDialog("Delete " + selected.displayName + "?", uses > 0 ? "It appears " + uses + " times in stage waves; those slots will be removed." : "This deletes the asset.", "Delete", "Cancel")) return;
            foreach (var s in db.stages)
            {
                if (s == null) continue;
                bool changed = false;
                foreach (var w in s.waves) changed |= w.enemies.RemoveAll(x => x == selected) > 0;
                if (changed) LabUtil.Dirty(s);
            }
            db.enemies.Remove(selected); LabUtil.Dirty(db);
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(selected));
            selected = null;
        }

        void DetailGUI()
        {
            var e = selected;
            var cfg = db.battle;
            EditorGUILayout.BeginHorizontal();
            var pr = GUILayoutUtility.GetRect(200, 200, GUILayout.Width(200), GUILayout.Height(200));
            EditorGUI.DrawRect(pr, ElementInfo.Color(e.element));
            LabUtil.DrawSprite(new Rect(pr.x + 4, pr.y + 4, pr.width - 8, pr.height - 8), e.portrait, e.tint);
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(e.displayName, new GUIStyle(EditorStyles.boldLabel) { fontSize = 18 }, GUILayout.Height(26));
            EditorGUILayout.LabelField("Tier " + e.tier + " · " + e.element + (e.isBoss ? " · Boss" : ""), EditorStyles.miniBoldLabel);
            if (!string.IsNullOrEmpty(e.description)) EditorGUILayout.LabelField(e.description, LabUtil.Wrap);
            EditorGUILayout.LabelField(EnemyData.TraitText(e.trait, e.traitChance, e.traitPower), LabUtil.Wrap);
            if (e.isBoss)
                EditorGUILayout.LabelField("<b>Boss special</b> every " + cfg.bossSpecialEvery + " turns: <b>" + e.SpecialName + "</b>. " + SpecialText(e, cfg), LabUtil.Wrap);
            if (cfg != null)
            {
                previewLevel = EditorGUILayout.IntSlider("Preview at enemy level", previewLevel, 1, 40);
                float hp = e.hpMultiplier * (cfg.enemyHpBase + previewLevel * cfg.enemyHpPerLevel);
                float atk = e.atkMultiplier * (cfg.enemyAtkBase + previewLevel * cfg.enemyAtkPerLevel);
                float def = (cfg.enemyDefBase + previewLevel * cfg.enemyDefPerLevel) * e.defMultiplier;
                EditorGUILayout.LabelField("HP <b>" + Mathf.RoundToInt(hp) + "</b>    ATK <b>" + Mathf.RoundToInt(atk) + "</b>    DEF <b>" + Mathf.RoundToInt(def) + "</b>    SPD <b>" + e.speed + "</b>", LabUtil.Wrap);
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            if (e.bossHero != null && GUILayout.Button("Sync name, art, element and special from " + e.bossHero.displayName, GUILayout.Height(24))) SyncFromHero(e);

            LabUtil.Header("Settings");
            var so = new SerializedObject(e);
            so.Update();
            var it = so.GetIterator();
            it.NextVisible(true);
            while (it.NextVisible(false))
            {
                if (it.name == "weakenChance" && e.weakenChance <= 0) continue;
                if (!e.isBoss && (it.name == "bossHero" || it.name == "bossSkillName")) continue;
                EditorGUILayout.PropertyField(it, true);
            }
            if (so.ApplyModifiedProperties()) LabUtil.Dirty(e);
            if (e.portrait != null && !e.IsHeroBoss)
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(e.portrait)) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.Sprite && GUILayout.Button("Make portrait ready for the game (sprite, compressed)")) AetherweaveImporter.MakePortraitReady(e.portrait);
            }

            LabUtil.Header("Appears in");
            bool any = false;
            foreach (var s in db.stages)
            {
                if (s == null) continue;
                int n = 0;
                foreach (var w in s.waves) n += w.enemies.FindAll(x => x == e).Count;
                if (n == 0) continue;
                any = true;
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(s.id + " " + s.displayName + "  (×" + n + ", enemy level " + s.level + ")");
                if (GUILayout.Button("Play", GUILayout.Width(60))) LabUtil.PlayStage(s);
                EditorGUILayout.EndHorizontal();
            }
            if (!any) EditorGUILayout.LabelField("Not in any stage yet. Add it to a wave in Battle Lab > Stages.", LabUtil.Wrap);
            if (GUILayout.Button("Open Battle Lab", GUILayout.Width(160))) BattleLab.Open();
        }

        static string SpecialText(EnemyData e, BattleConfig cfg)
        {
            int p = Mathf.RoundToInt(cfg.bossSpecialPower * 100);
            if (e.bossHero == null) return "Hits every hero for " + p + "% ATK.";
            switch (e.bossHero.ultimate.type)
            {
                case UltimateType.Execute: return "One crushing blow on the weakest hero for " + Mathf.RoundToInt(p * 2.4f) + "% ATK.";
                case UltimateType.Frenzy: return "Four wild hits on random heroes for " + Mathf.RoundToInt(p * 0.6f) + "% ATK each.";
                case UltimateType.Eclipse: return "Hits every hero for " + Mathf.RoundToInt(p * 0.8f) + "% ATK and lowers their DEF.";
                case UltimateType.Sanctuary: return "Heals itself 12%, shields 10%, and hits every hero for " + Mathf.RoundToInt(p * 0.5f) + "% ATK.";
                case UltimateType.Bulwark: return "Shields itself for 20% max HP and hits every hero for " + Mathf.RoundToInt(p * 0.6f) + "% ATK.";
            }
            return "Hits every hero for " + p + "% ATK.";
        }

        void ScalingGUI()
        {
            var cfg = db.battle;
            EditorGUILayout.HelpBox("HP of every monster and boss at different enemy levels. Stage levels set the enemy level; the per-level numbers are in Battle Lab > Rules > Enemies.", MessageType.None);
            int[] levels = { 1, 5, 10, 15, 20, 30 };
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var head = EditorGUILayout.GetControlRect(false, 20);
            GUI.Label(new Rect(head.x, head.y, 240, 20), "Monster", EditorStyles.boldLabel);
            GUI.Label(new Rect(head.x + 240, head.y, 60, 20), "Tier", EditorStyles.boldLabel);
            for (int i = 0; i < levels.Length; i++) GUI.Label(new Rect(head.x + 300 + i * 90, head.y, 90, 20), "Lv " + levels[i], EditorStyles.boldLabel);
            GUI.Label(new Rect(head.x + 300 + levels.Length * 90, head.y, 200, 20), "ATK ×  ·  DEF ×  ·  SPD", EditorStyles.boldLabel);
            var all = new List<EnemyData>(Filtered(false));
            all.AddRange(Filtered(true));
            float maxHp = 1;
            foreach (var e in all) maxHp = Mathf.Max(maxHp, e.hpMultiplier * (cfg.enemyHpBase + 30 * cfg.enemyHpPerLevel));
            foreach (var e in all)
            {
                var r = EditorGUILayout.GetControlRect(false, 24);
                if (e == selected) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.25f));
                EditorGUI.DrawRect(new Rect(r.x, r.y + 4, 14, 14), ElementInfo.Color(e.element));
                GUI.Label(new Rect(r.x + 20, r.y + 2, 220, 20), e.displayName + (e.isBoss ? " (boss)" : ""));
                GUI.Label(new Rect(r.x + 240, r.y + 2, 60, 20), e.tier.ToString());
                for (int i = 0; i < levels.Length; i++)
                {
                    float hp = e.hpMultiplier * (cfg.enemyHpBase + levels[i] * cfg.enemyHpPerLevel);
                    LabUtil.Bar(new Rect(r.x + 300 + i * 90, r.y + 18, 80, 4), hp / maxHp, new Color(1f, 0.43f, 0.38f));
                    GUI.Label(new Rect(r.x + 300 + i * 90, r.y, 90, 18), Mathf.RoundToInt(hp).ToString("N0"), EditorStyles.miniLabel);
                }
                GUI.Label(new Rect(r.x + 300 + levels.Length * 90, r.y + 2, 220, 20), e.atkMultiplier.ToString("0.##") + "  ·  " + e.defMultiplier.ToString("0.##") + "  ·  " + e.speed);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { selected = e; tab = e.isBoss ? 1 : 0; Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
