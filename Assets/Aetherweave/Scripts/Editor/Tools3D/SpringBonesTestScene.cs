using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Builds a throwaway scene with Tezca, SpringBones, his battle animations (HeroAnimator) and the demo driver. Press Play to watch.</summary>
    public static class SpringBonesTestScene
    {
        const string ModelPath = "Assets/Aetherweave/Models/Heroes/tezca.fbx";
        const string ScenePath = "Assets/Aetherweave/Scenes/Test_SpringBones.unity";

        [MenuItem("Aetherweave/3D/Spring Bones Test (Tezca)", false, 300)]
        public static void Make()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (src == null) { EditorUtility.DisplayDialog("Spring Bones Test", "No model at " + ModelPath, "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            go.name = "Tezca";
            go.transform.position = Vector3.zero;
            go.AddComponent<SpringBones>();
            // battle animations, if the clips are in: the demo then cycles idle, attack, hit, victory and KO
            var ctrl = HeroAnimatorBuilder.Build();
            var anim = go.GetComponent<Animator>();
            if (anim != null && ctrl != null && ctrl.layers[0].stateMachine.defaultState != null && ctrl.layers[0].stateMachine.defaultState.motion != null)
            {
                anim.runtimeAnimatorController = ctrl;
                go.AddComponent<HeroAnimator>();
            }
            go.AddComponent<SpringBonesDemo>();

            // which way he faces: away from his tail
            Vector3 fwd = Vector3.forward;
            Transform hips = null, tip = null;
            foreach (var b in go.GetComponentsInChildren<Transform>(true))
            {
                if (b.name.EndsWith("Hips")) hips = b;
                if (b.name == "tail_end") tip = b;
            }
            if (hips != null && tip != null)
            {
                var d = hips.position - tip.position; d.y = 0f;
                if (d.sqrMagnitude > 1e-6f) fwd = d.normalized;
            }
            float h = SpringBonesDemo.ModelHeight(go);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = Vector3.one * h * 0.6f;

            // three-quarter view from the front-right, far enough to see a full dash
            var cam = Camera.main;
            if (cam != null)
            {
                var right = Vector3.Cross(Vector3.up, fwd).normalized;
                var target = Vector3.up * h * 0.5f;
                cam.transform.position = target + (fwd * 0.8f + right * 0.6f).normalized * h * 1.7f + Vector3.up * h * 0.1f;
                cam.transform.LookAt(target);
            }
            Selection.activeGameObject = go;
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[SpringBones] Test scene saved to " + ScenePath + ". Press Play to watch the tail and cape.");
        }
    }
}
