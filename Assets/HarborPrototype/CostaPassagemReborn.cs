using System;

namespace CostaLivre
{
    // Direção, relógio e decisão independentes das consultas a PhysX. A fase de
    // apoio é a mesma das mãos do Dia 3 e da trajetória aceita pelo anfitrião.
    internal static class CostaPassagemReborn
    {
        internal const float FimDaSubida = .62f;
        internal static bool CruzaTopo(float fase, float proxima) =>
            fase < FimDaSubida && proxima >= FimDaSubida;

        // Uma sonda de .66 m deve enxergar a face ANTES da cápsula encostar.
        // Em vez de consultar a cada quadro, espaçar também pela distância.
        internal static float IntervaloDeSonda(float velocidade, bool celular) =>
            Math.Min(celular ? .115f : .06f, .28f / Math.Max(1f, velocidade));

        internal static bool Entrada(bool podeMover, bool solicitouRolamento, bool agachar,
            bool choque, bool estaMirando, bool emRecarga) =>
            podeMover && !solicitouRolamento && !agachar && !choque && !estaMirando && !emRecarga;

        // Apenas obstáculos baixos de corrida livre usam o ritmo curto. Em sala
        // a duração permanece canônica; não alargar os limites aprovados pelo host.
        internal static float Duracao(float baseSegundos, bool emSala, bool assistida,
            float altura, float rapidez)
        {
            if (emSala || !assistida) return baseSegundos;
            float alturaBaixa = Math.Min(1f, Math.Max(0f, (.98f - altura) / .63f));
            float embalo = Math.Min(1f, Math.Max(0f, (rapidez - 2.5f) / 5.4f));
            return baseSegundos * (1f - .24f * alturaBaixa * embalo);
        }

        internal readonly struct PassoNaParede
        {
            internal readonly float Fase, Tempo, Subida;
            internal PassoNaParede(float anterior, float segundos, float total)
            {
                Fase = Math.Min(1f, anterior + Math.Max(0f, segundos) / total);
                Tempo = (Fase - anterior) * total;
                // Integra a velocidade vertical linear entre as duas fases. A
                // última amostra não avança além da extensão do contato.
                Subida = Tempo * (1.35f - 3.25f * ((anterior + Fase) * .5f));
            }
        }

        internal static float AcumularBloqueio(float anterior, float previsto, float avancou, float tempo) =>
            avancou < previsto * .22f ? anterior + tempo : 0f;
    }
}
