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
        internal sealed class Comercio
        {
            internal readonly CostaSala Sala;
            internal readonly string Nome;
            internal readonly int Abre, Fecha;
            internal readonly Ponto Atendimento;

            internal Comercio(string nome, float x, float z, int abre, int fecha, bool fichas = false)
            {
                Nome = nome;
                Abre = abre;
                Fecha = fecha;
                Atendimento = new(x,z-.32f);
                // O balcão acompanha a parede. Há saída pelos fundos mesmo de
                // madrugada: o horário fecha o atendimento, não prende o jogador.
                Sala = fichas
                    ? new(x,z,5.6f,3.6f,4.2f,x,x-1.31f,2.08f,2.42f,
                        Gabinete(x+.34f),Gabinete(x+1.17f),Gabinete(x+2f))
                    : new(x,z,5.6f,3.6f,4.2f,x,x,2.18f,2.42f,
                        new Bloco(Peca.Balcao,x+1.95f,.48f,z,1.04f,.96f,2.88f),
                        new Bloco(Peca.Estante,x-2.32f,.94f,z,.52f,1.88f,2.52f));
                Bloco Gabinete(float eixo) => new(Peca.Estante,eixo,.95f,z+1.47f,.75f,1.9f,.72f);
            }
        }

        internal sealed class Recanto
        {
            internal readonly int Relicario;
            internal readonly string NomePt, NomeEn;
            internal readonly CostaSala Sala;
            internal readonly Ponto Coleta;
            // As duas alas deslocadas escondem a peça sem porta trancada ou teleporte.
            internal Recanto(int id, float x, float z, string nomePt, string nomeEn)
            {
                Relicario = id;
                NomePt = nomePt;
                NomeEn = nomeEn;
                Sala = new(x,z,8.4f,3.36f,8f,x-2.47f,x+2.47f,2.16f,2.37f,
                    new Bloco(Peca.Estante,x-2.04f,1.22f,z-1.8f,3.92f,2.44f,.26f),
                    new Bloco(Peca.Estante,x+2.04f,1.22f,z+1.8f,3.92f,2.44f,.26f),
                    new Bloco(Peca.Balcao,x,.40f,z,.89f,.80f,.89f));
                Coleta = new(x-1.25f,z);
            }
        }

        // A mesma planta posiciona os dois tablados, as peças observadas e
        // os pontos a pé da atividade. Não criar cópias de peças na missão.
        internal static class MiranteDaMare
        {
            internal const float PasseioX = 46f, PasseioZ = 283f, PasseioL = 6f, PasseioP = 30f, PasseioY = .08f;
            internal const float BarraDoGuardaY = .95f, BarraDoGuardaAltura = .13f;
            internal const float AlturaOpticaMinima = BarraDoGuardaY + BarraDoGuardaAltura*.5f + .03f;
            internal const float DeckX = 54.2f, DeckZ = 278.2f, DeckL = 10.7f, DeckP = 5.3f, DeckY = .21f;
            internal const float CaisX = 59f, CaisZ = 289f, CaisL = 17.8f, CaisP = 4.2f, CaisY = .305f;
            internal const float RaioDaEstacao = 1.65f, ToleranciaVertical = .38f;
            internal readonly struct Marco
            {
                internal readonly float X, Y, Z;
                internal Marco(float x, float y, float z) { X = x; Y = y; Z = z; }

                internal bool Perto(float x, float y, float z)
                {
                    float dx = x-X, dz = z-Z;
                    return System.Math.Abs(y-Y) <= ToleranciaVertical && dx*dx+dz*dz <= RaioDaEstacao*RaioDaEstacao;
                }
            }

            // O deck e o tablado estão do lado marítimo do limite físico.
            // As marcas de chão ficam no passeio contínuo, do lado de terra.
            internal static readonly Marco Inicio = new(48.28f, PasseioY, 274.55f);
            internal static readonly Marco Letreiro = new(53.32f, 2.28f, 280.71f);
            internal static Marco Estaca(int indice, int lado) => new(53.5f+indice*6.4f, .28f, CaisZ+lado*1.94f);

            internal static Marco Estacao(int etapa) => new(Inicio.X, PasseioY, etapa == 0 ? 277f : 289.1f);

            internal static bool MesmoLimite(object real, object candidato) =>
                real != null && ReferenceEquals(real, candidato);

            internal static bool AcimaDoGuarda(Marco olho, Marco assunto, float faceTerra, float faceMar)
            {
                float dx = assunto.X-olho.X;
                if (!float.IsFinite(dx) || !float.IsFinite(olho.Y+assunto.Y+olho.Z+assunto.Z) ||
                    !(olho.X < faceTerra && faceTerra < faceMar && faceMar < assunto.X))
                    return false;
                // A entrada alta não basta: toda a travessia da espessura
                // precisa estar sobre a barra visível, dentro desta orla.
                float a = (faceTerra-olho.X)/dx;
                float b = (faceMar-olho.X)/dx;
                return Acima(a) && Acima(b);

                bool Acima(float t) =>
                    olho.Y+(assunto.Y-olho.Y)*t > AlturaOpticaMinima &&
                    olho.Z+(assunto.Z-olho.Z)*t is >= (PasseioZ-PasseioP*.5f) and <= (PasseioZ+PasseioP*.5f);
            }
            internal static Marco Assunto(int etapa)
            {
                // Termine a visada na face visível da placa/estaca, não no cubo
                // sólido. A posição alta distingue a segunda marca do piso.
                if (etapa == 0) return new(Letreiro.X, Letreiro.Y+.074f, Letreiro.Z-.078f);
                var estaca = Estaca(2, 1);
                return new(estaca.X-.15f, estaca.Y+.65f, estaca.Z);
            }
        }

        internal sealed class Posto
        {
            internal const float ComprimentoVagaExterna = 5.8f, LarguraVagaExterna = 3.52f;
            internal const float RaioDaProva = 3.2f;
            internal readonly CostaSala Sala;
            internal readonly Ponto Descanso, Retirada, InicioDaProva;
            internal readonly Ponto[] Cobertas;
            internal readonly Ponto[] Externas;
            internal readonly Bloco[] Estrutura;
            internal bool NoGuiche(float x,float y,float z) =>
                y >= -.45f && y <= 1.3f && Retirada.Distancia2(x,z) <= .96f*.96f;
            internal Posto(float centro)
            {
                float z = centro + SulDoLote + 3.5f;
                Sala = new(Eixo, z, 11, 3.56f, 7f, Eixo, Eixo, 2.48f, 2.62f,
                    new Bloco(Peca.Banco, Eixo-4.71f, .255f, z, .82f, .51f, 3.8f),
                    new Bloco(Peca.Balcao, Eixo+3.52f, .52f, z+.62f, 2.98f, 1.04f, .79f),
                    new Bloco(Peca.Estante, Eixo+3.38f, 1.08f, z-2.94f, 3.21f, 2.16f, .61f));
                Descanso = new(Eixo-3.65f,z);

                // O corredor central liga a travessa à sala, mesmo com as duas
                // vagas ocupadas. A entrega autorizada não usa o pátio externo.
                float entrada = centro + NorteDoLote;
                Retirada = new(Eixo,entrada-4f);
                Cobertas = new[] { new Ponto(Eixo-2.65f,Retirada.Z),new Ponto(Eixo+2.65f,Retirada.Z) };
                Externas = new[] { new Ponto(-99.45f,centro-24.5f),new Ponto(-99.45f,centro-20.5f),
                    new Ponto(-99.45f,centro-16.5f) };
                InicioDaProva = new(Eixo, Externas[1].Z);
                Estrutura = new[]
                {
                    new Bloco(Peca.Parede,Eixo-5.35f,1.61f,Retirada.Z,.30f,3.22f,8f),
                    new Bloco(Peca.Parede,Eixo+5.35f,1.61f,Retirada.Z,.30f,3.22f,8f),
                    new Bloco(Peca.Teto,Eixo,3.39f,Retirada.Z,11f,.34f,8f)
                };
            }
        }
    }
}
