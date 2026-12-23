// Compile-only stubs for the rendering API used by RenderKit and GraphicsSetup (built-in and, with AW_URP, URP).
using System;
using System.Collections.Generic;
namespace UnityEngine { public enum MaterialGlobalIlluminationFlags{None=0,RealtimeEmissive=1,RealtimeIndirectEmission=1,BakedEmissive=2,EmissiveIsBlack=4}
public enum CubemapFace{Unknown=-1,PositiveX,NegativeX,PositiveY,NegativeY,PositiveZ,NegativeZ}
public class Cubemap:Texture{ public Cubemap(int w,TextureFormat f,bool mip){} public void SetPixels(Color[] c,CubemapFace f){} public void Apply(bool m){} } }
namespace UnityEngine.Rendering {
public enum AmbientMode{Skybox=0,Trilight=1,Flat=3,Custom=4}
public enum DefaultReflectionMode{Skybox,Custom}
public struct SphericalHarmonicsL2{ public void AddAmbientLight(Color c){} public void AddDirectionalLight(Vector3 d,Color c,float i){} }
public class RenderPipelineAsset:ScriptableObject{}
public static class GraphicsSettings{ public static RenderPipelineAsset currentRenderPipeline, defaultRenderPipeline; }
public class RenderPipeline{ public static bool SupportsRenderRequest<T>(Camera c,T d){return true;} public static void SubmitRenderRequest<T>(Camera c,T d){} }
#if AW_URP
public class VolumeParameter<T>{ public T value; public void Override(T x){} }
public class VolumeComponent:ScriptableObject{}
public class VolumeProfile:ScriptableObject{ public T Add<T>(bool o) where T:VolumeComponent{return null;} }
public class Volume:MonoBehaviour{ public bool isGlobal; public float priority, weight; public VolumeProfile sharedProfile; }
#endif
}
#if AW_URP
namespace UnityEngine.Rendering.Universal {
public enum SoftShadowQuality{UsePipelineSettings,Low,Medium,High}
public enum ShadowQuality{Disabled,HardShadows,SoftShadows} public enum ShadowResolution{_256=256}
public enum AntialiasingMode{None,FastApproximateAntialiasing,SubpixelMorphologicalAntiAliasing,TemporalAntiAliasing}
public enum AntialiasingQuality{Low,Medium,High}
public enum CameraOverrideOption{Off,On,UsePipelineSettings}
public enum TonemappingMode{None,Neutral,ACES}
public class UniversalAdditionalLightData:MonoBehaviour{ public SoftShadowQuality softShadowQuality; }
public class UniversalAdditionalCameraData:MonoBehaviour{ public bool renderPostProcessing, renderShadows; public AntialiasingMode antialiasing; public AntialiasingQuality antialiasingQuality; public CameraOverrideOption requiresDepthOption, requiresColorOption; }
public class ScriptableRendererFeature:ScriptableObject{ public void SetActive(bool a){} }
public class ScriptableRendererData:ScriptableObject{ public List<ScriptableRendererFeature> rendererFeatures; }
public class PostProcessData:ScriptableObject{}
public class UniversalRendererData:ScriptableRendererData{ public PostProcessData postProcessData; }
public class UniversalRenderPipelineAsset:RenderPipelineAsset{ public float shadowDistance; public int shadowCascadeCount; public static UniversalRenderPipelineAsset Create(ScriptableRendererData d){return null;} }
public class UniversalRenderPipeline{ public class SingleCameraRequest{ public RenderTexture destination; } }
public class Tonemapping:VolumeComponent{ public VolumeParameter<TonemappingMode> mode; }
public class ColorAdjustments:VolumeComponent{ public VolumeParameter<float> postExposure, contrast, saturation; public VolumeParameter<Color> colorFilter; }
public class WhiteBalance:VolumeComponent{ public VolumeParameter<float> temperature, tint; }
public class SplitToning:VolumeComponent{ public VolumeParameter<Color> shadows, highlights; public VolumeParameter<float> balance; }
public class Bloom:VolumeComponent{ public VolumeParameter<float> intensity, threshold, scatter; public VolumeParameter<bool> highQualityFiltering; }
public class Vignette:VolumeComponent{ public VolumeParameter<float> intensity, smoothness; }
public enum DepthOfFieldMode{Off,Gaussian,Bokeh}
public class DepthOfField:VolumeComponent{ public VolumeParameter<DepthOfFieldMode> mode; public VolumeParameter<float> gaussianStart, gaussianEnd, gaussianMaxRadius, focusDistance, aperture, focalLength; public VolumeParameter<bool> highQualitySampling; }
}
#endif
namespace UnityEditor { public enum ImportAssetOptions{Default=0,ForceUpdate=1,ForceSynchronousImport=8,ImportRecursive=256} }
namespace UnityEditor.PackageManager {
public enum StatusCode{InProgress,Success,Failure}
public class Error{ public string message; }
public class PackageInfo{ public string version; public static PackageInfo FindForPackageName(string n){return null;} }
}
namespace UnityEditor.PackageManager.Requests { public class AddRequest{ public bool IsCompleted; public UnityEditor.PackageManager.StatusCode Status; public UnityEditor.PackageManager.Error Error; public UnityEditor.PackageManager.PackageInfo Result; } }
namespace UnityEditor.PackageManager { public static class Client{ public static UnityEditor.PackageManager.Requests.AddRequest Add(string id){return null;} } }
