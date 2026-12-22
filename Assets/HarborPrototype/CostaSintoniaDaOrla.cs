namespace CostaLivre
{
    internal static class CostaSintoniaDaOrla
    {
        internal enum AcaoAudio { Nada, Parar, Pausar, Retomar, Iniciar }

        internal static int EstacaoSalva(int valor, int total) =>
            total <= 1 ? 0 : (uint)valor < (uint)total ? valor : 1;

        internal static int UltimaLigada(int valor,int total) =>
            total<=1?0:valor>0&&valor<total?valor:1;
        internal static int AlternarEnergia(int atual,int ultima,int total)=>
            atual>0&&atual<total?0:UltimaLigada(ultima,total);
        // Migração: a versão antiga só salvava a estação atual. Ao desligar
        // depois da atualização, lembre a última não nula mesmo sem outra troca.
        internal static int MemoriaDaTroca(int antes,int depois,int ultima,int total)=>
            depois>0&&depois<total?depois:antes>0&&antes<total?antes:UltimaLigada(ultima,total);

        // Pausa preserva o ponto da faixa; troca de estação invalida o ponto.
        internal static AcaoAudio Reproducao(int estacao, bool audivel, bool tocando, bool pausado, bool mesmaFaixa)
        {
            if (estacao <= 0) return tocando || pausado ? AcaoAudio.Parar : AcaoAudio.Nada;
            if (!audivel) return tocando ? AcaoAudio.Pausar : AcaoAudio.Nada;
            if (mesmaFaixa && tocando) return AcaoAudio.Nada;
            if (mesmaFaixa && pausado) return AcaoAudio.Retomar;
            return AcaoAudio.Iniciar;
        }

        internal static int Proxima(int atual, int direcao, int total)
        {
            if (total <= 0) return 0;
            int norm = atual >= 0 && atual < total ? atual : 0;
            long resto = ((long)norm + direcao) % total;
            return (int)(resto < 0 ? resto + total : resto);
        }
    }
}
