// APIs mínimas de preferências para rodar o agendador de produção sem Unity.
// A serialização abaixo não é a JsonUtility nativa.
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace UnityEngine
{
    internal static class Application { internal static string persistentDataPath; }
    internal static class Time { internal static float realtimeSinceStartup; }
    internal static class Debug { internal static void LogWarning(string message) { } }
    internal static class PlayerPrefs
    {
        private static readonly Dictionary<string,object> Values=new();
        internal static bool HasKey(string key)=>Values.ContainsKey(key);
        internal static int GetInt(string k,int d)=>Values.TryGetValue(k,out var v)&&v is int i?i:d;
        internal static float GetFloat(string k,float d)=>Values.TryGetValue(k,out var v)&&v is float f?f:d;
        internal static string GetString(string k,string d)=>Values.TryGetValue(k,out var v)&&v is string s?s:d;
    }
    internal static class JsonUtility
    {
        private static readonly JsonSerializerOptions Options=OptionsForTest();
        private static JsonSerializerOptions OptionsForTest()
        {
            var r=new DefaultJsonTypeInfoResolver();
            r.Modifiers.Add(t=>{
                if(t.Kind==JsonTypeInfoKind.Object && t.CreateObject==null)
                    t.CreateObject=()=>Activator.CreateInstance(t.Type,nonPublic:true);
            });
            return new JsonSerializerOptions {IncludeFields=true,TypeInfoResolver=r};
        }
        internal static string ToJson(object value)=>JsonSerializer.Serialize(value,Options);
        internal static T FromJson<T>(string value)
        {
            try{return JsonSerializer.Deserialize<T>(value,Options);}
            catch(JsonException e){throw new ArgumentException("invalid",e);}
        }
    }
}
