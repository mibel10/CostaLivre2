using System;

namespace CostaLivre
{
    // Três carimbos do passeio, sem relógio ou relação com o avanço da campanha.
    internal struct CostaCircuitoDoMorro31
    {
        internal const int Total = 3, Recompensa = 135;
        internal enum Resultado { Nenhum, Iniciou, Carimbou, FalhaAoSalvar, Concluiu, Cancelou }

        private int proximo; // zero fora do passeio; 1–Total são pontos no mapa
        internal bool Ativo => proximo > 0;
        internal int Proximo => proximo;

        internal static (float x, float y, float z) Ponto(int indice) => indice switch
        {
            0 => (-96f, 0f, 4.15f), // marco de entrada existente da comunidade
            1 => (-96f, 0f, -5.9f), // mosaico no eixo livre da praça
            2 => (-96f, .032f, -22.5f), // círculo central da quadra
            3 => (-75f, 4.2f, -57.5f), // patamar livre da rampa acessível a leste
            _ => throw new ArgumentOutOfRangeException(nameof(indice))
        };

        internal static bool Perto(int indice, float x, float y, float z)
        {
            var ponto = Ponto(indice);
            float dx = x - ponto.x, dz = z - ponto.z;
            return Math.Abs(y - ponto.y) <= .55f && dx * dx + dz * dz <= 1.8f * 1.8f;
        }

        internal void Cancelar() => proximo = 0;

        internal Resultado Usar(float x, float y, float z, Func<bool> guardarRecompensa)
        {
            if (Perto(0, x, y, z))
            {
                if (Ativo)
                {
                    Cancelar();
                    return Resultado.Cancelou;
                }
                proximo = 1;
                return Resultado.Iniciou;
            }

            if (!Ativo || !Perto(proximo, x, y, z)) return Resultado.Nenhum;
            if (proximo < Total)
            {
                proximo++;
                return Resultado.Carimbou;
            }
            if (!guardarRecompensa()) return Resultado.FalhaAoSalvar;
            Cancelar();
            return Resultado.Concluiu;
        }
    }
}
