using System;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        internal enum Style { Sedan, Compact, Executive, Super, Track, StreetBike, Cruiser, Kombi, Voluta, Vertice, Arraia, Vento, Duna, Samba, Furia, Corvo, Falcao, Lince, Brasa, Vila, Serra, Flecha, Caminhao, Guincho, Ambulancia, Scooter, Cross, Superbike, Picape, Conversivel, Muscle }

        internal const float BrakeAcceleration = 20f;
        internal const float NitroSpeedMultiplier = 1.32f;
        internal const float NitroAccelerationMultiplier = 1.48f;
        internal const float NitroThreshold = .04f;
        private const float YawPerMeter = 23f;

        internal static (float Final, float Motor, float Direcao) MotorOriginal(Style estilo) => estilo switch
        {
            Style.Caminhao => (22f, 6.8f, .73f),
            Style.Guincho => (24f, 7.6f, .83f),
            Style.Ambulancia => (28f, 9.2f, .89f),
            Style.Furia => (42, 16.8f, 1.07f),
            Style.Corvo => (46, 17.6f, 1.00f),
            Style.Falcao => (38, 14.8f, 1.10f),
            Style.Lince => (36, 13.9f, 1.15f),
            Style.Brasa => (20, 8.9f, 1.18f),
            Style.Vila => (22, 8.6f, 1.10f),
            Style.Serra => (30, 10.8f, 1.00f),
            Style.Flecha => (39, 22.5f, 1.46f),
            Style.Scooter => (24f, 13.2f, 1.54f),
            Style.Cross => (33f, 18.8f, 1.48f),
            Style.Superbike => (47f, 24.5f, 1.42f),
            Style.Picape => (31f, 11.8f, 1.01f),
            Style.Conversivel => (37f, 14.6f, 1.12f),
            Style.Muscle => (41f, 16.4f, 1.04f),
            Style.Voluta => (36, 14.1f, 1.16f),
            Style.Vento => (60, 22.5f, 1.03f),
            Style.Duna => (23, 9.9f, 1.02f),
            Style.Samba => (29, 11.4f, 1.08f),
            Style.Arraia => (43, 15.8f, .99f),
            Style.Vertice => (40, 15.4f, 1.01f),
            Style.Kombi => (13.5f, 5.2f, .95f),
            Style.Super => (34, 13, 1.05f),
            Style.Track => (39, 15, 1.04f),
            Style.Compact => (20, 8.8f, 1.22f),
            Style.Executive => (24, 8.4f, 1.02f),
            Style.StreetBike => (38, 22, 1.45f),
            Style.Cruiser => (29, 16.5f, 1.29f),
            _ => (21, 8, 1.12f),
        };

        internal readonly struct Handling
        {
            internal readonly float SteeringResponse, FastSteer, Cornering, Recovery, Coast, Brakes;
            internal readonly float Launch, Midrange, HighGear, Spring, Damping, BodyRoll, WheelAngle;
            internal Handling(float response, float fastSteer, float cornering, float recovery, float coast, float brakes,
                float launch, float midrange, float highGear, float spring, float damping, float bodyRoll, float wheelAngle)
            {
                SteeringResponse = response;
                FastSteer = fastSteer;
                Cornering = cornering;
                Recovery = recovery;
                Coast = coast;
                Brakes = brakes;
                Launch = launch;
                Midrange = midrange;
                HighGear = highGear;
                Spring = spring;
                Damping = damping;
                BodyRoll = bodyRoll;
                WheelAngle = wheelAngle;
            }

            internal float PowerAt(float speedFraction)
            {
                float speed = Math.Clamp(speedFraction, 0f, 1f);
                float entrega = speed < .46f
                    ? Launch + (Midrange - Launch) * (speed * (1f / .46f))
                    : Midrange + (HighGear - Midrange) * ((speed - .46f) * (1f / .54f));
                // A potência de pico é a mesma que o anfitrião admite por segundo.
                // Evita que marchas > 1 excedam a aceleração aceita na rede.
                return entrega / Math.Max(1f, Math.Max(Launch, Math.Max(Midrange, HighGear)));
            }
        }

        internal static Handling CategoryHandling(Style vehicleStyle) => vehicleStyle switch
        {
            Style.Caminhao => new(9f, 59f, .76f, .81f, 3.6f, .83f, 1.24f, .94f, .72f, .84f, 1.10f, 1.30f, 24f),
            Style.Guincho => new(11f, 65f, .82f, .88f, 3.8f, .94f, 1.14f, .97f, .80f, .89f, 1.13f, 1.20f, 26f),
            Style.Ambulancia => new(14f, 73f, .90f, .97f, 4.1f, 1.04f, 1.10f, 1.05f, .88f, .93f, 1.14f, 1.09f, 28f),
            Style.Furia => new(21f, 69f, 1.24f, 1.08f, 4.7f, 1.28f, 1.02f, 1.22f, 1.04f, 1.33f, 1.20f, .60f, 26f),
            Style.Corvo => new(19f, 64f, 1.30f, 1.02f, 4.9f, 1.34f, 1.08f, 1.24f, 1.10f, 1.40f, 1.24f, .54f, 25f),
            Style.Falcao => new(20f, 76f, 1.12f, 1.02f, 4.4f, 1.15f, 1.06f, 1.16f, .96f, 1.20f, 1.14f, .74f, 28f),
            Style.Lince => new(22f, 80f, 1.07f, 1.10f, 4.5f, 1.08f, 1.10f, 1.10f, .90f, 1.08f, 1.08f, .86f, 30f),
            Style.Brasa => new(24f, 80f, .99f, 1.12f, 4.8f, 1.00f, 1.12f, .99f, .76f, .94f, 1.00f, 1.12f, 33f),
            Style.Vila => new(17f, 84f, .96f, .96f, 4.2f, .96f, .99f, 1.02f, .95f, .92f, 1.02f, 1.00f, 29f),
            Style.Serra => new(15f, 74f, .88f, .93f, 4.0f, .98f, 1.12f, 1.00f, .86f, .88f, 1.10f, 1.14f, 30f),
            Style.Flecha => new(23f, 74f, 1.06f, .98f, 3.8f, .98f, 1.12f, 1.12f, .94f, 1.10f, 1.08f, 1f, 30f),
            Style.Scooter => new(26f, 80f, 1.02f, 1.12f, 3.6f, 1.04f, 1.18f, 1.02f, .78f, 1.04f, 1.05f, 1f, 34f),
            Style.Cross => new(22f, 76f, 1.00f, 1.08f, 3.8f, 1.02f, 1.20f, 1.08f, .86f, 1.14f, 1.12f, 1f, 33f),
            Style.Superbike => new(24f, 71f, 1.16f, 1.04f, 4.1f, 1.12f, 1.14f, 1.18f, 1.04f, 1.24f, 1.14f, 1f, 28f),
            Style.Picape => new(15f, 74f, .91f, .96f, 4.0f, .98f, 1.16f, 1.02f, .84f, .90f, 1.12f, 1.14f, 30f),
            Style.Conversivel => new(21f, 78f, 1.14f, 1.06f, 4.5f, 1.16f, 1.05f, 1.14f, .98f, 1.18f, 1.12f, .76f, 29f),
            Style.Muscle => new(18f, 72f, 1.06f, .94f, 4.6f, 1.08f, 1.24f, 1.16f, .96f, 1.12f, 1.08f, .84f, 28f),
            Style.Voluta => new(25f, 86f, 1.14f, 1.20f, 4.3f, 1.16f, .91f, 1.18f, .90f, 1.17f, 1.10f, .79f, 29f),
            Style.Vento => new(23f, 52f, 1.48f, 1.38f, 5.1f, 1.88f, 1.18f, 1.28f, 1.14f, 1.39f, 1.29f, .49f, 26f),
            Style.Duna => new(15f, 71f, .92f, .98f, 4.0f, .95f, 1.18f, 1.02f, .82f, .86f, 1.08f, 1.18f, 31f),
            Style.Samba => new(18f, 80f, .97f, .91f, 4.3f, 1.01f, 1.08f, 1.05f, .93f, .97f, .96f, 1.07f, 29f),
            Style.Arraia => new(20f, 67f, 1.28f, 1.01f, 4.7f, 1.31f, 1.04f, 1.24f, 1.06f, 1.37f, 1.23f, .57f, 27f),
            Style.Vertice => new(17f, 72f, 1.24f, .88f, 4.9f, 1.27f, 1.14f, 1.07f, .96f, 1.34f, 1.20f, .62f, 25f),
            Style.Compact => new(23f, 78f, 1f, 1.15f, 4.7f, 1.02f, 1.14f, 1f, .77f, .96f, 1.01f, 1.10f, 33f),
            Style.Kombi => new(11f, 65f, .81f, .76f, 3.6f, .81f, .88f, 1.04f, .76f, .80f, .96f, 1.36f, 30f),
            Style.Executive => new(14f, 80f, .94f, .87f, 3.8f, .94f, .97f, 1.07f, .97f, .82f, 1.18f, .93f, 27f),
            Style.Super => new(17f, 78f, 1.07f, .91f, 4f, 1.11f, .98f, 1.12f, .88f, 1.13f, 1.10f, .76f, 28f),
            Style.Track => new(22f, 81f, 1.18f, 1.16f, 4.8f, 1.19f, 1.10f, 1.10f, .94f, 1.29f, 1.18f, .69f, 26f),
            Style.StreetBike => new(23f, 73f, 1.04f, .97f, 3.8f, .96f, 1.10f, 1.10f, .92f, 1.08f, 1.06f, 1f, 30f),
            Style.Cruiser => new(15f, 68f, .90f, .84f, 3.5f, .89f, 1.17f, .96f, .74f, .89f, .97f, 1f, 27f),
            _ => new(18f, 88f, 1f, 1f, 4.4f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 28f),
        };

        // Acelerando, o eixo motriz limita a saída. Na frenagem, o peso migra
        // para a frente. A barra distribui uma irregularidade entre as rodas sem
        // alterar a altura média do eixo nem o plano em que os pneus se apoiam.
        internal readonly struct Balanco
        {
            internal readonly float MotrizDianteira, MassaDianteira, Barra, PenalidadeForaDaVia;
            internal readonly bool EstabilizarEmAlta;

            internal Balanco(float motriz, float massa, float barra, float penalidade, bool estabilizarEmAlta = false)
            {
                MotrizDianteira = motriz;
                MassaDianteira = massa;
                Barra = barra;
                PenalidadeForaDaVia = penalidade;
                EstabilizarEmAlta = estabilizarEmAlta;
            }

            internal float Atrito(float piso) => 1f - (1f - piso) * PenalidadeForaDaVia;

            internal float Apoio(float y, float lado, float desnivel) =>
                y - lado * desnivel * Barra * .5f;
        }

        internal static Balanco Distribuicao(Style estilo) => estilo switch
        {
            // Tração na frente, peso estático na frente, barra e perda no terreno solto.
            Style.Compact    => new(1f, .62f, .24f, 1f),
            Style.Brasa      => new(1f, .61f, .23f, 1f),
            Style.Vila       => new(1f, .60f, .28f, 1f),
            Style.Executive  => new(0f, .53f, .32f, 1f),
            Style.Serra      => new(.55f, .56f, .16f, .70f),
            Style.Super      => new(0f, .43f, .48f, 1.06f),
            Style.Track      => new(.32f, .49f, .65f, 1.16f),
            Style.Falcao     => new(0f, .46f, .52f, 1.08f),
            Style.Lince      => new(1f, .58f, .40f, 1.02f),
            Style.StreetBike => new(0f, .51f, 0f, .98f),
            Style.Cruiser    => new(0f, .44f, 0f, 1.04f),
            Style.Flecha     => new(0f, .49f, 0f, .98f),
            Style.Scooter    => new(0f, .46f, 0f, .96f),
            Style.Cross      => new(0f, .48f, 0f, .52f),
            Style.Superbike  => new(0f, .50f, 0f, 1.04f),
            Style.Picape     => new(.42f, .54f, .18f, .60f),
            Style.Conversivel => new(0f, .48f, .46f, 1.04f),
            Style.Muscle     => new(0f, .44f, .42f, 1.08f),
            Style.Kombi      => new(0f, .46f, .18f, .80f),
            Style.Caminhao   => new(0f, .40f, .22f, 1.12f),
            Style.Guincho    => new(0f, .48f, .26f, 1.02f),
            Style.Ambulancia => new(.65f, .53f, .27f, .95f),
            Style.Voluta     => new(.28f, .55f, .39f, 1f),
            Style.Vertice    => new(0f, .47f, .58f, 1.16f),
            Style.Arraia     => new(.20f, .45f, .61f, 1.16f),
            Style.Furia      => new(.30f, .45f, .58f, 1.14f),
            Style.Corvo      => new(.18f, .43f, .64f, 1.18f),
            Style.Vento      => new(.38f, .42f, .69f, 1.16f, true),
            Style.Duna       => new(.50f, .54f, .12f, .58f),
            Style.Samba      => new(1f, .57f, .27f, .93f),
            _                => new(1f, .59f, .30f, 1f)
        };

        internal struct Apoios
        {
            private float frente, tras, esquerda, direita, torcao;
            private int nf, nt, ne, nd;

            internal void Somar(bool dianteiro, float x, float atrito, float altura = 0f)
            {
                if (dianteiro) { frente += atrito; ++nf; }
                else { tras += atrito; ++nt; }
                if (x < 0f) { esquerda += atrito; ++ne; }
                if (x > 0f) { direita += atrito; ++nd; }
                torcao += dianteiro == (x > 0f) ? altura : -altura;
            }

            // Diferença entre diagonais: altura, rampa ou inclinação lateral
            // uniformes se cancelam. Em piso retorcido, a barra mais rígida
            // descarrega parte da roda interna. Não invente carga sem 4 apoios.
            internal PisoDosEixos NoTerreno(in Balanco balanco)
            {
                var piso = Resultado;
                // Só ajuste quando três rodas confirmam contato: o eixo com
                // uma roda descarregada perde uma pequena parte da aderência.
                // Nenhuma amostra ou apenas dois apoios pode ser uma leitura
                // incompleta (ou moto); preserve então o fallback existente.
                if (nf + nt == 3 && ne + nd == 3)
                {
                    if (nf == 1 && nt == 2) piso.Frente *= .92f;
                    else if (nt == 1 && nf == 2) piso.Tras *= .92f;
                }
                if (nf == 2 && nt == 2 && ne == 2 && nd == 2)
                {
                    float perda = Math.Clamp((Math.Abs(torcao) - .025f) * balanco.Barra, 0f, .12f);
                    piso.Frente *= 1f - perda;
                    piso.Tras *= 1f - perda;
                }
                return piso;
            }

            internal PisoDosEixos Resultado
            {
                get
                {
                    // Um contato ausente (por exemplo, ao descer uma guia) nunca
                    // inventa uma roda em asfalto seco ao lado de outra na areia.
                    if (nf + nt == 0) return PisoDosEixos.Seco;
                    float media = (frente + tras) / (nf + nt);
                    return new PisoDosEixos(nf > 0 ? frente / nf : media, nt > 0 ? tras / nt : media,
                        nd > 0 && ne > 0 ? direita / nd - esquerda / ne : 0f);
                }
            }
        }

        internal struct PisoDosEixos
        {
            internal float Frente, Tras, Assimetria;
            internal float Medio => (Frente + Tras) * .5f;
            internal static PisoDosEixos Seco => new(1f, 1f, 0f);

            internal PisoDosEixos(float frente, float tras, float assimetria)
            {
                Frente = frente;
                Tras = tras;
                Assimetria = assimetria;
            }

            internal void Aproximar(PisoDosEixos alvo, float dt)
            {
                if (!(dt > 0f)) return;
                float alpha = 1f - MathF.Exp(-8f * dt);
                Frente += (alvo.Frente - Frente) * alpha;
                Tras += (alvo.Tras - Tras) * alpha;
                Assimetria += (alvo.Assimetria - Assimetria) * alpha;
            }
        }

        // O pacote já usa os 64 bits: os níveis existentes de motor são os
        // estágios da turbina. A pressão só governa a entrega daquele bônus;
        // o limite que o anfitrião usa continua sendo a potência nominal.
        internal struct Turbina
        {
            private int nivelAnterior;
            internal float Pressao { get; private set; }
            internal float Ler(int nivel) => nivel == nivelAnterior ? Pressao : 0f;

            internal void Reconfigurar(int nivel)
            {
                if (nivel == nivelAnterior) return;
                nivelAnterior = nivel;
                Pressao = 0f;
            }

            internal void Avancar(int nivel, float velocidade, float maxima, float pedal, bool freando, float dt)
            {
                Reconfigurar(nivel);
                if (nivel <= 0) return;
                if (!(dt > 0f) || !float.IsFinite(dt)) return;
                float alvo = 0f;
                if (!freando && velocidade >= 0f && maxima > 0f && pedal > .12f &&
                    float.IsFinite(velocidade) && float.IsFinite(maxima) && float.IsFinite(pedal))
                {
                    // A turbina de rua enche mais cedo. As maiores respiram
                    // melhor no trecho rápido, sem dar tranco na largada.
                    float fim = nivel == 1 ? .28f : nivel == 2 ? .35f : .43f;
                    float giro = Math.Clamp((velocidade / maxima - .04f) / (fim - .04f), 0f, 1f);
                    alvo = (.18f + .82f * giro) * Math.Clamp((pedal - .12f) / .88f, 0f, 1f);
                }
                float taxa = alvo < Pressao ? 7.5f : nivel == 1 ? 4.7f : nivel == 2 ? 3.6f : 2.8f;
                float passo = taxa * Math.Min(dt, .12f);
                Pressao += Math.Clamp(alvo - Pressao, -passo, passo);
            }
        }

        internal static float EntregaDoMotor(int nivelTurbo, float pressao) =>
            1f - .025f * Math.Clamp(nivelTurbo, 0, 3) *
                (1f - (float.IsFinite(pressao) ? Math.Clamp(pressao, 0f, 1f) : 0f));

        internal static float RespostaDosAros(int nivel) => 1f + .08f * Math.Clamp(nivel, 0, 3);
        internal static float AmortecimentoDoAcerto(int nivel) => 1f + .12f * Math.Clamp(nivel, 0, 3);
        internal static float RolagemDoAcerto(int nivel) => 1f - .08f * Math.Clamp(nivel, 0, 3);
        internal static float RecuperacaoDoAcerto(int nivel) => 1f + .07f * Math.Clamp(nivel, 0, 3);

        internal readonly struct ParametrosDeMarcha
        {
            internal readonly float Final, Motor, Freio, Direcao, Aderencia, Desvio, Resposta, Recuperacao;
            internal readonly bool Moto, PneuDanificado;

            internal ParametrosDeMarcha(float final, float motor, float freio, float direcao,
                float aderencia, float desvio, bool moto, bool pneuDanificado, float resposta = 1f, float recuperacao = 1f)
            {
                Final = final;
                Motor = motor;
                Freio = freio;
                Direcao = direcao;
                Aderencia = aderencia;
                Desvio = desvio;
                Resposta = resposta;
                Recuperacao = recuperacao;
                Moto = moto;
                PneuDanificado = pneuDanificado;
            }
        }

        internal struct MovimentoDeChassi
        {
            internal float Distancia, Sentido, Giro, RumoMedio, DerivaMedia;
            internal bool Derrapando, Riscando;
        }

        internal static float ForcaEmCurva(bool moto, float curva, float atrito) =>
            (3.6f + (moto ? 7.9f : 5.6f) * atrito) * curva;

        // Um único contrato para condução local e corrida simulada pelo anfitrião.
        // Subpassos SOMENTE numéricos (até 30 em 250 ms). O trecho devolvido
        // continua sujeito à varredura e à validação originais, uma vez por Drive.
        internal static MovimentoDeChassi Integrar(in Handling h, in Balanco b, in ParametrosDeMarcha p,
            PisoDosEixos piso, ref float velocidade, ref float volante, ref float deriva, float dt,
            float pedido, float pedal, bool freio, bool turbo, float pit, bool predicaoDeRede = false)
        {
            var movimento = new MovimentoDeChassi();
            if (!(dt > 0f) || !float.IsFinite(dt) || !float.IsFinite(pedido) || !float.IsFinite(pedal) ||
                !float.IsFinite(p.Aderencia) || !float.IsFinite(p.Desvio) || !float.IsFinite(pit))
                return movimento;

            dt = Math.Min(dt, .25f);
            int n = Math.Max(1, (int)MathF.Ceiling(dt * 120f - .0001f));
            float passo = dt / n;
            pedido = Math.Clamp(pedido, -1f, 1f) * (1f - .8f * pit);
            pedal = Math.Abs(pedal) > .03f ? Math.Clamp(pedal, -1f, 1f) : 0f;
            float limite = p.Final * (turbo ? NitroSpeedMultiplier : 1f);
            if (velocidade == 0f && pedal == 0f && pedido == 0f && volante == 0f && deriva == 0f)
                return movimento;
            float marchaRe = p.Moto ? 3f : 7f;
            float alvo = freio ? 0f : pedal >= 0f ? limite * pedal : marchaRe * pedal;
            // Troca de sentido passa por uma parada; nunca varrer dois trajetos
            // opostos como uma única reta através de uma parede.
            bool inverter = velocidade * alvo < 0f;
            if (inverter) alvo = 0f;
            movimento.Sentido = velocidade < 0f || (velocidade == 0f && alvo < 0f) ? -1f : 1f;

            float baseDeAtrito = Math.Max(.055f, p.Aderencia * (1f - .65f * pit));
            float dianteira = piso.Frente * baseDeAtrito;
            float traseira = piso.Tras * baseDeAtrito;
            float motriz = traseira + (dianteira - traseira) * b.MotrizDianteira;
            float motor = p.Motor * (turbo ? NitroAccelerationMultiplier : 1f) *
                (.64f + .36f * Math.Min(1f, motriz));
            float pesoFreando = b.MassaDianteira + .13f;
            float atritoFreando = traseira + (dianteira - traseira) * pesoFreando;
            float atritoCurva = dianteira * .65f + traseira * .35f;
            float curva = ForcaEmCurva(p.Moto, h.Cornering, atritoCurva);
            float giroDosAros = h.SteeringResponse * p.Resposta;
            float posDeriva = h.Recovery * p.Recuperacao;
            float virar = 1f - MathF.Exp(-passo * giroDosAros);
            float contrariar = 1f - MathF.Exp(-passo * giroDosAros * 1.45f);
            float resposta = 1f - MathF.Exp(-passo * (3.5f + 7.5f * Math.Min(1f, traseira)) * posDeriva);
            float lateral = 0f, longitudinal = 0f;
            float maximoPorMetro = YawPerMeter * p.Direcao;

            for (int i = 0; i < n; i++)
            {
                float anterior = Math.Abs(velocidade);
                bool deMao = freio && velocidade > 7f && Math.Abs(pedido) > .48f && pedal >= 0f;
                float forca;
                if (deMao) forca = CostaConducao.PerdaEmDeriva(deriva, traseira, posDeriva);
                else if (freio || inverter)
                {
                    // Reserva esforço para o esterço durante a frenagem combinada.
                    float demanda = Math.Min(1f, Math.Abs(volante) * anterior / 12f);
                    forca = p.Freio * atritoFreando * (1f - .16f * demanda * demanda);
                }
                else if (pedal == 0f) forca = h.Coast;
                else if (anterior > Math.Abs(alvo))
                    forca = Math.Max(h.Coast, motor * .75f);
                else
                {
                    float potencia = pedal > 0f ? h.PowerAt(anterior / Math.Max(limite, 1f)) : 1f;
                    forca = motor * potencia * CostaConducao.Tracao(deriva, motriz, posDeriva);
                }
                // O host desconta 3,5 m/s² do excedente ao terminar o nitro.
                // Reserve ainda 0,1 m/s (quantização das duas pontas) a 12 Hz.
                // Não substitua a curva do freio normal nem da inversão.
                if (predicaoDeRede && !turbo && anterior > p.Final && !inverter && (!freio || deMao))
                    forca = Math.Max(forca, 4.75f);
                float diferenca = alvo - velocidade;
                float dv = Math.Clamp(diferenca, -forca * passo, forca * passo);
                if (Math.Abs(diferenca) <= forca * passo) velocidade = alvo;
                else velocidade += dv;
                if (p.PneuDanificado) velocidade = Math.Clamp(velocidade, -Math.Min(limite, marchaRe), limite);
                float atual = Math.Abs(velocidade);
                // Integral até o instante real em que atinge o alvo. Com freio
                // seco de 20 m/s², partir de 20 m/s percorre 10 m a qualquer Hz.
                float tempoAtivo = forca > 0f ? Math.Min(passo, Math.Abs(dv) / forca) : passo;
                float trecho = Math.Max(0f, atual * passo + (anterior - atual) * tempoAtivo * .5f);
                if (p.PneuDanificado) trecho = Math.Min(trecho, limite * passo);
                float media = trecho / passo;
                float volanteAntes = volante;
                volante += (pedido - volante) * (pedido * volante < 0f ? contrariar : virar);
                float direcao = (volanteAntes + volante) * .5f * movimento.Sentido;
                float rapidez = Math.Min(1f, media / Math.Max(1f, p.Final));
                float giro = direcao * (145f + (h.FastSteer - 145f) * rapidez) * p.Direcao;
                // Falta de apoio dianteiro alonga a curva; falta atrás libera a cauda.
                giro *= 1f - Math.Max(0f, traseira - dianteira) * .48f * rapidez;
                float puxada = (freio || inverter) && !deMao ? piso.Assimetria * 6f * movimento.Sentido : 0f;
                giro += (p.Desvio + puxada) * Math.Min(1f, media / 6f);
                if (b.EstabilizarEmAlta && !deMao && media > 16f)
                {
                    float protecao = 155f - 133f * MathF.Sqrt(Math.Min(1f, (media - 16f) / 44f));
                    giro = Math.Clamp(giro, -protecao, protecao);
                }
                float lateralLivre = curva * CostaConducao.ReservaLateral(dv / passo, freio || inverter, deMao);
                giro = CostaConducao.LimitarCurva(giro, media, lateralLivre, deMao);
                float limiteGiro = Math.Min(media * maximoPorMetro, 155f * p.Direcao + Math.Abs(p.Desvio));
                giro = Math.Clamp(giro, -limiteGiro, limiteGiro);
                float excesso = Math.Clamp((Math.Abs(giro) * media * (MathF.PI / 180f) - lateralLivre) / 12f, 0f, 1f);
                float limiteDeriva = deMao ? (p.Moto ? 22f : 26f) : p.Moto ? 8f : 13f;
                // Em alta, a mesma deriva angular já percorre muitos metros de
                // lado. Mantenha a derrapagem sem alargar a tolerância da rede.
                if (deMao && predicaoDeRede && media > 15f)
                {
                    // A janela entre poses pode chegar a 250 ms sem um passo de
                    // simulação grande. Como 1-cos(a) <= a²/2, reserve 0,40 m
                    // para deriva e 0,15 m para a curva da corda entre as poses.
                    float teto = MathF.Sqrt(3.2f / media) * (180f / MathF.PI);
                    limiteDeriva = Math.Min(limiteDeriva, teto);
                }
                else if (deMao && media > 32f) limiteDeriva *= MathF.Sqrt(32f / media);
                float traseiraSolta = Math.Max(0f, dianteira - traseira);
                float objetivo = media < 3f ? 0f :
                    -Math.Sign(giro) * Math.Min(1f, excesso * (1f + traseiraSolta)) * limiteDeriva;
                float derivaAntes = deriva;
                deriva += (objetivo - deriva) * resposta;
                movimento.Derrapando = deMao && atual > 7f && Math.Abs(deriva) > 6f;
                movimento.Riscando = (freio || inverter) && atual > 7f;
                if (deMao) giro -= deriva * .18f;
                giro = Math.Clamp(giro * (1f - .14f * excesso), -limiteGiro, limiteGiro);
                float delta = giro * passo;
                float derrape = (derivaAntes + deriva) * .5f;
                float rumo = (movimento.Giro + delta * .5f + derrape) * (MathF.PI / 180f);
                if (rumo == 0f) longitudinal += trecho;
                else
                {
                    lateral += trecho * MathF.Sin(rumo);
                    longitudinal += trecho * MathF.Cos(rumo);
                }
                movimento.DerivaMedia += derrape * trecho;
                movimento.Distancia += trecho;
                movimento.Giro += delta;
            }
            if (movimento.Distancia > 0f)
            {
                movimento.DerivaMedia /= movimento.Distancia;
                if (lateral == 0f) movimento.Distancia = longitudinal;
                else
                {
                    movimento.RumoMedio = MathF.Atan2(lateral, longitudinal) * (180f / MathF.PI);
                    movimento.Distancia = MathF.Sqrt(lateral * lateral + longitudinal * longitudinal);
                }
            }
            return movimento;
        }
    }
}
