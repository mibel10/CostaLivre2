namespace UnityEngine
{
 public enum RuntimePlatform { WindowsPlayer, LinuxPlayer, WindowsEditor, LinuxEditor, WSAPlayerX64 }
 public enum TextureFormat { DXT1, DXT5, RGBA32, RGB24, ARGB32 }
 public enum TextureWrapMode { Repeat }
 public enum FilterMode { Trilinear, Bilinear }
 public class Object { public bool destroyed; public static implicit operator bool(Object o) => o != null && !o.destroyed; public static void Destroy(Object x) { x.destroyed=true; } }
 public class Texture : Object { public string name; public TextureWrapMode wrapMode; public FilterMode filterMode; public int anisoLevel; }
 public class Texture2D : Texture {
   public int mipmapCount = 1; public TextureFormat format; public int width, height; public Texture2D(int w,int h,TextureFormat f,bool mipChain,bool linear){width=w;height=h;format=f;mipmapCount=mipChain?13:1;}
   public static int RawCount; public static bool FalharRaw;
   public static byte[] BufferAnterior; public static int BuffersDistintos;
   public bool Linear, Uninitialized, NoLongerReadable;
   public Texture2D(int w,int h,TextureFormat f,int mipCount,bool linear,bool createUninitialized)
       {width=w;height=h;format=f;mipmapCount=mipCount;Linear=linear;Uninitialized=createUninitialized;}
   public void LoadRawTextureData(byte[] data) {
     if (FalharRaw || data.Length != 22369648) throw new UnityException();
     if (!ReferenceEquals(BufferAnterior,data)) BuffersDistintos++;
     BufferAnterior = data;
     RawCount++;
   }
   public void ReadPixels(Rect r,int x,int y,bool recalculateMipMaps) {}
   public void Apply(bool updateMipmaps, bool makeNoLongerReadable){NoLongerReadable=makeNoLongerReadable;}
   public Color32[] GetPixels32(int miplevel=0) => null;
   public void SetPixels32(Color32[] colors, int miplevel=0) {}
 }
 public struct Color32 { }
 public class Material : Object {
   private readonly System.Collections.Generic.Dictionary<string,Texture> maps = new();
   private readonly System.Collections.Generic.Dictionary<string,float> floats = new();
   private readonly System.Collections.Generic.HashSet<string> keys = new();
   public Texture GetTexture(string s) => maps.TryGetValue(s,out var t) ? t : null;
   public float GetFloat(string s) => floats.TryGetValue(s,out var v) ? v : 0;
   public bool IsKeywordEnabled(string s) => keys.Contains(s);
   public bool HasProperty(string s) => true;
   public void SetTexture(string s,Texture t) => maps[s] = t;
   public void SetFloat(string s,float f) => floats[s] = f;
   public void EnableKeyword(string s) => keys.Add(s);
   public void DisableKeyword(string s) => keys.Remove(s);
 }
 public static class Application { public static RuntimePlatform platform; public static bool isBatchMode; public static string dataPath, streamingAssetsPath; }
 public static class SystemInfo { public static int maxTextureSize=4096, systemMemorySize=8192, graphicsMemorySize=2048; public static Rendering.GraphicsDeviceType graphicsDeviceType=Rendering.GraphicsDeviceType.Direct3D11; public static bool SupportsTextureFormat(TextureFormat f) => true; }
 public static class ImageConversion { public static bool LoadImage(Texture2D t,byte[] bytes,bool markNonReadable) { LoadCount++; t.width=bytes[16]*16777216+bytes[17]*65536+bytes[18]*256+bytes[19]; t.height=t.width; if (Falhar) t.format=TextureFormat.RGBA32; return true; } public static int LoadCount; public static bool Falhar; }
 public class UnityException : System.Exception { }
}

namespace UnityEngine.Rendering { public enum GraphicsDeviceType { Null, Direct3D11 } }
namespace UnityEngine {
 public struct Rect { public Rect(float x,float y,float w,float h) {} }
 public enum RenderTextureFormat { ARGB32 }
 public enum RenderTextureReadWrite { Linear, sRGB }
 public enum ColorSpace { Gamma, Linear }
 public class RenderTexture : Texture {
  public static RenderTexture active;
  public static RenderTexture GetTemporary(int a,int b,int c,RenderTextureFormat d,RenderTextureReadWrite e) => new();
  public static void ReleaseTemporary(RenderTexture t) {}
 }
 public static class QualitySettings { public static ColorSpace activeColorSpace; }
 public static class GL { public static bool sRGBWrite; }
 public static class Graphics { public static void Blit(Texture source,RenderTexture dest) {} }
}

namespace CostaLivre
{
 public static class CostaHudLayout {
   public enum Plataforma { Padrao, Xbox }
   public static Plataforma Atual;
 }
}
