using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using CostaLivre;

internal static class PreferenciasAposLeituraIncerta
{
    internal static void Testar(Action<bool, string> verificar)
    {
        using var pasta = new PastaTemporaria();
        UnityEngine.Application.persistentDataPath = pasta.Nome;
        string caminho = Path.Combine(pasta.Nome, "CostaPreferencias-v1");
        var armazenamento = new CostaArquivoTransacional(caminho);
        byte[] Dado(int v) => Encoding.UTF8.GetBytes(
            "{\"versao\":1,\"valores\":[{\"chave\":\"Teste\",\"tipo\":1,\"inteiro\":" + v + "}]}");
        verificar(armazenamento.Gravar(Dado(30)) && armazenamento.Gravar(Dado(60)), "duas revisões de preferência");
        byte[] anterior = File.ReadAllBytes(caminho + ".0"), atual = File.ReadAllBytes(caminho + ".1");
        using (new FileStream(caminho + ".1", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            verificar(CostaPreferencias.SomenteNestaSessao && CostaPreferencias.GetInt("Teste") == 30,
                "falha de leitura deixa aplicar a cópia antiga só nesta sessão");
        CostaPreferencias.SetInt("Teste", 90);
        for (int i = 0; i < 6; i++)
        {
            UnityEngine.Time.realtimeSinceStartup += 8;
            CostaPreferencias.Atualizar();
        }
        CostaPreferencias.Encerrar();
        verificar(CostaPreferencias.GetInt("Teste") == 90 && UnityEngine.Debug.Avisos == 1 &&
            File.ReadAllBytes(caminho + ".0").SequenceEqual(anterior) &&
            File.ReadAllBytes(caminho + ".1").SequenceEqual(atual),
            "mudança em memória, sem retry nem sobrescrita");
        verificar(new CostaArquivoTransacional(caminho).Ler(x => x).SequenceEqual(Dado(60)),
            "nova abertura lê a geração correta");
        Console.WriteLine("Preferências reais: fallback de sessão, 6 intervalos de tentativa e disco intacto.");
    }

    private sealed class PastaTemporaria : IDisposable
    {
        internal readonly string Nome = Directory.CreateTempSubdirectory("costa-prefs-teste-").FullName;
        public void Dispose() => Directory.Delete(Nome, recursive: true);
    }
}

// Somente o relógio, as preferências legadas e a serialização da Unity são
// substituídos. A entrada e o fluxo de gravação vêm de CostaPreferencias.cs.
namespace UnityEngine
{
    internal static class Application { internal static string persistentDataPath; }
    internal static class Time { internal static float realtimeSinceStartup; }
    internal static class Debug { internal static int Avisos; public static void LogWarning(string _) => Avisos++; }
    internal static class PlayerPrefs
    {
        public static bool HasKey(string _) => false;
        public static int GetInt(string _, int padrao) => padrao;
        public static float GetFloat(string _, float padrao) => padrao;
        public static string GetString(string _, string padrao) => padrao;
    }
    internal static class JsonUtility
    {
        private static readonly JsonSerializerOptions Opcoes = new() { IncludeFields = true };
        public static T FromJson<T>(string json) => JsonSerializer.Deserialize<T>(json, Opcoes);
        public static string ToJson<T>(T objeto) => JsonSerializer.Serialize(objeto, Opcoes);
    }
}
