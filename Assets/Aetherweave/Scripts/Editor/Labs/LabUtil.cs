using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Shared helpers for the lab windows.</summary>
    public static class LabUtil
    {
        public const string DbPath = "Assets/Aetherweave/Resources/GameDatabase.asset";
        public const string DataRoot = "Assets/Aetherweave/Data";

        public static GameDatabase DB()
        {
            return AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath);
        }

        public static bool RequireDB(out GameDatabase db)
        {
            db = DB();
            if (db != null) return true;
            EditorGUILayout.HelpBox("No Game Database yet. Generate the default content first.", MessageType.Warning);
            if (GUILayout.Button("Generate Default Content", GUILayout.Height(30))) ContentGenerator.Generate(true);
            return false;
        }

        public static T CreateAsset<T>(string folder, string name) where T : ScriptableObject
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
            }
            var a = ScriptableObject.CreateInstance<T>();
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + name + ".asset");
            AssetDatabase.CreateAsset(a, path);
            AssetDatabase.SaveAssets();
            return a;
        }

        public static T Duplicate<T>(T source) where T : ScriptableObject
        {
            string src = AssetDatabase.GetAssetPath(source);
            string dst = AssetDatabase.GenerateUniqueAssetPath(src);
            AssetDatabase.CopyAsset(src, dst);
            return AssetDatabase.LoadAssetAtPath<T>(dst);
        }

        public static void Dirty(Object o)
        {
            if (o != null) EditorUtility.SetDirty(o);
        }

        public static void Header(string title)
        {
            GUILayout.Space(6);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        [NoAutoStaticsCleanup] static GUIStyle wrap;
        public static GUIStyle Wrap
        {
            get
            {
                if (wrap == null) { wrap = new GUIStyle(EditorStyles.label); wrap.wordWrap = true; wrap.richText = true; }
                return wrap;
            }
        }

        /// <summary>Draws a sprite into a rect, keeping its aspect.</summary>
        public static void DrawSprite(Rect r, Sprite s, Color tint)
        {
            if (s == null || s.texture == null) { EditorGUI.DrawRect(r, new Color(0.15f, 0.12f, 0.2f)); return; }
            var tr = s.textureRect;
            var uv = new Rect(tr.x / s.texture.width, tr.y / s.texture.height, tr.width / s.texture.width, tr.height / s.texture.height);
            float aspect = tr.width / tr.height;
            Rect dst = r;
            if (r.width / r.height > aspect) { float w = r.height * aspect; dst = new Rect(r.x + (r.width - w) / 2, r.y, w, r.height); }
            else { float h = r.width / aspect; dst = new Rect(r.x, r.y + (r.height - h) / 2, r.width, h); }
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(dst, s.texture, uv);
            GUI.color = old;
        }

        public static void Preview(Sprite s, float size, Color tint)
        {
            var r = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            DrawSprite(r, s, tint);
        }

        public static string[] Names<T>(List<T> list, System.Func<T, string> name)
        {
            var arr = new string[list.Count];
            for (int i = 0; i < list.Count; i++) arr[i] = list[i] != null ? name(list[i]) : "(missing)";
            return arr;
        }

        public static void PlayStory(StoryScene s)
        {
            if (s == null) return;
            PlayerPrefs.SetString(GameRoot.PreviewStoryKey, s.id);
            PlayerPrefs.Save();
            EnterPlay();
        }

        public static void PlayStage(StageData s)
        {
            if (s == null) return;
            PlayerPrefs.SetString(GameRoot.PreviewStageKey, s.id);
            PlayerPrefs.Save();
            EnterPlay();
        }

        public static void PlayMission(EventData e, EventMission m)
        {
            if (e == null || m == null) return;
            PlayerPrefs.SetString(GameRoot.PreviewMissionKey, e.id + "|" + m.id);
            PlayerPrefs.Save();
            EnterPlay();
        }

        public static void PlayTowerFloor(TowerData t, int floor)
        {
            if (t == null) return;
            PlayerPrefs.SetString(GameRoot.PreviewTowerKey, t.id + "|" + floor);
            PlayerPrefs.Save();
            EnterPlay();
        }

        /// <summary>Battle Map Lab: Play opens the 3D prototype on this map.</summary>
        public static void PlayBattleMap(string mapId, bool boss)
        {
            if (string.IsNullOrEmpty(mapId)) return;
            PlayerPrefs.SetString(GameRoot.PreviewMapKey, mapId + "|" + (boss ? "1" : "0"));
            PlayerPrefs.Save();
            EnterPlay();
        }

        /// <summary>Battle Sprite Test: Play opens the test screen on this sprite set (a folder under Resources/BattleSprites).</summary>
        public static void PlaySpriteSet(string setId)
        {
            if (string.IsNullOrEmpty(setId)) return;
            PlayerPrefs.SetString(GameRoot.PreviewSpriteKey, setId);
            PlayerPrefs.Save();
            EnterPlay();
        }

        public static void EnterPlay()
        {
            AssetDatabase.SaveAssets();
            if (!EditorApplication.isPlaying) ContentGenerator.OpenScene();
            EditorApplication.isPlaying = true;
        }

        public static bool SearchMatch(string search, params string[] fields)
        {
            if (string.IsNullOrEmpty(search)) return true;
            foreach (var f in fields) if (!string.IsNullOrEmpty(f) && f.ToLowerInvariant().Contains(search.ToLowerInvariant())) return true;
            return false;
        }

        public static void Bar(Rect r, float value, Color c)
        {
            EditorGUI.DrawRect(r, new Color(0, 0, 0, 0.25f));
            EditorGUI.DrawRect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), c);
        }
    }
}
