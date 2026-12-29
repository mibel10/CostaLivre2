using UnityEngine;

namespace CostaLivre
{
    // A mesma direção para a luz, o disco no céu e as fachadas. Não arredondar
    // o relógio desta parte com o da paleta: uma sombra de 20 m denuncia cada salto.
    internal static class CostaLuzDaRua
    {
        internal static Vector3 Direcao(float angulo, float altura) =>
            DirecaoPeloCosseno(Mathf.Cos(angulo), altura);

        internal static Vector3 DirecaoPeloCosseno(float cosseno, float altura) =>
            new Vector3(-cosseno, altura * .92f, .36f).normalized;

        internal static (float Pitch, float Yaw) Orientacao(Vector3 direcao, float altura)
        {
            float yaw = Mathf.Atan2(-direcao.x, -direcao.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(Mathf.Clamp01(Mathf.Abs(direcao.y))) * Mathf.Rad2Deg;
            // A troca sol/lua ocorre com a sombra inteiramente extinta. Nunca girar a
            // projeção 180 graus sobre uma fachada que ainda projeta sombra.
            float dia = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.09f, .09f, altura));
            return (Mathf.Max(.1f, pitch), yaw + (1f - dia) * 180f);
        }

        internal static float Sombra(float altura, float nuvens, float chuva, bool lua, bool suave)
        {
            // A orientação troca de hemisfério de -.09 a +.09. Manter a faixa
            // sem atlas um pouco maior para não virar uma projeção visível.
            float dia = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.105f, .35f, altura));
            float noite = lua ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .52f, -altura)) : 0f;
            float sol = dia * Mathf.Lerp(suave ? .93f : .78f, .43f, nuvens);
            float luar = noite * .24f * (1f - nuvens);
            return (sol + luar) * Mathf.Lerp(1f, .70f, chuva);
        }

        // Modelo analítico de um rebote difuso para as três bandas da URP.
        // A rua recebe a cúpula e o sol; as fachadas recebem a rua. Misturar antes
        // de publicar evita realimentar as próprias cores de um quadro para o outro.
        internal static (Color Ceu, Color Parede, Color Solo) Indireta(Color ceu, Color horizonte, Color sol,
            float dia, float ocaso, float nuvens, float molhado, float noite, float ganhoNoite, float halo, Color? reboteRegional = null)
        {
            // A película de água retira energia da componente difusa mesmo após
            // a chuva parar. O reflexo especular fica por conta das sondas.
            float aberto = 1f - nuvens;
            // A luz clara devolve arenito quente; o céu encoberto devolve ardósia fria.
            Color albedo = Color.Lerp(new Color(.58f, .424f, .263f), new Color(.304f, .421f, .56f), nuvens);
            if (reboteRegional.HasValue) albedo *= reboteRegional.Value;
            Color difusa = Color.Lerp(ceu, horizonte, .34f) * (.52f + .15f * nuvens);
            Color direta = sol * (aberto * dia * (.36f - .16f * ocaso));
            Color calcada = Color.Lerp(albedo * (difusa + direta),
                CostaLuzDetalhe.MisturaDeRebote(ceu, horizonte, sol, albedo, aberto * dia, ocaso),
                .23f) * (1f - .23f * molhado);
            Color luzDeRua = new Color(.117f, .133f, .166f) * ganhoNoite;
            Color ambar = new Color(.28f, .167f, .077f) * noite * (.12f + .32f * halo);
            Color solo = Color.Lerp(luzDeRua, calcada, dia) + ambar;
            // A faixa lateral recebe um pouco mais da cor dos pisos de cada
            // região sob o sol; na chuva e à noite prevalece o horizonte.
            float paredeRefletida = .13f + .09f * ocaso * aberto +
                .095f * dia * aberto * (1f - .72f * molhado);
            Color parede = Color.Lerp(horizonte, solo, paredeRefletida);
            // Teto baixo devolve parte da luz urbana, sem clarear o dia ou
            // produzir um segundo relâmpago quando o flash já terminou.
            Color zenite = ceu + ambar * (.30f * nuvens);
            zenite.a = parede.a = solo.a = 1f;
            return (zenite, parede, solo);
        }

        // Canal W: bancos de nuvens comuns (0), cirros e estrelas (1),
        // modelagem da borda iluminada (2). Não depende da resolução de saída.
        internal static int DetalheDoCeu(int perfil, int pressao, bool movel)
        {
            if (perfil < 2 || pressao >= 3 || movel && pressao > 0) return 0;
            return !movel && perfil >= 3 && pressao < 2 ? 2 : 1;
        }

        // O sol ainda aparece entre os prédios quando já não projeta sombras.
        // A radiância do disco não acompanha o pico da luz de um relâmpago.
        internal static float Radiancia(float altura, float nuvens, float chuva)
        {
            float alto = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .52f, altura));
            float visivel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.074f, .012f, altura));
            return visivel * Mathf.Lerp(.76f, 1.52f, alto) * (1f - .70f * nuvens) * (1f - .64f * chuva);
        }

        // A curva de saída é única (Neutral). Os parâmetros a seguir entram
        // na LUT nativa da URP, sem segundo blit, LUT externa ou exposição extra.
        internal readonly struct Fotografia
        {
            internal readonly float Contraste, Saturacao, Temperatura, Matiz, Balanco;
            internal readonly Color Sombras, Luzes;
            internal readonly Vector4 Base, Topo;
            internal readonly float Vinheta, Halo, Limiar, Difusao;
            internal readonly bool FiltragemFina;

            internal Fotografia(float altura, float noite, float nuvens, float chuva, float neblina,
                float umidade, bool movel, int perfil, int pressao, bool extremo, bool reduzirClaroes)
            {
                float ocaso = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.24f, .04f, altura)) *
                    (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .51f, altura)));
                float ambar = ocaso * (1f - .69f * nuvens);
                float frio = .55f * chuva + .45f * neblina;
                float ativo = extremo ? 0f : 1f;
                Contraste = ativo * (Mathf.Lerp(5.1f, 1.3f, noite) * (1f - .41f * nuvens)
                    + 1.55f * ambar - .9f * neblina);
                Saturacao = ativo * (Mathf.Lerp(4.2f, 0.4f, noite) + 1.6f * ambar - 2.6f * frio);
                Temperatura = ativo * (1.6f + 3.25f * ambar - 3.1f * frio - 2.5f * noite);
                Matiz = ativo * (-.9f + 1.6f * ambar + .78f * nuvens);

                // Turquesa nas sombras e âmbar nos pontos de luz. Os médios
                // permanecem neutros para preservar pele, roupa e pintura.
                float mar = ativo * (.45f + .24f * noite + .23f * frio);
                float ouro = ativo * (.39f + .38f * ambar + .17f * noite * umidade);
                Sombras = new Color(.5f - .054f * mar, .5f + .016f * mar, .5f + .035f * mar);
                Luzes = new Color(.5f + .055f * ouro, .5f + .012f * ouro, .5f - .048f * ouro);
                Balanco = ativo * (4f * ambar - 3f * noite);
                Base = new Vector4(1, 1, 1, ativo * (.003f + .011f * noite + .004f * frio));
                Topo = new Vector4(1, 1, 1, -ativo * (.004f + .008f * ambar + .006f * umidade));

                bool haloAtivo = !extremo && !movel && perfil >= 2 && pressao < 3 && !reduzirClaroes;
                FiltragemFina = haloAtivo && perfil >= 3 && pressao == 0;
                Halo = haloAtivo ? (.090f + .058f * noite + .035f * umidade + .012f * neblina) *
                    (FiltragemFina ? 1f : .82f) : 0f;
                Limiar = 1.22f - .18f * noite + .06f * ambar;
                Difusao = .41f + .14f * neblina + .06f * chuva;
                Vinheta = ativo * ((movel || perfil < 2) ? .051f : .076f + .023f * noite);
            }
        }

        // As distâncias são fixas no mundo próximo; mudar o alcance não
        // estica o primeiro recorte sobre a rua. Só a última faixa se dissolve.
        internal static (float Alcance, int Lado, int Faixas, Vector3 Divisao, float Borda,
            float Profundidade, float Normal) Atlas(int distancia, int lado, int faixas, float camera, bool mobile)
        {
            float alcance = Mathf.Min(distancia, Mathf.Max(0f, camera - 1f));
            if (mobile)
            {
                alcance = Mathf.Min(58f, alcance);
                lado = Mathf.Min(1024, lado);
                faixas = Mathf.Min(2, faixas);
            }
            if (alcance <= 0f) return (0f, 512, 1, Vector3.zero, 0f, 0f, 0f);
            float primeira = faixas == 1 ? 1f : faixas == 2
                ? Mathf.Clamp(13f / alcance, .18f, .35f)
                : Mathf.Clamp(12f / alcance, .085f, .18f);
            Vector3 divisao = faixas == 4
                ? new Vector3(primeira, Mathf.Clamp(33f / alcance, .24f, .39f), Mathf.Clamp(68f / alcance, .51f, .69f))
                : new Vector3(primeira, 0f, 0f);
            // URP mede viés em texels. Compensar a resolução efetiva da
            // primeira faixa para manter contato de sapatos e pneus no chão.
            int texels = faixas == 1 ? lado : lado / 2;
            float passo = alcance * primeira / texels;
            float grosso = Mathf.InverseLerp(.011f, .052f, passo);
            float profundidade = Mathf.Lerp(.33f, .21f, grosso) + (mobile ? .12f : 0f);
            float normal = Mathf.Lerp(.48f, .31f, grosso) + (mobile ? .14f : 0f);
            float borda = Mathf.Clamp((mobile ? 10f : 14f) / alcance, .12f, .28f);
            return (alcance, lado, faixas, divisao, borda, profundidade, normal);
        }
    }
}
