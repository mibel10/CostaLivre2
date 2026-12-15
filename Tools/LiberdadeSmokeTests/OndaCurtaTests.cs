using CostaLivre;
using UnityEngine;
using C = CostaLivre.CostaCampaign;
using Exec = CostaLivre.CostaCampaignExecution;

// Livro em disco, validação e executor de produção; a posição observada é simulada.
internal static class OndaCurtaTests
{
    internal static void Run(C campanha, string pasta)
    {
        int checks = 0;
        void Exigir(bool ok, string motivo)
        {
            if (!ok) throw new Exception("Onda Curta: " + motivo);
            checks++;
        }

        const string id = CostaCampaignDefinition.OndaCurta;
        var seis = campanha.Current(new C.Progress { node = "cl2_06" });
        var oferta = seis.choices.Single(c => c.next == id);
        var original = seis.choices[0];
        Exigir(original.id == "cl2_06_fim" && original.next == "cl2_07" && original.pay == oferta.pay,
            "a rota antiga permanece aberta e o capítulo 6 não paga bônus de adesão");
        Exigir(C.Available(oferta, null) && !C.Available(oferta, null, online: true), "oferta somente no solo");
        var no = campanha.Current(new C.Progress { node = id });
        Exigir(no.id == id && no.stages.Length == 6 && no.choices.Single().next == original.next, "desvio e retorno");
        int carro = Exec.RequiredVehicle(no);
        Exigir(carro == Exec.RequiredVehicle(seis) && carro >= 0, "gravação acompanha o mesmo carro");

        foreach (bool leste in new[] { false, true })
        {
            string caminho = Path.Combine(pasta, "onda-" + leste);
            var livro = new CostaLedger(caminho);
            var conta = livro.Get("solo");
            var origem = new C.Progress { node = seis.id };
            Exigir(livro.SaveCampaign(conta, null, 0, origem, 0), "conta da oficina");
            var partida = new Exec(seis);
            foreach (var _ in seis.stages) partida.FinishStage(); // A transição de entrada também é exercitada pelo runner.
            partida.Saved();
            C.ChoicePoint(seis, out var oficina);
            bool Desviar(CostaCheckpoint cp) => campanha.TryAdvance(livro, conta, Array.IndexOf(seis.choices, oferta),
                seis.id, 0, oficina, false, null, snapshot: cp, proof: partida.Proof(conta.campaign));
            Exigir(!Desviar(null), "a autoridade remota não entra no desvio");
            Exigir(Desviar(new CostaCheckpoint { node = seis.id, position = oficina }) && conta.campaign.node == id,
                "entrada solo pelo diário");
            int saldo = conta.cash;
            var exec = new Exec(no);
            for (int i = 0; i < no.stages.Length; ++i)
            {
                var etapa = no.stages[i];
                var marco = leste && etapa.transfer != null ? etapa.transfer : etapa.anchor;
                Exigir(C.TryPoint(marco, out var ponto), "marco existente");
                void Passo(Vector3 onde, int veiculo = -1, float velocidade = 0, bool usar = false,
                    bool quebrado = false, float dt = .1f, bool ativo = true)
                {
                    var ator = new Exec.Observation(onde, veiculo, velocidade, 100, 0, ativo, quebrado);
                    exec.Step(ator, conta.campaign, dt, usar, null, null, null);
                }
                Exigir(exec.Proof(conta.campaign) == null, "nunca pagar antes do fim");
                Passo(ponto, dt: 1000, ativo: false);
                Exigir(exec.Data.elapsed == 0f && exec.Data.stage == i, "pausa não gasta a bateria");
                if (etapa.timeLimit > 0)
                {
                    string anterior = exec.Data.runId;
                    Passo(ponto, dt: etapa.timeLimit + 1);
                    Exigir(exec.Data.outcome == Exec.Outcome.Failed && exec.Retry() && exec.Data.stage == i &&
                        anterior != exec.Data.runId && exec.Data.deadlineUtc == 0, "retoma só a etapa cronometrada");
                }
                if (etapa.type == C.StageType.DriveGate)
                {
                    Vector3 antes = ponto + Vector3.back * 10;
                    Passo(ponto, carro, 9, quebrado: true);
                    Exigir(exec.Data.outcome == Exec.Outcome.Failed && exec.Retry(), "avaria exige recomeçar");
                    Passo(ponto, carro, 9);
                    Passo(antes, carro, 9);
                    Passo(ponto, carro - 1, 9);
                    Passo(ponto, carro, 9);
                    Exigir(exec.Data.stage == i, "nem primeira leitura nem troca de carro valem");
                    if (etapa.limiteDeLeituraKmh > 0)
                    {
                        Passo(antes, carro, 17);
                        Passo(ponto, carro, 17);
                        Passo(ponto, carro, 8);
                        Exigir(exec.Data.stage == i, "frear depois de cruzar não recupera sinal");
                    }
                    Passo(antes, carro, 9);
                    Passo(ponto, carro, etapa.limiteDeLeituraKmh == 0 ? 17 : 40 / 3.6f);
                }
                else if (etapa.type == C.StageType.VehicleDelivery)
                {
                    Passo(ponto, carro, 2);
                    Passo(ponto, carro - 1);
                    Exigir(exec.Data.stage == i, "só aceita o carro certo parado");
                    Passo(ponto, carro);
                }
                else
                {
                    Passo(ponto, carro, usar: true);
                    Passo(ponto + Vector3.up * 5, usar: true);
                    Exigir(exec.Data.stage == i, "contato a pé no piso certo");
                    Passo(ponto, usar: true);
                }
                Exigir(exec.Data.stage == i + 1, "etapa " + i);
                var salvo = exec.Data.Copy();
                var cp = new CostaCheckpoint { node = id, position = ponto, execution = salvo };
                Exigir(livro.SaveCheckpoint(conta, cp), "persistir etapa");
                livro = new CostaLedger(caminho);
                conta = livro.ContaSoloExistente;
                exec = new Exec(no, conta.checkpoint.execution);
                Exigir(exec.Data.stage == i + 1 && exec.Data.runId == salvo.runId && conta.cash == saldo,
                    "reabrir sem crédito antecipado");
            }
            exec.Saved();
            var prova = exec.Proof(conta.campaign);
            C.ChoicePoint(no, out var fim);
            bool Creditar() => campanha.TryAdvance(livro, conta, 0, id, 0, fim, false, null,
                snapshot: new CostaCheckpoint { node = id, position = fim }, proof: prova);
            Exigir(Creditar() && !Creditar(), "clique repetido");
            livro = new CostaLedger(caminho);
            conta = livro.ContaSoloExistente;
            Exigir(!Creditar() && conta.cash == saldo + 1800 && conta.campaign.node == "cl2_07" &&
                conta.campaign.consequences.Count(r => r.choice == "cl2_onda_curta_fim") == 1,
                "um recibo, um pagamento após recarregar");
            Exigir(campanha.ParaReplay(conta.campaign, id)?.node == id, "o diário reconhece o replay");
        }
        Console.WriteLine($"Onda Curta · domínio: {checks} verificações, duas vias, falha, retomada e recompensa única.");
    }
}
