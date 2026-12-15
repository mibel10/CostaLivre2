using UnityEngine;
using Exec = CostaLivre.CostaCampaignExecution;

namespace CostaLivre
{
    internal sealed partial class CostaCampaignRunner
    {
        internal CapsuleCollider ProtegidoDoEnsaio => caixaDoContato ?? caixaDaTestemunha ??
            (escoltaSolo?.APeNaHistoria == true ? caixaDoPassageiro : null);
    }

    public sealed partial class HarborRun
    {
        private void TestarProtegidos(string pasta)
        {
            Iniciar(602, pasta);
            int testados = 0;
            try
            {
                var decorativo = new GameObject("Nando").AddComponent<CapsuleCollider>();
                foreach (var chave in Enumerable.Range(1, 16).Select(i => $"cl2_{i:00}").Append("cl2_mare_de_tinta")
                    .Append("cl2_onda_curta"))
                {
                    jobs.Account.campaign = new CostaCampaign.Progress { node = chave, flags = int.MaxValue };
                    var no = Capitulo;
                    Exigir(no.id == chave, "Campanha correta");
                    for (int i = 0; i < no.stages.Length; i++)
                    {
                        var etapa = no.stages[i];
                        bool corrida = etapa.type == CostaCampaign.StageType.VehicleDelivery &&
                            CostaCampaign.EmbarqueDaHistoria(chave, out _);
                        if (string.IsNullOrEmpty(etapa.protegido) && !etapa.escoltarTestemunha && !corrida) continue;
                        var estado = new Exec(no).Data;
                        estado.stage = i;
                        var cp = new CostaCheckpoint { node = chave, execution = estado };
                        campaignRunner.RetomarOperacao(cp);
                        var alvo = P(etapa.anchor);
                        if (etapa.escoltarTestemunha) alvo = P("enfermaria_hospital");
                        // O piso simulado segue o andar autorado, sem NavMesh real.
                        Physics.PisoDoEnsaio = alvo.y;
                        var posicao = alvo + Vector3.back * 7f;
                        int carro = corrida ? etapa.vehicleId : -1;
                        Passo(posicao, carro: carro);
                        Confirmar(i);
                        int dinheiro = jobs.Account.cash;
                        var corpo = campaignRunner.ProtegidoDoEnsaio;
                        Exigir(corpo != null && corpo.enabled && corpo.isTrigger && corpo.gameObject.activeInHierarchy,
                            "Ator protegido visível: " + chave + "/" + i);
                        Exigir(!campaignRunner.TryHit(decorativo, 1) && !campaignRunner.TryHit(corpo, 0),
                            "Nada de dano falso por nome ou dano nulo");
                        Exigir(campaignRunner.TryHit(corpo, 1, out bool baixa) && !baixa && campaignRunner.Failed &&
                            campaignRunner.Proof == null && !campaignRunner.TryHit(corpo, 1), "Falha única, sem baixa nem prova");
                        Exigir(!corpo.gameObject.activeInHierarchy && jobs.Account.cash == dinheiro, "Sem ator ou pagamento residual");
                        campaignRunner.Retry();
                        Exigir(!campaignRunner.TryHit(corpo, 1), "Referência antiga não vale após retry");
                        Passo(posicao, carro: carro);
                        Confirmar(i);
                        Exigir(campaignRunner.ProtegidoDoEnsaio?.gameObject.activeInHierarchy == true,
                            "Retomada repõe o protegido");
                        Physics.PisoDoEnsaio = 0;
                        testados++;
                    }
                }
                Exigir(testados >= 22, "Faltaram protegidos");
                Console.WriteLine($"Proteção: {testados} etapas de contato, resgate ou escolta; dano, falha e retomada.");
            }
            finally { Physics.PisoDoEnsaio = 0; campaignRunner.Dispose(); }
        }
    }
}
