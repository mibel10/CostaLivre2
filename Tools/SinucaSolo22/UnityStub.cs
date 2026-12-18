namespace CostaLivre { internal static class CostaText {internal static string L(string en, string pt)=>pt;} }
namespace UnityEngine {
public struct Vector2 {
public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;}
public static Vector2 zero=>new(0,0);
public float sqrMagnitude=>x*x+y*y; public float magnitude=>System.MathF.Sqrt(sqrMagnitude);
public static Vector2 operator +(Vector2 a,Vector2 b)=>new(a.x+b.x,a.y+b.y);
public static Vector2 operator -(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);
public static Vector2 operator *(Vector2 a,float b)=>new(a.x*b,a.y*b);
public static Vector2 operator *(float b,Vector2 a)=>a*b;
public static Vector2 operator /(Vector2 a,float b)=>new(a.x/b,a.y/b);
public static float Dot(Vector2 a,Vector2 b)=>a.x*b.x+a.y*b.y;
}
public static class Mathf {public const float PI=System.MathF.PI;public static float Cos(float x)=>System.MathF.Cos(x); public static float Sin(float x)=>System.MathF.Sin(x);public static float Abs(float x)=>System.MathF.Abs(x);public static float Min(float a,float b)=>System.MathF.Min(a,b);public static float Max(float a,float b)=>System.MathF.Max(a,b);public static int Max(int a,int b)=>System.Math.Max(a,b);public static float Clamp(float x,float a,float b)=>System.Math.Clamp(x,a,b);public static int Clamp(int x,int a,int b)=>System.Math.Clamp(x,a,b);}}
