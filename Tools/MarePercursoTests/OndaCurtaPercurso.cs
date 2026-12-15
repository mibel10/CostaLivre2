using UnityEngine;
using Cam = CostaLivre.CostaCampaign;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static void TestarOndaCurta(string pasta)
        {
            int inicio = verificacoes;
            for (int i = 0; i < 4; i++)
            {
                var jogo = new HarborRun();
                jogo.Iniciar(100 + i, pasta);
                try { jogo.PercorrerOndaCurta((i & 1) != 0); }
                finally { jogo.campaignRunner.Dispose(); }
            }
            Console.WriteLine($"Onda Curta · executor solo: {verificacoes - inicio} verificações em 30/45/60/120 Hz simulados.");
        }

        private void PercorrerOndaCurta(bool leste)
        {
            numero = 6;
            Exigir(jobs.Ledger.SaveCampaign(jobs.Account, null, 0, new Cam.Progress { node = "cl2_06" }, 0),
                "Entrada no capítulo 6");
            Passo(P("workshop"));
            foreach (var etapa in Capitulo.stages) EtapaAtual(etapa);
            Escolher(Array.FindIndex(Capitulo.choices, c => c.id == "cl2_06_onda_curta"));
            Exigir(Capitulo.id == CostaCampaignDefinition.OndaCurta, "Onda Curta no diário");
            var saldo = jobs.Account.cash;
            int id = CostaCampaignExecution.RequiredVehicle(Capitulo);
            var saida = P("saida_santa_luz");
            var sinal = P(leste ? "desvio_leste" : "desvio_oeste");
            Passo(P("workshop"));
            EtapaAtual(Capitulo.stages[0]);
            Exigir(avisos[^1] == (CostaText.Portuguese ? Capitulo.stages[0].responsePt : Capitulo.stages[0].responseEn),
                "Gaspar apresenta o receptor");
            Retomar(1);

            void GravarPassagem(Vector3 marco, int proxima)
            {
                Confirmar(proxima);
                TrySaveStage(fronteira: true);
                var cp = jobs.Account.checkpoint;
                Exigir(cp?.execution?.stage == proxima && cp.vehicle == id && cp.vehiclePosition == marco,
                    "O portão registra o carro em movimento");
                AbrirLivro();
                Exigir(RestoreAutoCheckpoint(false), "Reabrir o ponto de passagem");
                Passo(marco, carro:id, dt:0f);
                Confirmar(proxima);
                Exigir(jobs.Account.cash == saldo && car.Speed == 0, "Retoma o carro parado sem crédito");
            }

            Passo(saida - Vector3.forward * 10, carro:id, velocidade:14);
            Passo(saida, carro:id, velocidade:14);
            GravarPassagem(saida, 2);
            Passo(saida, carro:id, dt:56);
            Reiniciar(2);
            Passo(saida, carro:0, dt:100);
            Exigir(campaignRunner.CaptureState() == null, "O carro errado não reinicia a janela");
            Passo(saida, carro:id, dt:100);
            Passo(sinal - Vector3.forward * 10, carro:id, velocidade:15);
            Passo(sinal, carro:id, velocidade:15);
            Exigir(avisos[^1].Contains("40 km/h"), "Aviso de perda de sinal mostra o limite");
            Passo(sinal, carro:id, velocidade:4);
            Confirmar(2);
            Passo(sinal - Vector3.forward * 10, carro:id, velocidade:9);
            Passo(sinal, carro:id, velocidade:9);
            GravarPassagem(sinal, 3);
            Passo(sinal, carro:id, dt:91);
            Reiniciar(3);
            Exigir(campaignRunner.MarcoDaRetomada == sinal, "Retoma pela via escolhida");
            Passo(sinal, carro:id);
            EtapaAtual(Capitulo.stages[3]);
            Retomar(4);
            EtapaAtual(Capitulo.stages[4]);
            Exigir(avisos[^1] == (CostaText.Portuguese ? Capitulo.stages[4].responsePt : Capitulo.stages[4].responseEn),
                "Tomé identifica o píer antes da decisão");
            Confirmar(5);
            Passo(P("press"));
            Escolher();
            Exigir(Capitulo.id == "cl2_07" && jobs.Account.cash == saldo + 1800,
                "O aviso chega à tripulação e paga uma vez");
        }
    }
}
