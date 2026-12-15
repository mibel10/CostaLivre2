using System;

namespace CostaLivre
{
    // Velocidades em módulo. O sinal da marcha é aplicado pelo condutor.
    // O contato consome distância, mas a energia depende do ângulo da batida,
    // não da fração do quadro que sobrou entre dois obstáculos.
    internal readonly struct CostaContatoDaRua
    {
        internal const float Margem = .07f;
        internal readonly float Livre, Desvio, Saida, Normal;

        internal CostaContatoDaRua(float velocidade, float percurso, float distancia,
            float alinhamentoPlano, float alinhamentoReal)
        {
            this = default;
            if (!float.IsFinite(velocidade + percurso + distancia + alinhamentoPlano + alinhamentoReal)
                || velocidade < 0f || percurso < 0f || distancia < 0f) return;
            Livre = Math.Clamp(distancia - Margem, 0f, percurso);
            Normal = velocidade * Math.Clamp(-alinhamentoReal, 0f, 1f);
            float mantido = CostaConducao.RetencaoNaParede(alinhamentoPlano);
            Saida = velocidade * mantido;
            Desvio = CostaConducao.DesvioRestante(percurso, Livre, mantido);
        }

        // Um único lançamento de feedback e uma única aplicação de dano
        // por manobra. Prefira o segundo ponto só se ele foi mais forte.
        internal bool PredominaSobre(CostaContatoDaRua primeiro) => Normal > primeiro.Normal;

        // Inclui o fim do segmento, sem consultar além da quina. Em uma
        // batida de frente, a velocidade de saída não apaga o trecho já varrido.
        internal static int Amostras(float distancia, float meiaExtensao)
        {
            if (!(distancia > .0001f) || !(meiaExtensao > .01f) ||
                !float.IsFinite(distancia + meiaExtensao)) return 0;
            return (int)Math.Ceiling(Math.Min(8f, distancia / meiaExtensao));
        }
    }
}
