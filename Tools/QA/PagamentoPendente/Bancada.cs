using CostaLivre;
using UnityEngine;
using Fase = CostaLivre.CostaLedger.EstadoOperacao;
using Escrita = CostaLivre.CostaArquivoTransacional.Gravacao;
using Tipo = CostaLivre.CostaSideJobs.JobType;
using Aviso = CostaLivre.CostaSideJobs.Notice;

namespace CostaLivre
{
    // Costuras Unity simuladas; mensagens, recibos, disco e decisão de troca reais.
    internal static class HarborArsenal { internal const int Knife = 5; }
    internal sealed class HarborLoadingScreen { internal void Begin() { } }
    internal sealed class CostaPreparacaoDaCidade : IDisposable
    {
        internal float Fracao => 0;
        internal Exception Falha => null;
        internal bool Avancar(out object espera) { espera = null; return false; }
        public void Dispose() { }
    }

    internal sealed partial class CostaSideJobs
    {
        private readonly View idle = new();
        private object taxi, acesso;
        private bool aproximando;
        internal bool TempoEsgotado { get; private set; }
        internal void Exibir(View estado, CostaLedger.PagamentoServico recibo)
            => (Current, pagamento) = (estado, recibo);
        private void Present() { }
    }

    internal sealed partial class HarborRunProva
    {
        private readonly CostaCicloDeCena cicloDaCena = new();
        private readonly CostaJobs jobs;
        private readonly AvisoDeMenu menu = new();
        private HarborLoadingScreen loadingScreen;
        private string loadingPhase;
        internal int Recargas { get; private set; }
        internal string Mensagem => menu.Mensagem;
        private bool PodeTrocarSlot => true;
        private bool PodeRecarregar(out int indice) { indice = 0; return true; }
        private bool IniciarRecarga() { Recargas++; return true; }

        internal HarborRunProva(CostaJobs jobs) { this.jobs = jobs; }

        internal bool Selecionar(int slot)
        {
            menu.AvisarNoInicio("");
            return TrocarSlot(slot);
        }

        private sealed class AvisoDeMenu
        {
            internal string Mensagem = "";
            internal void AvisarNoInicio(string aviso) => Mensagem = aviso;
        }
    }
}

internal static class Bancada
{
    private static int checagens;

    private static void Exigir(bool condicao, string contexto)
    {
        checagens++;
        if (!condicao) throw new Exception(contexto);
    }

    private const string ConflitoPt = "Save alterado · Pendente";
    private const string ConflitoEn = "Save changed · Pending";
    private const string IncertaPt = "Gravação incerta · Pendente";
    private const string IncertaEn = "Save uncertain · Pending";
    private const string InacessivelPt = "Save inacessível · Pendente";
    private const string InacessivelEn = "Save inaccessible · Pending";

    private static void Motivos()
    {
        var casos = new (Fase fase, Escrita escrita, bool incerta, string pt, string en)[]
        {
            (Fase.BancoOcupado, Escrita.NaoTentada, false, "Aguardando outra gravação",
                "Another save in progress"),
            (Fase.LimiteEconomico, Escrita.NaoTentada, false, "Limite da carteira · Pendente",
                "Wallet limit · Pending"),
            (Fase.TentouGravar, Escrita.ConflitoDeBase, false, ConflitoPt, ConflitoEn),
            (Fase.TentouGravar, Escrita.BaseInacessivel, false, InacessivelPt, InacessivelEn),
            (Fase.TentouGravar, Escrita.LeituraAnteriorInsegura, false, InacessivelPt, InacessivelEn),
            (Fase.LivroIndisponivel, Escrita.NaoTentada, false, InacessivelPt, InacessivelEn),
            (Fase.TentouGravar, Escrita.FalhaAntesDaPublicacao, false, "Gravação não confirmada · Pendente",
                "Save unconfirmed · Pending"),
            (Fase.TentouGravar, Escrita.PublicacaoIndeterminada, false, IncertaPt, IncertaEn),
            (Fase.TentouGravar, Escrita.ConflitoDeBase, true, IncertaPt, IncertaEn),
            (Fase.LimiteEconomico, Escrita.NaoTentada, true, IncertaPt, IncertaEn),
            (Fase.BancoOcupado, Escrita.NaoTentada, true, IncertaPt, IncertaEn)
        };
        foreach (var tipo in new[] { Tipo.Taxi, Tipo.Delivery })
        foreach (bool port in new[] { true, false })
        {
            CostaText.Language(port);
            var tela = new CostaSideJobs();
            var exibicao = new CostaSideJobs.View { job = tipo, boarded = true, transicao = .2f,
                paymentPending = true, seconds = 15.1f };
            var recibo = new CostaLedger.PagamentoServico(new CostaLedger.Account(), 40, false);
            tela.Exibir(exibicao, recibo);
            foreach (var (fase, escrita, incerta, pt, en) in casos)
            {
                // Mesmo objeto e idioma enquanto a nova tentativa atualiza o motivo.
                recibo.UltimaTentativa = new(fase, escrita);
                recibo.JaHouvePublicacaoIncerta = incerta;
                string texto = tela.HudStatus;
                string esperado = port ? pt : en;
                Exigir(texto == esperado && tela.AvisoNoSolo(Aviso.SaveFailed, 0) == esperado,
                    $"{tipo}: deveria exibir {esperado}, mas exibiu {texto}");
                Exigir(ReferenceEquals(texto, tela.HudStatus) && tela.Timer < 0f, "HUD estável sem reativar prazo");
            }
            tela.Exibir(exibicao, null);
            Exigir(tela.HudStatus == (port ? "Confirmando pagamento…" : "Confirming payment…"), "réplica sem recibo");
            Exigir(CostaSideJobs.FormatNotice(Aviso.SaveFailed) ==
                (port ? "Pagamento não confirmado." : "Payment not confirmed."), "mensagem neutra remota");
        }
    }

    private static void TrocaDoSlot(int slot)
    {
        int alternativo = (slot + 1) % 3;
        Exigir(CostaSlots.Selecionar(slot), "selecionar partida de prova");
        CostaSlots.AtivarSelecionado();
        var local = new CostaJobs();
        Exigir(local.PodeAbrirSlot && local.Ledger.SaveSolo(local.Account, 2), "conta inicial");

        // Mesma chave solo, outro livro: não pode vazar motivo pelo menu.
        var outro = new CostaLedger(CostaSlots.ArquivoDoSaldo(alternativo), _ => false);
        var premioAlheio = outro.RegistrarServico(outro.Get("solo"), 65, 1);
        var menu = new HarborRunProva(local);
        Exigir(premioAlheio is { Pago: false, JaHouvePublicacaoIncerta: true } &&
            menu.Selecionar(alternativo) && menu.Mensagem == "" && menu.Recargas == 1 &&
            CostaSlots.Atual == slot, "não vazar outros slots nem antecipar a ativação");
        Exigir(CostaSlots.Selecionar(slot), "restaura seleção temporária da bancada");
        CostaSlots.AtivarSelecionado();

        var editor = new CostaJobs();
        Exigir(editor.Ledger.SaveSolo(editor.Account, 3), "outro escritor publicou no mesmo slot");
        var recibo = local.Ledger.RegistrarServico(local.Account, 40, 1);
        var tela = new CostaSideJobs();
        tela.Exibir(new CostaSideJobs.View { job = Tipo.Delivery, paymentPending = true }, recibo);
        Exigir(tela.Active && !recibo.Pago, "recibo direto no livro");
        tela.Cancel();
        Exigir(!tela.Active && tela.HudStatus == "" &&
            ReferenceEquals(recibo, local.Ledger.PagamentoServicoPendente(local.Account)),
            "HUD desvinculada sem descartar o recibo");
        Exigir(local.Ledger.PagamentoServicoPendente(local.Account, evento: true) == null,
            "serviço e evento não se confundem");

        var premioDoEvento = local.Ledger.RegistrarServico(local.Account, 45, 2, evento: true);
        Exigir(premioDoEvento != null &&
            ReferenceEquals(local.Ledger.PagamentoServicoPendente(local.Account, evento: true),
                premioDoEvento), "recibo de evento pertence a outra origem");
        premioDoEvento.JaHouvePublicacaoIncerta = true;

        var recusado = new HarborRunProva(local);
        var conflito = recibo.UltimaTentativa;
        foreach (bool port in new[] { true, false })
        {
            CostaText.Language(port);
            Exigir(recusado.Selecionar(slot) && recusado.Recargas == 0, "permanecer sem recarga");
            Exigir(!recusado.Selecionar(alternativo) && recusado.Recargas == 0 &&
                recusado.Mensagem == (port ? ConflitoPt : ConflitoEn), "troca recusada sem buscar recibo de evento");

            recibo.UltimaTentativa = new(Fase.BancoOcupado);
            Exigir(!recusado.Selecionar(alternativo) &&
                recusado.Mensagem.StartsWith(port ? "Aguardando outra gravação" : "Another save in progress"), "espera de outra gravação no clique");
            recibo.UltimaTentativa = new(Fase.LimiteEconomico);
            Exigir(!recusado.Selecionar(alternativo) &&
                recusado.Mensagem.StartsWith(port ? "Limite da carteira" : "Wallet limit"), "limite da carteira no clique");
            recibo.UltimaTentativa = new(Fase.TentouGravar, Escrita.BaseInacessivel);
            Exigir(!recusado.Selecionar(alternativo) &&
                recusado.Mensagem == (port ? InacessivelPt : InacessivelEn), "base inacessível no clique");
            recibo.UltimaTentativa = conflito;
            recibo.JaHouvePublicacaoIncerta = true;
            Exigir(!recusado.Selecionar(alternativo) && recusado.Recargas == 0 &&
                recusado.Mensagem == (port ? IncertaPt : IncertaEn), "escrita anterior incerta tem prioridade no clique");
            recibo.JaHouvePublicacaoIncerta = false;
        }
        CostaSlots.AtivarSelecionado();
        Exigir(CostaSlots.Atual == slot && new CostaJobs().Credits == editor.Credits && !recibo.Pago,
            "a apresentação não muda saldo nem seleção");
    }

    public static void Main(string[] args)
    {
        var dados = new DirectoryInfo(Environment.CurrentDirectory);
        Exigir(dados.Parent?.Parent?.FullName == Path.TrimEndingDirectorySeparator(Path.GetTempPath()) &&
            dados.Parent.Name.StartsWith("costa-aviso-", StringComparison.Ordinal) &&
            int.TryParse(dados.Name, out _), "testar só com arquivos temporários");
        Application.persistentDataPath = dados.FullName;
        Motivos();
        TrocaDoSlot(int.Parse(args[0]));
        CostaPreferencias.Encerrar();
        Console.WriteLine($"Slot {int.Parse(args[0])+1}: {checagens} verificações da HUD, notificação e troca; sem render Unity.");
    }
}
