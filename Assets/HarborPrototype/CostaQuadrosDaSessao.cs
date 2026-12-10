namespace CostaLivre
{
    internal sealed class CostaQuadrosDaSessao
    {
        private long ultimo;
        private float ultimaChegada;
        internal float VariacaoMs { get; private set; }
        internal bool TemDados { get; private set; }
        internal float AtrasoVisual => .12f + System.Math.Min(.12f, VariacaoMs * .002f);

        internal bool Aceitar(long quadro, float agora)
        {
            // 0 é reservado ao formato antigo. A contagem é de uma conexão,
            // não de uma sala (nova conexão começa com uma linha de base).
            if (quadro == 0)
                return ultimo == 0;
            if (quadro <= ultimo)
                return false;
            if (ultimo != 0 && quadro == ultimo + 1 && agora > ultimaChegada)
            {
                float desvio = System.Math.Abs((agora - ultimaChegada) * 1000f - 83f);
                VariacaoMs += (System.Math.Min(120f, desvio) - VariacaoMs) * .125f;
                TemDados = true;
            }
            ultimo = quadro;
            ultimaChegada = agora;
            return true;
        }

        internal void Limpar()
        {
            ultimo = 0;
            TemDados = false;
            ultimaChegada = VariacaoMs = 0;
        }
    }
}
