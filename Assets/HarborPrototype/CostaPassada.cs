using System;

namespace CostaLivre
{
    // Pé esquerdo no contato em 0, direito em .5. O relógio é espacial:
    // andar contra um obstáculo ou perder um quadro de animação não inventa passos.
    internal struct CostaPassada
    {
        private float ciclo;
        internal float Ciclo => ciclo;
        internal bool Esquerdo => ciclo < .5f;

        // Trilhas originais de Walker: apoio de caminhada = 54 mm / frame
        // (23 intervalos), corrida = ~240 mm (16). Amplie o passo só ao
        // ultrapassar a marcha natural, sem mudar a velocidade de gameplay.
        internal static float MetrosPorCiclo(float velocidade, bool correr, bool agachado)
        {
            if (correr) return 3.84f;
            if (agachado) return 1.60f;
            float t = Math.Min(1f, Math.Max(0f, (velocidade - 1.65f) / 2.5f));
            return 1.242f + .838f * t * t * (3f - 2f * t);
        }

        internal bool Avancar(float metros, float velocidade, bool correr, bool agachado)
        {
            if (!(metros >= 0f && metros <= 1.5f && velocidade >= 0f && velocidade < 60f))
            {
                ciclo = 0f;
                return false;
            }
            if (metros <= .00001f || velocidade < .08f) return false;
            float fase = ciclo + metros / MetrosPorCiclo(velocidade, correr, agachado);
            bool contato = (int)(ciclo * 2f) != (int)(fase * 2f);
            ciclo = fase - (int)fase;
            return contato;
        }

        // Inicio do apoio medido nas curvas de foot_L, não no início do arquivo.
        internal static float NoClipe(float ciclo, bool correr)
        {
            float fase = ciclo + (correr ? .276f : .065f);
            return fase - (int)fase;
        }

        // O relógio público de Walker não muda: o mixer converte só na leitura.
        internal static float FaseReborn(float faseWalker, bool correr)
        {
            float t = faseWalker - (correr ? .276f : .065f);
            return t < 0f ? t + 1f : t;
        }

        // Valores do eixo 1D do controlador: andar, passo firme, correr, sprint.
        // O comprimento interpolado na caminhada segue exatamente o som.
        internal static float MarchaReborn(float velocidade, bool correr)
        {
            if (!(velocidade >= 0f && velocidade < 60f)) return correr ? 2f : 0f;
            return correr ? 2f + Suave((velocidade - 5.5f) / 2.4f)
                : Suave((velocidade - 1.65f) / 2.5f);
        }

        // O eixo 2D do Reborn precisa de uma direção unitária: normalizar
        // ruído perto de zero (parada/inversão) faria a pose saltar para frente.
        internal struct DirecaoVisual
        {
            private float angulo, lateral, frente;
            private bool ativa;

            internal (float lateral, float frente) Eixo => ativa ? (lateral, frente) : (0f, 1f);

            internal void Avancar(float x, float z, float dt)
            {
                if (!float.IsFinite(x) || !float.IsFinite(z) || x * x + z * z < .0016f) return;
                // Evita trigonometria no trecho reto, inclusive no mobile.
                if (ativa && x * frente - z * lateral is >= -.0001f and <= .0001f &&
                    x * lateral + z * frente > 0f) return;
                float alvo = MathF.Atan2(x, z);
                if (ativa)
                {
                    if (!(dt > 0f) || !float.IsFinite(dt)) return;
                    const float volta = 2f * MathF.PI;
                    float delta = alvo - angulo;
                    if (delta > MathF.PI) delta -= volta;
                    else if (delta <= -MathF.PI) delta += volta;
                    float limite = 22f * Math.Min(dt, .10f);
                    angulo += Math.Clamp(delta, -limite, limite);
                    if (angulo > MathF.PI) angulo -= volta;
                    else if (angulo < -MathF.PI) angulo += volta;
                }
                else
                {
                    ativa = true;
                    angulo = alvo;
                }
                lateral = MathF.Sin(angulo);
                frente = MathF.Cos(angulo);
            }
        }

        // Os cinco filhos do Blend Tree legado recebem um único Stride. Não troque
        // abruptamente o ponto de contato em 21,1% do ciclo ao mudar a marcha.
        // O filho reverso inverte o trecho apoiado [0,065; 0,555] da caminhada.
        internal static float FaseDirecional(float ciclo, float lateral, float frente)
        {
            float reto = 1f - Suave((Math.Abs(lateral) - .08f) / .61f);
            float corrida = Suave((frente - .48f) / .52f);
            float retorno = Suave(-frente / .74f);
            float fase = ciclo + .065f + reto * (.211f * corrida + .38f * retorno);
            return fase - (float)Math.Floor(fase);
        }

        internal static float ApoioDeTravessia(float progresso, bool escalada)
        {
            // Não mantenha a mão suspensa no fim da escalada nem incline
            // o tronco instantaneamente em 14 graus ao entrar na parede.
            float subir = Suave(progresso / (escalada ? .16f : .13f));
            float soltar = Suave((1f - progresso) / (escalada ? .36f : .17f));
            return subir * soltar;
        }

        internal static float AproximacaoDaPorta(float metros, float fracao)
        {
            float t = Math.Min(1f, Math.Max(0f, metros)) * Suave(fracao);
            return NoClipe(t / 1.242f, false);
        }

        internal static float AjusteDaPorta(bool entrando, float progresso) =>
            entrando ? Suave((progresso - .29f) / .12f) : Suave((1f - progresso) / .18f);

        private static float Suave(float t)
        {
            t = Math.Min(1f, Math.Max(0f, t));
            return t * t * (3f - 2f * t);
        }

        // Janela de contato de cada filho em PassadaReborn.py. A fase
        // inicial é comum; somente a saída do apoio se desloca no blend.
        internal static float JanelaReborn(float marcha, float lateral, float frente)
        {
            float apoio = marcha <= 1f ? .49f - .17f * marcha :
                marcha <= 2f ? .32f - .162f * (marcha - 1f) : .158f - .025f * (marcha - 2f);
            if (frente < 0f) apoio = .365f;
            float x = Math.Abs(lateral);
            float proporcao = x / Math.Max(.0001f, x + Math.Abs(frente));
            return apoio + (.25f - apoio) * proporcao;
        }

        internal readonly struct AmostraDeApoio
        {
            internal readonly float Ciclo, Janela;
            internal AmostraDeApoio(float ciclo, float janela) => (Ciclo, Janela) = (ciclo, janela);
            internal float Peso(int lado) => ApoioNaJanela(Ciclo, lado, Janela);
        }

        internal static AmostraDeApoio AmostrarApoio(float faseWalker, float cicloEspacial, bool corre,
            bool baseReborn, float pesoArvore, bool arvoreReborn, float faseArvore,
            float marcha, float lateral, float frente)
        {
            // Durante o crossfade, o ramo dominante fornece a melhor estimativa
            // de contato. O controlador legado usa o contrato de Walker; não
            // herda as janelas Reborn quando só os clipes básicos importaram.
            float ciclo = cicloEspacial >= 0f ? cicloEspacial : FaseReborn(faseWalker, corre);
            if (pesoArvore >= .5f)
            {
                if (arvoreReborn)
                    return new AmostraDeApoio(faseArvore, JanelaReborn(marcha, lateral, frente));
                if (cicloEspacial < 0f)
                    ciclo = FaseReborn(faseArvore, corre);
                return new AmostraDeApoio(ciclo, corre ? .133f : .49f);
            }

            // Árvores ausentes ou com peso zero: somente o mixer básico foi
            // amostrado. Correr Reborn tira o pé do solo alguns quadros depois.
            return new AmostraDeApoio(ciclo, corre ? (baseReborn ? .158f : .133f) : .49f);
        }

        internal static float Apoio(float ciclo, bool correr, int lado) =>
            ApoioNaJanela(ciclo, lado, correr ? .133f : .49f);

        internal static float ApoioNaJanela(float ciclo, int lado, float soltar)
        {
            float t = ciclo - lado * .5f;
            if (t < 0f) t += 1f;
            float f = Math.Min(1f, Math.Max(0f, Math.Min(t / .026f, (soltar - t) / .073f)));
            return f * f * (3f - 2f * f);
        }
    }

    // O gerenciador de IA pode já escalonar os atores. Usar exclusivamente
    // (frame + id) % N congelava indefinidamente quem nunca recebia esse quadro.
    internal struct CostaRitmoDaPose
    {
        private int quadro;
        private double hora;
        private bool amostrado;
        private int ultimoVisivel;
        internal bool Oculta { get; private set; }
        internal const float PrimeiroPlano2 = 14f * 14f;

        // O jogador pode estar longe e a câmera local (ou P2) em primeiro plano.
        // Não encurtar uma distância de simulação; só a do LOD visual.
        internal static float Distancia(float simulacao, float primeira, float segunda)
        {
            float d = Math.Min(simulacao, Math.Min(primeira, segunda));
            return d >= 0f && float.IsFinite(d) ? d : 0f;
        }

        internal bool Avancar(int agora, int ator, double segundos, float dt, float distancia2,
            bool transicao, bool leve, out float decorrido, bool visivel = true, bool essencial = false)
        {
            decorrido = 0f;
            bool prioritario = essencial || transicao || !(distancia2 > PrimeiroPlano2);
            // isVisible reflete o último desenho e pode atrasar um quadro.
            // Proteja a primeira pose, mudanças de clipe e bordas do frustum.
            if (!amostrado || prioritario || visivel)
            {
                ultimoVisivel = agora;
            }
            else if (Oculta || unchecked((uint)(agora - ultimoVisivel)) > 2u)
            {
                Oculta = true;
                return false;
            }
            bool reentrada = Oculta;
            Oculta = false;
            int intervalo = distancia2 > (leve ? 34f * 34f : 45f * 45f) ? 4
                : distancia2 > (leve ? 18f * 18f : 22f * 22f) ? 2 : 1;
            uint salto = unchecked((uint)(agora - quadro));
            if (amostrado && !essencial && !transicao && !reentrada && salto < intervalo &&
                (salto == 0 || ((agora + ator) & (intervalo - 1)) != 0))
                return false;
            double delta = segundos - hora;
            // Uma nova sessão, um ator retornando do pool ou uma pausa longa
            // não devem avançar o grafo como se todo o intervalo fosse visível.
            decorrido = amostrado && salto <= 12 && delta >= 0 && delta <= .45
                ? (float)delta : dt > 0f && float.IsFinite(dt) ? Math.Min(.1f, dt) : 0f;
            amostrado = true;
            quadro = agora;
            hora = segundos;
            return true;
        }
    }
}
