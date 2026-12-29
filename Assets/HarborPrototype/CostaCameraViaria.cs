using System;

namespace CostaLivre
{
    // Modelo temporal sem objetos da cena: usa a trajetória medida, não a rotação visual
    // da suspensão nem o FPS. Distâncias em metros, velocidades em m/s, ângulos em graus.
    internal struct CostaCameraViaria
    {
        internal float Curva { get; private set; }
        internal float Horizonte { get; private set; }
        internal float Lado { get; private set; }
        internal float Elevacao { get; private set; }
        internal float Lente { get; private set; }
        internal float Frenagem { get; private set; }
        internal float Inclinacao { get; private set; }
        internal float FovExtra { get; private set; }
        internal float PulsoNitro { get; private set; }
        internal float Vibracao { get; private set; }
        private float ultimaVelocidade, velocidadeDaCurva, velocidadeDoBraco, velocidadeDaInclinacao;
        private bool comAmostra;

        private static float Suave(float a, float b, float valor)
        {
            float t = Math.Clamp((valor - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        // Resposta crítica (duas etapas sem ultrapassar o alvo estacionário).
        // Solução fechada: um quadro longo não equivale a um impulso maior de volante.
        private static float Acompanhar(float atual, float alvo, ref float taxa, float dt, float retencao)
        {
            const float frequencia = 13f;
            float erro = atual - alvo;
            float impulso = (taxa + frequencia * erro) * dt;
            taxa = (taxa - frequencia * impulso) * retencao;
            return alvo + (erro + impulso) * retencao;
        }

        internal void Avancar(float dt, float velocidade, float rumoPorSegundo, float deriva,
            float antecipacao, float rodovia, float conforto, bool nitro = false, float aceleracao = 0f)
        {
            if (conforto <= 0f || !float.IsFinite(dt + velocidade + rumoPorSegundo + deriva + antecipacao + rodovia + conforto))
            {
                this = default;
                return;
            }
            if (!(dt > 0f)) return;
            // Leia a queda real de velocidade durante o intervalo, não a força do botão.
            // A câmera não deve mergulhar no capô após um corte ou correção de rede.
            float desaceleracao = comAmostra && dt <= .1f ? (ultimaVelocidade - velocidade) / dt : 0f;
            ultimaVelocidade = velocidade;
            comAmostra = velocidade > 0f;
            dt = Math.Min(dt, .10f);
            conforto = Math.Min(1f, conforto);
            // Em curvas fechadas enquadrar a saída, em derrapagem favorecer o curso real.
            // Uma correção brusca da rede não deve ser interpretada como uma curva.
            float leitura = Suave(3f, 13f, velocidade) * conforto;
            float alvoFreio = desaceleracao > 48f ? 0f : Suave(4f, 16f, desaceleracao) * leitura;
            float resposta = alvoFreio > Frenagem ? 10f : 5f;
            Frenagem += (alvoFreio - Frenagem) * (1f - (float)Math.Exp(-resposta * dt));
            float giro = Math.Abs(rumoPorSegundo) > 170f ? 0f : Math.Clamp(rumoPorSegundo * .22f, -13f, 13f);
            float curso = Math.Clamp(deriva, -16f, 16f);
            // O contravolante numa saída de traseira não é intenção de virar
            // a câmera para o lado oposto: leia a tangente e o giro real.
            float percurso = giro * .51f + curso * .65f;
            float correcao = antecipacao * percurso < 0f ? Suave(3f, 12f, Math.Abs(curso)) : 0f;
            float volante = antecipacao * (1f - .88f * correcao);
            float curva = Math.Clamp(volante * .66f + percurso, -15f, 15f) * leitura;
            float fator = 1f - (float)Math.Exp(-dt * 6.3f);
            float retencao = (float)Math.Exp(-13f * dt);
            Curva = Acompanhar(Curva, curva, ref velocidadeDaCurva, dt, retencao);
            float carga = Math.Clamp((giro + volante * .5f + curso * correcao * .35f) * .055f, -1f, 1f) * leitura;
            float rapido = Suave(5f, 37f, velocidade) * conforto;
            float reta = Math.Clamp(rodovia, 0f, 1f) * rapido * (1f - Math.Abs(carga));
            // Pulso elástico de Nitro / arrancada forte e micro-vibração acima de ~130 km/h.
            float alvoNitro = (nitro ? 1f : Suave(10f, 22f, aceleracao) * .45f) * conforto;
            PulsoNitro += (alvoNitro - PulsoNitro) * (1f - (float)Math.Exp(-dt * (alvoNitro > PulsoNitro ? 8.5f : 3.8f)));
            Vibracao = Suave(36f, 54f, velocidade) * conforto;
            // A lente vê mais longe no trecho livre. Na esquina o braço sobe para ler a pista.
            Lado = Acompanhar(Lado, .46f * carga, ref velocidadeDoBraco, dt, retencao);
            Elevacao += (.22f * Math.Abs(carga) + .16f * rapido - Elevacao) * fator;
            Horizonte += (2.25f * rapido + 1.30f * reta - 1.14f * Math.Abs(carga) - Horizonte) * fator;
            Lente += (2.4f * rapido + .6f * reta + PulsoNitro * .48f - Lente) * fator;
            // Roll sutil de horizonte nas curvas e FOV extra em alta velocidade (PC/Xbox).
            Inclinacao = Acompanhar(Inclinacao, Math.Clamp(carga * 2.8f, -2.8f, 2.8f),
                ref velocidadeDaInclinacao, dt, retencao);
            float fovAlvo = Suave(18f, 48f, velocidade) * conforto * 6.5f + PulsoNitro * 5.2f;
            FovExtra += (fovAlvo - FovExtra) * (1f - (float)Math.Exp(-dt * 4.5f));
        }

        internal static float Travessia(bool entrando, float t)
        {
            float p = Suave(0f, 1f, t);
            return entrando ? p : 1f - p;
        }

        // O movimento da porta já tem um relógio. Usá-lo evita perder o último
        // quadro da transição a 30 Hz e também respeita entradas online em andamento.
        internal static float Cabine(bool entrando, float t) =>
            entrando ? Suave(.40f, .97f, t) : 1f - Suave(.02f, .94f, t);

        // As duas curvas se sobrepõem: a velocidade é contínua onde a lente
        // dobra para dentro da janela e as extremidades não dão trancos.
        internal static (float janela, float banco) Arco(float imersao)
        {
            // O relógio da porta já é suavizado. Suavizar de novo concentraria
            // quase todo o percurso do braço em poucos quadros a meio caminho.
            float t = Math.Clamp(imersao, 0f, 1f);
            return (t * (2f - t), Suave(.48f, 1f, t));
        }

        internal static float Adaptar(float anterior, float destino, float transicao, float dt)
        {
            if (!float.IsFinite(destino)) destino = 0f;
            if (!float.IsFinite(anterior) || !(transicao > .001f)) return destino;
            // Em vez de escurecer artificialmente a cena no meio da travessia,
            // desacelerar por instantes a troca de referência exterior/interior.
            if (!(dt > 0f)) return anterior;
            float taxa = 6f / Math.Clamp(transicao, .001f, 1f);
            float retencao = (float)Math.Exp(-taxa * Math.Min(dt, .1f));
            return destino + (anterior - destino) * retencao;
        }

        // A cancela do portal permanece fechada. Só muda a leitura da
        // exposição na aproximação à sombra, não a colisão nem a luz global.
        internal static float PesoDoPortal(float lateral, float distanciaAntes, float altura)
        {
            if (!float.IsFinite(lateral + distanciaAntes + altura) || distanciaAntes < -1.5f) return 0f;
            return (1f - Suave(3.8f, 8f, Math.Abs(lateral))) *
                (1f - Suave(1.5f, 13f, distanciaAntes)) *
                (1f - Suave(3f, 5.5f, altura));
        }

        // Peso do miolo escuro da galeria na fotografia. Aos ~32° ou menos
        // ele continua mandando na compensação; fora dos ~63° já não a aciona.
        // A forma quadrática evita normalizar o vetor a cada quadro.
        internal static float PesoDaVistaDoPortal(float avancado, float distancia2)
        {
            if (!(avancado > 0f) || !(distancia2 > 0f) || !float.IsFinite(avancado + distancia2))
                return 0f;
            return Suave(.20f, .72f, avancado * avancado / distancia2);
        }

        // Atenuar só a mudança de enquadramento. Chegar de frente pelo
        // asfalto conserva a curva de adaptação já utilizada no portal.
        internal static float AtenuarVistaDoPortal(float anterior, float peso, float dt)
        {
            if (!float.IsFinite(anterior)) return peso;
            if (!(dt > 0f) || !float.IsFinite(dt)) return anterior;
            float passo = 1.1f * Math.Min(dt, .10f);
            return anterior + Math.Clamp(peso - anterior, -passo, passo);
        }

        internal static float AdaptarPortal(float atual, float alvo, float dt)
        {
            if (!float.IsFinite(alvo)) alvo = 0f;
            alvo = Math.Clamp(alvo, 0f, 1f);
            if (!float.IsFinite(atual)) atual = 0f;
            if (!float.IsFinite(dt) || dt <= 0f) return atual;
            float taxa = alvo > atual ? 1.85f : 3.6f;
            return alvo + (atual - alvo) * (float)Math.Exp(-taxa * Math.Min(dt, .1f));
        }

        internal static float FolgaDaLente(float alcance, float desejado)
        {
            if (!float.IsFinite(alcance + desejado) || desejado <= 0f) return 0f;
            return Suave(.53f, .94f, alcance / desejado);
        }

        internal static float Vento(float velocidade, bool moto) =>
            float.IsFinite(velocidade) ? Suave(4.5f, moto ? 28f : 43f, velocidade) * (moto ? 1f : .70f) : 0f;
    }

    // Estado de uma única câmera. A troca de marcha não faz o alvo percorrer
    // 180 graus todo quadro: primeiro confirme uma manobra, depois siga o arco
    // escolhido, mesmo se o rumo cruzar a emenda entre -180 e +180 graus.
    internal struct CostaManobraViaria
    {
        internal bool Re { get; private set; }
        internal float PesoDeRe { get; private set; }
        internal float Desvio { get; private set; }
        private float metros, tempo, giro;
        private float pulso, idade, lateral;

        internal void LerMarcha(float dt, float velocidade, bool livre, bool reduzir)
        {
            if (reduzir || !float.IsFinite(velocidade) || !float.IsFinite(dt))
            {
                this = default;
                return;
            }
            if (livre) giro = 0f;
            if (!(dt > 0f)) return;
            dt = Math.Min(dt, .1f);
            bool trocar = Re ? velocidade > .42f : velocidade < -.65f;
            if (!trocar) metros = tempo = 0f;
            else
            {
                metros += Math.Abs(velocidade) * dt;
                tempo += dt;
                // Manobras decididas recebem resposta mais rápida. Ao retomar
                // a marcha à frente, priorize enxergar a saída sobre o conforto.
                if (metros >= (Re ? .24f : .48f) || tempo >= (Re ? .10f : .18f))
                {
                    Re = !Re;
                    metros = tempo = giro = 0f;
                }
            }
            PesoDeRe += ((Re ? 1f : 0f) - PesoDeRe) * (1f - (float)Math.Exp(-dt * 5f));
        }

        internal float Arco(float erro)
        {
            if (!float.IsFinite(erro)) return 0f;
            if (Math.Abs(erro) < 145f) giro = 0f;
            else if (giro == 0f) giro = erro < 0f ? -1f : 1f;
            return giro * erro < 0f ? erro + 360f * giro : erro;
        }

        internal void Colisao(float perda, float lado, float assinatura)
        {
            if (!float.IsFinite(perda + lado + assinatura) || perda <= 2.6f) return;
            float peso = Math.Clamp((perda - 2.6f) / 14f * assinatura, 0f, 1f);
            if (idade < .14f && pulso >= peso) return;
            idade = 0f;
            pulso = peso;
            lateral = Math.Clamp(lado, -1f, 1f);
        }

        // Uma só excursão amortecida, em vez de ruído por quadro. A assinatura
        // do contato atua apenas no braço, antes da varredura contra a parede.
        internal (float lado, float altura, float recuo) Impacto(float dt, float ganho)
        {
            if (!(ganho > 0f) || !float.IsFinite(dt + ganho)) pulso = 0f;
            if (pulso <= 0f) return default;
            idade += Math.Max(0f, dt);
            if (idade >= .48f)
            {
                pulso = 0f;
                return default;
            }
            float t = idade / .073f;
            float onda = pulso * Math.Min(ganho, 1f) * t * (float)Math.Exp(1f - t);
            return (lateral * .18f * onda, .12f * onda, .27f * onda);
        }

        internal float MedirDesvio(float dt, float comprimento, float livre, float ganho)
        {
            if (!(ganho > 0f) || !(comprimento > 0f) || !float.IsFinite(dt + comprimento + livre + ganho))
                return Desvio = 0f;

            float limite = Math.Clamp(comprimento * .75f + .60f, 2f, 4.8f);
            float t = Math.Clamp((limite - livre) / (limite * .50f), 0f, 1f);
            float alvo = t * t * (3f - 2f * t) * Math.Min(ganho, 1f);
            float taxa = alvo > Desvio ? 14f : 6f;
            Desvio += (alvo - Desvio) * (1f - (float)Math.Exp(-taxa * Math.Clamp(dt, 0f, .1f)));
            if (Desvio < .005f && alvo == 0f) Desvio = 0f;
            return Desvio;
        }
    }

    // Estado puro da Stunt Cam em saltos prolongados (sem dependências da Unity).
    // Nunca altera o tempo fora do modo solo: quem aplica EscalaTempoSolo
    // precisa confirmar sessão offline e ausência de pausa/morte.
    internal struct CostaCameraStunt
    {
        internal const float AtrasoMinimo = .35f;
        internal const float AlturaMinima = 1.8f;
        internal const float VelocidadeMinima = 10f;
        internal const float EscalaMinimaSolo = .62f;

        internal float Peso { get; private set; }
        internal float DeslocamentoLateral { get; private set; }
        internal float DeslocamentoVertical { get; private set; }
        internal float EscalaTempoSolo { get; private set; }
        internal bool Ativa => Peso > .01f;
        private float tempoNoAr;

        internal void Resetar() => this = default;

        internal void Avancar(float dt, bool noAr, float alturaDoSolo, float velocidade, float conforto)
        {
            if (conforto <= 0f || !float.IsFinite(dt + alturaDoSolo + velocidade + conforto))
            {
                this = default;
                EscalaTempoSolo = 1f;
                return;
            }
            if (!(dt > 0f))
            {
                if (EscalaTempoSolo <= 0f) EscalaTempoSolo = 1f;
                return;
            }
            dt = Math.Min(dt, .10f);
            conforto = Math.Min(1f, conforto);

            bool elegivel = noAr && alturaDoSolo >= AlturaMinima && velocidade >= VelocidadeMinima;
            if (elegivel) tempoNoAr += dt;
            else tempoNoAr = 0f;

            float alvoPeso = elegivel && tempoNoAr >= AtrasoMinimo
                ? Math.Clamp((tempoNoAr - AtrasoMinimo) / .28f, 0f, 1f) * conforto
                : 0f;
            float taxa = alvoPeso > Peso ? 7.5f : 11f;
            Peso += (alvoPeso - Peso) * (1f - (float)Math.Exp(-taxa * dt));
            if (Peso < .002f && alvoPeso == 0f) Peso = 0f;

            DeslocamentoLateral = Peso * 2.15f;
            DeslocamentoVertical = -Peso * .55f;
            EscalaTempoSolo = 1f - Peso * (1f - EscalaMinimaSolo);
        }
    }

    // Descida aérea em 3 estágios (estilo GTA V) para entrada do menu e fechamento de mapa:
    // Estágio 0: altitude alta (~85m) -> Estágio 1: aproximação de bairro (~28m) -> Estágio 2: encaixe.
    internal struct CostaTransicaoAerea
    {
        internal const float DuracaoPadrao = 1.35f;
        internal const float AltitudeInicial = 85f;
        internal const float AltitudeIntermediaria = 28f;

        internal bool Ativa { get; private set; }
        internal float Progresso { get; private set; }
        internal int Estagio { get; private set; }
        internal float Altura { get; private set; }
        internal float Afastamento { get; private set; }
        internal float Inclinacao { get; private set; }
        internal float Desfoque { get; private set; }
        private float duracao;

        private static float Cubica(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        internal void Iniciar(float segundos = DuracaoPadrao)
        {
            if (!float.IsFinite(segundos) || segundos <= .01f)
            {
                Cancelar();
                return;
            }
            duracao = segundos;
            Progresso = 0f;
            Estagio = 0;
            Ativa = true;
            AtualizarCurvas();
        }

        internal void Cancelar()
        {
            this = default;
            Progresso = 1f;
            Estagio = 2;
        }

        internal void Avancar(float dt, bool instantaneo = false)
        {
            if (!Ativa) return;
            if (instantaneo || !float.IsFinite(dt) || !(duracao > .01f))
            {
                Cancelar();
                return;
            }
            if (!(dt > 0f)) return;
            Progresso = Math.Min(1f, Progresso + Math.Min(dt, .10f) / duracao);
            AtualizarCurvas();
            if (Progresso >= 1f)
            {
                Ativa = false;
                Progresso = 1f;
                Estagio = 2;
                Altura = 0f;
                Afastamento = 0f;
                Inclinacao = 0f;
                Desfoque = 0f;
            }
        }

        private void AtualizarCurvas()
        {
            float p = Math.Clamp(Progresso, 0f, 1f);
            if (p < .38f)
            {
                Estagio = 0;
                float u = Cubica(p / .38f);
                Altura = AltitudeInicial + (AltitudeIntermediaria - AltitudeInicial) * u;
                Afastamento = 38f + (16f - 38f) * u;
                Inclinacao = 74f + (48f - 74f) * u;
                Desfoque = (float)Math.Sin(u * Math.PI * .5) * .65f;
            }
            else if (p < .78f)
            {
                Estagio = 1;
                float u = Cubica((p - .38f) / .40f);
                Altura = AltitudeIntermediaria + (7f - AltitudeIntermediaria) * u;
                Afastamento = 16f + (4f - 16f) * u;
                Inclinacao = 48f + (22f - 48f) * u;
                Desfoque = .65f * (1f - u * .45f);
            }
            else
            {
                Estagio = 2;
                float u = Cubica((p - .78f) / .22f);
                Altura = 7f * (1f - u);
                Afastamento = 4f * (1f - u);
                Inclinacao = 22f * (1f - u);
                Desfoque = .3575f * (1f - u);
            }
        }
    }
}
