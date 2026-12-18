// Minimal compile-only stubs of the Unity API surface used by the project. Signatures follow Unity 6.
using System;
using System.Collections;
using System.Collections.Generic;
namespace UnityEngine {
public class Object { public string name; public HideFlags hideFlags; public static void Destroy(Object o){} public static void Destroy(Object o,float t){} public static void DestroyImmediate(Object o){} public static void DontDestroyOnLoad(Object o){} public static T Instantiate<T>(T o) where T:Object{return o;} public static T FindFirstObjectByType<T>() where T:Object{return null;} public static T FindAnyObjectByType<T>() where T:Object{return null;} public static implicit operator bool(Object o){return o!=null;} public int GetInstanceID(){return 0;} }
public enum HideFlags{None=0,HideAndDontSave=61,DontSave=52}
public class ScriptableObject:Object{ public static T CreateInstance<T>() where T:ScriptableObject{return System.Activator.CreateInstance<T>();} public static ScriptableObject CreateInstance(Type t){return (ScriptableObject)System.Activator.CreateInstance(t);} }
public class Component:Object{ public GameObject gameObject; public Transform transform; public T GetComponent<T>(){return default(T);} public T GetComponentInParent<T>(){return default(T);} public T[] GetComponentsInChildren<T>(){return null;} public T[] GetComponentsInChildren<T>(bool b){return null;} public T GetComponentInChildren<T>(){return default(T);} public T GetComponentInChildren<T>(bool b){return default(T);} public string tag; }
public class Behaviour:Component{ public bool enabled; public bool isActiveAndEnabled; }
public class MonoBehaviour:Behaviour{ public Coroutine StartCoroutine(IEnumerator e){return null;} public void StopCoroutine(Coroutine c){} public void StopAllCoroutines(){} public void Invoke(string m,float t){} }
public sealed class Coroutine{}
public class YieldInstruction{}
public class CustomYieldInstruction:IEnumerator{ public virtual bool keepWaiting{get{return false;}} public object Current{get{return null;}} public bool MoveNext(){return false;} public void Reset(){} }
public sealed class WaitForSeconds:YieldInstruction{public WaitForSeconds(float s){}}
public class WaitForSecondsRealtime:CustomYieldInstruction{public WaitForSecondsRealtime(float s){}}
public sealed class WaitForEndOfFrame:YieldInstruction{}
public class GameObject:Object{ public GameObject(){} public GameObject(string n){} public GameObject(string n,params Type[] c){} public Transform transform; public T AddComponent<T>() where T:Component{return null;} public Component AddComponent(Type t){return null;} public T GetComponent<T>(){return default(T);} public void SetActive(bool b){} public bool activeSelf; public bool activeInHierarchy; public int layer; public string tag; public T[] GetComponentsInChildren<T>(bool b){return null;} }
public class Transform:Component,IEnumerable{ public bool IsChildOf(Transform p){return false;} public Vector3 InverseTransformPoint(Vector3 p){return p;} public Vector3 TransformPoint(Vector3 p){return p;} public Vector3 position,localPosition,localScale,eulerAngles,localEulerAngles; public Quaternion rotation,localRotation; public Transform parent; public int childCount; public Transform GetChild(int i){return null;} public void SetParent(Transform p){} public void SetParent(Transform p,bool w){} public void SetAsLastSibling(){} public void SetAsFirstSibling(){} public void SetSiblingIndex(int i){} public int GetSiblingIndex(){return 0;} public IEnumerator GetEnumerator(){return null;} public Transform Find(string n){return null;} }
public class RectTransform:Transform{ public Vector2 anchorMin,anchorMax,anchoredPosition,sizeDelta,pivot,offsetMin,offsetMax; public Rect rect; public void SetSizeWithCurrentAnchors(Axis a,float s){} public enum Axis{Horizontal,Vertical} public void GetWorldCorners(Vector3[] c){} }
public struct Vector2{ public float sqrMagnitude{get{return x*x+y*y;}}  public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;} public static Vector2 zero{get{return new Vector2();}} public static Vector2 one{get{return new Vector2();}} public static Vector2 up{get{return new Vector2();}} public static Vector2 down{get{return new Vector2();}} public static Vector2 left{get{return new Vector2();}} public static Vector2 right{get{return new Vector2();}} public static Vector2 operator+(Vector2 a,Vector2 b){return a;} public static Vector2 operator-(Vector2 a,Vector2 b){return a;} public static Vector2 operator*(Vector2 a,float b){return a;} public static Vector2 operator*(float b,Vector2 a){return a;} public static Vector2 operator/(Vector2 a,float b){return a;} public static Vector2 operator-(Vector2 a){return a;} public static Vector2 Lerp(Vector2 a,Vector2 b,float t){return a;} public float magnitude{get{return 0;}} public Vector2 normalized{get{return this;}} public static implicit operator Vector3(Vector2 v){return new Vector3();} public static implicit operator Vector2(Vector3 v){return new Vector2();} public static Vector2 Scale(Vector2 a,Vector2 b){return a;} public static float Distance(Vector2 a,Vector2 b){return 0;} }
public struct Vector3{ public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;} public Vector3(float x,float y){this.x=x;this.y=y;this.z=0;} public static Vector3 zero{get{return new Vector3();}} public static Vector3 one{get{return new Vector3();}} public static Vector3 up{get{return new Vector3();}} public static Vector3 forward{get{return new Vector3();}} public static Vector3 right{get{return new Vector3();}} public static Vector3 operator+(Vector3 a,Vector3 b){return a;} public static Vector3 operator-(Vector3 a,Vector3 b){return a;} public static Vector3 operator*(Vector3 a,float b){return a;} public static Vector3 operator*(float b,Vector3 a){return a;} public static Vector3 Lerp(Vector3 a,Vector3 b,float t){return a;} public static Vector3 LerpUnclamped(Vector3 a,Vector3 b,float t){return a;} }
public struct Vector4{ public float x,y,z,w; public Vector4(float x,float y,float z,float w){this.x=x;this.y=y;this.z=z;this.w=w;} public static Vector4 zero{get{return new Vector4();}} public static bool operator==(Vector4 a,Vector4 b){return true;} public static bool operator!=(Vector4 a,Vector4 b){return false;} public override bool Equals(object o){return false;} public override int GetHashCode(){return 0;} }
public struct Quaternion{ public static Quaternion identity{get{return new Quaternion();}} public static Quaternion Euler(float x,float y,float z){return identity;} }
public struct Rect{ public Rect(float x,float y,float w,float h){this.x=x;this.y=y;this.width=w;this.height=h;} public static Rect MinMaxRect(float a,float b,float c,float d){return new Rect(a,b,c-a,d-b);} public static Rect zero{get{return new Rect();}} public Rect(Vector2 p,Vector2 s){x=p.x;y=p.y;width=s.x;height=s.y;} public float x,y,width,height; public float xMin{get{return x;}} public float yMin{get{return y;}} public float xMax{get{return x;}} public float yMax{get{return y;}} public Vector2 center{get{return new Vector2();}} public Vector2 size{get{return new Vector2();}} public Vector2 position{get{return new Vector2();}} public bool Contains(Vector2 p){return false;} public static bool operator==(Rect a,Rect b){return a.x==b.x&&a.y==b.y&&a.width==b.width&&a.height==b.height;} public static bool operator!=(Rect a,Rect b){return !(a==b);} public override bool Equals(object o){return o is Rect && (Rect)o==this;} public override int GetHashCode(){return 0;} }
public struct Color{ public float r,g,b,a; public Color(float r,float g,float b){this.r=r;this.g=g;this.b=b;this.a=1;} public Color(float r,float g,float b,float a){this.r=r;this.g=g;this.b=b;this.a=a;} public static Color white{get{return new Color();}} public static Color black{get{return new Color();}} public static Color clear{get{return new Color();}} public static Color red{get{return new Color();}} public static Color green{get{return new Color();}} public static Color gray{get{return new Color();}} public static Color grey{get{return new Color();}} public static Color yellow{get{return new Color();}} public static Color cyan{get{return new Color();}} public static Color Lerp(Color a,Color b,float t){return a;} public static Color operator*(Color a,Color b){return a;} public static Color operator*(Color a,float b){return a;} public static Color operator+(Color a,Color b){return a;} public static bool operator==(Color a,Color b){return a.r==b.r&&a.g==b.g&&a.b==b.b&&a.a==b.a;} public static bool operator!=(Color a,Color b){return !(a==b);} public override bool Equals(object o){return o is Color && (Color)o==this;} public override int GetHashCode(){return 0;} public static implicit operator Color(Color32 c){return new Color(c.r/255f,c.g/255f,c.b/255f,c.a/255f);} public static void RGBToHSV(Color c,out float h,out float s,out float v){h=s=v=0;} public static Color HSVToRGB(float h,float s,float v){return white;} }
public struct Color32{ public byte r,g,b,a; public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;} public static implicit operator Color32(Color c){return new Color32((byte)(c.r*255),(byte)(c.g*255),(byte)(c.b*255),(byte)(c.a*255));} }
public static class Mathf{ public const float Rad2Deg=57.29578f; public const float PI=3.14159265f; public const float Deg2Rad=PI/180f;
 public static float Clamp01(float v){return v<0?0:v>1?1:v;} public static float Clamp(float v,float a,float b){return v<a?a:v>b?b:v;} public static int Clamp(int v,int a,int b){return v<a?a:v>b?b:v;}
 public static float Min(float a,float b){return a<b?a:b;} public static int Min(int a,int b){return a<b?a:b;} public static float Max(float a,float b){return a>b?a:b;} public static int Max(int a,int b){return a>b?a:b;} public static float Max(params float[] a){float m=a[0];foreach(var x in a)if(x>m)m=x;return m;}
 public static int RoundToInt(float f){return (int)System.Math.Round(f,System.MidpointRounding.ToEven);} public static int FloorToInt(float f){return (int)System.Math.Floor(f);} public static int CeilToInt(float f){return (int)System.Math.Ceiling(f);} public static float Round(float f){return (float)System.Math.Round(f);}
 public static float Abs(float f){return f<0?-f:f;} public static int Abs(int f){return f<0?-f:f;} public static float Sin(float f){return (float)System.Math.Sin(f);} public static float Cos(float f){return (float)System.Math.Cos(f);} public static float Sqrt(float f){return (float)System.Math.Sqrt(f);} public static float Pow(float a,float b){return (float)System.Math.Pow(a,b);}
 public static float Lerp(float a,float b,float t){return a+(b-a)*Clamp01(t);} public static float LerpUnclamped(float a,float b,float t){return a+(b-a)*t;} public static float SmoothStep(float a,float b,float t){t=Clamp01(t);t=-2f*t*t*t+3f*t*t;return b*t+a*(1f-t);} public static float InverseLerp(float a,float b,float v){return a!=b?Clamp01((v-a)/(b-a)):0;}
 public static float Repeat(float t,float l){return Clamp(t-(float)System.Math.Floor(t/l)*l,0,l);} public static float PingPong(float a,float b){return a;} public static float Sign(float a){return a>=0?1:-1;} public static float Floor(float a){return (float)System.Math.Floor(a);} public static float Atan2(float y,float x){return (float)System.Math.Atan2(y,x);} public static float Exp(float a){return (float)System.Math.Exp(a);} public static float MoveTowards(float c,float t,float d){if(Abs(t-c)<=d)return t;return c+Sign(t-c)*d;} }
public static class Random{ public static float value; public static float Range(float a,float b){return a;} public static int Range(int a,int b){return a;} public static Vector2 insideUnitCircle; }
public static class Time{ public static float deltaTime,unscaledDeltaTime,time,unscaledTime,realtimeSinceStartup; public static float timeScale; }
public static class Debug{ public static void Log(object o){} public static void LogWarning(object o){} public static void LogError(object o){} }
public static class Resources{ public static T Load<T>(string p) where T:Object{return null;} public static T GetBuiltinResource<T>(string p) where T:Object{return null;} }
public static class PlayerPrefs{ public static string GetString(string k,string d){return d;} public static void SetString(string k,string v){} public static float GetFloat(string k,float d){return d;} public static void SetFloat(string k,float v){} public static int GetInt(string k,int d){return d;} public static void SetInt(string k,int v){} public static void Save(){} public static void DeleteKey(string k){} public static bool HasKey(string k){return false;} }
public static class JsonUtility{ public static string ToJson(object o){return "";} public static string ToJson(object o,bool p){return "";} public static T FromJson<T>(string j){return default(T);} public static void FromJsonOverwrite(string j,object o){} }
public static class Application{ public static bool isPlaying; public static string persistentDataPath,dataPath,version; public static int targetFrameRate; public static bool isEditor,isMobilePlatform,isFocused; public static RuntimePlatform platform; public static string companyName; public static void OpenURL(string u){} public static void Quit(){} }
public static class Screen{ public static int width,height; public static Rect safeArea; public static int sleepTimeout; } public enum RuntimePlatform{WindowsPlayer=2,Android=11,IPhonePlayer=8,WindowsEditor=7} public static class Handheld{ public static void Vibrate(){} } public static class SleepTimeout{ public const int NeverSleep=-1; public const int SystemSetting=-2; } public enum TouchPhase{Began,Moved,Stationary,Ended,Canceled} public struct Touch{ public Vector2 position; public TouchPhase phase; public int fingerId; }
public static class Input{ public static int touchCount; public static Touch GetTouch(int i){return new Touch();} public static bool GetKeyDown(KeyCode k){return false;} public static bool GetKey(KeyCode k){return false;} public static bool GetMouseButtonDown(int b){return false;} public static Vector3 mousePosition; public static bool anyKeyDown; }
public enum KeyCode{None,Space,Return,Escape,Alpha1,Alpha2,Alpha3, Alpha4,A,KeypadEnter,D,LeftArrow,RightArrow}
public class Texture:Object{ public int width,height; public FilterMode filterMode; public TextureWrapMode wrapMode; }
public enum RenderTextureFormat{ARGB32=0,Default=7}
public class RenderTexture:Texture{ public RenderTexture(int w,int h,int d){} public RenderTexture(int w,int h,int d,RenderTextureFormat f){} public bool Create(){return true;} public void Release(){} }
public enum FilterMode{Point,Bilinear,Trilinear}
public enum TextureWrapMode{Repeat,Clamp}
public enum TextureFormat{RGBA32=4,ARGB32=5,RGB24=3,Alpha8=1}
public class Texture2D:Texture{ public void ReadPixels(Rect r,int x,int y){}  public Texture2D(int w,int h){} public Texture2D(int w,int h,TextureFormat f,bool mip){} public void SetPixels32(Color32[] c){} public Color32[] GetPixels32(){return null;} public void SetPixels(Color[] c){} public Color[] GetPixels(){return null;} public Color[] GetPixels(int x,int y,int w,int h){return null;} public void SetPixel(int x,int y,Color c){} public Color GetPixel(int x,int y){return Color.white;} public void Apply(){} public void Apply(bool m){} public void Apply(bool m,bool r){} public bool isReadable; public byte[] EncodeToPNG(){return null;} public static Texture2D whiteTexture; }
public enum SpriteMeshType{FullRect,Tight}
public class Sprite:Object{ public Texture2D texture; public Rect rect,textureRect; public Vector4 border; public Vector2 pivot; public float pixelsPerUnit; public static Sprite Create(Texture2D t,Rect r,Vector2 p){return null;} public static Sprite Create(Texture2D t,Rect r,Vector2 p,float ppu){return null;} public static Sprite Create(Texture2D t,Rect r,Vector2 p,float ppu,uint ex,SpriteMeshType m,Vector4 b){return null;} }
public class Font:Object{ public static Font CreateDynamicFontFromOSFont(string n,int s){return null;} }
public enum FontStyle{Normal,Bold,Italic,BoldAndItalic}
public enum TextAnchor{UpperLeft,UpperCenter,UpperRight,MiddleLeft,MiddleCenter,MiddleRight,LowerLeft,LowerCenter,LowerRight}
public enum HorizontalWrapMode{Wrap,Overflow}
public enum VerticalWrapMode{Truncate,Overflow}
public class AudioClip:Object{ public static AudioClip Create(string n,int len,int ch,int freq,bool stream){return null;} public bool SetData(float[] d,int off){return true;}  public float length; public int frequency; }
public class AudioSource:Behaviour{ public AudioClip clip; public float volume,pitch; public bool loop,playOnAwake,isPlaying; public void Play(){} public void Stop(){} public void PlayOneShot(AudioClip c,float v){} public void PlayOneShot(AudioClip c){} }
public static class SystemInfo{ public static string deviceUniqueIdentifier=""; }
public static class RectTransformUtility{ public static Vector2 WorldToScreenPoint(Camera c,Vector3 w){return new Vector2();}  public static bool ScreenPointToLocalPointInRectangle(RectTransform r,Vector2 p,Camera c,out Vector2 l){l=p;return true;} }
public class Camera:Behaviour{ public static Camera main; public Color backgroundColor; public CameraClearFlags clearFlags; public bool orthographic; }
public enum CameraClearFlags{Skybox=1,SolidColor=2,Depth=3,Nothing=4}
public class AudioListener:Behaviour{}
public enum RenderMode{ScreenSpaceOverlay,ScreenSpaceCamera,WorldSpace}
public sealed class Canvas:Behaviour{ public RenderMode renderMode; public Canvas rootCanvas; public int sortingOrder; public bool overrideSorting; public bool pixelPerfect; }
public sealed class CanvasGroup:Behaviour{ public float alpha; public bool interactable,blocksRaycasts; }
public class AnimationCurve{ public static AnimationCurve EaseInOut(float a,float b,float c,float d){return null;} public float Evaluate(float t){return t;} }
[AttributeUsage(AttributeTargets.Field)] public class HeaderAttribute:Attribute{public HeaderAttribute(string h){}}
[AttributeUsage(AttributeTargets.Field)] public class TooltipAttribute:Attribute{public TooltipAttribute(string h){}}
[AttributeUsage(AttributeTargets.Field)] public class RangeAttribute:Attribute{public RangeAttribute(float a,float b){}}
[AttributeUsage(AttributeTargets.Field)] public class TextAreaAttribute:Attribute{public TextAreaAttribute(){} public TextAreaAttribute(int a,int b){}}
[AttributeUsage(AttributeTargets.Field)] public class SerializeField:Attribute{}
[AttributeUsage(AttributeTargets.Field)] public class HideInInspector:Attribute{}
[AttributeUsage(AttributeTargets.Field)] public class SpaceAttribute:Attribute{public SpaceAttribute(){} public SpaceAttribute(float h){}}
[AttributeUsage(AttributeTargets.Class)] public class CreateAssetMenuAttribute:Attribute{public string menuName,fileName; public int order;}
[AttributeUsage(AttributeTargets.Class)] public class DisallowMultipleComponent:Attribute{}
[AttributeUsage(AttributeTargets.Class)] public class RequireComponent:Attribute{public RequireComponent(Type t){}}
public enum RuntimeInitializeLoadType{AfterSceneLoad,BeforeSceneLoad}
[AttributeUsage(AttributeTargets.Method)] public class RuntimeInitializeOnLoadMethodAttribute:Attribute{public RuntimeInitializeOnLoadMethodAttribute(){} public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t){}}
public static class GUIUtility{ public static void ExitGUI(){}  public static string systemCopyBuffer; }
}
namespace UnityEngine.Events{ public class UnityEvent{ public void AddListener(Action a){} public void RemoveAllListeners(){} public void Invoke(){} } public class UnityEvent<T>{ public void AddListener(Action<T> a){} public void RemoveAllListeners(){} } public delegate void UnityAction(); }
namespace UnityEngine.EventSystems{
public class UIBehaviour:MonoBehaviour{ public virtual bool IsActive(){return true;} protected virtual void Awake(){} protected virtual void OnEnable(){} protected virtual void Start(){} protected virtual void OnDisable(){} protected virtual void OnRectTransformDimensionsChange(){} }
public class EventSystem:UIBehaviour{ public static EventSystem current; }
public class BaseInputModule:UIBehaviour{}
public class StandaloneInputModule:BaseInputModule{}
public class BaseEventData{}
public class PointerEventData:BaseEventData{ public bool dragging,eligibleForClick; public Vector2 scrollDelta; public int clickCount; public Vector2 pressPosition,delta;  public Vector2 position; public Camera pressEventCamera,enterEventCamera; }
public interface IEventSystemHandler{}
public interface IPointerClickHandler:IEventSystemHandler{ void OnPointerClick(PointerEventData e); }
public interface IPointerDownHandler:IEventSystemHandler{ void OnPointerDown(PointerEventData e); }
public interface IPointerUpHandler:IEventSystemHandler{ void OnPointerUp(PointerEventData e); }
public interface IPointerEnterHandler:IEventSystemHandler{ void OnPointerEnter(PointerEventData e); }
public interface IPointerExitHandler:IEventSystemHandler{ void OnPointerExit(PointerEventData e); }
public interface IPointerMoveHandler:IEventSystemHandler{ void OnPointerMove(PointerEventData e); }
public interface IDragHandler:IEventSystemHandler{ void OnDrag(PointerEventData e); } public interface IScrollHandler:IEventSystemHandler{ void OnScroll(PointerEventData e); } public interface IBeginDragHandler:IEventSystemHandler{ void OnBeginDrag(PointerEventData e); } public interface IEndDragHandler:IEventSystemHandler{ void OnEndDrag(PointerEventData e); }
}
namespace UnityEngine.UI{
using UnityEngine.EventSystems; using UnityEngine.Events;
public class InputField:Selectable{ public string text; public Text textComponent; public Graphic placeholder; public int characterLimit; public class SubmitEvent:UnityEngine.Events.UnityEvent<string>{} public SubmitEvent onEndEdit=new SubmitEvent(); public enum LineType{SingleLine} public LineType lineType; }
public class Graphic:UIBehaviour{ public Color color; public bool raycastTarget; public RectTransform rectTransform; public Material material; public virtual void SetVerticesDirty(){} public virtual void SetAllDirty(){} public Canvas canvas; }
public class Material:Object{}
public class MaskableGraphic:Graphic{ public bool maskable; }
public class Image:MaskableGraphic{public float pixelsPerUnit{get{return 1f;}}  public enum Type{Simple,Sliced,Tiled,Filled} public enum FillMethod{Horizontal,Vertical,Radial90,Radial180,Radial360} public enum Origin360{Bottom,Right,Top,Left} public enum OriginHorizontal{Left,Right} public Sprite sprite; public Type type; public FillMethod fillMethod; public int fillOrigin; public float fillAmount; public bool fillClockwise; public bool preserveAspect; public float pixelsPerUnitMultiplier; public void SetNativeSize(){} }
public class RawImage:MaskableGraphic{ public Texture texture; public Rect uvRect; }
public class Text:MaskableGraphic{ public string text; public Font font; public int fontSize; public FontStyle fontStyle; public TextAnchor alignment; public bool supportRichText,resizeTextForBestFit,alignByGeometry; public int resizeTextMinSize,resizeTextMaxSize; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; public float lineSpacing; public float preferredHeight,preferredWidth; }
public class Selectable:UIBehaviour{ public bool IsInteractable(){return true;} public bool interactable; public Graphic targetGraphic; public ColorBlock colors; public Transition transition; public enum Transition{None,ColorTint,SpriteSwap,Animation} public Navigation navigation; }
public struct ColorBlock{ public Color normalColor,highlightedColor,pressedColor,selectedColor,disabledColor; public float colorMultiplier,fadeDuration; public static ColorBlock defaultColorBlock; }
public struct Navigation{ public Mode mode; public enum Mode{None,Horizontal,Vertical,Automatic,Explicit} public static Navigation defaultNavigation; }
public class Button:Selectable{ public class ButtonClickedEvent:UnityEvent{} public ButtonClickedEvent onClick; }
public class Slider:Selectable{ public enum Direction{LeftToRight,RightToLeft,BottomToTop,TopToBottom} public float value,minValue,maxValue; public bool wholeNumbers; public RectTransform fillRect,handleRect; public Direction direction; public class SliderEvent:UnityEvent<float>{} public SliderEvent onValueChanged; public void SetValueWithoutNotify(float v){} }
public class Toggle:Selectable{ public bool isOn; public Graphic graphic; public class ToggleEvent:UnityEvent<bool>{} public ToggleEvent onValueChanged; }
public class ScrollRect:UIBehaviour{ public RectTransform content,viewport; public bool horizontal,vertical; public float scrollSensitivity; public enum MovementType{Unrestricted,Elastic,Clamped} public MovementType movementType; public Vector2 normalizedPosition; public float verticalNormalizedPosition,horizontalNormalizedPosition; public Scrollbar verticalScrollbar; public bool inertia; }
public class Scrollbar:Selectable{}
public class Mask:UIBehaviour{ public bool showMaskGraphic; }
public class RectMask2D:UIBehaviour{}
public class Shadow:BaseMeshEffect{ public override void ModifyMesh(VertexHelper vh){} public Color effectColor; public Vector2 effectDistance; public bool useGraphicAlpha; }
public class Outline:Shadow{}
public abstract class BaseMeshEffect:UIBehaviour{ public abstract void ModifyMesh(VertexHelper vh); protected Graphic graphic; }
public class VertexHelper{ public int currentVertCount; public void PopulateUIVertex(ref UIVertex v,int i){} public void SetUIVertex(UIVertex v,int i){} public void GetUIVertexStream(List<UIVertex> s){} }
public struct UIVertex{ public Vector3 position; public Color32 color; }
public class CanvasScaler:UIBehaviour{ public enum ScaleMode{ConstantPixelSize,ScaleWithScreenSize,ConstantPhysicalSize} public enum ScreenMatchMode{MatchWidthOrHeight,Expand,Shrink} public ScaleMode uiScaleMode; public Vector2 referenceResolution; public ScreenMatchMode screenMatchMode; public float matchWidthOrHeight; public float scaleFactor; }
public class GraphicRaycaster:UIBehaviour{}
public abstract class LayoutGroup:UIBehaviour{ public RectOffset padding; public TextAnchor childAlignment; }
public class RectOffset{ public RectOffset(){} public RectOffset(int l,int r,int t,int b){} public int left,right,top,bottom; }
public abstract class HorizontalOrVerticalLayoutGroup:LayoutGroup{ public float spacing; public bool childForceExpandWidth,childForceExpandHeight,childControlWidth,childControlHeight,childScaleWidth,childScaleHeight,reverseArrangement; }
public class HorizontalLayoutGroup:HorizontalOrVerticalLayoutGroup{}
public class VerticalLayoutGroup:HorizontalOrVerticalLayoutGroup{}
public class GridLayoutGroup:LayoutGroup{ public enum Constraint{Flexible,FixedColumnCount,FixedRowCount} public enum Corner{UpperLeft} public enum Axis{Horizontal,Vertical} public Vector2 cellSize,spacing; public Constraint constraint; public int constraintCount; public Corner startCorner; public Axis startAxis; }
public class ContentSizeFitter:UIBehaviour{ public enum FitMode{Unconstrained,MinSize,PreferredSize} public FitMode horizontalFit,verticalFit; }
public class AspectRatioFitter:UIBehaviour{ public enum AspectMode{None,WidthControlsHeight,HeightControlsWidth,FitInParent,EnvelopeParent} public AspectMode aspectMode; public float aspectRatio; }
public class LayoutElement:UIBehaviour{ public float minWidth,minHeight,preferredWidth,preferredHeight,flexibleWidth,flexibleHeight; public bool ignoreLayout; }
public static class LayoutRebuilder{ public static void ForceRebuildLayoutImmediate(RectTransform r){} public static void MarkLayoutForRebuild(RectTransform r){} }
}
namespace UnityEngine.Video {
public sealed class VideoClip:UnityEngine.Object{ public double length; public ulong frameCount; public uint width,height; }
public enum VideoSource{VideoClip=0,Url=1}
public enum VideoRenderMode{CameraFarPlane=0,CameraNearPlane=1,RenderTexture=2,MaterialOverride=3,APIOnly=4}
public enum VideoAudioOutputMode{None=0,AudioSource=1,Direct=2,APIOnly=3}
public enum VideoAspectRatio{NoScaling=0,FitVertically=1,FitHorizontally=2,FitInside=3,FitOutside=4,Stretch=5}
public sealed class VideoPlayer:UnityEngine.Behaviour{
 public delegate void EventHandler(VideoPlayer source); public delegate void ErrorEventHandler(VideoPlayer source,string message);
 public VideoSource source; public VideoClip clip; public string url; public VideoRenderMode renderMode; public UnityEngine.RenderTexture targetTexture; public VideoAspectRatio aspectRatio;
 public VideoAudioOutputMode audioOutputMode; public ushort controlledAudioTrackCount; public bool playOnAwake,isLooping,waitForFirstFrame,skipOnDrop,isPrepared,isPlaying,isPaused; public double time,length; public long frame; public ulong frameCount;
 public event EventHandler prepareCompleted,loopPointReached; public event ErrorEventHandler errorReceived;
 public void Prepare(){} public void Play(){} public void Pause(){} public void Stop(){} public void EnableAudioTrack(ushort t,bool e){} public void SetTargetAudioSource(ushort t,UnityEngine.AudioSource s){} public void SetDirectAudioVolume(ushort t,float v){} }
}
