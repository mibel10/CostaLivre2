using System;

namespace CostaLivre
{
    internal sealed class CostaControleTermico
    {
        private int frio;
        private int invalidas;
        internal int Nivel { get; private set; }

        internal bool Amostrar(int estado)
        {
            // Leve não faz o jogo oscilar. Emergência cresce de imediato;
            // a recuperação exige quatro amostras frias (12 segundos).
            if (estado is < 0 or > 6)
            {
                frio = 0;
                // Falha curta mantém a proteção; dez inválidas seguidas (~30 s)
                // indicam sensor quebrado: recua um nível por amostra até zerar,
                // em vez de congelar Nivel > 0 pela sessão toda.
                if (++invalidas < 10 || Nivel == 0) return false;
                Nivel--;
                return true;
            }
            invalidas = 0;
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

        // No Android, calor moderado alivia efeitos antes da resolução.
        internal static int NivelGpuAndroid(int nivel) => nivel switch
        {
            <= 0 => 0, 1 => 1, 2 => 4, _ => 6
        };

        internal void Reset() { Nivel = frio = invalidas = 0; }
    }
}
