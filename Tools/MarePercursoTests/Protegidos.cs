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
        private void TestarEscadaDoHospital()
        {
            var hospital = CostaInteriorPlan.Hospital;
            var saida = P("entrada_hospital");
            var enfermaria = P("enfermaria_hospital");
            var caminho = new CostaCaminhoDaTestemunha();
            Physics.SemPiso = true;
            Exigir(caminho.Mover(enfermaria, saida, .1f) == enfermaria, "Sem piso, não desce");
            Physics.SemPiso = false;
            Physics.Bloqueado = true;
            Exigir(caminho.Mover(enfermaria, saida, .1f) == enfermaria, "Parede impede a rota reserva");
            Physics.Bloqueado = false;
            foreach (int taxa in new[] { 15, 30, 45, 60, 120 })
            {
                var pos = enfermaria;
                bool desceu = false;
                for (int i = 0; i < taxa * 14 && (pos - saida).sqrMagnitude > 16f; i++)
                {
                    float dt = 1f / taxa;
                    Tempo(dt);
                    var antes = pos;
                    pos = caminho.Mover(pos, saida, dt);
                    Exigir((pos - antes).magnitude <= 4.4f * dt + .01f, "Não salta entre patamares");
                    if (pos.y > hospital.Y(0) + .15f && pos.y < hospital.Y(1) - .15f)
                    {
                        Exigir(Math.Abs(pos.x - hospital.StairX) < .3f && pos.z >= hospital.StairStart &&
                            pos.z <= hospital.StairEnd, "Troca de andar só na abertura da escada");
                        if (!desceu)
                        {
                            caminho.Limpar();
                            desceu = true;
                        }
                    }
                }
                Exigir(desceu && (pos - saida).sqrMagnitude <= 16f, "Chega ao alcance da saída sem malha completa");
            }

            jobs.Account.campaign = new CostaCampaign.Progress { node = "cl2_13" };
            var estado = new Exec(Capitulo).Data;
            estado.stage = Array.FindIndex(Capitulo.stages, e => e.escoltarTestemunha);
            campaignRunner.RetomarOperacao(new CostaCheckpoint { node = Capitulo.id, execution = estado });
            Passo(saida, dt: .1f);
            var parcial = campaignRunner.CaptureState();
            Exigir(parcial.temTestemunha && parcial.testemunha != enfermaria, "Fotografia guarda a posição da escolta");
            campaignRunner.RetomarOperacao(new CostaCheckpoint { node = Capitulo.id, execution = parcial });
            Passo(saida, dt: 0f);
            Exigir(campaignRunner.CaptureState().testemunha == parcial.testemunha, "Retomada sem teleporte à enfermaria");
        }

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
                Exigir(testados == 25, "Faltaram protegidos");
                TestarEscadaDoHospital();
                Console.WriteLine($"Proteção: {testados} etapas de contato, resgate ou escolta; dano, falha e retomada.");
            }
            finally { Physics.PisoDoEnsaio = 0; campaignRunner.Dispose(); }
        }
    }
}
