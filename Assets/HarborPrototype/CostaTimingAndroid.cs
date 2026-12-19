using System;

namespace CostaLivre
{
    internal struct CostaTimingAndroid
    {
        private int alvo, quadros;
        private ulong ultimo;
        // A Unity devolve os últimos oito quadros completos. Também há
        // atraso entre apresentação e disponibilidade da amostra de GPU.
        internal const int Capacidade = 8;
        internal const int Aquecimento = Capacidade + 4;

        internal bool NovaMeta(int pedido)
        {
            if (pedido <= 0 || alvo == pedido) return false;
            bool trocou = alvo != 0;
            alvo = pedido;
            quadros = 0;
            return trocou;
        }

        internal void Suspender() { alvo = quadros = 0; }

        internal void Quadro()
        {
            if (quadros < Aquecimento) quadros++;
        }

        internal bool Pronto => quadros >= Aquecimento;

        // As amostras de uma consulta podem vir fora de ordem ou se repetir.
        // Não trate o mesmo lote repetido pelo driver como duas evidências novas.
        internal bool Aceitar(ulong marca, ReadOnlySpan<ulong> anterioresDoLote)
        {
            if (marca <= ultimo) return false;
            foreach (ulong anterior in anterioresDoLote)
                if (anterior == marca) return false;
            return true;
        }

        internal void Confirmar(ulong maisRecente)
        {
            if (maisRecente > ultimo) ultimo = maisRecente;
        }

        // Em calor moderado alivie efeitos primeiro: o degrau 1 da escala
        // móvel não reduz resolução. Calor severo continua respondendo forte.
        internal static int NivelGpuTermico(int nivel) => nivel switch
        {
            <= 0 => 0, 1 => 1, 2 => 4, _ => 6
        };
    }
}
