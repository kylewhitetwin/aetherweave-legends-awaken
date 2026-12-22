using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Builds Models/Animations/HeroBattle.controller, the shared Humanoid battle animator: one state per HeroAction,
    /// each playing a Mixamo clip from Models/Animations. Attack, Hit and Victory hand back to Idle; KO holds.
    /// Swap a clip by dropping a new FBX in the folder and changing Clips below.
    /// </summary>
    public static class HeroAnimatorBuilder
    {
        public const string ControllerPath = AetherweaveImporter.AnimRoot + "/HeroBattle.controller";

        // state (HeroAction name) -> clip file in Models/Animations
        static readonly string[,] Clips =
        {
            { "Idle", "Happy Idle" },
            { "Attack", "Hook Punch" },
            { "Hit", "Hit Reaction" },
            { "KO", "Dying" },
            { "Victory", "Victory" },
        };

        [MenuItem("Aetherweave/3D/Build Hero Battle Animator", false, 301)]
        public static void BuildMenu() { Build(); }

        public static AnimatorController Build()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null) AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ctrl.layers[0].stateMachine;
            AnimatorState idle = null;
            var states = new AnimatorState[Clips.GetLength(0)];
            for (int i = 0; i < Clips.GetLength(0); i++)
            {
                var st = sm.AddState(Clips[i, 0]);
                var clip = LoadClip(Clips[i, 1]);
                if (clip == null) Debug.LogWarning("[HeroAnimator] missing clip " + Clips[i, 1] + ".fbx in " + AetherweaveImporter.AnimRoot);
                st.motion = clip;
                states[i] = st;
                if (Clips[i, 0] == "Idle") { idle = st; sm.defaultState = st; }
            }
            for (int i = 0; i < states.Length; i++)
            {
                string n = Clips[i, 0];
                if (n == "Idle" || n == "KO" || idle == null) continue;
                var t = states[i].AddTransition(idle);
                t.hasExitTime = true;
                t.exitTime = n == "Victory" ? 0.95f : 0.9f;
                t.hasFixedDuration = true;
                t.duration = 0.25f;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[HeroAnimator] built " + ControllerPath);
            return ctrl;
        }

        static AnimationClip LoadClip(string file)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AetherweaveImporter.AnimRoot + "/" + file + ".fbx"))
            {
                var c = o as AnimationClip;
                if (c != null && !c.name.StartsWith("__preview__")) return c;
            }
            return null;
        }
    }
}
