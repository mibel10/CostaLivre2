using System;

namespace CostaLivre
{
    internal sealed class CostaDespachoDeCalado
    {
        internal const int Largura = 6, Fundo = 4, Total = 3, Caixas = 3;
        internal const int Otimo = 27; // 6 + 9 + 12, verificado pelo solver de QA.
        private const int CapacidadeDoHistorico = 64;
        internal enum Direcao { Leste, Oeste, Norte, Sul }
        internal enum Fase { Inativa, Manobra, Mesa, Premio }
        private static readonly int[,] Inicios = { { 19, 3, 21 }, { 10, 3, 15 }, { 16, 4, 10 } };
        private static readonly int[,] Destinos = { { 18, 5, 22 }, { 20, 22, 16 }, { 5, 13, 17 } };
        private static readonly int[,] Bloqueios = { { 11, 2, 13 }, { 17, 12, 4 }, { 23, 18, 22 } };
        private readonly int[] pos = new int[Caixas];
        private int[] historico;
        private int cursor, contagem;

        internal Fase Estado { get; private set; }
        internal bool Ativo => Estado != Fase.Inativa;
        internal int Nivel { get; private set; }
        internal int Acoes { get; private set; }
        internal int Posicao(int caixa) => pos[caixa];
        internal bool PodeDesfazer => Estado == Fase.Manobra && contagem > 0;
        internal int Premio => Acoes <= Otimo ? 160 : Acoes <= Otimo + 8 ? 110 : 70;
        internal static int Comeco(int nivel, int caixa) => Inicios[nivel, caixa];
        internal static int Alvo(int nivel, int caixa) => Destinos[nivel, caixa];
        internal static int Mureta(int nivel, int caixa) => Bloqueios[nivel, caixa];

        internal void Iniciar()
        {
            Encerrar();
            historico ??= new int[CapacidadeDoHistorico];
            Abrir(0);
        }

        internal void Encerrar()
        {
            Estado = Fase.Inativa;
            Nivel = cursor = contagem = Acoes = 0;
        }

        private void Abrir(int nivel)
        {
            Nivel = nivel;
            cursor = contagem = 0;
            for (int i = 0; i < Caixas; ++i) pos[i] = Comeco(nivel, i);
            Estado = Fase.Manobra;
        }

        internal bool Proximo()
        {
            if (Estado != Fase.Mesa || Nivel + 1 >= Total) return false;
            Abrir(Nivel + 1);
            return true;
        }

        internal static int Vizinho(int cel, Direcao d)
        {
            if ((uint)cel >= Largura * Fundo) return -1;
            int x = cel % Largura, z = cel / Largura;
            return d switch
            {
                Direcao.Leste when x + 1 < Largura => cel + 1,
                Direcao.Oeste when x > 0 => cel - 1,
                Direcao.Norte when z + 1 < Fundo => cel + Largura,
                Direcao.Sul when z > 0 => cel - Largura,
                _ => -1
            };
        }

        internal bool PodeEmpurrar(int caixa, Direcao direcao, out int destino)
        {
            destino = -1;
            if (Estado != Fase.Manobra || (uint)caixa >= Caixas || (uint)direcao > 3) return false;
            int origem = pos[caixa], novo = Vizinho(origem, direcao);
            int atras = Vizinho(origem, (Direcao)((int)direcao ^ 1));
            if (novo < 0 || Ocupado(novo) || atras >= 0 && Ocupado(atras)) return false;
            destino = novo;
            return true;
        }

        private bool Ocupado(int cel) => cel == pos[0] || cel == pos[1] || cel == pos[2] ||
            cel == Mureta(Nivel, 0) || cel == Mureta(Nivel, 1) || cel == Mureta(Nivel, 2);

        internal bool Empurrar(int caixa, Direcao direcao, Func<int, bool> vagaLivre)
        {
            if (!PodeEmpurrar(caixa, direcao, out int destino) || vagaLivre == null || !vagaLivre(destino)) return false;
            historico[cursor] = (pos[caixa] << 2) | caixa;
            cursor = (cursor + 1) % CapacidadeDoHistorico;
            contagem = Math.Min(contagem + 1, CapacidadeDoHistorico);
            pos[caixa] = destino;
            Contar();
            if (pos[0] == Alvo(Nivel, 0) && pos[1] == Alvo(Nivel, 1) && pos[2] == Alvo(Nivel, 2))
                Estado = Nivel + 1 == Total ? Fase.Premio : Fase.Mesa;
            return true;
        }

        internal bool Desfazer(Func<int, bool> vagaLivre)
        {
            if (!PodeDesfazer || vagaLivre == null) return false;
            int ultimo = (cursor + CapacidadeDoHistorico - 1) % CapacidadeDoHistorico;
            int codigo = historico[ultimo], casa = codigo >> 2;
            if (Ocupado(casa) || !vagaLivre(casa)) return false;
            cursor = ultimo;
            contagem--;
            pos[codigo & 3] = casa;
            Contar();
            return true;
        }

        internal bool Creditar(Func<int, bool> guardar)
        {
            if (Estado != Fase.Premio || guardar == null || !guardar(Premio)) return false;
            Encerrar();
            return true;
        }

        private void Contar() { if (Acoes < int.MaxValue) Acoes++; }
    }
}
