using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaMap
    {
        private bool medindoCaminhada;
        private (Vector3 Origem, Vector3 Destino, double Consulta, bool Pt, float Velocidade) chaveCaminhada;
        private string faixaDaCaminhada;

        private string MedirCaminhada(Vector3 origem, Vector3 destino, float velocidade)
        {
            var leitura = ocupadoP1;
            // Usa só o resultado da rota que já aparece no mapa; não consulta o NavMesh de novo.
            if (leitura.UltimaBusca < 0)
                return L("Calculating walking route…", "Calculando rota a pé…");
            if (leitura.Ate != destino || (origem - leitura.De).sqrMagnitude > 4f)
                return L("Walk · Toggle again to refresh the route", "A pé · Reative para atualizar a rota");
            var chave = (origem, destino, leitura.UltimaBusca, Portuguese, velocidade);
            if (faixaDaCaminhada != null && chave == chaveCaminhada)
                return faixaDaCaminhada;

            chaveCaminhada = chave;
            faixaDaCaminhada = L("No verified walking route to this spot", "Sem rota a pé verificada para este ponto");
            var rota = leitura.Pontos;
            int total = leitura.Quantidade;
            if (total < 2 || total >= rota.Length) return faixaDaCaminhada;
            Vector3 a = rota[0] - origem, b = destino - rota[total - 1];
            if (!CostaCaminhadaNoMapa.PontasValidas(total, rota.Length, a.x * a.x + a.z * a.z,
                b.x * b.x + b.z * b.z, a.y, b.y))
                return faixaDaCaminhada;

            double soma = a.magnitude + b.magnitude;
            for (int i = 1; i < total; i++)
                soma += Vector3.Distance(rota[i - 1], rota[i]);
            float reta = Vector3.Distance(origem, destino);
            if (!CostaCaminhadaNoMapa.Medir(soma, reta, velocidade, out int metros, out int segundos))
                return faixaDaCaminhada;
            string duracao = segundos < 60 ? $"{segundos}s" : L($"~{Mathf.CeilToInt(segundos / 60f)} min",
                $"~{Mathf.CeilToInt(segundos / 60f)} min");
            string percurso = CostaHudTexto.Distancia(metros);
            string direto = CostaHudTexto.Distancia(Mathf.RoundToInt(reta));
            return faixaDaCaminhada = L($"Walk estimate: {percurso} · {duracao} · Direct: {direto}",
                $"Estimativa a pé: {percurso} · {duracao} · Em linha reta: {direto}");
        }
    }
}
