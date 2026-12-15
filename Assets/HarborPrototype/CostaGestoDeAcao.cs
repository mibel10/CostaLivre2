using System;

namespace CostaLivre
{
    // Relógio da camada visual. Não determina o instante de qualquer ação do jogo.
    internal struct CostaGestoDeAcao
    {
        private uint amostra;
        private int acessorio, acessorioDaBatida;
        private bool aplicado, anterior, temBatida;
        private float focoAnterior, passo, curso;
        private double horaDaBatida;
        internal float Foco { get; private set; }
        internal float Troca => Suave(curso);
        internal bool Trocou { get; private set; }
        internal bool PartiuLivre { get; private set; }
        internal bool Equipado => aplicado && acessorio >= 0;

        internal void NovaAmostra(float dt, bool salto)
        {
            if (salto) this = default;
            anterior = aplicado;
            aplicado = false;
            passo = dt > 0f && dt < float.PositiveInfinity ? Math.Min(dt, .45f) : 0f;
            // Quando outra camada assume os braços, soltar o foco. Se a pose
            // voltar neste quadro, calcular uma única vez da amostra anterior.
            focoAnterior = Foco;
            Foco = Math.Max(0f, focoAnterior - passo * 6.8f);
        }

        internal bool Preparar(uint pose, int item, bool emFoco)
        {
            if (aplicado && pose == amostra) return false;
            amostra = pose;
            aplicado = true;
            Trocou = anterior && item != acessorio;
            PartiuLivre = Trocou && acessorio < 0 && curso >= 1f;
            if (!anterior) curso = 1f;
            else if (Trocou) curso = 0f;
            if (temBatida && item != acessorioDaBatida) temBatida = false;
            acessorio = item;
            curso = Math.Min(1f, curso + passo / .21f);
            if (emFoco) Foco = Math.Min(1f, focoAnterior + passo * 8.3f);
            return true;
        }

        internal void Marcar(int item, double agora)
        {
            acessorioDaBatida = item;
            horaDaBatida = agora;
            temBatida = true;
        }

        // Acento curto e retorno oposto. Não empilha impulsos ao perder amostras.
        internal float Acento(double agora)
        {
            if (!temBatida) return 0f;
            float t = (float)(agora - horaDaBatida);
            if (!(t >= 0f && t < .21f))
            {
                temBatida = false;
                return 0f;
            }
            return Janela(t, 0f, .035f, .124f) - .22f * Janela(t, .09f, .146f, .21f);
        }

        internal readonly struct Arco
        {
            internal readonly float Preparar, Cruzar, Retorno;
            internal Arco(float fase)
            {
                Preparar = Janela(fase, 0f, .21f, .45f);
                Cruzar = Janela(fase, .17f, .49f, .8f);
                Retorno = Janela(fase, .43f, .67f, 1f);
            }
            internal float Giro => Preparar * 11f - Cruzar * 16f - Retorno * 8f;
            internal float Apoio => .32f * Preparar + .62f * Cruzar + .42f * Retorno;
        }

        internal static float Janela(float t, float inicio, float pico, float fim) =>
            Suave((t - inicio) / (pico - inicio)) * Suave((fim - t) / (fim - pico));

        internal static float Suave(float t) =>
            !(t > 0f) ? 0f : t >= 1f ? 1f : t * t * (3f - 2f * t);
    }
}
