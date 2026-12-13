namespace CostaLivre
{
    internal sealed class CostaQuadrosDaSessao
    {
        private long ultimo;
        private float ultimaChegada;
        internal float VariacaoMs { get; private set; }
        internal bool TemDados { get; private set; }
        // Atraso extra por lacuna é transitório. Frames substituídos no transporte
        // também abrem lacunas; não os contabilize como perda de rede medida.
        private float reservaPorLacuna;
        internal float AtrasoVisual => .12f + System.Math.Min(.12f, VariacaoMs * .002f + reservaPorLacuna);

        internal static bool VeiculoNaFatia(bool[] presentes, int indice) =>
            indice == -1 || (presentes != null && (uint)indice < (uint)presentes.Length && presentes[indice]);

        internal static bool EstadoVisualValido(float inclinacao, float dianteira, float traseira, float nitro) =>
            float.IsFinite(inclinacao) && dianteira is >= 0f and <= 1f &&
            traseira is >= 0f and <= 1f && nitro is >= 0f and <= 1f;

        internal bool Aceitar(long quadro, float agora)
        {
            // 0 é reservado ao formato antigo. A contagem é de uma conexão,
            // não de uma sala (nova conexão começa com uma linha de base).
            if (!float.IsFinite(agora)) return false;
            if (quadro == 0)
                return ultimo == 0;
            if (quadro <= ultimo)
                return false;
            if (ultimo != 0)
            {
                if (agora < ultimaChegada) return false;
                if (quadro - ultimo > 1)
                    reservaPorLacuna = System.Math.Min(.08f, reservaPorLacuna +
                        (quadro - ultimo > 2 ? .04f : .022f));
                else if (agora > ultimaChegada)
                    reservaPorLacuna = System.Math.Max(0f, reservaPorLacuna - .004f);
            }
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
            ultimaChegada = VariacaoMs = reservaPorLacuna = 0;
        }
    }
}
