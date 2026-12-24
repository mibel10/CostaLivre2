using System;

namespace CostaLivre
{
    // Relógios da patrulha local; não altera a autoridade da sala.
    internal static class CostaRitmoDaPatrulha
    {
        internal const float IntervaloDaPlaca = 1.2f;

        internal static float AdiarPlacaAposFuga(float anterior, float agora) =>
            Math.Max(anterior, agora + IntervaloDaPlaca);

        internal static bool ConfirmarSinal(ref float prazo, bool sinal, float agora, float reacao)
        {
            if (!sinal)
            {
                prazo = 0f;
                return false;
            }
            if (prazo == 0f) prazo = agora + reacao;
            return agora >= prazo;
        }

        internal static float ProgressoDaPrisao(float atual, int nivel, bool aoAlcance, float dt)
        {
            if (nivel <= 0) return 0f;
            if (!(dt > 0f) || !float.IsFinite(dt)) return atual;
            // A simulação local não confirma uma prisão durante um salto do relógio.
            float passo = Math.Min(dt, .15f);
            return Math.Clamp(atual + passo * (aoAlcance ? 1f / 1.35f : -.95f), 0f, 1f);
        }

        internal static float RaioComDisfarce(float raioBase, float fatorIdentidade)
        {
            if (!float.IsFinite(raioBase) || raioBase <= 0f) return 0f;
            float fator = float.IsFinite(fatorIdentidade) ? Math.Clamp(fatorIdentidade, 0.25f, 1.5f) : 1f;
            return raioBase * fator;
        }
    }
}
