using System;

namespace CostaLivre
{
    // Só para a apresentação da réplica. Não participa da física ou da
    // autoridade; pacote ausente nunca inventa uma nova posição.
    internal static class CostaContinuidadeVisual
    {
        internal const double JanelaDeLocomocao = .32d;
        internal const double LacunaDoMorador = .60d;

        internal static bool MovimentoObsoleto(double idade) => idade > JanelaDeLocomocao;

        internal static bool CortarMorador(double dt, float distancia2, float velocidadeAnterior, float velocidadeAtual)
        {
            if (!double.IsFinite(dt) || dt < 0d || dt > LacunaDoMorador || !float.IsFinite(distancia2) ||
                distancia2 < 0f || !float.IsFinite(velocidadeAnterior) || !float.IsFinite(velocidadeAtual))
                return true;

            // NPCs feridos/arremessados têm velocidade superior à caminhada.
            // Dê margem à amostragem de 12 Hz sem cruzar ruas em um único pacote.
            float tolerancia = 2.4f + Math.Clamp(Math.Max(velocidadeAnterior, velocidadeAtual), 0f, 40f) *
                Math.Clamp((float)dt + .08f, .08f, .25f);
            return distancia2 > tolerancia * tolerancia;
        }
    }
}
