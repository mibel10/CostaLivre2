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
        private float ultimaVelocidade;
        private bool comAmostra;

        private static float Suave(float a, float b, float valor)
        {
            float t = Math.Clamp((valor - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        internal void Avancar(float dt, float velocidade, float rumoPorSegundo, float deriva,
            float antecipacao, float rodovia, float conforto)
        {
            if (conforto <= 0f || !float.IsFinite(velocidade + rumoPorSegundo + deriva + antecipacao + rodovia + conforto))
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
            float curva = Math.Clamp(antecipacao * .66f + giro * .51f + curso * .65f, -15f, 15f) * leitura;
            float fator = 1f - (float)Math.Exp(-dt * 6.3f);
            Curva += (curva - Curva) * fator;
            float carga = Math.Clamp((giro + antecipacao * .5f) * .055f, -1f, 1f) * leitura;
            float rapido = Suave(5f, 37f, velocidade) * conforto;
            float reta = Math.Clamp(rodovia, 0f, 1f) * rapido * (1f - Math.Abs(carga));
            // A lente vê mais longe no trecho livre. Na esquina o braço sobe para ler a pista.
            Lado += (.46f * carga - Lado) * fator;
            Elevacao += (.22f * Math.Abs(carga) + .16f * rapido - Elevacao) * fator;
            Horizonte += (2.25f * rapido + 1.30f * reta - 1.14f * Math.Abs(carga) - Horizonte) * fator;
            Lente += (2.4f * rapido + .6f * reta - Lente) * fator;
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
}
