using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal static class CostaSlots
    {
        internal const int Quantidade = 3;
        // Slot e confiança pertencem à mesma leitura feita na abertura da cena.
        // A seleção não muda enquanto o livro e as chaves desta cena estão abertos.
        private static (int Slot, bool Insegura, bool Corrompida)? selecaoAtiva;
        private static readonly object gravacaoPrevia = new();
        private static readonly long[] pedidosPrevia = new long[Quantidade];
        private static (int Slot, bool Insegura, bool Corrompida) SelecaoAtiva => selecaoAtiva ??= LerSelecionado();
        internal static int Atual => SelecaoAtiva.Slot;
        internal static bool SelecaoInsegura => SelecaoAtiva.Insegura;
        internal static bool SelecaoCorrompida => SelecaoAtiva.Corrompida;
        private static string Raiz => Application.persistentDataPath;
        private static CostaArquivoTransacional Selecao() => new(Path.Combine(Raiz, "CostaSlotSelecionado"));

        internal static string ArquivoDoSaldo(int slot) => Path.Combine(Raiz,
            slot == 0 ? "CostaBank-v1.json" : $"CostaBank-solo-{slot + 1}.json");

        private static (int Slot, bool Insegura, bool Corrompida) LerSelecionado() => LerSelecionado(Selecao());

        internal static (int Slot, bool Insegura, bool Corrompida) LerSelecionado(CostaArquivoTransacional arquivo)
        {
            byte[] lido = arquivo.Ler(ValidarSelecao);
            // Sem histórico é o primeiro uso; histórico inválido pede escolha
            // explícita. Não abrir silenciosamente outro perfil como se fosse o anterior.
            bool corrompida = !arquivo.LeituraInsegura && lido == null && arquivo.EncontrouGeracao;
            return (lido?[0] ?? 0, arquivo.LeituraInsegura || corrompida, corrompida);
        }

        private static byte[] ValidarSelecao(byte[] dados) =>
            dados.Length == 1 && dados[0] < Quantidade ? dados : null;

        internal static void AtivarSelecionado() => selecaoAtiva = LerSelecionado();

        internal static bool RecuperarSelecao(int slot) => RecuperarSelecao(Selecao(), slot);

        internal static bool RecuperarSelecao(CostaArquivoTransacional arquivo, int slot)
        {
            if (slot is < 0 or >= Quantidade) return false;
            // Só substitua o seletor inválido que a tela pediu para reparar, não
            // uma seleção válida criada por outra janela depois da abertura.
            return LerSelecionado(arquivo).Corrompida && arquivo.Gravar(new[] { (byte)slot });
        }

        internal static bool Selecionar(int slot)
        {
            if (slot is < 0 or >= Quantidade)
                return false;
            var arquivo = Selecao();
            arquivo.Ler(ValidarSelecao);
            return !arquivo.LeituraInsegura && arquivo.Gravar(new[] { (byte)slot });
        }

        internal static string ChaveProgresso(string chave) => Atual == 0 ? chave : $"CostaSlot{Atual + 1}.{chave}";

        internal static bool TemCampanha(CostaLedger.Account conta) =>
            !string.IsNullOrEmpty(conta?.campaign?.node) || conta?.checkpoint != null;

        internal enum Retomada { Nenhuma, Campanha, Livre, Frete }

        // Um autosave periódico grava só a posição. Não substitui uma execução em curso.
        // O jogador pode, no entanto, ter escolhido explicitamente Modo livre no menu.
        internal static bool GuardaEtapa(CostaCheckpoint ponto) =>
            ponto != null && (ponto.operacaoSalva || ponto.atObjective ||
                ponto.execution != null && ponto.execution.node == ponto.node &&
                ponto.execution.stage > 0 && ponto.execution.version == CostaCampaignExecution.Version &&
                ponto.execution.outcome is CostaCampaignExecution.Outcome.Active or CostaCampaignExecution.Outcome.Ready &&
                System.Guid.TryParseExact(ponto.execution.runId, "N", out _));

        internal static (Retomada Modo, CostaCheckpoint Ponto, long Utc) Continuacao(CostaLedger.Account conta)
        {
            if (conta == null)
                return default;
            var campanha = conta.checkpoint;
            if (campanha?.Valid(conta.campaign?.node ?? campanha.node) != true)
                campanha = null;
            var livre = conta.retomadaLivre;
            if (livre?.Valid(CostaCheckpoint.Livre) != true)
                livre = null;
            long dataLivre = livre?.gravadoEmUtc ?? 0;
            long dataCampanha = campanha?.gravadoEmUtc ?? 0;
            // A data ausente mantém a prioridade legada apenas se as demais também não têm data.
            (long Ordem, long Utc) chaveLivre = (System.Math.Max(livre?.ordemGravacao ?? 0, 0), dataLivre);
            (long Ordem, long Utc) chaveCampanha = (System.Math.Max(campanha?.ordemGravacao ?? 0, 0), dataCampanha);
            (long Ordem, long Utc) chaveFrete = (System.Math.Max(conta.ultimoFreteOrdemGravacao, 0), conta.ultimoFreteGravadoEmUtc);
            if (conta.ultimoFrete == 1 && chaveFrete.CompareTo(chaveLivre) >= 0 && chaveFrete.CompareTo(chaveCampanha) >= 0)
                return (Retomada.Frete, null, conta.ultimoFreteGravadoEmUtc);
            if (livre != null && (livre.modoLivreEscolhido || !GuardaEtapa(campanha)) &&
                (campanha == null || chaveLivre.CompareTo(chaveCampanha) >= 0))
                return (Retomada.Livre, livre, livre.gravadoEmUtc);
            if (campanha != null || !string.IsNullOrEmpty(conta.campaign?.node))
                return (Retomada.Campanha, campanha, campanha?.gravadoEmUtc ?? 0);
            return default;
        }

        internal static string TempoDesdeGravacao(long gravado, long agora)
        {
            if (gravado <= 0 || gravado > agora)
                return L("Save time unavailable", "Horário da gravação indisponível");
            long minutos = (agora - gravado) / 60;
            if (minutos < 1)
                return L("Saved just now", "Salvo agora");
            if (minutos < 60)
                return L($"Saved {minutos} min ago", $"Salvo há {minutos} min");
            if (minutos < 1440)
                return L($"Saved {minutos / 60} h ago", $"Salvo há {minutos / 60} h");
            return L($"Saved {minutos / 1440} d ago", $"Salvo há {minutos / 1440} d");
        }

        internal static string Local(CostaLedger.Account conta)
        {
            var checkpoint = Continuacao(conta).Ponto;
            return checkpoint != null ? CostaCity.RegionName(checkpoint.position) : "";
        }

        internal static string Resumir(CostaLedger.Account conta, CostaCampaign campanha)
        {
            if (conta == null)
                return L("Empty slot", "Slot vazio");
            int porcentagem = campanha.PorcentagemPrincipal(conta.campaign);
            string regiao = Local(conta);
            string progresso = L($"Main story {porcentagem}%", $"Campanha principal {porcentagem}%");
            return regiao.Length > 0 ? progresso + "  ·  " + regiao : progresso;
        }

        private static CostaArquivoTransacional ArquivoDaPrevia(int slot) =>
            new(Path.Combine(Raiz, $"CostaPrevia-v2-solo-{slot + 1}"));

        // A imagem só é exibida se corresponder ao checkpoint realmente selecionado em Continuar.
        private static byte[] IdentidadeDaPrevia(CostaCheckpoint ponto)
        {
            if (ponto == null || ponto.gravadoEmUtc <= 0 || string.IsNullOrEmpty(ponto.node))
                return null;
            using var dados = new MemoryStream();
            using var writer = new BinaryWriter(dados);
            writer.Write(ponto.gravadoEmUtc);
            writer.Write(ponto.node);
            writer.Write(ponto.position.x);
            writer.Write(ponto.position.y);
            writer.Write(ponto.position.z);
            writer.Write(ponto.yaw);
            return dados.ToArray();
        }

        internal static Task<bool> GravarPrevia(int slot, CostaCheckpoint ponto, byte[] jpeg)
        {
            byte[] prefixo = IdentidadeDaPrevia(ponto);
            if (slot is < 0 or >= Quantidade || prefixo == null || jpeg == null || ValidarPrevia(jpeg) == null)
                return Task.FromResult(false);
            byte[] registro = new byte[prefixo.Length + jpeg.Length];
            System.Buffer.BlockCopy(prefixo, 0, registro, 0, prefixo.Length);
            System.Buffer.BlockCopy(jpeg, 0, registro, prefixo.Length, jpeg.Length);
            var arquivo = ArquivoDaPrevia(slot);
            long pedido = Interlocked.Increment(ref pedidosPrevia[slot]);
            return Task.Run(() =>
            {
                lock (gravacaoPrevia)
                {
                    // O agendador não garante a ordem das tarefas. Uma prévia
                    // atrasada não deve sobrescrever a mais nova deste slot.
                    if (pedido != Volatile.Read(ref pedidosPrevia[slot]))
                        return false;
                    arquivo.Ler(dados => dados);
                    return arquivo.Gravar(registro);
                }
            });
        }

        internal static Texture2D LerPrevia(int slot, CostaCheckpoint ponto)
        {
            byte[] prefixo = IdentidadeDaPrevia(ponto);
            if (prefixo == null)
                return null;
            byte[] jpeg = ArquivoDaPrevia(slot).Ler(dados => ExtrairPrevia(dados, prefixo));
            if (jpeg == null)
                return null;
            var textura = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (textura.LoadImage(jpeg, markNonReadable: true))
                return textura;
            Object.Destroy(textura);
            return null;
        }

        private static byte[] ExtrairPrevia(byte[] dados, byte[] prefixo)
        {
            int tamanho = dados.Length - prefixo.Length;
            if (tamanho is <= 4 or > 192 * 1024)
                return null;
            for (int i = 0; i < prefixo.Length; i++)
                if (dados[i] != prefixo[i])
                    return null;
            byte[] imagem = new byte[tamanho];
            System.Buffer.BlockCopy(dados, prefixo.Length, imagem, 0, tamanho);
            return ValidarPrevia(imagem);
        }

        internal static byte[] ValidarPrevia(byte[] bytes) =>
            bytes.Length is > 4 and <= 192 * 1024 && bytes[0] == 0xff && bytes[1] == 0xd8 &&
            bytes[^2] == 0xff && bytes[^1] == 0xd9 ? bytes : null;
    }
}
