using UnityEngine;

namespace CostaLivre
{
    internal static class CostaLuzDetalhe
    {
        internal static bool FarolAlto(float velocidade, float chuva, bool jaAlto) =>
            velocidade >= (jaAlto ? 16f : 22f) && chuva < (jaAlto ? .53f : .42f);

        internal static (float Alcance, float Externo, float Interno, float Inclinacao, float Intensidade)
            Facho(float alto, bool movel, float noite, float chuva)
        {
            alto = movel ? 0f : Mathf.Clamp01(alto);
            float intensidade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.17f, .70f, noite));
            return (Mathf.Lerp(movel ? 24f : 35f, 62f, alto), Mathf.Lerp(65f, 33f, alto),
                Mathf.Lerp(31f, 19f, alto), Mathf.Lerp(.157f, .055f, alto),
                intensidade * Mathf.Lerp(10.7f, 22.4f, alto) * (1f - .24f * Mathf.Clamp01(chuva)));
        }

        internal static float SombraDeContato(float folga, float maximo, bool roda) =>
            (roda ? .27f : .31f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(folga / maximo)));

        internal static bool SombraDoPoste(bool permite, float noite, float distancia, bool anterior) =>
            permite && noite > (anterior ? .28f : .40f) && distancia < (anterior ? 17f : 14f);

        internal static bool TrocarPoste(float novo, float atual) =>
            novo + 2.2f < atual;

        internal static int Oclusao(int pedido, bool suporta, bool extremo, int pressao) =>
            suporta && !extremo && pressao < 2 ? Mathf.Clamp(pedido, 0, 2) : 0;

        internal static Color MisturaDeRebote(Color ceu, Color horizonte, Color sol, Color piso,
            float energia, float ocaso)
        {
            // Misturar radiâncias em espaço linear: verde do asfalto e
            // vermelho do ocaso não ganham energia ao converter para sRGB.
            Color indireta = Color.Lerp(ceu, horizonte, .34f).linear * .64f;
            Color refletida = piso.linear * (indireta + sol.linear * (energia * (.48f - .18f * ocaso)));
            Color sRGB = refletida.gamma;
            sRGB.a = 1f;
            return sRGB;
        }
    }
}
