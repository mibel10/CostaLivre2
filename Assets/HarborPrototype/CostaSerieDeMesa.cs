namespace CostaLivre
{
    // Três partidas opcionais. Não usa saldo, save ou estado da sessão online.
    internal struct CostaSerieDeMesa
    {
        internal const int Total = 3;

        internal static bool ContextoValido(bool painel, bool solo, bool mundo, bool perto, bool livre)
            => painel && solo && mundo && perto && livre;

        internal static bool PodeAvancar(bool contexto, bool focado, bool suspenso)
            => contexto && focado && !suspenso;
        internal bool Ativa { get; private set; }
        internal bool Domino { get; private set; }
        internal bool AguardandoResultado { get; private set; }
        internal int Rodadas { get; private set; }
        internal int Vitorias { get; private set; }
        internal int Derrotas { get; private set; }
        internal int Empates => Rodadas - Vitorias - Derrotas;
        internal bool Concluida => Ativa && Rodadas == Total;
        internal int RodadaAtual => !Ativa ? 0 : System.Math.Min(Total, Rodadas + 1);

        internal void Iniciar(bool domino)
        {
            this = default;
            Ativa = true;
            Domino = domino;
        }

        internal bool AbrirRodada(bool domino)
        {
            if (!Ativa || Concluida || AguardandoResultado || domino != Domino) return false;
            AguardandoResultado = true;
            return true;
        }

        internal bool Registrar(int vencedor)
        {
            if (!Ativa || !AguardandoResultado || vencedor is < -1 or > 1) return false;
            AguardandoResultado = false;
            Rodadas++;
            if (vencedor == 0) Vitorias++;
            else if (vencedor == 1) Derrotas++;
            return true;
        }

        internal int Resultado => !Concluida || Vitorias == Derrotas ? -1 : Vitorias > Derrotas ? 0 : 1;
    }
    internal static class CostaGuiaDeDomino
    {
        // Máscara 1: esquerda; 2: direita. Somente mão local e pontas públicas.
        internal static int Pontas(int peca,int esquerda,int direita)
        {
            if (peca<0 || peca>48 || peca/7>peca%7) return 0;
            if (esquerda==-1 && direita==-1) return 3;
            if (esquerda<0 || esquerda>6 || direita<0 || direita>6) return 0;
            int a=peca/7,b=peca%7;
            return (a==esquerda||b==esquerda?1:0)|(a==direita||b==direita?2:0);
        }

        internal static int PontaDaJogada(int pontas,int preferida) => pontas switch
        {
            1=>0,2=>1,3=>preferida==1?1:0,_=>-1
        };

        // Nove posições, grade 3x3: leitura tradicional das pintas.
        internal static int Pintas(int valor) => valor switch
        {
            1=>1<<4,
            2=>(1<<0)|(1<<8),
            3=>(1<<0)|(1<<4)|(1<<8),
            4=>(1<<0)|(1<<2)|(1<<6)|(1<<8),
            5=>(1<<0)|(1<<2)|(1<<4)|(1<<6)|(1<<8),
            6=>(1<<0)|(1<<2)|(1<<3)|(1<<5)|(1<<6)|(1<<8),
            _=>0
        };

        internal static bool TemJogada(int[] mao,int esquerda,int direita)
        {
            if(mao==null)return false;
            foreach(int peca in mao)if(Pontas(peca,esquerda,direita)!=0)return true;
            return false;
        }
    }
    internal struct CostaArcadeTreino
    {
        internal static int ProximoAlvo(int anterior,int sorteado,bool primeiro)
        {
            if(primeiro)return System.Math.Clamp(sorteado,0,8);
            anterior=System.Math.Clamp(anterior,0,8);
            int pos=System.Math.Clamp(sorteado,0,7);
            return pos<anterior?pos:pos+1;
        }

        internal enum EstadoAlvo { Pronto, Acerto, Erro }
        private int ultimo;
        private bool ultimoAcerto;
        internal EstadoAlvo Estado(int id) => id>0&&id==ultimo?
            ultimoAcerto?EstadoAlvo.Acerto:EstadoAlvo.Erro:EstadoAlvo.Pronto;
        internal int Tentativas { get; private set; }
        internal int Acertos { get; private set; }
        internal int Combo { get; private set; }
        internal int MelhorCombo { get; private set; }

        internal void AtualizarAlvo(int id)
        {
            if(id>ultimo+1)Combo=0;
        }

        internal bool Registrar(int id,bool acertou)
        {
            if(id<=0||id<=ultimo)return false;
            if(id!=ultimo+1)Combo=0;
            ultimo=id;
            ultimoAcerto=acertou;
            Tentativas++;
            Combo=acertou?Combo+1:0;
            if(acertou)Acertos++;
            MelhorCombo=System.Math.Max(MelhorCombo,Combo);
            return true;
        }
    }
}
