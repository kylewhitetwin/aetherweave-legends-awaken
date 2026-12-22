// Compile stubs for the third-person mode: models, animation and playables (signatures as in Unity 6).
using System;
namespace UnityEngine
{
    public class SkinnedMeshRenderer : Renderer { public bool updateWhenOffscreen; public Mesh sharedMesh; public Transform rootBone; }
    public class Avatar : Object { public bool isHuman, isValid; }
    public enum AnimatorCullingMode { AlwaysAnimate, CullUpdateTransforms, CullCompletely }
}
namespace UnityEngine.Playables
{
    public interface IPlayable {}
    public interface IPlayableOutput {}
    public enum DirectorUpdateMode { DSPClock, GameTime, UnscaledGameTime, Manual }
    public struct PlayableGraph
    {
        public static PlayableGraph Create(string name) { return new PlayableGraph(); }
        public void SetTimeUpdateMode(DirectorUpdateMode m) {}
        public void Play() {}
        public void Destroy() {}
        public bool IsValid() { return false; }
        public bool Connect<U, V>(U source, int sourceOutputPort, V destination, int destinationInputPort) where U : struct, IPlayable where V : struct, IPlayable { return true; }
    }
    public static class PlayableExtensions
    {
        public static void SetTime<U>(this U playable, double value) where U : struct, IPlayable {}
        public static void SetSpeed<U>(this U playable, double value) where U : struct, IPlayable {}
        public static void SetInputWeight<U>(this U playable, int inputIndex, float weight) where U : struct, IPlayable {}
    }
    public static class PlayableOutputExtensions
    {
        public static void SetSourcePlayable<U, V>(this U output, V value) where U : struct, IPlayableOutput where V : struct, IPlayable {}
    }
}
namespace UnityEngine.Animations
{
    using UnityEngine.Playables;
    public struct AnimationMixerPlayable : IPlayable { public static AnimationMixerPlayable Create(PlayableGraph graph, int inputCount = 0) { return new AnimationMixerPlayable(); } }
    public struct AnimationClipPlayable : IPlayable { public static AnimationClipPlayable Create(PlayableGraph graph, AnimationClip clip) { return new AnimationClipPlayable(); } public void SetApplyFootIK(bool v) {} }
    public struct AnimationPlayableOutput : IPlayableOutput { public static AnimationPlayableOutput Create(PlayableGraph graph, string name, Animator target) { return new AnimationPlayableOutput(); } }
}
