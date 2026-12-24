using System;

namespace CostaLivre
{
    // Cálculos em m/s e graus, sem depender da cena, de buffers nem do FPS.
    internal static class CostaConducao
    {
        // Avaliação opcional de conforto do táxi normal, independente de
        // pagamento, tempo da missão ou rede. Amostra a velocidade física.
        internal struct AvaliacaoTaxi
        {
            private float anterior, janela;
            private double emMovimento, suave;
            private bool observou;
            internal void Observar(float velocidade,float dt,float limiteVelocidade=20f,float limiteAceleracao=7.5f)
            {
                if (!float.IsFinite(velocidade) || !float.IsFinite(dt) || dt <= 0f || dt > .25f ||
                    Math.Abs(velocidade) > 200f)
                {
                    janela = 0f;
                    observou = false;
                    return;
                }
                velocidade = Math.Abs(velocidade);
                if (!observou)
                {
                    anterior = velocidade;
                    observou = true;
                    return;
                }
                janela += dt;
                if (janela < .12f) return;
                if (Math.Max(velocidade, anterior) > .5f)
                {
                    emMovimento += janela;
                    float aceleracao = Math.Abs(velocidade - anterior) / janela;
                    if(Math.Max(velocidade,anterior)<=limiteVelocidade&&aceleracao<=limiteAceleracao)
                        suave += janela;
                }
                anterior = velocidade;
                janela = 0f;
            }

            internal void PausarAmostra(){janela=0f;observou=false;}

            internal readonly int Nota
            {
                get
                {
                    if (emMovimento < 4d) return 0;
                    double proporcao = suave / emMovimento;
                    return proporcao >= .90d ? 5 : proporcao >= .75d ? 4 :
                        proporcao >= .55d ? 3 : proporcao >= .30d ? 2 : 1;
                }
            }
        }

        // Ajuda de estacionamento apenas no HUD, sem interferir na física.
        internal static bool SensorReAtivo(float velocidade, float acelerador, bool freando) =>
            float.IsFinite(velocidade) && float.IsFinite(acelerador) &&
            !freando && acelerador < -.15f && velocidade >= -3.6f && velocidade <= .2f;

        // A frente usa a mesma sonda quando o manobreiro avança devagar;
        // nenhum feixe é lançado ao frear ou ao cruzar o limiar de velocidade.
        internal static int LadoDoSensor(float velocidade, float acelerador, bool freando, bool frentePermitida)
        {
            if (SensorReAtivo(velocidade, acelerador, freando)) return -1;
            return frentePermitida && float.IsFinite(velocidade) && float.IsFinite(acelerador) &&
                !freando && acelerador > .15f && velocidade >= -.2f && velocidade <= 2f ? 1 : 0;
        }

        internal static int DistanciaSensorRe(float metros) =>
            float.IsFinite(metros) && metros >= 0f && metros <= 2.5f
                ? Math.Max(1, (int)Math.Ceiling(metros * 10f)) : -1;

        internal static bool SensorUrgente(int distanciaEmDecimos) =>
            distanciaEmDecimos is >= 1 and <= 5;

        internal struct RitmoDoEstacionamento
        {
            private bool soou;
            private float ultimo;
            internal static float Intervalo(int decimos) => decimos is <1 or >20 ? float.PositiveInfinity :
                decimos<=5?.19f:decimos<=10?.32f:decimos<=15?.50f:.72f;

            internal bool Tocar(float agora,int lado,int distancia,bool permitido)
            {
                if(!permitido||lado is not(-1 or 1)||!float.IsFinite(agora)||agora<0f)return false;
                float intervalo=Intervalo(distancia);
                if(!float.IsFinite(intervalo))return false;
                float decorrido=agora-ultimo;
                if(soou&&decorrido>=0f&&decorrido<intervalo)return false;
                ultimo=agora;
                soou=true;
                return true;
            }
        }

        internal struct SensorDeRe
        {
            private float proxima, validade;
            private int distancia;
            private bool ativo;
            internal int Lado { get; private set; }
            internal bool Amostrar(float agora, bool elegivel) => Amostrar(agora, elegivel ? -1 : 0);
            internal bool Amostrar(float agora, int lado)
            {
                if (!float.IsFinite(agora)) { this = default; return false; }
                if (lado is not (-1 or 1)) { Lado = 0; distancia = -1; return false; }
                if (Lado != lado) { Lado = lado; distancia = -1; }
                // Troca de direção invalida leitura, mas não o orçamento.
                if (ativo && agora < proxima && agora >= proxima - .13f) return false;
                ativo = true;
                proxima = agora + .12f;
                validade = agora + .24f;
                distancia = -1;
                return true;
            }
            internal const int LeituraIncompleta=-2;
            internal void Medir(float metros,bool confiavel=true)
                => distancia=confiavel?DistanciaSensorRe(metros):LeituraIncompleta;
            internal readonly int Ler(float agora) =>
                ativo && Lado != 0 && float.IsFinite(agora) && agora <= validade && agora >= validade - .25f
                    ? distancia : -1;
        }

        internal struct RitmoLimpador
        {
            internal const float Volta = 2f * MathF.PI;
            private float fase, espera;

            internal float Avancar(float chuva, float dt, bool vidroInteiro)
            {
                if (!vidroInteiro) { this = default; return 0f; }
                if (!float.IsFinite(dt) || dt <= 0f) return fase;
                dt = Math.Min(dt, .12f);
                chuva = float.IsFinite(chuva) ? Math.Clamp(chuva, 0f, 1f) : 0f;
                if (chuva <= .06f)
                {
                    espera = 0f;
                    // Completar o movimento até o repouso em vez de saltar.
                    if (fase > 0f)
                    {
                        fase += dt * (Volta * 3f);
                        if (fase >= Volta) fase = 0f;
                    }
                    return fase;
                }
                bool intermitente = chuva < .24f;
                if (!intermitente) espera = 0f;
                if (espera > 0f)
                {
                    espera = Math.Max(0f, espera - dt);
                    return fase;
                }
                fase += dt * (3f + chuva * 6f);
                if (fase >= Volta)
                {
                    if (intermitente)
                    {
                        fase = 0f;
                        espera = Math.Clamp(1.35f - chuva * 3.8f, .48f, 1.12f);
                    }
                    else fase -= Volta * MathF.Floor(fase / Volta);
                }
                return fase;
            }
        }

        // Cronômetro concedido apenas ao concluir a animação de entrada.
        internal static float PrazoDeEscolta(float metros) =>
            Math.Clamp(25f + .42f * metros, 45f, 420f);

        internal static float MargemDeGiro(float raio, float graus)
        {
            // A maior distância de um vértice à sua posição na orientação
            // média é a corda correspondente à metade do giro.
            return 2f * raio * (float)Math.Sin(Math.Min(180f, Math.Abs(graus)) * Math.PI / 720d);
        }

        internal static float VelocidadeDeContato(float normalOrigem, float normalDestino)
        {
            if (!float.IsFinite(normalOrigem) || !float.IsFinite(normalDestino)) return 0f;
            return Math.Clamp(normalDestino - normalOrigem, 0f, 180f);
        }

        internal static float LimiteAvariado(float maxima, int quantidade) => quantidade switch
        {
            0 => maxima,
            1 => maxima * .75f,
            2 => maxima * .45f,
            3 => maxima * .20f,
            _ => Math.Min(maxima, 10f / 3.6f)
        };

        private static float Faixa(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        // Integral exata da curva quadrática de intensidade durante o passo.
        // Nenhum empurrão atrasado ao voltar a acelerar depois de parar na parede.
        internal static float ConsumirImpulso(ref float restante, float duracao, float dt)
        {
            if (!(restante > 0f) || !(dt > 0f)) return 0f;
            float antes = restante;
            restante = Math.Max(0f, antes - dt);
            if (!(duracao > 0f)) return 0f;
            float a = Math.Min(1f, antes / duracao), b = Math.Min(1f, restante / duracao);
            return (a * a + a * b + b * b) * (Math.Min(dt, antes) / (3f * dt));
        }

        // Consumo longitudinal de aderência. Nem controle de tração virtual
        // nem correção da rede podem conceder mais força do que em linha reta.
        internal static float Tracao(float deriva, float piso, float recuperacao) =>
            1f - Faixa((Math.Abs(deriva) - 3f) / 14f) *
                Math.Clamp(.20f + (1f - piso) * .19f - .09f * (recuperacao - 1f), .12f, .39f);

        internal static float PerdaEmDeriva(float deriva, float piso, float recuperacao) =>
            (2.15f + 2.8f * Faixa(Math.Abs(deriva) / 19f)) * (.62f + .38f * piso) *
                Math.Clamp(recuperacao, .80f, 1.20f);

        internal static float ReservaLateral(float aceleracao, bool freando, bool derrapando)
        {
            if (derrapando) return .72f;
            float carga = Faixa(Math.Abs(aceleracao) / (freando ? 24f : 18f));
            return 1f - carga * (freando ? .32f : .16f);
        }

        // Só amacia o excesso de esterço. Preserve o pequeno ajuste de
        // trajetória, as manobras de estacionamento e a derrapagem deliberada.
        internal static float LimitarCurva(float giro, float velocidade, float lateral, bool deriva)
        {
            if (deriva || velocidade <= 10f) return giro;
            float limite = (lateral + 11f) * 57.29578f / velocidade;
            float excesso = Math.Max(0f, Math.Abs(giro) - limite);
            float ajuda = Faixa((velocidade - 10f) / 23f);
            return giro - Math.Sign(giro) * excesso * ajuda * .84f;
        }

        // A componente paralela sobrevive à colisão com atrito. Ao raspar
        // de frente, descarte o resíduo numérico em vez de inverter a direção.
        internal static float RetencaoNaParede(float alinhamento)
        {
            float normal = Math.Clamp(Math.Abs(alinhamento), 0f, 1f);
            if (normal > .985f) return 0f;
            return (float)Math.Sqrt(1f - normal * normal) * (1f - .36f * normal);
        }

        internal static float DesvioRestante(float pretendido, float ateContato, float retencao) =>
            Math.Max(0f, pretendido - ateContato) * Math.Clamp(retencao, 0f, 1f);

        // Não emende atravessando uma troca de câmera, um salto ou uma
        // reconciliação. O limite é espacial e temporal, não um nº de quadros.
        internal static bool EmendarPneu(float intervalo, float distancia2, float velocidade)
        {
            if (!(intervalo > 0f && intervalo <= .19f && distancia2 >= .0025f) ||
                !float.IsFinite(velocidade)) return false;
            float trecho = .62f + Math.Min(100f, Math.Abs(velocidade)) * intervalo * 1.38f;
            return distancia2 <= trecho * trecho;
        }

        internal static byte MarcaDoPneu(float idade, bool forte) =>
            MarcaDoPneu(idade, forte, 1f);

        internal static byte MarcaDoPneu(float idade, bool forte, float intensidade)
        {
            float vida = forte ? 18f : 10f;
            if (!(idade >= 0f && idade < vida) || !float.IsFinite(intensidade)) return 0;
            float escala = .45f + .55f * Math.Clamp(intensidade, 0f, 1f);
            // Fade curto no fim. O mesmo segmento não precisa ser recomposto
            // enquanto a roda está longe e a opacidade ainda não mudou.
            return (byte)((forte ? 106f : 37f) * escala * Faixa((vida - idade) * .38f) + .5f);
        }

        internal static float IntervaloDoPiso(float velocidade, bool mobile) =>
            mobile ? Math.Clamp(2.7f / Math.Max(1f, velocidade), .0667f, .14f)
                   : Math.Clamp(1.8f / Math.Max(1f, velocidade), .045f, .095f);

        internal static float Transferencia(float eixo, float aceleracao, float rolagem) =>
            Math.Clamp(eixo * aceleracao * .0029f * rolagem, -.074f, .074f);

        internal static float Arfagem(float diferenca, float aceleracao) =>
            Math.Clamp(diferenca * 11.5f - aceleracao * .10f, -9.2f, 9.2f);
    }
}
