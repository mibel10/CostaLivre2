global using Object = UnityEngine.Object;
// Bancada de lógica, não uma renderização. Eventos, relógio, dispositivos e preferências
// vêm do teste. O desenho não faz nada; os cliques são decididos por CostaUi e CostaTouch.
namespace Windows.System.Profile
{
    static class AnalyticsInfo
    {
        public static class VersionInfo { public static string DeviceFamily = "Windows.Desktop"; }
    }
}
namespace UnityEngine
{
    public enum RuntimePlatform { Desktop, Android }
    static class Application
    {
        public static RuntimePlatform platform;
        public static bool isFocused = true;
        public static bool isMobilePlatform => platform == RuntimePlatform.Android;
    }
    static class Screen
    {
        public static int width = 1280, LeiturasDeAltura;
        private static int altura = 720;
        public static int height { get { LeiturasDeAltura++; return altura; } set => altura = value; }
        public static Rect safeArea = new(0, 0, width, altura);
    }
    static class Time { public static int frameCount; public static float unscaledTime, unscaledDeltaTime = .016f; public static double unscaledTimeAsDouble => unscaledTime; }
    public record struct Vector2(float x, float y)
    {
        public static Vector2 zero => default;
        public float sqrMagnitude => x*x + y*y;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public static float Dot(Vector2 a, Vector2 b) => a.x*b.x + a.y*b.y;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x+b.x,a.y+b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x-b.x,a.y-b.y);
        public static Vector2 operator *(Vector2 a, float b) => new(a.x*b,a.y*b);
        public static Vector2 operator /(Vector2 a, float b) => new(a.x/b,a.y/b);
    }
    public record struct Vector3(float x, float y, float z)
    {
        public static implicit operator Vector3(Vector2 a) => new(a.x,a.y,0);
    }
    public record struct Rect(float x, float y, float width, float height)
    {
        public Rect(Vector2 a,Vector2 b):this(a.x,a.y,b.x,b.y) {}
        public float xMin => x; public float xMax => x+width;
        public float yMin => y; public float yMax => y+height;
        public Vector2 position => new(x, y);
        public Vector2 center => new(x+width/2,y+height/2);
        public bool Contains(Vector2 p) => p.x>=x && p.x<xMax && p.y>=y && p.y<yMax;
        public bool Overlaps(Rect r) => r.x<xMax && r.xMax>x && r.y<yMax && r.yMax>y;
        public static Rect MinMaxRect(float a,float b,float c,float d) => new(a,b,c-a,d-b);
    }
    public record struct Color(float r,float g,float b,float a=1)
    {
        public static Color black, gray, white;
        public static Color Lerp(Color a,Color b,float v) => a;
    }
    class Transform {}
    class RectOffset {}
    class RectTransform { public Vector2 anchorMin, anchorMax; }
    static class Mathf
    {
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static float Min(params float[] valores)=>valores.Min();
        public static float Repeat(float a,float b)=>a-MathF.Floor(a/b)*b;
        public static float SmoothStep(float a,float b,float t)=>Lerp(a,b,t*t*(3-2*t));
        public static int Min(int a,int b)=>Math.Min(a,b);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static float Clamp(float f,float a,float b)=>Math.Clamp(f,a,b);
        public static int Clamp(int f,int a,int b)=>Math.Clamp(f,a,b);
        public static float Clamp01(float f)=>Math.Clamp(f,0,1);
        public static bool Approximately(float a,float b)=>Abs(a-b)<.00001f;
        public static float Lerp(float a,float b,float k)=>a+(b-a)*Clamp01(k);
        public static float InverseLerp(float a,float b,float k)=>Clamp01((k-a)/(b-a));
        public static float Abs(float x)=>Math.Abs(x);
        public static float Sign(float x)=>Math.Sign(x);
        public static float Exp(float x)=>MathF.Exp(x);
        public static int RoundToInt(float x)=>(int)Math.Round(x);
        public static int FloorToInt(float x)=>(int)Math.Floor(x);
    }
    struct Quaternion { public static Quaternion identity => default; }
    record struct Matrix4x4(float X,float Y,float S)
    {
        public static Matrix4x4 operator *(Matrix4x4 a,Matrix4x4 b)=>new(a.X+a.S*b.X,a.Y+a.S*b.Y,a.S*b.S);
        public static Matrix4x4 identity => new(0,0,1);
        public static Matrix4x4 TRS(Vector3 p,Quaternion q,Vector3 s)=>new(p.x,p.y,s.x);
    }
    enum ScaleMode { StretchToFill }
    enum FontStyle { Bold }
    enum TextAnchor { MiddleCenter, MiddleLeft, MiddleRight }
    enum TextClipping { Clip }
    enum EventType { Layout, Repaint, MouseDown, MouseUp, MouseDrag, ScrollWheel, Used }
    class Event
    {
        public static Event current = new();
        public EventType type = EventType.Repaint;
        public bool shift; public int button = 0; public Vector2 mousePosition, delta;
        public void Use()=>type=EventType.Used;
    }
    class GUIContent { public string text; }
    // Buffer em memória para observar as cores geradas pelo CostaTouchIcons real.
    // Sem GPU, upload ou emulação do ciclo de vida nativo de uma textura da Unity.
    enum TextureFormat { RGBA32 }
    enum TextureWrapMode { Clamp }
    enum FilterMode { Bilinear }
    class Object { public static void Destroy(Texture2D textura){} }
    readonly record struct Color32(byte r, byte g, byte b, byte a);
    class Texture2D
    {
        public static Texture2D whiteTexture = new();
        public string name; public TextureWrapMode wrapMode; public FilterMode filterMode;
        public readonly Color32[] pixels;
        public Texture2D(){}
        public Texture2D(int w, int h, TextureFormat formato, bool mips) => pixels = new Color32[w * h];
        public T[] GetRawTextureData<T>() => (T[])(object)pixels;
        public void Apply(bool mips, bool descartar){}
    }
    class GUIStyle
    {
        public GUIStyle(){} public GUIStyle(GUIStyle s){}
        public static GUIStyle none = new();
        public bool wordWrap; public RectOffset padding;
        public int fontSize; public float fixedWidth; public FontStyle fontStyle;
        public TextAnchor alignment; public TextClipping clipping;
        public class State { public Color textColor; }
        public State normal = new();
        public void Draw(Rect a,GUIContent b,bool c,bool d,bool e,bool f){}
        public Vector2 CalcSize(GUIContent label)=>new(label.text.Length*fontSize,fontSize);
        public float CalcHeight(GUIContent label,float width)=>fontSize;
    }
    static class GUI
    {
        public static Matrix4x4 matrix = Matrix4x4.identity;
        public class Skin { public GUIStyle button=new(),label=new(); } public static Skin skin = new();
        public static bool enabled=true;
        public static Color color,contentColor;
        public static List<string> rotulos;
        public static List<string> texturas;
        public static void Label(Rect r,string l,GUIStyle s=null)=>rotulos?.Add(l);
        public static bool Button(Rect r,string l,GUIStyle s)=>false;
        public static float HorizontalSlider(Rect r,float v,float a,float b,GUIStyle s,GUIStyle t)=>v;
        public static void DrawTexture(Rect r,Texture2D t,ScaleMode m=0,bool b=true,float p=0,Color c=default,float w=0,float z=0) => texturas?.Add(t?.name);
    }
    static class GUIUtility
    {
        public static Vector2 GUIToScreenPoint(Vector2 p)=>p*GUI.matrix.S+new Vector2(GUI.matrix.X,GUI.matrix.Y);
        public static Vector2 ScreenToGUIPoint(Vector2 p)=>(p-new Vector2(GUI.matrix.X,GUI.matrix.Y))*(1/GUI.matrix.S);
    }
    namespace InputSystem
    {
        class Gamepad
        {
            public static Gamepad current;
            public static Gamepad[] all=Array.Empty<Gamepad>();
            public bool added=true, enabled=true; public int deviceId=1;
            public Value<Vector2> dpad=new(),leftStick=new(),rightStick=new();
            public Key buttonSouth=new(),buttonEast=new(),buttonWest=new();
            public Value<float> leftTrigger=new(),rightTrigger=new();
        }
        class Key { public bool isPressed,wasPressedThisFrame,wasReleasedThisFrame; }
        class Value<T> { public T value; public int leituras; public T ReadValue(){leituras++;return value;} }
        class Keyboard
        {
            public static Keyboard current;
            public Key tabKey=new(),shiftKey=new(),enterKey=new(),numpadEnterKey=new(),spaceKey=new(),homeKey=new(),endKey=new(),escapeKey=new();
            public Key anyKey=new(),leftArrowKey=new(),rightArrowKey=new(),upArrowKey=new(),downArrowKey=new();
        }
        class Mouse
        {
            public static Mouse current;
            public Key leftButton=new();
            public Value<Vector2> position=new(),delta=new(),scroll=new();
        }
        enum TouchPhase { Began, Moved, Ended, Canceled }
        class Finger
        {
            public Value<int> touchId=new(); public Value<TouchPhase> phase=new();
            public Value<Vector2> position=new(),startPosition=new(),delta=new();
            public Key press=new();
        }
        class Touchscreen
        {
            public static Touchscreen current;
            public List<Finger> touches;
            public bool enabled=true, added=true;
            public int deviceId=1;
        }
    }
}
namespace CostaLivre
{
    using UnityEngine;
    internal sealed partial class HarborMenu { bool testMode=false,OnlinePage=false,CapturingKey=false; }
    static class HarborHud { public enum Mode { Full, Contextual } }
    static class HarborArsenal { public const int Knife = 5; }
    class HarborBlockout {}
    class CostaItemPreview
    {
        public CostaItemPreview(HarborBlockout art, Transform root){}
        public static float Rotacao;
        public Texture2D Render(int selected,float rotation,float tilt,float fov)
        {
            Rotacao=rotation;
            return Texture2D.whiteTexture;
        }
        public void Hide(bool liberarTextura = false){}
        public void Release(){}
    }
    // A bancada só precisa dos índices legados 0 e 2 para preencher a bolsa
    // real. Não carrega a cidade nem testa os produtos dos pontos adicionais.
    static class CostaRobberies
    {
        internal readonly struct Site { internal int[] Produtos => null; }
        internal static readonly Site[] Sites = new Site[3];
    }
    static class CostaPreferencias
    {
        public static readonly Dictionary<string,float> Dados = new();
        public static string GetString(string key,string fallback)=>fallback;
        public static float GetFloat(string key,float fallback)=>Dados.GetValueOrDefault(key,fallback);
        public static int GetInt(string key,int fallback)=>(int)GetFloat(key,fallback);
        public static void SetInt(string key,int value)=>Dados[key]=value;
        public static void SetFloat(string key,float value)=>Dados[key]=value;
        public static void Save(){}
    }
}
