using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Makes Resources/Heroes3D/&lt;id&gt;.prefab for every hero model in Models/Heroes (&lt;id&gt;.fbx, named after the hero's id):
    /// the model with the shared HeroBattle animator, SpringBones and HeroAnimator. The 3D battle loads these and shows
    /// the model instead of the hero's card. Run it again after changing a model or the animator.
    /// </summary>
    public static class HeroPrefabBuilder
    {
        public const string PrefabRoot = "Assets/Aetherweave/Resources/Heroes3D";

        [MenuItem("Aetherweave/3D/Build Hero Prefabs", false, 302)]
        public static void Build()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(HeroAnimatorBuilder.ControllerPath);
            if (ctrl == null) ctrl = HeroAnimatorBuilder.Build();
            if (!AssetDatabase.IsValidFolder(PrefabRoot)) AssetDatabase.CreateFolder("Assets/Aetherweave/Resources", "Heroes3D");
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { AetherweaveImporter.HeroModelRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (src == null) continue;
                string id = Path.GetFileNameWithoutExtension(path);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
                go.name = id;
                var anim = go.GetComponent<Animator>();
                if (anim == null) anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                if (go.GetComponent<SpringBones>() == null) go.AddComponent<SpringBones>();
                if (go.GetComponent<HeroAnimator>() == null) go.AddComponent<HeroAnimator>();
                PrefabUtility.SaveAsPrefabAsset(go, PrefabRoot + "/" + id + ".prefab");
                Object.DestroyImmediate(go);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Heroes3D] built " + n + " hero prefab(s) in " + PrefabRoot);
        }
    }
}
