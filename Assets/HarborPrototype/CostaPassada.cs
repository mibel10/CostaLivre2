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

        // Os cinco filhos do Blend Tree recebem um único Stride. Não troque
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

        internal static float Apoio(float ciclo, bool correr, int lado)
        {
            float t = ciclo - lado * .5f;
            if (t < 0f) t += 1f;
            // O tornozelo da corrida atinge a menor altura no quadro 6/17.
            // Entre os apoios da corrida há voo. Não segure o calcanhar no ar.
            float soltar = correr ? .133f : .49f;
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

        internal bool Avancar(int agora, int ator, double segundos, float dt, float distancia2,
            bool transicao, bool leve, out float decorrido)
        {
            int intervalo = distancia2 > (leve ? 34f * 34f : 45f * 45f) ? 4
                : distancia2 > (leve ? 18f * 18f : 22f * 22f) ? 2 : 1;
            uint salto = unchecked((uint)(agora - quadro));
            decorrido = 0f;
            if (amostrado && !transicao && salto < intervalo &&
                (salto == 0 || ((agora + ator) & (intervalo - 1)) != 0))
                return false;
            double delta = segundos - hora;
            // Uma nova sessão, um ator retornando do pool ou uma pausa longa
            // não devem avançar o grafo como se todo o intervalo fosse visível.
            decorrido = amostrado && salto <= 12 && delta >= 0 && delta <= .45
                ? (float)delta : Math.Min(.1f, Math.Max(0f, dt));
            amostrado = true;
            quadro = agora;
            hora = segundos;
            return true;
        }
    }
}
