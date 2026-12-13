using System;

namespace CostaLivre
{
    // Valores compartilhados pela cúpula, névoa e sondas de reflexão.
    // Mantém a iluminação indireta barata, sem novas luzes no celular.
    internal static class CostaClimaVisual
    {
        internal static float Unidade(float valor) =>
            float.IsFinite(valor) ? Math.Min(1f, Math.Max(0f, valor)) : 0f;

        internal static float Hora(float valor, float anterior)
        {
            if (!float.IsFinite(valor))
                return float.IsFinite(anterior) ? anterior : 12f;
            float hora = valor % 24f;
            return hora < 0f ? hora + 24f : hora;
        }

        internal static float HaloUrbano(float noite, float nuvens, float pisoMolhado, float relampago) =>
            Unidade(noite) * (.08f + .26f * Unidade(nuvens) + .18f * Unidade(pisoMolhado)) *
                (1f - Unidade(relampago));

        internal static float Reflexo(float luzDoDia, float molhado, float nuvens)
        {
            float dia = Unidade(luzDoDia);
            return .75f + .30f * dia + (1f - dia) * Unidade(molhado) * (.15f - .06f * Unidade(nuvens));
        }

        // Não reusar história de luminância depois de uma troca de câmera,
        // perda de quadro de render, suspensão ou transição menu ↔ mundo.
        internal static bool PodeAdaptar(int camera, int anterior, bool mundo, bool mundoAnterior,
            int quadro, int ultimo, float dt) => camera == anterior && mundo == mundoAnterior &&
            ultimo == quadro - 1 && dt >= 0f && dt <= .25f;
    }
}
