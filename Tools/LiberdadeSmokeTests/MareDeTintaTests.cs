using CostaLivre;
using UnityEngine;
using C = CostaLivre.CostaCampaign;
using E = CostaLivre.CostaCampaignExecution;

internal static class MareDeTintaTests
{
    internal static void Run(C campanha, string dir)
    {
        static void Exigir(bool ok, string erro)
        {
            if (!ok) throw new InvalidOperationException("Maré de Tinta: " + erro);
        }
        var carga = campanha.Current(new C.Progress { node = "cl2_02" });
        Exigir(carga.choices[0].id == "cl2_02_fim" && carga.choices[0].next == "cl2_03" &&
            carga.choices[1].id == "cl2_02_tinta" && carga.choices[1].next == CostaCampaignDefinition.MareDeTinta &&
            carga.choices[1].pay == carga.choices[0].pay, "desvio sem perder o fechamento anterior");
        foreach (int final in new[] { 0, 1 })
        {
            string arquivo = Path.Combine(dir, "tinta-" + final);
            var livro = new CostaLedger(arquivo);
            var conta = livro.Get("solo");
            var partida = new C.Progress { node = carga.choices[1].next, decisions = new[] { carga.choices[1].id } };
            Exigir(livro.SaveCampaign(conta, null, 0, partida, 0), "abrir capítulo");
            var no = campanha.Current(conta.campaign);
            Exigir(no.stages.Length == 6 && no.choices.Length == 2 && !no.soloOnly &&
                no.stages.All(e => !string.IsNullOrWhiteSpace(e.en) && !string.IsNullOrWhiteSpace(e.pt)) &&
                no.stages.Where(e => e.type == C.StageType.WorldContact).All(e =>
                    !string.IsNullOrEmpty(e.responseEn) && !string.IsNullOrEmpty(e.responsePt)), "enredo e diálogos");
            var exec = new E(no);
            int saldo = conta.cash;
            void Ler(Vector3 alvo, bool usar = true, int veiculo = -1) =>
                exec.Step(new E.Observation(alvo, veiculo, 0, 100, 0, true, false),
                    conta.campaign, .05f, usar, null, null, null);
            for (int i = 0; i < no.stages.Length; ++i)
            {
                var etapa = no.stages[i];
                Exigir(C.StagePoint(no, etapa, out var p), "marco " + i);
                Ler(p + Vector3.up * 3f);
                Ler(p, veiculo: 2);
                Ler(p + Vector3.right * 15f);
                Exigir(exec.Data.stage == i && !exec.Ready && exec.Proof(conta.campaign) == null, "posição e prova " + i);
                if (etapa.type != C.StageType.KeyChoice)
                {
                    Ler(p, false);
                    Exigir(exec.Data.stage == i, "sem coleta automática");
                }
                if (etapa.anchor == "praia")
                {
                    Ler(p);
                    Exigir(exec.Data.stage == i && exec.Data.outcome == E.Outcome.Active, "marcador não escolhe volume");
                    Vector3 original = E.CaixaDaPraia(p, 2);
                    var tentativa = exec.Data.runId;
                    Ler(original);
                    Exigir(exec.Data.outcome == E.Outcome.Failed && exec.Data.stage == i &&
                        exec.Retry() && !exec.Retry() && exec.Data.runId != tentativa && exec.Data.stage == i,
                        "lacre original e nova tentativa");
                    p = E.CaixaDaPraia(p, 1);
                }
                Ler(p);
                Exigir(exec.Data.stage == i + 1 && conta.cash == saldo, "uma pista por interação");
                var dado = conta.campaign.Copy();
                dado.execution = exec.Data.Copy();
                dado.stage = dado.execution.stage;
                Exigir(livro.SaveCampaign(conta, no.id, 0, dado, 0), "persistir etapa");
                livro = new CostaLedger(arquivo);
                conta = livro.ContaSoloExistente;
                var reaberta = new E(no, conta.campaign.execution);
                Exigir(reaberta.Data.stage == i + 1 && reaberta.Data.runId == exec.Data.runId, "recarga de prova");
                exec = reaberta;
            }
            var prova = exec.Proof(conta.campaign);
            Exigir(C.ChoicePoint(no, out var fim) && prova != null, "entrega");
            bool Fechar(int i, Vector3 p) => campanha.TryAdvance(livro, conta, i, no.id, 0, p, false, null, proof: prova);
            Exigir(!Fechar(final, fim + Vector3.right * 8f) && Fechar(final, fim) && !Fechar(1 - final, fim),
                "uma matéria por investigação");
            conta = new CostaLedger(arquivo).ContaSoloExistente;
            var progresso = campanha.PrepararProgresso(conta.campaign);
            Exigir(conta.cash == saldo + (final == 0 ? 1250 : 1750) && progresso.node == "cl2_03" &&
                progresso.stage == 0 && progresso.execution == null && progresso.consequences.Single().choice == no.choices[final].id &&
                CostaCampaignConsequences.ReputacaoRegional(progresso, 0) == 1 - final &&
                campanha.ParaReplay(progresso, no.id)?.decisions.SequenceEqual(partida.decisions) == true,
                "retorno ao resgate, histórico, efeito local e recibo único");
        }
        Console.WriteLine("Maré de Tinta: dois desfechos, doze recargas de etapa, falha, retomada e recibos no disco.");
    }
}
