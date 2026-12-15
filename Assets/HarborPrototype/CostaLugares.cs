using CostaSala = CostaLivre.CostaOrlaPorto.Sala;
using Bloco = CostaLivre.CostaOrlaPorto.Bloco;
using Peca = CostaLivre.CostaOrlaPorto.Peca;
using Ponto = CostaLivre.CostaOrlaPorto.Ponto;

namespace CostaLivre
{
    // Plantas locais, em metros: colisão, navegação, sinalização e interação
    // usam os mesmos pontos. Não altera índices de imóveis, andares ou portas.
    internal static class CostaLugares
    {
        internal const float Eixo = -91f;
        internal const float SulDoLote = -44.5f;
        internal const float NorteDoLote = -29.5f;
        internal sealed class Posto
        {
            internal readonly CostaSala Sala;
            internal readonly Ponto Descanso;
            internal Posto(float centro)
            {
                float z = centro + SulDoLote + 3.5f;
                Sala = new(Eixo, z, 11, 3.56f, 7f, Eixo, Eixo, 2.48f, 2.62f,
                    new Bloco(Peca.Banco, Eixo-4.71f, .255f, z, .82f, .51f, 3.8f),
                    new Bloco(Peca.Balcao, Eixo+3.52f, .52f, z+.62f, 2.98f, 1.04f, .79f),
                    new Bloco(Peca.Estante, Eixo+3.38f, 1.08f, z-2.94f, 3.21f, 2.16f, .61f));
                Descanso = new(Eixo-3.65f,z);
            }
        }
    }
}
