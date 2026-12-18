using System;

namespace CostaLivre
{
    // Fração visual do rastro, independente do relógio de jogabilidade.
    internal static class CostaRastroDeDisparo
    {
        internal static float Fase(float ate, float agora, float duracao) =>
            ate > agora && duracao > 0f ? Math.Min(1f, (ate - agora) / duracao) : 0f;
    }

    // State is updated only when a shot is accepted, never by each pellet.
    internal struct CostaPulsoDisparo
    {
        private int arma;
        private float pressao;
        private float ultimo;

        internal float Disparar(int slot, float agora, float baseDaArma, bool andando, bool correndo, bool agachado)
        {
            if (pressao <= 0f || arma != slot || agora < ultimo)
                pressao = 0f;
            else
                pressao = Math.Max(0f, pressao - (agora - ultimo) * 2.25f);
            float movimento = correndo ? 2.1f : andando ? 1.37f : agachado ? .82f : 1f;
            float total = baseDaArma * movimento * (1f + pressao);
            float acrescimo = slot switch { 0 => .24f, 1 => .45f, 2 => .32f, 3 => .40f, 4 => .57f, _ => 0f };
            pressao = Math.Min(.78f, pressao + acrescimo);
            arma = slot;
            ultimo = agora;
            return total;
        }
    }
}
