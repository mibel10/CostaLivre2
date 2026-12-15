using System;

namespace CostaLivre
{
    // Camada visual local. O pedido de abaixar já passou pelas regras de
    // locomoção do ator; nenhuma posição de jogo ou de rede é escrita aqui.
    internal struct CostaPosturaBaixa
    {
        private float curso;
        internal float Peso => Suave(curso);
        internal float Queda => .421f * Peso;
        internal float Recuo => .125f * Peso;
        internal bool Ativa => curso > 0f;

        internal void Avancar(bool abaixar, float dt, bool imediato = false)
        {
            if (imediato) curso = abaixar ? 1f : 0f;
            else if (dt > 0f && dt < float.PositiveInfinity)
            {
                // Inverter o comando a meio caminho não reinicia a curva.
                if (abaixar) curso = Math.Min(1f, curso + dt / .148f);
                else curso = Math.Max(0f, curso - dt / .185f);
            }
        }

        private static float Suave(float t) => t * t * (3f - 2f * t);
    }
}
