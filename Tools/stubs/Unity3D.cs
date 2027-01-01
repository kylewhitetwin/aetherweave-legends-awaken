// Compile-only stubs for the 3D API used by the Battle Simulation Prototype. Signatures follow Unity 6.
using System;
using System.Collections.Generic;
namespace UnityEngine.Rendering { public enum IndexFormat { UInt16, UInt32 } public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly } }
namespace UnityEngine {
public class Material:Object{ public void SetOverrideTag(string a,string b){}  public Shader shader; public void SetVector(string n,Vector4 v){} public bool IsKeywordEnabled(string k){return false;} public void EnableKeyword(string k){} public MaterialGlobalIlluminationFlags globalIlluminationFlags;  public Material(Shader s){} public Material(Material m){} public Color color; public Texture mainTexture; public int renderQueue; public Vector2 mainTextureScale, mainTextureOffset; public void SetFloat(string n,float v){} public void SetColor(string n,Color c){} public void SetTexture(string n,Texture t){} public bool HasProperty(string n){return false;} public float GetFloat(string n){return 0f;} public Color GetColor(string n){return new Color();} }
public class Shader:Object{ public static void SetGlobalTexture(string n,Texture t){}  public static Shader Find(string n){return null;} public bool isSupported; }
public class Mesh:Object{ public void SetUVs(int c,List<Vector3> v){} public void SetUVs(int c,List<Vector4> v){} public void SetColors(List<Color32> v){} public void UploadMeshData(bool b){} public void MarkDynamic(){} public void Clear(){} public Bounds bounds; public int subMeshCount; public int[] GetTriangles(int s){return null;}  public Vector3[] vertices,normals; public Vector2[] uv; public int[] triangles; public Color[] colors;  public Rendering.IndexFormat indexFormat; public void SetVertices(List<Vector3> v){} public void SetNormals(List<Vector3> v){} public void SetUVs(int c,List<Vector2> v){} public void SetColors(List<Color> v){} public void SetTriangles(List<int> t,int s){} public void RecalculateBounds(){} }
public class MeshFilter:Component{ public Mesh sharedMesh, mesh; }
public class Renderer:Component{ public bool receiveShadows;  public Bounds bounds; public Material material, sharedMaterial; public Material[] sharedMaterials, materials; public bool enabled; public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode; public void GetPropertyBlock(MaterialPropertyBlock b){} public void SetPropertyBlock(MaterialPropertyBlock b){} }
public class MaterialPropertyBlock{ public void SetColor(string n,Color c){} public void SetFloat(string n,float f){} public void Clear(){} }
public class MeshRenderer:Renderer{}
public enum LightType{Spot,Directional,Point}
public enum LightShadows{None,Hard,Soft} public enum ShadowQuality{Disable,HardOnly,All} public enum ShadowResolution{Low,Medium,High,VeryHigh} public class Light:Behaviour{ public LightType type; public Color color; public float intensity; public float range = 10f; public LightShadows shadows; public float shadowStrength = 1f; public float shadowBias, shadowNormalBias; }
public enum FogMode{Linear=1,Exponential,ExponentialSquared}
public static class RenderSettings{ public static UnityEngine.Rendering.AmbientMode ambientMode; public static Color ambientSkyColor, ambientEquatorColor, ambientGroundColor; public static UnityEngine.Rendering.SphericalHarmonicsL2 ambientProbe; public static UnityEngine.Rendering.DefaultReflectionMode defaultReflectionMode; public static Texture customReflectionTexture; public static float reflectionIntensity;  public static Color ambientLight, fogColor; public static bool fog; public static FogMode fogMode; public static float fogStartDistance, fogEndDistance; }
public struct Ray{ public Vector3 origin, direction; }
public struct RaycastHit{ public Collider collider; public Vector3 point, normal; public float distance; }
public class Collider:Component{ public bool enabled; }
public class BoxCollider:Collider{ public Vector3 center, size; }
public enum QueryTriggerInteraction{UseGlobal,Ignore,Collide}
public static class Physics{ public static bool Raycast(Ray r,out RaycastHit h,float d){h=new RaycastHit();return false;} public static bool Raycast(Vector3 o,Vector3 d,out RaycastHit h,float m){h=new RaycastHit();return false;} public static bool Raycast(Vector3 o,Vector3 d,float m){return false;} public static bool Raycast(Vector3 o,Vector3 d,out RaycastHit h,float m,int l,QueryTriggerInteraction q){h=new RaycastHit();return false;} public static bool Linecast(Vector3 a,Vector3 b,out RaycastHit h,int l,QueryTriggerInteraction q){h=new RaycastHit();return false;} public static bool CheckCapsule(Vector3 a,Vector3 b,float r,int l,QueryTriggerInteraction q){return false;} public static void SyncTransforms(){} public static bool CapsuleCast(Vector3 a,Vector3 b,float r,Vector3 d,out RaycastHit h,float m,int l,QueryTriggerInteraction q){h=new RaycastHit();return false;} public static int OverlapCapsuleNonAlloc(Vector3 a,Vector3 b,float r,Collider[] res,int l,QueryTriggerInteraction q){return 0;} public static bool Linecast(Vector3 a,Vector3 b,int l,QueryTriggerInteraction q){return false;} public static int RaycastNonAlloc(Vector3 o,Vector3 d,RaycastHit[] r,float m,int l,QueryTriggerInteraction q){return 0;} }
public class CapsuleCollider:Collider{ public Vector3 center; public float radius, height; public int direction; }
public class MeshCollider:Collider{ public Mesh sharedMesh; public bool convex; }
[Flags] public enum CollisionFlags{None=0,Sides=1,Above=2,Below=4}
public class CharacterController:Collider{ public float height, radius, stepOffset, slopeLimit, skinWidth; public Vector3 center; public bool isGrounded;  public CollisionFlags Move(Vector3 m){return CollisionFlags.None;} }
    public static class QualitySettings { public static int GetQualityLevel(){return 0;} public static void SetQualityLevel(int i,bool b){} public static string[] names; public static UnityEngine.Rendering.RenderPipelineAsset renderPipeline;  public static int pixelLightCount = 4; public static ShadowQuality shadows; public static float shadowDistance; public static int shadowCascades; public static ShadowResolution shadowResolution; }
    public struct Matrix4x4{ public float m00,m01,m02,m03,m10,m11,m12,m13,m20,m21,m22,m23,m30,m31,m32,m33; public static Matrix4x4 identity{get{return new Matrix4x4();}} public static Matrix4x4 operator*(Matrix4x4 a,Matrix4x4 b){return a;} public Vector3 MultiplyPoint(Vector3 p){return p;} public Vector3 MultiplyVector(Vector3 p){return p;} }
    public static class GL{ public static bool invertCulling; }
    public static class ColorUtility{ public static string ToHtmlStringRGB(Color c){return "";} public static bool TryParseHtmlString(string s,out Color c){c=new Color();return false;} }
    public class TextAsset:Object{ public string text; public byte[] bytes; }
    public static class Mathf3DExt{}
}

namespace UnityEngine{ public static class StaticBatchingUtility{ public static void Combine(GameObject root){} } }
namespace UnityEngine{ public struct Bounds{ public Vector3 center,size,extents,min,max; public void Expand(Vector3 a){} public void Encapsulate(Vector3 p){} public Bounds(Vector3 c,Vector3 s){center=c;size=s;extents=s;min=c;max=c;} } }

namespace UnityEngine{
public class Motion:Object{}
public class AnimationClip:Motion{ public float length; }
public class RuntimeAnimatorController:Object{}
public struct AnimatorStateInfo{ public float normalizedTime; public bool IsName(string n){return false;} }
public class Animator:Behaviour{ public Avatar avatar; public AnimatorCullingMode cullingMode; public bool applyRootMotion; public RuntimeAnimatorController runtimeAnimatorController; public void CrossFadeInFixedTime(string s,float d){} public AnimatorStateInfo GetCurrentAnimatorStateInfo(int l){return new AnimatorStateInfo();} public bool IsInTransition(int l){return false;} }
}
