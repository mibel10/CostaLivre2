using UnityEngine;

namespace CostaLivre
{
    // A mesma direção para a luz, o disco no céu e as fachadas. Não arredondar
    // o relógio desta parte com o da paleta: uma sombra de 20 m denuncia cada salto.
    internal static class CostaLuzDaRua
    {
        internal static Vector3 Direcao(float angulo, float altura) =>
            new Vector3(-Mathf.Cos(angulo), altura * .92f, .36f).normalized;

        internal static (float Pitch, float Yaw) Orientacao(Vector3 direcao, float altura)
        {
            float yaw = Mathf.Atan2(-direcao.x, -direcao.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(Mathf.Clamp01(Mathf.Abs(direcao.y))) * Mathf.Rad2Deg;
            // A troca sol/lua ocorre com a sombra inteiramente extinta. Nunca girar a
            // projeção 180 graus sobre uma fachada que ainda projeta sombra.
            float dia = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.09f, .09f, altura));
            return (Mathf.Max(.1f, pitch), yaw + (1f - dia) * 180f);
        }

        internal static float Sombra(float altura, float nuvens) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.105f, .35f, altura)) *
            Mathf.Lerp(.93f, .49f, nuvens);

        // O céu ainda é frio. O rebote baixo, dos muros e calçadas, ajuda a ler
        // a mandíbula e a parte inferior da lataria, sem pintar a tela inteira.
        internal static Color Rebote(Color sol, float luz, float nuvens, float chuva, float ganhoNoite)
        {
            var piso = Color.Lerp(new Color(.31f, .275f, .23f), new Color(.23f, .25f, .27f), nuvens);
            piso *= Color.Lerp(Color.white, sol, .32f * (1f - nuvens));
            piso *= Mathf.Lerp(1f, .80f, chuva);
            return Color.Lerp(new Color(.117f, .127f, .162f) * ganhoNoite, piso, luz);
        }

        internal static (float Contraste, float Saturacao) Cor(float noite, float nuvens, float chuva) =>
            (Mathf.Lerp(4f, 0f, noite) * (1f - .52f * Mathf.Clamp01(nuvens)),
                Mathf.Lerp(4f, -1f, noite) - Mathf.Clamp01(chuva) * 2f);

        // Alocar a primeira cascata sobre a rua próxima sem aumentar o atlas.
        internal static float PrimeiraCascata(float distancia) =>
            Mathf.Clamp(13f / Mathf.Max(1f, distancia), .20f, .33f);
    }
}
