using System.Text;
using System.Text.Json.Nodes;
using CostaLivre;
using UnityEngine;

internal static class Prova
{
    private const string Id = "servico-temporario-17";
    private static int SaldoBase(int slot) => 103 + slot * 277;
    private static string Caminho(int slot) => Path.Combine(Application.persistentDataPath,
        slot == 0 ? "CostaBank-v1.json" : $"CostaBank-solo-{slot + 1}.json");

    private static void Verificar(bool condicao, string mensagem)
    {
        if (!condicao) throw new InvalidOperationException(mensagem);
    }

    private static void Marco(string fase)
    {
        Console.WriteLine("READY " + fase);
        Console.Out.Flush();
        Console.ReadLine();
    }

    private static void Sidecar(string path, bool pago)
    {
        // Só a fronteira separada a demonstrar, não um formato de produção.
        using var f = new FileStream(path + ".sidecar-prova", FileMode.Create, FileAccess.Write, FileShare.None);
        byte[] dados = Encoding.UTF8.GetBytes($$"""{"id":"{{Id}}","quitado":{{(pago ? "true" : "false")}}}""");
        f.Write(dados);
        f.Flush(flushToDisk: true);
    }

    public static int Main(string[] args)
    {
        var dir = new DirectoryInfo(Environment.CurrentDirectory);
        Verificar(dir.Parent?.Name.StartsWith("costa-versoes-", StringComparison.Ordinal) == true &&
            string.Equals(dir.Parent.Parent?.FullName, Path.TrimEndingDirectorySeparator(Path.GetTempPath()),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) &&
            int.TryParse(dir.Name, out _), "Somente a raiz descartável criada pela bancada.");
        Application.persistentDataPath = dir.FullName;
        int slot = int.Parse(args[1]);
        Verificar(slot is >= 0 and < 3, "slot fora da bancada");
        string path = Caminho(slot);
        string fase = args[0];

        // A mesma fronteira escrita pelos patches atuais de save, não um emulador de selos.
        if (fase is "novo-v2" or "novo-opcional" or "repete-v2" or "nova-autoridade")
        {
            int versao = fase == "novo-opcional" ? 1 : 2;
            var fonte = new CostaArquivoTransacional(path);
            var book = fonte.Ler(dados => JsonNode.Parse(dados)?.AsObject());
            Verificar(book != null, "livro a converter");
            if (fase != "repete-v2")
            {
                var conta = book["accounts"]![0]!.AsObject();
                conta["cash"] = conta["cash"]!.GetValue<int>() + 40;
                conta["soloBag"]![0] = 4;
                book["version"] = versao;
                book["recibosServicoTeste"] = new JsonArray(new JsonObject
                    { ["id"] = Id, ["quitado"] = true, ["valor"] = 40 });
            }
            var destino = fonte;
            if (fase == "nova-autoridade")
            {
                destino = new CostaArquivoTransacional(path + ".isolado-prova");
                Verificar(destino.Ler(x => x) == null, "migração não deve substituir nova autoridade");
            }
            Verificar(destino.Gravar(Encoding.UTF8.GetBytes(book.ToJsonString())), "publicação de livro candidato");
            return 0;
        }
        if (fase is "marca-pendente" or "marca-antes")
        {
            Sidecar(path, fase == "marca-antes");
            if (fase == "marca-antes") Marco(fase);
            return 0;
        }

        var ledger = new CostaLedger(path);
        var a = ledger.ContaSoloExistente;
        switch (fase)
        {
            case "base":
                Verificar(a == null && ledger.Disponivel, "somente slot descartável vazio");
                a = ledger.Get("solo", SaldoBase(slot));
                int[] itens = new int[CostaBag.Catalog.Length];
                itens[0] = 3;
                ledger.MigrateSolo(a, 2, 3, 9, itens);
                for (int i = 0; i < int.Parse(args[2]); i++)
                    Verificar(ledger.SaveSolo(a), "publica base antiga");
                return 0;
            case "estado":
                Console.WriteLine($"{ledger.Disponivel}:{a?.cash ?? -1}:{a?.soloBag[0] ?? -1}");
                return 0;
            case "obsoleto":
                Verificar(a != null && ledger.Disponivel, "abre antes de B publicar");
                Marco(fase);
                Verificar(!ledger.SaveSolo(a, 7) && a.cash == SaldoBase(slot), "A obsoleto é recusado");
                return 0;
            case "saldo":
                if (a == null)
                {
                    a = ledger.Get("solo", SaldoBase(slot));
                    ledger.MigrateSolo(a, 0, 0, 0, new int[CostaBag.Catalog.Length]);
                }
                bool gravado = ledger.SaveSolo(a, int.Parse(args[2]));
                Verificar(gravado == bool.Parse(args[3]), "resultado da gravação A");
                return 0;
            case "credito-antes":
                Verificar(a != null && ledger.Apply(a, CostaLedger.Operation.Reward, 40), "crédito publicado");
                Marco(fase);
                return 0;
            case "reenvio-prova":
                if (JsonNode.Parse(File.ReadAllText(path + ".sidecar-prova"))?["quitado"]?.GetValue<bool>() == true)
                    return 0;
                Verificar(a != null && ledger.Apply(a, CostaLedger.Operation.Reward, 40), "sidecar induziu reenvio");
                Sidecar(path, true);
                return 0;
            case "girar":
                for (int i = 0; i < 12; i++)
                    Verificar(a != null && ledger.Apply(a, CostaLedger.Operation.Reward, 1), "rotação de duas gerações e histórico");
                return 0;
        }
        throw new InvalidOperationException("modo desconhecido");
    }
}
