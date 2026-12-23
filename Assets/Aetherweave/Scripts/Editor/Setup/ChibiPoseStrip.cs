using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Battle sprites go from 16 poses to 10 (owner, 23 Dec: "it greatly increases app size and makes the creating
    /// pipeline much longer"). Heroes keep idle, windup, strike, hurt, skill, ultimate, downed, victory, guard and entrance.
    /// The six cut poses fall back in the game (ChibiActor.Step): skill_windup is skipped, idle_low plays idle, stunned
    /// plays hurt, dodge plays windup, cheer plays victory, recover plays idle. This menu deletes their pictures from every
    /// set on this computer, public and private, so they stop going into the APK. Safe to run again.
    /// </summary>
    public static class ChibiPoseStrip
    {
        public static readonly string[] Dropped = { "skill_windup", "idle_low", "stunned", "dodge", "cheer", "recover" };
        static readonly string[] Roots = { "Assets/Aetherweave/Resources/BattleSprites", "Assets/Aetherweave/Private/Resources/BattleSprites" };

        [MenuItem("Aetherweave/Android/Strip Battle Sprites to 10 Poses")]
        public static void Strip()
        {
            var doomed = new List<string>();
            foreach (var root in Roots)
            {
                if (!AssetDatabase.IsValidFolder(root)) continue;
                foreach (var dir in AssetDatabase.GetSubFolders(root))
                    foreach (var pose in Dropped)
                    {
                        string p = dir + "/" + pose + ".png";
                        if (File.Exists(p)) doomed.Add(p);
                    }
            }
            if (doomed.Count == 0) { EditorUtility.DisplayDialog("Battle sprites", "Every set already has 10 poses or fewer.", "OK"); return; }
            if (!EditorUtility.DisplayDialog("Battle sprites",
                "Delete " + doomed.Count + " pose pictures (skill wind-up, wounded, stunned, dodge, cheer, recover) from every battle sprite set, public and private?\n\n" +
                "The game falls back to the other poses. The pictures are deleted from this computer.", "Delete", "Cancel")) return;
            int n = 0;
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var p in doomed) if (AssetDatabase.DeleteAsset(p)) n++;
            }
            finally { AssetDatabase.StopAssetEditing(); AssetDatabase.Refresh(); }
            Debug.Log("Aetherweave: deleted " + n + " battle sprite pose pictures (sets are 10 poses now).");
            EditorUtility.DisplayDialog("Battle sprites", "Deleted " + n + " pose pictures. Sets are 10 poses now.", "OK");
        }
    }
}
