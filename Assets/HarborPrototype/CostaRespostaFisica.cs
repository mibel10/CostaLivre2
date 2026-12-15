using System;

namespace CostaLivre
{
    // A resposta só descreve a pose. Posição, vida e o relógio da ação continuam
    // pertencendo ao controlador/host. Todos os ângulos estão em graus.
    internal static class CostaRespostaFisica
    {
        internal static float Suave(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        internal static float Abalo(float fase, float intensidade)
        {
            if (!(fase > 0f && fase < 1f) || float.IsNaN(intensidade) || float.IsInfinity(intensidade)) return 0f;
            float ataque = Suave(fase / .18f) * (1f - Suave((fase - .18f) / .43f));
            float volta = Suave((fase - .47f) / .22f) * (1f - Suave((fase - .69f) / .31f));
            return (6f + 16f * Math.Clamp(intensidade, 0f, 1f)) * (ataque - .14f * volta);
        }
    }
}
