using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Battle Sprite Test lab: lists the sprite sets in Resources/BattleSprites (one folder each, with a set.json) and
    /// plays one in the test screen: a small temple courtyard, the hero against a dummy, a button per animation and
    /// slow motion. A new set (another hero, or new art for the same one) is just a new folder.
    /// </summary>
    public class SpriteTestLab : EditorWindow
    {
        const string Root = "Assets/Aetherweave/Resources/" + SpriteTestScreen.Folder;
        Vector2 scroll;

        [MenuItem("Aetherweave/Labs/Battle Sprite Test", false, 9)]
        public static void Open() { GetWindow<SpriteTestLab>("Battle Sprite Test").minSize = new Vector2(420, 260); }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Battle Sprite Test", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Each folder under Resources/" + SpriteTestScreen.Folder + " with a set.json is a sprite set. Play opens it in the test screen (battle logic and cards are untouched).", MessageType.Info);
            if (!Directory.Exists(Root)) { EditorGUILayout.LabelField("No sets yet: " + Root + " doesn't exist."); return; }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var dirs = new List<string>(Directory.GetDirectories(Root));
            if (Directory.Exists(AetherweaveImporter.PrivateSpriteRoot)) dirs.AddRange(Directory.GetDirectories(AetherweaveImporter.PrivateSpriteRoot));   // PC-only sets
            foreach (var dir in dirs)
            {
                string id = Path.GetFileName(dir);
                string json = Path.Combine(dir, "set.json");
                if (!File.Exists(json)) continue;
                string name = id, kind = "poses";
                try { var s = JsonUtility.FromJson<SpriteSetJson>(File.ReadAllText(json)); if (!string.IsNullOrEmpty(s.name)) name = s.name; if (!string.IsNullOrEmpty(s.kind)) kind = s.kind; }
                catch { name = id + " (set.json can't be read)"; }
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(name + "   [" + kind + "]", GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Play", GUILayout.Width(90))) LabUtil.PlaySpriteSet(id);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
