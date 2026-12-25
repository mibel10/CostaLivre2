using UnityEngine;

namespace CostaLivre
{
    internal static class CostaLuzDetalhe
    {
        // A lente pode ser mais saturada que o facho na rua. As duas paletas
        // mantêm a luminância linear da respectiva cor original (Rec. 709).
        // A chuva e a névoa recebem a mesma luz que o asfalto, via TryCone.
        internal static (Color Emissao, Color Facho) TomDoFarol(int nivel) => nivel switch
        {
            1 => (new Color(.8053f, .8053f, .8053f), new Color(.9318f, .9318f, .9318f)),
            2 => (new Color(.665f, .8193f, 1f), new Color(.77f, .9664f, 1f)),
            3 => (new Color(1f, .7667f, .36f), new Color(1f, .942f, .49f)),
            _ => (new Color(.91f, .79f, .58f), new Color(1f, .923f, .795f))
        };

        // Os filetes existentes acompanham a lente principal sem duplicar
        // o brilho do bloom; o dano, o freio e o conforto já estão no sinal.
        internal static Color EmissaoDoFilete(Color lente, bool traseira) =>
            lente * (traseira ? .68f : .54f);

        internal struct RoteamentoDeLentes
        {
            private bool substituidas, originaisSujas;
            internal void AtivarSubstitutas() => substituidas = true;
            internal bool DeveEnviarOriginais()
            {
                if (!substituidas) return true;
                originaisSujas = true;
                return false;
            }
            internal bool RetirarSubstitutas()
            {
                bool precisa = substituidas && originaisSujas;
                substituidas = originaisSujas = false;
                return precisa;
            }
        }

        // O eixo contrário primeiro freia até parar (CostaVehicle.Integrar).
        // Engatar a ré já parado ou apenas soltar o acelerador não é frear.
        internal static bool PedidoDeFreio(bool botao, float eixo, float velocidade) =>
            botao || Mathf.Abs(eixo) > .03f && eixo * velocidade < 0f;

        // A lente e o reflexo usam a mesma rampa: ataque curto, cauda mais
        // lenta e sem pulso. Em Clarões reduzidos o pico é 3/8 do normal.
        internal static float FreioDaLanterna(float atual, bool frear, bool reduzido, float delta)
        {
            float maximo = reduzido ? .375f : 1f;
            atual = Mathf.Min(atual, maximo);
            if (!(delta > 0f) || !float.IsFinite(delta)) return atual;
            float ritmo = reduzido ? 2f : frear ? 14f : 8f;
            return Mathf.MoveTowards(atual, frear ? maximo : 0f, ritmo * delta);
        }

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

        internal static float PenumbraDeContato(float alturaNormalizada) =>
            Mathf.SmoothStep(1f, 2.12f, Mathf.Clamp01(alturaNormalizada));

        internal static bool SombraDoPoste(bool permite, float noite, float distancia, bool anterior) =>
            permite && noite > (anterior ? .28f : .40f) && distancia < (anterior ? 17f : 14f);

        internal static bool TrocarPoste(float novo, float atual) =>
            novo + 2.2f < atual;

        internal static int Oclusao(int pedido, bool suporta, bool extremo, int pressao) =>
            suporta && !extremo && pressao < 2 ? Mathf.Clamp(pedido, 0, 2) : 0;

        internal static int OclusaoDaRua(int pedido, bool suporta, bool extremo, int perfil,
            int pressao, bool memoria, bool cameraSegura)
        {
            if (perfil < 2 || memoria || !cameraSegura) return 0;
            int modo = Oclusao(pedido, suporta, extremo, pressao);
            return perfil == 2 || pressao > 0 ? Mathf.Min(1, modo) : modo;
        }

        internal static (int Distancia, int Lado, int Faixas) OrcamentoSombraDaRua(int distancia, int lado,
            int faixas, bool dupla, bool memoria, int pressao)
        {
            if (distancia <= 0) return (0, 512, 1);
            bool restrito = dupla || memoria || pressao >= 2;
            return (Mathf.Min(distancia, restrito ? 48 : 82),
                Mathf.Min(lado, restrito ? 1024 : 2048),
                Mathf.Min(faixas, restrito ? 2 : 4));
        }

        internal static float ReboteDoPiso(float borda, float intensidade) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.05f, 1.6f, borda)) * Mathf.Clamp(intensidade * .22f, 0f, .95f);

        internal static float IntensidadeDoReflexo(float noite, float nuvens, bool interior, bool orla)
        {
            float cobertura = Mathf.Clamp01(nuvens);
            float escuro = Mathf.Clamp01(noite);
            if (interior) return Mathf.Lerp(.91f, .70f, escuro) * (1f - .065f * cobertura);
            // A faixa aberta da orla ainda reflete céu e mar; nas ruas
            // construídas a reserva noturna vem dos pontos de luz no cubo.
            return Mathf.Lerp(orla ? 1.02f : .96f, orla ? .19f : .26f, escuro) *
                (1f - (orla ? .27f : .33f) * cobertura);
        }

        internal static float MisturaDaSondaNoVidro(bool mundo, int preset, bool mobile, int mobileTier,
            int pressao, bool captura, bool local)
        {
            if (!mundo || pressao >= 5 || (mobile && (preset <= 1 || mobileTier >= 2))) return 0f;
            if (captura && !mobile) return .85f;
            return local || preset >= 2 && !mobile ? (mobile ? .42f : .55f) : 0f;
        }

        // Materiais disponíveis ao aplicar a pintura: sem pass adicional,
        // sem instanciação de material ou atualização por quadro.
        internal static (float Metal, float Polimento, float Verniz) ReflexoDaPintura(int pintura) => pintura switch
        {
            2 => (.12f, .19f, 0f),     // Fosca: reflexo difuso, não preto lavado.
            3 => (.52f, .95f, .96f),   // Perolizada: verniz espelhado solar vibrante.
            _ => (.66f, .90f, .58f)    // Metálica: reflexo arcade forte sem virar espelho cromado.
        };

        // O polimento do pigmento e o brilho da camada externa são independentes.
        // O verniz de fábrica resiste menos à maresia; a repintura não herda isso.
        internal static float BrilhoDoVerniz(int pintura, float polimento, float desgaste = 0f) =>
            pintura switch
            {
                2 => .22f,
                3 => .97f,
                1 => .86f,
                _ => Mathf.Clamp01(.32f + .67f * polimento - .25f * Mathf.Clamp01(desgaste))
            };

        // Luz difusa da fachada, sem depender de uma lâmpada nem de um
        // relâmpago. Um único fator serve às duas zonas do mesmo andar.
        internal static float EntradaDiurna(float alturaSolar, float nuvens, float chuva) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.035f, .55f, alturaSolar)) *
            (1f - .54f * Mathf.Clamp01(nuvens)) * (1f - .34f * Mathf.Clamp01(chuva));

        internal static bool PisoIluminado(bool ativo, float entrada, bool lampadaA, bool lampadaB) =>
            ativo && (entrada > .005f || lampadaA || lampadaB);

        internal static Color CorDaFachada(float alturaSolar, float nuvens) =>
            Color.Lerp(new Color(1f, .78f, .59f), new Color(.84f, .93f, 1f),
                Mathf.Max(Mathf.Clamp01(nuvens), Mathf.InverseLerp(.04f, .46f, alturaSolar)));

        // O piso poroso escurece enquanto ainda se vê bem o grão das placas.
        // O reflexo mais liso surge só quando se forma um filme acima delas.
        // Reutiliza os mesmos mapas e o mesmo shader em todos os presets.
        internal static (Color Cor, float Brilho, float Relevo) FilmeDoPasseio(
            Color tinta, float agua, bool mascara, bool detalhe)
        {
            if (!float.IsFinite(agua)) agua = 0f;
            float drenagem = Mathf.Lerp(.16f, .29f, Mathf.Clamp01(tinta.grayscale));
            float absorcao = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(drenagem, .72f, agua));
            float filme = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(drenagem + .17f, .94f, agua));
            return (Color.Lerp(tinta, tinta * new Color(.72f, .77f, .78f, 1f), absorcao),
                Mathf.Lerp(.21f, .57f, filme) * (mascara ? 1.29f : 1f),
                Mathf.Lerp(detalhe ? .89f : .65f, .43f, filme));
        }

        // A tinta selada pega brilho cedo; o pigmento continua legível
        // e o granulado só recua quando a lâmina de água cobre a pintura.
        internal static (Color Cor, float Brilho, float Relevo) FilmeDaTintaViaria(
            Color tinta, float agua, bool mascara, bool detalhe, bool android)
        {
            if (!float.IsFinite(agua)) agua = 0f;
            float brilho = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .73f, agua));
            float cobertura = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.29f, .87f, agua));
            return (Color.Lerp(tinta, tinta * new Color(.97f, .97f, .97f, 1f), cobertura),
                Mathf.Lerp(.47f, android ? .68f : .91f, brilho) * (mascara ? 1f : .77f),
                Mathf.Lerp(detalhe ? .78f : .51f, .28f, cobertura));
        }

        // A luz principal deixa ver a pintura do carro; o segundo foco
        // ainda aquece a madeira. Preserva a luminância linear de cada foco.
        internal static Color LuzDoAtelie(Color ambar, bool principal)
        {
            Color linear = ParaLinear(ambar);
            float y = .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;
            Color luz = Color.Lerp(linear, new Color(y, y, y), principal ? .78f : .42f);
            return new Color(ParaSrgb(luz.r), ParaSrgb(luz.g), ParaSrgb(luz.b), ambar.a);
        }

        internal static Color EmissaoDoHorizonte(int bairro, float noite)
        {
            if (!(noite > 0f)) return Color.black;
            Color tom = bairro switch
            {
                0 => new Color(.75f, .53f, .28f), // cais de Calado
                1 => new Color(.49f, .66f, .78f), // torres de Vértice
                _ => new Color(.77f, .48f, .37f)  // hotéis de Costa Rosa
            };
            float inicio = bairro == 1 ? .27f : .10f;
            float acesa = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inicio, .90f, noite));
            return new Color(tom.r * acesa * 2.02f, tom.g * acesa * 2.02f, tom.b * acesa * 2.02f, 1f);
        }

        // Estado do comando enviado à luz, não da câmera. Sem tolerância:
        // até a menor diferença de intensidade ainda é publicada.
        internal struct EscalarDoPoste
        {
            private float ultimo;
            private bool enviado;
            internal bool DeveEnviar(float valor)
            {
                if (enviado && ultimo == valor) return false;
                ultimo = valor;
                enviado = true;
                return true;
            }
        }

        internal enum Vitrine { Padrao, Cafe, Joalheria, Informatica }

        // A luminária frontal determina a leitura da vitrine. Os fundos
        // mantêm a cor de serviço; não há uma lâmpada extra atrás da janela.
        internal static Color TomDaVitrine(Color original, Vitrine estabelecimento, float noite, float atividade)
        {
            if (estabelecimento == Vitrine.Padrao || !(noite > 0f) || !(atividade > 0f))
                return original;
            Color tom = estabelecimento switch
            {
                Vitrine.Cafe => new Color(1f, .61f, .31f),         // âmbar de cafeteria
                Vitrine.Joalheria => new Color(1f, .89f, .69f),    // latão e creme
                Vitrine.Informatica => new Color(.65f, .87f, 1f),  // branco azulado
                _ => original
            };
            float peso = .68f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .82f, noite)) *
                Mathf.Clamp01(atividade);
            return Color.Lerp(original, tom, peso);
        }

        internal static Color MisturaDeRebote(Color ceu, Color horizonte, Color sol, Color piso,
            float energia, float ocaso)
        {
            // Misturar radiâncias em espaço linear: verde do asfalto e
            // vermelho do ocaso não ganham energia ao converter para sRGB.
            Color indireta = ParaLinear(Color.Lerp(ceu, horizonte, .34f)) * .64f;
            Color refletida = ParaLinear(piso) * (indireta + ParaLinear(sol) * (energia * (.48f - .18f * ocaso)));
            Color sRGB = new(ParaSrgb(refletida.r), ParaSrgb(refletida.g), ParaSrgb(refletida.b));
            sRGB.a = 1f;
            return sRGB;
        }

        private static Color ParaLinear(Color cor) => new(ParaLinear(cor.r), ParaLinear(cor.g), ParaLinear(cor.b));
        private static float ParaLinear(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
        private static float ParaSrgb(float v) => v <= .0031308f ? v * 12.92f : 1.055f * Mathf.Pow(v, 1f / 2.4f) - .055f;
    }
}
