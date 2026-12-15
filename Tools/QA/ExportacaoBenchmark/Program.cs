using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using CostaLivre;

string raiz = Path.Combine(Path.GetTempPath(), "costa-exportacao-" + Guid.NewGuid().ToString("N"));
const string json = "{\"etapa\":\"medição concluída\",\"fps\":43.25}";
int verificacoes = 0;
void Conferir(bool condicao)
{
    if (!condicao) throw new InvalidOperationException("Falhou na verificação " + (verificacoes + 1));
    verificacoes++;
}
try
{
    string destino = Path.Combine(raiz, "Benchmarks", "resultado.json");
    string pasta = Path.GetDirectoryName(destino);
    Conferir(!CostaExportacaoBenchmark.Publicar(destino, json, (temp, final) =>
    {
        Conferir(final == destino && !File.Exists(final));
        Conferir(File.ReadAllText(temp) == json);
        Conferir(Directory.GetFiles(pasta, "*.json").Length == 0);
        throw new IOException("Falha simulada antes da publicação.");
    }));
    Conferir(!File.Exists(destino) && Directory.GetFiles(pasta).Length == 0);
    Conferir(CostaExportacaoBenchmark.Publicar(destino, json));
    using (var doc = JsonDocument.Parse(File.ReadAllBytes(destino)))
        Conferir(doc.RootElement.GetProperty("etapa").GetString() == "medição concluída");
    Conferir(!CostaExportacaoBenchmark.Publicar(destino, "{}"));
    Conferir(File.ReadAllText(destino) == json && Directory.GetFiles(pasta).Length == 1);
    var resultados = new bool[20];
    Parallel.For(0, resultados.Length, i =>
        resultados[i] = CostaExportacaoBenchmark.Publicar(Path.Combine(pasta, "paralelo-" + i + ".json"), json));
    for (int i = 0; i < resultados.Length; i++)
        Conferir(resultados[i] && File.ReadAllText(Path.Combine(pasta, "paralelo-" + i + ".json")) == json);
    Conferir(Directory.GetFiles(pasta, "*.partial").Length == 0);
    Conferir(!CostaExportacaoBenchmark.Publicar(Path.Combine(destino, "sem-pasta.json"), json));
    Console.WriteLine($"{verificacoes} verificações da exportação em disco local; sem Unity ou aparelho.");
}
finally { if (Directory.Exists(raiz)) Directory.Delete(raiz, true); }
