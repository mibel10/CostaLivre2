using System;
using System.Net;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Reflection;
using UnityEngine;

namespace CostaLivre
{
    // Somente neste executável: não lê preferências, saves ou contas de jogo.
    internal sealed class CostaPreferencias
    {
        internal static bool SomenteNestaSessao => true;
        internal static CostaPreferencias FonteParaMigracao() => null;
        internal int LerInt(string k, int d=0) => d;
        internal string LerString(string k, string d="") => d;
        internal static void Atualizar(bool interrompendo=false) { }
        internal static void Encerrar() { }
        internal static void Save() { }
        internal static bool HasKey(string k) => false;
        internal static void DeleteKey(string k) { }
        internal static int GetInt(string k,int d=0) => d;
        internal static void SetInt(string k,int v) { }
        internal static string GetString(string k,string d="") => d;
        internal static void SetString(string k,string v) { }
        internal static float GetFloat(string k,float d=0) => d;
        internal static void SetFloat(string k,float v) { }
    }

    internal static class JsonUtility
    {
        private static readonly JsonSerializerOptions opcoes = Configurar();
        private static JsonSerializerOptions Configurar()
        {
            var tipos = new DefaultJsonTypeInfoResolver();
            tipos.Modifiers.Add(info =>
            {
                if (info.Kind != JsonTypeInfoKind.Object) return;
                for (int i = info.Properties.Count - 1; i >= 0; i--)
                    if (info.Properties[i].AttributeProvider is not FieldInfo campo ||
                        campo.IsDefined(typeof(NonSerializedAttribute), false))
                        info.Properties.RemoveAt(i);
            });
            return new JsonSerializerOptions { TypeInfoResolver = tipos, IncludeFields = true };
        }

        internal static string ToJson(object o, bool prettyPrint = false) => JsonSerializer.Serialize(o, opcoes);
        internal static T FromJson<T>(string s)
        {
            try { return JsonSerializer.Deserialize<T>(s, opcoes); }
            catch (JsonException e) { throw new ArgumentException("JSON inválido", e); }
        }
    }

    internal sealed partial class CostaLedger
    {
        private static class Debug
        {
            internal static void LogWarning(string mensagem)
            {
                if (mensagem != "Não foi possível gravar o progresso de Costa Livre." &&
                    mensagem != "Nenhum save válido de Costa Livre. Os arquivos foram preservados.")
                    throw new InvalidOperationException(mensagem);
            }
        }
    }

    internal sealed partial class CostaSession
    {
        private static class Time
        {
            public static float realtimeSinceStartup;
            public static float time => realtimeSinceStartup;
            public static float unscaledTime => realtimeSinceStartup;
            public static double realtimeSinceStartupAsDouble => realtimeSinceStartup;
            public static double unscaledTimeAsDouble => realtimeSinceStartup;
        }

        private static class Application
        {
            public static string persistentDataPath;
            public static NetworkReachability internetReachability => NetworkReachability.NotReachable;
            public static bool isMobilePlatform => false;
        }

        // IPAddress.Any da criação LAN fica sempre restrito a loopback, porta efêmera.
        private sealed class TcpListener : System.Net.Sockets.TcpListener
        {
            public TcpListener(IPAddress _, int porta) : base(IPAddress.Loopback, 0) { }
        }

        private static class CostaRoomBrowser
        {
            internal static void BroadcastHost(params object[] args) => throw new InvalidOperationException("Publicação desativada");
            // Só o ensaio de ciclo LAN pode capturar um aviso, sem enviar UDP
            // público. Todos os outros testes continuam falhando se tentarem.
            internal static Action<int,int,string> CapturarEncerramentoLan;
            internal static void BroadcastClosedLan(int porta,int protocolo,string instancia)
            {
                if(CapturarEncerramentoLan==null)throw new InvalidOperationException("Publicação desativada");
                CapturarEncerramentoLan(porta,protocolo,instancia);
            }
        }

        private static class PlayerPrefs
        {
            internal static int jogador;
            private static readonly Dictionary<(int, string), string> dados = new();
            internal static string GetString(string k, string d) => dados.GetValueOrDefault((jogador, k), d);
            internal static void SetString(string k, string v) => dados[(jogador, k)] = v;
            internal static void DeleteKey(string k) => dados.Remove((jogador, k));
            internal static void Save() { }
        }

        private static class UnityEngine
        {
            internal static class Random
            {
                private static readonly System.Random sorteio = new(17);
                internal static int Range(int a,int b) => sorteio.Next(a,b);
                internal static float value => sorteio.NextSingle();
            }
        }

        private static class HarborBlockout { internal static readonly Vector3 Safehouse = new(-20,0,-11); }
        private static class CostaRefugios { internal static bool Dentro(Vector3 p) => false; }

        private static class Physics
        {
            internal const int DefaultRaycastLayers = -5;
            internal static void SyncTransforms() { }
            internal static bool CheckCapsule(Vector3 a, Vector3 b, float r, int mascara, QueryTriggerInteraction q) => false;
            internal static bool VagasBloqueadas;
            internal static float PisoDoEnsaio;
            internal static bool CheckBox(Vector3 centro, Vector3 tamanho, Quaternion rotacao, int mascara, QueryTriggerInteraction q) =>
                VagasBloqueadas;
            internal static bool Raycast(Vector3 o, Vector3 d, out RaycastHit hit, float alcance, int mascara, QueryTriggerInteraction q)
            {
                hit = new RaycastHit { normal = Vector3.up, point = new Vector3(o.x, PisoDoEnsaio, o.z) };
                return d == Vector3.down && o.y >= PisoDoEnsaio && o.y - PisoDoEnsaio <= alcance;
            }
            internal static RaycastHit[] RaycastAll(params object[] args) => throw new NotSupportedException();
            internal static bool CapsuleCast(Vector3 a, Vector3 b, float r, Vector3 d, out RaycastHit hit, float alcance, int mascara, QueryTriggerInteraction q)
            { hit = default; return false; }
            internal static bool SphereCast(Vector3 a, float r, Vector3 d, out RaycastHit hit, float alcance, int mascara, QueryTriggerInteraction q)
            { hit = default; return false; }
            internal static bool Linecast(Vector3 a, Vector3 b, out RaycastHit hit, int mascara, QueryTriggerInteraction q)
            { hit = default; return false; }
            internal static bool LajeFurtivaDoEnsaio;
            internal static bool Linecast(Vector3 a, Vector3 b, int mascara, QueryTriggerInteraction q) =>
                LajeFurtivaDoEnsaio && Mathf.Abs(a.y - b.y) > 2.05f;
        }
    }
}
