using System.Linq;
using UnityEngine;
using Exec = CostaLivre.CostaCampaignExecution;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarProtegidos()
        {
            using var l = new Laboratorio(3);
            AbrirHistoria(l, "cl2_04");
            l.Formar(1, 2);
            var a = l.salas[1];
            var b = l.salas[2];
            a.JogarHistoriaEmEquipe();
            b.JogarHistoriaEmEquipe();
            l.Esperar(() => a.GrupoHistoria == 2 && b.GrupoHistoria == 2, "equipe dos protegidos");
            CostaCampaign.TryPoint("workshop", out var alvo);
            l.Posicionar(1, alvo + Vector3.back * 8f);
            l.Esperar(() => a.CampaignAuthorityView.aliadoEmCena != Vector3.zero &&
                a.CampaignAuthorityView.aliadoEmCena == b.CampaignAuthorityView.aliadoEmCena, "posição única do contato");
            var posicao = a.CampaignAuthorityView.aliadoEmCena;
            var antiga = a.CampaignAuthorityView;
            var conta = l.Par(1).Account;
            int saldo = conta.cash;
            var no = l.Host.Campaign.Current(conta.campaign);
            Verificar(conta.campaign.execution.aliadoEmCena == Vector3.zero &&
                Exec.AtualizarEtapas(antiga, no).aliadoEmCena == Vector3.zero && antiga.aliadoEmCena == posicao,
                "snapshot não fixa posição de contato em save");
            var adulterado = antiga.Copy();
            adulterado.aliadoEmCena = alvo + Vector3.forward * 100f;
            Verificar(!Exec.Valid(adulterado, no), "rejeita posição incoerente");
            adulterado.stage = 1;
            adulterado.aliadoEmCena = posicao;
            Verificar(!Exec.Valid(adulterado, no), "não ativa aliado fora de etapa");

            // Exercita a parte autoritativa após o cálculo de alcance/oclusão.
            Vector3 origem = posicao + Vector3.up + Vector3.back * 8f;
            bool Acertou(float alcance, int dano) => l.Host.TryDamageCampaignAlongRay(l.Par(1), origem,
                Vector3.forward, alcance, dano, out _);
            Verificar(!Acertou(6f, 10) && !Acertou(20f, 0), "oclusão e dano zero não causam falha");
            Verificar(Acertou(20f, 10) && !Acertou(20f, 10), "apenas um acerto de missão");
            l.Esperar(() => a.CampaignAuthorityView.outcome == Exec.Outcome.Failed &&
                b.CampaignAuthorityView.outcome == Exec.Outcome.Failed, "falha para a dupla");
            Verificar(l.Host.CampaignAuthorityView.outcome == Exec.Outcome.Active &&
                conta.cash == saldo && conta.campaign.execution.outcome == Exec.Outcome.Failed, "falha não vaza da equipe");
            a.CampaignAuthorityRetry();
            l.Esperar(() => a.CampaignAuthorityView.outcome == Exec.Outcome.Active &&
                a.CampaignAuthorityView.runId != antiga.runId && b.CampaignAuthorityView.runId == a.CampaignAuthorityView.runId,
                "nova tentativa da dupla");
            l.Posicionar(1, alvo);
            a.CampaignAuthorityUse(antiga);
            for (int i = 0; i < 8; ++i) l.Passo();
            Verificar(a.CampaignAuthorityView.stage == 0, "tentativa antiga não interage");
            a.CampaignAuthorityUse(a.CampaignAuthorityView);
            l.Esperar(() => a.CampaignAuthorityView.stage == 1 && b.CampaignAuthorityView.stage == 1, "avanço depois de repetir");
            Verificar(!Acertou(20f, 10) && a.CampaignAuthorityView.aliadoEmCena == Vector3.zero,
                "sem aliado invisível na etapa seguinte");
        }
    }
}
