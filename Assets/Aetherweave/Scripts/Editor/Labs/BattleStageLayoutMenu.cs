using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Aetherweave > Labs > Battle Stage Layout: selects (and first makes) Resources/BattleStageLayout.asset, so the
    /// Battle Stage's fighter positions can be edited in the Inspector; changes show at once in Play mode. Used during Play
    /// mode it also opens a Battle Stage fight.</summary>
    public static class BattleStageLayoutMenu
    {
        const string Path = "Assets/Aetherweave/Resources/BattleStageLayout.asset";

        [MenuItem("Aetherweave/Labs/Battle Stage Layout", false, 10)]
        public static void Open()
        {
            var a = AssetDatabase.LoadAssetAtPath<BattleStageLayout>(Path);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<BattleStageLayout>();
                AssetDatabase.CreateAsset(a, Path);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = a;
            EditorGUIUtility.PingObject(a);
            // in Play mode, go straight to a Battle Stage fight so the sliders can be tried at once
            if (EditorApplication.isPlaying && GameRoot.I != null) GameRoot.I.Navigate(ScreenId.BattleStage);
        }
    }
}
