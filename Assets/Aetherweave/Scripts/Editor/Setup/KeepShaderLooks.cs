using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Before every build: the sample materials that make Unity keep URP Lit's cut-out leaves and glows must still ask for
    /// them. Without that the build leaves them out: plants become black squares and windows go dark, on the phone only
    /// (Kyle, 27 Dec). AW_LitEmit had lost its keyword that way.
    /// </summary>
    class KeepShaderLooks : IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return 0; } }

        public void OnPreprocessBuild(BuildReport report)
        {
            Keep("AW_LitCut", "_ALPHATEST_ON");
            Keep("AW_LitEmit", "_EMISSION");
            Keep("AW_LitBump", "_NORMALMAP");
        }

        static void Keep(string name, string keyword)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Aetherweave/Resources/Render/" + name + ".mat");
            if (m == null) { Debug.LogWarning("Aetherweave: " + name + ".mat is missing. Run Aetherweave > Graphics > Switch to URP again, or parts of the 3D scenes will look wrong on the phone."); return; }
            if (m.IsKeywordEnabled(keyword)) return;
            m.EnableKeyword(keyword);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
        }
    }
}
