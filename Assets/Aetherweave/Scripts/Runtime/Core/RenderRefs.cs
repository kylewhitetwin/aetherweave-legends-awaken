using UnityEngine;

namespace Aetherweave
{
    /// <summary>Assets the URP pipeline needs at runtime, made by Aetherweave > Graphics > Switch to URP and kept in
    /// Resources/Render/RenderRefs. The template materials make sure the build includes URP Lit (with and without a
    /// normal map or emission) and the water shader; the 3D screens copy them instead of looking shaders up by name.
    /// ssao is the renderer's Screen Space Ambient Occlusion feature (typed loosely so this compiles without URP).</summary>
    public class RenderRefs : ScriptableObject
    {
        public Material lit;
        public Material litBump;
        public Material litEmit;
        public Material water;
        public Material reflect;
        public ScriptableObject ssao;
    }
}
