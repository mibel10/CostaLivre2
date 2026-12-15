using System.Linq;
using UnityEngine;
using E = CostaLivre.CostaCampaignExecution;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void EntrarEmMareDeTinta(Laboratorio l)
        {
            var host = l.Host;
            var convidado = l.salas[1];
            host.JogarHistoriaEmEquipe();
            l.Esperar(() => host.GrupoHistoria == 1, "adesão a Carga Errada");
            convidado.JogarHistoriaEmEquipe();
            l.Esperar(() => l.salas.All(s => s.GrupoHistoria == 2), "Carga Errada em dupla");
            var grupo = host.gruposDaHistoria.Single();
            Verificar(CostaCampaign.TryPoint("porto", out var porto), "porto");
            l.Posicionar(0, porto);
            host.CampaignAuthorityUse(host.CampaignAuthorityView);
            l.Esperar(() => grupo.Execution.Data.guards.Length > 0, "emboscada em Carga Errada");
            // Mesmo limite de simulação da rota principal: observar as baixas e
            // o fim da perseguição no host, não simular combate nem polícia Unity.
            foreach (var guarda in grupo.Execution.Data.guards)
                Verificar(grupo.Execution.Hit(guarda.id, guarda.health, out var caiu) && caiu, "guarda");
            host.TickCampaignAuthorityHost(.05f);
            host.TickCampaignAuthorityHost(.05f);
            Verificar(l.Par(0).Pose.wantedLevel > 0 && l.Par(1).Pose.wantedLevel > 0, "perseguição");
            l.Par(0).Pose.wantedLevel = 0;
            host.TickCampaignAuthorityHost(.05f);
            l.Par(1).Pose.wantedLevel = 0;
            host.TickCampaignAuthorityHost(.05f);
            Verificar(CostaCampaign.TryPoint("cais", out var cais), "cais");
            l.Posicionar(0, cais);
            l.Posicionar(1, cais + Vector3.right);
            l.Esperar(() => l.salas.All(s => s.GrupoHistoria == 0 &&
                s.CampaignAuthorityView is { outcome: E.Outcome.Ready, savePending: false }), "reunião no cais");
            host.CampaignAuthorityChoice(1);
            convidado.CampaignAuthorityChoice(1);
            l.Esperar(() => l.salas.All(s => s.CampaignAuthorityView is
                { node: CostaCampaignDefinition.MareDeTinta, stage: 0, savePending: false }), "desvio por Maré de Tinta");
        }

        private static void TestarMareDeTinta()
        {
            using var l = new Laboratorio(2, transito: true);
            AbrirHistoria(l, "cl2_02");
            l.Formar(0, 1);
            EntrarEmMareDeTinta(l);
            var a = l.Host;
            var b = l.salas[1];
            var contas = new[] { l.Par(0).Account, l.Par(1).Account };
            int[] saldos = contas.Select(c => c.cash).ToArray();
            bool Etapa(int n) => l.salas.All(s => s.CampaignAuthorityView is
                { node: CostaCampaignDefinition.MareDeTinta, outcome: E.Outcome.Active, savePending: false } e && e.stage == n);
            a.JogarHistoriaEmEquipe();
            l.Esperar(() => a.GrupoHistoria == 1, "Nélio: aguardar parceiro");
            b.JogarHistoriaEmEquipe();
            l.Esperar(() => a.GrupoHistoria == 2 && b.GrupoHistoria == 2 && Etapa(0), "Nélio: equipe formada");
            void Usar(int jogador, string local, int etapa)
            {
                Verificar(CostaCampaign.TryPoint(local, out var p), "marco da pista " + local);
                l.Posicionar(jogador, p);
                l.salas[jogador].CampaignAuthorityUse(l.salas[jogador].CampaignAuthorityView);
                l.Esperar(() => Etapa(etapa), "avanço da pista " + local);
            }
            Usar(1, "museum", 1);
            Usar(0, "porto_radio", 2);
            Usar(1, "estaleiro", 3);
            Verificar(CostaCampaign.TryPoint("praia", out var praia), "praia");
            l.Posicionar(1, praia);
            var anterior = b.CampaignAuthorityView;
            b.CampaignAuthorityUse(anterior);
            for (int t = 0; t < 12; ++t) l.Passo();
            Verificar(Etapa(3), "o marcador de navegação não decide pela dupla");
            l.Posicionar(1, E.CaixaDaPraia(praia, 2));
            b.CampaignAuthorityUse(b.CampaignAuthorityView);
            l.Esperar(() => l.salas.All(s => s.CampaignAuthorityView?.outcome == E.Outcome.Failed), "lacre original violado");
            a.CampaignAuthorityRetry();
            l.Esperar(() => Etapa(3) && b.CampaignAuthorityView.runId != anterior.runId, "nova tentativa");
            l.Posicionar(1, E.CaixaDaPraia(praia, 1));
            b.CampaignAuthorityUse(anterior);
            for (int t = 0; t < 12; ++t) l.Passo();
            Verificar(Etapa(3), "pacote obsoleto após reinício");
            b.CampaignAuthorityUse(b.CampaignAuthorityView);
            l.Esperar(() => Etapa(4), "encontrar carimbo falso");
            l.Cair(1);
            l.Esperar(() => a.GrupoHistoria == -2, "dupla interrompida");
            l.Voltar(1);
            l.Esperar(() => a.GrupoHistoria == 2 && b.GrupoHistoria == 2 && Etapa(4), "prova preservada");
            Usar(0, "plaza", 5);
            a.CampaignAuthorityChoice(1);
            for (int t = 0; t < 10; ++t) l.Passo();
            Verificar(Etapa(5) && contas.Select(c => c.cash).SequenceEqual(saldos), "reunião obrigatória");
            Verificar(CostaCampaign.TryPoint("press", out var press), "redação");
            l.Posicionar(0, press);
            l.Posicionar(1, press + Vector3.right);
            l.Esperar(() => l.salas.All(s => s.GrupoHistoria == 0 &&
                s.CampaignAuthorityView is { outcome: E.Outcome.Ready, savePending: false }), "reunião na redação");
            a.CampaignAuthorityChoice(0);
            b.CampaignAuthorityChoice(1);
            b.CampaignAuthorityChoice(1);
            l.Esperar(() => l.salas.All(s => s.CampaignAuthorityView?.node == "cl2_03"), "retorno ao resgate");
            var salvo = new CostaLedger(l.caminho);
            for (int i = 0; i < 2; ++i)
            {
                var conta = salvo.Get(contas[i].key);
                Verificar(conta.cash == saldos[i] + (i == 0 ? 1250 : 1750) &&
                    conta.campaign.node == "cl2_03" && conta.campaign.decisions.Length == 2 &&
                    conta.campaign.decisions[0] == "cl2_02_tinta" && conta.campaign.decisions[1] ==
                    (i == 0 ? "cl2_tinta_sigilo" : "cl2_tinta_assinar") &&
                    conta.campaign.consequences.Length == 2 && conta.campaign.consequences[1].reward == conta.cash - saldos[i],
                    "recompensa e decisão pessoais, sem duplicação");
            }
        }
    }
}
