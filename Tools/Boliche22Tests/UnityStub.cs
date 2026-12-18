using System;
namespace UnityEngine
{
internal struct Vector2 {internal float x,y;internal Vector2(float a,float b){x=a;y=b;}}
internal static class Mathf
{
internal static float Min(float a,float b)=>MathF.Min(a,b);
internal static float Abs(float x)=>MathF.Abs(x);
internal static float Clamp01(float v)=>Math.Clamp(v,0,1);
internal static float Lerp(float a,float b,float v)=>a+(b-a)*Math.Clamp(v,0,1);
}
namespace InputSystem {}
}
namespace CostaLivre {internal static class CostaText {}}
