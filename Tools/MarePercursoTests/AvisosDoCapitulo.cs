using UnityEngine;
using Exec = CostaLivre.CostaCampaignExecution;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private void VerificarAvisoDaCorrida()
        {
            var proxima = Etapa < Capitulo.stages.Length ? Capitulo.stages[Etapa] : null;
            string aviso = avisos[^1];
            bool achouNumero = aviso.Contains(CostaText.Portuguese ? "contêiner" : "container number");
            Exigir(achouNumero == (proxima == null), "O número do contêiner só aparece ao entregar o crachá: " + aviso);
            if (proxima?.type is CostaCampaign.StageType.ReachLocation or CostaCampaign.StageType.CombatEliminate
                or CostaCampaign.StageType.LootCollect)
                Exigir(aviso == proxima.Title, "A notificação deve orientar a nova etapa no Centro de Eletrônicos");
        }

        // Alimenta o runner com snapshots locais de CostaCampaignExecution, não abre sockets.
        private void TestarAvisosDaReplica(string pasta, int conta)
        {
            Iniciar(conta, pasta);
            try
            {
                var p = P("entrada_eletronicos");
                var estado = new Exec(Capitulo).Data;
                session.Campaign = campanhaMare;
                session.Online = true;
                campaignRunner.ReplicaState = () => estado;
                Passo(p);
                for (int i = 1; i <= Capitulo.stages.Length; i++)
                {
                    int antes = avisos.Count;
                    estado.stage = i;
                    if (i == Capitulo.stages.Length) estado.outcome = Exec.Outcome.Ready;
                    Passo(p);
                    Exigir(avisos.Count == antes + 1, "Um aviso por avanço confirmado pelo anfitrião");
                    VerificarAvisoDaCorrida();
                    Passo(p);
                    Exigir(avisos.Count == antes + 1, "Não repete a fala ao receber o mesmo estado");
                }

                int terminal = Array.FindIndex(Capitulo.stages, e => e.terminal);
                Vector3 cofre = P(Capitulo.stages[terminal].anchor);
                foreach (var fim in new[] { Exec.Outcome.Failed, Exec.Outcome.Abandoned })
                {
                    estado = new Exec(Capitulo).Data;
                    estado.stage = terminal;
                    Passo(cofre);
                    Exigir(campaignRunner.Objective == cofre && campaignRunner.Prompt(cofre,"E") != "",
                        "O terminal voltou a ser interativo");
                    estado.outcome = fim;
                    Passo(cofre);
                    Exigir(campaignRunner.Failed && campaignRunner.Status.Contains(CostaText.Portuguese ? "diário" : "journal"),
                        "Indicar como retomar a operação interrompida pelo host");
                    Exigir(!campaignRunner.Objective.HasValue && campaignRunner.Prompt(cofre,"E") == "",
                        "Sem marcadores ativos após interrupção");
                }
                estado = null;
                Exigir(campaignRunner.Status.Contains(CostaText.Portuguese ? "Aguardando" : "Waiting"),
                    "A chegada da desconexão já deve retirar o aviso de falha antes do próximo passo");
                Passo(cofre);
                Exigir(!campaignRunner.Objective.HasValue && campaignRunner.Prompt(cofre,"E") == "" &&
                    campaignRunner.Status.Contains(CostaText.Portuguese ? "Aguardando" : "Waiting"),
                    "Não inventar destino enquanto aguarda estado do host");
                estado = new Exec(Capitulo).Data;
                estado.stage = terminal;
                Passo(cofre);
                Exigir(!campaignRunner.Failed && campaignRunner.Objective == cofre &&
                    !campaignRunner.Status.Contains(CostaText.Portuguese ? "diário" : "journal"),
                    "Reativar a etapa certa após a reconexão");
                estado = new Exec(Capitulo).Data;
                Exigir(!campaignRunner.Objective.HasValue && campaignRunner.Prompt(cofre,"E") == "",
                    "Nunca oferecer o terminal da execução anterior ao trocar de sala");
            }
            finally { session.Online = false; campaignRunner.Dispose(); }
        }
    }
}
