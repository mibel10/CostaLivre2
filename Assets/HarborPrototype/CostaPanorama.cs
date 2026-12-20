using UnityEngine;

namespace CostaLivre
{
    internal static class CostaPanorama
    {
        internal const float AberturaCentral = .245f, TransicaoDaEncosta = .18f;
        internal const float RampaInicio = -106f, RampaFim = -99.25f;
        internal const float DeckFim = -91.85f, DeckSul = -54.28f, DeckNorte = -51.58f;
        internal const float ZDaRampa = -52.92f, LarguraRampa = 2.35f, Acrescimo = 1.65f;

        // Frequência baixa mantém a clareira aberta nas malhas simplificadas.
        // Nas duas pontas a curva e a derivada são zero; não aparece uma emenda.
        internal static float PesoDaAbertura(float t)
        {
            float d = Mathf.Abs(t-.5f);
            float k = Mathf.Clamp01((d-AberturaCentral)/TransicaoDaEncosta);
            return 1f-k*k*(3f-2f*k);
        }

        internal static float OndaDaCalcada(float metro)
            => Mathf.Sin(metro * (2f * Mathf.PI / 3.84f)) * .36f;
    }
}
