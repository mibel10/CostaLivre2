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

        // Chuva do porto: mesmo centro e mesma faixa para o asfalto e os
        // pneus. O segundo jogador local pode estar do outro lado da cidade.
        internal static float TemporalNaOrla(float intensidade, float x, float z)
        {
            float dx = x - 58f, dz = z - 56f;
            float d2 = dx*dx + dz*dz;
            if (!(d2 < 130f*130f)) return 0f;
            float chuva = Unidade(intensidade);
            if (d2 <= 38f*38f) return chuva;
            float t = (MathF.Sqrt(d2) - 38f) / 92f;
            return chuva * (1f - t*t*(3f-2f*t));
        }

        internal static float Aderencia(float umidade, float temporal, float x, float z) =>
            1f - .36f * Math.Max(Unidade(umidade), temporal > 0f ? TemporalNaOrla(temporal, x, z) : 0f);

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
