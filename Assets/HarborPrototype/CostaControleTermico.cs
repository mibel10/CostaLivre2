using System;

namespace CostaLivre
{
    internal sealed class CostaControleTermico
    {
        private int frio;
        internal int Nivel { get; private set; }

        internal bool Amostrar(int estado)
        {
            // Leve não faz o jogo oscilar. Emergência cresce de imediato;
            // a recuperação exige quatro amostras frias (12 segundos).
            if (estado is < 0 or > 6) { frio = 0; return false; }
            int alvo = estado >= 4 ? 3 : estado == 3 ? 2 : estado == 2 ? 1 : 0;
            if (alvo > Nivel)
            {
                Nivel = alvo;
                frio = 0;
                return true;
            }
            if (alvo >= Nivel) { frio = 0; return false; }
            if (++frio < 4) return false;
            frio = 0;
            Nivel = Math.Max(alvo, Nivel - 1);
            return true;
        }

        internal void Reset() { Nivel = frio = 0; }
    }
}
