using System;
namespace UnityEngine {
public sealed class GUILayoutOption{} public class GUIContent{ public GUIContent(string t){} public GUIContent(string t,string tip){} }
public class GUIStyleState{ public Color textColor; }
public class GUIStyle{ public GUIStyle(){} public GUIStyle(GUIStyle o){} public bool wordWrap,richText; public int fontSize; public FontStyle fontStyle; public GUIStyleState normal=new GUIStyleState(); public TextAnchor alignment; public static implicit operator GUIStyle(string s){return null;} }
public enum EventType{MouseDown,MouseUp,Repaint,Layout,KeyDown}
public class Event{ public static Event current; public EventType type; public Vector2 mousePosition; public void Use(){} }
public static class GUI{ public static void Label(Rect r,GUIContent s,GUIStyle st){} public static Color color; public static void Label(Rect r,string s){} public static void Label(Rect r,string s,GUIStyle st){} public static void DrawTextureWithTexCoords(Rect r,Texture t,Rect uv){} public static void FocusControl(string n){} public static bool Button(Rect r,string s){return false;} }
public static class GUILayout{ public static void Label(string s,GUIStyle st,params GUILayoutOption[] o){} public static bool Button(string s,params GUILayoutOption[] o){return false;} public static bool Button(string s,GUIStyle st,params GUILayoutOption[] o){return false;} public static int Toolbar(int i,string[] s,params GUILayoutOption[] o){return i;} public static int Toolbar(int i,string[] s,GUIStyle st,params GUILayoutOption[] o){return i;} public static bool Toggle(bool v,string s,params GUILayoutOption[] o){return v;} public static bool Toggle(bool v,string s,GUIStyle st,params GUILayoutOption[] o){return v;} public static void Label(string s,params GUILayoutOption[] o){} public static void Space(float f){} public static void FlexibleSpace(){} public static GUILayoutOption Width(float f){return null;} public static GUILayoutOption Height(float f){return null;} public static GUILayoutOption MinWidth(float f){return null;} public static GUILayoutOption MinHeight(float f){return null;} public static GUILayoutOption ExpandWidth(bool b){return null;} }
public static class GUILayoutUtility{ public static Rect GetRect(float w,float h,params GUILayoutOption[] o){return new Rect();} }
}
namespace UnityEngine.SceneManagement{ public struct Scene{ public string name,path; } }
namespace UnityEditor {
using UnityEngine; using System.Collections.Generic;
public class Editor:ScriptableObject{}
public class AssetImporter:Object{ public static AssetImporter GetAtPath(string p){return null;} public void SaveAndReimport(){} public string assetPath; }
public enum TextureImporterType{Default=0,NormalMap=1,Sprite=8}
public enum SpriteImportMode{None,Single,Multiple}
public enum TextureImporterCompression{Uncompressed,Compressed,CompressedHQ,CompressedLQ}
public enum TextureImporterNPOTScale{ None, ToNearest, ToLarger, ToSmaller } public class TextureImporter:AssetImporter{ public TextureImporterNPOTScale npotScale; public bool sRGBTexture; public int anisoLevel; public TextureWrapMode wrapMode; public FilterMode filterMode; public TextureImporterType textureType; public SpriteImportMode spriteImportMode; public bool mipmapEnabled,alphaIsTransparency,isReadable; public TextureImporterCompression textureCompression; public int maxTextureSize; public TextureImporterPlatformSettings GetPlatformTextureSettings(string p){return new TextureImporterPlatformSettings();} public void SetPlatformTextureSettings(TextureImporterPlatformSettings s){} }
public class TextureImporterPlatformSettings{ public string name; public bool overridden; public TextureImporterFormat format; public int maxTextureSize; public int compressionQuality; }
public enum TextureImporterFormat{ Automatic=-1, ASTC_4x4=48, ASTC_5x5=49, ASTC_6x6=50, ASTC_8x8=51, ASTC_10x10=52, ASTC_12x12=53 }
public enum AudioSampleRateSetting{PreserveSampleRate,OptimizeSampleRate,OverrideSampleRate}
public struct AudioImporterSampleSettings{ public UnityEngine.AudioClipLoadType loadType; public UnityEngine.AudioCompressionFormat compressionFormat; public float quality; public bool preloadAudioData; public AudioSampleRateSetting sampleRateSetting; public uint sampleRateOverride; }
public enum ModelImporterAnimationType{None,Legacy,Generic,Human} public enum ModelImporterAvatarSetup{NoAvatar,CreateFromThisModel,CopyFromOther} public enum ModelImporterMaterialImportMode{None,ImportStandard,ImportViaMaterialDescription} public class ModelImporterClipAnimation{ public string name; public bool loopTime,lockRootRotation,keepOriginalOrientation,lockRootHeightY,keepOriginalPositionY,lockRootPositionXZ,keepOriginalPositionXZ; } public class ModelImporter:AssetImporter{ public ModelImporterMaterialImportMode materialImportMode; public ModelImporterClipAnimation[] defaultClipAnimations,clipAnimations; public ModelImporterAnimationType animationType; public ModelImporterAvatarSetup avatarSetup; public bool importAnimation,importCameras,importLights,isReadable,optimizeBones; }
public class AudioImporter:AssetImporter{ public bool forceToMono, loadInBackground; public AudioImporterSampleSettings defaultSampleSettings; }
public class AssetPostprocessor{ public string assetPath; public AssetImporter assetImporter; }
public static class AssetDatabase{ public static void SaveAssetIfDirty(Object o){}  public static string[] GetDependencies(string[] p,bool r){return new string[0];} public static void Refresh(ImportAssetOptions o){} public static Object[] LoadAllAssetsAtPath(string p){return null;} public static void AddObjectToAsset(Object o,Object a){} public static bool TryGetGUIDAndLocalFileIdentifier(Object o,out string g,out long l){g="";l=0;return false;} public static void ImportAsset(string p,ImportAssetOptions o){}  public static void ImportAsset(string p){} public static T LoadAssetAtPath<T>(string p) where T:Object{return null;} public static void CreateAsset(Object o,string p){} public static bool IsValidFolder(string p){return false;} public static string CreateFolder(string a,string b){return "";} public static void StartAssetEditing(){} public static void StopAssetEditing(){} public static void Refresh(){} public static string[] FindAssets(string f,string[] folders){return null;} public static string[] FindAssets(string f){return null;} public static string GUIDToAssetPath(string g){return "";} public static void SaveAssets(){} public static string GetAssetPath(Object o){return "";} public static string GenerateUniqueAssetPath(string p){return p;} public static bool CopyAsset(string a,string b){return true;} public static bool DeleteAsset(string p){return true;} public static string[] GetSubFolders(string p){return new string[0];} public static bool MoveAssetsToTrash(string[] p, System.Collections.Generic.List<string> failed){return true;} }
public static class EditorUtility{ public static int DisplayDialogComplex(string t,string m,string ok,string cancel,string alt){return 0;}  public static string OpenFolderPanel(string t,string f,string d){return "";} public static void DisplayProgressBar(string t,string i,float p){} public static bool DisplayCancelableProgressBar(string t,string i,float p){return false;} public static void ClearProgressBar(){}  public static void SetDirty(Object o){} public static bool DisplayDialog(string t,string m,string ok,string cancel){return true;} public static bool DisplayDialog(string t,string m,string ok){return true;} public static void CopySerialized(Object a,Object b){} public static void RevealInFinder(string p){} }
[AttributeUsage(AttributeTargets.Class)] public class InitializeOnLoadAttribute:Attribute{}
[AttributeUsage(AttributeTargets.Method)] public class InitializeOnLoadMethodAttribute:Attribute{}
[AttributeUsage(AttributeTargets.Method)] public class MenuItem:Attribute{ public MenuItem(string p){} public MenuItem(string p,bool v,int prio){} public MenuItem(string p,bool v){} }
public static class SessionState{ public static bool GetBool(string k,bool d){return d;} public static void SetBool(string k,bool v){} public static int GetInt(string k,int d){return d;} public static void SetInt(string k,int v){} }
public static class EditorApplication{ public static CallbackFunction update; public static bool isCompiling, isUpdating;  public delegate void CallbackFunction(); public static CallbackFunction delayCall; public static bool isPlayingOrWillChangePlaymode,isPlaying,isPaused; public static double timeSinceStartup; }
public class EditorBuildSettingsScene{ public EditorBuildSettingsScene(string p,bool e){} }
public static class EditorBuildSettings{ public static EditorBuildSettingsScene[] scenes; }
public class EditorWindow:ScriptableObject{ public bool hasUnsavedChanges{get;protected set;} public string saveChangesMessage{get;protected set;} public virtual void SaveChanges(){} public virtual void DiscardChanges(){}  public void ShowNotification(GUIContent c){}  public static T GetWindow<T>(string title) where T:EditorWindow{return null;} public Vector2 minSize; public Rect position; public void Repaint(){} }
public class SerializedProperty{ public float floatValue; public long longValue;  public bool NextVisible(bool c){return false;} public SerializedProperty FindPropertyRelative(string n){return null;} public int arraySize; public SerializedProperty GetArrayElementAtIndex(int i){return null;} public void DeleteArrayElementAtIndex(int i){} public void InsertArrayElementAtIndex(int i){} public string stringValue; public bool boolValue; public string name; public Object objectReferenceValue; public int intValue; public int enumValueIndex; public string[] enumDisplayNames; public void MoveArrayElement(int a,int b){} public SerializedProperty GetEndProperty(){return null;} public SerializedProperty Copy(){return this;} public static bool EqualContents(SerializedProperty a,SerializedProperty b){return true;} }
public class SerializedObject{ public SerializedObject(Object o){} public Object targetObject; public void Update(){} public bool ApplyModifiedProperties(){return false;} public SerializedProperty FindProperty(string n){return null;} public SerializedProperty GetIterator(){return null;} }
public enum MessageType{None,Info,Warning,Error}
public static class EditorStyles{ public static GUIStyle toolbar,toolbarButton; public static GUIStyle boldLabel,label,toolbarSearchField,miniLabel,miniButton,miniButtonLeft,miniButtonMid,miniButtonRight,wordWrappedMiniLabel,miniBoldLabel,whiteLabel,whiteBoldLabel,whiteMiniLabel; }
public static class EditorGUILayout{ public static Color ColorField(GUIContent l,Color c,params GUILayoutOption[] o){return c;} public static float Slider(GUIContent l,float v,float a,float b,params GUILayoutOption[] o){return v;} public static int Popup(GUIContent l,int i,GUIContent[] opts,params GUILayoutOption[] o){return i;} public static bool ToggleLeft(GUIContent l,bool v,params GUILayoutOption[] o){return v;}  public static int IntField(string l,int v,params GUILayoutOption[] o){return v;} public static void BeginHorizontal(GUIStyle st,params GUILayoutOption[] o){} public static Color ColorField(Color c,params GUILayoutOption[] o){return c;} public static float FloatField(GUIContent l,float v,params GUILayoutOption[] o){return v;} public static int IntField(GUIContent l,int v,params GUILayoutOption[] o){return v;}
 public static float Slider(float v,float a,float b,params GUILayoutOption[] o){return v;} public static float Slider(string l,float v,float a,float b,params GUILayoutOption[] o){return v;}
 public static bool Toggle(string l,bool v,params GUILayoutOption[] o){return v;} public static bool Toggle(GUIContent l,bool v,params GUILayoutOption[] o){return v;}
 public static System.Enum EnumPopup(string l,System.Enum e,params GUILayoutOption[] o){return e;} public static int IntSlider(GUIContent l,int v,int a,int b,params GUILayoutOption[] o){return v;}
 public static string TextField(GUIContent l,string v,params GUILayoutOption[] o){return v;}
 public static void HelpBox(string m,MessageType t){} public static void BeginHorizontal(params GUILayoutOption[] o){} public static void EndHorizontal(){}
 public static Rect BeginVertical(params GUILayoutOption[] o){return new Rect();} public static Rect BeginVertical(GUIStyle s,params GUILayoutOption[] o){return new Rect();} public static void EndVertical(){}
 public static string TextField(string v,GUIStyle s,params GUILayoutOption[] o){return v;} public static string TextField(string l,string v,params GUILayoutOption[] o){return v;}
 public static string TextArea(string v,params GUILayoutOption[] o){return v;}
 public static Vector2 BeginScrollView(Vector2 v,params GUILayoutOption[] o){return v;} public static void EndScrollView(){}
 public static Rect GetControlRect(bool hasLabel,float h,params GUILayoutOption[] o){return new Rect();}
 public static void LabelField(string s,params GUILayoutOption[] o){} public static void LabelField(string s,GUIStyle st,params GUILayoutOption[] o){} public static void LabelField(string a,string b,params GUILayoutOption[] o){} public static void LabelField(string a,string b,GUIStyle st,params GUILayoutOption[] o){}
 public static bool PropertyField(SerializedProperty p,params GUILayoutOption[] o){return false;} public static bool PropertyField(SerializedProperty p,bool children,params GUILayoutOption[] o){return false;}
 public static int IntSlider(string l,int v,int a,int b,params GUILayoutOption[] o){return v;} public static int IntSlider(int v,int a,int b,params GUILayoutOption[] o){return v;}
 public static int Popup(string l,int i,string[] opts,params GUILayoutOption[] o){return i;} public static int Popup(int i,string[] opts,params GUILayoutOption[] o){return i;}
 public static bool ToggleLeft(string l,bool v,params GUILayoutOption[] o){return v;}
 public static Object ObjectField(Object v,Type t,bool scene,params GUILayoutOption[] o){return v;} public static Object ObjectField(string l,Object v,Type t,bool scene,params GUILayoutOption[] o){return v;}
 public static Enum EnumPopup(Enum v,params GUILayoutOption[] o){return v;} public static int IntField(int v,params GUILayoutOption[] o){return v;}
}
public static class EditorGUI{ public static void DrawRect(Rect r,Color c){} public static void BeginDisabledGroup(bool d){} public static void EndDisabledGroup(){} public static void BeginChangeCheck(){} public static bool EndChangeCheck(){return false;} public static int indentLevel; }
public static class EditorGUIUtility{ public static string systemCopyBuffer;  public static void PingObject(Object o){} public static float labelWidth; }
public static class Selection{ public static Object activeObject; public static GameObject activeGameObject; }
public static class Undo{ public delegate void UndoRedoCallback(); public static UndoRedoCallback undoRedoPerformed; public static void ClearUndo(Object o){} public static void RecordObject(Object o,string n){} }
public static class Handles{ public static Color color; public static void DrawSolidDisc(Vector3 c,Vector3 n,float r){} public static void DrawAAConvexPolygon(params Vector3[] p){} public static void DrawAAPolyLine(float w,params Vector3[] p){} public static void DrawWireDisc(Vector3 c,Vector3 n,float r,float t){} }
}
namespace UnityEditor.SceneManagement{
using UnityEngine.SceneManagement;
public enum NewSceneSetup{EmptyScene,DefaultGameObjects}
public enum NewSceneMode{Single,Additive}
public static class EditorSceneManager{ public static bool SaveCurrentModifiedScenesIfUserWantsTo(){return true;} public static Scene OpenScene(string p){return new Scene();} public static Scene NewScene(NewSceneSetup s,NewSceneMode m){return new Scene();} public static bool SaveScene(Scene s,string p){return true;} }
}

namespace UnityEditor {
public enum UIOrientation{Portrait,PortraitUpsideDown,LandscapeRight,LandscapeLeft,AutoRotation}
public enum ScriptingImplementation{Mono2x,IL2CPP}
[System.Flags] public enum AndroidArchitecture{None=0,ARMv7=1,ARM64=2,X86_64=8}
public enum AndroidSdkVersions{AndroidApiLevelAuto=0,AndroidApiLevel26=26}
public enum BuildTargetGroup{Unknown,Standalone,Android}
public enum IconKind{Any=-1,Application=0,Settings=1,Notification=2,Spotlight=3,Store=4}
public class PlatformIconKind{}
public class PlatformIcon{ public int width, height, minLayerCount, maxLayerCount, layerCount; public void SetTexture(UnityEngine.Texture2D t,int layer=0){} public void SetTextures(params UnityEngine.Texture2D[] t){} }
public enum BuildTarget{StandaloneWindows64=19,Android=13}
[System.Flags] public enum BuildOptions{None=0}
public static class PlayerSettings{ public static string GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget t){return "";} public static void SetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget t,string d){} 
 public static string companyName,productName,bundleVersion; public static UIOrientation defaultInterfaceOrientation;
 public static bool allowedAutorotateToPortrait,allowedAutorotateToPortraitUpsideDown,allowedAutorotateToLandscapeLeft,allowedAutorotateToLandscapeRight,useAnimatedAutorotation;
 public static void SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget t,string id){}
 public static void SetScriptingBackend(UnityEditor.Build.NamedBuildTarget t,ScriptingImplementation s){}
 public static void SetIcons(UnityEditor.Build.NamedBuildTarget t,UnityEngine.Texture2D[] icons,IconKind k){}
 public static PlatformIconKind[] GetSupportedIconKinds(UnityEditor.Build.NamedBuildTarget t){return null;}
 public static PlatformIcon[] GetPlatformIcons(UnityEditor.Build.NamedBuildTarget t,PlatformIconKind k){return null;}
 public static void SetPlatformIcons(UnityEditor.Build.NamedBuildTarget t,PlatformIconKind k,PlatformIcon[] icons){}
 public static class Android{ public static AndroidArchitecture targetArchitectures; public static AndroidSdkVersions targetSdkVersion,minSdkVersion; public static int bundleVersionCode; public static bool renderOutsideSafeArea; }
}
public struct BuildPlayerOptions{ public string[] scenes; public string locationPathName; public BuildTarget target; public BuildTargetGroup targetGroup; public BuildOptions options; }
public static class BuildPipeline{ public static bool isBuildingPlayer; public static bool IsBuildTargetSupported(BuildTargetGroup g,BuildTarget t){return true;} public static UnityEditor.Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions o){return null;} }
public enum MobileTextureSubtarget{Generic,DXT,PVRTC,ETC,ETC2,ASTC}
public static class EditorUserBuildSettings{ public static MobileTextureSubtarget androidBuildSubtarget; public static BuildTarget activeBuildTarget; public static bool buildAppBundle; public static bool SwitchActiveBuildTarget(BuildTargetGroup g,BuildTarget t){return true;} }
}
namespace UnityEditor.Build { public struct NamedBuildTarget{ public static readonly NamedBuildTarget Android, Standalone, Unknown; }  public interface IOrderedCallback{ int callbackOrder{get;} } public interface IPreprocessBuildWithReport : IOrderedCallback { void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report); } }
namespace UnityEditor.Build.Reporting {
public enum BuildResult{Unknown,Succeeded,Failed,Cancelled}
public struct BuildSummary{ public BuildResult result; public ulong totalSize; public int totalErrors; }
public struct PackedAssetInfo{ public string sourceAssetPath; public ulong packedSize; }
public class PackedAssets{ public PackedAssetInfo[] contents; }
public class BuildReport{ public BuildSummary summary; public PackedAssets[] packedAssets; }
}

namespace UnityEditor {
public static class EditorPrefs{ public static bool GetBool(string k,bool d){return d;} public static void SetBool(string k,bool v){} }
public static class Menu{ public static void SetChecked(string p,bool c){} }
}

namespace UnityEditor{ public static class PrefabUtility{ public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object o){return null;} public static UnityEngine.GameObject SaveAsPrefabAsset(UnityEngine.GameObject g,string p){return g;} } }

namespace UnityEditor.Animations{
using UnityEngine;
public class AnimatorStateTransition{ public bool hasExitTime,hasFixedDuration; public float exitTime,duration; }
public class AnimatorState{ public Motion motion; public AnimatorStateTransition AddTransition(AnimatorState d){return null;} }
public class AnimatorStateMachine{ public AnimatorState defaultState; public AnimatorState AddState(string n){return null;} }
public class AnimatorControllerLayer{ public AnimatorStateMachine stateMachine; }
public class AnimatorController:RuntimeAnimatorController{ public AnimatorControllerLayer[] layers; public static AnimatorController CreateAnimatorControllerAtPath(string p){return null;} }
}
