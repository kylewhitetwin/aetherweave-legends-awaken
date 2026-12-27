using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Runs the 3D Lodge's reachability check (LodgeCityAudit.cs) in Play mode: opens the Lodge if it isn't open,
    /// waits for it to build, then checks. The report goes to Builds/LodgeAudit.txt and the Console.</summary>
    public static class LodgeAuditMenu
    {
        static double waitUntil;

        [MenuItem("Aetherweave/Labs/Check Lodge Reachability")]
        public static void Run()
        {
            if (!Hearth.Lodge3DEnabled)
            {
                EditorUtility.DisplayDialog("Lodge reachability", "The 3D lodge city is switched off (Hearth.Lodge3DEnabled in Core/Hearth.cs).", "OK");
                return;
            }
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Lodge reachability", "Press Play first (any screen), then choose this again. It opens the Lodge by itself.", "OK");
                return;
            }
            if (LodgeCityScreen.OpenNow == null && GameRoot.I != null) GameRoot.I.Navigate(ScreenId.Lodge3D);
            waitUntil = EditorApplication.timeSinceStartup + 120.0; nextTry = EditorApplication.timeSinceStartup + 4.0;
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        static double readyAt = -1, nextTry;

        static void Poll()
        {
            if (!Application.isPlaying || EditorApplication.timeSinceStartup > waitUntil)
            {
                EditorApplication.update -= Poll; readyAt = -1;
                if (Application.isPlaying) EditorUtility.DisplayDialog("Lodge reachability", "The Lodge didn't open (is it unlocked in this save?).", "OK");
                return;
            }
            if (LodgeCityScreen.OpenNow == null)
            {
                readyAt = -1;
                // still on the title or a loading card: ask again every few seconds (a Navigate during a loading card is ignored)
                if (EditorApplication.timeSinceStartup > nextTry && GameRoot.I != null) { nextTry = EditorApplication.timeSinceStartup + 4.0; GameRoot.I.Navigate(ScreenId.Lodge3D); }
                return;
            }
            if (readyAt < 0) { readyAt = EditorApplication.timeSinceStartup + 2.0; return; }   // let it settle
            if (EditorApplication.timeSinceStartup < readyAt) return;
            EditorApplication.update -= Poll; readyAt = -1;
            EditorUtility.DisplayProgressBar("Lodge reachability", "Mapping the city (this takes a little while)...", 0.5f);
            string head;
            try { head = LodgeCityScreen.OpenNow.RunReachAudit(); }
            finally { EditorUtility.ClearProgressBar(); }
            EditorUtility.DisplayDialog("Lodge reachability", head + "\n\nThe full report is in Builds/LodgeAudit.txt.", "OK");
        }
    }
}
