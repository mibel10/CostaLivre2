using System.Text.Json;
using UnityEngine;
using CostaLivre;

namespace UnityEngine
{
    internal static class PlayerPrefs
    {
        public static bool HasKey(string chave) => false;
        public static string GetString(string chave, string padrao) => padrao;
        public static float GetFloat(string chave, float padrao) => padrao;
        public static int GetInt(string chave, int padrao) => padrao;
    }
}
namespace UnityEngine.AI
{
    internal sealed class NavMeshObstacle { public bool enabled; }
}

internal static class Prova
{
    private static string Livro => CostaSlots.ArquivoDoSaldo(0);
    private static string Preferencias => Path.Combine(Application.persistentDataPath, "CostaPreferencias-v1");
    private static FileStream Travar(string arquivo) => File.Open(arquivo, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

    private static void Exigir(bool condicao, string motivo)
    {
        if (!condicao) throw new InvalidOperationException(motivo);
    }

    private static byte[] Dados(int saldo, int itens)
    {
        var dados = new
        {
            versao = 1,
            valores = new object[] {
                new { chave = "CostaCredits", tipo = 1, inteiro = saldo },
                new { chave = "CostaBag", tipo = 3, texto = itens.ToString() },
                new { chave = "CostaOwned", tipo = 1, inteiro = itens },
                new { chave = "CostaCompleted", tipo = 1, inteiro = itens }
            }
        };
        // O motor de teste ignora propriedades somente leitura. Não deixar
        // que tipos anônimos virem [{},{}] e ocultem a geração realmente válida.
        return JsonSerializer.SerializeToUtf8Bytes(dados);
    }

    private static void EscreverLivro(string caminho, int saldo)
    {
        var conta = new CostaLedger.Account { key = "solo", cash = saldo, versaoNarrativa = 1,
            soloMigrated = true, soloBag = new int[CostaBag.Catalog.Length] };
        conta.soloBag[0] = 3;
        File.WriteAllText(caminho, JsonSerializer.Serialize(new { version = 1, accounts = new[] { conta } },
            new JsonSerializerOptions { IncludeFields = true }));
    }

    private static void PrepararPreferencias(int geracao, bool reserva, bool migrado)
    {
        var armazenamento = new CostaArquivoTransacional(Preferencias);
        Exigir(armazenamento.Gravar(Dados(101, 1)) && armazenamento.Gravar(Dados(103, 3)), "gravações iniciais");
        if (migrado) EscreverLivro(Livro, 103);
        string alvo = Preferencias + "." + geracao;
        if (reserva)
        {
            File.Move(alvo, alvo + ".anterior");
            alvo += ".anterior";
        }
        var salvo = File.ReadAllBytes(alvo);
        CostaJobs jogo;
        using (Travar(alvo))
        {
            jogo = new CostaJobs();
            Exigir(CostaPreferencias.SomenteNestaSessao, "não percebeu a falha de leitura");
            CostaPreferencias.SetInt("VolumeLocal", 73);
            if (!migrado)
                Exigir(!new CostaJobs().PodeAbrirSlot, "reabertura com trava ainda ativa");
        }
        if (migrado)
        {
            Exigir(jogo.PodeAbrirSlot && jogo.Credits == 103 && jogo.Bag.Count == 3, "travou uma conta já migrada");
        }
        else
        {
            Exigir(!jogo.PodeAbrirSlot && jogo.SlotRequerReleitura && !jogo.Ledger.Disponivel,
                "migração de dinheiro ou mochila permitida com preferências incompletas");
            var reaberto = new CostaJobs();
            Exigir(reaberto.PodeAbrirSlot && reaberto.Credits == 103 && reaberto.Bag.Count == 3 &&
                reaberto.Account.properties == 3 && reaberto.Account.completedJobs == 3,
                "reabertura no mesmo processo ainda usa dados antigos");
            Exigir(!jogo.Ledger.SaveSolo(jogo.Account, 1) &&
                !jogo.Ledger.Apply(jogo.Account, CostaLedger.Operation.Reward, 1), "livro anterior pode gravar");
            Exigir(!new CostaArquivoTransacional(Livro).TemArquivos, "materializou dados antigos");
        }
        CostaPreferencias.Encerrar();
        Exigir(CostaPreferencias.GetInt("VolumeLocal") == 73 && CostaPreferencias.SomenteNestaSessao,
            "migração alterou as opções locais da sessão");
        Exigir(File.ReadAllBytes(alvo).SequenceEqual(salvo), "preferência alterada");
        Exigir(CostaSlots.Selecionar(1), "não selecionou um slot independente");
        CostaSlots.AtivarSelecionado();
        var outro = new CostaJobs();
        Exigir(outro.PodeAbrirSlot && outro.Ledger.SaveSolo(outro.Account, 2), "slot independente bloqueado");
        Exigir(CostaSlots.Selecionar(0), "não retornou ao legado");
        CostaPreferencias.Encerrar();
    }

    private static void PrepararLegado(string caso)
    {
        bool antigo = caso == "old";
        bool invalido = caso == "invalido";
        if (!antigo) EscreverLivro(Livro, 103);
        EscreverLivro(Livro + ".old", antigo || invalido ? 103 : 101);
        if (invalido)
        {
            File.WriteAllText(Livro, "{\"version\":2,\"accounts\":[]}");
            Exigir(new CostaJobs().Credits == 103, "perdeu o fallback de livro reconhecidamente inválido");
            return;
        }
        string alvo = antigo ? Livro + ".old" : Livro;
        var salvo = File.ReadAllBytes(alvo);
        using (Travar(alvo))
        {
            var jogo = new CostaJobs();
            Exigir(!jogo.PodeAbrirSlot && !jogo.Ledger.Disponivel && jogo.SlotRequerReleitura,
                "abriu uma geração incerta do livro em migração");
            Exigir(!jogo.Ledger.SaveSolo(jogo.Account, 1), "gravou sobre leitura incerta");
        }
        Exigir(File.ReadAllBytes(alvo).SequenceEqual(salvo), "o livro original mudou");
    }

    private static void Reabrir()
    {
        var jogo = new CostaJobs();
        Exigir(CostaSlots.Atual == 0 && jogo.PodeAbrirSlot && jogo.Credits == 103 && jogo.Bag.Count == 3,
            "a reabertura não recuperou o saldo e a mochila mais recentes");
        Exigir(jogo.Ledger.SaveSolo(jogo.Account, 1), "não retomou gravações");
        var final = new CostaJobs();
        Exigir(final.PodeAbrirSlot && final.Credits == 104 && final.Bag.Count == 3, "não persistiu a migração íntegra");
    }

    public static int Main(string[] args)
    {
        try
        {
            // O chamador cria uma pasta descartável por cenário e reinicia o
            // processo para que nenhuma preferência estática esconda a leitura.
            var pasta = new DirectoryInfo(Environment.CurrentDirectory);
            Exigir(args.Length > 0 && pasta.Parent?.Name.StartsWith("costa-migracao-", StringComparison.Ordinal) == true &&
                pasta.Parent.Parent?.FullName == Path.TrimEndingDirectorySeparator(Path.GetTempPath()) &&
                int.TryParse(pasta.Name, out _), "Execute apenas pelo validar.py em diretório temporário.");
            Application.persistentDataPath = pasta.FullName;
            if (args[0] == "reabrir") Reabrir();
            else if (args[0] == "prefs") PrepararPreferencias(int.Parse(args[1]), args[2] == "reserva", args[3] == "migrado");
            else PrepararLegado(args[0]);
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }
}
