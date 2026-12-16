using System;
using System.Diagnostics;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarTemporalDoPorto()
        {
            var sol = HarborWeather.Conditions.At(11f);
            var temporal = new CostaCitizenWeather(sol.Rain, sol.Mist, temporalDaOrla: .89f);
            var ponto = new Vector3(29f, 0f, 36.67f);
            var fora = new Vector3(-122f, 0f, 21f);
            Verificar(temporal.RainAt(ponto) == .89f && temporal.RainAt(fora) == 0f, "chuva fica no porto");
            var roteiro = sol.ComTemporalDaCampanha(.69f);
            var ambas = new CostaCitizenWeather(roteiro.Rain, roteiro.Mist, temporalDaOrla: .89f);
            Verificar(ambas.RainAt(fora) == .69f && ambas.RainAt(ponto) == .89f, "roteiro e orla não somam");
            var turno = new CostaCompromisso(CostaPeriodo.Passeio);
            CostaReacaoAoTempo rotina = default;
            Verificar(rotina.Decidir(turno, 1, temporal.RainAt(ponto), true, false, 0) == CostaCitizenGoal.Shelter,
                "pancada muda o passeio");
            Verificar(rotina.Decidir(turno, 2, temporal.RainAt(ponto), false, true, 0) == CostaCitizenGoal.Escape,
                "perigo tem prioridade");
            Verificar(rotina.Decidir(turno, 3, 0f, false, false, 0) == CostaCitizenGoal.Shelter &&
                rotina.Decidir(turno, 6, 0f, false, false, 0) == turno.Meta, "retomada do passeio");
            for (int i = -200; i <= 200; i++)
            {
                var pos = new Vector3(i, 0, 56f);
                Verificar(ambas.RainAt(pos) == roteiro.ComTemporalDaOrla(.89f, pos).Rain, "mesma frente da cena");
            }
            static void Medir(string nome, CostaCitizenWeather clima)
            {
                // Evitar incluir o JIT de RainAt na primeira série.
                float soma = 0;
                for (int i = 0; i < 30000; i++) soma += clima.RainAt(new Vector3(i & 255, 0, 56));
                GC.KeepAlive(soma);
                soma = 0;
                var inicio = Stopwatch.GetTimestamp();
                long memoria = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 200000; i++)
                    soma += clima.RainAt(new Vector3((i & 255) - 110, 0, 56));
                long alocado = GC.GetAllocatedBytesForCurrentThread() - memoria;
                double ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
                Console.WriteLine($"RainAt · bancada {nome} 200000 consultas: {ms:F2} ms, {alocado} B, soma {soma:F0}");
                Verificar(alocado == 0, "consulta sem alocações");
            }
            Medir("seco", new CostaCitizenWeather(0f));
            Medir("temporal", temporal);
        }
    }
}
