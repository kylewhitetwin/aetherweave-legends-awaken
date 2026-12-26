using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Test Mode only (owner, 25 Dec: "I can't see any of it because I can't get past chapter 1"): a preview of the
    /// whole Act 1 map. Stand-in stones for Chapters II to X are added after the real stages (ids only, tagged city,
    /// road, sea or home from the approved blueprint), every chapter is inked in, and every stone is open, so Tezca can
    /// walk the roads, sail the voyages and stop at the islets and port towns. Nothing is saved: no reveal runs, the
    /// seen-chapters record is untouched, and tapping a stand-in stone only moves Tezca (no stage card).
    /// The private final chapter is not in the preview.
    /// </summary>
    public partial class CampaignMapScreen
    {
        [AutoStaticsCleanup] static bool previewAll;
        [AutoStaticsCleanup] static List<StageData> previewStages;

        /// <summary>The stages the war room lays out: the real ones, plus the stand-ins while previewing.</summary>
        static List<StageData> MapStages
        {
            get
            {
                if (!previewAll) return Game.DB.stages;
                if (previewStages == null) previewStages = BuildPreviewStages();
                return previewStages;
            }
        }

        static bool IsPreviewStone(int index) { return previewAll && index >= Game.DB.stages.Count; }
        static bool StoneOpen(int index) { return IsPreviewStone(index) || Game.IsStageOpen(index); }

        // per chapter (II to X), from the approved blueprint: [count, then a place per stage]; b marks a boss
        static readonly string[][] PreviewPlan =
        {
            new[] { "home", "road", "road", "road", "road", "road", "road", "road", "road", "road", "city", "city", "city", "city", "road", "road" },                                   // II  The Jungle Road
            new[] { "city", "city", "city", "city", "city", "city", "city", "city:b", "city", "city", "city", "city", "city", "city", "home", "home", "home" },                              // III Tetzcatlan
            new[] { "road", "road", "road", "city", "city", "city", "city", "city", "city", "city", "city", "city", "city", "city", "city", "city:b", "city:b", "city", "city:b", "city", "city:b", "home" },   // IV Tlaxcatlan
            new[] { "home", "home", "sea", "sea", "sea", "city", "city", "city", "city", "city", "city", "city", "city", "city", "city", "city:b", "city", "home" },                            // V   Ek'chan
            new[] { "home", "road", "road", "city", "city", "city", "city", "city", "city", "city", "city", "city", "city", "city:b", "city", "city", "city:b", "city" },                      // VI  Chalchapan
            new[] { "city", "road", "road", "road", "city", "city", "city", "city", "city", "city", "city", "city:b", "city", "city", "city:b", "home", "home" },                             // VII The Olmec Ruins
            new[] { "home", "road", "road", "road", "road", "city", "city", "city", "city", "city", "city", "city", "city", "city:b", "city", "city", "city", "city:b", "city" },             // VIII Intipacha
            new[] { "road", "road", "road", "road", "road", "city", "city", "city", "city", "city", "city", "city", "city:b", "city", "city", "home" },                                      // IX  Paranatuba
            new[] { "home", "road", "road", "road", "city", "city", "city", "city", "city", "city", "city:b", "city:b", "city", "city", "city", "city" },                                     // X   Ehecatepec
        };

        static List<StageData> BuildPreviewStages()
        {
            var list = new List<StageData>(Game.DB.stages);
            for (int c = 0; c < PreviewPlan.Length; c++)
            {
                int ch = c + 1;
                if (Game.DB.stages.Exists(x => x != null && x.chapter == ch)) continue;   // a chapter already built shows its real stones
                var plan = PreviewPlan[c];
                for (int k = 0; k < plan.Length; k++)
                {
                    var s = ScriptableObject.CreateInstance<StageData>();
                    var parts = plan[k].Split(':');
                    s.id = (c + 2) + "-" + (k + 1);
                    s.displayName = "Preview " + s.id;
                    s.chapter = c + 1;
                    s.place = parts[0] == "city" ? "" : parts[0];
                    s.isBoss = parts.Length > 1;
                    list.Add(s);
                }
            }
            return list;
        }

        void TogglePreview()
        {
            previewAll = !previewAll;
            if (previewStages != null) { for (int i = Game.DB.stages.Count; i < previewStages.Count; i++) if (previewStages[i] != null) Object.Destroy(previewStages[i]); }
            previewStages = null;
            parchMask = -1;   // repaint the overview for the chapters now shown
            GameRoot.I.Toast(previewAll ? "Preview: the whole Act 1 map (nothing is saved)" : "Preview off");
            GameRoot.I.Navigate(ScreenId.CampaignMap3D);
        }
    }
}
