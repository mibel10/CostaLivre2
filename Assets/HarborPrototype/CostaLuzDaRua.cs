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

        // Modelo analítico de um rebote difuso para as três bandas da URP.
        // A rua recebe a cúpula e o sol; as fachadas recebem a rua. Misturar antes
        // de publicar evita realimentar as próprias cores de um quadro para o outro.
        internal static (Color Ceu, Color Parede, Color Solo) Indireta(Color ceu, Color horizonte, Color sol,
            float dia, float ocaso, float nuvens, float molhado, float noite, float ganhoNoite, float halo)
        {
            // A película de água retira energia da componente difusa mesmo após
            // a chuva parar. O reflexo especular fica por conta das sondas.
            float aberto = 1f - nuvens;
            Color albedo = Color.Lerp(new Color(.51f, .435f, .354f), new Color(.365f, .415f, .456f), nuvens);
            Color difusa = Color.Lerp(ceu, horizonte, .34f) * (.52f + .15f * nuvens);
            Color direta = sol * (aberto * dia * (.36f - .16f * ocaso));
            Color calcada = albedo * (difusa + direta) * (1f - .23f * molhado);
            Color luzDeRua = new Color(.117f, .133f, .166f) * ganhoNoite;
            Color ambar = new Color(.28f, .167f, .077f) * noite * (.12f + .32f * halo);
            Color solo = Color.Lerp(luzDeRua, calcada, dia) + ambar;
            Color parede = Color.Lerp(horizonte, solo, .13f + .09f * ocaso * aberto);
            // Teto baixo devolve parte da luz urbana, sem clarear o dia ou
            // produzir um segundo relâmpago quando o flash já terminou.
            Color zenite = ceu + ambar * (.30f * nuvens);
            zenite.a = parede.a = solo.a = 1f;
            return (zenite, parede, solo);
        }

        internal static (float Contraste, float Saturacao) Cor(float noite, float nuvens, float chuva) =>
            (Mathf.Lerp(4f, 0f, noite) * (1f - .52f * Mathf.Clamp01(nuvens)),
                Mathf.Lerp(4f, -1f, noite) - Mathf.Clamp01(chuva) * 2f);

        // Alocar a primeira cascata sobre a rua próxima sem aumentar o atlas.
        internal static float PrimeiraCascata(float distancia) =>
            Mathf.Clamp(13f / Mathf.Max(1f, distancia), .20f, .33f);
    }
}
