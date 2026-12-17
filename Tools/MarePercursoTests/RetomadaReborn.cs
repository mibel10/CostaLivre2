using UnityEngine;
using Exec = CostaLivre.CostaCampaignExecution;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private void TestarGuardasDoInicio()
        {
            Exigir(OferecerFrete && DestinoFrete.HasValue, "Na campanha, o frete está disponível");
            float antes = proximoAutosave;
            var livre = jobs.Account.retomadaLivre;
            modoLivreEscolhido = true;
            bool semPiso = Physics.SemPiso;
            try
            {
                Exigir(!OferecerFrete && !DestinoFrete.HasValue, "No modo livre, o frete não indica missão");
                // Sem piso, nenhuma das chamadas pode gravar. Só a tentativa fora do
                // tutorial deve chegar à busca por uma posição e agendar nova tentativa.
                Physics.SemPiso = true;
                tutorialDaBalsaAtivo = true;
                TentarAutosave(interrompendo: true);
                Exigir(proximoAutosave == antes && livre == jobs.Account.retomadaLivre,
                    "Interromper o tutorial não tenta salvar a posição da balsa");
                tutorialDaBalsaAtivo = false;
                TentarAutosave(interrompendo: true);
                Exigir(proximoAutosave > antes && livre == jobs.Account.retomadaLivre,
                    "Depois do tutorial, o autosave volta a procurar piso seguro");
            }
            finally
            {
                Physics.SemPiso = semPiso;
                tutorialDaBalsaAtivo = modoLivreEscolhido = false;
                proximoAutosave = antes;
            }
        }

        private void TestarRetomadaReborn(string pasta)
        {
            Iniciar(601, pasta);
            try
            {
                TestarGuardasDoInicio();
                numero = 5;
                jobs.Account.campaign = new CostaCampaign.Progress { node = "cl2_05" };
                var replay = NovoRunner(new CostaCampaign.Progress { node = "cl2_14" });
                try
                {
                    Exigir(replay.Current.id == "cl2_14" && Capitulo.id == "cl2_05",
                        "A cena do replay não consulta o capítulo suspenso");
                }
                finally { replay.Dispose(); }
                var lia = P("orla_calado");
                Passo(P("calado"));
                Confirmar(1);
                Passo(lia, usar: true);
                Confirmar(2);
                TrySaveStage(fronteira: true);
                var cp = jobs.Account.checkpoint;
                Exigir(cp?.execution?.stage == 2, "Salva a partida do desfile");
                var futuro = cp.CopiarParaGravacao();
                futuro.execution.edicao = 8;
                jobs.Account.checkpoint = futuro;
                Exigir(!RestoreCheckpoint(false) && Etapa == 2, "Não consome nem retrocede edição futura");
                jobs.Account.checkpoint = cp;
                Passo(lia, dt: 1f);
                Exigir(campaignRunner.FalharAoMorrer(lia, false) && campaignRunner.Failed,
                    "Morte com prazo não deixa o cronômetro correr no hospital");
                Exigir(RestoreCheckpoint(false) && !campaignRunner.Failed && campaignRunner.Proof == null,
                    "Limpa a tela e a prova anterior na própria retomada");
                Passo(lia, dt: 0);
                Confirmar(2);
                Exigir(campaignRunner.ExecucaoSolo == cp.execution.runId, "Conserva execução ativa");
                foreach (var fim in new[] { Exec.Outcome.Failed, Exec.Outcome.Abandoned, Exec.Outcome.Active })
                {
                    var antiga = cp.CopiarParaGravacao();
                    antiga.execution.outcome = fim;
                    antiga.execution.elapsed = Capitulo.stages[2].timeLimit;
                    jobs.Account.checkpoint = antiga;
                    Exigir(RestoreCheckpoint(false), "Restaura tentativa encerrada ou expirada");
                    Passo(lia, dt: 0);
                    Confirmar(2);
                    Exigir(campaignRunner.ExecucaoSolo != antiga.execution.runId &&
                        antiga.execution.outcome == fim && antiga.execution.elapsed > 0,
                        "Restaura em nova tentativa sem reescrever a antiga");
                }
                jobs.Account.checkpoint = cp;
                Passo(Exec.Mensageiro(1f), usar: true, dt: 1f);
                Confirmar(3);
                TrySaveStage();
                Exigir(jobs.Account.checkpoint == cp, "Só a fronteira salva o início da fuga");
                Physics.Bloqueado = true;
                TrySaveStage(fronteira: true);
                Physics.Bloqueado = false;
                Exigir(jobs.Account.checkpoint == cp, "Não substitui checkpoint seguro por destino obstruído");
                TrySaveStage(fronteira: true);
                Exigir(jobs.Account.checkpoint?.execution?.stage == 3, "Fronteira do desfile para a fuga");
                AbrirLivro();
                Exigir(RestoreAutoCheckpoint(false), "Restaura antes da fuga após reabrir o slot");
                Passo(player.transform.position, dt: 0);
                Exigir(wantedLevel > 0, "A perseguição precisa começar de novo");
                Passo(player.transform.position);
                Confirmar(3);
                wantedLevel = 0;
                Passo(player.transform.position);
                Confirmar(4);
            }
            finally { Physics.Bloqueado = false; campaignRunner.Dispose(); }
        }
    }
}
